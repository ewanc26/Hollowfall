using Hollowfall.Core.Combat;

namespace Hollowfall.Core.Models;

/// <summary>
/// The shared palette. Every colour a model uses is named here, and the Sculta meshes (tools/models) name their pieces with these
/// names. A small set of colours, each doing one job, so everything reads as the same world: warm rust and bone for the flesh
/// enemies, cold violet for the ranged ones, dark plate with crimson and gold for the guardian, gunmetal and wood for weapons,
/// and bright glow colours reserved for things that matter (eyes, cores, telegraphs). Glow colours are drawn unlit.
/// </summary>
public static class Palette
{
    private static readonly ModelColor Rust = ModelColor.Hex(0x8a3b2a);
    private static readonly ModelColor Bone = ModelColor.Hex(0xd9cfb0);
    private static readonly ModelColor Violet = ModelColor.Hex(0x6a3a9a);
    private static readonly ModelColor VioletDark = ModelColor.Hex(0x35205a);
    private static readonly ModelColor Plate = ModelColor.Hex(0x34303c);
    private static readonly ModelColor PlateDark = ModelColor.Hex(0x1f1c26);
    private static readonly ModelColor Crimson = ModelColor.Hex(0x9a1626);
    private static readonly ModelColor Gold = ModelColor.Hex(0xc9a227);
    private static readonly ModelColor Steel = ModelColor.Hex(0x4a4f5a);
    private static readonly ModelColor SteelLight = ModelColor.Hex(0x8189a0);
    private static readonly ModelColor Wood = ModelColor.Hex(0x6b4a2f);
    private static readonly ModelColor Stone = ModelColor.Hex(0x6d6a72);
    private static readonly ModelColor Skin = ModelColor.Hex(0xe0b894);
    private static readonly ModelColor Hair = ModelColor.Hex(0x2b2220);
    private static readonly ModelColor Homespun = ModelColor.Hex(0x7a5a3a);
    private static readonly ModelColor HomespunDark = ModelColor.Hex(0x4d3824);
    private static readonly ModelColor SealGrey = ModelColor.Hex(0x7d8a96);
    private static readonly ModelColor SealDark = ModelColor.Hex(0x434d58);
    private static readonly ModelColor Water = ModelColor.Hex(0x1e5a6e);
    private static readonly ModelColor WaterDeep = ModelColor.Hex(0x0f2f40);
    private static readonly ModelColor HagGreen = ModelColor.Hex(0x4f6a4a);
    private static readonly ModelColor HagDark = ModelColor.Hex(0x2c3d2b);
    private static readonly ModelColor Fur = ModelColor.Hex(0x9a7a52);
    private static readonly ModelColor FurLight = ModelColor.Hex(0xd8c7a4);
    private static readonly ModelColor Cloak = ModelColor.Hex(0x34332c);
    private static readonly ModelColor Coat = ModelColor.Hex(0x8490a0);

    // Glow colours: unlit and bright.
    private static readonly ModelColor EyeAmber = ModelColor.Hex(0xffb830);
    private static readonly ModelColor Ember = ModelColor.Hex(0xff6a1a);
    private static readonly ModelColor Hot = ModelColor.Hex(0xff3a2a);
    private static readonly ModelColor Teal = ModelColor.Hex(0x19d3c5);
    private static readonly ModelColor VioletGlow = ModelColor.Hex(0xa24bff);
    private static readonly ModelColor White = ModelColor.Hex(0xfff6e0);

