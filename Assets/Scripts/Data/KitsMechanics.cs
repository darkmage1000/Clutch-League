namespace ClutchLeague
{
    /// <summary>
    /// Mechanics pass (2026-11-23, user: "very few abilities should share designs"): 57 abilities of the 165 shared
    /// their exact mechanics (kind + effects) with another one in 26 groups. One of each group keeps its design; the
    /// others get a twist from the AbilityDef "twists" (echo, reap, grapple, chainGrow, splash, regen, refund, trail,
    /// rewind, empowerAllies, puddle, farBonus, onHitSlow, endBurst) or a different effect, and a new description.
    /// Where a twist adds damage the base power is lowered so the totals stay near where they were; win rates are then
    /// re-measured (LaunchTune). Runs after Kits().
    /// </summary>
    public static partial class Champions
    {
        static AbilityDef Ab(string name)
        {
            foreach (var c in All) foreach (var a in new[] { c.skill, c.skill2, c.ult }) if (a != null && a.name == name) return a;
            UnityEngine.Debug.LogError("Mechanics: no ability " + name);
            return new AbilityDef();
        }

        static void Mechanics()
        {
            AbilityDef a;
            // cones that slowed: Pebble Volley keeps the plain slow
            a = Ab("Cleave"); a.reap = 0.6f; a.power = 1.35f; a.desc = "A wide arc in front; slows, and cuts up to 60% deeper into the wounded.";
            a = Ab("Frost Breath"); a.echo = 1.0f; a.power = 1.0f; a.desc = "Freezing breath in front; slows hard, and a second gust follows 1 s later.";
            a = Ab("Gale Volley"); a.farBonus = 0.7f; a.power = 1.3f; a.desc = "A fan of wind arrows; slows, and hits up to 70% harder at the far end.";
            // cones that shred: Rending Claws keeps it
            a = Ab("Jaw Snap"); a.drain = 0.5f; a.desc = "Bites in front; tears 25% of armour away and heals for half the damage.";
            a = Ab("Spear Sweep"); a.knock = 1.5f; a.desc = "A long thrust in front; pierces 25% of armour and pushes everyone back.";
            // hooks: Chain Hook keeps the stun and pull
            a = Ab("Pincer Grab"); a.grapple = true; a.desc = "Snaps the first enemy hit, stuns it and pulls himself onto it.";
            a = Ab("Rivet Hook"); a.stun = 0; a.silence = 0.9f; a.desc = "Hooks the first enemy hit, reels it in and silences it for 0.9 s.";
            // chains: Storm Bolt keeps the classic
            a = Ab("Ricochet"); a.chainGrow = 0.2f; a.power = 1.05f; a.desc = "A bullet that bounces to two more enemies, 20% harder each bounce.";
            a = Ab("Arc Bolt"); a.refund = 0.4f; a.desc = "A bolt that arcs to a second enemy; each champion hit refunds 40% cooldown.";
            a = Ab("Dust Bolt"); a.slow = 0; a.silence = 0.6f; a.desc = "Glittering dust that jumps to two more enemies and silences them 0.6 s.";
            // heals and shields
            a = Ab("Petal Mend"); a.splash = 0.35f; a.slow = 0.25f; a.desc = "Heals the ally who needs it most; petals cut and slow enemies beside them.";
            a = Ab("Holy Light"); a.splash = 0.7f; a.desc = "Heals the ally most in need, sears enemies beside them; they run 25% faster.";
            a = Ab("Dawn Shield"); a.splash = 0.8f; a.silence = 0.5f; a.desc = "Shields the ally under fire; a flash burns and silences enemies beside them.";
            a = Ab("Rushing Tide"); a.selfDR = 0; a.regen = 1.2f; a.desc = "Allies nearby break free, run 50% faster and heal over the next 3 s.";
            a = Ab("Grand Finale"); a.empowerAllies = 0.6f; a.desc = "Allies nearby +50% speed and attack speed; their next hit lands 60% harder.";
            // zones
            a = Ab("Arrow Rain"); a.slow = 0; a.shred = 0.25f; a.power = 1.55f; a.desc = "A volley that keeps falling for 3 s; arrows find the gaps (armour -25%).";
            a = Ab("Flare"); a.echo = 0.9f; a.power = 1.15f; a.desc = "A flare that sets an area on fire and bursts a second time just after.";
            a = Ab("Snare Trap"); a.vuln = 0.2f; a.desc = "A hidden snare: roots for 1.3 s, then they take 20% more damage for 4 s.";
            a = Ab("Big Bertha"); a.knock = 2.5f; a.desc = "A huge shell after 1.2 s: stuns, strips armour, blasts everyone outward.";
            a = Ab("Blizzard"); a.vuln = 0.15f; a.desc = "A wide blizzard: a brief freeze, 4 s of hard slows, +15% damage taken.";
            // beams
            a = Ab("High Noon"); a.reap = 1.0f; a.power = 3.0f; a.desc = "One perfect shot through a long line; up to double damage on the wounded.";
            a = Ab("Ember Lance"); a.echo = 1.0f; a.power = 1.2f; a.desc = "A lance of fire through a line that erupts again 1 s later; they burn.";
            // dashes and movement
            a = Ab("Stampede"); a.trail = 2.5f; a.slow = 0.2f; a.desc = "Thunders through a long line, stunning everyone; the ground slows for 2.5 s.";
            a = Ab("Death Roll"); a.reap = 0.8f; a.power = 1.8f; a.desc = "Grabs and rolls one enemy: a long stun, a heal, deadlier on the wounded.";
            a = Ab("Flutter"); a.puddle = 2f; a.slow = 0.35f; a.desc = "Flutters away out of sight; dust left behind slows chasers. Next hit +50%.";
            a = Ab("Static Step"); a.rewind = 2.5f; a.desc = "Zaps away and keeps moving fast, then snaps back 2.5 s later.";
            a = Ab("Scratch"); a.refund = 0.35f; a.desc = "Claws in front; they bleed, and each champion hit refunds 35% cooldown.";
            a = Ab("Scatter Shot"); a.farBonus = -0.8f; a.power = 0.95f; a.desc = "Pellets that knock enemies back; up to 80% harder point blank.";
            // buffs / self
            a = Ab("Overclock"); a.onHitSlow = 0.15f; a.desc = "+60% attack speed and 20% speed for 4 s; every shot slows 15%.";
            a = Ab("Frozen Tomb"); a.endBurst = 1.4f; a.slow = 0.5f; a.desc = "Frozen solid for 2 s, then the ice shatters, hitting and slowing nearby.";
            // shots
            a = Ab("Bog Snare"); a.puddle = 2.5f; a.slow = 0.35f; a.desc = "Roots the first enemy hit and leaves a bog that slows for 2.5 s.";
        }
    }
}
