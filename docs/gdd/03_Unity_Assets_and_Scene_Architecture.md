# 03 Unity 6 游戏资产与场景架构（Unity Project & Runtime Architecture）

> **文档定位**：本文件为《血债》（*Blood Debt*）现行游戏企划第 3 卷，面向 Unity 6 实际工程开发与 AI Agent 协同编程，确立仓库隔离目录结构、UPM 依赖包边界、场景与程序集（`.asmdef`）拆分、Legacy 2D 物理矩阵、核心 C# 子系统与事件总线协议。  
> **关联企划**：[`02_Gameplay_Level_and_Roguelike.md`](02_Gameplay_Level_and_Roguelike.md) · [`04_Unity_Art_and_Rendering_Pipeline.md`](04_Unity_Art_and_Rendering_Pipeline.md) · [`05_Development_Roadmap.md`](05_Development_Roadmap.md)

---

## 1. 引擎版本锁、仓库目录隔离与 UPM 依赖规范

### 1.1 运行环境基准
- **引擎版本**：**Unity `6000.6.9f1`**（Unity 6.6，URP 2D 模板；本机 `/Applications/Unity/Hub/Editor/6000.6.9f1` 已验证就绪）
- **自动化工具链**：`unity` CLI `1.3.0` + `com.unity.pipeline` 包（支持编辑器外编译校验、Console 查询、`script eval` 检查与测试驱动）

### 1.2 仓库总目录落位（`unity/` 子目录隔离策略）
为了不污染现有的原始素材库、Python 生成管线与设计文档，Unity 工程严格建立在仓库子目录 **`unity/`** 下，根目录职责清晰分离：

```text
Blood Debt/
├── .gitignore                          # 已屏蔽 .venv/, *.mp4；M1 扩展支持 unity/[Ll]ibrary/ 等排除项
├── design/                             # 源美术工程输出（Unity 导入前真值源，不直接放入 Unity Library）
│   ├── raw_assets/                     # [只读] 原始视频、FBX 与 23 张静态环境原图
│   ├── spritesheets/                   # 全 8 实体 HD (PPU=64) 图集、法线与 JSON
│   ├── tilesets/                       # 81 份 HD (PPU=64) 地形、暗墙、视差与道具图集
│   └── maps/chunks/                    # [M1 新增] 15-21 个 JSON 肉鸽房间蓝图
├── tools/                              # 离线生产脚本与 Unity Editor 导入器源码
│   ├── build_spritesheets.py
│   ├── build_tilesets.py
│   ├── validate_map_chunks.py          # [M1 新增] 肉鸽地图自动验图门禁
│   └── unity/                          # BloodDebtSpriteSheetImporter.cs / BloodDebtMapImporter.cs
├── docs/                               # 本套企划文档 (gdd/ · pipelines/ · archive/)
└── unity/                              # [M1 创建] 独立 Unity 6.6 URP 2D 工程根目录
    ├── Assets/_Project/
    ├── Packages/manifest.json
    └── ProjectSettings/
```

> **`.gitignore` 扩展规范**：创建 `unity/` 工程时，同步将根 `.gitignore` 的 Unity 屏蔽路径从 `/[Ll]ibrary/` 补充 `unity/[Ll]ibrary/`、`unity/[Tt]emp/`、`unity/[Oo]bj/`、`unity/[Bb]uild*/`、`unity/[Ll]ogs/`、`unity/[Uu]ser[Ss]ettings/`，确保永远不将庞大的编辑器缓存提交入 Git。

### 1.3 UPM 依赖包清单与禁忌（通过 `unity` CLI 安装，严禁手改 `manifest.json`）

| UPM Package ID | 核心用途 | 关键工程约束 |
| :--- | :--- | :--- |
| `com.unity.render-pipelines.universal` | URP 2D Renderer、2D Lights、Volume 后处理 | 由 `--template 2d` 模板原生自带，内置 `UnityEngine.Rendering.Universal.PixelPerfectCamera` |
| `com.unity.2d.tilemap` & `com.unity.2d.tilemap.extras` | `RuleTile` 47 格自动接砖、`GridPalette` | 配合 `BloodDebtMapImporter.cs` 生成三主题地形与单向平台 |
| `com.unity.inputsystem` | 键鼠 + 手柄统一动作映射、输入缓冲支撑 | 配合 `PlayerInput` / 生成 C# Action Wrapper |
| `com.unity.cinemachine` | Cinemachine 3：前瞻平滑跟随、`ImpulseSource` 定向震屏、狂暴相机视野外扩 | 挂载 **`CinemachinePixelPerfect`** 扩展解决与 PixelPerfectCamera 冲突 |
| `com.unity.ugui` & `TextMeshPro` | 运行时 HUD、双色低语、祭坛 2 选 1 卡片、双语文本 | 使用 `Screen Space - Overlay` 保证 TMP SDF 字体在低清/高清下均绝对锐利 |
| `com.unity.pipeline` | 支持 `unity-cli` / `unity-pipeline` 自动化编译与运行时诊断 | 在创建工程后安装，先于 `unity open` 执行 |