    /// <summary>Each palette name, its colour and whether it glows.</summary>
    private static readonly Dictionary<string, (ModelColor Colour, bool Glow)> ByName = new()
    {
        // Enemies and weapons.
        ["rust"] = (Rust, false),
        ["rust_dark"] = (ModelColor.Hex(0x4a1f18), false),
        ["rust_light"] = (Rust.Shade(0.08f), false),
        ["bone"] = (Bone, false),
        ["bone_light"] = (Bone.Shade(0.12f), false),
        ["violet"] = (Violet, false),
        ["violet_dark"] = (VioletDark, false),
        ["violet_light"] = (Violet.Shade(0.05f), false),
        ["violet_deep"] = (Violet.Shade(-0.08f), false),
        ["plate"] = (Plate, false),
        ["plate_dark"] = (PlateDark, false),
        ["crimson"] = (Crimson, false),
        ["gold"] = (Gold, false),
        ["steel"] = (Steel, false),
        ["steel_light"] = (SteelLight, false),
        ["steel_bright"] = (Steel.Shade(0.1f), false),
        ["wood"] = (Wood, false),
        ["wood_light"] = (Wood.Shade(0.1f), false),
        ["wood_lighter"] = (Wood.Shade(0.2f), false),
        ["wood_dark"] = (Wood.Shade(-0.2f), false),
        ["stone"] = (Stone, false),
        ["stone_light"] = (Stone.Shade(0.1f), false),
        ["stone_dark"] = (Stone.Shade(-0.1f), false),
        ["stone_shadow"] = (Stone.Shade(-0.38f), false),
        ["ash"] = (ModelColor.Hex(0x2a2522), false),
        ["charred"] = (ModelColor.Hex(0x3b2b20), false),

        // The Folk, a wanderer and vermin.
        ["skin"] = (Skin, false),
        ["hair"] = (Hair, false),
        ["homespun"] = (Homespun, false),
        ["homespun_dark"] = (HomespunDark, false),
        ["seal_grey"] = (SealGrey, false),
        ["seal_grey_light"] = (SealGrey.Shade(0.05f), false),
        ["seal_dark"] = (SealDark, false),
        ["seal_dark_light"] = (SealDark.Shade(0.1f), false),
        ["water"] = (Water, false),
        ["water_light"] = (Water.Shade(0.08f), false),
        ["water_deep"] = (WaterDeep, false),
        ["water_deep_light"] = (WaterDeep.Shade(0.05f), false),
        ["hag_green"] = (HagGreen, false),
        ["hag_green_light"] = (HagGreen.Shade(0.08f), false),
        ["hag_dark"] = (HagDark, false),
        ["fur"] = (Fur, false),
        ["fur_light"] = (FurLight, false),
        ["fur_ear"] = (Fur.Shade(0.1f), false),
        ["cream"] = (White, false),

        // The Wulver, the cloak and the yew.
        ["cloak"] = (Cloak, false),
        ["cloak_light"] = (Cloak.Shade(0.05f), false),
        ["cloak_dark"] = (Cloak.Shade(-0.08f), false),
        ["wolf_fur"] = (ModelColor.Hex(0x4a4036), false),
        ["wolf_fur_light"] = (ModelColor.Hex(0x6e6250), false),
        ["wolf_fur_dark"] = (ModelColor.Hex(0x2a241d), false),
        ["needle"] = (ModelColor.Hex(0x123220), false),
        ["needle_light"] = (ModelColor.Hex(0x1d4a29), false),
        ["frost"] = (ModelColor.Hex(0x9fb4c0), false),

        // The Russian Blue.
        ["coat"] = (Coat, false),
        ["coat_light"] = (Coat.Shade(0.14f), false),
        ["coat_dark"] = (Coat.Shade(-0.2f), false),
        ["cat_pad"] = (ModelColor.Hex(0x8c7480), false),
        ["cat_nose"] = (ModelColor.Hex(0x4a525b), false),
        ["cat_hem"] = (ModelColor.Hex(0x6a2f34), false),
        ["cat_cloth"] = (ModelColor.Hex(0x2c2838), false),

        // Glow.
        ["eye_amber"] = (EyeAmber, true),
        ["ember"] = (Ember, true),
        ["hot"] = (Hot, true),
        ["teal"] = (Teal, true),
        ["violet_glow"] = (VioletGlow, true),
        ["white"] = (White, true),
        ["aril"] = (ModelColor.Hex(0xd81f3a), true),
        ["cat_eye"] = (ModelColor.Hex(0x3cf06a), true),
    };

    /// <summary>The colour and glow of a palette name used by a mesh. An unknown name is a mistake in the mesh, so it fails loudly.</summary>
    public static (ModelColor Colour, bool Glow) Named(string name) =>
        ByName.TryGetValue(name, out var entry) ? entry : throw new ArgumentException($"no palette colour called {name}", nameof(name));
}

/// <summary>
/// Every model in the game. Each one is a rig written here (named parts with pivots at their joints, and anchor points) and a Sculta
/// mesh (tools/models/&lt;id&gt;.sculta, exported to Models/Meshes). Style rules: facets not curves, chunky proportions that sit well
/// beside voxels, a silhouette that tells the enemy apart at a glance, glow only where the player must look, and a triangle budget.
/// Models face -Z with their feet at y = 0.
/// </summary>
public static class ModelCatalog
{
    private static Vec3 V(double x, double y, double z) => new(x, y, z);

