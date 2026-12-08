# 04 AIGC 美术生产执行手册（Prompt Bible & Mixamo 动作迁移总表 v3）

> **文档定位**：本文件为《血债》原始美术素材的**一站式生产施工表**，按**生产章节 × 开发优先级（P0 / P1 / P2）**组织，完整覆盖：**人物与怪物基准设定（Nano Banana 2.1）→ 按需极值锚点 → 全角色分级动作清单与 Mixamo 检索词 → Omni 1.2 统一动作迁移模板 → VFX/交互物/场景**。  
> **配套本地工具**：[`tools/mixamo_to_omni_ref.py`](../../tools/mixamo_to_omni_ref.py)（基于本机 Blender 5.3 自动将任意 Mixamo `.fbx` / `.dae` 转为原地正侧面朝右 `16:9` `24fps` `≤3s` 纯绿幕 `.mp4`）。  
> **当前已合格原始素材（`design/raw_assets/`，命名规范见 [`design/raw_assets/README.md`](../../design/raw_assets/README.md)）**：
> - ✅ 莫德凯三视图与绿幕侧身基图：`characters/mordecai/refs/mordecai_ref_turnaround.jpg` / `mordecai_ref_side_profile.jpg`
> - ✅ 佛耶戈三视图与绿幕侧身基图：`characters/viego/refs/viego_ref_turnaround.jpg` / `viego_ref_side_profile.jpg`
> - ✅ 6 类敌人绿幕侧身基图：`enemies/<entity_id>/refs/<entity_id>_ref_side_profile.jpg`（`blood_thrall` / `inquisitor` / `silver_sentinel` / `blood_knight` / `blood_bat` / `blood_priest` 全部已就位）
> - ✅ 3 张核心极值锚点图（第 2 章全部补齐）：[`viego_anchor_blood_dash.jpg`](../../design/raw_assets/characters/viego/anchors/viego_anchor_blood_dash.jpg)（`16:9`）、[`mordecai_anchor_shoot_recoil.jpg`](../../design/raw_assets/characters/mordecai/anchors/mordecai_anchor_shoot_recoil.jpg)（`2:3`）、[`mordecai_anchor_lantern_slam.jpg`](../../design/raw_assets/characters/mordecai/anchors/mordecai_anchor_lantern_slam.jpg)（`16:9`）
> - ✅ 27 份 Mixamo 动作迁移参考视频（`*_ref.mp4`）：已全部由 [`tools/mixamo_to_omni_ref.py`](../../tools/mixamo_to_omni_ref.py) 从 `.fbx` 3D 骨骼等比平滑拉伸至 **`3.125s`（75 帧 @ 24fps，无停顿尾帧防 Omni 自由发挥）**，精确比率表见 [`mixamo_stretch_ratios.json`](../../design/raw_assets/mixamo_stretch_ratios.json)
> - ⭐ **一致性实测结论**：双主角投喂 Omni 1.2 时，**首选全三视图（`mordecai_ref_turnaround.jpg` / `viego_ref_turnaround.jpg`）作为身份参考**（转身/挥砍/翻滚时正背面细节一致性显著高于单侧面图，Prompt 中已加单角色防分屏约束）
> - ✅ 已有 Omni 1.2 成品动作母片：`mordecai_anim_idle.mp4`、`mordecai_anim_run.mp4`、`viego_anim_idle.mp4`
> - 📋 **开箱即用投喂清单（含已填好提示词与文件链接）**：[`05_Omni12_Production_Queue.md`](05_Omni12_Production_Queue.md)

---

## 第 0 章：生产总管线、优先级路线与“起始帧”决策树

### 0.1 三级开发优先级定义（先跑通 P0，再补 P1，最后冲 P2）
- **🔴 P0（可玩闭环必做 · 优先全部产完）**：双主角基准图（✅）+ 双主角全部核心操作动作（待机、疾跑、攻击、翻滚、跳跃、**受击、撞门、血影冲刺、死亡**）+ 3 类核心敌人（血奴杂兵、教廷火铳手、圣银重盾卫兵）+ 3 个交互物（宝箱、可撞碎木门、圣油祭坛）+ Theme 01 雨夜外城背景 + 摔灯爆裂 VFX。
- **🟡 P1（核心演出与爽感扩展 · 演示高光）**：莫德凯→佛耶戈**主动摔碎提灯变身演出** + 交互/咆哮动作 + 守关精英（重甲血骑）与空怪（血蝠斥候）+ 贯通银弹/沸血波纹 VFX + Theme 02 血染要塞背景。
- **🟢 P2（锦上添花加分项 · 工期富余再做）**：猩红血祭司 + 换弹/空中重砸等进阶动作 + Theme 03 地下炼金地窖背景。

### 0.2 到底哪些动作还需要“起始帧 / 极值锚点图”？
接入 **Mixamo + Omni 1.2 Motion Transfer** 后，**90% 的动作不再需要单独画起始帧**，可大幅省时省积分：

| 场景类别 | 是否需要 Nano Banana 2.1 起始/极值锚点？ | 生产路径 |
| :--- | :--- | :--- |
| **全部人形常规/高难动作**（疾跑、翻滚、受击、撞门、跳跃、挥砍、爪击、死亡、敌人攻击） | **❌ 不需要！** | 直接用 `绿幕侧身基图` + `Mixamo 转出的 3s 侧身参考视频` 喂给 Omni 1.2（见第 3–4 章） |
| **简单原地微动循环**（待机呼吸、血蝠悬停扇翼） | **❌ 不需要！** | 直接用 `绿幕侧身基图` 作为唯一 **Ingredient** 喂给 Omni 1.2（不要锁首尾帧） |
| **特殊非动捕/跨形态演出**（摔碎提灯变身、佛耶戈水平血影冲刺、莫德凯单手提灯开火、或不用 Mixamo 时的佛耶戈疾跑） | **✅ 需要 1 张 `16:9` 极值锚点图** | 用第 2 章的 Nano Banana 2.1 提示词先出 1 张极值姿态图，再与基准侧身图一起做 Omni 1.2 Multi-Ingredient |

### 0.3 Mixamo 下载与一键转片速查
1. **Mixamo 网站设置**：左侧素模统一选 **`Y Bot`** 或 **`X Bot`**（无多余饰品遮挡轮廓）；下载设置选 **`FBX Binary (.fbx)`** + **`With Skin`** + **`30 fps`** + **`Keyframe Reduction: none`**（不管网页上有没有 `In Place` 勾选框，直接下载即可）。
2. **本地一键批处理（自动去位移、转正侧面朝右、适配 ≤3s）**：
   ```bash
   # 常规动作（疾跑/翻滚/挥砍/跳跃）：完全锁定原地（默认 --inplace full）
   python3 tools/mixamo_to_omni_ref.py design/raw_assets/characters/mordecai/mixamo -o design/mixamo_videos

   # 受击击退 / 撞木门冲撞 / 死亡倒地：保留瞬间后仰或前撞重心偏移但绝不出画
   python3 tools/mixamo_to_omni_ref.py design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_hit.fbx --inplace detrend

   # 短循环疾跑（如 0.6s 循环）：无缝循环拼满 2.8s + 提速 20%
   python3 tools/mixamo_to_omni_ref.py design/mixamo_raw/fast_run.fbx --loop-to 2.8 --speed 1.2
   ```

