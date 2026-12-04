using UnityEngine;

namespace GaleRacing
{
    /// <summary>
    /// 即時合成汽車音效（OnAudioFilterRead），不需要任何音檔：
    /// ・引擎：模擬「汽缸點火脈衝 → 排氣管／進氣共鳴（兩組帶通共振濾波）→ 飽和 → 低通」，
    ///   每款車有自己的汽缸數與共鳴頻率（肌肉車 V8 低沉不規則、GT 渦輪 V6、方程式 V10 高亢尖嘯），
    ///   收油時會有排氣回火爆音，斷油（紅線）時直接切斷點火。
    /// ・GT 渦輪：增壓哨音 + 收油洩壓閥「噗嘶」聲。
    /// ・輪胎：窄頻共振的尖叫聲 + 寬頻摩擦聲；另有風切聲、氮氣噴射聲、路緣／草地震動聲。
    /// </summary>
    public class CarAudio : MonoBehaviour
    {
        public volatile float rpm = 900, load, volume, skid, wind, nitro, rumble, pan, limiter;
        float sr; float t1, t2, w1, n1, r1;
        float cR = 900, cL, cV, cS, cW, cN, cRu, cP; uint seed;
        AudioSource src;
        static AudioClip dummy;

        // ---- 引擎特性（依車款設定）----
        int cyl = 6; float exhHz = 140, intHz = 900, uneven = 0.12f, lpMax = 5000, toneMix = 0.3f, subMix = 0.25f; bool turbo;
        float[] cylVar = new float[12];
        public void Setup(string id)
        {
            switch (id)
            {
                case "muscle": cyl = 8; exhHz = 85; intHz = 480; uneven = 0.38f; lpMax = 3400; toneMix = 0.38f; subMix = 0.45f; turbo = false; break; // 十字曲軸 V8：低沉、轟隆不規則
                case "gt3": cyl = 8; exhHz = 115; intHz = 720; uneven = 0.1f; lpMax = 6800; toneMix = 0.32f; subMix = 0.2f; turbo = false; break;   // 平面曲軸高轉 V8：尖銳有力
                case "gt1": cyl = 8; exhHz = 95; intHz = 620; uneven = 0.25f; lpMax = 5400; toneMix = 0.3f; subMix = 0.3f; turbo = true; break;     // 雙渦輪 V8：低沉＋渦輪哨音
                case "gt4": cyl = 6; exhHz = 170; intHz = 1100; uneven = 0.08f; lpMax = 7200; toneMix = 0.28f; subMix = 0.15f; turbo = false; break; // 水平對臥六缸：清亮
                case "formula": cyl = 10; exhHz = 330; intHz = 1900; uneven = 0.05f; lpMax = 9500; toneMix = 0.22f; subMix = 0.08f; turbo = false; break; // 高轉 V10：尖嘯
                default: cyl = 6; exhHz = 150; intHz = 950; uneven = 0.12f; lpMax = 5200; toneMix = 0.3f; subMix = 0.22f; turbo = true; break; // 渦輪 V6
            }
            var r = new System.Random(id.GetHashCode());
            for (int i = 0; i < cylVar.Length; i++) cylVar[i] = 1f - uneven + (float)r.NextDouble() * uneven * 2f;
            if (WebMode) BuildWeb(id);
        }

