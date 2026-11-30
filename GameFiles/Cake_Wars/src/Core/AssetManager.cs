using System.Numerics;
using Raylib_cs;

namespace CakeWars;

public static class AssetManager
{
    #region Assets & Collections

    // Fonts
    public static Font GameFont;
    public static bool HasCustomFont => GameFont.Texture.Id != 0;

    // Environment & UI
    public static Texture2D BackgroundTex;
    public static Texture2D TableTex;
    public static Texture2D CabinetBgTex;
    public static Texture2D RecipeCardTex;
    public static Texture2D TurretPlaceholderTex;

    public static bool HasBackground => BackgroundTex.Id != 0;
    public static bool HasTable => TableTex.Id != 0;
    public static bool HasCabinetBg => CabinetBgTex.Id != 0;
    public static bool HasRecipeCard => RecipeCardTex.Id != 0;
    public static bool HasTurretPlaceholder => TurretPlaceholderTex.Id != 0;

    // Units (Key: Unit Name)
    public static Dictionary<string, Texture2D> IdleTextures = new();
    public static Dictionary<string, Texture2D> AttackTextures = new();
    public static Dictionary<string, float> SpriteSizes = new();

    // Cake Layers (Key: "{flavor}_{position}_{tier}" -> e.g. "ube_bottom_1")
    public static Dictionary<string, Texture2D> CakeTextures = new();

    // Toppings & Projectiles
    public static Dictionary<TurretType, Texture2D> TurretTextures = new();
    public static Dictionary<string, Texture2D> AmmoTextures = new();

    #endregion

    #region Initialization & Loading

    public static void LoadAll()
    {
        LoadEnvironmentAndUI();
        LoadFriendUnits();
        LoadAllCakes();
        LoadToppings();
    }

    private static void LoadEnvironmentAndUI()
    {
        BackgroundTex = TryLoadTexture("assets/background.png");
        TableTex = TryLoadTexture("assets/bgtable.png");
        CabinetBgTex = TryLoadTexture("assets/cabinetbg.png");
        RecipeCardTex = TryLoadTexture("assets/recipecard.png");

        // Find any file starting with "font" inside assets/ (handles font.ttf, font.otf, font.ttf.otf, etc.)
        if (Directory.Exists("assets"))
        {
            var candidates = Directory.GetFiles("assets", "font*");
            Console.WriteLine($"[FONT CHECK] Found {candidates.Length} file(s): {string.Join(", ", candidates)}");

            foreach (string path in candidates)
            {
                Font f = Raylib.LoadFontEx(path, 48, null, 0);
                Console.WriteLine($"[FONT CHECK] Tried '{path}' -> TextureId={f.Texture.Id}, Glyphs={f.GlyphCount}");

                if (f.Texture.Id != 0 && f.GlyphCount > 0)
                {
                    GameFont = f;
                    Raylib.SetTextureFilter(GameFont.Texture, TextureFilter.Bilinear);
                    break;
                }
            }
        }
    }

    private static void LoadFriendUnits()
    {
        // 1. Ground Units
        LoadUnit("Long Dough",  "assets/FriendUnit/Ground/TIER1/fground_t1_idle.png", "assets/FriendUnit/Ground/TIER1/fground_t1_atk.png", 160f);
        LoadUnit("Long Bread",  "assets/FriendUnit/Ground/TIER2/fground_t2_idle.png", "assets/FriendUnit/Ground/TIER2/fground_t2_atk.png", 160f);
        LoadUnit("Eclair",      "assets/FriendUnit/Ground/TIER3/fground_t3_idle.png", "assets/FriendUnit/Ground/TIER3/fground_t3_atk.png", 165f);

        // 2. Ranged Units
        LoadUnit("Cookie Dough", "assets/FriendUnit/Range/TIER1/frange_t1_idle.png", "assets/FriendUnit/Range/TIER1/frange_t1_atk.png", 150f);
        LoadUnit("Baked Cookie", "assets/FriendUnit/Range/TIER2/frange_t2_idle.png", "assets/FriendUnit/Range/TIER2/frange_t2_atk.png", 150f);
        LoadUnit("Choco Cookie", "assets/FriendUnit/Range/TIER3/frange_t3_idle.png", "assets/FriendUnit/Range/TIER3/frange_t3_atk.png", 155f);

        // 3. Big / Tank Units
        LoadUnit("Wet Flour",       "assets/FriendUnit/Big/TIER1/fbig_t1_idle.png", "assets/FriendUnit/Big/TIER1/fbig_t1_atk.png", 240f);
        LoadUnit("Naked Cupcake",   "assets/FriendUnit/Big/TIER2/fbig_t2_idle.png", "assets/FriendUnit/Big/TIER2/fbig_t2_atk.png", 240f);
        LoadUnit("Frosted Cupcake", "assets/FriendUnit/Big/TIER3/fbig_t3_idle.png", "assets/FriendUnit/Big/TIER3/fbig_t3_atk.png", 250f);

        // 4. Flying Units
        LoadUnit("Flour Puff",   "assets/FriendUnit/Flying/TIER1/fflying_t1_idle.png", "assets/FriendUnit/Flying/TIER1/fflying_t1_atk.png", 140f);
        LoadUnit("Powder Sugar", "assets/FriendUnit/Flying/TIER2/fflying_t2_idle.png", "assets/FriendUnit/Flying/TIER2/fflying_t2_atk.png", 145f);
        LoadUnit("Cocoa Powder", "assets/FriendUnit/Flying/TIER3/fflying_t3_idle.png", "assets/FriendUnit/Flying/TIER3/fflying_t3_atk.png", 150f);
    }

