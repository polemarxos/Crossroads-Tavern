using System.Collections.Generic;
using UnityEngine;

namespace Tavern
{
    /// <summary>The living tavern: walking patrons, staff at work, pacing heroes, the stable with horses, and the weather.</summary>
    public partial class TavernView
    {
        Transform stableT;
        int stableKey = -1, staffKey = -1;
        Fig barmaidFig, bouncerFig, scoutFig, stablehandFig;
        readonly List<Fig> horseFigs = new List<Fig>();
        ParticleSystem rain, snow;
        float baseSun = 1f, flashT, nextFlash = 8f;
        readonly System.Random lifeRng = new System.Random(5);
        static readonly Vector3 StableO = new Vector3(-14.6f, 0, -8.2f);

        void UpdateLife(float dt)
        {
            if (stableT == null) { stableT = Child(world, "Stable"); stableKey = -1; }   // the world was rebuilt
            int sk = S.stable * 1000 + S.horses.Count * 10 + S.region;
            foreach (var x in S.horses) sk += x.breed * 7 + x.id;
            if (sk != stableKey) { stableKey = sk; BuildStable(); }
            int fk = S.staff[0] > 0 ? 1 : 0; fk |= S.staff[1] > 0 ? 2 : 0; fk |= S.staff[2] > 0 ? 4 : 0; fk |= S.staff[3] > 0 && S.stable > 0 ? 8 : 0;
            if (fk != staffKey) { staffKey = fk; BuildStaff(); }

            float t = Time.time;
            UpdatePatrons(dt);
            if (barmaidFig != null) Walk(barmaidFig, dt, 1.3f, () => BarmaidStop());
            if (bouncerFig != null) Bob(bouncerFig, t, 0.6f);
            if (scoutFig != null) Bob(scoutFig, t, 0.9f);
            if (stablehandFig != null) Walk(stablehandFig, dt, 0.8f, () => StableOStop());
            foreach (var h in horseFigs)
            {
                // horses shift their weight and nod now and then
                var p = h.home;
                h.go.transform.position = p + Vector3.up * Mathf.Abs(Mathf.Sin(t * 0.7f + h.phase)) * 0.03f;
                h.go.transform.rotation = Quaternion.Euler(Mathf.Sin(t * 0.5f + h.phase) * 2f, h.yaw + Mathf.Sin(t * 0.23f + h.phase) * 8f, 0);
            }
            UpdateWeather(dt);
        }

        // ------------------------------------------------------------------ patrons walk to the bar and back
        void UpdatePatrons(float dt)
        {
            float t = Time.time;
            foreach (var f in patrons)
            {
                switch (f.state)
                {
                    case 0: // seated
                        f.go.transform.position = new Vector3(f.home.x, f.home.y + Mathf.Abs(Mathf.Sin((t + f.phase) * 1.6f)) * 0.03f, f.home.z);
                        f.go.transform.rotation = Quaternion.Euler(0, f.yaw + Mathf.Sin((t + f.phase) * 0.5f) * 15f, 0);
                        f.timer -= dt;
                        if (f.timer <= 0)
                        {
                            if (lifeRng.NextDouble() < 0.35) { f.state = 1; f.target = new Vector3(-1.3f + (float)lifeRng.NextDouble() * 2.2f, 0f, 2.35f); }
                            f.timer = 6f + (float)lifeRng.NextDouble() * 14f;
                        }
                        break;
                    case 1: // to the bar
                        if (MoveTo(f, f.target, dt, 1.1f)) { f.state = 2; f.timer = 2.5f + (float)lifeRng.NextDouble() * 3f; }
                        break;
                    case 2: // ordering
                        f.go.transform.rotation = Quaternion.Euler(0, 180, 0);
                        f.timer -= dt;
                        if (f.timer <= 0) f.state = 3;
                        break;
                    default: // back to the seat
                        if (MoveTo(f, new Vector3(f.home.x, 0f, f.home.z), dt, 1.1f)) { f.state = 0; f.timer = 8f + (float)lifeRng.NextDouble() * 14f; }
                        break;
                }
            }
        }

