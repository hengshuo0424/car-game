using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GaleRacing
{
    /// <summary>程序化網格建構器：方塊、圓柱、球、側面輪廓擠出（車身）等。</summary>
    public class MeshBuilder
    {
        public readonly List<Vector3> v = new List<Vector3>();
        public readonly List<Vector2> uv = new List<Vector2>();
        public readonly List<int> t = new List<int>();

        public int Count => v.Count;

        public int AddV(Vector3 p, Vector2 u) { v.Add(p); uv.Add(u); return v.Count - 1; }

        /// <summary>加入三角形，並依 want 法線方向自動修正環繞順序（Unity 正面 = 順時針）。</summary>
        public void Tri(int a, int b, int c, Vector3 want)
        {
            Vector3 n = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
            if (Vector3.Dot(n, want) < 0) { t.Add(a); t.Add(c); t.Add(b); }
            else { t.Add(a); t.Add(b); t.Add(c); }
        }

        public void Quad(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 want, Vector2 u0, Vector2 u1, Vector2 u2, Vector2 u3)
        {
            int a = AddV(p0, u0), b = AddV(p1, u1), c = AddV(p2, u2), d = AddV(p3, u3);
            Tri(a, b, c, want); Tri(a, c, d, want);
        }
        public void Quad(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 want)
        {
            Quad(p0, p1, p2, p3, want, new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
        }
        public void QuadDouble(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 want)
        {
            Quad(p0, p1, p2, p3, want); Quad(p0, p1, p2, p3, -want);
        }

        public void Box(Vector3 c, Vector3 size, Quaternion rot, float tile = 0f)
        {
            Vector3 h = size * 0.5f;
            Vector3[] ax = { Vector3.right, Vector3.up, Vector3.forward };
            float[] hs = { h.x, h.y, h.z };
            for (int a = 0; a < 3; a++)
            {
                int ia = (a + 1) % 3, ib = (a + 2) % 3;
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 n = ax[a] * s;
                    Vector3 basePt = n * hs[a];
                    Vector3 U = ax[ia] * hs[ia], W = ax[ib] * hs[ib];
                    Vector3 p0 = c + rot * (basePt - U - W), p1 = c + rot * (basePt + U - W), p2 = c + rot * (basePt + U + W), p3 = c + rot * (basePt - U + W);
                    float su = tile > 0 ? hs[ia] * 2 / tile : 1, sw = tile > 0 ? hs[ib] * 2 / tile : 1;
                    if (tile > 0 && a == 1) { su = 0.001f; sw = 0.001f; }
                    // 側面的 UV 讓 v 方向沿高度（y 軸）
                    Vector2 u0, u1, u2, u3;
                    if (ib == 1) { u0 = new Vector2(0, 0); u1 = new Vector2(su, 0); u2 = new Vector2(su, sw); u3 = new Vector2(0, sw); }
                    else { u0 = new Vector2(0, 0); u1 = new Vector2(0, su); u2 = new Vector2(sw, su); u3 = new Vector2(sw, 0); }
                    Quad(p0, p1, p2, p3, rot * n, u0, u1, u2, u3);
                }
            }
        }

        /// <summary>沿本地 y 軸的圓柱（中心在 c），rTop=0 即為圓錐。</summary>
        public void Cylinder(Vector3 c, Quaternion rot, float rBot, float rTop, float h, int seg, bool caps = true)
        {
            float hh = h * 0.5f;
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2 / seg, a1 = (i + 1) * Mathf.PI * 2 / seg;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                Vector3 b0 = c + rot * (d0 * rBot - Vector3.up * hh), b1 = c + rot * (d1 * rBot - Vector3.up * hh);
                Vector3 t0 = c + rot * (d0 * rTop + Vector3.up * hh), t1 = c + rot * (d1 * rTop + Vector3.up * hh);
                Vector3 want = rot * ((d0 + d1) * 0.5f);
                float u0 = (float)i / seg, u1 = (float)(i + 1) / seg;
                if (rTop > 0.0001f) Quad(b0, b1, t1, t0, want, new Vector2(u0, 0), new Vector2(u1, 0), new Vector2(u1, 1), new Vector2(u0, 1));
                else { int a = AddV(b0, new Vector2(u0, 0)), b = AddV(b1, new Vector2(u1, 0)), cc = AddV(t0, new Vector2(u0, 1)); Tri(a, b, cc, want + rot * Vector3.up * 0.3f); }
                if (caps)
                {
                    Vector3 cb = c + rot * (-Vector3.up * hh);
                    int x0 = AddV(cb, new Vector2(0.5f, 0.5f)), x1 = AddV(b0, Vector2.zero), x2 = AddV(b1, Vector2.zero);
                    Tri(x0, x1, x2, rot * Vector3.down);
                    if (rTop > 0.0001f)
                    {
                        Vector3 ct = c + rot * (Vector3.up * hh);
                        int y0 = AddV(ct, new Vector2(0.5f, 0.5f)), y1 = AddV(t0, Vector2.zero), y2 = AddV(t1, Vector2.zero);
                        Tri(y0, y1, y2, rot * Vector3.up);
                    }
                }
            }
        }

        /// <summary>
        /// 車床旋轉成形：把 (x = 沿 X 軸位置, y = 半徑) 的輪廓繞 X 軸轉一圈。
        /// inside 為輪廓內側參考點（同座標系），用來決定面朝外的方向。
        /// treadMin > 0 時，半徑 ≥ treadMin 的點會做出交錯的胎紋塊（seg 需為 4 的倍數）。
        /// </summary>
        public void Lathe(IList<Vector2> prof, int seg, Vector2 inside, bool closed, float treadMin = 0f, float treadDip = 0f)
        {
            int n = prof.Count, b0 = v.Count;
            for (int s = 0; s <= seg; s++)
            {
                float a = s * Mathf.PI * 2 / seg, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                bool dip = treadMin > 0 && (s % 4) >= 2; // s == seg 時 seg%4==0，與 s == 0 接縫一致
                for (int j = 0; j < n; j++)
                {
                    var p = prof[j]; float rad = p.y;
                    if (dip && rad >= treadMin) rad *= 1 - treadDip;
                    AddV(new Vector3(p.x, rad * ca, rad * sa), new Vector2((float)s / seg, (float)j / Mathf.Max(1, n - 1)));
                }
            }
            int rows = closed ? n : n - 1;
            for (int s = 0; s < seg; s++)
            {
                float am = (s + 0.5f) * Mathf.PI * 2 / seg;
                Vector3 inW = new Vector3(inside.x, inside.y * Mathf.Cos(am), inside.y * Mathf.Sin(am));
                for (int j = 0; j < rows; j++)
                {
                    int j2 = (j + 1) % n;
                    int a = b0 + s * n + j, b = b0 + (s + 1) * n + j, c = b0 + (s + 1) * n + j2, d = b0 + s * n + j2;
                    Vector3 want = (v[a] + v[b] + v[c] + v[d]) * 0.25f - inW;
                    Tri(a, b, c, want); Tri(a, c, d, want);
                }
            }
        }

        public void Sphere(Vector3 c, Vector3 scale, Quaternion rot, int seg = 8, int rings = 5)
        {
            for (int r = 0; r < rings; r++)
            {
                float v0 = Mathf.PI * r / rings - Mathf.PI / 2, v1 = Mathf.PI * (r + 1) / rings - Mathf.PI / 2;
                for (int s = 0; s < seg; s++)
                {
                    float h0 = Mathf.PI * 2 * s / seg, h1 = Mathf.PI * 2 * (s + 1) / seg;
                    Vector3 P(float vv, float hh) => c + rot * Vector3.Scale(new Vector3(Mathf.Cos(vv) * Mathf.Cos(hh), Mathf.Sin(vv), Mathf.Cos(vv) * Mathf.Sin(hh)), scale);
                    Vector3 p0 = P(v0, h0), p1 = P(v0, h1), p2 = P(v1, h1), p3 = P(v1, h0);
                    Vector3 want = ((p0 + p1 + p2 + p3) * 0.25f - c);
                    if (r == 0) { int a = AddV(p0, Vector2.zero), b = AddV(p2, Vector2.zero), d = AddV(p3, Vector2.zero); Tri(a, b, d, want); }
                    else if (r == rings - 1) { int a = AddV(p0, Vector2.zero), b = AddV(p1, Vector2.zero), d = AddV(p2, Vector2.zero); Tri(a, b, d, want); }
                    else Quad(p0, p1, p2, p3, want);
                }
            }
        }

        /// <summary>以側面輪廓 (z, y) 沿 X 軸擠出成立體車身，平滑邊角共用頂點。</summary>
        public void Extrude(IList<Vector2> prof, float width, Vector3 off)
        {
            int n = prof.Count; float hx = width * 0.5f;
            float area = 0; for (int i = 0; i < n; i++) { var p = prof[i]; var q = prof[(i + 1) % n]; area += p.x * q.y - q.x * p.y; }
            float sgn = area > 0 ? 1 : -1;
            int[] inL = new int[n], inR = new int[n], outL = new int[n], outR = new int[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 e0 = (prof[i] - prof[(i - 1 + n) % n]).normalized, e1 = (prof[(i + 1) % n] - prof[i]).normalized;
                bool smooth = Vector2.Angle(e0, e1) < 32f;
                Vector3 pl = off + new Vector3(-hx, prof[i].y, prof[i].x), pr = off + new Vector3(hx, prof[i].y, prof[i].x);
                outL[i] = AddV(pl, prof[i]); outR[i] = AddV(pr, prof[i]);
                if (smooth) { inL[i] = outL[i]; inR[i] = outR[i]; } else { inL[i] = AddV(pl, prof[i]); inR[i] = AddV(pr, prof[i]); }
            }
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Vector2 e = prof[j] - prof[i];
                Vector3 want = new Vector3(0, -e.x, e.y) * sgn; // CCW 時外側在右手邊
                int a = outL[i], b = outR[i], c = inR[j], d = inL[j];
                Tri(a, b, c, want); Tri(a, c, d, want);
            }
            var tris = Triangulate(prof);
            for (int s = -1; s <= 1; s += 2)
            {
                int baseI = v.Count;
                for (int i = 0; i < n; i++) AddV(off + new Vector3(s * hx, prof[i].y, prof[i].x), prof[i]);
                for (int k = 0; k < tris.Count; k += 3) Tri(baseI + tris[k], baseI + tris[k + 1], baseI + tris[k + 2], new Vector3(s, 0, 0));
            }
        }

        public static List<int> Triangulate(IList<Vector2> p)
        {
            var res = new List<int>(); int n = p.Count; if (n < 3) return res;
            float area = 0; for (int i = 0; i < n; i++) { var a = p[i]; var b = p[(i + 1) % n]; area += a.x * b.y - b.x * a.y; }
            var idx = new List<int>(); for (int i = 0; i < n; i++) idx.Add(area > 0 ? i : n - 1 - i);
            int guard = 0;
            while (idx.Count > 3 && guard++ < 10000)
            {
                bool found = false;
                for (int k = 0; k < idx.Count; k++)
                {
                    int i0 = idx[(k - 1 + idx.Count) % idx.Count], i1 = idx[k], i2 = idx[(k + 1) % idx.Count];
                    Vector2 a = p[i0], b = p[i1], c = p[i2];
                    float cr = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
                    if (cr <= 1e-7f) continue;
                    bool inside = false;
                    foreach (int m in idx) { if (m == i0 || m == i1 || m == i2) continue; if (InTri(p[m], a, b, c)) { inside = true; break; } }
                    if (inside) continue;
                    res.Add(i0); res.Add(i1); res.Add(i2); idx.RemoveAt(k); found = true; break;
                }
                if (!found) { idx.RemoveAt(0); }
            }
            if (idx.Count == 3) { res.Add(idx[0]); res.Add(idx[1]); res.Add(idx[2]); }
            return res;
        }
        static bool InTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
            float d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y);
            float d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(neg && pos);
        }

        public Mesh ToMesh(string name = "mesh")
        {
            var m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }
    }

    /// <summary>2D 輪廓繪製工具（類似 Canvas Path）。</summary>
    public class Prof
    {
        public readonly List<Vector2> pts = new List<Vector2>();
        Vector2 cur;
        void Add(Vector2 p) { if (pts.Count == 0 || (pts[pts.Count - 1] - p).sqrMagnitude > 1e-6f) pts.Add(p); cur = p; }
        public Prof M(float z, float y) { Add(new Vector2(z, y)); return this; }
        public Prof L(float z, float y) { Add(new Vector2(z, y)); return this; }
        public Prof Arc(float cz, float cy, float r, float a0, float a1, int steps = 10)
        {
            for (int i = 0; i <= steps; i++) { float a = Mathf.Lerp(a0, a1, (float)i / steps); Add(new Vector2(cz + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r)); }
            return this;
        }
        public Prof Q(float cz, float cy, float z, float y, int steps = 8)
        {
            Vector2 p0 = cur, c = new Vector2(cz, cy), p1 = new Vector2(z, y);
            for (int i = 1; i <= steps; i++) { float t = (float)i / steps; Add((1 - t) * (1 - t) * p0 + 2 * (1 - t) * t * c + t * t * p1); }
            return this;
        }
        public List<Vector2> Done()
        {
            if (pts.Count > 1 && (pts[0] - pts[pts.Count - 1]).sqrMagnitude < 1e-6f) pts.RemoveAt(pts.Count - 1);
            return pts;
        }
    }
}
