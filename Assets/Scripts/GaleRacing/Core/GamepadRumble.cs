using UnityEngine;
using UnityEngine.InputSystem;

namespace GaleRacing
{
    /// <summary>
    /// 手把震動回饋（左馬達 = 低頻重震、右馬達 = 高頻細震）：
    /// ・引擎：隨轉速與油門的細微震動，紅線斷油時「噠噠」顫動
    /// ・路面：開上路緣是快速的節奏震動、開到草地／雪地是低頻顛簸
    /// ・輪胎打滑、甩尾：高頻震動
    /// ・氮氣：持續低頻推背感
    /// ・撞擊、換檔：短脈衝（由 GameManager.Rumble 觸發）
    /// 只在比賽中作用；暫停、選單、視窗失去焦點時立即停止。強度由設定中的「手把震動」控制。
    /// </summary>
    public class GamepadRumble : MonoBehaviour
    {
        float pulseLow, pulseHigh, pulseT, pulseDur, outLow, outHigh; bool active;

        /// <summary>加入一次短脈衝（low / high：0~1，dur：秒）。</summary>
        public void Pulse(float low, float high, float dur)
        {
            // 取較強的那個，避免小脈衝把大撞擊蓋掉
            float remain = pulseDur > 0 ? Mathf.Clamp01(1 - pulseT / pulseDur) : 0;
            if (low >= pulseLow * remain || high >= pulseHigh * remain) { pulseLow = Mathf.Clamp01(low); pulseHigh = Mathf.Clamp01(high); pulseT = 0; pulseDur = Mathf.Max(0.02f, dur); }
        }

        void Update()
        {
            var pad = Gamepad.current; var G = GameManager.I;
            if (pad == null || G == null) return;
            float strength = G.S.rumble;
            bool racing = G.Player != null && (G.State == RaceState.Countdown || G.State == RaceState.Race || G.State == RaceState.Finished);
            if (strength <= 0.001f || !Application.isFocused || (!racing && pulseDur <= 0)) { Stop(pad); return; }

            var P = G.Player; float dt = Time.unscaledDeltaTime;
            float spN = P != null ? Mathf.Clamp01(P.speed / 30f) : 0;
            float low = 0, high = 0;
            if (racing) {
            // 引擎
            high += (0.02f + 0.06f * Mathf.Clamp01(P.rpm / 8000f)) * (0.3f + 0.7f * P.loadVis);
            if (P.rpm > 7750) high += Mathf.Repeat(Time.time * 22f, 1f) < 0.5f ? 0.25f : 0.05f;
            if (P.grounded)
            {
                // 路緣：依速度變快的節奏
                if (P.onKerb) { float beat = Mathf.Repeat(Time.time * (6f + P.speed * 0.6f), 1f) < 0.5f ? 1f : 0.25f; high += 0.38f * beat * Mathf.Clamp01(P.speed / 15f); low += 0.08f * spN; }
                // 草地／雪地：低頻顛簸
                if (P.offroad) low += (0.22f + 0.25f * Mathf.PerlinNoise(Time.time * 9f, 0.5f)) * spN;
                // 打滑、甩尾
                high += 0.32f * P.skid * Mathf.Clamp01(P.speed / 8f);
            }
            if (P.nitroOn) { low += 0.22f; high += 0.08f; }
            } // 以上是比賽中的持續震動；以下脈衝在選單中也會作用（設定裡的試震）
            // 脈衝（撞擊、換檔）
            if (pulseDur > 0)
            {
                pulseT += dt; float f = Mathf.Clamp01(1 - pulseT / pulseDur);
                low += pulseLow * f; high += pulseHigh * f;
                if (pulseT >= pulseDur) pulseDur = 0;
            }
            low = Mathf.Clamp01(low * strength); high = Mathf.Clamp01(high * strength);
            // 只有數值明顯改變時才送給手把（減少裝置呼叫）
            if (!active || Mathf.Abs(low - outLow) > 0.01f || Mathf.Abs(high - outHigh) > 0.01f)
            {
                pad.SetMotorSpeeds(low, high); outLow = low; outHigh = high; active = true;
            }
        }

        void Stop(Gamepad pad)
        {
            pulseDur = 0;
            if (!active) return;
            pad.SetMotorSpeeds(0, 0); active = false; outLow = outHigh = 0;
        }

        void OnApplicationFocus(bool f) { if (!f) StopAll(); }
        void OnDisable() => StopAll();
        void OnApplicationQuit() => StopAll();
        void StopAll() { foreach (var g in Gamepad.all) g.ResetHaptics(); active = false; outLow = outHigh = 0; }
    }
}