    private static readonly Lazy<LowPolyModel> HuskModel = new(BuildHusk);
    private static readonly Lazy<LowPolyModel> SpitterModel = new(BuildSpitter);
    private static readonly Lazy<LowPolyModel> WardenModel = new(BuildWarden);
    private static readonly Lazy<LowPolyModel> CuSithModel = new(BuildCuSith);
    private static readonly Lazy<LowPolyModel> OrbModel = new(() => BuildOrb("orb"));
    private static readonly Lazy<LowPolyModel> ReflectedOrbModel = new(() => BuildOrb("orb_reflected"));
    private static readonly Lazy<LowPolyModel> RevolverModel = new(BuildRevolver);
    private static readonly Lazy<LowPolyModel> ShotgunModel = new(BuildShotgun);
    private static readonly Lazy<LowPolyModel> ChestModel = new(BuildChest);
    private static readonly Lazy<LowPolyModel> KeyModel = new(BuildKey);
    private static readonly Lazy<LowPolyModel> SpikeTrapModel = new(BuildSpikeTrap);
    private static readonly Lazy<LowPolyModel> TorchModel = new(BuildTorch);
    private static readonly Lazy<LowPolyModel> LootHealthModel = new(BuildLootHealth);
    private static readonly Lazy<LowPolyModel> LootCleanseModel = new(BuildLootCleanse);
    private static readonly Lazy<LowPolyModel> LootStyleModel = new(BuildLootStyle);
    private static readonly Lazy<LowPolyModel> LootBloodlustModel = new(BuildLootBloodlust);
    private static readonly Lazy<LowPolyModel> LootParryModel = new(BuildLootParry);

    // ---- story: models added for the lore notes ----
    private static readonly Lazy<LowPolyModel> ScrollModel = new(BuildScroll);

    // ---- the Folk, a wanderer and vermin (relationship system) ----
    private static readonly Lazy<LowPolyModel> BrownieModel = new(BuildBrownie);
    private static readonly Lazy<LowPolyModel> SelkieModel = new(BuildSelkie);
    private static readonly Lazy<LowPolyModel> KelpieModel = new(BuildKelpie);
    private static readonly Lazy<LowPolyModel> BeanNigheModel = new(BuildBeanNighe);
    private static readonly Lazy<LowPolyModel> HareModel = new(BuildHare);
    private static readonly Lazy<LowPolyModel> VillagerModel = new(BuildVillager);
    private static readonly Lazy<LowPolyModel> CisternPoolModel = new(BuildCisternPool);

    // ---- the Wulver, fire pits and the cat, then the pedlar ----
    private static readonly Lazy<LowPolyModel> WulverModel = new(BuildWulver);
    private static readonly Lazy<LowPolyModel> FirePitModel = new(BuildFirePit);
    private static readonly Lazy<LowPolyModel> CatModel = new(BuildCat);
    private static readonly Lazy<LowPolyModel> PedlarModel = new(BuildPedlar);

    public static LowPolyModel Husk => HuskModel.Value;
    public static LowPolyModel Spitter => SpitterModel.Value;
    public static LowPolyModel Warden => WardenModel.Value;
    public static LowPolyModel CuSith => CuSithModel.Value;
    public static LowPolyModel Orb => OrbModel.Value;
    public static LowPolyModel ReflectedOrb => ReflectedOrbModel.Value;
    public static LowPolyModel Revolver => RevolverModel.Value;
    public static LowPolyModel Shotgun => ShotgunModel.Value;
    public static LowPolyModel Chest => ChestModel.Value;
    public static LowPolyModel Key => KeyModel.Value;
    public static LowPolyModel SpikeTrap => SpikeTrapModel.Value;
    public static LowPolyModel Torch => TorchModel.Value;
    public static LowPolyModel LootHealth => LootHealthModel.Value;
    public static LowPolyModel LootCleanse => LootCleanseModel.Value;
    public static LowPolyModel LootStyle => LootStyleModel.Value;
    public static LowPolyModel LootBloodlust => LootBloodlustModel.Value;
    public static LowPolyModel LootParry => LootParryModel.Value;
    public static LowPolyModel Scroll => ScrollModel.Value;
    public static LowPolyModel Brownie => BrownieModel.Value;
    public static LowPolyModel Selkie => SelkieModel.Value;
    public static LowPolyModel Kelpie => KelpieModel.Value;
    public static LowPolyModel BeanNighe => BeanNigheModel.Value;
    public static LowPolyModel Hare => HareModel.Value;
    public static LowPolyModel Villager => VillagerModel.Value;

