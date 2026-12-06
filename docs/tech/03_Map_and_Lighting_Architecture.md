# 03 地图与光影技术实现架构（Map & Lighting Architecture）

> **文档范围声明**：本文档仅规划肉鸽关卡的**《死亡细胞》式混合生成架构、LDtk 工程契约、多主题动态换皮机制与 Unity 6 URP 2D 光影渲染栈**。2–3 个主题的具体美术风格、场景叙事与关卡数值节奏均留白待后续填充。  
> **目标引擎**：Unity 6（URP 2D Renderer + 2D Lights + Global Volume）  
> **关卡编辑工具**：LDtk（开源免费 2D 关卡编辑器，导出纯文本 JSON）

---

## 1. 《死亡细胞》式混合肉鸽地图架构（LDtk + Concept Graph）

放弃纯噪声随机地形（易产生不可跳达死路），采用 **Concept Graph（宏观拓扑约束） + LDtk Room Pool（手工打磨房间模板） + 运行时动态拼接与实体随机化** 架构。

### 1.1 LDtk 工程标准化契约（AI Coding Agent 友好）
在 LDtk 中开启 **`Save levels separately`（每个房间导出独立 `.ldtkl` JSON）**，把每个 `Level` 当作一个可复用的房间模板而非固定大地图：

- **IntGrid 碰撞层枚举（统一整数编码）**：
  - `1` = `SolidWall`（实心墙体与地面，自动生成 `CompositeCollider2D` 与 `ShadowCaster2D`）
  - `2` = `OneWayPlatform`（单向可穿透平台，挂载 `PlatformEffector2D`）
  - `3` = `BreakableBarrier`（特定形态可高速撞碎的捷径障碍锚点）
  - `4` = `BackgroundWall`（仅用于渲染背景砖墙与自动贴装饰印章，无物理碰撞）
- **Auto-Layer 自动铺皮规则**：
  - 前景碰撞层按九宫格邻接规则自动匹配边缘砖块与破损变体。
  - 背景装饰层按概率规则（如 10%–15%）自动散布挂链、壁灯、裂纹等装饰印章，零手工逐个摆放。
- **Level 自定义字段（`Custom Level Fields`）**：
  - `RoomType`（Enum）：`Start`、`Combat_Linear`、`Combat_Split`、`Reward_Choice`、`Boss_Or_AltarEnd`
  - `BiomeMask`（Multi-Enum）：允许该模板出现的主题集合（`Theme_01`, `Theme_02`, `Theme_03`）
  - `DifficultyWeight`（Int）：用于计算刷怪预算权重
- **Entity 实体命名规范（仅存逻辑坐标，不绑定具体美术）**：
  - `DoorAnchor_L` / `DoorAnchor_R` / `DoorAnchor_T` / `DoorAnchor_B`（精确拼接锚点）
  - `EnemySpawn`（字段：`EnemyCategory` = Melee/Ranged/Elite，`SpawnChance`）
  - `LootSpawn`（宝箱/奖励点位）、`Prop_Light`（主题光源挂点）、`AltarGoal`（关卡终点交互点）

### 1.2 Unity 运行时生成管线（`BiomeGraphGenerator` + `LdtkRoomLoader`）
无需引入臃肿第三方插件，由 AI Coding Agent 编写 ~150 行轻量级 JSON 解析器与拓扑拼接器：
1. **图拓扑生成**：根据当前主题的 `BiomeGraphConfigSO` 生成前向推进为主、带局部上下分叉的节点链（单关 MVP 建议 5–6 个节点：`Start` $\rightarrow$ 2–3 个 `Combat` $\rightarrow$ 1 个 `Reward_Choice` $\rightarrow$ `AltarEnd`）。
2. **模板匹配与坐标对齐**：为每个图节点从 LDtk 房间池随机抽取满足 `RoomType`、`BiomeMask` 与出入口方向约束的模板，按相邻房间的 `DoorAnchor` 世界坐标严丝合缝拼接。
3. **动态刷怪与实体注入**：统计所有战斗房的有效长度，按难度预算从 `EnemySpawn` 候选点中随机抽样生成敌人，保证每局路线与遇敌分布均具肉鸽可变性。
4. **AI 自动关卡质检（Python 离线校验）**：编写轻量脚本扫描所有 `.ldtkl` 文件中的 `intGridCsv`，自动检查：是否存在高度差超过角色最大跳跃高度的孤立平台、以及 `DoorAnchor` 出口处是否被碰撞格子堵死。

---

## 2. 多主题动态换皮架构（`BiomeThemeSO` 4 层解耦）

为避免“3 个主题 = 3 倍工作量”，底层房间几何布局与碰撞完全复用，切换主题时仅由 `BiomeThemeSO` 替换 4 层视觉表现：

```csharp
[CreateAssetMenu(menuName = "Game/BiomeThemeSO")]
public class BiomeThemeSO : ScriptableObject
{
    public string ThemeId;

    [Header("Layer 1: Tileset 换肤 (共享相同九宫格排布)")]
    public Texture2D TilesetAlbedo;
    public Texture2D TilesetNormalMap;
    public Material TilemapOverrideMaterial;

    [Header("Layer 2: 主题实体与光源 Prefab 映射")]
    public List<EntityPrefabBinding> EntityBindings; // 例如 Prop_Light -> 对应主题灯具

    [Header("Layer 3: 3 层视差远景 (Google Flow 生成 / 宽屏无缝循环)")]
    public ParallaxLayerConfig[] ParallaxLayers;     // Far, Mid, Near 及各自滚动系数

    [Header("Layer 4: 光影氛围与天气粒子")]
    public Color GlobalLightColor;
    public float GlobalLightIntensity;
    public VolumeProfile BiomeVolumeProfile;
    public GameObject WeatherParticlePrefab;
}
```

