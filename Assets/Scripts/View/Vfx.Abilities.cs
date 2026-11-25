using UnityEngine;

namespace ClutchLeague
{
    /// <summary>
    /// Ability effects, drawn from each ability's own AbLook (AbilityLooks): its two colours, its motif sprites and its
    /// layout (Flair). The sim event says what happened (a zone landing, a nova, a dash...), the look says what it
    /// looks like, so two abilities of the same kind still look nothing alike.
    /// </summary>
    public partial class Vfx
    {
        static AbLook LookOf(AbilityDef ab) => AbilityLooks.Of(ab);
        static Sprite MS(Motif m) => Motifs.Get(m);
        static bool MG(Motif m) => Motifs.Glows(m);
        /// <summary>Solid motifs are tinted a little lighter so their outline and details read.</summary>
        static Color Tint(Color c, Motif m) => MG(m) ? c : Color.Lerp(c, Color.white, 0.3f);
        static bool Lying(Motif m) => m == Motif.Arrow || m == Motif.Quill || m == Motif.Spear || m == Motif.Dagger || m == Motif.Bullet
                                   || m == Motif.Feather || m == Motif.Leaf || m == Motif.Hook || m == Motif.Vine;
        static bool IsUlt(SimEvent e) => e.x != null && e.x.champ != null && e.ab != null && e.x.champ.ult == e.ab;

        /// <summary>One motif particle.</summary>
        P Mo(Motif m, Color c, Vector3 at, float life, float size, float end = -1f, int order = 3065, bool hold = false)
        {
            var col = Tint(c, m);
            var p = Spawn(MS(m), at, life, A(col, 1f), A(col, 0f), Vector2.one * size, Vector2.one * (end < 0 ? size * 0.75f : end), MG(m), order);
            if (p != null) p.hold = hold;
            return p;
        }