        // 狀態變數濾波器（Chamberlin SVF），用帶通輸出做共鳴
        struct SVF { public float low, band; public float Band(float x, float f, float q) { low += f * band; float hi = x - low - q * band; band += f * hi; return band; } }
        SVF exh, intk, exh2, squeal, bov;
        // VTEC（高轉凸輪切換）與回火（由 CarController 在主執行緒觸發，讓聲音和火焰同步）
        public volatile float vtec; volatile int popSeq; volatile float popStrength;
        /// <summary>觸發一次排氣回火爆音（strength 0~1）。</summary>
        public void Pop(float strength)
        {
            if (WebMode && bank != null && !rendering) { if (sPop != null && bank.pops.Length > 0) sPop.PlayOneShot(bank.pops[Random.Range(0, bank.pops.Length)], Mathf.Clamp01(volume) * (0.5f + 0.5f * strength)); return; }
            popStrength = Mathf.Clamp01(strength); popSeq++;
        }
        float vt, vtLastT, vtKick, popEnv, crackEnv, popPh, popGain, popLp, crackleT; int lastPopSeq, crackleN; SVF vtHiss;
        // 煞車：碟盤與來令片摩擦（brake = 煞車力道 0~1、brakeSpeed = 車速 m/s，由 CarController 每幀設定）
        public volatile float brake, brakeSpeed;
        float cB, cBS, sqPh, grLp; SVF padBand, padBand2;
        double crank, fire; int fireIdx; float pulseAmp, pulseT, engEnv = 0.05f, sqEnv = 0.05f, elp1, elp2, sub, boost, bovT, lastLoad;
        static float SvfF(float fc, float sr) => 2f * Mathf.Sin(Mathf.PI * Mathf.Min(fc, sr / 7f) / sr);

        public static AudioClip Dummy
        {
            get
            {
                if (dummy == null) { int sr = AudioSettings.outputSampleRate; dummy = AudioClip.Create("silence", sr, 1, sr, false); dummy.SetData(new float[sr], 0); }
                return dummy;
            }
        }

        void Awake()
        {
            sr = AudioSettings.outputSampleRate; seed = (uint)Random.Range(1, int.MaxValue);
            if (WebMode) return;   // 網頁版：車上不掛 AudioSource（否則會和 OnAudioFilterRead 衝突），聲音全由子物件 WebAudio 播放
            src = GetComponent<AudioSource>(); if (src == null) src = gameObject.AddComponent<AudioSource>();
            src.clip = Dummy; src.loop = true; src.playOnAwake = false; src.spatialBlend = 0; src.volume = 1; src.priority = 64;
            if (!WebMode) src.Play();
        }

        // ===================== 網頁版（WebGL）=====================
        // 瀏覽器不支援 OnAudioFilterRead（即時合成），所以在車子建立時用同一套合成器「預先算好」循環音檔：
        // 引擎 7 個轉速 × 2 種油門，播放時兩組音源交錯（偶數／奇數轉速點）並調整音高，換轉速區間時不會爆音；
        // 胎噪、風切、路緣震動、氮氣、煞車各一個循環音檔；回火為 3 個單發音檔。同一款車只算一次（快取）。
        public static bool WebMode => Application.platform == RuntimePlatform.WebGLPlayer;
        class Bank { public AudioClip[,] eng; public AudioClip skid, wind, rumble, nitro, brake; public AudioClip[] pops; }
        static readonly System.Collections.Generic.Dictionary<string, Bank> banks = new System.Collections.Generic.Dictionary<string, Bank>();
        static readonly float[] RPMS = { 900, 2000, 3200, 4400, 5600, 6800, 7900 };
        static readonly float[] LOADS = { 0.1f, 1f };
        Bank bank; bool rendering; float engMul = 1f;
        AudioSource[] engSrc; int[] engIdx; AudioSource sSkid, sWind, sRumble, sNitro, sBrake, sPop;

