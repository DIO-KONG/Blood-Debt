# 01 角色与动作技术实现架构（Character & Animation Architecture）

> **文档范围声明**：本文档仅规划角色与怪物的**资产生产管线、运动控制、状态机与战斗判定技术架构**。具体的美术风格、角色与怪物视觉定标均留白待后续填充。  
> **目标引擎**：Unity 6（URP 2D Renderer）  
> **协作定位**：面向单人主导美术管线 + AI Coding Agent 按接口契约实现 C# 逻辑。

---

## 1. 2D 像素角色与动画生产管线（零额外付费方案）

采用 **Google Flow（云端 2D 动作生成） + NormalCrafter（语义法线） + Python 自动化后处理** 管线，彻底规避手绘序列帧与本地生图部署成本，同时为 URP 2D 提供高质量动态受光法线。

### 1.1 端到端数据流
```text
[单张角色参考图 (待填充设定)]
       │
       ▼
[Google Flow (Veo / Nano Banana)]
  └─ 生成固定侧面视角、纯色/绿幕 (#00FF00) 背景的动作短视频或 2x2/4-8 帧序列
       │
       ├──────────────────────────────────────┐
       ▼                                      ▼
[彩色帧提取与抠图]                    [NormalCrafter (5080 16384 MB / Colab A100)]
  └─ 12 FPS 抽帧 + 绿幕/BiRefNet 抠图   └─ 对同一动作视频输出时序稳定 View-Space 法线序列
       │                                      │
       └──────────────────┬───────────────────┘
                          ▼
[本地 Python 批处理对齐与像素化脚本 (scripts/process_sprites.py)]
  1. 同步裁切与包围盒底部居中对齐 (Bottom-Center Pivot Align，彻底消除脚底漂移)
  2. Nearest-Neighbor 降采样至目标像素尺寸 (如 64x64 / 96x96)
  3. 彩色通道执行固定调色盘量化 (Palette Quantization)，法线通道保持单位向量归一化
  4. 拼接输出严格像素对齐的两张 Sprite Sheet + 帧元数据 JSON：
     - <Actor>_<Anim>_Albedo.png
     - <Actor>_<Anim>_Normal.png
     - <Actor>_<Anim>.meta.json
       │
       ▼
[Unity Editor 自动导入器 (AssetPostprocessor)]
  └─ 自动切片、设置 FilterMode.Point、关闭压缩与 MipMap、自动绑定 Secondary Texture (_NormalMap)
```

### 1.2 Unity 纹理与精灵导入契约（AI Agent 自动生成 `AssetPostprocessor`）
凡放置于 `Assets/_Project/Art/Actors/Sheets/` 目录下的 PNG，由 Editor 脚本强制执行以下配置：
- `SpriteMode = Multiple`（按固定网格尺寸自动切片，Anchor 强制设为 `BottomCenter`）。
- `FilterMode = Point (no filter)`，`TextureCompression = Uncompressed`，`MipMapEnabled = false`。
- `PixelsPerUnit (PPU)`：全项目统一常量（建议 `16` 或 `32`，与地图 Tile 尺寸严格成整数倍）。
- **法线自动挂载**：检测到同名 `*_Albedo.png` 与 `*_Normal.png` 时，自动将 `*_Normal.png` 写入 `Albedo` 的 `SecondarySpriteTexture`（名称固定为 `_NormalMap`），供 `Sprite-Lit-Default` 材质直接采样。

---

## 2. 角色控制与双形态分层状态机（Dual-Form HFSM）

### 2.1 高响应 2D 物理控制器（`PlayerMotor2D`）
不依赖僵硬的物理惯性推力，直接接管 `Rigidbody2D.linearVelocity`，并内置动作游戏核心手感参数（全部抽离至 `PlayerMotorConfigSO`）：
- **土狼时间（Coyote Time）**：离开平台后 `0.10s` 内仍允许触发起跳。
- **预输入缓冲（Input Buffer）**：落地前或动作硬直结束前 `0.12s` 内的跳跃、攻击、冲刺输入自动缓存并在可行动首帧立即消费。
- **可变跳跃高度**：松开跳跃键时施加额外向下的速度截断系数（Jump Cut Multiplier）。
- **攻击微突进与破门速度补偿**：近战挥击附带短距离水平速度补偿；冲刺撞碎 `IBreakable` 障碍触发局部时间减速时，自动对角色水平速度乘以时间缩放倒数以维持穿墙恒定高速。

### 2.2 双形态解耦架构（`DualFormController` + HFSM）
底层共享同一 `Rigidbody2D`、`BoxCollider2D` 与坐标原点，切换形态时不销毁对象，仅切换逻辑策略与视觉表现层：

```text
PlayerRoot (Rigidbody2D, BoxCollider2D, PlayerMotor2D, DualFormController)
├── VisualRoot (SpriteRenderer [Sprite-Lit-Default], Animator, HitFlashController)
├── ContactShadow (脚底接触阴影组件，详见文档 03)
├── HitboxPivot (随朝向自动翻转 X 缩放，挂载攻击判定盒)
└── LightAnchor (角色自带 2D 提灯点光源挂点)
```

- **形态抽象接口**：使用 `FormType` 枚举（`FormA_Suppressed` / `FormB_Unleashed`）与 `PlayerFormConfigSO`：
  - `PlayerFormConfigSO` 封装：基础移速、跳跃力、冲刺参数、主/副攻击配置、受击/持续生命变化策略、动画覆盖控制器（`AnimatorOverrideController`）。
