namespace NexusCopia;

internal sealed record DungeonDefinition(
    string Id, string Name, string Region, string BossName,
    string BossSprite, string BackgroundSprite, BossAttackDefinition[] BossAttacks,
    int EnemyHealth, int EnemyAttackCooldown, Color EnemyAttackColor,
    Color SkyTop, Color SkyBottom, Color GroundTop, Color GroundBottom,
    Color Accent, int BossHealth, RectangleF[] Platforms,
    float[][] Patrols);

internal enum BossAttackKind { VoidRain, SpectralScythe, RootSnare, CrimsonLash, TidalWave, CrownOrbs }
internal sealed record BossAttackDefinition(string Name, BossAttackKind Kind);

internal sealed record DifficultyDefinition(string Id, string Name, int Lives, float EnemyHealthScale, float EnemyFireRateScale, float BossHealthScale);

internal static class DifficultyCatalog
{
    public static readonly DifficultyDefinition[] All =
    [
        new("cadete", "CADETE", 5, .75f, 1.35f, .75f),
        new("defensor", "DEFENSOR", 3, 1f, 1f, 1f),
        new("vanguardia", "VANGUARDIA", 2, 1.65f, .72f, 1.65f)
    ];
}

internal static class DungeonCatalog
{
    public static readonly DungeonDefinition[] All =
    [
        new("umbral", "Puerto del Umbral", "Sector costero 07", "Abisario",
            "assets/bosses/boss-abisario.png", "assets/backgrounds/world-umbral.jpeg",
            [new("Marea de ruptura", BossAttackKind.TidalWave), new("Lluvia abisal", BossAttackKind.VoidRain)],
            2, 152, Color.FromArgb(192, 82, 255),
            Color.FromArgb(18,75,103), Color.FromArgb(5,14,29), Color.FromArgb(32,76,94), Color.FromArgb(7,22,37),
            Color.FromArgb(54,216,238), 7,
            [new(0,535,3900,180),new(250,440,150,20),new(500,365,150,20),new(770,430,180,20),new(1050,350,160,20),new(1350,420,180,20),new(1635,340,170,20),new(1930,415,180,20),new(2210,345,160,20),new(2530,430,190,20),new(2790,350,175,20),new(3060,420,190,20),new(3320,345,160,20)],
            [[430,505,405,490],[900,505,850,1010],[1240,505,1220,1320],[1800,505,1830,1900],[2130,505,2110,2180],[2580,505,2510,2630],[2890,505,2830,2960],[3270,505,3210,3350]]),
        new("bosque", "Bastión en Llamas", "Fortaleza volcánica", "Brasa Roja",
            "assets/bosses/boss-brasa-roja.png", "assets/backgrounds/world-bosque.jpeg",
            [new("Zarpazo incandescente", BossAttackKind.CrimsonLash), new("Onda de magma", BossAttackKind.TidalWave)],
            3, 125, Color.FromArgb(255, 69, 84),
            Color.FromArgb(80,39,41), Color.FromArgb(17,12,24), Color.FromArgb(82,46,42), Color.FromArgb(25,17,25),
            Color.FromArgb(255,111,55), 9,
            [new(0,535,3900,180),new(210,420,190,20),new(510,350,145,20),new(755,445,190,20),new(1030,370,190,20),new(1330,305,150,20),new(1550,430,185,20),new(1850,355,190,20),new(2165,420,165,20),new(2500,350,170,20),new(2770,430,190,20),new(3050,325,185,20),new(3315,420,185,20)],
            [[385,505,340,455],[830,505,800,960],[1190,505,1140,1285],[1675,505,1600,1760],[2070,505,2000,2145],[2560,505,2490,2650],[2910,505,2840,2980],[3300,505,3230,3380]]),
        new("ciudad", "Fosa Nocturna", "Abismo bajo el océano", "Nocturna",
            "assets/bosses/boss-nocturna.png", "assets/backgrounds/world-bastion.jpeg",
            [new("Lluvia de espinas", BossAttackKind.VoidRain), new("Corte de sombra", BossAttackKind.SpectralScythe)],
            4, 98, Color.FromArgb(74, 229, 241),
            Color.FromArgb(20,48,91), Color.FromArgb(5,13,28), Color.FromArgb(24,66,91), Color.FromArgb(7,22,41),
            Color.FromArgb(178,119,250), 10,
            [new(0,535,3900,180),new(245,455,165,20),new(480,370,185,20),new(775,315,155,20),new(1020,425,180,20),new(1315,350,185,20),new(1605,285,170,20),new(1870,410,190,20),new(2195,345,165,20),new(2490,420,190,20),new(2760,335,180,20),new(3045,430,185,20),new(3310,345,180,20)],
            [[400,505,350,460],[890,505,820,980],[1240,505,1160,1310],[1760,505,1680,1820],[2110,505,2050,2180],[2550,505,2480,2635],[2895,505,2830,2980],[3290,505,3220,3375]])
    ];
}

internal sealed record HunterArchetype(string Id, string Name, string ClassName, string Title, string Sprite, string AbilityName, string AbilityHint, int AttackRange, int Damage, Color Aura);

internal static class HunterCatalog
{
    public static readonly HunterArchetype[] All =
    [
        new("soren", "BASTIÓN", "DEFENSA", "Muro de contención", "assets/characters/hunter-soren.png", "Escudo iónico", "Reduce el daño y golpea a corta distancia", 135, 3, Color.FromArgb(60,226,248)),
        new("ariadna", "FULGOR", "ASALTO", "Lanza de plasma", "assets/characters/hunter-ariadna.png", "Cañón de plasma", "Proyectil de plasma de largo alcance", 245, 2, Color.FromArgb(255,126,64)),
        new("kael", "VÉRTICE", "VELOCIDAD", "Intercepción vectorial", "assets/characters/hunter-kael.png", "Impulso vectorial", "Avance rápido con corte de energía", 195, 1, Color.FromArgb(172,130,255))
    ];
}
