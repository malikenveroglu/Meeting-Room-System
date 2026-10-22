namespace MeetingRoomSystem.Web.Utilities
{
    public record RuleItem(string Title, string Text);

    public record RuleSection(string Id, string Label, string Quote, string Note, IReadOnlyList<RuleItem> Rules);

    public static class RulesContent
    {
        public static readonly IReadOnlyList<RuleSection> Sections = new RuleSection[]
        {
        new(
            "bron", "Bron qaydaları",
            "Oğlum, gəmiyə minməzdən əvvəl sırayı öyrən: sorğu göndər, təsdiqi gözlə, sonra ödə.",
            "Təsdiq gözləyən sorğunu istədiyiniz vaxt “Bronlarım” səhifəsindən ləğv edə bilərsiniz.",
            new RuleItem[]
            {
                new("Qiymətlər yalnız üzvlər üçündür", "Otaq və ofis qiymətləri yalnız qeydiyyatdan keçib daxil olmuş istifadəçilərə göstərilir."),
                new("Saatlıq bron", "Görüş otaqları və konfrans zalları saatlıq verilir: ən azı 30 dəqiqə, ən çoxu 24 saat."),
                new("Ofislər aylıq verilir", "Ofis icarəsi 28 gündən 366 günədək müddət üçün mümkündür. Ona görə ofislərdə saat seçilmir."),
                new("Təsdiq addımı", "Hər sorğu əvvəlcə admin təsdiqinə göndərilir. Təsdiq və ya rədd barədə bildiriş alacaqsınız."),
                new("İştirakçı sayı", "İştirakçıların sayı otağın tutumundan çox ola bilməz."),
                new("Boş vaxtlar", "Otağın məşğul saatları görünür, amma bronu kimin etdiyi başqalarına göstərilmir.")
            }),
        new(
            "cow", "Coworking qaydaları",
            "Ortaq masada otur, amma ortaq qaydaya əməl et. Abunəliyin hər günü qiymətlidir.",
            "QR kod şəxsidir. Başqasına ötürülməsi abunəliyin dayandırılmasına səbəb ola bilər.",
            new RuleItem[]
            {
                new("Abunəlik planları", "Coworking üçün 1, 6 və 12 aylıq abunəlik mövcuddur. Müddət uzandıqca aylıq qiymət [ENDİRİM QAYDASI] ilə dəyişir."),
                new("QR ilə giriş", "Ödənişdən sonra QR kod e-poçtunuza göndərilir və “Abunəliklərim” səhifəsində də görünür. Girişdə onu göstərin."),
                new("Dondurma hüququ", "Abunəliyi ən çox 2 dəfə dondura bilərsiniz. Qalan günlər itmir, saxlanılır."),
                new("Yenidən aktiv etmək", "Dondurulmuş abunəliyi aktiv etmək üçün həmin tarixdə boş yer olmalıdır."),
                new("Planı yüksəltmək", "Abunəlik bitməyibsə, istənilən vaxt 6 və ya 12 aylıq plana keçə bilərsiniz. Sorğu admin təsdiqindən sonra yalnız qiymət fərqi ödənilir, bitmə tarixi başlanğıcdan yeni planın müddəti qədər hesablanır. Planı azaltmaq mümkün deyil."),
                new("Yeniləmə", "Abunəlik bitməzdən əvvəl sizə xatırlatma göndərilir, bir kliklə yeniləyə bilərsiniz.")
            }),
        new(
            "pay", "Ödəniş qaydaları",
            "Vədin vaxtı var. Təsdiq gələndən sonra on beş dəqiqən var, gecikmə.",
            "Ödəniş üsulları: [KART / ONLAYN ÖDƏNİŞ SİSTEMİ].",
            new RuleItem[]
            {
                new("15 dəqiqəlik pəncərə", "Təsdiqdən sonra ödəniş üçün 15 dəqiqə verilir. Bu müddətdə ödənilməsə sorğu bağlanır və otaq azad olur."),
                new("Ödənişi ləğv etsəniz", "Ödəniş səhifəsində ləğv etsəniz və ya ödəniş uğursuz olsa, sorğu bitir, link deaktiv olur. Yenidən bron üçün yeni sorğu göndərmək lazımdır."),
                new("Yalnız fərqi ödəyirsiniz", "Ödənilmiş bronda qiymət artarsa (məsələn, uzatma), yalnız əlavə məbləğ tutulur."),
                new("Ödəniş tarixçəsi", "Bütün ödənişləriniz “Ödənişlərim” bölməsində görünür.")
            }),
        new(
            "cancel", "Ləğv və geri ödəniş",
            "Gəmi yola düşməzdən bir gün əvvəl fikrini dəyişə bilərsən. Sonra yox.",
            "Abunəliklər üçün ləğv şərtləri [ABUNƏLİK LƏĞV QAYDASI] ilə müəyyən olunur.",
            new RuleItem[]
            {
                new("24 saat və ya daha çox qalıbsa", "Bronun başlamasına 24 saat və daha çox vaxt varsa, ödənilmiş məbləğ tam geri qaytarılır."),
                new("24 saatdan az qalıbsa", "Bu halda ləğv mümkündür, amma ödənilmiş məbləğ geri qaytarılmır."),
                new("Admin ləğv edərsə", "Bronu idarəetmə ləğv edərsə, səbəb göstərilir və məbləğ həmişə tam geri qaytarılır."),
                new("Geri ödəniş müddəti", "Pul kartınıza [GERİ ÖDƏNİŞ MÜDDƏTİ] ərzində qayıdır. Vəziyyəti “Ödənişlərim”də izləyə bilərsiniz.")
            }),
        new(
            "edit", "Dəyişiklik və uzatma",
            "Plan dəyişə bilər, amma yolu hamı ilə birlikdə gedirik. Dəyişikliyi vaxtında bildir.",
            "Hər dəyişiklik bronun tarixçəsində kimin, nə vaxt etdiyi ilə qeyd olunur.",
            new RuleItem[]
            {
                new("Son vaxt", "Başlamağa 1 saat qalana qədər bronu dəyişə bilərsiniz."),
                new("Ödənilmiş bronlar", "Ödənilmiş bronda dəyişiklik sorğu şəklində göndərilir. Admin təsdiq edəndə qüvvəyə minir."),
                new("Uzatma", "Bron bitməyibsə və dondurulmayıbsa, boş vaxt olduqda uzada bilərsiniz. Qiymət artırsa əlavə ödəniş istənir."),
                new("Sorğunu geri çəkmək", "Gözləyən dəyişiklik sorğusunu istədiyiniz vaxt geri çəkə bilərsiniz, bronunuz köhnə halında qalır.")
            }),
        new(
            "gen", "Ümumi qaydalar",
            "Bu gəmidə hər kəsin yeri var. Qonşunu hörmətlə qarşıla.",
            "İş saatları: [İŞ SAATLARI]. Əlaqə: [TELEFON], [E-POÇT].",
            new RuleItem[]
            {
                new("Şəffaf tarixçə", "Hər bron üzərindəki hərəkət (kim, nə vaxt, nə) həm sizə, həm idarəetməyə görünür."),
                new("Təyinata uyğun istifadə", "Otaq və iş yerləri yalnız bron edilmiş məqsəd və vaxt üçün istifadə olunur."),
                new("Ərazinin təmizliyi", "Çıxarkən otağı gəldiyiniz vəziyyətdə qoyun. [YEMƏK-İÇMƏK VƏ SİQARET QAYDASI]."),
                new("Məsuliyyət", "[ƏŞYALAR VƏ ZƏRƏR ÜZRƏ MƏSULİYYƏT MƏTNİ: hüquqşünasla razılaşdırılmalıdır].")
            })
        };
    }
}