    /// <summary>The shallow pool laid on the floor of a round cistern room, centred on the model origin.</summary>
    public static LowPolyModel CisternPool => CisternPoolModel.Value;

    public static LowPolyModel Wulver => WulverModel.Value;
    public static LowPolyModel FirePit => FirePitModel.Value;
    public static LowPolyModel Cat => CatModel.Value;
    public static LowPolyModel Pedlar => PedlarModel.Value;

    public static IReadOnlyList<LowPolyModel> All =>
    [
        Husk, Spitter, Warden, CuSith, Orb, ReflectedOrb, Revolver, Shotgun, Chest, Key, SpikeTrap, Torch,
        LootHealth, LootCleanse, LootStyle, LootBloodlust, LootParry,
        // ---- story: models added for the lore notes (append further models above this line, not below) ----
        Scroll,
        // ---- the Folk, a wanderer and vermin (relationship system; append further models above this line) ----
        Brownie, Selkie, Kelpie, BeanNighe, Hare, Villager, CisternPool,
        // ---- the Wulver: a hidden figure on a hill (append further models above this line, not below) ----
        Wulver,
        // ---- fire pits and something warm beside one (append further models above this line, not below) ----
        FirePit,
        Cat,
        // ---- the pedlar who trades on the dungeon plaza (append further models above this line, not below) ----
        Pedlar,
    ];

    public static LowPolyModel ForEnemy(EnemyKind kind) => kind switch
    {
        EnemyKind.Husk => Husk,
        EnemyKind.Spitter => Spitter,
        EnemyKind.Brownie => Brownie,
        EnemyKind.Selkie => Selkie,
        EnemyKind.Kelpie => Kelpie,
        EnemyKind.BeanNighe => BeanNighe,
        EnemyKind.Hare => Hare,
        EnemyKind.CuSith => CuSith,
        EnemyKind.Villager => Villager,
        EnemyKind.Pedlar => Pedlar,
        _ => Warden,
    };

    /// <summary>The pickup that floats out of a chest for a kind of loot. A spare key is the key model itself.</summary>
    public static LowPolyModel ForLoot(LootKind kind) => kind switch
    {
        LootKind.Health => LootHealth,
        LootKind.Cleanse => LootCleanse,
        LootKind.StyleBoost => LootStyle,
        LootKind.Bloodlust => LootBloodlust,
        LootKind.WideParry => LootParry,
        _ => Key,
    };

    // ---- Husk: a hunched, long-armed thing with claws and a lantern jaw ------------------------

    private static LowPolyModel BuildHusk()
    {
        var m = new ModelBuilder("husk");
        m.Part("torso", V(0, 0.95, 0))
            .Part("head", V(0, 1.58, -0.1), "torso")
            .Part("arm_l", V(-0.3, 1.45, -0.05), "torso")
            .Part("arm_r", V(0.3, 1.45, -0.05), "torso")
            .Part("leg_l", V(-0.13, 0.9, 0))
            .Part("leg_r", V(0.13, 0.9, 0));
        return m.Anchor("eye", V(0, 1.7, -0.25)).Build();
    }

    // ---- Cù-sìth: a grey hound-shaped thing on four stub legs ---------------------------------

    private static LowPolyModel BuildCuSith()
    {
        var m = new ModelBuilder("cu_sith");
        m.Part("body", V(0, 0.55, 0))
            .Part("head", V(0, 0.72, -0.18), "body")
            .Part("tail", V(0, 0.6, 0.2), "body")
            .Part("leg_fl", V(-0.14, 0.5, -0.14), "body")
            .Part("leg_fr", V(0.14, 0.5, -0.14), "body")
            .Part("leg_bl", V(-0.14, 0.5, 0.14), "body")
            .Part("leg_br", V(0.14, 0.5, 0.14), "body");
        return m.Anchor("eye", V(0, 0.8, -0.42)).Build();
    }

    // ---- Spitter: a floating bulb with a cannon mouth and hanging tentacles -------------------