        // ================================================================ LAYOUTS
        /// <summary>The look's layout at a spot. `pow` 1 = a skill, ~1.5 = an ultimate. `fu` = keep it on this unit.</summary>
        void DoFlair(AbLook L, Vector3 at, float r, float pow, Unit fu = null)
        {
            r = Mathf.Max(0.8f, r);
            float sz = 1.25f * L.scale;
            Color a = L.a, b = L.b;
            Vector3 up = Vector3.up * 0.7f;
            switch (L.f)
            {
                case Flair.Spiral:
                    for (int arm = 0; arm < 3; arm++)
                        for (int i = 0; i < 5 + (int)(pow * 2); i++)
                        {
                            float ang = arm * 120 + i * 28;
                            var p = Mo(i % 2 == 0 ? L.m : L.m2, i % 2 == 0 ? a : b, at + up, 0.6f, sz * 0.9f);
                            if (p == null) return;
                            p.vel = Quaternion.Euler(0, 0, ang) * Vector3.right * r * 2.6f; p.drag = 3f; p.spin = 520; p.delay = i * 0.035f;
                        }
                    Ring(at, 0.3f, r, A(b, 0.8f), 0.45f);
                    break;
                case Flair.Rain:
                    Ground(at, Disc, r * 2f, A(a, 0.16f), 0.9f);
                    for (int i = 0; i < 10 + (int)(pow * 6); i++)
                    {
                        var p0 = at + (Vector3)RandIn(r);
                        var p = Spawn(MS(L.m), p0 + new Vector3(-1.2f, 6f, 0), 0.4f, Tint(a, L.m), Tint(a, L.m), Vector2.one * sz, Vector2.one * sz, MG(L.m), 3080);
                        if (p == null) break;
                        p.mode = 1; p.from = p0 + new Vector3(-1.2f, 6f, 0); p.to = p0; p.faceVel = Lying(L.m); p.delay = Random.Range(0f, 0.5f);
                        if (i % 3 == 0) { var q = Mo(L.m2, b, p0, 0.4f, sz * 0.6f); if (q != null) { q.delay = p.delay + 0.38f; q.vel = (Vector3)RandIn(1.5f) + Vector3.up; } }
                    }
                    break;
                case Flair.Fountain:
                    for (int i = 0; i < 10 + (int)(pow * 5); i++)
                    {
                        var p = Mo(i % 3 == 2 ? L.m2 : L.m, i % 3 == 2 ? b : a, at + up * 0.5f, 0.95f, sz, sz * 0.6f);
                        if (p == null) break;
                        p.vel = new Vector3(Random.Range(-1f, 1f) * r * 1.4f, Random.Range(5f, 8.5f), 0); p.g = 14f; p.spin = Random.Range(-300, 300); p.delay = i * 0.02f;
                    }
                    Ring(at, 0.3f, r * 0.8f, A(a, 0.8f), 0.4f);
                    break;
                case Flair.Implode:
                    for (int i = 0; i < 10 + (int)(pow * 4); i++)
                    {
                        float ang = i * (360f / (10 + (int)(pow * 4)));
                        var rim = at + up + Quaternion.Euler(0, 0, ang) * Vector3.right * r * 1.1f;
                        var p = Mo(L.m, a, rim, 0.42f, sz, sz * 0.5f);
                        if (p == null) break;
                        p.mode = 1; p.from = rim; p.to = at + up; p.faceVel = Lying(L.m);
                    }
                    { var rr = Spawn(RingS, at, 0.45f, A(b, 0.9f), A(b, 0.2f), Vector2.one * r * 2.4f, Vector2.one * 0.4f); }
                    { var f = Mo(L.m2, b, at + up, 0.45f, sz * 1.6f, sz * 2.4f); if (f != null) f.delay = 0.38f; }
                    { var fl = Spawn(Glow, at + up, 0.3f, A(a, 0.9f), A(a, 0), Vector2.one * r, Vector2.one * r * 2f, true, 3070); if (fl != null) fl.delay = 0.38f; }
                    break;
                case Flair.Orbit:
                {
                    int n = pow > 1.2f ? 7 : 5;
                    float life = pow > 1.2f ? 2.6f : 1.6f;
                    for (int i = 0; i < n; i++)
                    {
                        var p = Mo(i % 2 == 0 ? L.m : L.m2, i % 2 == 0 ? a : b, at, life, sz * 0.8f, sz * 0.8f, 3066, true);
                        if (p == null) break;
                        p.mode = 3; p.fu = fu; p.from = at; p.ang = i * Mathf.PI * 2f / n; p.angVel = 4.5f; p.rad0 = 0.3f; p.rad1 = 1.2f; p.lift = 0.85f;
                        if (fu == null) { p.rad0 = r * 0.4f; p.rad1 = r; }
                    }
                    Ring(fu != null ? W(fu.pos) : at, 0.3f, 1.4f, A(a, 0.85f), 0.4f);
                    break;
                }
                case Flair.Pillars:
                {
                    int n = r > 2f ? 4 : 1;
                    for (int i = 0; i < n; i++)
                    {
                        var p0 = n == 1 ? at : at + (Vector3)RandIn(r * 0.8f);
                        var pl = Spawn(Pillar, p0 + Vector3.up * 2.2f, 0.75f, A(a, 0.95f), A(b, 0), new Vector2(1.6f, 4.5f), new Vector2(0.3f, 4.5f));
                        if (pl != null) pl.delay = i * 0.08f;
                        var m = Spawn(MS(L.m), p0 + Vector3.up * 4.5f, 0.45f, Tint(b, L.m), Tint(b, L.m), Vector2.one * sz * 1.2f, Vector2.one * sz * 1.2f, MG(L.m), 3080);
                        if (m != null) { m.mode = 1; m.from = p0 + Vector3.up * 4.5f; m.to = p0 + up; m.delay = i * 0.08f; }
                        var q = Mo(L.m2, b, p0 + up, 0.5f, sz * 0.6f); if (q != null) { q.delay = 0.4f + i * 0.08f; q.vel = Vector3.up * 2f; }
                    }
                    Flash(at + up, r * 2f, A(b, 0.5f), 0.45f);
                    break;
                }
                case Flair.Shockwave:
                    for (int i = 0; i < 3; i++) { var p = Spawn(RingS, at, 0.45f, A(i == 1 ? b : a, 0.95f), A(a, 0), Vector2.one * 0.5f, Vector2.one * r * 2.3f, true, 3055); if (p != null) p.delay = i * 0.09f; }
                    Ground(at, Crack, r * 1.1f, new Color(1, 1, 1, 0.6f), 1.8f);
                    for (int i = 0; i < 8 + (int)(pow * 4); i++) { var p = Mo(L.m2, b, at + up * 0.4f, 0.7f, sz * 0.7f); if (p == null) break; p.vel = (Vector3)(Random.insideUnitCircle.normalized * r * 2.6f) + Vector3.up * 3f; p.g = 9f; p.spin = 300; }
                    { var c = Mo(L.m, a, at + up, 0.5f, sz * 1.4f, sz * 2.2f); }
                    shake = Mathf.Max(shake, 0.3f * pow);
                    break;
                case Flair.Spikes:
                    for (int i = 0; i < 6 + (int)(r * 2.5f * pow); i++)
                    {
                        var p0 = at + (Vector3)(Random.insideUnitCircle * r);
                        var col = Tint(i % 3 == 0 ? b : a, L.m);
                        var p = Spawn(MS(L.m), p0 + Vector3.up * 0.3f, 1.2f, col, A(col, 0), new Vector2(sz, 0.15f), new Vector2(sz, sz * 1.7f), MG(L.m), 3020);
                        if (p == null) break;
                        p.rot = Lying(L.m) ? 90 : 0; p.delay = Random.Range(0f, 0.18f); p.hold = true;
                    }
                    for (int i = 0; i < 6; i++) { var q = Mo(L.m2, b, at + up * 0.3f, 0.6f, sz * 0.6f); if (q == null) break; q.vel = (Vector3)RandIn(r * 2f) + Vector3.up * 2f; q.g = 6f; }
                    Ring(at, 0.3f, r, A(a, 0.8f), 0.4f);
                    shake = Mathf.Max(shake, 0.25f * pow);
                    break;
                case Flair.Scatter:
                    for (int i = 0; i < 12 + (int)(pow * 4); i++)
                    {
                        var p = Mo(L.m, i % 2 == 0 ? a : b, at + up * 0.5f, 1.1f, sz * 0.9f, sz * 0.9f, 3060, true);
                        if (p == null) break;
                        p.vel = (Vector3)(Random.insideUnitCircle.normalized * r * Random.Range(2.5f, 4.5f)); p.drag = 6f; p.rot = Random.Range(0, 360f); p.spin = Random.Range(-200, 200);
                    }
                    { var c = Mo(L.m2, b, at + up, 0.4f, sz * 1.3f, sz * 2f); }
                    break;
                case Flair.Twin:
                    for (int ring = 0; ring < 2; ring++)
                    {
                        int n = ring == 0 ? 8 : 6;
                        for (int i = 0; i < n; i++)
                        {
                            var p = Mo(ring == 0 ? L.m : L.m2, ring == 0 ? a : b, at, 0.9f, sz * (ring == 0 ? 0.85f : 0.7f), -1, 3060, true);
                            if (p == null) break;
                            p.mode = 3; p.from = at; p.ang = i * Mathf.PI * 2f / n; p.angVel = ring == 0 ? 5f : -6.5f;
                            p.rad0 = p.rad1 = r * (ring == 0 ? 1f : 0.55f); p.lift = 0.2f;
                        }
                    }
                    Ground(at, Disc, r * 2f, A(a, 0.18f), 0.9f);
                    Flash(at + up, r * 1.6f, A(b, 0.6f), 0.3f);
                    break;
                case Flair.Bloom:
                    for (int layer = 0; layer < 3; layer++)
                        for (int i = 0; i < 8; i++)
                        {
                            float ang = i * 45 + layer * 22.5f;
                            var d = Quaternion.Euler(0, 0, ang) * Vector3.right;
                            var p = Mo(layer == 1 ? L.m2 : L.m, layer == 1 ? b : a, at + up * 0.4f, 1.0f, sz * (1.2f - layer * 0.2f), -1, 3060, true);
                            if (p == null) break;
                            p.vel = d * r * (1.2f + layer * 0.5f); p.drag = 3.5f; p.rot = ang - 90; p.delay = layer * 0.1f;
                        }
                    Flash(at + up, r * 2.2f, A(b, 0.55f), 0.45f);
                    Ring(at, 0.3f, r, A(a, 0.9f), 0.5f);
                    break;
                case Flair.Clouds:
                case Flair.Storm:
                    for (int i = 0; i < 6; i++)
                    {
                        var p0 = at + (Vector3)RandIn(r);
                        if (L.m == Motif.Bolt || L.f == Flair.Storm) Lightning(p0 + Vector3.up * 6f, p0, A(a, 1f), 0.25f, 0.4f);
                        var q = Mo(L.m, i % 2 == 0 ? a : b, p0 + up * 0.4f, 0.5f, sz); if (q != null) { q.vel = (Vector3)RandIn(2f) + Vector3.up * 2f; q.g = 4f; }
                        var s = Mo(L.m2, b, p0, 0.35f, sz * 0.6f); if (s != null) s.vel = (Vector3)RandIn(3f);
                    }
                    Flash(at, r * 2.6f, A(b, 0.5f), 0.2f);
                    Ring(at, 0.3f, r, A(a, 0.9f), 0.35f);
                    shake = Mathf.Max(shake, 0.4f);
                    break;
                case Flair.Meteor:
                    Flash(at + up, r * 2.6f, A(b, 0.9f), 0.45f);
                    for (int i = 0; i < 14 + (int)(pow * 6); i++) { var p = Mo(i % 2 == 0 ? L.m2 : L.m, i % 2 == 0 ? b : a, at + up * 0.4f, 0.85f, sz * 0.9f); if (p == null) break; p.vel = (Vector3)(Random.insideUnitCircle.normalized * r * Random.Range(2f, 4f)) + Vector3.up * 4f; p.g = 10f; p.spin = 300; }
                    Burst(at, Smoke, new Color(0.3f, 0.25f, 0.22f, 0.7f), 10, r * 1.6f, 1.5f, 1.2f, -0.6f, false);
                    Ring(at, 0.5f, r * 1.3f, A(b, 1f), 0.5f);
                    Ring(at, 0.4f, r * 0.9f, A(a, 0.9f), 0.4f);
                    Ground(at, Crack, r * 1.3f, new Color(1, 1, 1, 0.7f), 3f);
                    shake = Mathf.Max(shake, 0.7f);
                    break;
                case Flair.Vortex:
                    Ground(at, Disc, r * 2.1f, new Color(a.r * 0.3f, a.g * 0.3f, a.b * 0.3f, 0.45f), 1.1f);
                    for (int i = 0; i < 12 + (int)(pow * 4); i++)
                    {
                        var p = Mo(i % 3 == 0 ? L.m2 : L.m, i % 3 == 0 ? b : a, at, 1.0f, sz * 0.85f, sz * 0.3f);
                        if (p == null) break;
                        p.mode = 3; p.from = at; p.ang = Random.Range(0, Mathf.PI * 2f); p.angVel = 7f; p.rad0 = r * Random.Range(0.8f, 1.1f); p.rad1 = 0.15f; p.lift = 0.3f; p.delay = i * 0.03f;
                    }
                    break;
                case Flair.Crown:
                {
                    int n = Mathf.Clamp((int)(r * 3f), 6, 10);
                    for (int i = 0; i < n; i++)
                    {
                        var p0 = at + Quaternion.Euler(0, 0, i * 360f / n) * new Vector3(r * 0.85f, 0, 0);
                        p0.y = at.y + (p0.y - at.y) * 0.55f;
                        var col = Tint(i % 2 == 0 ? a : b, L.m);
                        var p = Spawn(MS(L.m), p0 + Vector3.up * 0.4f, pow > 1.2f ? 2f : 1.3f, col, A(col, 0), new Vector2(sz * 1.1f, 0.1f), new Vector2(sz * 1.1f, sz * 1.3f), MG(L.m), 3030);
                        if (p == null) break;
                        p.rot = Lying(L.m) ? 90 : 0; p.delay = i * 0.04f; p.hold = true;
                    }
                    for (int i = 0; i < 6; i++) { var q = Mo(L.m2, b, at + up, 0.7f, sz * 0.6f); if (q == null) break; q.vel = Vector3.up * Random.Range(1.5f, 3f) + (Vector3)RandIn(0.8f); }
                    Ring(at, r * 0.4f, r, A(a, 0.7f), 0.5f);
                    break;
                }
                case Flair.Wave:
                    for (int wave = 0; wave < 2; wave++)
                        for (int i = 0; i < 12; i++)
                        {
                            float ang = i * 30 + wave * 15;
                            var d = Quaternion.Euler(0, 0, ang) * Vector3.right;
                            var p = Mo(wave == 0 ? L.m : L.m2, wave == 0 ? a : b, at + up * 0.3f + d * 0.3f, 0.55f, sz * 0.85f);
                            if (p == null) break;
                            p.vel = d * r * 2.6f; p.drag = 1.5f; p.delay = wave * 0.14f; p.rot = ang;
                        }
                    for (int i = 0; i < 2; i++) { var p = Spawn(RingS, at, 0.5f, A(a, 0.9f), A(b, 0), Vector2.one * 0.6f, Vector2.one * r * 2.3f); if (p != null) p.delay = i * 0.14f; }
                    shake = Mathf.Max(shake, 0.2f * pow);
                    break;
                default:   // Burst (and Streak used as an area)
                    for (int i = 0; i < 8 + (int)(pow * 4); i++)
                    {
                        var p = Mo(L.m, a, at + up, 0.55f, sz, sz * 0.5f);
                        if (p == null) break;
                        p.vel = (Vector3)(Random.insideUnitCircle.normalized * r * Random.Range(1.8f, 3.2f)); p.drag = 2.5f; p.spin = Random.Range(-360, 360); p.rot = Random.Range(0, 360f);
                    }
                    for (int i = 0; i < 6; i++) { var q = Mo(L.m2, b, at + up, 0.45f, sz * 0.55f); if (q == null) break; q.vel = (Vector3)(Random.insideUnitCircle.normalized * r * 3.5f); q.drag = 2.5f; }
                    Ring(at, 0.3f, r, A(a, 0.9f), 0.35f);
                    Flash(at + up, r * 1.5f, A(b, 0.7f), 0.25f);
                    break;
            }
        }

