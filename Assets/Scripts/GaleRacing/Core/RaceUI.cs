using UnityEngine;
using UnityEngine.InputSystem;

namespace GaleRacing
{
    /// <summary>所有介面（IMGUI）：主選單、HUD（速度表、轉速、氮氣、名次、圈數、小地圖）、暫停、結算。</summary>
    public class RaceUI : MonoBehaviour
    {
        GameManager G; bool styled, songList; float menuH = 1900; GUIStyle sList, sListSel;
        GUIStyle sTitle, sTag, sH2, sText, sSmall, sTiny, sBtn, sCard, sCardSel, sHuge, sBig, sMid, sCenter, sStart, sOpt, sOptSel, sSeg, sSegSel;
        Texture2D tWhite, tCard, tCardSel, tBtn, tBtnHover, tAccent, tOpt, tOptSel;
        Texture2D[] previews; Texture2D minimap; float mmScale; Vector2 mmCenter;
        Vector2 scroll; float W; const float H = 1080;
        string msg = "", sub = ""; float msgT, subT, hintT;
        static readonly Color Accent = new Color(1f, 0.42f, 0.17f), Accent2 = new Color(0.17f, 0.85f, 1f), Gold = new Color(1f, 0.82f, 0.25f), Muted = new Color(0.62f, 0.66f, 0.76f);

        public static string Fmt(float t)
        {
            if (t < 0 || float.IsNaN(t) || float.IsInfinity(t)) return "--:--.---";
            int m = (int)(t / 60); float s = t - m * 60; return m.ToString("00") + ":" + s.ToString("00.000");
        }
        public void Msg(string s, float d) { msg = s; msgT = d; }
        public void Sub(string s, float d) { sub = s; subT = d; }
        public void ShowKeysHint() { hintT = 7f; }

        void Awake() { G = GetComponent<GameManager>(); }

        public void OnTrackBuilt()
        {
            var T = G.Track; var pts = new Vector2[T.N / 4];
            for (int i = 0; i < pts.Length; i++) pts[i] = new Vector2(T.pos[i * 4].x, T.pos[i * 4].z);
            if (minimap != null) Destroy(minimap);
            minimap = ProcTex.TrackImage(pts, 256, 256, new Color(0.9f, 0.92f, 0.98f), new Color(0, 0, 0, 0), 6, out mmScale, out mmCenter, 18);
        }

        GUIStyle sCardDesc;
        GUIStyle St(int size, Color c, TextAnchor a = TextAnchor.UpperLeft, FontStyle fs = FontStyle.Normal)
        {
            var s = new GUIStyle { font = FontLib.Font, fontSize = size, alignment = a, fontStyle = fs, wordWrap = false, richText = true, clipping = TextClipping.Overflow };
            s.normal.textColor = c; return s;
        }
        GUIStyle BtnStyle(Texture2D n, Texture2D h, int size, Color c)
        {
            var s = St(size, c, TextAnchor.MiddleCenter, FontStyle.Bold);
            s.normal.background = n; s.hover.background = h; s.active.background = h; s.hover.textColor = c; s.active.textColor = c;
            s.border = new RectOffset(2, 2, 2, 2); return s;
        }
        void Init()
        {
            tWhite = ProcTex.Solid(Color.white);
            tCard = ProcTex.Solid(new Color(1, 1, 1, 0.06f)); tCardSel = ProcTex.Solid(new Color(1f, 0.42f, 0.17f, 0.22f));
            tBtn = ProcTex.Solid(new Color(1, 1, 1, 0.1f)); tBtnHover = ProcTex.Solid(new Color(1, 1, 1, 0.2f));
            tAccent = ProcTex.Solid(Accent); tOpt = ProcTex.Solid(new Color(1, 1, 1, 0.05f)); tOptSel = ProcTex.Solid(new Color(0.17f, 0.85f, 1f, 0.16f));
            sTitle = St(64, Accent, TextAnchor.UpperLeft, FontStyle.Bold); sTag = St(18, Muted);
            sH2 = St(22, new Color(0.85f, 0.88f, 0.95f), TextAnchor.MiddleLeft, FontStyle.Bold);
            sText = St(20, Color.white); sSmall = St(16, Muted); sTiny = St(14, Muted);
            sBtn = BtnStyle(tBtn, tBtnHover, 20, Color.white);
            sCard = BtnStyle(tCard, tBtnHover, 1, Color.white); sCardSel = BtnStyle(tCardSel, tCardSel, 1, Color.white);
            sOpt = BtnStyle(tOpt, tBtnHover, 20, Color.white); sOpt.alignment = TextAnchor.MiddleLeft; sOpt.padding = new RectOffset(46, 10, 0, 0);
            sOptSel = BtnStyle(tOptSel, tOptSel, 20, Color.white); sOptSel.alignment = TextAnchor.MiddleLeft; sOptSel.padding = new RectOffset(46, 10, 0, 0);
            sList = BtnStyle(tOpt, tBtnHover, 15, new Color(0.86f, 0.88f, 0.94f)); sList.alignment = TextAnchor.MiddleLeft; sList.padding = new RectOffset(12, 6, 0, 0); sList.fontStyle = FontStyle.Normal; sList.clipping = TextClipping.Clip;
            sListSel = BtnStyle(tOptSel, tOptSel, 15, Color.white); sListSel.alignment = TextAnchor.MiddleLeft; sListSel.padding = new RectOffset(12, 6, 0, 0); sListSel.clipping = TextClipping.Clip;
            sSeg = BtnStyle(tBtn, tBtnHover, 18, Color.white); sSegSel = BtnStyle(tAccent, tAccent, 18, new Color(0.07f, 0.07f, 0.07f));
            sStart = BtnStyle(tAccent, ProcTex.Solid(new Color(1f, 0.55f, 0.25f)), 34, new Color(0.07f, 0.07f, 0.07f));
            sHuge = St(150, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold); sBig = St(90, Color.white, TextAnchor.UpperLeft, FontStyle.Bold);
            sMid = St(30, Color.white, TextAnchor.UpperLeft, FontStyle.Bold); sCenter = St(34, Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            previews = new Texture2D[TrackDefs.All.Length];
            Color[] tc = { new Color(0.5f, 0.82f, 0.29f), new Color(1f, 0.7f, 0.42f), new Color(1f, 0.18f, 0.66f), new Color(0.75f, 0.89f, 1f), new Color(1f, 0.55f, 0.24f), new Color(0.1f, 0.94f, 1f), new Color(0.9f, 0.38f, 0.23f), new Color(1f, 0.85f, 0.3f), new Color(0.78f, 0.84f, 0.92f) };
            for (int i = 0; i < previews.Length; i++) previews[i] = ProcTex.TrackImage(TrackData.Preview(TrackDefs.All[i], 260), 260, 120, tc[i % tc.Length], new Color(0, 0, 0, 0.35f), 4, out _, out _, 12);
            tHue = new Texture2D(256, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < 256; i++) tHue.SetPixel(i, 0, Color.HSVToRGB(i / 255f, 1, 1));
            tHue.Apply();
            styled = true;
        }
        Texture2D tHue;

        void Box(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, tWhite); GUI.color = o; }
        void Label(Rect r, string s, GUIStyle st) { GUI.Label(r, s, st); }
        void Shadowed(Rect r, string s, GUIStyle st)
        {
            var c = st.normal.textColor; st.normal.textColor = new Color(0, 0, 0, 0.6f); GUI.Label(new Rect(r.x + 3, r.y + 3, r.width, r.height), s, st);
            st.normal.textColor = c; GUI.Label(r, s, st);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime; msgT -= dt; subT -= dt; hintT -= dt;
            if (G == null) return;
            if (G.State != RaceState.Menu) { title = false; settingsOpen = false; }
            if (G.State != RaceState.Paused) pauseGuide = false;
            if (G.State == RaceState.Paused)
            {
                if (RaceInput.PadBack) { if (!CloseOverlay()) G.TogglePause(); return; } // 手把 B：關指南／繼續比賽（鍵盤 Esc 由 GameManager 處理）
                if (pauseGuide && (RaceInput.PrevTab || RaceInput.NextTab)) guideTab = 1 - guideTab;    // Q / E 切換 鍵盤／手把 分頁（手把用十字鍵在分頁上左右切換）
                NavInput(); return;
            }
            if (G.State == RaceState.Results) { NavInput(); return; }
            if (G.State != RaceState.Menu) return;

            if (title) { TitleInput(); if (settingsOpen) NavInput(); return; }
            if (garage)
            {
                if (RaceInput.Back) { CloseGarage(); if (garageFromTitle) BackToTitle(); return; }
                if (RaceInput.PrevTab) CycleCar(-1);
                else if (RaceInput.NextTab) CycleCar(1);
                // 右搖桿旋轉鏡頭、LT / RT 縮放
                var rs = RaceInput.RightStick; var cam = G.Cam;
                if (rs.sqrMagnitude > 0.04f) { cam.garageSpin = false; cam.garageYaw += rs.x * dt * 2.2f; cam.garagePitch -= rs.y * dt * 1.2f; }
                cam.garageDist -= RaceInput.Zoom * dt * 4f;
                NavInput(); return;
            }
            // 主選單
            if (RaceInput.Back) { BackToTitle(); return; }
            if (RaceInput.PadStart) { G.StartRace(); return; }   // 手把 Start = 直接開賽
            if (RaceInput.PrevTab) CycleCar(-1); else if (RaceInput.NextTab) CycleCar(1);
            NavInput();
        }

        // ===================== 手把／鍵盤焦點導覽 =====================
        // 所有選單按鈕、滑桿、分段選擇都會登記成「可導覽項目」：
        // 十字鍵／左搖桿／方向鍵移動焦點（依畫面位置找最近的項目），A / Enter 按下，
        // 在滑桿與分段選擇上按左右可直接調整數值。滑鼠一移動就切回滑鼠模式。
        struct NavItem { public Rect abs, raw; public int kind; public bool scroll; }
        readonly System.Collections.Generic.List<NavItem> nav = new System.Collections.Generic.List<NavItem>(), navBuild = new System.Collections.Generic.List<NavItem>();
        int navFocus, navCounter, navPress = -1, navAdj; bool navActive, navScrollTo, inScroll; Vector2 navOffset; string navScreen = "";

        void NavInput()
        {
            var m = Mouse.current;
            if (m != null && (m.delta.ReadValue().sqrMagnitude > 9 || m.leftButton.wasPressedThisFrame)) navActive = false;
            if (nav.Count == 0) return;
            int dy = (RaceInput.MenuDown ? 1 : 0) - (RaceInput.MenuUp ? 1 : 0);
            int dx = (RaceInput.MenuRight ? 1 : 0) - (RaceInput.MenuLeft ? 1 : 0);
            bool ok = RaceInput.Confirm;
            if (dx == 0 && dy == 0 && !ok) return;
            navFocus = Mathf.Clamp(navFocus, 0, nav.Count - 1);
            if (!navActive) { navActive = true; navScrollTo = true; return; } // 第一次按只顯示焦點
            var it = nav[navFocus];
            if (dx != 0 && it.kind != 0) { navAdj = dx; G.PlaySfx(SfxBank.Shift, 0.25f); }
            else if (dx != 0 || dy != 0)
            {
                int n = Spatial(navFocus, dx != 0 ? new Vector2(dx, 0) : new Vector2(0, dy));
                if (n < 0) n = (navFocus + (dx != 0 ? dx : dy) + nav.Count) % nav.Count;
                if (n != navFocus) { navFocus = n; navScrollTo = true; G.PlaySfx(SfxBank.Shift, 0.3f); }
            }
            if (ok) { navPress = navFocus; G.PlaySfx(SfxBank.BeepLo, 0.4f); }
        }

        /// <summary>依畫面位置找指定方向上最接近的項目。</summary>
        int Spatial(int from, Vector2 dir)
        {
            Vector2 c = nav[from].abs.center; int best = -1; float bestS = float.MaxValue;
            for (int j = 0; j < nav.Count; j++)
            {
                if (j == from) continue;
                Vector2 d = nav[j].abs.center - c;
                float along = Vector2.Dot(d, dir); if (along < 6) continue;
                float perp = Mathf.Abs(dir.x != 0 ? d.y : d.x);
                float s = along + perp * 2.2f;
                if (s < bestS) { bestS = s; best = j; }
            }
            return best;
        }

        int NavReg(Rect r, int kind)
        {
            int id = navCounter++;
            if (Event.current.type == EventType.Layout)
                navBuild.Add(new NavItem { raw = r, abs = new Rect(r.position + (inScroll ? navOffset : Vector2.zero), r.size), kind = kind, scroll = inScroll });
            if (navActive && id == navFocus && Event.current.type == EventType.Repaint)
            {
                float a = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 8f); var c = new Color(Gold.r, Gold.g, Gold.b, a); const float t = 3;
                var o = new Rect(r.x - 5, r.y - 5, r.width + 10, r.height + 10);
                Box(new Rect(o.x, o.y, o.width, t), c); Box(new Rect(o.x, o.yMax - t, o.width, t), c);
                Box(new Rect(o.x, o.y, t, o.height), c); Box(new Rect(o.xMax - t, o.y, t, o.height), c);
            }
            return id;
        }
        bool NavHit(int id) { if (navPress == id) { navPress = -1; return true; } return false; }
        int NavAdjust(int id) { if (navAdj != 0 && id == navFocus) { int a = navAdj; navAdj = 0; return a; } return 0; }

