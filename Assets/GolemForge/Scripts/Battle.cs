using System.Collections.Generic;
using UnityEngine;

namespace GolemForge
{
    public class Unit
    {
        public bool golem;
        public Elem elem;
        public ShapeKind shape;
        public EnemyKind kind;
        public float hp, maxHp, dmg, cd, range, speed, splash, slow, heal;
        public bool taunt, ranged, aura, elite;
        public float armor = 1f;
        public float cdT, abilityT, healT, hexT, slamT, broodT;
        public Vector3 pos;
        public float laneX, scale = 1f;
        public GameObject go;
        public Renderer rend;
        public float slowT, slowAmt, freezeT, blindT, stunT, flash, animT, lunge;
        public bool dead;
        public float deathT;
        public int reward, breach;
        public bool steam, overgrowth;
        public float bornT;
        public float auraMul = 1f;
        public bool moving;
        public string name;

        public bool Alive => !dead && hp > 0f;
        public Vector3 Center => pos + Vector3.up * (golem ? 0.9f : 0.6f) * scale;
        public float SpeedMul => freezeT > 0f || stunT > 0f ? 0f : (slowT > 0f ? 1f - slowAmt : 1f);
    }

    /// <summary>The single battle lane: golems march up from the forge gate, enemies come down from the portal.</summary>
    public class Battle
    {
        public readonly List<Unit> golems = new List<Unit>();
        public readonly List<Unit> enemies = new List<Unit>();
        readonly Transform root;
        readonly Fx fx;
        public readonly float laneStart, laneEnd;
        readonly System.Random rng = new System.Random();

        public System.Action<Unit> OnBreach;
        public System.Action<Unit> OnKill;
        public System.Action<Unit> OnHex;
        public System.Action OnSlam;

        public float hpMul = 1f, dmgMul = 1f;

        public Battle(Transform parent, Fx fx, float laneStart, float laneEnd)
        {
            this.fx = fx;
            this.laneStart = laneStart;
            this.laneEnd = laneEnd;
            root = new GameObject("Battle").transform;
            root.SetParent(parent, false);
        }

        float R() => (float)rng.NextDouble();

        public void Clear()
        {
            foreach (var u in golems) if (u.go != null) Object.Destroy(u.go);
            foreach (var u in enemies) if (u.go != null) Object.Destroy(u.go);
            golems.Clear();
            enemies.Clear();
        }

        public int LivingEnemies()
        {
            int n = 0;
            foreach (var e in enemies) if (e.Alive) n++;
            return n;
        }

        public int LivingGolems()
        {
            int n = 0;
            foreach (var g in golems) if (g.Alive) n++;
            return n;
        }

        // ---------------- spawning ----------------

