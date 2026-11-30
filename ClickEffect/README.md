# ClickFx(Unity ParticleSystem)

## 使用方式
1. 把 `Assets/ClickFx` 整個資料夾複製到你的 Unity 專案的 `Assets/` 內。
2. 選單 **Tools ▸ Click FX ▸ Build Prefabs**
   → 產生 `Prefabs/ClickFx.prefab`、`Prefabs/DragFx.prefab` 與 `Materials/*.mat`。
3. 選單 **Tools ▸ Click FX ▸ Add Controller To Scene**
   → 場景中建立 `ClickFxController`(已自動指定兩個 prefab 與 `Click.wav`)。
4. 確認場景有 Main Camera,執行後點擊 / 按住拖曳即可。

## 全域設定(ClickFxBuilder.cs 最上方)
| 常數 | 值 | 說明 |
|---|---|---|
| `U` | 0.005 | 設計像素 → Unity 單位(整體 ×0.5,100px = 1 unit) |
| `SPEED` | 1.5 | 每個 ParticleSystem 的 Simulation Speed |
| `RECT_EXTRA` | 0.75 | RectangleStar 額外縮小 0.25 |

prefab 以「100px = 1 unit」製作,`ClickFxController` 會依相機把根物件縮放成螢幕像素大小(正交與透視相機皆可)。

## ClickFx.prefab(點擊時生成,約 2 秒後銷毀)
Glow01、Pulse01、Spin01、RectangleStar 四層已再縮小一半。
| 子物件 | 貼圖 | 混合 | Sheet(Texture Sheet Animation) | 生命週期(秒) | 大小(設計px) | 其他 |
|---|---|---|---|---|---|---|
| Glow01 | Glow01 | 疊加 | – | 0.35 | 30→115 ease-out | 金色、Alpha 0.9→0 |
| Pulse01 | Pulse01 | 疊加 | **4×3(12 格)**,正向 | 0.5 | 100 | 修正後的格線 |
| Spin01 | Spin01Tile01 | 透明 | 4×2,**反向** | 0.55 | 115 | 起始角 ±0.4rad,旋轉 1.6rad/生命週期 |
| RectangleStar | RectangleStar | 疊加 | 4×2,**反向** | 0.55 | 125×0.75 | |
| GlowRectangle | GlowRectangle | 疊加 | – | 0.45–0.8 | 8–16 | 12 片、ease-out 飛散 60–150px、下墜、自轉 |
| CuteStarGold | CuteStarGoldTile | 透明 | 4×4,**反向** | 0.6–0.85 | 17–30(×1.15→0.85) | 6 顆均分方向、飛散 70–130px、下墜 |

## DragFx.prefab(由 ClickFxController 常駐)
| 子物件 | 說明 |
|---|---|
| TrailerGold | 貼圖 TrailerGold.png(由原 TrailerBlue 重新上色:奶白色核心、較窄的淡金色光暈,配合實機截圖),疊加,World Space。程式以 `Emit(EmitParams)` 指定位置、旋轉、長度(移動距離×2.4,限制 40–150px)、粗細 23px;生命週期 0.35s,長度 ×1→0.5、粗細 ×1→0.6、Alpha 1→0 |
| CuteStarGold_Drag | 拖曳時每移動約 14px 產生一顆,4×4 **反向**,大小 13–22,飛散 10–34px,World Space |

## 注意
- **沒有在 Unity 中實際執行驗證**,請依下列項目檢查:
  - Texture Sheet Animation 的播放順序(預期由左上、逐列向下);若某層看起來方向相反,改 `Sheet(...)` 的 reverse 參數。
  - 拖尾方向若相反,把 `ClickFxController.rotationSign` 改成 `-1`。
- 原遊戲材質用自製 shader `Rhaon/Particles/Particle`,不在包內。這裡以內建 `Legacy Shaders/Particles/Additive`、`Alpha Blended` 替代(URP 專案改用 `Universal Render Pipeline/Particles/Unlit`,URP 路徑尚未驗證)。若你有原 shader,把 `Mat()` 內的 shader 與屬性換掉即可。
- 原資料的 `TrailerGold` 材質引用的是藍色的 `TrailerBlue` 貼圖,所以我依實機截圖重新上色成 `TrailerGold.png`(奶白核心 + 淡金光暈),不再用頂點色染色。
- 所有數值來自網頁版的推測,不是原始參數。
- 控制器使用舊版 `Input`;若專案只啟用新 Input System,需改寫 `Update()` 的輸入。
