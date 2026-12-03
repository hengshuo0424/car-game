using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GaleRacing
{
    public class CarSpec
    {
        public string id, name, en, desc;
        public float mass, torque, grip, cd, down, a, b, track, rF, rR, wF, wR, steer, brake, eyeY;
        public float[] stats;
        public Vector3 colCenter, colSize;
    }

    /// <summary>程序化建立 3D 立體車輛模型與 WheelCollider 物理。</summary>
    public static class CarFactory
    {
        public static readonly CarSpec[] Specs =
        {
            new CarSpec { id = "gt", name = "GT 超跑", en = "GT SUPERCAR", desc = "均衡全能・高速穩定", mass = 1350, torque = 520, grip = 1.0f, cd = 0.40f, down = 0.7f, a = 1.30f, b = 1.35f, track = 0.84f, rF = 0.34f, rR = 0.35f, wF = 0.27f, wR = 0.30f, steer = 34, brake = 2600, eyeY = 1.12f, stats = new[] { 0.85f, 0.8f, 0.8f }, colCenter = new Vector3(0, 0.68f, 0), colSize = new Vector3(1.9f, 0.6f, 4.5f) },
            new CarSpec { id = "muscle", name = "美式肌肉車", en = "MUSCLE", desc = "暴力扭力・甩尾之王", mass = 1600, torque = 720, grip = 0.92f, cd = 0.60f, down = 0.2f, a = 1.45f, b = 1.40f, track = 0.88f, rF = 0.36f, rR = 0.37f, wF = 0.28f, wR = 0.33f, steer = 34, brake = 2800, eyeY = 1.2f, stats = new[] { 0.8f, 0.95f, 0.6f }, colCenter = new Vector3(0, 0.7f, 0), colSize = new Vector3(2.0f, 0.6f, 5.0f) },
            // ---------- GT 賽車（原創設計） ----------
            new CarSpec { id = "gt3", name = "GT3 賽車", en = "GT3 RACER", desc = "寬體大尾翼・高轉自然進氣 V8", mass = 1250, torque = 560, grip = 1.10f, cd = 0.48f, down = 1.5f, a = 1.35f, b = 1.40f, track = 0.85f, rF = 0.34f, rR = 0.35f, wF = 0.27f, wR = 0.30f, steer = 32, brake = 3000, eyeY = 1.02f, stats = new[] { 0.85f, 0.85f, 0.9f }, colCenter = new Vector3(0, 0.62f, 0), colSize = new Vector3(2.0f, 0.55f, 4.6f) },
            new CarSpec { id = "gt1", name = "GT1 耐久賽車", en = "GT1 ENDURANCE", desc = "長尾低趴・雙渦輪 V8・極速型", mass = 1150, torque = 620, grip = 1.08f, cd = 0.42f, down = 1.8f, a = 1.45f, b = 1.35f, track = 0.85f, rF = 0.34f, rR = 0.35f, wF = 0.27f, wR = 0.30f, steer = 30, brake = 3100, eyeY = 0.98f, stats = new[] { 0.95f, 0.9f, 0.85f }, colCenter = new Vector3(0, 0.58f, -0.05f), colSize = new Vector3(2.0f, 0.5f, 5.0f) },
            new CarSpec { id = "gt4", name = "GT4 輕量跑車", en = "GT4 LIGHTWEIGHT", desc = "中置引擎・水平對臥六缸・靈活", mass = 1180, torque = 450, grip = 1.05f, cd = 0.40f, down = 0.9f, a = 1.25f, b = 1.25f, track = 0.79f, rF = 0.32f, rR = 0.33f, wF = 0.25f, wR = 0.28f, steer = 35, brake = 2600, eyeY = 1.06f, stats = new[] { 0.8f, 0.8f, 0.9f }, colCenter = new Vector3(0, 0.66f, 0), colSize = new Vector3(1.86f, 0.58f, 4.3f) },
            new CarSpec { id = "formula", name = "方程式賽車", en = "FORMULA", desc = "超強下壓力・過彎如飛", mass = 760, torque = 440, grip = 1.15f, cd = 0.40f, down = 2.4f, a = 1.65f, b = 1.55f, track = 0.92f, rF = 0.33f, rR = 0.36f, wF = 0.32f, wR = 0.42f, steer = 30, brake = 1900, eyeY = 0.95f, stats = new[] { 0.9f, 0.88f, 1.0f }, colCenter = new Vector3(0, 0.5f, 0.1f), colSize = new Vector3(1.95f, 0.5f, 4.8f) },
        };
        public static CarSpec Get(string id) { foreach (var s in Specs) if (s.id == id) return s; return Specs[0]; }

        public static readonly string[] Palette =
        {
            "#e63946", "#ff7b00", "#ffd23f", "#2ec4b6", "#3a86ff", "#8338ec", "#f1f1f1", "#1d1d22",
            "#9b1d20", "#c6ff00", "#00a86b", "#0b2d6b", "#00d4ff", "#ff4fa3", "#8a8d93", "#b08d57",
        };
        public static readonly string[] PaletteNames =
        {
            "賽車紅", "烈焰橘", "閃電黃", "湖水綠", "競速藍", "電光紫", "珍珠白", "曜石黑",
            "酒紅", "螢光綠", "英國綠", "海軍藍", "冰川藍", "霓虹粉", "鈦銀灰", "香檳金",
        };

        /// <summary>車漆質感：名稱、光滑度、金屬度。</summary>
        public static readonly (string name, float smooth, float metal)[] Finishes =
        {
            ("亮面烤漆", 0.82f, 0.55f), ("金屬漆", 0.9f, 0.95f), ("霧面消光", 0.22f, 0.1f), ("鏡面電鍍", 1f, 1f),
        };

        /// <summary>重新套用車身顏色與車漆質感。</summary>
        public static void Paint(CarController car, Color c, int finish)
        {
            if (car == null) return;
            var f = Finishes[Mathf.Clamp(finish, 0, Finishes.Length - 1)];
            foreach (var r in car.GetComponentsInChildren<MeshRenderer>())
            {
                if (r.name != "Paint") continue;
                var m = r.sharedMaterial; m.color = c;
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", f.smooth);
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", f.metal);
            }
            car.color = c;
        }

        static Material _tire, _rim, _rimDark, _black, _carbon, _glass, _chrome, _head, _white, _caliper, _flameB, _flameO, _fireO, _fireY, _decal, _disc, _spring, _suspArm, _suspDamper;
        static void Mats()
        {
            if (_tire != null) return;
            _tire = MatLib.Lit(new Color(0.08f, 0.08f, 0.08f), 0.15f);
            _rim = MatLib.Lit(new Color(0.84f, 0.85f, 0.88f), 0.85f, 1f);
            _rimDark = MatLib.Lit(new Color(0.14f, 0.15f, 0.17f), 0.6f, 0.8f);
            _black = MatLib.Lit(new Color(0.04f, 0.04f, 0.05f), 0.4f);
            _carbon = MatLib.Lit(new Color(0.1f, 0.1f, 0.12f), 0.7f, 0.5f);
            _glass = MatLib.Glass(new Color(0.04f, 0.07f, 0.11f, 0.85f));
            _chrome = MatLib.Lit(Color.white, 0.95f, 1f);
            _head = MatLib.Emissive(Color.white, new Color(1f, 0.95f, 0.82f), 3f);
            _white = MatLib.Lit(new Color(0.95f, 0.95f, 0.95f), 0.5f);
            _caliper = MatLib.Lit(new Color(0.82f, 0.1f, 0.1f), 0.5f, 0.3f);
            _disc = MatLib.Lit(new Color(0.42f, 0.42f, 0.44f), 0.55f, 0.9f);
            _spring = MatLib.Lit(new Color(1f, 0.78f, 0.1f), 0.6f, 0.4f);         // 黃色避震彈簧
            _suspArm = MatLib.Lit(new Color(0.2f, 0.21f, 0.23f), 0.45f, 0.7f);    // 控制臂（深灰金屬）
            _suspDamper = MatLib.Lit(new Color(0.12f, 0.2f, 0.45f), 0.6f, 0.5f);  // 藍色阻尼筒
            _flameB = MatLib.Unlit(new Color(0.45f, 0.7f, 1f, 0.9f), null, true, true);
            _flameO = MatLib.Unlit(new Color(1f, 0.55f, 0.15f, 0.8f), null, true, true);
            _fireO = MatLib.Unlit(new Color(1f, 0.32f, 0.05f, 0.95f), null, true, true);
            _fireY = MatLib.Unlit(new Color(1f, 0.92f, 0.55f, 1f), null, true, true);
            _decal = _white;
        }

        class Parts
        {
            public MeshBuilder paint = new MeshBuilder(), glass = new MeshBuilder(), black = new MeshBuilder(), carbon = new MeshBuilder(), chrome = new MeshBuilder(), head = new MeshBuilder(), tail = new MeshBuilder(), white = new MeshBuilder();
            public List<Vector3> exhausts = new List<Vector3>();
            /// <summary>車號貼紙：位置、表面法線（朝外）、半徑。</summary>
            public List<(Vector3 pos, Vector3 n, float r)> decals = new List<(Vector3, Vector3, float)>();
            /// <summary>輪拱（z 中心, y 底線, 半徑），用來補上輪拱內壁。</summary>
            public List<Vector3> arches = new List<Vector3>();
            public void SideDecals(float x, float y, float z, float r = 0.22f) { decals.Add((new Vector3(x, y, z), Vector3.right, r)); decals.Add((new Vector3(-x, y, z), Vector3.left, r)); }
        }

        static void Panel(MeshBuilder mb, Vector2 p1, Vector2 p2, float width, float off, float x = 0)
        {
            float dz = p2.x - p1.x, dy = p2.y - p1.y, len = Mathf.Sqrt(dz * dz + dy * dy);
            Vector3 n = new Vector3(0, -dz / len, dy / len);
            Vector3 a = new Vector3(x - width / 2, p1.y, p1.x) + n * off, b = new Vector3(x + width / 2, p1.y, p1.x) + n * off;
            Vector3 c = new Vector3(x + width / 2, p2.y, p2.x) + n * off, d = new Vector3(x - width / 2, p2.y, p2.x) + n * off;
            mb.QuadDouble(a, b, c, d, n);
        }

        static void BuildGT(Parts P)
        {
            var body = new Prof().M(-2.22f, 0.36f).L(-1.81f, 0.36f).Arc(-1.35f, 0.36f, 0.46f, Mathf.PI, 0, 12).L(0.85f, 0.36f).Arc(1.30f, 0.36f, 0.45f, Mathf.PI, 0, 12)
                .L(2.12f, 0.36f).Q(2.33f, 0.38f, 2.30f, 0.55f).Q(2.26f, 0.71f, 1.95f, 0.75f).L(0.8f, 0.9f).L(-1.3f, 0.96f).L(-2.05f, 0.95f).Q(-2.3f, 0.93f, -2.3f, 0.72f).Done();
            P.paint.Extrude(body, 1.92f, Vector3.zero);
            P.arches.Add(new Vector3(1.30f, 0.36f, 0.45f)); P.arches.Add(new Vector3(-1.35f, 0.36f, 0.46f));
            var cab = new Prof().M(0.82f, 0.88f).L(-0.02f, 1.26f).Q(-0.5f, 1.31f, -0.95f, 1.27f).L(-1.85f, 0.94f).Done();
            P.paint.Extrude(cab, 1.56f, Vector3.zero);
            Panel(P.glass, new Vector2(0.80f, 0.905f), new Vector2(-0.02f, 1.27f), 1.38f, 0.015f);
            Panel(P.glass, new Vector2(-0.97f, 1.27f), new Vector2(-1.83f, 0.955f), 1.32f, 0.015f);
            P.glass.Extrude(new Prof().M(0.6f, 0.96f).L(-0.05f, 1.22f).L(-0.92f, 1.23f).L(-1.55f, 1.0f).Done(), 1.585f, Vector3.zero);
            P.carbon.Box(new Vector3(0, 1.2f, -2.02f), new Vector3(1.75f, 0.05f, 0.34f), Quaternion.Euler(-6, 0, 0));
            foreach (float x in new[] { -0.55f, 0.55f }) P.carbon.Box(new Vector3(x, 1.07f, -1.98f), new Vector3(0.05f, 0.26f, 0.12f), Quaternion.identity);
            foreach (float x in new[] { -0.88f, 0.88f }) P.carbon.Box(new Vector3(x, 1.25f, -2.02f), new Vector3(0.03f, 0.16f, 0.38f), Quaternion.identity);
            foreach (float x in new[] { -0.64f, 0.64f }) P.head.Box(new Vector3(x, 0.66f, 2.17f), new Vector3(0.42f, 0.08f, 0.16f), Quaternion.Euler(20, 0, 0));
            foreach (float x in new[] { -0.6f, 0.6f }) P.tail.Box(new Vector3(x, 0.8f, -2.31f), new Vector3(0.46f, 0.08f, 0.06f), Quaternion.identity);
            P.tail.Box(new Vector3(0, 0.82f, -2.31f), new Vector3(0.75f, 0.035f, 0.05f), Quaternion.identity);
            P.black.Box(new Vector3(0, 0.47f, 2.29f), new Vector3(1.1f, 0.16f, 0.1f), Quaternion.identity);
            P.carbon.Box(new Vector3(0, 0.36f, -2.2f), new Vector3(1.45f, 0.12f, 0.28f), Quaternion.identity);
            P.carbon.Box(new Vector3(0, 0.33f, 2.18f), new Vector3(1.7f, 0.05f, 0.35f), Quaternion.identity);
            foreach (float x in new[] { -0.97f, 0.97f }) P.carbon.Box(new Vector3(x, 0.38f, 0), new Vector3(0.06f, 0.09f, 1.9f), Quaternion.identity);
            foreach (float x in new[] { -0.92f, 0.92f }) P.paint.Box(new Vector3(x, 1.0f, 0.62f), new Vector3(0.2f, 0.1f, 0.1f), Quaternion.identity);
            foreach (float x in new[] { -0.35f, 0.35f }) { P.chrome.Cylinder(new Vector3(x, 0.42f, -2.3f), Quaternion.Euler(90, 0, 0), 0.065f, 0.065f, 0.2f, 12); P.exhausts.Add(new Vector3(x, 0.42f, -2.42f)); }
            P.SideDecals(0.97f, 0.64f, -0.15f);
        }

        /// <summary>後照鏡：鏡殼＋連到車身的支架（不會浮在半空中）。</summary>
        static void Mirrors(Parts P, float xOut, float y, float z, float bodyY)
        {
            foreach (int s in new[] { -1, 1 })
            {
                P.paint.Box(new Vector3(s * xOut, y, z), new Vector3(0.16f, 0.085f, 0.1f), Quaternion.identity);
                P.black.Box(new Vector3(s * (xOut - 0.1f), (y + bodyY) / 2f, z), new Vector3(0.12f, Mathf.Max(0.03f, y - bodyY + 0.03f), 0.04f), Quaternion.identity);
            }
        }

        /// <summary>GT3 賽車：前置引擎寬體雙門，鵝頸式大尾翼、前下巴、擾流翼片、引擎蓋散熱孔、車頂進氣、偏置賽車條紋。</summary>
        static void BuildGT3(Parts P)
        {
            var body = new Prof().M(-2.30f, 0.33f).L(-1.93f, 0.33f).Arc(-1.40f, 0.33f, 0.53f, Mathf.PI, 0, 12).L(0.84f, 0.33f).Arc(1.35f, 0.33f, 0.51f, Mathf.PI, 0, 12)
                .L(2.25f, 0.33f).Q(2.42f, 0.34f, 2.40f, 0.50f).Q(2.36f, 0.64f, 2.05f, 0.70f).L(0.85f, 0.86f).L(-1.35f, 0.93f).L(-2.20f, 0.92f).Q(-2.38f, 0.90f, -2.36f, 0.70f).Done();
            P.paint.Extrude(body, 2.0f, Vector3.zero);
            P.arches.Add(new Vector3(1.35f, 0.33f, 0.51f)); P.arches.Add(new Vector3(-1.40f, 0.33f, 0.53f));
            P.paint.Extrude(new Prof().M(0.78f, 0.84f).L(-0.05f, 1.20f).Q(-0.55f, 1.25f, -1.0f, 1.21f).L(-1.75f, 0.91f).Done(), 1.5f, Vector3.zero);
            Panel(P.glass, new Vector2(0.76f, 0.855f), new Vector2(-0.05f, 1.21f), 1.32f, 0.015f);
            Panel(P.glass, new Vector2(-1.02f, 1.21f), new Vector2(-1.73f, 0.925f), 1.28f, 0.015f);
            P.glass.Extrude(new Prof().M(0.55f, 0.92f).L(-0.08f, 1.16f).L(-0.95f, 1.17f).L(-1.45f, 0.97f).Done(), 1.525f, Vector3.zero);
            // 寬體葉子板

            // 鵝頸式大尾翼
            P.carbon.Box(new Vector3(0, 1.34f, -2.05f), new Vector3(1.9f, 0.05f, 0.38f), Quaternion.Euler(-8, 0, 0));
            foreach (float x in new[] { -0.95f, 0.95f }) P.carbon.Box(new Vector3(x, 1.27f, -2.05f), new Vector3(0.03f, 0.26f, 0.5f), Quaternion.identity);
            foreach (float x in new[] { -0.45f, 0.45f }) P.carbon.Box(new Vector3(x, 1.12f, -1.97f), new Vector3(0.05f, 0.40f, 0.12f), Quaternion.Euler(-10, 0, 0));
            // 前下巴、擾流翼片、側裙、後擴散器
            P.carbon.Box(new Vector3(0, 0.27f, 2.30f), new Vector3(1.95f, 0.04f, 0.36f), Quaternion.identity);
            foreach (int s in new[] { -1, 1 }) P.carbon.Box(new Vector3(s * 0.93f, 0.48f, 2.18f), new Vector3(0.24f, 0.03f, 0.18f), Quaternion.Euler(0, 0, -s * 12));
            foreach (float x in new[] { -1.0f, 1.0f }) P.carbon.Box(new Vector3(x, 0.36f, -0.01f), new Vector3(0.07f, 0.09f, 1.66f), Quaternion.identity); // 側裙不伸進輪拱
            P.carbon.Box(new Vector3(0, 0.37f, -2.25f), new Vector3(1.6f, 0.12f, 0.3f), Quaternion.Euler(-12, 0, 0));
            // 引擎蓋散熱孔、車頂進氣、後照鏡
            foreach (float x in new[] { -0.36f, 0.36f }) P.black.Box(new Vector3(x, 0.79f, 1.42f), new Vector3(0.42f, 0.02f, 0.34f), Quaternion.Euler(-7, 0, 0));
            P.paint.Box(new Vector3(0, 1.25f, -0.42f), new Vector3(0.34f, 0.08f, 0.5f), Quaternion.identity);
            P.black.Box(new Vector3(0, 1.26f, -0.17f), new Vector3(0.26f, 0.05f, 0.02f), Quaternion.identity);
            Mirrors(P, 0.92f, 0.95f, 0.58f, 0.88f);
            // 燈具
            foreach (float x in new[] { -0.66f, 0.66f }) P.head.Box(new Vector3(x, 0.62f, 2.22f), new Vector3(0.42f, 0.07f, 0.14f), Quaternion.Euler(18, 0, 0));
            foreach (float x in new[] { -0.62f, 0.62f }) P.tail.Box(new Vector3(x, 0.78f, -2.37f), new Vector3(0.5f, 0.07f, 0.05f), Quaternion.identity);
            P.tail.Box(new Vector3(0, 0.80f, -2.37f), new Vector3(0.6f, 0.03f, 0.05f), Quaternion.identity);
            // 偏置賽車條紋（引擎蓋 → 車頂 → 尾蓋）
            foreach (float x in new[] { 0.28f, 0.5f })
            {
                Panel(P.white, new Vector2(2.05f, 0.70f), new Vector2(0.85f, 0.86f), 0.14f, 0.012f, x);
                Panel(P.white, new Vector2(-0.05f, 1.20f), new Vector2(-1.0f, 1.21f), 0.14f, 0.012f, x);
                Panel(P.white, new Vector2(-1.35f, 0.93f), new Vector2(-2.2f, 0.92f), 0.14f, 0.012f, x);
            }
            foreach (float x in new[] { -0.25f, 0.25f }) { P.chrome.Cylinder(new Vector3(x, 0.42f, -2.36f), Quaternion.Euler(90, 0, 0), 0.06f, 0.06f, 0.2f, 12); P.exhausts.Add(new Vector3(x, 0.42f, -2.48f)); }
            P.SideDecals(1.005f, 0.6f, -0.05f, 0.24f);   // 貼在車身側面上（車身半寬 1.0 m）
        }

        /// <summary>GT1 耐久賽車：中置引擎長尾低趴，泡泡座艙、鯊魚鰭、低寬尾翼、側面進氣口。</summary>
        static void BuildGT1(Parts P)
        {
            var body = new Prof().M(-2.58f, 0.32f).L(-1.88f, 0.32f).Arc(-1.35f, 0.32f, 0.53f, Mathf.PI, 0, 12).L(0.94f, 0.32f).Arc(1.45f, 0.32f, 0.51f, Mathf.PI, 0, 12)
                .L(2.30f, 0.32f).Q(2.50f, 0.33f, 2.48f, 0.45f).Q(2.40f, 0.58f, 2.05f, 0.64f).L(1.1f, 0.80f).L(-1.4f, 0.90f).L(-2.45f, 0.90f).Q(-2.62f, 0.88f, -2.60f, 0.60f).Done();
            P.paint.Extrude(body, 2.0f, Vector3.zero);
            P.arches.Add(new Vector3(1.45f, 0.32f, 0.51f)); P.arches.Add(new Vector3(-1.35f, 0.32f, 0.53f));
            P.paint.Extrude(new Prof().M(0.98f, 0.78f).L(0.15f, 1.10f).Q(-0.35f, 1.15f, -0.8f, 1.10f).L(-1.40f, 0.88f).Done(), 1.3f, Vector3.zero);
            Panel(P.glass, new Vector2(0.96f, 0.795f), new Vector2(0.15f, 1.115f), 1.18f, 0.015f);
            P.glass.Extrude(new Prof().M(0.72f, 0.86f).L(0.12f, 1.06f).L(-0.72f, 1.06f).L(-1.05f, 0.92f).Done(), 1.325f, Vector3.zero);
            // 鯊魚鰭、車頂進氣
            P.paint.Box(new Vector3(0, 1.03f, -1.45f), new Vector3(0.03f, 0.26f, 1.25f), Quaternion.identity);
            P.black.Box(new Vector3(0, 1.17f, -0.55f), new Vector3(0.3f, 0.1f, 0.32f), Quaternion.identity);
            // 低寬尾翼
            P.carbon.Box(new Vector3(0, 1.10f, -2.36f), new Vector3(1.96f, 0.05f, 0.42f), Quaternion.Euler(-6, 0, 0));
            foreach (float x in new[] { -0.97f, 0.97f }) P.carbon.Box(new Vector3(x, 1.0f, -2.32f), new Vector3(0.03f, 0.32f, 0.56f), Quaternion.identity);
            foreach (float x in new[] { -0.5f, 0.5f }) P.carbon.Box(new Vector3(x, 0.99f, -2.26f), new Vector3(0.05f, 0.18f, 0.12f), Quaternion.identity);
            // 前下巴、側裙、後擴散器、側面進氣口
            P.carbon.Box(new Vector3(0, 0.26f, 2.40f), new Vector3(1.96f, 0.04f, 0.3f), Quaternion.identity);
            foreach (float x in new[] { -1.0f, 1.0f }) { P.carbon.Box(new Vector3(x, 0.35f, 0.06f), new Vector3(0.07f, 0.09f, 1.70f), Quaternion.identity); P.black.Box(new Vector3(x * 1.005f, 0.62f, -0.45f), new Vector3(0.03f, 0.22f, 0.5f), Quaternion.identity); } // 側裙不伸進後輪拱、進氣口在後輪前方
            P.carbon.Box(new Vector3(0, 0.35f, -2.5f), new Vector3(1.7f, 0.12f, 0.3f), Quaternion.Euler(-14, 0, 0));
            Mirrors(P, 0.86f, 0.88f, 0.7f, 0.8f);
            // 燈具
            foreach (float x in new[] { -0.70f, 0.70f }) P.head.Box(new Vector3(x, 0.56f, 2.25f), new Vector3(0.36f, 0.08f, 0.18f), Quaternion.Euler(20, 0, 0));
            foreach (float x in new[] { -0.65f, 0.65f }) P.tail.Box(new Vector3(x, 0.74f, -2.61f), new Vector3(0.45f, 0.06f, 0.05f), Quaternion.identity);
            foreach (float x in new[] { -0.3f, 0.3f }) { P.chrome.Cylinder(new Vector3(x, 0.48f, -2.6f), Quaternion.Euler(90, 0, 0), 0.06f, 0.06f, 0.16f, 12); P.exhausts.Add(new Vector3(x, 0.48f, -2.7f)); }
            P.SideDecals(1.005f, 0.56f, 0.35f, 0.24f);
        }

        /// <summary>GT4 輕量跑車：中置引擎小車身，鴨尾擾流、車門後方進氣口、單出排氣。</summary>
        static void BuildGT4(Parts P)
        {
            var body = new Prof().M(-2.17f, 0.35f).L(-1.72f, 0.35f).Arc(-1.25f, 0.35f, 0.47f, Mathf.PI, 0, 12).L(0.79f, 0.35f).Arc(1.25f, 0.35f, 0.46f, Mathf.PI, 0, 12)
                .L(2.02f, 0.35f).Q(2.20f, 0.36f, 2.18f, 0.52f).Q(2.13f, 0.66f, 1.85f, 0.70f).L(0.75f, 0.86f).L(-1.2f, 0.95f).L(-2.0f, 0.96f).Q(-2.18f, 0.95f, -2.17f, 0.72f).Done();
            P.paint.Extrude(body, 1.86f, Vector3.zero);
            P.arches.Add(new Vector3(1.25f, 0.35f, 0.46f)); P.arches.Add(new Vector3(-1.25f, 0.35f, 0.47f));
            P.paint.Extrude(new Prof().M(0.74f, 0.84f).L(0.0f, 1.18f).Q(-0.45f, 1.22f, -0.85f, 1.17f).L(-1.50f, 0.94f).Done(), 1.45f, Vector3.zero);
            Panel(P.glass, new Vector2(0.72f, 0.855f), new Vector2(0.0f, 1.19f), 1.28f, 0.015f);
            Panel(P.glass, new Vector2(-0.87f, 1.17f), new Vector2(-1.48f, 0.955f), 1.2f, 0.015f);
            P.glass.Extrude(new Prof().M(0.52f, 0.92f).L(-0.02f, 1.14f).L(-0.8f, 1.14f).L(-1.2f, 0.98f).Done(), 1.475f, Vector3.zero);
            // 鴨尾擾流、側面進氣口
            P.paint.Box(new Vector3(0, 1.0f, -2.04f), new Vector3(1.6f, 0.06f, 0.26f), Quaternion.Euler(-15, 0, 0));
            foreach (float x in new[] { -0.935f, 0.935f }) P.black.Box(new Vector3(x, 0.68f, -0.5f), new Vector3(0.03f, 0.2f, 0.4f), Quaternion.identity); // 在後輪拱前方
            // 前下巴、後擴散器、後照鏡
            P.carbon.Box(new Vector3(0, 0.30f, 2.12f), new Vector3(1.72f, 0.04f, 0.26f), Quaternion.identity);
            P.carbon.Box(new Vector3(0, 0.38f, -2.08f), new Vector3(1.4f, 0.1f, 0.24f), Quaternion.Euler(-12, 0, 0));
            Mirrors(P, 0.86f, 0.94f, 0.52f, 0.87f);
            // 燈具
            foreach (float x in new[] { -0.6f, 0.6f }) P.head.Box(new Vector3(x, 0.65f, 2.05f), new Vector3(0.38f, 0.08f, 0.14f), Quaternion.Euler(18, 0, 0));
            P.tail.Box(new Vector3(0, 0.84f, -2.18f), new Vector3(1.5f, 0.05f, 0.05f), Quaternion.identity);   // 貫穿式尾燈
            P.chrome.Cylinder(new Vector3(0, 0.42f, -2.17f), Quaternion.Euler(90, 0, 0), 0.08f, 0.08f, 0.18f, 14); P.exhausts.Add(new Vector3(0, 0.42f, -2.28f));
            P.SideDecals(0.935f, 0.62f, 0.15f, 0.22f);
        }

        static void BuildMuscle(Parts P)
        {
            var body = new Prof().M(-2.45f, 0.4f).L(-1.89f, 0.4f).Arc(-1.40f, 0.40f, 0.49f, Mathf.PI, 0, 12).L(0.97f, 0.4f).Arc(1.45f, 0.40f, 0.48f, Mathf.PI, 0, 12).L(2.42f, 0.40f)
                .L(2.50f, 0.52f).L(2.47f, 0.82f).L(2.25f, 0.88f).L(0.45f, 0.98f).L(-1.55f, 0.99f).L(-2.42f, 0.97f).L(-2.52f, 0.82f).L(-2.5f, 0.5f).Done();
            P.paint.Extrude(body, 2.0f, Vector3.zero);
            P.arches.Add(new Vector3(1.45f, 0.40f, 0.48f)); P.arches.Add(new Vector3(-1.40f, 0.40f, 0.49f));
            P.paint.Extrude(new Prof().M(0.45f, 0.96f).L(-0.25f, 1.36f).L(-1.15f, 1.38f).L(-1.80f, 0.98f).Done(), 1.7f, Vector3.zero);
            Panel(P.glass, new Vector2(0.43f, 0.985f), new Vector2(-0.24f, 1.365f), 1.55f, 0.012f);
            Panel(P.glass, new Vector2(-1.17f, 1.375f), new Vector2(-1.78f, 0.99f), 1.5f, 0.012f);
            P.glass.Extrude(new Prof().M(0.25f, 1.02f).L(-0.25f, 1.30f).L(-1.12f, 1.31f).L(-1.55f, 1.03f).Done(), 1.715f, Vector3.zero);
            P.paint.Box(new Vector3(0, 1.02f, 1.2f), new Vector3(0.62f, 0.13f, 0.8f), Quaternion.Euler(-3, 0, 0));
            P.black.Box(new Vector3(0, 1.04f, 1.6f), new Vector3(0.5f, 0.07f, 0.04f), Quaternion.identity);
            foreach (float x in new[] { -0.2f, 0.2f })
            {
                Panel(P.white, new Vector2(2.25f, 0.88f), new Vector2(0.45f, 0.98f), 0.17f, 0.012f, x);
                Panel(P.white, new Vector2(-0.25f, 1.36f), new Vector2(-1.15f, 1.38f), 0.17f, 0.012f, x);
                Panel(P.white, new Vector2(-1.55f, 0.99f), new Vector2(-2.42f, 0.97f), 0.17f, 0.012f, x);
            }
            P.chrome.Box(new Vector3(0, 0.48f, 2.52f), new Vector3(2.02f, 0.12f, 0.14f), Quaternion.identity);
            P.black.Box(new Vector3(0, 0.68f, 2.5f), new Vector3(1.6f, 0.26f, 0.06f), Quaternion.identity);
            foreach (float x in new[] { -0.72f, 0.72f }) P.head.Cylinder(new Vector3(x, 0.68f, 2.52f), Quaternion.Euler(90, 0, 0), 0.11f, 0.11f, 0.06f, 16);
            P.chrome.Box(new Vector3(0, 0.48f, -2.54f), new Vector3(2.02f, 0.12f, 0.14f), Quaternion.identity);
            foreach (float x in new[] { -0.6f, 0.6f }) P.tail.Box(new Vector3(x, 0.78f, -2.53f), new Vector3(0.7f, 0.12f, 0.06f), Quaternion.identity);
            P.paint.Box(new Vector3(0, 1.03f, -2.36f), new Vector3(1.85f, 0.06f, 0.22f), Quaternion.identity);
            foreach (float x in new[] { -0.98f, 0.98f }) P.chrome.Box(new Vector3(x, 1.05f, 0.4f), new Vector3(0.2f, 0.1f, 0.1f), Quaternion.identity);
            foreach (float x in new[] { -0.6f, 0.6f }) { P.chrome.Cylinder(new Vector3(x, 0.36f, -2.52f), Quaternion.Euler(90, 0, 0), 0.075f, 0.075f, 0.25f, 12); P.exhausts.Add(new Vector3(x, 0.36f, -2.66f)); }
            P.SideDecals(1.01f, 0.7f, -0.2f);
        }

        static void BuildFormula(Parts P, CarSpec S)
        {
            P.paint.Extrude(new Prof().M(-2.05f, 0.16f).L(0.9f, 0.18f).L(0.9f, 0.62f).L(0.35f, 0.68f).L(-0.5f, 0.70f).L(-0.72f, 1.05f).L(-1.15f, 1.07f).L(-2.0f, 0.62f).L(-2.2f, 0.36f).Done(), 0.8f, Vector3.zero);
            P.paint.Extrude(new Prof().M(0.7f, 0.2f).L(2.5f, 0.2f).Q(2.64f, 0.26f, 2.5f, 0.33f).L(0.7f, 0.62f).Done(), 0.44f, Vector3.zero);
            P.black.Box(new Vector3(0, 0.69f, -0.05f), new Vector3(0.5f, 0.08f, 0.75f), Quaternion.identity);
            P.white.Sphere(new Vector3(0, 0.84f, -0.22f), Vector3.one * 0.17f, Quaternion.identity, 14, 10);
            P.black.Box(new Vector3(0, 0.86f, -0.08f), new Vector3(0.26f, 0.07f, 0.08f), Quaternion.identity);
            for (int k = 0; k < 10; k++) { float a0 = Mathf.PI * k / 10, a1 = Mathf.PI * (k + 1) / 10; Vector3 p0 = new Vector3(Mathf.Cos(a0) * 0.3f, 0.95f, -0.22f + Mathf.Sin(a0) * 0.3f), p1 = new Vector3(Mathf.Cos(a1) * 0.3f, 0.95f, -0.22f + Mathf.Sin(a1) * 0.3f); var mid = (p0 + p1) / 2; P.black.Box(mid, new Vector3(0.05f, 0.05f, (p1 - p0).magnitude + 0.01f), Quaternion.LookRotation(p1 - p0)); }
            P.black.Box(new Vector3(0, 0.83f, 0.1f), new Vector3(0.04f, 0.22f, 0.04f), Quaternion.identity);
            foreach (float s in new[] { -0.55f, 0.55f }) P.paint.Extrude(new Prof().M(-1.0f, 0.2f).L(0.45f, 0.2f).L(0.45f, 0.52f).Q(-0.2f, 0.6f, -1.0f, 0.38f).Done(), 0.42f, new Vector3(s, 0, 0));
            P.carbon.Box(new Vector3(0, 0.15f, -0.4f), new Vector3(1.5f, 0.04f, 3.4f), Quaternion.identity);
            P.carbon.Box(new Vector3(0, 0.12f, 2.42f), new Vector3(1.95f, 0.035f, 0.4f), Quaternion.identity);
            P.paint.Box(new Vector3(0, 0.19f, 2.34f), new Vector3(1.8f, 0.03f, 0.18f), Quaternion.Euler(14, 0, 0));
            foreach (float x in new[] { -0.98f, 0.98f }) P.paint.Box(new Vector3(x, 0.17f, 2.4f), new Vector3(0.03f, 0.2f, 0.5f), Quaternion.identity);
            P.carbon.Box(new Vector3(0, 1.0f, -2.2f), new Vector3(1.05f, 0.04f, 0.32f), Quaternion.identity);
            P.paint.Box(new Vector3(0, 1.1f, -2.32f), new Vector3(1.05f, 0.03f, 0.2f), Quaternion.Euler(-17, 0, 0));
            foreach (float x in new[] { -0.54f, 0.54f }) P.paint.Box(new Vector3(x, 0.95f, -2.22f), new Vector3(0.03f, 0.45f, 0.6f), Quaternion.identity);
            P.black.Box(new Vector3(0, 0.78f, -2.15f), new Vector3(0.05f, 0.4f, 0.15f), Quaternion.identity);
            P.black.Box(new Vector3(0, 0.98f, -0.73f), new Vector3(0.18f, 0.14f, 0.05f), Quaternion.identity);
            P.tail.Box(new Vector3(0, 0.42f, -2.3f), new Vector3(0.12f, 0.06f, 0.03f), Quaternion.identity);
            // 懸吊臂改由 SuspensionRig 即時擺放（會跟著車輪上下、轉向）
            P.chrome.Cylinder(new Vector3(0, 0.62f, -2.1f), Quaternion.Euler(90, 0, 0), 0.07f, 0.06f, 0.2f, 12); P.exhausts.Add(new Vector3(0, 0.62f, -2.22f));
            // 車號：側箱外側面（x = ±0.76）＋ 鼻錐上方（沿鼻錐斜面，約 9° 前傾）
            P.SideDecals(0.765f, 0.36f, -0.3f, 0.14f);
            { float ang = Mathf.Atan2(0.62f - 0.33f, 2.5f - 0.7f); P.decals.Add((new Vector3(0, 0.62f - Mathf.Tan(ang) * (1.55f - 0.7f) + 0.005f, 1.55f), new Vector3(0, Mathf.Cos(ang), Mathf.Sin(ang)), 0.15f)); }
        }

        /// <summary>
        /// 車輪模型（車床旋轉成形）：
        /// 輪胎 = 封閉的胎面＋圓弧胎肩＋鼓起胎壁＋胎唇，胎面有兩道縱溝與交錯胎紋塊（轉動時看得出來）；
        /// 輪圈 = 外緣輪圈唇＋依車款不同的輪輻＋輪轂／中心蓋／螺帽；內側 = 深色輪圈桶＋防塵背板；另有煞車碟盤。
        /// side = +1 右側、-1 左側；x 正向為車外側。
        /// </summary>
        static void WheelMeshes(string style, float r, float w, int side, out Mesh tireM, out Mesh rimM, out Mesh innerM, out Mesh discM)
        {
            float hw = w * 0.5f, sg = side;
            Vector2 P(float x, float rad) => new Vector2(x * hw * sg, rad * r);

            // ---------- 輪胎 ----------
            var tire = new MeshBuilder();
            var tp = new List<Vector2>
            {
                P(-0.86f, 0.66f), P(-0.97f, 0.72f), P(-1.0f, 0.80f), P(-0.98f, 0.88f), P(-0.92f, 0.94f), P(-0.82f, 0.98f), P(-0.66f, 0.997f),
                P(-0.3f, 1f), P(0f, 1f), P(0.3f, 1f),
                P(0.66f, 0.997f), P(0.82f, 0.98f), P(0.92f, 0.94f), P(0.98f, 0.88f), P(1.0f, 0.80f), P(0.97f, 0.72f), P(0.86f, 0.66f),
            };
            if (sg < 0) tp.Reverse();
            // 平滑胎面（不做胎紋凹凸，避免平滑法線造成一條條明暗條紋）
            tire.Lathe(tp, 64, new Vector2(0, 0.83f * r), true);
            tireM = tire.ToMesh("tire");

            // ---------- 輪圈（亮面） ----------
            var rim = new MeshBuilder();
            rim.Lathe(new List<Vector2> { P(0.70f, 0.60f), P(0.88f, 0.62f), P(0.91f, 0.68f), P(0.84f, 0.715f), P(0.70f, 0.70f) }, 40, P(0.80f, 0.66f), true);
            int spokes; float sw, sx, rin = 0.17f, rout = 0.64f, thick = 0.03f, pairGap = 0f;
            switch (style)
            {
                case "muscle": spokes = 5; sw = 0.22f; sx = 0.66f; thick = 0.04f; break;      // 粗五幅（鍍鉻）
                case "formula": spokes = 6; sw = 0.08f; sx = 0.52f; rin = 0.2f; break;         // 細六幅＋中央鎖
                case "gt3": case "gt1": spokes = 10; sw = 0.06f; sx = 0.58f; rin = 0.22f; break; // 賽車用細十幅＋中央鎖
                default: spokes = 5; sw = 0.065f; sx = 0.68f; pairGap = 7f; break;              // 五組雙幅
            }
            for (int k = 0; k < spokes; k++)
                foreach (float off in pairGap > 0 ? new[] { -pairGap, pairGap } : new[] { 0f })
                {
                    float deg = k * 360f / spokes + off, a = deg * Mathf.Deg2Rad, rc = (rin + rout) * 0.5f * r;
                    // 輪輻外端略往內凹（立體感）
                    var rot = Quaternion.AngleAxis(deg, Vector3.right) * Quaternion.AngleAxis(-8f * sg, Vector3.forward);
                    rim.Box(new Vector3(sx * hw * sg, Mathf.Cos(a) * rc, Mathf.Sin(a) * rc), new Vector3(thick, (rout - rin) * r, sw * r), rot);
                }
            var outward = Quaternion.Euler(0, 0, -90 * sg); // 本地 y → 車外側
            rim.Cylinder(new Vector3(sx * hw * sg, 0, 0), outward, 0.21f * r, 0.19f * r, 0.16f * hw, 24);
            if (style == "formula" || style == "gt3" || style == "gt1")
            {
                rim.Cylinder(new Vector3((sx + 0.14f) * hw * sg, 0, 0), outward, 0.12f * r, 0.12f * r, 0.12f * hw, 6); // 六角中央鎖螺帽
            }
            else
            {
                rim.Cylinder(new Vector3((sx + 0.12f) * hw * sg, 0, 0), outward, 0.09f * r, 0.06f * r, 0.1f * hw, 18); // 中心蓋
                for (int k = 0; k < 5; k++)
                {
                    float a = (k * 72f + 36f) * Mathf.Deg2Rad;
                    rim.Cylinder(new Vector3((sx + 0.1f) * hw * sg, Mathf.Cos(a) * 0.14f * r, Mathf.Sin(a) * 0.14f * r), outward, 0.022f, 0.018f, 0.035f, 6); // 螺帽
                }
            }
            rimM = rim.ToMesh("rim");

            // ---------- 輪圈內側（深色）：輪圈桶 + 防塵背板 ----------
            var inner = new MeshBuilder();
            inner.Lathe(new List<Vector2> { P(-0.86f, 0.645f), P(0.72f, 0.645f) }, 40, new Vector2(0, 0.9f * r), false);
            inner.Cylinder(new Vector3(-0.55f * hw * sg, 0, 0), outward, 0.645f * r, 0.645f * r, 0.02f, 32);
            innerM = inner.ToMesh("rimInner");

            // ---------- 煞車碟盤 ----------
            var disc = new MeshBuilder();
            disc.Cylinder(new Vector3(-0.05f * hw * sg, 0, 0), outward, 0.56f * r, 0.56f * r, 0.035f, 36);
            disc.Cylinder(new Vector3(0.1f * hw * sg, 0, 0), outward, 0.24f * r, 0.24f * r, 0.12f * hw, 20);
            discM = disc.ToMesh("disc");
        }

        static GameObject Part(string name, Mesh m, Material mat, Transform parent, bool cast = true)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
            r.shadowCastingMode = cast ? ShadowCastingMode.On : ShadowCastingMode.Off; return go;
        }

        public static CarController Build(CarSpec S, Color color, int number, bool isPlayer, string driver, bool night)
        {
            Mats();
            var root = new GameObject((isPlayer ? "PlayerCar_" : "AICar_") + S.id);
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = S.mass; rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.linearDamping = 0.02f; rb.angularDamping = 0.3f;

            var paint = MatLib.Lit(color, 0.82f, 0.55f);
            var tail = MatLib.Emissive(new Color(0.3f, 0, 0), new Color(1f, 0.08f, 0.08f), 1.2f);
            var P = new Parts();
            switch (S.id)
            {
                case "gt": BuildGT(P); break;
                case "muscle": BuildMuscle(P); break;
                case "gt3": BuildGT3(P); break;
                case "gt1": BuildGT1(P); break;
                case "gt4": BuildGT4(P); break;
                default: BuildFormula(P, S); break;
            }

            var body = new GameObject("Body").transform; body.SetParent(root.transform, false);
            Part("Paint", P.paint.ToMesh("paint"), paint, body);
            if (P.glass.Count > 0) Part("Glass", P.glass.ToMesh("glass"), _glass, body, false);
            if (P.black.Count > 0) Part("Black", P.black.ToMesh("black"), _black, body);
            if (P.carbon.Count > 0) Part("Carbon", P.carbon.ToMesh("carbon"), _carbon, body);
            if (P.chrome.Count > 0) Part("Chrome", P.chrome.ToMesh("chrome"), _chrome, body);
            if (P.head.Count > 0) Part("Headlights", P.head.ToMesh("head"), _head, body, false);
            if (P.white.Count > 0) Part("White", P.white.ToMesh("white"), _white, body);
            Part("Taillights", P.tail.ToMesh("tail"), tail, body, false);

            // 輪拱內壁：擠出車身的輪拱是貫穿整台車的隧道，從側面會看穿到另一邊。
            // 在兩側輪胎內側各補一片「半圓＋下方延伸」的深色內壁，把隧道封住，懸吊就鎖在這片內壁上。
            if (P.arches.Count > 0)
            {
                var well = new MeshBuilder();
                foreach (var ar in P.arches)
                {
                    bool frontArch = ar.x > 0;
                    float wx = SuspensionRig.ArchWallX(S, frontArch), zc = ar.x, yb = ar.y, ra = ar.z + 0.02f, ylow = yb - 0.2f;
                    foreach (int s in new[] { -1, 1 })
                    {
                        float x = s * wx; Vector3 n = new Vector3(s, 0, 0);
                        int segs = 20;
                        for (int k = 0; k < segs; k++)
                        {
                            float a0 = Mathf.PI * k / segs, a1 = Mathf.PI * (k + 1) / segs;
                            Vector3 c = new Vector3(x, yb, zc), p0 = new Vector3(x, yb + Mathf.Sin(a0) * ra, zc + Mathf.Cos(a0) * ra), p1 = new Vector3(x, yb + Mathf.Sin(a1) * ra, zc + Mathf.Cos(a1) * ra);
                            int i0 = well.AddV(c, Vector2.zero), i1 = well.AddV(p0, Vector2.zero), i2 = well.AddV(p1, Vector2.zero);
                            well.Tri(i0, i1, i2, n);
                            int j0 = well.AddV(c, Vector2.zero), j1 = well.AddV(p0, Vector2.zero), j2 = well.AddV(p1, Vector2.zero);
                            well.Tri(j0, j1, j2, -n);
                        }
                        // 半圓下方延伸成副車架板（懸吊下臂的固定點）
                        well.QuadDouble(new Vector3(x, ylow, zc - ra * 0.75f), new Vector3(x, ylow, zc + ra * 0.75f), new Vector3(x, yb + 0.001f, zc + ra), new Vector3(x, yb + 0.001f, zc - ra), n);
                    }
                }
                Part("WheelWells", well.ToMesh("wells"), _black, body, false);
            }

            // 車號貼紙
            foreach (var (pos, n, dr) in P.decals)
            {
                var disc = new MeshBuilder(); disc.Cylinder(Vector3.zero, Quaternion.FromToRotation(Vector3.up, n), dr, dr, 0.01f, 24);
                var dg = Part("Decal", disc.ToMesh("decal"), _decal, body, false); dg.transform.localPosition = pos;
                // 側面貼紙：文字直立；朝上的貼紙（鼻錐）：文字上方朝座艙，從車頭正面看是正的
                bool top = Mathf.Abs(n.y) > 0.7f;
                Vector3 tup = top ? Vector3.back : Vector3.up;
                FontLib.Text3D(number.ToString(), body, pos + n * 0.012f + (top ? Vector3.zero : Vector3.up * dr * 0.045f), Quaternion.LookRotation(-n, tup), dr * 1.36f, new Color(0.08f, 0.08f, 0.1f));
            }

            // 碰撞體（低摩擦，貼牆滑行）
            var pm = new PhysicsMaterial("CarBody") { dynamicFriction = 0.15f, staticFriction = 0.2f, bounciness = 0.1f, frictionCombine = PhysicsMaterialCombine.Minimum, bounceCombine = PhysicsMaterialCombine.Average };
            var bc = root.AddComponent<BoxCollider>(); bc.center = S.colCenter; bc.size = S.colSize; bc.sharedMaterial = pm;
            if (S.id != "formula") { var bc2 = root.AddComponent<BoxCollider>(); bc2.center = new Vector3(0, 1.08f, -0.5f); bc2.size = new Vector3(1.5f, 0.35f, 2.0f); bc2.sharedMaterial = pm; }

            var cc = root.AddComponent<CarController>();
            cc.spec = S; cc.isPlayer = isPlayer; cc.driverName = driver; cc.color = color; cc.number = number; cc.rb = rb; cc.tailMat = tail;

            // 車輪：WheelCollider（物理）+ 視覺模型
            int wi = 0;
            foreach (bool front in new[] { true, false })
                foreach (int side in new[] { -1, 1 })
                {
                    float r = front ? S.rF : S.rR, w = front ? S.wF : S.wR, z = front ? S.a : -S.b;
                    var wgo = new GameObject("WC_" + (front ? "F" : "R") + (side < 0 ? "L" : "R"));
                    wgo.transform.SetParent(root.transform, false); wgo.transform.localPosition = new Vector3(side * S.track, r + 0.12f, z);
                    var wc = wgo.AddComponent<WheelCollider>();
                    wc.mass = 22; wc.radius = r; wc.suspensionDistance = 0.22f; wc.forceAppPointDistance = 0.15f; wc.wheelDampingRate = 0.4f;
                    float stiff = S.id == "formula" ? 1f : 1f + Mathf.Max(0f, S.down - 0.8f) * 0.25f; // 下壓力越大彈簧越硬（GT1 ×1.25、GT3 ×1.18）
                    wc.suspensionSpring = new JointSpring { spring = S.mass * 32f * stiff, damper = S.mass * 3.2f * stiff, targetPosition = 0.45f };
                    cc.wc[wi] = wc;
                    var vis = new GameObject("WV_" + wi).transform; vis.SetParent(root.transform, false); vis.localPosition = new Vector3(side * S.track, r, z);
                    WheelMeshes(S.id, r, w, side, out var tm, out var rimM, out var innerM, out var discM);
                    Part("Tire", tm, _tire, vis); Part("Rim", rimM, S.id == "muscle" ? _chrome : (S.id == "formula" || S.id == "gt3" || S.id == "gt1") ? _rimDark : _rim, vis);
                    Part("RimInner", innerM, _black, vis, false); Part("BrakeDisc", discM, _disc, vis, false);
                    cc.wv[wi] = vis;
                    // 卡鉗：跨在碟盤外緣、輪輻內側，不隨車輪轉動（只跟著轉向）
                    const float calDeg = -35f; float ca = calDeg * Mathf.Deg2Rad, cr = 0.5f * r;
                    var cal = new MeshBuilder(); cal.Box(new Vector3(side * w * 0.05f, Mathf.Cos(ca) * cr, Mathf.Sin(ca) * cr), new Vector3(0.09f, 0.2f * r, 0.46f * r), Quaternion.AngleAxis(calDeg, Vector3.right));
                    var calGo = Part("Caliper", cal.ToMesh("cal"), _caliper, vis); cc.calipers[wi] = calGo.transform;
                    wi++;
                }
            cc.wc[0].ConfigureVehicleSubsteps(5f, 12, 15);

            // 懸吊（控制臂、立柱、避震器／推桿），跟著車輪即時運動
            root.AddComponent<SuspensionRig>().Build(cc, S,
                S.id == "formula" ? _carbon : _suspArm, _suspDamper, _chrome, _spring, _rimDark);

            // 氮氣火焰
            var fl = new List<Transform>();
            foreach (var e in P.exhausts)
            {
                var c1 = new MeshBuilder(); c1.Cylinder(new Vector3(0, 0, -0.4f), Quaternion.Euler(-90, 0, 0), 0.1f, 0, 0.8f, 10, false);
                var c2 = new MeshBuilder(); c2.Cylinder(new Vector3(0, 0, -0.25f), Quaternion.Euler(-90, 0, 0), 0.06f, 0, 0.5f, 8, false);
                var f = Part("Flame", c1.ToMesh("flame"), _flameB, body, false); f.transform.localPosition = e;
                Part("FlameCore", c2.ToMesh("flame2"), _flameO, f.transform, false);
                f.SetActive(false); fl.Add(f.transform);
            }
            cc.flames = fl.ToArray();

            // 排氣管回火：橘紅外焰 + 黃白內焰（短暫閃現）+ 一盞橘色閃光燈
            var bf = new List<Transform>(); Vector3 mid = Vector3.zero;
            foreach (var e in P.exhausts)
            {
                var o = new MeshBuilder(); o.Cylinder(new Vector3(0, 0, -0.32f), Quaternion.Euler(-90, 0, 0), 0.16f, 0, 0.64f, 12, false);
                o.Sphere(new Vector3(0, 0, -0.02f), Vector3.one * 0.15f, Quaternion.identity, 8, 5);
                var c = new MeshBuilder(); c.Cylinder(new Vector3(0, 0, -0.2f), Quaternion.Euler(-90, 0, 0), 0.08f, 0, 0.4f, 8, false);
                var g = Part("Backfire", o.ToMesh("backfire"), _fireO, body, false); g.transform.localPosition = e;
                Part("BackfireCore", c.ToMesh("backfire2"), _fireY, g.transform, false);
                g.SetActive(false); bf.Add(g.transform); mid += e;
            }
            cc.backfires = bf.ToArray();
            if (P.exhausts.Count > 0)
            {
                var lg = new GameObject("BackfireLight"); lg.transform.SetParent(body, false); lg.transform.localPosition = mid / P.exhausts.Count + new Vector3(0, 0.1f, -0.5f);
                var bl = lg.AddComponent<Light>(); bl.type = LightType.Point; bl.color = new Color(1f, 0.5f, 0.15f); bl.range = 6f; bl.intensity = 0; bl.shadows = LightShadows.None; bl.enabled = false;
                cc.backfireLight = bl;
            }

            // 夜間車頭燈
            if (night)
                foreach (float x in new[] { -0.6f, 0.6f })
                {
                    var lg = new GameObject("Headlight"); lg.transform.SetParent(body, false); lg.transform.localPosition = new Vector3(x, 0.7f, 2.2f); lg.transform.localRotation = Quaternion.Euler(8, 0, 0);
                    var l = lg.AddComponent<Light>(); l.type = LightType.Spot; l.range = isPlayer ? 70 : 35; l.spotAngle = 55; l.intensity = isPlayer ? 8 : 3; l.color = new Color(1f, 0.95f, 0.85f); l.shadows = LightShadows.None;
                }

            cc.Init();
            return cc;
        }
    }
}