- **⛔ 严禁混装警告**：**绝不安装 `com.unity.2d.pixel-perfect` 独立包**！该包仅适用于 Built-in 管线（命名空间 `UnityEngine.U2D.PixelPerfectCamera`），在 URP 工程中安装会导致双组件冲突与渲染异常。

---

## 2. Unity 工程内部目录与 `.asmdef` 程序集分层

全部自研内容统一收敛在 `unity/Assets/_Project/` 下，禁止散落在 `Assets/` 根目录：

```text
unity/Assets/_Project/
├── Art/
│   ├── Spritesheets/<entity_id>/       # 从 design/spritesheets/ 同步的 *_atlas_pixel.{png,json} + *_normal.png
│   ├── Animations/<entity_id>/         # Importer 自动生成的非均匀帧率 *.anim 与 AnimatorController
│   ├── Tilesets/{common,t01..t03}/     # 从 design/tilesets/ 同步的地形/视差/道具与 RuleTile/GridPalette 资产
│   ├── VFX/                            # 程序化像素特效序列图集与 Material
│   ├── Shaders/                        # 2D Lit 受击闪白、血嗅轮廓、残影、血迹沉降 Shader Graph / HLSL
│   └── UI/                             # 像素框、提灯/血槽图标、TMP 中文字体子集资产
├── Audio/
│   ├── BGM/                            # 猎人冷暗环境轨 & 佛耶戈高燃战斗轨（双轨同步/交叉淡化）
│   ├── SFX/                            # 火铳、短剑、血爪、碎灯、破门、受击、祭坛 SFX
│   └── Mixers/BloodDebtMixer.mixer     # Master -> BGM_Hunter / BGM_Viego / SFX_Combat / SFX_Ambience
├── Configs/                            # 数据驱动 ScriptableObjects（彻底杜绝脚本内魔数硬编码）
│   ├── PlayerFormConfig.asset
│   ├── BloodDebtFormulaConfig.asset
│   ├── Relics/                         # OverloadShatter / PiercingSilver / BoilingBloodwave (含 Lv.1–Lv.3 阶参数与 60G/110G 费用)
│   ├── Enemies/                        # 6 份 EnemyConfigSO
│   ├── Themes/                         # T01_OuterWall.asset, T02_BloodFortress.asset, T03_AlchemicalCrypt.asset
│   ├── FeedbackProfile.asset           # Hitstop / Impulse / ChromaticAberration 曲线配置
│   └── Localization/LocalizationTable.asset  # 第 1 卷全部 LocKey 的 ZH/EN 双语表
├── Prefabs/
│   ├── Player/                         # PlayerRoot.prefab（单物理体 + 双形态视图子节点）
│   ├── Enemies/                        # 6 类敌人独立 Prefab
│   ├── Chunks/{t01,t02,t03}/           # BloodDebtMapImporter 自动烘出的全部 15-21 个 Chunk Prefab
│   ├── Interactables/                  # HunterChest.prefab, DestructibleDoor.prefab, SacredAltar.prefab
│   └── VFX/                            # BloodDecal, DoorDebris(8片), SwordSlash, BulletTrail, BloodWave
├── Scenes/
│   ├── Boot.unity                      # 服务引导场景（Input/Audio/Localization 初始化后立即切换）
│   ├── MainMenu.unity                  # 标题画面、模式选择（完整3关Run / 单关演示）、ZH/EN 切换
│   └── Gameplay_Run.unity              # 核心运行场景：无缝承载 5秒开场 -> T01 -> T02 -> T03 -> 结算
└── Scripts/
    ├── Core/           [BloodDebt.Core.asmdef]         # Bootstrap, GameEventBus, RunStateManager, Pool, Localization, Save
    ├── Gameplay/       [BloodDebt.Gameplay.asmdef]     # PlayerController2D, DualFormHFSM, BloodDebtSystem, Combat, Relics, Enemies
    ├── Level/          [BloodDebt.Level.asmdef]        # ChunkStitcher, ParallaxController, DestructibleDoor, HunterChest, SacredAltar
    ├── Presentation/   [BloodDebt.Presentation.asmdef] # CombatFeedbackDirector, MapLightingDirector, PersistentBloodPool, AfterimageSpawner
    ├── UI/             [BloodDebt.UI.asmdef]           # HudPresenter, MicroBarkPresenter, AltarDraftPresenter (2选1解锁+金币锻造Lv2/Lv3), IntroSequence, DemoDebugOverlay
    └── Editor/         [BloodDebt.Editor.asmdef]       # BloodDebtSpriteSheetImporter, BloodDebtMapImporter, SpriteAtlasV2Prebuild, RuleTile 验证
```

