using UnityEngine;

namespace ClutchLeague
{
    /// <summary>
    /// A paper-doll champion: legs, body, head, arms, weapon (and cape / tail / off-hand), animated from the sim each
    /// frame: walk cycle, idle breathing, weapon-specific attacks (swing, thrust, bow draw, gun recoil, staff cast),
    /// spell casts, stun wobble, dash lean, recall, hit tint, death fall.
    /// </summary>
    public class ChampRig
    {
        public Transform root;
        Transform body, head, legB, legF, armB, armF, weapon, offhand, cape, tail;
        SpriteRenderer glow;
        SpriteRenderer[] parts;
        ChampSprites S;
        Look L;
        enum Style { Swing, Thrust, Bow, Gun, Cast, Punch }
        Style style;

        float phase, atkT = 99, atkDur = 0.3f, castT = 99, lastAtk = -99, deathT = -1, face = 1, lean;
        float armFAngle, armBAngle;
        Color tint = Color.white;
        float alpha = 1f;
        public const float Scale = 0.86f;
        public float Height => 2.05f * Scale * L.size;

        public void Build(Transform parent, ChampDef c) => Build(parent, ChampArt.Get(c));

        public void Build(Transform parent, ChampSprites sprites)
        {
            S = sprites;
            L = S.look;
            root = new GameObject("Rig").transform;
            root.SetParent(parent, false);
            root.localScale = Vector3.one * Scale * L.size;
            switch (L.weapon)
            {
                case Weapon.Bow: style = Style.Bow; break;
                case Weapon.Crossbow: case Weapon.Rifle: case Weapon.FlareGun: style = Style.Gun; break;
                case Weapon.Staff: case Weapon.Orb: case Weapon.Lantern: case Weapon.Fan: style = Style.Cast; break;
                case Weapon.Spear: case Weapon.Dagger: case Weapon.Claws: style = Style.Thrust; break;
                case Weapon.Fists: case Weapon.None: style = Style.Punch; break;
                default: style = Style.Swing; break;
            }
            int o = 0;
            tail = Part(S.tail, root, S.tailAt, o++);
            cape = Part(S.cape, root, S.neck, o++);
            armB = Part(S.armBack, root, S.shoulderB, o + 1);
            if (S.offhand != null) offhand = Part(S.offhand, armB, S.hand, L.offhand == Weapon.Shield ? 9 : o + 2);   // shields show in front of the body
            o += 3;
            legB = Part(S.legBack, root, S.hipB, o++);
            body = Part(S.body, root, S.bodyAt, o++);
            legF = Part(S.legFront, root, S.hipF, o++);
            head = Part(S.head, body, S.neck - S.bodyAt, o++);
            // arms hang from the body so they follow its bob and lean
            armB.SetParent(body, true);
            armF = Part(S.armFront, body, S.shoulderF - S.bodyAt, o + 1);
            if (S.weapon != null)
            {
                weapon = Part(S.weapon, armF, S.hand, style == Style.Bow || style == Style.Gun ? o + 2 : o);
                if (S.glowTip != Vector2.zero || style == Style.Cast)
                {
                    glow = new GameObject("glow").AddComponent<SpriteRenderer>();
                    glow.transform.SetParent(weapon, false);
                    glow.transform.localPosition = S.glowTip;
                    glow.sprite = U.Soft;
                    glow.sortingOrder = o + 3;
                    glow.color = new Color(L.glow.r, L.glow.g, L.glow.b, 0.4f);
                    glow.transform.localScale = Vector3.one * 0.55f;
                }
            }
            parts = root.GetComponentsInChildren<SpriteRenderer>(true);
        }

        Transform Part(Sprite sp, Transform parent, Vector2 at, int order)
        {
            if (sp == null) return null;
            var go = new GameObject(sp.texture.width + "p");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = order;
            return go.transform;
        }

        static float Ease(float a, float b, float t) => Mathf.Lerp(a, b, t * t * (3 - 2 * t));

        public void ResetDeath()
        {
            deathT = -1;
            root.localRotation = Quaternion.identity;
            root.localPosition = Vector3.zero;
            alpha = 1;
        }

        public bool DeathDone => deathT > 1.0f;

