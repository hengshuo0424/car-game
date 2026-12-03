using System.Collections.Generic;
using UnityEngine;

namespace GaleRacing
{
    /// <summary>賽道中心線取樣資料（約 1 公尺一點），提供定位、曲率、圈數判斷。</summary>
    public class TrackData
    {
        public const float ROAD_HALF = 7f, KERB_W = 1.3f, WALL_OFF = 12.5f, SKIRT_OFF = 26f, WALL_H = 1.1f;

        public int N; public float len, step, mu;
        public Vector3[] pos, tan, right; // tan、right 為水平單位向量；right = 賽道右側
        public float[] slope, head, curv;   // head = 航向（弧度）；curv > 0 代表右彎
        public Vector2[] coarse;
        public Vector2 bmin, bmax;
        /// <summary>切彎區（髮夾彎內側護欄缺口）：0 = 無；±1 = 該側（右 +1／左 -1）。由 TrackBuilder 設定。</summary>
        public sbyte[] cutSide;

        public static Vector3 CR(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t0 = 0, t1 = t0 + Mathf.Pow(Mathf.Max(1e-4f, (p1 - p0).magnitude), 0.5f);
            float t2 = t1 + Mathf.Pow(Mathf.Max(1e-4f, (p2 - p1).magnitude), 0.5f);
            float t3 = t2 + Mathf.Pow(Mathf.Max(1e-4f, (p3 - p2).magnitude), 0.5f);
            float tt = Mathf.Lerp(t1, t2, t);
            Vector3 A1 = (t1 - tt) / (t1 - t0) * p0 + (tt - t0) / (t1 - t0) * p1;
            Vector3 A2 = (t2 - tt) / (t2 - t1) * p1 + (tt - t1) / (t2 - t1) * p2;
            Vector3 A3 = (t3 - tt) / (t3 - t2) * p2 + (tt - t2) / (t3 - t2) * p3;
            Vector3 B1 = (t2 - tt) / (t2 - t0) * A1 + (tt - t0) / (t2 - t0) * A2;
            Vector3 B2 = (t3 - tt) / (t3 - t1) * A2 + (tt - t1) / (t3 - t1) * A3;
            return (t2 - tt) / (t2 - t1) * B1 + (tt - t1) / (t2 - t1) * B2;
        }

        public static List<Vector3> Dense(Vector3[] pts, int sub)
        {
            var d = new List<Vector3>(); int n = pts.Length;
            for (int i = 0; i < n; i++)
            {
                Vector3 p0 = pts[(i - 1 + n) % n], p1 = pts[i], p2 = pts[(i + 1) % n], p3 = pts[(i + 2) % n];
                for (int k = 0; k < sub; k++) d.Add(CR(p0, p1, p2, p3, (float)k / sub));
            }
            return d;
        }

        public static Vector2[] Preview(TrackDef def, int count)
        {
            var d = Dense(def.pts, 12); var r = new Vector2[count];
            for (int i = 0; i < count; i++) { var p = d[i * d.Count / count]; r[i] = new Vector2(p.x, p.z); }
            return r;
        }

        public static TrackData Build(TrackDef def)
        {
            var T = new TrackData { mu = def.mu };
            var d = Dense(def.pts, 60);
            int m = d.Count; var cum = new float[m + 1];
            for (int i = 0; i < m; i++) cum[i + 1] = cum[i] + Vector3.Distance(d[i], d[(i + 1) % m]);
            T.len = cum[m]; T.N = Mathf.RoundToInt(T.len); T.step = T.len / T.N;
            int N = T.N;
            T.pos = new Vector3[N]; T.tan = new Vector3[N]; T.right = new Vector3[N]; T.slope = new float[N]; T.head = new float[N]; T.curv = new float[N];
            int seg = 0;
            for (int i = 0; i < N; i++)
            {
                float s = i * T.step;
                while (seg < m - 1 && cum[seg + 1] < s) seg++;
                float f = (s - cum[seg]) / Mathf.Max(1e-5f, cum[seg + 1] - cum[seg]);
                T.pos[i] = Vector3.Lerp(d[seg], d[(seg + 1) % m], f);
            }
            for (int i = 0; i < N; i++)
            {
                Vector3 a = T.pos[(i - 1 + N) % N], b = T.pos[(i + 1) % N], dv = b - a;
                Vector3 hz = new Vector3(dv.x, 0, dv.z).normalized;
                T.tan[i] = hz; T.right[i] = new Vector3(hz.z, 0, -hz.x);
                T.slope[i] = dv.y / dv.magnitude; T.head[i] = Mathf.Atan2(hz.x, hz.z);
            }
            var raw = new float[N];
            for (int i = 0; i < N; i++) raw[i] = Mathf.DeltaAngle(T.head[(i - 5 + N) % N] * Mathf.Rad2Deg, T.head[(i + 5) % N] * Mathf.Rad2Deg) * Mathf.Deg2Rad / (10 * T.step);
            for (int i = 0; i < N; i++) { float s = 0; for (int o = -6; o <= 6; o++) s += raw[(i + o + N) % N]; T.curv[i] = s / 13f; }
            var c = new List<Vector2>(); T.bmin = new Vector2(1e9f, 1e9f); T.bmax = new Vector2(-1e9f, -1e9f);
            for (int i = 0; i < N; i++) { var p = new Vector2(T.pos[i].x, T.pos[i].z); if (i % 6 == 0) c.Add(p); T.bmin = Vector2.Min(T.bmin, p); T.bmax = Vector2.Max(T.bmax, p); }
            T.coarse = c.ToArray();
            return T;
        }

        public Vector3 P(int i, float lat, float dy = 0) { i = ((i % N) + N) % N; return pos[i] + right[i] * lat + Vector3.up * dy; }
        public Vector3 Pabs(int i, float lat, float y) { var p = P(i, lat); p.y = y; return p; }
        public Quaternion Rot(int i) => Quaternion.Euler(0, head[((i % N) + N) % N] * Mathf.Rad2Deg, 0);
        public int Wrap(int i) => ((i % N) + N) % N;

        public float Dist(float x, float z)
        {
            float m = float.MaxValue; foreach (var p in coarse) { float dx = p.x - x, dz = p.y - z, d = dx * dx + dz * dz; if (d < m) m = d; }
            return Mathf.Sqrt(m);
        }

        /// <param name="window">局部搜尋範圍（索引 ±window）；飛越彎心／在落葉山坡上時用較大範圍。</param>
        public void Locate(ref int idx, Vector3 p, bool global, out float lat, out float y, int window = 45)
        {
            int best = idx; float bd = float.MaxValue;
            if (global) { for (int i = 0; i < N; i++) { float dx = p.x - pos[i].x, dz = p.z - pos[i].z, d = dx * dx + dz * dz; if (d < bd) { bd = d; best = i; } } }
            else { for (int o = -window; o <= window; o++) { int i = Wrap(idx + o); float dx = p.x - pos[i].x, dz = p.z - pos[i].z, d = dx * dx + dz * dz; if (d < bd) { bd = d; best = i; } } }
            idx = best;
            float ddx = p.x - pos[best].x, ddz = p.z - pos[best].z;
            float t = ddx * tan[best].x + ddz * tan[best].z;
            int j = t >= 0 ? Wrap(best + 1) : Wrap(best - 1);
            y = Mathf.Lerp(pos[best].y, pos[j].y, Mathf.Clamp01(Mathf.Abs(t) / step));
            lat = ddx * right[best].x + ddz * right[best].z;
        }
    }
}
