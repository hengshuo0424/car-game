using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GaleRacing
{
    /// <summary>賽道場景（起跑燈、反射探針）。</summary>
    public class TrackScene : MonoBehaviour
    {
        public List<Material> startLights = new List<Material>();
        public ReflectionProbe probe;
        public void SetLights(int redCount, bool green)
        {
            for (int i = 0; i < startLights.Count; i++)
            {
                var m = startLights[i];
                if (green) MatLib.SetEmission(m, Color.green, 6f);
                else MatLib.SetEmission(m, Color.red, i < redCount ? 6f : 0f);
            }
        }
    }

    /// <summary>根據 TrackDef 程序化生成整個賽道世界：路面、路緣石、護欄、地形、場景物件、光線與天空。</summary>
    public static class TrackBuilder
    {
        const float RH = TrackData.ROAD_HALF, KW = TrackData.KERB_W, WO = TrackData.WALL_OFF, SK = TrackData.SKIRT_OFF, WH = TrackData.WALL_H;

        static GameObject MeshObj(string name, Mesh m, Material mat, Transform parent, bool collider = false, bool cast = true)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = cast ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = m;
            return go;
        }
        static GameObject MeshObj(string name, MeshBuilder mb, Material mat, Transform parent, bool collider = false, bool cast = true) => MeshObj(name, mb.ToMesh(name), mat, parent, collider, cast);

        static void Strip(MeshBuilder mb, TrackData T, Func<int, Vector3> A, Func<int, Vector3> B, float uMax, float vLen, Func<int, Vector3> want, Func<int, bool> skip = null)
        {
            int N = T.N; int reps = Mathf.Max(1, Mathf.RoundToInt(T.len / vLen)); int b0 = mb.Count;
            for (int i = 0; i <= N; i++) { int k = i % N; float vv = (float)i / N * reps; mb.AddV(A(k), new Vector2(0, vv)); mb.AddV(B(k), new Vector2(uMax, vv)); }
            Vector3 n0 = Vector3.Cross(mb.v[b0 + 2] - mb.v[b0], mb.v[b0 + 1] - mb.v[b0]);
            bool flip = Vector3.Dot(n0, want(0)) < 0;
            for (int i = 0; i < N; i++)
            {
                if (skip != null && skip(i)) continue; // 留缺口（例如髮夾彎內側護欄缺口）
                int a = b0 + 2 * i, b = a + 1, c = a + 2, d = a + 3;
                if (!flip) { mb.t.Add(a); mb.t.Add(c); mb.t.Add(b); mb.t.Add(c); mb.t.Add(d); mb.t.Add(b); }
                else { mb.t.Add(a); mb.t.Add(b); mb.t.Add(c); mb.t.Add(c); mb.t.Add(b); mb.t.Add(d); }
            }
        }

        public static TrackScene Build(TrackDef def, TrackData T, Light sun, Transform parentRoot)
        {
            var th = def.th;
            var root = new GameObject("Track_" + def.id); root.transform.SetParent(parentRoot, false);
            var cuts = def.cutJumps ? FindCuts(T) : new List<Cut>();
            bool Gap(int i, int side) { foreach (var c in cuts) { int d = Dw(T, i, c.apex); if (c.side == side && d >= -c.gapHalf && d <= c.gapHalf + EXIT_EXTRA) return true; } return false; }
            bool Filled(int i, int side) { foreach (var c in cuts) if (c.side == side && Mathf.Abs(Dw(T, i, c.apex)) <= c.kFill) return true; return false; }
            var scene = root.AddComponent<TrackScene>();
            SetupEnvironment(th, sun, root.transform);

            // ---------- 地面 ----------
            var gtex = ProcTex.Ground(th.ground);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.name = "Ground"; ground.transform.SetParent(root.transform, false);
            ground.transform.localScale = new Vector3(600, 1, 600); ground.transform.position = new Vector3((T.bmin.x + T.bmax.x) / 2, 0, (T.bmin.y + T.bmax.y) / 2);
            ground.GetComponent<MeshRenderer>().sharedMaterial = MatLib.Lit(Color.white, th.ground == "snow" ? 0.35f : 0.05f, 0, gtex, new Vector2(600, 600));

            // ---------- 路面 ----------
            var mbRoad = new MeshBuilder();
            Strip(mbRoad, T, i => T.P(i, -RH), i => T.P(i, RH), 1, 14, i => Vector3.up);
            var roadMat = MatLib.Lit(Color.white, th.night ? 0.55f : 0.12f, th.night ? 0.2f : 0, ProcTex.Asphalt(th.road, th.night, th.snow));
            MeshObj("Road", mbRoad, roadMat, root.transform, false, false);

            var mbCol = new MeshBuilder();
            Strip(mbCol, T, i => T.P(i, -WO - 0.3f, -0.02f), i => T.P(i, WO + 0.3f, -0.02f), 1, 10, i => Vector3.up);
            var col = MeshObj("RoadCollider", mbCol, roadMat, root.transform, true, false); col.GetComponent<MeshRenderer>().enabled = false;

            var mbKerb = new MeshBuilder();
            Strip(mbKerb, T, i => T.P(i, -RH - KW, 0.03f), i => T.P(i, -RH, 0.03f), 1, 3, i => Vector3.up);
            Strip(mbKerb, T, i => T.P(i, RH, 0.03f), i => T.P(i, RH + KW, 0.03f), 1, 3, i => Vector3.up);
            MeshObj("Kerbs", mbKerb, MatLib.Lit(Color.white, 0.3f, 0, ProcTex.Kerb(th.night)), root.transform, false, false);

            var shType = th.ground == "city" ? "concrete" : th.ground;
            var mbSh = new MeshBuilder();
            Strip(mbSh, T, i => T.P(i, -WO, -0.02f), i => T.P(i, -RH - KW, -0.02f), 1, 5, i => Vector3.up);
            Strip(mbSh, T, i => T.P(i, RH + KW, -0.02f), i => T.P(i, WO, -0.02f), 1, 5, i => Vector3.up);
            MeshObj("Shoulders", mbSh, MatLib.Lit(th.ground == "grass" ? new Color(0.87f, 0.92f, 0.8f) : Color.white, 0.05f, 0, ProcTex.Ground(shType)), root.transform, false, false);

            var mbSkirt = new MeshBuilder();
            // 路基坡寬隨路面高度加寬（約 1:1.25 的山坡，而不是高架路旁的懸崖）；
            // 但在彎道內側不超過該處的轉彎半徑，避免坡面在髮夾彎裡折疊交錯
            float Skirt(int i, int side)
            {
                float s = Mathf.Max(SK, WO + 0.5f + Mathf.Max(0f, T.pos[i].y) * 1.25f);
                float c = T.curv[i]; bool inner = side > 0 ? c > 0 : c < 0;
                if (inner && Mathf.Abs(c) > 1e-4f) s = Mathf.Min(s, Mathf.Max(SK, 1f / Mathf.Abs(c) - 1f));
                return s;
            }
            Strip(mbSkirt, T, i => T.Pabs(i, -Skirt(i, -1), -0.05f), i => T.P(i, -WO - 0.5f, -0.02f), 2.7f, 5, i => Vector3.up, i => Filled(i, -1));
            Strip(mbSkirt, T, i => T.P(i, WO + 0.5f, -0.02f), i => T.Pabs(i, Skirt(i, 1), -0.05f), 2.7f, 5, i => Vector3.up, i => Filled(i, 1));
            MeshObj("Embankment", mbSkirt, MatLib.Lit(Color.white, 0.05f, 0, gtex), root.transform, def.noWalls, false); // 沒護欄時路基要有碰撞，開出去才會沿山坡滑下

            // ---------- 護欄（含碰撞） ----------
            var wallTex = ProcTex.Wall(th.wall, out var wallEm);
            var wallMat = th.wall == "neon" ? MatLib.Emissive(Color.white, Color.white, 2.5f, wallTex, wallEm) : MatLib.Lit(Color.white, 0.25f, 0, wallTex);
            var mbWall = new MeshBuilder();
            foreach (int s in new[] { -1, 1 })
            {
                float inner = s * WO, outer = s * (WO + 0.5f);
                int ss = s;
                Strip(mbWall, T, i => T.P(i, inner, -0.5f), i => T.P(i, inner, WH), 1, 4, i => -T.right[i] * s, i => Gap(i, ss));
                Strip(mbWall, T, i => T.P(i, outer, -0.5f), i => T.P(i, outer, WH), 1, 4, i => T.right[i] * s, i => Gap(i, ss));
                Strip(mbWall, T, i => T.P(i, inner, WH), i => T.P(i, outer, WH), 0.1f, 4, i => Vector3.up, i => Gap(i, ss));
            }
            if (!def.noWalls) MeshObj("Walls", mbWall, wallMat, root.transform, true, true);
            var mbRail = new MeshBuilder();
            foreach (int s in new[] { -1, 1 })
            {
                float a = s * (WO - 0.05f), b = s * (WO + 0.55f);
                int ss = s;
                Strip(mbRail, T, i => T.P(i, a, WH), i => T.P(i, b, WH), 1, 4, i => Vector3.up, i => Gap(i, ss));
                Strip(mbRail, T, i => T.P(i, a, WH), i => T.P(i, a, WH - 0.12f), 1, 4, i => -T.right[i] * s, i => Gap(i, ss));
            }
            var railMat = th.wall == "neon" ? MatLib.Emissive(Color.cyan, ProcTex.Hex("#18f0ff"), 3f) : MatLib.Lit(new Color(0.85f, 0.85f, 0.87f), 0.7f, 0.8f);
            if (!def.noWalls) MeshObj("Rails", mbRail, railMat, root.transform, false, false);
            if (def.guardrail) Guardrails(T, root.transform, Gap);

            BuildStartGantry(T, th, root.transform, scene);
            BuildChevrons(T, th, root.transform);
            Scenery(def, T, root.transform);
            PhysicsProps.Build(def, T, root.transform);
            if (def.jumps) JumpRamps(def, T, root.transform);
            T.cutSide = new sbyte[T.N];
            foreach (var c in cuts) for (int d = -c.gapHalf; d <= c.gapHalf + EXIT_EXTRA; d++) T.cutSide[T.Wrap(c.apex + d)] = (sbyte)c.side;
            if (cuts.Count > 0) LeafSlopes(T, cuts, root.transform);
            if (def.iroha) IrohaSigns(T, th, root.transform);

            // 反射探針
            var pgo = new GameObject("ReflectionProbe"); pgo.transform.SetParent(root.transform, false); pgo.transform.position = T.P(0, 0, 6);
            var probe = pgo.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime; probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting; probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
            probe.size = new Vector3(4000, 600, 4000); probe.resolution = 128; probe.importance = 1; probe.farClipPlane = 1500;
            scene.probe = probe; probe.RenderProbe();
            return scene;
        }

        static void SetupEnvironment(Theme th, Light sun, Transform root)
        {
            var sky = new Material(Shader.Find("Skybox/Procedural"));
            sky.SetFloat("_SunSize", th.sunSize); sky.SetFloat("_AtmosphereThickness", th.atmosphere);
            sky.SetColor("_SkyTint", th.skyTint); sky.SetColor("_GroundColor", th.skyGround); sky.SetFloat("_Exposure", th.skyExposure);
            RenderSettings.skybox = sky;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = th.fog;
            RenderSettings.fogStartDistance = th.fogStart; RenderSettings.fogEndDistance = th.fogEnd;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = th.ambSky; RenderSettings.ambientEquatorColor = th.ambEquator; RenderSettings.ambientGroundColor = th.ambGround;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            sun.type = LightType.Directional; sun.color = th.sun; sun.intensity = th.sunIntensity; sun.shadows = LightShadows.Soft; sun.shadowStrength = th.night ? 0.5f : 0.85f;
            sun.transform.rotation = Quaternion.Euler(th.sunPitch, th.sunYaw, 0);
            RenderSettings.sun = sun;
            DynamicGI.UpdateEnvironment();

            // 後製：Bloom / ACES / 暗角
            var vgo = new GameObject("PostFX"); vgo.transform.SetParent(root, false);
            var vol = vgo.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 10;
            var prof = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = prof.Add<Bloom>(true); bloom.intensity.Override(th.bloom); bloom.threshold.Override(0.95f); bloom.scatter.Override(0.7f);
            var tm = prof.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.ACES);
            var ca = prof.Add<ColorAdjustments>(true); ca.postExposure.Override(th.postExposure); ca.saturation.Override(12f); ca.contrast.Override(8f);
            var vg = prof.Add<Vignette>(true); vg.intensity.Override(0.25f);
            vol.sharedProfile = prof;
        }

        static void BuildStartGantry(TrackData T, Theme th, Transform root, TrackScene scene)
        {
            var g = new GameObject("StartGantry"); g.transform.SetParent(root, false);
            g.transform.position = T.P(0, 0); g.transform.rotation = T.Rot(0);
            var line = new MeshBuilder();
            line.Quad(new Vector3(-RH, 0.035f, -0.9f), new Vector3(RH, 0.035f, -0.9f), new Vector3(RH, 0.035f, 0.9f), new Vector3(-RH, 0.035f, 0.9f), Vector3.up,
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
            MeshObj("StartLine", line, MatLib.Lit(Color.white, 0.3f, 0, ProcTex.Checker()), g.transform, false, false);
            var mb = new MeshBuilder();
            foreach (int s in new[] { -1, 1 }) mb.Box(new Vector3(s * 14, 4, 0), new Vector3(0.9f, 8, 0.9f), Quaternion.identity);
            mb.Box(new Vector3(0, 8.2f, 0), new Vector3(29, 1.8f, 1.0f), Quaternion.identity);
            mb.Box(new Vector3(0, 6.9f, -0.15f), new Vector3(9.2f, 0.9f, 0.6f), Quaternion.identity);
            MeshObj("Gantry", mb, MatLib.Lit(ProcTex.Hex("#2b2f3a"), 0.6f, 0.7f), g.transform, true, true);
            var banner = new MeshBuilder();
            banner.Box(new Vector3(0, 8.2f, 0), new Vector3(22, 1.5f, 1.08f), Quaternion.identity);
            MeshObj("Banner", banner, MatLib.Emissive(ProcTex.Hex("#ff6a2b"), ProcTex.Hex("#ff6a2b"), th.night ? 1.5f : 0.4f), g.transform, false, false);
            FontLib.Text3D("疾風賽道  START / FINISH", g.transform, new Vector3(0, 8.2f, -0.56f), Quaternion.identity, 1.0f, new Color(0.08f, 0.08f, 0.1f));
            FontLib.Text3D("疾風賽道  GALE CIRCUIT", g.transform, new Vector3(0, 8.2f, 0.56f), Quaternion.Euler(0, 180, 0), 1.0f, new Color(0.08f, 0.08f, 0.1f));
            for (int k = 0; k < 5; k++)
            {
                var lm = MatLib.Emissive(new Color(0.15f, 0.02f, 0.02f), Color.red, 0f);
                var s = new MeshBuilder(); s.Sphere(Vector3.zero, Vector3.one * 0.32f, Quaternion.identity, 12, 8);
                var go = MeshObj("StartLight" + k, s, lm, g.transform, false, false); go.transform.localPosition = new Vector3(-3.2f + k * 1.6f, 6.9f, -0.5f);
                scene.startLights.Add(lm);
            }
        }

        static void BuildChevrons(TrackData T, Theme th, Transform root)
        {
            var mbR = new MeshBuilder(); var mbL = new MeshBuilder();
            for (int i = 0; i < T.N; i += 14)
            {
                float k = T.curv[i]; if (Mathf.Abs(k) < 0.014f) continue;
                int outer = k > 0 ? -1 : 1; // 右彎 → 指示牌在左側
                Vector3 c = T.P(i, outer * (WO + 0.25f), WH + 0.65f), r = T.right[i], f = T.tan[i];
                var mb = k > 0 ? mbR : mbL;
                mb.Quad(c - r * 1.1f - Vector3.up * 0.55f, c + r * 1.1f - Vector3.up * 0.55f, c + r * 1.1f + Vector3.up * 0.55f, c - r * 1.1f + Vector3.up * 0.55f, -f,
                    new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
                mb.Box(c + f * 0.08f - Vector3.up * 0.2f, new Vector3(0.1f, 1.3f, 0.1f), Quaternion.identity);
            }
            float e = th.night ? 0.8f : 0.08f;
            var texR = ProcTex.Chevron(true); var texL = ProcTex.Chevron(false);
            MeshObj("ChevronsR", mbR, MatLib.Emissive(Color.white, Color.white, e, texR, texR), root, false, true);
            MeshObj("ChevronsL", mbL, MatLib.Emissive(Color.white, Color.white, e, texL, texL), root, false, true);
        }

        // ================= 場景物件 =================
        /// <summary>
        /// 內線跳坡：在每個髮夾彎（半徑 &lt; 36 m 的曲率峰值）頂點前的內側放一座跳台。
        /// 斷面：靠路中央那側是緩坡（從側面滑上去不會卡住），頂面沿行進方向從 0 升到 1.1 m，末端垂直落下 → 走內線會飛越彎心。
        /// 起跑區附近不放。紅白條紋、有碰撞。
        /// </summary>
        static void JumpRamps(TrackDef def, TrackData T, Transform root)
        {
            var mb = new MeshBuilder(); int last = -10000, count = 0;
            const int L = 10; const float H = 1.1f, a = 2.6f, aTop = 4.4f, b = 8.4f;
            for (int i = 60; i < T.N - 80; i++)
            {
                float c = Mathf.Abs(T.curv[i]); if (c < 1f / 36f || i - last < 90) continue;
                bool peak = true; for (int o = -20; o <= 20 && peak; o++) if (Mathf.Abs(T.curv[T.Wrap(i + o)]) > c) peak = false;
                if (!peak) continue;
                last = i; count++;
                float s = Mathf.Sign(T.curv[i]); // curv > 0 右彎 → 內側在右邊（+lat）
                int s0 = i - L - 2;
                for (int k = 0; k < L; k++)
                {
                    int j0 = T.Wrap(s0 + k), j1 = T.Wrap(s0 + k + 1);
                    float h0 = H * k / L, h1 = H * (k + 1) / L;
                    Vector3 r0 = T.right[j0] * s;
                    // 頂面
                    mb.Quad(T.P(j0, s * aTop, h0), T.P(j0, s * b, h0), T.P(j1, s * b, h1), T.P(j1, s * aTop, h1), Vector3.up);
                    // 靠路中央的緩坡
                    mb.Quad(T.P(j0, s * a, -0.02f), T.P(j0, s * aTop, h0), T.P(j1, s * aTop, h1), T.P(j1, s * a, -0.02f), Vector3.up - r0 * 0.5f);
                    // 外側立面（靠護欄）
                    mb.Quad(T.P(j0, s * b, -0.05f), T.P(j0, s * b, h0), T.P(j1, s * b, h1), T.P(j1, s * b, -0.05f), r0);
                }
                // 末端落差面（面向前進方向）
                int je = T.Wrap(s0 + L);
                mb.Quad(T.P(je, s * a, -0.05f), T.P(je, s * b, -0.05f), T.P(je, s * b, H), T.P(je, s * aTop, H), T.tan[je]);
                { int t0 = mb.AddV(T.P(je, s * a, -0.05f), Vector2.zero), t1 = mb.AddV(T.P(je, s * aTop, -0.05f), Vector2.right), t2 = mb.AddV(T.P(je, s * aTop, H), Vector2.one); mb.Tri(t0, t1, t2, T.tan[je]); } // 緩坡末端的三角形
            }
            if (count == 0) return;
            var mat = MatLib.Lit(Color.white, 0.3f, 0, ProcTex.Kerb(def.th.night));
            MeshObj("JumpRamps", mb, mat, root, true, true);
        }

        // ===================== 山道切彎（護欄缺口 → 落葉山坡 → 下一層路面） =====================
        struct Cut { public int apex, side, kFill, gapHalf; }
        const int GAP_MIN = 20, GAP_MAX = 32, EXIT_EXTRA = 15; // 切彎區：起跳只能在髮夾彎本身（彎心前約 20~32 m）；出彎側缺口多 15 m，落在實心山坡上都回得了路面
        static int Dw(TrackData T, int i, int j) { int d = i - j; int n = T.N; d = ((d % n) + n) % n; return d > n / 2 ? d - n : d; }

        /// <summary>找髮夾彎（半徑 &lt; 25 m 的曲率峰值），並量出兩側路段可以用山坡相連的範圍（內緣相距 ≤ 32 m）。</summary>
        static List<Cut> FindCuts(TrackData T)
        {
            var list = new List<Cut>(); int last = -100000;
            for (int i = 0; i < T.N; i++)
            {
                float c = Mathf.Abs(T.curv[i]); if (c < 1f / 25f || i - last < 100) continue;
                bool peak = true; for (int o = -25; o <= 25 && peak; o++) if (Mathf.Abs(T.curv[T.Wrap(i + o)]) > c) peak = false;
                if (!peak) continue;
                // 較寬的髮夾彎曲率會有前後兩個峰值 → 往兩側擴展到彎道結束，取中點當真正的彎心
                int a0 = i, a1 = i;
                while (Mathf.Abs(T.curv[T.Wrap(a0 - 1)]) > 1f / 40f && i - a0 < 120) a0--;
                while (Mathf.Abs(T.curv[T.Wrap(a1 + 1)]) > 1f / 40f && a1 - i < 120) a1++;
                last = a1;                                   // 同一個彎的第二個峰值不再重複
                int apex = T.Wrap((a0 + a1) / 2);
                // 只在下坡髮夾彎開缺口：出彎（+20 m）要比進彎（-20 m）低 2 m 以上，否則飛過去會撞上坡
                if (T.pos[T.Wrap(apex - 20)].y - T.pos[T.Wrap(apex + 20)].y < 2f) continue;
                int s = T.curv[apex] > 0 ? 1 : -1, k = 1;
                for (; k < 400; k++)
                {
                    Vector3 a = T.P(apex - k, s * (WO + 0.3f)), b = T.P(apex + k, s * (WO + 0.3f)); a.y = b.y = 0;
                    if ((a - b).magnitude > 36f) break;
                }
                list.Add(new Cut { apex = apex, side = s, kFill = k - 1, gapHalf = Mathf.Clamp((a1 - a0) / 2 - 3, GAP_MIN, GAP_MAX) });
            }
            return list;
        }

        /// <summary>
        /// 髮夾彎內側的落葉山坡：把進彎路段與出彎路段的內緣一對一連起來（彎心前 k m ↔ 彎心後 k m），
        /// 形成從上層路面斜下到下層路面的山坡（有碰撞、低抓地力的落葉）。
        /// 碰撞體名稱「LeafSlope」→ CarController 會偵測並套用落葉抓地力。
        /// </summary>
        static void LeafSlopes(TrackData T, List<Cut> cuts, Transform root)
        {
            var mb = new MeshBuilder(); var deco = new MeshBuilder();
            foreach (var c in cuts)
            {
                float lat = c.side * (WO + 0.3f); int solid = c.gapHalf + EXIT_EXTRA;
                for (int k = 0; k < c.kFill; k++)
                {
                    var mb0 = mb; mb = k < solid ? mb0 : deco;   // 近處實心、遠處只是山景
                    Vector3 a0 = T.P(c.apex - k, lat, -0.03f), a1 = T.P(c.apex - k - 1, lat, -0.03f);
                    Vector3 b0 = T.P(c.apex + k, lat, -0.03f), b1 = T.P(c.apex + k + 1, lat, -0.03f);
                    int i0 = mb.AddV(a0, new Vector2(a0.x, a0.z) / 7f), i1 = mb.AddV(a1, new Vector2(a1.x, a1.z) / 7f);
                    int i2 = mb.AddV(b1, new Vector2(b1.x, b1.z) / 7f), i3 = mb.AddV(b0, new Vector2(b0.x, b0.z) / 7f);
                    if (k > 0) mb.Tri(i0, i1, i2, Vector3.up); else mb.Tri(i1, i2, i0, Vector3.up);
                    mb.Tri(i0, i2, i3, Vector3.up);
                    mb = mb0;
                }
            }
            var mat = MatLib.Lit(new Color(0.86f, 0.52f, 0.24f), 0.08f, 0, ProcTex.Ground("grass"));
            var go = MeshObj("LeafSlope", mb, mat, root, true, true);
            go.name = "LeafSlope"; // CarController 依名稱判斷落葉路面
            if (deco.Count > 0) MeshObj("Hillside", deco, mat, root, false, true);

        }

        static readonly string IROHA = "いろはにほへとちりぬるをわかよたれそつねならむうゐのおくやまけふこえてあさきゆめみしゑひもせす";
        /// <summary>每個彎（半徑 &lt; 60 m）前方外側立一面字牌，依序寫上「いろは…」一個字與彎道編號。</summary>
        static void IrohaSigns(TrackData T, Theme th, Transform root)
        {
            var board = new MeshBuilder(); var frame = new MeshBuilder(); var pole = new MeshBuilder();
            int last = -100000, n = 0;
            for (int i = 0; i < T.N; i++)
            {
                float c = Mathf.Abs(T.curv[i]); if (c < 1f / 60f || i - last < 70) continue;
                bool peak = true; for (int o = -25; o <= 25 && peak; o++) if (Mathf.Abs(T.curv[T.Wrap(i + o)]) > c) peak = false;
                if (!peak) continue;
                last = i;
                int s = T.curv[i] > 0 ? 1 : -1, j = T.Wrap(i - 30);
                Vector3 basePos = T.P(j, -s * (WO + 2.2f));            // 彎道外側、護欄外
                var rot = Quaternion.LookRotation(T.tan[j]);           // 面向來車
                pole.Cylinder(basePos + Vector3.up * 1.3f, Quaternion.identity, 0.07f, 0.07f, 2.6f, 8);
                Vector3 center = basePos + Vector3.up * 3.1f;
                frame.Box(center + T.tan[j] * 0.03f, new Vector3(1.6f, 1.6f, 0.06f), rot);
                board.Box(center - T.tan[j] * 0.01f, new Vector3(1.45f, 1.45f, 0.06f), rot);
                FontLib.Text3D(IROHA[n % IROHA.Length].ToString(), root, center - T.tan[j] * 0.06f + Vector3.up * 0.12f, rot, 0.95f, Color.white);
                FontLib.Text3D((n + 1).ToString(), root, center - T.tan[j] * 0.06f - Vector3.up * 0.5f, rot, 0.28f, new Color(0.85f, 0.92f, 1f));
                n++;
            }
            if (n == 0) return;
            MeshObj("IrohaPoles", pole, MatLib.Lit(new Color(0.6f, 0.62f, 0.66f), 0.5f, 0.7f), root, false, true);
            MeshObj("IrohaFrames", frame, MatLib.Lit(Color.white, 0.4f), root, false, true);
            MeshObj("IrohaBoards", board, MatLib.Lit(ProcTex.Hex("#1f4fa8"), 0.35f), root, false, true);
        }

        /// <summary>
        /// 山道鋼製護欄（W 型鋼板＋立柱）：取代紅白水泥護牆，高約 0.8 m、有碰撞。
        /// 髮夾彎切彎區（gap）不裝，保留飛越彎心的缺口。
        /// </summary>
        static void Guardrails(TrackData T, Transform root, Func<int, int, bool> gap)
        {
            var beam = new MeshBuilder(); var col = new MeshBuilder(); var posts = new MeshBuilder();
            const float yLo = 0.42f, yHi = 0.82f, back = 0.12f;
            foreach (int s in new[] { -1, 1 })
            {
                int ss = s; float lat = s * WO, latB = s * (WO + back);
                Func<int, bool> skip = i => gap(i, ss);
                // 鋼板正面（中間凹一道，做出 W 型的明暗）、背面、上緣
                Strip(beam, T, i => T.P(i, lat, yLo), i => T.P(i, lat + s * 0.05f, (yLo + yHi) / 2), 1, 4, i => -T.right[i] * ss, skip);
                Strip(beam, T, i => T.P(i, lat + s * 0.05f, (yLo + yHi) / 2), i => T.P(i, lat, yHi), 1, 4, i => -T.right[i] * ss, skip);
                Strip(beam, T, i => T.P(i, latB, yLo), i => T.P(i, latB, yHi), 1, 4, i => T.right[i] * ss, skip);
                Strip(beam, T, i => T.P(i, lat, yHi), i => T.P(i, latB, yHi), 0.1f, 4, i => Vector3.up, skip);
                // 碰撞面（看不見）：從路面下到護欄頂，正反兩面
                Strip(col, T, i => T.P(i, lat, -0.4f), i => T.P(i, lat, yHi + 0.05f), 1, 4, i => -T.right[i] * ss, skip);
                Strip(col, T, i => T.P(i, latB, -0.4f), i => T.P(i, latB, yHi + 0.05f), 1, 4, i => T.right[i] * ss, skip);
                // 立柱：每 4 m 一支
                for (int i = 0; i < T.N; i += 4)
                    if (!gap(i, s)) posts.Box(T.P(i, s * (WO + back + 0.08f), 0.38f), new Vector3(0.12f, 0.9f, 0.12f), T.Rot(i));
            }
            var steel = MatLib.Lit(new Color(0.78f, 0.8f, 0.82f), 0.65f, 0.85f);
            MeshObj("Guardrail", beam, steel, root, false, true);
            MeshObj("GuardrailPosts", posts, MatLib.Lit(new Color(0.6f, 0.62f, 0.65f), 0.5f, 0.8f), root, false, true);
            var c = MeshObj("GuardrailCollider", col, steel, root, true, false); c.GetComponent<MeshRenderer>().enabled = false;
        }

        static void Scenery(TrackDef def, TrackData T, Transform root)
        {
            var th = def.th; var R = new System.Random(def.id.GetHashCode() & 0x7fffffff);
            float Rf() => (float)R.NextDouble();
            Vector2 C = (T.bmin + T.bmax) * 0.5f;
            void Place(int count, float area, float minD, Action<float, float> fn, float maxD = 1e9f)
            {
                int n = 0, tries = 0;
                while (n < count && tries < count * 25)
                {
                    tries++; float x = C.x + (Rf() * 2 - 1) * area, z = C.y + (Rf() * 2 - 1) * area; float d = T.Dist(x, z);
                    if (d < minD || d > maxD) continue; fn(x, z); n++;
                }
            }
            switch (th.ground)
            {
                case "grass":
                    {
                        var trunk = new MeshBuilder(); var leaves = new[] { new MeshBuilder(), new MeshBuilder(), new MeshBuilder() };
                        Place(420, 820, 30, (x, z) => { float s = 0.8f + Rf() * 0.9f; trunk.Cylinder(new Vector3(x, 1.5f * s, z), Quaternion.identity, 0.42f * s, 0.28f * s, 3 * s, 6); leaves[R.Next(3)].Sphere(new Vector3(x, 3.8f * s, z), Vector3.one * 2.5f * s * (0.9f + Rf() * 0.4f), Quaternion.Euler(0, Rf() * 360, 0), 7, 5); });
                        MeshObj("Trunks", trunk, MatLib.Lit(ProcTex.Hex("#6b4a2b"), 0.1f), root);
                        string[] lc = { "#3f7a2a", "#5a8f30", "#2f6524" };
                        for (int i = 0; i < 3; i++) MeshObj("Leaves" + i, leaves[i], MatLib.Lit(ProcTex.Hex(lc[i]), 0.15f), root);
                        var hills = new MeshBuilder();
                        Place(24, 1300, 220, (x, z) =>
                        {
                            float s = 80 + Rf() * 160, hy = 0.22f + Rf() * 0.2f, sz = 0.8f + Rf() * 0.5f;
                            // 山丘最大水平半徑 = s * max(1, sz)；露出地面的範圍必須離賽道中心線 40 m 以上
                            float maxS = (T.Dist(x, z) - 40f) / Mathf.Max(1f, sz);
                            if (s > maxS) s = maxS;
                            if (s < 40) return;
                            hills.Sphere(new Vector3(x, -s * 0.12f, z), new Vector3(s, s * hy, s * sz), Quaternion.Euler(0, Rf() * 360, 0), 14, 8);
                        });
                        MeshObj("Hills", hills, MatLib.Lit(ProcTex.Hex("#4f7a30"), 0.05f), root, false, false);
                        var flowers = new[] { new MeshBuilder(), new MeshBuilder() };
                        Place(300, 600, 16, (x, z) => flowers[R.Next(2)].Sphere(new Vector3(x, 0.15f, z), Vector3.one * (0.25f + Rf() * 0.2f), Quaternion.identity, 5, 3), 60);
                        MeshObj("FlowersY", flowers[0], MatLib.Lit(ProcTex.Hex("#ffd23f"), 0.2f), root, false, false);
                        MeshObj("FlowersP", flowers[1], MatLib.Lit(ProcTex.Hex("#ff6fa8"), 0.2f), root, false, false);
                        Clouds(R, root, Color.white); Grandstand(T, root, 40, -1); Billboards(T, th, root);
                        break;
                    }
                case "sand":
                    {
                        var mesaA = new MeshBuilder(); var mesaB = new MeshBuilder();
                        Place(32, 1250, 110, (x, z) =>
                        {
                            float r = 30 + Rf() * 70, h = 30 + Rf() * 80, sz = 0.7f + Rf() * 0.6f; var rot = Quaternion.Euler(0, Rf() * 360, 0);
                            r = Mathf.Min(r, T.Dist(x, z) - 45f); // 台地邊緣離賽道中心線至少 45 m
                            if (r < 15) return;
                            int layers = 4; for (int l = 0; l < layers; l++) { float y0 = h * l / layers, rr = r * (1 - 0.15f * l / layers); var mb = l % 2 == 0 ? mesaA : mesaB; mb.Cylinder(new Vector3(x, y0 + h / layers / 2 - 2, z), rot, rr, rr * 0.96f, h / layers, 8); }
                        });
                        MeshObj("MesasA", mesaA, MatLib.Lit(ProcTex.Hex("#c9743f"), 0.05f), root);
                        MeshObj("MesasB", mesaB, MatLib.Lit(ProcTex.Hex("#a9502c"), 0.05f), root);
                        var cactus = new MeshBuilder();
                        Place(160, 700, 26, (x, z) =>
                        {
                            float s = 0.8f + Rf() * 0.8f; var b = new Vector3(x, 0, z); var rot = Quaternion.Euler(0, Rf() * 360, 0);
                            cactus.Cylinder(b + Vector3.up * 2 * s, rot, 0.42f * s, 0.35f * s, 4 * s, 8);
                            cactus.Cylinder(b + rot * new Vector3(0.45f, 1.45f, 0) * s, rot * Quaternion.Euler(0, 0, 90), 0.22f * s, 0.22f * s, 1.0f * s, 6);
                            cactus.Cylinder(b + rot * new Vector3(0.85f, 2.1f, 0) * s, rot, 0.22f * s, 0.2f * s, 1.3f * s, 6);
                            cactus.Cylinder(b + rot * new Vector3(-0.4f, 2.05f, 0) * s, rot * Quaternion.Euler(0, 0, 90), 0.2f * s, 0.2f * s, 0.9f * s, 6);
                            cactus.Cylinder(b + rot * new Vector3(-0.75f, 2.6f, 0) * s, rot, 0.2f * s, 0.18f * s, 1.1f * s, 6);
                        });
                        MeshObj("Cacti", cactus, MatLib.Lit(ProcTex.Hex("#3f7a3a"), 0.2f), root);
                        var rocks = new MeshBuilder();
                        Place(200, 800, 18, (x, z) => { float s = 0.6f + Rf() * 3.5f; rocks.Sphere(new Vector3(x, s * 0.25f, z), new Vector3(s, s * (0.5f + Rf() * 0.5f), s * (0.7f + Rf() * 0.6f)), Quaternion.Euler(0, Rf() * 360, 0), 6, 4); });
                        MeshObj("Rocks", rocks, MatLib.Lit(ProcTex.Hex("#8a5a3a"), 0.1f), root);
                        Clouds(R, root, ProcTex.Hex("#ffe0c0")); Grandstand(T, root, 40, -1); Billboards(T, th, root);
                        break;
                    }
                case "city":
                    {
                        var winTex = ProcTex.Windows(out var winEm);
                        var bmats = new[] { "#2a2f3d", "#383040", "#23303a" };
                        var bm = new[] { new MeshBuilder(), new MeshBuilder(), new MeshBuilder() };
                        var neonCols = new[] { "#ff2fa8", "#18f0ff", "#ffe600", "#7c3aed", "#22ff88" };
                        var neon = new MeshBuilder[neonCols.Length]; for (int i = 0; i < neon.Length; i++) neon[i] = new MeshBuilder();
                        void Building(float x, float z, float w, float d, float h, float ry)
                        {
                            var rot = Quaternion.Euler(0, ry, 0);
                            bm[R.Next(3)].Box(new Vector3(x, h / 2, z), new Vector3(w, h, d), rot, 16);
                            if (Rf() < 0.4f) neon[R.Next(neon.Length)].Box(new Vector3(x, h + 0.3f, z), new Vector3(w * 0.9f, 0.6f, d * 0.9f), rot);
                            if (Rf() < 0.3f) neon[R.Next(neon.Length)].Box(new Vector3(x, h * (0.3f + Rf() * 0.5f), z), new Vector3(w * 1.02f, 0.5f, d * 1.02f), rot);
                        }
                        for (int i = 0; i < T.N; i += 24)
                            foreach (int s in new[] { -1, 1 })
                            {
                                float w = 14 + Rf() * 14, d = 14 + Rf() * 14, h = 18 + Rf() * 100;
                                float off = s * (WO + 14 + Mathf.Max(w, d) / 2 + Rf() * 8); var p = T.Pabs(i, off, 0);
                                if (T.Dist(p.x, p.z) < WO + 6 + Mathf.Max(w, d) * 0.72f) continue;
                                Building(p.x, p.z, w, d, h, T.head[i] * Mathf.Rad2Deg);
                            }
                        Place(130, 900, 70, (x, z) => Building(x, z, 18 + Rf() * 25, 18 + Rf() * 25, 30 + Rf() * 160, Rf() * 20));
                        for (int i = 0; i < 3; i++) MeshObj("Buildings" + i, bm[i], MatLib.Emissive(ProcTex.Hex(bmats[i]) * 1.6f, Color.white, 1.4f, winTex, winEm), root);
                        for (int i = 0; i < neon.Length; i++) if (neon[i].Count > 0) MeshObj("Neon" + i, neon[i], MatLib.Emissive(ProcTex.Hex(neonCols[i]), ProcTex.Hex(neonCols[i]), 4f), root, false, false);
                        var poles = new MeshBuilder(); var heads = new MeshBuilder();
                        for (int i = 0; i < T.N; i += 32)
                            foreach (int s in new[] { -1, 1 })
                            {
                                var p = T.P(i, s * (WO + 1.2f)); poles.Cylinder(p + Vector3.up * 4, Quaternion.identity, 0.16f, 0.12f, 8, 6);
                                poles.Box(T.P(i, s * (WO + 0.3f), 8), new Vector3(0.12f, 0.12f, 1.8f), T.Rot(i) * Quaternion.Euler(0, 90, 0));
                                heads.Box(T.P(i, s * (WO - 0.6f), 7.9f), new Vector3(1.6f, 0.18f, 0.5f), T.Rot(i) * Quaternion.Euler(0, 90, 0));
                            }
                        MeshObj("LampPoles", poles, MatLib.Lit(ProcTex.Hex("#1b1c21"), 0.4f, 0.6f), root);
                        MeshObj("LampHeads", heads, MatLib.Emissive(Color.white, ProcTex.Hex("#ffe6b0"), 5f), root, false, false);
                        Billboards(T, th, root);
                        break;
                    }
                case "snow":
                    {
                        var trunk = new MeshBuilder(); var cone = new MeshBuilder(); var cap = new MeshBuilder();
                        Place(460, 820, 28, (x, z) =>
                        {
                            float s = 0.8f + Rf() * 1.0f; var rot = Quaternion.Euler(0, Rf() * 360, 0);
                            trunk.Cylinder(new Vector3(x, 0.8f * s, z), rot, 0.35f * s, 0.25f * s, 1.6f * s, 6);
                            cone.Cylinder(new Vector3(x, 4.2f * s, z), rot, 2.4f * s, 0, 6.5f * s, 8);
                            cap.Cylinder(new Vector3(x, 6.4f * s, z), rot, 1.25f * s, 0, 2.6f * s, 8);
                        });
                        MeshObj("Trunks", trunk, MatLib.Lit(ProcTex.Hex("#5a3e28"), 0.1f), root);
                        MeshObj("Pines", cone, MatLib.Lit(ProcTex.Hex("#1f4d3a"), 0.15f), root);
                        MeshObj("PineSnow", cap, MatLib.Lit(ProcTex.Hex("#f6f9ff"), 0.4f), root);
                        var mtn = new MeshBuilder(); var mtnTop = new MeshBuilder();
                        Place(36, 1500, 380, (x, z) =>
                        {
                            float h = 180 + Rf() * 320, r = h * (0.9f + Rf() * 0.6f); var rot = Quaternion.Euler(0, Rf() * 360, 0);
                            // 山腳半徑不能碰到賽道：離賽道中心線至少保留 90 m（護欄外再留空地），太大就等比例縮小
                            float maxR = T.Dist(x, z) - 90f;
                            if (r > maxR) { float k = maxR / r; r *= k; h *= k; }
                            if (h < 60) return;
                            mtn.Cylinder(new Vector3(x, h / 2 - 5, z), rot, r, 0, h, 9, false);
                            mtnTop.Cylinder(new Vector3(x, h * 0.78f - 5, z), rot, r * 0.45f * 1.03f, 0, h * 0.45f * 1.01f, 9, false);
                        });
                        MeshObj("Mountains", mtn, MatLib.Lit(ProcTex.Hex("#6d7f99"), 0.1f), root, false, false);
                        MeshObj("MountainSnow", mtnTop, MatLib.Lit(ProcTex.Hex("#f4f8ff"), 0.3f), root, false, false);
                        var rocks = new MeshBuilder();
                        Place(110, 700, 18, (x, z) => { float s = 1 + Rf() * 3; rocks.Sphere(new Vector3(x, s * 0.25f, z), new Vector3(s, s * 0.6f, s), Quaternion.Euler(0, Rf() * 360, 0), 6, 4); });
                        MeshObj("SnowRocks", rocks, MatLib.Lit(ProcTex.Hex("#e9eef6"), 0.3f), root);
                        Grandstand(T, root, 40, -1); Billboards(T, th, root);
                        break;
                    }
            }
        }

        static void Clouds(System.Random R, Transform root, Color c)
        {
            var mb = new MeshBuilder(); float Rf() => (float)R.NextDouble();
            for (int k = 0; k < 26; k++)
            {
                float cx = (Rf() * 2 - 1) * 1200, cz = (Rf() * 2 - 1) * 1200, cy = 170 + Rf() * 90;
                for (int j = 0; j < 6; j++) { float s = 18 + Rf() * 22; mb.Sphere(new Vector3(cx + (Rf() - 0.5f) * 70, cy + (Rf() - 0.5f) * 10, cz + (Rf() - 0.5f) * 40), new Vector3(s * 1.4f, s * 0.6f, s), Quaternion.identity, 8, 5); }
            }
            MeshObj("Clouds", mb, MatLib.Emissive(c, c, 0.35f), root, false, false);
        }

        static void Grandstand(TrackData T, Transform root, int i, int side)
        {
            var g = new GameObject("Grandstand"); g.transform.SetParent(root, false);
            g.transform.position = T.Pabs(i, side * 36, 0);
            g.transform.rotation = Quaternion.LookRotation(-T.right[i] * side); // 正面 (+Z) 朝向賽道
            var crowd = new MeshBuilder();
            for (int k = 0; k < 6; k++) crowd.Box(new Vector3(0, 0.45f + k * 0.9f, -k * 1.8f), new Vector3(70, 0.9f, 1.8f), Quaternion.identity, 6);
            MeshObj("Crowd", crowd, MatLib.Lit(Color.white, 0.1f, 0, ProcTex.Crowd()), g.transform, true);
            var roof = new MeshBuilder();
            roof.Box(new Vector3(0, 8.6f, -4.5f), new Vector3(72, 0.4f, 13), Quaternion.Euler(-4, 0, 0));
            for (int x = -33; x <= 33; x += 11) roof.Box(new Vector3(x, 4.3f, -10), new Vector3(0.4f, 8.6f, 0.4f), Quaternion.identity);
            MeshObj("Roof", roof, MatLib.Lit(new Color(0.94f, 0.94f, 0.94f), 0.5f, 0.3f), g.transform);
        }

        static void Billboards(TrackData T, Theme th, Transform root)
        {
            var texts = th.night
                ? new[] { ("霓虹", "NEON NIGHTS", "#7c3aed"), ("TURBO", "MAX POWER", "#0e7490"), ("夜城", "MIDNIGHT RUN", "#be123c"), ("疾風", "GALE CIRCUIT", "#ff6a2b") }
                : new[] { ("疾風賽道", "GALE CIRCUIT", "#ff6a2b"), ("TURBO", "MAX POWER", "#1d4ed8"), ("極速", "SPEED KING", "#be123c"), ("NITRO", "BOOST", "#111827") };
            int placed = 0;
            for (int i = 40; i < T.N && placed < texts.Length; i += T.N / (texts.Length + 1))
            {
                int ii = i; for (int o = 0; o < 80; o++) if (Mathf.Abs(T.curv[T.Wrap(i + o)]) < 0.004f) { ii = T.Wrap(i + o); break; }
                int s = placed % 2 == 0 ? -1 : 1; var p = T.Pabs(ii, s * 32, 0);
                if (T.Dist(p.x, p.z) < 28) continue;
                var g = new GameObject("Billboard"); g.transform.SetParent(root, false); g.transform.position = p;
                g.transform.rotation = Quaternion.LookRotation(T.right[ii] * s); // +Z 背向賽道 → 文字面向賽道
                var (t1, t2, c) = texts[placed];
                var frame = new MeshBuilder(); frame.Box(new Vector3(0, 9, 0.25f), new Vector3(16.4f, 8.4f, 0.4f), Quaternion.identity);
                foreach (int x in new[] { -5, 5 }) frame.Box(new Vector3(x, 2.5f, 0.3f), new Vector3(0.5f, 5, 0.5f), Quaternion.identity);
                MeshObj("Frame", frame, MatLib.Lit(ProcTex.Hex("#1b1c21"), 0.4f, 0.5f), g.transform, true);
                var panel = new MeshBuilder(); panel.Box(new Vector3(0, 9, 0), new Vector3(16, 8, 0.1f), Quaternion.identity);
                var col = ProcTex.Hex(c);
                MeshObj("Panel", panel, MatLib.Emissive(col, col, th.night ? 2.5f : 0.3f), g.transform, false, true);
                FontLib.Text3D(t1, g.transform, new Vector3(0, 9.8f, -0.1f), Quaternion.identity, 3.2f, Color.white);
                FontLib.Text3D(t2, g.transform, new Vector3(0, 7.0f, -0.1f), Quaternion.identity, 1.2f, new Color(1, 1, 1, 0.85f));
                placed++;
            }
        }
    }
}