---

## 第 1 章：人物与怪物基准设定（Nano Banana 2.1 绿幕正侧面全集）

> **画风铁律**：所有敌人生成时务必附上 **莫德凯三视图或绿幕侧身图** 作为 **Style Reference**；统一 `1:1` 宽边距、纯绿幕 `#00FF00`、`no floor shadow, no black ground line`。

### 1.1 双主角基准侧身图（🔴 P0 · ✅ 均已定稿）

#### 莫德凯 · 绿幕单侧面（✅ 已有 `characters/mordecai/refs/mordecai_ref_side_profile.jpg`）
```text
Based strictly on the attached character turnaround sheet of the weathered witch hunter. Single full-body character in strict 2D side-view profile facing right, calm ready stance with feet slightly staggered. Wearing his exact wide-brimmed dark gray buckled hat, weathered dark brown leather greatcoat with shoulder capelet, steel gorget over muted olive-gray tunic, double-buckled leather belt, dark gauntlets, buckled leather boots, silver short sword sheathed at hip. Holding his heavy iron oil lantern with a small warm amber flame forward in one hand and his long-barrel flintlock pistol ready in the other. Same crisp dark ink outlines and flat muted cel-shaded colors as reference, flat diffuse neutral lighting, no floor shadow, no black ground line. Isolated on a completely flat solid chromakey green background (#00FF00), zero gradients, centered.
```

#### 佛耶戈 · 绿幕单侧面（✅ 已有 `characters/viego/refs/viego_ref_side_profile.jpg`）
```text
Based strictly on the attached character turnaround sheet of the pale white-haired fallen vampire king. Single full-body character in strict 2D side-view profile facing right (mirrored from reference side profile so he faces right), predatory poised stance with feet slightly staggered. Wearing his exact jagged dark-iron crown, wild flowing waist-length white hair, tattered blood-stained ivory outer coat with dark charcoal lapel and inner tunic, glowing vertical crimson chest wound, iron wrist shackles with short hanging broken silver chains, dark leather boots, crimson blood-clawed fingers with faint wisps of crimson energy. Same crisp dark ink outlines and flat muted cel-shaded colors as reference, flat diffuse neutral lighting, no floor shadow, no black ground line. Isolated on a completely flat solid chromakey green background (#00FF00), zero gradients, centered.
```

---

### 1.2 怪物基准侧身图（Nano Banana 2.1 · `1:1` 宽边距 · ✅ 6 类均已定稿）

#### 【🔴 P0】1. 血奴杂兵 / 狂热教徒（✅ 已有 [`blood_thrall_ref_side_profile.jpg`](../../design/raw_assets/enemies/blood_thrall/refs/blood_thrall_ref_side_profile.jpg)）
```text
Matching the exact dark European medieval comic-book 2D game art style, crisp dark ink outlines, and flat muted cel-shaded colors of the attached reference sheet. Square 1:1 composition with generous empty green margin. Single full-body enemy in strict 2D side-view profile facing right, hunched aggressive creeping stance. Low-statured frenzied blood-thrall cultist wrapped in filthy tattered dark brown rags and rusted light iron shackles, pale gaunt limbs, small dim glowing red eyes, gripping a jagged rusted cleaver. Distinct hunched compact silhouette, flat diffuse neutral lighting, no floor shadow, no black ground line. Isolated on a completely flat solid chromakey green background (#00FF00), zero gradients, centered.
```

#### 【🔴 P0】2. 教廷火铳手 / 高台弩手（✅ 已有 [`inquisitor_ref_side_profile.jpg`](../../design/raw_assets/enemies/inquisitor/refs/inquisitor_ref_side_profile.jpg)）
```text
Matching the exact dark European medieval comic-book 2D game art style, crisp dark ink outlines, and flat muted cel-shaded colors of the attached reference sheet. Square 1:1 composition with generous empty green margin. Single full-body enemy in strict 2D side-view profile facing right, braced firing stance. Tall lean corrupt church inquisitor marksman wearing a dented dark iron kettle helmet, weathered charcoal hooded cloak with tarnished silver trim, leather bandolier, aiming a long heavy medieval matchlock arquebus horizontally straight ahead. Sharp horizontal weapon silhouette, flat diffuse neutral lighting, no floor shadow, no black ground line. Isolated on a completely flat solid chromakey green background (#00FF00), zero gradients, centered.
```

#### 【🔴 P0】3. 圣银重盾卫兵（✅ 已有 [`silver_sentinel_ref_side_profile.jpg`](../../design/raw_assets/enemies/silver_sentinel/refs/silver_sentinel_ref_side_profile.jpg)）
```text
Matching the exact dark European medieval comic-book 2D game art style, crisp dark ink outlines, and flat muted cel-shaded colors of the attached reference sheet. Square 1:1 composition with generous empty green margin. Single full-body enemy in strict 2D side-view profile facing right, immovable defensive guard stance. Broad-shouldered corrupt church heavy sentinel in dull gunmetal medieval plate armor and dark faded tabard, holding a massive full-body rectangular polished silver tower shield directly in front of him, short iron flanged mace held ready behind the shield. Unmistakable bulky boxy silhouette, flat diffuse neutral lighting, no floor shadow, no black ground line. Isolated on a completely flat solid chromakey green background (#00FF00), zero gradients, centered.
```

#### 【🟡 P1】4. 重甲血骑（✅ 已有 [`blood_knight_ref_side_profile.jpg`](../../design/raw_assets/enemies/blood_knight/refs/blood_knight_ref_side_profile.jpg)）
```text
Matching the exact dark European medieval comic-book 2D game art style, crisp dark ink outlines, and flat muted cel-shaded colors of the attached reference sheet. Wide 16:9 or 1:1 composition with generous empty green margin. Single full-body elite boss enemy in strict 2D side-view profile facing right, towering intimidating battle stance. Massive broad-shouldered vampire executioner knight wearing blackened jagged late-medieval full plate armor, tattered blood-red cape, horned iron great helm with glowing crimson eye slits, resting a huge chipped two-handed greatsword over his shoulder. Towering heavy silhouette, flat diffuse neutral lighting, no floor shadow, no black ground line. Isolated on a completely flat solid chromakey green background (#00FF00), zero gradients, centered.
```

#### 【🟡 P1】5. 血蝠斥候 / 飞扑血魔（✅ 已有 [`blood_bat_ref_side_profile.jpg`](../../design/raw_assets/enemies/blood_bat/refs/blood_bat_ref_side_profile.jpg)）
```text
Matching the exact dark European medieval comic-book 2D game art style, crisp dark ink outlines, and flat muted cel-shaded colors of the attached reference sheet. Wide 16:9 or 1:1 composition with generous empty green margin. Single full-body airborne enemy in strict 2D side-view profile facing right, hovering mid-air ready to dive. Sinister feral giant vampire blood-bat scout with leathery tattered obsidian wings spread wide in a sharp triangular silhouette, pale bony hunched torso, elongated dark crimson claws, small glowing red eyes. Distinct winged aerial silhouette, flat diffuse neutral lighting, no floor shadow, no black ground line. Isolated on a completely flat solid chromakey green background (#00FF00), zero gradients, centered.
```

