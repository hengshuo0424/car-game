using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace GaleRacing
{
    public enum RaceState { Menu, Countdown, Race, Finished, Results, Paused }

    [System.Serializable]
    public class RaceSettings
    {
        public string car = "gt"; public int color = 0, track = 0, laps = 3, opp = 3, diff = 1, bgm = 1;
        public float master = 0.8f, sfx = 0.8f, music = 0.5f;
        /// <summary>color = -1 時使用自訂 HSV 顏色。</summary>
        public float hue = 0.02f, sat = 0.8f, val = 0.9f; public int finish = 0;
        /// <summary>BGM：bgm = 0 無 / 1 Eurobeat / 2 自選；song = 歌單第幾首；order = 0 連續 / 1 隨機 / 2 單曲循環。</summary>
        public int song = 0, order = 0, bgmVer = 0;
        /// <summary>手把震動強度 0~1（0 = 關閉）。</summary>
        public float rumble = 0.8f;
        /// <summary>駕駛提示（過彎標誌、煞車警示）開關。</summary>
        public bool hints = true;
        /// <summary>後照鏡顯示開關。</summary>
        public bool mirror = true;
        /// <summary>車內視角：視野(°)、座位高度／前後／左右(m，相對預設眼位)、往下看角度(°)、高速廣角效果(0~1)。</summary>
        public float ckFov = 72, ckHeight = 0, ckFwd = 0, ckSide = 0, ckPitch = 2, ckSpeedFov = 0.6f;
        public void ResetCockpit() { ckFov = 72; ckHeight = 0; ckFwd = 0; ckSide = 0; ckPitch = 2; ckSpeedFov = 0.6f; }
    }

    /// <summary>遊戲總管：選單、賽道建構、出車、倒數、圈數/名次、結算。由 RaceBootstrap 自動建立。</summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager I;
        public RaceSettings S = new RaceSettings();
        public TrackData Track; public TrackDef CurrentDef; public TrackScene Scene;
        public readonly List<CarController> Cars = new List<CarController>();
        public CarController Player;
        public RaceState State = RaceState.Menu; RaceState prevState;
        public float RaceTime, Countdown; int lastCount;
        public readonly List<CarController> FinishOrder = new List<CarController>();
        public ChaseCamera Cam; public Light Sun; public MusicPlayer Music; public RaceUI UI; public RearMirror Mirror;
        AudioSource sfx, horn; GameObject worldRoot; int builtTrack = -1; float resultsT, probeT;
        static readonly string[] AINames = { "閃電", "幽靈", "颶風", "獵豹", "鋼鐵", "流星", "黑豹" };

        public float SfxVolume => S.sfx;
        public bool AudioActive => State != RaceState.Paused;

        void Awake()
        {
            I = this;
            var json = PlayerPrefs.GetString("gale_settings", "");
            if (!string.IsNullOrEmpty(json)) { try { JsonUtility.FromJsonOverwrite(json, S); } catch { } }
            Application.targetFrameRate = CarAudio.WebMode ? -1 : 120;   // 網頁版交給瀏覽器的畫面更新頻率
            Time.fixedDeltaTime = 1f / 100f;

            // 相機
            var cam = Camera.main;
            if (cam == null) { var cgo = new GameObject("Main Camera"); cgo.tag = "MainCamera"; cam = cgo.AddComponent<Camera>(); }
            foreach (var other in FindObjectsByType<Camera>()) if (other != cam) other.gameObject.SetActive(false);
            if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            var urp = cam.GetUniversalAdditionalCameraData();
            if (urp != null) { urp.renderPostProcessing = true; urp.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; }
            cam.clearFlags = CameraClearFlags.Skybox;
            Cam = cam.GetComponent<ChaseCamera>();
            if (Cam == null) Cam = cam.gameObject.AddComponent<ChaseCamera>();
            if (cam.GetComponent<SpeedFX>() == null) cam.gameObject.AddComponent<SpeedFX>();

            // 太陽光
            foreach (var l in FindObjectsByType<Light>()) if (l.type == LightType.Directional) { Sun = l; break; }
            if (Sun == null) { var lgo = new GameObject("Sun"); Sun = lgo.AddComponent<Light>(); Sun.type = LightType.Directional; }

            Music = gameObject.AddComponent<MusicPlayer>();
            UI = gameObject.AddComponent<RaceUI>();
            rumbler = gameObject.AddComponent<GamepadRumble>();
            Mirror = gameObject.AddComponent<RearMirror>();
            sfx = gameObject.AddComponent<AudioSource>(); sfx.playOnAwake = false; sfx.spatialBlend = 0;
            horn = gameObject.AddComponent<AudioSource>(); horn.playOnAwake = false; horn.loop = true; horn.spatialBlend = 0;
        }

        void Start()
        {
            ApplyVolumes();
            // 舊版設定（0 無、1~3 合成曲、4 自選）轉成新版（0 無、1 Eurobeat、2 自選）
            if (S.bgmVer < 2) { S.bgm = S.bgm == 4 ? MusicPlayer.FILE : S.bgm == 0 ? MusicPlayer.OFF : MusicPlayer.EURO; S.bgmVer = 2; Save(); }
            Music.song = S.song; Music.order = S.order;
            Music.SetMode(S.bgm);
            SetupShowroom();
        }

        public void Save() { PlayerPrefs.SetString("gale_settings", JsonUtility.ToJson(S)); PlayerPrefs.Save(); }
        public void ApplyVolumes() { AudioListener.volume = S.master; Music.volume = S.music; }
        public void PlaySfx(AudioClip c, float v) { if (sfx != null && c != null) sfx.PlayOneShot(c, v * S.sfx); }
        public void Shake(float s)
        {
            if (Cam != null) Cam.shake = Mathf.Max(Cam.shake, s);
            Rumble(Mathf.Clamp01(s * 1.1f), Mathf.Clamp01(s * 0.7f), 0.12f + s * 0.3f); // 撞擊：手把重震
        }
        /// <summary>手把震動短脈衝（low = 左馬達重震、high = 右馬達細震）。</summary>
        public void Rumble(float low, float high, float dur) { if (rumbler != null) rumbler.Pulse(low, high, dur); }
        GamepadRumble rumbler;
        public Color PlayerColor => S.color < 0 ? Color.HSVToRGB(S.hue, S.sat, S.val) : ProcTex.Hex(CarFactory.Palette[Mathf.Clamp(S.color, 0, CarFactory.Palette.Length - 1)]);

        // ---------- 世界 ----------
        void EnsureWorld()
        {
            if (builtTrack == S.track && worldRoot != null) return;
            ClearCars();
            if (worldRoot != null) Destroy(worldRoot);
            worldRoot = new GameObject("GaleRacing_World");
            CurrentDef = TrackDefs.All[Mathf.Clamp(S.track, 0, TrackDefs.All.Length - 1)];
            Track = TrackData.Build(CurrentDef);
            Scene = TrackBuilder.Build(CurrentDef, Track, Sun, worldRoot.transform);
            if (CurrentDef.th.snow) MakeSnow();
            builtTrack = S.track;
            UI.OnTrackBuilt();
        }

        void MakeSnow()
        {
            var go = new GameObject("Snowfall"); go.transform.SetParent(Cam.transform, false); go.transform.localPosition = new Vector3(0, 15, 15);
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.startLifetime = 6; main.startSpeed = 0; main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f); main.maxParticles = 4000; main.simulationSpace = ParticleSystemSimulationSpace.World; main.gravityModifier = 0.08f;
            var em = ps.emission; em.rateOverTime = 600;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(90, 1, 90);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World; vel.x = new ParticleSystem.MinMaxCurve(-0.8f, 0.8f); vel.y = new ParticleSystem.MinMaxCurve(-2.5f, -1.5f); vel.z = new ParticleSystem.MinMaxCurve(-0.8f, 0.8f);
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = MatLib.Particle(ProcTex.Soft(), false);
            ps.Play();
            go.transform.SetParent(worldRoot.transform, true);
            go.AddComponent<FollowCamera>();
        }

        void ClearCars()
        {
            // 先停用再銷毀：Destroy 要到這一幀結束才生效，若舊車還留在物理世界，
            // 會和同一位置剛生成的新車重疊一個物理步 → 被彈飛、翻滾，並觸發撞擊音效（放炮聲）
            foreach (var c in Cars) if (c != null) { c.gameObject.SetActive(false); Destroy(c.gameObject); }
            Cars.Clear(); Player = null; FinishOrder.Clear();
        }

        (int idx, float lane) Grid(int k) { float back = 14 + k * 8.5f, lane = k % 2 == 0 ? 3.2f : -3.2f; return (Track.Wrap(Track.N - Mathf.RoundToInt(back / Track.step)), lane); }

        public void SetupShowroom()
        {
            Time.timeScale = 1;
            EnsureWorld(); ClearCars();
            Player = CarFactory.Build(CarFactory.Get(S.car), PlayerColor, 1, true, "你", CurrentDef.th.night);
            Player.transform.SetParent(worldRoot.transform, true); RecolorPlayer();
            var g = Grid(0); Player.PlaceAt(g.idx, 0); Player.frozen = true;
            Cars.Add(Player); Cam.target = Player; Cam.Snap();
            State = RaceState.Menu; horn.Stop();
        }

        public void RecolorPlayer() { CarFactory.Paint(Player, PlayerColor, S.finish); }

        public void StartRace()
        {
            Time.timeScale = 1; Save();
            EnsureWorld(); ClearCars();
            foreach (var hp in worldRoot.GetComponentsInChildren<HitProp>()) hp.Restore();
            var types = CarFactory.Specs.Select(sp => sp.id).ToArray(); // AI 從所有車款中隨機挑
            var pal = CarFactory.Palette.Where((c, i) => i != S.color).ToArray();
            for (int k = 0; k < S.opp; k++)
            {
                var spec = CarFactory.Get(types[Random.Range(0, types.Length)]);
                int[] nums = { 7, 13, 22, 44, 63, 88 };
                var c = CarFactory.Build(spec, ProcTex.Hex(pal[(k * 3 + 1) % pal.Length]), nums[k % nums.Length], false, AINames[k % AINames.Length], CurrentDef.th.night);
                c.transform.SetParent(worldRoot.transform, true);
                c.gameObject.AddComponent<AIDriver>().Setup(S.diff);
                var g = Grid(k); c.PlaceAt(g.idx, g.lane); c.frozen = true; Cars.Add(c);
            }
            Player = CarFactory.Build(CarFactory.Get(S.car), PlayerColor, 1, true, "你", CurrentDef.th.night);
            Player.transform.SetParent(worldRoot.transform, true); RecolorPlayer();
            var pg = Grid(S.opp); Player.PlaceAt(pg.idx, pg.lane); Player.frozen = true; Cars.Add(Player);
            Cam.target = Player; Cam.Snap();
            FinishOrder.Clear(); RaceTime = 0; Countdown = 4.2f; lastCount = 5; resultsT = -1;
            Scene.SetLights(0, false);
            State = RaceState.Countdown;
            UI.ShowKeysHint();
        }

        public void ToMenu() { horn.Stop(); SetupShowroom(); }

        public void TogglePause()
        {
            if (State == RaceState.Paused) { State = prevState; Time.timeScale = 1; }
            else if (State == RaceState.Race || State == RaceState.Countdown || State == RaceState.Finished) { prevState = State; State = RaceState.Paused; Time.timeScale = 0; horn.Stop(); }
        }

        public void OnLap(CarController c)
        {
            if (c.lap == 0) return;
            if (c.lap < 1 || c.finished || State == RaceState.Countdown) return;
            float lt = RaceTime - c.lapStart; c.lapStart = RaceTime;
            if (c.bestLap < 0 || lt < c.bestLap) c.bestLap = lt;
            string key = "gale_best_" + CurrentDef.id;
            if (c.lap >= S.laps)
            {
                c.finished = true; c.finishTime = RaceTime; FinishOrder.Add(c);
                if (c.isPlayer)
                {
                    State = RaceState.Finished; resultsT = 3.5f;
                    var ai = c.gameObject.AddComponent<AIDriver>(); ai.Setup(1);
                    int pos = FinishOrder.Count;
                    UI.Msg(pos == 1 ? "冠軍！" : "FINISH", 3f); UI.Sub($"第 {pos} 名 · {RaceUI.Fmt(RaceTime)}", 3f);
                    PlaySfx(SfxBank.BeepHi, 0.8f);
                }
            }
            else if (c.isPlayer)
            {
                float old = PlayerPrefs.GetFloat(key, -1);
                bool rec = old < 0 || lt < old;
                UI.Sub((c.lap == S.laps - 1 ? "最後一圈！ " : $"第 {c.lap + 1} 圈 ") + "　單圈 " + RaceUI.Fmt(lt) + (rec ? "　★ 新紀錄" : ""), 2.6f);
                PlaySfx(SfxBank.BeepLo, 0.6f);
            }
            if (c.isPlayer && c.bestLap > 0) { float old = PlayerPrefs.GetFloat(key, -1); if (old < 0 || c.bestLap < old) { PlayerPrefs.SetFloat(key, c.bestLap); PlayerPrefs.Save(); } }
        }

        public List<CarController> Standings()
        {
            var l = new List<CarController>(Cars);
            l.Sort((a, b) =>
            {
                if (a.finished && b.finished) return a.finishTime.CompareTo(b.finishTime);
                if (a.finished) return -1; if (b.finished) return 1;
                return b.Progress().CompareTo(a.Progress());
            });
            return l;
        }

        void Update()
        {
            if (Track == null || Player == null) return;
            float dt = Time.deltaTime;
            if (RaceInput.Pause && State != RaceState.Menu && State != RaceState.Results)
            {
                if (State == RaceState.Paused && UI.CloseOverlay()) { } // 操作指南／車內視角設定開著時先關面板
                else TogglePause();
            }
            if (RaceInput.MuteMusic) { Music.muted = !Music.muted; UI.Sub(Music.muted ? "音樂已靜音" : "音樂開啟", 1.2f); }
            bool inRace = State == RaceState.Countdown || State == RaceState.Race || State == RaceState.Finished;
            if (RaceInput.NextSongKey || (inRace && RaceInput.NextSongPad)) Music.Next();
            // 換歌（手動、自動下一首）時同步設定；比賽中不跳出曲名提示，以免擋住畫面
            if (S.song != Music.song || S.bgm != Music.mode || S.order != Music.order)
            {
                S.song = Music.song; S.bgm = Music.mode; S.order = Music.order; Save();
            }
            bool racing = State == RaceState.Countdown || State == RaceState.Race || State == RaceState.Finished;
            if (racing && RaceInput.Camera) { Cam.mode = (Cam.mode + 1) % 3; UI.Sub(ChaseCamera.ModeNames[Cam.mode], 1f); }
            if (racing && RaceInput.Horn) { if (!horn.isPlaying) { horn.clip = SfxBank.Horn; horn.volume = 0.5f * S.sfx; horn.Play(); } } else if (horn.isPlaying) horn.Stop();

            // 反射探針定期更新
            probeT -= dt; if (probeT <= 0 && Scene != null && Scene.probe != null) { probeT = 1.5f; Scene.probe.transform.position = Player.transform.position + Vector3.up * 3; Scene.probe.RenderProbe(); }

            switch (State)
            {
                case RaceState.Menu:
                    Player.input = default; break;
                case RaceState.Countdown:
                    {
                        Countdown -= dt;
                        int n = Mathf.CeilToInt(Countdown - 0.2f);
                        if (n != lastCount && n <= 3 && n >= 1) { lastCount = n; UI.Msg(n.ToString(), 0.8f); PlaySfx(SfxBank.BeepLo, 0.8f); Scene.SetLights((4 - n) * 2 - 1, false); }
                        Player.input = new CarInput { throttle = RaceInput.Throttle };
                        foreach (var c in Cars) if (!c.isPlayer) c.input = new CarInput { throttle = 0.4f + 0.3f * Mathf.Sin(Time.time * 3 + c.number) };
                        if (Countdown <= 0.2f)
                        {
                            State = RaceState.Race; RaceTime = 0; UI.Msg("GO!", 0.9f); Rumble(0.45f, 0.45f, 0.3f); PlaySfx(SfxBank.BeepHi, 0.9f); Scene.SetLights(5, true);
                            foreach (var c in Cars) { c.frozen = false; c.lapStart = 0; c.input = default; }
                            Invoke(nameof(LightsOff), 2.5f);
                        }
                        break;
                    }
                case RaceState.Race:
                case RaceState.Finished:
                case RaceState.Results:
                    {
                        RaceTime += dt;
                        if (Player.ai == null)
                        {
                            var I = Player.input;
                            I.throttle = RaceInput.Throttle; I.brake = RaceInput.Brake; I.handbrake = RaceInput.Handbrake; I.nitro = RaceInput.Nitro;
                            I.steer = Mathf.Lerp(I.steer, RaceInput.Steer, 1 - Mathf.Exp(-dt * 10));
                            Player.input = I;
                            if (RaceInput.Reset && State == RaceState.Race) Player.ResetOnTrack();
                        }
                        foreach (var c in Cars) if (c.ai != null) c.ai.Drive(dt, true);
                        bool wrong = Vector3.Dot(Player.transform.forward, Track.tan[Player.idx]) < -0.3f && Player.speed > 3;
                        Player.wrongT = wrong ? Player.wrongT + dt : 0;
                        if (State == RaceState.Finished) { resultsT -= dt; if (resultsT <= 0) State = RaceState.Results; }
                        break;
                    }
            }
        }
        void LightsOff() { if (Scene != null) Scene.SetLights(0, false); }
    }

    public class FollowCamera : MonoBehaviour
    {
        void LateUpdate() { var c = Camera.main; if (c != null) transform.position = c.transform.position + c.transform.forward * 15 + Vector3.up * 15; }
    }

    public static class RaceBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Object.FindAnyObjectByType<GameManager>() != null) return;
            new GameObject("GaleRacing_GameManager").AddComponent<GameManager>();
        }
    }
}