    private static LowPolyModel BuildSpitter()
    {
        var m = new ModelBuilder("spitter");
        m.Part("body", V(0, 0.95, 0))
            .Part("mouth", V(0, 0.9, -0.3))
            .Part("tent_0", V(-0.15, 0.64, -0.1))
            .Part("tent_1", V(0.15, 0.64, -0.1))
            .Part("tent_2", V(-0.15, 0.64, 0.1))
            .Part("tent_3", V(0.15, 0.64, 0.1));
        return m.Anchor("mouth", V(0, 0.9, -0.55)).Anchor("eye", V(0, 1.05, -0.35)).Build();
    }

    // ---- Warden: a tall guardian in plate, with a burning core ---------------------------------

    private static LowPolyModel BuildWarden()
    {
        var m = new ModelBuilder("warden");
        m.Part("torso", V(0, 1.25, 0))
            .Part("head", V(0, 1.95, -0.02), "torso")
            .Part("arm_l", V(-0.5, 1.8, 0), "torso")
            .Part("arm_r", V(0.5, 1.8, 0), "torso")
            .Part("leg_l", V(-0.2, 1.07, 0))
            .Part("leg_r", V(0.2, 1.07, 0));
        return m.Anchor("core", V(0, 1.65, -0.35)).Anchor("eye", V(0, 2.07, -0.2)).Build();
    }

    // ---- projectiles -------------------------------------------------------------------------------

    private static LowPolyModel BuildOrb(string id)
    {
        var m = new ModelBuilder(id);
        m.Part("orb", V(0, 0, 0));
        return m.Build();
    }

    // ---- weapons (first person: barrel along -Z, grip below the origin) --------------------------

    private static LowPolyModel BuildRevolver()
    {
        var m = new ModelBuilder("revolver");
        m.Part("body", V(0, 0, 0))
            .Part("cylinder", V(0, 0.02, -0.04))
            .Part("hammer", V(0, 0.06, 0.04))
            .Part("gem", V(0, 0.075, -0.015));
        return m.Anchor("muzzle", V(0, 0.045, -0.31)).Build();
    }

    private static LowPolyModel BuildShotgun()
    {
        var m = new ModelBuilder("shotgun");
        m.Part("body", V(0, 0, 0))
            .Part("gem", V(0, 0.085, -0.02));
        return m.Anchor("muzzle", V(0, 0.04, -0.34)).Build();
    }

    // ---- dungeon props -----------------------------------------------------------------------------

    private static LowPolyModel BuildChest()
    {
        var m = new ModelBuilder("chest");
        m.Part("base", V(0, 0, 0))
            .Part("lid", V(0, 0.34, 0.2));
        return m.Anchor("open", V(0, 0.4, -0.1)).Build();
    }

    private static LowPolyModel BuildKey()
    {
        var m = new ModelBuilder("key");
        m.Part("key", V(0, 0.35, 0));
        return m.Build();
    }

    private static LowPolyModel BuildSpikeTrap()
    {
        var m = new ModelBuilder("spike_trap");
        m.Part("plate", V(0, 0, 0))
            .Part("spikes", V(0, 0.05, 0));
        return m.Build();
    }

    private static LowPolyModel BuildTorch()
    {
        var m = new ModelBuilder("torch");
        m.Part("bracket", V(0, 0, 0))
            .Part("flame", V(0, 0.34, -0.12));
        return m.Anchor("flame", V(0, 0.46, -0.12)).Build();
    }

    // ---- loot pickups: each kind has its own silhouette and glow colour ----------------------

    private static LowPolyModel BuildLootHealth()
    {
        // A blood vial: a glowing red body, a bone neck and a cork, banded in gold.
        var m = new ModelBuilder("loot_health");
        m.Part("vial", V(0, 0, 0));
        return m.Build();
    }

    private static LowPolyModel BuildLootCleanse()
    {
        // A teal drop over a bone dish: clean water against blood.
        var m = new ModelBuilder("loot_cleanse");
        m.Part("drop", V(0, 0, 0));
        return m.Build();
    }

    private static LowPolyModel BuildLootStyle()
    {
        // A four-pointed gold star standing in a cradle: the flashiest of the lot.
        var m = new ModelBuilder("loot_style");
        m.Part("star", V(0, 0.2, 0))
            .Part("cradle", V(0, 0, 0));
        return m.Build();
    }

    private static LowPolyModel BuildLootBloodlust()
    {
        // A fang of red crystal on a crimson base, leaning into the fight.
        var m = new ModelBuilder("loot_bloodlust");
        m.Part("fang", V(0, 0, 0));
        return m.Build();
    }

