# 07 序列帧返工指南：从低清离散像素升级至高清连续像素动画风格

> **文档定位**：本文件为《血债》导入 Unity 6 URP 实机联调后的**美术风格升档工程手册**。当实机测试决定将当前的**低清离散像素风格（`low_discrete`）**变更为**高清连续像素动画风格（`hd_continuous`）**（提高精灵像素分辨率、倍增动画连续帧数）时，按本文档可直接一键重产全套序列帧，**零代码修改、零重新抽卡**，且游戏物理与场景比例保持 1:1 兼容。  
> **执行状态**：已完成 `--profile hd_continuous --all --out-dir design/spritesheets` 全量生产并锁定为当前正式工程基线（最新全量规格见 [`../gdd/04_Unity_Art_and_Rendering_Pipeline.md`](../gdd/04_Unity_Art_and_Rendering_Pipeline.md)）。  
> **前置工程基础**：[`Sprite_Sheet_Pipeline.md`](Sprite_Sheet_Pipeline.md) · [`tools/build_spritesheets.py`](../../tools/build_spritesheets.py) · [`tools/unity/BloodDebtSpriteSheetImporter.cs`](../../tools/unity/BloodDebtSpriteSheetImporter.cs)

---

## 1. 两套风格规格对比与返工触发条件

当前管线已默认输出第一版 `low_discrete` 资产（适合快节奏复古硬朗像素风，如《信使》《武士零》式读帧感）；若 Unity 联调中觉得角色细节糊或挥砍缺少丝滑拖尾，可随时切换至 `hd_continuous`（对标《死亡细胞》《神之亵渎 2》高清像素质感）：

| 维度 | 当前版本：`low_discrete`（低清离散像素） | 返工目标：`hd_continuous`（高清连续像素，推荐 2× 档） | 极限母版参考（3× 直出档） |
| :--- | :--- | :--- | :--- |
| **人类基准站高** | `64 px`（血奴 `52px`，血骑 `102px`） | **`128 px`**（血奴 `104px`，血骑 `204px`） | `192 px`（无降采样原片直出上限） |
| **Unity `PPU`** | **`32`**（站高 $= 2.0\text{ Units}$） | **`64`**（站高严格仍 $= 2.0\text{ Units}$） | `96`（站高严格仍 $= 2.0\text{ Units}$） |
| **常规动作帧数** | 循环 `5–6f` / 攻击 `5–7f` / 变身 `10f` | 循环 **`8–12f`** / 攻击 **`12–20f`** / 变身 `20f` | `12–24f` |
| **抽帧策略** | 极值稀疏抽帧（$\gamma = 0.58$）＋ 变长毫秒驻留 | **准均匀连续抽帧（$\gamma = 0.20$）** ＋ 仅顶点 `±1f` 吸附 | 均匀采样 |
| **降采样核** | `3×3 -> 1×1`（强保 1px 黑墨描边） | **`2×2 -> 1×1`**（细墨线＋保留布料褶皱层次） | `1×1`（关闭网格块合并） |
| **主色盘容量** | `16–20` 色（变身 `28` 色） | **`36–48` 色**（消除披风/盔甲色阶断带） | 48–64 色或原色赛璐珞 |
| **CLI 配置开关** | `--profile low_discrete`（默认） | **`--profile hd_continuous`** | 改 `supersample=1` |

---

## 2. 核心架构护城河：Unity 世界尺寸零返工不变量

为什么像素分辨率翻倍（`64px -> 128px`）后游戏里的碰撞体、移动速度、跳跃高度、地图 Tile 全都不用改？因为整套管线严格锁定了**世界单位不变量（World-Unit Invariant）**：

$$\frac{\text{TargetHeight}_{\text{px}}}{\text{PPU}} \equiv 2.0 \text{ Unity Units}$$

- 当 `build_spritesheets.py` 启用 `--profile hd_continuous` 时，脚本会自动把**全部 8 个实体的以下 5 个整数参数严格乘以 `2`**：
  1. `target_height_px`（如莫德凯 `64 -> 128`）
  2. `cell_w_px` / `cell_h_px`（如莫德凯 `144×104 -> 288×208`，仍保持严格偶数尺寸）
  3. `pivot_x_px` / `pivot_y_px`（如 `(72, 14) -> (144, 28)`，归一化 `pivot_norm` 保持一比特不变：`[0.5, 0.134615]`）
  4. `ppu_pixel`（`32 -> 64`）
  5. 输出 JSON 与 [`BloodDebtSpriteSheetImporter.cs`](../../tools/unity/BloodDebtSpriteSheetImporter.cs) 自动读取新 `ppu` 与新 `rect_unity`，刷新 `Sprite` 后角色在 Unity 世界中的几何外形、脚底接触点与攻击距离 **100% 不发生任何漂移**。

