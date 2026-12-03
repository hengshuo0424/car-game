using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace GaleRacing
{
    /// <summary>
    /// 後照鏡：一台朝後的攝影機（放在車頂、看向車後方）把畫面算到 RenderTexture，
    /// 由 RaceUI 左右翻轉後畫在畫面正上方。所有視角（追尾／遠景／車內）都會顯示。
    /// 近裁切面設在 2.8 m，避免拍到自己的車尾；關閉後製與陰影以節省效能。
    /// </summary>
    public class RearMirror : MonoBehaviour
    {
        public RenderTexture rt;
        Camera mcam;
        public bool Visible { get; private set; }

        void Awake()
        {
            rt = new RenderTexture(640, 200, 16, RenderTextureFormat.ARGB32) { name = "RearMirrorRT", antiAliasing = 1 };
            rt.Create();
            var go = new GameObject("RearMirrorCam");
            mcam = go.AddComponent<Camera>();
            mcam.targetTexture = rt; mcam.fieldOfView = 34; mcam.nearClipPlane = 2.8f; mcam.farClipPlane = 700f;
            mcam.depth = -5; mcam.clearFlags = CameraClearFlags.Skybox; mcam.enabled = false;
            var d = mcam.GetUniversalAdditionalCameraData();
            if (d != null) { d.renderPostProcessing = false; d.renderShadows = false; d.antialiasing = AntialiasingMode.None; }
        }

        void LateUpdate()
        {
            var G = GameManager.I;
            bool racing = G != null && G.Player != null && G.Player.rb != null &&
                          (G.State == RaceState.Countdown || G.State == RaceState.Race || G.State == RaceState.Finished || G.State == RaceState.Paused);
            bool on = racing && G.S.mirror && !(G.UI != null && G.UI.cockpitAdj);
            Visible = on;
            if (mcam.enabled != on) mcam.enabled = on;
            if (!on) return;
            var t = G.Player.transform;
            mcam.transform.position = t.TransformPoint(0, G.Player.spec.eyeY + 0.35f, 0.2f);
            mcam.transform.rotation = Quaternion.LookRotation(-t.forward, t.up) * Quaternion.Euler(4f, 0, 0); // 稍微往下看
        }

        void OnDestroy() { if (rt != null) { rt.Release(); Destroy(rt); } }
    }
}