    private static LowPolyModel BuildLootParry()
    {
        // A violet shield disc with a bright boss: the same colour as the parry flash, set in a steel rim.
        var m = new ModelBuilder("loot_parry");
        m.Part("shield", V(0, 0.2, 0));
        return m.Build();
    }

    // ---- story: the scroll a lore note is written on --------------------------------------------

    private static LowPolyModel BuildScroll()
    {
        // A rolled sheet lying on its side with a half-unrolled tongue in front, tied with a red ribbon.
        var m = new ModelBuilder("scroll");
        m.Part("scroll", V(0, 0, 0))
            .Part("seal", V(0, 0.16, 0));
        return m.Build();
    }

    // ---- the Folk, a wanderer and vermin ---------------------------------------------------------------------------

    // Brownie: a small, shy household helper in a ragged hood, big ears and an apron.
    private static LowPolyModel BuildBrownie()
    {
        var m = new ModelBuilder("brownie");
        m.Part("torso", V(0, 0.5, 0))
            .Part("head", V(0, 0.78, 0), "torso")
            .Part("arm_l", V(-0.22, 0.66, 0), "torso")
            .Part("arm_r", V(0.22, 0.66, 0), "torso")
            .Part("leg_l", V(-0.09, 0.3, 0))
            .Part("leg_r", V(0.09, 0.3, 0));
        return m.Anchor("eye", V(0, 0.8, -0.15)).Build();
    }

    // Villager: a crofter in homespun wool and a pale apron, bare-headed under dark hair; the Folk's only human face.
    private static LowPolyModel BuildVillager()
    {
        var m = new ModelBuilder("villager");
        m.Part("torso", V(0, 0.84, 0))
            .Part("head", V(0, 1.4, 0), "torso")
            .Part("arm_l", V(-0.25, 1.28, 0), "torso")
            .Part("arm_r", V(0.25, 1.28, 0), "torso")
            .Part("leg_l", V(-0.1, 0.84, 0))
            .Part("leg_r", V(0.1, 0.84, 0));
        return m.Anchor("eye", V(0, 1.62, -0.13)).Build();
    }

    // Pedlar: a hooded traveller with a wide hat, a pack on his back, a staff and a lantern; the only merchant on the plaza.
    private static LowPolyModel BuildPedlar()
    {
        var m = new ModelBuilder("pedlar");
        m.Part("torso", V(0, 0.86, 0))
            .Part("head", V(0, 1.44, 0), "torso")
            .Part("arm_l", V(-0.26, 1.3, 0), "torso")
            .Part("arm_r", V(0.26, 1.3, 0), "torso")
            .Part("leg_l", V(-0.1, 0.86, 0))
            .Part("leg_r", V(0.1, 0.86, 0))
            // A staff in the left hand, tall enough to lean on. Its pivot is in model space, as the part bounds are measured there.
            .Part("staff", V(-0.3, 0.86, 0), "arm_l");
        return m.Anchor("eye", V(0, 1.66, -0.13)).Build();
    }

    // Selkie: a seal-woman in a dark sealskin cloak, flippered feet and long hair; her eyes glow the colour of the sea.
    private static LowPolyModel BuildSelkie()
    {
        var m = new ModelBuilder("selkie");
        m.Part("torso", V(0, 1.0, 0))
            .Part("head", V(0, 1.5, 0), "torso")
            .Part("arm_l", V(-0.33, 1.3, 0), "torso")
            .Part("arm_r", V(0.33, 1.3, 0), "torso")
            .Part("leg_l", V(-0.11, 0.8, 0))
            .Part("leg_r", V(0.11, 0.8, 0));
        return m.Anchor("eye", V(0, 1.52, -0.15)).Build();
    }

    // Kelpie: a black water-horse with a dripping weed mane and tail, and cold teal eyes.
    private static LowPolyModel BuildKelpie()
    {
        var m = new ModelBuilder("kelpie");
        m.Part("body", V(0, 1.05, 0))
            .Part("neck", V(0, 1.2, -0.3), "body")
            .Part("head", V(0, 1.75, -0.42), "neck")
            .Part("leg_fl", V(-0.2, 0.95, -0.32), "body")
            .Part("leg_fr", V(0.2, 0.95, -0.32), "body")
            .Part("leg_bl", V(-0.2, 0.95, 0.32), "body")
            .Part("leg_br", V(0.2, 0.95, 0.32), "body")
            .Part("tail", V(0, 1.12, 0.45), "body");
        return m.Anchor("eye", V(0, 1.85, -0.55)).Build();
    }

