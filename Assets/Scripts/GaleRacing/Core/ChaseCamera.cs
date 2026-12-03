using UnityEngine;

namespace GaleRacing
{
    /// <summary>追車鏡頭：近距離追尾 / 遠距離追尾 / 車內視角，速度感 FOV、撞擊震動、選單展示環繞。</summary>
    [RequireComponent(typeof(Camera))]
    public class ChaseCamera : MonoBehaviour
    {
        public CarController target; public int mode; public float shake;
        public static readonly string[] ModeNames = { "追尾視角", "遠景視角", "車內視角" };
        Camera cam; float yaw, fov = 60, orbit, camY; bool init;
        /// <summary>速度感強度（0~約 1.35，含氮氣加成），給後製特效與畫面速度線使用。</summary>
        public float SpeedFactor; float lastVz, accS; Vector3 focus; CarController focusCar; float focusSnapT;
        // 車庫視角
        public bool garage, garageSpin = true; public float garageYaw = 0.8f, garagePitch = 0.18f, garageDist = 7f;
        float pitchS = 0.18f, distS = 7f;

        void Awake() { cam = GetComponent<Camera>(); cam.nearClipPlane = 0.1f; cam.farClipPlane = 3500f; }
        /// <summary>車內視角位置與角度（套用玩家設定：座位高度、前後、左右、往下看角度）。</summary>
        void CockpitPose(Transform t, Vector3 jitter, Vector3 localShake, float roll)
        {
            var S = GameManager.I.S;
            var local = new Vector3(S.ckSide, target.spec.eyeY + S.ckHeight, 0.25f + S.ckFwd);
            transform.position = t.TransformPoint(local) + jitter + t.TransformVector(localShake);
            transform.rotation = Quaternion.LookRotation(t.forward, t.up) * Quaternion.Euler(S.ckPitch, 0, roll);
        }

        public void Snap() { init = false; accS = 0; SpeedFactor = 0; lastVz = target != null ? target.localVz : 0; }
        public void SetGarage(bool on)
        {
            if (on && !garage) { garageYaw = orbit; distS = 8.2f; pitchS = 0.15f; garageDist = 7f; garagePitch = 0.18f; garageSpin = true; }
            garage = on;
        }

