# 05 开发 Roadmap（M1–M5 里程碑推进方案）

> **文档定位**：本文件为《血债》（*Blood Debt*）现行游戏企划第 5 卷，采用**里程碑驱动（Milestone-Driven）+ 垂直切片先行 + 自动化门禁校验**路线，指导 Unity `6000.6.9f1` 工程从零搭建到最终封包交付。  
> **前置就绪基线**：全 8 实体 583 帧 HD 序列帧（[`design/spritesheets/`](../../design/spritesheets/pipeline_manifest.json)）与 81 份 HD 地图图集/视差/交互件（[`design/tilesets/`](../../design/tilesets/tileset_manifest.json)）均已准备完毕。  
> **关联架构**：[`02_Gameplay_Level_and_Roguelike.md`](02_Gameplay_Level_and_Roguelike.md) · [`03_Unity_Assets_and_Scene_Architecture.md`](03_Unity_Assets_and_Scene_Architecture.md) · [`04_Unity_Art_and_Rendering_Pipeline.md`](04_Unity_Art_and_Rendering_Pipeline.md)

---

## 1. 开发总控原则与阶段依赖流

1. **里程碑驱动，不绑死虚幻日历**：按 **M1 $\rightarrow$ M5** 严格逐级闭合；每个里程碑只有通过客观的 **验收门禁（Definition of Done, DoD）** 后才允许向后展开。
2. **工具链自动化防回归**：
   - 地图设计先经过本地 Python 脚本 `tools/validate_map_chunks.py` 几何验图再入库 Unity；
   - Unity 侧借助 `unity` CLI + `com.unity.pipeline` 在无人工点选下核验 Console Zero Errors、`Tilemap.GetSprite` 规则匹配与运行态物理指标。

```mermaid
flowchart LR
    M1["M1: Unity6工程基座 &<br/>自动化资产/地图管线"] --> M2["M2: 双形态操控手感 &<br/>Theme 01 核心闭环 (VS)"]
    M2 --> M3["M3: 三主题肉鸽拼接 &<br/>全6怪/3圣物实装"]
    M3 --> M4["M4: 动态光影/程序化VFX/<br/>音效 & 中英双语UI"]
    M4 --> M5["M5: SpriteAtlasV2/压测 &<br/>演示面板/成品打包"]
```

---

## 2. M1–M5 里程碑详细拆解

### M1：Unity 6 工程基座与自动化资产管线打通
- **核心任务**：
  1. 使用 `unity` CLI 基于 Unity `6000.6.9f1`（`--template 2d` URP 2D）在仓库子目录 **`unity/`** 创建工程，扩展根目录 `.gitignore`，安装全部 UPM 依赖与 `com.unity.pipeline`（严禁安装 `com.unity.2d.pixel-perfect`）。
  2. 建立 `Assets/_Project/` 与 6 个 `.asmdef` 程序集；设置 8 层 Sorting Layers、Legacy Physics2D 碰撞矩阵、Quality Settings（`AA=0`, `Anisotropic=Disabled`）与 `PixelPerfectCamera (PPU=64, 960×540)`。
  3. 同步 `design/spritesheets/` 到 Unity 并运行 [`BloodDebtSpriteSheetImporter.cs`](../../tools/unity/BloodDebtSpriteSheetImporter.cs)，批量验收 8 实体 50 条 `.anim` 与 `_NormalMap` 次级纹理。
  4. **完成地图管线 Phase 2 & 3**：
     - 编写 `design/maps/chunks/*.json`（覆盖 `t01/t02/t03` 共 **15–21 个**语义房间蓝图，严格贯彻 Theme 01 露天不封顶、`bg_wall` 实心立柱隔断、`1×2u` 门洞与 `<=14u` 血包间距）；
     - 构建并跑通 `tools/validate_map_chunks.py`（全绿通过）；
     - 编写并执行 `tools/unity/BloodDebtMapImporter.cs`，自动导入三主题 47-RuleTile、`GridPalette`、通用交互件与全部 `Chunk Prefab`。
- **验收门禁（M1 DoD）**：
  - `unity` Console 零报错 / 零 Shader 粉紫材质；
  - 临时测试场景中随机刷涂 RuleTile 3×3 校验 `GetSprite` 全部正确命中；
  - `mordecai` 与 `viego` 能在 `t01` Chunk Prefab 中正常播放带法线响应的待机/奔跑动画。

### M2：双形态操控手感与核心战斗闭环（Vertical Slice）
- **核心任务**：
  1. 实现 `GameEventBus`、`CombatFeedbackBus`、`LocalTimeScaleService` 与 `PlayerController2D`（`Rigidbody2D.Interpolate`、Coyote Time `0.10s`、Input Buffer `0.12s`、翻滚/二段跳/血影冲刺）。
  2. 实现 `DualFormHFSM` 与 `BloodDebtSystem`（$N < 8$ 刮痧倍率、$N \ge 8$ 苏醒跃迁与破盾解锁、持续掉血、击杀 `0.65s` 止血锁、精英 `0.30s` 缓流、濒死强制接管）。
  3. 实现基础战斗与交互件：莫德凯 3 发火铳（含击杀回弹）+ 短剑 2 连、佛耶戈血爪 3 连、`DestructibleDoor`（撞碎触发 `0.80s` `0.25×` 局部慢放 + 8 块物理碎木）、`HunterChest`（开箱 vs 撞毁）、`SacredAltar`（重燃夺权与清债）。
  4. 实装 3 类 P0 敌人（`blood_thrall`, `inquisitor`, `silver_sentinel`）并在 Theme 01 下跑通 **起点 $\rightarrow$ 做局 $\rightarrow$ 摔灯 $\rightarrow$ 破门 $\rightarrow$ 祭坛通关** 完整单关垂直切片。
