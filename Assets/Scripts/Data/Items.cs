using System.Collections.Generic;
using UnityEngine;

namespace ClutchLeague
{
    /// <summary>Item tiers: green = first part, blue = mid tier, purple = the finished item.</summary>
    public enum ItemTier { Green, Blue, Purple }

    /// <summary>What an item looks like in its icon (drawn in code by ItemArt).</summary>
    public enum Glyph { Sword, Dagger, Bow, Axe, Coin, Tome, Wand, Orb, Gem, Vest, Cloak, Charm, Shield, Heart, Crown, Hourglass, Fang, Lantern, Plate, Leaf }

    /// <summary>
    /// One item. Every slot builds one line: a green, upgraded into a blue that comes from it, upgraded into a purple
    /// that comes from that blue. <see cref="cost"/> is what this step costs on top of the item it upgrades;
    /// <see cref="total"/> is the whole price from nothing.
    /// </summary>
    public class ItemDef
    {
        public int index;
        public string id, name, desc;
        public ItemTier tier;
        public string from;              // the item it upgrades (null for greens)
        public int cost, total;
        public Glyph glyph;
        public Color color;
        // stats (percentages as fractions)
        public float ad, ap, attackSpeed, crit, critDmg, armorPen, magicPen, lifesteal, cdr, hp, armor, mr, critReduce, move, healPower;
        public float thorns;             // basic attacks taken: this share of the damage hits back (magic)
        public bool grievous;            // hits cut the target's healing by 40% for 3 s

        public ItemDef From => from == null ? null : Items.Get(from);
        public string TierName => tier == ItemTier.Green ? "Green" : tier == ItemTier.Blue ? "Blue" : "Purple";
    }

    /// <summary>The shop. Tuning lives here: one line per item.</summary>
    public static class Items
    {
        public static readonly List<ItemDef> All = new List<ItemDef>();
        static readonly Dictionary<string, ItemDef> byId = new Dictionary<string, ItemDef>();
        public const int Slots = 3;
        public const float GrievousCut = 0.4f, GrievousTime = 3f;

        public static ItemDef Get(string id) => byId.TryGetValue(id, out var it) ? it : null;
        public static ItemDef Get(int i) => i >= 0 && i < All.Count ? All[i] : null;

        public static readonly Color[] TierColor =
        {
            new Color(0.42f, 0.86f, 0.42f),   // green
            new Color(0.38f, 0.62f, 1f),      // blue
            new Color(0.78f, 0.45f, 1f),      // purple
        };

        /// <summary>What a blue / green can become.</summary>
        public static List<ItemDef> UpgradesOf(ItemDef it)
        {
            var l = new List<ItemDef>();
            foreach (var x in All) if (x.from == it.id) l.Add(x);
            return l;
        }

        /// <summary>The line from a green up to this item (green first).</summary>
        public static List<ItemDef> PathTo(ItemDef it)
        {
            var l = new List<ItemDef>();
            for (var x = it; x != null; x = x.From) l.Insert(0, x);
            return l;
        }

        static ItemDef I(string id, string name, ItemTier tier, string from, int cost, Glyph g, string col, string desc)
        {
            ColorUtility.TryParseHtmlString("#" + col, out var c);
            var it = new ItemDef { index = All.Count, id = id, name = name, tier = tier, from = from, cost = cost, glyph = g, color = c, desc = desc };
            All.Add(it); byId[id] = it;
            return it;
        }

