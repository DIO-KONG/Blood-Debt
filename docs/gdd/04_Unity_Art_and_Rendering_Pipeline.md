# 04 Unity 6 美术资产与渲染管线（Art Inventory, URP 2D & Procedural VFX/Audio）

> **文档定位**：本文件为《血债》（*Blood Debt*）现行游戏企划第 4 卷，登记当前仓库内全部已验收入库的 **HD 连续像素（`PPU=64`）美术资产总账**，确立 Unity 6 URP 2D 的像素完美导入、8 层渲染栈、防砖缝 SpriteAtlas V2 预构建规则、提灯/狂暴双态动态光影与 Volume 导演系统，并规划**缺失 VFX 与音频的程序化/CC0 自动化补齐管线**（不再依赖额外人工抽卡）。  
> **活跃工具手册**：[`../pipelines/Sprite_Sheet_Pipeline.md`](../pipelines/Sprite_Sheet_Pipeline.md) · [`../pipelines/HD_Continuous_Pixel_Rework_Guide.md`](../pipelines/HD_Continuous_Pixel_Rework_Guide.md) · [`../pipelines/Roguelike_Map_and_Tilemap_Pipeline.md`](../pipelines/Roguelike_Map_and_Tilemap_Pipeline.md)

---

## 1. 已就绪 HD 美术资产总账（Verified Inventory · `PPU=64`）

### 1.1 角色与敌人 HD 序列帧总表（全 `8` 实体 · `50` 动作 · `583` 帧）
所有精灵均已锁定 **`PPU = 64`**、偶数单格尺寸与非均匀 `frame_durations_ms`，并随附切线空间法线贴图（`*_atlas_pixel_normal.png`）与 Unity 一键导入脚本 [`tools/unity/BloodDebtSpriteSheetImporter.cs`](../../tools/unity/BloodDebtSpriteSheetImporter.cs)：

| 实体 ID | 角色归属 | `PPU` | 单格尺寸（px） | 轴心 `pivot_norm` | 图集分辨率（px） | 动作 / 帧数 | 已就绪动作列表 |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :--- |
| **`mordecai`** | 主角 · 持灯猎人 | `64` | `288 × 208` | `(0.5, 0.134615)` | `5760 × 3120` | `15 / 177` | `idle`, `run`, `slash_a`, `slash_b`, `shoot`, `roll`, `fall_to_roll`, `jump`, `fall_idle`, `land`, `hit`, `death`, `interact`, `reload`, `transform` |
| **`viego`** | 主角 · 狂暴疯王 | `64` | `352 × 256` | `(0.5, 0.109375)` | `5280 × 3072` | `12 / 130` | `idle`, `run`, `claw_1`, `claw_2`, `claw_3`, `jump`, `fall_idle`, `land`, `hit`, `death`, `roar`, `dash` |
| **`blood_thrall`** | P0 · 血奴杂兵 | `64` | `256 × 192` | `(0.5, 0.145833)` | `3328 × 960` | `5 / 57` | `idle`, `run`, `attack`, `hit`, `death` |
| **`inquisitor`** | P0 · 教廷火铳手 | `64` | `288 × 208` | `(0.5, 0.134615)` | `3744 × 1040` | `5 / 55` | `idle`, `walk`, `shoot`, `hit`, `death` |
| **`silver_sentinel`** | P0 · 圣银重盾卫兵 | `64` | `288 × 208` | `(0.5, 0.134615)` | `3744 × 832` | `4 / 48` | `idle`, `walk`, `attack`, `death` |
| **`blood_knight`** | P1 · 重甲血骑精英 | `64` | `448 × 336` | `(0.5, 0.107143)` | `5824 × 1344` | `4 / 48` | `idle`, `walk`, `cleave`, `death` |
| **`blood_bat`** | P1 · 血蝠斥候 | `64` | `320 × 256` | `(0.5, 0.5)` | `4160 × 768` | `3 / 38` | `hover`, `dive`, `death` |
| **`blood_priest`** | P2 · 猩红血祭司 | `64` | `320 × 256` | `(0.5, 0.109375)` | `6400 × 512` | `2 / 30` | `idle`, `cast` |