        // ================================================================ EVENT HANDLERS
        /// <summary>
        /// Every cast: a small tell at the caster in the ability's colours (its motif rising off them) so you can see
        /// WHO did something; ultimates get a big flash. Self buffs, stasis and executes are drawn here as well.
        /// </summary>
        public void OnCast(SimEvent e)
        {
            if (e.x == null || e.ab == null) return;
            var L = LookOf(e.ab);
            bool ult = e.v > 0;
            Vector3 feet = W(e.a), at = feet + Vector3.up * 0.9f;
            Ring(feet, 0.3f, ult ? 2.2f : 1.1f, A(L.a, 0.9f), 0.35f);
            for (int i = 0; i < (ult ? 5 : 3); i++)
            {
                var p = Mo(L.m, i % 2 == 0 ? L.a : L.b, at + (Vector3)RandIn(0.4f), 0.6f, (ult ? 1.1f : 0.8f) * L.scale, 0.4f);
                if (p == null) break;
                p.vel = new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(1.6f, 2.6f), 0); p.delay = i * 0.04f;
            }
            if (ult) { Flash(at, 3f, A(L.a, 0.85f), 0.35f); shake = Mathf.Max(shake, 0.25f); }
            switch (e.ab.kind)
            {
                case AbKind.Buff:
                    DoFlair(L, feet, 1.4f, ult ? 1.5f : 1f, e.x);
                    break;
                case AbKind.Stasis:
                {
                    var p = Mo(L.m, L.a, at, Mathf.Max(0.8f, e.ab.duration), 2.6f * L.scale, 2.6f * L.scale, 3090, true);
                    DoFlair(L, feet, 1.3f, 1f, e.x);
                    break;
                }
                case AbKind.Execute:
                    if (e.y == null) break;
                    {
                        Vector3 t = W(e.y.pos) + Vector3.up * 0.9f;
                        if (e.ab.range > 5f)
                        {
                            Streak(at, t, Beam, A(Color.white, 1f), 0.5f, 0.3f);
                            Streak(at, t, Beam, A(L.a, 0.85f), 1.2f, 0.22f);
                            for (int i = 1; i < 6; i++) { var q = Mo(L.m, L.b, Vector3.Lerp(at, t, i / 6f), 0.3f, 0.9f * L.scale); if (q != null) q.rot = Mathf.Atan2(t.y - at.y, t.x - at.x) * Mathf.Rad2Deg; }
                        }
                        var big = Mo(L.m, L.a, t, 0.55f, 0.8f * L.scale, 3f * L.scale, 3090, true);
                        DoFlair(L, W(e.y.pos), 1.3f, 1.3f);
                        shake = Mathf.Max(shake, 0.35f);
                    }
                    break;
            }
        }