        static Items()
        {
            const ItemTier G = ItemTier.Green, B = ItemTier.Blue, P = ItemTier.Purple;

            // ================================================================ GREENS (first part)
            I("long_sword", "Long Sword", G, null, 350, Glyph.Sword, "c8ccd8", "Attack damage.").ad = 10;
            I("dagger", "Dagger", G, null, 300, Glyph.Dagger, "d8c8a0", "Attack speed.").attackSpeed = 0.12f;
            I("lucky_coin", "Lucky Coin", G, null, 350, Glyph.Coin, "f0c850", "Critical strike chance.").crit = 0.1f;
            I("amp_tome", "Amp Tome", G, null, 400, Glyph.Tome, "6aa0ff", "Ability power.").ap = 15;
            I("ruby", "Ruby Crystal", G, null, 400, Glyph.Gem, "e04848", "Health.").hp = 150;
            I("cloth_vest", "Cloth Vest", G, null, 300, Glyph.Vest, "b0906a", "Armor.").armor = 15;
            I("null_cloak", "Null Cloak", G, null, 350, Glyph.Cloak, "8a6ad8", "Magic resist.").mr = 18;
            { var x = I("faerie_charm", "Faerie Charm", G, null, 300, Glyph.Charm, "7ae0d0", "Stronger heals and shields, shorter cooldowns."); x.healPower = 0.08f; x.cdr = 0.05f; }

            // ================================================================ BLUES (mid tier)
            { var x = I("serrated_dirk", "Serrated Dirk", B, "long_sword", 700, Glyph.Dagger, "a0a8c0", "Damage that cuts through armor."); x.ad = 20; x.armorPen = 0.1f; }
            { var x = I("warhammer", "Warhammer", B, "long_sword", 750, Glyph.Axe, "c09060", "Damage and shorter cooldowns."); x.ad = 22; x.cdr = 0.1f; }
            { var x = I("vampiric_scepter", "Vampiric Scepter", B, "long_sword", 550, Glyph.Fang, "c03848", "Basic attacks heal you."); x.ad = 15; x.lifesteal = 0.1f; }
            { var x = I("executioners_brand", "Executioner's Brand", B, "long_sword", 450, Glyph.Sword, "8a3028", "Your hits cut the target's healing by 40%."); x.ad = 15; x.grievous = true; }
            { var x = I("recurve_bow", "Recurve Bow", B, "dagger", 600, Glyph.Bow, "c0a070", "Lots of attack speed."); x.attackSpeed = 0.25f; }
            { var x = I("swift_blade", "Swift Blade", B, "dagger", 800, Glyph.Dagger, "f0e090", "Speed, crits and footwork."); x.attackSpeed = 0.18f; x.crit = 0.15f; x.move = 0.05f; }
            { var x = I("keen_edge", "Keen Edge", B, "lucky_coin", 850, Glyph.Sword, "f0d070", "Damage and crits."); x.ad = 15; x.crit = 0.2f; }
            { var x = I("arcane_codex", "Arcane Codex", B, "amp_tome", 700, Glyph.Tome, "8080ff", "Ability power, shorter cooldowns."); x.ap = 30; x.cdr = 0.1f; }
            { var x = I("blasting_wand", "Blasting Wand", B, "amp_tome", 600, Glyph.Wand, "4060e0", "Lots of ability power."); x.ap = 40; }
            { var x = I("void_shard", "Void Shard", B, "amp_tome", 700, Glyph.Gem, "a050d0", "Ability power that cuts through magic resist."); x.ap = 25; x.magicPen = 0.12f; }
            { var x = I("oblivion_orb", "Oblivion Orb", B, "amp_tome", 400, Glyph.Orb, "504070", "Your hits cut the target's healing by 40%."); x.ap = 25; x.grievous = true; }
            { var x = I("giants_belt", "Giant's Belt", B, "ruby", 500, Glyph.Heart, "d06040", "Lots of health."); x.hp = 380; }
            { var x = I("kindlegem", "Kindlegem", B, "ruby", 400, Glyph.Gem, "ff7040", "Health, shorter cooldowns."); x.hp = 220; x.cdr = 0.1f; }
            { var x = I("chain_vest", "Chain Vest", B, "cloth_vest", 500, Glyph.Vest, "9aa0b0", "Lots of armor."); x.armor = 40; }
            { var x = I("bramble_vest", "Bramble Vest", B, "cloth_vest", 600, Glyph.Plate, "6a8a40", "Armor; basic attacks against you hit back."); x.armor = 30; x.thorns = 0.15f; }
            { var x = I("spectres_cowl", "Spectre's Cowl", B, "null_cloak", 650, Glyph.Cloak, "6050a0", "Health and magic resist."); x.hp = 200; x.mr = 30; }
            { var x = I("negatron", "Negatron Cloak", B, "null_cloak", 550, Glyph.Cloak, "7040c0", "Lots of magic resist."); x.mr = 45; }
            { var x = I("moonstone", "Moonstone Charm", B, "faerie_charm", 600, Glyph.Charm, "c0e0ff", "Stronger heals and shields, shorter cooldowns."); x.healPower = 0.15f; x.cdr = 0.1f; x.ap = 10; }
            { var x = I("chalice", "Chalice of Grace", B, "faerie_charm", 650, Glyph.Lantern, "f0e0a0", "Ability power and stronger heals."); x.ap = 20; x.healPower = 0.12f; x.cdr = 0.08f; }

            // ================================================================ PURPLES (finished items)
            // marksmen
            { var x = I("stormbreaker", "Stormbreaker Edge", P, "keen_edge", 2000, Glyph.Sword, "ffe070", "Huge damage; crits hit even harder."); x.ad = 45; x.crit = 0.3f; x.critDmg = 0.35f; }
            { var x = I("galeforce", "Galeforce Bow", P, "recurve_bow", 1700, Glyph.Bow, "a0f0ff", "Attack speed and crits."); x.attackSpeed = 0.45f; x.crit = 0.2f; x.move = 0.04f; }
            { var x = I("phantom_strings", "Phantom Strings", P, "swift_blade", 1450, Glyph.Bow, "d0c0ff", "Crits, speed and footwork."); x.attackSpeed = 0.25f; x.crit = 0.3f; x.move = 0.1f; }
            { var x = I("crimson_fang", "Crimson Fang", P, "vampiric_scepter", 2050, Glyph.Fang, "ff4058", "Damage and a lot of lifesteal."); x.ad = 50; x.lifesteal = 0.18f; x.crit = 0.15f; }
            { var x = I("last_rites", "Last Rites", P, "serrated_dirk", 1750, Glyph.Sword, "c0c8e0", "Cuts deep through armor: for tanks."); x.ad = 35; x.armorPen = 0.35f; x.crit = 0.1f; }
            { var x = I("grievous_longbow", "Grievous Longbow", P, "executioners_brand", 1800, Glyph.Bow, "a04030", "Crits and armor pen; cuts healing."); x.ad = 30; x.crit = 0.2f; x.armorPen = 0.2f; x.grievous = true; }
            // fighters and assassins
            { var x = I("sundering_axe", "Sundering Axe", P, "warhammer", 1800, Glyph.Axe, "e08040", "Damage, health and shorter cooldowns."); x.ad = 40; x.hp = 300; x.cdr = 0.15f; }
            { var x = I("grim_waltz", "Grim Waltz", P, "warhammer", 1800, Glyph.Axe, "6a6080", "Damage, armor and cooldowns."); x.ad = 45; x.armor = 35; x.cdr = 0.15f; }
            { var x = I("titans_grip", "Titan's Grip", P, "giants_belt", 1900, Glyph.Plate, "c08050", "Damage and a lot of health."); x.ad = 35; x.hp = 450; }
            { var x = I("nightblade", "Nightblade", P, "serrated_dirk", 1850, Glyph.Dagger, "6040a0", "Assassin's blade: damage, armor pen, cooldowns."); x.ad = 55; x.armorPen = 0.18f; x.cdr = 0.15f; }
            { var x = I("ghostwind", "Ghostwind Blade", P, "serrated_dirk", 1750, Glyph.Dagger, "a0f0d0", "Damage, armor pen and speed."); x.ad = 45; x.armorPen = 0.25f; x.move = 0.1f; }
            { var x = I("ravenous_maw", "Ravenous Maw", P, "vampiric_scepter", 1950, Glyph.Fang, "d03070", "Damage, lifesteal and cooldowns."); x.ad = 50; x.lifesteal = 0.12f; x.cdr = 0.15f; }
            // mages
            { var x = I("archmage_crown", "Archmage Crown", P, "blasting_wand", 2300, Glyph.Crown, "5080ff", "The most ability power in the shop."); x.ap = 100; }
            { var x = I("abyssal_rod", "Abyssal Rod", P, "void_shard", 1800, Glyph.Wand, "8040c0", "Ability power that ignores much of their magic resist."); x.ap = 60; x.magicPen = 0.35f; }
            { var x = I("stormcall_orb", "Stormcall Orb", P, "arcane_codex", 1950, Glyph.Orb, "60c0ff", "Ability power, short cooldowns, a little speed."); x.ap = 70; x.cdr = 0.2f; x.move = 0.05f; }
            { var x = I("hourglass", "Hourglass of Ages", P, "arcane_codex", 1800, Glyph.Hourglass, "e0c060", "Ability power and armor against divers."); x.ap = 60; x.armor = 45; x.cdr = 0.1f; }
            { var x = I("plague_grimoire", "Plague Grimoire", P, "oblivion_orb", 1900, Glyph.Tome, "70a050", "Ability power and cooldowns; cuts healing."); x.ap = 60; x.cdr = 0.15f; x.grievous = true; }
            { var x = I("frostbound", "Frostbound Scepter", P, "blasting_wand", 1700, Glyph.Wand, "a0d8ff", "Ability power and health."); x.ap = 60; x.hp = 350; }
            // tanks
            { var x = I("bramble_bulwark", "Bramble Bulwark", P, "bramble_vest", 1800, Glyph.Plate, "5a8030", "Armor and health; attackers bleed and heal less."); x.armor = 70; x.hp = 300; x.thorns = 0.3f; x.grievous = true; }
            { var x = I("stoneheart", "Stoneheart Mantle", P, "chain_vest", 1900, Glyph.Shield, "8a8a90", "Armor and health; crits against you hurt far less."); x.armor = 70; x.hp = 350; x.critReduce = 0.35f; }
            { var x = I("spirit_ward", "Spirit Ward", P, "spectres_cowl", 1700, Glyph.Leaf, "60d0a0", "Health, magic resist, cooldowns."); x.hp = 450; x.mr = 60; x.cdr = 0.1f; }
            { var x = I("wildwood_veil", "Wildwood Veil", P, "negatron", 1850, Glyph.Cloak, "40a070", "Lots of magic resist, health and speed."); x.mr = 75; x.hp = 350; x.move = 0.06f; }
            { var x = I("giants_heart", "Giant's Heart", P, "giants_belt", 2100, Glyph.Heart, "ff5040", "A huge pile of health."); x.hp = 1000; }
            { var x = I("sunforge_plate", "Sunforge Plate", P, "kindlegem", 1900, Glyph.Plate, "ffa030", "Health, armor and cooldowns."); x.hp = 550; x.armor = 45; x.cdr = 0.15f; }
            // supports
            { var x = I("dawnbringer", "Dawnbringer Censer", P, "chalice", 1350, Glyph.Lantern, "fff0a0", "Ability power and much stronger heals and shields."); x.ap = 40; x.healPower = 0.25f; x.cdr = 0.15f; x.hp = 200; }
            { var x = I("ardent_lantern", "Ardent Lantern", P, "moonstone", 1300, Glyph.Lantern, "ffd080", "Heals and shields, cooldowns, ability power."); x.ap = 40; x.healPower = 0.22f; x.cdr = 0.15f; }
            { var x = I("aegis_locket", "Aegis Locket", P, "kindlegem", 1600, Glyph.Shield, "c0d0ff", "Health, armor, magic resist and stronger shields."); x.hp = 350; x.armor = 30; x.mr = 30; x.healPower = 0.15f; }

            foreach (var it in All) it.total = it.cost + (it.From != null ? it.From.total : 0);
            foreach (var it in All) if (it.from != null && Get(it.from) == null) Debug.LogError("Item builds from a missing item: " + it.id);
        }