- **索引真值文件**：[`design/spritesheets/pipeline_manifest.json`](../../design/spritesheets/pipeline_manifest.json) 与各实体目录下 `*_atlas_pixel.json`。

### 1.2 地图、视差背景与通用交互物总表（[`design/tilesets/`](../../design/tilesets/tileset_manifest.json) 共 `81` 份 HD 资产）

| 分组 | 目录路径 | 文件数 | 核心内容与世界尺寸契约（`1 Unit = 64 px`） |
| :--- | :--- | :---: | :--- |
| **跨主题通用套件** | `design/tilesets/common/` | `19` | • **猎人宝箱**：`prop_chest_{closed,opened,smashed}`（`64×48` / 开箱 `64×64`，`1.0 × 0.75 Units`）+ 法线<br>• **可撞碎重木门**：`prop_wooden_door_cracked`（`64×128`，`1.0 × 2.0 Units` 严丝合缝封堵 2 格门洞）+ `prop_wooden_door_debris`（`4×2` 共 `8` 块物理碎片）+ 法线<br>• **圣油祭坛**：`prop_sacred_altar_idle`（`192×192`，`3.0 × 3.0 Units`）+ 法线<br>• **结构与 AO**：`oneway_platform_sheet`（`5×1` 含独栋 `1×1`）、`chain_vertical_sheet`（`3×1`）、`floor_spikes_sheet`（`3×1`）、`bg_fake_ao_sheet`（`4×3` 共 `12` 张墙角暗影）及配套法线 |
| **Theme 01 外城** | `design/tilesets/t01_outer_wall/` | `18` | • `terrain_ruletile_47`（`512×384` · `8×6` · `empty_cells=0`）+ `terrain_fill_16`（`256×256`）+ 法线<br>• `bg_wall_plain_16`（`256×256` · `0.5×` 密砖）+ `bg_wall_panel_2x2`（`128×128` · `2×2`）+ 法线（明度比 `0.43`）<br>• `parallax_{far,mid}`（`1344×576` · `21:9` 无缝循环）<br>• `props/` 4 件（`banner`, `barrels_barricade`, `gallows`, `wall_lantern` + 法线） |
| **Theme 02 要塞** | `design/tilesets/t02_blood_fortress/` | `18` | • 47-RuleTile + 16 实心砖 + `0.5×` 暗墙/拱窗（明度比 `0.41`）+ `21:9` 视差（`1344×576`）<br>• `props/` 4 件（`brazier`, `clockwork_gears`, `tapestry`, `weapon_rack` + 法线） |
| **Theme 03 地窖** | `design/tilesets/t03_alchemical_crypt/` | `18` | • 47-RuleTile + 16 实心砖 + `0.5×` 暗墙/壁龛（明度比 `0.37`）+ `21:9` 视差（`1344×576`）<br>• `props/` 4 件（`alchemy_stand`, `hanging_cage`, `phosphor_lantern`, `sarcophagus` + 法线） |
| **QA 验片组** | `design/tilesets/previews/` | `7` | `qa_common_kit.png`、三主题 `qa_*_tileset.png` 及同框 `1:1` 莫德凯模拟光照测试图 `qa_*_mock_room.png` |
| **索引真值文件** | `design/tilesets/tileset_manifest.json` | `1` | 导出全部分割坐标、47-RuleTile 邻域掩码规范与色盘元数据（总计 **`81`** 文件） |

---

## 2. 像素完美导入规范与 URP 相机配置

### 2.1 纹理导入铁律（由 Editor Importer 强制锁定）
1. **统一像素比与滤波**：所有精灵与图块严格设为 **`spritePixelsPerUnit = 64`**、**`FilterMode.Point`**、`mipmapEnabled = false`、`textureCompression = TextureImporterCompression.Uncompressed`、`npotScale = TextureImporterNPOTScale.None`。
2. **超宽图集尺寸上限**：由于高清连续帧图集横向较宽（如 `blood_priest` 宽 `6400px`、`blood_knight` 宽 `5824px`、`mordecai` 宽 `5760px`），Albedo 与 Normal 贴图的 **`maxTextureSize` 必须设为 `8192`**（已在 `BloodDebtSpriteSheetImporter.cs` 中配置），严禁使用默认 `2048` 造成糊图。
3. **法线次级纹理绑定**：所有 `*_normal.png` 按 `TextureImporterType.NormalMap` 导入，并绑定至主精灵图集的 `secondarySpriteTextures`（Slot Name: **`_NormalMap`**）。

