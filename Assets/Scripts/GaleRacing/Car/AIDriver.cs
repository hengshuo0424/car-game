using UnityEngine;

namespace GaleRacing
{
    /// <summary>AI 車手：純追蹤（Pure Pursuit）轉向 + 依曲率計算過彎速度 + 走線（切內線）+ 避車 + 卡住自動重置。</summary>
    public class AIDriver : MonoBehaviour
    {
        public float power = 1f, corner = 0.95f;
        public float lane, baseLane, timer = 2f, stuck, wrong;
        CarController c;

        public static readonly (string name, float power, float corner)[] Difficulty = { ("簡單", 0.86f, 0.84f), ("普通", 0.96f, 0.95f), ("困難", 1.04f, 1.03f) };

        public void Setup(int diff)
        {
            c = GetComponent<CarController>(); c.ai = this;
            var d = Difficulty[Mathf.Clamp(diff, 0, 2)];
            power = d.power * Random.Range(0.97f, 1.03f); corner = d.corner * Random.Range(0.97f, 1.02f);
            baseLane = Random.Range(-1.5f, 1.5f);
        }

        public void Drive(float dt, bool racing)
        {
            var G = GameManager.I; var T = G.Track; var S = c.spec; float sp = c.speed; int N = T.N;
            // 走線
            int ahead = T.Wrap(c.idx + Mathf.RoundToInt(25 / T.step));
            timer -= dt; if (timer <= 0) { timer = Random.Range(3f, 7f); baseLane = Random.Range(-2f, 2f); }
            float laneT = Mathf.Clamp(T.curv[ahead] * 220f, -4.5f, 4.5f) + baseLane;
            foreach (var o in G.Cars)
            {
                if (o == c) continue;
                Vector3 rel = transform.InverseTransformPoint(o.transform.position);
                if (rel.z > 0 && rel.z < 16 && Mathf.Abs(rel.x) < 2.8f) laneT = c.lat + (rel.x > 0 ? -3.5f : 3.5f);
            }
            lane = Mathf.Lerp(lane, Mathf.Clamp(laneT, -5f, 5f), 1 - Mathf.Exp(-dt * 1.5f));
            // 純追蹤轉向
            int look = Mathf.RoundToInt(Mathf.Clamp(7 + sp * 0.45f, 7, 42) / T.step);
            int k = T.Wrap(c.idx + look);
            Vector3 tgt = T.pos[k] + T.right[k] * lane;
            Vector3 local = transform.InverseTransformPoint(tgt);
            float alpha = Mathf.Atan2(local.x, local.z), ld = Mathf.Max(1f, new Vector2(local.x, local.z).magnitude);
            float delta = Mathf.Atan(2 * (S.a + S.b) * Mathf.Sin(alpha) / ld) * Mathf.Rad2Deg;
            float maxSteer = Mathf.Max(5f, S.steer / (1 + sp / 18f));
            c.input.steer = Mathf.Clamp(delta / maxSteer, -1, 1);
            // 目標速度
            float mu = 1.25f * S.grip * T.mu * corner * 0.86f, decel = 7.5f * T.mu;
            float vt = 999; int range = Mathf.Min(N, Mathf.RoundToInt((sp * sp / (2 * decel) + 40) / T.step));
            for (int o = 0; o < range; o += 3)
            {
                int j = T.Wrap(c.idx + o); float kap = Mathf.Max(Mathf.Abs(T.curv[j]), 1e-4f);
                float den = Mathf.Max(0.05f, 1 - mu * S.down / (S.mass * kap));
                float vc = Mathf.Sqrt(mu * 9.81f / kap / den);
                vt = Mathf.Min(vt, Mathf.Sqrt(vc * vc + 2 * decel * o * T.step));
            }
            if (sp < vt * 0.97f) { c.input.throttle = 1; c.input.brake = 0; }
            else if (sp > vt * 1.04f) { c.input.throttle = 0; c.input.brake = Mathf.Clamp((sp - vt) / 6f, 0.3f, 1f); }
            else { c.input.throttle = 0.5f; c.input.brake = 0; }
            c.input.handbrake = false;
            c.input.nitro = vt > sp + 15 && c.nitro > 0.4f && Mathf.Abs(c.input.steer) < 0.3f;
            // 橡皮筋
            if (!c.isPlayer && G.Player != null && G.State == RaceState.Race)
            {
                float gap = c.Progress() - G.Player.Progress();
                c.power = power * (gap > 150 ? 0.92f : gap < -150 ? 1.07f : 1f);
            }
            else c.power = power;
            // 卡住 / 逆向 → 重置
            if (racing)
            {
                if (sp < 2) stuck += dt; else stuck = 0;
                if (Vector3.Dot(transform.forward, T.tan[c.idx]) < -0.2f) wrong += dt; else wrong = 0;
                if (stuck > 2.5f || wrong > 2f) c.ResetOnTrack();
            }
        }
    }
}
