using UnityEngine;
using UnityEngine.InputSystem;

namespace GaleRacing
{
    /// <summary>
    /// 鍵盤 + 手把輸入（新版 Input System）。
    /// 手把防護：有些手把（被辨識成一般 HID 裝置、或驅動差異）搖桿靜止值不是 0（例如卡在 -1），
    /// 或按鍵有雜訊會自己連續觸發。因此：
    /// ・搖桿／扳機一律以「靜止值」為基準（連上手把時、進入車庫／主畫面時自動歸零）
    /// ・選單用的搖桿方向加上遲滯（推過 0.6 才算按下、回到 0.3 以下才重置）
    /// ・連上手把時在 Console 印出手把型號，方便排查
    /// </summary>
    public static class RaceInput
    {
        static Keyboard K => Keyboard.current;
        static Gamepad P => Gamepad.current;
        static bool Held(params Key[] keys) { if (K == null) return false; foreach (var k in keys) if (K[k].isPressed) return true; return false; }
        public static bool Down(params Key[] keys) { if (K == null) return false; foreach (var k in keys) if (K[k].wasPressedThisFrame) return true; return false; }

        // ---- 手把靜止值校正 ----
        static Gamepad calPad; static Vector2 restL, restR; static float restLT, restRT;
        static int tickFrame = -1; static bool lsL, lsR, lsU, lsD, evL, evR, evU, evD;
        /// <summary>把目前手把的搖桿／扳機位置當成「靜止」（進入車庫、主畫面時呼叫）。</summary>
        public static void RecalibratePad()
        {
            var p = P; calPad = p; if (p == null) return;
            restL = p.leftStick.ReadValue(); restR = p.rightStick.ReadValue();
            restLT = p.leftTrigger.ReadValue(); restRT = p.rightTrigger.ReadValue();
            // 靜止值太大（使用者剛好推著）時不採用，視為 0
            if (restL.magnitude > 0.5f && restL.magnitude < 0.95f) restL = Vector2.zero;
            if (restR.magnitude > 0.5f && restR.magnitude < 0.95f) restR = Vector2.zero;
        }
        static void Tick()
        {
            if (Time.frameCount == tickFrame) return; tickFrame = Time.frameCount;
            var p = P;
            if (p != calPad)
            {
                RecalibratePad();
                if (p != null)
                    Debug.Log($"[GaleRacing] 手把：{p.displayName}（layout {p.layout}，product \"{p.description.product}\"，interface {p.description.interfaceName}）" +
                              $" 靜止值 L{restL} R{restR} LT {restLT:0.00} RT {restRT:0.00}");
            }
            evL = evR = evU = evD = false;
            if (p == null) { lsL = lsR = lsU = lsD = false; return; }
            Vector2 l = LeftStickRaw;
            Hyst(ref lsL, ref evL, -l.x); Hyst(ref lsR, ref evR, l.x); Hyst(ref lsU, ref evU, l.y); Hyst(ref lsD, ref evD, -l.y);
        }
        static void Hyst(ref bool held, ref bool ev, float v) { if (!held && v > 0.6f) { held = true; ev = true; } else if (held && v < 0.3f) held = false; }
        static Vector2 Dz(Vector2 v, float dz) { float m = v.magnitude; return m < dz ? Vector2.zero : v.normalized * Mathf.Clamp01((m - dz) / (1 - dz)); }
        // 扳機：部分 HID 手把扳機靜止在 0.5 或 1，以靜止值為起點重新換算成 0~1
        static float Trig(float v, float rest, float dz) { float r = rest > 0.2f ? rest : 0; float x = (v - r) / Mathf.Max(0.2f, 1 - r); return x < dz ? 0 : Mathf.Clamp01((x - dz) / (1 - dz)); }
        static Vector2 LeftStickRaw { get { Tick(); var p = P; return p == null ? Vector2.zero : Vector2.ClampMagnitude(p.leftStick.ReadValue() - restL, 1); } }