        void ResetSynth()
        {
            rpm = 900; load = 0; skid = wind = nitro = rumble = limiter = vtec = brake = brakeSpeed = 0; volume = 1; pan = 0;
            cR = 900; cL = cS = cW = cN = cRu = cP = cB = cBS = 0; cV = 1; popEnv = crackEnv = 0; crackleN = 0;
            vtKick = 0; vt = 0; vtLastT = 0; bovT = 0; boost = 0; lastLoad = 0; lastPopSeq = popSeq; engMul = 1f;
        }
        AudioClip RenderLoop(string name, float seconds, System.Action set)
        {
            ResetSynth(); set();
            cR = rpm; cL = load; cS = skid; cW = wind; cN = nitro; cRu = rumble; cB = brake; cBS = brakeSpeed; vt = vtec; vtLastT = vtec;
            int r = (int)sr; OnAudioFilterRead(new float[r / 4], 1);                // 先暖機，讓濾波器與自動增益穩定
            int n = (int)(r * seconds), fade = r / 25; var buf = new float[n + fade]; OnAudioFilterRead(buf, 1);
            for (int i = 0; i < fade; i++) { float t = (float)i / fade; buf[i] = buf[i] * t + buf[n + i] * (1 - t); } // 首尾交叉淡化 → 無縫循環
            var data = new float[n]; System.Array.Copy(buf, data, n);
            var c = AudioClip.Create(name, n, 1, r, false); c.SetData(data, 0); return c;
        }
        AudioClip RenderPop(string name, float strength)
        {
            ResetSynth(); engMul = 0; int r = (int)sr; OnAudioFilterRead(new float[r / 20], 1);
            popStrength = strength; popSeq++;
            int n = (int)(r * 0.45f); var buf = new float[n]; OnAudioFilterRead(buf, 1);
            var c = AudioClip.Create(name, n, 1, r, false); c.SetData(buf, 0); return c;
        }
        GameObject webHost;
        void BuildWeb(string id)
        {
            if (!banks.TryGetValue(id, out bank))
            {
                rendering = true;
                var b = new Bank { eng = new AudioClip[RPMS.Length, LOADS.Length], pops = new AudioClip[3] };
                for (int i = 0; i < RPMS.Length; i++)
                    for (int L = 0; L < LOADS.Length; L++)
                    { float rr = RPMS[i], ll = LOADS[L]; b.eng[i, L] = RenderLoop($"{id}_eng{i}_{L}", 0.5f, () => { rpm = rr; load = ll; vtec = (rr >= 5600 && ll > 0.5f) ? 1 : 0; }); }
                b.skid = RenderLoop(id + "_skid", 1f, () => { engMul = 0; skid = 1; });
                b.wind = RenderLoop(id + "_wind", 1f, () => { engMul = 0; wind = 1; });
                b.rumble = RenderLoop(id + "_rumble", 1f, () => { engMul = 0; rumble = 1; });
                b.nitro = RenderLoop(id + "_nitro", 1f, () => { engMul = 0; nitro = 1; });
                b.brake = RenderLoop(id + "_brake", 1f, () => { engMul = 0; brake = 1; brakeSpeed = 20; });
                for (int p = 0; p < b.pops.Length; p++) b.pops[p] = RenderPop($"{id}_pop{p}", 0.6f + 0.2f * p);
                banks[id] = bank = b; rendering = false;
                ResetSynth(); volume = 0;
            }
            // 有 OnAudioFilterRead 的物件只能掛一個 AudioSource → 網頁版的音源放到子物件上
            if (webHost != null) Destroy(webHost);   // 換車重新設定時，舊的音源整組丟掉
            webHost = new GameObject("WebAudio"); webHost.transform.SetParent(transform, false);
            AudioSource New(AudioClip c, bool loop)
            {
                var s = webHost.AddComponent<AudioSource>(); s.playOnAwake = false; s.loop = loop; s.spatialBlend = 0; s.volume = 0; s.dopplerLevel = 0;
                if (c != null) { s.clip = c; s.Play(); }
                return s;
            }
            engSrc = new AudioSource[4]; engIdx = new[] { -1, -1, -1, -1 };
            for (int i = 0; i < 4; i++) engSrc[i] = New(null, true);
            sSkid = New(bank.skid, true); sWind = New(bank.wind, true); sRumble = New(bank.rumble, true); sNitro = New(bank.nitro, true); sBrake = New(bank.brake, true); sPop = New(null, false);
        }

