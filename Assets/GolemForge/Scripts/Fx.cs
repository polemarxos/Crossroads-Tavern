using System;
using System.Collections.Generic;
using UnityEngine;

namespace GolemForge
{
    /// <summary>Tiny effect system: flying chips, projectiles, expanding rings and floating text.</summary>
    public class Fx
    {
        class Chip { public Transform t; public Renderer r; public Vector3 v; public float life, max; public Color c; public float glow; }
        class Shot { public Transform t; public Renderer r; public Vector3 from; public Func<Vector3> to; public float p, speed; public Action hit; public Color c; }
        class Ring { public Transform t; public Renderer r; public float life, max, radius; public Color c; }
        public class Text { public Vector3 pos; public string s; public Color c; public float life, max, size; }

        readonly List<Chip> chips = new List<Chip>();
        readonly List<Shot> shots = new List<Shot>();
        readonly List<Ring> rings = new List<Ring>();
        public readonly List<Text> texts = new List<Text>();
        readonly Stack<GameObject> chipPool = new Stack<GameObject>();
        readonly Transform root;
        readonly System.Random rng = new System.Random(3);

        public Fx(Transform parent)
        {
            root = new GameObject("Fx").transform;
            root.SetParent(parent, false);
        }

        float R() => (float)rng.NextDouble();

        GameObject GetChip()
        {
            if (chipPool.Count > 0) { var g = chipPool.Pop(); g.SetActive(true); return g; }
            return Mat.Make("chip", Models.Chip(), root, false);
        }

        public void Burst(Vector3 p, Color c, int n, float size = 0.14f, float force = 3f, float glow = 0f)
        {
            if (chips.Count > 220) n = Mathf.Min(n, 3);
            for (int i = 0; i < n; i++)
            {
                var g = GetChip();
                float s = size * (0.6f + R() * 0.8f);
                g.transform.position = p + new Vector3(R() - 0.5f, R() * 0.5f, R() - 0.5f) * 0.4f;
                g.transform.localScale = Vector3.one * s;
                g.transform.rotation = UnityEngine.Random.rotation;
                var ch = new Chip
                {
                    t = g.transform, r = g.GetComponent<Renderer>(),
                    v = new Vector3(R() - 0.5f, 0.6f + R(), R() - 0.5f) * force,
                    life = 0.6f + R() * 0.5f, c = Color.Lerp(c, Color.white, R() * 0.25f), glow = glow,
                };
                ch.max = ch.life;
                Mat.Set(ch.r, ch.c, glow);
                chips.Add(ch);
            }
        }

        public void Shoot(Vector3 from, Func<Vector3> to, Color c, float speed, Action hit, float size = 0.22f)
        {
            var g = Mat.Make("shot", Models.Bolt(), root, false);
            g.transform.localScale = Vector3.one * size;
            g.transform.position = from;
            var s = new Shot { t = g.transform, r = g.GetComponent<Renderer>(), from = from, to = to, speed = speed, hit = hit, c = c };
            Mat.Set(s.r, c, 0.8f);
            shots.Add(s);
        }

        public void Pulse(Vector3 p, float radius, Color c, float dur = 0.45f)
        {
            var g = Mat.Make("ring", Models.Ring(), root, false);
            g.transform.position = p + Vector3.up * 0.05f;
            var rg = new Ring { t = g.transform, r = g.GetComponent<Renderer>(), life = dur, max = dur, radius = radius, c = c };
            Mat.Set(rg.r, c, 0.8f);
            rings.Add(rg);
        }

        public void Say(Vector3 p, string s, Color c, float size = 1f, float dur = 1.1f)
        {
            if (texts.Count > 30) texts.RemoveAt(0);
            texts.Add(new Text { pos = p, s = s, c = c, life = dur, max = dur, size = size });
        }

        public void Update(float dt)
        {
            for (int i = chips.Count - 1; i >= 0; i--)
            {
                var c = chips[i];
                c.life -= dt;
                c.v += Vector3.down * 9f * dt;
                var p = c.t.position + c.v * dt;
                if (p.y < 0.05f) { p.y = 0.05f; c.v = new Vector3(c.v.x * 0.5f, -c.v.y * 0.3f, c.v.z * 0.5f); }
                c.t.position = p;
                c.t.Rotate(c.v * 120f * dt);
                float k = Mathf.Clamp01(c.life / (c.max * 0.4f));
                if (k < 1f) c.t.localScale *= Mathf.Lerp(0.85f, 1f, k);
                if (c.life <= 0f)
                {
                    c.t.gameObject.SetActive(false);
                    chipPool.Push(c.t.gameObject);
                    chips.RemoveAt(i);
                }
            }

            for (int i = shots.Count - 1; i >= 0; i--)
            {
                var s = shots[i];
                Vector3 to = s.to();
                float dist = Mathf.Max(0.1f, Vector3.Distance(s.from, to));
                s.p += s.speed * dt / dist;
                Vector3 pos = Vector3.Lerp(s.from, to, s.p) + Vector3.up * Mathf.Sin(Mathf.Clamp01(s.p) * Mathf.PI) * dist * 0.15f;
                s.t.position = pos;
                if (s.p >= 1f)
                {
                    s.hit?.Invoke();
                    UnityEngine.Object.Destroy(s.t.gameObject);
                    shots.RemoveAt(i);
                }
            }

            for (int i = rings.Count - 1; i >= 0; i--)
            {
                var r = rings[i];
                r.life -= dt;
                float p = 1f - r.life / r.max;
                r.t.localScale = new Vector3(r.radius * Mathf.Lerp(0.2f, 1f, Mathf.Sqrt(p)), 1f, r.radius * Mathf.Lerp(0.2f, 1f, Mathf.Sqrt(p)));
                Mat.Set(r.r, Color.Lerp(r.c, Color.black, p * 0.6f), 0.8f * (1f - p));
                if (r.life <= 0f) { UnityEngine.Object.Destroy(r.t.gameObject); rings.RemoveAt(i); }
            }

            for (int i = texts.Count - 1; i >= 0; i--)
            {
                var t = texts[i];
                t.life -= dt;
                t.pos += Vector3.up * dt * 1.2f;
                if (t.life <= 0f) texts.RemoveAt(i);
            }
        }

        public void Clear()
        {
            foreach (var c in chips) { c.t.gameObject.SetActive(false); chipPool.Push(c.t.gameObject); }
            chips.Clear();
            foreach (var s in shots) UnityEngine.Object.Destroy(s.t.gameObject);
            shots.Clear();
            foreach (var r in rings) UnityEngine.Object.Destroy(r.t.gameObject);
            rings.Clear();
            texts.Clear();
        }
    }
}