### 2.2 URP `PixelPerfectCamera` 与 Cinemachine 协同规则
- **组件路径**：使用 URP 原生 **`UnityEngine.Rendering.Universal.PixelPerfectCamera`**（正交相机，`allowHDR = true` 以支撑 Bloom，`allowMSAA = false`）。
- **核心参数**：
  - `assetsPPU = 64`
  - **推荐参考分辨率**：**`960 × 540`**（`1080p` 整 `2×`、`4K` 整 `4×`，同屏横跨 `15 × 8.44` 格，主角占屏高 `~24%`，动作细节极具张力）或 **`1280 × 720`**（备选宽视野档）；
  - **`gridSnapping = PixelSnapping`**（**不开启 `UpscaleRenderTexture`**，确保 URP 后处理按全屏原生分辨率锐利运行，避免 TMP 文本发虚）；
  - `cropFrame = Windowbox`（非整数倍分辨率屏幕上自动加黑边防拉伸破像素）。
- **Quality & Cinemachine 防抖约束**：
  - Project Quality Settings 强制关闭 `Anti-Aliasing = 0`、`Anisotropic Filtering = Disabled`；
  - `CinemachineCamera` 必须通过 Inspector Add Extension 添加 **`CinemachinePixelPerfect`**，防止与 PP Camera 每帧争夺正交大小。

---

## 3. 8 层渲染栈（Sorting Layers）与防砖缝图集管线

### 3.1 场景 8 层渲染栈

| Sorting Layer（由远及近） | 承载内容 | 视差流速 | 材质 / 光照策略 |
| :--- | :--- | :---: | :--- |
| `1. Parallax_Far` | 远景天象与古堡轮廓（`1344×576` 双联水平循环） | `0.10` | `Sprite-Unlit-Default`；仅受狂暴染色与外城闪电闪烁调制 |
| `2. Parallax_Mid` | 中景石拱、绞刑架、巨钟齿轮 | `0.35` | `Sprite-Unlit-Default`；保留自带空气透视冷雾与远近层次 |
| `3. Bg_Wall` | 室内 `bg_wall_plain_16` 与 `bg_wall_panel_2x2`（`0.5×` 密砖） | `1.00` | `Sprite-Lit-Default` + `_NormalMap`；明度已压至 `37%–43%` |
| `4. Bg_Props_And_AO` | `bg_fake_ao_sheet` 墙角暗影、主题装饰物 `props/*`、斜射光柱 | `1.00` | 装饰物受法线光照；Fake AO 与光柱分别走正片叠底 / 叠亮混合 |
| `5. Terrain_OneWay` | `oneway_platform_sheet` 单向木铁台与 `chain_vertical_sheet` 吊链 | `1.00` | `Sprite-Lit-Default` + `_NormalMap`（区分可穿透台与实心石墙） |
| `6. Terrain_Solid` | `terrain_ruletile_47` 实心石墙与 `floor_spikes_sheet` 地刺 | `1.00` | `Sprite-Lit-Default` + `_NormalMap`（砖缝凹陷 + `+Y` 顶部受光高光） |
| `7. Gameplay_Actors` | 宝箱/木门/祭坛、持久血迹贴花、脚底接触影、双主角与 6 类敌人 | `1.00` | `Sprite-Lit-Default` + `_NormalMap` + 自定义受击闪白/血嗅轮廓 Shader |
| `8. Fg_Weather_VFX` | 雨丝/火星/绿雾粒子、像素刀光枪火、URP Post-Processing Volume | `1.05` | 不受暗光吞噬，直接输出至高纯度 HDR / Bloom 通道 |