        // ================================================================ BUILD CLASSES
        /// <summary>How a champion builds: marksman, physical assassin, bruiser, mage (and magic assassins), tank, enchanter.</summary>
        public enum Build { Marksman, Lethality, Bruiser, Mage, Tank, Enchanter }

        public static Build ClassOf(ChampDef c)
        {
            switch (c.role)
            {
                case Role.Marksman: return Build.Marksman;
                case Role.Mage: return Build.Mage;
                case Role.Assassin: return c.magic ? Build.Mage : Build.Lethality;
                case Role.Fighter: return Build.Bruiser;
                case Role.Tank: return Build.Tank;
                default: return c.Has(Tag.Frontline) ? Build.Tank : Build.Enchanter;
            }
        }

        public static string ShortClass(Build b)
        {
            switch (b)
            {
                case Build.Marksman: return "crit items";
                case Build.Lethality: return "assassin items";
                case Build.Bruiser: return "fighter items";
                case Build.Mage: return "mage items";
                case Build.Tank: return "tank items";
                default: return "support items";
            }
        }

        public static string ClassName(Build b)
        {
            switch (b)
            {
                case Build.Marksman: return "crit and attack speed";
                case Build.Lethality: return "damage and armor pen";
                case Build.Bruiser: return "damage, health and cooldowns";
                case Build.Mage: return "ability power and magic pen";
                case Build.Tank: return "health, armor and magic resist";
                default: return "heals, shields and cooldowns";
            }
        }