---

## 3. 现有 50 份原始 `.mp4` 母片的帧池与清晰度容量核算

在决定是否需要回到 Google Flow 重抽视频前，必须先核对现有本地 `.mp4` 母片的物理上限：

### 3.1 帧数上限核算（哪些免重抽、哪些有硬天花板？）
得益于前期将所有 Mixamo 参考片平滑拉伸至 `3.125s / 75f`，单次战斗动作在现有 `.mp4` 里拥有远超原速的密集时间采样池：

| 动作类别 | 原始 `.mp4` 总帧数 | 单周期真实原生帧池 | 升级 `hd_continuous` 建议帧数 | 是否需要重新生成视频？ |
| :--- | :---: | :---: | :---: | :--- |
| **单次战斗/受击/死亡**（莫德凯斩击/翻滚/跳跃/落地/受击/死亡、佛耶戈三连爪/咆哮、怪攻击/受击/死亡等 34 份） | `72–76f` | `72–76f`（等效原速 `30–75 FPS`！） | **`10–18f`**（余裕度 > `4×`） | **完全不需要** |
| **8 秒长片**（`blood_bat_{dive,death}`、`blood_priest_cast`） | `192f` | 有效动作区 `90–140f` | **`14–20f`** | **完全不需要** |
| **静态微动 Idle**（全 8 角色） | `72–192f` | 可取任意稳定呼吸窗 | **`8–12f`** | **完全不需要** |
| **高周期数奔跑/滞空循环**：<br>• `viego_anim_run`（6 周期 × 0.533s）<br>• `mordecai/viego_fall_idle`（4 周期）<br>• `blood_thrall_anim_run`（4 周期）<br>• `silver_sentinel/blood_knight_walk`（3 周期）<br>• `inquisitor_anim_walk`（2 周期） | `76f` | • `~12.5f / 周期`（23.4 FPS）<br>• `~18.8f / 周期`（26.8 FPS）<br>• `~18.8f / 周期`（23.5 FPS）<br>• `~25.0f / 周期`（22.7 FPS）<br>• `~37.5f / 周期`（28.8 FPS） | • `viego_run`: **`10–12f`**<br>• `fall_idle` / `thrall_run`: **`12f`**<br>• `walk`: **`12–16f`** | **12 帧档免重抽**；<br>仅当 `viego_run` 需要 `16+f` 时，才需用 `mixamo_to_omni_ref.py --cycles 3` 重生 |

### 3.2 分辨率上限核算（`640×360` 原片光学边界）
- 横屏 `640×360` 母片中，人物实际像素身高在 **`210px–332px`** 之间（竖屏 `idle`/`run` 为 `390px–450px`）：
  - **目标 `128px`（`2×` 升档，`PPU=64`）**：原始 `220px` 字符在 `2×` 超采样画布 `256px` 下基本等于 1:1 采样，再经 `2×2 -> 1×1` 保线块合并降至 `128px`，画面**零插值模糊、线条紧实锐利**，是现有母片的最优性价比返工档。
  - **目标 `192px`（`3×` 极限档，`PPU=96`）**：即目前每条视频已顺带保留的 `strips_hd/*_hd.png` 分辨率，适合追求手绘赛璐珞漫画风而非像素风。
  - **若未来需要 `256px+` 超大高清图集**：现有 `360p` 原片直接放大出现轻微插值软边，建议先在 `design/raw_assets/` 同级用 Google Flow 导出 `720p/1080p` 版本，或对 `strips_hd/` 接入超分节点（如 Real-ESRGAN Anime6B /waifu2x）后再跑 `build_spritesheets.py`。

---

## 4. 五大后处理算法模块的返工调优法则

在 [`tools/build_spritesheets.py`](../../tools/build_spritesheets.py) 中已预置上述返工开关；手工微调时遵循以下五条原则：

