using System.Collections.Generic;
using UnityEngine;

namespace GaleRacing
{
    /// <summary>
    /// 可被撞飛的物理道具：三角錐、油桶、輪胎堆、木箱堆。
    /// 每個都有 Rigidbody + Collider + 物理材質，會被車子撞開、滾動、彈跳，並發出撞擊音效。
    /// 擺放在彎道外側的路肩，以及部分直線的路邊。
    /// </summary>
    public static class PhysicsProps
    {
        static Material _cone, _coneBand, _barrel, _barrelBand, _tire, _crate;
        static PhysicsMaterial _plastic, _rubber, _wood, _metal;

        static void Mats()
        {
            if (_cone != null) return;
            _cone = MatLib.Lit(ProcTex.Hex("#ff6a13"), 0.35f);
            _coneBand = MatLib.Lit(Color.white, 0.5f);
            _barrel = MatLib.Lit(ProcTex.Hex("#1f5fbf"), 0.45f, 0.6f);
            _barrelBand = MatLib.Lit(ProcTex.Hex("#d9d9d9"), 0.6f, 0.8f);
            _tire = MatLib.Lit(ProcTex.Hex("#1a1a1a"), 0.15f);
            _crate = MatLib.Lit(ProcTex.Hex("#a8743f"), 0.1f);
            _plastic = PM("Plastic", 0.45f, 0.35f);
            _rubber = PM("Rubber", 0.9f, 0.55f);
            _wood = PM("Wood", 0.6f, 0.15f);
            _metal = PM("Metal", 0.35f, 0.25f);
        }

        static PhysicsMaterial PM(string name, float friction, float bounce) => new PhysicsMaterial(name)
        {
            dynamicFriction = friction, staticFriction = friction, bounciness = bounce,
            frictionCombine = PhysicsMaterialCombine.Average, bounceCombine = PhysicsMaterialCombine.Maximum
        };

        public static void Build(TrackDef def, TrackData T, Transform parent)
        {
            Mats();
            var root = new GameObject("PhysicsProps").transform; root.SetParent(parent, false);
            var rng = new System.Random(def.id.GetHashCode());
            float edge = TrackData.ROAD_HALF + TrackData.KERB_W; // 路肩起點
            int startGuardA = T.Wrap(T.N - 140), startGuardB = 40; // 避開起跑區
            int lastPlaced = -999, count = 0;

            for (int i = 0; i < T.N && count < 40; i += 4)
            {
                if (i > startGuardA || i < startGuardB) continue;
                if (i - lastPlaced < 55) continue;
                float c = T.curv[i];
                bool corner = Mathf.Abs(c) > 0.012f;
                bool straightDeco = !corner && rng.NextDouble() < 0.03;
                if (!corner && !straightDeco) continue;

                // 彎道外側：右彎（curv>0）的外側在左邊
                float side = corner ? -Mathf.Sign(c) : (rng.NextDouble() < 0.5 ? -1 : 1);
                float lat = side * (edge + 1.6f + (float)rng.NextDouble() * 1.2f);
                int kind = rng.Next(4);
                Vector3 p = T.P(i, lat, 0.02f); Quaternion q = T.Rot(i);

                switch (kind)
                {
                    case 0: ConeLine(T, i, side, root); break;
                    case 1: Barrels(p, q, T.right[i] * side, root); break;
                    case 2: TireStack(p, q, root); break;
                    default: CratePile(p, q, root); break;
                }
                lastPlaced = i; count++;
            }
        }

        // ---------- 道具 ----------
        static void ConeLine(TrackData T, int i, float side, Transform root)
        {
            float edge = TrackData.ROAD_HALF + TrackData.KERB_W + 0.8f;
            for (int k = 0; k < 6; k++)
            {
                int j = T.Wrap(i - 10 + k * 4);
                Cone(T.P(j, side * (edge + 0.3f * k), 0.02f), T.Rot(j), root);
            }
        }

        static void Cone(Vector3 basePos, Quaternion rot, Transform root)
        {
            var go = new GameObject("Cone"); go.transform.SetParent(root, false); go.transform.SetPositionAndRotation(basePos, rot);
            Vis(PrimitiveType.Cube, go.transform, new Vector3(0, 0.025f, 0), new Vector3(0.42f, 0.05f, 0.42f), _cone);
            Vis(PrimitiveType.Cylinder, go.transform, new Vector3(0, 0.2f, 0), new Vector3(0.26f, 0.15f, 0.26f), _cone);
            Vis(PrimitiveType.Cylinder, go.transform, new Vector3(0, 0.42f, 0), new Vector3(0.19f, 0.07f, 0.19f), _coneBand);
            Vis(PrimitiveType.Cylinder, go.transform, new Vector3(0, 0.6f, 0), new Vector3(0.12f, 0.11f, 0.12f), _cone);
            var bc = go.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.035f, 0); bc.size = new Vector3(0.42f, 0.07f, 0.42f); bc.sharedMaterial = _plastic;
            var cc = go.AddComponent<CapsuleCollider>(); cc.center = new Vector3(0, 0.38f, 0); cc.radius = 0.12f; cc.height = 0.7f; cc.sharedMaterial = _plastic;
            Body(go, 4f, 0.15f, Vector3.up * 0.15f, SfxBank.Thud, 1.3f);
        }

