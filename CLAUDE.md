# Clutch League — mobile 5v5 esports team manager (Unity 6)

Unity 6000.0.62f1 · built-in render pipeline · legacy Input (uGUI StandaloneInputModule handles touch) · Android landscape · MCP for Unity bridge (instance "Clutch League@2ec4feab"; another editor may be open, so set it active).
All IP is original. Genre reference: lane-map esports management games — the point of this one is that coaches draft sensibly and better pros visibly PLAY better (not just bigger stats).

## Run
Open `Assets/Scenes/Main.unity` → Play (menu **Clutch > Setup Scene** creates it). Nothing is wired in the scene: `Game` boots itself (`RuntimeInitializeOnLoadMethod`) and builds camera, canvas, audio and every screen in code.
Android: **Clutch > Build Android APK** → `Builds/ClutchLeague.apk`, then `bash Tools/deploy.sh 192.168.100.188` (wireless adb, same pairing as the Kinvelis project; mDNS usually finds nothing here, so with the phone's IP it scans ports 30000-50000 for the debug port, which changes whenever wireless debugging restarts; a new pairing = `adb pair IP:PORT CODE` from the phone's pairing screen).

## The game (2026-11-16: 5v5 three-lane map, destroy the core)
- **Map** (`Sim/Map.cs`): 66x66 (`Map.Half` 33; layout coordinates are written for a 70 m design and scaled by `Map.P(x, y)`, so `Half` alone resizes everything - Map, Terrain paths, Vision bushes), blue base bottom-left, red top-right, mirrored across the river diagonal `(x,y)->(-y,-x)` so both sides are equal. Three lanes (polylines `Map.Lane`; mid 61 m, sides 91 m), 2 towers per lane (`Map.OuterAt(lane)` / `InnerAt(lane)`: sides 0.30 / 0.13, mid 0.28 / 0.12 so the mid laners get ~27 m of open lane) + a core; tower / core health `MatchSim.TowerHp` 3700 / `CoreHp` 5500; jungle camps per side, laid out so the jungler works the side lanes (2026-11-21 rework): each team's jungle is a top-side half and a bot-side half with mid between; a buff in the middle of each half (Grove = faster cooldowns, Ember = +15% damage) and a small camp out by the side lane (Thornbacks top, Mirewings bot). The halves join through the base (a path into mid behind the inner tower); mid is reached by a side entrance behind our outer mid tower or the river, never straight from a camp and river objectives Tempest Drake (bot river, stacking +6% team damage, max 4) and Stone Colossus (top river, 90 s: stronger minion waves + 40% structure damage).
- **Win**: destroy the enemy core. Inner tower shielded until the outer falls; core until any inner falls. Towers take 40% damage from champions with no minions near (backdoor). Time cap 20 min → towers, then kills, then gold.
- **Economy**: gold (passive, last hits, kills/assists, camps, towers) and XP/levels (1-16) feed stats (`RefreshStats`); ultimates unlock at level 6 (`Brain.UltLevel`). Respawn grows with level and game time (max 40 s).
- **Lineups**: 5 slots in roster order = Top, Jungle, Mid, Bot, Support. Each player has a main `position`; playing off-position cuts their decisions/mechanics. Each champion has `positions` (`Pos` flags, `Champions.P(...)`), 30 champions.
- **Draft**: 3 bans each (B R B R B R), picks B R R B B R R B B R; every pick fills a position for the player in it (`DraftState.pickSlot`).

