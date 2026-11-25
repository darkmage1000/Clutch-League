using System.Collections.Generic;
using UnityEngine;

namespace ClutchLeague
{
    /// <summary>
    /// Every sound is synthesized at start-up: no audio files. Match sounds follow the ability's element (fire
    /// whoomps, lightning zaps, water bubbles...), basic attacks follow the champion's weapon, and the big moments
    /// (first blood, multikills, aces, towers, objectives) have their own stings. Menu sounds for tabs, money,
    /// signings, notifications, errors, the week turning over. Three music loops: menu, draft, match.
    /// Busy sounds are throttled per clip so a teamfight doesn't turn into noise (`Gap`).
    /// </summary>
    public static class Sfx
    {
        const int Rate = 44100;
        const float MaxRms = 0.2f;
        static AudioSource src, music;
        static AudioClip click, hit, hitBig, shoot, cast, kill, heal, whistle, cheer, relic, win, lose, dodge, pick, ban;
        // match
        static AudioClip[] castOf, impactOf, swingOf, shotOf, statusOf, multi;
        static AudioClip ping;
        static AudioClip ultLayer, dash, blink, shieldUp, buff, towerDown, firstBlood, ace, smite, ward, wardBreak, levelUp, recall,
            respawn, buy, roar, horn, hook;
        // menus
        static AudioClip tab, toast, coinIn, coinOut, sign, error, week, fanfare, sad, lockIn, tick;
        static AudioClip menuMusic, draftMusic, matchMusic;
        static readonly Dictionary<AudioClip, float> last = new Dictionary<AudioClip, float>();
        public static float SfxVol = 0.8f, MusicVol = 0.45f;

        public enum Track { Menu, Draft, Match }
        static Track playing = (Track)(-1);

        public static void Init(GameObject host)
        {
            SfxVol = PlayerPrefs.GetFloat("sfx", 0.8f);
            MusicVol = PlayerPrefs.GetFloat("music", 0.45f);
            src = host.AddComponent<AudioSource>();
            src.playOnAwake = false;
            music = host.AddComponent<AudioSource>();
            music.loop = true; music.playOnAwake = false;

            click = Make(0.05f, (t, i) => Sq(t * 900) * Env(t, 0.002f, 0.04f) * 0.25f);
            pick = Make(0.18f, (t, i) => (Sin(t * Lerp(520, 880, t / 0.18f)) * 0.5f + Sq(t * 440) * 0.1f) * Env(t, 0.005f, 0.17f) * 0.4f);
            ban = Make(0.25f, (t, i) => (Sq(t * Lerp(300, 120, t / 0.25f)) * 0.3f + Noise(i) * 0.15f) * Env(t, 0.004f, 0.24f) * 0.45f);
            hit = Make(0.08f, (t, i) => (Noise(i) * 0.6f + Sin(t * 180) * 0.6f) * Env(t, 0.001f, 0.07f) * 0.35f);
            hitBig = Make(0.25f, (t, i) => (Noise(i) * 0.5f + Sin(t * Lerp(140, 50, t / 0.25f)) * 0.9f) * Env(t, 0.001f, 0.24f) * 0.6f);
            shoot = Make(0.1f, (t, i) => Sin(t * Lerp(1400, 500, t / 0.1f)) * Env(t, 0.001f, 0.09f) * 0.22f);
            cast = Make(0.35f, (t, i) => (Sin(t * Lerp(300, 900, t / 0.35f)) * 0.5f + Sin(t * Lerp(450, 1350, t / 0.35f)) * 0.3f) * Env(t, 0.01f, 0.32f) * 0.35f);
            kill = Make(0.7f, (t, i) => (Sin(t * 523) + Sin(t * 659) * 0.8f + Sin(t * 784) * 0.7f + Sin(t * 1046) * 0.4f) * Env(t, 0.005f, 0.68f) * 0.18f);
            heal = Make(0.4f, (t, i) => (Sin(t * 880 + Sin(t * 6) * 2) * 0.4f + Sin(t * 1320) * 0.2f) * Env(t, 0.02f, 0.37f) * 0.3f);
            whistle = Make(0.5f, (t, i) => Sin(t * (2100 + Sin(t * 40) * 60)) * Env(t, 0.01f, 0.48f) * 0.25f);
            relic = Make(0.6f, (t, i) => (Sin(t * 392) + Sin(t * 587) + Sin(t * 784)) * Env(t, 0.01f, 0.58f) * 0.15f);
            dodge = Make(0.12f, (t, i) => Noise(i) * Env(t, 0.01f, 0.11f) * 0.12f * (1f - t / 0.12f));
            cheer = MakeCheer(2.2f);
            win = MakeArp(new[] { 523f, 659f, 784f, 1046f }, 0.14f);
            lose = MakeArp(new[] { 392f, 349f, 311f, 262f }, 0.18f);

            BuildMenus();
            menuMusic = MakeMenuMusic();
            PlayMusic(Track.Menu);
        }

        public static void SetVolumes(float sfx, float mus)
        {
            SfxVol = sfx; MusicVol = mus;
            PlayerPrefs.SetFloat("sfx", sfx); PlayerPrefs.SetFloat("music", mus);
            if (music == null) return;
            music.volume = mus;
            if (mus > 0.01f && !music.isPlaying) music.Play();
            if (mus <= 0.01f) music.Stop();
        }