#### 【🟢 P2】6. 猩红血祭司（✅ 已有 [`blood_priest_ref_side_profile.jpg`](../../design/raw_assets/enemies/blood_priest/refs/blood_priest_ref_side_profile.jpg)）
```text
Matching the exact dark European medieval comic-book 2D game art style, crisp dark ink outlines, and flat muted cel-shaded colors of the attached reference sheet. Square 1:1 composition with generous empty green margin. Single full-body enemy in strict 2D side-view profile facing right, upright ritual casting stance. Tall slender vampire blood-priest wearing heavy tattered dark-crimson ceremonial robes, a cold wrought-iron Venetian-medieval face mask, holding a tall crooked black-iron staff topped with a small glowing crimson blood sigil halo. Tall narrow silhouette with bright red focal point at top, flat diffuse neutral lighting, no floor shadow, no black ground line. Isolated on a completely flat solid chromakey green background (#00FF00), zero gradients, centered.
```

---

## 第 2 章：按需极值 / 起始锚点帧（Nano Banana 2.1 · ✅ 3 张核心锚点均已就绪）

> **当前进度**：2.1、2.2、2.3 三张核心锚点图均已产出并归档（其中 2.2 开火后坐为 `2:3`，2.1 与 2.3 为标准 `16:9`）；2.4 疾跑锚点因 `viego_mixamo_run_ref.mp4` 已就绪可暂跳过。可直接前往 [`05_Omni12_Production_Queue.md`](05_Omni12_Production_Queue.md) 投喂 Omni 1.2！

### 2.1 【🔴 P0】佛耶戈 · 血影冲刺定格姿态（✅ 已有 `16:9` · [`viego_anchor_blood_dash.jpg`](../../design/raw_assets/characters/viego/anchors/viego_anchor_blood_dash.jpg)）
- **参考图**：`characters/viego/refs/viego_ref_side_profile.jpg`
- **成品归档**：[`characters/viego/anchors/viego_anchor_blood_dash.jpg`](../../design/raw_assets/characters/viego/anchors/viego_anchor_blood_dash.jpg)（`16:9`）
```text
Based strictly on the attached pale white-haired fallen vampire king reference. Wide 16:9 shot with generous empty chromakey green (#00FF00) margin on all sides. Single full-body 2D side-view airborne high-speed dash pose facing right. Body stretched almost horizontally forward like a razor-sharp crimson lance suspended mid-air, lead blood-clawed arm thrust straight ahead piercing forward, trailing arm and legs streamlined tightly behind, wild long white hair, tattered blood-stained ivory coat, and broken silver wrist chains streaming completely straight back horizontally. Exact same crisp dark ink outlines and flat muted cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely uniform solid chromakey green background (#00FF00), centered.
```

### 2.2 【🔴 P0】莫德凯 · 持灯单手开火后坐极值图（✅ 已有 `2:3` · [`mordecai_anchor_shoot_recoil.jpg`](../../design/raw_assets/characters/mordecai/anchors/mordecai_anchor_shoot_recoil.jpg)）
- **参考图**：`characters/mordecai/refs/mordecai_ref_side_profile.jpg`
- **成品归档**：[`characters/mordecai/anchors/mordecai_anchor_shoot_recoil.jpg`](../../design/raw_assets/characters/mordecai/anchors/mordecai_anchor_shoot_recoil.jpg)（实际出图比例为 `2:3`，作为 Ingredient 投喂 Omni 1.2 `16:9` 不受影响）
```text
Based strictly on the attached weathered witch hunter reference. Wide 16:9 shot with generous empty chromakey green (#00FF00) margin, character centered at about 60% frame height. Strict 2D side-view profile facing right, captured at the explosive firing recoil peak of his flintlock pistol. Right arm extended horizontally straight forward firing the long-barrel flintlock pistol with the barrel kicked sharply upward by heavy recoil, torso snapped slightly back bracing against the kick, left hand pulling his heavy iron oil lantern back for counterweight, dark brown leather greatcoat flaring backward sharply. No muzzle smoke or fire VFX so the weapon silhouette stays clean. Exact same crisp dark ink outlines and flat cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely uniform solid chromakey green background (#00FF00).
```

### 2.3 【🟡 P1】莫德凯 · 怒砸提灯爆裂核心转折帧（✅ 已有 `16:9` · [`mordecai_anchor_lantern_slam.jpg`](../../design/raw_assets/characters/mordecai/anchors/mordecai_anchor_lantern_slam.jpg)）
- **参考图**：`characters/mordecai/refs/mordecai_ref_side_profile.jpg`
- **成品归档**：[`characters/mordecai/anchors/mordecai_anchor_lantern_slam.jpg`](../../design/raw_assets/characters/mordecai/anchors/mordecai_anchor_lantern_slam.jpg)（`16:9`）
```text
Based strictly on the attached weathered witch hunter reference. Wide 16:9 shot with generous empty chromakey green (#00FF00) margin, character centered at about 60% frame height. Strict 2D side-view profile facing right, captured at the violent climax of slamming his heavy iron oil lantern downward onto the ground. Character hunched aggressively forward on one bent knee, arm driven sharply downward smashing the iron lantern into shattering glass fragments and a compact fierce burst of warm amber flame turning crimson at the edges, his weathered dark brown greatcoat blowing violently upward and back from the shockwave. Exact same crisp dark ink outlines and flat cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely uniform solid chromakey green background (#00FF00).
```

### 2.4 【备选 · ⬜ 暂跳过】佛耶戈 · 45° 腾空疾跑锚点图（因已有 `viego_mixamo_run_ref.mp4` 可跳过）
- **参考图**：`characters/viego/refs/viego_ref_side_profile.jpg`
- **输出命名**：`characters/viego/anchors/viego_anchor_sprint_peak.jpg`
```text
Based strictly on the attached pale white-haired fallen vampire king reference. Wide 16:9 shot with generous empty solid chromakey green (#00FF00) margin on both left and right sides, character occupies about 60% of frame height. Strict 2D side-view profile facing right, captured at the airborne mid-stride peak of an explosive high-speed feral sprint. Torso aggressively leaned forward at a steep 45-degree angle like a lunging predator, head thrust forward ahead of hips, front knee driving sharply forward, back leg kicked far behind at full extension with both dark boots lifted off the ground. Wild waist-length white hair, tattered blood-stained ivory coat tails, and broken silver wrist chains whipped completely straight back horizontally by rushing wind, crimson blood-clawed arms swept dynamically back. Exact same crisp dark ink outlines and flat muted cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely uniform solid chromakey green background (#00FF00).
```

---

## 第 3 章：全角色动作扩展分级表 & Mixamo 参考视频总表（✅ 27 份均等比拉伸至 `3.125s`）