- **动作子状态机（`ActionStateMachine`）**：
  - 基础状态集合：`Idle`, `Run`, `Jump`, `Fall`, `Dash`, `PrimaryAttack`, `SecondaryAttack`, `FormTransition`, `Hurt`, `Dead`。
  - 所有攻击动作的判定开启/关闭、弹道发射、VFX 抛出均由 **Animation Event** 或 **固定帧表配置（`AttackFrameDataSO`）** 驱动，不写死在 `Update` 计时器里。

---

## 3. 核心战斗、风险数值与通用敌人架构

### 3.1 纯 C# 风险/资源数值引擎（`RiskResourceSystem`）
为方便单元测试与 AI 独立迭代，核心风险博弈数值模型实现为**不继承 `MonoBehaviour` 的纯 C# 类**，所有系数来自 `RiskBalanceConfigSO`：
- 维护当前风险层数 $N \in [0, N_{\max}]$ 与当前形态状态。
- 提供实时倍率查询属性：`AttackMultiplier`（低血债 $N < 8$ 处于羸弱区间）、`MoveSpeedMultiplier`、`DrainRatePerSecond`。
- 内置手感保护机制接口：
  - **击杀止血锁（`TriggerKillGrace(float duration)`）**：击杀敌人时回复指定比例生命值并暂停持续掉血计时器（`0.65s`）。
  - **击中缓流（`TriggerHitPause(float duration)`）**：狂暴态近战命中高血量/精英怪时暂停掉血（`0.30s`）。
  - **濒死强制切换（`TryTriggerLastStand()`）**：处于压制态受到致死伤害时，拦截死亡并强制触发形态切换与锁血。
- 事件出口：`event Action<int> OnStacksChanged`、`event Action<FormType, int> OnFormShifted`。

### 3.2 统一战斗判定契约（面向 AI Coding Agent）
```csharp
public interface IDamageable
{
    bool IsAlive { get; }
    void TakeDamage(DamagePayload payload);
}

public interface IBreakable
{
    bool CanBreak(FormType attackerForm, int damageTier);
    void Break(Vector2 hitDirection);
}

public struct DamagePayload
{
    public float BaseDamage;
    public Vector2 HitPoint;
    public Vector2 HitDirection;
    public float KnockbackForce;
    public float HitstopDuration;
    public float CameraShakeIntensity;
    public bool CanBreakShield;
    public bool IsLethalTrigger;
}
```

### 3.3 数据驱动的通用敌人框架（`EnemyBase`）
抽象为 **5 套模块化 AI 行为基类**，所有具体敌人均通过配置不同的 `EnemyConfigSO` 与 `AnimatorOverrideController` 实例化，确保玩法策略纵深与代码高度复用：
1. **`MeleeChaserAI`**（近战追击型）：巡逻/待机 $\rightarrow$ 视野探测 $\rightarrow$ 贴近 $\rightarrow$ 前摇预警（Telegraph） $\rightarrow$ 近战判定 $\rightarrow$ 后摇恢复。
2. **`RangedTurretAI`**（远程/高台压制型）：索敌瞄准（带红线预警指示） $\rightarrow$ 发射通用投射物（对象池复用） $\rightarrow$ 冷却位移。
3. **`ShieldedGuardAI`**（正面持盾破甲型）：继承近战框架并挂载前方盾牌判定区，常规近战正面攻击触发弹刀/减伤，需 `CanBreakShield == true`（火铳破盾或高血债狂暴重击）或绕背击破。
4. **`FlyingSkirmisherAI`**（空中骚扰俯冲型）：忽略地面重力，按平滑俯冲曲线切入攻击后拉升脱离。
5. **`SupportBufferAI`**（后排增幅型）：保持与玩家安全距离，周期性对半径内友军施加护盾或移速 Buff（挂接 `StatusEffect` 组件）。
- 精英变体不重写独立 AI 类，而是通过 `EnemyConfigSO` 启用霸体（SuperArmor）、缩放比例与多段攻击参数实现。

---

## 4. 目录结构规范（角色与动作模块）

```text
Assets/_Project/
├── Art/Actors/
│   ├── RawVideos/            # Google Flow 导出的原始动作视频（不打入包体）
│   └── Sheets/               # Python 脚本输出的对偶 Albedo + Normal Sprite Sheets
├── Configs/Actors/           # PlayerMotorConfigSO, PlayerFormConfigSO, RiskBalanceConfigSO, EnemyConfigSO
├── Prefabs/Actors/           # Player.prefab 及 5 类战术敌人 + 精英 Prefab
└── Scripts/
    ├── Player/               # PlayerMotor2D, DualFormController, ActionStateMachine, States/
    ├── Combat/               # IDamageable, IBreakable, RiskResourceSystem, Hitbox2D, Projectile2D
    ├── Enemies/              # EnemyBase, MeleeChaserAI, RangedTurretAI, ShieldedGuardAI, FlyingSkirmisherAI, SupportBufferAI
    └── Editor/               # PixelSpriteAutoImporter.cs
```

---

## 5. 待填充内容清单（美术与策划占位）

- [ ] **角色视觉风格与像素分辨率定标**：确定最终单帧像素规格（`64×64` vs `96×96`）与全项目限定色板。
- [ ] **主角与 5 类敌人的具体动作帧清单**：按中世纪黑火药写实风补全 Google Flow 动作生成提示词表。