        /// <summary>可用滑鼠或手把／鍵盤按下的按鈕。</summary>
        bool NB(Rect r, GUIContent c, GUIStyle st) { int id = NavReg(r, 0); bool b = GUI.Button(r, c, st); return NavHit(id) || b; }
        bool NB(Rect r, string text, GUIStyle st) => NB(r, new GUIContent(text), st);
        /// <summary>可用手把左右調整的滑桿（每次 5%）。</summary>
        float NSlider(Rect r, float v, float min, float max)
        {
            int id = NavReg(new Rect(r.x, r.y - 8, r.width, r.height + 16), 1);
            float nv = GUI.HorizontalSlider(r, v, min, max);
            int a = NavAdjust(id); if (a != 0) nv = Mathf.Clamp(nv + a * (max - min) * 0.05f, min, max);
            NavHit(id); return nv;
        }

        void NavBegin(string screen)
        {
            navCounter = 0;
            if (Event.current.type == EventType.Layout) navBuild.Clear();
            if (screen != navScreen) { navScreen = screen; navFocus = 0; navPress = -1; navAdj = 0; navScrollTo = true; }
        }
        void NavEnd()
        {
            if (Event.current.type != EventType.Layout) return;
            nav.Clear(); nav.AddRange(navBuild);
            if (navFocus >= nav.Count) navFocus = Mathf.Max(0, nav.Count - 1);
            if (navPress >= nav.Count) navPress = -1;
        }
        /// <summary>讓捲動區自動捲到焦點項目。</summary>
        void NavScroll(ref Vector2 sc, float viewH)
        {
            if (!navScrollTo || !navActive || navFocus >= nav.Count) return;
            var it = nav[navFocus]; navScrollTo = false; if (!it.scroll) return;
            if (it.raw.y - 30 < sc.y) sc.y = Mathf.Max(0, it.raw.y - 30);
            else if (it.raw.yMax + 30 > sc.y + viewH) sc.y = it.raw.yMax + 30 - viewH;
        }

        // ===================== 標題畫面（主畫面） =====================
        public bool title = true; bool settingsOpen, garageFromTitle;
        int titlePhase, titleSel; float titleT, phaseT, fadeT = 1.4f; Vector2 lastMouse;
        Texture2D tGradV, tGradH;
        static readonly (string name, string en, string desc)[] TitleItems =
        {
            ("開始遊戲", "START", "選擇車輛、賽道與比賽設定"),
            ("快速比賽", "QUICK RACE", "用上次的設定直接開賽"),
            ("車庫", "GARAGE", "換顏色・車漆質感・看車輛數據"),
            ("設定", "OPTIONS", "音量・背景音樂・播放順序"),
            ("離開遊戲", "EXIT", "關閉遊戲"),
        };

        void BackToTitle() { RaceInput.RecalibratePad(); title = true; titlePhase = 1; phaseT = 0; settingsOpen = false; garageFromTitle = false; G.Save(); }

        void TitleInput()
        {
            if (titlePhase == 0) { if (titleT > 0.6f && RaceInput.AnyKey) { titlePhase = 1; phaseT = 0; G.PlaySfx(SfxBank.BeepHi, 0.5f); } return; }
            if (settingsOpen) { if (RaceInput.Back) { if (cockpitAdj) CloseCockpit(); else { settingsOpen = false; G.Save(); } } return; }
            if (RaceInput.MenuUp) { titleSel = (titleSel + TitleItems.Length - 1) % TitleItems.Length; G.PlaySfx(SfxBank.Shift, 0.4f); }
            if (RaceInput.MenuDown) { titleSel = (titleSel + 1) % TitleItems.Length; G.PlaySfx(SfxBank.Shift, 0.4f); }
            if (RaceInput.Confirm) { navActive = true; TitleActivate(titleSel); }
            else if (RaceInput.Back) { titlePhase = 0; titleT = 0.6f; }
        }

        void TitleActivate(int i)
        {
            G.PlaySfx(SfxBank.BeepLo, 0.6f);
            switch (i)
            {
                case 0: title = false; break;
                case 1: title = false; G.StartRace(); break;
                case 2: title = false; garageFromTitle = true; OpenGarage(); break;
                case 3: settingsOpen = true; break;
                case 4:
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#else
                    Application.Quit();
#endif
                    break;
            }
        }

        static float EaseOut(float x) { x = Mathf.Clamp01(x); return 1 - (1 - x) * (1 - x) * (1 - x); }