### 3.2 `SpriteAtlas V2` 预构建打包与防 Tilemap 缝隙规则
为根绝 Tilemap 移动时可能出现的 1px 亚像素裂隙，必须遵循以下导入与打包规则：
1. **开启打包模式**：在 `IPreprocessBuildWithReport` 与 Editor 工具中显式设置 `EditorSettings.spritePackerMode = SpritePackerMode.SpriteAtlasV2`（并在设置后回读验证不为 `Disabled`）。
2. **使用 `.spriteatlasv2` 预构建生成**：
   - 将切片后的各主题地形 Tile、`common/` 套件与独立条带放入 `Assets/_Project/Art/` 下，通过 **`SpriteAtlasAsset`（Editor）+ `SpriteAtlasImporter`** 生成 Built-in 图集（`includeInBuild = true`）；
   - 强制关闭 **`Tight Packing = false`**，设置 **`Padding >= 4`**，保持 `FilterMode.Point` 与 `Uncompressed`。
3. **显存回退机制**：当前全 8 实体完整横版图集最高宽度为 `6400px`（`blood_priest`）在桌面 GPU 上 `maxTextureSize = 8192` 可无压力直读；若后续需要导出到受限 4K GPU/WebGL 目标，可改用各实体 `strips_pixel/<clip_id>.png`（单条最宽 `<= 6400px`，常规仅 `2000–3500px`）交由 `SpriteAtlasV2` 自动拆包为 `2048×2048` 多页纹理。

---

## 4. URP 2D 动态光影与后处理导演系统（`MapLightingDirector`）

### 4.1 预检硬条件（Pre-Flight Guarantees）
- `UniversalRenderPipeline.asset.supportsHDR = true`（确保 Bloom 阈值与 Tonemapping 正常生效）；
- Main Camera 的 `UniversalAdditionalCameraData.renderPostProcessing = true`，`volumeLayerMask` 包含 Global Volume 所在 Layer；
- 运行时一切后处理数值渐变（如进入狂暴态切红、破门色差脉冲）必须修改实例化 **`volume.profile`**，且对每个修改参数显式设置 **`overrideState = true`**。

### 4.2 双形态光影与后处理对比表

| 视觉维度 | 莫德凯 · 持灯压制态 | 佛耶戈 · 狂暴接管态 |
| :--- | :--- | :--- |
| **全局底光 (`Global Light 2D`)** | 冷暗环境光 `Intensity = 0.20`（随主题微调冷靛/烟褐/铜绿底色），暗处敌人仅浮现高光眼眸点光源 | 提灯熄灭；切入冷紫暗红环境底光 `Intensity = 0.35`（提高全局对比度保证高速跑酷可见性） |
| **局部主光源** | 左手琥珀 `Point Light 2D`（半径 `5.5u`，强度呼吸微颤，照亮 `terrain` 与 `bg_wall` 法线凹凸）；墙面随机点缀稀疏暖光壁灯 | 主角自身散发微弱半径 `3.2u` 的猩红 `Point Light 2D` |
| **瞬时照明爆点** | 火铳开火触发 `0.06s` 半径 `10u` 高强橘白光闪照亮整段走廊；Theme 01 每 `12–18s` 触发惨白闪电全屏脉冲 | 摔灯爆裂与破门瞬间触发血焰脉冲；屏幕边缘朝终点方向显现低频脉动猩红指引光 |
| **Global Volume 后处理** | `Tonemapping = Neutral`，轻微 `Bloom (Threshold=0.95, Intensity=0.4)`，低强度冷黑 `Vignette (0.28)` | `ColorAdjustments` 拉高对比度 `+20` 与压低冷色饱和度；`Bloom` 增强血光溢彩；**随当前血量百分比呼吸脉动的猩红 `Vignette (0.38–0.58)`**；重击/破门触发 `0.08s` `ChromaticAberration (0.25)` 脉冲 |
| **2D 体积感细节** | 实墙内角 8 向 `bg_fake_ao_sheet` + 人物脚底随离地高度缩放的 Contact Shadow + 高窗斜射体积光柱 | 同左，叠加三主题独占前景色粒子（斜雨 / 火星灰烬 / 贴地炼金绿雾） |

---

## 5. 缺失资产的程序化补齐管线（VFX、Shader 与音频）

鉴于 [`design/raw_assets/vfx/`](../../design/raw_assets/vfx) 与 `Audio/` 目前为空，且本项目已全面进入程序化与引擎集成阶段，不再回退人工抽卡，全部缺失特效与音效采用以下低成本高质感自动化方案：

