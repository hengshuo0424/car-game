using UnityEngine;
using UnityEngine.Rendering;

namespace GaleRacing
{
    /// <summary>
    /// 可動的懸吊視覺：每輪一組
    /// ・立柱（轉向節）：跟著車輪上下、前輪跟著轉向
    /// ・下控制臂（A 字臂，兩支腳）、上控制臂（兩支腳）：一端固定在車身，一端接在立柱上球頭
    /// ・避震器（GT / 肌肉車）：彈簧 + 阻尼筒 + 活塞桿，彈簧會隨懸吊行程壓縮伸長
    /// ・推桿（方程式）：從立柱下端斜拉到車身
    /// 所有零件每幀依車輪實際位置重新擺放，連接點永遠相接，不會出現斷開的空隙。
    /// </summary>
    public class SuspensionRig : MonoBehaviour
    {
        class Wheel
        {
            public Transform vis; public int side; public bool front; public float r, w;
            public Vector3 rest;                // 車輪中心靜止位置（車身座標）
            public Vector3 lowF, lowR, upF, upR; // 控制臂車身端
            public Vector3 shockTop;            // 避震器／推桿車身端
            public Transform upright, lowA, lowB, upA, upB, body, rod, spring, seatTop, seatBot;
            public float springRest;
        }

        CarController car; Wheel[] wheels; bool formula;
        static Mesh unitBox, unitCyl;

        public void Build(CarController cc, CarSpec S, Material arm, Material damper, Material rodMat, Material springMat, Material upMat)
        {
            car = cc; formula = S.id == "formula";
            if (unitBox == null) { var b = new MeshBuilder(); b.Box(new Vector3(0, 0, 0.5f), Vector3.one, Quaternion.identity); unitBox = b.ToMesh("unitBox"); }
            if (unitCyl == null) { var c = new MeshBuilder(); c.Cylinder(new Vector3(0, 0, 0.5f), Quaternion.Euler(90, 0, 0), 1, 1, 1, 14); unitCyl = c.ToMesh("unitCyl"); }

            wheels = new Wheel[4];
            var root = new GameObject("Suspension").transform; root.SetParent(transform, false);
            for (int i = 0; i < 4; i++)
            {
                bool front = i < 2; int side = (i % 2 == 0) ? -1 : 1;
                float r = front ? S.rF : S.rR, w = front ? S.wF : S.wR, z = front ? S.a : -S.b;
                var W = new Wheel { vis = cc.wv[i], side = side, front = front, r = r, w = w };
                W.rest = new Vector3(side * S.track, r, z);
                float k = r / 0.34f;
                if (formula)
                {
                    // 方程式：車身端在鼻錐／變速箱兩側，臂很長、前後腳張開
                    float cx = front ? 0.2f : 0.36f, spread = front ? 0.26f : 0.22f;
                    W.lowF = new Vector3(side * cx, W.rest.y - 0.07f, z + spread); W.lowR = new Vector3(side * cx, W.rest.y - 0.07f, z - spread);
                    W.upF = new Vector3(side * cx, W.rest.y + 0.1f, z + spread * 0.8f); W.upR = new Vector3(side * cx, W.rest.y + 0.1f, z - spread * 0.8f);
                    W.shockTop = new Vector3(side * (cx - 0.04f), front ? 0.46f : 0.68f, z + (front ? -0.08f : 0.08f));
                }
                else
                {
                    // 封閉車身：車身端在輪拱內壁（ArchWallX）
                    float wx = ArchWallX(S, front);
                    W.lowF = new Vector3(side * wx, W.rest.y - 0.09f * k, z + 0.2f); W.lowR = new Vector3(side * wx, W.rest.y - 0.09f * k, z - 0.2f);
                    W.upF = new Vector3(side * wx, W.rest.y + 0.13f * k, z + 0.13f); W.upR = new Vector3(side * wx, W.rest.y + 0.13f * k, z - 0.13f);
                    W.shockTop = new Vector3(side * (wx + 0.025f), W.rest.y + 0.36f * k, z + (front ? -0.03f : 0.03f));
                }

                var g = new GameObject("Susp_" + i).transform; g.SetParent(root, false);
                W.upright = Piece("Upright", unitBox, upMat, g);
                W.lowA = Piece("LowerArmF", unitBox, arm, g); W.lowB = Piece("LowerArmR", unitBox, arm, g);
                W.upA = Piece("UpperArmF", unitBox, arm, g); W.upB = Piece("UpperArmR", unitBox, arm, g);
                if (formula)
                {
                    W.rod = Piece("Pushrod", unitCyl, arm, g);
                }
                else
                {
                    Joints(W, 0, out _, out var lowJ, out _);
                    Vector3 bot = ShockBottom(W, lowJ);
                    W.springRest = Vector3.Distance(W.shockTop, bot);
                    W.body = Piece("DamperBody", unitCyl, damper, g); W.rod = Piece("DamperRod", unitCyl, rodMat, g);
                    W.seatTop = Piece("SeatTop", unitCyl, damper, g); W.seatBot = Piece("SeatBottom", unitCyl, damper, g);
                    W.spring = Piece("Spring", SpringMesh(W.springRest - 0.08f, 0.045f * k, 0.0085f * k, 6.5f), springMat, g);
                }
                wheels[i] = W;
            }
            LateUpdate();
        }