        void Update()
        {
            if (!WebMode || bank == null || engSrc == null) return;
            float v = Mathf.Clamp01(volume), r = rpm;
            int i = 0; while (i < RPMS.Length - 2 && r > RPMS[i + 1]) i++;
            float w = Mathf.Clamp01((r - RPMS[i]) / (RPMS[i + 1] - RPMS[i])), lw = Mathf.InverseLerp(LOADS[0], LOADS[1], load);
            WebEng(i, 1f - w, lw, v, r); WebEng(i + 1, w, lw, v, r);
            float spN = Mathf.Clamp01(brakeSpeed / 30f);
            sSkid.volume = skid * v; sWind.volume = wind * v; sRumble.volume = rumble * v; sNitro.volume = nitro * v;
            sBrake.volume = brake * v * (0.3f + 0.7f * spN); sBrake.pitch = 0.8f + 0.4f * spN;
            foreach (var s in new[] { sSkid, sWind, sRumble, sNitro, sBrake, sPop }) s.panStereo = pan;
        }
        /// <summary>引擎轉速點 idx 用固定的音源槽（偶數點／奇數點各一組），換區間時被換掉的那組音量剛好是 0，不會爆音。</summary>
        void WebEng(int idx, float rw, float lw, float v, float r)
        {
            int slot = idx % 2;
            for (int L = 0; L < 2; L++)
            {
                int k = slot * 2 + L; var s = engSrc[k];
                if (engIdx[k] != idx) { s.clip = bank.eng[idx, L]; s.Play(); engIdx[k] = idx; }
                s.volume = v * rw * (L == 0 ? 1f - lw : lw);
                s.pitch = Mathf.Clamp(r / RPMS[idx], 0.5f, 2f);
                s.panStereo = pan;
            }
        }

        float Noise() { seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5; return seed / 2147483648f - 1f; }
        static float Frac(double x) => (float)(x - System.Math.Floor(x));
        static float A(float fc, float sr) => 1f - Mathf.Exp(-2f * Mathf.PI * fc / sr);