        /// <summary>A zone is on its way: where it lands is marked on the ground at once, then it comes in its own way.</summary>
        public void OnZone(SimEvent e)
        {
            var L = LookOf(e.ab);
            var at = W(e.a);
            float r = e.r, t = Mathf.Max(0.2f, e.v);
            if (e.crit)
            {
                // a trap: its motif in a slowly turning ring on the ground for as long as it is armed
                Ground(at, Disc, r * 1.8f, A(L.a, 0.14f), t);
                Ground(at, Rune, r * 2f, A(L.a, 0.4f), t, 30f);
                var m = Spawn(MS(L.m), at + Vector3.up * 0.15f, t, A(Tint(L.a, L.m), 0.75f), A(Tint(L.a, L.m), 0.4f), Vector2.one * 1.1f * L.scale, Vector2.one * 1.1f * L.scale, MG(L.m), 9);
                return;
            }
            // telegraph: a disc and a ring closing in, both as long as the delay
            Ground(at, Disc, r * 2f, A(L.a, 0.18f), t + 0.1f);
            Spawn(RingS, at, t, A(L.a, 0.35f), A(L.b, 0.9f), Vector2.one * r * 2.6f, Vector2.one * r * 2f, true, 12);
            var from = W(e.b) + Vector3.up * 1.1f;
            float sz = 1.4f * L.scale;
            switch (L.f)
            {
                case Flair.Meteor:
                    Fall(at, MS(L.m), 9f, t, Tint(L.a, L.m), 2.6f * L.scale, MG(L.m), -70f);
                    Fall(at, Glow, 9f, t, A(L.b, 0.9f), 3.4f * L.scale, true, -70f);
                    break;
                case Flair.Rain:
                    for (int i = 0; i < 16; i++) Fall(at + (Vector3)RandIn(r), MS(L.m), 5f, 0.35f, Tint(i % 3 == 0 ? L.b : L.a, L.m), sz, MG(L.m), -80f + Random.Range(-8, 8), Random.Range(0, Mathf.Max(0.05f, t - 0.3f)));
                    break;
                case Flair.Clouds:
                case Flair.Storm:
                    for (int i = 0; i < 5; i++)
                    {
                        var c = Color.Lerp(new Color(0.3f, 0.32f, 0.4f), L.a, 0.35f);
                        var p = Spawn(Cloud, at + (Vector3)RandIn(r * 0.6f) + Vector3.up * 2.6f, t + 0.6f, A(c, 0.95f), A(c, 0.2f), Vector2.one * 2.6f, Vector2.one * 3f, false, 3090);
                    }
                    for (int i = 0; i < 6; i++) Fall(at + (Vector3)RandIn(r), MS(L.m2), 2.4f, 0.4f, Tint(L.b, L.m2), sz * 0.6f, MG(L.m2), -90f, Random.Range(0, Mathf.Max(0.05f, t - 0.35f)));
                    break;
                default:
                {
                    var p = Spawn(MS(L.m), from, t, Tint(L.a, L.m), Tint(L.a, L.m), Vector2.one * sz, Vector2.one * sz, MG(L.m), 3080);
                    if (p != null) { p.mode = 1; p.from = from; p.to = at; p.arc = 2f; p.faceVel = Lying(L.m); p.spin = Lying(L.m) ? 0 : 400; }
                    var g = Spawn(Glow, from, t, A(L.b, 0.8f), A(L.b, 0.8f), Vector2.one * sz * 1.2f, Vector2.one * sz * 1.2f, true, 3079);
                    if (g != null) { g.mode = 1; g.from = from; g.to = at; g.arc = 2f; }
                    break;
                }
            }
        }