        public Unit SummonGolem(Elem e, ShapeKind shape, float power, bool eliteShapes, int cap)
        {
            // oldest golem crumbles when the field is full
            while (LivingGolems() >= cap)
            {
                Unit oldest = null;
                foreach (var g in golems) if (g.Alive && (oldest == null || g.bornT < oldest.bornT)) oldest = g;
                if (oldest == null) break;
                fx.Say(oldest.Center + Vector3.up, "crumbles", Pal.H("BBBBBB"), 0.8f);
                Kill(oldest, false);
                Sfx.I.Play("crumble", 0.6f);
            }

            var s = Golems.Base(e);
            var u = new Unit
            {
                golem = true, elem = e, shape = shape,
                hp = s.hp * power * hpMul, dmg = s.dmg * power * dmgMul, cd = s.cd, range = s.range, speed = s.speed,
                splash = s.splash, slow = s.slow, heal = s.heal * power, taunt = s.taunt, ranged = s.ranged,
                laneX = (R() * 2f - 1f) * 1.8f, bornT = Time.time, name = Golems.Title[(int)e],
            };
            bool elite = shape == ShapeKind.Cross || (eliteShapes && (shape == ShapeKind.L || shape == ShapeKind.T));
            int variant = 0;
            if (shape == ShapeKind.L) { u.armor = 0.65f; variant = 1; }
            if (shape == ShapeKind.T) { u.aura = true; variant = 2; }
            if (shape == ShapeKind.Square)
            {
                u.hp *= 2.2f; u.dmg *= 1.6f; u.speed *= 0.75f; u.scale = 1.5f; u.splash = Mathf.Max(u.splash, 1.0f); variant = 3;
                u.name = "Giant " + u.name;
            }
            if (elite)
            {
                u.elite = true; u.hp *= 1.8f; u.dmg *= 1.6f; u.scale = Mathf.Max(u.scale, 1.25f); variant = 4;
                u.name = "Elite " + u.name;
                u.abilityT = 2f;
            }
            u.scale *= 0.9f + 0.12f * Mathf.Log(power + 1f, 2f);
            u.maxHp = u.hp;
            u.pos = new Vector3(u.laneX * 0.3f, 0f, laneStart);
            u.go = Mat.Make("golem", Models.Golem(e, variant), root);
            u.rend = u.go.GetComponent<Renderer>();
            u.go.transform.position = u.pos;
            u.go.transform.localScale = Vector3.one * u.scale * 0.01f;
            golems.Add(u);
            fx.Burst(u.Center, Elems.Col[(int)e], 14, 0.16f, 4f, Elems.Glow[(int)e]);
            fx.Pulse(u.pos, 2.2f * u.scale, Elems.Col[(int)e]);
            return u;
        }

        public Unit SpawnEnemy(EnemyKind k, int wave, Vector3? at = null)
        {
            var s = Enemies.Get(k, wave);
            var u = new Unit
            {
                golem = false, kind = k,
                hp = s.hp, maxHp = s.hp, dmg = s.dmg, cd = s.cd, range = s.range, speed = s.speed, splash = s.splash,
                reward = s.reward, breach = s.breach, ranged = s.ranged,
                laneX = (R() * 2f - 1f) * 2.0f, name = Enemies.Names[(int)k],
                scale = k == EnemyKind.SlagKing ? 1.0f : 1f,
                hexT = 3f + R() * 3f, slamT = 6f, broodT = 10f,
            };
            u.pos = at ?? new Vector3(u.laneX * 0.5f, 0f, laneEnd);
            u.go = Mat.Make("enemy", Models.Enemy(k), root);
            u.rend = u.go.GetComponent<Renderer>();
            u.go.transform.position = u.pos;
            enemies.Add(u);
            fx.Burst(u.pos + Vector3.up * 0.5f, Pal.H("8E3CFF"), 6, 0.12f, 2.5f, 0.6f);
            return u;
        }

        // ---------------- combat ----------------

        void Damage(Unit from, Unit to, float amount, bool area)
        {
            if (!to.Alive) return;
            if (!to.golem && to.kind == EnemyKind.Shieldbearer && !area && !(from != null && from.elite)) amount *= 0.45f;
            if (to.golem) amount *= to.armor;
            to.hp -= amount;
            to.flash = 1f;
            if (to.hp <= 0f) Kill(to, true);
        }

        void Kill(Unit u, bool byCombat)
        {
            if (u.dead) return;
            u.dead = true;
            u.hp = 0f;
            u.deathT = 0.5f;
            Color c = u.golem ? Elems.Col[(int)u.elem] : Pal.H("5B4A70");
            fx.Burst(u.Center, c, u.golem ? 16 : (u.kind == EnemyKind.SlagKing ? 40 : 9), u.golem ? 0.2f : 0.14f, u.kind == EnemyKind.SlagKing ? 7f : 4f, u.golem ? Elems.Glow[(int)u.elem] : 0.1f);
            if (!u.golem && byCombat)
            {
                OnKill?.Invoke(u);
                Sfx.I.Play("die", 0.45f, 0.9f + R() * 0.3f, 0.05f);
            }
            if (u.golem && byCombat) Sfx.I.Play("crumble", 0.7f);
        }