        /// <summary>封閉車身輪拱內壁的 X 位置（輪胎內側再往內 0.1 m）。</summary>
        public static float ArchWallX(CarSpec S, bool front) =>
            front ? S.track - S.wF * 0.5f - S.rF * Mathf.Sin(S.steer * Mathf.Deg2Rad) - 0.06f   // 前輪：預留打滿方向盤時輪胎內緣往內甩的空間
                  : S.track - S.wR * 0.5f - 0.1f;

        static Transform Piece(string name, Mesh m, Material mat, Transform parent)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off;
            return go.transform;
        }

        /// <summary>依目前車輪中心與轉向角，算出立柱中心與上下球頭位置（車身座標）。</summary>
        void Joints(Wheel W, float steer, out Vector3 center, out Vector3 low, out Vector3 up)
        {
            Vector3 hub = W.vis != null ? transform.InverseTransformPoint(W.vis.position) : W.rest;
            if (W.vis == null || float.IsNaN(hub.x)) hub = W.rest;
            var q = Quaternion.Euler(0, steer, 0);
            float hw = W.w * 0.5f, k = W.r / 0.34f;
            center = hub + q * new Vector3(-W.side * (hw * 0.55f + 0.04f), 0, 0);
            low = center + Vector3.down * 0.11f * k; up = center + Vector3.up * 0.11f * k;
        }

        Vector3 ShockBottom(Wheel W, Vector3 lowJ) => Vector3.Lerp((W.lowF + W.lowR) * 0.5f, lowJ, 0.78f) + Vector3.up * 0.03f;

        /// <summary>把單位方塊／單位圓柱（沿 +Z、長 1）擺在 a→b 之間。thick：方塊為邊長、圓柱為半徑。</summary>
        static void Link(Transform t, Vector3 a, Vector3 b, float thick)
        {
            Vector3 d = b - a; float len = d.magnitude; if (len < 1e-4f) { t.localScale = Vector3.zero; return; }
            t.localPosition = a; t.localRotation = Quaternion.LookRotation(d / len, Mathf.Abs(d.y / len) > 0.95f ? Vector3.forward : Vector3.up);
            t.localScale = new Vector3(thick, thick, len);
        }