## Architecture (Assets/Scripts)
- **Data/** `Champions` (30 champions, roles, positions, `AbilityDef` per skill/ult), `League` (players with positions, coaches, teams, schedule, standings, training, market, playoffs, JSON save v2 in persistentDataPath; v1 3v3 saves are ignored).
- **Sim/** `MatchSim` (pure logic, fixed 20 Hz, no rendering: units of `Kind` Champion/Minion/Monster/Tower/Core, waves, camps, gold/XP, deferred deaths), `Map`, `Npc` (minions walk lanes and fight, monsters leash, towers shoot minions unless provoked), `Abilities` (what each `AbKind` does), `FighterAI` (`Brain` per pro + `TeamCall` macro/shot-calling).
- **AI/** `DraftAI` (bans/picks per position: player pools via mastery, comp structure, synergy/counter tags, meta, scarce positions, denial; `Rank` gives the user's coach advice with reasons).
- **View/** `MapArt` (paints the map texture once), `MatchView` (sprites for every unit, telegraphs, numbers, particles, shake; director camera that follows fights/objectives/sieges; mirrors for the red side so your base is always bottom-left).
- **UI/** `U` (code-built uGUI + generated sprites), `Screens` (title, team pick, hub tabs), `DraftScreen`, `MatchScreen` (score bar, 10 cards, tappable minimap, speed 2x/4x/8x, results). **Audio/** `Sfx` (all synthesized). **Core/** `Game` (flow: series, rounds on a worker thread behind a busy screen, playoffs) + `LeagueSim`.
- **Editor/** `ClutchBuild` (scene, player settings, APK), `AiTest` (headless: `Game`, `Skill`, `Mirror`, `Champs`, `Drafts`, `Season`). Keep one execute_code call under ~40 games (≈0.6 s each) or the MCP request times out.

## Champion art (2026-11-16)
No image files: `View/ChampArt.cs` paints each champion from a `Look` (size, head, width, skin/main/accent/hair/pants colours, `Weapon`, off-hand, `Gear` headwear, `FaceKind`, cape/tail/robe/long hair/beard/back spikes) into paper-doll part sprites — signed-distance shapes with one ink outline per part, top-lit shading and a rim light, 64 px per unit — plus a head-and-shoulders portrait composed on the CPU (`ChampArt.Portrait`, used by `U.Portrait` in the draft, team bands, match cards and Champions tab). `ChampArt.WarmAll()` paints all 30 at boot (~0.4 s on PC). New champion = a `L(id, new Look{...})` line; without one it gets a plain look in its colour.
`View/ChampRig.cs` animates the parts from the sim each frame: walk cycle from speed, idle breathing, attack by weapon style (Swing / Thrust / Punch / Bow draw / Gun recoil / Cast with weapon glow), spell cast (arms up + hop), dash lean, stun wobble, recall float, hit tint, death fall and fade. Bows, staffs, orbs, lanterns, fans and guns stay upright in the world (`ChampSprites.upright`); swung weapons turn with the arm. Each champion has a `SortingGroup` ordered by screen height; effects use orders ~2900-3100 so they draw over champions. Line-up picture: `Previews/Champions/lineup_all_30.png`.

## Everything else's art + ability effects (2026-11-18)
- **Units**: minions are small rigs on `ChampRig` (`UnitArt.Minion(teamColour, ranged)`: helmeted sword-and-shield / hooded caster). Biped monsters (Grove Golem, Ember Brute, Stone Colossus) use `ChampRig` with looks from `UnitArt.BipedMonster`; four-legged / flying ones (Thornbacks boar, Mirewings moth-bat, Tempest Drake) use `View/BeastRig.cs` built from a `BeastSpec` (`UnitArt.BeastOf`): diagonal-pair walk, wing flaps, bite/breath lunge, death fall. Towers and cores are `UnitArt.Structure` sprites (stone base + a floating team crystal that bobs, glows, flares when firing, greys out while shielded; rubble when destroyed). `ChampArt.GetLook(key, look)` paints any biped look; `ChampArt.Part` is the shared painter.
- **Map**: `MapArt` is 1024 px and paints trees, bushes and rocks into the jungle (mirrored, kept off lanes, river, camps and bases).
- **Effects**: `View/Vfx.cs` = pooled sprite particles (normal + additive via `Resources/FxAdditive.mat` → `Shaders/SpriteAdditive.shader`, recreated by `ClutchBuild.EnsureFxMaterial`) + ~35 generated shapes. Every ability has an `AbFx` (element + `Sig` signature) in `abilityFx` keyed by ability name; every champion has a `BasicFx` (ranged projectile look or melee swing) in `basicFx`. Sim events carry the ability (`SimEvent.ab`; new `Ev.ShotHit`, `Ev.Detonate`) and MatchView routes them to `OnCast / OnZone / OnDetonate / OnNova / OnShotHit / OnHeal / OnShield / OnDash / OnBlink / OnMelee / OnBasicHit`. New ability = add a line to `abilityFx` (otherwise it gets a generic arcane ring). Champions also show a shield bubble, a buff/haste/recall aura in their ability's colour and jungle-buff orbs.
- To review effects without a fight: in Play, pause the view, get `vfx` by reflection, call the On... handlers with hand-made `SimEvent`s and `vfx.Tick(0.03f)` a few times before a screenshot (an unfocused editor barely advances Play mode). Pictures in `Previews/Effects`.

## Players: stats, traits, growth (2026-11-18)
- **Stats 0-100** (`PlayerData.stats`, `Stat` enum): CS, Harass, Roam, Pathing, Smiting, Ganking, Warding, SkillHit, SkillDodge, Focus, Attitude. Every player has all of them; a slot uses seven (`RoleStats`: laners CS/Harass/Roam, junglers Pathing/Smiting/Ganking, supports Warding/Harass/Roam, + hit/dodge/focus/attitude). `RoleOverall(slot)` weights the role's three 1.25, hit/dodge 1, focus/attitude 0.65. Tiers S 86+, A 78, B 68, C 58.
- **Traits** rolled at creation, never trained: `Playstyle` (Even/Aggressive/Passive: lane position, fight eagerness, harass, ganks), `Pref` (Carry/Support/Poke/Melee: +mastery at creation, champion training x1.5), rare `lateBloomer`.
- **Growth** (`Data/Growth.cs`): rookies are 16 with 100 points spread at random, plus hidden per-stat ceilings (`cap`, from talent and the rookie spread). Points per week by age (16-18: 3-5, 19-23: 1-4, 24: 1-2, 25: 1, 26: 0, then -1/-2/-5/-9/-15/-25 at 27-32; late bloomers grow to 30 and age four years later), handed out as +1/+2 bumps, half into the training focus. `WeeksPerYear` 24 (off-season weeks run as bootcamp in `NewSeason`). Everyone retires at 34 (`League.RetireAge`); `FillRosters` backfills empty positions. Coaching multiplies gains: `League.TrainingMul` = analyst 75% + head coach 25%, x training facility (+6% a level).
- Measured cohort (300 rookies, average coaching): overall 10 at 16, ~59 at 20, median peak 68 (p90 ~89) at 24-27, ~48 at 30, ~7 at 32.

## How skill shows in play (FighterAI)
`Brain.Refresh()` (every 3 s) turns stats into 0..1 values, scaled by focus fatigue (late in long games unless Focus is high) and mood (`Unit.mood` from kills, deaths, towers, objectives; `Brain.Mood`: high Attitude = big lifts, small dips). `dec` = average of the role's three stats (reaction, reading fights, `Smart`). CS = last-hit judgement. Harass = timed pokes and CC-first combos. Roam = when a laner leaves (good roamers shove first) and how fast they join calls. Pathing = strong-side camps, avoiding the enemy jungler. Smiting = clear speed (`MonsterDamage`) and use of the 3 charges (75 s recharge; poor smiters burn them on camps). Ganking = picking good ganks (bad gankers gank just as often, badly), flanking via bushes, the laner steps up. Warding = where (lane pressure, next big monster, own/enemy jungle by gold lead; bush, lane and river spots) and sweeping. SkillHit = aim. SkillDodge = dodging and kiting.
Vision (`Sim/Vision.cs`): fog per team, bushes hide (seen from the same bush, point blank or a ward), jungle walls block sight, attacking or casting from a bush reveals. Wards: support 3 max, jungler 2, laners 1, recharging; sweeper on jungler and support.
Terrain (`Sim/Terrain.cs`): forest walls on a 0.5 m grid with jungle paths (lane entrances beside each outer tower, camp to camp, out to the river); champions path on a waypoint graph (`Steer`, Dijkstra; waypoints under a living enemy tower cost extra, so flanks open as towers fall).
Pace (2026-11-18, user: fights were unreadable and kills took too long): move speed x0.8 (`Unit.MovePace`), basic attacks fly 10 m/s, skillshots x0.65 (`Abilities.ShotPace`), dashes 12 m/s, area spells warn x1.25 (`ZonePace`), champion HP `HpScale` 1.05, a dash/leap/blink/hook onto a champion commits for 3 s (`Brain.Commit`), `Killable` counts teammates' burst. `AiTest.Pace()`: median time to kill ~4 s, ~58 kills a game (was 5.7 s, 29).
Towers (2026-11-19, user: "tower dives are just weird"): towers hit champions x1.35 (`TowerVsChamp`) and ramp +20% a shot up to +60% on the same target (more late game); towers and cores both answer a champion hitting their side (`CallForHelp` over `structures`); with no minion wave in range a tower shoots the closest enemy champion while one of its own champions is in range (no more full fights under a tower that ignores them). No-dive rule = `Brain.EscapeTower()` at the top of `Think`: inside an enemy tower's range (one shooting you, or that would) a player walks out to range + 1.4 unless `DiveWorth()` (they have 40%+ health and are finishing a target under 20% that the team's burst covers, or are so far ahead their burst is 1.8x the target's health); a proper siege behind 2+ of our minions is allowed; weak players linger 30% of the time. Teammates don't body-block each other (`Separate`). Tower pushes (2026-11-19, user: "a winning laner can focus tower when minions are shoved into enemy tower"): in `LaneTask`, when 2+ of our minions are in the lane tower's range and it's shooting minions, a laner with no last hit to take hits the tower - with a free lane, or with their laner around when winning there (45%+ health, `LocalBalanceNoTowers` >= 1.25); `EscapeTower` lets that winning laner stay. Chases (same day, user: team let a low enemy go to start drake): `WantFight` no longer drops a runner that `WorthChasing` (under 35% health, we're above 35%, not into his tower or fountain, and catchable: in range + 1.5, as fast, a skill that reaches, or a teammate on him) - it commits 1.2 s; reading it right happens with probability `dec` (weak players give up or chase the wrong ones). A low target we were fighting stays in `near` out to 16 m (`chase`, 0.6-2.2 s by `dec`), and when he slips into fog / a bush the player walks to where he was last seen. `AiTest.Chases()`: low enemies near 2+ of ours die within 8 s 80% (was 68%); laners next to a tower shooting their wave hit it 84% of the time (was 46%). `AiTest.Pair(hi, lo, n, seed)` = one pairing over n games (12-game `Skill` runs swing +-15%, use 32); `Brain.DebugOff` 16 / 32 switch the chase / tower-push rules off for comparisons (85 v 70: 69% either way, 78 v 72: 72%). Measured: ~4 champion deaths a game within an enemy tower's range, sieges included (same as before shotcalling), ~4-5 towers a game, ~18 min, no time caps.
Shotcalling (2026-11-19): `PlayerData.shotcall` 1-100, rolled at creation (`Finish`), never trained (old saves: seeded from the id in `Load`). Shown in the profile, roster traits, transfer board and compare. `TeamCall` (FighterAI.cs): each re-plan, the player who speaks up is drawn weighted by shotcall^1.5 (`PickCaller`) and their game sense makes the call (`MakePlan`). A NEW call is voted on (`Vote`): each teammate follows with p = lerp(gut, sense, their dec) - gut = 0.25 + 0.6 x trust in that caller + 0.15 x teamwork, sense = `CallSense` (numbers for a siege, enemies near an objective; defend is always sensible, and at least 60%); fewer than 2 on board = the call falls flat. Followers act on it (`InPlan` checks `followers`), the rest keep their own decisions. The same call moving on (next tower) keeps its followers. `Judge` when a call ends: objective taken / tower down / base held without losing the trade by 2+ = good (trust +0.12), lost objective or base or the trade = bad (-0.12), a call that just fades = no change; trust per caller 0.05-1, starts 0.5. Feed: "<caller> calls: <plan>  N with it, M play their own game". `TeamCall.TestClassic` = the old single caller with everyone following (tests only). The vote judging the call is what keeps skill visible: blind votes made both teams split evenly and flattened Lv85 v 70 to 58%; with sense it's 83%.
Watching (2026-11-19): every champion shows what it's doing above its head (`Brain.Intent`, gold = making a play, red = fighting, blue = backing off); both teams' calls under the score bar (`PlanText`; theirs only as far as you can see); the feed reports ganks, roams, recalls, who starts a fight and calls. Speeds 1x / 2x / 4x / 8x (1x = real time). Director zoom (`MatchView.WantZoom`, every 0.5 s): champions of both teams trading near the focus are framed together (`ZoomFight` 6.5 for 3+, `ZoomHarass` 7.5 for two, never tighter than fits them), a team gathering on / hitting the drake or colossus 8 (`ZoomSetup`; gatherings are also a director focus), a champion kill on screen punches to 6 for 1.3 s; eases in fast, out slowly; minimap tap = normal view. ZOOM: ON/OFF and FULL SCREEN (hides cards, minimap, feed and plan lines; `ApplyFull`, both remembered for the session) sit bottom-right. Screenshot harness: `UiShot.TestMatch(minutes)` (Play mode: loads the save, AI draft, skips ahead) then `UiShot.Watch(reason, seconds, maxSize)` (steps the view at 30 fps until the zoom reason shows) then `UiShot.Shot`.
Items (2026-11-20, user: "gold will be spent when on our fountain to buy items... green is first part of item, blue is mid tier, purple is full item built, each character can get 3 items"): `Data/Items.cs` = 54 items (8 green, 19 blue, 27 purple). Each slot builds one line: a green -> a blue that names it as `from` -> a purple from that blue; `cost` = that step's price, `total` = from nothing. Stats: damage, ability power, attack speed, crit, crit damage, armor pen, magic pen, lifesteal, cooldowns, health, armor, magic resist, crit reduction, move speed, heal/shield power, thorns, healing cut (`grievous`, -40% for 3 s). Gold: `Unit.gold` = earned (scoreboards), `Unit.purse` = unspent; everyone starts with `StartGold` 450; the support slot's passive gold x1.75. `MatchSim.Shop` buys at the champion's own fountain (every 0.5 s) whatever `Brain.NextBuy` says: slots finish in order, green -> blue -> purple. Levels only raise base health (+10%/level), damage (+5%, so every ability), armor and magic resist (`RefreshStats`); items do the rest (gold no longer turns into stats by itself). Damage types: `ChampDef.magic` / `AbilityDef.magic` (`Champions.SetDamageType`: mages, enchanter supports, Nyx, Vesper, Wisp, Moth) - magic hits magic resist (base 30 + 1.25/level), physical hits armor; pen cuts either. `SpellBase`: physical abilities = damage (tanks + 4% of bonus health); magic = base damage + ability power; magic champions' basic attacks get 35% of their AP. `HealBase` = base damage + AP (tanky: + 8% bonus health) x (1 + heal power); supports get +20% heal power of their own. Crits on basic attacks (x1.75 + crit damage, less crit reduction); lifesteal on basic attacks; thorns return magic damage to champion basic attacks; cooldowns cut by `cdr` (max 40%). AI (`Brain.Choose`): the build class (`Items.ClassOf`: Marksman / Lethality / Bruiser / Mage / Tank / Enchanter) prices each purple's stats (`Items.Value`) against the enemy team (`Items.Read`: physical share, tanks, crit carries, sustain, divers) - armor vs physical teams, magic resist vs magic, armor pen vs tanks, crit reduction vs marksmen, healing cuts vs sustain; no crit past 100%, one healing cut, one thorns; weak players misread it (noise by `dec`); unstarted slots are re-planned every 60 s. Good players go home to finish an item (or with 1300+ gold) when nothing's happening, weak ones carry 2000 around. Match HUD: three item tiles above each player card; the feed says who builds a purple; results have an ITEMS column; Champions tab > ITEMS lists every build path with price, stats and who buys it. Icons are drawn in code (`View/ItemArt.cs`, glyph per item on a tile edged in the tier colour). `AiTest.ItemReport(n)`: purple 1 at ~10-11 min, ~1.6-1.8 purples each by the end, ~1100 gold unspent.
Champions wave 3 (2026-11-20): `Data/ChampionsWave3.cs` (Champions is partial; `Wave3()` runs before positions and second skills) adds 25: tanks Gorehorn, Frostmaw, Ironveil, Tidewall; fighters Ruskar, Kaida, Torvald, Mako; assassins Wisp (magic), Razi, Moth (magic, ranged), Kirra; marksmen Juniper, Gale, Rivet, Saffi; mages Ashra, Glacia, Verdant, Zephra, Umbra; supports Bellamy, Posy, Kettle (frontline), Seraphel. 55 in the base roster. Each = `C(...)` + `S2x` + `Look` (`ChampArt.SetLook`) + `Fx` / `Basic` / `BasicR` (`Vfx.Register`, `RegisterBasic`) + `P`. Saves: `LeagueSave.baseChamps` (0 = an old save, 30); `League.ShiftChampions` moves every champion number at or past the old base (season-released champions: mastery, meta, patch power, team pick counts, focus / promise champions, requests) up by the number added and gives players low mastery on the new ones. `AiTest.ChampsAdd(34, seed)` x5 then `ChampsReport()` = role and champion win rates over ~166 random games (per champion it is +-12%, judge roles; reuse different seeds - same seeds = same comps).
Full screen camera (2026-11-20, user: "full screen should zoom us out to see all the map, then [in] when action is happening beyond normal poke"): `MatchView.overview` (set by FULL SCREEN): base size `OverviewSize` 31 (whole map), and it only zooms for real action - a fight of 3+ champions or two where one is under 40% health, a tower being hit by champions (`ZoomTower` 8.5), an objective set-up or take - never more than `OverviewMaxFit` 13 out when framing a fight, then back to the whole map centred; kill punches only when already zoomed in.

Full screen side panels (2026-11-20, user: "full screen should have the teams info on each side so i see their hp, cs, with a toggle to see their dmg done, dmg taken, heals/shields, gold earned"): `UI/MatchScreen.Side.cs`. In FULL SCREEN (`hud.fullOnly`, shown by `ApplyFull` where `hud.chrome` is hidden) each team's five players run down its side of the map: portrait with level and a respawn countdown when dead, name + champion, K/D/A, health bar with shield, and one stat with a bar against the best of all ten. The STAT button (bottom left) cycles `sideStat` (static, kept between matches): CS, damage dealt, damage taken, heals + shields, gold earned (`Unit.gold`, earned not unspent). Ticked from `TickMatchHud` only while full screen.
How a game plays out (2026-11-20, user: "jung farms a camp, runs mid for no reason... top is the most passive farm lane ever... I want skilled laners or the current patch op champs to win lane"): measured with `AiTest.Flow(n, hi, lo)` (0-14 min: jungler time split, ganks, roams, trades, all-ins, lane damage, CS / gold gaps; hi != lo = the better side's lead per role). **Jungler**: with no camp of ours up, ganks on a lower bar (x0.7) and every think; any visible laner is worth a look (even lanes 0.25 base, overextended / hurt much more); otherwise invades a safe enemy camp (`SafeInvade`: healthy, their jungler not seen near it, nobody in sight - weak pathers don't check), otherwise lurks in a bush on our side of the most gankable laner (`lurkLane`, intent "lurking top"), otherwise waits at the camp that respawns first. The old "walk to the lane that needs help" (the empty mid trips) is gone. **Laners**: `Brain.Edge(opp)` = their time to kill us / ours to kill them (health, damage, attack speed, crits, armor, skills ready, melee vs ranged x0.8), read with noise by `dec`; it carries skill, levels, items and the patch. Winning (>= 1.15 or so) = `Trade`: walk in, crowd control first then damage, back out (1.2-2.4 s by harass; anyone takes a free one when the opponent goes for a last hit; cooldown 3.5-7 s); losing (< 0.85) = smart players give 1.5 m of ground; winning by 1.25+ = shove the wave. All-in from lane when the opponent is under 55% and Edge >= 1.6 (not under their tower). `RoamPlay` (the Roam stat): every 8 s, a laner whose wave is shoved (or whose opponent left) looks for a play in another lane - overextended or hurt laners, fights, our jungler's gank target (+0.8) - and goes; good roamers shove first. Mechanics also scale champion damage: x(1 + `MatchSim.SkillDamage` 0.5 x (effMech - 0.6)). Result (78 v 78, 8 games): ganks 8 -> ~17 a game, ~25 roams, ~80 trades (one a minute per laner), ~15 all-ins; 85 v 70 leads every role by 2.3-3.7k gold at 14 min (was 0.5-2.7k); Lv85 v 70 83%, 78 v 72 ~62%. `Brain.DebugOff` 64 switches trades / all-ins / RoamPlay off.
Objectives (same day): drakes stack (`DrakeDamageMul` / `DrakeHealthMul`: +5% damage and +4% health each, 4th = soul +10% / +10% more; health refreshes on the kill). At 15:00 (`AncientAt`) an untouched drake flies off and a dead one's timer is pulled in, so the **Ancient Drake** (x1.7 health, x1.6 damage, `CampState.elder`, `CampState.Name`) is up by ~15:45; its buff (`ancientT`, 150 s) executes champions you hit to 25% or less (`executes` counter). **Colossus** first at 10:00 (`ColossusFirst`), buff 120 s: minions x1.5, structures x1.4, champions +15% damage, recall 1.5 s. The team call (`MakePlan`) takes the Colossus, the Ancient Drake and the soul drake before any siege (they used to lose to "siege" every time after 15 min). HUD shows DRAKE SOUL and COLOSSUS / ANCIENT timers; the feed explains each buff. Death timers (`Kill`): 6 + level + 1.5 per minute past 8, max 60 s (short early, a minute late: a won late fight can end the game). 12 games: ~15 min, ~69 kills, Ancient Drake taken in every game that reached 16 min.
Helping a dived teammate (2026-11-20, user: "my supp gets dove, my adc is like minions > free kill under his tower thats stunned"): in lane a player only fought back when attacked HIMSELF. Now `WantFight` (before the lane rules, any mode) sees an enemy fighting a teammate within 9 m of us (or one stunned in our tower's range) and joins at a low bar - x0.6 under our tower, x0.45 if he's stunned there, x0.85 elsewhere (`Peels` counter); good players always notice, weak ones 40% of the time. `PickTarget` puts whoever dove a teammate under our tower (or is stunned there) first (x(1 + 1.2 dec)). A player retreating who reaches our own tower with health to spare (> lowLine + 0.12, min 30%) turns round instead of staying in Retreat until every enemy leaves. `DebugOff` 128 switches both off. Measured with `AiTest.Dives(n, off, level, until)` (every dive under a team's own tower in real games: teammates within 9 m fighting 38% -> 73% before 13 min; outcomes, per-dive log with tower / champion damage on the diver) and `AiTest.DiveScene(n, off, stun)` (set scene at 4 min: ADC's first hit on a stunned diver 1.4 s -> 0.5 s, diver dies 43% -> 53%). After: 16.4 min, 76 kills, Lv85 v 70 88%, 78 v 72 70%.
Game pace: fewer, better fights (2026-11-20, user: "should average like 35-45 kills a game, they shouldnt forget to farm, push waves, and do things other than just spawn run straight at a enemy and fight to death"). Measured with `AiTest.Shape(n, level, seed)`: length, kills, towers, kills by 5-minute phase, kind of fight (champions of each side within 10 m of the victim), what the victim was doing, deaths within 45 s of a respawn, how long dying runners had been running and at what health, CS, laners' time by mode, team plans by phase, and every new fight by WHY it started (`Brain.FightWhy`, the `why` tag set at each `return true` in `WantFight`). Before: 77-81 kills, 17 min, 3.5 towers, 17 kills in the first 5 minutes, a third of deaths within 45 s of respawning, runners started running at 24% health. Causes and fixes (all tunable statics): (1) both teams brawled over every early drake -> `TeamCall.EarlyDrakeUntil` 8: before 8:00 a good caller only calls a drake with no enemy within 22 m of the pit; (2) 2-3 minute standoffs at the Colossus / Ancient Drake -> `BigObjectiveDown` 0 (even numbers) and `BigNeedsEdge` (only when we'd have more at the pit than they do); (3) fights at even odds -> `Brain.FightBarPlan` 1.25 (was 0.85; Defend calls stay 0.85) and `FightBarFree` 1.45 (was 1.1); a "killable" target only starts a fight below `KillableStart` 40% health (or we have 1.4x the strength there, or we're already fighting); (4) players left too late -> `inDanger`: seconds of life at the current damage rate (`recentDamage` / 1.5) under `EscapeWarnLo..Hi` 2-5 s by decisions (noisy for weak players, aggressive players stay a bit longer), below 70% health, not finishing someone, not 2x stronger = Retreat (`Escapes` counter); a commit is dropped in danger; the tower turn-round ignores danger; (5) a runner could never escape -> melee basic attacks plant the attacker for `MatchSim.MeleeRecover` 0.15 s (ranged had 0.18 s; melee had none, so melee chasers hit at full run speed), and a chaser out of range needs `ChaseSpeedEdge` 1.08x the runner's speed (was 0.95); (6) respawned players ran straight back into a lost fight -> `WaitForTeam`: a good player more than 18 m from the call's rally doesn't join while they have 2+ more there than we do (not for Defend); death timer `RespawnBase` 8 + `RespawnPerLevel` 1.6 x level + `RespawnPerMin` 1.8 per minute past `RespawnFrom` 6, max 60 (about 19 s at 5 min, 31 s at 10, 45 s at 15); (7) champion damage on champions x`MatchSim.ChampVsChamp` 0.75 (fights last longer: more escapes, more help in time), on structures x`ChampVsTower` 1.5 (sieges finish before they turn into brawls). After (10 games, seed 7300): 44 kills, 16.1 min, 5.1 towers, 7 kills in the first 5 minutes, laners in lane 64% of 0-14 min (was 56%); `Flow`: 32 kills by 14 min (was 57), still ~120 trades / 25 ganks / 33 roams a game, junglers farming 33% (was 23%); Lv85 v 70 92%, 78 v 72 63%. Laner CS is still low (~30 of ~75 minions by 10 min).
Laning is farming (2026-11-20, user: "minions should be focused, kills when opportunity arises from poke and harass or a gank, for laning"): `LaneTask` reads a last hit as the minion's health WHEN THE HIT LANDS (walk into range + swing coming back + shot in flight, minus the wave's damage meanwhile from `recentDamage`, weighted by the cs stat) instead of the health bar now; keeps the next minion that will come into the window (`prep`) and stands in range of it; holds a shoving swing when a last hit is about to come up; under its own tower sets the tower's target up (hit now when one hit + the next tower shot leaves it in the window; wait when the shot alone will); and `Act` only releases a last-hit swing (`lastHitPick`) when it will finish the minion as it lands. Farm first: a good farmer (chance 0.3 + 0.7 x cs) doesn't start a trade or a poke while a last hit is up or coming. Lane all-ins need the opponent poked under `Brain.AllInBelow` 50% first (was 55%). `DebugOff` 512 switches the farming changes off. Measured with `AiTest.MinionKills(n)` (who kills the enemy minions dying near their laner, first 10 min) and the CS line in `Shape`: last-hit share when present 54% -> ~58%, CS at 10 min top 36 / mid 31 / bot 30; the rest is the tower (~7-18%), minions dying while the laner's swing is coming back (a 4-minion wave gives short windows), and deliberate shoving. 43 kills, ~120 trades and ~23 ganks a game; Lv85 v 70 ~88%, 78 v 72 ~60% (40-48 games).
Six-minion waves (2026-11-20, user: "Yes, try 6"): a wave is `MatchSim.WaveMelee` 3 + `WaveRanged` 3 (was 3 + 1). Per minion: gold `MeleeGold` 15 / `RangedGold` 11 (was 21 / 16), shared XP `MeleeXp` 23 / `RangedXp` 18 (was 32 / 26), health x`MinionHpMul` 0.71 and damage x`MinionAdMul` 0.6, so a whole wave is worth and pushes what the old four did; there are just more last hits to take (and a longer window between them). Measured (`Shape`, 8 games): CS at 10 min top 62 / mid 58 / bot 48 (was 36 / 31 / 30), last-hit share when present 64% (was 58%), 45 kills, 15.7 min, 3.8 towers; Lv85 v 70 90%, 78 v 72 ~60%. Up to 67 minions alive at once; 0.1 ms a sim step, ~1.9 s a headless game on the dev PC.
Post-draft swaps (2026-11-20, user: "let us swap picks after all is chosen between roles"): once the draft is done the right panel is `SwapPanel` (`UI/DraftScreen.cs`, heading SWAP & START): your five players with their champions, OFF-POSITION in red with the champion's positions, mastery; tap one player then another to trade champions (`swapSel`, `DraftState.Swap(side, slotA, slotB)` swaps the two `pickSlot` entries, so `Lineup` and the match follow). The coach line shows the best single swap (`DraftAI.BestSwap`: gain in `SlotValue` = `Strength` - 0.35 off-position, above 0.015) with DO IT, or says the lineup is right. AI coaches make their swaps when the draft ends (`DraftAI.FinalSwaps`, once per side via `DraftState.swapped`, up to 4 swaps while the gain beats 0.08..0.02 by draft skill) in your series (and for you when COACH DRAFTS was used) and in every `AutoDraft` league game. Measured: AI drafts already place picks well (0 of 112 drafts in the region needed a swap), so it is a safety net for them; the swap step is for you.
Picks land in order (same day, user: "always pick top to bottom in order then need to swap, if you maybe wanted to secure a better pick for a different role"): `DraftState.pickSlot` is now only the role a pick was MEANT for (the coach's plan: `OpenSlots`, `BestSlot`, `Rank` read it); `DraftState.holder` is the player who has it, and every pick lands on the next player top to bottom in pick order (first pick -> top, second -> jungle ...; `DraftState.InOrder`, false = old behaviour for tests). `Lineup`, `Swap` and the team bands use `holder`, so after the draft every team has to swap. AI coaches sort with `DraftAI.FinalSwaps` -> `SortLineup` -> `BestAssignment` (all 120 ways to hand the five champions to the five players, best total `SlotValue`): in 112 region drafts every team needed swaps (4.4 players moved on average) and all but one ended exactly on the plan, so league results are unchanged. You: LOCK IN reads "for MID · goes to TOP for now"; the swap panel's coach line counts players holding someone else's champion with SORT IT; START GAME with players still unswapped asks first (`Game.Ask`: SORT AND START / START AS IS - as is, they play it where they are, off-position).
Unique kits (2026-11-20, user: "make every character have unique abilities" -> chose a full kit rework): before, the 165 abilities (55 x Q/W/R) came in 33 shapes (13 plain shields, 12 zone+stun...); now 129+ and no two champions share a kit. **Mechanics** (`Sim/Abilities.cs`, every hit on an enemy goes through `Abilities.Hit`, so any kind can carry any effect): new `AbKind`s Cone (wedge: radius, `arc` half angle), Beam (instant line), Chain (jumps `chains` times within 4.5 m, x0.8 each), Sweep (dash through a line hitting all), Global (every enemy the team sees), Stasis (caster untouchable). New `AbilityDef` fields: knock (+ push away / - pull in, stops at walls, `Abilities.Knock`, `Ev.Knock`), root, silence, fear, charm (forced movement in `MatchSim.TickChamp`, `Unit.forceBy`), burn/burnTime (ticks 2x a second as `MatchSim.BurnHit`), vuln, shred (+debuffTime), drain, mark (the marker's next hit adds mark x SpellBase), returns (boomerang shots), linger (zone keeps ticking `LingerTick` 0.22 x power with its slow / short root, `Ev.Pulse`), trap (zone armed for `trap` s, goes off when an enemy champion steps in), charges (recasts 1.2 s apart before the full cooldown, `Unit.charge`), resetOnKill (`Unit.lastAb` within 2.5 s), cleanse (`MatchSim.Cleanse`), revive (cheat death: survives at 25%, `Unit.reviveT`), speedUp, global (heal / shield every ally anywhere). Unit state: rootT, silenceT (`Silenced` blocks TryAbility), fearT, charmT, stasisT (`Invulnerable`), reviveT, burn*, vuln*, shred*, mark*. **AI** (`FighterAI.TryAbility`): rules for each new kind; defensive uses while retreating (stasis under 40%, speed / cleanse / revive buffs, traps dropped behind, knock / fear novas on the chaser); cheat-death shields saved for the ally about to die; global heals / shields read the whole team; `IsCC` counts root / charm / fear / silence / pulls. **Visuals**: `Vfx.OnCone/OnBeam/OnChain/OnPulse/OnKnock/OnStatus/Embers`, traps draw a faint rune for as long as they're armed (`Ev.Zone` crit), `MatchView.ChampStatus` = an icon over the head (silence / fear / charm / mark) and a ring at the feet (stasis / root / cheat death / vuln), floating words SILENCED / FEARED / CHARMED / ROOTED / CHEATED DEATH / RESET!. **Kits**: `Data/Kits.cs` (`K(id, Q, W, R)` + `Fx(name, Elem, Sig)`), called after `Seconds()` so it replaces the old definitions (the old lines in Champions.cs / ChampionsWave3.cs are now only stats, looks and positions). New champions from patches remix these (`Patches.Remix` copies every field). Balance: four rounds of `AiTest.ChampsAdd/ChampsReport` (250 games each, ~+-7% per champion): roles 45-56%, most champions 40-60%; tuned the ones off in every sample (knockbacks on engage tools pushed enemies away from their own team: Tidewall, Gorehorn, Gale now stun / slow instead). Shape: 36-43 kills, ~15.7 min; Lv85 v 70 95%, 78 v 72 71%. Every ability is cast in real games (Kirra's Nine Lives only near death).

Champion card in the draft (2026-11-20, user: "add champ info to the draft screen, stats, abilities"): `UI/ChampInfo.cs` `Game.ShowChampInfo(c, mine)` = a popup on `popup`: portrait, role / damage type / melee-ranged / positions, blurb, tags; six stats (health, attack, armor, attack speed, range, move speed) as bars against the roster min-max with very low .. very high; this season (win / picks / bans / patch) and, with `mine` (your five starters), who plays it best; the three abilities as cards (Q / W / R, `KindName`, cooldown, desc, and `AbilityFacts(ab)` = every number spelled out: "% of attack (+ AP as magic)", range / radius / cone, stun, root, silence, fear, charm, slow, knock / pull, burn, vuln, shred, mark, drain, charges, chains, trap, linger, revive, reset, cleanse, buffs). Opened by FULL INFO on the draft's right panel, a second tap on the selected grid tile, or tapping a picked champion in either team band. The right panel itself now shows a stat line (HP / ATK / ARM / AS / range / damage type) and each ability with its kind and cooldown. A new `AbilityDef` field should get a line in `AbilityFacts`. Pictures `Previews/ChampInfo`.

Post-match scoreboard, ability icons, Champions tab (2026-11-20, user: "after a match show the winner and loser and each players score line, dmg done, dmg taken, gold gained, heals, shielding done. update the champions tab, add ability icons"): **Results** (`MatchScreen.ShowResults`): winner block first, then loser, each with a header (WINNER / LOSER, team name, YOUR TEAM, kills, towers, gold, damage) and five rows: portrait, player (MVP), position + champion, K/D/A, CS, gold, items, damage done, damage taken, healing, shielding; the top value of each column in gold and a thin bar under each damage / heal / shield number against the game's highest. **Ability icons** (`View/AbilityArt.cs`, `Icon(ab, ult)` / `Tile(parent, ab, size, ult)`): painted with `ChampArt.Part` like item icons - a tile in the ability's element colour (`Vfx.Of(ab).e`, gold frame for ultimates) and a glyph per `AbKind` (dash arrow, leap arc, burst, shot (+ ring if it returns), hook, target (teeth for traps), cross, shield, up arrow, chevrons, sparkle, blade, hop arc, wedge sized by `arc`, beam, lightning chain, slash, globe, hourglass). The painter pads sprites to the tile's diagonal, so `Tile` overfills its box by 20% each side to make the tile fill it (ItemArt tiles do not, which is why they look smaller). Used on the champion card, the draft side panel (three rows: icon, name, key, kind, cooldown, description) and the Champions tab. **Champions tab** (`Screens.ChampionsTab`): role filter chips (`champRole`), each row = portrait, name, role, damage type, melee / ranged, positions, season form, a stat line (HP / ATK / ARM / AS / RNG / MS), blurb, and the three abilities with icons; tap a row for the full card (`ShowChampInfo` with your starters). Pictures `Previews/PostMatch`, `Previews/ChampInfo`.

Quick-sim scoreboard + side panel cooldowns (2026-11-20, user: "Quick-simmed matches still skip the post-match screen" / "ability icons ... cooldowns on the full-screen side panels. fix these"): the scoreboard is `MatchScreen.Scoreboard(t, sim, my, teamOnSide, top)`, used by `ShowResults` (watched games) and `ShowQuickResults(f, games, headline, pick)`. `LeagueSim.PlaySeries` takes an optional `onGame(sim, blue, red)`; `FinishRound(includeMine: true)` passes one for your fixture only, collecting `Game.QuickGame`s (thread-safe: the list is read after the round task finishes). `TickRound` then shows SERIES WON / LOST with your score, a GAME n W/L tab per game and that game's line + scoreboard; CONTINUE runs `AfterRound(headline)`. Side panels (`MatchScreen.Side.cs`): rows are 100 tall with the three ability icons (`AbilityArt.Tile`, 28 px) and a dark radial sweep (`SideRow.cdFill`, `Unit.CdOf(ab) / ab.cd`) while each recharges; the ult is grey and covered until `Brain.UltLevel` (6). Testing note: in the editor, frames don't tick while it is unfocused, so `U.Clear` (Destroy) leaves old UI in screenshots - DestroyImmediate the screen / popup children first. Pictures `Previews/PostMatch/quick_game1.png`, `side_cooldowns.png`.

Season leaders (2026-11-20, user: "track most kills, assists, solo kills, average game score for the season as each week goes by update it on the standings page"): `Unit.soloKills` (a kill with no assisting teammate, `MatchSim.ChampDied`); `MatchSim.RawScore(u)` (the old MVP formula; `Mvp` uses it) and `GameScore(u)` = 1-10, 6 = that game's average, +-1.5 per standard deviation (relative, so game length doesn't matter; league average is exactly 6.00). `PlayerData` season fields `sGames, sKills, sDeaths, sAssists, sSolo, sMvps, sScore` (+ `SeasonAvgScore`) and career `soloKills`, added in `League.RecordGame` (watched and simulated games of your region) and reset in `NewSeason`. Standings right panel switch SCHEDULE / SEASON LEADERS (`standingsLeaders`, `Screens.SeasonLeaders`): four equal boards (most kills with per game, most assists, most solo kills, best average game score with a minimum of half the busiest player's games, games and MVPs), top 5 each, your players highlighted in your team colour, "After week N". Other regions are decided by team strength (`QuickSeries`), so they have no player stats and the page says so. Seen in a 3-week test: junglers top kills, solo kills and game score. Picture `Previews/Standings/season_leaders.png`.

Jungle no longer tops every board (2026-11-20, user: "Yes, check it" after junglers led all four season boards): measured with `AiTest.Roles(n, level, seed)` (per lineup slot: K/D/A, solo kills, kills before 10 min, gold, CS, damage, game score, level and gold at 10 min, and each slot's kills by its mode / helpers / victim slot; keep n <= 6 per call). Before: junglers 8-10 kills a game (37-45% of the team's), Lv 7.8-8.3 at 10 min vs mid 7.4 / top 6.7 / bot 6.0, and with one helper in a gank they landed the last hit almost every time. Two changes: jungle camps pay `MatchSim.CampXpMul` 0.7 / `CampGoldMul` 0.75 (drake / colossus unchanged; `KillXpMul` / `KillGoldMul` exist at 1 for tuning), and `Brain.LeaveKill(t)`: a jungler holds its basic attacks and damaging abilities on a champion under 30% when a laner (not the support) is on it within reach and three of its hits finish it, `LeaveChance` 0.7 of the time, decided per target for 0.8 s. It must NOT depend on decision skill (a first version used `Smart`, so better junglers gave away more kills and 85 v 70 fell to ~70%). Respawns grow a little faster late (`RespawnPerMin` 1.8 -> 2.2) to keep kills in 35-45. After: jungle ~5 kills (27%), mid ~5 (26%), support 3.4, top 2.8, bot 2.7; jungle Lv ~7.1 at 10 min (= mid); 42-45 kills, ~16 min; 85 v 70 = 84% over 56 games (old code 80% on the same seeds - the 95% quoted earlier came from other seeds; batches of 14 vary +-10%). Still weak: bot (marksman) is the lowest-level, lowest-kill role and supports out-kill it.
Rules: league matches use the exact same sim as watched matches - never fake results in your own region. Anything order-dependent alternates sides each step (`flip`) and deaths resolve at the end of a step - keep it that way or blue gets an edge.

## Career (2026-11-18)
- **Owner start** (`UI/CareerSetup.cs`): name, then inherit an org (6 regions NA/SA/EU/CH/KR/OC x 8 orgs, `Data/Org.cs` `Regions`; prestige tier 1-5 sets players, staff, facilities, sponsors, fans, revenue share) or found one (`League.Found`: takes the region's last spot; random players with every role, random staff, level-1 facilities, sponsor tier 1, no revenue share, 6000 G), then rules (`CareerSettings`: patch size, new champions per season, tournament style, draft mode). Save version 5.
- **Regions**: your region plays full matches (worker thread); the other five use `LeagueSim.QuickSeries` (team strength + head coach drafting, logistic /6.5). Standings tab has region tabs.
- **Coaches** (`Data/Org.cs` `CoachData`, 2026-11-18 revamp): up to 3 per org (`TeamData.coaches`, first = head coach); for each stat the best coach counts (`TeamData.coach` = `CoachData.Composite`). Ban & pick (draft + meta reading `League.MetaRead`), Game plan (`League.GamePlan` reads the drafted comp via `DraftAI.StratFit` and picks a `Strat` - split push, big monster rush, front-to-back fights, scale, early group, look for picks - leaning toward the coach's favourite; weak game planners misread; execution = `StratPower`), Sweet talker (`League.SweetTalk`: brings an overpriced ask toward fair, stops late raises), Research (`OverallSeen` / `StarsSeen` estimates on other teams' and free players, lines of the opponent `ScoutReport`). Training (5th stat): each coach adds `TrainingPct` (0-10%) and the three stack (`League.CoachTrainingPct`), x the facility (`TrainingMul`). `MakeHeadCoach` reorders (head coach = the team's favourite-plan lean). Coaches don't haggle: hired at `MinSalary` (from their skills). COACHES tab + coach market (`S.staffPool`).
- **Potential stars** (`PlayerData.stars` 1-5, `League.RollStars`: 4% / 16% / 52% / 21% / 7%): weekly growth rolls x `Growth.StarMul` (0.55 .. 1.55) and per-stat ceilings (`SeedRookie`). Facility training +6% a level. Analysts and scouting trips are gone.
- **Transfer window** (`Data/Transfers.cs`, `S.phase` 3, `WindowWeeks` 3): opens at career start and every off-season (`NewSeason` -> `Transfers.Open`). Free agent board ~20-24 per region, ages 16-33 (`TopUpBoard`; nobody above region base + 4). Each window every player gets demands (`Prepare`: ask ~fair x 0.95-1.35, wants to start, greed, patience 4). `PlayerOffer`: under 85% = insult (-2 patience), close = counter (-1), met = maybe one raise (greed x (1 - 0.7 sweet talk)) else signs; bench for a starter-wanter costs x1.4 and stars (78+) refuse it; patience gone = won't talk again this window. Other teams' players: `ClubOffer` first (min fee from value, starter, tier, young 4-5 stars; one raise after you meet it; a swapped player counts at 80%; blocked = not for sale), then the contract; the fee is paid on signing (`Complete`). AI: `AiWeek` signs free agents, bigger orgs buy from smaller ones, and clubs bid for your unblocked players (`S.bids`, accept/decline on Home). Window closes via NEXT WEEK x3 or CLOSE WINDOW (needs 5 players). TRANSFERS tab: board with region / role / age filters and sorts, negotiation popup (club stage, player stage, contract 1-3 seasons, re-sign).
- **Loyalty and contracts**: `PlayerData.loyalty` (+1 a week starting; benched: -2 only if as good as the starter in their position, else 0, or +1 if 20 or under; no pay penalty (everyone signed for what they asked); +15 title / +5 playoffs), `contractYears` ticks down at season end; 0 = `expiring`: re-sign in the window (`ReSignAsk`: loyal players cheaper and patient, players who want out x1.5) or they leave when it closes. Loyalty under 25 = `wantsOut`: plays tilted (`Unit.mood` -0.35), fee x0.7, clubs bid more. `blocked` = not for sale (your roster toggle; AI tier 3+ clubs protect their best player half the time).
- **Affordability** (`Business.Affordable`): no org (yours or AI) signs a player, buys one, bids, re-signs or hires a coach unless it can pay the fee from cash and, if the new wages would make its weekly books negative, still has enough left to cover the loss until the next window. Screens say why a deal is blocked. Roster backfill picks the best affordable free agent (cheapest if none). Measured: 3 seasons, no org below 0.
- **Player profile** (`UI/PlayerProfile.cs`, tap any roster or transfer-board row via `ProfileTap`): org or free agent, stars, age, level, the seven stats their role uses (off-role stats hidden; other teams' and free players are research estimates via `League.StatSeen` / `OverallSeen` / `StarsSeen`), top 3 champions with portraits, asking salary (starter / bench) and transfer fee, or for your own players the contract (salary, seasons left), loyalty and flags; then traits, career, position pool, training focus, potential. Buttons: NEGOTIATE / MAKE AN OFFER / RE-SIGN / EXTEND CONTRACT (any time for your players: `Transfers.ExtendAsk` = at least a 5-20% raise by loyalty, adds seasons up to `MaxContract` 5, +4 loyalty).
- **Compare** (`UI/CompareScreen.cs`, COMPARE on transfer-board rows and other players' profiles): that player (research estimates) beside one of yours (default your starter in their position, arrows cycle the roster): level in that position, the position's seven stats as mirrored bars with the gap, stars, age, top champions, their ask + fee vs your player's salary and contract.
- **Player requests** (`Data/Requests.cs`, Home panel, generated at the end of season weeks, max 2 open, unanswered = denied): play an off-meta comfort champion (grant +3 and a promise for the next match week: kept +5 / broken -8; deny -4), let me start (a sub as good as the starter, 21+: grant +6 and they swap in, the benched starter -3; deny -6), I need a break (grant +5, sits out next match via `Starters`, comes back fresh `moodWeek` +1; deny -5 and plays tired -1), train this stat/champion (grant +3 and sets the focus; deny -2). Mood: `Unit.mood += 0.25 x moodWeek`.
- **Business** (`Data/Business.cs`, ORG tab): weekly sponsor (tier pay) + merch (fans x 0.02 x shop level) + revenue share x 3000 + 450 stipend - wages - staff - upkeep. Upgrades: training facility (2-5), merch shop (1-5), sponsor tiers need fans. Season end: revenue share from standing, sponsors leave if fans fall, AI owners reinvest. A founded org starts around +70 G a week.
- **Living game** (`Data/Patches.cs`): a patch at season start and mid-season (`ChampDef.patch`, in `MetaPower` and unit stats); 1-3 generated champions a season (seeded name, role, stats, abilities remixed from same-role champions, recoloured look via `ChampArt.Recolor`, fx copied); saves keep `newChampSeeds` and `Patches.Restore` rebuilds them on load.
- **Drafts**: every champion has skill, skill2 and ult. Fearless (a team can't replay its champions in a series) and hardcore fearless (nobody can pick anything played) via `DraftState.locked` + `ApplyFearless`; thin pools skip bans first (`ShouldPassBan`), then lift the oldest game's locks (30 champions can't fill a hardcore Bo5).
- **Playoffs** (`Data/Playoffs.cs`): single elim (top 4), double elim (top 4), Swiss (all 8, three rounds, best 4 to semis), groups (top 6, two groups of three, crossed semis). The last match is always "Final", best of 5.

## Measured (2026-11-18)
Same champions, all stats equal: Lv90 v 60 92-100%, 85 v 70 ~67-83%, 78 v 72 ~58-67% (2026-11-19 with shotcalling: 100 / 83 / 67, 12 games each). One stat high (92) v low (55), everything else 75: CS 67%, SkillDodge 83%, Warding ~71%, SkillHit 58%, Focus/Attitude 58%, Smiting/Ganking/Roam ~50-60% (they show in their own numbers: big smites, gank kills, roams). Tests: `AiTest.StatImpact(stat)`, `StyleImpact(a, b)`, `Pace()`, `Skill()`, `Mirror()`; `UiShot.Shot(folder, name)` renders menus while the editor is unfocused.

## Rules of thumb
- New champion = one `C(...)` line + a `P(id, positions)` line + an `S2(...)` second skill in `Champions`; give it tags for the draft AI. `Unit.hitBy` / `judged` arrays are sized 10 (5v5).
- Validate AI changes with `AiTest.Skill()` / `Mirror()` / `Game()` before handing over.
- Stop Play mode before editing scripts via MCP.

## Map rework, safe recalls, ganks (2026-11-21)
User: "jungler gets fed: camp, mid, camp, mid... rework the map so the jungler has to get close to top and bot, extend mid, mid laners recall unsafe, make all roles recall safer". Measured with `AiTest.Roles(6, 78, 9100)` before -> after: jungler kills 8.8 -> 4.9 a game, jungler level at 10 min 8.1 -> 6.9 (mid 6.7), mid deaths 7.8 -> 4.9, jungler's time out of base 0-15 min top side / mid / bot side 24 / 51 / 25% -> 38 / 27 / 35%, recalls cut by damage ~half -> almost none (mid deaths after a cut recall 0.9 -> 0.1 a game). Kills 34-36 a game, ~16 min (`Mirror(26)`), Lv85 v Lv70 79% (two `Pair` runs), blue 50%.
- **Map**: see the Map line above. `MovePace` 0.8 -> 0.88 (now a static) so walking times stay close to the old map; tower / core health 3400 / 5000 -> 3700 / 5500 because with longer walks back to defend games were ending at ~13 min.
- **Safe recalls** (`Brain.SafeRecalls`, FighterAI): `StartRecall` only channels when `RecallSafe()` (no recent damage, no seen enemy champion within `RecallClear` 12 m + his range, none who vanished within 14 m in the last 6 s, no enemy minion within 7.5 m, no monster targeting us, not under an enemy tower); otherwise `recallWalk` = walk toward the fountain and channel the moment it is safe (`Act` runs during the walk). During the channel `RecallThreat()` (any damage, a seen enemy within his range + 6 m, a minion within 5.5 m, a monster on us) stops it and walks on; an enemy in `near` turns the walk into a Retreat. Weak decision-makers still channel on the spot 20% of the time. Before this, junglers recalled while a camp monster was still hitting them (22 of 30 recalls a game were cut).
- **Ganks hold** (`Brain.KeepGanks`, `GankTime` 14 s, `gankUntil`/`GankOn`): a gank used to end the moment the jungler fought anyone on the way or took a ward detour (mode left Gank and `JungleTask` dropped it after 1.5-3 s). Now it resumes from Jungle / Fight until the time runs out or the target dies; a Retreat or recall ends it, and ward trips wait.
- **Tests**: `Roles` also prints recalls (started / done / cut / died after a cut) and jungler ganks per lane with outcomes (target killed / jungler killed, via `Brain.GankStarted` / `LastGank`) and where the jungler spends 0-15 min. Map picture: `Previews/Map/map_v2.png` (rendered from `MapArt.Texture` through a RenderTexture; towers cyan / red, buffs orange, small camps yellow, objectives magenta).
- **Time cap** (user: "no time gate on matches - death timers and the two big objectives late game should be enough for even a bad team to end"): `MatchSim.TimeCap` 20 -> 45 min, a safety limit only. Measured 14 mirrored games each: Lv80 avg 16.8 min, longest 23.1; Lv65 avg 15.3, longest 22.8 - nothing near the cap. If a weak team can't close with Colossus + Ancient Drake + full builds, fix that, not the cap.

## Bot lane as a 2v2 (2026-11-21)
User: "bot laners are weak cus they play so scared till late, tops just push and farm minor trades". Every lane trade / all-in was judged as a 1v1 (`Edge` = `TimeToKill` ratio), so in bot the marksman read one enemy and ignored both supports, and the support never started a trade (it only followed the carry's target). Now (`Brain.DuoLanes`, FighterAI):
- `Edge` for a bot laner against an enemy bot laner = `DuoEdge`: how long our duo (`Rate` of each of us within 13 m of the target) takes to kill him vs how long their duo (seen, or lost from sight under 4 s ago, within 13 m) takes to kill me.
- A duo winning the 2v2 (edge >= 1.1) stands 1.2 m further up; `BotTradeBonus` 0.2 added to a bot laner's wish to trade; bot all-ins need `DuoAllIn` 1.35 (solo lanes 1.6).
- `SupportStarts`: with its marksman beside it and nothing targeted, the support opens a trade (`Trade`) on their marksman (or the nearest bot laner). `PartnerTrade`: a bot laner whose partner is trading / fighting an enemy bot laner within 10 m goes in with them, after a last hit that's ready.
- Supports leave kills to their marksman like junglers leave them to laners (`LeaveKill`: target under 40%, marksman within range + 2.5 m, four of his hits finish it).
- Kill sharing loosened (2026-11-21, user: "junglers dont need to always share kills, supports can take some just shouldnt use a strong ability to take it, if they auto the last hit they deserve it"): `LeaveKill(t, skill)`. Junglers `LeaveChance` 0.7 -> 0.4, and the roll is now kept for 0.8 s either way (before, a "take it" roll was re-rolled every step, so a jungler left nearly every eligible kill). Supports never hold basic attacks (`SupportAutoKills`); they hold damaging skills / ult `SupportHold` 0.85 of the time. Roles(6) x seeds 9100 + 9300, old -> new kill share: jungle 30 -> 35%, mid 28 -> 27%, top 16 -> 11%, bot 15 -> 17%, support 10 -> 10%.

### Power curves, any-class jungle, preference comfort (2026-11-21)
User: "we need variety some good early game champs some decent all game champs and some late game champs ... jung should be any type, a supportish, a mage, a fighter, a tank and maybe even ... a marksman", and "this makes the pref carries, pref supports, prefers melee not just for show". Found first (`Drivers` damage tracking, `MatchSim.Unit.dmgTot` = test-only damage per enemy this life): gank damage was not higher - the laner had done ~1,050 of the victim's damage and the jungler ~410; the jungler lands the kill because it arrives last and hits ~25% harder a second (fighter / assassin auto stats + ~690 gold from kills).
- `ChampDef.curve` (`Curve` Early / Even / Late, `Champions.Curves()`): three of each per class (tanks thane, ironjaw, gorehorn early / grumhold, tidewall, frostmaw late; fighters rook, brakka, mako / sable, kaida, varga; assassins kestrel, quill, kirra / nyx, vesper, moth; marksmen juniper, cinder, rivet / pip, silas, lark; mages isolde, ashra, hex / zephra, solenne, verdant; supports hollis, kettle, cairn / lumen, posy, bellamy; the rest Even). `Champions.CurveMul(curve, level)` scales attack damage and ability power (so every spell) in `MatchSim.RefreshStats`, health half as much: early +10% at level 1 to -14% by 14, late -10% to +18% (cross ~level 6-7). New champions from `Patches.Make` take a curve from the seed (not the random stream, so released champions in old saves keep their stats). `CurvesOn` test switch. UI: champion info, draft list and champion list show EARLY GAME / ALL GAME / LATE GAME (`CurveName`, `CurveColor`). Draft: `DraftAI.StratFit` Scale +0.6 for late / -0.3 early, EarlyGroup the reverse.
- Jungle open to every class: hollis (hook support), cairn (engage support), hex, umbra (mages), gale (marksman) also play Jungle. `Brain.ClearMul` (`JungleClearCatchUp` 0.35): a jungler's monster damage is raised for low-attack champions (support 46 ad x1.36, mage x1.23, tank x1.19, fighter ~x1.03), so every class is level 5.8-6.4 at 10 min. `Brain.GankFromLevel` 3: no level-1 ganks (Gale ganked at 0:48 and never got a camp).
- `Brain.PrefComfort` 0.05: +5% to aim / mechanics (`effMech`) on a champion that suits the player's preference (`PlayerData.Prefers`: Carry = marksman / mage / assassin, Support = supports or anything that plays support, Poke = ranged, Melee). Preferences already sped up mastery (+50%), and the draft weighs mastery (0.55 + 0.45 x mastery), so with mage / support / marksman junglers a jungler's preference now matters in the draft too. Existing saves: players' mastery on the five new jungle options is whatever it was (low for junglers), so they pick them rarely until learned.
- Measured with `AiTest.CurveTest(n, seed, reset)` (48 games, equal players): kills per 100 champion-minutes 0-8 min early 17.1 / even 12.8 / late 10.8; the comp with more late champions wins 47% under 14 min, 44% at 14-18, 78% at 18+ (9 games). Junglers by class: tank 65% (20), fighter 48% (29), assassin 38% (26), mage 55% (11), support 63% (8), marksman 2 games. Gale forced into the jungle (6 games): 23-44 CS and level 5-6 at 10, won 2. Lv85 v 70 93%, 78 v 72 71%, mirror blue 45% over 44, ~36 kills, ~15.5 min. Team's top killer (14 random-skill games): JG 50 / MID 21 / TOP 18 / BOT 11%.

### Patches change real numbers, with detailed notes (2026-11-24)
User: "patches need more details like what got buffed or nerfed". Before, a patch moved a hidden per-champion multiplier (`patchPower`, applied as `statMul` in matches) and the notes said "Ashra +5%".
- `Patches.Apply` now gives each touched champion 1-2 concrete changes (`Patches.Lever`: Hp, Ad, Armor, AtkSpeed, Move, AbPower, AbCd, AbCc; plus Legacy for old saves) picked from its role's list (`RoleLevers`: tanks health / armour / crowd control / cooldowns, marksmen attack / attack speed..., ability slot: ult 25%), sized so the strength change matches the old `Strength` setting (`Weight` per lever: 1% health ~0.6% strength, 1% cooldown ~0.35%...). Each lever stays within ±30% of launch (`LeverMin/Max`); a champion already above 1.15 / below 0.85 estimated strength is pulled back the other way. Every change is a `PatchChange` (season, patch, champion id, lever, slot, multiplier, buff, text like "Holy Light cooldown 8 s → 8.3 s") in `LeagueSave.patchLog`.
- `Patches.Sync` (load / Restore / Grow / Apply): launch numbers back from a snapshot taken the first time (`snap`, per champion id: stats + each ability's power / cd / crowd control), then every change replayed in order (checked: two re-syncs, identical numbers). `ChampDef.patch` is now the summed estimate of its changes (draft AI `MetaPower`, solo queue, champion screens); matches no longer multiply by it (`statMul` = mastery only). Older saves: their non-1 `patchPower` values become one Legacy change each (health and attack x that).
- UI: Champions tab > PATCH NOTES (`Game.PatchNotesView`: each patch newest first, each champion with BUFF / NERF and its lines); the champion card lists its last 3 changes; the news line says "Patch 1.2: 4 buffed, 5 nerfed (...)". Screen `Previews/GameLook/patch_notes.png`. Win-rate effects of the new patches not benched (launch balance is unchanged: no patch at launch).

### Weekly growth on the roster, solo queue ladder, server champion stats (2026-11-24)
User: "show exp gain per week for my roster, i cant tell if some arent gaining any skills over weeks, show solo que rank for top 250 players on server, then also have a tab for champ win rates and play rates, and ban rates for the server".
- **Growth history**: `Growth.Tracked` wraps `Growth.Week` in `League.EndWeek` (rosters and free agents) and records `PlayerData.gainLast` (per stat), `masteryGainLast`, `gainLog` (stat points per week, last 8), `ovrLog` (lane overall, last 9); `Growth.Peaked` = every role stat at its ceiling. Training only runs in season weeks (not the transfer window). Roster rows: `Game.GrowthLine` under the training button - "GROWTH last wk HIT +1, ATT +2 (top 3) · 5 wk +17 pts · OVR +1.7", PEAKED (amber) or NOT GROWING (red: 3 weeks with no points and no mastery).
- **Solo queue** (`Data/SoloQueue.cs`, saved as `LeagueSave.soloq` / `soloRegions`; `Ensure` on load and before use): an account per pro / free agent (level `ProSkill` = overall x0.9 + best mastery x0.1) and `Amateurs` 300 per region (level ~N(50, 11), 20-88, random-walking; names `League.LadderName`). `Week()` from `League.EndWeek` and `Transfers.NextWeek`: pros play 6 + 1.6 x streaming hours games (12 starters / 28 bench / 35 off-season), amateurs 10-35; win chance = 1/(1+10^((mmr - TrueMmr)/400)) + (champion patch power - 1) x 1.4; ±22 MMR a game (`TrueMmr` = 300 + 28 x level). Champions played: 15% the meta pick (patch power^12), else pros' top-3 mastery / amateurs' three mains; `played[]` per account (most played shown). Bans: games x min(0.85, 10 x weight / sum), weight = power^14 x popularity. `NewSeason`: MMR 1500 + 0.6 x (mmr - 1500), records cleared, champion stats halved. Ranks by place (`Tier(a, place, cutoff)`): 1-50 Challenger, 51-150 Grandmaster, 151-250 Master (LP = MMR over the 250th), below that 200 MMR per tier under the cutoff. ~130 ms per `EndWeek` in the editor with everything.
- **SOLO Q hub tab** (`UI/SoloQScreen.cs`, `Tab.SoloQ`, icon "soloq"; nav buttons 84 tall now): region buttons, LADDER (top 250: #, team tag + name, role, rank, W-L, win %, most played; your players highlighted and listed with their place wherever they are) and CHAMPIONS (win / pick / ban rate, games, a tier letter from win rate and presence; sort by any). Screens `Previews/GameLook/roster_growth.png`, `soloq_ladder.png`, `soloq_champions.png`. Test note: calling `EndWeek` repeatedly without advancing `S.week` reuses the same random seed each week.

### Objective setup, wards for early warning, farming (2026-11-24)
User: "the grouping thing seems more like chaos than pros... no proper set up or scouting, just start big obj solo and watch some of your team slowly arrive... 3 from other team jump in then 5 v 4", and "warding a cm from your own tower range feels dumb".
- **Objective setup** (`TeamCall.Stage` Gather / Take, `TeamCall.Setup` every 0.5 s, `ObjectiveSetup` switch): an objective call first gathers at `staging` (7 m from the pit toward our base, not in a wall); supports / junglers ward the pit from there (`PlanTask`), nobody hits it. Take when `gathered` (on-call allies within `GatherRadius` 8 m of the staging spot or 9 m of the pit) >= `Clamp(enemies alive, 2, 4)`, the pit is warded or `SetupMax` 6 s passed, and `gathered >= contest + 1` (enemies seen within 16 m). Dropped after `GatherTimeout` 35 s. During Take, if seen enemies near the pit outnumber ours there (and >= 2), back to Gather. Weak callers skip the setup sometimes (chance 0.75 - 0.75 x caller dec): messy teams still rush. Also: a player on a call with no ally within 10 m and not attacked needs x1.3 the fight balance to start one (get to the group first). Measured (6 games each, level 82): team at the pit when it starts 2.2 -> 3.1, starts with 4+ there 11% -> 33-41%, deaths near the pit starter 14 / other 21 -> 10 / 31, objectives 15 taken / 1 lost, game ~16 min, ~35 kills.
- **Wards** (`Brain.SmartWards` in `TryWard`): a spot within `TowerSight` + 2.5 m of our own tower -1.6 (the tower already sees it); a spot 2-16 m ahead of us along that side's lane progress (toward their side) +0.7, more than 4 m behind -0.6. 4 games x 15 min: wards inside own tower sight 42% -> 3%, average ward 3.7 m further toward the enemy.
- **Wards, second pass** (user: "Warding is still dumb. Just at edge of tower."): the real cause was the spot list - all 47 `Vision.Spots` were river line / lane edges, and on this 66 m map the river is only 13-15 m from each team's towers, so there was nowhere further out to ward. `Vision` now adds open jungle ground every 3 m (off lanes and river, not by a fountain, not in a 1-cell gap; 95 spots). `TryWard` scores each by `Vision.NewVision` (about 24 points in ward range it could see that no tower or ward of ours already sees: river / objective 1.2, their jungle 1, ours 0.5, else 0.35; x2.5 - 0.6), the tower penalty fades from -1.6 at 11.5 m to 0 at 17 m, a laner whose wave is up walks 7 x ward further to ward, and spots that couldn't beat the best one skip the vision count (no bench cost). Objective wards (`PitWard`) go on the far side of the pit, toward their fountain. 4 games x 15 min, against the original: inside own tower sight 42% -> 8%, 16 m+ from it 27% -> 56%, half the wards on the enemy half, enemies first seen by a ward 9.2 -> 9.9 m from our nearest champion. Map: `Previews/Wards/blue_wards_after.png` (before: `blue_wards_before.png`).
- Farming (below) kept: `HoldSwing` and `MinionClash` 0.55.
- Balance after these: out-of-band runs retuned through `LaunchTune` (bellamy 1.147, wisp 1.049, maribel 1.035, isolde 0.917, kirra 1.025, gorehorn 0.924 + Stampede trail slow 0.35 -> 0.2, juniper 0.927, moth 0.961). Last two 3,300-game runs pooled: all 55 at 45.4-54.5. Single runs swing ±5 for champions with ~320 games (varga 49.7 then 58.9).

### Low CS - investigation (2026-11-23/24)
User: bot 8 CS / mid 36 at 4 min; a 14-min game had laners on 42-70 CS (pros ~110-130). Measured: on average bot and mid are even (~15 at 4:00, skill 78); the real problem is every lane last-hits only ~43% of lane minions (skill 85, 10 min). Of the minions a laner stood next to (Lane mode, < 12 m) and lost: ~440 swing on cooldown (hit too early / shot in flight), ~290 standing out of range with no target, ~175 walking in too late, ~105 in range and ready but held. Added `Brain.HoldSwing` + `CsDiscipline` (FighterAI: don't swing at a minion it won't kill when that leaves it to the wave or another minion becomes a last hit before the next swing; get in range of the next last hit within 2.5 s instead of 1.5 s): 43% -> 47% last-hit, cs@10 top 53 -> 59, bot 43 -> 47 (8 games each). Not enough. 2026-11-24: measured a clashing minion lives ~10.5 s and is one hit from death for ~1.2 s (under a champion's swing time); `MatchSim.MinionClash` 0.55 (minion-on-minion damage, applied at the top of `Damage`; champions and towers unchanged) -> 51-52% last-hit, cs@10 ~50-60 for laners (0.4 gave the same). Where lane minions go now (skill 85, 0-10 min): 47% the laner, ~22% while the laner fights / retreats / is dead / recalls / plans (games have ~15 kills by 10:00, pros 5-8), ~12% lane mode but 12 m+ away, ~13% timing / position right beside it. Ahead teams spend most of 10:00+ in Plan mode (grouping, objectives) and stop farming; games end 12-16 min. Open design question for the user: fewer early fights and side-wave farming between objectives, or keep the action. Neither change benched for win rates or built. The rest of this entry is the earlier note: next suspect was waves kill each other too fast for a ~1.1-1.25 s swing (minions `MatchSim` line ~658: hp 340 / 260 x `MinionHpMul` 0.71, ad 15 / 22 x `MinionAdMul` 0.6 - measure how long a wave clash lasts vs real LoL's ~15-25 s), then laner standing distance (`LaneTask` `back`). Win rates not re-measured after HoldSwing; not built.

### Mechanics pass: no two abilities play the same (2026-11-23)
User: "very few abilities should share designs" -> "mechanics pass". Measured first: grouping the 165 base abilities by kind + every effect field, 57 shared their exact mechanics with another in 26 groups (4 slowing cones, 3 stunning hooks, 3 plain chains...). Now 165 signatures for 165 abilities (re-check: the reflection audit in this entry's session, kind + non-zero effect fields + area heal / shield).
- **New twists** (`AbilityDef`, implemented in `Sim/Abilities.cs` + `MatchSim`; any kind can carry them where it makes sense): `echo` (Zone / Nova / Cone / Beam / Leap go off again after N s at half power with no hard crowd control - `MatchSim.echoes`, `Abilities.RunEcho`; `Hit(..., weak)` = slow / short root only), `reap` (+x of missing health), `grapple` (Hook: the caster flies to the target), `chainGrow` (jumps hit harder instead of x0.8), `splash` (Heal / Shield: `Area` of 2.5 m round each ally touched, with the ability's effects), `regen` (heal over 3 s: `Unit.regenT/Rate`), `refund` (cooldown back per enemy champion hit: `Unit.Refund`), `trail` (Dash / Sweep: half-power fields every 2.4 m along the run), `blockShots` (a `ZoneFx.blocker` wall that destroys enemy projectiles; implemented, not on any ability yet), `rewind` (Blink / Tumble: snap back after N s unless stunned / rooted: `Unit.rewindT/Pos`), `empowerAllies` (Haste: allies' next attack), `puddle` (Shot hit / Tumble start: a half-power field), `farBonus` (Shot / Cone / Beam damage by distance; negative = point blank: `Abilities.Far`), `onHitSlow` (Buff: autos slow, `Unit.buffSlow`, `Projectile.slow`), `endBurst` (Stasis: a burst when it ends, `Unit.stasisAb`). `Abilities.Area` is the shared "hit everyone within r" used by novas, leap landings, splashes, bursts and echoes. Trails and puddles (`ZoneFx.mul` 0.5) never root, only slow.
- **Who got what** (`Data/KitsMechanics.cs`, `Champions.Mechanics()` after `Kits()`; base power lowered where the twist adds damage): Cleave reap, Frost Breath echo, Gale Volley far bonus (Pebble Volley keeps the plain slowing cone); Jaw Snap drain, Spear Sweep push (Rending Claws keeps shred); Pincer Grab grapple, Rivet Hook silence instead of stun (Chain Hook keeps it); Ricochet growing chain, Arc Bolt refund, Dust Bolt silence; Petal Mend / Holy Light / Dawn Shield splash (Dawn Shield also blinds), Rushing Tide regen, Grand Finale empowers allies; Arrow Rain shred instead of slow, Flare echo, Snare Trap vuln, Big Bertha knockback, Blizzard frostbite (vuln); High Noon reap, Ember Lance echo; Stampede trail, Death Roll reap, Flutter puddle, Static Step rewind, Scratch refund, Scatter Shot point blank; Overclock slowing shots, Frozen Tomb shatter; Bog Snare bog.
- Test counters `Abilities.Twists` / `TwistNames` (Interlocked; read after `AiTest.BenchStart`). In 218 games every twist fired except `blockShots` (on no ability): echo 3751, reap 1458, grapple 1726, chainGrow 1811, splash 4172, regen 240, refund 1191, trail 296, rewind 324, empowerAllies 409, puddle 1838, farBonus 6070, onHitSlow 7777, endBurst 567. Grapple was then limited to champions (it flew the tank onto minions).
- Balance: first 1,100 games read Saffi 40 / Pip 58.5 / Posy 58 (twists overshooting); Ricochet 0.95 -> 1.05, High Noon 2.6 -> 3.0, Overclock slow 0.25 -> 0.15, Petal Mend splash 0.5 -> 0.35, Arrow Rain shred 0.25 + power 1.55. Then 3,300 games: out of band moth 43.5, vesper 44.7, solenne 55.4, nyx 55.7, pip 56.1, posy 56.8, brakka 58.3 -> `LaunchTune` x (1 - 0.007 per point past 47 / 53): moth 0.947, vesper 1.015, solenne 0.983 (new), nyx 1.053, pip 0.978 (new), posy 0.793, brakka 0.897. Check run (3,300 games, other seeds): those seven 46.1-52.5; pooled with the run before for everyone else, all 55 at 45.5 (tidewall) - 54.7 (gorehorn). Single runs still swing ~±4-5 per champion (gorehorn 50.6 then 58.7).
- Descriptions in `KitsMechanics.cs` are kept under ~80 characters: the Champions list gives each ability one line (Snare Trap's 90-character text ran into the next ability).

### Game look for the menus (2026-11-23)
User: "lets make the ui look more like a game and less like a prototype app". Done in the shared toolkit so every screen changed at once (`UI/U.cs`, new `UI/UiStyle.cs`, `UI/UiFx.cs`):
- **Fonts** (`Assets/Resources/Fonts`, licences in `FONTS.txt` / `*-OFL.txt`, both SIL OFL 1.1): Rajdhani Bold (downloaded from google/fonts with the user's OK) = `U.Display`, Inter Regular / SemiBold (copied from the Unity editor install) = `U.Font` / `U.Strong`. `U.Label` picks: bold at size >= 24 -> Display at x1.15 size (it runs small), smaller bold -> Inter SemiBold, else Inter; Inter labels get `lineSpacing` 0.92 (its lines are taller than the old LegacyRuntime font's). TextMesh in the match view uses `U.Font` (Inter).
- **Shapes**: `U.Box` with no sprite is now `U.Chamfer` (top-left / bottom-right corners cut at 45 degrees, lighter at the top; sliced); buttons `U.ChamferBtn` (bevel: bright top edge, dark bottom), a drop `Shadow`, `UiPress` (sinks to 0.95 while held), a text shadow on light text, and gold (`U.Accent`) buttons get `AddShine` (a streak crossing every ~3 s inside its own `RectMask2D` child, so other children aren't clipped). `U.Panel` boxes get a gold tick on the top edge (`UiTick` hides it on panels under 360 wide: draft tiles, chips) and are a little see-through (0.9). `U.Btn` a shade lighter (the bevel darkens it).
- **Backdrop**: `U.Arena(parent)` = a generated arena texture (navy to violet, faint hex grid, warm floor glow, vignette) + two slow stage lights; replaces the flat background on the hub, career setup, draft and the "simulating" screen (the title keeps its own).
- **Hub**: tabs are `U.NavTab` (icon from `U.TabIcon(key)`, drawn in code, name in the display face; the open tab is gold with the shine and an arrow into the page); header bar darker with the team colour glow and a team-colour rule along its bottom; a new page fades / rises in (`UiFadeIn`, only when the tab changes, not on rebuilds).
- **Match HUD**: the score bar has team-colour glows from each end and a gold edge under the clock.
- Fixes found on the way: news rows grow with wrapped stories (were fixed 68 tall); `U.Fit(text, min)` = best fit to one line (roster mastery line, draft tile names / roles - the names used to run under the next tile); the champion list's header line stays one line; Settings volume lit two buttons for 0.45 (now the nearest level only).
- Screenshots `Previews/GameLook/*.png` (home, roster, org, transfers, standings, champions, coaches, settings, title, draft, match, career_setup). Harness note: with the editor unfocused no frames run, so `Destroy` never happens between `execute_code` calls - old screens pile up under new ones (invisible under the full-screen backdrop, visible behind the match view). For clean shots `DestroyImmediate` the screen's children first. Not seen on the phone yet; Rajdhani / Inter add ~1.5 MB.

### Every ability its own look, sounds everywhere, round results (2026-11-23)
User: "very few abilities should share designs ... then also we need way more sounds for everything in the game, then ... after your match all the matches is just a line of text off screen" (earlier: "i see too many shared things appear on screen and i had no idea what was happening"). This pass is about how abilities LOOK and SOUND; their mechanics were not changed (many still share a kind + effect, e.g. dash + stun).
- **Looks** (`View/AbilityLooks.cs`, `View/Motifs.cs`, `View/Vfx.Abilities.cs`): before, 165 abilities shared 42 `Sig` effects tinted by 14 element colours, every cast fired the same flash, and champions released in a career copied other champions' effects. Now each ability has an `AbLook` = two colours + a main and second `Motif` (57 shapes drawn in code: rock, shard, flame, fang, skull, bell, gear, wing, paw, hammer... white / grey so they tint; `Motifs.Glows` = additive) + a `Flair` layout (19: Burst, Spiral, Rain, Fountain, Implode, Orbit, Pillars, Shockwave, Spikes, Scatter, Twin, Bloom, Clouds, Meteor, Vortex, Crown, Wave, Streak, Storm). All 165 base abilities are listed by name in `AbilityLooks` and no two share motif + motif + layout; a missing name falls back to its element. `Vfx` is partial: the sim event says what happened (zone, nova, cone, beam, chain, shot, dash, blink, heal, shield, buff / stasis / execute in `OnCast`), the look says how it looks (`DoFlair`). Zones mark where they land at once (disc + ring closing for the delay). Particles gained mode 3 (orbit a unit, `P.fu`) and `hold` (solid, fades over the last third); pool cap 850. Patch champions: `AbilityLooks.Derive` (template's layout, a different motif, colours toward the champion's) in `Patches.Make`. Ability icons (`AbilityArt.Icon`) are now the look's colour + motif. The old `Sig` / element tables stay only as the element source (`AbLook.e`, sounds and trails) and for basic attacks.
- **Ability names** over the caster (`MatchView.Callout`, team colour, dark copy behind): Settings > ABILITY NAMES OFF / ULTIMATES (default) / ALL (`MatchView.AbilityNames`, PlayerPrefs "abNames").
- **Sounds** (`Audio/Sfx.cs`, still all synthesized): cast by element (14) + a sub drop for ultimates, impact by element family, dash / hook pull / blink / shield / buff, status pops (root, silence, fear, charm, stasis, revive, burn, mark...), melee swing by `Swing`, basic shots by `Proj`, tower down, first blood, double..penta (`MatchView.KillSting`: kills by one champion < 10 s apart), ace, smite, ward place / swept, level up, recall, respawn, item buy, epic monster roar, match start horn. Menus: tab, popup, coins in / out, signing, error, week turning over, fanfare (titles, promotion), sad sting (relegation), draft lock-in. Music: menu (84 bpm), draft (120 bpm, tense) and match loops, `Sfx.PlayMusic(Track)` from ShowTitle / ShowHub / ShowDraft / ShowMatch. Most match sounds only play when on screen (`OnScreen`) and each clip has a minimum gap (`Play(..., gap)`). Every clip is normalised in `Make` (peak 0.85, RMS at most `MaxRms` 0.2: the noisy ones were clipping hard). Start-up ~260 ms in the editor; the match sounds and the draft / match loops are made when first needed (~300 ms at the first match).
- **Round results** (`UI/RoundResults.cs`, `ShowRoundResults` from `AfterRound`): replaces the popup that listed every match of the week (all regions, both divisions) as text lines. Season news in a gold strip, your series as a big WIN / LOSS card, then a scroll list: your league, internationals, the rest of your region, other regions, two results per row (colour strips, winner bright, score, playoff stage). CONTINUE stays put.
- Checks: `Editor/FxSheet.Stage("name, name...", file, t, cols)` (Play mode after `UiShot.TestMatch`) stages abilities side by side as their real events and renders `Previews/Abilities/<file>.png`; icon sheet `Previews/Abilities/icons.png`; round results `Previews/PostMatch/round_results.png`. Not checked: a whole match watched with the new looks and sounds (only staged sheets and a still), sounds by ear (only measured: peaks, loudness), phone performance in big teamfights.

### App icon, title screen, UI pass 1 (2026-11-22)
User: "give the game its own app icon so its not unity icon. and make a better title screen for a esports game, then lets work on all the ui to be looking better and staying informative".
- **Icon**: original crest (gold-trimmed heater shield, lightning bolt, three stars) on a dark violet arena gradient with stage lights, drawn by `Tools/make_icon.py` (PIL) into `Assets/Icons/icon_full.png`, `icon_background.png`, `icon_foreground.png` (adaptive: crest inside the middle two thirds) and `Assets/Resources/UI/crest.png` (transparent, used in game: `U.Crest`). `Editor/AppIcon.cs` (`Clutch > Set App Icon`, also called by `Clutch > Build Android APK`) sets the default, adaptive, round and legacy Android icons and the import settings.
- **Title screen** (`Game.ShowTitle`): violet-to-night gradient (`U.Grad`), two swaying stage beams and a breathing floor glow (`UI/UiFx.cs` `UiPulse`: alpha / sway / drift on unscaled time), faint court lines, the crest with a halo, CLUTCH LEAGUE with a gold bar and "ESPORTS ORG MANAGER", six champion portraits lined up either side (Maribel, Isolde, Kestrel | Orrin, Nyx, Kord), CONTINUE with a one-line summary of the save (`League.SaveSummary`: team, region, division, season / phase, record), NEW CAREER, a footer line.
- **Toolkit** (`UI/U.cs`): every Panel / Panel2 rounded box gets a faint white `Outline` rim; `U.Grad` sprite; `U.Chip(parent, caption, value, colour)`.
- **Hub header**: team-colour badge with the tag, name, region / division / owner (+ titles), and four chips (season + week / phase, record + place, bank, fans) tinted with the team colour.
- **Home**: "YOUR SEASON" strip above the play buttons (`Game.SeasonStrip`: place in your division, record, playoff / relegation / promotion line, last five results as W / L, next three opponents); news shows the date small and dim over the story.
- **Fixes**: Org fan card text was invisible (wrong `Fill` order), streaming line in the books shortened, roster rows 214 tall with the fans / streaming line on its own row.
- **Lists keep their place** (user: "picking what is being trained on the bottom recruits drags the screen back to the top"): every hub button rebuilds the hub, so `Game.ShowHub` saves each `ScrollRect`'s content position before `Clear()` and puts them back (in order) when the tab is the same as last time (`lastHubTab`). Switching tabs still starts at the top.
- **Quitting** (user: "need a way to close the game"): QUIT on the title screen (does not save - the career was saved on the way out of the hub, and a deleted career must stay deleted) and SAVE AND QUIT in Settings (`Game.QuitGame(save)`; `Application.Quit`, stops Play mode in the editor). Nothing saves when Android backgrounds or kills the app; most hub actions save as they happen.
- Screenshots: `Editor/UiShot.Shot(folder, name)` in Play mode (renders the overlay canvas through the camera - the editor game view doesn't repaint when unfocused); before / after in `Previews/UiPass`. Not done yet: Standings, Transfers, Coaches, Champions, draft, match HUD and career setup only got the shared rim / header.

### Player streaming (2026-11-22)
User: "another way to earn money lets players stream for money, so players can gain their own fans, and during season subs stream more but during off season all players stream more". `Data/Streaming.cs` + `PlayerData.fans` (a player's own fanbase; `StartFans` = (overall - 45)^2 x 1.5 x 0.7-1.3, at least 20; set in `League.Finish`, and on load for saves from before). Hours a week (`Streaming.Hours`): in season starters 4, bench 14; off-season (`OffSeason(t)`: window, season over, or a team that isn't in the internationals during phase 4) everyone 18. A week of streams earns hours x viewers x `GoldPerViewerHour` 0.35, viewers = 5 + 3% of the player's fans; the org keeps `OrgCut` 50% - in season through the weekly books (`Business.Budget.streaming`, Org tab line "Streaming"), in window weeks paid by `Streaming.Week(true)` from `Transfers.NextWeek` / `Close` (the books don't tick then). `Streaming.Week` (also from `League.EndWeek`): player fans x0.995 + hours x (0.6 + 2% of viewers), and 0.5% of viewer-hours become team fans. Games: `GameFans` = kills x 3 + 12 for a win (4 a loss) + 40 for MVP (in `RecordGame`, i.e. fully played games). Roster rows and the player profile show fans, hours and what they earn. Measured at 0.25 (then raised to 0.35): a mid Division 1 org's streams brought ~110 G a week in season and ~500 in the window; the league's most-followed player after three seasons was a 61-overall bench streamer (3,643 fans), the stars ~3,500. Possible next: popular players asking for more money, or fans following a player to a new club.

### Internationals, money and fans, founding division (2026-11-22)
User: "when creating let player choose div 1 or div 2. give div 2 a weaker international event with less teams and less payouts, then we need better sponsors and ways to gain fans as ... i tend to be broke forever". There was no international event at all before this, so both were built.
- **`Data/Internationals.cs`**: after the regional playoffs a new phase 4 ("Internationals", one round a week). World Championship (fixture region `Internationals.Worlds` -1): each region's Division 1 champion + the runners-up (playoff final losers) of the two strongest regions by `Regions.Base`, 8 teams seeded by team rating (same-region quarterfinal pairs swapped), quarterfinals / semifinals best of 3, "Grand Final" best of 5 (`League.BestOf`). Prizes `WorldsPrize` 9000 / 5500 / 3200 / 1600 G, `WorldsFans` 3000 / 1600 / 900 / 450. Challenger Cup (region -2): each region's Division 2 regular-season winner, 6 teams, seeds 1-2 skip "Round 1", everything best of 3, `CupPrize` 2600 / 1500 / 800 / 400, `CupFans` 900 / 500 / 260 / 120. Seeds in `LeagueSave.worldsSeeds` / `cupSeeds` (cleared in `NewSeason`); an event that can't fill its bracket (`Size`) counts as done. `TeamData.intlTitles`. Game loop (`Game.AfterRound`): when the regional finals are played -> `Internationals.Start(week)`, phase 4; each round -> `Advance(week + 1)`; when both are done -> `Payout()` (prizes, fans, titles, a line about your team), phase 2. `FinishRound` plays out in full any fixture with your team in it (so your international matches are real matches), everything else outside your league is `QuickSeries`. Hub card / top bar show "Internationals"; Standings has a WORLD tab (`Game.WorldView`: both brackets, who qualified, prizes).
- **Money** (`Business`): sponsor pay 150 / 300 / 500 / 750 / 1100 G a week (was 100-800) at 0 / 500 / 1600 / 4000 / 8000 fans (was 800 / 2500 / 6000 / 12000), a signing bonus of 600 x tier, and `SponsorWinBonus` 40 x tier per series won; merch shop 0.03 G per fan per level (was 0.02), cheaper (1000 first level), upkeep 25 (was 40); prize money by final regular-season place `PlacePrize` 4000 ... 500 (Division 1) / `PlacePrize2` 1500 ... 200 (Division 2); `PromotionGrant` 1500 G + 300 fans for a promoted org.
- **Fans**: series win / loss +90 / +25 in Division 1, +60 / +15 in Division 2 (was +60 / +15); new **content team** facility (`OrgData.content` 0-5, costs `ContentCost` 800 ... 7500, upkeep 30 a level): `ContentFans` = level x (10 + 0.4% of fans) every week; **fan event** button on the Org tab (`HostFanEvent`: 400 G, +120 + 4% of fans, every 4 weeks, `OrgData.lastFanEvent`); internationals and promotion bring fans. AI owners also buy content.
- **Founding**: the Found screen has DIV 1 / DIV 2 next to the regions (`foundDiv`, default Division 2); `League.Found(..., div)` takes the weakest org in that division.
- Measured with `AiTest.CareerSim(seasons, found, smart, seed, inherit)` (the real season flow headless, every series quick-simmed; `smart` = the owner signs sponsors, holds fan events and buys content / merch / training with money to spare): a founded Division 2 org with an active owner went 150 -> 1,139 -> 2,301 -> 3,845 -> 6,105 fans and +213 -> +294 -> +499 -> +523 -> +930 G a week over four seasons (bank 8,000 after ~13,000 of upgrades); a passive one stayed at ~680 fans and +100-200 G a week. An inherited mid Division 1 org went 2,450 -> 9,543 fans and +375 -> +1,836 G a week in three seasons. Watch: the top AI Division 1 orgs end up with 70-80k gold after a few seasons (merch at 10k+ fans is big money). The sim owner never signs players, so it says nothing about transfer spending. The new screens (WORLD tab, Org tab cards, Found division buttons) were not looked at.

### Mastery, starting rosters, Division 2 (2026-11-22)
User: "a 16 year old shouldn't be a master of any champs, no one would have more than 3 champs they can master at a time, it should be a small boost ... only one maybe 2 teams should have really good player averages, mid teams 2-3 really good, lower tier 1, bottom none ... a div 2 with much weaker teams ... bottom 2 div 1 teams go to div 2 and best two div 2 go to div 1".
- **Mastery**: `PlayerData.MasterLine` 75 = mastered, `MaxMastered` 3; `KeepMasteryCap(keep)` drops the weakest extra to 74 (called when a player is made, after every mastery gain in `Growth.Week` - never the champion being practised - and for every player on load). Starting mastery grows with age in `League.Finish` (exp = (age - 16) / 8): position champions 20-35 at 16 up to 30-60, 1-2 (young) or 2-3 signature champions 45-62 at 16 up to 75-96 by 24. Measured on a new career: nobody 16-18 has a mastered champion, ~36% at 19, everyone from 22 has 2-3, nobody more than 3. Effect made small: `Unit.MasteryStat` 0.04 (health and damage at mastery 100, was 0.08) and `Brain.MasteryMech` 0.1 (mastery's share of mechanics, was 0.25). The draft still leans on mastery (comfort picks).
- **Starting rosters (Division 1)**: `League.MakeTeam` builds each starter as a star (Base + 8..13), a regular (Base -4..+1) or a weak starter (Base -10..-5); `Regions.StarsFor(rank)`: rank 0 four stars, rank 1 three or four, ranks 2-4 two or three, ranks 5-6 one, rank 7 none; `WeakFor` adds two weak starters to ranks 5-7. NA came out 80 / 77 / 77 / 76 / 74 / 70 / 70 / 68 (team rating), KR 85 ... 72. The old flat ladder `Regions.RankOffset` is unused. Free agents now top out at Base + 1 (was + 4) so they don't outclass regulars; board size `League.FreeAgents` 30 a region.
- **Division 2**: `TeamData.div` / `Fixture.div` (0 = Division 1). Eight more orgs per region (`Regions.Div2Teams` / `Div2Tags`), starters at Base + `Div2Offset` (-3 ... -19, so the best are about a Division 1 bottom team and the worst far off), tier 1-2, small staff (42 + 4 x tier), revenue share 0.01-0.02. Same 7-week round robin (`MakeSchedule(region, div)`), no playoffs. `TeamsIn(region)` / `Standings(region)` still mean Division 1; `TeamsIn(region, div)`, `Standings(region, div)`, `Standings()` = your own league, `League.MyDiv`. Season end (`NewSeason`): `Business.SeasonEnd(..., div)` (Division 2's revenue slice is small) then `PromoteRelegate(reg)`: bottom `Regions.Swap` (2) of Division 1 swap with the top 2 of Division 2 (skipped if Division 2 hasn't played a season). Founding an org now takes the weakest Division 2 spot. Game loop: only your own region AND division are played out in full; everything else is `QuickSeries`. End-of-season message tells a Division 2 team its place / promotion, and a Division 1 team if it's relegated. UI: Standings has DIV 1 / DIV 2 tabs after the regions (row now full width), relegation places red, promotion places green, schedule and season leaders per division; Inherit has DIV 1 / DIV 2 in the region row; hub bar shows "Division 2" for a Division 2 team. Old saves: `League.EnsureDivision2()` on load builds Division 2 (with a schedule if the season hasn't started, else from next season) - checked on the Nov 18 editor save (backup in the session scratchpad). Checked a whole season headless: Division 1 table 5-5-4-4-3-3-3-1, title to the favourite, two down / two up, season 2 scheduled for both. Screens were not looked at (editor game-view capture showed a stale frame).

### Launch balance: every base champion wins 45-55% (2026-11-22)
User: "highest win rate on the base game before patches go into the season should be 55% and lowest 45%, anyone above or below buff / nerf them". Tool: `AiTest.BenchStart(games, seed, level, threads)` runs games on background threads (22 on this PC, ~5 games/s; returns at once - `BenchStatus()`, `BenchReport(lo, hi)`, `BenchRaw()`; never recompile while it runs, the domain reload kills it). This needed `Vision.eyes` to become per-thread (`[ThreadStatic] eyesT`; it was one shared scratch list). 3,000-8,000 games gives 275-3,200 games per champion (single-position champions ~500-850, +-3.5-4.5 points). Method: per round, every champion more than 3-3.5 points off 50% gets health and attack damage x(1 + k x (50 - win%) / 100), k 0.6 (supports 1.2 - their win rate moves about half as much per percent), each step clamped to +-12%; five rounds (3,000 / 3,000 / 5,000 / 5,000 / 8,000 games). Sensitivity seen: ~1.3 win points per 1% for most champions, ~0.6 for supports. Result = `Champions.LaunchTune` (49 champions, x0.797 Lumen ... x1.255 Wren; applied by `Tune()` after `MageSpells()`, multiplies `hp` and `ad`, so every spell, heal and shield follows). The 8,000-game round had nobody under 45% and only Frostmaw 55.8 / Quill 55.5 / Rook 55.1 over, then trimmed 2% (Umbra +1.5%). Confirmed on the compiled table (5,000 games, seed 35000): nobody under 45%, only Frostmaw 55.9 (high three runs running, trimmed 3% more) and Isolde 56.1 (549 games, 50.0 / 51.6 the two runs before - noise; trimmed 1.5%); that last trim was not re-measured. With ~500 games per single-position champion (+-4 points), a fresh run will usually show one or two champions a point or so outside 45-55 by chance - read several runs before acting. Starting point was 16 champions under 45% and 16 over 55% (Kestrel 66.9%, Lumen 65.7%, Posy 64.6%, Frostmaw 61.6%; Wren 35.8%, Silas 39.9%). Rule for later: after changing any champion, re-run the bench (5,000+ games) and fix this table, rather than eyeballing kits. Patches (`Patches.Apply`) still move champions during a career on top of this.

### Patch 1: champion balance (2026-11-22)
Measured with `AiTest.ChampTest(n, seed, reset)` + `ChampReport()` (every champion's games, win %, K/D/A, damage / gold / damage taken a minute; equal players 78, random lane-legal comps; 12 games a call, seeds 8000-8019 = 240 games). Champions that play more positions get picked more (17-108 games each), so a win rate is +-11 points at ~20 games, +-7 at ~50: champions that were NOT changed moved up to 19 points between two 240-game runs (Kord 52 -> 71%, Thane 57 -> 39% partly from the curve). Trust a call only when the win rate, damage and K/D agree. Champion Codex page (all 55: stats, growth, passives, kits): https://claude.ai/artifact/QfYixA1x3z4DETysDr3fos (built from a JSON export of `Champions.All`, see the export snippet in the session that made it).
User's calls after the first run: OP mages get number or cooldown nerfs; early champions shouldn't scale - they must close games out; Seraphel, Gale, Torvald reworked; the other weak ones buffed. Changes (in `Data/Kits.cs`, stats in `Champions.cs` / `ChampionsWave3.cs`):
- Ashra: Ember Lance cd 6 -> 8 (6.5 after the mage x0.8), power 1.7 -> 1.6; Phoenix Fall power 3.0 -> 2.7. Hex: Hex Bolt cd 7 -> 8, power 1.6 -> 1.5.
- Early curve (`Champions.CurveMul`): +12% at level 1, still +7% at level 7, then down to -24% by 14 (was +10% -> -14% straight); crosses late champions around level 8-9.
- Seraphel rework: Holy Light is now a heal (power 3.0, cd 8, +25% speed for 2 s); Judgement also makes the target take 15% more damage (cd 10); Sanctuary kept.
- Gale rework: Wind Step cd 6; Gust Arrow replaced by Gale Volley (cone 5.5 m, 22 deg, power 1.6, slow, cd 8); Skybreaker cd 22 -> 18, width 0.7; attack damage 66 -> 70, attack speed 0.85 -> 0.9.
- Torvald rework: Thunder Axe power 1.5 -> 1.7; Shield Wall replaced by Storm Guard (nova 2.5 m, power 1.3, 0.5 s stun, -30% damage taken for 3 s, cd 12).
- Buffs: Glacia (Frost Shard cd 7 -> 6, Frozen Tomb cd 18 -> 15, Blizzard power 1.4 -> 1.7), Kettle (health 1260 -> 1340, Steam Burst power 1.0 -> 1.2), Cinder (attack damage 66 -> 70, Flare power 1.4 -> 1.55).
Results (240 games, before -> after): Ashra 67 -> 67% (damage a minute 1289 -> 1193), Hex 60 -> 54%, Seraphel 23 -> 64%, Gale 40 -> 44% (damage 540 -> 756), Torvald 41 -> 52%, Glacia 40 -> 47%, Kettle 41 -> 49%, Cinder 42 -> 58% (damage 913 -> 1155, maybe overshot). Kestrel 67 -> 70% (the curve didn't touch her). Early champions now kill most 0-8 min (20.7 per 100 champion-minutes vs late 11.4) and late ones lead after 14 min (33.5 vs early 28.9; before the change early still led late).
Still open: Kestrel and Ashra still ~67-70% (direct nerfs next), Cinder and Seraphel possibly overshot, Bellamy 29% / Basalt 33% / Wren 35% / Silas 38% / Nyx 38% / Thane 39% low; per-champion numbers need ~1000 games or forced-pick tests to be reliable.

### Mage pass - in the code, last step untested (2026-11-21, stopped by the user)
User asked for mages to rely on spells, not basic attacks (41% of their champion damage was autos; `MatchSim.AutoDmg` / `SpellDmg` test counters, `AiTest.ClassTest(n, seed)` per class: damage a minute, autos share, K/D, win rate). In: `MatchSim.MageAutoMul` 0.65 and `MageAutoAp` 0.1 (other magic champions keep `MagicAutoAp` 0.35), `Champions.MageSpells()`: mage cooldowns x`MageCd` 0.8, damaging mage spells' power x`MagePower` 1.45 (shorter cooldowns alone added nothing - mages wait for targets, not cooldowns). Measured: autos ~20% of mage damage, ~740 damage a minute (was ~580), ~51% wins (24 games). Side effect: Lv78 v 72 fell to 50% (28 games; 71% with the mage change off), so `MatchSim.SkillDamageSpell` 0.9 was added (spells reward mechanics more than autos, `SkillDamage` 0.5) - NOT yet measured. Not in an APK. The user then stopped per-class tuning: next session is a talk about one consistent balance method before changing more.

### Kills follow skill, not just role (2026-11-21)
User: "kills based on role should be based on a lot, current patch, skilled laner, best player on team, opponents skill, not just always one lane is better". Measured with `AiTest.Drivers(n, seed, reset)` (every player a random level 60-92, every picked champion a random patch 0.88-1.12; adds up across calls, n <= 7 a call; prints kills by role against skill gap to the lane opponent / best or worst on team / patch, a least-squares fit, who did the damage on each kill, kills by champion class x role, kills by situation 1v1 / 2v1 / skirmish / teamfight, the jungler's solo kills (where, why the fight started, first hit to death) and the team's top killer by role) and `AiTest.Star(slot, hi, lo, mid, n)` (one 92 against one 60 in the same role, everyone else 75, same champions). Before: the jungler was the team's top killer 53% of the time, the team's best player 22% (chance 20%); a 92 top vs a 60 top was 60 vs 55 CS at 10 min and his team won 3 of 8; a 60 jungler took 34% of his team's kills against a 92.
- **Skill was compressed** (the main bug): `Smart` was already 100% at stat 63, and every skill roll was re-rolled each think (~4 a second), so a weak player's mistakes averaged out. Now `Brain.SmartChance` is spread over the pro range (`ProScale`: ~45% at 60, 70% at 75, 90% at 85, 100% from 92), `Smart` holds one roll for `SmartHold` ~1.5 s (sharp and sloppy stretches), and a farmer's misread of a minion sticks (`Judge(m)` / `Fixed(other, salt)`: a hash of player, minion and `MatchSim.seed`). `StickyRolls` / `ProScale` switch both off. After: 92 vs 60 top = 60 vs 44 CS, +720 gold at 10, star team wins 7 of 8.
- **Junglers were the strongest duelists on the map**: a fighter class got 9 kills in the jungle and 3 in top from the same damage; 52% of the jungler's solo kills were on laners above 70% health 10 s before, most within 25 m of the laner's tower, 2.7 s from first hit to death. Changes: jungle camps `CampXpMul` / `CampGoldMul` 0.55 / 0.6 (were 0.7 / 0.75); `Brain.LoneLanerPick` (`SoloPickRule`): a jungler only starts a "killable" fight on a healthy laner who is in lane when it is ganking him or a teammate is there; champion move speeds pulled toward 3.5 (`MatchSim.MoveSpread` 0.45 via `MoveOf(c)`: assassins were 20% faster than marksmen and mages); marksmen scale (`CarryAdPerLevel` 0.015, `CarryAsPerLevel` 0.018 on top of everyone's growth). `TowerVsChamp` is static now (tested 2.2: kills only moved out of tower range, left at 1.35).
- After (35 games): team's top killer JG 47% / MID 20% / BOT 16% / TOP 13% / SUP 4% (was 53 / 27 / 7 / 10 / 3); the best player tops his team 33%; fit: best on team +0.9 kills (was ~0), +0.10 patch +0.9 (was +0.7); base kills TOP 2.4 JG 5.9 MID 4.1 BOT 3.6 SUP 2.5. Lv85 v 70 86%, 78 v 72 64% (14 games each), mirror 50%, 40 kills, 16.7 min.
- Still open: junglers lead in half of games; most of their solo kills now are "killable" clean-ups of laners already under 40% from lane trades.
- **Fight reads count abilities** (same day, user: "fix that mage problem"): `Brain.Power` (behind `LocalBalance` / `LocalBalanceNoTowers`, i.e. every take-the-fight / back-off decision) was health x (ad x attack speed + 25), so a mage read at half a tank. Now health + `SkillSustain` (heals / shields over ~6 s, x1.5 for area ones) times ad x attack speed + `SkillDps` (damaging skills: `SpellBase` x power / cooldown after haste, crowd control worth up to +35%, the ult from level 6, a skill on a long cooldown at half) + 25. `PowerCountsSkills` switches it off. At 15 min, average Power vs before: mage x1.8, support x1.6, tank / assassin / fighter x1.4, marksman x1.3 (mages are still the lowest: they have the least health).
- **Laners and gank kills** (user: "find out why laners arent competing more to secure kills with jung help"): measured in `Drivers` (kills where our jungler did 10%+ of the damage and our laner of that lane was within 14 m). The laner IS in the fight - on the target in ~70% of the jungler's kills (in range 45%, chasing out of range 26%) - but the jungler did 60% of the damage and the laner 28%: the jungler arrives with full cooldowns on a burst kit, the laner has spent his trading (laner health 63% on average). `Brain.HoldForKill` (`SecureKills`): a laner (not the support) in a fight on a champion a teammate hit in the last 2 s keeps a pure-damage spell (no crowd control, no hook) while the target is above that spell's damage but under 2.6x it, for up to 2.5 s, chance 0.25 + 0.75 dec, then throws it in the window (`SpellOn`); ~170 holds, ~115 landing in the window per 14 games. Tried and switched off: `WaitForGank` (laners saving damage while their jungler walks in) - ganks landed more often and the jungler took even more (94 vs 39). 35 games after both: jungle-helped kills jungler 187 / laner 116 (62%), team's top killer JG 47 / BOT 20 / MID 19 / TOP 7 / SUP 7%; base kills TOP 2.7 JG 6.8 MID 4.6 BOT 4.5 SUP 2.5; Lv85 v 70 93%, 78 v 72 71%; mirror blue 44% over 72 games (`AiTest.Mirror(n, seed, pairFrom)` for fresh seeds; 24 games per call is the limit).
- Measured with `AiTest.Laning(12, 78, 9100)` (0-10 min per role: distance behind the wave, trades, champion damage, lane kills, deaths, cs, gold, level): marksman damage 5699 -> 6382, lane kills 0.94 -> 1.00 (support 0.88 -> 0.71), deaths 2.04 -> 1.96, cs 46 -> 45, gold 2188 -> 2305; support damage 3475 -> 4130. Within 15 m of their wave bot laners stand ~2 m behind it, the same as mid (the 9 m `Laning` shows includes walking back to lane). Lv85 v Lv70 93%, `Mirror(16)` blue 44%, 34 kills, 16 min.
- Not changed: top laning (1v1 trades as before). Over whole games marksmen still have the lowest game score; their late-game output is champion / item balance, not lane AI.

### UI pass: profile, champion card, compare, scoreboard (2026-11-24)
User: "Ui pass" (the smaller screens left over from the game-look pass). Screens in `Previews/UiPass/*_before.png` / `*_after.png`.
- **Player profile** (`PlayerProfile.cs`): the wall of text on the right is two cards from `InfoCard(parent, title, x, y, w, rows)` (dim label / wrapping value rows, height from `preferredHeight`): CONTRACT or ASKING (wage, contract, loyalty, fans, streaming, earnings; fee and mood for other players; bench ask for free agents) and PLAYER (style, calls, potential, career, training). Under them "MORE <POS> PICKS": the next 8 champions of their position as portrait chips (the top three are already shown above). Under the stats `GrowthChart`: stat points per training week for the last 8 weeks as bars (a week that lost points is a red line on the axis), PEAKED / NOT GROWING, last week's biggest moves and the OVR change.
- **Champion card** (`ChampInfo.cs`): header is "FIGHTER · PHYSICAL · MELEE" then "Strong all game · Plays TOP / JUNGLE" (the curve used to wrap); ability numbers are chips (`FactChips`, gold on the ultimate) placed under the description, so a number never breaks across lines; THIS SEASON / PATCHES / YOUR PLAYERS heads bold with values in text colour.
- **Compare** (`CompareScreen.cs`): striped rows, the gap as a coloured chip right beside their number (it was 300 px away at the left edge), each player's top three champions as mirrored portrait chips under the stats, shotcalling in the header instead of the champion text.
- **Scoreboard** (`MatchScreen.Scoreboard`): champion names in text colour with the role tag in the role's colour (dark champion colours were unreadable), room between portrait and name, thousands separators, 0 healing / shielding shown as a faint "-", cells fit their width.

### Training picker (2026-11-24)
User: "make it easier to pick what i want to train. Remove options from players where it doesnt help them. What age stops growing?" Before: the roster's TRAINING button cycled through all 11 stats and then a champion, and the champion arrows stepped through all 55 champions. Now the button ("Skill hit 47  CHANGE") opens `OpenTraining(p)` (`UI/TrainingPicker.cs`), where one tap picks and closes. Pictures: `Previews/Training/`.
- **What it offers:** only what still helps (`Growth.StatHelps` / `ChampHelps`):
  - Stats: the position's seven stats that are still under their ceiling. Each shows its value and "lots of room / some room / nearly maxed" (room = cap - stat: 15+ / 6+ / less; the exact ceiling stays hidden). The position's own three stats have a gold edge.
  - What's left out: stats at the ceiling are listed as "not offered".
  - Suggestion: `Growth.Suggested` = most room, with the own three weighted +6; it's marked BEST.
  - Champions: those played in that position with mastery under 100, best first, as portrait buttons. Each is marked "suits" (x1.5) and "bumps one" when training it to 75 would push a mastered champion under the line (`MaxMastered` 3).
  - The header gives about how many stat points a week the player gets (`TypicalPoints` x `TrainingMul` x `StarMul`), half of which go into the pick.
- **When they stop growing:** a player at or past `Growth.StopAge` (26, or 30 for a late bloomer) gets no button, just "Done growing (stops at 26) - training no longer adds anything".
- **Stale choices:** `Growth.FixFocus` swaps a choice that no longer helps (a stat at its ceiling or outside the position, a champion off-position or at 100) for the suggestion. It runs for your team before each training week and when the roster draws.
- **Removed:** `NextFocus` / `FocusOrder`.
- **Growth by age** (unchanged, `Growth.WeeklyPoints`): 16-18 3-5 points a week, 19-23 1-4, 24 1-2, 25 1, 26 none. Then losses every week: 27 -1, 28 -2, 29 -5, 30 -9, 31 -15, 32+ -25. A late bloomer gets 1 a week at 26-29 and starts losing at 31.

### Map edits: towers spaced out, camps off the towers, fewer river paths, tower reach / damage (2026-11-24)
User: "camps further from tower, tower range nerf, tower dmg buff, longer space between turrets, less paths to river from jung", and, about a screenshot, "wtf were these ward placements". Pictures: `Previews/Wards/map_v2.png`.
- **The screenshot:** the faint team-coloured rings round every tower are the tower attack-range circles (`MatchView`, `Map.TowerRange`), not wards.
- **Laner wards (a real problem the check found):** laners dropped their one ward 9-10 m from their own outer tower while walking to lane (14-34 s). In `TryWard` with `SmartWards`:
  - Laners don't ward before 75 s.
  - No ward goes inside `TowerSight` + 1 m of our own standing tower.
  - A laner's ward is never within 14 m of one.
- **Towers:** `innerAt` 0.13 / 0.12 / 0.13 -> 0.07 / 0.06 / 0.07 and `outerAt` 0.30 / 0.28 / 0.30 -> 0.31 / 0.28 / 0.31.
  - Inner to outer is now 21.6 m on the side lanes (was ~15) and 13.5 m in mid (was ~10).
  - The two outer towers of a lane are 27 m apart.
- **Tower reach and damage:** `TowerRange` 6.5 -> 5.8 (the one 6.0 m champion now outranges a tower). Tower `ad` 170 -> 200 (the core stays 170), `TowerVsChamp` 1.35 -> 1.5, so tower shots on champions are about 31% harder.
- **Jungle:** each half's camps moved.
  - Grove Golem / Ember Brute: design (-15.9, 4.25), toward the pit.
  - Thornbacks / Mirewings: design (-21.75, -0.5), between the lane and the base.
  - Every camp is 10.9-12.9 m from any tower (was 7.3 for the small camps).
  - The Thornbacks -> river path is gone. Paths are now: lane entrance -> small camp -> buff -> pit/river, and small camp -> base -> mid entrances.
  - Each jungle half reaches the river only by its pit path; checked that no camp clearing touches the river band.
  - The bushes and open spots on the removed path went with it.
- **Init-order fix:**
  - `Vision.AddJungleSpots` (the 3 m jungle ward spots) is now called at the end of `Terrain`'s static constructor; it used `Terrain.Wall` from inside `Vision`'s constructor, a static-init loop.
  - `MatchSim`'s constructor touches `Terrain` first, so no thread reads `Vision.Spots` while they are added.
- **Measured (8 games, level 82, seed 4401, old map vs new, ward fixes in both):**

  | | Old map | New map |
  |---|---|---|
  | Game length | 16.8 min | 17.8 min |
  | Kills | 43 | 48 |
  | Towers | 5.4 | 6.6 |
  | Tower kills on champions | 3.3 a game | 3.1 a game |
  | Jungler CS at 10 min | 40 | 40 |
  | Laner CS at 10 min | 50 | 47 |

  New map wards: 0 inside 11.5 m of our own tower, 0 laner wards before 75 s.

### More bushes, varied sizes (2026-11-24)
User: "add more bushes of varying sizes to lanes, river, jung". 18 -> 50 bushes (20 small, 24 medium, 6 large). Picture: `Previews/Wards/map_bushes.png`.
- **Sizes:** `Vision.BushSize[i]` is each bush's radius (`BushSmall` 1.15, `BushMed` 1.65, `BushLarge` 2.25, some in between). `BushAt`, the forest clearing in `Terrain.IsForest` (radius + 0.6) and the drawing (`MatchView.BuildBushes`: shade by radius, leaf count by area, 4-18) all read it. `BushR` stays as the medium reference.
- **Layout:** the blue-side list in the `Vision` constructor (`Add(p, r, both)`: `both` adds the bot-side twin, x <-> y), and every bush gets its red mirror.
  - Side lanes: the old jungle-side bush at 0.42, a small alcove on the outer edge at 0.37, and a large one in the corner pocket where the river crosses.
  - Mid: the old pair at 0.42 plus a small one at 0.36.
  - Jungle: the old buff -> pit and side-entrance bushes, plus new ones on the lane entrance -> small camp, small camp -> buff and small camp -> base paths.
  - River: one large thicket in front of each pit (it replaces the old pair there, which overlapped - with separate indices, two units side by side in it couldn't see each other), the small ones by mid, a large one in each side-lane mouth, and a bank bush either side between the mouth and the pit.
- **Checked:** no two bushes overlap, and every bush is in clear line of a path waypoint (none sealed in the forest). Bushes are ward spots too, as before.
- **8 test games (level 82, seed 4401):**

  | | Before | With the new bushes |
  |---|---|---|
  | Game length | 17.8 min | 16.7 min |
  | Kills | 48 | 42.8 |
  | Towers | 6.6 | 6.0 |
  | Tower kills on champions | 3.1 a game | 4.3 a game |
  | Laner CS at 10 min | 47 | 47 |
  | Jungler CS at 10 min | 40 | 42 |

  Champions spend 14.5% of their time in a bush.

### Growth reaches its peak at 24-26, not 21-22 (2026-11-24)
User: "I have 22 year olds at max development". Measured with `Growth.Week` from a rookie at 16 (150 rookies per row): at average coaching (`TrainingMul` 1.16; the league runs 1.02-1.46) a 3-star had filled 100% of the room in its position's stats by 22-23, a 5-star by 21, and with good coaching by 20-21. Ages 23-26 were wasted growing years.
- **The fix** (`Growth.Pace` 0.85, `Growth.Taper` 20, `TaperMin` 0.2): all weekly growth x0.85, and a point aimed at a stat lands with chance room / 20 (at least 20%), so the last points before a ceiling come slowly.
- **After** (share of room filled, 3-star):

  | Coaching | 22 | 24 | 26 |
  |---|---|---|---|
  | x1.16 (average) | 81% | 94% | 97% |
  | x1.46 (good) | 94% | 100% | |
  | x1.02 (weak) | | | 93% |

  A 5-star at average coaching: 95% at 22, 100% at 24.
- **Side effects:** young players are weaker than before (a 3-star at 20: 61% instead of 83%), and coaching matters more. `Growth.TypicalPoints` (the training picker's "points a week") includes the pace.
- **Old saves** (`LeagueSave.growthV2`; new careers start with it true): `Growth.RoomForOldSaves` runs once on load. Every position stat a player under 25 had already maxed gets 2 more points of ceiling per year under 25, for every player in the league.
  - On the editor save: 898 maxed position stats on under-25s -> 5 (those 5 are at 100).
  - Your roster's room went up, e.g. Lutoth (20) 87 -> 117 points.

### Wave duty: someone goes back for waves on undefended buildings (2026-11-24)
User: "2 matches in a row i lost, my team had over 30 kills to enemy less than 7 and lost due to minions winning while my team never really grouped, and just ignored waves".
- **What a structure-death log showed:** the kill-leading team lost six structures and the core to stacked waves of 15-26 minions with no enemy champion within 12 m, every time while its call was Objective. `MakePlan` only calls Defend when 2+ enemy champions are on a structure, and in a Plan nobody owns the waves.
- **Now** (`TeamCall.WaveWatch`, every 0.5 s team tick, `TeamCall.WaveDuty` test switch):
  - **Trigger:** our structure that is not invulnerable, with enemy minions within 9 m and no seen enemy champion within 12 m. The wave must be 7+ minions at an outer tower (`WaveDutyOuter`; it can handle a normal wave alone), 3+ at an inner tower or the core (`WaveDutyMin`). Core and inner towers weigh more.
  - **Who goes:** one guard (two for 10+ minions or the core), the closest by walking time. The lane's own player gets -6 s; someone on the current call +4 s; the jungler during an objective +6 s. Nobody in a fight or under 35% health is sent.
  - **Late noticing:** a weak caller notices late (chance 0.35 + 0.65 x decision per tick).
  - **Guards leave the plan** (`InPlan` false) and run `Brain.ClearWave` (nearest enemy minion within 11 m of the structure; farm skills once 3+ are left) until the wave is gone or they drop under 25%.
- **10 games, level 82, seed 911:**

  | | Off | First version | Tuned |
  |---|---|---|---|
  | Game length | 16.7 min | 23.6 min | 20.2 min |
  | Kills | 42 | | 47 |
  | Structures by champions / by minions | 35 / 29 | | 54 / 21 |
  | Taken by minions, no enemy champion near | 22 | | 10 |
  | 9+ kill leads won by the leader | 7 of 8 | 7 of 7 | 9 of 9 |
  | Upsets | 1 | 0 | 0 |

  The first version (outer towers at 3 minions, two guards for inner towers) made games too long.
- **Not checked:** the champion win-rate bench was not re-run after this.

### Reacting to vision: waves seen coming, ward pings (2026-11-24)
User: "let players react to vision, if they see a wave built they dont have to wait till it hits the tower to go to it, same as they should ping if an enemy is sighted on a ward to warn of gank or obj take".
- **Waves seen coming:** `TeamCall.WaveOn` also counts enemy minions we can SEE (`m.seen[team]`) in the structure's lane, from 3 m behind it to `WaveSight` 16 m in front of it, less our own minions in that stretch to meet them. Minions within 9 m count as before. `Brain.ClearWave` targets the same stretch. Thresholds are unchanged (7 at an outer tower, 3 at an inner tower or the core), so a stacked wave spotted on a ward or by a teammate gets a guard before it reaches the tower.
- **Pings:**
  - `Vision.Update` calls `MatchSim.AddPing(team, enemy)` when a ward of that team (`WardSees`) picks up an enemy champion who wasn't seen a tick before. At most once per enemy every `PingEvery` 10 s (`Unit.pingAt`); kept in `MatchSim.pings[team]` for 12 s; `Ev.Ping` event (appended).
  - Kinds: `PingObjective` (within 10 m of a river monster that's up, or within 20 m of the one we're calling); `PingGank` (within 16 m of one of ours who isn't their own lane opponent - the jungler or a roamer); else `PingSpotted`.
- **Who reacts** (`Brain.PingReact` test switch):
  - A pushed-up laner (past 42% of the lane) gives 2.6 m more ground while a ping under 7 s old is within 24 m (any kind, not their lane opponent). Good players always do; weak ones 25% of the time.
  - `TeamCall.Setup` counts pinged enemies under 8 s old, not in sight now and within 26 m of the pit, as contesting. So a team sets up / backs off from an objective a ward says they're walking into.
- **What you see** (your team only):
  - Gank (red) or objective (orange) pings: a ring plus a "! Name" callout at the spot, and the `Sfx.Ping` two-blip sound (once per 4 s at most). Plain sightings (yellow) are a small ring and the minimap only.
  - Every ping flashes a growing ring on the minimap (`hud.pingMarks`, 2.5 s).
  - The feed gets "! WARD Silas coming for Lutoth" / "... at the Tempest Drake", at most one line every 6 s.
- **10 games, level 82, seed 911, both with the seen-wave change:**

  | | Ping reactions off | Ping reactions on |
  |---|---|---|
  | Game length | 22.8 min | 19.1 min |
  | Kills | 55 | 45.5 |
  | Jungler kills on laners before 15 min | 7.7 a game | 6.1 a game |
  | Structures taken by minions with no enemy champion near | 15 | 6 |
  | 9+ kill leads won | 6 of 7 | 8 of 8 |

  Pings per game, both teams: 60 sightings, 38 gank warnings, 66 objective warnings.
- **Not checked:** the champion win-rate bench was not re-run.

### Division rosters, -300 champion health, full-screen framing, objective timers (2026-11-24)
User: "let me see all teams rosters in my div, on the standings screen, then lessen all champ hp by 300, no other changes to champs. The zoom feature needs tuning on full screen, i cant see top lane due to ui during full screen, drag and golem timers are on the ui and hard to see and need moved."
- **Standings > ROSTERS** (third view beside SCHEDULE / LEADERS; `standingsRosters`, `UI/DivisionRosters.cs`):
  - Every team of the shown division in table order: a header in the team colour (place, name, W-L, average level of the starting five), then the starters by position and the bench (SUB + their position).
  - Each player row: level (`~` = your scouts' estimate for other teams), age, stars, best champion + mastery. Tap a row for the profile.
  - Picture `Previews/Standings/rosters.png`.
- **Champion health:** `Champions.HpCut` off every champion's base `hp` after the launch tune, nothing else changed. It was 300, then the user asked for +100 the same day, so it is **200** now: base health 482 (Posy) to 1713 (Tidewall), average 880; 6 games (seed 911) 22.1 min, 61.5 kills.
  - Base health is now 382 (Posy, -44%) to 1613 (Tidewall), average 780 (was ~1080); squishy champions lose the biggest share.
  - Patches and patch champions build on the new numbers.
  - 8 games (seed 911): 20.5 min, 65.5 kills (was 19.1 min, 45.5).
  - The champion win-rate bench was not re-run.
- **Full screen framing:** `MatchView.topInset` = the share of the screen the score bar covers (MatchScreen sets it each HUD tick from the bar's corners, only in full screen; ~0.12).
  - The overview size is `OverviewSize / (1 - topInset)`, and the camera is lifted by `size x topInset`, so the whole map sits under the score bar (top lane was hidden under it).
  - The lift applies when zoomed in too, so the action is centred in the free space.
- **Timers:**
  - The Colossus / Ancient buff countdowns are out of the score bar's small grey info line (`Buffs` is no longer used there). `BuffLine` ("COLOSSUS 1:27 · ANCIENT 2:10") is shown in each team's colour, with an outline, under the plan lines (`hud.buffL/R`), and in full screen under each side panel's tag (`hud.sideBuffs`; panel header 40 -> 70).
  - New: `MatchView.DrawPitTimers` puts "DRAKE / ANCIENT / COLOSSUS m:ss" over each river pit while it's down. It is gold in the last 30 s and scales with the camera (x1.9 x clamp(view / normal, 1, 4.2)) so it reads with the whole map in view.
  - Picture `Previews/Standings/fullscreen_match.png` (the draft panels in it are left over from the test harness).

### New players and coaches every season (2026-11-24)
User: "add new players and coaches every season to free agent list". Before, a season added 3 rookies + 2 prospects per region (then the board was topped up to 26) and no coaches at all, so the coach pool only shrank as people were hired.
- **`League.SeasonIntake`** (in `NewSeason`, before `FillRosters`), per region:
  - `IntakeRookies` 4 rookies (16)
  - `IntakeProspects` 3 prospects (17-20)
  - `IntakePrime` 3 players in their prime (21-27, about a division regular or a little under)
  - Each board is then trimmed to `BoardMax` 42 by retiring its weakest free agents aged 23+ who weren't just added.
- **Coaches:**
  - Pool coaches retire at `CoachRetireAge` 63.
  - `IntakeCoaches` 10 new ones come in (60% level 40-62, 30% 60-78, 10% 76-90; aged 25-46).
  - The pool is capped at `StaffPoolMax` 50 by dropping the weakest older entries.
- **Marking newcomers:** `PlayerData.newSeason` / `CoachData.newSeason` = the season they arrived, shown as a green NEW on the transfer board and the coach list. A news line gives the counts.
- **Checked on a copy of the editor save** (restored after):
  - Your region's free agents 30 -> 42, 10 of them new (four 16-year-olds around level 10-13, three at 18-20 around 47-57, three at 23-27 around 58-67).
  - Coach pool 23 -> 33 (new coaches' best skills 48-96).

### Game plan after the draft (2026-11-24)
User: "after draft a game plan set by the coach showing all the little things ... coach based on draft and his preferred style will pick options i can manually change", with examples (aggressive lanes, rush objectives, gank often, split push, top skips drake, power farm, invade, steal, group as five, 1-3-1, fight at objectives, force it down, patient / aggressive closing).
- **Data:** `Data/GamePlan.cs`.
  - `GamePlan` fields: lanes, objectives, contest (Back off / Normal / Fight / Force it), grouping, closing, fights, vision, waves, oneThreeOne, topDrake, topSplit, jungle (Power farm / Balanced / Gank often), invade, steal, midRoam, supRoam. All "1 / normal" = the old behaviour.
  - `GamePlans.Options` = names, choices, help lines, get / set; the screen is built from it, so a new option is one line there plus its use in the AI.
- **Coach's pick** (`GamePlans.CoachPick`):
  - The coach's style (`League.GamePlan`, the old six-strategy pick) sets a base.
  - Then the comp: 2+ more early than late champions -> aggressive lanes + close fast; the reverse -> safe + patient.
  - Assassin / fighter jungler -> gank often; mage / marksman jungler -> power farm. Tank top -> joins drakes; split-push style with a fighter top -> stays top. Smiting 75+ -> steal.
  - A Game plan rating under ~55 / ~35 flips 1 / 2 options at random. Reasons are kept in `why` for the screen.
- **When it's set:** `League.ApplyStaff` sets `MatchSim.plans[2]` for every game (AI teams and quick sims too).
- **The screen:** `UI/GamePlanScreen.cs`, `ShowGamePlan`. The draft's START GAME is now GAME PLAN, which opens it.
  - Two columns (THE TEAM / ROLES), segmented buttons, a green underline on the coach's call where you changed it.
  - COACH'S PLAN resets; START GAME plays (`Series.myPlan` replaces your side's plan in `StartMatch`). Every game of a series gets a fresh plan.
- **Where the AI reads it** (`Brain.GP`, `s.plans[team]`):

  | Option | Where | Effect |
  |---|---|---|
  | lanes | LaneTask, Trade | stand back +1.4 / -1.2 m; trade wish -0.5 / +0.5 |
  | objectives | MakePlan | rush acts like the ObjectiveRush strat at 0.8; skip-early passes non-big objectives before 14 min when an enemy is near |
  | contest | Setup | Back off: needs a 2-body edge, leaves when they match the pit. Fight: takes it level, backs off only 2 down. Force it: never backs off, and players by the pit need x1.6 to turn on a fight |
  | grouping | MakePlan | groupAt +5 / -4 min; group-as-5 also gets the early-group chance |
  | closing | MakePlan, PlanTask | patient: siege only 2 up and never dive without minions unless 3 up; fast: siege 1 up after 8 min and dive with 1 up |
  | fights | WantFight | need x1.15 / x0.88 |
  | vision | TryWard | chance x0.6 / x1.5 |
  | waves | WaveWatch | thresholds +3/+2 or -2/-1 |
  | oneThreeOne | InPlan | top and bot skip Siege calls from 14 min |
  | topDrake | InPlan | off = top skips drake calls |
  | topSplit | InPlan | top skips calls except Defend and the Colossus from 10 min |
  | jungle | gank bar | x1.6 / x0.7, cooldown x1.5 / x0.7 |
  | invade | JungleTask | their camps whenever it's safe, smaller penalty |
  | steal | `Brain.StealPlay` | their side burning a river monster under 60% with none of ours on it -> our jungler walks to the pit edge and CheckSmite takes it |
  | midRoam | RoamPlay | stay = never; often x1.7 |
  | supRoam | RoamPlay | x1.7, off x0.5 |

- **Measured** (one team on the option, the other on a default plan):
  - Ganks by 15 min: default 5.2, gank often 10.0, power farm 3.6.
  - Drakes by 15 min: rush 0.8, skip early 0.0 (the enemy took 0.5).
  - Safe lanes: laner CS at 10 min 43 vs the enemy's 52 (giving ground); aggressive lanes trade more and die a little more.
  - All 4-6 games each, so rough.
- **Not measured:** steal, invade, 1-3-1, top split and the contest options were not measured individually.

### Draft counter suggestions: lane opponent or whoever it beats (2026-11-24)
User: "the suggestion for counter should be for their direct opponent or any they counter, not just their first pick".
- **What was wrong:** `DraftAI.Explain` named the first enemy pick with a Backline / Dive / Mobile / Poke tag, whatever the matchup, and the counter score only compared whole teams.
- **Now:**
  - `DraftAI.Edge(c, e)` = how much one champion beats another (`Counter` both ways).
  - `LaneFoes(d, side, slot)` = their picks drafted for the same position (`pickSlot`); bot and support face both of theirs.
  - `Rank` adds the lane matchup to each position's score (`Edge` x counter weight x `LaneCounterW` 1.5).
  - `Explain` names the champion it beats: their lane opponent first ("Beats Silas in lane"), else whoever it beats most ("Counters their Nyx"). "Risky into their X" names the pick that counters it.
- **Checked** in a full draft against the editor save's opponent.

### Base calm: fewer kills, more CS (2026-11-24)
User: "lower base aggression to get kills lower, cs higher".
- **Knob:** `Brain.Calm` (now **2**; 1 = before) raises every reason to start or keep a fight:
  - `WantFight` need x Calm (team calls and free fights).
  - The "killable" check (enemy under `KillableStart / Calm` health, or `1.4 x Calm` balance).
  - Weak players' lane picks (1.3 x Calm).
  - Chasing runners (only `1 / Calm` of the time).
  - The jungler's gank bar x Calm, and roams / Calm.
  - Lane trades -min(0.6, (Calm-1) x 1.2): capped so lanes still trade, about like the Safe lanes plan.
- **Why chasing too:** fight-start thresholds alone barely moved kills. Most early kills were runners chased down (by the lane opponent 7.6 a game, the jungler 6.2), plus ~4.6 a game to towers and minions.
- **Measured** (5-6 games, level 82, seed 3131):

  | | Calm 1 | Calm 2 |
  |---|---|---|
  | Game length | 23.1 min | 21.9 min |
  | Kills | 59 (2.56 / min) | 49.6 (2.27 / min) |
  | Kills by 10 min | 24.5 | 18.8 |
  | Laner CS at 10 min | 47 | 57 |
  | Laner CS / min | 3.8 | 4.6 |
  | Ganks per team by 15 min | 7.3 | 3.8 |
  | Roams per team by 15 min | 11.5 | 5.9 |

- **Not checked:** whether better players still beat worse ones by as much (the level bench) and the champion win-rate bench were not re-run.

### Sieges go with the wave (2026-11-24)
User: winning teams "group at tower range and take turns tanking it ... set themselves up for death. Make them stop running past minions unless they need to respond to a big obj or very close fight, not run deep in lane and wait or try to self push tower with no minions".
- **Before:**
  - The siege call took the enemy structure closest to the team, wave or not.
  - In `PlanTask` the team hit the tower whenever it was 2 bodies up (or a weak player), minions or not. Otherwise it waited at the tower's edge (`t.pos` + range + 1.5 toward our base), far past its own wave.
- **Now:**
  - `TeamCall.SiegeTarget(s, team, out wave)` strongly prefers (+40 m) a structure our wave is reaching (`OurWaveAt`: our minions within `WaveReach` 14 m of it along its lane, or near the core).
  - `MakePlan` only calls a siege with our wave there, the Colossus buff, 3+ bodies up, or as a weak caller's mistake (30%).
  - In the siege, players hit the structure only while 2+ of our minions are inside its reach, or with the Colossus, 3 up (2 with "close it fast"), or as a weak player's misjudgement (25%). "Patient" needs 4 up.
  - Otherwise they stand just behind our front minion (`WaveFront` - 1.2 m, never inside tower range + 1.5) and kill enemy minions near them that are outside tower reach.
  - Fights (`WantFight`) and big objectives still come first.
- **6 games, level 82, seed 5151:**

  | | Before | After |
  |---|---|---|
  | Seconds inside tower reach with no minions tanking, during a siege | 19 / game | 6 |
  | Champions killed by towers | 4.5 / game | 3.3 |
  | Champion deaths inside an enemy tower's reach | 6.5 / game | 4.5 |
  | Kills | 56.8 | 43.3 |
  | Game length | 23.6 min | 18.5 min |
  | Towers destroyed | 6.3 | 4.0 |
  | Structures by champions / by minions | 4.2 / 3.2 | 3.7 / 1.3 |

  Pushes that go in with the wave close a lane instead of trading bodies.
- **Follow-up, same day** (user: "that behavior still plagues my team, stop ignoring minion waves but hitting tower anyways"). On the user's own roster (three starters with Focus 30-34), 71% of the time spent hitting towers had enemy minions within 7 m or no minions of ours tanking. Three causes:
  - The weak-player dive `!Smart && s.Rand < 0.25f` was re-rolled every think, so a sloppy player dove within a second or two. It is now one read per siege target (`Brain.diveFor / diveMisread`, chance (1 - dec) x 0.25).
  - Weak callers called bare sieges 30% of the time; removed.
  - `LaneTask` hit the tower whenever there was no last hit ready, even with their wave alive. Now only once their minions at our front are gone, or ours outnumber them by 3+ with no last hit (`!Smart` players need their wave gone too).
  - Also, while sieging, players kill the enemy minions near the tower first (within 7 m of them and the tower's reach + 6 m), then the tower.
- **Your team, 4 games:**

  | | Before | After |
  |---|---|---|
  | Seconds hitting a structure | 136 / game | 20 |
  | ... of those with their wave near or none of ours tanking | 97 | 6 |
  | Your players killed by towers | 1.8 / game | 1.0 |

- **Even teams (seed 5151):** 20.3 min, 45 kills, 5.8 towers, 3.5 tower kills on champions, all games finish.
- **Second follow-up, same day** (user: "I have a phone save, lowest focus 84"):
  - Pulled the phone save with `MSYS_NO_PATHCONV=1 adb exec-out cat /sdcard/Android/data/com.clutchleague.game/files/clutch_save.json` (Git Bash rewrites /sdcard otherwise). Swapped it in for the editor save to test, then restored the editor save from a scratch backup.
  - Note a player's decision skill `dec` is the average of their role's own three stats, not Focus.
  - On that team (role stats 69-97), the bad tower time (66 s / game) was almost all the Colossus buff: `go` was true with the buff, minions or not (51 s / game).
  - Now the buff only lets the team call a siege without a wave; at the tower they still push with the (buffed) minions.
  - While waiting for a wave they stand no further back than 20 m from the tower (`max(tp - 20, ...)`), instead of walking back to meet a wave at their own tower.
  - Phone team, 4 games: bad tower time 66 -> 25 s / game. What's left is 3+ up (11 s), laners whose wave tanks while theirs is alive but outnumbered (8 s), rare misreads (5 s).
  - Even teams (seed 5151): 15.6 min, 35 kills, 4.3 towers, all finish.
- **Hard rule, same day** (user: "I want 0 hit tower no minion calls ever"):
  - `Brain.Act` drops any enemy tower / core target unless 2+ of our minions are inside its reach (`MinionsTanking`), and steps back out of its reach. This covers every mode and call.
  - The siege `go` is just that test: the 3-up, "close it fast" and weak-misread exceptions are gone (`diveMisread` removed).
  - The Colossus buff still lets the team call a siege without a wave; they wait for minions at the tower.
  - Phone team, 4 games, sampled every tick: 0.31 s / game with a structure targeted and fewer than 2 minions tanking. That is the tick a tanking minion dies after the swing; the next Act drops the target. Won 3 / 4, 4.3 towers a game, all games finished.
  - Even teams: 16.7 min, 36 kills, 4.5 towers, all finished.


### Series double counting + drake count (2026-11-24)
User: "Sometimes drake takes aren't counted, and I hit skip too fast a few times and lost 0-3 instead of 0-2."
- **0-3 in a best of 3:** `MatchView.SkipToEnd` always added an `Ev.End`, so a second SKIP tap (or a tap after the game had ended by itself) ended the same game again: `OnGameOver` ran twice (series score +2 and `League.RecordGame` twice).
  - `SkipToEnd` now returns when `sim.over`.
  - `Series.counted` / `Series.continued`: `OnGameOver` counts each sim once, and `AfterResults` (NEXT GAME / CONTINUE) runs once per sim.
  - Checked in the editor: three SKIP taps = one game counted; two NEXT GAME taps = game 2.
- **Drakes:** the sim always credited the team; the HUD showed `drakes[]`, the stacking buff, which the Ancient Drake (after 15:00) and drakes past the soul don't add to. `MatchSim.drakesTaken[2]` counts every drake slain and the HUD shows it ("drakes 5 SOUL").

### Executions aren't team kills (2026-11-24)
User: "executions (dying to tower or minions or monsters untouched by enemy team for so long) shouldn't count towards team kills."
- `MatchSim.ChampDied`: a death with no enemy champion credited (the killer isn't one, and none of them hit the victim in the last `MatchSim.CreditWindow` 8 s) adds nothing to `score[]`. No bounty, no assists. It still counts as the victim's death, and the feed shows "Executed > name".
- The match screen's FIRST BLOOD / ACE / on-fire banners only fire for real kills (`killsSoFar` skips executions).
- Measured (8 games, Lv 78 teams): 37.1 deaths, 34.75 team kills = 34.75 champion kills. Executions: 2.1 a game by towers, 0.25 by minions, none by monsters.

### Minions stay in their lane, monsters near their camp (2026-11-25)
User: "minions shouldn't chase into river or jung, and monsters shouldn't chase too far past their camp".
- **Minions** (`Npc.TickMinion`): stay within `Npc.MinionLeash` (half the lane width + 1.3 m = 3 m) of the lane's middle.
  - A target they can't hit from inside that band is dropped and never picked (`Reachable`).
  - A chase stops at the band's edge (`InLane`).
  - A minion pushed further out walks back to the lane before walking on.
  - Measured: time spent more than 3 m off the lane went from 2-3.4% to 0.5-1%, and the furthest a minion got went from 18-23 m to 5-6 m (knockbacks).
- **Monsters** (`Npc.TickMonster`): walk at most `Leash` 6 m from home (`PitLeash` 7.5 m for drake / Colossus), then stand at that edge hitting whoever is in range.
  - They give up only when the target is past `GiveUp` 9.5 m / `PitGiveUp` 11 m (the old leash), then walk home healing as before.
  - First try: giving up at the 6 m edge reset camps about 60 times a game, cut jungle CS and made games about 5 minutes longer. Ignoring hits on the way home (`ReturnTime`) also only slowed junglers, so it is 0.
  - Respawn clears `npcThink`.
- **Measured** with 4 sets of 4 even games (`Editor/LeashTest.Run(mode, seed, n)`; `Npc.TestOld` 1 = old minions, 2 = old monsters, 3 = both):
  - Old: 17.0 min, jungler 4.7 CS/min.
  - New: 17.0 min, jungler 4.8 CS/min.
  - Kills, towers and drakes are within noise.

### Pulling a monster, then "hiding" (2026-11-25)
User: "can we also not aggro drake then 'hide' while drake still hitting till death".
- **Cause:** champions only counted enemy champions as danger.
  - A champion with the drake on it backed off a few metres (escape routes ran from enemy champions only), sometimes into a bush, and kept taking hits.
  - With no enemy champion near it didn't count as danger at all, and it could even start a recall.
- **Champions** (`Brain.MonsterOnMe` / `monsterOn`, refreshed in Think): a monster attacking me within its reach + 3 m counts as danger.
  - The escape read (`inDanger`) uses it; staying is only allowed to finish the monster under 12%.
  - `SafePoint` runs away from it (weight 2).
  - Retreat doesn't end, and no recall starts, while it's on me.
  - In `Act`: a champion with a monster on it that it isn't fighting (not Fight / Retreat mode, the monster isn't its target) walks to `GiveUp` + 1.5 m from the monster's home, where the monster lets go - not to a waiting spot or a bush nearby.
- **Monsters** (`Npc.TickMonster`):
  - Out of reach of their target, they turn on anyone in reach who hit them in the last `SwitchWindow` 3 s (monsters now keep `hitBy`; set to -99 when created).
  - At their leash edge they switch to any champion in reach; with nobody for `StuckGiveUp` 2 s they give up and walk home for `StuckReturn` 2.5 s, ignoring hits and healing. So nobody whittles one down from outside its reach.
- **Measured** (`LeashTest.MonsterDeaths`, 12 games each; old = `Npc.TestOld` 12):
  - Deaths dealt by a monster: 0.67 -> 0.5 a game.
  - Deaths with a monster on the victim: 2.0 -> 1.75 a game. The rest are objective fights where enemy champions get the kill.
- **Game shape** (7 sets of 4 games, before = TestOld 28): 16.2 -> 15.0 min, jungler 4.8 -> 4.6 CS/min, towers 4.6 -> 4.0, drakes the same. All within the noise of 28 games (one set moves ±3 min from small changes).

### Only a role's seven stats exist for it (2026-11-25)
User: "remove ganking, warding and pathing from laners that don't need it and remove cs and harass from roles that don't need it so stats aren't just wasted".
- **The waste:** the screens already showed only each role's 7 (`PlayerData.RoleStats`), but points still went elsewhere.
  - 30% of the non-focus weekly points spilled into any of the 11 stats.
  - A rookie's 100 starting points were spread over all 11.
  - On the phone save every off-role stat averaged ~15, so ~60 points per player were dead weight.
- **`Growth`:** only the role's seven get points or lose them.
  - `SeedRookie` spreads the 100 points over the seven (others start at 0).
  - `Week` sends every non-focus point to a role stat.
  - Aging losses come off role stats (otherwise new players with 0 off-role stats would age more softly than old ones).
  - Existing players keep their old off-role points (unused, never shown).
- **Match AI:** `PlayerData.StandIn(slot, stat)` (used by `Brain.Refresh`; `DebugOff` 1024 = old reads) gives every stat outside the role's seven a role stand-in:
  - Laners: ward / path / gank by Roam.
  - Junglers: ward and last-hit by Pathing, Roam and Harass by Ganking.
  - Supports: last-hit by Harass, path / gank by Roam.
  - Smiting outside the jungle: Focus.
  - Before this, laners' and junglers' warding (and junglers' Roam) read the untrained ~15 = the floor.
  - Measured on the phone save's own teams (`Editor/RealLeagueTest.Run`, 12 games each): wards per minute per role are the same (vision is held back by ward charges), and game length 15.8 vs 16.2 min.
- **Growth with nothing wasted** (200 rookies, `Growth.Week`):
  - Rookies start at ~14 overall (was ~10).
  - At 23: 3-star 72-78 (was 66-74), 4-star 85-89 (80-86), 5-star 96 (93-95).
  - Players reach their ceiling about a year sooner: 4-star in a good setup 86 at 21, 5-star 96 at 21.

### Contenders Cup, brackets, fan vote, press, season reports (2026-11-25)
User asked, in order:
- "a small tourney in div 2 for the region teams, to get some bonus money. Swiss games best of 1, then bo3 for getting to knockouts, and then best of 5 till champ"
- "a way for me to see the worlds and any tourney's bracket"
- "for every game show a fan vote by % ..., after we upset a team or get upset a news team asks some questions that can affect the team and fans, as well as every 3-4 weeks a news report on how the season is going"

**Contenders Cup** (`Data/Cups.cs`): each region's eight Division 2 teams, played during phase 1 alongside the Division 1 playoffs, one round a week (`week = League.Weeks + round`).
- **Rounds:**
  - Swiss 1: seeds 1v8 / 2v7 / 3v6 / 4v5 from the Division 2 table, best of 1.
  - Swiss 2: 1-0 v 1-0 best of 3 (the winner reaches the knockouts); 0-1 v 0-1 best of 1.
  - Swiss 3: the four 1-1 teams, best of 3.
  - Semifinals: the 2-0 teams are the top seeds against the 2-1 teams, best of 5. Final best of 5.
- **Fixtures:** `region` = the region, `div` = 1, stage "Cup Swiss n" / "Cup Semifinal" / "Cup Final", with the new `Fixture.bo` (read first by `League.BestOf`). Seeds in `LeagueSave.d2Seeds`, paid regions in `d2Paid` (cleared at NewSeason).
- **Prizes** (`Cups.Prize` / `Fans`, by `Finish`), on top of the usual series-win bonus:
  - Champion 1200 G, runner-up 700, semifinal 400, out at 1-2 200, out at 0-2 100.
  - Paid by `Cups.Advance` once the final is played; AfterRound calls `League.MakeFinals` first every phase-1 week, and it returns your line.
- **Phase 1 ends** when every region's Division 1 final and cup are done (`AllFinalsPlayed`). The Swiss playoff format has 5 rounds like the cup; the other formats leave Division 1 idle for the extra weeks.
- **Other code that had to change:** everything that read playoff fixtures by region now also checks `div == 0` (`Playoffs.Played/Done/GroupRank`, `League.Champion`, `MakeFinals`, `Internationals.RunnerUp`). The table's game count (`gameWins/gameLosses`) is the regular season's only, so cup and playoff games no longer touch promotion tiebreaks.
- **Checked** with `Editor/CupTest.Run(region)` on the phone save rewound to the end of its regular season: all six regions' cups ran 13 matches over weeks 8-12, the records paired correctly, prizes paid once, and phase 1 ended with the playoffs.

**Brackets** (`UI/Brackets.cs`):
- Standings > BRACKET (a toggle next to WORLD) draws the selected region and division's tournament full width: Division 1 = the playoffs in the career's format, Division 2 = the Contenders Cup.
- Standings > WORLD is now the World Championship / Challenger Cup bracket with a switch (the old match list is gone).
- One column per round (round = week) with match cards:
  - Team colour strip, tag, name and score; the winner bold and gold, your team green.
  - A caption with the Swiss record the match was played on, best of N, the fan vote and UPSET.
  - Rounds not drawn yet are TBD cards.
- Round templates: `PlayoffTemplate(format)`, `CupTemplate`, plus the Worlds / Challenger Cup lists in `WorldView`.

**Fan vote** (`Data/Media.cs`, `Media.Vote(f)` = % of fans picking team a, 6-94):
- **Formula:** the QuickSeries game read (team rating + coach draft) stretched ×1.35 for a series, ±4.5 per form point (last three series), +10% × the share of the fan gap, and a seeded ±4.
- **Locked when played:** `RecordSeries` calls `Media.Lock` before the result, into the new `Fixture.vote`.
- **Upset:** the winner had under `UpsetLine` 40%.
- **Shown:** a bar on the hub's next-match card (`FanVoteBar`), "fans 62-38" + UPSET in the Standings schedule, the bracket captions, and "N% of fans picked you" / UPSET on the round results.
- **Measured** on the phone save's 426 series: the favourite won 67%, 90%+ favourites 84%, upsets 22%.

**Press** (`Media.Questions` / `Apply`, `UI/MediaScreens.cs`):
- After an upset in your series (either way), Clutch Daily asks 2 of 3 questions (separate sets for an upset win and an upset loss), each with three answers.
- An answer moves:
  - Team fans.
  - Gold.
  - The starters' `moodWeek` (−1..+1 for the next match: `MatchSim` adds 0.25 × moodWeek to mood).
  - Roster loyalty.
  - The star's (best starter's) loyalty / mood.
- The effect is shown after each answer.
- Queued in `AfterRound` (`pendingPress`), opened by `ShowMediaQueue` when the round results' CONTINUE is pressed.
- `EndWeek` now clears `moodWeek` outside phases 0-1 too, so it still lasts one match in the internationals.

**Season report** (`Media.Report`, `ReportDue` every 3 or 4 weeks, alternating; `LeagueSave.reportWeek/reportFans`, reset at NewSeason):
- Headline by situation, then:
  - The table (top 3 + you).
  - Your form and fan change.
  - SURPRISE / LETDOWN: most wins above / below the fan votes, regular season.
  - PLAYER WATCH: best season game score.
  - The biggest upset since the last report.
  - Other regions' leaders.
- Closing it adds the headline to the news.

### Role targets, round 1 (2026-11-25)
User (with screenshots): "mid is always feast or famine, ADCs most of the time just suck, supports do most of the team's damage sometimes", then "bot and mid fight non stop, top rarely fights, junglers are flippy, a 5-star maxed top laner is a walking dud, ADC and support split on targeting, supports outduel the ADCs". Agreed method: **role targets**, hit with a few game-wide levers, measured the same way every time.
- **Targets** (`Editor/RoleTargets.cs` docs):
  - Damage share: top 18-20, jungle 16-18, mid 23-25, ADC 26-28, support 10-13%.
  - Gold: ADC highest, mid high, support lowest.
  - Kill participation: top 40-45, jungle 55-65 (±10), mid 50-55, ADC 55-60, support 60-65%.
  - Kills before 14:00: top lane 18-20, mid 22-25, bot 22-25, river/jungle 25-30%.
- **Measure:**
  - `RoleTargets.Run(n, seed, region)`: region -1 = even Lv 78 teams, a region = the loaded save's Division 1 teams drafted like league games. Copy the phone save in first; 10 games ≈ 1 min.
  - `RoleReport.Run / Real / Fights` for more: CS spread, the damage matrix attacker -> victim, bot duo focus.
  - 10-game runs swing a few points (jungler spread ±10), so judge across both team sets.
- **Levers** (all public statics):

  | Lever | Was | Now | Effect |
  |---|---|---|---|
  | `MatchSim.SupportGoldMul` | 1.75 | 1.15 | supports were the richest |
  | `MatchSim.SupportDamage` | (new) | 0.7 | champion damage dealt by whoever plays support |
  | `CarryAdPerLevel / CarryAsPerLevel` | 0.015 / 0.018 | 0.035 / 0.03 | marksmen only |
  | `Brain.LaneTrade` | (new) | {+0.25, -0.3, -0.15} | top / mid / bot wish to trade |
  | `BotTradeBonus` | 0.2 | 0 | |
  | `Brain.GankLaneW` | (new) | {1.1, 0.9, 1} | jungle gank target by lane (mid won for being central) |
  | `RoamLaneW` | (new) | {1.1, 0.75, 1} | roam targets by lane |
  | `TopRoamReach / TopRoamMul` | 32 / 1 | 45 / 1.4 | |
  | `AdcCaution / MidCaution` | (new) | 1.5 / 1.25 | their escape read wants that much more time in hand; ADC also from 80% health |

- **New mechanic: Teleport for the top laner** (`MatchSim.Teleport*`, `Brain.TryTeleport`).
  - First at 5:00, 3.5 s channel (damage or crowd control cuts it: 30 s cooldown), then 120 s cooldown.
  - Goes to a team call it's in or to a fight an ally is in, when either is more than `TeleportMin` 30 m away. A weak decision-maker often misses the window.
  - Lands beside the nearest allied champion / minion / tower. Intent shows "teleporting"; `Ev.Recall` on arrival snaps the view; counted in `MatchSim.Teleports`.
- **Found and NOT changed:**
  - Supports already leave last hits and the wave to an ADC beside them; their CS is from area skills.
  - The bot duo hits the same champion 86% of the time when both are on champions.
  - ADC deaths: 54 of 68 before 14:00, 41 in bot lane, mostly to the enemy ADC, 52 while already retreating (hence the caution).
- **Results** (real teams of the phone save, then even teams; ~10-20 games each):

  | Role | Damage share | Gold | Kill participation | Deaths |
  |---|---|---|---|---|
  | Support | 19 -> 15% / 19 -> 10-12% | 5.2k (most) -> 3.6-3.8k (least) | | |
  | ADC | 21 -> 22-24% / 22 -> 23-24% | | | 5.4 -> 5.5 / 5.2 -> 4.0-4.6 |
  | Top | 16 -> 17% / 19 -> 19-22% | | 30 -> 38% / 20 -> 31-33% | |
  | Mid | | | | ~5.4, unchanged (gank / roam deaths, not lane trades) |

  - Kills per game about the same (33-37).
  - Skill bench unchanged (Lv 90 v 60 100%, 85 v 70 90%, 78 v 72 70%).
- **Still short:**
  - ADC damage (26-28 target).
  - Top-lane early kills (10-16 vs 18-20).
  - Mid deaths / early mid kills (still the most).
  - Jungler steadiness (spread ±14-26, needs a rule, not a number).
  - All kill participations are low against LoL-style targets, because fights here are smaller.

### Season features: commentary, highlights, records, goals, All-Stars, scrims, academy (2026-11-25)
User picked from a list of ideas: "commentary, highlights mode, record book and hall of fame, scrim offers during off season moments, extend the off season, academy team, sponsor goals and board objectives, mid season event".

- **Commentary** (`UI/Commentary.cs`):
  - What: a CASTER line under the map, one at a time, with priorities (`Say(line, prio)`).
  - Big moments: penta / quadra / triple (same killer within 10 s), ace, first blood, shutdown (the victim had 3+ kills without dying), double kill, a kill for the side 2.5k+ behind, a 4+ kill streak, early ADC deaths, executions.
  - Objective lines: steals (a CampDown with the other side's hits on the monster in the last 3 s and a smite finish; monsters keep `hitBy`), Ancient / soul / Colossus, towers, Teleport arrivals (`Ev.Recall` by a `hasTeleport` unit outside the fountain), objective spawns, the end.
  - Filler every 22-32 s of quiet: gold lead, best farmer, a streak, drake timer, no towers yet, drake count.
  - Wiring: OnMatchEvent -> `CasterEvent`, `TickMatchHud` -> `CasterTick`, built in ShowMatch (`CasterSetup`).
- **Highlights** (`UI/Highlights.cs`):
  - HIGHLIGHTS button left of ZOOM. The match runs at `HighlightFast` 10x and drops to `HighlightSlow` 1.5x while `ActionNow`, plus `HighlightHold` 3 s. ActionNow = enemy champions within 8 m with damage flying, a river monster taking damage, or a tower hit with enemy champions by it. A speed button turns it off.
  - Post-game: PLAY OF THE GAME under the result (`PlayOfTheGame`: most kills by one player within 10 s, else the MVP line) and GOLD GRAPH (`ShowGoldGraph`, bars every 20 s).
  - New in `MatchSim`: `goldDiff` (team 0's lead every `GoldSampleEvery` 20 s) and `killLog` (time x10, killer cid or -1, victim cid), kept even with events off.
- **Record book + Hall of Fame** (`Data/Records.cs`, `UI/RecordsScreen.cs`, Standings > RECORDS):
  - Single-game records from games played in full (`League.RecordGame` -> `Records.Check`): kills, assists, champion damage, CS, CS/min (15+ min), team kills, fastest win, longest game, biggest comeback (from `goldDiff`). A record from an earlier season being broken makes the news; the first season fills quietly.
  - Career leaders are read live (titles, kills, assists, MVPs, games, retired included).
  - `PlayerData.titles` (`League.AwardTitle`: the roster of a regional champion, Worlds, Challenger Cup or Contenders Cup winner) and `peakOvr` (updated weekly in `Growth.Tracked`; old saves start at their current overall).
  - Hall of Fame:
    - Inducted at retirement (`NewSeason` -> `Records.Retire`) when `Legacy` >= `HallBar` 150. Legacy = games x0.15 + kills x0.04 + assists x0.02 + MVPs + titles x12 + 20 for a 90+ peak (10 for 85+); a first try at x0.25 / x0.1 put every veteran in.
    - "On the way" lists the five best active legacies.
    - Only games played in full count, so players outside your league get in through titles and peak only.
  - `LeagueSave.records` / `hall`.
- **Season goals** (`Data/Objectives.cs`, `LeagueSave.goals`, GOALS box on Home under player requests):
  - Set when the window closes (`Transfers.Close`; also on load in phase 0).
  - Board:
    - A finish that fits the squad (by team rating rank): top 2, top 4 when every team makes the playoffs (Swiss), make the playoffs, finish top N, stay up / win promotion in Division 2.
    - Plus develop a young player (+6 overall) or grow the fanbase 25%.
  - Sponsor: 2 of win series / win games / 8 drakes / 6 MVPs / 2 wins under 18 min / 150 kills, paid x sponsor tier.
  - Paid the moment they're met (`Objectives.Check` in AfterRound, lines in the round results). Placement is judged when the regular season ends; the rest are missed at `NewSeason`.
  - Hooks `OnSeries` (RecordSeries), `OnGame` (RecordGame).
- **All-Star break** (`Data/AllStars.cs`, popup `ShowAllStar` in the media queue after the press):
  - After week `AtWeek` (Weeks/2) of the regular season, fans vote each region's Division 1 five (top 3 per position by overall + 2.5 x season game score + 4 x log fans, shares by softmax).
  - Your region plays another (rotates by season) in a full headless game.
  - Rewards per All-Star: +250 fans and moodWeek +1. Their club +400 G (+300 if they won). MVP +400 fans.
  - Once a season (`LeagueSave.allStarSeason`); no calendar week.
- **Scrims + longer off-season** (`Data/Scrims.cs`, `UI/ScrimScreen.cs`, SCRIM OFFERS box on Home):
  - `Transfers.WindowWeeks` 3 -> 5. Two offers in any week without your match (window, season over, out of the playoffs / internationals), from clubs within 9 rating of yours, one scrim a week (`LeagueSave.scrimOffers/scrimKey`, `Scrims.Offer()` runs from HomeTab).
  - A scrim is a full drafted game that counts for nothing: your starters +5 mastery on the champion they played (+3 more for a win), and a scouting line with their picks.
- **Academy** (`Data/Academy.cs`, `UI/AcademyScreen.cs`; ACADEMY button on Roster; SIGN TO ACADEMY on a free agent's profile):
  - Up to 5 players aged 21 or younger in `TeamData.academy`. They are your club's (`teamIdx` = yours) but not on the roster, so they don't play, can't be bought, and contracts / bids / requests skip them.
  - Paid 40% of their ask (counted in `Business.Budget` wages).
  - Weekly (`EndWeek` -> `Academy.Week`): they train like the roster; in the regular season an academy league game (rating vs region base - 22 ± 8); a win = 0.35 of an extra training week. Record `academyW/L`, reset at NewSeason.
  - Call up (to the bench, normal salary), send down (a bench player 21 or younger), release. `League.Release` also clears the academy list.
- **Checked:**
  - `Editor/SeasonFeatureTest` on the phone save: season end -> scrim -> NewSeason -> 5 window weeks with offers -> goals -> sign 3 academy players -> weeks 1-3 with goals progress, academy record, records filling, All-Stars after week 3.
  - In Play mode: home with scrims, goals, academy, records, All-Star popup, caster line in a match, results with play of the game, gold graph.
  - Not checked by hand: the HIGHLIGHTS speed switching in a long watch, and a full season's goal payouts.

### Drakes: more of them, the soul, the Ancient after it (2026-11-25)
User: "I rarely see more than 2 drakes taken before the end-game variant arrives, then 2-3 of those".
- **Measured** (`Editor/RoleTargets.Drakes(n, seed)`):
  - Before: 0.7 drakes a game, a soul in 0% of games, the Ancient forced in at 15:00 regardless.
  - The drake sat alive 10.6 of ~16 minutes. Calls on it flipped on and off ~22 times a game (MakePlan re-runs every second and its conditions flicker; each new call restarted the gathering): 209 s gathering, 42 s hitting.
- **Changes:**

  | Setting | Was | Now |
  |---|---|---|
  | `DrakeFirst` | 150 | 120 |
  | `MatchSim.DrakeRespawn` | 180 | 150 (Ancient 240) |
  | `EarlyDrakeUntil` (uncontested-only drakes) | 8 | 5 |
  | `Brain.RegularNeed` (players gathered for an ordinary drake; Colossus / Ancient / soul drake still 4) | 4 | 3 |

  - **The Ancient Drake** only spawns once a team has the soul (`MatchSim.AncientNext`), or from `AncientLate` 25:00 if nobody has. The fly-off at 15:00 now happens at AncientLate and only without a soul. The pit timer shows ANCIENT from `AncientNext`.
  - **`TeamCall.StickyObjectives`:** a drake call already running is kept by MakePlan (ahead of sieges) while the camp is up and we're not 2+ bodies down; Setup still drops it after GatherTimeout.
- **After** (20 even games):
  - 2.8-2.9 drakes a game; a soul in 20% of games (14-20 min); Ancients rare (0-0.1).
  - Game length unchanged; kills 36-38 -> 43; early river / jungle kills 21 -> 27% (target 25-30).
  - Skill bench, 8 games each: 100 / 75 / 63% (was 100 / 90 / 70 at 10 games - within noise but worth re-checking).

### The Colossus buff shows (2026-11-25)
User: "make it obvious we took the golem buff, make the team glow and minions that are buffed glow till it ends".
- **The glow** (`MatchView.ColossusGlow`, called per unit in DrawUnits; `ColossusCol` stone-gold):
  - A wide additive halo, a bright core on the body and a gold ring at the feet under every champion of the team while `colossusT` runs. It pulses at 3.5/s, and 10/s in the last 10 s.
  - The same, smaller, under every minion that spawned with the buff (`Unit.colossusBuffed`, set in the wave spawner). Their 1.5x stats last their whole life, so they glow until they die.
- **On the take:** a COLOSSUS BUFF! / THEY HAVE THE COLOSSUS banner and a feed line spelling out the buff (time, +damage, towers, empowered minions) in the same gold.
- First try (one halo at sort order -4, alpha 0.45-0.75) was invisible against the grass; now orders 1-3 with alpha 0.7-1.
- Checked in Play: 4 champions and 18 minions glowing, screenshots `Previews/Previews/f_colossus_glow3/4.png`.

### The match HUD in full screen, with an opacity setting (2026-11-25)
User: "make all the ui addons fit full screen with an ability to choose how translucent it is - currently they go away if you swap to full screen".
- **ApplyFull** no longer hides `hud.chrome` (cards, minimap, feed, plan / buff lines). FULL SCREEN adds the side panels (`fullOnly`), and `FitHud` (`UI/HudFit.cs`) makes room:
  - Minimap x`FullMiniScale` 0.75.
  - Side panels hung from the top at `FullSideTop` 248 and scaled `FullSideScale` 0.84 (they end above the cards).
  - STAT button just above the left cards.
  - Feed moved left of the right panel.
- **Buttons:** FULL SCREEN / ZOOM / HIGHLIGHTS / HUD stay above the cards in both modes (y 168). The caster line is narrower and shifted left (900 wide at -130) to clear them.
- **HUD n%** (`HudOpacitySetup`, left of HIGHLIGHTS) cycles 100 / 85 / 70 / 55 / 40 %, saved in PlayerPrefs "hudOpacity". `ApplyHudOpacity` puts a CanvasGroup alpha on every chrome piece, side panel and the caster - never on buttons.
- **Checked** in Play: full screen at 100% and 55%, and the normal HUD (`Previews/Previews/f_full_fixed.png`, `f_full_55.png`, `f_normal_hud.png`).

### GitHub (2026-11-25)
The project is at https://github.com/darkmage1000/Clutch-League (branch `main`, commits as `darkmage1000 <darkmage1000@users.noreply.github.com>`). `.gitignore` leaves out Unity's generated folders, builds / APKs, keystores, IDE files and `Previews/` (the test harness's screenshots, ~90 MB). `.gitattributes` keeps `*.sh` / `*.py` LF so `Tools/deploy.sh` runs anywhere. Commit / push only when the user asks.

### ADC damage, round 2 + the caster's early talk (2026-11-25)
User: "ADC damage still sucks"; "caster doesn't need to say dead even game 20 secs in, they should talk about players until a kill or something happens or a good amount of time passes".
- **Measured** (8 even games, a step-by-step probe):
  - ADCs fight as long as anyone (~60 s a game) and do mid's damage per second fighting (160 vs 164).
  - They were in range of their target only 39% of their fighting time.
  - Marksmen got 49% of their champion damage from attacks.
- **`MatchSim.MarksmanAutoMul` 1.3:** a marksman's basic attacks on champions (beside `MageAutoMul`).
- **`Brain.KiteInRange`:** a kiting marksman moves round its target, keeping it at 0.85 x range, instead of backing straight off the threat and out of range.
- **After** (RoleTargets, 10 games each):
  - ADC damage share: real teams 22-24 -> 26% with the most gold; even teams 24%.
  - Mid 23-26%, support 11-15%.
  - Skill bench 100 / 80 / 80% (Lv 90 v 60, 85 v 70, 78 v 72).
- **Caster** (`Commentary.PlayerTalk`): before the first kill and 5:00 (and always before 2:30) the filler is about the players.
  - Lane matchups, mastery on the pick (comfort 85+ / surprise under 40), season kills and assists, big fanbases (3000+), the youngest (18 or under) and veterans (28+), career MVPs (10+).
  - Never the same line twice a game (`casterSaid`).
  - "Dead even" only after 8:00; before that, an even game gets a player line instead.

### Mid lane snowball, round 1 (2026-11-25)
User: "mid lane still feels like it decides the game with feast and famine".
- **Measured** with `RoleTargets.Lanes(n, seed)` (per position: the team ahead at 10:00 won N%, the average gap, early deaths by killer slot and helpers):
  - Mid died 3.6 times a player before 10:00 (most), mostly to the enemy mid alone (30) and the jungler (22), plus 16 to towers / minions.
  - Mid gap at 10:00 was 1544 gold.
  - Of 87 early mid deaths, 74 happened while the victim was already in Retreat and the killer still had 77% health: poke wins the short lane (mages 16 of the mid-on-mid kills), then the low one is caught running.
  - "Ahead at 10 won" is 70-90% for every lane - it tracks winning in general, so read the gaps and deaths instead.
- **`Brain.LaneHarass` {1, 0.55, 1}:** mid's chance to poke in `Harass`.
  - After: mid deaths before 10:00 3.6 -> 3.1, mid gap 1544 -> 1166 (now under bot and jungle).
  - A stronger mid escape read (MidCaution 1.7) did not help (3.5) and was left at 1.25.
- **Not done:** a comeback / bounty change for the lane that falls behind - the next lever if mid still decides games.

### Comebacks and tower plates (2026-11-25)
User: "a comeback mechanic can happen, like obj bounties and bounties on very fed members" / "put tower plates on so hitting towers is rewarding".
- **Shutdown** (`MatchSim.Shutdown(u)`, on top of the 250 kill gold):
  - `ShutdownPerKill` 100 per kill past the first in the victim's streak (`Unit.streak`, reset when they die), plus `ShutdownGoldShare` 0.15 of their gold above `ShutdownFedOver` 1.2 x the average champion (`avgGold`, refreshed each step).
  - Capped at `ShutdownCap` 700; anything under 50 counts as 0. This replaces the old `40 x (kills - deaths)`.
- **Team behind** (from `ObjBountyFrom` 1500 gold down):
  - Each kill pays `KillBounty` = 6% of the gap (max 300).
  - Each tower, drake or Colossus pays `ObjBounty` = 30% of the gap (max 1500), shared by the five (`PayObjBounty`; `bountyGold[]`).
- **Death streaks and catch-up XP:**
  - Kill and assist gold drops `DeathStreakCut` 15% for each death in a row past the first, to a floor of 45% (`Unit.dstreak`, reset by a kill or assist).
  - Kills and assists on a higher-level champion give `CatchUpXp` +15% XP per level (max x1.6).
- **Plates** (`Unit.plates`, outer towers only):
  - `PlateCount` 4, each breaking at another fifth of the tower's health (`BreakPlates`, called from `Damage`).
  - Each pays `PlateGold` 160, shared by enemy champions within 14 m (or the hitter).
  - All plates come off unpaid at `PlatesUntil` 14:00. Use `PlatesOn(tw)` to read them. New event `Ev.Plate` (appended): `u2` = plates left, `v` = gold paid.
- **AI:**
  - `TeamCall.BountyRush`: a good caller whose team has a bounty sieges from 8:00 with even numbers and treats drakes as a rush (0.7).
  - `TeamCall.BountyFocus` 0.5: fight focus and each player's target pick lean toward the enemy with the biggest shutdown (scaled by decision making).
  - `Brain.PlateChase`: a smart laner hits a plated outer tower once their wave is up by one minion (was three), and against their laner at a 1.1 edge (was 1.25).
- **Shown:**
  - Feed: "SHUTDOWN +X" after a kill, "BOUNTY +X" on a tower or objective, "<TAG> break a mid plate +160".
  - Caster lines for big shutdowns, bounty claims and the last plate.
  - HUD buff line: "BOUNTY +X" while a team has one.
  - Map: gold "PLATE +160" / "SHUTDOWN +X" / "BOUNTY +X" numbers, stone chips, and gold plate ticks on outer tower health bars.
- **Measured** (`RoleTargets.Comebacks`, now also reporting plates, bounty gold and bounty kills; 48 games over seeds 6600 / 7700 / 8800 / 9900):
  - Team 2500+ gold behind at 10:00 came back 16% (was 7%; 2 seeds only before).
  - Team 1000+ behind: 18% (was 19%).
  - About 12 plates a game, ~600 objective bounty gold, ~9 bounty kills.
  - Skill still decides: Lv 85 v 70 73%, Lv 78 v 72 80% (22 / 20 games), Lv 90 v 60 100%.
  - Role shares unchanged within noise.
  - The first version (shutdown + objective bounty only, from 2000 behind) did nothing (11% / 8%). Most of the gain came from the kill bounty for the team behind.
- **Limit:** games last ~15 min, so 10:00 is two thirds of the way through and there is little time to come back. Longer games (slower sieges or tougher inner towers) would be the next lever if comebacks still feel rare.

### Mastered champions on the training screen (2026-11-27)
User: "show my roster's current mastered champs on the training screen so i know if i should let them train a new one".
- **MASTERED strip** in `TrainingPicker.OpenTraining`: "MASTERED n of 3" sits between the stats and CHAMPION PRACTICE.
  - It shows every champion at 75+ of any role, as a portrait chip with its mastery.
  - Chips are marked "training now", "slips first" (the weakest, when all three places are taken) and "off-role".
  - Empty places read "open slot".
- **Verdict line:** "n free: a new champion can reach 75 at no cost", or "Full: taking a new champion to 75 drops X to 74" (the `KeepMasteryCap` rule).
- **Practice buttons** name the champion that would drop ("bumps Kord"), not "bumps one".
- The popup is 1040 tall (was 960). Pictures: `Previews/Previews/Training/mastered_*.png`.

### Follow a player while watching (2026-11-27)
User: "let me tap a player in watch mode and keep the focus on them".
- **Start following** (`View/MatchView.Follow.cs`): tap a champion on the map, or tap their player card or full-screen side-panel row (`UI/TapTarget.cs`, a tap handler that isn't a Button so cards keep the HUD opacity).
- **What following does:**
  - `MatchView.followed` holds the champion.
  - The director keeps `camFocus` on them every frame, with a faster ease (6 instead of 3), through fights, deaths and respawns.
  - Zoom still works round them, capped at `ViewSize`, so FULL SCREEN comes in close.
- **What shows:**
  - A pulsing gold ring under their feet, inside their sorting group.
  - A gold outline on their card (`Card.sel`) and a bigger minimap dot.
  - A gold FOLLOWING <player> (<champion>) chip just above the caster line, with "back in Ns" while they're dead.
- **Stop following:** tap them again, tap the chip, or tap the minimap (`LookAt` clears `followed`).
- **How a map tap counts:** it must start and end on the map, not on anything that takes taps (`OverUi`: Selectable, pointer-down / click / drag handlers). It must move less than 30 px at 1080p. It picks the nearest champion you can see within `FollowTapReach` 1.7 (more when zoomed out), measured at the feet or the body.
- **Checked in the editor:** following, tapping again to release, minimap release, the card counts as HUD, open map doesn't. Pictures: `Previews/Previews/Follow/*.png`.

### Calm lanes: no more retreat / farm flicker (2026-11-27)
User: "retreat, farm, retreat, farm, fast swaps for a long duration in lane when they aren't even getting ganked or harassed... step up to farm, harass when possible, go for kills when possible".
- **Measured** with `RoleTargets.Retreats(n, seed)`:
  - Plays 12 minutes of n games. Per position from 1:30: share of lane time in Retreat, share spent healthy (60%+) and untouched (no champion hit for 3 s), retreats started per 10 min by reason, average retreat length, cs at 10.
  - Reasons are logged by `Brain.NoteRetreat` into `RetreatWhy` / `RetreatNoHit`: 0 low health, 1 danger read, 2 outnumbered, 3 walk home met someone, 4 outpowered.
- **Cause:** the "outnumbered, back off to tower" rule in `Act` fired on any `LocalBalance < 0.75`.
  - So a 1v1 laner at 70% health against a full one counted as outnumbered.
  - Laners ran to the tower 53-80 times every 10 minutes, for 1.1-1.3 s each, mostly untouched (40-66 of them).
- **Now** (`Brain.CalmLanes`; off = the old rule):
  - A real retreat to the tower, held `BackOffHold` 2.5 s, only when:
    - more enemy champions are actually coming at us (`Threats()`: within `ThreatClose` 7 m, running at us faster than `ThreatApproach` 2 m/s, targeting us, or hit us in the last 3 s) than allies within 10 m, and the balance is under `BackOffBal` 0.75;
    - or the laner is far weaker (`LowBackOffBal` 0.45) and under `LowBackOff` 50% health.
  - Merely weaker (balance under `OutpoweredBal` 0.75): no retreat. For `GiveGroundHold` 4 s, `LaneTask` farms from further back, still last-hitting: `GiveGroundBack` 4 m plus 0.7 x (opponent's `Reach` - our range). `Reach` = the longest of their attack and two basic skills.
  - After a real retreat the same spacing applies, so the laner doesn't walk straight back in.
- **After** (8 games):
  - Runs to the tower per 10 min: top 70 -> 9, mid 80 -> 12, bot 53 -> 10. Average retreat length 1.2 s -> 2 s.
  - Healthy untouched retreat time 3-4% -> 1-2%. Cs unchanged.
  - Skill bench 100 / 90 / 90% (was 100 / 70-80 / 70-80).
- **Cost:** a little more lane blood.
  - Deaths before 10:00 (20 games, old -> new): top 0.85 -> 1.1, mid 3.25 -> 3.7, bot 3.25 -> 4.1.
  - RoleTargets: mid 6.6 deaths a game (was ~5.4), 37% of early kills in mid.
  - A version without the reach-based spacing gave mid +1 death; with it, about +0.5.

### Less lane blood, more CS (2026-11-27)
User: "when i say why are they scared to farm how did cs numbers stay the same. I want less blood cus every touch shouldnt lead to death".
- **New probes:**
  - `RoleTargets.CsWhere(n, seed)`: every enemy lane minion that dies in a laner's lane before 10:00 - taken, missed while there (by whom), or missed while away (dead / home / retreating / fighting / team call / lane) - plus each laner's time by mode.
  - `RoleTargets.LaneDeaths(n, seed)`: laner deaths before 10:00 - solo or helped, engagement length, died running, health when they started running, distance run, killer's health.
- **What they showed** (after the calm-lanes change):
  - A laner sees ~111 enemy minions die in 10 minutes and took 55% (top) / 38% (mid, bot).
  - Mid lost 15-17% to its own minions while standing there, ~10% to being dead and 14-16% to early drake calls. Bot lost 15% to team calls.
  - 2.6 deaths a laner before 10:00: 40% within 3 s of the first hit, 62% not 1v1, 78% while running (started running at ~33% health), killer at ~70% health.
- **Fixes:**
  - **Mage last hits** (`Brain.MyHit`, a bug): mage basic attacks deal `MageAutoMul` 0.65 to everything, but the last-hit read assumed full damage. Mids swung, left the minion alive and lost it to their own wave. `MageHitFix`.
  - **Early damage** (`MatchSim.ChampDamageMul`): champion-on-champion damage starts at `EarlyChampDamage` 0.75 and reaches full at `EarlyDamageUntil` 12 min. `Killable` reads it too. Towers and monsters are unchanged.
  - **Trading out** (in `Act` after the danger read; `TradeOuts` counter): in the lane phase (`Call.plan == Lane`, before `TradeOutMins` 14), a laner in a fight under `TradeOutHp` 50% and more than `TradeOutGap` 0.15 below the healthiest enemy there leaves (not when finishing someone). Smart players always, weaker ones half the time.
  - **Early drakes** (`TeamCall.MidFarmsEarlyDrake`): mid joins a regular drake before 9:00 only when 2+ enemies come to contest it. Top already stayed; bot, support and jungler still go.
- **Results:**
  - Laner deaths before 10:00 per laner (`LaneDeaths`): 2.6 -> 1.96. Under-3-second deaths 40% -> 33%.
  - Lane CS share: mid 38 -> 44%, misses to own minions 17 -> 11%.
  - RoleTargets (10 games): cs@10 top 64 / mid 57 (was 46) / bot 47. Deaths a game top 1.6, mid 5.4, bot 3.6. Kills 37.8 a game (was ~40).
  - Deaths before 10:00 (`Lanes`, seeds 6100 + 4100) against the morning's old lanes: top 0.85 -> 1.2, mid 3.25 -> 3.4, bot 3.25 -> 2.65, support 2.75 -> 2.1.
  - Skill bench 100 / 90 / 70%.
- **Still open:**
  - Bot loses ~15% of its wave to early drake calls (normal bot-lane duty, left alone).
  - 9-13% of minions die while the laner is walking back to lane.

### Farming lanes, round 2 (2026-11-27)
User: "every 5 secs mid died, they can't farm, then bot lane my adc retreats, steps up, gets bullied hard, recalls or gets dove - there's no farming, just waiting for kills as minions do their own thing".
- **Tested on the user's league:** `ProbeSim` (in `RoleTargets`) plays your team against the others in your division with real drafts. `CsWhere`, `LaneDeaths` and `Lanes` take `mine: true`. The phone save was copied into the editor for this and the editor save put back after.
  - Before this round (with the morning fixes): 1.9 laner deaths before 10:00, 76% with 2+ enemies. Bot in lane only 43% of the time (23% on team calls); bot took 33% of its wave.
- **Fights before 10:00** (from `Brain.FightWhy` over 6 of your games): ~61 trades a game, ~48 "lane, hit back" fights, ~32 "commit".
  - "lane, see it through" kept any lane fight going at 0.85 odds, so both sides stayed in until one was dead.
- **Changes:**
  - **Lane fights** (`Brain.LaneStayBar` 1.15, `LaneFightMins` 12): in the lane phase a lane fight only goes on while clearly ahead. Otherwise the answer to a trade is an exchange and both go back to farming.
  - **Lane priority** (`Brain.WavePushed`; the rule is in `TeamCall.InPlan`, still under `MidFarmsEarlyDrake`): before 9:00 mid and the marksman join a regular drake only when 2+ enemies contest it or their wave is past the middle of the lane.
  - **Early damage:** `EarlyChampDamage` 0.75 -> 0.65, `EarlyDamageUntil` 12 -> 14 min.
- **After, on your league (8 games):**
  - Laner deaths before 10:00: 1.88 -> 1.40. Under 3 s: 27 -> 21%.
  - Wave taken: mid 43 -> 47%, bot 33 -> 39%, top 57 -> 59%.
  - Bot on team calls 23 -> 17% of its time.
- **Even teams:** drakes 2.5 a game (was 2.8). Skill bench 100 / 100 / 80%. RoleTargets 13.8 min, 34 kills, cs@10 62 / 56 / 51, ADC damage 27%.
- **Still to look at:** "help teammate" and early objective-call fights. Laner deaths are still mostly 2v1s.

### Draft suggestions name only real lane opponents (2026-11-27)
User: "if I'm picking a champ and the suggestion is for my top laner why is it telling me it counters the jungler, and same for other roles".
- `DraftAI.Explain` used to name whichever enemy champion the pick beat most, wherever it played.
- Now it names only champions this player will face (`LaneFoes`: the same position; bot and support face both of the enemy bot duo). Text: "Beats X in top lane / mid lane / bot lane / the jungle" (`Matchup(slot)`).
- The same rule applies to the downside: "Loses to X in bot lane".
- Beating someone elsewhere on their team now reads "Good into their team" / "Risky into their team", with no name.
- Scoring is unchanged (the whole-team counter value and the lane matchup x `LaneCounterW` still count). Only the words changed.
- Checked on a full draft: every named champion was the suggested player's lane opponent.

### Waves first: push, then group (2026-11-27)
User: "if their wave is in a bad state or needs pushing they delay grouping for an objective, only if very far behind and desperate will waves be ignored. Mid and bot should not leave massive waves in their lane to go stand and end up not taking the drake. Push it into the enemy tower or set up a freeze, then roam to the objective; they vote no on calls to group when their lanes need pushing."
- **Probe** `RoleTargets.Calls(n, seed, mine)`, per game to 20:00:
  - Drake / Colossus calls and how they ended (we took it / they took it / dropped).
  - Enemy minions on our half of a laner's lane when it walks off to a call.
  - Tower health lost with no enemy champion near (minions).
  - `TeamCall.DropWhy` (test dictionary) logs why calls ended without the objective dying.
  - Baseline: 28% of calls took it, 15% the enemy did, 54% dropped (mostly "down bodies" after a death, then Defend). Laners left 2.7 enemy minions on our half, 4+ in 28% of walks. 4,700 tower health a game lost to minions alone.
- **`Brain.LaneNeedsPush()`** (laners only): `WaveNeedMin` 6+ enemy minions on our half of the lane, or 3+ of theirs there outnumbering ours there by `WaveNeedEdge` 3. A first version with 4+ fired at nearly every wave meeting: calls stalled, drakes 2.2 -> 1.6, games 13.5 -> 17.4 min.
- **`TeamCall.WaveFirst`** (all off = the old behaviour). The team is desperate (`Desperate`) when it is `DesperateGold` 3500 behind or the call is Defend; then all three of these are skipped:
  - **Votes:** a laner whose lane needs pushing votes no (good players always, weak ones `0.3 + 0.7 x dec` of the time). Counter `VoteNoWave`.
  - **Quorum:** an Objective call needs `RegularNeed` (3) followers to pass, not 2. Two players don't start a drake alone.
  - **Push first:** a follower whose lane needs pushing shoves it (the roam shove, `shoveUntil`) for up to `PushFirstMax` 18 s, then walks to the call. The staging step already waits for those on the call. Counter `PushFirsts`.
  - **Caller waits:** a good caller doesn't start a new drake / Colossus call while `LanesBusyMax` (2) of our laners need to push. Counter `CallsWaited`.
- **Not built:** a real freeze (holding the wave near our tower). Pushing in is the only way a laner clears the lane to leave.
- **After** (even teams):
  - Calls: 28% took it (same), 17% they did, 53% dropped.
  - Minions left on our half when walking off: 1.7 (4+ in 22%).
  - Tower health lost to minions: 2,600 a game (was 4,700).
  - Drakes 2.0 a game over 15.5 min (was 2.2 over 13.5). RoleTargets 16.0 min, 40 kills.
  - Skill: Lv 78 v 72 75% over 12 games (58% without WaveFirst on the same seeds), 90 / 100% for the bigger gaps.
- **Rush plans skip it** (same day, user: "unless their coach's plan is to take early objectives or rush them"). `TeamCall.RushesObjectives(s, team)` is true when the game plan's objectives = Rush, the Objective Rush style, or the Early Group style before 16:00. Then:
  - `Desperate` is true for Objective and Siege calls: laners don't vote no and don't push first.
  - The caller doesn't wait for waves.
  - The pre-9:00 mid / marksman early-drake rule doesn't apply.
  - Check (10 games, only blue's plan changed): blue took 1.1 drakes a game on Normal, 1.4 on Rush.

### Champion tier list read by your research (2026-11-27)
User: "in the champion tab show our research level's idea of which champs are S-C tier. 100 research gets it right based on their stats and win rates, 75 mostly right, 50 is 50/50 and below that just bad at guessing".
- **`Data/ChampTiers.cs`, true strength `Score(c)`:**
  - The league win rate, shrunk toward 50% by `WinPrior` 12 games, x `WinW` 6.
  - Plus base stats against the class median (half log effective health, half log attack x speed) x `StatW` 1.
  - Plus (patch - 1) x `PatchW` 4.
  - Ranked into S / A / B / C by `TierShare` 15 / 25 / 35 / 25%.
  - With no games yet (season start) it is stats and patch only.
- **Your read `Seen(c)`:**
  - The same scores plus a Gaussian of `NoiseFor(research)` x their standard deviation (0 at 99+, 0.2 at 75, 0.85 at 50, 3 at 30), re-ranked with the same shares.
  - The noise is seeded per champion, season and patch count, so a guess holds for a patch.
  - Uses the staff's best research (`coach.research`, the composite coach).
- **Accuracy:** `AccuracyAt(research)` = share of champions put in their true tier, 30 seeds: 30 -> 33% (random is ~28%), 40 -> 38%, 50 -> 49%, 60 -> 54%, 75 -> 77%, 85 -> 86%, 95 -> 96%, 99 -> 100%.
- **UI** (Champions tab):
  - Header: "Tiers as your staff reads them: Research N - spot on / mostly right / a coin flip / guesswork".
  - A tier badge (S / A / B / C in `U.TierColor`) over each portrait.
  - SORT: ROLE / TIER button (`champByTier`) next to the role chips.
  - Picture: `Previews/Previews/Champions/tiers.png`.
- **Not done:** the true tier is never shown, and nothing else reads `ChampTiers` (the AI draft keeps its own meta read, `MetaRead`).

### Coaches draft from their own meta read; marksmen turn on lone chasers (2026-11-27)
User: "coaches should draft based on ban & pick level, and that accounts for their research and game plan knowledge to build a good meta comp. To fix ADCs: stop chasing the low-health ADC and turn and kill the enemy support who is over-chasing".
- **Draft:**
  - `ChampTiers.ReadFor(coach)` gives every coach a tier read: true scores in sd units plus `NoiseFor(research)` noise, seeded by coach name, season and patch. The Champions tab's tiers are now your coach's `ReadFor`, so the tab and your coach's suggestions agree.
  - `DraftState.Meta(side, c)` = 1 + read x `DraftAI.MetaZW` 0.025 x how much ban & pick acts on it (`MetaActLo` 0.4 .. `MetaActHi` 1.2).
  - It replaces `MetaSeen(c, metaRead)` everywhere in `Rank` through `Strength(d, side, p, c, slot)`: picks, bans (their strength as WE read it), denial, `SlotValue`.
  - Game plan scales comp structure + synergy (`compW` `CompLo` 0.7 .. `CompHi` 1.3).
  - Ban & pick still drives counters, denial and draft noise (`iq`).
  - `DraftAI.CoachMeta` false = the old read.
- **Draft test** `RoleTargets.CoachDraft(n, seed, hi, lo)`: equal Lv 78 players, strong staff (all 95) vs weak (35), sides alternating. Needs a league with meta (the phone save was copied in, then the editor save restored).
  - Old read: 67% over 48 games.
  - New read at MetaZW 0.05: 54% - strong coaches leaned on the meta over their players' comfort picks.
  - At 0.025: 66% over 32 (par), with research now able to mislead.
- **Marksmen** (`Brain`):
  - `RoleTargets.AdcDeaths(n, seed)` showed ~68 of 79 marksman deaths came while already retreating, mostly run down by one enemy targeting them.
  - Only ~31-36% died hitting someone other than the killer, and only 1-3% while chasing a runner.
- **`SelfPeel`** (`PickTarget`, ranged squishies, not supports): an enemy attacking us from close by (`OnMe`) scores x(1 + `SelfPeelW` 1.8 x dec). While anyone is on us, targets out of our range score down to x0.3.
- **`TurnOnChaser`** (in `Act` after the retreat checks; ranged squishy carries only, health above `TurnMinHp` 0.2, chance `0.25 + 0.75 x dec`):
  - A retreating carry with exactly one enemy chasing it within 8 m (2 or fewer enemies near, not under their tower) turns and fights it.
  - Only when it can finish it, or our Power (with teammates within 8 m) is `TurnBal` 1.2 x theirs.
  - Fights it out for 2.5 s (`turnUntil` / `turnedOn` suppress the danger read). Counter `TurnArounds`.
  - For every role it was 32 turn-arounds a game and more deaths, so it is carries only.
  - TurnBal 1.1: marksman kills 4.0 -> 4.8, deaths 4.1 -> 5.0, damage share 22 -> 24%. At 1.3 nothing changed.
- **After:** RoleTargets marksman damage share ~22% (target 26-28) - still low since the calm-lanes work; the next lever if ADCs still feel weak. Skill bench 100 / 100 / 75%.
- **Supports peel, don't chase** (same day, user: "ADC and support both target the enemy ADC, then the ADCs get chased by the support to their death a lot, so supports get fed. Make the support turn and help their ADC and not worry about securing every kill"). `Brain.SupportPeel` (off = before):
  - `PickTarget`: for a support, anyone targeting our marksman (`BotCarry`, else a nearby carry) within `PeelReach` 6 m scores x(1 + 2.5 x dec x tw). Other roles keep 3.5 m / 1.5.
  - A support lets a runner go (x down to 0.2) unless it is in range and `Killable`.
  - `WantFight`'s chase branch skips anyone a support can't finish within range + 1 m.
  - In `Act`, a support in Lane / Retreat / Plan with health above `PeelMinHp` 40% (chance 0.3 + 0.7 x dec) whose marksman is within 10 m turns on the enemy nearest the marksman that is targeting it. It commits for 2 s, with the danger read held off like a turn-around. Counter `SupportPeels`.
  - On the user's league (12 games, `AdcDeaths(..., mine: true)`): marksman deaths 4.4 -> 2.8 a game, support kills 1.7 -> 1.1, support deaths 3.2 -> 2.8, ~42 support peels a game. Marksman damage share 24% either way.
  - RoleTargets even teams: marksman damage 23%, gold 5.5k (second to mid), 4.3 deaths; 38 kills a game, 17.0 min. Skill bench 100 / 88 / 75%.

### Marksman damage raise (2026-11-27)
User: "give them a raise". The choice was damage, not health: with supports peeling, marksman deaths were already down to 2.8 a game, and more health would make lanes bloodier.
- `MatchSim.CarryAdPerLevel` 0.035 -> 0.07 and `CarryAsPerLevel` 0.03 -> 0.055: scaling, so the raise is late, not in lane trades.
- RoleTargets (10 even games): at 0.05 / 0.04 marksman damage share was 24% (games are ~15 min, so per-level scaling has little room). At 0.07 / 0.055 it is 27%, with the most gold (5.4k) and 3.4 deaths a game; mid 27%, top 18%, jungle 17%, support 11%.
- Deaths before 10:00 (`Lanes`, seed 6100): top 0.7, mid 3.0, bot 3.0, support 2.1 - not up.
- Skill bench 100 / 88%; Lv 78 v 72 63% over 24 games (this pair has ranged 58-80%).

### 1V1 LAB (2026-11-27)
User: "build me a 1v1 mode where I can test every character and pick my player stats on each for a true test" + "give me the ability to level the champs, grant items".
- **Entry:** Champions tab > 1V1 LAB (a fourth switch button; the tab headers now end 810 px from the right).
- **`UI/LabScreen.cs`** (`ShowLab`), one panel per side:
  - Champion (CHANGE = a portrait grid of all champions), LEVEL 1-16, MASTERY 0-100, playstyle.
  - The seven laner stats in steps of 5, with ALL 50 / 75 / 99 buttons.
  - Three item slots: tap = pick any item, or EMPTY. The first hand pick starts from the auto build. AUTO BUILD + GOLD steps (`Lab.GoldSteps`) = what the AI buys for that gold, shown greyed until picked by hand.
  - WATCH DUEL / RUN 20 DUELS / SWAP SIDES. RUN reports wins, average length, the winner's health left, damage each and time-limit games.
- **Watching:** `MatchView` with fog off and a small HUD (two cards with level, items and health, a timer, the winner banner). 0.5x / 1x / 2x, AGAIN, BACK TO LAB. Ticked by `TickLab` from `Game.Update`.
- **`Data/Lab.cs`:** the settings (`Lab.Sides`, session only) and `Run(n, seed)`.
  - Lab players are built with the stats given, caps 100, mastery on the champion only, and a preference that suits the champion (both get the comfort).
  - The duelists play the mid slot, so CS / Harass / Roam are their game sense (`dec`).
- **`Sim/MatchSim.Duel.cs`** (`MatchSim` is now partial):
  - `MatchSim.Duel(...)` = a normal sim with the other four of each side dead for good and removed from `units`, no waves (`nextWave` max), no camps.
  - The duelists start in the middle of mid lane `DuelGap` 7 m apart, at the level, with the hand-picked items or `Shop` with the gold, every ability ready.
  - `Brain.DuelThink` (first thing in `Think` when `s.duel`): always fighting the other one - ult, opener, second skill, `PlanFightMovement` - no retreat or recall.
  - First death ends it (`Kill`). At `DuelCap` 90 s the higher health share wins (`timedOut`).
  - `ChampDamageMul` is 1 in duels (the early-game 65% doesn't apply). `MatchView.DrawPitTimers` skips duels (the turned-off camps showed a garbage timer).
- **First readings** (level 9, 3000 gold auto build, 75 stats):
  - Brakka mirror 14/30 (fair).
  - Gold 6000 v 3000: 30/30. Mastery 100 v 20: 25/30. Level 11 v 9: 18/30.
  - Skill 95 v 50 in mirrors: mage, marksman and assassin 23-24/24 (duels last 2-4 s), but the Brakka (fighter) mirror 12/30 - a fighter-duel oddity worth a look.
  - A tank mirror goes to the 90 s limit.
- **Pictures:** `Previews/Previews/Lab/lab2.png`, `duel_end.png`.
- **Duel HUD abilities and camera** (same day, user: "show me their abilities and cooldowns" / "start the camera on the lane, we miss the duel sometimes"):
  - Each duel card (now 200 tall) shows Q / W / R: `AbilityArt.Tile` with a radial cooldown sweep (`labCd`), the name, and the time left in red / READY / "Lv 6" for a locked ult (full cooldown = `cd x (1 - cdr)`). Updated in `TickLab`.
  - `MatchView.SnapTo(pos, hold)` puts the camera on the duel at once (it used to glide in from the base).
  - `TickLab` keeps `LookAt` on the point between the two duelists (or the survivor).
  - Picture: `Previews/Previews/Lab/duel_cds.png`.
- **No towers in duels** (same day, user: "some champs win because they retreat into turrets, remove turrets for the 1v1"): `SetupDuel` marks every structure dead and removes it from `units` and `structures`, so nothing shoots, draws or counts them. A duel sim now holds 2 units. Checked: five pairings ran clean; a tank v enchanter pairing still goes to the 90 s limit.