> **当前进度**：27 份 `.fbx` 均已等比平滑拉伸至 **`3.125s`（75 帧 @ 24fps，全程无静帧停顿）**，完整机器可读比率表存放在 [`design/raw_assets/mixamo_stretch_ratios.json`](../../design/raw_assets/mixamo_stretch_ratios.json)（`stretch_ratio = 3.125 / 原时长`，即后期抽帧或 Unity 还原 1:1 原速的倍速系数）。  
> **直接开工**：已切换为全三视图参考、标明每条拉伸比率并填好完整提示词的执行清单见 **[`05_Omni12_Production_Queue.md`](05_Omni12_Production_Queue.md)**！

### 3.1 莫德凯（持灯猎人）动作矩阵
> **目录**：[`design/raw_assets/characters/mordecai/mixamo/`](../../design/raw_assets/characters/mordecai/mixamo/)（11 份 `*_ref.mp4` 均已等比拉伸至 `3.125s` ✅）

| 优先级 | 动作名称 | 状态 / 方式 | 已转好的 Omni 参考视频（均 `3.125s / 75f`） | 原时长 → 拉伸比率 | 根位移 / 备注 |
| :---: | :--- | :--- | :--- | :---: | :--- |
| 🔴 **P0** | 持灯待机呼吸 | ✅ 成品母片已完成 | [`mordecai_anim_idle.mp4`](../../design/raw_assets/characters/mordecai/motions/mordecai_anim_idle.mp4) | — | 纯 Ingredients 已完成 |
| 🔴 **P0** | 持灯战术奔跑 | ✅ 成品母片已完成 | [`mordecai_anim_run.mp4`](../../design/raw_assets/characters/mordecai/motions/mordecai_anim_run.mp4) | — | 纯 Ingredients 已完成 |
| 🔴 **P0** | **短剑斩击 A（斜下劈）** | ✅ 参考视频就绪 | [`mordecai_mixamo_slash_a_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_slash_a_ref.mp4) | `1.500s → ×2.083` | `full` 原地 |
| 🔴 **P0** | **短剑斩击 B（反手上撩）** | ✅ 参考视频就绪 | [`mordecai_mixamo_slash_b_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_slash_b_ref.mp4) | `1.667s → ×1.875` | `full` 原地 |
| 🔴 **P0** | **燧发火铳瞄准开火** | ✅ 参考视频就绪 / 锚点 2.2 | [`mordecai_mixamo_shoot_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_shoot_ref.mp4) | `2.533s → ×1.234` | `detrend` |
| 🔴 **P0** | **战术前滚翻（Roll）** | ✅ 参考视频就绪 | [`mordecai_mixamo_roll_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_roll_ref.mp4)<br>[`mordecai_mixamo_fall_to_roll_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_fall_to_roll_ref.mp4) | `2.367s → ×1.320`<br>`1.800s → ×1.736` | `full` 去位移原地 |
| 🔴 **P0** | **起跳 / 滞空 / 下落落地** | ✅ 参考视频就绪 | [`mordecai_mixamo_jump_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_jump_ref.mp4)<br>[`mordecai_mixamo_fall_idle_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_fall_idle_ref.mp4)<br>[`mordecai_mixamo_land_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_land_ref.mp4) | `1.000s → ×3.125`<br>`0.700s×4 → ×1.116`<br>`1.067s → ×2.930` | `full`（滞空 4 周期无缝） |
| 🔴 **P0** | **人物受击硬直（Hit React）** | ✅ 参考视频就绪 | [`mordecai_mixamo_hit_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_hit_ref.mp4) | `1.000s → ×3.125` | `none`（自然退步零滑步） |
| 🔴 **P0** | **死亡倒地（Death）** | ✅ 参考视频就绪 | [`mordecai_mixamo_death_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_death_ref.mp4) | `2.567s → ×1.218` | `none` + `yaw=180°` 朝右 |
| 🟡 **P1** | **主动摔碎提灯变身** | ✅ 锚点 2.3 就绪（Omni 5s） | 锚点：[`mordecai_anchor_lantern_slam.jpg`](../../design/raw_assets/characters/mordecai/anchors/mordecai_anchor_lantern_slam.jpg) (`16:9`) | — | 走 05 清单第 12 条 5s |
| 🟡 **P1** | **开宝箱 / 点燃祭坛交互** | ✅ 参考视频就绪 | [`mordecai_mixamo_interact_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_interact_ref.mp4) | `5.000s(15..165f) → ×0.625` | `full`（已裁末尾空站） |
| 🟢 **P2** | 火铳换弹（Reload） | ⬜ 无 FBX（纯 Ingredients） | — | — | 见 05 清单第 14 条 |
| 🟢 **P2** | 急停刹车 / 受击大击飞 | ⬜ 无 FBX（可选） | — | — | Mixamo: `Run To Stop` / `Knocked Back` |

### 3.2 佛耶戈（狂暴疯王）动作矩阵
> **目录**：[`design/raw_assets/characters/viego/mixamo/`](../../design/raw_assets/characters/viego/mixamo/)（7 份专属 `*_ref.mp4` 均已等比拉伸至 `3.125s` ✅；跳跃/滞空/受击共用莫德凯 `*_ref.mp4`）

| 优先级 | 动作名称 | 状态 / 方式 | 已转好的 Omni 参考视频（均 `3.125s / 75f`） | 原时长 → 拉伸比率 | 根位移 / 备注 |
| :---: | :--- | :--- | :--- | :---: | :--- |
| 🔴 **P0** | 狂暴待机呼吸 | ✅ 成品母片已完成 | [`viego_anim_idle.mp4`](../../design/raw_assets/characters/viego/motions/viego_anim_idle.mp4) | — | 纯 Ingredients 已完成 |
| 🔴 **P0** | **45° 前倾极速疾跑** | ✅ 参考视频就绪 | [`viego_mixamo_run_ref.mp4`](../../design/raw_assets/characters/viego/mixamo/viego_mixamo_run_ref.mp4) | `0.533s×6 → ×0.977` | `full` 原地（6 周期无缝） |
| 🔴 **P0** | **血爪连招 1（右爪横撕）** | ✅ 参考视频就绪 | [`viego_mixamo_claw_1_ref.mp4`](../../design/raw_assets/characters/viego/mixamo/viego_mixamo_claw_1_ref.mp4) | `2.400s → ×1.302` | `full` 原地 |
| 🔴 **P0** | **血爪连招 2（斜劈 / 组合撕裂）** | ✅ 参考视频就绪 | [`viego_mixamo_claw_2_ref.mp4`](../../design/raw_assets/characters/viego/mixamo/viego_mixamo_claw_2_ref.mp4)<br>[`viego_mixamo_claw_combo_ref.mp4`](../../design/raw_assets/characters/viego/mixamo/viego_mixamo_claw_combo_ref.mp4) | `2.267s → ×1.379`<br>`4.200s → ×0.744` | `full` 原地 |
| 🔴 **P0** | **血爪连招 3（疾跑跃扑撕裂）** | ✅ 参考视频就绪 | [`viego_mixamo_claw_pounce_ref.mp4`](../../design/raw_assets/characters/viego/mixamo/viego_mixamo_claw_pounce_ref.mp4) | `3.667s → ×0.852` | `full` 去位移原地 |
| 🔴 **P0** | **血影冲刺（Blood Dash）** | ✅ 锚点 2.1 就绪（`16:9`） | 锚点：[`viego_anchor_blood_dash.jpg`](../../design/raw_assets/characters/viego/anchors/viego_anchor_blood_dash.jpg) (`16:9`) | — | 静态定格可用；微动见 05 第 27 条 |
| 🔴 **P0** | **撞击木门 / 破门冲撞（Door Bash）** | ✅ 借用跃扑 / 或无 FBX 版 | 先测 [`viego_mixamo_claw_pounce_ref.mp4`](../../design/raw_assets/characters/viego/mixamo/viego_mixamo_claw_pounce_ref.mp4) | `3.667s → ×0.852` | 见 05 清单第 20 / 28 条 |
| 🔴 **P0** | **二段跳 / 滞空下落** | ✅ 共用莫德凯参考视频 | [`mordecai_mixamo_jump_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_jump_ref.mp4)<br>[`mordecai_mixamo_fall_idle_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_fall_idle_ref.mp4)<br>[`mordecai_mixamo_land_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_land_ref.mp4) | `×3.125`<br>`×1.116 (4周期)`<br>`×2.930` | 共用莫德凯模板 |
| 🔴 **P0** | **受击硬直（Hit React）** | ✅ 共用莫德凯参考视频 | [`mordecai_mixamo_hit_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_hit_ref.mp4) | `1.000s → ×3.125` | 共用莫德凯模板 |
| 🟡 **P1** | **失血死亡 / 跪倒化雾** | ✅ 参考视频就绪 | [`viego_mixamo_death_ref.mp4`](../../design/raw_assets/characters/viego/mixamo/viego_mixamo_death_ref.mp4) | `3.900s → ×0.801` | `none` 自然倒地 |
| 🟡 **P1** | **狂暴咆哮（Roar / 苏醒演出）** | ✅ 参考视频就绪 | [`viego_mixamo_roar_ref.mp4`](../../design/raw_assets/characters/viego/mixamo/viego_mixamo_roar_ref.mp4) | `2.833s → ×1.103` | `full` 原地 |
| 🟢 **P2** | 落地重砸 / 处决撕裂 | ⬜ 无 FBX（可选） | — | — | 见 05 清单第 29 条 |

### 3.3 双势力敌人动作矩阵（按 P0 / P1 / P2 渐进产片）
> **P0 核心敌人参考视频目录**：`design/raw_assets/enemies/{blood_thrall,inquisitor,silver_sentinel}/mixamo/`（9 份均已等比拉伸至 `3.125s` ✅；受击硬直统一共用 [`mordecai_mixamo_hit_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_hit_ref.mp4)）