        /// <summary>Switches the music loop (menus, draft, match). The draft and match loops are made the first time they play.</summary>
        public static void PlayMusic(Track t)
        {
            if (music == null || t == playing) return;
            playing = t;
            if (t == Track.Draft && draftMusic == null) draftMusic = MakeDraftMusic();
            if (t == Track.Match && matchMusic == null) matchMusic = MakeMatchMusic();
            if (t == Track.Match) EnsureMatch();
            music.clip = t == Track.Menu ? menuMusic : t == Track.Draft ? draftMusic : matchMusic;
            music.volume = MusicVol;
            if (MusicVol > 0.01f) music.Play(); else music.Stop();
        }

        static void Play(AudioClip c, float v = 1f, float pitch = 1f, float gap = 0f)
        {
            if (src == null || c == null || SfxVol <= 0) return;
            if (gap > 0)
            {
                float now = Time.unscaledTime;
                if (last.TryGetValue(c, out var l) && now - l < gap) return;
                last[c] = now;
            }
            src.pitch = pitch;
            src.PlayOneShot(c, v * SfxVol);
        }

        static float Vary => Random.Range(0.93f, 1.07f);

        // ---------------------------------------------------------------- the old set
        public static void Click() => Play(click, 0.8f);
        public static void Pick() => Play(pick);
        public static void Ban() => Play(ban);
        public static void Hit(bool big) => Play(big ? hitBig : hit, big ? 0.9f : 0.45f, Random.Range(0.85f, 1.15f), big ? 0.05f : 0.04f);
        public static void Shoot() => Play(shoot, 0.35f, Random.Range(0.9f, 1.1f), 0.05f);
        public static void Cast() => Play(cast, 0.6f, Vary, 0.05f);
        public static void Kill() => Play(kill, 0.9f);
        public static void Heal() => Play(heal, 0.5f, Vary, 0.12f);
        public static void Whistle() => Play(whistle, 0.8f);
        public static void Relic() => Play(relic, 0.8f);
        public static void Dodge() => Play(dodge, 0.6f, Vary, 0.08f);
        public static void Cheer() => Play(cheer, 0.7f);
        public static void Win() => Play(win, 0.9f);
        public static void Lose() => Play(lose, 0.9f);

        // ---------------------------------------------------------------- match
        /// <summary>An ability goes off: its element's sound, with a deep drop under it for ultimates.</summary>
        public static void Cast(AbilityDef ab, bool ult)
        {
            EnsureMatch();
            var e = AbilityLooks.Of(ab).e;
            Play(castOf[(int)e], ult ? 0.85f : 0.6f, ult ? 0.9f : Vary, 0.06f);
            if (ult) Play(ultLayer, 0.8f, 1f, 0.2f);
        }

        /// <summary>An ability lands (zone, nova, cone, beam, chain, shot): its element's impact.</summary>
        public static void Impact(AbilityDef ab, float vol = 0.8f)
        {
            EnsureMatch();
            var e = ab != null ? AbilityLooks.Of(ab).e : Elem.Steel;
            Play(impactOf[(int)e], vol, Vary, 0.06f);
        }

        public static void Dash() => Play(dash, 0.55f, Vary, 0.08f);
        public static void HookPull() => Play(hook, 0.6f, Vary, 0.1f);
        public static void Blink() => Play(blink, 0.6f, Vary, 0.08f);
        public static void ShieldUp() => Play(shieldUp, 0.5f, Vary, 0.12f);
        public static void Buff() => Play(buff, 0.55f, Vary, 0.1f);
        public static void Status(StatusFx s) { EnsureMatch(); if ((int)s < statusOf.Length) Play(statusOf[(int)s], 0.5f, Vary, 0.1f); }
        public static void Swing(ClutchLeague.Swing s) { EnsureMatch(); Play(swingOf[(int)s], 0.3f, Random.Range(0.88f, 1.12f), 0.07f); }
        public static void Shot(Proj p) { EnsureMatch(); Play(shotOf[(int)p], 0.28f, Random.Range(0.9f, 1.1f), 0.07f); }
        public static void TowerDown() => Play(towerDown, 1f);
        public static void FirstBlood() => Play(firstBlood, 0.9f);
        /// <summary>2 = double kill ... 5 = penta.</summary>
        public static void Multi(int n) { EnsureMatch(); Play(multi[Mathf.Clamp(n, 2, 5) - 2], 0.9f); }
        public static void Ace() => Play(ace, 0.9f);
        public static void Smite() => Play(smite, 0.7f, Vary, 0.1f);
        public static void Ward() => Play(ward, 0.35f, Vary, 0.1f);
        /// <summary>A ward ping: two quick rising blips (a teammate's warning).</summary>
        public static void Ping(bool loud) => Play(ping, loud ? 0.5f : 0.28f, 1f, 4f);
        public static void WardBreak() => Play(wardBreak, 0.5f, Vary, 0.1f);
        public static void LevelUp() => Play(levelUp, 0.4f, Vary, 0.15f);
        public static void Recall() => Play(recall, 0.4f, Vary, 0.2f);
        public static void Respawn() => Play(respawn, 0.4f, Vary, 0.2f);
        public static void Buy() => Play(buy, 0.35f, Vary, 0.15f);
        public static void Roar() => Play(roar, 0.9f, Vary, 0.5f);
        public static void Horn() => Play(horn, 0.8f);

        // ---------------------------------------------------------------- menus
        public static void Tab() => Play(tab, 0.6f, 1f, 0.03f);
        public static void Toast() => Play(toast, 0.5f, 1f, 0.15f);
        public static void CoinIn() => Play(coinIn, 0.6f, Vary, 0.1f);
        public static void CoinOut() => Play(coinOut, 0.6f, Vary, 0.1f);
        public static void Sign() => Play(sign, 0.8f);
        public static void Error() => Play(error, 0.6f, 1f, 0.15f);
        public static void Week() => Play(week, 0.6f, Vary, 0.1f);
        public static void Fanfare() => Play(fanfare, 0.85f);
        public static void Sad() => Play(sad, 0.8f);
        public static void LockIn() => Play(lockIn, 0.7f);
        public static void Tick() => Play(tick, 0.5f, 1f, 0.05f);