---

## 3. 场景流转与 `Gameplay_Run` 层级标准树

### 3.1 单场景流式切关架构
- **`Boot.unity`** $\rightarrow$ 初始化 `ServiceLocator`（音频混音快照、双语配置读取、对象池基建）$\rightarrow$ 加载 `MainMenu.unity`。
- **`MainMenu.unity`** $\rightarrow$ 选择 **「完整三主题征途（Full Run）」** 或 **「单关速通演示（Showcase）」**，选择语言（中文 / English）$\rightarrow$ 加载 `Gameplay_Run.unity`。
- **`Gameplay_Run.unity`** $\rightarrow$ 先播放 **5 秒黑屏开场对撞演出**（可按键跳过）$\rightarrow$ 激活 Theme 01 视差景与 `ChunkStitcher` 拼接的 7 个区块；到达终点祭坛跨关时，原地清理旧区块并实例化下一主题 7 区块与更换照明预设，**全程零场景切换黑屏读条**。

### 3.2 `Gameplay_Run.unity` 场景 Hierarchy 规范
```text
Gameplay_Run
├── _Systems                    # RunStateManager, ChunkStitcher, BloodDebtSystem, AudioDirector, PoolManager
├── _WorldRoot
│   ├── ParallaxRig             # Far(0.10) & Mid(0.35) 视差双联循环精灵控制器
│   └── ActiveChunks            # 运行时拼接生成的 Chunk_01_Start .. Chunk_07_Altar 容器
├── _Actors
│   └── PlayerRoot              # 单一物理实体 + MordecaiView / ViegoView + 提灯/枪口挂点
├── _VFX_Pools                  # RingBuffer 持久血迹池 (300上限)、碎片池、刀光与弹道池
├── _CameraAndLighting
│   ├── Main Camera             # Orthographic + UniversalAdditionalCameraData + PixelPerfectCamera (PPU=64)
│   ├── CinemachineCam          # CinemachineCamera + ImpulseListener + CinemachinePixelPerfect
│   ├── GlobalLight2D           # 全局底光控制
│   └── PostProcessVolume       # Global Volume (日常微调 / 狂暴吸血鬼动态权重大幅切入)
└── _UI_OverlayCanvas           # Screen Space - Overlay Canvas (HUD / MicroBarks / AltarDraft / IntroCurtain / DebugOverlay)
```

---

## 4. 2D 物理系统选型与核心 C# 子系统契约

### 4.1 物理选型：**Legacy 2D Physics (`Rigidbody2D` + `Collider2D` + `Physics2D`)**
明确采用 Unity 标准组件化 **Legacy 2D Physics**（不混用 Unity 6 试验性 LowLevel `PhysicsWorld`）：
- **兼容原因**：`TilemapCollider2D` + `CompositeCollider2D` + `PlatformEffector2D`（单向木铁平台）与 `CinemachineImpulse` 均原生基于 Legacy 2D 物理。
- **防微抖硬规矩**：所有运动角色启用 `Rigidbody2D.interpolation = RigidbodyInterpolation2D.Interpolate`，固定 `Time.fixedDeltaTime = 1f / 60f`，相机追踪放在 `LateUpdate`（而非 `FixedUpdate`）并配合 `CinemachinePixelPerfect`。

#### 物理层级与碰撞矩阵（Physics2D Layer Matrix）