        static void Barrels(Vector3 p, Quaternion q, Vector3 outward, Transform root)
        {
            Vector3 fwd = q * Vector3.forward;
            Vector3[] offs = { Vector3.zero, fwd * 0.95f, -fwd * 0.95f, outward * 0.85f + fwd * 0.48f, outward * 0.85f - fwd * 0.48f };
            foreach (var o in offs)
            {
                var go = new GameObject("Barrel"); go.transform.SetParent(root, false); go.transform.SetPositionAndRotation(p + o, q);
                Vis(PrimitiveType.Cylinder, go.transform, new Vector3(0, 0.45f, 0), new Vector3(0.6f, 0.45f, 0.6f), _barrel);
                Vis(PrimitiveType.Cylinder, go.transform, new Vector3(0, 0.25f, 0), new Vector3(0.62f, 0.025f, 0.62f), _barrelBand);
                Vis(PrimitiveType.Cylinder, go.transform, new Vector3(0, 0.65f, 0), new Vector3(0.62f, 0.025f, 0.62f), _barrelBand);
                var cc = go.AddComponent<CapsuleCollider>(); cc.center = new Vector3(0, 0.45f, 0); cc.radius = 0.3f; cc.height = 0.9f; cc.sharedMaterial = _metal;
                Body(go, 25f, 0.05f, Vector3.up * 0.4f, SfxBank.Clank, 1.0f);
            }
        }

        static void TireStack(Vector3 p, Quaternion q, Transform root)
        {
            Vector3 fwd = q * Vector3.forward;
            for (int col = -1; col <= 1; col++)
                for (int h = 0; h < 3; h++)
                {
                    var go = new GameObject("Tire"); go.transform.SetParent(root, false);
                    go.transform.SetPositionAndRotation(p + fwd * (col * 0.82f) + Vector3.up * (0.13f + h * 0.27f), q);
                    Vis(PrimitiveType.Cylinder, go.transform, Vector3.zero, new Vector3(0.78f, 0.13f, 0.78f), _tire);
                    var cc = go.AddComponent<CapsuleCollider>(); cc.direction = 0; cc.radius = 0.13f; cc.height = 0.78f; cc.sharedMaterial = _rubber;
                    var bx = go.AddComponent<BoxCollider>(); bx.size = new Vector3(0.55f, 0.26f, 0.78f); bx.sharedMaterial = _rubber;
                    Body(go, 9f, 0.25f, Vector3.zero, SfxBank.Thud, 0.8f);
                }
        }

        static void CratePile(Vector3 p, Quaternion q, Transform root)
        {
            Vector3 fwd = q * Vector3.forward; const float s = 0.8f;
            var slots = new List<Vector3> { -fwd * 0.82f, Vector3.zero, fwd * 0.82f, -fwd * 0.41f + Vector3.up * s, fwd * 0.41f + Vector3.up * s, Vector3.up * s * 2 };
            foreach (var o in slots)
            {
                var go = new GameObject("Crate"); go.transform.SetParent(root, false); go.transform.SetPositionAndRotation(p + o + Vector3.up * (s / 2 + 0.01f), q);
                Vis(PrimitiveType.Cube, go.transform, Vector3.zero, Vector3.one * s, _crate);
                var bc = go.AddComponent<BoxCollider>(); bc.size = Vector3.one * s; bc.sharedMaterial = _wood;
                Body(go, 14f, 0.1f, Vector3.zero, SfxBank.Thud, 0.6f);
            }
        }

        // ---------- 共用 ----------
        static void Vis(PrimitiveType t, Transform parent, Vector3 lp, Vector3 ls, Material m)
        {
            var v = GameObject.CreatePrimitive(t); Object.Destroy(v.GetComponent<Collider>());
            v.transform.SetParent(parent, false); v.transform.localPosition = lp; v.transform.localScale = ls;
            v.GetComponent<MeshRenderer>().sharedMaterial = m;
        }

        static void Body(GameObject go, float mass, float drag, Vector3 com, AudioClip clip, float pitch)
        {
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = mass; rb.linearDamping = drag; rb.angularDamping = 0.3f; rb.centerOfMass = com;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.Sleep();
            var hp = go.AddComponent<HitProp>(); hp.clip = clip; hp.pitch = pitch;
        }
    }

    /// <summary>道具撞擊音效、掉出世界時自動清除。</summary>
    public class HitProp : MonoBehaviour
    {
        public AudioClip clip; public float pitch = 1;
        float cool; Rigidbody rb; Vector3 home; Quaternion homeRot;

        void Awake() { rb = GetComponent<Rigidbody>(); home = transform.position; homeRot = transform.rotation; }
        void Update() { if (cool > 0) cool -= Time.deltaTime; }

        void FixedUpdate()
        {
            if (transform.position.y < home.y - 30f) Restore();
        }

        /// <summary>放回原位（重新開賽時使用）。</summary>
        public void Restore()
        {
            rb.isKinematic = true; transform.SetPositionAndRotation(home, homeRot); rb.isKinematic = false;
            rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; rb.Sleep();
        }

        void OnCollisionEnter(Collision c)
        {
            if (cool > 0 || clip == null) return;
            float v = c.relativeVelocity.magnitude; if (v < 2.5f) return;
            var cam = Camera.main; if (cam == null) return;
            float dist = Vector3.Distance(cam.transform.position, transform.position); if (dist > 70) return;
            var G = GameManager.I; if (G == null || !G.AudioActive) return;
            cool = 0.12f;
            float vol = Mathf.Clamp01(v / 18f) * Mathf.Clamp01(1 - dist / 70f) * G.SfxVolume;
            var src = gameObject.GetComponent<AudioSource>();
            if (src == null) { src = gameObject.AddComponent<AudioSource>(); src.playOnAwake = false; src.spatialBlend = 0.85f; src.minDistance = 4; src.maxDistance = 80; src.dopplerLevel = 0; }
            src.pitch = pitch * Random.Range(0.85f, 1.15f);
            src.PlayOneShot(clip, vol);
            if (c.rigidbody != null && c.rigidbody.GetComponent<CarController>() is CarController car && car.isPlayer && v > 8) G.Shake(0.15f);
        }
    }
}