        /// <summary>Walks a figure toward a point (with a little step bounce). Returns true on arrival.</summary>
        bool MoveTo(Fig f, Vector3 target, float dt, float speed)
        {
            var p = f.go.transform.position; p.y = target.y;
            var d = target - p; d.y = 0;
            float dist = d.magnitude;
            if (dist < 0.05f) { f.go.transform.position = target; return true; }
            var step = d / dist * Mathf.Min(dist, speed * dt);
            var np = p + step;
            f.go.transform.position = np + Vector3.up * Mathf.Abs(Mathf.Sin(Time.time * 10f + f.phase)) * 0.05f;
            f.go.transform.rotation = Quaternion.LookRotation(-d.normalized);
            return false;
        }

        void Walk(Fig f, float dt, float speed, System.Func<Vector3> next)
        {
            if (f.timer > 0) { f.timer -= dt; Bob(f, Time.time, 1f); return; }
            if (MoveTo(f, f.target, dt, speed)) { f.timer = 1.5f + (float)lifeRng.NextDouble() * 2.5f; f.home = f.target; f.target = next(); }
        }

        Vector3 BarmaidStop()
        {
            // the bar, then a table, then the bar again
            if (barmaidFig.state == 0) { barmaidFig.state = 1; return new Vector3(-0.2f + (float)lifeRng.NextDouble() * 0.8f, 0, 2.3f); }
            barmaidFig.state = 0;
            Vector3[] tables = { new Vector3(-3.2f, 0, 0.8f), new Vector3(-0.6f, 0, 0.6f), new Vector3(-4.0f, 0, 2.2f), new Vector3(0.7f, 0, 0.4f) };
            return tables[lifeRng.Next(tables.Length)];
        }

        Vector3 StableOStop() => StableO + new Vector3(1.9f + (float)lifeRng.NextDouble() * 0.8f, 0, 0.8f + (float)lifeRng.NextDouble() * 4.6f);

        /// <summary>Heroes at home pace around their room.</summary>
        void Pace(Fig f, float t)
        {
            if (Sleeping) { Sleep(f); return; }
            float k = Mathf.Sin((t + f.phase) * 0.35f);
            float dx = k * 0.8f, v = Mathf.Cos((t + f.phase) * 0.35f);
            f.go.transform.position = f.home + new Vector3(dx, Mathf.Abs(v) > 0.2f ? Mathf.Abs(Mathf.Sin(t * 8f + f.phase)) * 0.035f : 0f, 0);
            float yaw = Mathf.Abs(v) > 0.2f ? (v > 0 ? -90f : 90f) : 0f;
            f.go.transform.rotation = Quaternion.Slerp(f.go.transform.rotation, Quaternion.Euler(0, yaw, 0), Time.deltaTime * 4f);
        }

        // ------------------------------------------------------------------ staff
        void BuildStaff()
        {
            foreach (var f in new[] { barmaidFig, bouncerFig, scoutFig, stablehandFig }) if (f != null) Destroy(f.go);
            barmaidFig = bouncerFig = scoutFig = stablehandFig = null;
            if (S.staff[0] > 0) { barmaidFig = NewFig(Figures.Staff(Figures.Worker.Barmaid), new Vector3(0.2f, 0, 2.3f)); barmaidFig.target = new Vector3(-3.2f, 0, 0.8f); }
            if (S.staff[1] > 0) { bouncerFig = NewFig(Figures.Staff(Figures.Worker.Bouncer), new Vector3(-4.5f, 0, 0.8f)); bouncerFig.yaw = 20; }
            if (S.staff[2] > 0) { scoutFig = NewFig(Figures.Staff(Figures.Worker.Scout), new Vector3(-6.4f, 0.02f, 4.9f)); scoutFig.yaw = 60; }
            if (S.staff[3] > 0 && S.stable > 0) { stablehandFig = NewFig(Figures.Staff(Figures.Worker.Stablehand), StableO + new Vector3(2.2f, 0, 2f)); stablehandFig.target = StableOStop(); }
        }

