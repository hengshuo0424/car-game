using UnityEngine;
using UnityEngine.Rendering;

namespace GaleRacing
{
    /// <summary>程序化紋理（柏油路、草地、沙地、雪地、路緣石、護欄、窗戶…）。</summary>
    public static class ProcTex
    {
        static System.Random R = new System.Random(1234);
        static float Rnd() => (float)R.NextDouble();

        static Texture2D New(int w, int h, bool repeat = true)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true);
            t.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Trilinear; t.anisoLevel = 8; return t;
        }
        static Texture2D Finish(Texture2D t, Color[] px) { t.SetPixels(px); t.Apply(true); return t; }
        static void Fill(Color[] px, Color c) { for (int i = 0; i < px.Length; i++) px[i] = c; }
        static void Blend(Color[] px, int w, int h, int x, int y, Color c, float a)
        {
            x = ((x % w) + w) % w; y = ((y % h) + h) % h; int i = y * w + x; px[i] = Color.Lerp(px[i], c, a);
        }
        static void Rect(Color[] px, int w, int h, int x0, int y0, int rw, int rh, Color c, float a = 1f)
        {
            for (int y = y0; y < y0 + rh; y++) for (int x = x0; x < x0 + rw; x++) if (x >= 0 && y >= 0 && x < w && y < h) px[y * w + x] = Color.Lerp(px[y * w + x], c, a);
        }
        static void Speckle(Color[] px, int w, int h, int n, Color[] cols, float alpha, int smin, int smax)
        {
            for (int k = 0; k < n; k++)
            {
                int x = (int)(Rnd() * w), y = (int)(Rnd() * h), s = smin + (int)(Rnd() * (smax - smin + 1));
                Color c = cols[(int)(Rnd() * cols.Length) % cols.Length]; float a = Rnd() * alpha;
                for (int dy = 0; dy < s; dy++) for (int dx = 0; dx < s; dx++) Blend(px, w, h, x + dx, y + dy, c, a);
            }
        }
        public static Color Hex(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }

        public static Texture2D Asphalt(Color baseC, bool yellowCenter, bool snow)
        {
            int w = 512, h = 512; var px = new Color[w * h]; Fill(px, baseC);
            Speckle(px, w, h, 16000, new[] { Color.black, Color.white, Color.gray }, 0.25f, 1, 3);
            Rect(px, w, h, (int)(w * 0.2f), 0, (int)(w * 0.12f), h, Color.black, 0.16f);
            Rect(px, w, h, (int)(w * 0.68f), 0, (int)(w * 0.12f), h, Color.black, 0.16f);
            if (snow)
                for (int k = 0; k < 60; k++) { int cx = Rnd() < 0.5f ? (int)(Rnd() * 40) : w - (int)(Rnd() * 40); int cy = (int)(Rnd() * h); int r = 8 + (int)(Rnd() * 16); for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++) if (x * x + y * y * 3 < r * r) Blend(px, w, h, cx + x, cy + y, new Color(0.94f, 0.96f, 1f), 0.6f); }
            Rect(px, w, h, (int)(w * 0.03f), 0, (int)(w * 0.018f), h, new Color(0.92f, 0.92f, 0.92f));
            Rect(px, w, h, (int)(w * 0.952f), 0, (int)(w * 0.018f), h, new Color(0.92f, 0.92f, 0.92f));
            Rect(px, w, h, (int)(w * 0.492f), 0, (int)(w * 0.016f), (int)(h * 0.45f), yellowCenter ? Hex("#f2c230") : new Color(0.93f, 0.93f, 0.93f));
            return Finish(New(w, h), px);
        }

        public static Texture2D Ground(string type)
        {
            int w = 256, h = 256; var px = new Color[w * h];
            Color baseC; Color[] cols;
            switch (type)
            {
                case "sand": baseC = Hex("#d29a5c"); cols = new[] { Hex("#c08448"), Hex("#e2b07a"), Hex("#b5763e"), Hex("#f0c58e") }; break;
                case "city": baseC = Hex("#1d1e24"); cols = new[] { Hex("#2a2b33"), Hex("#111111"), Hex("#33343c") }; break;
                case "snow": baseC = Hex("#eef3fa"); cols = new[] { Hex("#d8e2ef"), Color.white, Hex("#c9d6e6") }; break;
                case "concrete": baseC = Hex("#8d8f96"); cols = new[] { Hex("#777777"), Hex("#a0a2a8"), Hex("#6a6c72") }; break;
                default: baseC = Hex("#4f7d2c"); cols = new[] { Hex("#3d6a22"), Hex("#6a9a3a"), Hex("#2f5418"), Hex("#7fae48") }; break;
            }
            Fill(px, baseC); Speckle(px, w, h, 5000, cols, 0.6f, 1, 4);
            if (type == "sand") for (int y = 0; y < h; y += 16) for (int x = 0; x < w; x++) Blend(px, w, h, x, y + (int)(Mathf.Sin(x * 0.05f + y) * 4), Hex("#965a28"), 0.25f);
            if (type == "city" || type == "concrete") for (int i = 0; i < w; i += 64) { Rect(px, w, h, i, 0, 2, h, Hex("#303038"), 0.4f); Rect(px, w, h, 0, i, w, 2, Hex("#303038"), 0.4f); }
            return Finish(New(w, h), px);
        }

        public static Texture2D Kerb(bool night)
        {
            int w = 64, h = 64; var px = new Color[w * h];
            Rect(px, w, h, 0, 0, w, h / 2, night ? Hex("#ff2fa8") : Hex("#d62828"));
            Rect(px, w, h, 0, h / 2, w, h / 2, Hex("#f4f4f4"));
            Rect(px, w, h, 0, 0, 4, h, Color.black, 0.25f); Rect(px, w, h, w - 4, 0, 4, h, Color.black, 0.25f);
            return Finish(New(w, h), px);
        }

        /// <summary>護欄：u = 高度方向、v = 沿賽道。</summary>
        public static Texture2D Wall(string style, out Texture2D emission)
        {
            int w = 64, h = 128; var px = new Color[w * h]; var em = new Color[w * h]; Fill(em, Color.black);
            Color a, b;
            switch (style)
            {
                case "concrete": a = Hex("#cbb79a"); b = Hex("#c2ad8f"); break;
                case "neon": a = Hex("#3a3b45"); b = Hex("#34353e"); break;
                case "bluewhite": a = Hex("#2563eb"); b = Hex("#f4f7ff"); break;
                default: a = Hex("#d62828"); b = Hex("#f4f4f4"); break;
            }
            Rect(px, w, h, 0, 0, w, h / 2, a); Rect(px, w, h, 0, h / 2, w, h / 2, b);
            Speckle(px, w, h, 300, new[] { Color.black, Color.white }, 0.2f, 1, 2);
            if (style == "concrete") Rect(px, w, h, (int)(w * 0.6f), 0, (int)(w * 0.14f), h, Hex("#e8772e"));
            if (style == "neon") { Rect(px, w, h, (int)(w * 0.62f), 0, (int)(w * 0.1f), h, Hex("#18f0ff")); Rect(em, w, h, (int)(w * 0.62f), 0, (int)(w * 0.1f), h, Hex("#18f0ff")); }
            Rect(px, w, h, 0, 0, (int)(w * 0.08f), h, Color.black, 0.45f);
            emission = Finish(New(w, h), em);
            return Finish(New(w, h), px);
        }

        public static Texture2D Checker()
        {
            int w = 256, h = 32; var px = new Color[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = ((x / 16 + y / 16) % 2 == 0) ? new Color(0.95f, 0.95f, 0.95f) : new Color(0.07f, 0.07f, 0.07f);
            var t = Finish(New(w, h, false), px); t.filterMode = FilterMode.Bilinear; return t;
        }

        public static Texture2D Windows(out Texture2D emission)
        {
            int w = 128, h = 128; var px = new Color[w * h]; var em = new Color[w * h];
            Fill(px, Hex("#0d0f16")); Fill(em, Color.black);
            for (int y = 8; y < h - 8; y += 16) for (int x = 8; x < w - 8; x += 16)
                {
                    float r = Rnd(); Color c = r < 0.35f ? Hex("#ffd98a") : r < 0.45f ? Hex("#9be7ff") : r < 0.5f ? Hex("#ff9ad5") : Hex("#1a1e2a");
                    Rect(px, w, h, x, y, 9, 10, c); if (r < 0.5f) Rect(em, w, h, x, y, 9, 10, c);
                }
            emission = Finish(New(w, h), em);
            return Finish(New(w, h), px);
        }

        public static Texture2D Crowd()
        {
            int w = 256, h = 64; var px = new Color[w * h]; Fill(px, Hex("#555c6b"));
            var cols = new[] { Hex("#e63946"), Hex("#ffd23f"), Hex("#3a86ff"), Color.white, Hex("#2ec4b6"), Hex("#ff7b00"), Hex("#8338ec") };
            for (int k = 0; k < 900; k++) { int cx = (int)(Rnd() * w), cy = (int)(Rnd() * h); Color c = cols[(int)(Rnd() * cols.Length) % cols.Length]; for (int y = -2; y <= 2; y++) for (int x = -2; x <= 2; x++) if (x * x + y * y <= 5) Blend(px, w, h, cx + x, cy + y, c, 1); }
            return Finish(New(w, h), px);
        }

        public static Texture2D Chevron(bool pointRight)
        {
            int w = 128, h = 64; var px = new Color[w * h]; Fill(px, Hex("#ffd400"));
            for (int k = 0; k < 3; k++)
            {
                int xk = 18 + k * 36;
                for (int y = 8; y < h - 8; y++) for (int x = 0; x < w; x++)
                    {
                        float off = (h / 2f - Mathf.Abs(y - h / 2f)) * 0.7f;
                        float d = pointRight ? (x - xk - off) : ((w - 1 - x) - xk - off);
                        if (d >= 0 && d < 10) px[y * w + x] = Hex("#111111");
                    }
            }
            return Finish(New(w, h, false), px);
        }

        public static Texture2D Soft()
        {
            int s = 64; var px = new Color[s * s];
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++) { float d = Vector2.Distance(new Vector2(x, y), new Vector2(s / 2f, s / 2f)) / (s / 2f); float a = Mathf.Clamp01(1 - d); px[y * s + x] = new Color(1, 1, 1, a * a); }
            return Finish(New(s, s, false), px);
        }

        public static Texture2D Solid(Color c)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false); t.SetPixels(new[] { c, c, c, c }); t.Apply(); t.wrapMode = TextureWrapMode.Clamp; return t;
        }

        /// <summary>將賽道線條畫成小地圖 / 預覽圖。</summary>
        public static Texture2D TrackImage(Vector2[] pts, int w, int h, Color line, Color bg, float thick, out float scale, out Vector2 center, float margin = 14)
        {
            var px = new Color[w * h]; Fill(px, bg);
            Vector2 mn = new Vector2(1e9f, 1e9f), mx = new Vector2(-1e9f, -1e9f);
            foreach (var p in pts) { mn = Vector2.Min(mn, p); mx = Vector2.Max(mx, p); }
            center = (mn + mx) * 0.5f;
            scale = Mathf.Min((w - margin * 2) / (mx.x - mn.x), (h - margin * 2) / (mx.y - mn.y));
            Vector2 Map(Vector2 p, Vector2 c, float s) => new Vector2(w / 2f + (p.x - c.x) * s, h / 2f + (p.y - c.y) * s);
            for (int pass = 0; pass < 2; pass++)
            {
                float th = pass == 0 ? thick + 2 : thick; Color col = pass == 0 ? new Color(0, 0, 0, 0.6f) : line;
                for (int i = 0; i < pts.Length; i++)
                {
                    Vector2 a = Map(pts[i], center, scale), b = Map(pts[(i + 1) % pts.Length], center, scale);
                    int steps = Mathf.Max(1, (int)(Vector2.Distance(a, b) * 2));
                    for (int s = 0; s <= steps; s++)
                    {
                        Vector2 p = Vector2.Lerp(a, b, (float)s / steps); int r = Mathf.CeilToInt(th / 2);
                        for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++) if (x * x + y * y <= th * th / 4f) { int px0 = (int)p.x + x, py0 = (int)p.y + y; if (px0 >= 0 && py0 >= 0 && px0 < w && py0 < h) px[py0 * w + px0] = Color.Lerp(px[py0 * w + px0], new Color(col.r, col.g, col.b, 1), col.a); }
                    }
                }
            }
            Vector2 s0 = Map(pts[0], center, scale);
            for (int y = -4; y <= 4; y++) for (int x = -4; x <= 4; x++) { int px0 = (int)s0.x + x, py0 = (int)s0.y + y; if (px0 >= 0 && py0 >= 0 && px0 < w && py0 < h) px[py0 * w + px0] = Hex("#ff6a2b"); }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false); t.SetPixels(px); t.Apply(); t.wrapMode = TextureWrapMode.Clamp; return t;
        }
    }

    /// <summary>URP 材質工具（找不到 URP 時退回 Standard）。</summary>
    public static class MatLib
    {
        static Shader _lit, _unlit, _particle;
        public static Shader LitShader { get { if (_lit == null) _lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"); return _lit; } }
        public static Shader UnlitShader { get { if (_unlit == null) _unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color"); return _unlit; } }
        public static Shader ParticleShader { get { if (_particle == null) _particle = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit"); return _particle; } }

        public static Material Lit(Color c, float smooth = 0.3f, float metal = 0f, Texture tex = null, Vector2? tile = null)
        {
            var m = new Material(LitShader);
            m.color = c;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            if (tex != null) { m.mainTexture = tex; if (tile.HasValue) m.mainTextureScale = tile.Value; }
            return m;
        }
        public static Material Emissive(Color baseC, Color emis, float intensity, Texture map = null, Texture emisMap = null)
        {
            var m = Lit(baseC, 0.5f, 0f, map);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emis * intensity);
            if (emisMap != null) m.SetTexture("_EmissionMap", emisMap);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            return m;
        }
        public static void SetEmission(Material m, Color c, float i) { m.SetColor("_EmissionColor", c * i); }

        static void Transparentize(Material m, bool additive)
        {
            m.SetOverrideTag("RenderType", "Transparent");
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1);
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", additive ? 2 : 0);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_SrcBlendAlpha")) m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            if (m.HasProperty("_DstBlendAlpha")) m.SetFloat("_DstBlendAlpha", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
        }
        public static Material Glass(Color c)
        {
            var m = Lit(c, 0.95f, 0.2f); Transparentize(m, false); return m;
        }
        public static Material Unlit(Color c, Texture tex = null, bool transparent = false, bool additive = false)
        {
            var m = new Material(UnlitShader); m.color = c; if (tex != null) m.mainTexture = tex;
            if (transparent || additive) Transparentize(m, additive);
            return m;
        }
        public static Material Particle(Texture tex, bool additive)
        {
            var m = new Material(ParticleShader); m.mainTexture = tex; m.color = Color.white;
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            Transparentize(m, additive);
            return m;
        }
    }

    public static class FontLib
    {
        static Font _f;
        public static Font Font
        {
            get
            {
                if (_f == null)
                {
                    // 優先用專案內建的開源字型（Noto Sans TC，SIL OFL）：網頁版（WebGL）沒有系統字型可用
                    _f = Resources.Load<Font>("Fonts/NotoSansTC-Regular");
                    if (_f == null)
                        _f = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft JhengHei UI", "Microsoft JhengHei", "Microsoft YaHei", "PingFang TC", "Noto Sans CJK TC", "Arial Unicode MS", "Arial" }, 32);
                }
                return _f;
            }
        }
        /// <summary>建立 3D 文字。height = 文字行高（公尺）。文字正面朝向 -Z（從 -Z 往 +Z 看可正常閱讀）。</summary>
        public static TextMesh Text3D(string s, Transform parent, Vector3 localPos, Quaternion localRot, float height, Color c)
        {
            var go = new GameObject("Text_" + s);
            go.transform.SetParent(parent, false); go.transform.localPosition = localPos; go.transform.localRotation = localRot;
            var tm = go.AddComponent<TextMesh>();
            tm.font = Font; tm.fontSize = 64; tm.characterSize = height * 10f / 64f; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
            tm.text = s; tm.color = c; tm.fontStyle = FontStyle.Bold;
            go.GetComponent<MeshRenderer>().sharedMaterial = TextMat;
            return tm;
        }

        /// <summary>有深度測試的字型材質（預設 Font.material 會穿透所有物體顯示）。</summary>
        static Material _textMat;
        static Material TextMat
        {
            get
            {
                if (_textMat == null)
                {
                    var sh = Shader.Find("GaleRacing/Text3D");
                    if (sh == null) return Font.material; // 找不到時退回預設
                    _textMat = new Material(sh) { name = "GaleText3D", mainTexture = Font.material.mainTexture };
                    Font.textureRebuilt += f => { if (f == _f && _textMat != null) _textMat.mainTexture = f.material.mainTexture; };
                }
                return _textMat;
            }
        }
    }
}