        void LateUpdate()
        {
            if (wheels == null || car == null) return;
            for (int i = 0; i < 4; i++)
            {
                var W = wheels[i];
                float steer = W.front ? car.steerAngle : 0;
                Joints(W, steer, out var c, out var lowJ, out var upJ);
                float k = W.r / 0.34f;

                // 立柱：從下球頭到上球頭，稍微延伸
                Link(W.upright, lowJ - Vector3.up * 0.02f, upJ + Vector3.up * 0.02f, 0.055f * k);
                W.upright.localRotation = Quaternion.LookRotation(Vector3.up, Quaternion.Euler(0, steer, 0) * Vector3.forward);

                float armT = formula ? 0.028f : 0.034f * k;
                Link(W.lowA, W.lowF, lowJ, armT); Link(W.lowB, W.lowR, lowJ, armT);
                Link(W.upA, W.upF, upJ, armT * 0.85f); Link(W.upB, W.upR, upJ, armT * 0.85f);

                if (formula)
                {
                    Link(W.rod, lowJ + Vector3.up * 0.02f, W.shockTop, 0.012f);
                    continue;
                }

                // 避震器：上端固定在輪拱頂，下端在下控制臂上
                Vector3 top = W.shockTop, bot = ShockBottom(W, lowJ), dir = (bot - top).normalized;
                float len = Vector3.Distance(top, bot);
                Link(W.rod, top, top + dir * (W.springRest * 0.62f), 0.011f * k);          // 活塞桿（固定在上端）
                Link(W.body, bot, bot - dir * (W.springRest * 0.5f), 0.026f * k);           // 阻尼筒（固定在下端）
                Link(W.seatTop, top + dir * 0.01f, top + dir * 0.03f, 0.058f * k);        // 上彈簧座
                Link(W.seatBot, bot - dir * 0.05f, bot - dir * 0.03f, 0.058f * k);        // 下彈簧座
                // 彈簧：在兩個彈簧座之間，依距離縮放 → 看得到壓縮／伸長
                W.spring.localPosition = top + dir * 0.03f;
                W.spring.localRotation = Quaternion.LookRotation(dir, Vector3.forward);
                W.spring.localScale = new Vector3(1, 1, Mathf.Max(0.2f, (len - 0.08f) / Mathf.Max(0.01f, W.springRest - 0.08f)));
            }
        }

        /// <summary>螺旋彈簧（沿 +Z，長度 length），coils 圈，線徑 wire。</summary>
        static Mesh SpringMesh(float length, float coilR, float wire, float coils)
        {
            var mb = new MeshBuilder();
            int steps = Mathf.CeilToInt(coils * 20), ring = 6;
            int prev = -1;
            for (int s = 0; s <= steps; s++)
            {
                float t = (float)s / steps, a = t * coils * Mathf.PI * 2;
                Vector3 p = new Vector3(Mathf.Cos(a) * coilR, Mathf.Sin(a) * coilR, t * length);
                Vector3 tan = new Vector3(-Mathf.Sin(a) * coilR * coils * Mathf.PI * 2, Mathf.Cos(a) * coilR * coils * Mathf.PI * 2, length).normalized;
                Vector3 nrm = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0), bin = Vector3.Cross(tan, nrm).normalized;
                nrm = Vector3.Cross(bin, tan).normalized;
                int start = mb.Count;
                for (int j = 0; j < ring; j++)
                {
                    float b = j * Mathf.PI * 2 / ring;
                    mb.AddV(p + (nrm * Mathf.Cos(b) + bin * Mathf.Sin(b)) * wire, new Vector2(t, (float)j / ring));
                }
                if (prev >= 0)
                    for (int j = 0; j < ring; j++)
                    {
                        int j2 = (j + 1) % ring;
                        int a0 = prev + j, a1 = prev + j2, b0 = start + j, b1 = start + j2;
                        Vector3 want = (mb.v[a0] + mb.v[b0]) * 0.5f - p;
                        mb.Tri(a0, b0, b1, want); mb.Tri(a0, b1, a1, want);
                    }
                prev = start;
            }
            return mb.ToMesh("spring");
        }
    }
}
