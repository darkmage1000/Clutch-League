using UnityEngine;

namespace ClutchLeague
{
    /// <summary>
    /// Four-legged and flying monsters: walk cycle (legs in diagonal pairs), idle breathing, wing flaps,
    /// a bite / breath lunge when attacking, hit tint, death fall.
    /// </summary>
    public class BeastRig
    {
        public Transform root;
        Transform body, head, tail, wingN, wingF, legNF, legNB, legFF, legFB;
        SpriteRenderer[] parts;
        BeastSprites S;
        BeastSpec B;
        float phase, atkT = 99, lastAtk = -99, deathT = -1, face = 1;
        public float Height => (S.bodyY + B.bodyH + B.headR * 2f) * B.size;
        public bool DeathDone => deathT > 1f;

        public void Build(Transform parent, BeastSprites s)
        {
            S = s; B = s.spec;
            root = new GameObject("Beast").transform;
            root.SetParent(parent, false);
            root.localScale = Vector3.one * B.size;
            body = Part(S.body, root, new Vector2(0, S.bodyY), 4);
            wingF = Part(S.wingFar, body, S.wingAt, 0);
            legFF = Part(S.legFar, body, S.legFF, 1);
            legFB = Part(S.legFar, body, S.legFB, 1);
            tail = Part(S.tail, body, S.tailAt, 2);
            legNF = Part(S.legNear, body, S.legNF, 5);
            legNB = Part(S.legNear, body, S.legNB, 5);
            head = Part(S.head, body, S.headAt, 6);
            wingN = Part(S.wingNear, body, S.wingAt + new Vector2(0.05f, 0), 7);
            parts = root.GetComponentsInChildren<SpriteRenderer>(true);
        }

        static Transform Part(Sprite sp, Transform parent, Vector2 at, int order)
        {
            if (sp == null) return null;
            var go = new GameObject("p");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp; sr.sortingOrder = order;
            return go.transform;
        }

        public void Animate(Unit u, float dt, float facingX, float hitFlash)
        {
            float t = Time.time;
            if (Mathf.Abs(facingX) > 0.15f) face = facingX > 0 ? 1 : -1;
            root.localScale = new Vector3(B.size * face, B.size, B.size);
            if (!u.alive)
            {
                if (deathT < 0) deathT = 0;
                deathT += dt;
                float k = Mathf.Clamp01(deathT / 0.5f);
                root.localRotation = Quaternion.Euler(0, 0, 70f * k * face);
                root.localPosition = new Vector3(0, -0.2f * k, 0);
                Tint(Color.white, 1f - Mathf.Clamp01((deathT - 0.5f) / 0.5f));
                return;
            }
            if (deathT >= 0) { deathT = -1; root.localRotation = Quaternion.identity; root.localPosition = Vector3.zero; }

            if (u.lastAttackTime != lastAtk) { lastAtk = u.lastAttackTime; atkT = 0; }
            atkT += dt;
            float speed = u.vel.magnitude;
            bool moving = speed > 0.3f;
            phase += dt * speed * 4f;
            float sw = moving ? Mathf.Sin(phase) : 0;

            float bob = B.flyer ? Mathf.Sin(t * 3f) * 0.08f : (moving ? Mathf.Abs(Mathf.Sin(phase)) * 0.04f : Mathf.Sin(t * 2f) * 0.01f);
            body.localPosition = new Vector3(0, S.bodyY + bob, 0);
            body.localScale = new Vector3(1, 1f + Mathf.Sin(t * 2f) * 0.02f, 1);
            if (legNF != null)
            {
                legNF.localRotation = Quaternion.Euler(0, 0, 28f * sw);
                legFB.localRotation = Quaternion.Euler(0, 0, 28f * sw);
                legNB.localRotation = Quaternion.Euler(0, 0, -28f * sw);
                legFF.localRotation = Quaternion.Euler(0, 0, -28f * sw);
            }
            // attack: rear back, then snap forward (bite / breath)
            float headRot = Mathf.Sin(t * 1.5f) * 4f;
            Vector2 headOff = Vector2.zero;
            float k2 = atkT / 0.4f;
            if (k2 < 1f)
            {
                float lunge = k2 < 0.4f ? -k2 / 0.4f : k2 < 0.6f ? Mathf.Lerp(-1f, 1f, (k2 - 0.4f) / 0.2f) : Mathf.Lerp(1f, 0f, (k2 - 0.6f) / 0.4f);
                headOff = new Vector2(lunge * 0.12f, -Mathf.Abs(lunge) * 0.04f);
                headRot = lunge * -18f;
                body.localRotation = Quaternion.Euler(0, 0, lunge * -4f);
            }
            else body.localRotation = Quaternion.Euler(0, 0, moving ? -3f : 0);
            head.localPosition = (Vector3)(S.headAt + headOff);
            head.localRotation = Quaternion.Euler(0, 0, headRot);
            if (tail != null) tail.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 3f + phase) * 12f);
            if (wingN != null)
            {
                float flap = B.flyer ? Mathf.Sin(t * 16f) * 35f : Mathf.Sin(t * 2.2f) * 10f + (moving ? Mathf.Sin(phase * 0.5f) * 14f : 0);
                wingN.localRotation = Quaternion.Euler(0, 0, -10f + flap);
                wingF.localRotation = Quaternion.Euler(0, 0, 10f + flap * 0.8f);
            }
            Color tint = hitFlash > 0 ? Color.Lerp(Color.white, new Color(1f, 0.45f, 0.45f), hitFlash / 0.12f) : Color.white;
            Tint(tint, 1f);
        }

        void Tint(Color c, float a)
        {
            var col = new Color(c.r, c.g, c.b, a);
            foreach (var p in parts) p.color = col;
        }
    }
}
