namespace AuraWorld.Data
{
    public enum RaceId
    {
        Insan = 0,
        Filiz = 1,
        Korlu = 2,
        Medli = 3
    }

    public enum HeroClassId
    {
        Muhafiz = 0,
        GolgeAvci = 1,
        Okcu = 2,
        Buyucu = 3,
        Sifaci = 4
    }

    public enum YoldasElement
    {
        Ates = 0,   // Kor
        Su = 1,     // Med
        Toprak = 2, // Kök
        Hava = 3,   // Yel
        Alaca = 4   // Işık / Gölge
    }

    public enum YoldasRarity
    {
        Siradan = 0,
        Nadir = 1,
        Epik = 2,
        Efsanevi = 3
    }

    public enum YoldasStage
    {
        Yavru = 0,    // Lv 1–19
        Genc = 1,     // Lv 20–39
        Yetiskin = 2  // Lv 40+ (Binek olur!)
    }

    public enum StoryEnding
    {
        None = 0,
        Merhamet = 1,
        Adalet = 2,
        YeniYemin = 3
    }

    public enum RegionId
    {
        Kiyikoy = 0,
        Yesilorman = 1,
        AkkorColu = 2,
        AksivriDagları = 3,
        MedraDenizi = 4,
        KabukCukuru = 5
    }

    public enum ProfessionId
    {
        Demircilik = 0,
        Simyacilik = 1,
        Ascilik = 2,
        Balikcilik = 3,
        Madencilik = 4
    }

    public enum ColorBlindMode
    {
        Normal = 0,
        Deuteranopia = 1,
        Protanopia = 2,
        Tritanopia = 3
    }
}
