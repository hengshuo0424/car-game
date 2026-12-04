# 疾風賽道 3D（GaleRacing）

用 Unity 6（URP）做的 3D 街機賽車遊戲。車輛、賽道、介面、音效和背景音樂都由程式即時產生，不需要外部美術素材。

**▶ 線上直接玩：** https://hengshuo0424.github.io/car-game/（用電腦瀏覽器開啟，支援鍵盤與遊戲手把）

## 特色
- 多款車輛（街車、肌肉車、GT 賽車、方程式），可選顏色、看性能數據
- 多條賽道，包含連續髮夾彎、跳台捷徑的山路
- 物理懸吊、輪胎抓地、6 速變速箱、VTEC、排氣回火
- 即時合成的引擎、煞車、回火聲，以及 Eurobeat 風格的背景音樂
- 鍵盤或遊戲手把（支援震動）

## 操作
| 動作 | 鍵盤 | 手把 |
| --- | --- | --- |
| 油門 / 煞車 | W / S 或 ↑ / ↓ | RT / LT |
| 轉向 | A / D 或 ← / → | 左搖桿 |
| 手煞車 | 空白鍵 | A |
| 氮氣 | Shift | B / RB |
| 切換視角 | C | Y |
| 回到賽道 | R | Back / View |
| 喇叭 | H | 按下左搖桿 |
| 換歌 / 靜音 | N / M | — |
| 暫停 | Esc 或 P | Start |

（完整操作說明請在遊戲的暫停選單中查看。）

## 自己建置網頁版
1. 在 Unity Hub 為 Unity 6000.6.11f1 加裝 **WebGL Build Support** 模組
2. 用 Unity 開啟專案，選單 **GaleRacing ▸ 建置網頁版（WebGL → docs）**
3. 輸出會放在 `docs/`，推上 GitHub 後由 GitHub Pages 直接提供

## 授權與來源
- 中文字型：[Noto Sans TC](https://github.com/notofonts/noto-cjk)，SIL Open Font License 1.1（授權全文見 `Assets/Resources/Fonts/NotoSansTC-OFL-LICENSE.txt`）
