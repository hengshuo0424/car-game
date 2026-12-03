using System.Collections.Generic;
using UnityEngine;

namespace GaleRacing
{
    /// <summary>一首程序生成的 Eurobeat 歌曲（全部為原創，由固定種子產生，每次生成結果相同）。</summary>
    public class EuroSong
    {
        public int index; public string title, artist;
        public int bpm, key, leadStyle;      // key = 貝斯主音 MIDI
        public string stab;                  // 16 字元的和弦切分節奏
        // 段落類型：0 前奏、1 主歌、2 導歌、3 副歌、4 間奏、5 尾奏
        public int[] secType, secBars, secTrans, secStart;
        public int totalBars;
        public int[][] progRoot = new int[6][]; public bool[][] progMinor = new bool[6][];
        public int[][] mel = new int[6][], dur = new int[6][];
        public float Length => totalBars * 4 * 60f / bpm;
        public static readonly string[] SectionNames = { "前奏", "主歌", "導歌", "副歌", "間奏", "尾奏" };

        /// <summary>依小節號找段落：回傳段落編號與段內小節。</summary>
        public int Section(int bar, out int localBar)
        {
            for (int i = secType.Length - 1; i >= 0; i--) if (bar >= secStart[i]) { localBar = bar - secStart[i]; return i; }
            localBar = bar; return 0;
        }
    }

    /// <summary>
    /// 內建 Eurobeat 歌單：40 首原創曲。
    /// 曲風要素：150~162 BPM、四拍大鼓、反拍開鈸、八分音符八度跳躍貝斯、切分和弦 stab、
    /// 超鋸齒波（supersaw）主旋律、小調 VI–VII–i 進行、導歌鼓滾、最後一次副歌升半音。
    /// </summary>
    public static class EurobeatLib
    {
        public static readonly string[] Titles =
        {
            "Neon Highway Fever", "Crimson Corner Rider", "Midnight Turbo Heart", "Silver Lightning Drive",
            "Burning Mountain Pass", "Electric Angel Road", "Velvet Thunder Night", "Hyper Drift Machine",
            "Golden Horizon Run", "Cosmic Gear Shift", "Wild Engine Love", "Starlight Overdrive",
            "Ride the Red Line", "Crazy Hairpin Girl", "Rising Fuel Fantasy", "Spinning Tire Dream",
            "Dangerous Apex", "Shooting Star Racer", "Heartbeat 9000 RPM", "Fire on the Downhill",
            "Lonely Kerb Romance", "Turbo Kiss Goodbye", "Back on the Throttle", "Phantom Exhaust",
            "Supersonic Ridge", "Velocity Queen", "Drift into the Moonlight", "Never Lift the Pedal",
            "Blue Flame Emotion", "Power Slide Panic", "Endless Night Circuit", "Countdown to Victory",
            "Max Boost Revolution", "Gale Force Fighter", "Dynamite Downshift", "Love Is a Racing Line",
            "Chrome Heart Speedway", "Last Lap Hero", "Mirage on the Asphalt", "Ignition Fantasy",
        };
        static readonly string[] Artists =
        {
            "GALE PROJECT", "MISS VELOCITY", "TURBO BOYS", "LUNA FLASH", "DR. NITRO", "MAX APEX", "NEON ANGELS", "CAPTAIN REDLINE",
        };
        public static int Count => Titles.Length;
        static readonly EuroSong[] cache = new EuroSong[Titles.Length];

        public static EuroSong Get(int i)
        {
            i = ((i % Count) + Count) % Count;
            if (cache[i] == null) cache[i] = Generate(i);
            return cache[i];
        }

        // ---------- 和弦進行（相對主音的半音數, 是否小三和弦）----------
        static readonly (int r, bool m)[][] VerseProgs =
        {
            new[] { (0, true), (8, false), (10, false), (0, true) },   // i  VI VII i
            new[] { (0, true), (10, false), (8, false), (10, false) }, // i  VII VI VII
            new[] { (0, true), (5, true), (10, false), (3, false) },   // i  iv VII III
            new[] { (0, true), (3, false), (10, false), (5, true) },   // i  III VII iv
            new[] { (5, true), (10, false), (0, true), (0, true) },    // iv VII i  i
            new[] { (0, true), (8, false), (3, false), (10, false) },  // i  VI III VII
        };
        static readonly (int r, bool m)[][] ChorusProgs =
        {
            new[] { (8, false), (10, false), (0, true), (0, true) },   // VI VII i  i
            new[] { (8, false), (10, false), (7, true), (0, true) },   // VI VII v  i
            new[] { (0, true), (8, false), (10, false), (0, true) },   // i  VI VII i
            new[] { (8, false), (10, false), (3, false), (0, true) },  // VI VII III i
            new[] { (5, true), (10, false), (3, false), (8, false) },  // iv VII III VI
            new[] { (8, false), (10, false), (0, true), (10, false) }, // VI VII i  VII
        };
        static readonly (int r, bool m)[][] PreProgs =
        {
            new[] { (5, true), (7, true), (8, false), (10, false) },   // iv v VI VII（往上推）
            new[] { (8, false), (10, false), (8, false), (10, false) },
            new[] { (3, false), (10, false), (5, true), (10, false) },
        };

