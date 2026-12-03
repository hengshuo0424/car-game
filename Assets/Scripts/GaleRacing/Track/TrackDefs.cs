using UnityEngine;

namespace GaleRacing
{
    public class Theme
    {
        public Color skyTint, skyGround, fog, sun, ambSky, ambEquator, ambGround, road, smoke, dust, skid;
        public float fogStart, fogEnd, sunIntensity, sunPitch, sunYaw, atmosphere = 1f, skyExposure = 1.3f, bloom = 0.6f, postExposure = 0f, sunSize = 0.04f;
        public string ground, wall;
        public bool night, snow;
    }

    public class TrackDef
    {
        public string id, name, en, desc;
        public float mu;
        public Vector3[] pts; // (x, 高度, z)
        public Theme th;
        /// <summary>在髮夾彎內側頂點前放跳坡（走內線可以飛越彎心）。</summary>
        public bool jumps;
        /// <summary>山道切彎：髮夾彎內側護欄缺口＋落葉山坡（可從上層路面飛越彎心落到下層路面）。</summary>
        public bool cutJumps;
        /// <summary>每個彎前立「いろは」字牌。</summary>
        public bool iroha;
        /// <summary>不設護欄（山道風格）：開出路面會滑下山坡，低於路面 8 m 自動重置。</summary>
        public bool noWalls;
        /// <summary>改用山道鋼製護欄（W 型鋼板＋立柱），通常搭配 noWalls。</summary>
        public bool guardrail;
    }

    public static class TrackDefs
    {
        static Color H(string s) => ProcTex.Hex(s);
        static Vector3[] P(float[,] a) { var r = new Vector3[a.GetLength(0)]; for (int i = 0; i < r.Length; i++) r[i] = new Vector3(a[i, 0], a[i, 2], a[i, 1]); return r; }