    private static void LoadAllCakes()
    {
        var flavors = new Dictionary<string, string>
        {
            { "ube", "Ube Cake" },
            { "red", "Red Velvet Cake" },
            { "pista", "Pistachio Cake" },
            { "mint", "Mint Cake" },
            { "choco", "Chocolate Cake" },
            { "cheese", "Cheese Cake" },
            { "carrot", "Carrot Cake" }
        };

        string[] positions = { "bottom", "middle", "top" };

        foreach (var (prefix, folder) in flavors)
        {
            foreach (string pos in positions)
            {
                for (int tier = 1; tier <= 3; tier++)
                {
                    var tex = TryLoadTexture($"assets/Cake/{folder}/{prefix}{pos}{tier}.png");
                    if (tex.Id != 0)
                        CakeTextures[$"{prefix}_{pos}_{tier}"] = tex;
                }
            }
        }
    }

    private static void LoadToppings()
    {
        TurretPlaceholderTex = TryLoadTexture("assets/Toppings/ToppingsTurretPlaceholder.png");

        // Single-Target Turrets & Ammo
        LoadTurret(TurretType.Sprinkles,     "assets/Toppings/Turrets/SingleTurret/singletier1.png");
        LoadTurret(TurretType.ChocolateChip, "assets/Toppings/Turrets/SingleTurret/singletier2.png");
        LoadTurret(TurretType.CherryCannon,  "assets/Toppings/Turrets/SingleTurret/singletier3.png");

        LoadAmmo("Single_1", "assets/Toppings/Ammos/SingleTurret/singletier1bullet.png");
        LoadAmmo("Single_2", "assets/Toppings/Ammos/SingleTurret/singletier2bullet.png");
        LoadAmmo("Single_3", "assets/Toppings/Ammos/SingleTurret/singletier3bullet.png");

        // AoE Lobber Turrets & Ammo
        LoadTurret(TurretType.PoppingCandy, "assets/Toppings/Turrets/AoeTurret/aoetier1.png");
        LoadTurret(TurretType.Marshmallow,  "assets/Toppings/Turrets/AoeTurret/aoetier2.png");
        LoadTurret(TurretType.WhippedCream, "assets/Toppings/Turrets/AoeTurret/aoetier3.png");

        LoadAmmo("Aoe_1", "assets/Toppings/Ammos/AoeTurret/aoetier1bullet.png");
        LoadAmmo("Aoe_2", "assets/Toppings/Ammos/AoeTurret/aoetier2bullet.png");
        LoadAmmo("Aoe_3", "assets/Toppings/Ammos/AoeTurret/aoetier3bullet.png");
    }

    #endregion

    #region Private Helpers

    private static Texture2D TryLoadTexture(string path) =>
        File.Exists(path) ? Raylib.LoadTexture(path) : default;

    private static void LoadUnit(string name, string idlePath, string atkPath = "", float drawSize = 150f)
    {
        var idle = TryLoadTexture(idlePath);
        if (idle.Id != 0)
        {
            IdleTextures[name] = idle;
            SpriteSizes[name] = drawSize;
        }

        var atk = TryLoadTexture(atkPath);
        if (atk.Id != 0)
            AttackTextures[name] = atk;
    }

    private static void LoadTurret(TurretType type, string path)
    {
        var tex = TryLoadTexture(path);
        if (tex.Id != 0)
            TurretTextures[type] = tex;
    }

    private static void LoadAmmo(string key, string path)
    {
        var tex = TryLoadTexture(path);
        if (tex.Id != 0)
            AmmoTextures[key] = tex;
    }

    private static void UnloadTextureSafe(ref Texture2D tex)
    {
        if (tex.Id != 0)
        {
            Raylib.UnloadTexture(tex);
            tex = default;
        }
    }

    #endregion

    #region Public Utilities & Cleanup

    public static void DrawGameText(string text, float x, float y, float fontSize, Color color)
    {
        if (HasCustomFont)
            Raylib.DrawTextEx(GameFont, text, new Vector2(x, y), fontSize, 1.5f, color);
        else
            Raylib.DrawText(text, (int)x, (int)y, (int)fontSize, color);
    }

    public static int MeasureGameText(string text, float fontSize) =>
        HasCustomFont
            ? (int)Raylib.MeasureTextEx(GameFont, text, fontSize, 1.5f).X
            : Raylib.MeasureText(text, (int)fontSize);

    public static void UnloadAll()
    {
        UnloadTextureSafe(ref BackgroundTex);
        UnloadTextureSafe(ref TableTex);
        UnloadTextureSafe(ref TurretPlaceholderTex);
        UnloadTextureSafe(ref CabinetBgTex);
        UnloadTextureSafe(ref RecipeCardTex);

        if (HasCustomFont)
        {
            Raylib.UnloadFont(GameFont);
            GameFont = default;
        }

        foreach (var tex in IdleTextures.Values) Raylib.UnloadTexture(tex);
        foreach (var tex in AttackTextures.Values) Raylib.UnloadTexture(tex);
        foreach (var tex in CakeTextures.Values) Raylib.UnloadTexture(tex);
        foreach (var tex in TurretTextures.Values) Raylib.UnloadTexture(tex);
        foreach (var tex in AmmoTextures.Values) Raylib.UnloadTexture(tex);

        IdleTextures.Clear();
        AttackTextures.Clear();
        SpriteSizes.Clear();
        CakeTextures.Clear();
        TurretTextures.Clear();
        AmmoTextures.Clear();
    }

    #endregion
}