        void OnAudioFilterRead(float[] data, int ch)
        {
            if (sr <= 0) return;
            float tR = rpm, tL = load, tV = volume, tS = skid, tW = wind, tN = nitro, tRu = rumble, tP = pan; bool tLim = limiter > 0.5f;
            int frames = data.Length / ch; float k = 1f - Mathf.Exp(-1f / (sr * 0.03f)), dt = 1f / sr;
            float rpmN = Mathf.Clamp01((cR - 800f) / 7200f);
            // 共鳴頻率隨轉速微升、進氣共鳴隨油門打開
            float fExh = SvfF(exhHz * (1f + 0.35f * rpmN), sr), fExh2 = SvfF(exhHz * 2.7f * (1f + 0.3f * rpmN), sr);
            float fInt = SvfF(intHz * (0.75f + 0.6f * cL + 0.25f * rpmN) * (1f + 0.55f * vt), sr);   // VTEC：進氣共鳴往上拉
            float aLp = A(Mathf.Clamp(600 + (lpMax - 600) * (0.25f + 0.75f * cL) * (0.45f + 0.55f * rpmN) * (1f + 0.9f * vt), 200, 12000), sr);
            float aHi = A(2700, sr), aLo = A(1500, sr), aW = A(250 + Mathf.Sqrt(tW) * 900, sr), aN = A(500, sr), aRu = A(140, sr);
            // 注意：這裡在音訊執行緒，不能用 Time.time 等 Unity API，改用自己累計的音訊時間
            audioTime += frames / (double)sr; if (audioTime > 10000) audioTime -= 10000;
            float sqF = SvfF(820f + 260f * Mathf.Sin((float)audioTime * 0.9f), sr);
            float envA = A(4f, sr), envE = A(1.5f, sr), kVt = 1f - Mathf.Exp(-1f / (sr * 0.035f)), fHiss = SvfF(1900f, sr);
            float tVt = vtec;
            if (tVt > 0.5f && vtLastT < 0.5f) vtKick = 1f;                 // 凸輪切換瞬間：進氣「嘶吼」一下
            vtLastT = tVt;
            int ps = popSeq;
            if (ps != lastPopSeq)
            {
                lastPopSeq = ps; popGain = 0.4f + 0.6f * popStrength; popEnv = 1f; crackEnv = 1f; popPh = 0;
                crackleN = 2 + (int)(Random01() * 4f); crackleT = 0.012f + Random01() * 0.03f;   // 主爆後接 2~5 下小爆裂
            }
            float tB = brake, tBS = brakeSpeed;
            float spN = Mathf.Clamp01(cBS / 30f);
            float fPad = SvfF(1700f + 2600f * spN, sr), fPad2 = SvfF(5200f + 1800f * spN, sr), aGr = A(110f, sr);
            for (int i = 0; i < frames; i++)
            {
                cR += (tR - cR) * k * 2; cL += (tL - cL) * k; cV += (tV - cV) * k; cS += (tS - cS) * k; cW += (tW - cW) * k; cN += (tN - cN) * k; cRu += (tRu - cRu) * k; cP += (tP - cP) * k;
                float n = Noise();

                // ---- 點火脈衝（四行程：每轉點火 cyl/2 次）----
                double rotHz = cR / 60.0;
                crank += rotHz / sr; if (crank >= 1) crank -= 1;
                fire += rotHz * cyl * 0.5 / sr;
                if (fire >= 1)
                {
                    fire -= 1; fireIdx = (fireIdx + 1) % cyl;
                    bool cut = tLim && (fireIdx % 2 == 0);                     // 斷油：一半汽缸不點火 → 「噠噠噠」限轉聲
                    pulseAmp = cut ? 0.05f : cylVar[fireIdx] * (0.3f + 0.7f * cL);
                    pulseT = 0;
                }
                pulseT += dt;
                float firingHz = (float)(rotHz * cyl * 0.5);
                float exc = pulseAmp * Mathf.Exp(-pulseT * firingHz * 4.5f) * (1f + n * (0.15f + 0.35f * cL));
                vt += (tVt - vt) * kVt;
                cB += (tB - cB) * k; cBS += (tBS - cBS) * k;
                if (crackleN > 0) { crackleT -= dt; if (crackleT <= 0) { crackleN--; crackleT = 0.015f + Random01() * 0.035f; crackEnv = Mathf.Max(crackEnv, 0.4f + 0.45f * Random01()); popEnv = Mathf.Max(popEnv, 0.3f); } }
                if (crackEnv > 0.001f) exc += crackEnv * n * 2.5f * popGain;   // 回火的爆裂聲也經過排氣共鳴，帶出管子的「砰」

                // ---- 排氣／進氣共鳴 ----
                float e1 = exh.Band(exc, fExh, 0.32f);
                float e2 = exh2.Band(exc, fExh2, 0.45f);
                float e3 = intk.Band(exc, fInt, 0.6f);
                float tone = Mathf.Sin((float)(fire * 2 * Mathf.PI)) * toneMix * (0.4f + 0.6f * cL);   // 點火基頻，讓音高清楚
                sub += 0.002f * (Mathf.Sin((float)(crank * 2 * Mathf.PI)) - sub);                         // 曲軸低頻轟鳴
                float x = e1 * 1.0f + e2 * 0.45f + e3 * (0.15f + 0.45f * cL + 0.65f * vt) + tone + sub * subMix * 1.5f;
                // VTEC：高轉凸輪打開後多出 2、3 次諧波，聲音變得尖銳、嘶吼
                if (vt > 0.01f) { float fp = (float)(fire * 2 * Mathf.PI); x += (Mathf.Sin(fp * 2f) * 0.22f + Mathf.Sin(fp * 3f) * 0.1f) * vt * (0.4f + 0.6f * cL); }

                // 飽和（油門越深越「破」）→ 二階低通
                float drive = 1.2f + cL * 2.2f + vt * 1.3f; x *= drive; x = x / (1 + Mathf.Abs(x));
                elp1 += aLp * (x - elp1); elp2 += aLp * (elp1 - elp2);
                // 自動增益：讓不同車款、轉速的音量一致，再依油門決定響度
                engEnv += envE * (Mathf.Abs(elp2) - engEnv);
                float eng = elp2 / Mathf.Max(0.03f, engEnv) * (0.11f + 0.13f * cL + 0.04f * rpmN) * (1f + 0.3f * vt);
                if (vtKick > 0.002f) { eng += vtHiss.Band(n, fHiss, 0.5f) * vtKick * 0.3f; vtKick *= 0.9994f; }

                // ---- 排氣回火：低頻「砰」+ 高頻爆裂 ----
                float popSig = 0;
                if (popEnv > 0.002f || crackEnv > 0.002f)
                {
                    popPh += (55f + 95f * popEnv) * dt; if (popPh > 1) popPh -= 1;   // 下滑的低頻「砰」
                    popLp += 0.25f * (n - popLp); float hpN = n - popLp;              // 高通雜訊：清脆的「啪」
                    popSig = (Mathf.Sin(popPh * 2 * Mathf.PI) * 0.85f * popEnv + hpN * crackEnv * 1.1f) * popGain;
                    popEnv *= 0.9988f; crackEnv *= 0.9935f;
                }

                // ---- 渦輪：增壓哨音 + 洩壓閥 ----
                float turboS = 0;
                if (turbo)
                {
                    boost += (cL * rpmN - boost) * (cL > boost ? 0.00004f : 0.0002f);
                    if (lastLoad > 0.6f && cL < 0.25f && boost > 0.35f && bovT <= 0) bovT = 0.45f * boost;
                    lastLoad = cL;
                    float whistle;
                    tPh += (1800f + 4200f * boost) * dt; if (tPh > 1) tPh -= 1;
                    whistle = Mathf.Sin(tPh * 2 * Mathf.PI) * boost * boost * 0.022f;
                    float b = 0; if (bovT > 0) { bovT -= dt; b = bov.Band(n, SvfF(2600f, sr), 0.7f) * Mathf.Clamp01(bovT * 4f) * 0.32f; }
                    turboS = whistle + b;
                }

                // ---- 輪胎：尖叫（窄頻共振）+ 摩擦（寬頻）----
                float sq = squeal.Band(n, sqF, 0.06f);
                sqEnv += envA * (Mathf.Abs(sq) - sqEnv);
                t1 += aHi * (n - t1); t2 += aLo * (n - t2);
                float screech = (sq / Mathf.Max(0.02f, sqEnv) * 0.16f + (t1 - t2) * 0.9f) * cS;

                w1 += aW * (n - w1); float wnd = w1 * cW * 1.4f;
                n1 += aN * (n - n1); float nit = (n - n1) * cN * 0.2f + w1 * cN * 0.6f;
                r1 += aRu * (n - r1); float rum = r1 * cRu * 2.5f;
                // ---- 煞車：來令片摩擦（帶通雜訊，車速越快越亮）＋低速輕煞的尖鳴＋低速重煞的低頻摩擦 ----
                float brk = 0;
                if (cB > 0.01f && cBS > 0.3f)
                {
                    float pad = padBand.Band(n, fPad, 0.9f) * 0.75f + padBand2.Band(n, fPad2, 1.2f) * 0.35f;
                    brk = pad * cB * (0.3f + 0.7f * spN) * 0.6f;
                    float lowSp = Mathf.Clamp01(1f - cBS / 12f);
                    float sqAmt = lowSp * Mathf.Clamp01(cB * 3f) * Mathf.Clamp01((0.75f - cB) * 3f);   // 輕踩、低速才會「嘰」
                    if (sqAmt > 0.001f) { sqPh += (3150f + 35f * Mathf.Sin((float)audioTime * 37f)) * dt; if (sqPh > 1) sqPh -= 1; brk += Mathf.Sin(sqPh * 2 * Mathf.PI) * sqAmt * 0.035f; }
                    grLp += aGr * (n - grLp);
                    brk += grLp * cB * cB * Mathf.Clamp01(1f - cBS / 6f) * 1.4f;                       // 快停下時的低頻摩擦聲
                }
                float s = ((eng + turboS) * engMul + popSig + screech + wnd + nit + rum + brk) * cV;
                s = s * 1.1f / (1f + Mathf.Abs(s * 0.6f));
                if (ch >= 2)
                {
                    data[i * ch] = s * (1 - Mathf.Max(0, cP)); data[i * ch + 1] = s * (1 + Mathf.Min(0, cP));
                    for (int c = 2; c < ch; c++) data[i * ch + c] = 0;
                }
                else data[i] = s;
            }
            // 防止濾波器狀態因異常數值失控
            if (float.IsNaN(elp2) || float.IsInfinity(elp2)) { exh = default; exh2 = default; intk = default; squeal = default; bov = default; elp1 = elp2 = 0; engEnv = 0.05f; sqEnv = 0.05f; }
        }
        float tPh; double audioTime;
        float Random01() => (Noise() + 1f) * 0.5f;
    }