        // ---------------------------------------------------------------- design
        /// <summary>The match sounds are made when the first match starts (PlayMusic(Match)), which keeps the app's start quick.</summary>
        static void EnsureMatch() { if (castOf == null) BuildMatch(); }

        static void BuildMatch()
        {
            int n = System.Enum.GetValues(typeof(Elem)).Length;
            castOf = new AudioClip[n]; impactOf = new AudioClip[n];
            for (int k = 0; k < n; k++) { castOf[k] = CastSound((Elem)k); impactOf[k] = ImpactSound((Elem)k); }

            ultLayer = Make(0.7f, Sub(130, 38, 0.7f, 0.55f));
            dash = Make(0.26f, Whoosh(0.26f, 0.03f, 0.35f, 0.5f));
            hook = Make(0.3f, (t, i) => (Saw(Acc(0, 260 - t * 400)) * 0.15f + Noise(i) * 0.1f) * Env(t, 0.005f, 0.28f));
            blink = Make(0.22f, Phase((t, f) => Sin(f) * 0.35f * Env(t, 0.005f, 0.2f), t => Lerp(300, 1600, t / 0.22f)));
            shieldUp = Make(0.42f, (t, i) => (Sin(t * 262 + Sin(t * 7) * 1.5f) * 0.3f + Sin(t * 524) * 0.15f + Sin(t * 1310) * 0.06f) * Env(t, 0.01f, 0.4f));
            buff = Chain(new[] { 523f, 659f, 784f }, 0.06f, 0.18f, Wave.Square, 0.12f);
            towerDown = Make(1.1f, Rumble(1.1f, 60, 0.7f));
            firstBlood = Sting(new[] { 220f, 277f, 330f, 440f }, 0.11f, 0.7f, true);
            multi = new[]
            {
                Sting(new[] { 330f, 440f }, 0.09f, 0.5f, false),
                Sting(new[] { 330f, 440f, 554f }, 0.08f, 0.55f, false),
                Sting(new[] { 330f, 440f, 554f, 659f }, 0.07f, 0.6f, false),
                Sting(new[] { 330f, 440f, 554f, 659f, 880f }, 0.07f, 0.8f, true),
            };
            ace = Sting(new[] { 262f, 330f, 392f, 523f, 659f, 784f }, 0.06f, 0.9f, true);
            smite = Make(0.4f, (t, i) => (Sq(Acc(1, 900 + Noise(i) * 700)) * 0.15f * Env(t, 0.002f, 0.12f) + Sin(t * Lerp(160, 55, t / 0.4f)) * 0.5f * Env(t, 0.003f, 0.38f)));
            ward = Make(0.14f, (t, i) => Sin(t * Lerp(600, 900, t / 0.14f)) * Env(t, 0.004f, 0.13f) * 0.3f);
            ping = Make(0.26f, (t, i) => t < 0.11f ? Sin(t * 1320f) * Env(t, 0.004f, 0.1f) * 0.35f : Sin(t * 1760f) * Env(t - 0.11f, 0.004f, 0.14f) * 0.35f);
            wardBreak = Make(0.25f, (t, i) => ((Sin(t * 2300) + Sin(t * 3170) * 0.7f) * 0.15f + Noise(i) * 0.25f * (1 - t / 0.25f)) * Env(t, 0.001f, 0.24f));
            levelUp = Chain(new[] { 659f, 784f, 988f, 1318f }, 0.045f, 0.15f, Wave.Triangle, 0.18f);
            recall = Make(0.7f, (t, i) => Sin(t * (220 + t * 220) + Sin(t * 30) * 0.6f) * Env(t, 0.15f, 0.55f) * 0.22f);
            respawn = Chain(new[] { 392f, 523f, 659f }, 0.07f, 0.25f, Wave.Sine, 0.2f);
            buy = Make(0.2f, (t, i) => ((Sin(t * 1500) + Sin(t * 2010) * 0.6f) * Env(t, 0.002f, 0.09f) + (Sin((t - 0.07f) * 2000) + Sin((t - 0.07f) * 2680) * 0.6f) * (t > 0.07f ? Env(t - 0.07f, 0.002f, 0.12f) : 0)) * 0.18f);
            roar = Make(1.0f, Roar(1.0f));
            horn = Make(1.4f, (t, i) => (Saw(Acc(2, 220)) + Saw(Acc(3, 277.2f)) * 0.8f + Saw(Acc(4, 330)) * 0.7f) * Env(t, 0.25f, 1.15f) * 0.07f * (0.85f + 0.15f * Mathf.Sin(t * 30f)));

            var st = System.Enum.GetValues(typeof(StatusFx)).Length;
            statusOf = new AudioClip[st];
            for (int k = 0; k < st; k++) statusOf[k] = StatusSound((StatusFx)k);
            int sw = System.Enum.GetValues(typeof(ClutchLeague.Swing)).Length;
            swingOf = new AudioClip[sw];
            for (int k = 0; k < sw; k++) swingOf[k] = SwingSound((ClutchLeague.Swing)k);
            int pj = System.Enum.GetValues(typeof(Proj)).Length;
            shotOf = new AudioClip[pj];
            for (int k = 0; k < pj; k++) shotOf[k] = ShotSound((Proj)k);
        }

