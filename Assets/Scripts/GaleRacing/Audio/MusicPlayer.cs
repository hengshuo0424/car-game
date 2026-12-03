using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace GaleRacing
{
    /// <summary>
    /// 背景音樂：內建 Eurobeat 歌單（40 首原創、即時合成）+ 玩家自選音樂（mp3 / ogg / wav）。
    /// 播放順序：連續播放／隨機播放／單曲循環。自選音樂放在專案根目錄的「BGM」資料夾（打包後為執行檔旁的 BGM 資料夾）。
    /// </summary>
    public class MusicPlayer : MonoBehaviour
    {
        public const int OFF = 0, EURO = 1, FILE = 2;
        public static readonly (string name, string sub)[] Modes =
        {
            ("無音樂", ""), ("Eurobeat 歌單", "40 首原創 Eurobeat"), ("自選音樂", "BGM 資料夾 / 選擇檔案"),
        };
        public static readonly string[] OrderNames = { "連續播放", "隨機播放", "單曲循環" };

        public int mode = EURO, song, order;
        public readonly List<(string name, AudioClip clip)> playlist = new List<(string, AudioClip)>();
        public int current;
        public bool loading; public string status = "";
        public float volume = 0.5f; public bool muted;

        BgmSynth synth; AudioSource fileSrc; bool filePlaying;
        // 網頁版（WebGL）：不支援即時合成 → 選歌時分批把整首歌算成 AudioClip（22.05 kHz 單聲道），算完再播放
        AudioSource webSrc; AudioClip webClip; Coroutine webCo; bool webPlaying; public bool webLoading;
        readonly System.Random rng = new System.Random();

        public static string Folder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "BGM"));
        public EuroSong CurrentSong => EurobeatLib.Get(song);
        public float SongPosition => CarAudio.WebMode ? (webSrc != null && webPlaying ? webSrc.time : 0) : (synth != null ? synth.Position : 0);

        void Awake()
        {
            var sgo = new GameObject("BGM_Synth"); sgo.transform.SetParent(transform, false);
            sgo.AddComponent<AudioSource>(); synth = sgo.AddComponent<BgmSynth>();
            var fgo = new GameObject("BGM_File"); fgo.transform.SetParent(transform, false);
            fileSrc = fgo.AddComponent<AudioSource>(); fileSrc.playOnAwake = false; fileSrc.loop = false; fileSrc.spatialBlend = 0;
            var wgo = new GameObject("BGM_Web"); wgo.transform.SetParent(transform, false);
            webSrc = wgo.AddComponent<AudioSource>(); webSrc.playOnAwake = false; webSrc.loop = false; webSrc.spatialBlend = 0;
            try { if (!Directory.Exists(Folder)) Directory.CreateDirectory(Folder); } catch { }
        }

        public void SetMode(int m)
        {
            mode = Mathf.Clamp(m, 0, Modes.Length - 1);
            if (CarAudio.WebMode) { if (mode == EURO) StartWebSong(); else StopWeb(); }
            else synth.Play(mode == EURO ? EurobeatLib.Get(song) : null);
            if (mode == FILE) { if (playlist.Count > 0) PlayFile(current); else if (!loading) LoadFolder(); }
            else { fileSrc.Stop(); filePlaying = false; }
        }

        /// <summary>播放內建歌單第 i 首（會切換到 Eurobeat 模式）。</summary>
        public void PlaySong(int i)
        {
            song = ((i % EurobeatLib.Count) + EurobeatLib.Count) % EurobeatLib.Count;
            SetMode(EURO);
        }

        int Step(int d)
        {
            if (order == 1 && EurobeatLib.Count > 1) { int n; do n = rng.Next(EurobeatLib.Count); while (n == song); return n; }
            return song + d;
        }

        public void Next()
        {
            if (mode == FILE && playlist.Count > 0) { PlayFile((current + 1) % playlist.Count); return; }
            PlaySong(mode == EURO ? Step(1) : song);
        }
        public void Prev()
        {
            if (mode == FILE && playlist.Count > 0) { PlayFile((current - 1 + playlist.Count) % playlist.Count); return; }
            if (mode == EURO && SongPosition > 4f) { PlaySong(song); return; } // 播超過 4 秒 → 回到本曲開頭
            PlaySong(mode == EURO ? Step(-1) : song);
        }

        public static string Time(float t) { int s = Mathf.Max(0, Mathf.FloorToInt(t)); return (s / 60) + ":" + (s % 60).ToString("00"); }

        public string NowPlaying()
        {
            if (mode == OFF) return "";
            if (mode == FILE) return playlist.Count > 0 ? "♪ " + playlist[current % playlist.Count].name : (loading ? "♪ 載入中…" : "♪ BGM 資料夾沒有音樂");
            var s = CurrentSong;
            if (CarAudio.WebMode && webLoading) return $"♪ {s.title} — 載入中…";
            return $"♪ {s.title} — {s.artist}　{Time(SongPosition)} / {Time(s.Length)}";
        }

        void PlayFile(int i)
        {
            if (playlist.Count == 0) return; current = i % playlist.Count;
            fileSrc.clip = playlist[current].clip; fileSrc.time = 0; fileSrc.Play(); filePlaying = true;
        }

        void Update()
        {
            float v = muted ? 0 : volume;
            synth.volume = v; fileSrc.volume = v; webSrc.volume = v;
            if (CarAudio.WebMode && mode == EURO && webPlaying && !webSrc.isPlaying && Application.isFocused) { webPlaying = false; PlaySong(order == 2 ? song : Step(1)); return; }
            if (mode == FILE && filePlaying && fileSrc.clip != null && !fileSrc.isPlaying && Application.isFocused)
                PlayFile(order == 2 ? current : order == 1 && playlist.Count > 1 ? rng.Next(playlist.Count) : current + 1);
            if (mode == EURO && synth.ended && !CarAudio.WebMode)
            {
                synth.ended = false;
                PlaySong(order == 2 ? song : Step(1));
            }
        }

        void StartWebSong()
        {
            StopWeb();
            webLoading = true;
            webCo = StartCoroutine(synth.RenderSong(EurobeatLib.Get(song), 22050, clip =>
            {
                webClip = clip; webSrc.clip = clip; webSrc.Play(); webPlaying = true; webLoading = false; webCo = null;
            }));
        }
        void StopWeb()
        {
            if (webCo != null) { StopCoroutine(webCo); webCo = null; }
            if (webSrc != null) webSrc.Stop();
            if (webClip != null) { Destroy(webClip); webClip = null; }
            webPlaying = false; webLoading = false;
        }

        public void OpenFolder() { Application.OpenURL("file:///" + Folder.Replace("\\", "/")); }

        /// <summary>（編輯器）跳出檔案選擇視窗，把選到的音樂複製進 BGM 資料夾並加入播放清單。</summary>
        public void PickFile()
        {
#if UNITY_EDITOR
            string p = UnityEditor.EditorUtility.OpenFilePanel("選擇背景音樂（mp3 / ogg / wav）", "", "mp3,ogg,wav");
            if (string.IsNullOrEmpty(p)) return;
            try { string dst = Path.Combine(Folder, Path.GetFileName(p)); if (!File.Exists(dst)) File.Copy(p, dst); p = dst; } catch { }
            StartCoroutine(LoadFiles(new[] { p }, true));
#else
            OpenFolder(); status = "請把音樂檔放進開啟的 BGM 資料夾，再按「重新載入」";
#endif
        }

        public void LoadFolder()
        {
            try
            {
                var files = new List<string>();
                foreach (var f in Directory.GetFiles(Folder)) { string e = Path.GetExtension(f).ToLowerInvariant(); if (e == ".mp3" || e == ".ogg" || e == ".wav") files.Add(f); }
                files.Sort();
                foreach (var pl in playlist) if (pl.clip != null) Destroy(pl.clip);
                playlist.Clear(); current = 0;
                if (files.Count == 0) { status = "BGM 資料夾是空的：" + Folder; return; }
                StartCoroutine(LoadFiles(files.ToArray(), false));
            }
            catch (System.Exception ex) { status = "讀取失敗：" + ex.Message; }
        }

        IEnumerator LoadFiles(string[] files, bool playNew)
        {
            loading = true; int ok = 0;
            foreach (var f in files)
            {
                string e = Path.GetExtension(f).ToLowerInvariant();
                var type = e == ".mp3" ? AudioType.MPEG : e == ".ogg" ? AudioType.OGGVORBIS : AudioType.WAV;
                status = "載入中：" + Path.GetFileName(f);
                using (var req = UnityWebRequestMultimedia.GetAudioClip("file:///" + f.Replace("\\", "/"), type))
                {
                    ((DownloadHandlerAudioClip)req.downloadHandler).streamAudio = false;
                    yield return req.SendWebRequest();
                    if (req.result == UnityWebRequest.Result.Success)
                    {
                        var clip = DownloadHandlerAudioClip.GetContent(req);
                        if (clip != null && clip.length > 0) { clip.name = Path.GetFileNameWithoutExtension(f); playlist.Add((clip.name, clip)); ok++; }
                    }
                    else status = "無法載入：" + Path.GetFileName(f);
                }
            }
            loading = false;
            status = ok > 0 ? $"已載入 {playlist.Count} 首" : status;
            if (mode == FILE && playlist.Count > 0 && (playNew || !fileSrc.isPlaying)) PlayFile(playNew ? playlist.Count - 1 : 0);
        }

        public void Clear()
        {
            fileSrc.Stop(); filePlaying = false;
            foreach (var pl in playlist) if (pl.clip != null) Destroy(pl.clip);
            playlist.Clear(); current = 0; status = "";
        }
    }

    /// <summary>
    /// Eurobeat 即時合成器 + 步進音序器（在音訊執行緒運行）。
    /// 樂器：大鼓、拍手小鼓、開／閉鈸、Crash、八度跳躍鋸齒貝斯、切分和弦 stab、Pad、方波琶音、supersaw／銅管主旋律、主旋律延遲效果。
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class BgmSynth : MonoBehaviour
    {
        public volatile float volume = 0.5f;
        public volatile bool ended;
        public float Position { get; private set; }

        volatile EuroSong pending; volatile bool changed;
        EuroSong cur; double sr, toNext, spStep; long step; float vol;
        float[] dl; int dlPos, dlLen; uint seed = 99991;

        struct Voice
        {
            public bool on; public int kind, wave; public float f, f2, ph, ph2, amp, t, att, dur, rel, cut, lp, lp2, nlp; public bool delay, flatCut;
        }
        readonly Voice[] v = new Voice[96];

        void Awake()
        {
            sr = AudioSettings.outputSampleRate; dl = new float[(int)sr * 2];
            var src = GetComponent<AudioSource>(); src.clip = CarAudio.Dummy; src.loop = true; src.spatialBlend = 0; src.volume = 1; src.priority = 0;
            if (!CarAudio.WebMode) src.Play();   // 網頁版不支援 OnAudioFilterRead，改用 RenderSong 預先算好
        }

        public void Play(EuroSong s) { pending = s; ended = false; Position = 0; changed = true; }

        /// <summary>
        /// 網頁版：用同一套合成器把整首歌離線算成單聲道 AudioClip。
        /// 每幀算約 1.5 秒的音訊，避免畫面卡住；算完呼叫 done(clip)。
        /// </summary>
        public System.Collections.IEnumerator RenderSong(EuroSong s, int rate, System.Action<AudioClip> done)
        {
            sr = rate; dl = new float[rate * 2]; pending = s; changed = true; ended = false; volume = 1f; vol = 1f;
            int total = (int)((s.totalBars + 2) * 16 * (rate * 60.0 / s.bpm / 4.0)) + rate / 2;
            var all = new float[total]; int chunk = rate * 3 / 2; var tmp = new float[chunk];
            for (int pos = 0; pos < total; pos += chunk)
            {
                int n = Mathf.Min(chunk, total - pos); if (n != tmp.Length) tmp = new float[n];
                OnAudioFilterRead(tmp, 1);
                System.Array.Copy(tmp, 0, all, pos, n);
                yield return null;
            }
            ended = false;   // 離線算到結尾時合成器會設 ended，網頁版改由播放器判斷是否播完
            var clip = AudioClip.Create(s.title, total, 1, rate, false); clip.SetData(all, 0);
            done(clip);
        }

        float Noise() { seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5; return seed / 2147483648f - 1f; }
        static float Mtof(int m) => 440f * Mathf.Pow(2f, (m - 69) / 12f);

        void Add(int kind, int wave, float f, float f2, float amp, float att, float dur, float rel, float cut, bool delay = false, bool flatCut = false)
        {
            for (int i = 0; i < v.Length; i++)
                if (!v[i].on) { v[i] = new Voice { on = true, kind = kind, wave = wave, f = f, f2 = f2, amp = amp, att = att, dur = dur, rel = rel, cut = cut, delay = delay, flatCut = flatCut }; return; }
        }
        void Kick(float a) => Add(1, 0, 0, 0, a, 0, 0.3f, 0, 0);
        void Clap(float a) => Add(2, 0, 0, 0, a, 0, 0.25f, 0, 0);
        void Hat(float a, bool open) => Add(3, open ? 1 : 0, 0, 0, a, 0, open ? 0.22f : 0.05f, 0, 0);
        void Crash(float a) => Add(4, 0, 0, 0, a, 0, 1.6f, 0, 0);
        void Tone(int midi, float dur, int wave, float amp, float cut, float detune = 0, bool delay = false, float att = 0.004f, float rel = 0.06f, bool flat = false)
            => Add(0, wave, Mtof(midi), detune > 0 ? Mtof(midi) * detune : 0, amp, att, dur, rel, cut, delay, flat);

        void Lead(int m, float d, float a)
        {
            float f = Mtof(m);
            switch (cur.leadStyle)
            {
                case 0: // Supersaw：四支微失諧鋸齒波
                    Add(0, 0, f, f * 1.0072f, 0.05f * a, 0.004f, d, 0.1f, 5200, true);
                    Add(0, 0, f * 0.9936f, f * 1.0138f, 0.042f * a, 0.004f, d, 0.1f, 5200, true);
                    break;
                case 1: // 合成銅管：方波 + 高八度鋸齒
                    Add(0, 1, f, f * 1.004f, 0.045f * a, 0.012f, d, 0.08f, 3200, true);
                    Add(0, 0, f * 2f, f * 2.006f, 0.022f * a, 0.012f, d, 0.08f, 5200, true);
                    break;
                default: // 明亮鋸齒八度 + 三角波低八度
                    Add(0, 0, f, f * 2.004f, 0.045f * a, 0.003f, d, 0.07f, 6000, true);
                    Add(0, 2, f * 0.5f, 0, 0.05f * a, 0.003f, d, 0.07f, 2500, true);
                    break;
            }
        }

        static int Fold(int n, int lo) { while (n < lo) n += 12; while (n >= lo + 12) n -= 12; return n; }

        void TriggerStep(long st)
        {
            var S = cur; int bar = (int)(st / 16), s = (int)(st % 16);
            float spb = (float)(60.0 / S.bpm / 4.0);
            if (bar >= S.totalBars)
            {
                if (bar == S.totalBars && s == 0) { Crash(0.5f); Kick(0.9f); Tone(Fold(S.key + 1, 36), spb * 12, 0, 0.2f, 500); }
                if (bar >= S.totalBars + 2) ended = true;
                return;
            }
            int si = S.Section(bar, out int lb), t = S.secType[si], bars = S.secBars[si], tr = S.secTrans[si];
            int K = S.key + tr, ci = lb % 4, cr = K + S.progRoot[t][ci]; bool mn = S.progMinor[t][ci];
            int third = mn ? 3 : 4;
            bool lastBar = lb == bars - 1;
            bool breakQuiet = t == 4 && lb < 4;       // 間奏前半：沒有鼓
            bool introSparse = t == 0 && lb < 4;      // 前奏前半：只有鼓 + 琶音 + 旋律

            // ---- 鼓 ----
            if (!breakQuiet)
            {
                bool roll = (t == 2 || t == 4) && lastBar;
                if (s % 4 == 0 && !(roll && s >= 8)) Kick(0.95f);
                if (!introSparse && (s == 4 || s == 12) && !roll) Clap(0.5f);
                if (s % 4 == 2) Hat(0.17f, true);
                if (s % 2 == 1) Hat(0.06f, false);
                if (roll) Clap(0.08f + 0.4f * s / 16f);  // 導歌／間奏最後一小節：十六分鼓滾漸強
            }
            if (lb == 0 && s == 0 && (t == 1 || t == 3 || t == 5)) Crash(t == 3 ? 0.55f : 0.35f);
            if (t == 4 && lb == 4 && s == 0) Crash(0.4f);

            // ---- 貝斯：八分音符八度跳躍 ----
            int bassRoot = Fold(cr, 33);
            if (breakQuiet) { if (s == 0) Tone(bassRoot, spb * 15, 0, 0.16f, 380, 1.006f, false, 0.02f, 0.2f); }
            else if (!introSparse && s % 2 == 0) Tone(bassRoot + ((s / 2) % 2 == 1 ? 12 : 0), spb * 1.6f, 0, 0.19f, 720, 1.005f);

            // ---- 和弦 stab（副歌、導歌、尾奏、前奏後半；主歌較輕）----
            bool stabOn = t == 3 || t == 2 || t == 5 || (t == 0 && !introSparse) || t == 1;
            if (stabOn && !breakQuiet && S.stab[s] == 'x')
            {
                float a = t == 1 ? 0.022f : 0.036f;
                foreach (int iv in new[] { 0, third, 7 }) Tone(Fold(cr + iv, K + 19), spb * 0.9f, 0, a, 2600, 1.008f, false, 0.002f, 0.05f);
            }

            // ---- Pad：主歌與間奏墊底 ----
            if (s == 0 && (t == 1 || t == 4))
                foreach (int iv in new[] { 0, third, 7, 12 }) Tone(Fold(cr + iv, K + 14), spb * 15.5f, 0, 0.018f, 1300, 1.008f, false, 0.35f, 0.4f, true);

            // ---- 琶音：前奏、主歌、間奏 ----
            if (t == 0 || t == 1 || t == 4)
            {
                int[] seq = { 0, third, 7, 12, 7 + 12, 12, 7, third };
                Tone(Fold(cr, K + 24) + seq[s % 8], spb * 0.8f, 1, t == 1 ? 0.016f : 0.022f, 3200, 0, true, 0.002f, 0.04f);
            }

            // ---- 主旋律 ----
            var mel = S.mel[t]; var dur = S.dur[t];
            int idx = (lb * 16 + s) % mel.Length;
            if (mel[idx] >= 0)
            {
                float a = t == 1 ? 0.85f : t == 4 ? (lb < 4 ? 0.65f : 0.9f) : 1f;
                if (introSparse) a = 0.75f;
                Lead(mel[idx] + tr, Mathf.Max(1, dur[idx]) * spb * 0.92f, a);
            }
        }

        static float Wave(int w, float ph)
        {
            switch (w)
            {
                case 1: return ph < 0.5f ? 1 : -1;
                case 2: return 4 * Mathf.Abs(ph - 0.5f) - 1;
                case 3: return Mathf.Sin(ph * 2 * Mathf.PI);
                default: return 2 * ph - 1;
            }
        }

        float Render(ref Voice x, float dt)
        {
            x.t += dt; float o = 0;
            switch (x.kind)
            {
                case 1: // 大鼓：快速降頻正弦 + 起音點擊
                    {
                        float f = 44 + 130 * Mathf.Exp(-x.t / 0.022f); x.ph += f * dt; x.ph -= Mathf.Floor(x.ph);
                        o = (Mathf.Sin(x.ph * 2 * Mathf.PI) * Mathf.Exp(-x.t / 0.13f) + Noise() * 0.3f * Mathf.Exp(-x.t / 0.003f)) * x.amp;
                        o = o * 1.6f / (1 + Mathf.Abs(o * 1.6f)) * 1.2f;
                        if (x.t > x.dur) x.on = false; break;
                    }
                case 2: // 拍手 + 小鼓
                    {
                        float n = Noise(); x.nlp += 0.35f * (n - x.nlp);
                        float env = Mathf.Exp(-x.t / 0.07f) * (x.t < 0.03f ? (Mathf.Repeat(x.t, 0.01f) < 0.006f ? 1 : 0.4f) : 1);
                        o = ((n - x.nlp) * env + Mathf.Sin(x.t * 2 * Mathf.PI * 200) * Mathf.Exp(-x.t / 0.025f) * 0.5f) * x.amp;
                        if (x.t > x.dur) x.on = false; break;
                    }
                case 3: // 鈸
                    {
                        float n = Noise(); x.nlp += 0.7f * (n - x.nlp);
                        o = (n - x.nlp) * x.amp * Mathf.Exp(-x.t / (x.wave == 1 ? 0.07f : 0.012f)); if (x.t > x.dur) x.on = false; break;
                    }
                case 4: // Crash
                    {
                        float n = Noise(); x.nlp += 0.6f * (n - x.nlp);
                        o = (n - x.nlp) * x.amp * Mathf.Exp(-x.t / 0.55f); if (x.t > x.dur) x.on = false; break;
                    }
                default: // 音高樂器（鋸齒／方波／三角／正弦 + 雙振盪器失諧 + 2 極低通）
                    {
                        float env = x.t < x.att ? x.t / x.att : (x.t < x.dur ? 1 : Mathf.Exp(-(x.t - x.dur) / x.rel));
                        if (x.t > x.dur + x.rel * 6) { x.on = false; break; }
                        x.ph += x.f * dt; x.ph -= Mathf.Floor(x.ph);
                        float s = Wave(x.wave, x.ph);
                        if (x.f2 > 0) { x.ph2 += x.f2 * dt; x.ph2 -= Mathf.Floor(x.ph2); s = (s + Wave(x.wave, x.ph2)) * 0.6f; }
                        float cut = x.flatCut ? x.cut : x.cut * (1 + 1.5f * Mathf.Exp(-x.t / 0.06f));
                        float a = 1 - Mathf.Exp(-2 * Mathf.PI * Mathf.Min(cut, 12000) * dt);
                        x.lp += a * (s - x.lp); x.lp2 += a * (x.lp - x.lp2);
                        o = x.lp2 * env * x.amp; break;
                    }
            }
            return o;
        }

        void OnAudioFilterRead(float[] data, int ch)
        {
            if (changed)
            {
                changed = false; cur = pending; step = 0; toNext = 0; Position = 0;
                for (int i = 0; i < v.Length; i++) v[i].on = false;
                System.Array.Clear(dl, 0, dl.Length); dlPos = 0;
                if (cur != null) { spStep = sr * 60.0 / cur.bpm / 4.0; dlLen = Mathf.Clamp((int)(sr * 60.0 / cur.bpm * 0.75), 1, dl.Length); }
            }
            if (cur == null) { System.Array.Clear(data, 0, data.Length); return; }
            float dt = (float)(1.0 / sr), tv = volume;
            int frames = data.Length / ch;
            for (int i = 0; i < frames; i++)
            {
                if (toNext <= 0) { if (!ended) TriggerStep(step); step++; toNext += spStep; }
                toNext -= 1;
                vol += (tv - vol) * 0.0005f;
                float s = 0, sd = 0;
                for (int k = 0; k < v.Length; k++) { if (!v[k].on) continue; float o = Render(ref v[k], dt); s += o; if (v[k].delay) sd += o; }
                float d = dl[dlPos]; dl[dlPos] = sd + d * 0.35f; dlPos = (dlPos + 1) % dlLen; s += d * 0.3f;
                s *= 1.15f; s = s / (1 + Mathf.Abs(s)); s *= vol * 1.4f;
                for (int c = 0; c < ch; c++) data[i * ch + c] = s;
            }
            Position = (float)(step * spStep / sr);
        }
    }
}
