namespace PrayerApp.Models;

public class AyahItem
{
    public int Surah { get; set; }
    public int Ayah { get; set; }
    public string Text { get; set; } = "";
    public string Meaning { get; set; } = "";
    public string SurahName { get; set; } = "";
}

public static class DailyAyahData
{
    public static readonly AyahItem[] Ayahs =
    [
        new() { Surah = 1, Ayah = 1, Text = "بِسْمِ اللَّهِ الرَّحْمَٰنِ الرَّحِيمِ", Meaning = "In the name of Allah, the Most Gracious, the Most Merciful.", SurahName = "Al-Fatihah" },
        new() { Surah = 1, Ayah = 2, Text = "الْحَمْدُ لِلَّهِ رَبِّ الْعَالَمِينَ", Meaning = "All praise and thanks are for Allah, the Lord of all worlds.", SurahName = "Al-Fatihah" },
        new() { Surah = 2, Ayah = 255, Text = "اللَّهُ لَا إِلَٰهَ إِلَّا هُوَ الْحَيُّ الْقَيُّومُ", Meaning = "Allah — there is no god except Him, the Ever-Living, the Sustainer of all.", SurahName = "Al-Baqarah (Ayat al-Kursi)" },
        new() { Surah = 2, Ayah = 286, Text = "لَا يُكَلِّفُ اللَّهُ نَفْسًا إِلَّا وُسْعَهَا", Meaning = "Allah does not burden any soul greater than it can bear.", SurahName = "Al-Baqarah" },
        new() { Surah = 3, Ayah = 185, Text = "كُلُّ نَفْسٍ ذَائِقَةُ الْمَوْتِ", Meaning = "Every soul will taste death.", SurahName = "Aal-e-Imran" },
        new() { Surah = 13, Ayah = 28, Text = "أَلَا بِذِكْرِ اللَّهِ تَطْمَئِنُّ الْقُلُوبُ", Meaning = "Verily, in the remembrance of Allah do hearts find rest.", SurahName = "Ar-Ra'd" },
        new() { Surah = 16, Ayah = 97, Text = "مَنْ عَمِلَ صَالِحًا مِنْ ذَكَرٍ أَوْ أُنْثَىٰ وَهُوَ مُؤْمِنٌ فَلَنُحْيِيَنَّهُ حَيَاةً طَيِّبَةً", Meaning = "Whoever does good, whether male or female, and is a believer, We will surely grant them a good life.", SurahName = "An-Nahl" },
        new() { Surah = 18, Ayah = 110, Text = "فَمَنْ كَانَ يَرْجُو لِقَاءَ رَبِّهِ فَلْيَعْمَلْ عَمَلًا صَالِحًا", Meaning = "So whoever hopes for the meeting with their Lord, let them do righteous deeds.", SurahName = "Al-Kahf" },
        new() { Surah = 39, Ayah = 53, Text = "لَا تَقْنَطُوا مِنْ رَحْمَةِ اللَّهِ ۚ إِنَّ اللَّهَ يَغْفِرُ الذُّنُوبَ جَمِيعًا", Meaning = "Do not despair of Allah's mercy. Indeed, Allah forgives all sins.", SurahName = "Az-Zumar" },
        new() { Surah = 55, Ayah = 13, Text = "فَبِأَيِّ آلَاءِ رَبِّكُمَا تُكَذِّبَانِ", Meaning = "So which of the favors of your Lord would you deny?", SurahName = "Ar-Rahman" },
        new() { Surah = 94, Ayah = 5, Text = "فَإِنَّ مَعَ الْعُسْرِ يُسْرًا", Meaning = "For indeed, with hardship comes ease.", SurahName = "Ash-Sharh" },
        new() { Surah = 103, Ayah = 1, Text = "وَالْعَصْرِ", Meaning = "By the declining day, indeed humanity is in loss, except those who believe and do good.", SurahName = "Al-Asr" },
        new() { Surah = 112, Ayah = 1, Text = "قُلْ هُوَ اللَّهُ أَحَدٌ", Meaning = "Say: He is Allah, the One and Only.", SurahName = "Al-Ikhlas" },
    ];

    public static AyahItem GetDailyAyah()
    {
        var dayOfYear = DateTime.Now.DayOfYear;
        var index = dayOfYear % Ayahs.Length;
        return Ayahs[index];
    }

    public static AyahItem GetRandom()
    {
        var rng = new Random();
        return Ayahs[rng.Next(Ayahs.Length)];
    }
}