        static void BuildMenus()
        {
            tab = Make(0.05f, (t, i) => (Sin(t * 1250) * 0.5f + Sin(t * 2500) * 0.15f) * Env(t, 0.001f, 0.045f) * 0.35f);
            toast = Chain(new[] { 880f, 1318f }, 0.08f, 0.22f, Wave.Sine, 0.22f);
            coinIn = Make(0.4f, (t, i) => { float s = 0; for (int k = 0; k < 3; k++) { float lt = t - k * 0.075f; if (lt > 0) s += (Sin(lt * (1800 + k * 220)) + Sin(lt * (2400 + k * 300)) * 0.5f) * Env(lt, 0.002f, 0.14f); } return s * 0.14f; });
            coinOut = Make(0.35f, (t, i) => (Noise(i) * 0.3f * Env(t, 0.001f, 0.03f) + (t > 0.05f ? (Sin((t - 0.05f) * 1760) + Sin((t - 0.05f) * 2640) * 0.4f) * Env(t - 0.05f, 0.002f, 0.28f) * 0.2f : 0)));
            sign = Chain(new[] { 523f, 659f, 784f, 1046f, 1318f }, 0.07f, 0.4f, Wave.Triangle, 0.2f);
            error = Make(0.3f, (t, i) => Sq(t * 140) * (t < 0.12f || (t > 0.16f && t < 0.28f) ? 1 : 0) * Env(t, 0.003f, 0.3f) * 0.14f);
            week = Make(0.32f, Whoosh(0.32f, 0.02f, 0.18f, 0.35f));
            fanfare = Sting(new[] { 392f, 523f, 659f, 784f, 1046f }, 0.12f, 1.2f, true);
            sad = Chain(new[] { 392f, 349f, 311f, 233f }, 0.2f, 0.5f, Wave.Triangle, 0.2f);
            lockIn = Make(0.3f, (t, i) => (Sin(t * Lerp(200, 90, t / 0.12f)) * 0.5f * Env(t, 0.001f, 0.12f) + (t > 0.06f ? (Sin((t - 0.06f) * 1568) + Sin((t - 0.06f) * 2093) * 0.5f) * Env(t - 0.06f, 0.002f, 0.22f) * 0.18f : 0)));
            tick = Make(0.04f, (t, i) => (Sin(t * 1900) * 0.6f + Noise(i) * 0.2f) * Env(t, 0.0005f, 0.035f) * 0.3f);
        }

        static AudioClip CastSound(Elem e)
        {
            switch (e)
            {
                case Elem.Fire: return Make(0.45f, Fire(0.45f, 0.5f));
                case Elem.Lightning: return Make(0.32f, (t, i) => (Sq(Acc(0, 700 + Noise(i) * 900)) * 0.18f + Noise(i) * 0.12f) * Env(t, 0.002f, 0.3f) * (Noise(i) > -0.3f ? 1f : 0.3f));
                case Elem.Water: return Make(0.4f, Bubbles(0.4f, 5, 500, 0.3f));
                case Elem.Earth: return Make(0.45f, (t, i) => Sin(t * Lerp(95, 42, t / 0.45f)) * 0.55f * Env(t, 0.004f, 0.42f) + LowNoise(i, 0.06f) * 0.6f * Env(t, 0.01f, 0.3f));
                case Elem.Wind: return Make(0.45f, Whoosh(0.45f, 0.12f, 0.3f, 0.55f));
                case Elem.Steel: return Make(0.4f, (t, i) => ((Sin(t * 1720) + Sin(t * 2580) * 0.7f + Sin(t * 3990) * 0.4f) * 0.12f * Env(t, 0.002f, 0.36f) + HighNoise(i) * 0.25f * Env(t, 0.001f, 0.08f)));
                case Elem.Shadow: return Make(0.42f, (t, i) => (Saw(Acc(0, 110)) + Saw(Acc(1, 111.7f))) * 0.11f * Swell(t, 0.42f) + HighNoise(i) * 0.06f * Swell(t, 0.42f));
                case Elem.Holy: return Make(0.6f, (t, i) => (Sin(t * 1046) + Sin(t * 1318) * 0.8f + Sin(t * 1568) * 0.7f) * 0.1f * Env(t, 0.01f, 0.58f) * (0.8f + 0.2f * Mathf.Sin(t * 70f)));
                case Elem.Nature: return Make(0.4f, (t, i) => LowNoise(i, 0.25f) * 0.4f * (Mathf.Repeat(t * 22f, 1f) < 0.45f ? 1 : 0.2f) * Env(t, 0.01f, 0.38f) + Sin(t * 660) * 0.2f * Env(t, 0.002f, 0.2f));
                case Elem.Poison: return Make(0.4f, Bubbles(0.4f, 4, 300, 0.32f));
                case Elem.Blood: return Make(0.3f, (t, i) => HighNoise(i) * 0.45f * Env(t, 0.002f, 0.16f) + Sin(t * Lerp(110, 60, t / 0.3f)) * 0.45f * Env(t, 0.003f, 0.26f));
                case Elem.Arcane: return Make(0.42f, Phase((t, f) => Mathf.Sin(f * Mathf.PI * 2f + 2.2f * Mathf.Sin(t * 2600f)) * 0.25f * Env(t, 0.01f, 0.4f), t => Lerp(380, 900, t / 0.42f)));
                case Elem.Sound: return Chain(new[] { 659f, 831f, 988f }, 0.06f, 0.2f, Wave.Triangle, 0.2f);
                default: return Make(0.5f, (t, i) => (Sin(t * 2010) + Sin(t * 2520) * 0.7f + Sin(t * 3015) * 0.5f) * 0.08f * Swell(t, 0.5f) * (0.6f + 0.4f * Mathf.Sin(t * 110f)));  // Sun
            }
        }