        /// <summary>What the enemy team is made of (drives counter-buys).</summary>
        public struct EnemyRead
        {
            public float physical;     // share of their damage dealers that hit physical, 0..1
            public int tanks, crits, sustain, divers;
        }

        public static EnemyRead Read(IEnumerable<ChampDef> enemies)
        {
            var r = new EnemyRead(); int dealers = 0, phys = 0;
            foreach (var c in enemies)
            {
                var b = ClassOf(c);
                if (b != Build.Enchanter && b != Build.Tank) { dealers++; if (!c.magic) phys++; }
                if (b == Build.Tank || c.Has(Tag.Frontline)) r.tanks++;
                if (c.role == Role.Marksman) r.crits++;
                if (c.Has(Tag.Sustain)) r.sustain++;
                if (c.Has(Tag.Dive)) r.divers++;
            }
            r.physical = dealers == 0 ? 0.5f : phys / (float)dealers;
            return r;
        }

        /// <summary>
        /// How much this purple is worth to a champion of this build against this enemy team, per gold. Stats are
        /// priced by what the build gets out of them; counter stats (armor pen vs tanks, armor vs physical teams,
        /// crit reduction vs marksmen, healing cuts vs sustain) rise with the enemy read.
        /// </summary>
        public static float Value(ItemDef it, Build b, EnemyRead r)
        {
            float v = 0;
            float armorW = 2.5f + 9f * r.physical, mrW = 2.5f + 9f * (1f - r.physical);
            int tanks = Mathf.Min(r.tanks, 3), crits = Mathf.Min(r.crits, 2), sustain = Mathf.Min(r.sustain, 3);
            switch (b)
            {
                case Build.Marksman:
                    v = it.ad * 40 + it.attackSpeed * 3600 + it.crit * 5000 + it.critDmg * 2800 + it.lifesteal * 3000 + it.armorPen * (1500 + 600 * tanks)
                      + it.move * 2500 + it.hp * 0.6f + it.armor * armorW * 0.4f + it.mr * mrW * 0.3f + it.cdr * 800;
                    break;
                case Build.Lethality:
                    v = it.ad * 48 + it.armorPen * (3200 + 500 * tanks) + it.cdr * 3200 + it.move * 3000 + it.lifesteal * 1200 + it.crit * 900
                      + it.attackSpeed * 600 + it.hp * 0.8f + it.armor * armorW * 0.6f + it.mr * mrW * 0.5f;
                    break;
                case Build.Bruiser:
                    v = it.ad * 36 + it.hp * 2.2f + it.cdr * 3200 + it.lifesteal * 2400 + it.armor * armorW + it.mr * mrW + it.armorPen * 1200
                      + it.attackSpeed * 1200 + it.move * 1800 + it.crit * 500;
                    // bruisers want damage AND staying power in one item
                    if (it.ad > 0 && it.hp + it.armor * 8f > 0) v *= 1.3f; else if (it.ad <= 0) v *= 0.7f;
                    break;
                case Build.Mage:
                    v = it.ap * 30 + it.magicPen * (2600 + 500 * tanks) + it.cdr * 3200 + it.move * 2200 + it.hp * 0.9f
                      + it.armor * armorW * (0.6f + 0.25f * r.divers) + it.mr * mrW * 0.5f;
                    break;
                case Build.Tank:
                    v = it.hp * 2.8f + it.armor * armorW * 1.6f + it.mr * mrW * 1.6f + it.cdr * 2400 + it.critReduce * 1200 * crits
                      + it.thorns * 2200 * Mathf.Max(0.3f, r.physical) + it.move * 2200 + it.healPower * 1200 + it.ad * 8;
                    break;
                default:
                    v = it.healPower * 6500 + it.cdr * 3200 + it.ap * 18 + it.hp * 1.4f + it.armor * armorW * 0.8f + it.mr * mrW * 0.8f + it.move * 2000;
                    break;
            }
            if (it.grievous) v += 250f * sustain;
            return v / Mathf.Max(1, it.total);
        }

