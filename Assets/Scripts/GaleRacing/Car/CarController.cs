using UnityEngine;
using UnityEngine.Rendering;

namespace GaleRacing
{
    public struct CarInput { public float throttle, brake, steer; public bool handbrake, nitro; }

    /// <summary>
    /// 車輛物理：WheelCollider 懸吊與輪胎摩擦、6 速密齒比自動變速箱、引擎扭力曲線、空氣阻力、下壓力、
    /// 防傾桿、手煞車甩尾、氮氣加速、穩定輔助、碰撞火花與音效、胎痕與輪胎煙霧。
    /// </summary>
    public class CarController : MonoBehaviour
    {
        public CarSpec spec; public bool isPlayer; public string driverName; public Color color; public int number;
        public Rigidbody rb; public Material tailMat; public Transform[] flames;
        public Transform[] backfires = new Transform[0]; public Light backfireLight;
        /// <summary>VTEC 高轉凸輪是否開啟（給音效與儀表燈使用）。</summary>
        public bool vtec;
        float vtecOn, vtecOff, lastThr, bfTimer, bfFlash; int bfQueue;
        public WheelCollider[] wc = new WheelCollider[4]; // FL FR RL RR
        public Transform[] wv = new Transform[4];
        public Transform[] calipers = new Transform[4];
        public CarInput input;
        public AIDriver ai;
        public CarAudio audioSynth;
        public float power = 1f;

        // 引擎狀態
        public int gear = 1; public float rpm = 900, shiftT, nitro = 1f, loadVis; public bool nitroOn;
        public float speed, localVz, skid, steerAngle;
        /// <summary>實際煞車力道 0~1（含手煞車），給煞車摩擦音效用。</summary>
        public float brakeLevel;
        public bool offroad, onKerb, frozen, grounded;
        /// <summary>輪胎壓在髮夾彎內側的落葉山坡上（抓地力低、容易打滑）。</summary>
        public bool onLeaves;
        // 賽道進度
        public int idx; public float lat, trackY; public int lap = -1, maxLap = -1;
        public float lapStart, bestLap = -1, finishTime = -1; public bool finished;
        public float wrongT, flipT;

        // 6 速密齒比：每段落差約 18~23%，升檔後轉速落在 5600~6000 rpm（扭力峰 5200 與馬力峰 6800 之間）
        public static readonly float[] GEARS = { 0, 3.10f, 2.38f, 1.90f, 1.55f, 1.27f, 1.04f };
        public static int TopGear => GEARS.Length - 1;
        public const float UPSHIFT_RPM = 7300f, DOWNSHIFT_RPM = 4700f, SHIFT_TIME = 0.15f;
        public const float REV = 3.1f, FINAL = 3.45f;

        ParticleSystem smoke, sparks;
        readonly TrailRenderer[] trails = new TrailRenderer[4];
        readonly float[] wheelSkid = new float[4];
        readonly WheelHit[] hits = new WheelHit[4];
        readonly bool[] hitOk = new bool[4];
        float lastStiff = -1; bool lastHand;
        static Material smokeMat, sparkMat, skidMat;

        public void Init()
        {
            if (smokeMat == null)
            {
                var soft = ProcTex.Soft();
                smokeMat = MatLib.Particle(soft, false); sparkMat = MatLib.Particle(soft, true);
                skidMat = MatLib.Particle(ProcTex.Solid(Color.white), false);
                if (skidMat.HasProperty("_Cull")) skidMat.SetFloat("_Cull", 0);
            }
            smoke = MakePS("Smoke", smokeMat, 400, 0f);
            sparks = MakePS("Sparks", sparkMat, 300, 1.4f);
            audioSynth = gameObject.AddComponent<CarAudio>(); audioSynth.Setup(spec.id);
            // VTEC 切換轉速（有遲滯，避免在臨界點來回跳）
            switch (spec.id) { case "muscle": vtecOn = 5100; break; case "formula": vtecOn = 6100; break; case "gt3": vtecOn = 5900; break; case "gt1": vtecOn = 5400; break; case "gt4": vtecOn = 6000; break; default: vtecOn = 5600; break; }
            vtecOff = vtecOn - 350; // 遲滯：低於開啟轉速 350 rpm 才關閉
            ApplyFriction(1f, false, true);
        }

