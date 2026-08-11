namespace PrayerApp.Models;

public class AzkarItem
{
    public string Transliteration { get; set; } = "";
    public string Arabic { get; set; } = "";
    public string Category { get; set; } = "General";
    public int RecommendedCount { get; set; } = 1;
}

public static class AzkarData
{
    public static readonly string[] Categories = ["General", "Morning", "Evening", "After Prayer", "Sleep", "Home"];

    public static readonly AzkarItem[] All =
    [
        // Morning
        new() { Transliteration = "SubhanAllah wa bihamdihi", Arabic = "سبحان الله وبحمده", Category = "Morning", RecommendedCount = 100 },
        new() { Transliteration = "SubhanAllah al-'Azeem", Arabic = "سبحان الله العظيم", Category = "Morning", RecommendedCount = 100 },
        new() { Transliteration = "A'udhu billahi min ash-shaytan ir-rajim", Arabic = "أعوذ بالله من الشيطان الرجيم", Category = "Morning", RecommendedCount = 3 },
        new() { Transliteration = "Bismillah ir-Rahman ir-Rahim", Arabic = "بسم الله الرحمن الرحيم", Category = "Morning", RecommendedCount = 1 },

        // Evening
        new() { Transliteration = "Alhamdulillah 'ala kulli hal", Arabic = "الحمد لله على كل حال", Category = "Evening", RecommendedCount = 3 },
        new() { Transliteration = "Allahumma salli 'ala Muhammad", Arabic = "اللهم صل على محمد", Category = "Evening", RecommendedCount = 10 },
        new() { Transliteration = "Hasbunallah wa ni'mal wakeel", Arabic = "حسبنا الله ونعم الوكيل", Category = "Evening", RecommendedCount = 7 },
        new() { Transliteration = "Allahu la ilaha illa Huwa al-Hayy al-Qayyum", Arabic = "الله لا إله إلا هو الحي القيوم", Category = "Evening", RecommendedCount = 1 },

        // General (existing)
        new() { Transliteration = "SubhanAllah", Arabic = "سبحان الله", Category = "General", RecommendedCount = 33 },
        new() { Transliteration = "Alhamdulillah", Arabic = "الحمد لله", Category = "General", RecommendedCount = 33 },
        new() { Transliteration = "Allahu Akbar", Arabic = "الله أكبر", Category = "General", RecommendedCount = 33 },
        new() { Transliteration = "La ilaha illa Allah", Arabic = "لا إله إلا الله", Category = "General", RecommendedCount = 33 },
        new() { Transliteration = "Astaghfirullah", Arabic = "أستغفر الله", Category = "General", RecommendedCount = 33 },
        new() { Transliteration = "La hawla wa la quwwata illa billah", Arabic = "لا حول ولا قوة إلا بالله", Category = "General", RecommendedCount = 33 },
        new() { Transliteration = "Bismillah", Arabic = "بسم الله", Category = "General", RecommendedCount = 1 },

        // After Prayer
        new() { Transliteration = "Astaghfirullah (3x)", Arabic = "أستغفر الله", Category = "After Prayer", RecommendedCount = 3 },
        new() { Transliteration = "Allahumma anta as-salam wa minka as-salam tabarakta ya dhal-jalali wal-ikram", Arabic = "اللهم أنت السلام ومنك السلام تباركت يا ذا الجلال والإكرام", Category = "After Prayer", RecommendedCount = 1 },
        new() { Transliteration = "SubhanAllah (33x)", Arabic = "سبحان الله", Category = "After Prayer", RecommendedCount = 33 },
        new() { Transliteration = "Alhamdulillah (33x)", Arabic = "الحمد لله", Category = "After Prayer", RecommendedCount = 33 },
        new() { Transliteration = "Allahu Akbar (33x)", Arabic = "الله أكبر", Category = "After Prayer", RecommendedCount = 33 },

        // Sleep
        new() { Transliteration = "Bismika Allahumma amutu wa ahya", Arabic = "باسمك اللهم أموت وأحيا", Category = "Sleep", RecommendedCount = 1 },
        new() { Transliteration = "Allahumma qini 'adhabaka yawma tab'athu 'ibadaka", Arabic = "اللهم قني عذابك يوم تبعث عبادك", Category = "Sleep", RecommendedCount = 1 },
        new() { Transliteration = "SubhanAllah (33x)", Arabic = "سبحان الله", Category = "Sleep", RecommendedCount = 33 },
        new() { Transliteration = "Alhamdulillah (33x)", Arabic = "الحمد لله", Category = "Sleep", RecommendedCount = 33 },
        new() { Transliteration = "Allahu Akbar (34x)", Arabic = "الله أكبر", Category = "Sleep", RecommendedCount = 34 },

        // Home
        new() { Transliteration = "Bismillahi walajna wa bismillahi kharajna wa 'ala Rabbina tawakkalna", Arabic = "بسم الله ولجنا وبسم الله خرجنا وعلى ربنا توكلنا", Category = "Home", RecommendedCount = 1 },
        new() { Transliteration = "Allahumma inni as'aluka khayra al-mawlaji wa khayra al-makhraji", Arabic = "اللهم إني أسألك خير المولج وخير المخرج", Category = "Home", RecommendedCount = 1 },
        new() { Transliteration = "Audhu billahi min ash-shaytan ir-rajim", Arabic = "أعوذ بالله من الشيطان الرجيم", Category = "Home", RecommendedCount = 1 },
    ];

    public static AzkarItem GetRandom(string? category = null)
    {
        var pool = string.IsNullOrEmpty(category) || category == "All"
            ? All
            : All.Where(a => a.Category == category).ToArray();
        if (pool.Length == 0) pool = All;
        var idx = Random.Shared.Next(pool.Length);
        return pool[idx];
    }

    public static AzkarItem GetRandomFromAnyCategory()
    {
        var cat = Categories[Random.Shared.Next(Categories.Length)];
        return GetRandom(cat);
    }
}