        static AudioClip ImpactSound(Elem e)
        {
            switch (e)
            {
                case Elem.Fire: case Elem.Earth: return Make(0.55f, (t, i) => LowNoise(i, 0.08f) * 0.9f * Env(t, 0.002f, 0.5f) + Sin(t * Lerp(80, 34, t / 0.55f)) * 0.55f * Env(t, 0.002f, 0.5f));
                case Elem.Lightning: return Make(0.35f, (t, i) => (Sq(Acc(0, 400 + Noise(i) * 1600)) * 0.2f) * Env(t, 0.001f, 0.32f) * (Noise(i) > 0f ? 1f : 0.2f) + Sin(t * 70) * 0.3f * Env(t, 0.001f, 0.2f));
                case Elem.Water: case Elem.Poison: return Make(0.4f, (t, i) => LowNoise(i, 0.2f) * 0.6f * Env(t, 0.002f, 0.25f) + Sin(t * Lerp(700, 1400, t / 0.4f)) * 0.12f * Env(t, 0.05f, 0.3f));
                case Elem.Holy: case Elem.Sun: case Elem.Sound: case Elem.Arcane: return Make(0.5f, (t, i) => (Sin(t * 1568) + Sin(t * 2350) * 0.6f + Sin(t * 784) * 0.5f) * 0.14f * Env(t, 0.002f, 0.48f) + Noise(i) * 0.1f * Env(t, 0.001f, 0.04f));
                case Elem.Steel: case Elem.Blood: case Elem.Wind: return Make(0.3f, (t, i) => HighNoise(i) * 0.5f * Env(t, 0.001f, 0.12f) + (Sin(t * 1390) + Sin(t * 2110) * 0.6f) * 0.12f * Env(t, 0.001f, 0.26f) + Sin(t * 90) * 0.3f * Env(t, 0.001f, 0.12f));
                default: return Make(0.35f, (t, i) => Sin(t * Lerp(130, 60, t / 0.35f)) * 0.6f * Env(t, 0.002f, 0.32f) + LowNoise(i, 0.12f) * 0.45f * Env(t, 0.002f, 0.2f));
            }
        }

        static AudioClip StatusSound(StatusFx s)
        {
            switch (s)
            {
                case StatusFx.Root: return Make(0.3f, (t, i) => Saw(Acc(0, 75 + Mathf.Sin(t * 60f) * 15)) * 0.2f * Env(t, 0.01f, 0.28f));
                case StatusFx.Silence: return Make(0.3f, (t, i) => HighNoise(i) * 0.25f * Env(t, 0.03f, 0.26f));
                case StatusFx.Fear: return Make(0.5f, (t, i) => Sin(t * Lerp(900, 280, t / 0.5f) + Mathf.Sin(t * 40f) * 0.5f) * 0.22f * Env(t, 0.02f, 0.47f));
                case StatusFx.Charm: return Chain(new[] { 1175f, 1568f }, 0.08f, 0.25f, Wave.Sine, 0.22f);
                case StatusFx.Stasis: return Make(0.55f, (t, i) => (Sin(t * 2400) + Sin(t * 3600) * 0.6f + Sin(t * 4800) * 0.3f) * 0.08f * Env(t, 0.003f, 0.52f));
                case StatusFx.Revive: return Chain(new[] { 523f, 784f, 1046f, 1568f }, 0.07f, 0.4f, Wave.Sine, 0.2f);
                case StatusFx.Burn: return Make(0.35f, (t, i) => HighNoise(i) * 0.2f * (Noise(i) > 0.6f ? 1.6f : 0.6f) * Env(t, 0.01f, 0.33f));
                case StatusFx.Mark: return Make(0.15f, (t, i) => Sin(t * 1320) * 0.22f * Env(t, 0.002f, 0.14f));
                case StatusFx.MarkPop: return Make(0.3f, (t, i) => (Sin(t * 1800) + Sin(t * 2700) * 0.5f) * 0.2f * Env(t, 0.001f, 0.28f) + Noise(i) * 0.2f * Env(t, 0.001f, 0.05f));
                case StatusFx.Reset: return Chain(new[] { 988f, 1480f }, 0.05f, 0.15f, Wave.Square, 0.1f);
                case StatusFx.Cleanse: return Make(0.35f, (t, i) => Sin(t * Lerp(700, 1500, t / 0.35f)) * 0.18f * Env(t, 0.01f, 0.33f) + HighNoise(i) * 0.06f * Env(t, 0.01f, 0.3f));
                default: return Make(0.1f, (t, i) => 0f);
            }
        }

        static AudioClip SwingSound(ClutchLeague.Swing s)
        {
            switch (s)
            {
                case ClutchLeague.Swing.Smash: return Make(0.16f, (t, i) => Sin(t * Lerp(150, 60, t / 0.16f)) * 0.6f * Env(t, 0.002f, 0.14f) + LowNoise(i, 0.15f) * 0.4f * Env(t, 0.002f, 0.1f));
                case ClutchLeague.Swing.Stab: return Make(0.1f, (t, i) => HighNoise(i) * 0.45f * Env(t, 0.001f, 0.05f) + Sin(t * 2200) * 0.1f * Env(t, 0.001f, 0.08f));
                case ClutchLeague.Swing.Claw: return Make(0.18f, (t, i) => HighNoise(i) * 0.5f * (Mathf.Repeat(t * 22f, 1f) < 0.5f ? 1 : 0) * Env(t, 0.002f, 0.16f));
                default: return Make(0.14f, Whoosh(0.14f, 0.01f, 0.25f, 0.7f));   // slash
            }
        }