    /// <summary>程序化生成的短音效（撞擊、倒數、換檔、喇叭）。</summary>
    public static class SfxBank
    {
        static AudioClip _crash, _beepLo, _beepHi, _shift, _horn;
        static int SR => AudioSettings.outputSampleRate;
        static AudioClip Make(string name, float sec, System.Func<float, float> fn, bool loop = false)
        {
            int n = (int)(SR * sec); var d = new float[n]; for (int i = 0; i < n; i++) d[i] = fn((float)i / SR);
            var c = AudioClip.Create(name, n, 1, SR, false); c.SetData(d, 0); return c;
        }
        static System.Random R = new System.Random(7);
        static float N() => (float)R.NextDouble() * 2 - 1;

        public static AudioClip Crash
        {
            get
            {
                if (_crash == null) { float lp = 0, ph = 0; _crash = Make("crash", 0.6f, t => { lp += 0.25f * (N() - lp); ph += (35 + 55 * Mathf.Exp(-t / 0.08f)) / SR; float ring = Mathf.Sign(Mathf.Sin(t * 2 * Mathf.PI * 1730)) * 0.15f * Mathf.Exp(-t / 0.08f); return Mathf.Clamp((lp * 2.2f * Mathf.Exp(-t / 0.12f) + Mathf.Sin(ph * 2 * Mathf.PI) * 0.9f * Mathf.Exp(-t / 0.1f) + ring), -1, 1); }); }
                return _crash;
            }
        }
        public static AudioClip BeepLo { get { if (_beepLo == null) _beepLo = Make("beep1", 0.3f, t => (Mathf.Sin(t * 2 * Mathf.PI * 440) > 0 ? 0.35f : -0.35f) * Mathf.Clamp01((0.28f - t) * 20)); return _beepLo; } }
        public static AudioClip BeepHi { get { if (_beepHi == null) _beepHi = Make("beep2", 0.6f, t => (Mathf.Sin(t * 2 * Mathf.PI * 880) > 0 ? 0.35f : -0.35f) * Mathf.Clamp01((0.58f - t) * 10)); return _beepHi; } }
        public static AudioClip Shift { get { if (_shift == null) { float lp = 0; _shift = Make("shift", 0.2f, t => { float n = N(); lp += 0.5f * (n - lp); return (n - lp) * 0.6f * Mathf.Exp(-t / 0.05f); }); } return _shift; } }
        static AudioClip _thud, _clank;
        /// <summary>撞到塑膠／木頭物件的悶響。</summary>
        public static AudioClip Thud { get { if (_thud == null) { float lp = 0, ph = 0; _thud = Make("thud", 0.35f, t => { lp += 0.12f * (N() - lp); ph += (70 + 140 * Mathf.Exp(-t / 0.02f)) / SR; return Mathf.Clamp(lp * 2.5f * Mathf.Exp(-t / 0.06f) + Mathf.Sin(ph * 2 * Mathf.PI) * 0.8f * Mathf.Exp(-t / 0.07f), -1, 1); }); } return _thud; } }
        /// <summary>撞到金屬油桶的鏗鏘聲。</summary>
        public static AudioClip Clank { get { if (_clank == null) { float lp = 0; _clank = Make("clank", 0.7f, t => { lp += 0.3f * (N() - lp); float ring = (Mathf.Sin(t * 2 * Mathf.PI * 523) * 0.5f + Mathf.Sin(t * 2 * Mathf.PI * 1187) * 0.3f + Mathf.Sin(t * 2 * Mathf.PI * 2210) * 0.15f) * Mathf.Exp(-t / 0.18f); return Mathf.Clamp(ring + lp * 1.5f * Mathf.Exp(-t / 0.03f), -1, 1); }); } return _clank; } }
        public static AudioClip Horn { get { if (_horn == null) _horn = Make("horn", 1f, t => ((Mathf.Sin(t * 2 * Mathf.PI * 370) > 0 ? 0.25f : -0.25f) + (Mathf.Sin(t * 2 * Mathf.PI * 466) > 0 ? 0.25f : -0.25f)) * 0.7f); return _horn; } }
    }
}