        /// <summary>A zone lands (or a trap goes off).</summary>
        public void OnDetonate(SimEvent e)
        {
            var L = LookOf(e.ab);
            var at = W(e.a);
            float pow = IsUlt(e) ? 1.5f : 1f;
            if (L.f == Flair.Rain)
            {
                // the volley already fell: a splash of the second motif where it lands
                for (int i = 0; i < 10; i++) { var q = Mo(L.m2, L.b, at + (Vector3)RandIn(e.r) + Vector3.up * 0.3f, 0.6f, 0.9f * L.scale); if (q == null) break; q.vel = (Vector3)RandIn(2f) + Vector3.up * 2f; q.g = 6f; }
                Ring(at, 0.3f, e.r, A(L.a, 0.85f), 0.4f);
                return;
            }
            DoFlair(L, at, e.r, pow);
        }

        /// <summary>Self-centred bursts: novas, leap landings, team heals / shields / hastes.</summary>
        public void OnNova(SimEvent e)
        {
            var L = LookOf(e.ab);
            DoFlair(L, W(e.a), e.r, IsUlt(e) ? 1.5f : 1f, L.f == Flair.Orbit ? e.x : null);
        }

        /// <summary>A wedge in front of the caster: a fan of the motif, plus a sweep in the ability's colours.</summary>
        public void OnCone(SimEvent e)
        {
            var L = LookOf(e.ab);
            Vector3 from = W(e.a) + Vector3.up * 0.7f, to = W(e.b) + Vector3.up * 0.7f;
            Vector3 dir = (to - from); float len = dir.magnitude; if (len < 0.01f) return; dir /= len;
            float baseAng = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, arc = e.v;
            int n = L.f == Flair.Scatter ? 14 : 10;
            for (int i = 0; i < n; i++)
            {
                float ang = baseAng + Mathf.Lerp(-arc, arc, i / (float)(n - 1)) + Random.Range(-4f, 4f);
                var v = Quaternion.Euler(0, 0, ang) * Vector3.right;
                bool second = i % 3 == 1;
                var p = Mo(second ? L.m2 : L.m, second ? L.b : L.a, from, L.f == Flair.Scatter ? 0.8f : 0.38f, 1.1f * L.scale, -1, 3060, L.f == Flair.Scatter);
                if (p == null) break;
                p.vel = v * len * (L.f == Flair.Scatter ? Random.Range(2f, 3.6f) : 3.2f); p.drag = L.f == Flair.Scatter ? 5f : 3f;
                p.rot = ang; p.faceVel = Lying(second ? L.m2 : L.m);
                if (L.f == Flair.Wave) p.delay = (i % 2) * 0.08f;
            }
            var s = Spawn(SlashS, from + dir * len * 0.45f, 0.28f, A(Color.Lerp(L.b, L.a, 0.5f), 0.85f), A(L.a, 0), new Vector2(len * 1.2f, len * 1.6f * Mathf.Sin(Mathf.Min(80f, arc) * Mathf.Deg2Rad) + 0.6f), new Vector2(len * 1.4f, len * 1.8f));
            if (s != null) s.rot = baseAng;
            shake = Mathf.Max(shake, 0.2f);
        }