        static AudioClip ShotSound(Proj p)
        {
            switch (p)
            {
                case Proj.Arrow: return Make(0.18f, (t, i) => Saw(Acc(0, 220 - t * 300)) * 0.2f * Env(t, 0.001f, 0.16f) + Noise(i) * 0.2f * Env(t, 0.001f, 0.02f));
                case Proj.Bolt: return Make(0.16f, (t, i) => Sin(t * 150) * 0.45f * Env(t, 0.001f, 0.12f) + Noise(i) * 0.3f * Env(t, 0.001f, 0.02f));
                case Proj.Bullet: return Make(0.16f, (t, i) => Noise(i) * 0.6f * Env(t, 0.0005f, 0.05f) + Sin(t * Lerp(180, 60, t / 0.16f)) * 0.4f * Env(t, 0.001f, 0.13f));
                case Proj.Fire: case Proj.Flare: return Make(0.2f, Fire(0.2f, 0.4f));
                case Proj.Spark: return Make(0.14f, (t, i) => Sq(Acc(0, 1200 + Noise(i) * 900)) * 0.14f * Env(t, 0.001f, 0.12f));
                case Proj.Blob: return Make(0.18f, (t, i) => Sin(t * Lerp(300, 120, t / 0.18f)) * 0.4f * Env(t, 0.002f, 0.16f) + LowNoise(i, 0.2f) * 0.3f * Env(t, 0.002f, 0.08f));
                case Proj.Wind: return Make(0.18f, Whoosh(0.18f, 0.02f, 0.3f, 0.5f));
                case Proj.Arcane: return Make(0.16f, Phase((t, f) => Mathf.Sin(f * Mathf.PI * 2f + 2f * Mathf.Sin(t * 3000f)) * 0.25f * Env(t, 0.002f, 0.14f), t => Lerp(1100, 600, t / 0.16f)));
                case Proj.Water: return Make(0.14f, (t, i) => Sin(t * Lerp(600, 1300, t / 0.14f)) * 0.25f * Env(t, 0.002f, 0.12f));
                case Proj.Note: return Make(0.2f, (t, i) => (Sin(t * 880) + Sin(t * 1760) * 0.3f) * 0.22f * Env(t, 0.002f, 0.18f));
                default: return Make(0.14f, (t, i) => Sin(t * Lerp(1400, 700, t / 0.14f)) * 0.22f * Env(t, 0.001f, 0.13f));   // light
            }
        }

        // ---------------------------------------------------------------- building blocks
        delegate float Gen(float t, int i);
        enum Wave { Sine, Square, Triangle }

        static AudioClip Make(float len, Gen g)
        {
            System.Array.Clear(acc, 0, acc.Length);
            int n = (int)(len * Rate);
            var d = new float[n];
            float peak = 0, sum = 0;
            for (int i = 0; i < n; i++) { float x = g(i / (float)Rate, i); d[i] = x; float ax = Mathf.Abs(x); if (ax > peak) peak = ax; sum += x * x; }
            // even them out: no clip peaks past 0.85, and the noisy ones aren't much louder than the tonal ones
            float rms = Mathf.Sqrt(sum / Mathf.Max(1, n));
            float k = Mathf.Min(1f, peak > 0 ? 0.85f / peak : 1f, rms > 0 ? MaxRms / rms : 1f);
            if (k < 1f) for (int i = 0; i < n; i++) d[i] *= k;
            var c = AudioClip.Create("sfx", n, 1, Rate, false);
            c.SetData(d, 0);
            return c;
        }

        static float Sin(float ph) => Mathf.Sin(ph * Mathf.PI * 2f);
        static float Sq(float ph) => (ph - Mathf.Floor(ph)) < 0.5f ? 1f : -1f;
        static float Saw(float ph) => (ph - Mathf.Floor(ph)) * 2f - 1f;
        static float Tri(float ph) { float x = ph - Mathf.Floor(ph); return x < 0.5f ? x * 4f - 1f : 3f - x * 4f; }
        static float Lerp(float a, float b, float t) => a + (b - a) * Mathf.Clamp01(t);
        static uint seed = 22222;
        static float Noise(int i) { seed = seed * 1664525u + 1013904223u; return ((seed >> 9) / 4194304f) * 2f - 1f; }
        static float Env(float t, float a, float r) => t < a ? t / a : Mathf.Max(0, 1f - (t - a) / r);
        /// <summary>Fades in over most of the length and cuts off at the end (a reversed sound).</summary>
        static float Swell(float t, float len) { float k = t / len; return k < 0.85f ? k / 0.85f : Mathf.Max(0, (1f - k) / 0.15f); }

        // phase accumulators for sounds whose pitch changes as they play (reset at the start of each clip)
        static readonly float[] acc = new float[8];
        static float Acc(int k, float hz) { acc[k] += hz / Rate; return acc[k]; }

        static float lowState, highState;
        static float LowNoise(int i, float k) { lowState += (Noise(i) - lowState) * k; return lowState * 2.2f; }
        static float HighNoise(int i) { float n = Noise(i); highState += (n - highState) * 0.25f; return n - highState; }

        /// <summary>A sweep of band-limited noise (whooshes: dashes, wind, swings, the page turning).</summary>
        static Gen Whoosh(float len, float attack, float k0, float k1)
        {
            float lp = 0, lp2 = 0;
            return (t, i) =>
            {
                float n = Noise(i);
                float k = Mathf.Lerp(k0, k1, Mathf.Sin(Mathf.Clamp01(t / len) * Mathf.PI));
                lp += (n - lp) * k; lp2 += (lp - lp2) * k * 0.3f;
                return (lp - lp2) * 1.8f * Env(t, attack, len - attack);
            };
        }