        Unit FindTarget(Unit u, List<Unit> foes)
        {
            Unit best = null;
            float bestD = float.MaxValue;
            // a golem looks up the lane (+z), an enemy looks down it (-z)
            float dir = u.golem ? 1f : -1f;
            float reach = u.range + 0.4f;
            foreach (var f in foes)
            {
                if (!f.Alive) continue;
                float dz = (f.pos.z - u.pos.z) * dir;
                if (dz < -0.8f || dz > reach) continue;
                float d = Mathf.Abs(dz) + Mathf.Abs(f.pos.x - u.pos.x) * 0.3f;
                if (!u.golem && f.taunt) d -= 1.5f;
                if (d < bestD) { bestD = d; best = f; }
            }
            return best;
        }

        public void Update(float dt)
        {
            // combos and aura
            foreach (var g in golems)
            {
                if (!g.Alive) continue;
                g.auraMul = 1f;
                bool steam = false, over = false;
                foreach (var o in golems)
                {
                    if (o == g || !o.Alive) continue;
                    float d = Vector3.Distance(o.pos, g.pos);
                    if (o.aura && d < 3f) g.auraMul = 1.25f;
                    if (d < 3f)
                    {
                        if ((g.elem == Elem.Ember && o.elem == Elem.Frost) || (g.elem == Elem.Frost && o.elem == Elem.Ember)) steam = true;
                        if (g.elem == Elem.Stone && o.elem == Elem.Moss) over = true;
                    }
                }
                if (g.aura) g.auraMul = 1.25f;
                if (steam && !g.steam) fx.Say(g.Center + Vector3.up * 1.2f, "STEAM!", Pal.H("E0F7FF"), 1.1f);
                if (over && !g.overgrowth) fx.Say(g.Center + Vector3.up * 1.2f, "OVERGROWTH!", Pal.H("A5E887"), 1.1f);
                g.steam = steam;
                g.overgrowth = over;
                if (over) g.hp = Mathf.Min(g.maxHp, g.hp + g.maxHp * 0.03f * dt);
            }

            foreach (var g in golems) if (g.Alive) Step(g, enemies, dt);
            foreach (var e in enemies) if (e.Alive) Step(e, golems, dt);

            Animate(golems, dt);
            Animate(enemies, dt);
        }

