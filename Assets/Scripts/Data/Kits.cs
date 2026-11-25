namespace ClutchLeague
{
    /// <summary>
    /// Every champion's kit (Q = skill, W = skill2, R = ult), rebuilt so no two champions play alike (2026-11-20).
    /// Each kit is built round a signature: Maribel keeps an ally alive, Varga can't die while raging, Lark's song hits
    /// the whole map, Kaida dashes twice... The mechanics (cones, beams, chains, sweeps, traps, lingering fields,
    /// knockbacks, roots, silences, fears, charms, burns, marks, stasis, cheat-death, resets) live in Abilities.cs;
    /// this file only says who gets what. Runs after the old definitions, so it replaces them.
    /// </summary>
    public static partial class Champions
    {
        static void K(string id, AbilityDef q, AbilityDef w, AbilityDef r)
        {
            var c = All.Find(x => x.id == id);
            if (c == null) { UnityEngine.Debug.LogError("Kits: no champion " + id); return; }
            c.skill = q; c.skill2 = w; c.ult = r;
        }

        static void Kits()
        {
            // ================================================================ TANKS
            K("grumhold",
                new AbilityDef { name = "Rockslide", kind = AbKind.Zone, cd = 10, range = 6.5f, radius = 2.1f, delay = 0.6f, power = 1.3f, slow = 0.4f, linger = 2f, desc = "Rocks crash down and keep tumbling for 2 s, slowing everyone inside." },
                new AbilityDef { name = "Granite Skin", kind = AbKind.Buff, cd = 14, selfDR = 0.35f, duration = 4f, cleanse = true, desc = "Shakes off all crowd control and takes 35% less damage for 4 s." },
                new AbilityDef { name = "Mountain's Call", kind = AbKind.Nova, cd = 26, radius = 3.6f, power = 1.2f, knock = -2.5f, taunt = true, stun = 1.3f, selfDR = 0.3f, duration = 3f, desc = "Drags every enemy round him in and makes them fight him." });
            Fx("Rockslide", Elem.Earth, Sig.Meteor); Fx("Granite Skin", Elem.Earth, Sig.Rage); Fx("Mountain's Call", Elem.Earth, Sig.Shout);

            K("maribel",
                new AbilityDef { name = "Aegis Toss", kind = AbKind.Shield, cd = 9, range = 6f, power = 3.0f, duration = 3f, speedUp = 0.3f, desc = "Throws a shield onto the ally under fire; they run 30% faster." },
                new AbilityDef { name = "Shield Bash", kind = AbKind.Dash, cd = 10, range = 3.5f, power = 1.1f, stun = 0.5f, knock = 2.5f, desc = "Bashes a diver away from her team." },
                new AbilityDef { name = "Last Stand", kind = AbKind.Shield, cd = 24, range = 6f, power = 2.0f, duration = 4f, revive = 4f, desc = "The ally about to die can't for 4 s: they survive at a quarter health." });
            Fx("Aegis Toss", Elem.Holy, Sig.Bubble); Fx("Shield Bash", Elem.Holy, Sig.Charge); Fx("Last Stand", Elem.Holy, Sig.Dome);

            K("thane",
                new AbilityDef { name = "Shoulder Charge", kind = AbKind.Sweep, cd = 10, range = 5f, width = 0.6f, power = 1.6f, stun = 0.9f, desc = "Charges through a line, stunning everyone in it." },
                new AbilityDef { name = "War Cry", kind = AbKind.Haste, cd = 14, radius = 5f, value = 0.3f, power = 0.25f, duration = 3f, cleanse = true, selfDR = 0.15f, desc = "Allies nearby break free of crowd control, +30% speed and 15% tougher." },
                new AbilityDef { name = "Hold the Line", kind = AbKind.Nova, cd = 25, radius = 3f, power = 1.2f, stun = 1.4f, taunt = true, selfDR = 0.5f, duration = 5f, desc = "Taunts everyone round him and halves the damage he takes for 5 s." });
            Fx("Shoulder Charge", Elem.Steel, Sig.Charge); Fx("War Cry", Elem.Blood, Sig.Shout); Fx("Hold the Line", Elem.Blood, Sig.Shout);

            K("ironjaw",
                new AbilityDef { name = "Iron Lunge", kind = AbKind.Dash, cd = 10, range = 6f, power = 1.3f, root = 1.4f, desc = "Lunges onto a target and pins it in place (root)." },
                new AbilityDef { name = "Jaw Snap", kind = AbKind.Cone, cd = 8, radius = 2.4f, arc = 35f, power = 1.5f, shred = 0.25f, desc = "Bites in front; tears 25% of armour away." },
                new AbilityDef { name = "Death Roll", kind = AbKind.Dash, cd = 24, range = 4f, power = 2.2f, stun = 1.5f, drain = 0.6f, desc = "Grabs one enemy and rolls: a long stun, and he heals off the damage." });
            Fx("Iron Lunge", Elem.Water, Sig.Charge); Fx("Jaw Snap", Elem.Water, Sig.DeathRoll); Fx("Death Roll", Elem.Water, Sig.DeathRoll);

            K("basalt",
                new AbilityDef { name = "Boulder Hurl", kind = AbKind.Shot, cd = 10, range = 7f, width = 0.7f, power = 1.5f, stun = 0.6f, knock = 2f, speed = 12f, desc = "A boulder that knocks the first enemy hit back." },
                new AbilityDef { name = "Stone Ward", kind = AbKind.Zone, cd = 12, range = 6f, radius = 1.6f, power = 0.8f, root = 1.6f, trap = 8f, desc = "Sets a stone that roots whoever steps on it (armed 8 s)." },
                new AbilityDef { name = "Tectonic Slam", kind = AbKind.Nova, cd = 24, radius = 3.2f, power = 1.9f, stun = 1.2f, knock = 3f, desc = "Slams the ground: everyone round him is stunned and thrown away." });
            Fx("Boulder Hurl", Elem.Earth, Sig.Stones); Fx("Stone Ward", Elem.Earth, Sig.Petrify); Fx("Tectonic Slam", Elem.Earth, Sig.Slam);

            K("gorehorn",
                new AbilityDef { name = "Gore", kind = AbKind.Dash, cd = 9, range = 5.5f, power = 1.6f, knock = 0f, vuln = 0.15f, stun = 0.6f, desc = "Gores a target: a short stun, and it takes 15% more damage for 4 s." },
                new AbilityDef { name = "Thick Hide", kind = AbKind.Buff, cd = 14, selfDR = 0.35f, duration = 4f, speedUp = 0.3f, desc = "35% tougher and 30% faster for 4 s." },
                new AbilityDef { name = "Stampede", kind = AbKind.Sweep, cd = 26, range = 9f, width = 1.0f, power = 2.1f, stun = 1.1f, desc = "Thunders a long way through a line, stunning everything in it." });
            Fx("Gore", Elem.Earth, Sig.Charge); Fx("Thick Hide", Elem.Earth, Sig.Rage); Fx("Stampede", Elem.Earth, Sig.Slam);

            K("frostmaw",
                new AbilityDef { name = "Frost Breath", kind = AbKind.Cone, cd = 8, radius = 3.6f, arc = 35f, power = 1.3f, slow = 0.45f, desc = "Freezing breath in front; slows hard." },
                new AbilityDef { name = "Frozen Ground", kind = AbKind.Zone, cd = 13, range = 6f, radius = 2.4f, delay = 0.5f, power = 0.8f, slow = 0.4f, root = 0.4f, linger = 3f, desc = "Ices an area for 3 s: feet freeze to the ground (root) and stay slowed." },
                new AbilityDef { name = "Avalanche", kind = AbKind.Zone, cd = 25, range = 7f, radius = 3.2f, delay = 0.8f, power = 1.8f, stun = 1.4f, knock = 2f, desc = "Brings the mountain down: stuns and scatters an area." });
            Fx("Frost Breath", Elem.Wind, Sig.Wave); Fx("Frozen Ground", Elem.Water, Sig.Petrify); Fx("Avalanche", Elem.Earth, Sig.Meteor);

            K("ironveil",
                new AbilityDef { name = "Veil Strike", kind = AbKind.Dash, cd = 9, range = 4f, power = 1.4f, silence = 1.5f, desc = "Steps in and strikes; the target is silenced for 1.5 s." },
                new AbilityDef { name = "Phalanx", kind = AbKind.Nova, cd = 12, radius = 2.4f, power = 0.8f, root = 0.9f, selfDR = 0.3f, duration = 3f, desc = "Locks his guard: everyone close is rooted, he takes 30% less damage." },
                new AbilityDef { name = "Iron Oath", kind = AbKind.Shield, cd = 26, power = 2.6f, duration = 4f, global = true, desc = "Shields every ally, anywhere on the map." });
            Fx("Veil Strike", Elem.Steel, Sig.Charge); Fx("Phalanx", Elem.Steel, Sig.Shout); Fx("Iron Oath", Elem.Holy, Sig.Dome);

            K("tidewall",
                new AbilityDef { name = "Pincer Grab", kind = AbKind.Hook, cd = 11, range = 5.5f, width = 0.55f, power = 1.5f, stun = 0.7f, speed = 13f, desc = "Snaps the first enemy hit and drags it in." },
                new AbilityDef { name = "Shell Up", kind = AbKind.Stasis, cd = 14, duration = 1.5f, selfHeal = 0.12f, desc = "Hides in his shell: untouchable for 1.5 s and heals 12%." },
                new AbilityDef { name = "Tsunami Crash", kind = AbKind.Leap, cd = 26, range = 7f, radius = 3f, power = 2.1f, slow = 0.5f, knock = 0f, stun = 1.0f, desc = "Rides a wave into a group: stuns and slows it." });
            Fx("Pincer Grab", Elem.Water, Sig.Hook); Fx("Shell Up", Elem.Water, Sig.Dome); Fx("Tsunami Crash", Elem.Water, Sig.Wave);

            // ================================================================ FIGHTERS
            K("kord",
                new AbilityDef { name = "Gap Hammer", kind = AbKind.Dash, cd = 8, range = 4.5f, power = 1.4f, stun = 0.4f, drain = 0.4f, desc = "Closes the gap with a hammer blow; heals for 40% of it." },
                new AbilityDef { name = "Quake Stomp", kind = AbKind.Nova, cd = 9, radius = 2.2f, power = 1.2f, slow = 0.4f, vuln = 0.2f, desc = "Stomps the ground: everyone close is slowed and takes 20% more damage." },
                new AbilityDef { name = "Rampage", kind = AbKind.Buff, cd = 24, value = 0.6f, selfHeal = 0.35f, duration = 6f, cleanse = true, desc = "Breaks free; +60% attack speed and 35% lifesteal for 6 s." });
            Fx("Gap Hammer", Elem.Earth, Sig.Charge); Fx("Quake Stomp", Elem.Earth, Sig.Slam); Fx("Rampage", Elem.Blood, Sig.Rage);

            K("sable",
                new AbilityDef { name = "Cleave", kind = AbKind.Cone, cd = 6, radius = 2.6f, arc = 70f, power = 1.5f, slow = 0.3f, desc = "A wide greatsword arc in front; slows." },
                new AbilityDef { name = "Lunging Cut", kind = AbKind.Sweep, cd = 9, range = 4f, width = 0.6f, power = 1.2f, slow = 0.3f, desc = "Cuts through everyone in a short line." },
                new AbilityDef { name = "Whirlwind", kind = AbKind.Nova, cd = 22, radius = 3f, power = 1.6f, selfHeal = 0.3f, charges = 2, desc = "Three spins in a row, each healing her for 30% of the damage." });
            Fx("Cleave", Elem.Steel, Sig.Whirl); Fx("Lunging Cut", Elem.Steel, Sig.Lunge); Fx("Whirlwind", Elem.Steel, Sig.Whirl);

            K("brakka",
                new AbilityDef { name = "Skull Rush", kind = AbKind.Dash, cd = 11, range = 5f, power = 1.1f, stun = 1.0f, shred = 0.2f, desc = "Headbutt: stuns 1 s and cracks 20% of armour." },
                new AbilityDef { name = "Ground Pound", kind = AbKind.Nova, cd = 10, radius = 2.6f, power = 1.1f, stun = 0.5f, knock = -1.5f, desc = "Pounds the ground, pulling everyone close into him." },
                new AbilityDef { name = "Meteor Leap", kind = AbKind.Leap, cd = 24, range = 7f, radius = 2.5f, power = 2.2f, stun = 0.8f, burn = 0.6f, desc = "Leaps into a group and lands in flames: stuns and burns." });
            Fx("Skull Rush", Elem.Earth, Sig.Charge); Fx("Ground Pound", Elem.Earth, Sig.Slam); Fx("Meteor Leap", Elem.Fire, Sig.Slam);

            K("varga",
                new AbilityDef { name = "Bloodspin", kind = AbKind.Nova, cd = 7, radius = 2.2f, power = 1.4f, selfHeal = 0.5f, desc = "Spins her axes; heals for half the damage." },
                new AbilityDef { name = "Axe Throw", kind = AbKind.Shot, cd = 8, range = 6f, width = 0.5f, power = 1.0f, slow = 0.3f, pierce = true, returns = true, speed = 15f, desc = "An axe that flies out and back, cutting everything twice." },
                new AbilityDef { name = "Undying Rage", kind = AbKind.Buff, cd = 26, value = 0.8f, selfHeal = 0.25f, duration = 5f, revive = 5f, desc = "+80% attack speed and lifesteal; she can't die for 5 s." });
            Fx("Bloodspin", Elem.Blood, Sig.Whirl); Fx("Axe Throw", Elem.Blood, Sig.Daggers); Fx("Undying Rage", Elem.Blood, Sig.Rage);

            K("rook",
                new AbilityDef { name = "Spear Rush", kind = AbKind.Dash, cd = 8, range = 5.5f, power = 1.3f, slow = 0.4f, mark = 0.5f, desc = "Charges with his spear and marks the target: his next hit on it deals extra." },
                new AbilityDef { name = "Spear Sweep", kind = AbKind.Cone, cd = 8, radius = 3.4f, arc = 22f, power = 1.3f, shred = 0.25f, desc = "A long thrust in front; armour pierced 25%." },
                new AbilityDef { name = "Final Thrust", kind = AbKind.Execute, cd = 22, range = 3f, power = 2.3f, resetOnKill = true, desc = "Huge thrust, more on a wounded target. A kill brings it straight back." });
            Fx("Spear Rush", Elem.Steel, Sig.Charge); Fx("Spear Sweep", Elem.Steel, Sig.Lunge); Fx("Final Thrust", Elem.Steel, Sig.Lunge);

            K("ruskar",
                new AbilityDef { name = "Lunge Bite", kind = AbKind.Dash, cd = 7, range = 5f, power = 1.3f, slow = 0.3f, burn = 0.5f, desc = "Leaps and bites; the wound bleeds for 3 s." },
                new AbilityDef { name = "Howl", kind = AbKind.Nova, cd = 14, radius = 3f, power = 0.6f, fear = 1.0f, desc = "A howl that sends everyone close fleeing in terror." },
                new AbilityDef { name = "Blood Moon", kind = AbKind.Buff, cd = 24, value = 0.9f, selfHeal = 0.3f, selfDR = 0.15f, duration = 6f, speedUp = 0.3f, desc = "+90% attack speed, lifesteal, toughness and speed for 6 s." });
            Fx("Lunge Bite", Elem.Blood, Sig.Dive); Fx("Howl", Elem.Sound, Sig.Shout); Fx("Blood Moon", Elem.Blood, Sig.Rage);

            K("kaida",
                new AbilityDef { name = "Glaive Thrust", kind = AbKind.Beam, cd = 6, range = 4.5f, width = 0.5f, power = 1.4f, shred = 0.15f, desc = "Thrusts the glaive through everyone in a line, piercing armour." },
                new AbilityDef { name = "Crescent Step", kind = AbKind.Sweep, cd = 11, range = 5f, width = 0.6f, power = 1.0f, charges = 1, desc = "Dances through a line, and again." },
                new AbilityDef { name = "Thousand Cuts", kind = AbKind.Nova, cd = 22, radius = 3.2f, power = 2.6f, slow = 0.4f, knock = -1.5f, desc = "A storm of cuts that drags everyone near into her reach." });
            Fx("Glaive Thrust", Elem.Wind, Sig.Lunge); Fx("Crescent Step", Elem.Wind, Sig.Lunge); Fx("Thousand Cuts", Elem.Wind, Sig.Whirl);

            K("torvald",
                new AbilityDef { name = "Thunder Axe", kind = AbKind.Chain, cd = 9, range = 5f, chains = 2, power = 1.7f, slow = 0.3f, desc = "A thrown axe of lightning that jumps to two more enemies." },
                new AbilityDef { name = "Storm Guard", kind = AbKind.Nova, cd = 12, radius = 2.5f, power = 1.3f, stun = 0.5f, selfDR = 0.3f, duration = 3f, desc = "Slams his shield down in a burst of lightning: everyone close is stunned briefly and he takes 30% less damage for 3 s." },
                new AbilityDef { name = "Ragnarok", kind = AbKind.Leap, cd = 24, range = 6.5f, radius = 2.8f, power = 2.3f, stun = 1.0f, vuln = 0.2f, desc = "Leaps in with the storm: stuns, and everyone hit takes 20% more damage." });
            Fx("Thunder Axe", Elem.Lightning, Sig.Bolt); Fx("Storm Guard", Elem.Lightning, Sig.Slam); Fx("Ragnarok", Elem.Lightning, Sig.Slam);

            K("mako",
                new AbilityDef { name = "Riptide", kind = AbKind.Sweep, cd = 9, range = 5.5f, width = 0.7f, power = 1.3f, knock = -1.5f, desc = "Surges through a line, dragging everyone with him." },
                new AbilityDef { name = "Feeding Frenzy", kind = AbKind.Buff, cd = 13, value = 0.6f, selfHeal = 0.3f, duration = 4f, desc = "+60% attack speed and 30% lifesteal for 4 s." },
                new AbilityDef { name = "Jaws", kind = AbKind.Execute, cd = 22, range = 2.5f, power = 2.6f, drain = 0.6f, desc = "A huge bite, more on a wounded target; heals for most of it." });
            Fx("Riptide", Elem.Water, Sig.Charge); Fx("Feeding Frenzy", Elem.Blood, Sig.Rage); Fx("Jaws", Elem.Water, Sig.DeathRoll);

            // ================================================================ ASSASSINS
            K("nyx",
                new AbilityDef { name = "Shadowstep", kind = AbKind.Blink, cd = 8, range = 6f, power = 2.2f, stealth = 1f, desc = "Blinks behind a target, strikes, vanishes for 1 s." },
                new AbilityDef { name = "Shadow Dagger", kind = AbKind.Shot, cd = 8, range = 6f, width = 0.4f, power = 1.7f, silence = 1.0f, speed = 18f, desc = "A shadow blade that silences the first enemy hit." },
                new AbilityDef { name = "Death Mark", kind = AbKind.Execute, cd = 20, range = 2.5f, power = 2.1f, mark = 2.0f, debuffTime = 3f, desc = "A heavy strike that marks: her next hit within 3 s detonates it." });
            Fx("Shadowstep", Elem.Shadow, Sig.Blink); Fx("Shadow Dagger", Elem.Shadow, Sig.Daggers); Fx("Death Mark", Elem.Shadow, Sig.Mark);

            K("kestrel",
                new AbilityDef { name = "Talon Dive", kind = AbKind.Dash, cd = 7, range = 5.5f, power = 1.6f, charges = 1, desc = "Dives onto a target, and can dive again." },
                new AbilityDef { name = "Rending Claws", kind = AbKind.Cone, cd = 10, radius = 2.2f, arc = 60f, power = 1.2f, shred = 0.3f, desc = "Rakes everything in front, tearing 30% of armour away." },
                new AbilityDef { name = "Flurry", kind = AbKind.Buff, cd = 20, value = 1.2f, duration = 4f, speedUp = 0.3f, desc = "+120% attack speed and 30% speed for 4 s." });
            Fx("Talon Dive", Elem.Blood, Sig.Dive); Fx("Rending Claws", Elem.Blood, Sig.Daggers); Fx("Flurry", Elem.Wind, Sig.Speed);

            K("shiv",
                new AbilityDef { name = "Venom Fan", kind = AbKind.Cone, cd = 7, radius = 4.5f, arc = 25f, power = 1.2f, slow = 0.35f, burn = 0.6f, desc = "A fan of poisoned daggers; the poison keeps working for 3 s." },
                new AbilityDef { name = "Toxic Lunge", kind = AbKind.Dash, cd = 9, range = 4.5f, power = 1.3f, vuln = 0.2f, desc = "Lunges with poisoned blades: the target takes 20% more damage." },
                new AbilityDef { name = "Smoke Cloud", kind = AbKind.Nova, cd = 22, radius = 3f, power = 1.0f, slow = 0.5f, slowDur = 3f, burn = 1.2f, burnTime = 4f, stealth = 2f, desc = "A cloud of poison round her; heavy poison, and she vanishes for 2 s." });
            Fx("Venom Fan", Elem.Poison, Sig.Daggers); Fx("Toxic Lunge", Elem.Poison, Sig.Dive); Fx("Smoke Cloud", Elem.Poison, Sig.Smoke);

            K("vesper",
                new AbilityDef { name = "Umbral Knife", kind = AbKind.Shot, cd = 7, range = 7f, width = 0.45f, power = 1.3f, mark = 0.9f, speed = 17f, desc = "A dusk knife that marks: her next hit on the target deals extra." },
                new AbilityDef { name = "Dusk Step", kind = AbKind.Blink, cd = 12, range = 6.5f, power = 1.2f, fear = 0.8f, stealth = 0.6f, desc = "Blinks behind a target and terrifies it." },
                new AbilityDef { name = "Nightfall", kind = AbKind.Nova, cd = 22, radius = 3f, power = 2.9f, slow = 0.4f, resetOnKill = true, desc = "Shadow bursts round her. A kill brings it straight back." });
            Fx("Umbral Knife", Elem.Shadow, Sig.Daggers); Fx("Dusk Step", Elem.Shadow, Sig.Blink); Fx("Nightfall", Elem.Shadow, Sig.Nightfall);

            K("quill",
                new AbilityDef { name = "Quill Dash", kind = AbKind.Sweep, cd = 7, range = 6f, width = 0.5f, power = 1.8f, desc = "Rolls through everyone in a line." },
                new AbilityDef { name = "Spine Burst", kind = AbKind.Nova, cd = 9, radius = 2.2f, power = 1.2f, slow = 0.4f, shred = 0.15f, desc = "Spines all round: slows and pierces armour." },
                new AbilityDef { name = "Needle Storm", kind = AbKind.Nova, cd = 20, radius = 2.8f, power = 1.7f, charges = 2, stealth = 1f, desc = "Three bursts of needles in a row, vanishing after each." });
            Fx("Quill Dash", Elem.Nature, Sig.Dive); Fx("Spine Burst", Elem.Nature, Sig.Quills); Fx("Needle Storm", Elem.Nature, Sig.Quills);

            K("wisp",
                new AbilityDef { name = "Phase Strike", kind = AbKind.Blink, cd = 9, range = 6f, power = 1.5f, silence = 1.0f, stealth = 0.8f, desc = "Phases behind a target, strikes and silences it." },
                new AbilityDef { name = "Spirit Bolt", kind = AbKind.Shot, cd = 8, range = 6.5f, width = 0.45f, power = 1.2f, pierce = true, returns = true, speed = 18f, desc = "A bolt of spirit fire that flies through and back again." },
                new AbilityDef { name = "Soul Rend", kind = AbKind.Execute, cd = 20, range = 3f, power = 2.6f, fear = 1.0f, desc = "Tears at the soul, more on a wounded target; survivors flee in terror." });
            Fx("Phase Strike", Elem.Shadow, Sig.Blink); Fx("Spirit Bolt", Elem.Arcane, Sig.Bolt); Fx("Soul Rend", Elem.Shadow, Sig.Mark);

            K("razi",
                new AbilityDef { name = "Sand Dash", kind = AbKind.Dash, cd = 7, range = 5.5f, power = 1.6f, speedUp = 0.4f, duration = 2f, desc = "Darts onto a target and keeps moving: +40% speed for 2 s." },
                new AbilityDef { name = "Blinding Sand", kind = AbKind.Cone, cd = 12, radius = 3f, arc = 40f, power = 0.9f, silence = 1.2f, desc = "Sand in the eyes: everyone in front is silenced." },
                new AbilityDef { name = "Mirage Cut", kind = AbKind.Blink, cd = 20, range = 7f, power = 2.4f, stealth = 1.0f, resetOnKill = true, desc = "Reappears behind a target from a mirage. A kill brings it straight back." });
            Fx("Sand Dash", Elem.Earth, Sig.Dive); Fx("Blinding Sand", Elem.Earth, Sig.Smoke); Fx("Mirage Cut", Elem.Earth, Sig.Blink);

            K("moth",
                new AbilityDef { name = "Dust Bolt", kind = AbKind.Chain, cd = 7, range = 6.5f, chains = 2, power = 1.3f, slow = 0.25f, desc = "Glittering dust that jumps to two more enemies." },
                new AbilityDef { name = "Flutter", kind = AbKind.Tumble, cd = 9, range = 3f, value = 0.5f, stealth = 0.8f, desc = "Flutters away from danger and out of sight; next hit +50%." },
                new AbilityDef { name = "Lamplight Lure", kind = AbKind.Nova, cd = 22, radius = 3.2f, power = 2.6f, charm = 1.2f, desc = "A blaze of lamplight: everyone near walks helplessly to her." });
            Fx("Dust Bolt", Elem.Sun, Sig.Bolt); Fx("Flutter", Elem.Wind, Sig.Roll); Fx("Lamplight Lure", Elem.Sun, Sig.Quills);

            K("kirra",
                new AbilityDef { name = "Pounce", kind = AbKind.Dash, cd = 6, range = 5.5f, power = 1.7f, resetOnKill = true, desc = "Pounces onto a target. A kill brings it straight back." },
                new AbilityDef { name = "Scratch", kind = AbKind.Cone, cd = 9, radius = 2.2f, arc = 50f, power = 1.0f, burn = 0.8f, desc = "Claws in front; the scratches bleed for 3 s." },
                new AbilityDef { name = "Nine Lives", kind = AbKind.Stasis, cd = 22, duration = 1.2f, selfHeal = 0.3f, speedUp = 0.5f, desc = "Spends a life: untouchable for 1.2 s, heals 30%, then runs 50% faster." });
            Fx("Pounce", Elem.Blood, Sig.Dive); Fx("Scratch", Elem.Blood, Sig.Daggers); Fx("Nine Lives", Elem.Shadow, Sig.Smoke);

            // ================================================================ MARKSMEN
            K("orrin",
                new AbilityDef { name = "Piercing Arrow", kind = AbKind.Beam, cd = 7, range = 9f, width = 0.45f, power = 1.5f, desc = "An arrow so fast it is already through everyone in the line." },
                new AbilityDef { name = "Pinning Shot", kind = AbKind.Shot, cd = 10, range = 8f, width = 0.45f, power = 1.1f, root = 1.2f, speed = 18f, desc = "Pins the first enemy hit to the ground (root)." },
                new AbilityDef { name = "Arrow Rain", kind = AbKind.Zone, cd = 22, range = 9f, radius = 3f, delay = 0.6f, power = 1.4f, slow = 0.4f, linger = 3f, desc = "A volley that keeps falling on an area for 3 s." });
            Fx("Piercing Arrow", Elem.Nature, Sig.Arrow); Fx("Pinning Shot", Elem.Nature, Sig.Arrow); Fx("Arrow Rain", Elem.Nature, Sig.ArrowRain);

            K("pip",
                new AbilityDef { name = "Overclock", kind = AbKind.Buff, cd = 10, value = 0.6f, duration = 4f, speedUp = 0.2f, desc = "+60% attack speed and 20% speed for 4 s." },
                new AbilityDef { name = "Shock Mine", kind = AbKind.Zone, cd = 12, range = 6f, radius = 1.6f, power = 1.4f, stun = 0.8f, trap = 10f, desc = "A mine that waits 10 s for someone to step on it; stuns." },
                new AbilityDef { name = "Gatling", kind = AbKind.Buff, cd = 24, value = 1.2f, duration = 5f, cleanse = true, desc = "Shakes off crowd control; +120% attack speed for 5 s." });
            Fx("Overclock", Elem.Lightning, Sig.Speed); Fx("Shock Mine", Elem.Lightning, Sig.Storm); Fx("Gatling", Elem.Lightning, Sig.Speed);

            K("silas",
                new AbilityDef { name = "Tumble", kind = AbKind.Tumble, cd = 7, range = 3f, value = 0.6f, stealth = 0.5f, desc = "Rolls out of reach and out of sight; next shot +60%." },
                new AbilityDef { name = "Flash Bang", kind = AbKind.Zone, cd = 11, range = 7f, radius = 1.8f, delay = 0.4f, power = 0.9f, silence = 1.2f, desc = "A grenade that silences everyone it catches." },
                new AbilityDef { name = "Longshot", kind = AbKind.Execute, cd = 24, range = 13f, power = 2.4f, knock = 1.5f, desc = "A cross-map shot, more on a wounded target; blasts it back." });
            Fx("Tumble", Elem.Earth, Sig.Roll); Fx("Flash Bang", Elem.Steel, Sig.Flare); Fx("Longshot", Elem.Steel, Sig.Longshot);

            K("cinder",
                new AbilityDef { name = "Flare", kind = AbKind.Zone, cd = 7, range = 8f, radius = 1.8f, delay = 0.5f, power = 1.55f, burn = 0.8f, desc = "A flare that sets an area on fire; it keeps burning 3 s." },
                new AbilityDef { name = "Scatter Shot", kind = AbKind.Cone, cd = 9, radius = 4f, arc = 25f, power = 1.2f, slow = 0.3f, knock = 1.2f, desc = "A spread of pellets in front that knocks enemies back." },
                new AbilityDef { name = "Firestorm", kind = AbKind.Zone, cd = 22, range = 9f, radius = 3.4f, delay = 0.8f, power = 1.6f, linger = 3f, desc = "Rains fire on a wide area that burns for 3 s." });
            Fx("Flare", Elem.Fire, Sig.Flare); Fx("Scatter Shot", Elem.Fire, Sig.Daggers); Fx("Firestorm", Elem.Fire, Sig.Firestorm);

            K("lark",
                new AbilityDef { name = "Long Note", kind = AbKind.Shot, cd = 8, range = 11f, width = 0.4f, power = 2.0f, speed = 20f, desc = "A shot from further than anyone else can reach." },
                new AbilityDef { name = "Lullaby", kind = AbKind.Zone, cd = 12, range = 7f, radius = 2f, delay = 0.6f, power = 0.5f, fear = 1.2f, desc = "A haunting song: everyone in the area wanders away from her." },
                new AbilityDef { name = "Crescendo", kind = AbKind.Global, cd = 26, power = 1.4f, slow = 0.4f, desc = "A note every enemy in sight hears: hits and slows them all, anywhere." });
            Fx("Long Note", Elem.Sound, Sig.Note); Fx("Lullaby", Elem.Sound, Sig.Notes); Fx("Crescendo", Elem.Sound, Sig.Notes);

            K("juniper",
                new AbilityDef { name = "Pebble Volley", kind = AbKind.Cone, cd = 7, radius = 5f, arc = 20f, power = 1.3f, slow = 0.3f, desc = "A spray of stones in front; slows." },
                new AbilityDef { name = "Snare Trap", kind = AbKind.Zone, cd = 11, range = 6f, radius = 1.5f, power = 0.8f, root = 1.3f, trap = 12f, charges = 0, desc = "Sets a hidden snare that roots whoever steps in for 1.3 s." },
                new AbilityDef { name = "Bramble Field", kind = AbKind.Zone, cd = 24, range = 8f, radius = 3f, delay = 0.6f, power = 1.0f, root = 0.5f, linger = 4f, desc = "Brambles grow over an area and hold everyone inside for 4 s." });
            Fx("Pebble Volley", Elem.Earth, Sig.Daggers); Fx("Snare Trap", Elem.Nature, Sig.Bog); Fx("Bramble Field", Elem.Nature, Sig.Bog);

            K("gale",
                new AbilityDef { name = "Wind Step", kind = AbKind.Tumble, cd = 6, range = 3.5f, value = 1.0f, speedUp = 0.3f, desc = "Rides the wind away and keeps the speed; next shot +100%." },
                new AbilityDef { name = "Gale Volley", kind = AbKind.Cone, cd = 8, radius = 5.5f, arc = 22f, power = 1.6f, slow = 0.3f, desc = "A fan of wind arrows in front of her; everyone hit is slowed." },
                new AbilityDef { name = "Skybreaker", kind = AbKind.Beam, cd = 18, range = 12f, width = 0.7f, power = 3.4f, knock = 0f, slow = 0.4f, desc = "A shot that splits the sky: everyone in a long line is hit and slowed." });
            Fx("Wind Step", Elem.Wind, Sig.Roll); Fx("Gale Volley", Elem.Wind, Sig.Daggers); Fx("Skybreaker", Elem.Wind, Sig.Beam);

            K("rivet",
                new AbilityDef { name = "Cannonball", kind = AbKind.Zone, cd = 8, range = 8f, radius = 1.7f, delay = 0.6f, power = 1.8f, knock = 1.5f, desc = "A cannonball that blasts everyone in the area apart." },
                new AbilityDef { name = "Recoil", kind = AbKind.Tumble, cd = 10, range = 3f, value = 0.5f, desc = "Fires the cannon at the floor and flies back; next shot +50%." },
                new AbilityDef { name = "Big Bertha", kind = AbKind.Zone, cd = 24, range = 11f, radius = 3f, delay = 1.2f, power = 3.6f, stun = 0.8f, shred = 0.3f, desc = "The big gun: a huge shell after 1.2 s; stuns and strips armour." });
            Fx("Cannonball", Elem.Fire, Sig.Flare); Fx("Recoil", Elem.Fire, Sig.Roll); Fx("Big Bertha", Elem.Fire, Sig.Meteor);

            K("saffi",
                new AbilityDef { name = "Fan the Hammer", kind = AbKind.Cone, cd = 10, radius = 4.5f, arc = 30f, power = 1.2f, charges = 2, desc = "Three quick blasts of the revolver in front." },
                new AbilityDef { name = "Ricochet", kind = AbKind.Chain, cd = 8, range = 7f, chains = 2, power = 1.3f, desc = "A bullet that bounces off two more enemies." },
                new AbilityDef { name = "High Noon", kind = AbKind.Beam, cd = 24, range = 11f, width = 0.4f, power = 3.5f, desc = "One perfect shot through everything in a long line." });
            Fx("Fan the Hammer", Elem.Steel, Sig.Daggers); Fx("Ricochet", Elem.Steel, Sig.Arrow); Fx("High Noon", Elem.Sun, Sig.Beam);

            // ================================================================ MAGES
            K("isolde",
                new AbilityDef { name = "Fireball", kind = AbKind.Zone, cd = 6, range = 7f, radius = 1.6f, delay = 0.5f, power = 2.0f, burn = 0.5f, desc = "A fireball bursts on an area and keeps it burning." },
                new AbilityDef { name = "Flame Wave", kind = AbKind.Cone, cd = 9, radius = 4f, arc = 35f, power = 1.4f, burn = 0.4f, desc = "A wave of fire in front of her." },
                new AbilityDef { name = "Meteor", kind = AbKind.Zone, cd = 26, range = 8f, radius = 3.2f, delay = 1.2f, power = 4.2f, stun = 1.0f, desc = "A huge meteor after 1.2 s; stuns." });
            Fx("Fireball", Elem.Fire, Sig.Fireball); Fx("Flame Wave", Elem.Fire, Sig.Wave); Fx("Meteor", Elem.Fire, Sig.Meteor);

            K("corvin",
                new AbilityDef { name = "Storm Bolt", kind = AbKind.Chain, cd = 8, range = 7f, chains = 3, power = 1.5f, desc = "Lightning that jumps between up to four enemies." },
                new AbilityDef { name = "Static Field", kind = AbKind.Nova, cd = 11, radius = 2.4f, power = 1.1f, slow = 0.4f, silence = 0.8f, desc = "Shocks everyone round him: slowed and silenced." },
                new AbilityDef { name = "Thunderhead", kind = AbKind.Zone, cd = 24, range = 8f, radius = 3.5f, delay = 0.6f, power = 3.0f, stun = 0.8f, vuln = 0.2f, desc = "A lightning storm: stuns, and everyone hit takes 20% more damage." });
            Fx("Storm Bolt", Elem.Lightning, Sig.Bolt); Fx("Static Field", Elem.Lightning, Sig.Storm); Fx("Thunderhead", Elem.Lightning, Sig.Storm);

            K("mire",
                new AbilityDef { name = "Bog Snare", kind = AbKind.Shot, cd = 9, range = 7f, width = 0.6f, power = 1.1f, root = 1.6f, speed = 13f, desc = "A snare that roots the first enemy hit." },
                new AbilityDef { name = "Toxic Spit", kind = AbKind.Shot, cd = 7, range = 7f, width = 0.5f, power = 1.8f, slow = 0.3f, burn = 0.7f, speed = 15f, desc = "An acid glob that keeps eating for 3 s." },
                new AbilityDef { name = "Sinkhole", kind = AbKind.Zone, cd = 24, range = 7f, radius = 3f, delay = 0.9f, power = 1.8f, stun = 1.6f, knock = -2f, desc = "The ground swallows an area, sucking everyone to the middle." });
            Fx("Bog Snare", Elem.Poison, Sig.Blob); Fx("Toxic Spit", Elem.Poison, Sig.Blob); Fx("Sinkhole", Elem.Poison, Sig.Bog);

            K("solenne",
                new AbilityDef { name = "Sunlance", kind = AbKind.Beam, cd = 7, range = 8f, width = 0.5f, power = 1.8f, burn = 0.3f, desc = "A lance of sunlight through a line; everyone hit keeps burning." },
                new AbilityDef { name = "Dawn Shield", kind = AbKind.Shield, cd = 11, range = 6f, power = 2.4f, duration = 3f, speedUp = 0.3f, desc = "Shields the ally under fire; they run 30% faster." },
                new AbilityDef { name = "Solar Bloom", kind = AbKind.Heal, cd = 24, range = 6f, radius = 5f, power = 3.0f, cleanse = true, desc = "Heals and purifies every ally round the target." });
            Fx("Sunlance", Elem.Sun, Sig.Beam); Fx("Dawn Shield", Elem.Sun, Sig.Bubble); Fx("Solar Bloom", Elem.Sun, Sig.Bloom);

            K("hex",
                new AbilityDef { name = "Hex Bolt", kind = AbKind.Shot, cd = 8, range = 7f, width = 0.5f, power = 1.5f, vuln = 0.15f, speed = 16f, desc = "A cursed bolt: the target takes 15% more damage for 4 s." },
                new AbilityDef { name = "Curse Pool", kind = AbKind.Zone, cd = 10, range = 7f, radius = 2.2f, delay = 0.4f, power = 0.8f, slow = 0.5f, linger = 3f, vuln = 0.1f, desc = "A cursed pool for 3 s: everyone in it is slowed and takes 10% more damage." },
                new AbilityDef { name = "Petrify", kind = AbKind.Zone, cd = 24, range = 7f, radius = 2.8f, delay = 0.8f, power = 1.7f, stun = 1.3f, shred = 0.3f, desc = "Turns an area to stone: stunned, and 30% of armour cracked." });
            Fx("Hex Bolt", Elem.Arcane, Sig.Bolt); Fx("Curse Pool", Elem.Arcane, Sig.Curse); Fx("Petrify", Elem.Arcane, Sig.Petrify);

            K("ashra",
                new AbilityDef { name = "Ember Lance", kind = AbKind.Beam, cd = 8, range = 7.5f, width = 0.5f, power = 1.6f, burn = 0.4f, desc = "A lance of fire through a line; everyone hit keeps burning." },
                new AbilityDef { name = "Cinder Ring", kind = AbKind.Nova, cd = 11, radius = 2.4f, power = 1.1f, slow = 0.3f, knock = 2f, desc = "A ring of fire that blasts everyone close away from her." },
                new AbilityDef { name = "Phoenix Fall", kind = AbKind.Zone, cd = 26, range = 8f, radius = 3.4f, delay = 1.0f, power = 2.7f, burn = 0.8f, linger = 2f, desc = "A phoenix dives onto an area and leaves it burning." });
            Fx("Ember Lance", Elem.Fire, Sig.Beam); Fx("Cinder Ring", Elem.Fire, Sig.Firestorm); Fx("Phoenix Fall", Elem.Fire, Sig.Meteor);

            K("glacia",
                new AbilityDef { name = "Frost Shard", kind = AbKind.Shot, cd = 6, range = 7.5f, width = 0.5f, power = 1.6f, slow = 0.5f, vuln = 0.15f, speed = 16f, desc = "A shard of ice: slowed hard and brittle (+15% damage taken)." },
                new AbilityDef { name = "Frozen Tomb", kind = AbKind.Stasis, cd = 15, duration = 2f, selfHeal = 0.1f, desc = "Freezes herself solid: untouchable for 2 s." },
                new AbilityDef { name = "Blizzard", kind = AbKind.Zone, cd = 24, range = 8f, radius = 3.8f, delay = 0.6f, power = 1.7f, stun = 0.5f, slow = 0.6f, linger = 4f, desc = "A blizzard over a wide area: a brief freeze, then 4 s of hard slows." });
            Fx("Frost Shard", Elem.Water, Sig.Bolt); Fx("Frozen Tomb", Elem.Water, Sig.Petrify); Fx("Blizzard", Elem.Wind, Sig.Storm);

            K("verdant",
                new AbilityDef { name = "Thorn Burst", kind = AbKind.Zone, cd = 7, range = 7f, radius = 1.8f, delay = 0.5f, power = 1.6f, shred = 0.2f, desc = "Thorns erupt under an area, piercing armour." },
                new AbilityDef { name = "Rejuvenate", kind = AbKind.Heal, cd = 12, range = 6f, power = 2.4f, revive = 2f, desc = "Heals the ally in trouble; they can't die for 2 s." },
                new AbilityDef { name = "Strangling Roots", kind = AbKind.Zone, cd = 24, range = 7.5f, radius = 3f, delay = 0.8f, power = 1.8f, root = 1.8f, drain = 0.4f, desc = "Roots grab an area for 1.8 s and feed their life to him." });
            Fx("Thorn Burst", Elem.Nature, Sig.Quills); Fx("Rejuvenate", Elem.Nature, Sig.Heal); Fx("Strangling Roots", Elem.Nature, Sig.Bog);

            K("zephra",
                new AbilityDef { name = "Arc Bolt", kind = AbKind.Chain, cd = 6, range = 8f, chains = 1, power = 1.7f, desc = "A fast bolt that arcs to a second enemy." },
                new AbilityDef { name = "Static Step", kind = AbKind.Tumble, cd = 9, range = 3f, value = 0.4f, speedUp = 0.3f, desc = "Zaps away from danger and keeps moving fast." },
                new AbilityDef { name = "Tempest", kind = AbKind.Global, cd = 28, power = 1.6f, stun = 0.4f, desc = "Lightning strikes every enemy in sight, anywhere on the map." });
            Fx("Arc Bolt", Elem.Lightning, Sig.Bolt); Fx("Static Step", Elem.Lightning, Sig.Roll); Fx("Tempest", Elem.Lightning, Sig.Storm);

            K("umbra",
                new AbilityDef { name = "Void Orb", kind = AbKind.Zone, cd = 7, range = 7f, radius = 1.8f, delay = 0.5f, power = 2.0f, knock = -1.2f, desc = "An orb of void that implodes, pulling everyone to its heart." },
                new AbilityDef { name = "Grasping Shade", kind = AbKind.Shot, cd = 11, range = 7f, width = 0.6f, power = 1.0f, fear = 1.1f, speed = 13f, desc = "A shade that terrifies the first enemy hit." },
                new AbilityDef { name = "Eclipse", kind = AbKind.Nova, cd = 24, radius = 3.5f, power = 3.0f, silence = 2.0f, desc = "Darkness round her: everyone close is silenced for 2 s." });
            Fx("Void Orb", Elem.Shadow, Sig.Curse); Fx("Grasping Shade", Elem.Shadow, Sig.Blob); Fx("Eclipse", Elem.Shadow, Sig.Nightfall);

            // ================================================================ SUPPORTS
            K("lumen",
                new AbilityDef { name = "Mend", kind = AbKind.Heal, cd = 6, range = 6f, power = 3.2f, desc = "Heals the ally who needs it most." },
                new AbilityDef { name = "Purify", kind = AbKind.Shield, cd = 10, range = 6f, power = 1.8f, duration = 3f, cleanse = true, desc = "Lifts all crowd control off the ally under fire and shields them." },
                new AbilityDef { name = "Radiance", kind = AbKind.Heal, cd = 26, power = 2.4f, global = true, desc = "Heals every ally, anywhere on the map." });
            Fx("Mend", Elem.Holy, Sig.Heal); Fx("Purify", Elem.Holy, Sig.Bubble); Fx("Radiance", Elem.Holy, Sig.Pillars);

            K("hollis",
                new AbilityDef { name = "Chain Hook", kind = AbKind.Hook, cd = 10, range = 7f, width = 0.5f, power = 1.4f, stun = 0.6f, speed = 15f, desc = "Hooks the first enemy hit and drags it in." },
                new AbilityDef { name = "Tidal Surge", kind = AbKind.Cone, cd = 10, radius = 3f, arc = 45f, power = 0.9f, slow = 0.5f, knock = 2f, desc = "A surge of water in front that sweeps enemies back." },
                new AbilityDef { name = "Maelstrom", kind = AbKind.Zone, cd = 22, range = 7f, radius = 3f, delay = 0.5f, power = 1.2f, slow = 0.6f, knock = -2f, linger = 3f, desc = "A whirlpool that sucks everyone in and holds them slowed for 3 s." });
            Fx("Chain Hook", Elem.Water, Sig.Hook); Fx("Tidal Surge", Elem.Water, Sig.Wave); Fx("Maelstrom", Elem.Water, Sig.Wave);

            K("wren",
                new AbilityDef { name = "Tailwind", kind = AbKind.Haste, cd = 10, radius = 5f, value = 0.45f, power = 0.3f, duration = 3f, desc = "Allies nearby +45% speed, +30% attack speed." },
                new AbilityDef { name = "Gust", kind = AbKind.Shot, cd = 9, range = 6f, width = 0.8f, power = 1.2f, slow = 0.5f, knock = 2f, pierce = true, speed = 16f, desc = "A gust through a line that blows enemies back." },
                new AbilityDef { name = "Windwall", kind = AbKind.Shield, cd = 24, radius = 5f, power = 3.0f, duration = 4f, speedUp = 0.4f, desc = "Shields every ally round her and carries them 40% faster." });
            Fx("Tailwind", Elem.Wind, Sig.Wind); Fx("Gust", Elem.Wind, Sig.Wind); Fx("Windwall", Elem.Wind, Sig.Dome);

            K("cairn",
                new AbilityDef { name = "Shepherd Leap", kind = AbKind.Leap, cd = 11, range = 6f, radius = 2.2f, power = 1.0f, stun = 0.9f, desc = "Leaps into a group and stuns it." },
                new AbilityDef { name = "Stone Guard", kind = AbKind.Haste, cd = 14, radius = 4.5f, value = 0.15f, selfDR = 0.25f, duration = 3f, desc = "Allies round him take 25% less damage for 3 s." },
                new AbilityDef { name = "Standing Stones", kind = AbKind.Zone, cd = 24, range = 6f, radius = 3.2f, delay = 0.5f, power = 1.3f, stun = 1.0f, slow = 0.5f, linger = 3f, desc = "A ring of stones rises: stuns, then holds everyone inside slowed." });
            Fx("Shepherd Leap", Elem.Earth, Sig.Slam); Fx("Stone Guard", Elem.Earth, Sig.Stones); Fx("Standing Stones", Elem.Earth, Sig.Petrify);

            K("fen",
                new AbilityDef { name = "Marsh Mend", kind = AbKind.Heal, cd = 7, range = 6f, power = 3.0f, speedUp = 0.3f, duration = 2f, desc = "Heals the ally who needs it most; they run faster for 2 s." },
                new AbilityDef { name = "Leech", kind = AbKind.Shot, cd = 9, range = 7f, width = 0.55f, power = 1.2f, slow = 0.3f, drain = 0.7f, speed = 13f, desc = "A leech that feeds every bit of damage back to Fen." },
                new AbilityDef { name = "Rushing Tide", kind = AbKind.Haste, cd = 22, radius = 6f, value = 0.5f, power = 0.4f, selfDR = 0.2f, duration = 4f, cleanse = true, desc = "Allies nearby break free, run 50% faster and take 20% less damage." });
            Fx("Marsh Mend", Elem.Water, Sig.Heal); Fx("Leech", Elem.Water, Sig.Blob); Fx("Rushing Tide", Elem.Water, Sig.Wind);

            K("bellamy",
                new AbilityDef { name = "Chime", kind = AbKind.Heal, cd = 8, range = 6f, radius = 3f, power = 2.4f, desc = "A chime that heals everyone close to the target." },
                new AbilityDef { name = "Serenade", kind = AbKind.Shot, cd = 10, range = 7f, width = 0.6f, power = 0.8f, charm = 1.0f, speed = 14f, desc = "A sweet note: the enemy hit walks helplessly to him." },
                new AbilityDef { name = "Grand Finale", kind = AbKind.Haste, cd = 22, radius = 6f, value = 0.5f, power = 0.5f, duration = 5f, desc = "Allies nearby +50% speed and +50% attack speed for 5 s." });
            Fx("Chime", Elem.Sound, Sig.Heal); Fx("Serenade", Elem.Sound, Sig.Note); Fx("Grand Finale", Elem.Sound, Sig.Notes);

            K("posy",
                new AbilityDef { name = "Petal Mend", kind = AbKind.Heal, cd = 6, range = 6f, power = 3.0f, desc = "Heals the ally who needs it most." },
                new AbilityDef { name = "Bramble Shield", kind = AbKind.Shield, cd = 10, range = 6f, power = 2.6f, duration = 4f, desc = "A long-lasting shield of brambles on the ally under fire." },
                new AbilityDef { name = "Full Bloom", kind = AbKind.Heal, cd = 26, range = 6f, radius = 6f, power = 3.0f, revive = 2f, desc = "Heals every ally round the target; none of them can die for 2 s." });
            Fx("Petal Mend", Elem.Nature, Sig.Heal); Fx("Bramble Shield", Elem.Nature, Sig.Bubble); Fx("Full Bloom", Elem.Nature, Sig.Bloom);

            K("kettle",
                new AbilityDef { name = "Steam Burst", kind = AbKind.Nova, cd = 9, radius = 2.4f, power = 1.2f, slow = 0.5f, burn = 0.5f, desc = "Vents scalding steam round him; slows and scalds." },
                new AbilityDef { name = "Rivet Hook", kind = AbKind.Hook, cd = 11, range = 7f, width = 0.5f, power = 1.1f, stun = 0.5f, speed = 15f, desc = "Hooks the first enemy hit and reels it in." },
                new AbilityDef { name = "Boiler Blast", kind = AbKind.Leap, cd = 24, range = 6.5f, radius = 3f, power = 1.6f, stun = 1.2f, knock = 2.5f, desc = "Blasts himself into a group: stuns and scatters it." });
            Fx("Steam Burst", Elem.Water, Sig.Smoke); Fx("Rivet Hook", Elem.Steel, Sig.Hook); Fx("Boiler Blast", Elem.Fire, Sig.Slam);

            K("seraphel",
                new AbilityDef { name = "Holy Light", kind = AbKind.Heal, cd = 8, range = 6.5f, power = 3.0f, speedUp = 0.25f, duration = 2f, desc = "Heals the ally who needs it most; they run 25% faster for 2 s." },
                new AbilityDef { name = "Judgement", kind = AbKind.Shot, cd = 10, range = 7f, width = 0.5f, power = 1.4f, silence = 1.2f, vuln = 0.15f, speed = 17f, desc = "A verdict of light: the first enemy hit is silenced and takes 15% more damage for 4 s." },
                new AbilityDef { name = "Sanctuary", kind = AbKind.Shield, cd = 24, radius = 5.5f, power = 2.8f, duration = 4f, revive = 3f, desc = "Wings over every ally round her: shielded, and none can die for 3 s." });
            Fx("Holy Light", Elem.Holy, Sig.Heal); Fx("Judgement", Elem.Holy, Sig.Bolt); Fx("Sanctuary", Elem.Holy, Sig.Dome);
        }
    }
}