        public static float Throttle { get { Tick(); float v = Held(Key.W, Key.UpArrow) ? 1 : 0; if (P != null) v = Mathf.Max(v, Trig(P.rightTrigger.ReadValue(), restRT, 0.06f)); return v; } }
        public static float Brake { get { Tick(); float v = Held(Key.S, Key.DownArrow) ? 1 : 0; if (P != null) v = Mathf.Max(v, Trig(P.leftTrigger.ReadValue(), restLT, 0.06f)); return v; } }
        public static float Steer
        {
            get
            {
                float v = (Held(Key.D, Key.RightArrow) ? 1 : 0) - (Held(Key.A, Key.LeftArrow) ? 1 : 0);
                if (P != null) { float x = LeftStickRaw.x; if (Mathf.Abs(x) > 0.12f) v = Mathf.Sign(x) * Mathf.Clamp01((Mathf.Abs(x) - 0.12f) / 0.88f); }
                return v;
            }
        }
        public static bool Handbrake => Held(Key.Space) || (P != null && P.buttonSouth.isPressed);
        public static bool Nitro => Held(Key.LeftShift, Key.RightShift) || (P != null && (P.buttonEast.isPressed || P.rightShoulder.isPressed));
        public static bool Horn => Held(Key.H) || (P != null && P.leftStickButton.isPressed);
        public static bool Pause => Down(Key.Escape, Key.P) || (P != null && P.startButton.wasPressedThisFrame);
        public static bool Camera => Down(Key.C) || (P != null && P.buttonNorth.wasPressedThisFrame);
        public static bool Reset => Down(Key.R) || (P != null && P.selectButton.wasPressedThisFrame);
        public static bool MuteMusic => Down(Key.M);
        public static bool NextSongKey => Down(Key.N);
        /// <summary>手把十字鍵右 = 下一首（只在比賽中使用，選單裡十字鍵用來移動焦點）。</summary>
        public static bool NextSongPad => P != null && P.dpad.right.wasPressedThisFrame;
        public static bool MenuLeft { get { Tick(); return Down(Key.LeftArrow, Key.A) || evL || (P != null && P.dpad.left.wasPressedThisFrame); } }
        public static bool MenuRight { get { Tick(); return Down(Key.RightArrow, Key.D) || evR || (P != null && P.dpad.right.wasPressedThisFrame); } }
        public static bool PadBack => P != null && P.buttonEast.wasPressedThisFrame;
        public static bool PadStart => P != null && P.startButton.wasPressedThisFrame;
        /// <summary>上一台／下一台車：只用鍵盤 Q / E（手把 LB / RB 在部分手把上會自己連續觸發，改用十字鍵選分頁 + A）。</summary>
        public static bool PrevTab => Down(Key.Q);
        public static bool NextTab => Down(Key.E);
        /// <summary>右搖桿（以靜止值為基準，死區 0.3）。</summary>
        public static Vector2 RightStick { get { Tick(); var p = P; return p == null ? Vector2.zero : Dz(Vector2.ClampMagnitude(p.rightStick.ReadValue() - restR, 1), 0.3f); } }
        public static float Zoom { get { Tick(); var p = P; return p == null ? 0 : Trig(p.rightTrigger.ReadValue(), restRT, 0.15f) - Trig(p.leftTrigger.ReadValue(), restLT, 0.15f); } }

        // ---- 選單操作 ----
        public static bool MenuUp { get { Tick(); return Down(Key.UpArrow, Key.W) || evU || (P != null && P.dpad.up.wasPressedThisFrame); } }
        public static bool MenuDown { get { Tick(); return Down(Key.DownArrow, Key.S) || evD || (P != null && P.dpad.down.wasPressedThisFrame); } }
        public static bool Confirm => Down(Key.Enter, Key.NumpadEnter, Key.Space) || (P != null && (P.buttonSouth.wasPressedThisFrame || P.startButton.wasPressedThisFrame));
        public static bool Back => Down(Key.Escape, Key.Backspace) || (P != null && P.buttonEast.wasPressedThisFrame);
        /// <summary>任意鍵／滑鼠左鍵／手把按鍵（標題畫面「按任意鍵開始」用）。</summary>
        public static bool AnyKey
        {
            get
            {
                if (K != null && K.anyKey.wasPressedThisFrame) return true;
                var m = Mouse.current; if (m != null && m.leftButton.wasPressedThisFrame) return true;
                return P != null && (P.buttonSouth.wasPressedThisFrame || P.startButton.wasPressedThisFrame);
            }
        }
    }
}