        void Step(Unit u, List<Unit> foes, float dt)
        {
            u.slowT -= dt; u.freezeT -= dt; u.blindT -= dt; u.stunT -= dt;
            u.cdT -= dt;
            u.flash = Mathf.Max(0f, u.flash - dt * 5f);
            u.lunge = Mathf.Max(0f, u.lunge - dt * 4f);
            float sm = u.SpeedMul;

            if (!u.golem) EnemySpecials(u, dt);
            if (u.golem && u.heal > 0f) MossHeal(u, dt);
            if (u.golem && u.elite) EliteAbility(u, dt);

            var t = FindTarget(u, foes);
            u.moving = false;
            if (t != null)
            {
                float dist = Flat(t.pos - u.pos).magnitude;
                float reach = u.range + (t.scale - 1f) * 0.5f + (u.scale - 1f) * 0.4f;
                if (dist > reach)
                {
                    Vector3 dir = Flat(t.pos - u.pos).normalized;
                    u.pos += dir * u.speed * sm * dt;
                    u.moving = sm > 0f;
                }
                else if (u.cdT <= 0f && sm > 0f)
                {
                    u.cdT = u.cd / Mathf.Max(0.3f, sm);
                    Attack(u, t);
                }
            }
            else
            {
                float dir = u.golem ? 1f : -1f;
                bool hold = u.golem && u.pos.z >= laneEnd - 1.2f;
                if (!hold)
                {
                    u.pos.z += dir * u.speed * sm * dt;
                    u.pos.x = Mathf.MoveTowards(u.pos.x, u.laneX, u.speed * 0.5f * sm * dt);
                    u.moving = sm > 0f;
                }
            }
            u.pos.x = Mathf.Clamp(u.pos.x, -2.7f, 2.7f);

            if (!u.golem && u.pos.z <= laneStart)
            {
                OnBreach?.Invoke(u);
                u.dead = true; u.deathT = 0.3f;
                fx.Burst(u.Center, Pal.H("FF5252"), 12, 0.15f, 4f, 0.5f);
            }
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        void Attack(Unit u, Unit t)
        {
            u.lunge = 1f;
            float dmg = u.dmg * u.auraMul;
            if (!u.golem && u.blindT > 0f && R() < 0.5f)
            {
                fx.Say(t.Center + Vector3.up * 0.6f, "miss", Pal.H("DDDDDD"), 0.7f, 0.7f);
                return;
            }
            if (u.ranged)
            {
                Color c = u.golem ? Elems.Col[(int)u.elem] : Pal.H("C77DFF");
                var target = t;
                fx.Shoot(u.Center + Vector3.up * 0.3f, () => target.Center, c, 10f, () => Hit(u, target, dmg), u.golem ? 0.22f : 0.18f);
                Sfx.I.Play("zap", 0.3f, u.golem ? 1.2f : 0.8f, 0.06f);
            }
            else Hit(u, t, dmg);
        }

        void Hit(Unit u, Unit t, float dmg)
        {
            if (!t.Alive) return;
            if (u.splash > 0f)
            {
                var foes = u.golem ? enemies : golems;
                foreach (var f in foes)
                    if (f.Alive && Flat(f.pos - t.pos).magnitude <= u.splash)
                        Damage(u, f, f == t ? dmg : dmg * 0.6f, true);
                if (u.golem && u.elem == Elem.Ember) { fx.Burst(t.Center, Elems.Col[1], 5, 0.1f, 2.5f, 0.6f); Sfx.I.Play("burn", 0.3f, 1f, 0.08f); }
                else fx.Pulse(t.pos, u.splash, Pal.H("FF8A3B"), 0.35f);
            }
            else Damage(u, t, dmg, false);

            if (u.golem)
            {
                if (u.slow > 0f) { t.slowT = 2.5f; t.slowAmt = u.slow; if (u.elite || R() < 0.12f) t.freezeT = 1.0f; }
                if (u.steam) t.blindT = 2.5f;
            }
            Sfx.I.Play("hit", 0.35f, 0.8f + R() * 0.4f, 0.05f);
        }

        void MossHeal(Unit u, float dt)
        {
            u.healT -= dt;
            if (u.healT > 0f) return;
            u.healT = 1f;
            bool any = false;
            foreach (var g in golems)
                if (g.Alive && g.hp < g.maxHp && Vector3.Distance(g.pos, u.pos) < 3f)
                {
                    g.hp = Mathf.Min(g.maxHp, g.hp + u.heal);
                    any = true;
                }
            if (any) { fx.Pulse(u.pos, 3f, Elems.Col[3], 0.5f); Sfx.I.Play("heal", 0.25f, 1f, 0.3f); }
        }

        void EliteAbility(Unit u, float dt)
        {
            u.abilityT -= dt;
            if (u.abilityT > 0f) return;
            bool near = false;
            foreach (var e in enemies) if (e.Alive && Flat(e.pos - u.pos).magnitude < 3f) { near = true; break; }
            if (!near && u.elem != Elem.Moss) return;
            u.abilityT = 4.5f;
            Color c = Elems.Col[(int)u.elem];
            fx.Pulse(u.pos, 2.8f, c, 0.6f);
            if (u.elem == Elem.Moss)
            {
                foreach (var g in golems) if (g.Alive && Vector3.Distance(g.pos, u.pos) < 3.2f) g.hp = Mathf.Min(g.maxHp, g.hp + g.maxHp * 0.25f);
                Sfx.I.Play("heal", 0.5f, 0.8f);
                return;
            }
            float mult = u.elem == Elem.Ember ? 3f : 2f;
            foreach (var e in enemies)
            {
                if (!e.Alive || Flat(e.pos - u.pos).magnitude > 2.8f) continue;
                if (u.elem == Elem.Stone) e.stunT = 1.2f;
                if (u.elem == Elem.Frost) e.freezeT = 1.5f;
                Damage(u, e, u.dmg * mult * u.auraMul, true);
            }
            fx.Burst(u.pos + Vector3.up * 0.3f, c, 12, 0.14f, 5f, Elems.Glow[(int)u.elem]);
            Sfx.I.Play("stomp", 0.6f, 1.2f);
        }

        void EnemySpecials(Unit u, float dt)
        {
            if (u.kind == EnemyKind.Hexer && u.pos.z < laneEnd - 0.5f)
            {
                u.hexT -= dt;
                if (u.hexT <= 0f) { u.hexT = 7f; OnHex?.Invoke(u); }
            }
            if (u.kind == EnemyKind.SlagKing)
            {
                u.slamT -= dt;
                u.broodT -= dt;
                if (u.slamT <= 0f && u.stunT <= 0f)
                {
                    u.slamT = 9f;
                    fx.Pulse(u.pos, 3.4f, Pal.H("FF7A1A"), 0.7f);
                    fx.Burst(u.pos + Vector3.up * 0.4f, Pal.H("FF7A1A"), 20, 0.18f, 6f, 0.7f);
                    foreach (var g in golems) if (g.Alive && Flat(g.pos - u.pos).magnitude < 3.4f) Damage(u, g, u.dmg * 1.4f, true);
                    Sfx.I.Play("stomp", 0.9f, 0.7f);
                    OnSlam?.Invoke();
                }
                if (u.broodT <= 0f)
                {
                    u.broodT = 12f;
                    for (int i = 0; i < 2; i++)
                        pendingBrood.Add(u.pos + new Vector3((i * 2 - 1) * 1.2f, 0f, -0.6f));
                }
            }
        }

        public readonly List<Vector3> pendingBrood = new List<Vector3>();

        void Animate(List<Unit> list, float dt)
        {
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var u = list[i];
                var tr = u.go.transform;
                if (u.dead)
                {
                    u.deathT -= dt;
                    float k = Mathf.Clamp01(u.deathT / 0.5f);
                    tr.localScale = Vector3.one * u.scale * k;
                    tr.position = u.pos + Vector3.down * (1f - k) * 0.5f;
                    if (u.deathT <= 0f) { Object.Destroy(u.go); list.RemoveAt(i); }
                    continue;
                }
                float sm = u.SpeedMul;
                if (u.moving) u.animT += dt * u.speed * 5f * Mathf.Max(0.3f, sm);
                float bob = u.moving ? Mathf.Abs(Mathf.Sin(u.animT)) * 0.08f * u.scale : 0f;
                float face = u.golem ? 0f : 180f;
                float sway = u.moving ? Mathf.Sin(u.animT) * 6f : 0f;
                if (u.stunT > 0f) sway = Mathf.Sin(Time.time * 25f) * 10f;
                Vector3 fwd = u.golem ? Vector3.forward : Vector3.back;
                tr.position = u.pos + Vector3.up * bob + fwd * Mathf.Sin(u.lunge * Mathf.PI) * 0.25f * u.scale;
                tr.rotation = Quaternion.Euler(Mathf.Sin(u.lunge * Mathf.PI) * 10f, face, sway);
                // grow in after a summon
                float target = u.scale;
                tr.localScale = Vector3.Lerp(tr.localScale, Vector3.one * target, 1f - Mathf.Exp(-dt * 8f));

                Color tint = Color.white;
                if (u.freezeT > 0f) tint = Pal.H("A8E6FF");
                else if (u.slowT > 0f) tint = Color.Lerp(Color.white, Pal.H("A8E6FF"), 0.5f);
                if (u.blindT > 0f) tint = Color.Lerp(tint, Pal.H("DDDDDD"), 0.4f);
                float glow = (u.golem ? Elems.Glow[(int)u.elem] * 0.6f : (u.kind == EnemyKind.SlagKing ? 0.25f : 0f)) + u.flash * 0.6f;
                Mat.Set(u.rend, tint, glow);
            }
        }
    }
}