        public static IEnumerable<ItemDef> Purples() { foreach (var it in All) if (it.tier == ItemTier.Purple) yield return it; }

        /// <summary>One line of stats for menus ("+45 AD, +30% crit, ...").</summary>
        public static string StatLine(ItemDef it)
        {
            var p = new List<string>();
            if (it.ad > 0) p.Add($"+{it.ad:0} damage");
            if (it.ap > 0) p.Add($"+{it.ap:0} ability power");
            if (it.attackSpeed > 0) p.Add($"+{it.attackSpeed * 100:0}% attack speed");
            if (it.crit > 0) p.Add($"+{it.crit * 100:0}% crit");
            if (it.critDmg > 0) p.Add($"+{it.critDmg * 100:0}% crit damage");
            if (it.armorPen > 0) p.Add($"{it.armorPen * 100:0}% armor pen");
            if (it.magicPen > 0) p.Add($"{it.magicPen * 100:0}% magic pen");
            if (it.lifesteal > 0) p.Add($"{it.lifesteal * 100:0}% lifesteal");
            if (it.cdr > 0) p.Add($"-{it.cdr * 100:0}% cooldowns");
            if (it.hp > 0) p.Add($"+{it.hp:0} health");
            if (it.armor > 0) p.Add($"+{it.armor:0} armor");
            if (it.mr > 0) p.Add($"+{it.mr:0} magic resist");
            if (it.critReduce > 0) p.Add($"crits on you -{it.critReduce * 100:0}%");
            if (it.move > 0) p.Add($"+{it.move * 100:0}% move speed");
            if (it.healPower > 0) p.Add($"+{it.healPower * 100:0}% heals and shields");
            if (it.thorns > 0) p.Add($"reflects {it.thorns * 100:0}% of basic attack damage");
            if (it.grievous) p.Add("cuts healing 40%");
            return string.Join(", ", p);
        }
    }
}