        /// <summary>An instant line (or a strike from the sky, for global ultimates).</summary>
        public void OnBeam(SimEvent e)
        {
            var L = LookOf(e.ab);
            Vector3 b = W(e.b) + Vector3.up * 0.85f;
            if (e.crit)
            {
                var pl = Spawn(Pillar, W(e.b) + Vector3.up * 2.4f, 0.6f, A(L.a, 1f), A(L.b, 0), new Vector2(1.8f, 5f), new Vector2(0.4f, 5f));
                if (L.m == Motif.Bolt) Lightning(b + Vector3.up * 6f, b, A(L.b, 1f), 0.3f, 0.45f);
                var m = Spawn(MS(L.m), b + Vector3.up * 5f, 0.35f, Tint(L.b, L.m), Tint(L.b, L.m), Vector2.one * 1.8f * L.scale, Vector2.one * 1.8f * L.scale, MG(L.m), 3085);
                if (m != null) { m.mode = 1; m.from = b + Vector3.up * 5f; m.to = b; }
                DoFlair(new AbLook { a = L.a, b = L.b, m = L.m2, m2 = L.m, f = Flair.Burst, scale = L.scale * 0.8f }, W(e.b), 1.2f, 1f);
                shake = Mathf.Max(shake, 0.4f);
                return;
            }
            Vector3 a = W(e.a) + Vector3.up * 0.85f;
            float w = Mathf.Max(0.4f, e.r * 2f) * Mathf.Max(1f, L.scale * 0.9f);
            Streak(a, b, Beam, A(Color.white, 1f), w * 0.5f, 0.32f);
            Streak(a, b, Beam, A(L.b, 0.9f), w * 1.2f, 0.28f);
            Streak(a, b, Beam, A(L.a, 0.6f), w * 2.2f, 0.22f);
            if (L.m == Motif.Bolt) Lightning(a, b, L.b, 0.25f, 0.4f);
            float len = (b - a).magnitude, ang = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
            int n = Mathf.Clamp((int)(len / 1.1f), 3, 12);
            for (int i = 1; i <= n; i++)
            {
                var p = Mo(L.m, i % 2 == 0 ? L.a : L.b, Vector3.Lerp(a, b, i / (float)n), 0.4f, 1f * L.scale);
                if (p == null) break;
                p.rot = Lying(L.m) ? ang : Random.Range(0, 360f); p.vel = (Vector3)RandIn(1.2f); p.delay = i * 0.015f;
            }
            Flash(b, 2.2f, A(L.a, 0.9f), 0.3f);
            for (int i = 0; i < 6; i++) { var q = Mo(L.m2, L.b, b, 0.4f, 0.7f * L.scale); if (q == null) break; q.vel = (Vector3)RandIn(4f); q.drag = 2f; }
            shake = Mathf.Max(shake, 0.2f);
        }