- **验收门禁（M2 DoD）**：
  - 真实游玩验证“0 血债秒摔灯无法打穿重盾与精英而失血死亡”、“攒够 8 层血债摔灯则破门撕碎防线通关”的双重死局体验成立；
  - 破门慢放期间角色水平速度保持不变且无物理卡墙穿透 Bug。

### M3：完整三主题肉鸽循环与全敌人 / 圣物实装
- **核心任务**：
  1. 实现 `ChunkStitcher`（支持随机种子复现、7 区块槽位池抽取、端口精确对齐）与单场景内 `t01 -> t02 -> t03` 跨关切换；增加主菜单 **「完整三主题 Run / 单关演示」** 双模式开关。
  2. 补齐剩余 3 类敌人 AI：`blood_bat`（空中悬停俯冲）、`blood_priest`（后排血盾/加速增幅）、`blood_knight`（霸体多段重劈精英）。
  3. 实装 3 枚高视觉质变圣物（**过载爆裂**、**贯通银弹**、**沸血波纹**）的 `Lv.1–Lv.3` 完整成长曲线及圣油祭坛 **2 选 1 解锁 + 金币锻造强化**闭环；完善 `Boot -> MainMenu -> Gameplay_Run -> Victory/Defeat` 完整状态机。
- **验收门禁（M3 DoD）**：
  - 同一随机种子连续两次开局生成的地形拓扑、敌人与宝箱分布完全一致；
  - 从 Theme 01 一路打通至 Theme 03 结算并可无内存泄漏零卡顿重开新一局。

### M4：URP 2D 动态光影、程序化 VFX、音效与双语 UI 抛光
- **核心任务**：
  1. 实装 `MapLightingDirector` 与 `BerserkVolume`（提灯暖光随摇曳、火铳瞬间强照走廊、Theme 01 惨白闪电、狂暴态血量呼吸猩红暗角与 `0.08s` 色差脉冲、墙角 Fake AO 与脚底 Contact Shadow）。
  2. 编写 `tools/build_vfx.py` 生成并接入双色带高清像素 VFX 图集（枪口火、硝烟、银/红刀光、碎灯血环、贯通弹道、沸血波纹）；实装受击闪白 & 血嗅边缘高亮 Shader、血影残影链、300 上限 RingBuffer 持久血迹池及三主题天气粒子。
  3. 接入 `BloodDebtMixer.mixer`、双形态动态 BGM 交叉切换与全套核心 SFX。
  4. 实装完整 uGUI（`Screen Space - Overlay`）：HUD（生命与掉血警报、3 发银弹、金币与血债沸腾条、终点脉冲方向箭）、5 秒黑屏开场演出、12s 冷却双色低语、祭坛卡片注脚与金币锻造界面、`LocalizationService`（导入第 1 卷全部 `LocKey` 并验证 ZH/EN 实时切换）。
- **验收门禁（M4 DoD）**：
  - 提灯熄灭与摔灯瞬间带来鲜明视听反差；全场景中/英双语切换无 TMP 缺字方框（Tofu）与文本框溢出。

### M5：自动化验收、性能压测与最终打包交付
- **核心任务**：
  1. 编写并验证 `SpriteAtlasV2Prebuild.cs`（`IPreprocessBuildWithReport` 自动开启 `SpriteAtlasV2` 并打包，无 `Tilemap` 移动裂隙）。
  2. 实装课堂/展示专用 `DemoDebugOverlay`（`F1–F5` 快捷键支持一键切换法线照明对比视图、快速测试高血债与满圣物状态）。
  3. 自动化与压力测试：连续多轮切关/生成 300+ 血迹零 Console 报错、无显著 GC 卡顿。
  4. 导出目标桌面可执行包（macOS / Windows Standalone）并录制一镜到底高质量实机演示参考。
- **验收门禁（M5 DoD）**：
  - 可脱离 Unity Editor 独立启动游玩完整闭环；Release Build 零异常闪退、核心演示链路 100% 稳定可复现。

---

## 3. 关键工程风险与应对预案

| 风险项 | 触发迹象 | 应对与兜底预案 |
| :--- | :--- | :--- |
| **超宽图集在低端显卡受限** | 目标设备最大纹理上限为 `4096` 导致 `blood_priest (6400px)` 导入降质或黑块 | 一键改用管线产出的 `design/spritesheets/<id>/strips_pixel/*.png` 导入，交由 `SpriteAtlasV2` 自动拆页打包为 `2048×2048`。 |
| **局部时间减速引发物理穿墙** | 修改 `Time.timeScale` 导致高速移动的 `Rigidbody2D` 越过墙体碰撞体 | 严格禁止动全局 `Time.timeScale`；保持 `FixedUpdate` 步长不变，通过 `LocalTimeScaleService`（`0.25×`）缩放敌人逻辑、动画与掉血计时的独立步进。 |
| **中文 TMP 字体包过大或缺字** | 默认全字符集导致字体图集达数十 MB 或低语出现方块字 | 在 M4 由自动化脚本提取 `LocalizationTable` 全部汉字并集外加常用 `3500` 字生成精简静态 SDF Atlas，保证轻量化且零缺字。 |
| **Tilemap 运动瞬间边缘出现 1px 裂纹** | 相机平滑滚动时相邻石砖偶发微弱黑/透亮闪烁线 | 验证 `SpriteAtlasV2`（非 `Disabled`）、`Padding >= 4`、`Tight Packing = false`、`MipMaps = false`、`AA = 0`、`PP Camera PixelSnapping` 与 `LateUpdate` 追踪。 |