        // ---------- 旋律節奏（2 小節 = 32 個十六分音符；x 起音、- 延長、. 休止）----------
        static readonly string[] VerseRhythms =
        {
            "x-x-x-x-x-x---x-x-x-x---x-------",
            "x---x---x-x-x---x-x---x-x-------",
            "..x-x-x-x-x-x---..x-x-x-x-------",
            "x--x--x-x--x--x-x-x-x---x-------",
            "x-x-x---x-x-x---x-x-x-x-x-------",
            "..x-x-x-x---x-..x-x-x-x---x-----",
        };
        static readonly string[] PreRhythms =
        {
            "x-x-x-x-x-x-x-x-x-x-x-x-x-------",
            "x---x---x---x---x-x-x-x-x-------",
            "x-x-x---x-x-x---x-x-x-x-x-x-x-x-",
        };
        static readonly string[] ChorusRhythms =
        {
            "x---x---x-x-x---x-------x-x-x---",
            "x--x--x-x---x---x--x--x-x-------",
            "x-x-x---x---x-x-x---x---x-------",
            "x---x--x--x-x---x-x-x---x---x---",
            "x--x--x---x-x-x-x--x--x-x-------",
        };
        static readonly string[] Stabs = { "..x...x...x...x.", "x..x..x...x..x..", "..x..x..x...x...", "x.x...x.x.x...x." };

        static readonly int[] Scale = { 0, 2, 3, 5, 7, 8, 10 }; // 自然小調

        static EuroSong Generate(int idx)
        {
            var R = new System.Random(idx * 7919 + 1301);
            var s = new EuroSong { index = idx, title = Titles[idx] };
            s.artist = Artists[(idx * 5 + R.Next(3)) % Artists.Length];
            s.bpm = 150 + R.Next(0, 13);
            s.key = 40 + R.Next(0, 8);
            s.leadStyle = R.Next(3);
            s.stab = Stabs[R.Next(Stabs.Length)];

            var verse = VerseProgs[R.Next(VerseProgs.Length)];
            var chorus = ChorusProgs[R.Next(ChorusProgs.Length)];
            var pre = PreProgs[R.Next(PreProgs.Length)];
            SetProg(s, 1, verse); SetProg(s, 2, pre); SetProg(s, 3, chorus);
            SetProg(s, 0, chorus); SetProg(s, 4, chorus); SetProg(s, 5, chorus);

            Melody(R, s, 1, 16, VerseRhythms, s.key + 31);
            Melody(R, s, 2, 8, PreRhythms, s.key + 33);
            Melody(R, s, 3, 16, ChorusRhythms, s.key + 36);
            // 前奏、間奏、尾奏都用副歌主旋律（Eurobeat 的招牌 hook 會一直出現）
            foreach (int t in new[] { 0, 4, 5 }) { s.mel[t] = Slice(s.mel[3], 8 * 16); s.dur[t] = Slice(s.dur[3], 8 * 16); }

            s.secType = new[] { 0, 1, 2, 3, 4, 1, 2, 3, 3, 5 };
            s.secBars = new[] { 8, 16, 8, 16, 8, 16, 8, 16, 16, 8 };
            s.secTrans = new[] { 0, 0, 0, 0, 0, 0, 0, 0, 1, 1 }; // 最後副歌升半音
            s.secStart = new int[s.secType.Length];
            int acc = 0; for (int i = 0; i < s.secType.Length; i++) { s.secStart[i] = acc; acc += s.secBars[i]; }
            s.totalBars = acc;
            return s;
        }

        static int[] Slice(int[] a, int n) { var r = new int[n]; System.Array.Copy(a, r, Mathf.Min(n, a.Length)); return r; }

        static void SetProg(EuroSong s, int t, (int r, bool m)[] p)
        {
            s.progRoot[t] = new int[4]; s.progMinor[t] = new bool[4];
            for (int i = 0; i < 4; i++) { s.progRoot[t][i] = p[i].r; s.progMinor[t][i] = p[i].m; }
        }