        // ------------------------------------------------------------------ stable
        void BuildStable()
        {
            Clear(stableT);
            foreach (var h in horseFigs) if (h.go != null) Destroy(h.go);
            horseFigs.Clear();
            if (S.stable <= 0)
            {
                // an empty paddock with a sign, waiting to be built
                var em = new MB();
                for (int j = 0; j < 6; j++) Kit.Cone(em, Matrix4x4.Translate(StableO + new Vector3(0.2f + (j % 2) * 2.6f, 0, 0.3f + (j / 2) * 2.6f)), 5, 0.07f, 0.06f, 0.8f, Pal.H("7A5232"), 0.05f, j);
                Bx(em, StableO + new Vector3(1.0f, 0.9f, -0.1f), StableO + new Vector3(2.2f, 1.4f, -0.04f), Pal.H("A9773F"));
                Obj(stableT, "paddock", em.Build("paddock"));
                return;
            }
            var mb = new MB();
            Color wood = Pal.H("6B4423"), roof = Sim.Reg(S).roof, hay = Pal.H("D9B95A");
            float len = 6.4f, w = 2.6f;
            Bx(mb, StableO + new Vector3(0, 0, 0), StableO + new Vector3(w, 0.1f, len), Pal.H("8A6038"));
            Bx(mb, StableO + new Vector3(-0.1f, 0, -0.1f), StableO + new Vector3(0.05f, 2.4f, len + 0.1f), wood);          // back wall
            for (int k = 0; k <= 4; k++)
                Bx(mb, StableO + new Vector3(w - 0.12f, 0, k * len / 4 - 0.06f), StableO + new Vector3(w, 2.3f, k * len / 4 + 0.06f), wood); // posts
            for (int k = 1; k < 4; k++)
                Bx(mb, StableO + new Vector3(0.05f, 0, k * len / 4 - 0.04f), StableO + new Vector3(w - 0.2f, 1.2f, k * len / 4 + 0.04f), wood); // stall walls
            Kit.Box(mb, Matrix4x4.TRS(StableO + new Vector3(w * 0.5f, 2.6f, len / 2), Quaternion.Euler(0, 0, -14), Vector3.one), new Vector3(w + 1.0f, 0.18f, len + 0.6f), roof);
            for (int k = 0; k < 4; k++) Kit.Ico(mb, Kit.TRS(StableO + new Vector3(0.5f, 0.25f, 0.8f + k * len / 4), Quaternion.identity, new Vector3(0.5f, 0.25f, 0.5f)), 1, hay, 0.15f, 0.12f, k);
            // water trough + sign
            Bx(mb, StableO + new Vector3(w + 0.3f, 0, 1.2f), StableO + new Vector3(w + 0.8f, 0.45f, 3.2f), wood);
            Bx(mb, StableO + new Vector3(w + 0.35f, 0.4f, 1.25f), StableO + new Vector3(w + 0.75f, 0.43f, 3.15f), Pal.H("4F7CA8"));
            Bx(mb, StableO + new Vector3(w - 0.1f, 2.0f, -0.4f), StableO + new Vector3(w + 1.1f, 2.5f, -0.34f), Pal.H("A9773F"));
            for (int k = 1; k < S.stable; k++) Kit.Ico(mb, Kit.TRS(StableO + new Vector3(w + 1.2f, 0.4f, len - k * 0.9f), Quaternion.identity, new Vector3(0.6f, 0.4f, 0.4f)), 1, hay, 0.12f, 0.1f, 10 + k);
            Obj(stableT, "stable", mb.Build("stable"));
            HitBox(stableT, "stable", StableO + new Vector3(w / 2, 1.2f, len / 2), new Vector3(w + 1.2f, 2.6f, len));
            int i = 0;
            foreach (var x in S.horses)
            {
                if (i >= 4) break;
                var f = NewFig(Figures.Horse(x.breed), StableO + new Vector3(1.4f, 0.1f, 0.8f + i * len / 4));
                f.yaw = 90; f.phase = i * 1.7f;
                horseFigs.Add(f);
                i++;
            }
        }

