namespace PrayerApp.Models;

public class SurahInfo
{
    public int Number { get; set; }
    public string NameArabic { get; set; } = "";
    public string NameEnglish { get; set; } = "";
    public string NameTransliteration { get; set; } = "";
    public int AyahCount { get; set; }
    public string RevelationType { get; set; } = ""; // Meccan or Medinan
}

public class QuranBookmark
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Label { get; set; } = "";
    public int Surah { get; set; }
    public int Ayah { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public bool IsLastRead { get; set; }
}

public static class SurahData
{
    public static readonly SurahInfo[] AllSurahs =
    [
        new() { Number = 1, NameArabic = "الفاتحة", NameEnglish = "The Opening", NameTransliteration = "Al-Fatihah", AyahCount = 7, RevelationType = "Meccan" },
        new() { Number = 2, NameArabic = "البقرة", NameEnglish = "The Cow", NameTransliteration = "Al-Baqarah", AyahCount = 286, RevelationType = "Medinan" },
        new() { Number = 3, NameArabic = "آل عمران", NameEnglish = "Family of Imran", NameTransliteration = "Aal-e-Imran", AyahCount = 200, RevelationType = "Medinan" },
        new() { Number = 4, NameArabic = "النساء", NameEnglish = "The Women", NameTransliteration = "An-Nisa", AyahCount = 176, RevelationType = "Medinan" },
        new() { Number = 5, NameArabic = "المائدة", NameEnglish = "The Table Spread", NameTransliteration = "Al-Ma'idah", AyahCount = 120, RevelationType = "Medinan" },
        new() { Number = 6, NameArabic = "الأنعام", NameEnglish = "The Cattle", NameTransliteration = "Al-An'am", AyahCount = 165, RevelationType = "Meccan" },
        new() { Number = 7, NameArabic = "الأعراف", NameEnglish = "The Heights", NameTransliteration = "Al-A'raf", AyahCount = 206, RevelationType = "Meccan" },
        new() { Number = 8, NameArabic = "الأنفال", NameEnglish = "The Spoils of War", NameTransliteration = "Al-Anfal", AyahCount = 75, RevelationType = "Medinan" },
        new() { Number = 9, NameArabic = "التوبة", NameEnglish = "The Repentance", NameTransliteration = "At-Tawbah", AyahCount = 129, RevelationType = "Medinan" },
        new() { Number = 10, NameArabic = "يونس", NameEnglish = "Jonah", NameTransliteration = "Yunus", AyahCount = 109, RevelationType = "Meccan" },
        new() { Number = 11, NameArabic = "هود", NameEnglish = "Hud", NameTransliteration = "Hud", AyahCount = 123, RevelationType = "Meccan" },
        new() { Number = 12, NameArabic = "يوسف", NameEnglish = "Joseph", NameTransliteration = "Yusuf", AyahCount = 111, RevelationType = "Meccan" },
        new() { Number = 13, NameArabic = "الرعد", NameEnglish = "The Thunder", NameTransliteration = "Ar-Ra'd", AyahCount = 43, RevelationType = "Medinan" },
        new() { Number = 14, NameArabic = "إبراهيم", NameEnglish = "Abraham", NameTransliteration = "Ibrahim", AyahCount = 52, RevelationType = "Meccan" },
        new() { Number = 15, NameArabic = "الحجر", NameEnglish = "The Rocky Tract", NameTransliteration = "Al-Hijr", AyahCount = 99, RevelationType = "Meccan" },
        new() { Number = 16, NameArabic = "النحل", NameEnglish = "The Bee", NameTransliteration = "An-Nahl", AyahCount = 128, RevelationType = "Meccan" },
        new() { Number = 17, NameArabic = "الإسراء", NameEnglish = "The Night Journey", NameTransliteration = "Al-Isra", AyahCount = 111, RevelationType = "Meccan" },
        new() { Number = 18, NameArabic = "الكهف", NameEnglish = "The Cave", NameTransliteration = "Al-Kahf", AyahCount = 110, RevelationType = "Meccan" },
        new() { Number = 19, NameArabic = "مريم", NameEnglish = "Mary", NameTransliteration = "Maryam", AyahCount = 98, RevelationType = "Meccan" },
        new() { Number = 20, NameArabic = "طه", NameEnglish = "Ta-Ha", NameTransliteration = "Ta-Ha", AyahCount = 135, RevelationType = "Meccan" },
        new() { Number = 21, NameArabic = "الأنبياء", NameEnglish = "The Prophets", NameTransliteration = "Al-Anbiya", AyahCount = 112, RevelationType = "Meccan" },
        new() { Number = 22, NameArabic = "الحج", NameEnglish = "The Pilgrimage", NameTransliteration = "Al-Hajj", AyahCount = 78, RevelationType = "Medinan" },
        new() { Number = 23, NameArabic = "المؤمنون", NameEnglish = "The Believers", NameTransliteration = "Al-Mu'minun", AyahCount = 118, RevelationType = "Meccan" },
        new() { Number = 24, NameArabic = "النور", NameEnglish = "The Light", NameTransliteration = "An-Nur", AyahCount = 64, RevelationType = "Medinan" },
        new() { Number = 25, NameArabic = "الفرقان", NameEnglish = "The Criterion", NameTransliteration = "Al-Furqan", AyahCount = 77, RevelationType = "Meccan" },
        new() { Number = 26, NameArabic = "الشعراء", NameEnglish = "The Poets", NameTransliteration = "Ash-Shu'ara", AyahCount = 227, RevelationType = "Meccan" },
        new() { Number = 27, NameArabic = "النمل", NameEnglish = "The Ant", NameTransliteration = "An-Naml", AyahCount = 93, RevelationType = "Meccan" },
        new() { Number = 28, NameArabic = "القصص", NameEnglish = "The Stories", NameTransliteration = "Al-Qasas", AyahCount = 88, RevelationType = "Meccan" },
        new() { Number = 29, NameArabic = "العنكبوت", NameEnglish = "The Spider", NameTransliteration = "Al-Ankabut", AyahCount = 69, RevelationType = "Meccan" },
        new() { Number = 30, NameArabic = "الروم", NameEnglish = "The Romans", NameTransliteration = "Ar-Rum", AyahCount = 60, RevelationType = "Meccan" },
        new() { Number = 31, NameArabic = "لقمان", NameEnglish = "Luqman", NameTransliteration = "Luqman", AyahCount = 34, RevelationType = "Meccan" },
        new() { Number = 32, NameArabic = "السجدة", NameEnglish = "The Prostration", NameTransliteration = "As-Sajdah", AyahCount = 30, RevelationType = "Meccan" },
        new() { Number = 33, NameArabic = "الأحزاب", NameEnglish = "The Confederates", NameTransliteration = "Al-Ahzab", AyahCount = 73, RevelationType = "Medinan" },
        new() { Number = 34, NameArabic = "سبإ", NameEnglish = "Sheba", NameTransliteration = "Saba", AyahCount = 54, RevelationType = "Meccan" },
        new() { Number = 35, NameArabic = "فاطر", NameEnglish = "The Originator", NameTransliteration = "Fatir", AyahCount = 45, RevelationType = "Meccan" },
        new() { Number = 36, NameArabic = "يس", NameEnglish = "Ya Sin", NameTransliteration = "Ya-Sin", AyahCount = 83, RevelationType = "Meccan" },
        new() { Number = 37, NameArabic = "الصافات", NameEnglish = "Those Ranged in Ranks", NameTransliteration = "As-Saffat", AyahCount = 182, RevelationType = "Meccan" },
        new() { Number = 38, NameArabic = "ص", NameEnglish = "Sad", NameTransliteration = "Sad", AyahCount = 88, RevelationType = "Meccan" },
        new() { Number = 39, NameArabic = "الزمر", NameEnglish = "The Groups", NameTransliteration = "Az-Zumar", AyahCount = 75, RevelationType = "Meccan" },
        new() { Number = 40, NameArabic = "غافر", NameEnglish = "The Forgiver", NameTransliteration = "Ghafir", AyahCount = 85, RevelationType = "Meccan" },
        new() { Number = 41, NameArabic = "فصلت", NameEnglish = "Explained in Detail", NameTransliteration = "Fussilat", AyahCount = 54, RevelationType = "Meccan" },
        new() { Number = 42, NameArabic = "الشورى", NameEnglish = "The Consultation", NameTransliteration = "Ash-Shura", AyahCount = 53, RevelationType = "Meccan" },
        new() { Number = 43, NameArabic = "الزخرف", NameEnglish = "The Gold Adornments", NameTransliteration = "Az-Zukhruf", AyahCount = 89, RevelationType = "Meccan" },
        new() { Number = 44, NameArabic = "الدخان", NameEnglish = "The Smoke", NameTransliteration = "Ad-Dukhan", AyahCount = 59, RevelationType = "Meccan" },
        new() { Number = 45, NameArabic = "الجاثية", NameEnglish = "The Crouching", NameTransliteration = "Al-Jathiyah", AyahCount = 37, RevelationType = "Meccan" },
        new() { Number = 46, NameArabic = "الأحقاف", NameEnglish = "The Wind-Curved Sandhills", NameTransliteration = "Al-Ahqaf", AyahCount = 35, RevelationType = "Meccan" },
        new() { Number = 47, NameArabic = "محمد", NameEnglish = "Muhammad", NameTransliteration = "Muhammad", AyahCount = 38, RevelationType = "Medinan" },
        new() { Number = 48, NameArabic = "الفتح", NameEnglish = "The Victory", NameTransliteration = "Al-Fath", AyahCount = 29, RevelationType = "Medinan" },
        new() { Number = 49, NameArabic = "الحجرات", NameEnglish = "The Rooms", NameTransliteration = "Al-Hujurat", AyahCount = 18, RevelationType = "Medinan" },
        new() { Number = 50, NameArabic = "ق", NameEnglish = "Qaf", NameTransliteration = "Qaf", AyahCount = 45, RevelationType = "Meccan" },
        new() { Number = 51, NameArabic = "الذاريات", NameEnglish = "The Winnowing Winds", NameTransliteration = "Adh-Dhariyat", AyahCount = 60, RevelationType = "Meccan" },
        new() { Number = 52, NameArabic = "الطور", NameEnglish = "The Mount", NameTransliteration = "At-Tur", AyahCount = 49, RevelationType = "Meccan" },
        new() { Number = 53, NameArabic = "النجم", NameEnglish = "The Star", NameTransliteration = "An-Najm", AyahCount = 62, RevelationType = "Meccan" },
        new() { Number = 54, NameArabic = "القمر", NameEnglish = "The Moon", NameTransliteration = "Al-Qamar", AyahCount = 55, RevelationType = "Meccan" },
        new() { Number = 55, NameArabic = "الرحمن", NameEnglish = "The Most Gracious", NameTransliteration = "Ar-Rahman", AyahCount = 78, RevelationType = "Medinan" },
        new() { Number = 56, NameArabic = "الواقعة", NameEnglish = "The Inevitable", NameTransliteration = "Al-Waqi'ah", AyahCount = 96, RevelationType = "Meccan" },
        new() { Number = 57, NameArabic = "الحديد", NameEnglish = "The Iron", NameTransliteration = "Al-Hadid", AyahCount = 29, RevelationType = "Medinan" },
        new() { Number = 58, NameArabic = "المجادلة", NameEnglish = "The Pleading Woman", NameTransliteration = "Al-Mujadilah", AyahCount = 22, RevelationType = "Medinan" },
        new() { Number = 59, NameArabic = "الحشر", NameEnglish = "The Exile", NameTransliteration = "Al-Hashr", AyahCount = 24, RevelationType = "Medinan" },
        new() { Number = 60, NameArabic = "الممتحنة", NameEnglish = "The Examined Woman", NameTransliteration = "Al-Mumtahanah", AyahCount = 13, RevelationType = "Medinan" },
        new() { Number = 61, NameArabic = "الصف", NameEnglish = "The Ranks", NameTransliteration = "As-Saff", AyahCount = 14, RevelationType = "Medinan" },
        new() { Number = 62, NameArabic = "الجمعة", NameEnglish = "The Congregation", NameTransliteration = "Al-Jumu'ah", AyahCount = 11, RevelationType = "Medinan" },
        new() { Number = 63, NameArabic = "المنافقون", NameEnglish = "The Hypocrites", NameTransliteration = "Al-Munafiqun", AyahCount = 11, RevelationType = "Medinan" },
        new() { Number = 64, NameArabic = "التغابن", NameEnglish = "Mutual Disillusion", NameTransliteration = "At-Taghabun", AyahCount = 18, RevelationType = "Medinan" },
        new() { Number = 65, NameArabic = "الطلاق", NameEnglish = "The Divorce", NameTransliteration = "At-Talaq", AyahCount = 12, RevelationType = "Medinan" },
        new() { Number = 66, NameArabic = "التحريم", NameEnglish = "The Prohibition", NameTransliteration = "At-Tahrim", AyahCount = 12, RevelationType = "Medinan" },
        new() { Number = 67, NameArabic = "الملك", NameEnglish = "The Sovereignty", NameTransliteration = "Al-Mulk", AyahCount = 30, RevelationType = "Meccan" },
        new() { Number = 68, NameArabic = "القلم", NameEnglish = "The Pen", NameTransliteration = "Al-Qalam", AyahCount = 52, RevelationType = "Meccan" },
        new() { Number = 69, NameArabic = "الحاقة", NameEnglish = "The Reality", NameTransliteration = "Al-Haqqah", AyahCount = 52, RevelationType = "Meccan" },
        new() { Number = 70, NameArabic = "المعارج", NameEnglish = "The Ascending Stairways", NameTransliteration = "Al-Ma'arij", AyahCount = 44, RevelationType = "Meccan" },
        new() { Number = 71, NameArabic = "نوح", NameEnglish = "Noah", NameTransliteration = "Nuh", AyahCount = 28, RevelationType = "Meccan" },
        new() { Number = 72, NameArabic = "الجن", NameEnglish = "The Jinn", NameTransliteration = "Al-Jinn", AyahCount = 28, RevelationType = "Meccan" },
        new() { Number = 73, NameArabic = "المزمل", NameEnglish = "The Enshrouded One", NameTransliteration = "Al-Muzzammil", AyahCount = 20, RevelationType = "Meccan" },
        new() { Number = 74, NameArabic = "المدثر", NameEnglish = "The Cloaked One", NameTransliteration = "Al-Muddaththir", AyahCount = 56, RevelationType = "Meccan" },
        new() { Number = 75, NameArabic = "القيامة", NameEnglish = "The Resurrection", NameTransliteration = "Al-Qiyamah", AyahCount = 40, RevelationType = "Meccan" },
        new() { Number = 76, NameArabic = "الانسان", NameEnglish = "The Man", NameTransliteration = "Al-Insan", AyahCount = 31, RevelationType = "Medinan" },
        new() { Number = 77, NameArabic = "المرسلات", NameEnglish = "The Emissaries", NameTransliteration = "Al-Mursalat", AyahCount = 50, RevelationType = "Meccan" },
        new() { Number = 78, NameArabic = "النبإ", NameEnglish = "The Great News", NameTransliteration = "An-Naba", AyahCount = 40, RevelationType = "Meccan" },
        new() { Number = 79, NameArabic = "النازعات", NameEnglish = "Those Who Drag Forth", NameTransliteration = "An-Nazi'at", AyahCount = 46, RevelationType = "Meccan" },
        new() { Number = 80, NameArabic = "عبس", NameEnglish = "He Frowned", NameTransliteration = "Abasa", AyahCount = 42, RevelationType = "Meccan" },
        new() { Number = 81, NameArabic = "التكوير", NameEnglish = "The Overthrowing", NameTransliteration = "At-Takwir", AyahCount = 29, RevelationType = "Meccan" },
        new() { Number = 82, NameArabic = "الإنفطار", NameEnglish = "The Splitting", NameTransliteration = "Al-Infitar", AyahCount = 19, RevelationType = "Meccan" },
        new() { Number = 83, NameArabic = "المطففين", NameEnglish = "The Defrauding", NameTransliteration = "Al-Mutaffifin", AyahCount = 36, RevelationType = "Meccan" },
        new() { Number = 84, NameArabic = "الإنشقاق", NameEnglish = "The Sundering", NameTransliteration = "Al-Inshiqaq", AyahCount = 25, RevelationType = "Meccan" },
        new() { Number = 85, NameArabic = "البروج", NameEnglish = "The Constellations", NameTransliteration = "Al-Buruj", AyahCount = 22, RevelationType = "Meccan" },
        new() { Number = 86, NameArabic = "الطارق", NameEnglish = "The Nightcommer", NameTransliteration = "At-Tariq", AyahCount = 17, RevelationType = "Meccan" },
        new() { Number = 87, NameArabic = "الأعلى", NameEnglish = "The Most High", NameTransliteration = "Al-A'la", AyahCount = 19, RevelationType = "Meccan" },
        new() { Number = 88, NameArabic = "الغاشية", NameEnglish = "The Overwhelming", NameTransliteration = "Al-Ghashiyah", AyahCount = 26, RevelationType = "Meccan" },
        new() { Number = 89, NameArabic = "الفجر", NameEnglish = "The Dawn", NameTransliteration = "Al-Fajr", AyahCount = 30, RevelationType = "Meccan" },
        new() { Number = 90, NameArabic = "البلد", NameEnglish = "The City", NameTransliteration = "Al-Balad", AyahCount = 20, RevelationType = "Meccan" },
        new() { Number = 91, NameArabic = "الشمس", NameEnglish = "The Sun", NameTransliteration = "Ash-Shams", AyahCount = 15, RevelationType = "Meccan" },
        new() { Number = 92, NameArabic = "الليل", NameEnglish = "The Night", NameTransliteration = "Al-Layl", AyahCount = 21, RevelationType = "Meccan" },
        new() { Number = 93, NameArabic = "الضحى", NameEnglish = "The Morning Hours", NameTransliteration = "Ad-Duha", AyahCount = 11, RevelationType = "Meccan" },
        new() { Number = 94, NameArabic = "الشرح", NameEnglish = "The Relief", NameTransliteration = "Ash-Sharh", AyahCount = 8, RevelationType = "Meccan" },
        new() { Number = 95, NameArabic = "التين", NameEnglish = "The Fig", NameTransliteration = "At-Tin", AyahCount = 8, RevelationType = "Meccan" },
        new() { Number = 96, NameArabic = "العلق", NameEnglish = "The Clot", NameTransliteration = "Al-Alaq", AyahCount = 19, RevelationType = "Meccan" },
        new() { Number = 97, NameArabic = "القدر", NameEnglish = "The Power", NameTransliteration = "Al-Qadr", AyahCount = 5, RevelationType = "Meccan" },
        new() { Number = 98, NameArabic = "البينة", NameEnglish = "The Clear Proof", NameTransliteration = "Al-Bayyinah", AyahCount = 8, RevelationType = "Medinan" },
        new() { Number = 99, NameArabic = "الزلزلة", NameEnglish = "The Earthquake", NameTransliteration = "Az-Zalzalah", AyahCount = 8, RevelationType = "Medinan" },
        new() { Number = 100, NameArabic = "العاديات", NameEnglish = "The Courser", NameTransliteration = "Al-Adiyat", AyahCount = 11, RevelationType = "Meccan" },
        new() { Number = 101, NameArabic = "القارعة", NameEnglish = "The Calamity", NameTransliteration = "Al-Qari'ah", AyahCount = 11, RevelationType = "Meccan" },
        new() { Number = 102, NameArabic = "التكاثر", NameEnglish = "The Rivalry", NameTransliteration = "At-Takathur", AyahCount = 8, RevelationType = "Meccan" },
        new() { Number = 103, NameArabic = "العصر", NameEnglish = "The Declining Day", NameTransliteration = "Al-Asr", AyahCount = 3, RevelationType = "Meccan" },
        new() { Number = 104, NameArabic = "الهمزة", NameEnglish = "The Traducer", NameTransliteration = "Al-Humazah", AyahCount = 9, RevelationType = "Meccan" },
        new() { Number = 105, NameArabic = "الفيل", NameEnglish = "The Elephant", NameTransliteration = "Al-Fil", AyahCount = 5, RevelationType = "Meccan" },
        new() { Number = 106, NameArabic = "قريش", NameEnglish = "Quraysh", NameTransliteration = "Quraysh", AyahCount = 4, RevelationType = "Meccan" },
        new() { Number = 107, NameArabic = "الماعون", NameEnglish = "The Small Kindnesses", NameTransliteration = "Al-Ma'un", AyahCount = 7, RevelationType = "Meccan" },
        new() { Number = 108, NameArabic = "الكوثر", NameEnglish = "The Abundance", NameTransliteration = "Al-Kawthar", AyahCount = 3, RevelationType = "Meccan" },
        new() { Number = 109, NameArabic = "الكافرون", NameEnglish = "The Disbelievers", NameTransliteration = "Al-Kafirun", AyahCount = 6, RevelationType = "Meccan" },
        new() { Number = 110, NameArabic = "النصر", NameEnglish = "The Divine Support", NameTransliteration = "An-Nasr", AyahCount = 3, RevelationType = "Medinan" },
        new() { Number = 111, NameArabic = "المسد", NameEnglish = "The Palm Fiber", NameTransliteration = "Al-Masad", AyahCount = 5, RevelationType = "Meccan" },
        new() { Number = 112, NameArabic = "الإخلاص", NameEnglish = "The Sincerity", NameTransliteration = "Al-Ikhlas", AyahCount = 4, RevelationType = "Meccan" },
        new() { Number = 113, NameArabic = "الفلق", NameEnglish = "The Daybreak", NameTransliteration = "Al-Falaq", AyahCount = 5, RevelationType = "Meccan" },
        new() { Number = 114, NameArabic = "الناس", NameEnglish = "Mankind", NameTransliteration = "An-Nas", AyahCount = 6, RevelationType = "Meccan" },
    ];

    public static string GetAyahUrl(int surah, int ayah, string reciter = "afs")
    {
        return $"https://server8.mp3quran.net/{reciter}/{surah:D3}.mp3";
    }

    public static readonly (string Id, string Name)[] Reciters =
    [
        ("afs", "Mishary Al-Afasy"),
        ("sds", "Saad Al-Ghamidi"),
        ("abd", "Abdul Basit"),
        ("hud", "Hudhaify"),
        ("mhr", "Mahir Al-Muaiqly"),
    ];
}