| 优先级 | 敌人 | 状态 | 已转好的 Omni 参考视频（均 `3.125s / 75f`） | 原时长 → 拉伸比率 | 根位移 / 备注 |
| :---: | :--- | :--- | :--- | :---: | :--- |
| 🔴 **P0** | **1. 血奴杂兵** | ✅ 参考视频就绪 | 跑：[`blood_thrall_mixamo_run_ref.mp4`](../../design/raw_assets/enemies/blood_thrall/mixamo/blood_thrall_mixamo_run_ref.mp4)<br>攻：[`blood_thrall_mixamo_attack_ref.mp4`](../../design/raw_assets/enemies/blood_thrall/mixamo/blood_thrall_mixamo_attack_ref.mp4)<br>受击：共用 [`mordecai_mixamo_hit_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_hit_ref.mp4)<br>死：[`blood_thrall_mixamo_death_ref.mp4`](../../design/raw_assets/enemies/blood_thrall/mixamo/blood_thrall_mixamo_death_ref.mp4) | 跑：`0.800s×4 → ×0.977`<br>攻：`2.633s → ×1.187`<br>受击：`1.000s → ×3.125`<br>死：`2.967s → ×1.053` | 跑：`full` (4周期)<br>攻：`full`<br>受击/死：`none` |
| 🔴 **P0** | **2. 教廷火铳手** | ✅ 参考视频就绪 | 走：[`inquisitor_mixamo_walk_ref.mp4`](../../design/raw_assets/enemies/inquisitor/mixamo/inquisitor_mixamo_walk_ref.mp4)<br>攻：[`inquisitor_mixamo_shoot_ref.mp4`](../../design/raw_assets/enemies/inquisitor/mixamo/inquisitor_mixamo_shoot_ref.mp4)<br>受击：共用 [`mordecai_mixamo_hit_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_hit_ref.mp4)<br>死：[`inquisitor_mixamo_death_ref.mp4`](../../design/raw_assets/enemies/inquisitor/mixamo/inquisitor_mixamo_death_ref.mp4) | 走：`1.300s×2 → ×1.202`<br>攻：`2.567s → ×1.218`<br>受击：`1.000s → ×3.125`<br>死：`3.433s → ×0.910` | 走：`full` (2周期)<br>攻/受击/死：`none` |
| 🔴 **P0** | **3. 圣银重盾卫兵** | ✅ 参考视频就绪 | 走：[`silver_sentinel_mixamo_walk_ref.mp4`](../../design/raw_assets/enemies/silver_sentinel/mixamo/silver_sentinel_mixamo_walk_ref.mp4)<br>攻：[`silver_sentinel_mixamo_attack_ref.mp4`](../../design/raw_assets/enemies/silver_sentinel/mixamo/silver_sentinel_mixamo_attack_ref.mp4)<br>受击：共用 [`mordecai_mixamo_hit_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_hit_ref.mp4)<br>死：[`silver_sentinel_mixamo_death_ref.mp4`](../../design/raw_assets/enemies/silver_sentinel/mixamo/silver_sentinel_mixamo_death_ref.mp4) | 走：`1.100s×3 → ×0.947`<br>攻：`1.000s → ×3.125`<br>受击：`1.000s → ×3.125`<br>死：`3.900s → ×0.801` | 走：`full` (3周期)<br>攻：`full`<br>受击/死：`none` |
| 🟡 **P1** | **4. 重甲血骑（精英）** | ✅ 共用重盾卫兵参考视频 | 走：[`silver_sentinel_mixamo_walk_ref.mp4`](../../design/raw_assets/enemies/silver_sentinel/mixamo/silver_sentinel_mixamo_walk_ref.mp4)<br>攻：[`silver_sentinel_mixamo_attack_ref.mp4`](../../design/raw_assets/enemies/silver_sentinel/mixamo/silver_sentinel_mixamo_attack_ref.mp4)<br>受击：共用 [`mordecai_mixamo_hit_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_hit_ref.mp4)<br>死：[`silver_sentinel_mixamo_death_ref.mp4`](../../design/raw_assets/enemies/silver_sentinel/mixamo/silver_sentinel_mixamo_death_ref.mp4) | 同重盾卫兵（`×0.947` / `×3.125` / `×3.125` / `×0.801`） | 共用重盾卫兵模板 |
| 🟡 **P1** | **5. 血蝠斥候（空怪）** | ⬜ 无 FBX（纯 Ingredients） | — | — | 见 05 清单第 50–52 条 |
| 🟢 **P2** | **6. 猩红血祭司** | ⬜ 无专属 FBX（受击共用） | 受击：共用 [`mordecai_mixamo_hit_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_hit_ref.mp4)<br>待机/施法/死：纯 Ingredients | 受击：`1.000s → ×3.125` | 见 05 清单第 53–56 条 |

---

## 第 4 章：Omni 1.2 统一提示词模板库（复制即用）

> **核心优势**：第 3 章的几十个 Mixamo 动作**不需要逐条手写长提示词**！只需根据角色选下面对应的统一模板，替换方括号中的 `[ACTION_DESC]` 即可批量投喂 Google Flow（Omni 1.2 · `16:9` · `3s` · Draft/720p）。

### 4.1 统一模板 A：Omni 1.2 动作迁移通用提示词（Motion Transfer Master）

#### A1 · 莫德凯专属动作迁移模板
- **输入**：Ingredient ① = `characters/mordecai/refs/mordecai_ref_side_profile.jpg` + Reference Video ② = `Mixamo 3s 侧身绿幕 .mp4`
```text
Transfer the exact body motion, posture, limb trajectories, weight shift, and snappy combat timing from the reference motion video directly onto the weathered medieval witch hunter from the reference character image, performing [ACTION_DESC]. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his weapons and coat never clip the edges. Keep all character identity details strictly locked: wide-brimmed dark gray buckled hat, weathered dark brown leather greatcoat flaring naturally with momentum, steel gorget, buckled leather boots, [WEAPON_RULE]. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors as the character image, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```
> **莫德凯 `[ACTION_DESC]` 与 `[WEAPON_RULE]` 速填表**：
> - **短剑斩击 A**：`[ACTION_DESC]` = `an explosive downward diagonal short sword slash` ｜ `[WEAPON_RULE]` = `wielding his gleaming unsheathed silver short sword in his striking hand while keeping his heavy iron oil lantern braced in his off-hand`
> - **短剑斩击 B**：`[ACTION_DESC]` = `a razor-sharp upward horizontal reverse backhand sword slash` ｜ `[WEAPON_RULE]` = 同上
> - **战术翻滚**：`[ACTION_DESC]` = `a fast agile forward combat dodge roll` ｜ `[WEAPON_RULE]` = `keeping his heavy iron oil lantern tucked safely near his chest and his silver short sword sheathed at his hip`
> - **起跳 / 下落**：`[ACTION_DESC]` = `a vertical jump and landing cycle` ｜ `[WEAPON_RULE]` = `holding his iron oil lantern forward in one hand and flintlock pistol in the other`
> - **人物受击**：`[ACTION_DESC]` = `a sharp recoiling hit-stagger reaction from a frontal blow` ｜ `[WEAPON_RULE]` = `gripping his iron oil lantern and flintlock pistol tightly while stumbling slightly back`
> - **死亡倒地**：`[ACTION_DESC]` = `a dramatic collapse and fall to the ground upon fatal defeat` ｜ `[WEAPON_RULE]` = `his iron lantern slipping from his hand as he collapses`
> - **开宝箱 / 祭坛交互**：`[ACTION_DESC]` = `a brief kneeling reach-forward interaction` ｜ `[WEAPON_RULE]` = `holding his iron oil lantern steady in one hand while reaching forward with the other`

---

#### A2 · 佛耶戈专属动作迁移模板
- **输入**：Ingredient ① = `characters/viego/refs/viego_ref_side_profile.jpg` + Reference Video ② = `Mixamo 3s 侧身绿幕 .mp4`
```text
Transfer the exact body motion, aggressive torso angle, limb trajectories, speed cadence, and visceral weight shift from the reference motion video directly onto the pale white-haired fallen vampire king from the reference character image, performing [ACTION_DESC]. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his limbs, hair, and tattered coat never clip the edges. Keep all character identity details strictly locked: jagged dark-iron crown, glowing vertical crimson chest wound, dark leather boots, razor-sharp crimson blood-clawed hands, with his wild waist-length white hair, tattered blood-stained ivory outer coat, and broken silver wrist chains whipping dynamically with the force and velocity of the motion. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors as the character image, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```
> **佛耶戈 `[ACTION_DESC]` 速填表**：
> - **45° 极速疾跑**：`a furious high-speed forward-leaning predatory sprint cycle with crisp airborne suspension strides, hair, coat, and chains whipping straight back horizontally, accompanied by rapid fierce footfalls and rushing wind`
> - **血爪连招 1**：`a savage lunging right-hand horizontal blood-claw rake slash`
> - **血爪连招 2**：`a ferocious spinning upward reverse left-hand blood-claw tear`
> - **血爪连招 3**：`a devastating lunging double-claw X-rend pounce finisher`
> - **撞击木门 / 破门冲撞**：`a violent high-velocity forward shoulder-bash and double-claw ramming slam to smash straight through a heavy barrier, body driving aggressively forward with unstoppable feral momentum`
> - **二段跳 / 滞空**：`an agile feral mid-air leap and predatory drop`
> - **人物受击**：`a sharp snarling hit-recoil stagger from a frontal strike`
> - **死亡跪倒**：`an agonizing collapse onto his knees and fall as crimson mist fades from his claws`
> - **狂暴咆哮**：`an unhinged chest-thrusting feral roar throwing his head back and spreading both crimson blood-clawed arms wide`

---

#### A3 · 通用敌人动作迁移模板（适配全部 5 类人形敌人）
- **输入**：Ingredient ① = `对应敌人绿幕侧身基准图` + Reference Video ② = `Mixamo 3s 侧身绿幕 .mp4`
```text
Transfer the exact body motion, silhouette rhythm, weapon swing or stance shift, and timing from the reference motion video directly onto the medieval dark-fantasy enemy character from the reference image, performing [ACTION_DESC]. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so weapons, shields, and capes never clip the edges. Preserve every visual detail, silhouette proportion, weapon, and armor piece from the reference enemy image identically. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```
> **示例 `[ACTION_DESC]`**：
> - 血奴杂兵：`a frenzied hunched shambling run cycle` / `a wild overhead rusted cleaver chop` / `a violent hit recoil and collapse death`
> - 教廷火铳手：`a braced matchlock arquebus firing recoil and recovery`
> - 圣银重盾卫兵：`a heavy shield-raised marching advance` / `a brutal heavy silver tower-shield bash and iron mace strike` / `a staggered shield-break recoil`
> - 重甲血骑：`an intimidating heavy armored march with two-handed greatsword` / `a telegraphed crushing overhead greatsword cleave` / `a heavy armored kneeling collapse death`
> - 猩红血祭司：`a solemn dark ritual staff-raising blood-buff chant`

---

### 4.2 统一模板 B：Omni 1.2 纯 Ingredients 循环动作模板（免参考视频）

适用于 **佛耶戈狂暴待机、血蝠悬停扇翼、敌人静态待机**：
- **输入**：Ingredient = `对应角色绿幕侧身基准图`（**不设首尾帧**），`1:1` 或 `16:9`，`3s–5s`
```text
Seamless looping 2D side-view in-place [LOOP_ACTION_DESC] facing right, featuring the exact character from the reference ingredient. Locked static orthographic camera, zero camera movement, generous empty green margin, character stays strictly centered on an invisible horizontal baseline. Exact same dark European medieval comic-book 2D art style, crisp dark ink linework, and flat muted cel-shaded colors as the reference, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```
> **常用 `[LOOP_ACTION_DESC]`**：
> - **佛耶戈狂暴待机（🔴 P0）**：`predatory idle breathing stance: unhinged feral chest heaving, wild long white hair and tattered blood-stained ivory coat hems drifting restlessly, broken silver wrist chains swaying faintly, crimson blood-claws flexing with faint wisps of crimson aura`
> - **血蝠斥候悬停扇翼（🟡 P1）**：`menacing mid-air hovering wing-flap cycle: leathery tattered obsidian wings beating powerfully up and down in a crisp rhythmic loop, pale bony torso bobbing slightly with each downstroke, elongated crimson claws poised to dive`
> - **血蝠斥候斜向俯冲扑咬（🟡 P1，单次 3s）**：把开头 `Seamless looping` 改为 `Explosive single-pass`，填 `aerial dive-bomb claw lunge: brief upward wing-tuck anticipation followed by a razor-fast diagonal forward dive thrusting elongated crimson claws ahead, then snapping wings wide to pull back up`

---

### 4.3 统一模板 C：Omni 1.2 Multi-Turn 对话精修话术（出片微瑕直接修，不浪费积分）

- **提速 / 加大前倾（疾跑或打击偏软时）**：
  ```text
  Keep the exact same character design, crisp dark ink art style, static orthographic camera, and completely flat solid chromakey green background (#00FF00) with no ground line. Make the motion significantly faster, snappier, and more aggressive: increase movement speed by 1.5x, exaggerate the forward lean and limb extension at the impact/stride peak, and remove any slow floaty transitions.
  ```
- **消除脚底黑线或阴影（若视频底部出现横线）**：
  ```text
  Keep the exact same animation, character design, and timing, but completely remove the black ground line and any shadows beneath the character's boots so the character stands on completely clean, uniform flat solid chromakey green (#00FF00).
  ```
- **补回丢失的武器或提灯**：
  ```text
  Keep the exact same motion, camera, and flat green background (#00FF00), but make sure the character consistently holds [WEAPON/LANTERN] clearly visible throughout every frame without disappearing or morphing.
  ```

---

### 4.4 特殊演出专有提示词（不适合纯 Mixamo 迁移的 3 个高光动作）

#### 1. 【🔴 P0】莫德凯 · 持灯单手开火与后坐（Omni 1.2 · `16:9` · `3s`）
- **Ingredients**：`characters/mordecai/refs/mordecai_ref_side_profile.jpg` + `characters/mordecai/anchors/mordecai_anchor_shoot_recoil.jpg`
```text
Fast crisp 2D side-view combat animation facing right, featuring the exact weathered witch hunter from the reference ingredients. Locked static orthographic camera, zero camera shake or zoom, wide 16:9 framing with generous green margin. Action sequence on an invisible horizontal baseline: starting from his calm lantern-holding stance, he swiftly whips his long-barrel flintlock pistol horizontally forward to aim, fires with an explosive instantaneous upward wrist recoil and sharp backward shoulder snap as his dark brown greatcoat flares back while keeping his heavy iron oil lantern held steady in his left hand, then decisively lowers the pistol back into ready stance. Whip-fast snappy combat timing, no slow motion. Exact same crisp dark ink linework and flat cel-shaded colors, flat neutral lighting, no floor shadow, no black ground line, completely flat solid chromakey green background (#00FF00).
```

#### 2. 【🟡 P1】莫德凯 → 佛耶戈 · 主动摔碎提灯核心变身演出（Omni 1.2 · `16:9` · `5s`）
- **Ingredients**：① `characters/mordecai/refs/mordecai_ref_side_profile.jpg` + ② `characters/mordecai/anchors/mordecai_anchor_lantern_slam.jpg` + ③ `characters/viego/refs/viego_ref_side_profile.jpg`
```text
Dramatic 2D side-view transformation animation facing right, smoothly transitioning from the weathered brown-coated witch hunter (first reference) into the pale white-haired crowned vampire king (third reference). Locked static orthographic camera, zero camera movement, wide 16:9 framing with generous green margin, character stays centered on the same invisible horizontal baseline. Fast visceral sequence: (0-1.5s) the hunter fiercely raises his iron oil lantern high overhead with clenched jaw and violently slams it downward to shatter it in a sharp flash of amber-to-crimson flame; (1.5-3.5s) he hunches in sudden agony as glowing crimson energy rips vertically through his chest, his hat and dark brown greatcoat shredding away into dark wisps while wild long white hair and a jagged dark-iron crown erupt outward; (3.5-5s) the pale white-haired fallen vampire king in tattered blood-stained ivory coat and broken silver wrist chains surges upright into a roaring predatory combat stance with crimson blood-claws extended forward. Exact same crisp dark ink outlines and flat cel-shaded colors throughout, flat neutral lighting, no floor shadow, no black ground line, completely flat solid chromakey green background (#00FF00).
```

#### 3. 【备选 · 🔴 P0】佛耶戈 · 血影冲刺滞空微动（Omni 1.2 · `16:9` · `3s` · Ingredients = `锚点 2.1`）
```text
Seamless looping 2D side-view airborne supersonic dash pose facing right, featuring the exact pale white-haired fallen vampire king in horizontal lancing dash posture from the reference ingredient. Locked static orthographic camera, zero camera movement, character stays locked horizontally in the exact center of the frame. Fierce high-speed wind violently whipping his long white hair, tattered ivory coat tails, and broken silver wrist chains straight back horizontally while subtle wisps of crimson aura trail off his forward-thrust blood-claws. Exact same crisp dark ink outlines and flat cel-shaded colors, flat neutral lighting, no floor shadow, no black ground line, completely flat solid chromakey green background (#00FF00).
```

---

### 4.5 省积分纯图备选：横向 `1×4` 胶片条模板（Nano Banana 2.1 · `16:9`）

> 仅用于**极简杂兵受击/死亡**等不想消耗视频积分的 4 帧小动作；**严禁再用 2×2 四宫格**。
```text
Wide 16:9 horizontal 1x4 filmstrip sprite sheet of 4 evenly spaced keyframes arranged in a single horizontal row from left to right, showing a 2D side-view [ACTION] facing right, using the exact enemy from the attached reference. No divider lines, no frames or borders. Every figure strictly shares the exact same height, identical scale, and identical invisible horizontal ground baseline across all 4 positions. Frame 1 (far left): [POSE 1]. Frame 2: [POSE 2]. Frame 3: [POSE 3]. Frame 4 (far right): [POSE 4]. Exact same crisp dark ink outlines and flat muted cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat solid chromakey green background (#00FF00).
```

---

## 第 5 章：招牌 VFX、核心交互物与三主题场景（按 P0 / P1 / P2 排期）

### 5.1 核心交互物（🔴 P0 必做 · Nano Banana 2.1 · `1:1` 绿幕单图 · 附莫德凯参考图作 Style Reference）

#### 【🔴 P0】1. 猎人专属宝箱（暖金铁边，一眼可辨）
```text
Matching the exact dark European medieval comic-book 2D game art style and crisp dark ink outlines of the attached reference. Single 2D side-view game prop: a sturdy medieval iron-bound oak supply chest with heavy tarnished brass lock and straps, subtle warm amber-gold metal highlights so it stands out in dark rooms, closed state. Flat diffuse neutral lighting, no floor shadow, no black ground line, isolated on a completely flat solid chromakey green background (#00FF00), centered.
```

#### 【🔴 P0】2A. 可撞碎中世纪木门 / 铁栅（完好裂纹态）
```text
Matching the exact dark European medieval comic-book 2D game art style and crisp dark ink outlines of the attached reference. Single 2D side-view tall vertical destructible barrier prop: a weathered rotting heavy medieval oak barricade door reinforced with rusted iron bands, visibly cracked and splintered across the middle to signal breakability. Flat diffuse neutral lighting, no floor shadow, no black ground line, isolated on a completely flat solid chromakey green background (#00FF00), centered.
```

#### 【🔴 P0】2B. 可撞碎木门 · 暴力碎裂飞溅演出（配合佛耶戈撞门慢放 · Omni 1.2 · `16:9` · `3s` · Ingredients = `2A 木门图`）
```text
Explosive 2D side-view prop destruction animation facing right, featuring the exact cracked medieval oak barricade door from the reference ingredient. Locked static orthographic camera, zero camera movement, wide 16:9 framing with generous green margin. Suddenly violently shattered from left to right by an unseen high-speed impact: jagged rotting oak planks, broken rusted iron bands, bent iron nails, and splinters burst forcefully outward to the right in crisp dramatic slow-motion suspension while dust puffs scatter cleanly. Exact same crisp dark ink outlines and flat cel-shaded colors, flat neutral lighting, no floor shadow, no black ground line, completely flat solid chromakey green background (#00FF00).
```

#### 【🔴 P0】3. 终点圣油祭坛（铸铁圣火盆座，重燃提灯地标）
```text
Matching the exact dark European medieval comic-book 2D game art style and crisp dark ink outlines of the attached reference. Single 2D side-view landmark interactive prop: a solemn medieval carved stone pedestal topped with a heavy wrought-iron sacred oil brazier basin etched with faint silver bands, holding a calm warm amber sacred flame. Strong recognizable silhouette, flat diffuse neutral lighting, no floor shadow, no black ground line, isolated on a completely flat solid chromakey green background (#00FF00), centered.
```

---

### 5.2 专有招牌 VFX 序列（Omni 1.2 · `16:9` · `3s` · 纯黑底 `#000000`）

*(常规火铳硝烟、基础刀光与火花直接采用 PVFX Foundry CC0 洗版；以下 3 个招牌大招用 Omni 1.2 纯黑底出片)*

#### 【🔴 P0】1. 主动摔碎提灯 / 过载爆裂
```text
Crisp 2D dark medieval fantasy game VFX animation, bold cel-shaded comic-book ink shapes, locked static orthographic camera, centered on a completely pure flat solid black background (#000000). Explosive lantern-shatter blood-flame shockwave sequence: starts as a tiny intense warm amber flame core cracking outward with sharp white-hot glass shards, instantly erupts into a violent expanding jagged ring of blinding crimson blood-fire swallowing the amber core, expands into a wide turbulent crimson shockwave with dark purple-red smoke tendrils, and rapidly dissipates into crisp floating crimson embers and dark ash sparks. High contrast, zero background glow haze touching frame edges, pure solid #000000 background.
```

#### 【🟡 P1】2. 贯通银弹（横向从左向右贯穿）
```text
Crisp 2D dark medieval black-powder game VFX animation, bold cel-shaded comic-book shapes, locked static orthographic camera, oriented strictly horizontally firing from left to right on a completely pure flat solid black background (#000000). Piercing silver flintlock shot trail sequence: intense white-amber muzzle ignition flash on the left, instantly launching a razor-sharp blinding silver-white bullet streak piercing horizontally across the frame with spiraling crisp gunpowder smoke rings, breaking into a luminous silver-orange energy wake and sharp sparks, then swiftly fading into wispy gray-white smoke ribbons. High contrast, pure solid #000000 background.
```

#### 【🟡 P1】3. 沸血波纹（贴地半月猩红剑气波）
```text
Crisp 2D dark medieval fantasy game VFX animation, bold cel-shaded comic-book shapes, locked static orthographic camera, centered and oriented strictly facing right on a completely pure flat solid black background (#000000). Ferocious crescent crimson blood-slash energy wave sequence: a compact razor-sharp glowing crimson crescent ignites, surging forward into a massive jagged forward-curving crescent wave of boiling neon-crimson blood with a blazing white-hot leading edge and whipping dark blood droplets, stretching and shredding into fierce crimson splatter arcs before dissipating into dark blood mist. High contrast, pure solid #000000 background.
```

---

### 5.3 三大中世纪主题无缝视差背景（Nano Banana 2.1 · `16:9` · 附莫德凯参考图作 Style Reference）

#### 【🔴 P0】Theme 01：雨夜外城刑场与城垛（Far 远景 + Mid 中景）
```text
Wide 16:9 horizontal seamless tileable 2D game parallax background layer (far distance), dark European late-medieval comic-book style matching the attached reference. Strict orthographic side-view, no foreground ground floor. Distant looming silhouette of a colossal medieval stone fortress and jagged battlements under heavy storm clouds, muted deep indigo-blue and wet slate-gray palette, faint distant lightning glow behind the towers, low contrast atmospheric rain mist, clean dark ink silhouettes. Left and right edges seamlessly tileable.
```
```text
Wide 16:9 horizontal seamless tileable 2D game parallax midground architecture layer, dark European late-medieval style matching the attached reference. Strict orthographic side-view, no foreground playable floor. Silhouetted ruined medieval outer castle wall arches, distant empty wooden gallows, tattered rain-soaked banners, and iron spiked palisades shrouded in cold indigo-blue rain fog. Muted low-brightness dark slate palette so foreground characters stand out clearly. Isolated on a completely flat solid chromakey green background (#00FF00) for sky transparency, left and right edges seamlessly tileable.
```

#### 【🟡 P1】Theme 02：血染要塞回廊与钟楼（Far 远景）
```text
Wide 16:9 horizontal seamless tileable 2D game parallax background layer (interior grand hall), dark European late-medieval style matching the attached reference. Strict orthographic side-view, no foreground ground floor. Cavernous dark medieval fortress nave interior with towering ribbed stone arches, tall narrow arched windows letting in faint cold violet moonlight beams, distant massive clocktower gears in deep shadow, smoky dark charcoal-brown and muted deep burgundy palette, low contrast atmospheric dust haze. Left and right edges seamlessly tileable.
```

#### 【🟢 P2】Theme 03：地下炼金地窖与旧王陵（Far 远景）
```text
Wide 16:9 horizontal seamless tileable 2D game parallax background layer (underground crypt), dark European late-medieval style matching the attached reference. Strict orthographic side-view, no foreground ground floor. Oppressive subterranean medieval stone crypt and sewer vaults, damp dark basalt arches, distant corroded copper alchemical pipes, hanging rusted iron cages and ancient stone sarcophagi obscured by faint murky verdigris-green low mist, very dark moody low-contrast palette. Left and right edges seamlessly tileable.
```