        static Gen Fire(float len, float vol)
        {
            float lp = 0;
            return (t, i) =>
            {
                float n = Noise(i);
                float cut = 0.02f + 0.2f * Mathf.Sin(Mathf.Clamp01(t / len) * Mathf.PI);
                lp += (n - lp) * cut;
                float crackle = n > 0.97f ? n : 0f;
                return (lp * 2.4f + crackle * 0.6f) * Env(t, 0.02f, len - 0.02f) * vol;
            };
        }

        static Gen Bubbles(float len, int count, float baseHz, float vol)
        {
            return (t, i) =>
            {
                float s = 0;
                for (int k = 0; k < count; k++)
                {
                    float lt = t - k * (len / (count + 1));
                    if (lt < 0 || lt > 0.09f) continue;
                    s += Sin(lt * (baseHz + k * 140) * (1f + lt * 12f)) * Env(lt, 0.004f, 0.08f);
                }
                return s * vol;
            };
        }

        static Gen Sub(float f0, float f1, float len, float vol)
        {
            float lp = 0;
            return (t, i) =>
            {
                lp += (Noise(i) - lp) * 0.04f;
                return (Sin(Acc(5, Lerp(f0, f1, t / len))) * 0.8f + lp * 1.5f) * Env(t, 0.01f, len - 0.01f) * vol;
            };
        }

        static Gen Rumble(float len, float hz, float vol)
        {
            float lp = 0;
            return (t, i) =>
            {
                lp += (Noise(i) - lp) * 0.05f;
                float crumble = Noise(i) > 0.9f ? Noise(i) * 0.3f * (1 - t / len) : 0;
                return (lp * 2.5f + Sin(t * hz * (1 - t * 0.3f)) * 0.5f + crumble) * Env(t, 0.005f, len - 0.005f) * vol;
            };
        }

        static Gen Roar(float len)
        {
            float lp = 0;
            return (t, i) =>
            {
                lp += (Noise(i) - lp) * 0.08f;
                float growl = 0.6f + 0.4f * Mathf.Sin(t * 2f * Mathf.PI * 23f);
                return (Saw(Acc(6, Lerp(95, 60, t / len))) * 0.3f + lp * 1.2f) * growl * Env(t, 0.08f, len - 0.08f) * 0.7f;
            };
        }

        /// <summary>A sound whose pitch follows `hz(t)`: `g(t, phase)`.</summary>
        static Gen Phase(System.Func<float, float, float> g, System.Func<float, float> hz) => (t, i) => g(t, Acc(7, hz(t)));

        /// <summary>Quick notes one after another (arpeggios: buffs, level up, menus).</summary>
        static AudioClip Chain(float[] notes, float step, float ring, Wave w, float vol)
        {
            float len = step * notes.Length + ring;
            return Make(len, (t, i) =>
            {
                float s = 0;
                for (int k = 0; k < notes.Length; k++)
                {
                    float lt = t - k * step;
                    if (lt < 0) continue;
                    float ph = lt * notes[k];
                    float o = w == Wave.Square ? Sq(ph) * 0.4f : w == Wave.Triangle ? Tri(ph) * 0.8f : Sin(ph);
                    s += o * Env(lt, 0.004f, ring);
                }
                return s * vol;
            });
        }

        /// <summary>A brassy sting: rising notes ending in a held chord, with a drum hit (first blood, multikills, fanfares).</summary>
        static AudioClip Sting(float[] notes, float step, float hold, bool drum)
        {
            float len = step * notes.Length + hold;
            return Make(len, (t, i) =>
            {
                float s = 0;
                for (int k = 0; k < notes.Length; k++)
                {
                    float lt = t - k * step;
                    if (lt < 0) continue;
                    bool last = k == notes.Length - 1;
                    float env = last ? Env(lt, 0.01f, hold) : Env(lt, 0.005f, step * 1.6f);
                    s += (Saw(lt * notes[k]) * 0.35f + Sin(lt * notes[k]) * 0.5f + Sin(lt * notes[k] * 2f) * 0.15f) * env;
                    if (last) s += (Saw(lt * notes[k] * 0.75f) * 0.2f + Saw(lt * notes[k] * 0.5f) * 0.2f) * env;
                }
                float tEnd = t - step * (notes.Length - 1);
                if (drum && tEnd > 0) s += (Sin(tEnd * Lerp(140, 50, tEnd / 0.3f)) * 0.9f + Noise(i) * 0.3f) * Env(tEnd, 0.001f, 0.3f);
                return s * 0.16f;
            });
        }

        static AudioClip MakeArp(float[] notes, float step)
        {
            float len = step * notes.Length + 0.4f;
            return Make(len, (t, i) =>
            {
                float s = 0;
                for (int k = 0; k < notes.Length; k++)
                {
                    float lt = t - k * step;
                    if (lt < 0) continue;
                    s += (Sin(lt * notes[k]) * 0.6f + Sin(lt * notes[k] * 2) * 0.15f) * Env(lt, 0.005f, 0.45f);
                }
                return s * 0.3f;
            });
        }

        static AudioClip MakeCheer(float len)
        {
            float lp = 0;
            return Make(len, (t, i) =>
            {
                float n = Noise(i);
                lp += (n - lp) * 0.12f;          // muffled crowd roar
                float swell = Mathf.Sin(Mathf.Clamp01(t / len) * Mathf.PI);
                float clap = (Mathf.Repeat(t * 9.3f + Mathf.Sin(t * 3) * 0.2f, 1f) < 0.04f ? n * 0.4f : 0);
                return (lp * 1.8f + clap) * swell * 0.5f;
            });
        }