        /// <summary>One jump of a chain.</summary>
        public void OnChain(SimEvent e)
        {
            var L = LookOf(e.ab);
            Vector3 a = W(e.a) + Vector3.up * 0.85f, b = W(e.b) + Vector3.up * 0.85f;
            if (L.m == Motif.Bolt || L.m2 == Motif.Bolt) Lightning(a, b, A(L.a, 1f), 0.3f, 0.35f);
            else { Streak(a, b, Beam, A(L.b, 0.95f), 0.35f, 0.3f); Streak(a, b, Beam, A(L.a, 0.6f), 0.9f, 0.25f); }
            var travel = Spawn(MS(L.m), a, 0.14f, Tint(L.a, L.m), Tint(L.a, L.m), Vector2.one * 1.1f * L.scale, Vector2.one * 1.1f * L.scale, MG(L.m), 3080);
            if (travel != null) { travel.mode = 1; travel.from = a; travel.to = b; travel.faceVel = Lying(L.m); }
            for (int i = 0; i < 5; i++) { var q = Mo(i < 2 ? L.m : L.m2, i < 2 ? L.a : L.b, b, 0.4f, 0.8f * L.scale); if (q == null) break; q.vel = (Vector3)RandIn(3.5f); q.drag = 2f; q.delay = 0.12f; }
            Ring(W(e.b), 0.2f, 1.1f, A(L.a, 0.9f), 0.25f);
        }

