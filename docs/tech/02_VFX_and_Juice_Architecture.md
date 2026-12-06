# 02 特效与打击感技术实现架构（VFX & Game Feel Architecture）

> **文档范围声明**：本文档仅规划战斗特效的**资产管线、事件驱动反馈总线、程序化特效、对象池与持久贴花技术架构**。具体的特效色彩主题、技能视觉创意与音效素材清单均留白待后续填充。  
> **目标引擎**：Unity 6（URP 2D Renderer + Global Volume）

---

## 1. 特效双轨资产管线（零额外付费方案）

将特效拆分为**“序列帧像素特效”**与**“纯代码/Shader 程序化特效”**两层，确保打击感密度极高且无需手绘特效帧：

1. **序列帧像素特效层（Sprite Sheet VFX）**
   - **资产来源**：采用 CC0 开源像素特效库（如 `PVFX Foundry` 353 套透明 PNG + JSON 元数据）作为底座，覆盖挥砍刀光、枪口硝烟/火焰、命中火花、爆炸冲击波、状态光环与落地烟尘。
   - **统一风格化处理**：所有特效挂载统一的 `VfxPixelTint` 材质（基于 URP `Sprite-Unlit-Default` 扩展 `_TintColor` 与 `_EmissionIntensity`），通过 HDR 颜色值直接触发 URP `Bloom`，使不同来源的像素特效在画面色调与发光质感上完全统一。
2. **程序化特效层（Code & Shader VFX）**
   - **受击闪白（`HitFlashController`）**：在角色/怪物 Shader 中暴露 `_FlashAmount (0~1)` 与 `_FlashColor`，受击瞬间置 `1.0` 并于 `0.08s` 内平滑归零。
   - **高速残影（`AfterimageTrail`）**：在高速冲刺或特定形态下，按固定时间间隔（如 `0.04s`）从对象池取出空白 `SpriteRenderer`，拷贝当前角色帧 `sprite`、`flipX` 与世界坐标，赋予单色半透明材质并在 `0.25s` 内淡出回收。
   - **粒子辅助层（Unity Particle System）**：用于零散火花、碎木屑/碎玻璃飞溅、环境尘埃与受击方向性粒子喷射（渲染器统一设为像素方块或极小 Sprite，关闭抗锯齿）。

---

## 2. 统一打击感反馈总线（`CombatFeedbackBus`）

战斗与关卡逻辑**严禁直接引用**相机震动、顿帧、粒子或音效管理器。任何命中、破门、击杀或形态切换，仅需向静态/注入式总线发布一个结构化上下文：

```csharp
public enum FeedbackEventType
{
    LightHit,
    HeavyHit,
    Kill,
    ProjectileFire,
    BarrierBreak,
    FormShiftBurst,
    PlayerHurt
}

public struct FeedbackContext
{
    public FeedbackEventType Type;
    public Vector2 WorldPosition;
    public Vector2 Direction;
    public float Intensity;       // 0.5 ~ 2.0 缩放顿帧与震屏强度
    public bool SpawnDecal;       // 是否触发墙面/地面持久贴花
}

public static class CombatFeedbackBus
{
    public static event Action<FeedbackContext> OnFeedbackRaised;
    public static void Raise(in FeedbackContext ctx) => OnFeedbackRaised?.Invoke(ctx);
}
```

### 四大独立订阅者（表现层完全解耦）
1. **`HitstopController`（顿帧控制器）**
   - 响应高强度命中/破门/形态切换，临时将 `Time.timeScale` 压至 `0.02f`（或冻结指定 Animator），持续 `0.04s ~ 0.09s` 后使用 `WaitForSecondsRealtime` 恢复。
   - **防死锁保护**：采用优先级覆盖机制（新顿帧仅在剩余时长更长时刷新计时器），并在场景切换/暂停时强制重置 `Time.timeScale = 1f`。
2. **`CameraImpulseDirector`（定向震屏控制器）**
   - 基于 **Cinemachine 3** 的 `CinemachineImpulseSource`，按 `ctx.Direction` 生成带方向性的脉冲向量（例如水平挥砍触发水平主震动、重击落地触发垂直主震动），避免千篇一律的随机抖动。