        // ---------------------------------------------------------------- music
        static AudioClip Loop(string name, float len, System.Func<float, int, float> g)
        {
            int n = (int)(len * Rate);
            var d = new float[n];
            for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(g(i / (float)Rate, i), -1, 1);
            var c = AudioClip.Create(name, n, 1, Rate, false);
            c.SetData(d, 0);
            return c;
        }

        /// <summary>Match: 112 bpm, four-chord pad, plucked bass, soft hats (the original loop).</summary>
        static AudioClip MakeMatchMusic()
        {
            float bpm = 112, beat = 60f / bpm, len = 4 * 4 * beat;
            float[][] chords = { new[] { 220f, 261.6f, 329.6f }, new[] { 174.6f, 220f, 261.6f }, new[] { 261.6f, 329.6f, 392f }, new[] { 196f, 246.9f, 293.7f } };
            float[] bass = { 110f, 87.3f, 130.8f, 98f };
            float lp = 0;
            return Loop("music_match", len, (t, i) =>
            {
                int bar = (int)(t / (4 * beat)) % 4;
                float inBar = t % (4 * beat), inBeat = t % beat, half = t % (beat * 0.5f);
                float s = 0;
                foreach (var f in chords[bar]) s += Sin(t * f) * 0.05f + Sin(t * f * 1.003f) * 0.04f;
                s *= 0.7f + 0.3f * Mathf.Sin(t * 0.8f);
                float bf = bass[bar];
                s += (Sin(t * bf) * 0.35f + Sq(t * bf) * 0.05f) * Mathf.Exp(-inBeat * 5f);
                float nz = Noise(i);
                lp += (nz - lp) * 0.6f;
                s += (nz - lp) * 0.08f * Mathf.Exp(-half * 40f);
                if (inBar % (2 * beat) > beat * 0.98f && inBar % (2 * beat) < beat * 1.2f) s += nz * 0.12f * Mathf.Exp(-(inBar % beat) * 18f);
                return s * 0.8f;
            });
        }

        /// <summary>Menus: 84 bpm, warm electric-piano chords (D - Bm - G - A), round bass, a quiet shaker.</summary>
        static AudioClip MakeMenuMusic()
        {
            float bpm = 84, beat = 60f / bpm, len = 4 * 4 * beat;
            float[][] chords = { new[] { 293.7f, 370f, 440f }, new[] { 246.9f, 293.7f, 370f }, new[] { 196f, 246.9f, 293.7f }, new[] { 220f, 277.2f, 329.6f } };
            float[] bass = { 73.4f, 61.7f, 49f, 55f };
            float lp = 0;
            return Loop("music_menu", len, (t, i) =>
            {
                int bar = (int)(t / (4 * beat)) % 4;
                float inBar = t % (4 * beat), inBeat = t % beat, eighth = t % (beat * 0.5f);
                float s = 0;
                // chord stabs on beats 1 and 3, held, with a slow tremolo (electric piano)
                float stab = inBar % (2 * beat);
                float env = Mathf.Exp(-stab * 1.6f);
                foreach (var f in chords[bar]) s += (Sin(t * f) * 0.6f + Sin(t * f * 2f) * 0.12f) * 0.07f * env * (0.85f + 0.15f * Mathf.Sin(t * 30f));
                s += Sin(t * bass[bar]) * 0.3f * Mathf.Exp(-inBeat * 2.2f) * (inBar < beat * 3.5f ? 1 : 0.4f);
                float nz = Noise(i); lp += (nz - lp) * 0.5f;
                s += (nz - lp) * 0.035f * Mathf.Exp(-eighth * 30f);
                return s * 0.8f;
            });
        }

        /// <summary>Draft: 120 bpm, tense minor plucked ostinato over a pulsing low note and a held pad.</summary>
        static AudioClip MakeDraftMusic()
        {
            float bpm = 120, beat = 60f / bpm, len = 4 * 4 * beat, step = beat * 0.25f;
            float[][] arps = { new[] { 220f, 261.6f, 329.6f, 261.6f }, new[] { 233.1f, 293.7f, 349.2f, 293.7f }, new[] { 220f, 261.6f, 329.6f, 392f }, new[] { 207.7f, 246.9f, 329.6f, 246.9f } };
            float[] low = { 55f, 58.3f, 55f, 51.9f };
            float lp = 0;
            return Loop("music_draft", len, (t, i) =>
            {
                int bar = (int)(t / (4 * beat)) % 4;
                int si = (int)(t / step); float inStep = t % step, inBeat = t % beat;
                float note = arps[bar][si % 4] * (si % 8 >= 4 ? 2f : 1f);
                float s = (Tri(t * note) * 0.6f + Sin(t * note * 2f) * 0.1f) * 0.09f * Mathf.Exp(-inStep * 14f);
                s += (Saw(t * low[bar]) * 0.12f + Sin(t * low[bar]) * 0.3f) * Mathf.Exp(-inBeat * 4f) * 0.6f;
                foreach (var f in arps[bar]) s += Sin(t * f * 0.5f) * 0.015f;
                float nz = Noise(i); lp += (nz - lp) * 0.7f;
                if (inBeat < 0.03f && ((int)(t / beat)) % 2 == 1) s += (nz - lp) * 0.12f * (1 - inBeat / 0.03f);
                return s * 0.85f;
            });
        }
    }
}