        void DrawTitle()
        {
            if (cockpitAdj) { DrawCockpitPanel(); return; }   // 車內視角設定：畫面交給即時預覽
            float dt = Time.unscaledDeltaTime; titleT += dt; phaseT += dt; fadeT -= dt;
            if (tGradV == null)
            {
                tGradV = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int i = 0; i < 64; i++) tGradV.SetPixel(0, i, new Color(0, 0, 0, Mathf.SmoothStep(0, 1, i / 63f)));
                tGradV.Apply();
                tGradH = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int i = 0; i < 64; i++) tGradH.SetPixel(i, 0, new Color(0, 0, 0, Mathf.SmoothStep(1, 0, i / 63f)));
                tGradH.Apply();
            }
            var bg = new Color(0.02f, 0.03f, 0.07f);
            // 暗角：上、下、左
            GUI.color = new Color(bg.r, bg.g, bg.b, 0.85f); GUI.DrawTexture(new Rect(0, 0, W, 300), tGradV);
            GUI.color = new Color(bg.r, bg.g, bg.b, 0.9f); GUI.DrawTextureWithTexCoords(new Rect(0, H - 380, W, 380), tGradV, new Rect(0, 1, 1, -1));
            GUI.color = new Color(bg.r, bg.g, bg.b, 0.8f); GUI.DrawTexture(new Rect(0, 0, Mathf.Min(1100, W * 0.62f), H), tGradH);
            GUI.color = Color.white;

            // 速度線
            for (int i = 0; i < 16; i++)
            {
                float sp = 500 + (i * 137 % 7) * 160, len = 140 + (i * 53 % 5) * 90;
                float x = W - Mathf.Repeat(titleT * sp + i * 977, W + len * 2) + len * 0.5f;
                float y = 110 + (i * 71 % 17) * 17;
                Box(new Rect(x, y, len, i % 3 == 0 ? 3 : 2), new Color(1f, 0.55f, 0.25f, 0.06f + (i % 4) * 0.035f));
            }

            // 標誌（斜體＋滑入）
            float e = EaseOut((titleT - 0.25f) / 0.9f);
            float lx = 90 - (1 - e) * 500; var la = Mathf.Clamp01(e * 1.4f);
            var baseM = GUI.matrix;
            var pivot = new Vector3(lx, 260, 0);
            var shear = Matrix4x4.identity; shear.m01 = -0.2f;
            GUI.matrix = baseM * Matrix4x4.Translate(pivot) * shear * Matrix4x4.Translate(-pivot);
            var logo = St(150, new Color(1, 1, 1, la), TextAnchor.UpperLeft, FontStyle.Bold);
            var logoSh = St(150, new Color(0.9f, 0.25f, 0.05f, 0.9f * la), TextAnchor.UpperLeft, FontStyle.Bold);
            GUI.Label(new Rect(lx + 7, 98 + 7, 1200, 180), "疾風賽道", logoSh);
            GUI.Label(new Rect(lx, 98, 1200, 180), "疾風賽道", logo);
            float logoW = logo.CalcSize(new GUIContent("疾風賽道")).x;
            GUI.Label(new Rect(lx + logoW + 18, 112, 300, 180), "3D", St(120, new Color(Accent.r, Accent.g, Accent.b, la), TextAnchor.UpperLeft, FontStyle.Bold));
            Box(new Rect(lx + 6, 282, (logoW + 150) * e, 8), new Color(Accent.r, Accent.g, Accent.b, la));
            Box(new Rect(lx + 6, 294, (logoW + 150) * e * 0.55f, 3), new Color(Gold.r, Gold.g, Gold.b, la));
            GUI.matrix = baseM;
            Label(new Rect(lx + 10, 306, 900, 34), "G A L E   C I R C U I T　·　A R C A D E   R A C I N G", St(20, new Color(0.85f, 0.88f, 0.95f, la * 0.9f)));

            // 右上：最佳紀錄
            var br = new Rect(W - 360, 32, 330, 46 + TrackDefs.All.Length * 32);
            Box(br, new Color(0.03f, 0.045f, 0.09f, 0.7f * la)); Box(new Rect(br.x, br.y, 3, br.height), new Color(Gold.r, Gold.g, Gold.b, la));
            Label(new Rect(br.x + 18, br.y + 10, 300, 26), "<b>最佳單圈紀錄</b>", St(17, new Color(Gold.r, Gold.g, Gold.b, la)));
            for (int i = 0; i < TrackDefs.All.Length; i++)
            {
                var d = TrackDefs.All[i]; float best = PlayerPrefs.GetFloat("gale_best_" + d.id, -1);
                Label(new Rect(br.x + 18, br.y + 42 + i * 32, 200, 28), d.name, St(16, new Color(0.85f, 0.88f, 0.95f, la)));
                Label(new Rect(br.x + 150, br.y + 42 + i * 32, 162, 28), best > 0 ? Fmt(best) : "—", St(16, new Color(1, 1, 1, la), TextAnchor.UpperRight, FontStyle.Bold));
            }

            if (titlePhase == 0)
            {
                float blink = 0.35f + 0.65f * (0.5f + 0.5f * Mathf.Sin(titleT * 4f));
                var pr = new Rect(0, H - 250, W, 50);
                Shadowed(pr, "按任意鍵開始", St(34, new Color(1, 1, 1, blink * la), TextAnchor.MiddleCenter, FontStyle.Bold));
                Label(new Rect(0, H - 200, W, 30), "PRESS ANY KEY", St(17, new Color(Accent.r, Accent.g, Accent.b, blink * la), TextAnchor.MiddleCenter));
            }
            else
            {
                // 選單
                var mp = Event.current.mousePosition; bool moved = (mp - lastMouse).sqrMagnitude > 1; lastMouse = mp;
                float y0 = 430;
                for (int i = 0; i < TitleItems.Length; i++)
                {
                    float ie = EaseOut((phaseT - i * 0.06f) / 0.45f);
                    var r = new Rect(90 - (1 - ie) * 260, y0 + i * 72, 470, 62); bool sel = i == titleSel && !settingsOpen;
                    if (!settingsOpen && moved && r.Contains(mp) && titleSel != i) { titleSel = i; G.PlaySfx(SfxBank.Shift, 0.3f); }
                    if (sel)
                    {
                        Box(r, new Color(Accent.r, Accent.g, Accent.b, 0.92f * ie));
                        Box(new Rect(r.x - 14, r.y, 6, r.height), new Color(Gold.r, Gold.g, Gold.b, ie));
                    }
                    else Box(r, new Color(0.04f, 0.055f, 0.1f, 0.55f * ie));
                    var tc = sel ? new Color(0.07f, 0.07f, 0.07f, ie) : new Color(1, 1, 1, ie);
                    Label(new Rect(r.x + (sel ? 30 : 22), r.y, 300, r.height), "<b>" + TitleItems[i].name + "</b>", St(28, tc, TextAnchor.MiddleLeft));
                    Label(new Rect(r.x, r.y, r.width - 22, r.height), TitleItems[i].en + (sel ? "  ▶" : ""), St(15, sel ? new Color(0.1f, 0.08f, 0.05f, ie) : new Color(Muted.r, Muted.g, Muted.b, ie), TextAnchor.MiddleRight, FontStyle.Bold));
                    if (!settingsOpen && GUI.Button(r, GUIContent.none, GUIStyle.none)) { titleSel = i; TitleActivate(i); }
                }
                float de = EaseOut((phaseT - 0.3f) / 0.4f);
                Label(new Rect(94, y0 + TitleItems.Length * 72 + 8, 600, 28), TitleItems[titleSel].desc, St(18, new Color(0.85f, 0.88f, 0.95f, de)));
                var sp = CarFactory.Get(G.S.car);
                Label(new Rect(94, y0 + TitleItems.Length * 72 + 38, 700, 26), $"目前車輛：{sp.name}　·　賽道：{G.CurrentDef.name}　·　{G.S.laps} 圈・{G.S.opp} 位對手", St(15, new Color(Muted.r, Muted.g, Muted.b, de)));
            }

            // 底部：正在播放 + 操作提示
            TitleMusicBar(la);
            Label(new Rect(W - 760, H - 44, 730, 30), titlePhase == 0 ? "v1.0 · Unity 6" : "↑ ↓ 選擇　Enter 確認　Esc 返回　·　v1.0", St(15, new Color(Muted.r, Muted.g, Muted.b, la), TextAnchor.MiddleRight));

            if (settingsOpen) DrawTitleSettings();

            // 開場淡入
            if (fadeT > 0) Box(new Rect(0, 0, W, H), new Color(0, 0, 0, Mathf.Clamp01(fadeT / 1.2f)));
        }

        void TitleMusicBar(float a)
        {
            var mu = G.Music; var r = new Rect(30, H - 74, 620, 52);
            Box(r, new Color(0.03f, 0.045f, 0.09f, 0.72f * a)); Box(new Rect(r.x, r.y, 3, r.height), new Color(Accent2.r, Accent2.g, Accent2.b, a));
            string np = mu.mode == MusicPlayer.EURO ? mu.CurrentSong.title + "　<color=#9aa3bd>" + mu.CurrentSong.artist + "</color>" : (mu.mode == MusicPlayer.OFF ? "音樂關閉" : mu.NowPlaying().Replace("♪ ", ""));
            Label(new Rect(r.x + 16, r.y + 4, 480, 26), "♪ " + np, St(17, new Color(1, 1, 1, a)));
            if (mu.mode == MusicPlayer.EURO)
            {
                float p = Mathf.Clamp01(mu.SongPosition / mu.CurrentSong.Length);
                Box(new Rect(r.x + 16, r.y + 36, 470, 4), new Color(1, 1, 1, 0.12f * a)); Box(new Rect(r.x + 16, r.y + 36, 470 * p, 4), new Color(Accent2.r, Accent2.g, Accent2.b, a));
            }
            if (mu.mode != MusicPlayer.OFF)
            {
                if (GUI.Button(new Rect(r.xMax - 118, r.y + 8, 50, 36), "◀", sSeg)) mu.Prev();
                if (GUI.Button(new Rect(r.xMax - 62, r.y + 8, 50, 36), "▶", sSeg)) mu.Next();
            }
        }

        void DrawTitleSettings()
        {
            Box(new Rect(0, 0, W, H), new Color(0.01f, 0.02f, 0.05f, 0.6f));
            var r = new Rect(W / 2 - 400, H / 2 - 360, 800, 720); Box(r, new Color(0.05f, 0.065f, 0.12f, 0.97f)); Box(new Rect(r.x, r.y, r.width, 4), Accent);
            Label(new Rect(r.x, r.y + 26, r.width, 60), "<b>設定</b>", St(44, Color.white, TextAnchor.UpperCenter));
            float y = r.y + 110, x = r.x + 60, w = r.width - 120;
            VolumeSliders(ref y, x, w);
            y += 14;
            var mu = G.Music; int v = mu.mode;
            Label(new Rect(x, y, 130, 42), "背景音樂", St(19, Color.white, TextAnchor.MiddleLeft));
            if (Seg(new Rect(x + 130, y, w - 130, 42), new[] { "無音樂", "Eurobeat", "自選音樂" }, ref v, new[] { 0, 1, 2 })) mu.SetMode(v);
            y += 54;
            int o = mu.order;
            Label(new Rect(x, y, 130, 42), "播放順序", St(19, Color.white, TextAnchor.MiddleLeft));
            if (Seg(new Rect(x + 130, y, w - 130, 42), MusicPlayer.OrderNames, ref o, new[] { 0, 1, 2 })) mu.order = o;
            y += 54;
            HintsToggle(ref y, x, w);
            if (NB(new Rect(x, y, w, 44), "車內視角設定…（即時預覽）", sSeg)) OpenCockpit();
            y += 54;
            Label(new Rect(x, y, w, 26), "完整歌單（40 首）在「開始遊戲」的背景音樂區可以直接點選", sTiny);
            if (NB(new Rect(r.x + r.width / 2 - 130, r.yMax - 84, 260, 58), "完成", sSegSel)) { settingsOpen = false; G.Save(); }
        }

        // ===================== 車庫 =====================
        public bool garage; bool dragging;
        public void OpenGarage() { garage = true; G.Cam.SetGarage(true); RaceInput.RecalibratePad(); }
        public void CloseGarage() { garage = false; dragging = false; G.Cam.SetGarage(false); G.Save(); }
        void CycleCar(int d)
        {
            var sp = CarFactory.Specs; int i = 0;
            for (int k = 0; k < sp.Length; k++) if (sp[k].id == G.S.car) i = k;
            SelectCar(sp[(i + d + sp.Length) % sp.Length].id);
        }
        /// <summary>
        /// 換車的唯一入口：同一台車不重建，並做 0.25 秒防連點
        /// （避免滑鼠、手把焦點、LB/RB 在同一瞬間各觸發一次，造成選擇亂跳）。
        /// </summary>
        float lastCarSwitch = -10;
        void SelectCar(string id)
        {
            if (G.S.car == id || Time.unscaledTime - lastCarSwitch < 0.25f) return;
            lastCarSwitch = Time.unscaledTime;
            G.S.car = id; G.Save(); G.SetupShowroom();
        }

        void OnGUI()
        {
            if (G == null || G.Player == null) return;
            if (!styled) Init();
            float scale = Screen.height / H; W = Screen.width / scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            string screen = G.State == RaceState.Menu ? (title ? (settingsOpen ? "settings" : "title") : garage ? "garage" : "menu") : G.State.ToString() + (pauseGuide ? "_guide" : "");
            NavBegin(screen);
            switch (G.State)
            {
                case RaceState.Menu: if (title) DrawTitle(); else if (garage) DrawGarage(); else DrawMenu(); break;
                case RaceState.Paused: DrawHUD(); DrawPause(); break;
                case RaceState.Results: DrawHUD(); DrawResults(); break;
                default: DrawHUD(); break;
            }
            NavEnd();
        }

        // ===================== 主選單 =====================
        void Section(ref float y, string num, string title)
        {
            var r = new Rect(0, y, 26, 26); Box(r, Accent); GUI.Label(r, num, St(16, new Color(0.07f, 0.07f, 0.07f), TextAnchor.MiddleCenter, FontStyle.Bold));
            GUI.Label(new Rect(36, y - 2, 400, 30), title, sH2); y += 40;
        }
        bool Seg(Rect r, string[] labels, ref int value, int[] values)
        {
            // 整組登記成一個導覽項目：手把左右切換選項、A 循環到下一個
            int id = NavReg(r, 2);
            bool changed = false; float w = (r.width - (labels.Length - 1) * 6) / labels.Length;
            for (int i = 0; i < labels.Length; i++)
                if (GUI.Button(new Rect(r.x + i * (w + 6), r.y, w, r.height), labels[i], value == values[i] ? sSegSel : sSeg)) { value = values[i]; changed = true; }
            int cur = System.Array.IndexOf(values, value); if (cur < 0) cur = 0;
            int a = NavAdjust(id);
            if (a != 0) { int n = Mathf.Clamp(cur + a, 0, values.Length - 1); if (n != cur) { value = values[n]; changed = true; } }
            if (NavHit(id)) { value = values[(cur + 1) % values.Length]; changed = true; }
            return changed;
        }

        void DrawMenu()
        {
            var S = G.S; var mu = G.Music;
            Box(new Rect(0, 0, 640, H), new Color(0.025f, 0.035f, 0.07f, 0.9f));
            Box(new Rect(640, 0, 40, H), new Color(0.025f, 0.035f, 0.07f, 0.45f));
            float contentH = menuH; // 上一幀量到的實際內容高度（歌單展開時會變長）
            NavScroll(ref scroll, H - 150);
            scroll.y = Mathf.Clamp(scroll.y, 0, Mathf.Max(0, contentH - (H - 150)));
            scroll = GUI.BeginScrollView(new Rect(20, 16, 616, H - 150), scroll, new Rect(0, 0, 586, contentH), false, false);
            inScroll = true; navOffset = new Vector2(20, 16) - scroll;
            float y = 0;
            Shadowed(new Rect(0, y, 600, 80), "疾風賽道 3D", sTitle); y += 80;
            Label(new Rect(4, y, 600, 30), "GALE CIRCUIT · UNITY ARCADE RACING", sTag);
            if (NB(new Rect(448, y - 66, 130, 40), "◀ 主畫面", sSeg)) BackToTitle();
            y += 46;

            // --- 車輛 ---
            Section(ref y, "1", "選擇車輛");
            for (int i = 0; i < CarFactory.Specs.Length; i++)
            {
                var sp = CarFactory.Specs[i]; var r = new Rect((i % 3) * 194, y + (i / 3) * 210, 184, 200); bool sel = S.car == sp.id; // 每列三台
                if (NB(r, GUIContent.none, sel ? sCardSel : sCard)) SelectCar(sp.id);
                if (sel) { Box(new Rect(r.x, r.y, r.width, 3), Accent); }
                Label(new Rect(r.x + 12, r.y + 10, 170, 30), "<b>" + sp.name + "</b>", St(22, Color.white));
                Label(new Rect(r.x + 12, r.y + 40, 170, 20), sp.en, sTiny);
                // 介紹文字限制在卡片內：自動換行（最多兩行），超出的部分裁掉，不會壓到隔壁卡片
                if (sCardDesc == null) { sCardDesc = St(14, new Color(0.8f, 0.83f, 0.9f)); sCardDesc.wordWrap = true; sCardDesc.clipping = TextClipping.Clip; }
                Label(new Rect(r.x + 12, r.y + 60, 162, 40), sp.desc, sCardDesc);
                var rt = CarStats.Of(sp).rating;
                for (int k = 0; k < 3; k++)
                {
                    float yy = r.y + 112 + k * 28; Label(new Rect(r.x + 12, yy - 4, 50, 22), CarStats.RatingNames[k], sTiny);
                    Box(new Rect(r.x + 58, yy + 4, 112, 7), new Color(1, 1, 1, 0.1f)); Box(new Rect(r.x + 58, yy + 4, 112 * rt[k], 7), Color.Lerp(Accent, Gold, rt[k]));
                }
            }
            y += ((CarFactory.Specs.Length + 2) / 3) * 210 + 4;
            var gr = new Rect(0, y, 578, 58);
            if (NB(gr, "進入車庫：換顏色・看車輛數據", sOpt)) OpenGarage();
            Box(new Rect(gr.x + 10, gr.y + 15, 28, 28), Color.white); Box(new Rect(gr.x + 12, gr.y + 17, 24, 24), G.PlayerColor);
            Label(new Rect(gr.x + 300, gr.y, 266, 58), CarFactory.Finishes[Mathf.Clamp(S.finish, 0, CarFactory.Finishes.Length - 1)].name + "　▶", St(16, Muted, TextAnchor.MiddleRight));
            y += 76;

            // --- 賽道 ---
            Section(ref y, "2", "選擇賽道");
            for (int i = 0; i < TrackDefs.All.Length; i++)
            {
                var d = TrackDefs.All[i]; var r = new Rect((i % 2) * 293, y + (i / 2) * 262, 283, 252); bool sel = S.track == i;
                if (NB(r, GUIContent.none, sel ? sCardSel : sCard)) { if (S.track != i) { S.track = i; G.Save(); G.SetupShowroom(); } }
                if (sel) Box(new Rect(r.x, r.y, r.width, 3), Accent);
                GUI.DrawTexture(new Rect(r.x + 11, r.y + 11, 260, 120), previews[i]);
                Label(new Rect(r.x + 14, r.y + 138, 260, 30), "<b>" + d.name + "</b>", St(23, Color.white));
                Label(new Rect(r.x + 14, r.y + 168, 260, 20), d.en, sTiny);
                Label(new Rect(r.x + 14, r.y + 190, 260, 22), d.desc + (d.mu < 0.9f ? "　❄" : ""), St(15, new Color(0.8f, 0.83f, 0.9f)));
                float best = PlayerPrefs.GetFloat("gale_best_" + d.id, -1);
                if (best > 0) Label(new Rect(r.x + 14, r.y + 216, 260, 22), "最佳單圈 " + Fmt(best), St(15, Gold));
            }
            y += ((TrackDefs.All.Length + 1) / 2) * 262 + 16; // 依賽道數量排版（兩欄）

            // --- BGM ---
            Section(ref y, "3", "背景音樂 BGM");
            int mv = mu.mode;
            if (Seg(new Rect(0, y, 578, 44), new[] { "無音樂", "Eurobeat 歌單", "自選音樂" }, ref mv, new[] { 0, 1, 2 })) mu.SetMode(mv);
            y += 56;
            if (mu.mode == MusicPlayer.EURO)
            {
                var so = mu.CurrentSong;
                var card = new Rect(0, y, 578, 112); Box(card, new Color(1f, 0.42f, 0.17f, 0.12f)); Box(new Rect(card.x, card.y, 4, card.height), Accent);
                Label(new Rect(card.x + 18, card.y + 10, 400, 22), $"NOW PLAYING · {so.index + 1:00} / {EurobeatLib.Count}", St(14, Gold));
                Label(new Rect(card.x + 18, card.y + 32, 420, 34), "<b>" + so.title + "</b>", St(24, Color.white));
                Label(new Rect(card.x + 18, card.y + 64, 420, 22), $"{so.artist}　·　{so.bpm} BPM　·　{MusicPlayer.Time(so.Length)}", St(15, new Color(0.8f, 0.83f, 0.9f)));
                float prog = Mathf.Clamp01(mu.SongPosition / so.Length);
                Box(new Rect(card.x + 18, card.y + 94, 542, 5), new Color(1, 1, 1, 0.12f)); Box(new Rect(card.x + 18, card.y + 94, 542 * prog, 5), Accent2);
                if (NB(new Rect(card.x + 448, card.y + 24, 54, 54), "◀", sSeg)) mu.Prev();
                if (NB(new Rect(card.x + 508, card.y + 24, 54, 54), "▶", sSeg)) mu.Next();
                y += 124;
                int ov = mu.order;
                if (Seg(new Rect(0, y, 578, 38), MusicPlayer.OrderNames, ref ov, new[] { 0, 1, 2 })) mu.order = ov;
                y += 48;
                if (NB(new Rect(0, y, 578, 40), (songList ? "▲ 收起歌單" : "▼ 展開歌單") + $"（{EurobeatLib.Count} 首）", sSeg)) songList = !songList;
                y += 48;
                if (songList)
                {
                    for (int i = 0; i < EurobeatLib.Count; i++)
                    {
                        var r = new Rect((i % 2) * 292, y + (i / 2) * 36, 286, 32); bool sel = i == mu.song;
                        if (NB(r, $"{i + 1:00}  {EurobeatLib.Titles[i]}", sel ? sListSel : sList)) mu.PlaySong(i);
                        if (sel) Box(new Rect(r.x, r.y, 3, r.height), Accent2);
                    }
                    y += ((EurobeatLib.Count + 1) / 2) * 36 + 6;
                }
            }
            if (mu.mode == MusicPlayer.FILE)
            {
                for (int i = 0; i < Mathf.Min(mu.playlist.Count, 8); i++)
                {
                    bool cur = i == mu.current % Mathf.Max(1, mu.playlist.Count);
                    Label(new Rect(10, y, 560, 24), (cur ? "▶ " : "　 ") + mu.playlist[i].name, St(16, cur ? Accent2 : Muted)); y += 24;
                }
                float bw = 138;
                if (NB(new Rect(0, y + 4, bw, 40), "加入音樂檔…", sSeg)) mu.PickFile();
                if (NB(new Rect(bw + 8, y + 4, bw, 40), "重新載入", sSeg)) mu.LoadFolder();
                if (NB(new Rect((bw + 8) * 2, y + 4, bw, 40), "開啟資料夾", sSeg)) mu.OpenFolder();
                if (NB(new Rect((bw + 8) * 3, y + 4, bw, 40), "清除清單", sSeg)) mu.Clear();
                y += 54;
                Label(new Rect(0, y, 580, 22), string.IsNullOrEmpty(mu.status) ? "把 mp3 / ogg / wav 放進 BGM 資料夾即可" : mu.status, sTiny); y += 26;
            }
            Label(new Rect(0, y, 580, 22), "比賽中：N 下一首、M 音樂靜音（暫停選單也能切歌）", sTiny); y += 40;

            // --- 設定 ---
            Section(ref y, "4", "比賽設定");
            int v;
            Label(new Rect(0, y, 120, 40), "圈數", St(19, Color.white, TextAnchor.MiddleLeft)); v = S.laps; if (Seg(new Rect(130, y, 448, 40), new[] { "1", "2", "3", "5" }, ref v, new[] { 1, 2, 3, 5 })) { S.laps = v; G.Save(); }
            y += 50;
            Label(new Rect(0, y, 120, 40), "對手數量", St(19, Color.white, TextAnchor.MiddleLeft)); v = S.opp; if (Seg(new Rect(130, y, 448, 40), new[] { "0", "1", "3", "5" }, ref v, new[] { 0, 1, 3, 5 })) { S.opp = v; G.Save(); }
            y += 50;
            Label(new Rect(0, y, 120, 40), "難度", St(19, Color.white, TextAnchor.MiddleLeft)); v = S.diff; if (Seg(new Rect(130, y, 448, 40), new[] { "簡單", "普通", "困難" }, ref v, new[] { 0, 1, 2 })) { S.diff = v; G.Save(); }
            y += 58;
            VolumeSliders(ref y, 0, 578);
            menuH = y + 30;
            GUI.EndScrollView(); inScroll = false;

            if (NB(new Rect(30, H - 118, 596, 92), "開始比賽 ▶", sStart)) G.StartRace();

            // 右側資訊
            var hr = new Rect(W - 400, 24, 370, 372); Box(hr, new Color(0.04f, 0.055f, 0.1f, 0.78f));
            string[] help = { "W / ↑|油門", "S / ↓|煞車・倒車", "A D / ← →|轉向", "SPACE|手煞車（甩尾）", "SHIFT|氮氣加速", "C|切換視角", "R|重置車輛", "H|喇叭", "M / N|音樂靜音 / 下一首", "ESC|暫停" };
            for (int i = 0; i < help.Length; i++)
            {
                var p = help[i].Split('|');
                Label(new Rect(hr.x + 18, hr.y + 14 + i * 31, 140, 30), "<b>" + p[0] + "</b>", St(17, Color.white));
                Label(new Rect(hr.x + 160, hr.y + 14 + i * 31, 200, 30), p[1], St(17, new Color(0.8f, 0.83f, 0.9f)));
            }
            Label(new Rect(hr.x + 18, hr.y + 330, 340, 30), "也支援 Xbox / PS 手把", sTiny);
            var spc = CarFactory.Get(S.car);
            Shadowed(new Rect(W - 900, H - 210, 860, 80), "<b>" + spc.name + "</b>", St(64, Color.white, TextAnchor.UpperRight));
            Shadowed(new Rect(W - 900, H - 128, 860, 30), spc.en, St(20, Gold, TextAnchor.UpperRight));
            Shadowed(new Rect(W - 900, H - 90, 860, 30), "賽道：" + G.CurrentDef.name + "　" + G.CurrentDef.en, St(20, new Color(0.88f, 0.9f, 0.96f), TextAnchor.UpperRight));
            NowPlaying();
        }

        static readonly (string label, System.Func<CarStats, float> metric, System.Func<CarStats, CarSpec, string> text, int dir)[] SpecRows =
        {
            ("最大馬力", c => c.peakHp, (c, s) => $"{c.peakHp:0} hp @ {c.peakRpm:0} rpm", 1),
            ("最大扭力", c => c.torque, (c, s) => $"{c.torque:0} N·m @ 5200 rpm", 1),
            ("車重", c => c.mass, (c, s) => $"{c.mass:0} kg", -1),
            ("馬力重量比", c => c.hpPerTon, (c, s) => $"{c.hpPerTon:0} hp / 噸", 1),
            ("0–100 km/h", c => c.t100 < 0 ? 999 : c.t100, (c, s) => c.t100 < 0 ? "—" : $"{c.t100:0.00} 秒", -1),
            ("0–200 km/h", c => c.t200 < 0 ? 999 : c.t200, (c, s) => c.t200 < 0 ? "—" : $"{c.t200:0.00} 秒", -1),
            ("極速", c => c.topKmh, (c, s) => $"{c.topKmh:0} km/h", 1),
            ("100–0 煞車距離", c => c.brake100, (c, s) => $"{c.brake100:0.0} m", -1),
            ("過彎抓地 @150km/h", c => c.latG150, (c, s) => $"{c.latG150:0.00} G", 1),
            ("下壓力 @200km/h", c => c.downKg200, (c, s) => $"{c.downKg200:0} kg", 1),
            ("驅動／變速箱", c => 0, (c, s) => $"後輪驅動・{CarController.TopGear} 速密齒比", 0),
            ("軸距", c => 0, (c, s) => $"{c.wheelbase:0.00} m", 0),
            ("最大轉向角", c => 0, (c, s) => $"{c.steer:0}°", 0),
            ("胎寬 前／後", c => 0, (c, s) => $"{s.wF * 1000:0} / {s.wR * 1000:0} mm", 0),
        };

        void DrawGarage()
        {
            var S = G.S; var sp = CarFactory.Get(S.car); var cs = CarStats.Of(sp);
            var specs = CarFactory.Specs;

            // ---------- 左側：車輛與數據 ----------
            Box(new Rect(0, 0, 560, H), new Color(0.025f, 0.035f, 0.07f, 0.92f));
            float x = 32, w = 496, y = 22;
            Shadowed(new Rect(x, y, 200, 60), "車庫", St(48, Accent, TextAnchor.UpperLeft, FontStyle.Bold));
            Label(new Rect(x + 112, y + 24, 380, 30), "GARAGE · 選車・塗裝・車輛數據", sTag);
            y += 78;
            float tw = (w - 16) / 3f;
            for (int i = 0; i < specs.Length; i++)
                if (NB(new Rect(x + (i % 3) * (tw + 8), y + (i / 3) * 50, tw, 44), specs[i].name, S.car == specs[i].id ? sSegSel : sSeg)) SelectCar(specs[i].id);
            y += ((specs.Length + 2) / 3) * 50 + 8;   // 每列三個分頁
            Label(new Rect(x, y, w, 50), "<b>" + sp.name + "</b>", St(38, Color.white));
            Label(new Rect(x, y + 48, w, 24), sp.en + "　·　" + sp.desc, St(17, Gold));
            y += 88;

            for (int k = 0; k < 5; k++)
            {
                float v = cs.rating[k];
                Label(new Rect(x, y, 70, 24), CarStats.RatingNames[k], St(17, new Color(0.85f, 0.88f, 0.95f), TextAnchor.MiddleLeft));
                Box(new Rect(x + 70, y + 8, 370, 10), new Color(1, 1, 1, 0.1f));
                Box(new Rect(x + 70, y + 8, 370 * v, 10), Color.Lerp(Accent, Gold, v));
                Label(new Rect(x + 446, y, 50, 24), Mathf.RoundToInt(v * 100).ToString(), St(16, Muted, TextAnchor.MiddleRight));
                y += 31;
            }
            y += 10; Box(new Rect(x, y, w, 1), new Color(1, 1, 1, 0.15f)); y += 10;

            for (int i = 0; i < SpecRows.Length; i++)
            {
                var row = SpecRows[i];
                if (i % 2 == 0) Box(new Rect(x - 8, y, w + 16, 29), new Color(1, 1, 1, 0.035f));
                bool best = false;
                if (row.dir != 0)
                {
                    float mine = row.metric(cs), bestV = mine;
                    foreach (var o in specs) { float m = row.metric(CarStats.Of(o)); bestV = row.dir > 0 ? Mathf.Max(bestV, m) : Mathf.Min(bestV, m); }
                    best = Mathf.Abs(mine - bestV) < 1e-3f && specs.Length > 1;
                }
                Label(new Rect(x, y, 220, 29), row.label, St(17, Muted, TextAnchor.MiddleLeft));
                Label(new Rect(x + 200, y, w - 200, 29), row.text(cs, sp) + (best ? "  ★" : ""), St(18, best ? Gold : Color.white, TextAnchor.MiddleRight, FontStyle.Bold));
                y += 29;
            }
            y += 10;
            Label(new Rect(x, y, w, 22), "★ = 所有車款中最佳　數據依物理參數模擬估算（不含氮氣）", sTiny);
            Label(new Rect(x, y + 22, w, 22), "Q E 或 十字鍵選分頁＋A 切換車輛　右搖桿旋轉・LT RT 縮放　Esc / B 返回", sTiny);

            // ---------- 右上：按鈕 ----------
            if (NB(new Rect(W - 470, 24, 210, 60), garageFromTitle ? "◀ 返回主畫面" : "◀ 返回主選單", sSeg)) { CloseGarage(); if (garageFromTitle) BackToTitle(); }
            if (NB(new Rect(W - 250, 24, 226, 60), "開始比賽 ▶", sSegSel)) { CloseGarage(); G.StartRace(); return; }
            var cam = G.Cam;
            if (NB(new Rect(W - 250, 94, 226, 40), cam.garageSpin ? "自動旋轉：開" : "自動旋轉：關", sSeg)) cam.garageSpin = !cam.garageSpin;
            Label(new Rect(W - 600, 140, 576, 26), "滑鼠拖曳旋轉・上下拖曳改變角度・滾輪縮放", St(15, new Color(0.85f, 0.88f, 0.95f), TextAnchor.UpperRight));

            // ---------- 下方：塗裝 ----------
            float px = 580, pw = W - 600, ph = 262, py = H - ph - 18;
            Box(new Rect(px, py, pw, ph), new Color(0.025f, 0.035f, 0.07f, 0.88f));
            float cx = px + 22, cy = py + 16;
            string colName = S.color < 0 ? "自訂顏色" : CarFactory.PaletteNames[Mathf.Clamp(S.color, 0, CarFactory.PaletteNames.Length - 1)];
            Label(new Rect(cx, cy, 440, 30), "<b>車身顏色</b>　<color=#ffd240>" + colName + "</color>", St(20, Color.white));
            for (int i = 0; i < CarFactory.Palette.Length; i++)
            {
                var r = new Rect(cx + (i % 8) * 54, cy + 44 + (i / 8) * 56, 46, 46); bool sel = S.color == i;
                if (sel) Box(new Rect(r.x - 4, r.y - 4, 54, 54), Color.white);
                Box(r, ProcTex.Hex(CarFactory.Palette[i]));
                if (NB(r, new GUIContent("", CarFactory.PaletteNames[i]), GUIStyle.none))
                {
                    S.color = i; Color.RGBToHSV(ProcTex.Hex(CarFactory.Palette[i]), out S.hue, out S.sat, out S.val); G.RecolorPlayer();
                }
            }

            // 自訂 HSV
            float c2 = cx + 470, w2 = Mathf.Max(220, (pw - 470 - 44) * 0.56f);
            Label(new Rect(c2, cy, w2, 30), "<b>自訂顏色</b>", St(20, Color.white));
            var prev = new Rect(c2 + w2 - 46, cy - 4, 46, 34); Box(new Rect(prev.x - 2, prev.y - 2, prev.width + 4, prev.height + 4), S.color < 0 ? Color.white : new Color(1, 1, 1, 0.3f)); Box(prev, Color.HSVToRGB(S.hue, S.sat, S.val));
            float sy = cy + 50, sw = w2 - 70;
            GUI.DrawTexture(new Rect(c2 + 70, sy + 16, sw, 6), tHue);
            float nh = HsvSlider(c2, sy, sw, "色相", S.hue); sy += 46;
            Box(new Rect(c2 + 70, sy + 16, sw, 6), Color.HSVToRGB(S.hue, 1, 1) * 0.8f);
            float ns = HsvSlider(c2, sy, sw, "飽和", S.sat); sy += 46;
            Box(new Rect(c2 + 70, sy + 16, sw, 6), Color.HSVToRGB(S.hue, S.sat, 1));
            float nv = HsvSlider(c2, sy, sw, "明度", S.val);
            if (nh != S.hue || ns != S.sat || nv != S.val) { S.hue = nh; S.sat = ns; S.val = nv; S.color = -1; G.RecolorPlayer(); }
            Label(new Rect(c2, cy + 196, w2, 22), "#" + ColorUtility.ToHtmlStringRGB(G.PlayerColor), sTiny);

            // 車漆質感
            float c3 = c2 + w2 + 34, w3 = px + pw - 22 - c3;
            Label(new Rect(c3, cy, w3, 30), "<b>車漆質感</b>", St(20, Color.white));
            for (int i = 0; i < CarFactory.Finishes.Length; i++)
            {
                var r = new Rect(c3, cy + 44 + i * 50, w3, 42);
                if (NB(r, CarFactory.Finishes[i].name, S.finish == i ? sSegSel : sSeg)) { S.finish = i; G.RecolorPlayer(); }
            }

            if (!string.IsNullOrEmpty(GUI.tooltip)) { var m = Event.current.mousePosition; var tr = new Rect(m.x + 14, m.y - 34, 110, 28); Box(tr, new Color(0, 0, 0, 0.85f)); Label(tr, GUI.tooltip, St(15, Color.white, TextAnchor.MiddleCenter)); }

            // ---------- 滑鼠控制鏡頭 ----------
            var e = Event.current; var mp = e.mousePosition;
            bool inView = mp.x > 560 && mp.y < py && !(mp.x > W - 480 && mp.y < 170);
            if (e.type == EventType.MouseDown && e.button == 0 && inView) { dragging = true; cam.garageSpin = false; e.Use(); }
            else if (e.type == EventType.MouseDrag && dragging) { cam.garageYaw += e.delta.x * 0.008f; cam.garagePitch += e.delta.y * 0.004f; e.Use(); }
            else if (e.rawType == EventType.MouseUp) dragging = false;
            else if (e.type == EventType.ScrollWheel && inView) { cam.garageDist += e.delta.y * 0.25f; e.Use(); }
        }

        float HsvSlider(float x, float y, float w, string label, float v)
        {
            Label(new Rect(x, y, 66, 36), label, St(17, Muted, TextAnchor.MiddleLeft));
            return NSlider(new Rect(x + 70, y + 12, w, 20), v, 0, 1);
        }

        void VolumeSliders(ref float y, float x, float w)
        {
            var S = G.S;
            float Slider(string label, float val, ref float yy)
            {
                Label(new Rect(x, yy, 130, 30), label, St(19, Color.white, TextAnchor.MiddleLeft));
                float nv = NSlider(new Rect(x + 130, yy + 10, w - 200, 20), val, 0, 1);
                Label(new Rect(x + w - 60, yy, 60, 30), Mathf.RoundToInt(nv * 100).ToString(), St(17, Muted, TextAnchor.MiddleRight));
                yy += 42; return nv;
            }
            float m = Slider("主音量", S.master, ref y), s = Slider("引擎音效", S.sfx, ref y), mu = Slider("音樂音量", S.music, ref y);
            if (m != S.master || s != S.sfx || mu != S.music) { S.master = m; S.sfx = s; S.music = mu; G.ApplyVolumes(); G.Save(); }
            float ru = Slider("手把震動", S.rumble, ref y);
            if (ru != S.rumble) { bool up = ru > S.rumble; S.rumble = ru; G.Save(); if (up) G.Rumble(0.5f, 0.3f, 0.15f); } // 調高時試震一下
        }

        void NowPlaying()
        {
            string np = G.Music.NowPlaying(); if (string.IsNullOrEmpty(np)) return;
            if (G.Music.muted) np += "（靜音）";
            var st = St(17, new Color(0.82f, 0.85f, 0.92f), TextAnchor.MiddleCenter);
            float w = Mathf.Min(700, st.CalcSize(new GUIContent(np)).x + 40); var r = new Rect(W / 2 - w / 2, H - 48, w, 34);
            if (G.State == RaceState.Menu) r.x = Mathf.Max(r.x, 680);
            Box(r, new Color(0.04f, 0.055f, 0.1f, 0.78f)); Label(r, np, st);
        }

        // ===================== HUD =====================
        // ===================== 畫面速度線（漫畫式放射線） =====================
        const int LINES = 56;
        readonly float[] lnAng = new float[LINES], lnIn = new float[LINES], lnW = new float[LINES], lnA = new float[LINES];
        float lnT = -1; Texture2D tLine;

        void DrawSpeedLines()
        {
            if (G.Cam == null || G.State == RaceState.Paused || G.Cam.mode == 2 && G.Cam.SpeedFactor < 0.6f) return;
            float k = Mathf.Clamp01((G.Cam.SpeedFactor - 0.2f) / 0.8f), boost = Mathf.Clamp01((G.Cam.SpeedFactor - 1f) / 0.35f);
            if (k <= 0.01f) return;
            if (tLine == null)
            {
                tLine = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int i = 0; i < 64; i++) tLine.SetPixel(i, 0, new Color(1, 1, 1, Mathf.SmoothStep(0, 1, i / 63f)));
                tLine.Apply();
            }
            // 每 0.05 秒重新隨機一次，產生閃爍流動感
            if (Time.unscaledTime - lnT > 0.05f)
            {
                lnT = Time.unscaledTime;
                for (int i = 0; i < LINES; i++) { lnAng[i] = Random.value * 360f; lnIn[i] = Random.Range(0f, 1f); lnW[i] = Random.Range(1.5f, 5f); lnA[i] = Random.Range(0.3f, 1f); }
            }
            float R = Mathf.Sqrt(W * W + H * H) * 0.55f;
            var center = new Vector3(W * 0.5f, H * 0.46f, 0);
            var baseM = GUI.matrix; var oc = GUI.color;
            int count = Mathf.RoundToInt(LINES * Mathf.Clamp01(k * 0.8f + boost * 0.4f));
            Color tint = Color.Lerp(Color.white, new Color(0.6f, 0.8f, 1f), boost);
            for (int i = 0; i < count; i++)
            {
                // 內緣半徑：越快越往中心延伸
                float rin = R * Mathf.Lerp(0.78f, 0.42f, k * 0.7f + boost * 0.3f) + lnIn[i] * R * 0.18f;
                GUI.matrix = baseM * Matrix4x4.TRS(center, Quaternion.Euler(0, 0, lnAng[i]), Vector3.one);
                GUI.color = new Color(tint.r, tint.g, tint.b, lnA[i] * (0.14f * k + 0.16f * boost));
                GUI.DrawTexture(new Rect(rin, -lnW[i] * 0.5f, R - rin, lnW[i]), tLine);
            }
            GUI.matrix = baseM; GUI.color = oc;
        }

        // ===================== 駕駛提示：過彎與煞車（全部用圖示） =====================
        // 往前掃描賽道曲率找下一個彎：
        // ・彎道標誌：彎曲箭頭（緩彎／中彎／髮夾彎三種角度）＋ 1~3 個 V 形箭頭表示急緩，顏色 青→金→紅；
        //   下方一條漸滿的進度條表示「離彎道還有多遠」。
        // ・煞車警示：依目前車速、這台車的抓地力與下壓力算出過彎極限速度與所需煞車距離，
        //   進入煞車點時在畫面中央閃爍紅色煞車圖示（手把輕震一下）。
        Texture2D[] icArrow; Texture2D icChevron, icBrake;
        float hintA, brakeA, hintDist01; int hintSev = 1, hintDir = 1; bool brakeWas;

        static float SegD(Vector2 p, Vector2 a, Vector2 b) { var ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude)); return (p - (a + ab * t)).magnitude; }
        static float PolyD(Vector2 p, Vector2[] pts) { float d = 1e9f; for (int i = 0; i + 1 < pts.Length; i++) d = Mathf.Min(d, SegD(p, pts[i], pts[i + 1])); return d; }
        static float TriSD(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float e = Mathf.Min(SegD(p, a, b), Mathf.Min(SegD(p, b, c), SegD(p, c, a)));
            float s1 = (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x), s2 = (c.x - b.x) * (p.y - b.y) - (c.y - b.y) * (p.x - b.x), s3 = (a.x - c.x) * (p.y - c.y) - (a.y - c.y) * (p.x - c.x);
            bool inside = (s1 >= 0 && s2 >= 0 && s3 >= 0) || (s1 <= 0 && s2 <= 0 && s3 <= 0);
            return inside ? -e : e;
        }
        /// <summary>用有號距離函數畫一張白色、抗鋸齒的圖示（座標 0~1，y 向上）。</summary>
        static Texture2D MakeIcon(int n, System.Func<Vector2, float> sd)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                { float d = sd(new Vector2((x + 0.5f) / n, (y + 0.5f) / n)) * n; px[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(0.5f - d)); }
            t.SetPixels(px); t.Apply(); return t;
        }
        void EnsureIcons()
        {
            if (icBrake != null) return;
            // 右彎箭頭：直線往上 → 圓弧右轉（掃過 60° / 110° / 170°）→ 箭頭
            icArrow = new Texture2D[3];
            float[] sweeps = { 60, 110, 170 };
            for (int s = 0; s < 3; s++)
            {
                var c = new Vector2(0.55f, 0.45f); const float r = 0.25f, w = 0.065f;
                var path = new System.Collections.Generic.List<Vector2> { new Vector2(0.30f, 0.06f), new Vector2(0.30f, 0.45f) };
                int segs = 24; float ph = 180;
                for (int k = 1; k <= segs; k++) { ph = 180 - sweeps[s] * k / segs; float a = ph * Mathf.Deg2Rad; path.Add(c + r * new Vector2(Mathf.Cos(a), Mathf.Sin(a))); }
                float ae = ph * Mathf.Deg2Rad; Vector2 end = path[path.Count - 1], tan = new Vector2(Mathf.Sin(ae), -Mathf.Cos(ae)), nrm = new Vector2(-tan.y, tan.x);
                Vector2 tip = end + tan * 0.13f, b1 = end + nrm * 0.11f, b2 = end - nrm * 0.11f;
                var arr = path.ToArray();
                icArrow[s] = MakeIcon(128, p => Mathf.Min(PolyD(p, arr) - w, TriSD(p, tip, b1, b2)));
            }
            // V 形箭頭（指向右）
            var chev = new[] { new Vector2(0.28f, 0.12f), new Vector2(0.68f, 0.5f), new Vector2(0.28f, 0.88f) };
            icChevron = MakeIcon(64, p => PolyD(p, chev) - 0.11f);
            // 煞車警示燈：圓環 + 左右括弧 + 驚嘆號
            icBrake = MakeIcon(160, p =>
            {
                var c = new Vector2(0.5f, 0.5f); var d = p - c; float len = d.magnitude, ang = Mathf.Abs(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                float ring = Mathf.Abs(len - 0.27f) - 0.045f;
                bool inArc = ang < 45 || ang > 135;
                float paren = inArc ? Mathf.Abs(len - 0.41f) - 0.04f : 1f;
                float bar = SegD(p, new Vector2(0.5f, 0.43f), new Vector2(0.5f, 0.63f)) - 0.045f;
                float dot = (p - new Vector2(0.5f, 0.335f)).magnitude - 0.045f;
                return Mathf.Min(Mathf.Min(ring, paren), Mathf.Min(bar, dot));
            });
        }

        void DrawDriveHints()
        {
            float dt = Time.unscaledDeltaTime;
            var P = G.Player; var T = G.Track;
            bool active = G.S.hints && P != null && T != null && !P.finished && G.State == RaceState.Race && P.ai == null;
            bool corner = false, brake = false;
            if (active)
            {
                float v = P.speed, look = Mathf.Clamp(60 + v * 4.5f, 80, 300);
                int steps = Mathf.RoundToInt(look / T.step), start = -1; float maxC = 0; int dir = 1;
                for (int k = 0; k < steps + 160; k++)
                {
                    float c = T.curv[T.Wrap(P.idx + k)], ac = Mathf.Abs(c);
                    if (start < 0) { if (k >= steps) break; if (ac > 0.012f) start = k; else continue; }
                    if (ac > maxC) { maxC = ac; dir = c > 0 ? 1 : -1; }
                    if (ac < 0.006f) break;
                }
                if (start >= 0 && maxC > 0)
                {
                    corner = true;
                    float R = 1f / maxC, dStart = start * T.step;
                    hintSev = R < 30 ? 3 : R < 60 ? 2 : 1; hintDir = dir;
                    hintDist01 = 1f - Mathf.Clamp01(dStart / look);
                    // 過彎極限速度：側向抓地 × (重力 + 下壓力)；含安全係數
                    float mu = 1.25f * P.spec.grip * T.mu, g = 9.81f;
                    float denom = 1f - mu * P.spec.down * R / P.spec.mass;
                    float vmax = denom <= 0.15f ? 999f : Mathf.Sqrt(mu * g * R / denom) * 0.92f;
                    float decel = 1.6f * P.spec.grip * T.mu * g * 0.75f;
                    float need = v > vmax ? (v * v - vmax * vmax) / (2f * decel) : 0f;
                    brake = v > vmax + 1.5f && dStart <= need + v * 0.4f + 5f;
                }
            }
            hintA = Mathf.MoveTowards(hintA, corner ? 1 : 0, dt * 5f);
            brakeA = Mathf.MoveTowards(brakeA, brake ? 1 : 0, dt * (brake ? 10f : 4f));
            if (brake && !brakeWas) G.Rumble(0f, 0.3f, 0.1f);
            brakeWas = brake;
            if (hintA <= 0.01f && brakeA <= 0.01f) return;
            EnsureIcons();

            Color sevC = hintSev == 3 ? new Color(1f, 0.3f, 0.25f) : hintSev == 2 ? Gold : new Color(0.55f, 0.92f, 1f);
            var oc = GUI.color;
            // ---- 彎道標誌 ----
            if (hintA > 0.01f)
            {
                float a = hintA, cx = W / 2f;
                var panel = new Rect(cx - 92, 172, 184, 178);   // 上方留給後照鏡
                Box(panel, new Color(0.03f, 0.045f, 0.09f, 0.62f * a));
                Box(new Rect(panel.x, panel.y, panel.width, 4), new Color(sevC.r, sevC.g, sevC.b, a));
                bool left = hintDir < 0;
                GUI.color = new Color(sevC.r, sevC.g, sevC.b, a);
                var ar = new Rect(cx - 52, panel.y + 12, 104, 104);
                GUI.DrawTextureWithTexCoords(ar, icArrow[hintSev - 1], left ? new Rect(1, 0, -1, 1) : new Rect(0, 0, 1, 1));
                // V 形箭頭：數量 = 急緩程度，方向 = 彎向
                float cw = 30, gap = 4, total = hintSev * cw + (hintSev - 1) * gap, x0 = cx - total / 2f;
                for (int i = 0; i < hintSev; i++)
                    GUI.DrawTextureWithTexCoords(new Rect(x0 + i * (cw + gap), panel.y + 120, cw, cw), icChevron, left ? new Rect(1, 0, -1, 1) : new Rect(0, 0, 1, 1));
                // 距離進度條：越接近彎道越滿
                GUI.color = oc;
                var bar = new Rect(panel.x + 18, panel.yMax - 16, panel.width - 36, 6);
                Box(bar, new Color(1, 1, 1, 0.15f * a)); Box(new Rect(bar.x, bar.y, bar.width * hintDist01, bar.height), new Color(sevC.r, sevC.g, sevC.b, a));
            }
            // ---- 煞車警示 ----
            if (brakeA > 0.01f)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 16f), s = 150 * (1f + 0.07f * pulse);
                var br = new Rect(W / 2f - s / 2f, 440 - s / 2f, s, s);
                GUI.color = new Color(1f, 0.15f, 0.1f, 0.25f * brakeA); GUI.DrawTexture(new Rect(br.x - 18, br.y - 18, br.width + 36, br.height + 36), icBrake); // 外光暈
                GUI.color = new Color(1f, 0.22f + 0.2f * pulse, 0.15f, brakeA * (0.7f + 0.3f * pulse)); GUI.DrawTexture(br, icBrake);
                GUI.color = oc;
            }
            GUI.color = oc;
        }

        // ===================== 指針式轉速表 ＆ 衛星導航式地圖 =====================
        Texture2D tDisc, tArrow; float needleRpm, mapYaw; bool mapYawInit;

        void EnsureHudTex()
        {
            if (tDisc != null) return;
            tDisc = MakeIcon(256, p => (p - new Vector2(0.5f, 0.5f)).magnitude - 0.49f);
            var a = new Vector2(0.5f, 0.92f); var b = new Vector2(0.16f, 0.1f); var c = new Vector2(0.84f, 0.1f); var m = new Vector2(0.5f, 0.3f);
            tArrow = MakeIcon(96, p => Mathf.Min(TriSD(p, a, b, m), TriSD(p, a, m, c)));   // 導航箭頭（尾端內凹）
        }

        /// <summary>在 UI 座標畫一條有寬度的線（用旋轉的矩形）。</summary>
        void Line(Vector2 a, Vector2 b, float w, Color c)
        {
            Vector2 d = b - a; float len = d.magnitude; if (len < 0.3f) return;
            var m = GUI.matrix; var oc = GUI.color;
            GUI.matrix = m * Matrix4x4.TRS(a, Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg), Vector3.one);
            GUI.color = c; GUI.DrawTexture(new Rect(0, -w / 2, len, w), tWhite);
            GUI.matrix = m; GUI.color = oc;
        }
        void Disc(Vector2 c, float r, Color col) { var oc = GUI.color; GUI.color = col; GUI.DrawTexture(new Rect(c.x - r, c.y - r, r * 2, r * 2), tDisc); GUI.color = oc; }
        static Vector2 Dir(float deg) { float a = deg * Mathf.Deg2Rad; return new Vector2(Mathf.Cos(a), Mathf.Sin(a)); }

        /// <summary>指針式轉速表：0~8 ×1000 rpm、270° 刻度、7000 以上紅區、有阻尼的指針，中央顯示車速與檔位。</summary>
        void DrawTacho(CarController P)
        {
            if (Event.current.type != EventType.Repaint) return;
            EnsureHudTex();
            const float R = 165f, MAX = 8000f;
            var C = new Vector2(W - 200, H - 192);
            float Ang(float r) => 135f + 270f * Mathf.Clamp(r, 0, MAX) / MAX;   // GUI 角度：0° 向右、順時針為正
            needleRpm = Mathf.Lerp(needleRpm, P.rpm, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 16f));

            Disc(C, R + 10, new Color(Accent2.r, Accent2.g, Accent2.b, 0.25f));
            Disc(C, R + 6, new Color(0.025f, 0.035f, 0.07f, 0.9f));
            // 紅區弧
            for (float r = 7000; r < MAX; r += 100) Line(C + Dir(Ang(r)) * (R - 8), C + Dir(Ang(r + 100)) * (R - 8), 8, new Color(1f, 0.2f, 0.18f, 0.9f));
            // 刻度
            for (float r = 0; r <= MAX + 1; r += 250)
            {
                bool major = r % 1000 == 0, mid = !major && r % 500 == 0;
                float len = major ? 20 : mid ? 12 : 7, w = major ? 5 : mid ? 3 : 2;
                Color c = r >= 7000 ? new Color(1f, 0.35f, 0.3f) : new Color(0.92f, 0.94f, 1f, major ? 1f : 0.7f);
                Line(C + Dir(Ang(r)) * (R - 14 - len), C + Dir(Ang(r)) * (R - 14), w, c);
            }
            for (int n = 0; n <= 8; n++)
            {
                var p = C + Dir(Ang(n * 1000)) * (R - 52);
                Label(new Rect(p.x - 20, p.y - 15, 40, 30), "<b>" + n + "</b>", St(22, n >= 7 ? new Color(1f, 0.4f, 0.35f) : Color.white, TextAnchor.MiddleCenter));
            }
            Label(new Rect(C.x - 60, C.y - 38, 120, 18), "×1000 rpm", St(13, Muted, TextAnchor.MiddleCenter));
            // 檔位（接近紅線時閃紅＝換檔燈）
            bool shift = P.rpm > 7000 && Mathf.Repeat(Time.unscaledTime * 8f, 1f) < 0.5f;
            var gr = new Rect(C.x - 28, C.y - 90, 56, 48);   // 檔位放在中心上方，不被指針中心蓋住
            Box(gr, shift ? new Color(1f, 0.25f, 0.2f, 0.95f) : new Color(1, 1, 1, 0.08f));
            Label(gr, "<b>" + (P.gear == -1 ? "R" : P.gear.ToString()) + "</b>", St(36, shift ? Color.white : Gold, TextAnchor.MiddleCenter));
            // 車速
            Label(new Rect(C.x - 90, C.y + 20, 180, 54), "<b>" + Mathf.RoundToInt(P.speed * 3.6f) + "</b>", St(46, Color.white, TextAnchor.MiddleCenter));
            Label(new Rect(C.x - 60, C.y + 68, 120, 18), "km/h", St(14, Muted, TextAnchor.MiddleCenter));
            // VTEC 燈
            var vr = new Rect(C.x - 31, C.y + 122, 62, 22);   // 錶面底部中央（0 與 8 之間的缺口）
            Box(vr, P.vtec ? new Color(1f, 0.82f, 0.1f, 0.95f) : new Color(1, 1, 1, 0.07f));
            Label(vr, "<b>VTEC</b>", St(13, P.vtec ? new Color(0.1f, 0.08f, 0.02f) : new Color(1, 1, 1, 0.25f), TextAnchor.MiddleCenter));
            // 氮氣條（錶面下方）
            var nb = new Rect(C.x - 55, C.y + 92, 110, 7);
            Box(nb, new Color(1, 1, 1, 0.12f)); Box(new Rect(nb.x, nb.y, nb.width * P.nitro, nb.height), P.nitroOn ? new Color(0.6f, 0.82f, 1f) : Accent2);
            Label(new Rect(nb.x, nb.yMax + 1, nb.width, 14), "N2O", St(11, Muted, TextAnchor.MiddleCenter));
            // 指針（先畫光暈再畫本體）＋中心蓋
            var tip = C + Dir(Ang(needleRpm)) * (R - 20); var tail = C - Dir(Ang(needleRpm)) * 22;
            Line(tail, tip, 12, new Color(1f, 0.35f, 0.12f, 0.25f));
            Line(tail, tip, 5, new Color(1f, 0.38f, 0.14f));
            Disc(C, 15, new Color(0.12f, 0.13f, 0.16f)); Disc(C, 7, new Color(1f, 0.38f, 0.14f));
        }

        /// <summary>線段裁切到圓內（圓心 c、半徑 r），整段在外回傳 false。</summary>
        static bool ClipCircle(Vector2 c, float r, ref Vector2 a, ref Vector2 b)
        {
            bool ina = (a - c).sqrMagnitude <= r * r, inb = (b - c).sqrMagnitude <= r * r;
            if (ina && inb) return true;
            Vector2 d = b - a, f = a - c; float A = Vector2.Dot(d, d), B = 2 * Vector2.Dot(f, d), Cc = Vector2.Dot(f, f) - r * r;
            float disc = B * B - 4 * A * Cc; if (A < 1e-6f || disc < 0) return false;
            disc = Mathf.Sqrt(disc); float t0 = Mathf.Max(0, (-B - disc) / (2 * A)), t1 = Mathf.Min(1, (-B + disc) / (2 * A));
            if (t0 >= t1) return false;
            Vector2 na = a + d * t0, nbb = a + d * t1; a = na; b = nbb; return true;
        }

        /// <summary>
        /// 衛星導航式地圖：以玩家為中心、車頭朝上旋轉，速度越快看得越遠；
        /// 前方 500 m 路線以亮色標示；對手顯示為彩色圓點＋沿賽道的前後距離；上方面板列出前車／後車差距（公尺與秒）。
        /// </summary>
        void DrawNavMap(CarController P, System.Collections.Generic.List<CarController> st)
        {
            var T = G.Track; if (T == null) return;
            const float R = 150f;
            var C = new Vector2(24 + R, H - 24 - R);
            var P0 = C + new Vector2(0, 42);                       // 玩家位置略低於圓心，讓前方看得更多
            float dt = Time.unscaledDeltaTime;
            float yaw = P.transform.eulerAngles.y;
            if (!mapYawInit) { mapYaw = yaw; mapYawInit = true; }
            mapYaw = Mathf.LerpAngle(mapYaw, yaw, 1 - Mathf.Exp(-dt * 6f));
            float h = mapYaw * Mathf.Deg2Rad;
            Vector2 fw = new Vector2(Mathf.Sin(h), Mathf.Cos(h)), rt = new Vector2(Mathf.Cos(h), -Mathf.Sin(h));
            float viewM = Mathf.Lerp(150f, 330f, Mathf.Clamp01(P.speed / 60f)), sc = R / viewM;
            Vector3 pp = P.transform.position;
            Vector2 Map(Vector3 w) { var d = new Vector2(w.x - pp.x, w.z - pp.z); return P0 + new Vector2(Vector2.Dot(d, rt), -Vector2.Dot(d, fw)) * sc; }

            // ---- 前車／後車差距（沿賽道距離）----
            float myProg = P.Progress(); CarController ahead = null, behind = null; float dA = float.MaxValue, dB = float.MaxValue;
            foreach (var c in G.Cars)
            {
                if (c == null || c == P) continue;
                float d = c.Progress() - myProg;
                if (d >= 0 && d < dA) { dA = d; ahead = c; }
                if (d < 0 && -d < dB) { dB = -d; behind = c; }
            }
            float vRef = Mathf.Max(P.speed, 8f);
            if (G.Cars.Count > 1)
            {
                var gp = new Rect(24, C.y - R - 92, 2 * R, 80); Box(gp, new Color(0.03f, 0.045f, 0.09f, 0.78f)); Box(new Rect(gp.x, gp.y, 3, gp.height), Accent2);
                void Row(float y, string tag, CarController c, float dist, bool front)
                {
                    Label(new Rect(gp.x + 12, y, 60, 32), tag, St(16, front ? new Color(1f, 0.6f, 0.4f) : new Color(0.55f, 0.9f, 1f), TextAnchor.MiddleLeft, FontStyle.Bold));
                    if (c == null) { Label(new Rect(gp.x + 70, y, 220, 32), front ? "領先中" : "—", St(16, Gold, TextAnchor.MiddleLeft, FontStyle.Bold)); return; }
                    Box(new Rect(gp.x + 70, y + 11, 10, 10), c.color);
                    Label(new Rect(gp.x + 86, y, 90, 32), c.driverName, St(16, Color.white, TextAnchor.MiddleLeft));
                    Label(new Rect(gp.x + 150, y, 138, 32), $"<b>{(front ? "−" : "+")}{dist:0} m</b>  {(front ? "−" : "+")}{dist / vRef:0.0} s", St(16, Color.white, TextAnchor.MiddleRight));
                }
                Row(gp.y + 6, "▲ 前車", ahead, dA, true);
                Row(gp.y + 42, "▼ 後車", behind, dB, false);
            }

            if (Event.current.type != EventType.Repaint) return;
            EnsureHudTex();
            // ---- 底圖 ----
            Disc(C, R + 5, new Color(Accent2.r, Accent2.g, Accent2.b, 0.35f));
            Disc(C, R, new Color(0.03f, 0.05f, 0.09f, 0.88f));
            // ---- 道路（全部）與前方路線 ----
            float roadW = Mathf.Max(5f, 14f * sc), lim2 = (viewM * 1.7f) * (viewM * 1.7f);
            int aheadN = Mathf.RoundToInt(500f / T.step);
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < T.N; i += 3)
                {
                    int j = T.Wrap(i + 3);
                    float dx = T.pos[i].x - pp.x, dz = T.pos[i].z - pp.z; if (dx * dx + dz * dz > lim2) continue;
                    int rel = T.Wrap(i - P.idx); bool route = rel <= aheadN;
                    if (pass == 1 && !route) continue;
                    Vector2 a = Map(T.pos[i]), b = Map(T.pos[j]);
                    if (!ClipCircle(C, R - 3, ref a, ref b)) continue;
                    if (pass == 0) { Line(a, b, roadW, new Color(0.42f, 0.47f, 0.58f)); Disc(a, roadW * 0.5f, new Color(0.42f, 0.47f, 0.58f)); }
                    else { Line(a, b, roadW * 0.5f, new Color(0.2f, 0.85f, 1f)); Disc(a, roadW * 0.25f, new Color(0.2f, 0.85f, 1f)); }
                }
            // 起終點線
            { Vector2 a = Map(T.P(0, -7)), b = Map(T.P(0, 7)); if (ClipCircle(C, R - 3, ref a, ref b)) Line(a, b, 4, Color.white); }
            // 北方標示
            { var np = C + new Vector2(-Mathf.Sin(h), -Mathf.Cos(h)) * (R - 14);
              Label(new Rect(np.x - 12, np.y - 12, 24, 24), "<b>N</b>", St(14, new Color(1f, 0.45f, 0.4f), TextAnchor.MiddleCenter)); }
            // ---- 對手 ----
            foreach (var c in G.Cars)
            {
                if (c == null || c == P) continue;
                Vector2 m = Map(c.transform.position); bool edge = (m - C).magnitude > R - 10;
                if (edge) m = C + (m - C).normalized * (R - 10);
                float s = edge ? 9 : 13;
                Disc(m, s / 2 + 2, Color.black); Disc(m, s / 2, c.color);
                if (!edge)
                {
                    float d = myProg - c.Progress();   // 從玩家角度：領先對手為 +，落後為 −
                    Shadowed(new Rect(m.x + 9, m.y - 11, 70, 22), (d >= 0 ? "+" : "−") + Mathf.Abs(d).ToString("0"), St(13, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold));
                }
            }
            // ---- 玩家箭頭 ----
            var oc = GUI.color; GUI.color = new Color(0, 0, 0, 0.5f); GUI.DrawTexture(new Rect(P0.x - 15, P0.y - 13, 30, 30), tArrow);
            GUI.color = Color.white; GUI.DrawTexture(new Rect(P0.x - 14, P0.y - 16, 28, 28), tArrow); GUI.color = oc;
        }
        /// <summary>後照鏡：畫面正上方，左右翻轉（像真的鏡子），所有視角都顯示。</summary>
        void DrawMirror()
        {
            var m = G.Mirror; if (m == null || !m.Visible || m.rt == null) return;
            float w = 460, h = 144; var r = new Rect(W / 2f - w / 2f, 14, w, h);
            Box(new Rect(r.x - 7, r.y - 7, r.width + 14, r.height + 14), new Color(0.02f, 0.02f, 0.03f, 0.92f)); // 鏡框
            GUI.DrawTextureWithTexCoords(r, m.rt, new Rect(1, 0, -1, 1));                                         // 左右翻轉
            Box(new Rect(r.x, r.y, r.width, 2), new Color(1, 1, 1, 0.18f));                                       // 鏡面反光
            Box(new Rect(r.x + r.width / 2f - 18, r.yMax + 7, 36, 6), new Color(0.02f, 0.02f, 0.03f, 0.92f));     // 鏡座
        }

        void DrawHUD()
        {
            DrawSpeedLines();
            DrawDriveHints();
            DrawMirror();
            var P = G.Player; var st = G.Standings(); int pos = st.IndexOf(P) + 1;
            // 名次 / 圈數
            Shadowed(new Rect(28, 14, 300, 100), $"<b>{pos}</b><size=40>/{G.Cars.Count}</size>", sBig);
            Shadowed(new Rect(32, 112, 300, 40), $"LAP {Mathf.Clamp(P.lap + 1, 1, G.S.laps)}/{G.S.laps}", sMid);
            var br = new Rect(28, 160, 240, 16 + st.Count * 30); Box(br, new Color(0.04f, 0.055f, 0.1f, 0.7f));
            for (int i = 0; i < st.Count; i++)
            {
                var c = st[i]; float yy = br.y + 8 + i * 30;
                Label(new Rect(br.x + 12, yy, 30, 28), (i + 1).ToString(), St(18, c.isPlayer ? Gold : Color.white, TextAnchor.MiddleLeft, FontStyle.Bold));
                Box(new Rect(br.x + 40, yy + 8, 12, 12), c.color);
                Label(new Rect(br.x + 62, yy, 170, 28), c.driverName + (c.finished ? " 🏁" : ""), St(18, c.isPlayer ? Gold : Color.white, TextAnchor.MiddleLeft, c.isPlayer ? FontStyle.Bold : FontStyle.Normal));
            }
            // 計時
            var tr = new Rect(W - 300, 18, 276, 118); Box(tr, new Color(0.04f, 0.055f, 0.1f, 0.75f));
            float tNow = G.State == RaceState.Countdown ? 0 : (P.finished ? P.finishTime : G.RaceTime);
            Label(new Rect(tr.x, tr.y + 8, tr.width - 18, 44), Fmt(tNow), St(36, Color.white, TextAnchor.UpperRight, FontStyle.Bold));
            Label(new Rect(tr.x, tr.y + 56, tr.width - 18, 26), "本圈  " + Fmt(P.finished || G.State == RaceState.Countdown ? 0 : G.RaceTime - P.lapStart), St(18, Muted, TextAnchor.UpperRight));
            Label(new Rect(tr.x, tr.y + 84, tr.width - 18, 26), "最佳  " + Fmt(P.bestLap), St(18, Muted, TextAnchor.UpperRight));

            DrawTacho(P);
            DrawNavMap(P, st);
            // 訊息
            if (msgT > 0) { var c = sHuge.normal.textColor; sHuge.normal.textColor = new Color(1, 1, 1, Mathf.Clamp01(msgT * 4)); Shadowed(new Rect(0, H * 0.22f, W, 200), msg, sHuge); sHuge.normal.textColor = c; }
            if (subT > 0) Shadowed(new Rect(0, H * 0.42f, W, 60), sub, sCenter);
            if (P.wrongT > 1.2f && !P.finished && Mathf.Repeat(Time.unscaledTime, 0.6f) < 0.4f) Shadowed(new Rect(0, H * 0.15f, W, 60), "⚠ 逆向行駛！按 R 重置", St(36, new Color(1f, 0.3f, 0.3f), TextAnchor.MiddleCenter, FontStyle.Bold));
            if (hintT > 0)
            {
                string h = "W 油門 · S 煞車 · A/D 轉向 · 空白鍵 甩尾 · Shift 氮氣 · C 視角 · R 重置 · Esc 暫停";
                var hs = St(17, new Color(0.82f, 0.85f, 0.92f, Mathf.Clamp01(hintT)), TextAnchor.MiddleCenter);
                float w = hs.CalcSize(new GUIContent(h)).x + 40; var r = new Rect(W / 2 - w / 2, 16, w, 34); Box(r, new Color(0.04f, 0.055f, 0.1f, 0.7f * Mathf.Clamp01(hintT))); Label(r, h, hs);
            }
            NowPlaying();
        }

        public bool pauseGuide; int guideTab = -1;

        // ===================== 車內視角設定（即時預覽） =====================
        public bool cockpitAdj;
        void OpenCockpit() { cockpitAdj = true; navActive = navActive || Gamepad.current != null; }
        void CloseCockpit() { cockpitAdj = false; G.Save(); }
        /// <summary>關閉暫停選單上層的覆蓋面板（車內視角設定、操作指南）。有關閉東西就回傳 true。</summary>
        public bool CloseOverlay()
        {
            if (cockpitAdj) { CloseCockpit(); return true; }
            if (pauseGuide) { pauseGuide = false; return true; }
            return false;
        }

        float CkSlider(ref float y, float x, float w, string label, float v, float min, float max, System.Func<float, string> fmt)
        {
            Label(new Rect(x, y, 160, 44), label, St(19, Color.white, TextAnchor.MiddleLeft));
            float nv = NSlider(new Rect(x + 160, y + 14, w - 270, 20), v, min, max);
            Label(new Rect(x + w - 100, y, 100, 44), fmt(nv), St(18, Gold, TextAnchor.MiddleRight, FontStyle.Bold));
            y += 54; return nv;
        }

        void DrawCockpitPanel()
        {
            var S = G.S;
            // 只畫左側面板，右邊留給即時預覽；中央畫一個小準星與水平參考線方便對齊
            var r = new Rect(36, H / 2 - 340, 620, 680);
            Box(r, new Color(0.03f, 0.045f, 0.09f, 0.86f)); Box(new Rect(r.x, r.y, r.width, 4), Accent);
            Label(new Rect(r.x + 30, r.y + 20, 560, 56), "<b>車內視角設定</b>", St(38, Color.white));
            Label(new Rect(r.x + 32, r.y + 74, 560, 24), "右側畫面即時預覽 · " + CarFactory.Get(S.car).name, St(16, Muted));
            float y = r.y + 116, x = r.x + 30, w = r.width - 60;
            S.ckFov = CkSlider(ref y, x, w, "視野（FOV）", S.ckFov, 50, 100, v => $"{v:0}°");
            S.ckHeight = CkSlider(ref y, x, w, "座位高度", S.ckHeight, -0.3f, 0.3f, v => $"{v * 100:+0;-0;0} cm");
            S.ckFwd = CkSlider(ref y, x, w, "前後位置", S.ckFwd, -0.6f, 0.4f, v => $"{v * 100:+0;-0;0} cm");
            S.ckSide = CkSlider(ref y, x, w, "左右位置", S.ckSide, -0.45f, 0.45f, v => $"{v * 100:+0;-0;0} cm");
            S.ckPitch = CkSlider(ref y, x, w, "往下看角度", S.ckPitch, -10f, 15f, v => $"{v:+0.0;-0.0;0}°");
            S.ckSpeedFov = CkSlider(ref y, x, w, "高速廣角效果", S.ckSpeedFov, 0f, 1f, v => $"{v * 100:0}%");
            Label(new Rect(x, y, w, 24), "數值越大：視野越廣／座位越高／越靠前／越靠右／越往下看", sTiny); y += 40;
            bool inRace = G.State == RaceState.Paused;
            float bw = inRace ? (w - 24) / 3f : (w - 12) / 2f;
            if (NB(new Rect(x, y, bw, 54), "重設預設", sSeg)) S.ResetCockpit();
            if (NB(new Rect(x + bw + 12, y, bw, 54), "完成", inRace ? sSeg : sSegSel)) CloseCockpit();
            if (inRace && NB(new Rect(x + (bw + 12) * 2, y, bw, 54), "套用並切到車內", sSegSel)) { G.Cam.mode = 2; CloseCockpit(); }
            Label(new Rect(r.x, r.yMax - 26, r.width - 18, 20), "Esc / B 返回", St(13, Muted, TextAnchor.UpperRight));

            // 預覽區準星
            float cx = r.xMax + (W - r.xMax) / 2f, cy = H / 2f;
            var lc = new Color(1, 1, 1, 0.35f);
            Box(new Rect(r.xMax + 40, cy, W - r.xMax - 80, 1), new Color(1, 1, 1, 0.12f));
            Box(new Rect(cx - 14, cy, 28, 2), lc); Box(new Rect(cx, cy - 14, 2, 28), lc);
        }

        /// <summary>「駕駛提示」開關（過彎標誌＋煞車警示）。</summary>
        void HintsToggle(ref float y, float x, float w)
        {
            Label(new Rect(x, y, 130, 42), "駕駛提示", St(19, Color.white, TextAnchor.MiddleLeft));
            int hv = G.S.hints ? 1 : 0;
            if (Seg(new Rect(x + 130, y, w - 130, 42), new[] { "關閉", "開啟（過彎・煞車圖示）" }, ref hv, new[] { 0, 1 })) { G.S.hints = hv == 1; G.Save(); }
            y += 54;
            Label(new Rect(x, y, 130, 42), "後照鏡", St(19, Color.white, TextAnchor.MiddleLeft));
            int mv2 = G.S.mirror ? 1 : 0;
            if (Seg(new Rect(x + 130, y, w - 130, 42), new[] { "關閉", "開啟（所有視角）" }, ref mv2, new[] { 0, 1 })) { G.S.mirror = mv2 == 1; G.Save(); }
            y += 54;
        }

        void DrawPause()
        {
            if (cockpitAdj) { DrawCockpitPanel(); return; }   // 不蓋暗色遮罩，讓後面的車內視角可以即時預覽
            Box(new Rect(0, 0, W, H), new Color(0.01f, 0.02f, 0.05f, 0.6f));
            if (pauseGuide) { DrawGuide(); return; }
            var r = new Rect(W / 2 - 400, H / 2 - 332, 800, 664); Box(r, new Color(0.05f, 0.065f, 0.12f, 0.96f)); Box(new Rect(r.x, r.y, r.width, 4), Accent);
            Label(new Rect(r.x, r.y + 24, r.width, 60), "<b>暫停</b>", St(48, Color.white, TextAnchor.UpperCenter));
            float y = r.y + 104; VolumeSliders(ref y, r.x + 60, r.width - 120);
            y += 8;
            Label(new Rect(r.x + 60, y, 680, 30), "背景音樂：" + (string.IsNullOrEmpty(G.Music.NowPlaying()) ? "無" : G.Music.NowPlaying()), St(18, Muted)); y += 36;
            Label(new Rect(r.x + 60, y, 680, 30), "視角：" + ChaseCamera.ModeNames[G.Cam.mode] + "（鍵盤 C／手把 Y 切換）", St(18, Muted)); y += 40;
            HintsToggle(ref y, r.x + 60, r.width - 120);
            if (NB(new Rect(r.x + 60, y, r.width - 120, 42), "車內視角設定…（即時預覽）", sSeg)) OpenCockpit();
            y += 54;
            float bw = 136, gap = 12, x0 = r.x + (r.width - (bw * 5 + gap * 4)) / 2;
            if (NB(new Rect(x0, y, bw, 56), "繼續比賽", sSegSel)) G.TogglePause();
            if (NB(new Rect(x0 + (bw + gap), y, bw, 56), "操作指南", sSeg)) { pauseGuide = true; if (guideTab < 0) guideTab = Gamepad.current != null ? 1 : 0; }
            if (NB(new Rect(x0 + (bw + gap) * 2, y, bw, 56), "下一首 ♪", sSeg)) G.Music.Next();
            if (NB(new Rect(x0 + (bw + gap) * 3, y, bw, 56), "重新開始", sSeg)) G.StartRace();
            if (NB(new Rect(x0 + (bw + gap) * 4, y, bw, 56), "回主選單", sSeg)) G.ToMenu();
        }

        // ===================== 操作指南 =====================
        static readonly (string act, string key)[] GuideKeys =
        {
            ("油門", "W / ↑"), ("煞車・倒車", "S / ↓"), ("轉向", "A D / ← →"), ("手煞車（甩尾）", "空白鍵"),
            ("氮氣加速", "Shift"), ("切換視角", "C"), ("重置車輛", "R"), ("喇叭", "H"),
            ("下一首歌", "N"), ("音樂靜音", "M"), ("暫停", "Esc / P"),
        };
        static readonly (string act, string key)[] GuidePad =
        {
            ("油門", "RT"), ("煞車・倒車", "LT"), ("轉向", "左搖桿"), ("手煞車（甩尾）", "A"),
            ("氮氣加速", "B / RB"), ("切換視角", "Y"), ("重置車輛", "View（Back）"), ("喇叭", "按下左搖桿"),
            ("下一首歌", "十字鍵 →"), ("暫停", "Menu（Start）"), ("選單：移動／確認／返回", "十字鍵 / A / B"),
        };
        static readonly string[] GuideTips =
        {
            "甩尾（手煞車＋轉向）會累積氮氣，直線上再按氮氣衝刺",
            "壓到草地、雪地會減速並失去抓地力；路緣可以壓但會震動",
            "翻車或卡住超過 2 秒會自動重置，也可以隨時按重置",
            "雪山險道抓地力低，提早煞車、慢進快出",
        };

        void DrawGuide()
        {
            if (guideTab < 0) guideTab = Gamepad.current != null ? 1 : 0;
            var r = new Rect(W / 2 - 520, H / 2 - 380, 1040, 760); Box(r, new Color(0.05f, 0.065f, 0.12f, 0.97f)); Box(new Rect(r.x, r.y, r.width, 4), Accent);
            Label(new Rect(r.x, r.y + 22, r.width, 56), "<b>操作指南</b>", St(42, Color.white, TextAnchor.UpperCenter));
            int tab = guideTab;
            if (Seg(new Rect(r.x + r.width / 2 - 220, r.y + 88, 440, 46), new[] { "鍵盤", "手把" }, ref tab, new[] { 0, 1 })) guideTab = tab;
            Label(new Rect(r.x, r.y + 138, r.width, 22), "十字鍵左右（Q / E）切換分頁", St(14, Muted, TextAnchor.UpperCenter));

            var list = guideTab == 1 ? GuidePad : GuideKeys;
            float x0 = r.x + 60, colW = (r.width - 140) / 2f, y0 = r.y + 176, rowH = 50;
            int rows = (list.Length + 1) / 2;
            for (int i = 0; i < list.Length; i++)
            {
                float x = x0 + (i / rows) * (colW + 20), y = y0 + (i % rows) * rowH;
                Box(new Rect(x, y, colW, rowH - 6), new Color(1, 1, 1, i % 2 == 0 ? 0.045f : 0.025f));
                Label(new Rect(x + 16, y, colW * 0.5f, rowH - 6), list[i].act, St(19, new Color(0.88f, 0.9f, 0.96f), TextAnchor.MiddleLeft));
                // 按鍵帽
                var ks = St(17, new Color(0.07f, 0.07f, 0.07f), TextAnchor.MiddleCenter, FontStyle.Bold);
                float kw = Mathf.Min(colW * 0.48f, ks.CalcSize(new GUIContent(list[i].key)).x + 28);
                var kr = new Rect(x + colW - kw - 12, y + 7, kw, rowH - 20);
                Box(new Rect(kr.x, kr.y + 3, kr.width, kr.height), new Color(0.55f, 0.32f, 0.1f)); Box(kr, guideTab == 1 ? Accent2 : Gold);
                Label(kr, list[i].key, ks);
            }
            float ty = y0 + rows * rowH + 18;
            Label(new Rect(x0, ty, 600, 28), "<b>小技巧</b>", St(19, Gold)); ty += 32;
            foreach (var tip in GuideTips) { Label(new Rect(x0 + 6, ty, r.width - 130, 26), "・" + tip, St(16, new Color(0.8f, 0.83f, 0.9f))); ty += 28; }
            if (NB(new Rect(r.x + r.width / 2 - 120, r.yMax - 76, 240, 54), "返回", sSegSel)) pauseGuide = false;
            Label(new Rect(r.x, r.yMax - 18, r.width - 16, 16), "Esc / B 返回", St(13, Muted, TextAnchor.UpperRight));
        }

        void DrawResults()
        {
            Box(new Rect(0, 0, W, H), new Color(0.01f, 0.02f, 0.05f, 0.55f));
            var st = G.Standings(); int pos = st.IndexOf(G.Player) + 1;
            var r = new Rect(W / 2 - 480, H / 2 - 330, 960, 660); Box(r, new Color(0.05f, 0.065f, 0.12f, 0.96f));
            Label(new Rect(r.x, r.y + 24, r.width, 70), pos == 1 ? "<b>🏆 冠軍！</b>" : $"<b>第 {pos} 名</b>", St(54, pos == 1 ? Gold : Color.white, TextAnchor.UpperCenter));
            string[] heads = { "名次", "車手", "車輛", "總時間", "最快單圈" }; float[] cx = { 40, 130, 330, 560, 760 };
            float y = r.y + 120;
            for (int i = 0; i < heads.Length; i++) Label(new Rect(r.x + cx[i], y, 200, 30), heads[i], St(17, Muted));
            y += 36; Box(new Rect(r.x + 30, y, r.width - 60, 1), new Color(1, 1, 1, 0.15f)); y += 8;
            for (int i = 0; i < st.Count; i++)
            {
                var c = st[i]; var col = c.isPlayer ? Gold : Color.white; var fs = c.isPlayer ? FontStyle.Bold : FontStyle.Normal;
                if (c.isPlayer) Box(new Rect(r.x + 30, y - 2, r.width - 60, 50), new Color(1f, 0.82f, 0.25f, 0.08f));
                Label(new Rect(r.x + cx[0], y + 8, 80, 30), (i + 1).ToString(), St(22, col, TextAnchor.UpperLeft, fs));
                Box(new Rect(r.x + cx[1], y + 16, 14, 14), c.color);
                Label(new Rect(r.x + cx[1] + 24, y + 8, 180, 30), c.driverName, St(22, col, TextAnchor.UpperLeft, fs));
                Label(new Rect(r.x + cx[2], y + 8, 220, 30), c.spec.name, St(20, col));
                Label(new Rect(r.x + cx[3], y + 8, 200, 30), c.finished ? Fmt(c.finishTime) : "未完賽", St(22, col, TextAnchor.UpperLeft, fs));
                Label(new Rect(r.x + cx[4], y + 8, 200, 30), Fmt(c.bestLap), St(22, col));
                y += 52;
            }
            if (NB(new Rect(r.x + r.width / 2 - 250, r.yMax - 90, 240, 60), "再來一場", sSegSel)) G.StartRace();
            if (NB(new Rect(r.x + r.width / 2 + 10, r.yMax - 90, 240, 60), "回主選單", sSeg)) G.ToMenu();
        }
    }
}