3. **`PostProcessPulseDirector`（后处理脉冲控制器）**
   - 订阅总线与形态切换事件，动态插值 URP `Global Volume` 参数：
     - 瞬时冲击：`Chromatic Aberration` 瞬时脉冲（`0.08s` 回落）+ `Lens Distortion` 轻微呼吸。
     - 持续状态（如高风险/低生命态）：`Vignette` 边缘随心跳频率做正弦呼吸闪烁，饱和度与对比度平滑过渡。
4. **`VfxSpawnDirector`（特效路由生成器）**
   - 读取 `VfxRegistrySO`（`FeedbackEventType` $\rightarrow$ `VfxPoolEntry` 映射表），从对象池取出对应序列帧动画或粒子，按 `ctx.Direction` 自动计算旋转角度并播放。

---

## 3. 对象池与持久化溅射贴花（Zero-GC Pooling）

### 3.1 通用泛型特效池（`VfxPoolManager`）
- 预热所有高频特效（受击火花、刀光、弹壳/硝烟、残影对象、投射物），运行时零 `Instantiate` / `Destroy` GC 抖动。
- 每个池化对象实现 `IPoolableVfx` 接口（`OnSpawn(FeedbackContext ctx)` / `ReturnToPool()`），序列帧播放完毕后自动归还。

### 3.2 场景持久化贴花环形池（`PersistentDecalPool`）
用于实现高密度战斗后的视觉残留（如满墙/满地溅射痕迹），将性能控制与视觉表现合二为一：
- **底层数据结构**：固定容量的环形缓冲区（Ring Buffer，默认容量 `N = 300`，可在 SO 中调优）。当池满时直接复用最早的贴花对象，保证帧率恒定且零内存泄漏。
- **表面吸附算法**：
  1. 命中或击杀触发 `SpawnDecal == true` 时，从 `WorldPosition` 沿 `Direction` 展开 3–5 条小角度扇形 `Physics2D.Raycast`（仅检测 `Environment` 层）。
  2. 在命中墙面/地面处生成贴花，按碰撞表面法线（`hit.normal`）对齐旋转，随机微调尺寸与贴图变体索引。
  3. 贴花材质启用 `Sprite-Lit-Default`（或受 2D 光照影响），确保贴在墙上的痕迹同样能被动态光源照亮。

---

## 4. 调试与演示控制台（`DemoDebugOverlay`）

为提升开发自测与结课录屏效率，内置轻量级快捷键面板（仅在 Development Build 或开关开启时激活）：
- `F1`：一键增减风险/血债层数（快速预览高倍率特效与后处理强度）。
- `F2`：一键切换顿帧 / 震屏 / 后处理开关（用于对比展示 Juice Pipeline 架构价值）。
- `F3`：一键触发形态切换 / 重置形态。
- `F4`：一键清空当前所有持久化贴花与对象池。

---

## 5. 目录结构规范（特效模块）

```text
Assets/_Project/
├── Art/VFX/
│   ├── Sheets/               # CC0 像素特效序列帧（刀光、爆炸、火花、烟尘）
│   └── Decals/               # 墙面/地面持久化溅射贴花变体图集
├── Configs/VFX/              # VfxRegistrySO, HitstopConfigSO, PostProcessPresetSO
├── Prefabs/VFX/              # PooledAnimatedVfx, PooledAfterimage, PooledDecal
└── Scripts/Juice/            # CombatFeedbackBus, HitstopController, CameraImpulseDirector,
                              # PostProcessPulseDirector, VfxPoolManager, PersistentDecalPool, DemoDebugOverlay
```

---

## 6. 待填充内容清单（美术与策划占位）

- [ ] **特效色板与主题映射**：确定各形态攻击、受击、爆发与持久贴花的最终颜色主题（HDR 发光参数）。
- [ ] **形态切换与技能专属演出**：确定形态转场、关键圣物/技能对应的具体 VFX 组合编排。
- [ ] **音效事件挂载表（SFX）**：为 `FeedbackEventType` 枚举补充对应的音频资源与随机音高（Pitch）范围。
