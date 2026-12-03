using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GaleRacing
{
    /// <summary>
    /// 速度感特效（掛在主攝影機上）：
    /// ・後製：動態模糊、色差、鏡頭變形（往中心收的隧道感）、暗角加深——強度隨 ChaseCamera.SpeedFactor 變化
    /// ・風切流線：在鏡頭前方產生拉長的白色粒子迎面飛過
    /// 選單、暫停時自動關閉。
    /// </summary>
    [RequireComponent(typeof(ChaseCamera))]
    public class SpeedFX : MonoBehaviour
    {
        ChaseCamera cc; Camera cam;
        Volume vol; MotionBlur blur; ChromaticAberration chroma; LensDistortion lens; Vignette vig;
        ParticleSystem streaks; float k, emitAcc;

        void Awake()
        {
            cc = GetComponent<ChaseCamera>(); cam = GetComponent<Camera>();

            var vgo = new GameObject("SpeedFX_Volume"); vgo.transform.SetParent(transform, false);
            vol = vgo.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 50; vol.weight = 1;
            var prof = ScriptableObject.CreateInstance<VolumeProfile>();
            blur = prof.Add<MotionBlur>(true);
            blur.mode.Override(MotionBlurMode.CameraOnly); blur.quality.Override(MotionBlurQuality.Medium); blur.clamp.Override(0.06f);
            chroma = prof.Add<ChromaticAberration>(true);
            lens = prof.Add<LensDistortion>(true); lens.scale.Override(1f);
            vig = prof.Add<Vignette>(true); vig.smoothness.Override(0.45f); vig.color.Override(Color.black);
            vol.sharedProfile = prof;

            var sgo = new GameObject("SpeedStreaks");
            streaks = sgo.AddComponent<ParticleSystem>();
            streaks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = streaks.main; main.loop = true; main.playOnAwake = false; main.maxParticles = 600;
            main.simulationSpace = ParticleSystemSimulationSpace.World; main.startSpeed = 0; main.gravityModifier = 0;
            var em = streaks.emission; em.enabled = false;
            var col = streaks.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.25f), new GradientAlphaKey(1, 0.7f), new GradientAlphaKey(0, 1) });
            col.color = new ParticleSystem.MinMaxGradient(g);
            var r = sgo.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = MatLib.Particle(ProcTex.Soft(), true);
            r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.07f; r.lengthScale = 2f;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            streaks.Play();
        }

        void LateUpdate()
        {
            var G = GameManager.I; float dt = Time.deltaTime;
            bool racing = G != null && G.Player != null && (G.State == RaceState.Race || G.State == RaceState.Countdown || G.State == RaceState.Finished || G.State == RaceState.Results);
            bool paused = G != null && G.State == RaceState.Paused;
            if (!paused) k = Mathf.Lerp(k, racing ? cc.SpeedFactor : 0, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 6));
            float kk = Mathf.Clamp01(k), boost = Mathf.Clamp01((k - 1f) / 0.35f); // boost = 氮氣額外部分
            bool cockpit = cc.mode == 2;

            // ---- 後製 ----
            blur.active = kk > 0.02f; blur.intensity.Override(Mathf.Lerp(0f, 0.55f, kk) + boost * 0.2f);
            chroma.active = kk > 0.02f; chroma.intensity.Override(kk * 0.45f + boost * 0.45f);
            lens.active = kk > 0.02f; lens.intensity.Override(-(kk * 0.22f + boost * 0.18f) * (cockpit ? 0.6f : 1f));
            vig.active = true; vig.intensity.Override(0.25f + kk * 0.2f + boost * 0.1f);

            // ---- 風切流線粒子 ----
            if (racing && !paused && G.Player.rb != null && kk > 0.05f)
            {
                Vector3 vel = G.Player.rb.linearVelocity;
                emitAcc += dt * (kk * 140f + boost * 160f);
                int n = Mathf.Min(40, (int)emitAcc); emitAcc -= n;
                var ep = new ParticleSystem.EmitParams();
                for (int i = 0; i < n; i++)
                {
                    // 在鏡頭前方 12~45 m 的環狀區域產生（避開畫面正中央），以相對車速迎面飛來
                    float ang = Random.value * Mathf.PI * 2, rad = Random.Range(2.5f, 9f), dist = Random.Range(12f, 45f);
                    Vector3 off = cam.transform.right * Mathf.Cos(ang) * rad * 1.5f + cam.transform.up * (Mathf.Sin(ang) * rad * 0.8f + 1.0f);
                    ep.position = cam.transform.position + cam.transform.forward * dist + off;
                    ep.velocity = -vel * Random.Range(0.55f, 0.9f);
                    ep.startLifetime = Random.Range(0.35f, 0.6f);
                    ep.startSize = Random.Range(0.035f, 0.07f);
                    ep.startColor = boost > 0.1f ? new Color(0.65f, 0.82f, 1f, 0.55f) : new Color(1f, 1f, 1f, 0.35f + kk * 0.25f);
                    streaks.Emit(ep, 1);
                }
            }
        }

        void OnDestroy() { if (vol != null && vol.sharedProfile != null) Destroy(vol.sharedProfile); }
    }
}