| Layer ID / 名称 | 与之发生物理碰撞/触发的层级 | 职责说明 |
| :--- | :--- | :--- |
| `TerrainSolid` | `Player`, `PlayerDodge`, `Enemy`, `Debris`, `PlayerHitbox`, `EnemyHitbox` | 47-RuleTile 实心碰撞体与地刺 |
| `TerrainOneWay` | `Player`, `PlayerDodge`, `Enemy` | 单向木铁平台（`PlatformEffector2D` 仅阻挡下落，按 `S+Space` 豁免） |
| `Player` | `TerrainSolid`, `TerrainOneWay`, `Interactable`, `DestructibleDoor`, `EnemyHitbox` | 常规状态玩家胶囊体（不与 `Enemy` 产生物理挤推阻塞手感） |
| `PlayerDodge` | `TerrainSolid`, `TerrainOneWay`, `Interactable`, `DestructibleDoor` | 翻滚与血影冲刺无敌帧状态（豁免 `EnemyHitbox`） |
| `Enemy` | `TerrainSolid`, `TerrainOneWay`, `PlayerHitbox` | 怪物物理底座与受击体 |
| `PlayerHitbox` / `EnemyHitbox` | 仅对应受击体与 `TerrainSolid`（阻挡子弹穿墙） | 武器挥砍/火铳射线/穿透银弹判定区 |
| `DestructibleDoor` | `Player`, `PlayerDodge` | 莫德凯碰撞被阻挡并触发提示；佛耶戈冲刺瞬间切换为无阻挡碎裂状态 |
| `Debris` | `TerrainSolid` | 破门飞溅的 8 块碎木刚体，只与地面/墙壁碰撞，不挡角色跑路 |

### 4.2 全局强类型事件总线（`GameEventBus` & `CombatFeedbackBus`）
为保证零耦合协同开发，所有模块间通信严格经由静态无 GC C# 事件 Struct 总线传递：
- **状态事件**：`OnFormChanged(PlayerForm form)` · `OnBloodDebtChanged(int current, int delta, bool isAwakened)` · `OnLanternShattered(int stacks, bool isForcedLastStand)` · `OnAmmoChanged(int current, int max)` · `OnAltarReached(ThemeId completedTheme)`
- **战斗与反馈事件（驱动表现层四件套）**：`HitContext { Vector2 Point, Vector2 Dir, AttackKind Kind, bool Killed, bool IsElite, float HitstopSec, float ImpulseStrength }` $\rightarrow$ 由 `CombatFeedbackDirector` 统一订阅并驱动 **Hitstop（冻结动画 `animator.speed = 0` + 局部计时） + 定向震屏 + 色差脉冲 + 持久血迹射线贴花**。

### 4.3 关键技术机制实现要点
1. **局部时间减速不减速主角（`DestructibleDoor` + `UnscaledPlayerDriver`）**：
   - 严禁简单修改全局 `Time.timeScale = 0.25f` 后又用 `Time.unscaledDeltaTime` 硬算所有输入，避免 `Rigidbody2D` 物理步长与碰撞体脱节！
   - **正确方案**：保留全局 `Time.timeScale = 1.0f`，由 `LocalTimeScaleService` 向下游注册对象（`EnemyAnimator`, `EnemyController`, `DoorDebris`, `WorldParticles`）广播 `LocalWorldTimeScale = 0.25f` 持续 `0.80s`；主角的移动、碰撞体与吸血鬼掉血计时器受同一独立调度系数驱动，物理零穿透且完全可控。
2. **双形态共享骨架控制器（`PlayerController2D` + `DualFormHFSM`）**：
   - `PlayerRoot` 维护单一 `Rigidbody2D`、`CapsuleCollider2D` 与核心状态（当前血量、血债、圣物列表）；切换形态时瞬时切换 `MordecaiVisual` / `ViegoVisual`（保持两套 `Animator` 的 `transform.localScale.x` 朝向一致），零坐标偏移（两者脚底枢轴均锁定 `pivot_x = 0.5`）。
3. **无 GC 对象池清单（`PoolManager`）**：
   - 持久血迹池：容量 **300** 的环形队列（`RingBuffer`），按命中点背面射线贴墙/地面法线，超额自动覆盖最旧淡化血迹，支持切关时一键回收。
   - 碎木池：每扇门固定复用 **8** 块 `prop_wooden_door_debris` 刚体；刀光/弹道/火星粒子均池化复用。
4. **双语本土化与演示 Debug 控制台**：
   - `LocalizationService` 根据 `LocalizationTableSO`（第 1 卷 §7 全部 `LocKey`）即时分发文本与字体切换，通知 `HudPresenter`、`MicroBarkPresenter` 与 `AltarDraftPresenter` 刷新。
   - `DemoDebugOverlay`（`F1`–`F5`）：`F1` 增加 5 层血债、`F2` 一键开关全屏法线灯光展示渲染管线技术含金量、`F3` 重置提灯/弹药、`F4` 跳入下一主题、`F5` 赋予全部 3 枚质变圣物。