        /// <summary>Pose the rig for this frame. facingX: which way the champion faces on screen.</summary>
        public void Animate(Unit u, float dt, float facingX, float hitFlash)
        {
            float t = Time.time;
            if (Mathf.Abs(facingX) > 0.15f) face = facingX > 0 ? 1 : -1;
            float s = Scale * L.size;
            root.localScale = new Vector3(s * face, s, s);

            // ---- death: fall back and fade
            if (!u.alive)
            {
                if (deathT < 0) deathT = 0;
                deathT += dt;
                float k = Mathf.Clamp01(deathT / 0.45f);
                root.localRotation = Quaternion.Euler(0, 0, Ease(0, 85f, k) * face);
                root.localPosition = new Vector3(-0.3f * face * k, 0.15f * Mathf.Sin(k * Mathf.PI), 0);
                alpha = 1f - Mathf.Clamp01((deathT - 0.5f) / 0.5f);
                Apply();
                return;
            }
            if (deathT >= 0) ResetDeath();

            // ---- triggers
            if (u.lastAttackTime != lastAtk)
            {
                lastAtk = u.lastAttackTime;
                atkT = 0;
                atkDur = Mathf.Clamp(u.AttackInterval * 0.75f, 0.2f, 0.42f);
            }
            if (u.castFlash > 0.3f && castT > 0.5f) castT = 0;
            atkT += dt; castT += dt;

            float speed = u.vel.magnitude;
            bool moving = speed > 0.4f && u.dashT <= 0;
            phase += dt * speed * 3.3f;
            float sw = moving ? Mathf.Sin(phase) : 0;

            // ---- legs and body
            float legA = moving ? 32f * sw : 0;
            float bob = moving ? Mathf.Abs(Mathf.Sin(phase)) * 0.06f : Mathf.Sin(t * 2.2f) * 0.012f;
            float targetLean = moving ? -7f : 0f;
            if (u.dashT > 0) targetLean = -24f;
            if (u.recallT > 0) targetLean = 0;
            lean = Mathf.Lerp(lean, targetLean, 1f - Mathf.Exp(-dt * 10f));
            float bodyScaleY = 1f + (moving ? 0 : Mathf.Sin(t * 2.2f) * 0.015f);

            float armF0 = moving ? -legA * 0.55f - 8f : -10f + Mathf.Sin(t * 2f + 1f) * 3f;
            float armB0 = moving ? legA * 0.7f : 6f + Mathf.Sin(t * 2f) * 3f;
            float aF = armF0, aB = armB0;
            Vector2 armFOff = Vector2.zero, armBOff = Vector2.zero;
            float glowA = style == Style.Cast ? 0.35f + 0.1f * Mathf.Sin(t * 3f) : 0f;
            float headA = Mathf.Sin(t * 1.6f) * 2.5f;

            // ---- attack
            if (atkT < atkDur)
            {
                float k = atkT / atkDur;
                switch (style)
                {
                    case Style.Swing:
                        if (k < 0.38f) aF = Ease(armF0, 155f, k / 0.38f);
                        else if (k < 0.62f) aF = Ease(155f, -45f, (k - 0.38f) / 0.24f);
                        else aF = Ease(-45f, armF0, (k - 0.62f) / 0.38f);
                        lean += k > 0.38f && k < 0.75f ? -10f : 4f;
                        break;
                    case Style.Thrust:
                    case Style.Punch:
                    {
                        float reach = k < 0.35f ? -Ease(0, 1, k / 0.35f) * 0.6f : k < 0.55f ? Ease(-0.6f, 1f, (k - 0.35f) / 0.2f) : Ease(1f, 0, (k - 0.55f) / 0.45f);
                        aF = Mathf.Lerp(armF0, 88f, Mathf.Clamp01(Mathf.Abs(reach) * 1.4f));
                        armFOff = new Vector2(reach * 0.14f, 0);
                        if (L.offhand == Weapon.Dagger || L.offhand == Weapon.Claws || style == Style.Punch) { aB = Mathf.Lerp(armB0, 80f, Mathf.Clamp01(-reach * 1.4f + 0.2f)); armBOff = new Vector2(-reach * 0.08f, 0); }
                        lean += reach * -8f;
                        break;
                    }
                    case Style.Bow:
                    {
                        aF = 90f;
                        aB = 90f;
                        float draw = k < 0.55f ? Ease(0, 1, k / 0.55f) : Ease(1, 0, (k - 0.55f) / 0.15f);
                        armBOff = new Vector2(-0.2f * draw, 0.02f);
                        break;
                    }
                    case Style.Gun:
                    {
                        aF = 90f; aB = 75f;
                        float kick = k < 0.25f ? 0 : Mathf.Clamp01(1f - (k - 0.25f) / 0.3f);
                        armFOff = new Vector2(-0.07f * kick, 0);
                        aF += kick * 12f;
                        break;
                    }
                    case Style.Cast:
                    {
                        float up = k < 0.4f ? Ease(0, 1, k / 0.4f) : Ease(1, 0, (k - 0.4f) / 0.6f);
                        aF = Mathf.Lerp(armF0, 105f, up);
                        glowA = Mathf.Max(glowA, up);
                        break;
                    }
                }
            }
            // ---- spell cast: both arms up, a hop, the weapon flares
            if (castT < 0.5f)
            {
                float k = castT / 0.5f;
                float up = k < 0.3f ? Ease(0, 1, k / 0.3f) : Ease(1, 0, (k - 0.3f) / 0.7f);
                if (style == Style.Swing || style == Style.Thrust || style == Style.Punch)
                    aF = Mathf.Lerp(aF, k < 0.5f ? 170f : -60f, up);
                else aF = Mathf.Lerp(aF, 150f, up);
                aB = Mathf.Lerp(aB, 150f, up);
                bob += up * 0.12f;
                glowA = Mathf.Max(glowA, up);
            }
            // ---- recall: hold the weapon up, float a little
            if (u.recallT > 0) { aF = 140f; aB = 140f; bob = 0.08f + Mathf.Sin(t * 6f) * 0.03f; glowA = 1; legA = 0; }
            // ---- stunned: arms droop, head spins
            if (u.stun > 0) { aF = -20f; aB = -10f; legA = 0; headA = Mathf.Sin(t * 13f) * 16f; lean = 6f; }

            // ---- apply
            body.localPosition = new Vector3(S.bodyAt.x, S.bodyAt.y + bob, 0);
            body.localRotation = Quaternion.Euler(0, 0, lean);
            body.localScale = new Vector3(1, bodyScaleY, 1);
            legF.localRotation = Quaternion.Euler(0, 0, legA);
            legB.localRotation = Quaternion.Euler(0, 0, -legA);
            float lift = moving ? Mathf.Max(0, Mathf.Sin(phase)) * 0.04f : 0;
            legF.localPosition = new Vector3(S.hipF.x, S.hipF.y + lift, 0);
            legB.localPosition = new Vector3(S.hipB.x, S.hipB.y + (moving ? Mathf.Max(0, -Mathf.Sin(phase)) * 0.04f : 0), 0);
            head.localRotation = Quaternion.Euler(0, 0, headA);
            armFAngle = Mathf.LerpAngle(armFAngle, aF, 1f - Mathf.Exp(-dt * 30f));
            armBAngle = Mathf.LerpAngle(armBAngle, aB, 1f - Mathf.Exp(-dt * 30f));
            armF.localRotation = Quaternion.Euler(0, 0, armFAngle);
            armB.localRotation = Quaternion.Euler(0, 0, armBAngle);
            armF.localPosition = (Vector3)(S.shoulderF - S.bodyAt + armFOff);
            armB.localPosition = (Vector3)(S.shoulderB - S.bodyAt + armBOff);
            if (weapon != null)
            {
                // upright weapons (bows, staffs, guns) keep their angle in the world; swung ones turn with the arm
                float bodyRot = lean;
                weapon.localRotation = Quaternion.Euler(0, 0, S.upright ? S.hold - armFAngle - bodyRot : S.hold);
            }
            if (offhand != null)
            {
                bool shield = L.offhand == Weapon.Shield;
                offhand.localRotation = Quaternion.Euler(0, 0, shield ? -armBAngle - lean : S.hold);
            }
            if (cape != null) cape.localRotation = Quaternion.Euler(0, 0, (moving ? 14f : 3f) + Mathf.Sin(t * 3f) * 3f + (u.dashT > 0 ? 18f : 0));
            if (tail != null) tail.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 4f + phase) * (moving ? 12f : 5f));
            if (glow != null)
            {
                glow.color = new Color(L.glow.r, L.glow.g, L.glow.b, Mathf.Clamp01(glowA) * alpha);
                glow.transform.localScale = Vector3.one * (0.45f + 0.35f * glowA);
            }

            // ---- tint: hit flash red, stealth see-through, recall shimmer
            Color target = Color.white;
            if (hitFlash > 0) target = Color.Lerp(Color.white, new Color(1f, 0.45f, 0.45f), hitFlash / 0.12f);
            if (u.recallT > 0) target = Color.Lerp(target, new Color(0.7f, 0.85f, 1f), 0.5f + 0.5f * Mathf.Sin(t * 10f));
            tint = target;
            alpha = u.stealth > 0 ? 0.35f : 1f;
            Apply();
        }

        void Apply()
        {
            var c = new Color(tint.r, tint.g, tint.b, alpha);
            foreach (var p in parts) if (p != glow) p.color = c;
        }

        /// <summary>A still pose for menus / tests.</summary>
        public void Rest()
        {
            body.localPosition = S.bodyAt; legF.localRotation = legB.localRotation = Quaternion.identity;
            armF.localRotation = Quaternion.Euler(0, 0, -10); armB.localRotation = Quaternion.Euler(0, 0, 6);
            if (weapon != null) weapon.localRotation = Quaternion.Euler(0, 0, S.upright ? S.hold + 10 : S.hold);
        }
    }
}
