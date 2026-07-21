namespace PrayerApp.Models;

public static class AzkarData
{
    public static readonly AzkarItem[] All =
    [
        new("SubhanAllah wa bihamdihi", "سبحان الله وبحمده"),
        new("SubhanAllah al-'Azeem", "سبحان الله العظيم"),
        new("Alhamdulillah", "الحمد لله"),
        new("Allahu Akbar", "الله أكبر"),
        new("La ilaha illa Allah", "لا إله إلا الله"),
        new("Astaghfirullah", "أستغفر الله"),
        new("SubhanAllah", "سبحان الله"),
        new("La hawla wa la quwwata illa billah", "لا حول ولا قوة إلا بالله"),
        new("Bismillah", "بسم الله"),
        new("Alhamdulillah 'ala kulli hal", "الحمد لله على كل حال"),
        new("Allahumma salli 'ala Muhammad", "اللهم صل على محمد"),
        new("Rabbi zidni 'ilma", "رب زدني علما"),
        new("Rabbi la tadharni fardan wa anta khayru al-waritheen", "رب لا تذرني فردا وأنت خير الوارثين"),
        new("Rabbana atina fid-dunya hasanatan wa fil-akhirati hasanatan waqina 'adhab an-nar", "ربنا آتنا في الدنيا حسنة وفي الآخرة حسنة وقنا عذاب النار"),
        new("Hasbunallah wa ni'mal wakeel", "حسبنا الله ونعم الوكيل"),
        new("Allahu la ilaha illa Huwa al-Hayy al-Qayyum", "الله لا إله إلا هو الحي القيوم"),
        new("Subhan Allah wa al-hamdu lillah wa la ilaha illa Allah wa Allahu Akbar", "سبحان الله والحمد لله ولا إله إلا الله والله أكبر"),
        new("Audhu billahi min ash-shaytan ir-rajim", "أعوذ بالله من الشيطان الرجيم"),
        new("Bismillah ir-Rahman ir-Rahim", "بسم الله الرحمن الرحيم"),
        new("Allahumma inni as'aluka al-'afwah wal-'afiyah", "اللهم إني أسألك العفو والعافية"),
        new("Rabbi inni lima anzalta ilayya min khayrin faqeer", "رب إني لما أنزلت إلي من خير فقير"),
        new("La ilaha illa anta subhanaka inni kuntu min ath-thalimeen", "لا إله إلا أنت سبحانك إني كنت من الظالمين"),
    ];

    public static AzkarItem GetRandom()
    {
        var idx = Random.Shared.Next(All.Length);
        return All[idx];
    }
}

public record AzkarItem(string Transliteration, string Arabic);