1. **抽帧算法：从“稀疏极值顿挫”切换为“准均匀连续流 + 引擎侧 Hitstop”**
   - `low_discrete` 采用较高显著度指数 `salience_gamma = 0.58`，刻意压缩中段过渡帧以强化 5 帧打击感。
   - 当帧数升至 `12–20` 帧时，过高 $\gamma$ 会导致挥刀快段帧密、起手偏疏且毫秒值跳跃。`hd_continuous` 自动将 `salience_gamma` 降至 **`0.20`**（接近等时间步进 `Frame-by-Frame`），仅由 `forward_reach` 顶点吸附保证 `±1f` 命中极值不丢。
   - **Unity 侧配合调整**：高帧率连续动画中，不要靠拉长单帧 `duration_ms` 表现重击停顿，而是在受击事件回调 `CombatFeedbackBus` 中直接冻结 `animator.speed = 0f` 持续 `0.04s–0.08s`（纯正 2D Hitstop）。
2. **降采样核：从 `3×3` 降阶至 `2×2`（或 `1×1`）**
   - `downsample_nxn_ink_preserving(hd_cell, factor=2)` 将实体判定阈值调整为半块占优（`>= 2/4` 子像素）且将墨线保底门槛放宽为 `>= 1/4` 边缘黑点，在 `128px` 下既不断线也不会像 `3×3` 那样把高分辨率内线涂得过粗。
3. **CIELAB 主色盘扩容：`16–20` 色 $\rightarrow$ `36–48` 色**
   - 64px 小人用 16 色显得硬朗紧凑；但升至 128px 后大面积风衣与白袍若仍只有 16 色，会出现明显的块状阶梯断层（Color Banding）。升档时同步把 `palette_size` 扩至 `36–48` 色，仍保持 `2 墨线槽 + 3 高饱和高亮槽` 结构，避免帧间色调闪烁。
4. **法线贴图同步升阶双路径**
   - **路径 A（零显卡实时计算，已内置）**：`generate_normal_map(..., target_height_px)` 已将欧氏距离场圆顶半径绑定为 `dome_radius = 9.0 * max(1.0, target_height_px / 64.0)`（`128px` 时自动放大为 `18.0px`），避免人物中间平塌如硬纸板。
   - **路径 B（高阶 AI 语义法线）**：高分辨率下布料褶皱与面部立体感需求更高，可直接将已导出的高清晰度 **`strips_hd/*_hd.png`** 送入本地 RTX 5080 / Colab 上的 `NormalCrafter` 跑批处理法线，覆盖替代 `*_normal.png` 即可。
5. **Unity 6 URP 相机与大图集显存保护**
   - **Pixel Perfect Camera 升级**：在 `PixelPerfectCamera` 中将参考分辨率由 `320×180` / `480×270` 上调为 **`640×360`**（1080p 恰好 `3×` 整倍放大，4K 恰好 `6×` 整倍放大），配合 `PPU = 64` 保持角色在屏幕中的占比绝对不变。
   - **单张图集宽度超限预防**：在 `hd_continuous` 下，莫德凯 `transform`（若设 20 帧 × `288px` = `5760px` 宽）会超过部分移动 GPU 或 Unity 默认 `Max Texture Size = 2048/4096` 限制。
     - 解法 1：Unity 导入图集时若宽超 `4096`，在 Importer 或 Inspector 中将 `maxTextureSize` 设为 **`8192`**；
     - 解法 2（更稳妥）：直接导入各动作独立的 **`strips_pixel/<clip_id>.png`**（单条最宽不超过 `5760px`，常规 `12×288=3456px`），在 Unity 内部交由 `SpriteAtlas`（开启 `Tight Packing = false`、`Padding >= 4`）自动打成 `2048×2048` 多页纹理图集。

---

## 5. 一键返工标准作业程序（SOP）

当决定正式切换至高清连续像素动画风格时，按以下 4 步无痛迁移（不会覆盖现有的 [`design/spritesheets/`](../../design/spritesheets)）：

```bash
# Step 1：先针对单个角色跑 --profile hd_continuous 看 QA 审片表与真速 GIF 手感
.venv/bin/python3 tools/build_spritesheets.py --profile hd_continuous --entity mordecai silver_sentinel blood_priest

# Step 2：检查无误后全量生成全部 8 实体（输出至 design/spritesheets_hd_continuous/）
.venv/bin/python3 tools/build_spritesheets.py --profile hd_continuous --all

# Step 3：若个别动作想再细调帧数或节奏（如把某连击改到 14 帧），微调后重跑单个实体
# （注意：可先复制 design/spritesheets/pipeline_manifest.json 或在脚本参数里微调）

# Step 4：用 design/spritesheets_hd_continuous/<id>/*_atlas_pixel.{png,json} + *_normal.png
# 替换 Unity 中 Assets/_Project/Art/Spritesheets/<id>/ 的对应文件，在顶部菜单点击：
# Blood Debt -> Sprites -> Import All Sprite Atlases
```
