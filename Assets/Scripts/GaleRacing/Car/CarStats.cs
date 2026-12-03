using System.Collections.Generic;
using UnityEngine;

namespace GaleRacing
{
    /// <summary>
    /// 車輛數據：由 CarSpec 的物理參數（扭力曲線、齒比、空氣阻力、輪胎摩擦、下壓力）
    /// 以和遊戲相同的公式做一維模擬，算出馬力、0-100、極速、煞車距離等數值。
    /// </summary>
    public class CarStats
    {
        public float peakKw, peakHp, peakRpm, torque, mass, hpPerTon;
        public float t100 = -1, t200 = -1, topKmh, brake100, latG150, downKg200, wheelbase, steer;
        /// <summary>0~1 評分：極速、加速、操控、煞車、輕量。</summary>
        public float[] rating = new float[5];
        public static readonly string[] RatingNames = { "極速", "加速", "操控", "煞車", "輕量" };

        const float G = 9.81f;
        static Dictionary<string, CarStats> cache;

        public static CarStats Of(CarSpec s)
        {
            if (cache == null) BuildAll();
            return cache.TryGetValue(s.id, out var st) ? st : Compute(s);
        }

        static void BuildAll()
        {
            cache = new Dictionary<string, CarStats>();
            foreach (var s in CarFactory.Specs) cache[s.id] = Compute(s);
            // 以所有車款的最佳/最差值做相對評分（0.35~1）
            float R(float v, float lo, float hi, bool higherBetter)
            {
                if (hi - lo < 1e-4f) return 0.8f;
                float t = (v - lo) / (hi - lo); if (!higherBetter) t = 1 - t;
                return Mathf.Lerp(0.4f, 1f, t);
            }
            var list = new List<CarStats>(cache.Values);
            float Min(System.Func<CarStats, float> f) { float m = float.MaxValue; foreach (var c in list) m = Mathf.Min(m, f(c)); return m; }
            float Max(System.Func<CarStats, float> f) { float m = float.MinValue; foreach (var c in list) m = Mathf.Max(m, f(c)); return m; }
            foreach (var c in list)
            {
                c.rating[0] = R(c.topKmh, Min(x => x.topKmh), Max(x => x.topKmh), true);
                c.rating[1] = R(c.t100, Min(x => x.t100), Max(x => x.t100), false);
                c.rating[2] = R(c.latG150, Min(x => x.latG150), Max(x => x.latG150), true);
                c.rating[3] = R(c.brake100, Min(x => x.brake100), Max(x => x.brake100), false);
                c.rating[4] = R(c.mass, Min(x => x.mass), Max(x => x.mass), false);
            }
        }

        static CarStats Compute(CarSpec s)
        {
            var c = new CarStats { torque = s.torque, mass = s.mass, wheelbase = s.a + s.b, steer = s.steer };

            // 最大功率
            for (float r = 1000; r <= 7900; r += 25)
            {
                float kw = s.torque * CarController.Torque(r) * r / 9549f;
                if (kw > c.peakKw) { c.peakKw = kw; c.peakRpm = r; }
            }
            c.peakHp = c.peakKw * 1.341f; c.hpPerTon = c.peakHp / (s.mass / 1000f);

            // 加速模擬（與 CarController 相同的齒比、離合、換檔、牽引力上限、空阻）
            float rad = s.rR, v = 0, t = 0, dt = 0.005f, shiftT = 0, top = 0; int gear = 1;
            var GR = CarController.GEARS; float FIN = CarController.FINAL;
            while (t < 90f)
            {
                float wheelRpm = v / (2 * Mathf.PI * rad) * 60f;
                float rpm = wheelRpm * GR[gear] * FIN;
                if (gear == 1 && rpm < 4900) rpm = Mathf.Lerp(rpm, 4900, 0.85f);
                rpm = Mathf.Clamp(rpm, 850, 8000);
                if (shiftT > 0) shiftT -= dt;
                else if (rpm > CarController.UPSHIFT_RPM && gear < CarController.TopGear) { gear++; shiftT = CarController.SHIFT_TIME; }
                float F = 0;
                if (shiftT <= 0)
                {
                    F = CarController.Torque(rpm) * s.torque * GR[gear] * FIN * 0.85f / rad;
                    if (rpm >= 7900) F *= 0.1f;
                }
                float rearLoad = 0.5f * (s.mass * G + s.down * v * v);
                F = Mathf.Min(F, rearLoad * 1.6f * s.grip);
                float a = (F - s.cd * v * v) / s.mass - 0.02f * v;
                v = Mathf.Max(0, v + a * dt); t += dt;
                top = Mathf.Max(top, v);
                if (c.t100 < 0 && v >= 100 / 3.6f) c.t100 = t;
                if (c.t200 < 0 && v >= 200 / 3.6f) c.t200 = t;
            }
            c.topKmh = top * 3.6f;

            // 100→0 煞車距離（前輪 1.0×、後輪 0.55× 煞車扭力，四輪摩擦上限）
            v = 100 / 3.6f; float d = 0;
            float brakeF = (2 * s.brake + 2 * 0.55f * s.brake) / ((s.rF + s.rR) * 0.5f);
            while (v > 0.05f)
            {
                float load = s.mass * G + s.down * v * v;
                float a = (Mathf.Min(brakeF, load * 1.6f * s.grip) + s.cd * v * v) / s.mass + 0.02f * v;
                d += v * dt; v -= a * dt;
            }
            c.brake100 = d;

            // 150 km/h 時的最大側向 G、200 km/h 的下壓力
            float v150 = 150 / 3.6f, v200 = 200 / 3.6f;
            c.latG150 = (s.mass * G + s.down * v150 * v150) * 1.3f * s.grip / (s.mass * G);
            c.downKg200 = s.down * v200 * v200 / G;
            return c;
        }
    }
}