        public Vector3 StablePoint => StableO + new Vector3(1.3f, 3.2f, 3.2f);

        // ------------------------------------------------------------------ weather
        void EnsureWeatherFx()
        {
            if (rain != null) return;
            rain = MakeFx("Rain", true);
            snow = MakeFx("Snow", false);
        }

        ParticleSystem MakeFx(string name, bool isRain)
        {
            var go = new GameObject(name);
            go.transform.position = new Vector3(-2f, 24f, 2f);
            go.transform.rotation = Quaternion.Euler(90, 0, 0);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = isRain ? 1.3f : 11f;
            main.startSpeed = isRain ? 22f : 2.2f;
            main.startSize = isRain ? 0.07f : 0.16f;
            main.maxParticles = isRain ? 1500 : 900;
            main.startColor = isRain ? new Color(0.75f, 0.85f, 1f, 0.45f) : new Color(1f, 1f, 1f, 0.9f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = isRain ? 700 : 90;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(40f, 30f, 1f);
            if (!isRain)
            {
                var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
                vel.x = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f); vel.y = new ParticleSystem.MinMaxCurve(0f, 0f); vel.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
            }
            // drops die when they reach the tavern (its room colliders), so it never rains indoors
            var col = ps.collision;
            col.enabled = true;
            col.type = ParticleSystemCollisionType.World;
            col.mode = ParticleSystemCollisionMode.Collision3D;
            col.quality = ParticleSystemCollisionQuality.Low;
            col.lifetimeLoss = 1f;
            col.bounce = 0f;
            col.dampen = 1f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.material = new Material(Shader.Find("Tavern/Glow"));
            r.renderMode = isRain ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            if (isRain) { r.lengthScale = 4f; r.velocityScale = 0.02f; }
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }

        Wx lastWx = (Wx)(-1);

        void UpdateWeather(float dt)
        {
            EnsureWeatherFx();
            var wx = Weather.Now(S);
            if (wx != lastWx)
            {
                lastWx = wx;
                var rr = rain.emission; rr.rateOverTime = wx == Wx.Storm ? 1300 : 700;
                if (wx == Wx.Rain || wx == Wx.Storm) { if (!rain.isPlaying) rain.Play(); } else rain.Stop();
                if (wx == Wx.Snow) { if (!snow.isPlaying) snow.Play(); } else snow.Stop();
                Sfx.I.rainLevel = wx == Wx.Storm ? 1f : wx == Wx.Rain ? 0.7f : 0f;
            }
            // keep the emitters above what the camera sees
            var c = cam.transform.position + cam.transform.forward * 60f;
            rain.transform.position = new Vector3(c.x, 24f, c.z);
            snow.transform.position = new Vector3(c.x, 24f, c.z);

            if (wx == Wx.Storm)
            {
                nextFlash -= dt;
                if (nextFlash <= 0) { nextFlash = 7f + (float)lifeRng.NextDouble() * 12f; flashT = 0.35f; Sfx.I.Play("thunder", 0.55f, 0.85f + (float)lifeRng.NextDouble() * 0.3f); }
            }
            if (flashT > 0)
            {
                flashT -= dt;
                float k = flashT > 0.25f || (flashT < 0.15f && flashT > 0.08f) ? 1f : 0f;
                sun.intensity = baseSun + k * 2.2f;
                mSky.color = new Color(1, 1, 1, 1) * (1f + k * 1.5f);
                if (flashT <= 0) { sun.intensity = baseSun; mSky.color = Color.white; }
            }
        }
    }
}