        /// <summary>A lingering field ticking.</summary>
        public void OnPulse(SimEvent e)
        {
            var L = LookOf(e.ab);
            var at = W(e.a); float r = e.r;
            Ground(at, Disc, r * 2f, A(L.a, 0.16f), 0.55f);
            Ring(at, r * 0.6f, r, A(L.b, 0.45f), 0.5f, 1f, 12);
            for (int i = 0; i < 3; i++)
            {
                var p = Mo(i == 0 ? L.m2 : L.m, i == 0 ? L.b : L.a, at + (Vector3)RandIn(r * 0.8f), 0.7f, 0.7f * L.scale, 0.3f, 3065);
                if (p == null) break;
                p.vel = new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.8f, 1.5f), 0); p.delay = Random.Range(0f, 0.2f);
            }
        }

        /// <summary>A skillshot or hook lands.</summary>
        public void OnShotHit(SimEvent e)
        {
            var L = LookOf(e.ab);
            var feet = W(e.a);
            switch (L.f)
            {
                case Flair.Spikes:
                case Flair.Pillars:
                case Flair.Shockwave:
                case Flair.Implode:
                case Flair.Twin:
                case Flair.Scatter:
                    DoFlair(L, feet, 0.9f, 0.8f);
                    break;
                default:
                    DoFlair(new AbLook { a = L.a, b = L.b, m = L.m, m2 = L.m2, f = Flair.Burst, scale = L.scale * 0.85f }, feet, 0.9f, 0.7f);
                    break;
            }
        }

        public void OnHeal(SimEvent e)
        {
            if (e.y == null) return;
            var at = W(e.y.pos);
            if (e.ab == null) { Rise(at + Vector3.up * 0.6f, Plus, new Color(0.5f, 1f, 0.6f, 0.9f), 2, 0.4f, 1.5f, 0.6f, 0.6f); return; }  // lifesteal etc.
            var L = LookOf(e.ab);
            if (L.f == Flair.Pillars) { var pl = Spawn(Pillar, at + Vector3.up * 2.2f, 0.7f, A(L.b, 0.9f), A(L.b, 0), new Vector2(1.4f, 4.5f), new Vector2(0.3f, 4.5f)); }
            for (int i = 0; i < 5; i++)
            {
                var p = Mo(i % 2 == 0 ? L.m : L.m2, i % 2 == 0 ? L.a : L.b, at + Vector3.up * 0.4f + (Vector3)RandIn(0.5f), 0.85f, 0.8f * L.scale, 0.4f);
                if (p == null) break;
                p.vel = new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(1.2f, 2f), 0); p.delay = Random.Range(0f, 0.2f);
            }
            Rise(at + Vector3.up * 0.4f, Plus, A(Color.Lerp(L.b, new Color(0.6f, 1f, 0.6f), 0.4f), 0.9f), 2, 0.4f, 1.6f, 0.5f, 0.7f);
            Ring(at, 0.3f, 0.9f, A(L.a, 0.9f), 0.4f);
        }

        public void OnShield(SimEvent e)
        {
            if (e.y == null) return;
            var L = LookOf(e.ab);
            var at = W(e.y.pos) + Vector3.up * 0.85f;
            Spawn(Disc, at, 0.6f, A(L.b, 0.45f), A(L.b, 0), Vector2.one * 1.2f, Vector2.one * 2.4f);
            Spawn(RingS, at, 0.6f, A(L.a, 1f), A(L.a, 0), Vector2.one * 1.8f, Vector2.one * 2.6f);
            for (int i = 0; i < 4; i++)
            {
                var p = Mo(i % 2 == 0 ? L.m : L.m2, i % 2 == 0 ? L.a : L.b, at, 1.3f, 0.75f * L.scale, 0.75f * L.scale, 3066, true);
                if (p == null) break;
                p.mode = 3; p.fu = e.y; p.ang = i * Mathf.PI * 0.5f; p.angVel = 3.5f; p.rad0 = p.rad1 = 0.95f; p.lift = 0.85f;
            }
        }

        public void OnDash(SimEvent e)
        {
            if (e.x == null) return;
            var a = W(e.a) + Vector3.up * 0.7f; var b = W(e.b) + Vector3.up * 0.7f;
            if (e.ab == null) { Streak(a, b, Rope, Color.white, 0.6f, 0.25f, false); Burst(a, Drop, Color.white, 6, 3f, 0.7f, 0.4f, 4f, false); return; }   // pulled by a hook
            var L = LookOf(e.ab);
            bool leap = e.ab.kind == AbKind.Leap, tumble = e.ab.kind == AbKind.Tumble;
            if (!leap)
            {
                Streak(a, b, Beam, A(L.b, 0.85f), tumble ? 0.6f : 1.1f, 0.3f);
                Streak(a, b, Beam, A(L.a, 0.55f), tumble ? 1f : 2f, 0.22f);
            }
            float ang = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
            for (int i = 0; i < 7; i++)
            {
                float k = i / 6f;
                var pos = Vector3.Lerp(a, b, k) + (leap ? Vector3.up * Mathf.Sin(k * Mathf.PI) * 1.6f : Vector3.zero);
                var p = Mo(i % 2 == 0 ? L.m2 : L.m, i % 2 == 0 ? L.b : L.a, pos, 0.55f, 0.85f * L.scale, 0.3f, 3060);
                if (p == null) break;
                p.vel = (Vector3)RandIn(1.2f); p.rot = Lying(i % 2 == 0 ? L.m2 : L.m) ? ang : Random.Range(0, 360f); p.spin = Lying(i % 2 == 0 ? L.m2 : L.m) ? 0 : 200; p.delay = k * 0.15f; p.g = 1f;
            }
            if (!tumble && !leap)
            {
                // the hit at the end of the charge
                var hit = Mo(L.m, L.a, b, 0.4f, 1.1f * L.scale, 2.2f * L.scale, 3085, true);
                if (hit != null) { hit.delay = 0.12f; hit.rot = Lying(L.m) ? ang : 0; }
                for (int i = 0; i < 5; i++) { var q = Mo(L.m2, L.b, b, 0.4f, 0.7f * L.scale); if (q == null) break; q.vel = (Vector3)RandIn(4f); q.drag = 2.5f; q.delay = 0.12f; }
                Ring(W(e.b), 0.3f, 1.4f, A(L.a, 0.9f), 0.3f);
                if (L.f == Flair.Shockwave) { var rr = Spawn(RingS, W(e.b), 0.4f, A(L.b, 0.9f), A(L.a, 0), Vector2.one * 0.5f, Vector2.one * 4.5f); if (rr != null) rr.delay = 0.12f; Ground(W(e.b), Crack, 2f, new Color(1, 1, 1, 0.55f), 1.4f); shake = Mathf.Max(shake, 0.3f); }
            }
        }

        public void OnBlink(SimEvent e)
        {
            var ab = e.ab ?? (e.x != null ? e.x.lastAb : null);
            var L = LookOf(ab);
            var dark = new Color(L.a.r * 0.35f, L.a.g * 0.3f, L.a.b * 0.4f, 0.85f);
            Burst(W(e.a) + Vector3.up * 0.7f, Smoke, dark, 8, 2.5f, 1f, 0.6f, 0, false);
            Burst(W(e.b) + Vector3.up * 0.7f, Smoke, dark, 6, 2f, 0.9f, 0.5f, 0, false);
            for (int i = 0; i < 4; i++) { var q = Mo(L.m2, L.b, W(e.a) + Vector3.up * 0.8f, 0.5f, 0.8f * L.scale); if (q == null) break; q.vel = (Vector3)RandIn(2.5f); q.drag = 2f; }
            var t = W(e.b) + Vector3.up * 0.8f;
            Flash(t, 1.8f, A(L.a, 0.85f), 0.25f);
            var m = Mo(L.m, L.a, t, 0.4f, 1f * L.scale, 2.4f * L.scale, 3085, true);
            var s = Spawn(SlashS, t, 0.25f, A(L.b, 1f), A(L.a, 0), Vector2.one * 1.6f, Vector2.one * 2f);
            if (s != null) s.rot = -30;
        }

        // ================================================================ PROJECTILES
        Sprite AbilityProj(AbilityDef ab, out Color col, out float size, out bool add)
        {
            var L = LookOf(ab);
            col = Tint(L.a, L.m); size = 1.5f * L.scale; add = MG(L.m);
            return MS(L.m);
        }

        void AbilityTrail(AbilityDef ab, Vector3 pos)
        {
            var L = LookOf(ab);
            bool glow = MG(L.m2);
            var col = Tint(L.b, L.m2);
            var p = Spawn(MS(L.m2), pos + (Vector3)RandIn(0.12f), 0.35f, A(col, glow ? 0.8f : 0.9f), A(col, 0), Vector2.one * 0.6f * L.scale, Vector2.one * 0.2f, glow, 3040);
            if (p != null) p.spin = 200;
            var g = Spawn(Glow, pos, 0.25f, A(L.a, 0.5f), A(L.a, 0), Vector2.one * 0.8f, Vector2.one * 0.3f, true, 3039);
        }
    }
}