### 5.1 程序化像素 VFX + 自定义 2D Shader（双色带视觉规范）
保留纯正色彩对立法则：**黑火药圣银色带**（纯白芯 $\rightarrow$ 琥珀橘 $\rightarrow$ 烟灰） vs **卡斯坦因血焰色带**（粉白高光 $\rightarrow$ 霓虹猩红 $\rightarrow$ 凝血紫黑）。

| 资产 / 表现需求 | 实现载体 | 技术规范与视听设计 |
| :--- | :--- | :--- |
| **枪口爆闪 / 硝烟 / 贯通银弹 / 剑弧 / 血爪 / 碎灯环 / 沸血波纹** | **Python 像素 VFX 生成器 + 序列帧图集** | 编写 `tools/build_vfx.py`（`PPU=64`、`FilterMode.Point`、双色板硬量化），生成锐利 2D 像素序列图集直入 `Assets/_Project/Art/VFX/`，彻底规避半透明糊边与手绘缺失风险。 |
| **敌人受击闪白 & 血嗅轮廓高亮** | **自定义 URP 2D Lit Shader Graph** | 基于 `_MainTex` 与 `_NormalMap` 扩展：新增 `_FlashAmount`（受击首帧纯白/高亮红定格 `0.06s`）与 `_BloodScentOutline`（狂暴态自动为敌人与 `DestructibleDoor` 点亮 `1px` 猩红像素外描边）。 |
| **佛耶戈血影残影链** | **`AfterimageSpawner` + 池化 `SpriteRenderer`** | 疾跑（`N>=8`）与 `Dash` 期间每 `0.045s` 截取当前 `Sprite` 帧，生成纯色渐变（亮猩红 $\rightarrow$ 暗紫，Alpha `0.65 -> 0`）快速消散残像。 |
| **场景持久化飙血（前亮后暗）** | **RingBuffer 贴花池 + 自定义渐变逻辑** | 杀敌向后方射线贴合墙面/地面生成像素血迹；初秒呈现高饱和鲜红，随后 `1.0s` 内过渡为低明度暗褐凝血色，既震撼又不抢夺活体敌人视线。 |
| **破门碎木 + 三主题天气** | **URP 2D ParticleSystem & 2D Rigidbodies** | 破门激活 `8` 块 `prop_wooden_door_debris` 向右爆散并受 `0.25×` 局部慢放控制；三主题各配斜雨微溅 / 升腾火星 / 贴地毒雾粒子系统。 |

### 5.2 音频资产架构（CC0 开源库 + 程序化混音）
1. **必备 BGM（双轨无缝切换/交叉淡入）**：
   - `BGM_Hunter_Ambience`：雨夜低沉大提琴、风声、钟表与心跳般压抑的圣咏持续低音（莫德凯持灯态激活）；
   - `BGM_Viego_Frenzy`：高 BPM 哥特管风琴 + 失真低音脉冲重节拍（摔灯瞬间爆破切换，祭坛重燃时平滑衰减回环境轨）。
2. **必备 SFX 清单（核心打击感 50% 来源）**：
   - 武器与受击：燧发击锤扣响 + 黑火药厚重爆鸣、短剑金属斩击、重盾圣银弹刀“当”声、血爪高频撕裂、穿透银弹尖啸、Hit-Confirm 血肉钝响；
   - 机制高光：**提灯玻璃碎裂 + 圣火爆鸣**、**重木门碎裂重音 + 局部慢放低频时间抽吸（Time-Slow Whoosh）**、宝箱开启齿轮声 vs 宝箱碎裂木声、祭坛重燃圣火声、低血量心搏低鸣（<35% HP 渐强）；
3. **生产与规范化管线**：从 CC0 开源音效库（Freesound CC0 / Sonniss GDC Free Bundles）筛选或用 Python/DSP 合成后，统一通过 FFmpeg 批处理做 `-14 LUFS` 响度均衡与淡入淡出裁剪，写入 `unity/Assets/_Project/Audio/` 并由 `BloodDebtMixer.mixer` 分组调控。