        ParticleSystem MakePS(string name, Material mat, int max, float gravity)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = true; main.playOnAwake = false; main.maxParticles = max; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = 1.2f; main.startSpeed = 0; main.startSize = 1; main.gravityModifier = gravity;
            var em = ps.emission; em.enabled = false;
            var sol = ps.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1f, gravity > 0 ? AnimationCurve.Linear(0, 1, 1, 0.2f) : AnimationCurve.Linear(0, 0.5f, 1, 2.2f));
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(gravity > 0 ? 1f : 0.55f, 0), new GradientAlphaKey(0, 1) });
            col.color = new ParticleSystem.MinMaxGradient(g);
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            if (gravity > 0) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.05f; r.lengthScale = 1f; }
            ps.Play();
            return ps;
        }

        void ApplyFriction(float mu, bool hand, bool force = false)
        {
            if (!force && Mathf.Abs(mu - lastStiff) < 0.01f && hand == lastHand) return;
            lastStiff = mu; lastHand = hand;
            for (int i = 0; i < 4; i++)
            {
                bool rear = i >= 2;
                var f = new WheelFrictionCurve { extremumSlip = 0.35f, extremumValue = 1f, asymptoteSlip = 0.9f, asymptoteValue = 0.6f, stiffness = 1.6f * spec.grip * mu };
                var s = new WheelFrictionCurve { extremumSlip = 0.2f, extremumValue = 1f, asymptoteSlip = 0.55f, asymptoteValue = 0.78f, stiffness = (rear ? 1.38f : 1.25f) * spec.grip * mu * (rear && hand ? 0.42f : 1f) };
                wc[i].forwardFriction = f; wc[i].sidewaysFriction = s;
            }
        }

        /// <summary>引擎扭力曲線（0~1，峰值在 5200 rpm）。</summary>
        public static float Torque(float r)
        {
            if (r < 1000) return 0.55f; if (r < 5200) return 0.62f + 0.38f * (r - 1000) / 4200f; if (r < 7900) return 1 - 0.32f * (r - 5200) / 2700f; return 0.2f;
        }

        public void PlaceAt(int i, float laneOffset)
        {
            var T = GameManager.I.Track; i = T.Wrap(i);
            // 直接放在路面上（只留 5 cm），並依坡度前後傾斜 → 出車時不會從半空掉下來彈跳
            Vector3 p = T.P(i, laneOffset, 0.05f);
            Quaternion q = Quaternion.LookRotation(new Vector3(T.tan[i].x, T.slope[i], T.tan[i].z).normalized, Vector3.up);
            // 瞬移：先關掉插值，否則下一兩幀畫面會在「舊位置（剛建立時在世界原點）→ 新位置」之間插值，車子像亂跳／消失
            rb.interpolation = RigidbodyInterpolation.None; restoreInterp = 2;
            rb.isKinematic = true; transform.SetPositionAndRotation(p, q); rb.position = p; rb.rotation = q; rb.isKinematic = false;
            Physics.SyncTransforms();
            rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero;
            foreach (var w in wc) { w.motorTorque = 0; w.brakeTorque = 0; }
            idx = i; T.Locate(ref idx, p, true, out lat, out trackY);
            gear = 1; rpm = 900; steerAngle = 0; flipT = 0; wrongT = 0;
            EndAllTrails();
        }
        public void ResetOnTrack()
        {
            int keepLap = lap, keepMax = maxLap;
            PlaceAt(idx + 2, Mathf.Clamp(lat, -3f, 3f)); lap = keepLap; maxLap = keepMax;
            if (ai != null) { ai.stuck = 0; ai.wrong = 0; }
        }
        public float Progress() => lap * GameManager.I.Track.len + idx * GameManager.I.Track.step;

        int restoreInterp;
        void FixedUpdate()
        {
            if (restoreInterp > 0 && --restoreInterp == 0) rb.interpolation = RigidbodyInterpolation.Interpolate; // 瞬移後兩個物理步再恢復插值
            var G = GameManager.I; if (G == null || G.Track == null) return;
            var T = G.Track; float dt = Time.fixedDeltaTime;
            Vector3 vel = rb.linearVelocity; speed = vel.magnitude;
            Vector3 lv = transform.InverseTransformDirection(vel); localVz = lv.z;

            // ---- 賽道定位與圈數 ----
            int prev = idx; T.Locate(ref idx, rb.position, false, out lat, out trackY, (!grounded || onLeaves) ? 160 : 45); // 飛越彎心時跳過的路段可能超過 45 m
            if (prev > T.N * 0.75f && idx < T.N * 0.25f) { lap++; if (lap > maxLap) { maxLap = lap; G.OnLap(this); } }
            else if (prev < T.N * 0.25f && idx > T.N * 0.75f) lap--;
            float al = Mathf.Abs(lat);
            // 切彎區（髮夾彎內側護欄缺口）的草地路肩不算出界：衝向跳坡時不減速
            bool inCut = T.cutSide != null && T.cutSide[idx] != 0 && Mathf.Sign(lat) == T.cutSide[idx];
            offroad = !onLeaves && !inCut && al > TrackData.ROAD_HALF + TrackData.KERB_W; onKerb = !onLeaves && al > TrackData.ROAD_HALF && al <= TrackData.ROAD_HALF + TrackData.KERB_W;

            // ---- 輸入 ----
            float thr = input.throttle, brk = input.brake;
            if (gear == -1) { if (input.throttle > 0 && lv.z > -1f) gear = 1; else { thr = input.brake; brk = input.throttle; } }
            else if (input.brake > 0 && input.throttle == 0 && lv.z < 0.8f) { gear = -1; thr = input.brake; brk = 0; }

            // ---- 轉向（速度越快可轉角越小）----
            float maxSteer = Mathf.Max(5f, spec.steer / (1 + speed / 18f));
            float target = input.steer * maxSteer;
            steerAngle = Mathf.MoveTowards(steerAngle, target, (Mathf.Abs(target) > Mathf.Abs(steerAngle) ? 110f : 160f) * dt);
            steerAngle = Mathf.Clamp(steerAngle, -maxSteer, maxSteer);
            wc[0].steerAngle = wc[1].steerAngle = steerAngle;

            // ---- 引擎與變速箱 ----
            float wheelRpm = (Mathf.Abs(wc[2].rpm) + Mathf.Abs(wc[3].rpm)) * 0.5f;
            float ratio = gear > 0 ? GEARS[gear] : REV;
            float r = wheelRpm * ratio * FINAL;
            if (Mathf.Abs(gear) == 1) { float clutch = 1100 + thr * 3800; if (r < clutch) r = Mathf.Lerp(r, clutch, 0.85f); }
            r = Mathf.Clamp(r, 850, 8000);
            if (frozen) r = 900 + input.throttle * 6200;
            rpm = Mathf.Lerp(rpm, r, 1 - Mathf.Exp(-dt * (frozen ? 5 : 14)));
            if (shiftT > 0) shiftT -= dt;
            if (!frozen && gear > 0 && shiftT <= 0)
            {
                if (rpm > UPSHIFT_RPM && gear < TopGear) { gear++; shiftT = SHIFT_TIME; if (Random.value < 0.6f) bfQueue = Mathf.Max(bfQueue, 1); if (isPlayer) { G.PlaySfx(SfxBank.Shift, 0.6f); G.Rumble(0.15f, 0.35f, 0.08f); } } // 換檔斷油瞬間常會回火一聲
                else if (rpm < DOWNSHIFT_RPM && gear > 1) { gear--; shiftT = 0.1f; } // 密齒比：降檔點拉高，出彎時引擎維持在高轉
            }
            float drive = 0;
            if (!frozen && shiftT <= 0 && thr > 0)
            {
                drive = thr * Torque(rpm) * spec.torque * power * ratio * FINAL * 0.85f / 2f;
                if (rpm >= 7900) drive *= 0.1f;
                if (gear == -1) { drive = -drive; if (lv.z < -13f) drive = 0; }
            }
            loadVis = Mathf.Lerp(loadVis, frozen ? input.throttle : (shiftT > 0 ? 0.1f : thr), 1 - Mathf.Exp(-dt * 10));
            wc[0].motorTorque = wc[1].motorTorque = 0; wc[2].motorTorque = wc[3].motorTorque = drive;

            // ---- 煞車 ----
            float bf = brk * spec.brake, br = brk * spec.brake * 0.55f;
            if (input.handbrake) br = Mathf.Max(br, spec.brake * 1.5f);
            if (frozen || (thr == 0 && brk == 0 && speed < 0.6f)) { bf = br = spec.brake * 0.5f; }
            wc[0].brakeTorque = wc[1].brakeTorque = bf; wc[2].brakeTorque = wc[3].brakeTorque = br;
            // 只有車子在動、真的在煞（不是停住時的駐車煞車）才算
            brakeLevel = (frozen || speed < 0.4f) ? 0f : Mathf.Clamp01(Mathf.Max(brk, input.handbrake ? 0.7f : 0f));

            // ---- 路面摩擦（雪地、草地）----
            ApplyFriction(T.mu * (onLeaves ? 0.9f : offroad ? 0.72f : 1f), input.handbrake && speed > 3); // 落葉山坡：只略滑，不減速

            // ---- 空氣力學 ----
            rb.AddForce(-transform.up * spec.down * speed * speed);
            rb.AddForce(-vel * speed * spec.cd);
            if (offroad) rb.AddForce(-vel * spec.mass * 0.5f);

            // ---- 氮氣 ----
            nitroOn = input.nitro && nitro > 0.01f && gear > 0 && speed > 2 && !frozen;
            if (nitroOn) { rb.AddForce(transform.forward * spec.mass * 6f); nitro = Mathf.Max(0, nitro - dt * 0.3f); }
            else nitro = Mathf.Min(1, nitro + dt * 0.018f);

            // ---- 防傾桿 ----
            AntiRoll(0, 1, spec.mass * 14f); AntiRoll(2, 3, spec.mass * 12f);

            // ---- 輪胎打滑偵測 ----
            grounded = false; skid = 0; bool leaf = false;
            for (int i = 0; i < 4; i++)
            {
                hitOk[i] = wc[i].GetGroundHit(out hits[i]);
                if (!hitOk[i]) { wheelSkid[i] = 0; continue; }
                grounded = true; if (hits[i].collider != null && hits[i].collider.name == "LeafSlope") leaf = true;
                float s = Mathf.Max((Mathf.Abs(hits[i].sidewaysSlip) - 0.16f) * 4f, (Mathf.Abs(hits[i].forwardSlip) - 0.45f) * 2f);
                if (i >= 2 && input.handbrake && speed > 5) s = Mathf.Max(s, 0.85f);
                wheelSkid[i] = speed > 3 ? Mathf.Clamp01(s) : 0; skid = Mathf.Max(skid, wheelSkid[i]);
            }
            if (skid > 0.4f && speed > 15 && !offroad) nitro = Mathf.Min(1, nitro + dt * 0.1f); // 甩尾集氮氣

            // ---- 穩定輔助（類 ESC，手煞車時放寬以便甩尾）----
            if (grounded && speed > 3)
            {
                float assist = input.handbrake ? 0.1f : (ai != null ? 1f : 0.55f);
                float L = spec.a + spec.b;
                float yT = lv.z * Mathf.Tan(steerAngle * Mathf.Deg2Rad) / L;
                Vector3 av = rb.angularVelocity; float yaw = Vector3.Dot(av, transform.up);
                float ny = Mathf.Lerp(yaw, yT, 1 - Mathf.Exp(-dt * 3f * assist));
                rb.angularVelocity = av + transform.up * (ny - yaw);
                // 輕微側滑阻尼
                Vector3 side = transform.right * lv.x;
                rb.AddForce(-side * spec.mass * 0.6f * assist);
            }
            if (!grounded) rb.AddForce(Vector3.down * spec.mass * 4f); // 騰空時增加重力感

            // ---- 翻車 / 掉落自動重置 ----
            if (Vector3.Dot(transform.up, Vector3.up) < 0.3f && speed < 4) flipT += dt; else flipT = 0;
            onLeaves = leaf;
            if (flipT > 2f || rb.position.y < trackY - (onLeaves || !grounded ? 16f : 8f)) ResetOnTrack(); // 從上層路面飛下山坡時高度差較大
        }

        void AntiRoll(int l, int r, float k)
        {
            float tl = 1, tr = 1;
            bool gl = wc[l].GetGroundHit(out var hl), gr = wc[r].GetGroundHit(out var hr);
            if (gl) tl = (-wc[l].transform.InverseTransformPoint(hl.point).y - wc[l].radius) / wc[l].suspensionDistance;
            if (gr) tr = (-wc[r].transform.InverseTransformPoint(hr.point).y - wc[r].radius) / wc[r].suspensionDistance;
            float f = (tl - tr) * k;
            if (gl) rb.AddForceAtPosition(wc[l].transform.up * -f, wc[l].transform.position);
            if (gr) rb.AddForceAtPosition(wc[r].transform.up * f, wc[r].transform.position);
        }

        void Update()
        {
            var G = GameManager.I; if (G == null) return;
            float dt = Time.deltaTime;
            // 車輪視覺
            for (int i = 0; i < 4; i++)
            {
                wc[i].GetWorldPose(out var p, out var q); wv[i].SetPositionAndRotation(p, q);
                if (calipers[i] != null) calipers[i].rotation = transform.rotation * Quaternion.Euler(0, i < 2 ? steerAngle : 0, 0);
            }
            // 煞車燈
            bool braking = input.brake > 0.05f && gear > 0 && localVz > 0.5f;
            bool night = G.CurrentDef != null && G.CurrentDef.th.night;
            MatLib.SetEmission(tailMat, new Color(1f, 0.08f, 0.08f), braking ? 6f : (night ? 2f : 1f));
            // 氮氣火焰
            foreach (var f in flames) { if (f.gameObject.activeSelf != nitroOn) f.gameObject.SetActive(nitroOn); if (nitroOn) { float s = 0.8f + Random.value * 0.6f; f.localScale = new Vector3(s, s, 0.7f + Random.value * 0.9f); } }
            Effects(dt, G);
            VtecAndBackfire(dt, G);
            // 音效參數
            UpdateAudio(G);
        }

        /// <summary>
        /// VTEC：轉速超過門檻 → 凸輪切換（音色變尖、儀表燈亮、手把輕震）。
        /// 回火：高轉時猛然收油 → 連續 2~5 發；收油滑行中高轉 → 零星爆裂；換檔 → 單發。
        /// 每發同時觸發：火焰閃現、橘光、火花、煙、爆音（和音訊執行緒同步）。
        /// </summary>
        void VtecAndBackfire(float dt, GameManager G)
        {
            if (frozen && G.State != RaceState.Countdown) { vtec = false; return; }
            bool was = vtec;
            vtec = vtec ? rpm > vtecOff : rpm > vtecOn && input.throttle > 0.3f;
            if (vtec && !was && isPlayer) G.Rumble(0.05f, 0.4f, 0.1f);

            float thr = input.throttle;
            if (lastThr > 0.6f && thr < 0.15f && rpm > 4600) bfQueue = Mathf.Max(bfQueue, Random.Range(2, 6));
            else if (thr < 0.1f && rpm > 5200 && Random.value < dt * 2.5f) bfQueue = Mathf.Max(bfQueue, 1);
            lastThr = thr;

            if (bfQueue > 0) { bfTimer -= dt; if (bfTimer <= 0) { Backfire(G); bfQueue--; bfTimer = Random.Range(0.05f, 0.16f); } }
            else bfTimer = Random.Range(0.02f, 0.06f);

            // 火焰與閃光淡出
            if (bfFlash > 0)
            {
                bfFlash -= dt; float k = Mathf.Clamp01(bfFlash / 0.08f);
                foreach (var b in backfires) { float s = (0.6f + Random.value * 0.7f) * k + 0.2f; b.localScale = new Vector3(s, s, (0.6f + Random.value * 1.1f) * k + 0.2f); }
                if (backfireLight != null) backfireLight.intensity = 9f * k;
                if (bfFlash <= 0) { foreach (var b in backfires) b.gameObject.SetActive(false); if (backfireLight != null) backfireLight.enabled = false; }
            }
        }

        void Backfire(GameManager G)
        {
            float str = Random.Range(0.55f, 1f);
            if (audioSynth != null) audioSynth.Pop(str);   // 回火「放炮」爆音：主爆＋一串小爆裂，和火焰同步
            bool near = Camera.main != null && (Camera.main.transform.position - transform.position).sqrMagnitude < 120 * 120;
            if (!near) return;
            bfFlash = 0.06f + 0.05f * str;
            foreach (var b in backfires) { b.gameObject.SetActive(true); b.localRotation = Quaternion.Euler(Random.Range(-6f, 6f), Random.Range(-6f, 6f), Random.Range(0, 360f)); }
            if (backfireLight != null) { backfireLight.enabled = true; backfireLight.intensity = 9f; }
            // 火花＋一小團煙
            foreach (var b in backfires)
            {
                Vector3 p = b.position, back = -transform.forward;
                for (int i = 0; i < 6; i++)
                {
                    var ep = new ParticleSystem.EmitParams { position = p, velocity = rb.linearVelocity + back * Random.Range(5f, 11f) + Random.insideUnitSphere * 2.5f + Vector3.up * Random.Range(0f, 2f), startSize = 0.07f, startLifetime = Random.Range(0.15f, 0.35f), startColor = new Color(1f, 0.6f + Random.value * 0.3f, 0.2f) };
                    sparks.Emit(ep, 1);
                }
                var sp = new ParticleSystem.EmitParams { position = p + back * 0.4f, velocity = rb.linearVelocity * 0.6f + back * 1.5f + Vector3.up * 0.4f, startSize = 0.6f, startLifetime = 0.6f, startColor = new Color(0.35f, 0.33f, 0.32f, 0.6f) };
                smoke.Emit(sp, 1);
            }
            if (isPlayer) G.Rumble(0.28f * str, 0.12f, 0.07f);
        }

        void Effects(float dt, GameManager G)
        {
            var th = G.CurrentDef.th;
            bool near = Camera.main != null && (Camera.main.transform.position - transform.position).sqrMagnitude < 170 * 170;
            for (int i = 0; i < 4; i++)
            {
                bool rear = i >= 2;
                bool doSkid = hitOk[i] && wheelSkid[i] > 0.35f && !offroad && (rear || wheelSkid[i] > 0.6f);
                if (doSkid)
                {
                    Vector3 p = hits[i].point + hits[i].normal * 0.03f;
                    if (trails[i] == null) trails[i] = NewTrail(p, wc[i].radius > 0.35f ? 0.34f : 0.26f);
                    else trails[i].transform.position = p;
                    if (near && Random.value < wheelSkid[i] * dt * 40)
                    {
                        var ep = new ParticleSystem.EmitParams { position = p + Vector3.up * 0.3f, velocity = -rb.linearVelocity * 0.08f + new Vector3(Random.Range(-1f, 1f), 0.8f + Random.value, Random.Range(-1f, 1f)), startSize = 0.9f + Random.value * 0.6f, startLifetime = 1.0f + Random.value * 0.8f, startColor = th.smoke };
                        smoke.Emit(ep, 1);
                    }
                }
                else EndTrail(i);
                if ((offroad || onLeaves) && hitOk[i] && rear && speed > 6 && near && Random.value < dt * (onLeaves ? 45 : 30))
                {
                    var ep = new ParticleSystem.EmitParams { position = hits[i].point + Vector3.up * 0.3f, velocity = -rb.linearVelocity * 0.15f + Vector3.up * 1.5f, startSize = onLeaves ? 0.55f : 1f, startLifetime = 1f, startColor = onLeaves ? new Color(0.85f, 0.45f + Random.value * 0.2f, 0.15f, 0.9f) : th.dust }; // 落葉被捲起
                    smoke.Emit(ep, 1);
                }
            }
            if (nitroOn && near && Random.value < dt * 20)
            {
                var ep = new ParticleSystem.EmitParams { position = transform.TransformPoint(0, 0.5f, -2.6f), velocity = -rb.linearVelocity * 0.2f + Vector3.up * 0.3f, startSize = 0.5f, startLifetime = 0.5f, startColor = new Color(0.6f, 0.75f, 1f) };
                smoke.Emit(ep, 1);
            }
        }

        TrailRenderer NewTrail(Vector3 p, float width)
        {
            var go = new GameObject("SkidMark"); go.transform.position = p; go.transform.rotation = Quaternion.Euler(90, 0, 0);
            var tr = go.AddComponent<TrailRenderer>();
            tr.time = 14f; tr.minVertexDistance = 0.25f; tr.widthMultiplier = width; tr.alignment = LineAlignment.TransformZ;
            tr.sharedMaterial = skidMat; tr.shadowCastingMode = ShadowCastingMode.Off; tr.receiveShadows = false; tr.numCapVertices = 0;
            var th = GameManager.I.CurrentDef.th; tr.startColor = tr.endColor = new Color(th.skid.r, th.skid.g, th.skid.b, 0.6f);
            return tr;
        }
        void EndTrail(int i) { if (trails[i] == null) return; trails[i].emitting = false; Destroy(trails[i].gameObject, trails[i].time); trails[i] = null; }
        void EndAllTrails() { for (int i = 0; i < 4; i++) EndTrail(i); }

        void UpdateAudio(GameManager G)
        {
            if (audioSynth == null) return;
            audioSynth.rpm = rpm; audioSynth.load = loadVis; audioSynth.skid = skid * (offroad ? 0.25f : 1f) * Mathf.Clamp01(speed / 6f);
            audioSynth.wind = Mathf.Pow(Mathf.Clamp01(speed / 80f), 2); audioSynth.nitro = nitroOn ? 1 : 0;
            audioSynth.rumble = offroad ? Mathf.Clamp01(speed / 25f) : (onKerb ? Mathf.Clamp01(speed / 20f) * 0.6f : 0);
            audioSynth.limiter = rpm > 7750 ? 1 : 0;
            audioSynth.vtec = vtec ? 1 : 0;
            audioSynth.brake = brakeLevel * (grounded ? 1f : 0f); audioSynth.brakeSpeed = speed;
            float v = G.SfxVolume * (G.AudioActive ? 1 : 0);
            if (!isPlayer && Camera.main != null)
            {
                Vector3 d = transform.position - Camera.main.transform.position; float dist = d.magnitude;
                v *= 0.75f * Mathf.Pow(Mathf.Clamp01(1 - dist / 130f), 2);
                audioSynth.pan = Mathf.Clamp(Vector3.Dot(d / Mathf.Max(dist, 1), Camera.main.transform.right), -1, 1) * 0.8f;
                audioSynth.skid *= 0.6f; audioSynth.wind = 0;
            }
            else if (isPlayer && G.State == RaceState.Menu) v *= 0.35f;
            audioSynth.volume = v;
        }

        void OnCollisionEnter(Collision c)
        {
            float imp = c.impulse.magnitude / spec.mass;
            if (imp < 1.5f || c.contactCount == 0) return;
            // 選單／車庫展示中不發出撞擊聲、火花、震動（落地沉降時不該有任何「砰」聲）
            var GM = GameManager.I; if (GM == null || GM.State == RaceState.Menu || frozen && GM.State != RaceState.Countdown) return;
            var cp = c.GetContact(0);
            var ep = new ParticleSystem.EmitParams();
            int n = Mathf.Min(40, (int)(imp * 3));
            for (int k = 0; k < n; k++)
            {
                ep.position = cp.point + Vector3.up * 0.2f; ep.velocity = (cp.normal * Random.Range(2f, 6f) + Random.insideUnitSphere * 5f + Vector3.up * 3f);
                ep.startSize = 0.12f; ep.startLifetime = 0.3f + Random.value * 0.4f; ep.startColor = new Color(1f, 0.7f, 0.3f);
                sparks.Emit(ep, 1);
            }
            var G = GameManager.I;
            bool otherPlayer = c.rigidbody != null && c.rigidbody.GetComponent<CarController>() is CarController oc && oc.isPlayer;
            if (isPlayer || otherPlayer) { G.PlaySfx(SfxBank.Crash, Mathf.Clamp(imp / 12f, 0.2f, 1f)); G.Shake(Mathf.Clamp01(imp / 12f)); }
            else if (Camera.main != null && (transform.position - Camera.main.transform.position).sqrMagnitude < 60 * 60) G.PlaySfx(SfxBank.Crash, Mathf.Clamp(imp / 30f, 0.05f, 0.4f));
        }
        void OnCollisionStay(Collision c)
        {
            if (speed < 8 || c.contactCount == 0 || c.rigidbody != null || Random.value > Time.fixedDeltaTime * 30) return;
            var cp = c.GetContact(0);
            for (int k = 0; k < 3; k++)
            {
                var ep = new ParticleSystem.EmitParams { position = cp.point + Vector3.up * 0.2f, velocity = -rb.linearVelocity * 0.3f + Random.insideUnitSphere * 3f + Vector3.up * 2f, startSize = 0.1f, startLifetime = 0.35f, startColor = new Color(1f, 0.75f, 0.3f) };
                sparks.Emit(ep, 1);
            }
        }

        void OnDestroy() { for (int i = 0; i < 4; i++) if (trails[i] != null) Destroy(trails[i].gameObject); }
    }
}
