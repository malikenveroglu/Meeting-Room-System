/* Dalğaları yoxla: Nuhun gəmisi oyunu. Tam kodla çəkilir, əlavə kitabxana yoxdur. */
(function () {
  'use strict';
  var cv = document.getElementById('wvCanvas'), ctx = cv.getContext('2d');
  var W = 960, H = 540, Y0 = 402, SX = 270;
  var dpr = Math.min(2, window.devicePixelRatio || 1);
  function fit() {
    var r = cv.getBoundingClientRect();
    cv.width = Math.round(r.width * dpr); cv.height = Math.round(r.height * dpr);
  }
  fit(); window.addEventListener('resize', fit);
  if (window.ResizeObserver) new ResizeObserver(fit).observe(cv);

  var reduce = window.matchMedia && matchMedia('(prefers-reduced-motion: reduce)').matches;
  var ovStart = document.getElementById('wvStart'), ovOver = document.getElementById('wvOver');
  var best = 0;
  try { best = +localStorage.getItem('nuh-best') || 0; } catch (e) {}

  /* ---------- helpers ---------- */
  function rnd(a, b) { return a + Math.random() * (b - a); }
  function clamp(v, a, b) { return v < a ? a : v > b ? b : v; }
  function lerp(a, b, k) { return a + (b - a) * k; }

  /* ---------- state ---------- */
  var S = {
    mode: 'ready', t: 0, scroll: 0, speed: 150, elapsed: 0, dist: 0,
    a: 0, vy: 0, held: false, coyote: 0, buffer: 0, angle: 0, airT: 0,
    hazards: [], nextX: 0, shake: 0, flash: 0, bolt: null, nextBolt: 5,
    parts: [], rain: [], stars: [], clouds: [], crashT: 0, hair: 0
  };
  var G = 1700, V0 = 780, GH = 1300;

  function reset(keepReady) {
    S.t = S.t || 0; S.scroll = 0; S.speed = keepReady ? 150 : 250; S.elapsed = 0; S.dist = 0;
    S.a = 0; S.vy = 0; S.held = false; S.coyote = 0; S.buffer = 0; S.airT = 0;
    S.hazards = []; S.nextX = SX + 950; S.shake = 0; S.crashT = 0; S.parts = [];
  }
  for (var i = 0; i < 90; i++) S.stars.push({ x: Math.random() * W, y: Math.random() * 230, r: rnd(.4, 1.5), p: Math.random() * 6 });
  for (i = 0; i < 6; i++) S.clouds.push({ x: Math.random() * W * 1.4, y: rnd(30, 150), w: rnd(220, 420), s: rnd(6, 14), a: rnd(.35, .6) });
  for (i = 0; i < 140; i++) S.rain.push({ x: Math.random() * W, y: Math.random() * H, l: rnd(10, 22), v: rnd(620, 900) });
  reset(true);

  /* ---------- waves ---------- */
  function gentle(x, t) {
    return 9 * Math.sin(x * 0.011 + t * 1.5) + 5 * Math.sin(x * 0.023 - t * 1.05) + 2.5 * Math.sin(x * 0.05 + t * 2.3);
  }
  function bell(h, x) {
    var u = (x - h.x) / h.w;
    if (u < -0.55 || u > 1) return 0;
    var k = u < 0 ? (u / 0.55 + 1) : (1 - u);
    return h.h * (0.5 - 0.5 * Math.cos(Math.PI * k));
  }
  function hazH(x) {
    var m = 0;
    for (var i = 0; i < S.hazards.length; i++) { var v = bell(S.hazards[i], x); if (v > m) m = v; }
    return m;
  }
  function airtime() { return 2 * V0 / G; }

  function spawn() {
    var el = S.elapsed, sp = S.speed;
    var h = 72 + rnd(0, 34) + Math.min(24, el * 0.5);
    var w = 62 + rnd(0, 24) + Math.min(18, el * 0.3);
    S.hazards.push({ x: S.nextX, w: w, h: h, foam: Math.random() * 6 });
    var minMul = Math.max(1.12, 1.55 - el * 0.01);
    S.nextX += sp * rnd(minMul, minMul + 0.7) + w * 2.4;
  }

  /* ---------- input ---------- */
  function press() {
    if (S.mode === 'ready') { startGame(); }
    else if (S.mode === 'over') { startGame(); return; }
    if (S.mode !== 'play') return;
    S.held = true; S.buffer = 0.12;
  }
  function release() {
    S.held = false;
    if (S.vy < -V0 * 0.45 && S.mode === 'play') S.vy = -V0 * 0.45;
  }
  function typing(el) {
    if (!el) return false;
    var tag = el.tagName;
    return tag === 'INPUT' || tag === 'TEXTAREA' || tag === 'SELECT' || tag === 'BUTTON' || tag === 'A' || el.isContentEditable;
  }
  function isJumpKey(e) { return e.code === 'Space' || e.code === 'ArrowUp' || e.code === 'KeyW'; }
  window.addEventListener('keydown', function (e) {
    if (e.ctrlKey || e.metaKey || e.altKey) return;
    if (isJumpKey(e)) {
      if (typing(e.target)) return;
      e.preventDefault(); if (!e.repeat) press();
    } else if (e.code === 'KeyF' && !typing(e.target)) {
      toggleFs();
    } else if (e.code === 'Escape' && stage.classList.contains('is-pfs')) {
      setPseudoFs(false);
    }
  });
  window.addEventListener('keyup', function (e) {
    if (isJumpKey(e)) release();
  });
  var stage = document.getElementById('wvStage');
  stage.addEventListener('pointerdown', function (e) { if (e.target.closest('button')) return; e.preventDefault(); press(); });
  window.addEventListener('pointerup', release);
  document.getElementById('wvBtnStart').addEventListener('click', function () { if (S.mode === 'ready') startGame(); });
  document.getElementById('wvBtnAgain').addEventListener('click', function () { startGame(); });
  

  /* ---------- tam ekran ---------- */
  var fsBtn = document.getElementById('wvFs');
  function fsEl() { return document.fullscreenElement || document.webkitFullscreenElement || null; }
  function isFs() { return fsEl() === stage || stage.classList.contains('is-pfs'); }
  function syncFsUi() {
    var on = isFs();
    if (fsBtn) {
      fsBtn.setAttribute('aria-pressed', on ? 'true' : 'false');
      fsBtn.setAttribute('aria-label', on ? 'Tam ekrandan çıx' : 'Tam ekran');
      fsBtn.title = on ? 'Tam ekrandan çıx (F)' : 'Tam ekran (F)';
      fsBtn.classList.toggle('is-on', on);
    }
    setTimeout(fit, 60);
  }
  function setPseudoFs(on) {
    stage.classList.toggle('is-pfs', on);
    document.documentElement.classList.toggle('wv-lock', on);
    syncFsUi();
  }
  function toggleFs() {
    if (isFs()) {
      if (stage.classList.contains('is-pfs')) setPseudoFs(false);
      else (document.exitFullscreen || document.webkitExitFullscreen).call(document);
      return;
    }
    var req = stage.requestFullscreen || stage.webkitRequestFullscreen;
    if (!req) { setPseudoFs(true); return; }
    var p;
    try { p = req.call(stage); } catch (e) { setPseudoFs(true); return; }
    if (p && p.then) {
      p.then(function () {
        try { if (screen.orientation && screen.orientation.lock) screen.orientation.lock('landscape').catch(function () {}); } catch (e) {}
      }).catch(function () { setPseudoFs(true); });
    }
  }
  if (fsBtn) fsBtn.addEventListener('click', function (e) { e.stopPropagation(); toggleFs(); fsBtn.blur(); });
  document.addEventListener('fullscreenchange', syncFsUi);
  document.addEventListener('webkitfullscreenchange', syncFsUi);
  stage.addEventListener('dblclick', function (e) { if (!e.target.closest('button')) toggleFs(); });

  function startGame() {
    reset(false);
    S.mode = 'play';
    ovStart.hidden = true; ovOver.hidden = true;
  }
  function crash() {
    S.mode = 'crash'; S.crashT = 0; S.shake = 14; S.flash = Math.max(S.flash, reduce ? 0.15 : 0.5);
    splash(SX + 20, Y0 - gentle(S.scroll + SX, S.t) - S.a + 10, 40, 520);
  }
  function finish() {
    S.mode = 'over';
    var d = Math.floor(S.dist / 40);
    if (d > best) { best = d; try { localStorage.setItem('nuh-best', String(d)); } catch (e) {} }
    document.getElementById('wvDist').textContent = d;
    document.getElementById('wvBest').textContent = best;
    ovOver.hidden = false;
  }

  /* ---------- particles ---------- */
  function splash(x, y, n, power) {
    for (var i = 0; i < n; i++) {
      var an = -Math.PI / 2 + rnd(-1.1, 1.1), sp = rnd(.25, 1) * power;
      S.parts.push({ x: x + rnd(-14, 14), y: y, vx: Math.cos(an) * sp * 0.6 - S.speed * 0.25, vy: Math.sin(an) * sp, life: rnd(.5, 1.1), max: 1, r: rnd(1.2, 3.4), g: 1500, k: 'drop' });
    }
  }

  /* ---------- update ---------- */
  function update(dt) {
    S.t += dt;
    S.hair += dt;
    var playing = S.mode === 'play';
    if (playing) {
      S.elapsed += dt;
      S.speed = Math.min(760, 250 + S.elapsed * 8.5);
    } else if (S.mode === 'ready') {
      S.speed = 150;
    } else if (S.mode === 'crash') {
      S.speed = Math.max(0, S.speed - 900 * dt);
      S.crashT += dt;
      if (S.crashT > 1.5) finish();
    } else if (S.mode === 'over') {
      S.speed = lerp(S.speed, 60, dt * 2);
    }
    S.scroll += S.speed * dt;
    if (playing || S.mode === 'crash') S.dist += S.speed * dt;

    /* hazards */
    if (playing) {
      while (S.nextX < S.scroll + W + 400) spawn();
      if (S.hazards.length && S.hazards[0].x + S.hazards[0].w < S.scroll - 200) S.hazards.shift();
    }

    /* ship vertical */
    if (playing) {
      var onWater = S.a <= 0.01 && S.vy >= 0;
      if (onWater) S.coyote = 0.09; else S.coyote -= dt;
      S.buffer -= dt;
      if (S.buffer > 0 && S.coyote > 0) {
        S.vy = -V0; S.a = 0.02; S.coyote = 0; S.buffer = 0;
        splash(SX - 10, Y0 - gentle(S.scroll + SX, S.t), 12, 330);
      }
      if (S.a > 0 || S.vy < 0) {
        var g = (S.held && S.vy < 0) ? GH : G;
        S.vy += g * dt;
        S.a -= S.vy * dt;
        S.airT += dt;
        if (S.a <= 0) {
          var impact = S.vy;
          S.a = 0; S.vy = 0; S.airT = 0;
          splash(SX + 10, Y0 - gentle(S.scroll + SX, S.t), 18, clamp(impact * 0.5, 200, 420));
          S.shake = Math.max(S.shake, clamp(impact / 120, 1, 6));
        }
      }
      /* collision */
      var wx = S.scroll + SX, m = 0, dxs = [-50, -20, 10, 40, 68];
      for (var i = 0; i < dxs.length; i++) m = Math.max(m, hazH(wx + dxs[i]));
      if (m > S.a + 26) crash();
    } else if (S.mode === 'crash') {
      S.vy += 1100 * dt; S.a -= S.vy * dt * 0.28;
    } else if (S.mode === 'over') {
      S.a = lerp(S.a, -40, dt * 2);
    }

    /* ship angle */
    var wx2 = S.scroll + SX;
    var slope = -(gentle(wx2 + 34, S.t) - gentle(wx2 - 34, S.t)) / 68;
    var target = Math.atan(slope) * 0.9;
    if (S.a > 2) target += clamp(S.vy * 0.00033, -0.28, 0.32);
    if (S.mode === 'crash' || S.mode === 'over') target = Math.min(1.1, S.crashT * 0.9) * (S.mode === 'over' ? 1 : 1);
    S.angle = lerp(S.angle, target, 1 - Math.pow(0.0004, dt));

    /* wake + crest spray */
    if (S.mode !== 'over' && S.a < 14 && Math.random() < dt * 60) {
      var wy = Y0 - gentle(S.scroll + SX - 60, S.t) + 4 - Math.max(0, S.a);
      S.parts.push({ x: SX - 70, y: wy, vx: -S.speed * 0.55 - rnd(0, 40), vy: rnd(-70, -10), life: rnd(.4, .9), max: 1, r: rnd(1.6, 3.4), g: 260, k: 'foam' });
    }
    for (var h = 0; h < S.hazards.length; h++) {
      var hz = S.hazards[h], sx = hz.x - S.scroll;
      if (sx > -200 && sx < W + 100 && Math.random() < dt * 40) {
        var px = sx + rnd(-30, 14), py = Y0 - gentle(hz.x + (px - sx), S.t) - hazH(px + S.scroll);
        S.parts.push({ x: px, y: py, vx: -rnd(40, 160), vy: rnd(-130, -20), life: rnd(.35, .8), max: 1, r: rnd(1, 2.6), g: 520, k: 'drop' });
      }
    }
    for (var p = S.parts.length - 1; p >= 0; p--) {
      var q = S.parts[p];
      q.life -= dt; if (q.life <= 0) { S.parts.splice(p, 1); continue; }
      q.vy += q.g * dt; q.x += q.vx * dt; q.y += q.vy * dt;
      q.x -= S.speed * dt * (q.k === 'foam' ? 0.35 : 0.12);
    }

    /* ambience */
    for (var r = 0; r < S.rain.length; r++) {
      var d = S.rain[r];
      d.y += d.v * dt; d.x -= d.v * 0.28 * dt - S.speed * dt * 0.1;
      if (d.y > H || d.x < -20) { d.y = -20; d.x = rnd(0, W + 120); }
    }
    for (var c = 0; c < S.clouds.length; c++) {
      var cl = S.clouds[c]; cl.x -= cl.s * dt * (1 + S.speed / 400);
      if (cl.x + cl.w < -50) { cl.x = W + 80; cl.y = rnd(30, 150); }
    }
    S.nextBolt -= dt;
    if (S.nextBolt <= 0 && !reduce) {
      S.nextBolt = rnd(6, 13); S.flash = 0.55;
      var bx = rnd(120, W - 120), pts = [[bx, 0]], by = 0;
      while (by < 250) { by += rnd(20, 38); bx += rnd(-26, 26); pts.push([bx, by]); }
      S.bolt = { pts: pts, life: 0.22 };
    }
    S.flash = Math.max(0, S.flash - dt * 1.6);
    if (S.bolt) { S.bolt.life -= dt; if (S.bolt.life <= 0) S.bolt = null; }
    S.shake = Math.max(0, S.shake - dt * 28);
  }

  /* ---------- drawing ---------- */
  var skyG, waterG, deepG;
  function makeGradients() {
    skyG = ctx.createLinearGradient(0, 0, 0, Y0);
    skyG.addColorStop(0, '#08142a'); skyG.addColorStop(.5, '#143458'); skyG.addColorStop(1, '#3b7f98');
    waterG = ctx.createLinearGradient(0, Y0 - 150, 0, H);
    waterG.addColorStop(0, '#2fa6b8'); waterG.addColorStop(.3, '#177095'); waterG.addColorStop(1, '#07213f');
    deepG = ctx.createLinearGradient(0, Y0 - 60, 0, H);
    deepG.addColorStop(0, '#103a58'); deepG.addColorStop(1, '#050f20');
  }

  function drawSky() {
    ctx.fillStyle = skyG; ctx.fillRect(0, 0, W, Y0 + 40);
    /* stars */
    for (var i = 0; i < S.stars.length; i++) {
      var s = S.stars[i], tw = .45 + .55 * Math.sin(S.t * 1.6 + s.p);
      ctx.globalAlpha = tw * .8; ctx.fillStyle = '#e9f1ff';
      ctx.beginPath(); ctx.arc(s.x, s.y, s.r, 0, 6.283); ctx.fill();
    }
    ctx.globalAlpha = 1;
    /* moon */
    var mg = ctx.createRadialGradient(160, 86, 6, 160, 86, 130);
    mg.addColorStop(0, 'rgba(255,240,200,.55)'); mg.addColorStop(1, 'rgba(255,240,200,0)');
    ctx.fillStyle = mg; ctx.fillRect(20, -40, 280, 260);
    ctx.fillStyle = '#f6ecd2'; ctx.beginPath(); ctx.arc(160, 86, 24, 0, 6.283); ctx.fill();
    ctx.fillStyle = 'rgba(190,175,140,.35)';
    ctx.beginPath(); ctx.arc(152, 80, 5, 0, 6.283); ctx.arc(170, 94, 7, 0, 6.283); ctx.arc(166, 74, 3, 0, 6.283); ctx.fill();
    /* Ararat silhouette, slow parallax */
    var off = -((S.scroll * 0.03) % (W * 1.6));
    for (var k = 0; k < 2; k++) {
      var bx = off + k * W * 1.6 + 540;
      ctx.fillStyle = '#0d2540';
      ctx.beginPath(); ctx.moveTo(bx - 380, Y0 - 6);
      ctx.lineTo(bx - 210, Y0 - 70); ctx.lineTo(bx - 120, Y0 - 96); ctx.lineTo(bx - 60, Y0 - 150);
      ctx.lineTo(bx, Y0 - 176); ctx.lineTo(bx + 60, Y0 - 140); ctx.lineTo(bx + 150, Y0 - 98);
      ctx.lineTo(bx + 230, Y0 - 112); ctx.lineTo(bx + 330, Y0 - 54); ctx.lineTo(bx + 420, Y0 - 6); ctx.closePath(); ctx.fill();
      ctx.fillStyle = 'rgba(200,222,240,.55)';
      ctx.beginPath(); ctx.moveTo(bx - 60, Y0 - 150); ctx.lineTo(bx, Y0 - 176); ctx.lineTo(bx + 60, Y0 - 140);
      ctx.lineTo(bx + 34, Y0 - 134); ctx.lineTo(bx + 8, Y0 - 148); ctx.lineTo(bx - 22, Y0 - 130); ctx.closePath(); ctx.fill();
    }
    /* clouds */
    for (i = 0; i < S.clouds.length; i++) {
      var c = S.clouds[i], cg = ctx.createRadialGradient(c.x + c.w / 2, c.y, 10, c.x + c.w / 2, c.y, c.w / 1.6);
      cg.addColorStop(0, 'rgba(8,16,30,' + c.a + ')'); cg.addColorStop(1, 'rgba(8,16,30,0)');
      ctx.fillStyle = cg; ctx.fillRect(c.x - 40, c.y - c.w / 3, c.w + 80, c.w * .66);
    }
    /* lightning */
    if (S.bolt) {
      ctx.strokeStyle = 'rgba(235,245,255,' + clamp(S.bolt.life * 5, 0, 1) + ')'; ctx.lineWidth = 2.4; ctx.lineJoin = 'round';
      ctx.shadowColor = '#bcd8ff'; ctx.shadowBlur = 16;
      ctx.beginPath(); S.bolt.pts.forEach(function (p, j) { j ? ctx.lineTo(p[0], p[1]) : ctx.moveTo(p[0], p[1]); }); ctx.stroke();
      ctx.shadowBlur = 0;
    }
  }

  function layer(ampMul, yOff, speedMul, fill, alpha, phase) {
    ctx.beginPath(); ctx.moveTo(0, H);
    for (var x = 0; x <= W; x += 6) {
      var wx = x + S.scroll * speedMul;
      var y = Y0 + yOff - ampMul * (7 * Math.sin(wx * 0.009 + S.t * 1.1 + phase) + 4 * Math.sin(wx * 0.021 - S.t * .8 + phase));
      ctx.lineTo(x, y);
    }
    ctx.lineTo(W, H); ctx.closePath();
    ctx.globalAlpha = alpha; ctx.fillStyle = fill; ctx.fill(); ctx.globalAlpha = 1;
  }

  var ys = new Float32Array(Math.ceil(W / 4) + 2);
  function drawWater() {
    layer(1.1, -34, .28, '#14456a', 1, 0);
    layer(1.0, -18, .5, '#175a82', 1, 2);
    /* main surface */
    var n = 0, x;
    for (x = 0; x <= W + 4; x += 4, n++) {
      var wx = x + S.scroll;
      ys[n] = Y0 - gentle(wx, S.t) - hazH(wx);
    }
    ctx.beginPath(); ctx.moveTo(0, H);
    for (x = 0, n = 0; x <= W + 4; x += 4, n++) ctx.lineTo(x, ys[n]);
    ctx.lineTo(W + 4, H); ctx.closePath();
    ctx.fillStyle = waterG; ctx.fill();

    /* depth bands that follow the surface (they also make the hazards read as volume) */
    for (var b = 1; b <= 4; b++) {
      ctx.beginPath();
      for (x = 0, n = 0; x <= W + 4; x += 4, n++) {
        var yy = ys[n] + b * 20 + 4 * Math.sin((x + S.scroll) * 0.02 + S.t * 2 + b);
        n === 0 ? ctx.moveTo(x, yy) : ctx.lineTo(x, yy);
      }
      ctx.strokeStyle = 'rgba(150,215,230,' + (0.13 - b * 0.02) + ')'; ctx.lineWidth = 2; ctx.stroke();
    }
    /* highlight on the top edge */
    ctx.beginPath();
    for (x = 0, n = 0; x <= W + 4; x += 4, n++) n === 0 ? ctx.moveTo(x, ys[n]) : ctx.lineTo(x, ys[n]);
    ctx.strokeStyle = 'rgba(205,246,252,.7)'; ctx.lineWidth = 2.4; ctx.stroke();

    /* hazard waves: shaded face, foam crest and curling lip */
    for (var i = 0; i < S.hazards.length; i++) {
      var hz = S.hazards[i], sx = hz.x - S.scroll;
      if (sx + hz.w < -40 || sx - hz.w * 0.6 > W + 40) continue;
      var peakY = Y0 - gentle(hz.x, S.t) - hz.h;
      /* darker front face */
      var fg = ctx.createLinearGradient(sx - hz.w * .5, peakY, sx + hz.w * .2, peakY + hz.h);
      fg.addColorStop(0, 'rgba(225,250,255,.42)'); fg.addColorStop(.35, 'rgba(40,150,175,.18)'); fg.addColorStop(1, 'rgba(0,12,34,.4)');
      ctx.beginPath(); ctx.moveTo(sx - hz.w * .55, Y0 - gentle(hz.x - hz.w * .55, S.t));
      for (x = sx - hz.w * .55; x <= sx + hz.w; x += 4) {
        var wxx = x + S.scroll; ctx.lineTo(x, Y0 - gentle(wxx, S.t) - hazH(wxx));
      }
      ctx.lineTo(sx + hz.w, Y0 - gentle(hz.x + hz.w, S.t)); ctx.closePath();
      ctx.fillStyle = fg; ctx.fill();
      /* foam on the upper part of the crest */
      ctx.beginPath(); var started = false;
      for (x = sx - hz.w * .55; x <= sx + hz.w; x += 3) {
        var wy = Y0 - gentle(x + S.scroll, S.t), hy = hazH(x + S.scroll);
        if (hy > hz.h * 0.5) {
          var yv = wy - hy + 2 * Math.sin(x * .3 + S.t * 8 + hz.foam);
          started ? ctx.lineTo(x, yv) : (ctx.moveTo(x, yv), started = true);
        }
      }
      ctx.strokeStyle = 'rgba(255,255,255,.92)'; ctx.lineWidth = 4.5; ctx.lineCap = 'round'; ctx.stroke();
      /* curling lip over the ship side */
      var px = sx - hz.w * 0.06, lipK = 0.55 + 0.1 * Math.sin(S.t * 3 + hz.foam);
      ctx.beginPath();
      ctx.moveTo(px + 12, peakY + 3);
      ctx.quadraticCurveTo(px - 18, peakY - 22 * lipK, px - 46, peakY + 20);
      ctx.strokeStyle = 'rgba(255,255,255,.95)'; ctx.lineWidth = 6; ctx.stroke();
      ctx.beginPath();
      ctx.moveTo(px + 6, peakY + 8);
      ctx.quadraticCurveTo(px - 14, peakY - 8 * lipK, px - 36, peakY + 26);
      ctx.strokeStyle = 'rgba(120,200,225,.55)'; ctx.lineWidth = 7; ctx.stroke();
      for (var f = 0; f < 6; f++) {
        ctx.fillStyle = 'rgba(255,255,255,' + (0.5 + 0.4 * Math.sin(S.t * 6 + f + hz.foam)) + ')';
        ctx.beginPath(); ctx.arc(px - 40 + f * 11, peakY + 18 - Math.abs(Math.sin(f * 1.3 + hz.foam)) * 22, 2 + (f % 3), 0, 6.283); ctx.fill();
      }
    }
  }

  function drawParts(kind) {
    for (var i = 0; i < S.parts.length; i++) {
      var q = S.parts[i];
      if (kind === 'foam' ? q.k !== 'foam' : q.k === 'foam') continue;
      ctx.globalAlpha = clamp(q.life * 1.6, 0, .9);
      ctx.fillStyle = q.k === 'foam' ? '#e8fbff' : '#d6f3fa';
      ctx.beginPath(); ctx.arc(q.x, q.y, q.r, 0, 6.283); ctx.fill();
    }
    ctx.globalAlpha = 1;
  }

  function drawShip() {
    var wx = S.scroll + SX;
    var y = Y0 - gentle(wx, S.t) - S.a + 8;
    ctx.save();
    ctx.translate(SX, y);
    ctx.rotate(S.angle);
    var bob = Math.sin(S.t * 2.2) * 1.2;
    ctx.translate(0, bob);

    /* hull */
    var hg = ctx.createLinearGradient(0, -26, 0, 22);
    hg.addColorStop(0, '#a7693a'); hg.addColorStop(.55, '#7a4724'); hg.addColorStop(1, '#4a2914');
    ctx.fillStyle = hg;
    ctx.beginPath();
    ctx.moveTo(-84, -24);
    ctx.bezierCurveTo(-82, 6, -52, 22, -10, 22);
    ctx.bezierCurveTo(40, 22, 76, 10, 98, -30);
    ctx.lineTo(84, -24); ctx.closePath(); ctx.fill();
    /* planks */
    ctx.strokeStyle = 'rgba(30,14,6,.55)'; ctx.lineWidth = 1.4;
    for (var i = 0; i < 3; i++) {
      ctx.beginPath(); ctx.moveTo(-80 + i * 3, -14 + i * 9);
      ctx.bezierCurveTo(-40, -8 + i * 9 + 6, 40, -8 + i * 9 + 4, 92 - i * 14, -26 + i * 9); ctx.stroke();
    }
    ctx.strokeStyle = 'rgba(255,214,150,.35)'; ctx.lineWidth = 1.6;
    ctx.beginPath(); ctx.moveTo(-82, -24); ctx.lineTo(86, -24); ctx.stroke();
    /* rail */
    ctx.fillStyle = '#5c3319'; ctx.fillRect(-86, -28, 176, 5);
    /* bow ornament */
    ctx.fillStyle = '#d7a24a'; ctx.beginPath(); ctx.moveTo(98, -30); ctx.lineTo(112, -40); ctx.lineTo(100, -22); ctx.closePath(); ctx.fill();

    /* cabin */
    ctx.fillStyle = '#6a3d1e'; ctx.fillRect(-62, -66, 70, 40);
    ctx.fillStyle = 'rgba(0,0,0,.25)'; ctx.fillRect(-62, -66, 70, 5);
    ctx.fillStyle = '#4a2a14';
    ctx.beginPath(); ctx.moveTo(-72, -66); ctx.lineTo(-27, -96); ctx.lineTo(18, -66); ctx.closePath(); ctx.fill();
    ctx.strokeStyle = '#d7a24a'; ctx.lineWidth = 2; ctx.stroke();
    /* window with lantern glow */
    var flick = .85 + .15 * Math.sin(S.t * 9) * Math.sin(S.t * 3.7);
    var wg = ctx.createRadialGradient(-38, -48, 2, -38, -48, 44 * flick);
    wg.addColorStop(0, 'rgba(255,214,110,.75)'); wg.addColorStop(1, 'rgba(255,190,80,0)');
    ctx.fillStyle = wg; ctx.fillRect(-90, -90, 100, 90);
    ctx.fillStyle = '#ffd979'; ctx.fillRect(-46, -56, 16, 16);
    ctx.strokeStyle = '#3b210f'; ctx.lineWidth = 2; ctx.strokeRect(-46, -56, 16, 16);
    ctx.beginPath(); ctx.moveTo(-38, -56); ctx.lineTo(-38, -40); ctx.moveTo(-46, -48); ctx.lineTo(-30, -48); ctx.stroke();

    /* mast, little sail and pennant */
    ctx.strokeStyle = '#3b210f'; ctx.lineWidth = 4;
    ctx.beginPath(); ctx.moveTo(-27, -96); ctx.lineTo(-27, -128); ctx.stroke();
    var fl = Math.sin(S.t * 7) * 4;
    ctx.fillStyle = '#f2c14e'; ctx.beginPath(); ctx.moveTo(-27, -128); ctx.quadraticCurveTo(-12, -132 + fl, 4, -124 + fl * 1.4); ctx.quadraticCurveTo(-12, -122, -27, -118); ctx.closePath(); ctx.fill();

    /* swinging lantern */
    var sw = Math.sin(S.t * 2.6 + S.angle * 3) * 0.35 - S.angle * 0.6;
    ctx.save(); ctx.translate(8, -62); ctx.rotate(sw);
    ctx.strokeStyle = '#2a170a'; ctx.lineWidth = 1.5; ctx.beginPath(); ctx.moveTo(0, 0); ctx.lineTo(0, 12); ctx.stroke();
    var lg = ctx.createRadialGradient(0, 17, 1, 0, 17, 22);
    lg.addColorStop(0, 'rgba(255,226,140,.9)'); lg.addColorStop(1, 'rgba(255,200,90,0)');
    ctx.fillStyle = lg; ctx.fillRect(-24, -6, 48, 48);
    ctx.fillStyle = '#ffe08a'; ctx.fillRect(-3.5, 12, 7, 10);
    ctx.strokeStyle = '#2a170a'; ctx.strokeRect(-3.5, 12, 7, 10);
    ctx.restore();

    /* helm: wheel */
    var wxh = 62, wyh = -44;
    ctx.save(); ctx.translate(wxh, wyh);
    ctx.strokeStyle = '#2a170a'; ctx.lineWidth = 4; ctx.beginPath(); ctx.moveTo(0, 0); ctx.lineTo(0, 22); ctx.stroke();
    ctx.rotate(Math.sin(S.t * 1.7) * 0.55 + S.a * 0.004);
    ctx.strokeStyle = '#d7a24a'; ctx.lineWidth = 3;
    ctx.beginPath(); ctx.arc(0, 0, 11, 0, 6.283); ctx.stroke();
    for (var s = 0; s < 8; s++) {
      var an = s * Math.PI / 4; ctx.beginPath(); ctx.moveTo(0, 0); ctx.lineTo(Math.cos(an) * 15, Math.sin(an) * 15); ctx.stroke();
    }
    ctx.restore();

    /* Noah: robe, staff, head, beard, hair */
    var lean = clamp(S.vy * 0.00018, -.12, .14) + S.angle * -0.25;
    ctx.save(); ctx.translate(34, -24); ctx.rotate(lean);
    var breathe = Math.sin(S.t * 2.2) * 0.8;
    var rg = ctx.createLinearGradient(-14, -52, 14, 0);
    rg.addColorStop(0, '#8aa1b8'); rg.addColorStop(1, '#4b6178');
    ctx.fillStyle = rg;
    ctx.beginPath(); ctx.moveTo(-9, -48 + breathe); ctx.lineTo(9, -48 + breathe); ctx.lineTo(17, 2); ctx.lineTo(-17, 2); ctx.closePath(); ctx.fill();
    ctx.fillStyle = '#d7a24a'; ctx.fillRect(-10, -24, 20, 3);
    /* cloak that flutters */
    var cf = Math.sin(S.t * 6 + S.speed * 0.01) * (3 + S.speed * 0.01);
    ctx.fillStyle = '#6b8299';
    ctx.beginPath(); ctx.moveTo(-8, -46 + breathe); ctx.quadraticCurveTo(-26 - cf, -26, -22 - cf * 1.6, 0); ctx.lineTo(-12, 0); ctx.closePath(); ctx.fill();
    /* arm to the wheel */
    ctx.strokeStyle = '#7d93a9'; ctx.lineWidth = 6; ctx.lineCap = 'round';
    ctx.beginPath(); ctx.moveTo(6, -42 + breathe); ctx.lineTo(18, -30); ctx.lineTo(28, -20); ctx.stroke();
    ctx.fillStyle = '#e2b992'; ctx.beginPath(); ctx.arc(28, -20, 3.4, 0, 6.283); ctx.fill();
    /* head */
    ctx.fillStyle = '#e2b992'; ctx.beginPath(); ctx.arc(0, -58 + breathe, 9, 0, 6.283); ctx.fill();
    /* hair + beard flowing backwards (to the left), stronger when fast */
    var wind = 6 + S.speed * 0.022, hs = Math.sin(S.hair * 7) * 2;
    ctx.fillStyle = '#f2f2ee';
    ctx.beginPath(); ctx.moveTo(-8, -62 + breathe);
    ctx.quadraticCurveTo(-wind - 8, -64 + hs, -wind - 14, -52 + hs * 1.5 + breathe);
    ctx.quadraticCurveTo(-wind, -52, -8, -52 + breathe); ctx.closePath(); ctx.fill();
    ctx.beginPath(); ctx.arc(0, -63 + breathe, 9.5, Math.PI * 1.05, Math.PI * 1.95); ctx.fill();
    ctx.beginPath(); ctx.moveTo(-7, -56 + breathe);
    ctx.quadraticCurveTo(-wind * .8, -48 + hs, -wind * 1.2 - 4, -32 + hs * 2 + breathe);
    ctx.quadraticCurveTo(-wind * .3, -38, 5, -50 + breathe); ctx.quadraticCurveTo(8, -56, 7, -58); ctx.closePath(); ctx.fill();
    /* eye + brow */
    ctx.fillStyle = '#2a170a'; ctx.beginPath(); ctx.arc(4, -59 + breathe, 1.3, 0, 6.283); ctx.fill();
    ctx.strokeStyle = '#e9e9e4'; ctx.lineWidth = 1.6; ctx.beginPath(); ctx.moveTo(1, -62.5 + breathe); ctx.lineTo(7, -62 + breathe); ctx.stroke();
    ctx.restore();

    /* waterline foam hugging the hull */
    ctx.strokeStyle = 'rgba(235,252,255,.85)'; ctx.lineWidth = 3; ctx.lineCap = 'round';
    if (S.a < 20) {
      ctx.beginPath(); ctx.moveTo(-70, 12 + Math.sin(S.t * 5) * 1);
      ctx.bezierCurveTo(-30, 22, 50, 20, 96, -18); ctx.stroke();
    }
    ctx.restore();
  }

  function drawFront() {
    layer(1.15, 22, 1.25, '#0b3552', .55, 4);
    layer(1.3, 44, 1.7, '#06182e', .8, 7);
  }

  function drawRain() {
    ctx.strokeStyle = 'rgba(190,215,235,.32)'; ctx.lineWidth = 1;
    ctx.beginPath();
    for (var i = 0; i < S.rain.length; i++) { var d = S.rain[i]; ctx.moveTo(d.x, d.y); ctx.lineTo(d.x - d.l * .28, d.y + d.l); }
    ctx.stroke();
  }

  function drawHUD() {
    var d = Math.floor(S.dist / 40);
    ctx.textBaseline = 'alphabetic';
    ctx.fillStyle = 'rgba(241,230,207,.95)'; ctx.font = '800 34px Alegreya, Georgia, serif'; ctx.textAlign = 'left';
    ctx.shadowColor = 'rgba(0,0,0,.6)'; ctx.shadowBlur = 8;
    ctx.fillText(d + ' m', 28, 54);
    ctx.font = '700 13px "Alegreya Sans", sans-serif'; ctx.fillStyle = 'rgba(159,179,196,.95)';
    ctx.fillText('MƏSAFƏ', 30, 24);
    ctx.textAlign = 'right'; ctx.fillText('REKORD', W - 30, 24);
    ctx.font = '800 22px Alegreya, Georgia, serif'; ctx.fillStyle = '#f2c14e';
    ctx.fillText(Math.max(best, d) + ' m', W - 30, 50);
    ctx.shadowBlur = 0;
    /* speed bar */
    var k = clamp((S.speed - 250) / 510, 0, 1);
    ctx.fillStyle = 'rgba(255,255,255,.12)'; ctx.fillRect(W / 2 - 80, 22, 160, 6);
    var gg = ctx.createLinearGradient(W / 2 - 80, 0, W / 2 + 80, 0); gg.addColorStop(0, '#f2c14e'); gg.addColorStop(1, '#ff6a4a');
    ctx.fillStyle = gg; ctx.fillRect(W / 2 - 80, 22, 160 * k, 6);
    ctx.textAlign = 'center'; ctx.font = '700 11px "Alegreya Sans", sans-serif'; ctx.fillStyle = 'rgba(159,179,196,.9)';
    ctx.fillText('SÜRƏT', W / 2, 42);
  }

  function render() {
    ctx.setTransform(cv.width / W, 0, 0, cv.height / H, 0, 0);
    if (!skyG) makeGradients();
    ctx.save();
    if (S.shake > 0.2) ctx.translate(rnd(-S.shake, S.shake) * .5, rnd(-S.shake, S.shake) * .5);
    drawSky();
    drawWater();
    drawParts('foam');
    drawShip();
    drawParts('drop');
    drawFront();
    drawRain();
    ctx.restore();
    if (S.flash > 0) { ctx.fillStyle = 'rgba(210,228,255,' + S.flash * 0.35 + ')'; ctx.fillRect(0, 0, W, H); }
    /* vignette */
    var vg = ctx.createRadialGradient(W / 2, H / 2, H * .45, W / 2, H / 2, H * .95);
    vg.addColorStop(0, 'rgba(0,0,0,0)'); vg.addColorStop(1, 'rgba(0,0,0,.32)');
    ctx.fillStyle = vg; ctx.fillRect(0, 0, W, H);
    if (S.mode === 'play' || S.mode === 'crash') drawHUD();
  }

  /* ---------- loop ---------- */
  var last = 0, visible = true;
  if (window.IntersectionObserver) new IntersectionObserver(function (en) { visible = en[0].isIntersecting; if (!visible) last = 0; }).observe(stage);
  function frame(ts) {
    requestAnimationFrame(frame);
    if (!visible || document.hidden) { last = 0; return; }
    if (!last) last = ts;
    var dt = Math.min(0.033, (ts - last) / 1000); last = ts;
    update(dt); render();
  }
  requestAnimationFrame(frame);
})();