- **视差滚动控制器（`ParallaxController`）**：按主相机位移比例对 Far / Mid / Near 三层背景做水平错位滚动，并在边缘自动无缝循环拼接（Infinite Horizontal Wrap），最大化凸显主题纵深感。

---

## 3. Unity 6 URP 2D 光影与后处理渲染栈

采用 **纯 URP 2D Renderer + Global Volume** 方案（100% 兼容 `Physics2D` 与 `Tilemap`，零 3D 混用踩坑），并通过以下工程四件套补齐纯 2D 在阴影与环境光遮蔽（AO）上的视觉短板：

### 3.1 动态法线受光体系
- 所有前景砖块、角色、怪物、可破坏障碍统一使用 `Sprite-Lit-Default` 材质，并绑定配套 `_NormalMap`（角色来自 `NormalCrafter`，砖块来自法线提取工具）。
- **光源分层预算**：
  - 1 盏低亮度冷色 `Global Light 2D`（定调基础暗部，避免死黑不可读）。
  - 1 盏主角携带的动态 `Point Light 2D`（模拟主照明，支持微幅随机强度闪烁 Flicker）。
  - 瞬发光源池（开火瞬间在枪口生成 `0.06s` 极亮短衰减 `Point Light 2D` 照亮周围法线砖墙）。
  - 场景点缀光源（由 `Prop_Light` 生成，严格控制单屏实时光源数以保证流畅帧率）。

### 3.2 补齐 2D 阴影与环境光遮蔽（AO）的工程手段
1. **脚底接触阴影（`ContactShadowController`）**：
   - 每个角色/怪物脚下挂载半透明黑色椭圆 Sprite；每帧向下发射短射线检测地面距离，随滞空高度动态缩小尺寸并降低 Alpha，彻底消除 2D 角色悬浮感。
2. **墙角假环境光遮蔽（Fake AO Layer）**：
   - 在 `LdtkRoomLoader` 解析 `IntGrid` 时，自动检测“实心墙体与空气/地面的交界格子”，在其边缘自动铺设一层 `Multiply`（正片叠底）混合模式的暗角线性渐变贴片，低成本模拟软 SSAO 立体角落阴影。
3. **柔化 2D 实时投影**：
   - 仅在关键大块墙体上启用 `Shadow Caster 2D`，并将光源的 `Shadow Intensity` 限制在 `0.45 ~ 0.55`（不拉成 1.0 死黑纸片），保留底层冷色环境光层次。
4. **体积光柱与双形态光影剧变**：
   - 使用 `Additive` 混合模式的半透明斜射光柱 Sprite 叠加在背景层，低成本营造大空间丁达尔光感。
   - 形态切换时，通过 `LightingDirector` 在 `0.25s` 内平滑插值熄灭/重燃主点光源、切换 `Global Volume` 权重（`Bloom`、`Vignette`、`Color Adjustments`、`Chromatic Aberration`），制造极具冲击力的视听反差。

---

## 4. 跨模块依赖边界总览（面向 AI Coding Agent）

为确保 AI 编写代码时不产生循环依赖，三大文档对应的脚本目录遵循严格单向依赖：
- `Core / Configs`（最底层：SO 定义、`CombatFeedbackBus`、公共接口 `IDamageable` / `IBreakable`）$\leftarrow$ 所有模块可依赖。
- `Player / Combat / Enemies`（玩法层）$\rightarrow$ 仅向 `CombatFeedbackBus` 抛事件，不直接引用 `Juice` 或 `Level` 表现层。
- `Level / Lighting`（地图与光影层）$\rightarrow$ 监听形态切换事件自动调整光照与交互物状态（如破坏/锁定奖励点），不反向修改角色控制逻辑。
- `Juice`（纯表现层）$\rightarrow$ 只订阅事件，零玩法逻辑耦合。

---

## 5. 目录结构规范（地图与光影模块）

```text
Assets/_Project/
├── Art/Environments/
│   ├── Tilesets/             # 各主题统一九宫格排布的 Albedo + Normal 图集
│   ├── Parallax/             # 各主题 Far/Mid/Near 宽屏无缝背景层
│   └── Lighting/             # 接触阴影椭圆、Fake AO 渐变贴片、体积光柱 Sprite
├── LevelData/LDtk/           # World.ldtk 主工程与外部独立房间 *.ldtkl JSON 文件
├── Configs/Biomes/           # BiomeThemeSO (Theme_01~03), BiomeGraphConfigSO
└── Scripts/
    ├── Level/                # LdtkJsonModels, LdtkRoomLoader, BiomeGraphGenerator, ParallaxController
    └── Lighting/             # LightingDirector, ContactShadowController, LightFlicker2D
```

---

## 6. 待填充内容清单（美术与策划占位）

- [ ] **2–3 个主题的美术定调与命名**：确定各主题的场景题材、主色调、天气粒子与标志性装饰物清单。
- [ ] **Tileset 与视差背景资产来源**：锁定每个主题具体采用的开源/现成 Tileset 路径及 Google Flow 远景图。
- [ ] **房间模板清单与关卡节奏**：确定每关节点数量、上下双层分流比例及各房间尺寸规格。
- [ ] **双形态后处理具体参数**：在实机画面中标定两种形态下的 `Global Light`、`Bloom` 与 `Vignette` 最终数值。