        // ---------- 音階／和弦工具 ----------
        static int Mod12(int n) => ((n % 12) + 12) % 12;
        static bool InScale(int n, int key) { int d = Mod12(n - key); foreach (int x in Scale) if (x == d) return true; return false; }
        static int SnapScale(int p, int key) { if (InScale(p, key)) return p; if (InScale(p - 1, key)) return p - 1; return p + 1; }
        static int ScaleStep(int p, int steps, int key)
        {
            p = SnapScale(p, key); int dir = steps > 0 ? 1 : -1;
            for (int i = 0; i < Mathf.Abs(steps); i++) { do p += dir; while (!InScale(p, key)); }
            return p;
        }
        static bool IsChordTone(int n, int root, bool minor) { int d = Mod12(n - root); return d == 0 || d == (minor ? 3 : 4) || d == 7; }
        static int NearestChordTone(int p, int root, bool minor)
        {
            for (int o = 0; o <= 6; o++) { if (IsChordTone(p - o, root, minor)) return p - o; if (IsChordTone(p + o, root, minor)) return p + o; }
            return p;
        }

        struct Onset { public int step, len; }
        static List<Onset> Parse(string r)
        {
            var l = new List<Onset>();
            for (int i = 0; i < r.Length; i++)
                if (r[i] == 'x') { int n = 1; while (i + n < r.Length && r[i + n] == '-') n++; l.Add(new Onset { step = i, len = n }); }
            return l;
        }

        /// <summary>
        /// 產生一段旋律：每 8 小節為一句，結構 A A' A B（A' = A 依和弦移調後重新貼齊和弦音），
        /// 強拍落在和弦音、句尾收在和弦根音／主音。
        /// </summary>
        static void Melody(System.Random R, EuroSong s, int t, int bars, string[] rhythms, int center)
        {
            var mel = new int[bars * 16]; var dur = new int[bars * 16];
            for (int i = 0; i < mel.Length; i++) mel[i] = -1;
            string rA = rhythms[R.Next(rhythms.Length)], rB = rhythms[R.Next(rhythms.Length)];
            if (rB == rA) rB = rhythms[(System.Array.IndexOf(rhythms, rA) + 1) % rhythms.Length];
            var oA = Parse(rA); var oB = Parse(rB);
            int[] baseA = null; int baseRoot = 0;
            int units = bars / 2;
            for (int u = 0; u < units; u++)
            {
                int bar0 = u * 2; bool cad = u % 4 == 3, final = u == units - 1;
                var on = cad ? oB : oA;
                int[] pitches = new int[on.Count];
                int root0 = s.key + s.progRoot[t][bar0 % 4];
                if (!cad && baseA != null)
                {
                    int shift = Mod12(root0 - baseRoot); if (shift > 6) shift -= 12;
                    for (int k = 0; k < on.Count; k++) pitches[k] = baseA[k] + shift;
                }
                else
                {
                    int p = NearestChordTone(center + R.Next(-3, 4), root0, s.progMinor[t][bar0 % 4]);
                    for (int k = 0; k < on.Count; k++)
                    {
                        if (k > 0)
                        {
                            int mv = R.NextDouble() < 0.22 ? 0 : R.Next(1, 3) * (p > center + 4 ? -1 : p < center - 4 ? 1 : (R.Next(2) == 0 ? -1 : 1));
                            p = ScaleStep(p, mv, s.key);
                        }
                        pitches[k] = p;
                    }
                    if (!cad && baseA == null) { baseA = (int[])pitches.Clone(); baseRoot = root0; }
                }
                // 貼齊音階／和弦音、限制音域、寫入
                for (int k = 0; k < on.Count; k++)
                {
                    int step = on[k].step, bar = bar0 + step / 16;
                    int cr = s.key + s.progRoot[t][bar % 4]; bool cm = s.progMinor[t][bar % 4];
                    int p = SnapScale(pitches[k], s.key);
                    if (step % 8 == 0) p = NearestChordTone(p, cr, cm);
                    if (cad && k == on.Count - 1) p = final ? NearestRoot(p, s.key) : NearestRoot(p, cr);
                    while (p > center + 10) p -= 12; while (p < center - 9) p += 12;
                    int idx = bar0 * 16 + step; if (idx >= mel.Length) continue;
                    mel[idx] = p; dur[idx] = on[k].len;
                }
            }
            s.mel[t] = mel; s.dur[t] = dur;
        }
        static int NearestRoot(int p, int root) { int d = Mod12(p - root); return d <= 6 ? p - d : p + (12 - d); }
    }
}
