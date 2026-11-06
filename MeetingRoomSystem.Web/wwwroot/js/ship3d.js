(function(){
'use strict';
const T=THREE;
function rngf(seed){let s=seed;return()=>((s=(s*16807)%2147483647)/2147483647);}
function deck(x){const u=2*x/72-1;return 11+1.1*u*u+(u>0?1.5*Math.pow(u,3.2):.3*Math.pow(-u,3));}
function keel(x){const u=2*x/72-1;return u<0?1.6*Math.pow(Math.abs(u),2.2):3.0*Math.pow(u,3);}
function bw(x){const u=2*x/72-1;if(u<=0)return 10*Math.sqrt(Math.max(1-Math.pow(-u,6),0));return 10*Math.pow(Math.max(1-Math.pow(u,2.4),0),.62);}
function shp(t){const d=1-t;return(2+8*Math.sqrt(Math.max(1-Math.pow(d,1.7),0)))/10;}
function surf(x,t,side){const k=keel(x),d=deck(x);return new T.Vector3(x,k+(d-k)*t,side*bw(x)*shp(t));}
function canvasTex(w,h,draw,rep){const c=document.createElement('canvas');c.width=w;c.height=h;draw(c.getContext('2d'),w,h);const t=new T.CanvasTexture(c);t.wrapS=t.wrapT=T.RepeatWrapping;if(rep)t.repeat.set(rep[0],rep[1]);t.colorSpace=T.SRGBColorSpace;t.anisotropy=4;return t;}
function woodTex(base,planks,seed){const r=rngf(seed);return canvasTex(512,512,(g,w,h)=>{const ph=h/planks;for(let i=0;i<planks;i++){const dv=(r()-.5)*22;g.fillStyle=`rgb(${base[0]+dv},${base[1]+dv*.7},${base[2]+dv*.4})`;g.fillRect(0,i*ph,w,ph);for(let k=0;k<22;k++){const y=i*ph+r()*ph;g.strokeStyle=`rgba(30,16,6,${.08+r()*.16})`;g.lineWidth=.6+r()*1.2;g.beginPath();g.moveTo(0,y);for(let x=0;x<=w;x+=32)g.lineTo(x,y+Math.sin(x*.015+k)*2.5);g.stroke();}g.fillStyle='rgba(20,10,4,.8)';g.fillRect(0,i*ph,w,3);}} );}
function frustum(w1,d1,w2,d2,h){const g=new T.BufferGeometry();const a=w1/2,b=d1/2,c=w2/2,d=d2/2;
const v=[-a,0,-b, a,0,-b, a,0,b, -a,0,b, -c,h,-d, c,h,-d, c,h,d, -c,h,d];
const f=[0,1,5,0,5,4, 1,2,6,1,6,5, 2,3,7,2,7,6, 3,0,4,3,4,7, 4,5,6,4,6,7];
const uvs=[];for(let i=0;i<8;i++)uvs.push(v[i*3]/6,v[i*3+2]/6);g.setAttribute('position',new T.Float32BufferAttribute(v,3));g.setAttribute('uv',new T.Float32BufferAttribute(uvs,2));g.setIndex(f);const ng=g.toNonIndexed();ng.computeVertexNormals();return ng;}

function init(host,opts){
opts=opts||{};
const W=()=>host.clientWidth||800,H=()=>host.clientHeight||500;
const renderer=new T.WebGLRenderer({antialias:true,alpha:false,powerPreference:'high-performance'});
renderer.setPixelRatio(Math.min(window.devicePixelRatio||1,2));renderer.setSize(W(),H());
renderer.outputColorSpace=T.SRGBColorSpace;renderer.toneMapping=T.ACESFilmicToneMapping;renderer.toneMappingExposure=1.25;
renderer.localClippingEnabled=true;renderer.shadowMap.enabled=true;renderer.shadowMap.type=T.PCFSoftShadowMap;
host.appendChild(renderer.domElement);renderer.domElement.style.cssText='display:block;width:100%;height:100%;touch-action:none;cursor:grab';
const scene=new T.Scene();scene.background=new T.Color(0x0a1424);scene.fog=new T.FogExp2(0x0a1424,.0042);
const cam=new T.PerspectiveCamera(34,W()/H(),1,1800);
// lights
scene.add(new T.HemisphereLight(0x9cc0e4,0x24384c,1.35));
const moon=new T.DirectionalLight(0xcfe0ff,1.35);moon.position.set(-60,130,110);moon.target.position.set(36,5,0);scene.add(moon,moon.target);moon.castShadow=true;moon.shadow.mapSize.set(2048,2048);Object.assign(moon.shadow.camera,{left:-70,right:70,top:50,bottom:-50,near:10,far:420});moon.shadow.bias=-.0004;moon.shadow.normalBias=.4;
const warm=new T.PointLight(0xffc468,260,60,1.8);warm.position.set(28,13,8);scene.add(warm);
const warm2=new T.PointLight(0xffc468,140,40,1.8);warm2.position.set(4,14,0);scene.add(warm2);
// stars + moon
{const r=rngf(11);const p=[];for(let i=0;i<700;i++){const a=r()*6.283,b=Math.acos(r()*.95+.04);const R=900;p.push(R*Math.sin(b)*Math.cos(a),R*Math.cos(b),R*Math.sin(b)*Math.sin(a));}
const g=new T.BufferGeometry();g.setAttribute('position',new T.Float32BufferAttribute(p,3));scene.add(new T.Points(g,new T.PointsMaterial({color:0xdce8ff,size:2.2,sizeAttenuation:false,fog:false})));
const m=new T.Mesh(new T.SphereGeometry(26,24,16),new T.MeshBasicMaterial({color:0xfff2cf,fog:false}));m.position.set(-420,380,-520);scene.add(m);}
const cl=[];const plane=new T.Plane(new T.Vector3(0,0,-1),-1.7);
function M(c){const m=new T.MeshStandardMaterial(c);m.side=T.DoubleSide;cl.push(m);return m;}
const wood=woodTex([138,90,50],9,3),woodD=woodTex([92,58,32],8,5),deckT=woodTex([176,128,78],14,9);deckT.repeat.set(1,1);
// ---- hull
const nx=96,nt=22,x0=2.5,x1=72.0;const pos=[],col=[],uv=[],idx=[];
const cG=new T.Color(1,.78,.32),cD=new T.Color(.28,.16,.1),cT=new T.Color(.30,.17,.12),cW=new T.Color(1,.93,.85),cW2=new T.Color(.82,.72,.62);
for(let i=0;i<=nx;i++){const x=x0+(x1-x0)*i/nx;for(let k=0;k<=2*nt;k++){let side,t;if(k<=nt){side=-1;t=1-k/nt;}else{side=1;t=(k-nt)/nt;}
const p=surf(x,t,side);pos.push(p.x,p.y,p.z);const c=p.y<3.9?cT:(t>.95?cG:(t>.88?cD:(Math.floor(p.y*1.2)%2?cW:cW2)));col.push(c.r,c.g,c.b);uv.push(x/9,(k/(2*nt))*5);}}
const R=2*nt+1;for(let i=0;i<nx;i++)for(let k=0;k<2*nt;k++){const a=i*R+k,b=a+1,c=a+R,d=c+1;idx.push(a,b,c,b,d,c);}
// transom
const base=pos.length/3;for(let k=0;k<=2*nt;k++){const i=k;pos.push(pos[i*3],pos[i*3+1],pos[i*3+2]);col.push(.25,.15,.09);uv.push(0,0);}
const hg=new T.BufferGeometry();hg.setAttribute('position',new T.Float32BufferAttribute(pos,3));hg.setAttribute('color',new T.Float32BufferAttribute(col,3));hg.setAttribute('uv',new T.Float32BufferAttribute(uv,2));hg.setIndex(idx);hg.computeVertexNormals();
const hullM=M({map:wood,vertexColors:true,roughness:.85,metalness:0});
const hull=new T.Mesh(hg,hullM);hull.castShadow=true;hull.receiveShadow=true;scene.add(hull);
// transom plate
{const g=new T.BufferGeometry();const p=[];const ix=[];for(let k=0;k<=nt;k++){const t=k/nt;const L=surf(x0,t,-1),Rr=surf(x0,t,1);p.push(L.x,L.y,L.z,Rr.x,Rr.y,Rr.z);}
for(let k=0;k<nt;k++){const a=k*2;ix.push(a,a+1,a+2,a+1,a+3,a+2);}g.setAttribute('position',new T.Float32BufferAttribute(p,3));g.setIndex(ix);g.computeVertexNormals();scene.add(new T.Mesh(g,M({color:0x5a3a22,roughness:.9})));}
// ---- deck surface
{const ns=60,nc=10;const p=[],u=[],ix=[];for(let i=0;i<=ns;i++){const x=x0+(x1-x0)*i/ns;for(let j=0;j<=nc;j++){const z=(-1+2*j/nc)*bw(x);p.push(x,deck(x)-.04,z);u.push(x/6,j/nc*3);}}
for(let i=0;i<ns;i++)for(let j=0;j<nc;j++){const a=i*(nc+1)+j,b=a+1,c=a+nc+1,d=c+1;ix.push(a,c,b,b,c,d);}
const g=new T.BufferGeometry();g.setAttribute('position',new T.Float32BufferAttribute(p,3));g.setAttribute('uv',new T.Float32BufferAttribute(u,2));g.setIndex(ix);g.computeVertexNormals();{const dm_=new T.Mesh(g,M({map:deckT,roughness:.9}));dm_.receiveShadow=true;scene.add(dm_);}}
// ---- bulwark + cap rail
{const lan=new T.InstancedMesh(new T.SphereGeometry(.3,10,8),new T.MeshBasicMaterial({color:0xf2c14e}),40);let ln=0;const dm=new T.Object3D();
const bT=woodTex([120,76,42],4,8);
for(const side of[-1,1]){const p=[],u=[],ix=[];const xs=[];for(let x=4;x<=71;x+=1)xs.push(x);
xs.forEach((x,i)=>{const w=Math.max(bw(x)-.18,0);p.push(x,deck(x),side*w,x,deck(x)+1.0,side*w);u.push(x/5,0,x/5,1);});
for(let i=0;i<xs.length-1;i++){const a_=i*2;ix.push(a_,a_+2,a_+1,a_+1,a_+2,a_+3);}
const g=new T.BufferGeometry();g.setAttribute('position',new T.Float32BufferAttribute(p,3));g.setAttribute('uv',new T.Float32BufferAttribute(u,2));g.setIndex(ix);g.computeVertexNormals();scene.add(new T.Mesh(g,M({map:bT,roughness:.8})));
const pts=xs.map(x=>new T.Vector3(x,deck(x)+1.02,side*Math.max(bw(x)-.18,0)));
scene.add(new T.Mesh(new T.TubeGeometry(new T.CatmullRomCurve3(pts),120,.11,6,false),M({color:0xf2c14e,roughness:.5})));
for(let x=6;x<=70&&ln<40;x+=6){const w=Math.max(bw(x)-.18,0);dm.position.set(x,deck(x)+1.4,side*w);dm.updateMatrix();lan.setMatrixAt(ln++,dm.matrix);}}
lan.count=ln;scene.add(lan);}
// ---- portholes
{const pr=new T.InstancedMesh(new T.CircleGeometry(.42,14),new T.MeshBasicMaterial({color:0xf2c14e,side:T.DoubleSide}),160);let n=0;const q=new T.Quaternion(),m4=new T.Matrix4(),vz=new T.Vector3(0,0,1);
for(const Y of[9.1,5.7])for(let x=8;x<=62;x+=3.6)for(const side of[-1,1]){const k=keel(x),d=deck(x);const t=(Y-k)/(d-k);if(t<=0||t>=1)continue;
const p=surf(x,t,side),px=surf(x+.3,t,side),pt=surf(x,Math.min(t+.03,1),side);const nv=new T.Vector3().crossVectors(px.clone().sub(p),pt.clone().sub(p)).normalize();if(nv.z*side<0)nv.negate();
q.setFromUnitVectors(vz,nv);m4.compose(p.clone().addScaledVector(nv,.06),q,new T.Vector3(1,1,1));pr.setMatrixAt(n++,m4);}
pr.count=n;scene.add(pr);}
// ---- floors (interior)
function hwAt(x,y){const k=keel(x),d=deck(x);return Math.max(bw(x)*shp((y-k)/(d-k))-.4,0);}
function slab(y,color){const inner=[];for(let x=3.2;x<=71;x+=1){const w=hwAt(x,y);if(w>.6)inner.push([x,w]);}const s=new T.Shape();inner.forEach(([x,w],i)=>i?s.lineTo(x,w):s.moveTo(x,w));for(let i=inner.length-1;i>=0;i--)s.lineTo(inner[i][0],-inner[i][1]);const g=new T.ShapeGeometry(s);g.rotateX(Math.PI/2);const m=new T.Mesh(g,M({color,roughness:.9}));m.position.y=y;scene.add(m);return m;}
[1.0,4.2,7.4].forEach(y=>slab(y,0x1c3548));
function box(x,y,z,w,h,d,color,rough,parent){const m=new T.Mesh(new T.BoxGeometry(w,h,d),M({color,roughness:rough||.8}));m.position.set(x,y+h/2,z);(parent||scene).add(m);return m;}
function wallsFor(y,h,xs,color,x1,x2,dmax){box((x1+x2)/2,y,1.5,x2-x1,h,.18,color);box((x1+x2)/2,y,-1.5,x2-x1,h,.18,color);
for(const x of xs)for(const s of[-1,1]){const w=Math.min(dmax,hwAt(x,y+h/2));if(w<=1.9)continue;box(x,y,s*(1.5+w)/2,.16,h,w-1.5,color);}}
wallsFor(7.4,3.5,[4,14,23,32,41.5,51],0x5aa7d8,3,70,8.2);
wallsFor(4.2,3.1,[4,14,23,37,51],0xd8b878,3,70,7.0);
// F2 meeting tables (8 rooms), F3 desks (6 offices)
for(const s of[-1,1]){for(const [a,b] of[[4,14],[23,32],[32,41.5],[41.5,51]])box((a+b)/2,7.5,s*4,(b-a)-3.6,.75,1.4,0xf1e6cf);
for(const [a,b] of[[4,14],[23,37],[37,51]]){const nd=Math.max(2,Math.floor((b-a)/2.2));for(let k=0;k<nd;k++){const xx=a+(b-a)*(k+.5)/nd;if(hwAt(xx,4.5)>5.8)box(xx,4.3,s*6.1,1.4,.75,.75,0xf1e6cf);}}}
// F4 coworking (50 seats)
for(const yy of[-2.2,2.2])for(let k=0;k<8;k++)box(23.9+k*1.4,1.1,yy,1.2,.75,.7,0xf1e6cf);
for(const yy of[-1.7,1.7])box(11.6,1.1,yy,3.6,.75,1,0xf1e6cf);
box(39.8,1.1,-3.95,7.6,.95,.9,0x8a5a32);for(const xx of[38.2,41.8]){const t=new T.Mesh(new T.CylinderGeometry(.55,.55,.8,14),M({color:0xf1e6cf}));t.position.set(xx,1.5,1.8);scene.add(t);}
for(const yy of[-3,3])box(47,1.1,yy,4,.6,1,0x6fbf8e);
for(const x of[37])for(const s of[-1,1]){const c=new T.Mesh(new T.CylinderGeometry(.28,.28,3.2,8),M({color:0xb9cad6}));c.position.set(x,2.6,s*3.8);scene.add(c);}
// lift shaft + stair cores (A: x14-19, B: x51-56; lift x19.5-22.5)
{const m=new T.Mesh(new T.BoxGeometry(3,14.2,2.6),M({color:0xf2c14e,transparent:true,opacity:.22,roughness:.4}));m.position.set(21,8.1,2.9);scene.add(m);}
for(const [xa,xb] of[[14,19],[51,56]]){for(let k=0;k<14;k++){box(xa+(xb-xa)*k/14+.2,1.0+k*.22,0,(xb-xa)/14,.14,2.6,0xb9cad6);}}
// ---- cabin
const cab=new T.Group();scene.add(cab);
const y0=11.05;
const cabM=M({map:wood,color:0xd8c0a0,roughness:.85});
const cb=new T.Mesh(new T.BoxGeometry(27,4.2,14),cabM);cb.position.set(27.5,y0+2.1,0);cb.castShadow=true;cab.add(cb);
// window texture with frame + mullions
const winT=canvasTex(128,96,(g,w,h)=>{g.fillStyle='#3a2414';g.fillRect(0,0,w,h);const gr=g.createLinearGradient(0,0,0,h);gr.addColorStop(0,'#ffe29a');gr.addColorStop(1,'#f0a93a');g.fillStyle=gr;g.fillRect(8,8,w/2-12,h-16);g.fillRect(w/2+4,8,w/2-12,h-16);g.fillStyle='#3a2414';g.fillRect(8,h/2-2,w-16,4);});
const glass=new T.MeshBasicMaterial({map:winT,side:T.DoubleSide});cl.push(glass);
function win(w_,h_,x,y,z,ry){const m=new T.Mesh(new T.PlaneGeometry(w_,h_),glass);m.position.set(x,y,z);m.rotation.y=ry||0;cab.add(m);return m;}
for(let i=0;i<8;i++)for(const s of[-1,1])win(2.2,1.7,16.4+i*3.2,y0+2.4,s*7.03);
for(const s of[-1,1])for(const zz of[-3.2,3.2])win(2,1.7,27.5+s*13.53,y0+2.4,zz,Math.PI/2);
// cabin base trim + corner posts
box(27.5,y0,0,27.4,.35,14.4,0x4a2f1b,.8,cab);
for(const sx of[-1,1])for(const sz of[-1,1])box(27.5+sx*13.5,y0,sz*7,.5,4.2,.5,0x4a2f1b,.8,cab);
// shingle roof
const shT=canvasTex(256,256,(g,w,h)=>{const r=rngf(21);g.fillStyle='#2a170a';g.fillRect(0,0,w,h);for(let row=0;row<8;row++){const off=(row%2)*16;for(let x=-32;x<w+32;x+=32){const dv=(r()-.5)*40;g.fillStyle=`rgb(${150+dv},${86+dv*.6},${52+dv*.4})`;g.beginPath();const x0_=x+off,y_=row*32;g.moveTo(x0_+1,y_);g.lineTo(x0_+31,y_);g.lineTo(x0_+31,y_+22);g.quadraticCurveTo(x0_+16,y_+38,x0_+1,y_+22);g.closePath();g.fill();g.strokeStyle='rgba(20,10,4,.7)';g.stroke();}}},[1.2,1.2]);
const roofM=M({map:shT,color:0xffffff,roughness:.75});
const roof=new T.Mesh(frustum(30,17.4,23.6,10,3.6),roofM);roof.position.set(27.5,y0+4.2,0);roof.castShadow=true;cab.add(roof);
// eaves trim
for(const sz of[-1,1])box(27.5,y0+4.2,sz*8.7,30,.25,.3,0xf2c14e,.5,cab);
const cup=new T.Mesh(new T.BoxGeometry(4,1.8,4),cabM);cup.position.set(27.5,y0+4.2+3.6+.9+.3,0);cab.add(cup);
const cr=new T.Mesh(frustum(4.8,4.8,.4,.4,1.5),roofM);cr.position.set(27.5,y0+4.2+3.6+.3+1.8,0);cab.add(cr);
for(const s of[-1,1]){win(1.4,1,27.5,y0+4.2+3.6+1.2,s*2.02);win(1.4,1,27.5+s*2.02,y0+4.2+3.6+1.2,0,Math.PI/2);}
const pole=new T.Mesh(new T.CylinderGeometry(.06,.06,3,6),M({color:0xc9a56a}));pole.position.set(27.5,y0+4.2+3.6+.3+1.8+2.3,0);cab.add(pole);
const orb=new T.Mesh(new T.SphereGeometry(.16,10,8),new T.MeshBasicMaterial({color:0xf2c14e}));orb.position.set(27.5,y0+4.2+3.6+.3+1.8+3.85,0);cab.add(orb);
const flagG=new T.PlaneGeometry(1.9,1.05,10,1);const flag=new T.Mesh(flagG,new T.MeshBasicMaterial({color:0xf2c14e,side:T.DoubleSide}));flag.position.set(28.5,y0+4.2+3.6+.3+1.8+3.3,0);cab.add(flag);
const chim=new T.Mesh(new T.BoxGeometry(.9,2,.9),M({color:0x4a2f1b}));chim.position.set(19.5,y0+4.2+3.6-.4,3);cab.add(chim);
// hall interior: 4 halls x 24 seats
{const im=new T.InstancedMesh(new T.BoxGeometry(.5,.5,.5),M({color:0xf1e6cf,roughness:.9}),110);let n=0;const o=new T.Object3D();for(const s of[-1,1])for(const a of[23,32])for(let r=0;r<4;r++)for(let k=0;k<6;k++){o.position.set(a+.9+k*1.35,y0+.4,s*(3.5+r*.9));o.updateMatrix();im.setMatrixAt(n++,o.matrix);}im.count=n;scene.add(im);}
for(const s of[-1,1])for(const a of[27.5,36.5])box(a,y0+1.1,s*6.85,3.6,1.4,.12,0x4e9fd8,.4);
for(const s of[-1,1])box(32,y0,s*1.5,18,3.6,.18,0xf2c14e);
for(const x of[23,32,41])for(const s of[-1,1])box(x,y0,s*4.25,.16,3.6,5.5,0xf2c14e);
{const m=new T.Mesh(new T.PlaneGeometry(27,14),M({color:0x2a4a62,roughness:.9}));m.rotation.x=-Math.PI/2;m.position.set(27.5,y0+.02,0);scene.add(m);}
// deck details: hatches, bollards, lifebuoys, benches, planters
function bollard(x,z){const m=new T.Mesh(new T.CylinderGeometry(.22,.28,.7,10),M({color:0x2b1a0e,roughness:.6}));m.position.set(x,deck(x)+.35,z);scene.add(m);}
for(const x of[8,60,66])for(const s of[-1,1])bollard(x,s*(bw(x)-1.2));
for(const x of[6,9.5])box(x,deck(x),0,2.2,.5,1.8,0x6b4326);
for(const x of[47,52,57,62])for(const s of[-1,1]){const w=bw(x)-2.2;if(w>1.5)box(x,deck(x),s*w,1.8,.55,.6,0x8a5a32);}
for(const x of[45,49])box(x,deck(x),0,1.2,.7,1.2,0x2f6b3f,.9);
const buoyG=new T.TorusGeometry(.55,.16,8,18);const buoyM=M({color:0xe8e0d0,roughness:.6});
for(const [x,z] of[[16,7.1],[39,7.1],[16,-7.1],[39,-7.1]]){const b=new T.Mesh(buoyG,buoyM);b.position.set(x,y0+1.6,z>0?z+.12:z-.12);cab.add(b);}
// lantern posts bow & stern
for(const x of[4.5,66]){const p=new T.Mesh(new T.CylinderGeometry(.08,.08,3,6),M({color:0x4a2f1b}));p.position.set(x,deck(x)+1.5,0);scene.add(p);const l=new T.Mesh(new T.SphereGeometry(.5,10,8),new T.MeshBasicMaterial({color:0xf2c14e}));l.position.set(x,deck(x)+3.2,0);scene.add(l);}
// rudder
{const r=new T.Mesh(new T.BoxGeometry(.35,7,1.6),M({color:0x5a3a22}));r.position.set(1.2,3.6,0);r.rotation.z=.06;scene.add(r);const st=new T.Mesh(new T.CylinderGeometry(.12,.12,6,6),M({color:0x4a2f1b}));st.position.set(1.2,9.5,0);scene.add(st);}
// bow prow curl
{const pts=[new T.Vector3(71.2,deck(71.2),0),new T.Vector3(72.3,deck(71.2)+1.8,0),new T.Vector3(73.2,deck(71.2)+3,0),new T.Vector3(72.6,deck(71.2)+3.7,0),new T.Vector3(72,deck(71.2)+3.1,0)];scene.add(new T.Mesh(new T.TubeGeometry(new T.CatmullRomCurve3(pts),24,.24,6),M({color:0x8a5a32})));}
// pier + gangway (starboard side)
{const pz=14.6;box(45,4.4,pz,30,.35,3.6,0x6b4326,.9);for(let i=0;i<=6;i++){for(const dz of[-1.6,1.6]){const p=new T.Mesh(new T.CylinderGeometry(.26,.28,3,8),M({color:0x3a2414}));p.position.set(31+i*5,3.2,pz+dz);scene.add(p);}}
const A=new T.Vector3(46,deck(46)+.02,bw(46)-.4),B=new T.Vector3(46,4.78,pz-1.7);const dir=B.clone().sub(A);const L=dir.length();
const gp=new T.Mesh(new T.BoxGeometry(1.5,.14,L),M({color:0xc9a56a,roughness:.7}));gp.position.copy(A.clone().add(B).multiplyScalar(.5));gp.quaternion.setFromUnitVectors(new T.Vector3(0,0,1),dir.normalize());scene.add(gp);
for(const dx of[-.8,.8]){const r=new T.Mesh(new T.BoxGeometry(.06,.9,L),M({color:0xf2c14e}));r.position.copy(gp.position).add(new T.Vector3(dx,.5,0));r.quaternion.copy(gp.quaternion);scene.add(r);}}
// ---- sky dome
{const g=new T.SphereGeometry(1100,32,20);const c=[];const p=g.attributes.position;const top=new T.Color(0x040a16),hor=new T.Color(0x214a68),mid=new T.Color(0x0b1b30);for(let i=0;i<p.count;i++){const y=p.getY(i)/1100;const col=y<0?hor.clone():(y<.25?hor.clone().lerp(mid,y/.25):mid.clone().lerp(top,Math.min((y-.25)/.6,1)));c.push(col.r,col.g,col.b);}g.setAttribute('color',new T.Float32BufferAttribute(c,3));scene.add(new T.Mesh(g,new T.MeshBasicMaterial({vertexColors:true,side:T.BackSide,fog:false,depthWrite:false})));}
// ---- foam ring at waterline
{const p=[],c=[],ix=[];const xs=[];for(let x=3;x<=71;x+=1)xs.push(x);
for(const side of[-1,1]){const base=p.length/3;xs.forEach((x,i)=>{const k=keel(x),d=deck(x);const w=bw(x)*shp((3.9-k)/(d-k));const wn=Math.max(w,0);p.push(x,3.93,side*wn,x,3.93,side*(wn+1.3));c.push(1,1,1,.5,1,1,1,0);});
for(let i=0;i<xs.length-1;i++){const a_=base+i*2;ix.push(a_,a_+2,a_+1,a_+1,a_+2,a_+3);}}
const g=new T.BufferGeometry();g.setAttribute('position',new T.Float32BufferAttribute(p,3));g.setAttribute('color',new T.Float32BufferAttribute(c,4));g.setIndex(ix);scene.add(new T.Mesh(g,new T.MeshBasicMaterial({vertexColors:true,transparent:true,depthWrite:false,side:T.DoubleSide,fog:false})));}
// ---- sea
const seaG=new T.PlaneGeometry(900,900,110,110);seaG.rotateX(-Math.PI/2);const sp=seaG.attributes.position;const sea=new T.Mesh(seaG,M({color:0x1a6688,roughness:.7,metalness:0,transparent:true,opacity:.86,flatShading:true}));cl.pop();sea.position.set(36,3.9,0);scene.add(sea);
// ---- camera orbit
const target=new T.Vector3(36,7,0);const st={az:-.62,pol:1.18,rad:84,vaz:0,vpol:0,auto:true,idle:0};const goal={az:null,pol:null,rad:null};
function place(){const sp_=Math.sin(st.pol);cam.position.set(target.x+st.rad*sp_*Math.sin(st.az),target.y+st.rad*Math.cos(st.pol),target.z+st.rad*sp_*Math.cos(st.az));cam.lookAt(target);}
place();
const el=renderer.domElement;const ptrs=new Map();let pd=0;
el.addEventListener('pointerdown',e=>{el.setPointerCapture(e.pointerId);ptrs.set(e.pointerId,[e.clientX,e.clientY]);el.style.cursor='grabbing';st.vaz=st.vpol=0;st.idle=0;goal.az=null;if(ptrs.size===2){const a=[...ptrs.values()];pd=Math.hypot(a[0][0]-a[1][0],a[0][1]-a[1][1]);}});
el.addEventListener('pointermove',e=>{if(!ptrs.has(e.pointerId))return;const o=ptrs.get(e.pointerId);const dx=e.clientX-o[0],dy=e.clientY-o[1];ptrs.set(e.pointerId,[e.clientX,e.clientY]);
if(ptrs.size===1){st.az-=dx*.0052;st.pol=Math.min(Math.max(st.pol-dy*.0052,.12),1.52);st.vaz=-dx*.0052;st.vpol=-dy*.0052;st.idle=0;}
else if(ptrs.size===2){const a=[...ptrs.values()];const d=Math.hypot(a[0][0]-a[1][0],a[0][1]-a[1][1]);st.rad=Math.min(Math.max(st.rad*(pd/d),30),320);pd=d;}});
const up=e=>{ptrs.delete(e.pointerId);el.style.cursor='grab';};el.addEventListener('pointerup',up);el.addEventListener('pointercancel',up);
el.addEventListener('wheel',e=>{e.preventDefault();st.rad=Math.min(Math.max(st.rad*Math.exp(e.deltaY*.0012),30),420);st.idle=0;},{passive:false});
let rk=1;function size(){const w=W(),h=H();const nk=w/h<1?1.55:(w/h<1.3?1.25:1);if(nk!==rk){st.rad*=nk/rk;if(goal.az!==null)goal.rad*=nk/rk;rk=nk;}renderer.setSize(w,h,false);cam.aspect=w/h;cam.updateProjectionMatrix();}
new ResizeObserver(size).observe(host);size();
let running=false,last=0,tm=0;
function frame(now){if(!running)return;requestAnimationFrame(frame);const dt=Math.min((now-last)/1000||.016,.05);last=now;tm+=dt;
if(!ptrs.size){if(goal.az!==null){const k=1-Math.pow(.0009,dt);let da=goal.az-st.az;da=Math.atan2(Math.sin(da),Math.cos(da));st.az+=da*k;st.pol+=(goal.pol-st.pol)*k;st.rad+=(goal.rad-st.rad)*k;if(Math.abs(da)<.003&&Math.abs(goal.pol-st.pol)<.003)goal.az=null;}
else{st.az+=st.vaz;st.pol=Math.min(Math.max(st.pol+st.vpol,.12),1.52);st.vaz*=.93;st.vpol*=.93;if(Math.abs(st.vaz)<1e-4)st.vaz=0;if(Math.abs(st.vpol)<1e-4)st.vpol=0;
if(st.auto){st.idle+=dt;if(st.idle>1.2&&!st.vaz)st.az+=dt*.12;}}}
place();
// sea waves
const ar=sp.array;for(let i=0;i<sp.count;i++){const x=ar[i*3],z=ar[i*3+2];ar[i*3+1]=Math.sin(x*.045+tm*1.2)*.28+Math.sin(z*.06+tm*.9)*.22+Math.sin((x+z)*.11+tm*1.7)*.09;}sp.needsUpdate=true;seaG.computeVertexNormals();
// flag
const fp=flagG.attributes.position;for(let i=0;i<fp.count;i++){const x=fp.getX(i);fp.setZ(i,Math.sin(x*3-tm*6)*.12*(x+.9)/1.8);}fp.needsUpdate=true;
warm.intensity=260+Math.sin(tm*7)*14;
renderer.render(scene,cam);}
const api={
start(){if(running)return;running=true;last=performance.now();requestAnimationFrame(frame);},
stop(){running=false;},
setAuto(b){st.auto=!!b;st.idle=0;},
getAuto(){return st.auto;},
setCut(b){const arr=b?[plane]:[];cl.forEach(m=>{m.clippingPlanes=arr;m.needsUpdate=true;});sea.material.opacity=b?.5:.86;renderer.toneMappingExposure=b?1.55:1.25;if(b){goal.az=.35;goal.pol=1.05;goal.rad=94*rk;st.auto=false;}},
view(n){const v={yan:[0,1.45,92],ust:[0,.16,100],burun:[Math.PI/2,1.4,86],arxa:[-Math.PI/2,1.4,86],perspektiv:[-.62,1.18,84]}[n]||[0,1.4,120];goal.az=v[0];goal.pol=v[1];goal.rad=v[2]*rk;st.vaz=st.vpol=0;},
reset(){api.view('perspektiv');}
};
return api;}
window.ArkShip3D={init};
})();