        public static readonly TrackDef[] All =
        {
            new TrackDef {
                id = "valley", name = "綠野環道", en = "GREEN VALLEY", desc = "陽光草原・起伏丘陵", mu = 1f,
                pts = P(new float[,] { { 0, -250, 0.5f }, { 150, -262, 0.6f }, { 262, -222, 2 }, { 305, -120, 4 }, { 285, 0, 6 }, { 205, 45, 6.5f }, { 150, 112, 4.5f }, { 205, 190, 3 }, { 150, 272, 2 }, { 30, 285, 1.2f }, { -85, 245, 1 }, { -125, 145, 3 }, { -222, 112, 5 }, { -292, 22, 4 }, { -272, -122, 2 }, { -180, -225, 0.8f } }),
                th = new Theme { skyTint = H("#7fb3ff"), skyGround = H("#6d8a55"), fog = H("#cfe4f7"), fogStart = 180, fogEnd = 1400, sun = H("#fff1d6"), sunIntensity = 1.6f, sunPitch = 48, sunYaw = -30,
                    ambSky = H("#bcd8ff"), ambEquator = H("#a7b99a"), ambGround = H("#4d6a2e"), ground = "grass", road = H("#3a3d42"), wall = "redwhite", smoke = H("#e8e8e8"), dust = H("#8a7a55"), skid = H("#151515"), bloom = 0.5f }
            },
            new TrackDef {
                id = "desert", name = "沙漠峽谷", en = "DESERT CANYON", desc = "夕陽黃沙・高低落差大", mu = 0.96f,
                pts = P(new float[,] { { 0, -300, 1 }, { 200, -300, 2 }, { 330, -230, 6 }, { 352, -100, 12 }, { 262, -20, 15 }, { 300, 90, 14 }, { 380, 180, 10 }, { 300, 300, 6 }, { 140, 292, 4 }, { 60, 180, 6 }, { -40, 120, 9 }, { -160, 200, 8 }, { -300, 180, 5 }, { -340, 40, 3 }, { -262, -80, 3 }, { -300, -200, 2 }, { -180, -300, 1 } }),
                th = new Theme { skyTint = H("#ff9a55"), skyGround = H("#a0642f"), fog = H("#f0b07a"), fogStart = 160, fogEnd = 1300, sun = H("#ffbf7a"), sunIntensity = 1.8f, sunPitch = 16, sunYaw = 140, atmosphere = 2.2f,
                    ambSky = H("#ffcf99"), ambEquator = H("#e0a070"), ambGround = H("#8a5428"), ground = "sand", road = H("#4a4440"), wall = "concrete", smoke = H("#efe0c8"), dust = H("#c9995e"), skid = H("#221a14"), bloom = 0.7f }
            },
            new TrackDef {
                id = "city", name = "霓虹城市", en = "NEON CITY", desc = "午夜街道・直角彎道", mu = 1f,
                pts = P(new float[,] { { 0, -200, .4f }, { 150, -200, .4f }, { 190, -180, .4f }, { 200, -140, .4f }, { 200, -40, .4f }, { 220, 0, .4f }, { 260, 10, .4f }, { 330, 10, .4f }, { 360, 40, .4f }, { 360, 180, .4f }, { 330, 210, .4f }, { 180, 210, .4f }, { 140, 190, .4f }, { 130, 150, .4f }, { 110, 110, .4f }, { 60, 100, .4f }, { -60, 100, .4f }, { -100, 120, .4f }, { -110, 170, .4f }, { -130, 210, .4f }, { -170, 220, .4f }, { -280, 220, .4f }, { -310, 190, .4f }, { -310, -160, .4f }, { -280, -200, .4f }, { -150, -200, .4f } }),
                th = new Theme { skyTint = H("#1b1240"), skyGround = H("#0a0812"), fog = H("#160f33"), fogStart = 90, fogEnd = 750, sun = H("#9fb4ff"), sunIntensity = 0.35f, sunPitch = 40, sunYaw = 60, atmosphere = 0.4f, skyExposure = 0.25f, sunSize = 0.02f,
                    ambSky = H("#3a3a8a"), ambEquator = H("#2a1f4a"), ambGround = H("#100c18"), ground = "city", road = H("#25262c"), wall = "neon", night = true, smoke = H("#9a9ab8"), dust = H("#555555"), skid = H("#0a0a0a"), bloom = 1.4f, postExposure = 0.3f }
            },
            new TrackDef {
                id = "snow", name = "雪山險道", en = "SNOW PEAK", desc = "冰雪路面・抓地力低", mu = 0.8f,
                // 起終點直線（15 → 0 → 1）三點同一條 z，避免起跑區與預覽圖出現 S 形抖動
                pts = P(new float[,] { { 0, -235, 2 }, { 60, -235, 2.4f }, { 120, -235, 3 }, { 232, -205, 6 }, { 285, -110, 10 }, { 242, -15, 13 }, { 268, 80, 15 }, { 200, 170, 13 }, { 85, 165, 10 }, { 20, 232, 8 }, { -90, 262, 7 }, { -200, 205, 6 }, { -196, 95, 8 }, { -262, 10, 6 }, { -302, -100, 4 }, { -228, -205, 3 }, { -110, -235, 2 }, { -55, -235, 2 } }),
                th = new Theme { skyTint = H("#a9c4e6"), skyGround = H("#dfe8f2"), fog = H("#e2eaf3"), fogStart = 110, fogEnd = 950, sun = H("#ffffff"), sunIntensity = 1.3f, sunPitch = 35, sunYaw = 210,
                    ambSky = H("#e8f0ff"), ambEquator = H("#cfdaea"), ambGround = H("#b9c8da"), ground = "snow", road = H("#4a4d55"), wall = "bluewhite", snow = true, smoke = Color.white, dust = Color.white, skid = H("#2a2e36"), bloom = 0.4f, postExposure = -0.2f }
            },
            // ---------- 多彎道技術賽道 ----------
            new TrackDef {
                id = "touge", name = "夕陽山路", en = "SUNSET TOUGE", desc = "連續髮夾彎・爬坡下坡", mu = 0.97f,
                pts = P(new float[,] { { 0, -320, 2 }, { 80, -320, 2.5f }, { 160, -320, 3 }, { 250, -300, 4 }, { 300, -240, 6 }, { 290, -170, 8 }, { 230, -140, 10 }, { 150, -150, 12 }, { 90, -110, 14 }, { 110, -50, 16 }, { 190, -40, 18 }, { 260, -10, 20 }, { 280, 60, 22 }, { 230, 110, 24 }, { 160, 100, 25 }, { 100, 140, 26 }, { 60, 210, 27 }, { -20, 240, 27 }, { -100, 210, 26 }, { -130, 140, 24 }, { -195, 105, 22 }, { -262, 125, 20 }, { -305, 70, 17 }, { -280, 10, 14 }, { -210, -20, 12 }, { -180, -90, 9 }, { -240, -150, 7 }, { -280, -220, 5 }, { -230, -290, 3 }, { -130, -320, 2 }, { -60, -320, 2 } }),
                th = new Theme { skyTint = H("#ff9a6b"), skyGround = H("#5c6a3c"), fog = H("#f2b48a"), fogStart = 150, fogEnd = 1200, sun = H("#ffc48a"), sunIntensity = 1.5f, sunPitch = 12, sunYaw = 250, atmosphere = 1.9f,
                    ambSky = H("#ffc9a0"), ambEquator = H("#c99a72"), ambGround = H("#4f5a2e"), ground = "grass", road = H("#37393e"), wall = "redwhite", smoke = H("#ece4dc"), dust = H("#7d6a48"), skid = H("#151515"), bloom = 0.75f }
            },
            new TrackDef {
                id = "harbor", name = "港灣夜城", en = "HARBOR NIGHT", desc = "直角彎＋減速彎・技術型街道", mu = 1f,
                pts = P(new float[,] { { 0, -220, .4f }, { 110, -220, .4f }, { 160, -212, .4f }, { 185, -185, .4f }, { 190, -120, .4f }, { 205, -90, .4f }, { 235, -82, .4f }, { 285, -80, .4f }, { 318, -62, .4f }, { 325, -20, .4f }, { 322, 60, .4f }, { 300, 92, .4f }, { 262, 100, .4f }, { 215, 92, .4f }, { 185, 110, .4f }, { 178, 150, .4f }, { 160, 185, .4f }, { 120, 195, .4f }, { 40, 195, .4f }, { 5, 180, .4f }, { -5, 140, .4f }, { -15, 100, .4f }, { -45, 85, .4f }, { -110, 85, .4f }, { -145, 105, .4f }, { -155, 150, .4f }, { -180, 185, .4f }, { -225, 192, .4f }, { -275, 180, .4f }, { -300, 145, .4f }, { -305, 60, .4f }, { -300, -150, .4f }, { -285, -195, .4f }, { -245, -218, .4f }, { -130, -220, .4f }, { -60, -220, .4f } }),
                th = new Theme { skyTint = H("#0d1b3a"), skyGround = H("#05080f"), fog = H("#0b1a30"), fogStart = 90, fogEnd = 760, sun = H("#a8c4ff"), sunIntensity = 0.3f, sunPitch = 35, sunYaw = 300, atmosphere = 0.4f, skyExposure = 0.22f, sunSize = 0.02f,
                    ambSky = H("#2d4a8a"), ambEquator = H("#1d2a48"), ambGround = H("#0a0e18"), ground = "city", road = H("#23262d"), wall = "neon", night = true, smoke = H("#9aa8c8"), dust = H("#555555"), skid = H("#0a0a0a"), bloom = 1.3f, postExposure = 0.3f }
            },
            new TrackDef {
                id = "redrock", name = "紅岩蛇道", en = "RED ROCK SERPENT", desc = "連續 S 彎・節奏型", mu = 0.95f,
                pts = P(new float[,] { { 0, -260, 1 }, { 90, -260, 1.5f }, { 180, -250, 2 }, { 250, -205, 3 }, { 268, -140, 5 }, { 242, -75, 7 }, { 268, -10, 9 }, { 242, 55, 10 }, { 262, 115, 11 }, { 220, 160, 11 }, { 150, 150, 10 }, { 80, 125, 9 }, { 10, 152, 8 }, { -60, 125, 8 }, { -130, 152, 7 }, { -200, 125, 6 }, { -262, 95, 5 }, { -292, 30, 4 }, { -262, -35, 4 }, { -290, -100, 3 }, { -255, -160, 2 }, { -200, -225, 1.5f }, { -110, -260, 1 }, { -50, -260, 1 } }),
                th = new Theme { skyTint = H("#ffb27a"), skyGround = H("#9a4f2a"), fog = H("#f3b88a"), fogStart = 170, fogEnd = 1350, sun = H("#fff0d8"), sunIntensity = 1.9f, sunPitch = 50, sunYaw = 30, atmosphere = 1.6f,
                    ambSky = H("#ffd2a8"), ambEquator = H("#e09060"), ambGround = H("#8a4020"), ground = "sand", road = H("#4a403b"), wall = "concrete", smoke = H("#f0dcc4"), dust = H("#c98a55"), skid = H("#221a14"), bloom = 0.6f }
            },
            // ---------- 山道挑戰：連續 U 彎＋內線跳坡（靈感來自日本伊呂波坂的連續髮夾彎，原創路線） ----------
            new TrackDef {
                // 下坡髮夾彎梯（參考日光伊呂波坂下山路線的特色，原創路線）：
                // 山頂起跑 → 五個陡降髮夾彎（每個彎內下降約 6 m）→ 外圍長坡爬回山頂。
                // 髮夾彎內側護欄有缺口、彎心是鋪滿落葉的山坡：走內線可以飛越彎心落到下一層路面，但落葉很滑。
                id = "hundred", name = "百折坂", en = "HUNDRED BENDS", desc = "下坡五連髮夾・護欄缺口飛越彎心", mu = 0.98f, cutJumps = true, iroha = true, noWalls = true, guardrail = true,
                pts = P(new float[,] {
                    { -120, 125, 66 }, { -60, 125, 66 }, { 0, 125, 66 }, { 60, 125, 65.5f },
                    { 100, 124.5f, 65 }, { 126, 120, 64.8f }, { 138, 108.5f, 64.5f }, { 142, 92.5f, 64 }, { 138, 76.5f, 63.7f }, { 126, 65, 63.3f }, { 100, 60.5f, 63 },
                    { 60, 60, 62 }, { 0, 60, 61 }, { -60, 60, 60 }, { -130, 60, 59 },
                    { -144, 54, 58 }, { -150, 40, 56 }, { -144, 26, 54 }, { -130, 20, 53 },
                    { -60, 20, 52 }, { 0, 20, 51 }, { 60, 20, 50 }, { 130, 20, 48.5f },
                    { 144, 14, 47.5f }, { 150, 0, 45.5f }, { 144, -14, 43.5f }, { 130, -20, 42.5f },
                    { 60, -20, 41.5f }, { 0, -20, 40.5f }, { -60, -20, 39.5f }, { -130, -20, 38 },
                    { -144, -26, 37 }, { -150, -40, 35 }, { -144, -54, 33 }, { -130, -60, 32 },
                    { -60, -60, 31 }, { 0, -60, 30 }, { 60, -60, 29 }, { 130, -60, 27.5f },
                    { 144, -66, 26.5f }, { 150, -80, 24.5f }, { 144, -94, 22.5f }, { 130, -100, 21.5f },
                    { 60, -100, 20.5f }, { 0, -100, 19.5f }, { -60, -100, 18.5f }, { -130, -100, 17 },
                    { -144, -106, 16 }, { -150, -120, 14 }, { -144, -134, 12 }, { -130, -140, 11 },
                    { -60, -140, 10 }, { 0, -140, 9 }, { 60, -140, 8 }, { 130, -140, 7 },
                    { 190, -160, 7 }, { 200, -210, 8 }, { 150, -245, 10 }, { 40, -255, 13 }, { -80, -250, 17 }, { -200, -225, 22 },
                    { -275, -160, 28 }, { -300, -60, 35 }, { -298, 40, 43 }, { -275, 100, 52 }, { -230, 128, 60 }, { -180, 125, 64 } }),
                th = new Theme { skyTint = H("#79aef2"), skyGround = H("#6a7d45"), fog = H("#e6dccb"), fogStart = 170, fogEnd = 1300, sun = H("#ffe2b0"), sunIntensity = 1.6f, sunPitch = 30, sunYaw = 120, atmosphere = 1.4f,
                    ambSky = H("#c4dcff"), ambEquator = H("#c9a37a"), ambGround = H("#6a4a24"), ground = "grass", road = H("#3a3c41"), wall = "redwhite", smoke = H("#e8e8e8"), dust = H("#8a5a2a"), skid = H("#151515"), bloom = 0.55f }
            },
            new TrackDef {
                id = "misty", name = "雲霧峠", en = "MISTY PASS", desc = "上坡連彎＋下坡髮夾・濃霧・護欄缺口飛越彎心", mu = 0.94f, cutJumps = true, iroha = true,
                pts = P(new float[,] {
                    { -40, -260, 2 }, { 40, -260, 2.5f }, { 120, -260, 4 }, { 200, -260, 6 },
                    { 220, -252, 6.5f }, { 228, -232, 7 }, { 220, -212, 7.5f }, { 200, -204, 8 }, { 90, -204, 11 },
                    { 70, -196, 11.5f }, { 62, -176, 12 }, { 70, -156, 12.5f }, { 90, -148, 13 }, { 200, -148, 16 },
                    { 220, -140, 16.5f }, { 228, -120, 17 }, { 220, -100, 17.5f }, { 200, -92, 18 }, { 90, -92, 21 },
                    { 70, -84, 21.5f }, { 62, -64, 22 }, { 70, -44, 22.5f }, { 90, -36, 23 }, { 190, -36, 25 },
                    { 240, -5, 26 }, { 250, 50, 27 }, { 215, 100, 28 }, { 140, 110, 29 }, { 70, 140, 29 }, { 0, 110, 29 }, { -70, 140, 29 }, { -140, 110, 28 }, { -210, 125, 27 },
                    { -258, 75, 26 }, { -262, 15, 25 }, { -230, -18, 24 }, { -160, -20, 22.5f }, { -90, -20, 21.5f },
                    { -70, -28, 20 }, { -62, -48, 18 }, { -70, -68, 16 }, { -90, -76, 15.5f }, { -250, -76, 12.5f },
                    { -270, -84, 11.5f }, { -278, -104, 9.5f }, { -270, -124, 7.5f }, { -250, -132, 7 }, { -90, -132, 6 },
                    { -70, -140, 5 }, { -62, -160, 3.5f }, { -70, -180, 2.2f }, { -90, -188, 2 }, { -250, -188, 2 },
                    { -275, -198, 2 }, { -286, -224, 2 }, { -275, -250, 2 }, { -250, -260, 2 }, { -160, -260, 2 }, { -100, -260, 2 } }),
                th = new Theme { skyTint = H("#8a9bb0"), skyGround = H("#55604a"), fog = H("#b8c2cc"), fogStart = 45, fogEnd = 420, sun = H("#e8eef8"), sunIntensity = 0.9f, sunPitch = 25, sunYaw = 200, atmosphere = 0.8f, skyExposure = 0.9f,
                    ambSky = H("#c0ccd8"), ambEquator = H("#98a4a0"), ambGround = H("#4a5440"), ground = "grass", road = H("#34373c"), wall = "bluewhite", smoke = H("#dfe4ea"), dust = H("#6a6a58"), skid = H("#121212"), bloom = 0.45f, postExposure = -0.1f }
            },        };
    }
}