        void LateUpdate()
        {
            var G = GameManager.I; if (target == null || G == null) return;
            float dt = Time.unscaledDeltaTime; var t = target.transform;
            // 選單／車庫／標題的鏡頭焦點：平滑跟隨，換車時直接跳到新車（避免車子落地沉降時整個畫面跟著抖）
            // 換車後前 0.4 秒直接鎖定車子實際位置（新車剛建立時位置還在更新），之後才平滑跟隨
            if (focusCar != target) { focusCar = target; focusSnapT = 0.4f; }
            if (focusSnapT > 0) { focusSnapT -= dt; focus = target.rb != null ? target.rb.position : t.position; }
            else focus = Vector3.Lerp(focus, t.position, 1 - Mathf.Exp(-dt * 3f));
            if (G.UI != null && G.UI.cockpitAdj)
            {
                CockpitPose(t, Vector3.zero, Vector3.zero, 0);
                cam.fieldOfView = G.S.ckFov; init = false; return;
            }
            if (G.State == RaceState.Menu && G.UI != null && G.UI.title)
            {
                // 標題畫面：低角度電影運鏡，慢慢繞車、遠近與高度緩慢變化；車子放在畫面右下（左邊留給標誌與選單）
                float tt = Time.unscaledTime;
                orbit += dt * 0.11f;
                float dist = 6.4f + Mathf.Sin(tt * 0.27f) * 1.1f, h = 0.35f + 0.45f * (0.5f + 0.5f * Mathf.Sin(tt * 0.19f));
                Vector3 c = focus + Vector3.up * 0.65f;
                Vector3 p = c + new Vector3(Mathf.Sin(orbit), 0, Mathf.Cos(orbit)) * dist + Vector3.up * h;
                Vector3 fwd = (c - p).normalized, right = Vector3.Cross(Vector3.up, fwd).normalized, up = Vector3.Cross(fwd, right);
                const float fovT = 38; float px = 2 * dist * Mathf.Tan(fovT * 0.5f * Mathf.Deg2Rad) / 1080f;
                float W = Screen.width * 1080f / Mathf.Max(1, Screen.height);
                transform.position = p; transform.rotation = Quaternion.LookRotation((c - right * (W * 0.13f) * px + up * 90 * px) - p);
                cam.fieldOfView = fovT; init = false; return;
            }
            if (G.State == RaceState.Menu && garage)
            {
                // 車庫：滑鼠拖曳旋轉、滾輪縮放；左側面板與下方面板讓開，車子置中於剩餘空間
                if (garageSpin) garageYaw += dt * 0.25f;
                garageDist = Mathf.Clamp(garageDist, 4.5f, 12f); garagePitch = Mathf.Clamp(garagePitch, 0.02f, 0.9f);
                orbit = Mathf.LerpAngle(orbit * Mathf.Rad2Deg, garageYaw * Mathf.Rad2Deg, 1 - Mathf.Exp(-dt * 10)) * Mathf.Deg2Rad;
                pitchS = Mathf.Lerp(pitchS, garagePitch, 1 - Mathf.Exp(-dt * 10)); distS = Mathf.Lerp(distS, garageDist, 1 - Mathf.Exp(-dt * 8));
                Vector3 c = focus + Vector3.up * 0.7f;
                Vector3 dir = new Vector3(Mathf.Sin(orbit) * Mathf.Cos(pitchS), Mathf.Sin(pitchS), Mathf.Cos(orbit) * Mathf.Cos(pitchS));
                Vector3 p = c + dir * distS;
                Vector3 fwd = (c - p).normalized, right = Vector3.Cross(Vector3.up, fwd).normalized, up = Vector3.Cross(fwd, right);
                const float fovG = 40; float px = 2 * distS * Mathf.Tan(fovG * 0.5f * Mathf.Deg2Rad) / 1080f; // 每個 UI 像素對應的世界距離
                transform.position = p; transform.rotation = Quaternion.LookRotation((c - right * 290 * px - up * 150 * px) - p);
                cam.fieldOfView = fovG; init = false; return;
            }
            if (G.State == RaceState.Menu)
            {
                orbit += dt * 0.2f;
                Vector3 c = focus + Vector3.up * 0.75f;
                Vector3 p = c + new Vector3(Mathf.Sin(orbit), 0, Mathf.Cos(orbit)) * 8.2f + Vector3.up * (1.2f + Mathf.Sin(Time.time * 0.4f) * 0.5f);
                Vector3 fwd = (c - p).normalized, right = Vector3.Cross(Vector3.up, fwd).normalized;
                float shift = Screen.width > 900 ? 2.6f : 0f;
                transform.position = p; transform.rotation = Quaternion.LookRotation((c - right * shift) - p);
                cam.fieldOfView = 50; init = false; return;
            }
            if (G.State == RaceState.Paused) return;
            Vector3 vel = target.rb.linearVelocity; float sp = vel.magnitude;
            float heading = t.eulerAngles.y, velYaw = sp > 3 ? Mathf.Atan2(vel.x, vel.z) * Mathf.Rad2Deg : heading;
            float tgt = target.localVz > -1 ? Mathf.LerpAngle(heading, velYaw, 0.35f) : heading;
            if (!init) { yaw = heading; camY = t.position.y + 2; init = true; }
            yaw = Mathf.LerpAngle(yaw, tgt, 1 - Mathf.Exp(-dt * 6));
            shake = Mathf.Max(0, shake - dt * 2.5f); float sh = shake * shake * 0.35f;
            Vector3 jitter = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * sh;

            // ---- 速度感 ----
            // SpeedFactor：90 km/h 起算，260 km/h 滿；氮氣額外加成
            float kmh = sp * 3.6f;
            SpeedFactor = Mathf.Lerp(SpeedFactor, Mathf.Clamp01((kmh - 90f) / 170f) + (target.nitroOn ? 0.35f : 0f), 1 - Mathf.Exp(-dt * 3));
            float k = Mathf.Clamp01(SpeedFactor);
            // 加速時鏡頭被甩到後面、煞車時往前衝（用平滑後的縱向加速度）
            float acc = dt > 0 ? (target.localVz - lastVz) / dt : 0; lastVz = target.localVz;
            accS = Mathf.Lerp(accS, Mathf.Clamp(acc, -30, 30), 1 - Mathf.Exp(-dt * 4));
            float lag = Mathf.Clamp(accS * 0.05f, -0.6f, 0.9f) + (target.nitroOn ? 0.7f : 0);
            // 高速細微震動（Perlin 雜訊，頻率高、幅度隨速度與氮氣增加）
            float nt = Time.time * 17f, amp = k * 0.035f + (target.nitroOn ? 0.035f : 0);
            Vector3 rumble = new Vector3(Mathf.PerlinNoise(nt, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, nt) - 0.5f, 0) * 2 * amp;
            float roll = (Mathf.PerlinNoise(nt * 0.5f, 5.1f) - 0.5f) * 2 * amp * 12f;

            Vector3 f = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            if (mode == 2)
            {
                CockpitPose(t, jitter, rumble * 0.6f, roll);
            }
            else
            {
                float d = (mode == 0 ? 6.4f : 10.5f) + Mathf.Min(sp * 0.025f, 1.8f) + lag;
                float h = (mode == 0 ? 2.1f : 3.8f) - k * 0.35f; // 高速時鏡頭壓低，貼近路面更有速度感
                Vector3 p = t.position - f * d;
                camY = Mathf.Lerp(camY, t.position.y + h, 1 - Mathf.Exp(-dt * 6));
                p.y = Mathf.Max(camY, target.trackY + 0.8f);
                transform.position = p + jitter;
                transform.rotation = Quaternion.LookRotation(t.position + f * 3 + Vector3.up * (mode == 0 ? 1.1f : 1.3f) - transform.position);
                transform.position += transform.TransformVector(rumble);
                transform.rotation *= Quaternion.Euler(0, 0, roll);
            }
            // 視野：隨速度大幅拉寬，氮氣再加寬
            float widen = Mathf.Min(sp * 0.36f, 30) + (target.nitroOn ? 14 : 0);
            float baseFov = mode == 2 ? G.S.ckFov : 60, wk = mode == 2 ? G.S.ckSpeedFov : 1f; // 車內視角：自訂視野與高速廣角強度
            fov = Mathf.Lerp(fov, baseFov + widen * wk, 1 - Mathf.Exp(-dt * 4));
            cam.fieldOfView = fov;
        }
    }
}