    // Bean Nighe: a stooped washerwoman in a green gown and hood, wringing out a pale cloth that glows faintly.
    private static LowPolyModel BuildBeanNighe()
    {
        var m = new ModelBuilder("bean_nighe");
        m.Part("torso", V(0, 0.55, 0))
            .Part("head", V(0, 1.35, -0.12), "torso")
            .Part("arm_l", V(-0.2, 1.05, -0.05), "torso")
            .Part("arm_r", V(0.2, 1.05, -0.05), "torso")
            .Part("cloth", V(0, 0.78, -0.38), "torso");
        return m.Anchor("eye", V(0, 1.38, -0.25)).Build();
    }

    // Hare: a long-eared brown hare, crouched and ready to bolt.
    private static LowPolyModel BuildHare()
    {
        var m = new ModelBuilder("hare");
        m.Part("body", V(0, 0.25, 0))
            .Part("head", V(0, 0.36, -0.2), "body")
            .Part("ear_l", V(-0.04, 0.4, -0.18), "head")
            .Part("ear_r", V(0.04, 0.4, -0.18), "head")
            .Part("leg_l", V(-0.1, 0.2, 0.1), "body")
            .Part("leg_r", V(0.1, 0.2, 0.1), "body");
        return m.Anchor("eye", V(0, 0.4, -0.3)).Build();
    }

    private static LowPolyModel BuildCisternPool()
    {
        var m = new ModelBuilder("cistern_pool");
        m.Part("water", V(0, 0, 0));
        return m.Build();
    }

    // ---- the Wulver: a wolf-headed man on a rock, holding a branch of yew ----------------------

    private static LowPolyModel BuildWulver()
    {
        var m = new ModelBuilder("wulver");
        m.Part("rock", V(0, 0, 0))
            .Part("fish", V(-0.3, 0.3, -0.72))
            .Part("body", V(0, 0.95, 0))
            .Part("head", V(0, 1.78, -0.14), "body")
            .Part("arm_l", V(-0.4, 1.55, -0.1), "body")
            .Part("arm_r", V(0.4, 1.55, -0.1), "body")
            .Part("branch", V(0.46, 1.05, -0.3), "arm_r");
        return m.Anchor("eyes", V(0, 1.85, -0.3)).Build();
    }

    // ---- the fire pit: a ring of rough stones, crossed logs and a flame of glowing gems --------

    private static LowPolyModel BuildFirePit()
    {
        var m = new ModelBuilder("fire_pit");
        m.Part("stones", V(0, 0, 0))
            .Part("logs", V(0, 0, 0))
            .Part("embers", V(0, 0.12, 0))
            .Part("flame", V(0, 0.12, 0))
            .Part("tongue_a", V(0.1, 0.12, 0.02))
            .Part("tongue_b", V(-0.09, 0.12, -0.05));
        return m.Anchor("flame", V(0, 0.45, 0)).Build();
    }

    // ---- the cat: a Russian Blue on a little stone seat with a rug, beside a fire pit -----------

    // A short, dense, silvery blue-grey coat with a faint sheen, vivid green eyes, a wedge head with big wide-set ears.
    private static LowPolyModel BuildCat()
    {
        var m = new ModelBuilder("cat");
        m.Part("hearth", V(0, 0, 0))
            .Part("body", V(0, 0.3, 0.2))
            .Part("leg_bl", V(-0.13, 0.27, 0.22), "body")
            .Part("leg_br", V(0.13, 0.27, 0.22), "body")
            .Part("leg_fl", V(-0.075, 0.3, -0.2), "body")
            .Part("leg_fr", V(0.075, 0.3, -0.2), "body")
            .Part("head", V(0, 0.4, -0.3), "body")
            // Vivid green eyes: their own part so a slow blink can close them.
            .Part("eyes", V(0, 0.42, -0.42), "head")
            .Part("ear_l", V(-0.075, 0.475, -0.31), "head")
            .Part("ear_r", V(0.075, 0.475, -0.31), "head")
            .Part("tail_1", V(0, 0.32, 0.37), "body")
            .Part("tail_2", V(0, 0.32, 0.65), "tail_1");
        return m.Anchor("eyes", V(0, 0.42, -0.42)).Build();
    }
}
