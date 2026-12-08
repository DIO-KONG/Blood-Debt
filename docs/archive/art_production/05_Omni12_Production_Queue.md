# 05 Omni 1.2 动作生产逐条投喂清单（按角色与怪物分类 · 复制即用）

> **文档定位**：本文件配合 [`04_AIGC_Prompt_Bible.md`](04_AIGC_Prompt_Bible.md) 使用，将所有待产动作按**角色 / 怪物分类、顺序编号**展开为**开箱即用的执行清单**。  
> **使用方式**：在 Google Flow 中选择 **Gemini Omni 1.2 Flash（`16:9` · `3s` · Draft/720p）**，按条目拖入给定的**设定图 Ingredient ①**（双主角统一优先投喂**全三视图 `*_ref_turnaround.jpg`** 以锁定转身正背面一致性，可附带 `*_ref_side_profile.jpg`；怪物目前用侧身设定图）与 **`Ref Video ②`**（均已从 `.fbx` 等比平滑拉伸至 `3.125s / 75f`、无静帧尾帧），直接复制已填好槽位的完整英文 Prompt，产出合格后按**目标输出名**保存至 `motions/` 目录。  
> **拉伸比率表**：[`design/raw_assets/mixamo_stretch_ratios.json`](../../design/raw_assets/mixamo_stretch_ratios.json)（表中 `×R` 即 `3.125s / 原时长`；后期抽帧或 Unity 还原 1:1 原速时按 `×R` 倍速播放即可）。  
> **分类规则**：每个角色/怪物下先列**有 Mixamo 参考视频（`*_ref.mp4`）**的动作迁移任务；**无 FBX 参考**（锚点/纯 Ingredients/特殊演出）作为子类统一放在该分类末尾。

---

## 一、莫德凯（`mordecai` · 持灯压制态）

> **统一主设定图 Ingredient ①（全三视图）**：[`mordecai_ref_turnaround.jpg`](../../design/raw_assets/characters/mordecai/refs/mordecai_ref_turnaround.jpg)（可附 [`mordecai_ref_side_profile.jpg`](../../design/raw_assets/characters/mordecai/refs/mordecai_ref_side_profile.jpg) 锁纯绿幕侧身质感）  
> **已完成母片（跳过）**：✅ [`mordecai_anim_idle.mp4`](../../design/raw_assets/characters/mordecai/motions/mordecai_anim_idle.mp4)（待机）、✅ [`mordecai_anim_run.mp4`](../../design/raw_assets/characters/mordecai/motions/mordecai_anim_run.mp4)（奔跑）

### 1.1 有 Mixamo 参考视频（Motion Transfer · `16:9` · `3s`）

#### 1. [x] 【🔴 P0】短剑斩击 A（斜下劈）
- **设定图 ①（全三视图）**：[`mordecai_ref_turnaround.jpg`](../../design/raw_assets/characters/mordecai/refs/mordecai_ref_turnaround.jpg)（可选附 [`mordecai_ref_side_profile.jpg`](../../design/raw_assets/characters/mordecai/refs/mordecai_ref_side_profile.jpg)）
- **参考视频 ②**：[`mordecai_mixamo_slash_a_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_slash_a_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （原 1.500s） → **拉伸比 `×2.083`**（后期还原原速倍速：`2.083x`）
- **目标输出**：✅ [`mordecai_anim_slash_a.mp4`](../../design/raw_assets/characters/mordecai/motions/mordecai_anim_slash_a.mp4)
```text
Transfer the exact body motion, posture, limb trajectories, weight shift, and snappy combat timing from the reference motion video directly onto a single full-body figure of the weathered medieval witch hunter from the attached character turnaround sheet (do not split screen or show multiple turnaround views), performing an explosive downward diagonal short sword slash. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his weapons and coat never clip the edges. Keep all character identity details strictly locked: wide-brimmed dark gray buckled hat, weathered dark brown leather greatcoat flaring naturally with momentum, steel gorget, buckled leather boots, wielding his gleaming unsheathed silver short sword in his striking hand while keeping his heavy iron oil lantern braced in his off-hand. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors as the reference sheet, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### 2. [x] 【🔴 P0】短剑斩击 B（反手上撩）
- **设定图 ①（全三视图）**：[`mordecai_ref_turnaround.jpg`](../../design/raw_assets/characters/mordecai/refs/mordecai_ref_turnaround.jpg)（可选附 [`mordecai_ref_side_profile.jpg`](../../design/raw_assets/characters/mordecai/refs/mordecai_ref_side_profile.jpg)）
- **参考视频 ②**：[`mordecai_mixamo_slash_b_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_slash_b_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （原 1.667s） → **拉伸比 `×1.875`**（后期还原原速倍速：`1.875x`）
- **目标输出**：✅ [`mordecai_anim_slash_b.mp4`](../../design/raw_assets/characters/mordecai/motions/mordecai_anim_slash_b.mp4)
```text
Transfer the exact body motion, posture, limb trajectories, weight shift, and snappy combat timing from the reference motion video directly onto a single full-body figure of the weathered medieval witch hunter from the attached character turnaround sheet (do not split screen or show multiple turnaround views), performing a razor-sharp upward horizontal reverse backhand sword slash. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his weapons and coat never clip the edges. Keep all character identity details strictly locked: wide-brimmed dark gray buckled hat, weathered dark brown leather greatcoat flaring naturally with momentum, steel gorget, buckled leather boots, wielding his gleaming unsheathed silver short sword in his striking hand while keeping his heavy iron oil lantern braced in his off-hand. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors as the reference sheet, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### 3. [x] 【🔴 P0】燧发火铳瞄准开火（Mixamo 迁移版）
- **设定图 ①（全三视图）**：[`mordecai_ref_turnaround.jpg`](../../design/raw_assets/characters/mordecai/refs/mordecai_ref_turnaround.jpg)（可选附 [`mordecai_ref_side_profile.jpg`](../../design/raw_assets/characters/mordecai/refs/mordecai_ref_side_profile.jpg)）
- **参考视频 ②**：[`mordecai_mixamo_shoot_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_shoot_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （原 2.533s） → **拉伸比 `×1.234`**（后期还原原速倍速：`1.234x`）
- **目标输出**：✅ [`mordecai_anim_shoot.mp4`](../../design/raw_assets/characters/mordecai/motions/mordecai_anim_shoot.mp4) *(已采用第 13 条锚点版产出)*
```text
Transfer the exact body motion, posture, limb trajectories, weight shift, and snappy combat timing from the reference motion video directly onto a single full-body figure of the weathered medieval witch hunter from the attached character turnaround sheet (do not split screen or show multiple turnaround views), performing a decisive flintlock pistol aiming shot with sharp upward recoil kick and recovery. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his weapons and coat never clip the edges. Keep all character identity details strictly locked: wide-brimmed dark gray buckled hat, weathered dark brown leather greatcoat flaring naturally with momentum, steel gorget, buckled leather boots, gripping and firing his long-barrel flintlock pistol horizontally forward while holding his heavy iron oil lantern steady in his off-hand and keeping his silver short sword sheathed at his hip. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors as the reference sheet, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### 4. [x] 【🔴 P0】战术前滚翻（Roll）
- **设定图 ①（全三视图）**：[`mordecai_ref_turnaround.jpg`](../../design/raw_assets/characters/mordecai/refs/mordecai_ref_turnaround.jpg)（可选附 [`mordecai_ref_side_profile.jpg`](../../design/raw_assets/characters/mordecai/refs/mordecai_ref_side_profile.jpg)）
- **参考视频 ②**：[`mordecai_mixamo_roll_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_roll_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （原 2.367s） → **拉伸比 `×1.320`**（后期还原原速倍速：`1.320x`）
- **目标输出**：✅ [`mordecai_anim_roll.mp4`](../../design/raw_assets/characters/mordecai/motions/mordecai_anim_roll.mp4)
```text
Transfer the exact body motion, posture, limb trajectories, weight shift, and snappy combat timing from the reference motion video directly onto a single full-body figure of the weathered medieval witch hunter from the attached character turnaround sheet (do not split screen or show multiple turnaround views), performing a fast agile forward combat dodge roll. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his weapons and coat never clip the edges. Keep all character identity details strictly locked: wide-brimmed dark gray buckled hat, weathered dark brown leather greatcoat flaring naturally with momentum, steel gorget, buckled leather boots, keeping his heavy iron oil lantern tucked safely near his chest and his silver short sword sheathed at his hip. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors as the reference sheet, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### 5. [x] 【🔴 P0】下落接滚翻（备选 / 空中落地翻滚）
- **设定图 ①（全三视图）**：[`mordecai_ref_turnaround.jpg`](../../design/raw_assets/characters/mordecai/refs/mordecai_ref_turnaround.jpg)（可选附 [`mordecai_ref_side_profile.jpg`](../../design/raw_assets/characters/mordecai/refs/mordecai_ref_side_profile.jpg)）
- **参考视频 ②**：[`mordecai_mixamo_fall_to_roll_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_fall_to_roll_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （原 1.800s） → **拉伸比 `×1.736`**（后期还原原速倍速：`1.736x`）
- **目标输出**：✅ [`mordecai_anim_fall_to_roll.mp4`](../../design/raw_assets/characters/mordecai/motions/mordecai_anim_fall_to_roll.mp4)
```text
Transfer the exact body motion, posture, limb trajectories, weight shift, and snappy combat timing from the reference motion video directly onto a single full-body figure of the weathered medieval witch hunter from the attached character turnaround sheet (do not split screen or show multiple turnaround views), performing a crisp landing impact smoothly transitioning into a forward evasive combat roll. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his weapons and coat never clip the edges. Keep all character identity details strictly locked: wide-brimmed dark gray buckled hat, weathered dark brown leather greatcoat flaring naturally with momentum, steel gorget, buckled leather boots, keeping his heavy iron oil lantern tucked safely near his chest and his silver short sword sheathed at his hip. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors as the reference sheet, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### 6. [x] 【🔴 P0】起跳（Jump）
- **设定图 ①（全三视图）**：[`mordecai_ref_turnaround.jpg`](../../design/raw_assets/characters/mordecai/refs/mordecai_ref_turnaround.jpg)（可选附 [`mordecai_ref_side_profile.jpg`](../../design/raw_assets/characters/mordecai/refs/mordecai_ref_side_profile.jpg)）
- **参考视频 ②**：[`mordecai_mixamo_jump_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_jump_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （原 1.000s） → **拉伸比 `×3.125`**（后期还原原速倍速：`3.125x`）
- **目标输出**：✅ [`mordecai_anim_jump.mp4`](../../design/raw_assets/characters/mordecai/motions/mordecai_anim_jump.mp4)
```text
Transfer the exact body motion, posture, limb trajectories, weight shift, and snappy combat timing from the reference motion video directly onto a single full-body figure of the weathered medieval witch hunter from the attached character turnaround sheet (do not split screen or show multiple turnaround views), performing an athletic upward leap into mid-air. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his weapons and coat never clip the edges. Keep all character identity details strictly locked: wide-brimmed dark gray buckled hat, weathered dark brown leather greatcoat flaring naturally with momentum, steel gorget, buckled leather boots, holding his heavy iron oil lantern forward in one hand and his long-barrel flintlock pistol in the other. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors as the reference sheet, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### 7. [x] 【🔴 P0】滞空下落循环（Fall Idle）
- **设定图 ①（全三视图）**：[`mordecai_ref_turnaround.jpg`](../../design/raw_assets/characters/mordecai/refs/mordecai_ref_turnaround.jpg)（可选附 [`mordecai_ref_side_profile.jpg`](../../design/raw_assets/characters/mordecai/refs/mordecai_ref_side_profile.jpg)）
- **参考视频 ②**：[`mordecai_mixamo_fall_idle_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_fall_idle_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （4 周期 × 0.700s = 2.800s） → **拉伸比 `×1.116`**（后期还原原速倍速：`1.116x`）
- **目标输出**：✅ [`mordecai_anim_fall_idle.mp4`](../../design/raw_assets/characters/mordecai/motions/mordecai_anim_fall_idle.mp4)
```text
Transfer the exact body motion, posture, limb trajectories, weight shift, and snappy combat timing from the reference motion video directly onto a single full-body figure of the weathered medieval witch hunter from the attached character turnaround sheet (do not split screen or show multiple turnaround views), performing a poised mid-air downward falling loop with his coat tails billowing upward against the wind. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his weapons and coat never clip the edges. Keep all character identity details strictly locked: wide-brimmed dark gray buckled hat, weathered dark brown leather greatcoat flaring naturally with momentum, steel gorget, buckled leather boots, holding his heavy iron oil lantern forward in one hand and his long-barrel flintlock pistol in the other. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors as the reference sheet, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### 8. [x] 【🔴 P0】落地缓冲（Land）
- **设定图 ①（全三视图）**：[`mordecai_ref_turnaround.jpg`](../../design/raw_assets/characters/mordecai/refs/mordecai_ref_turnaround.jpg)（可选附 [`mordecai_ref_side_profile.jpg`](../../design/raw_assets/characters/mordecai/refs/mordecai_ref_side_profile.jpg)）
- **参考视频 ②**：[`mordecai_mixamo_land_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_land_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （原 1.067s） → **拉伸比 `×2.930`**（后期还原原速倍速：`2.930x`）
- **目标输出**：✅ [`mordecai_anim_land.mp4`](../../design/raw_assets/characters/mordecai/motions/mordecai_anim_land.mp4)
```text
Transfer the exact body motion, posture, limb trajectories, weight shift, and snappy combat timing from the reference motion video directly onto a single full-body figure of the weathered medieval witch hunter from the attached character turnaround sheet (do not split screen or show multiple turnaround views), performing a firm knee-bent landing recovery settling back into combat stance. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his weapons and coat never clip the edges. Keep all character identity details strictly locked: wide-brimmed dark gray buckled hat, weathered dark brown leather greatcoat flaring naturally with momentum, steel gorget, buckled leather boots, holding his heavy iron oil lantern forward in one hand and his long-barrel flintlock pistol in the other. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors as the reference sheet, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### 9. [x] 【🔴 P0】人物受击硬直（Hit React）
- **设定图 ①（全三视图）**：[`mordecai_ref_turnaround.jpg`](../../design/raw_assets/characters/mordecai/refs/mordecai_ref_turnaround.jpg)（可选附 [`mordecai_ref_side_profile.jpg`](../../design/raw_assets/characters/mordecai/refs/mordecai_ref_side_profile.jpg)）
- **参考视频 ②**：[`mordecai_mixamo_hit_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_hit_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （原 1.000s） → **拉伸比 `×3.125`**（后期还原原速倍速：`3.125x`）
- **目标输出**：✅ [`mordecai_anim_hit.mp4`](../../design/raw_assets/characters/mordecai/motions/mordecai_anim_hit.mp4)
```text
Transfer the exact body motion, posture, limb trajectories, weight shift, and snappy combat timing from the reference motion video directly onto a single full-body figure of the weathered medieval witch hunter from the attached character turnaround sheet (do not split screen or show multiple turnaround views), performing a sharp recoiling hit-stagger reaction from a frontal blow. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his weapons and coat never clip the edges. Keep all character identity details strictly locked: wide-brimmed dark gray buckled hat, weathered dark brown leather greatcoat flaring naturally with momentum, steel gorget, buckled leather boots, gripping his heavy iron oil lantern and flintlock pistol tightly while stumbling slightly back. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors as the reference sheet, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### 10. [x] 【🔴 P0】死亡倒地（Death）
- **设定图 ①（全三视图）**：[`mordecai_ref_turnaround.jpg`](../../design/raw_assets/characters/mordecai/refs/mordecai_ref_turnaround.jpg)（可选附 [`mordecai_ref_side_profile.jpg`](../../design/raw_assets/characters/mordecai/refs/mordecai_ref_side_profile.jpg)）
- **参考视频 ②**：[`mordecai_mixamo_death_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_death_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （原 2.567s） → **拉伸比 `×1.218`**（后期还原原速倍速：`1.218x`）
- **目标输出**：✅ [`mordecai_anim_death.mp4`](../../design/raw_assets/characters/mordecai/motions/mordecai_anim_death.mp4)
```text
Transfer the exact body motion, posture, limb trajectories, weight shift, and snappy combat timing from the reference motion video directly onto a single full-body figure of the weathered medieval witch hunter from the attached character turnaround sheet (do not split screen or show multiple turnaround views), performing a dramatic collapse and fall to the ground upon fatal defeat. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his weapons and coat never clip the edges. Keep all character identity details strictly locked: wide-brimmed dark gray buckled hat, weathered dark brown leather greatcoat flaring naturally with momentum, steel gorget, buckled leather boots, his heavy iron oil lantern slipping from his hand as he collapses forward to the ground. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors as the reference sheet, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### 11. [x] 【🟡 P1】开宝箱 / 点燃祭坛交互（Interact）
- **设定图 ①（全三视图）**：[`mordecai_ref_turnaround.jpg`](../../design/raw_assets/characters/mordecai/refs/mordecai_ref_turnaround.jpg)（可选附 [`mordecai_ref_side_profile.jpg`](../../design/raw_assets/characters/mordecai/refs/mordecai_ref_side_profile.jpg)）
- **参考视频 ②**：[`mordecai_mixamo_interact_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_interact_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （原 5.000s） → **拉伸比 `×0.625`**（后期还原原速倍速：`0.625x`）
- **目标输出**：✅ [`mordecai_anim_interact.mp4`](../../design/raw_assets/characters/mordecai/motions/mordecai_anim_interact.mp4)
```text
Transfer the exact body motion, posture, limb trajectories, weight shift, and snappy combat timing from the reference motion video directly onto a single full-body figure of the weathered medieval witch hunter from the attached character turnaround sheet (do not split screen or show multiple turnaround views), performing a brief bending reach-forward interaction to open a chest or ignite an altar and then standing back up. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his weapons and coat never clip the edges. Keep all character identity details strictly locked: wide-brimmed dark gray buckled hat, weathered dark brown leather greatcoat flaring naturally with momentum, steel gorget, buckled leather boots, holding his heavy iron oil lantern steady in one hand while reaching forward with the other. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors as the reference sheet, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

---

### 1.2 无 FBX 参考（锚点 / 特殊演出 / 纯 Ingredients）

#### 12. [x] 【🟡 P1】主动摔碎提灯变身核心演出（`16:9` · `5s` · Multi-Ingredient · 锚点已就绪 ✅）
- **Ingredients**：① [`mordecai_ref_turnaround.jpg`](../../design/raw_assets/characters/mordecai/refs/mordecai_ref_turnaround.jpg) + ② [`mordecai_anchor_lantern_slam.jpg`](../../design/raw_assets/characters/mordecai/anchors/mordecai_anchor_lantern_slam.jpg)（`16:9`）+ ③ [`viego_ref_turnaround.jpg`](../../design/raw_assets/characters/viego/refs/viego_ref_turnaround.jpg)
- **目标输出**：✅ [`mordecai_anim_transform.mp4`](../../design/raw_assets/characters/mordecai/motions/mordecai_anim_transform.mp4)
```text
Dramatic 2D side-view transformation animation facing right, smoothly transitioning a single full-body figure (do not show multiple turnaround views) from the weathered brown-coated witch hunter (first turnaround reference) into the pale white-haired crowned vampire king (third turnaround reference). Locked static orthographic camera, zero camera movement, wide 16:9 framing with generous green margin, character stays centered on the same invisible horizontal baseline. Fast visceral sequence: (0-1.5s) the hunter fiercely raises his iron oil lantern high overhead with clenched jaw and violently slams it downward to shatter it in a sharp flash of amber-to-crimson flame; (1.5-3.5s) he hunches in sudden agony as glowing crimson energy rips vertically through his chest, his hat and dark brown greatcoat shredding away into dark wisps while wild long white hair and a jagged dark-iron crown erupt outward; (3.5-5s) the pale white-haired fallen vampire king in tattered blood-stained ivory coat and broken silver wrist chains surges upright into a roaring predatory combat stance with crimson blood-claws extended forward. Exact same crisp dark ink outlines and flat cel-shaded colors throughout, flat neutral lighting, no floor shadow, no black ground line, completely flat solid chromakey green background (#00FF00).
```

#### 13. [x] 【备选 · 🔴 P0】持灯单手开火后坐（锚点版，仅当第 3 条提灯不稳定时用 · `16:9` · `3s` · 锚点已就绪 ✅）
- **Ingredients**：① [`mordecai_ref_turnaround.jpg`](../../design/raw_assets/characters/mordecai/refs/mordecai_ref_turnaround.jpg) + ② [`mordecai_anchor_shoot_recoil.jpg`](../../design/raw_assets/characters/mordecai/anchors/mordecai_anchor_shoot_recoil.jpg)（注：锚点图为 `2:3`，作 Ingredient 投喂 `16:9` 即可）
- **目标输出**：✅ [`mordecai_anim_shoot.mp4`](../../design/raw_assets/characters/mordecai/motions/mordecai_anim_shoot.mp4)
```text
Fast crisp 2D side-view combat animation facing right, featuring a single full-body figure of the exact weathered witch hunter from the attached turnaround reference sheet and anchor image (do not show multiple turnaround views). Locked static orthographic camera, zero camera shake or zoom, wide 16:9 framing with generous green margin. Action sequence on an invisible horizontal baseline: starting from his calm lantern-holding stance, he swiftly whips his long-barrel flintlock pistol horizontally forward to aim, fires with an explosive instantaneous upward wrist recoil and sharp backward shoulder snap as his dark brown greatcoat flares back while keeping his heavy iron oil lantern held steady in his left hand, then decisively lowers the pistol back into ready stance. Whip-fast snappy combat timing, no slow motion. Exact same crisp dark ink linework and flat cel-shaded colors, flat neutral lighting, no floor shadow, no black ground line, completely flat solid chromakey green background (#00FF00).
```

#### 14. [x] 【🟢 P2】火铳换弹（纯 Ingredients · `16:9` · `3s`）
- **设定图 ①（全三视图）**：[`mordecai_ref_turnaround.jpg`](../../design/raw_assets/characters/mordecai/refs/mordecai_ref_turnaround.jpg)（可选附 [`mordecai_ref_side_profile.jpg`](../../design/raw_assets/characters/mordecai/refs/mordecai_ref_side_profile.jpg)）
- **目标输出**：✅ [`mordecai_anim_reload.mp4`](../../design/raw_assets/characters/mordecai/motions/mordecai_anim_reload.mp4)
```text
Crisp 2D side-view in-place weapon reload animation facing right, featuring a single full-body figure of the exact weathered witch hunter from the attached turnaround reference sheet (do not show multiple turnaround views). Locked static orthographic camera, zero camera movement, wide 16:9 framing with generous empty green margin, character stays centered on an invisible horizontal baseline. Quick practiced medieval flintlock reload: hooking his heavy iron oil lantern briefly over his forearm, he swiftly snaps open and reloads his long-barrel flintlock pistol with sharp mechanical motion, then smoothly brings both lantern and pistol back to ready stance. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

---

## 二、佛耶戈（`viego` · 狂暴接管态）

> **统一主设定图 Ingredient ①（全三视图）**：[`viego_ref_turnaround.jpg`](../../design/raw_assets/characters/viego/refs/viego_ref_turnaround.jpg)（可附 [`viego_ref_side_profile.jpg`](../../design/raw_assets/characters/viego/refs/viego_ref_side_profile.jpg) 锁纯绿幕侧身质感）  
> **已完成母片（跳过）**：✅ [`viego_anim_idle.mp4`](../../design/raw_assets/characters/viego/motions/viego_anim_idle.mp4)（狂暴待机）

### 2.1 有 Mixamo 参考视频（Motion Transfer · `16:9` · `3s`）

#### 15. [x] 【🔴 P0】45° 前倾极速疾跑（Run）
- **设定图 ①（全三视图）**：[`viego_ref_turnaround.jpg`](../../design/raw_assets/characters/viego/refs/viego_ref_turnaround.jpg)（可选附 [`viego_ref_side_profile.jpg`](../../design/raw_assets/characters/viego/refs/viego_ref_side_profile.jpg)）
- **参考视频 ②**：[`viego_mixamo_run_ref.mp4`](../../design/raw_assets/characters/viego/mixamo/viego_mixamo_run_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （6 周期 × 0.533s = 3.200s） → **拉伸比 `×0.977`**（后期还原原速倍速：`0.977x`）
- **目标输出**：✅ [`viego_anim_run.mp4`](../../design/raw_assets/characters/viego/motions/viego_anim_run.mp4)
```text
Transfer the exact body motion, aggressive torso angle, limb trajectories, speed cadence, and visceral weight shift from the reference motion video directly onto a single full-body figure of the pale white-haired fallen vampire king from the attached character turnaround sheet (do not split screen or show multiple turnaround views), performing a furious high-speed forward-leaning predatory sprint cycle with crisp airborne suspension strides, hair, coat, and chains whipping straight back horizontally, accompanied by rapid fierce footfalls and rushing wind. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his limbs, hair, and tattered coat never clip the edges. Keep all character identity details strictly locked: jagged dark-iron crown, glowing vertical crimson chest wound, dark leather boots, razor-sharp crimson blood-clawed hands, with his wild waist-length white hair, tattered blood-stained ivory outer coat, and broken silver wrist chains whipping dynamically with the force and velocity of the motion. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors as the reference sheet, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### 16. [x] 【🔴 P0】血爪连招 1（右爪横撕）
- **设定图 ①（全三视图）**：[`viego_ref_turnaround.jpg`](../../design/raw_assets/characters/viego/refs/viego_ref_turnaround.jpg)（可选附 [`viego_ref_side_profile.jpg`](../../design/raw_assets/characters/viego/refs/viego_ref_side_profile.jpg)）
- **参考视频 ②**：[`viego_mixamo_claw_1_ref.mp4`](../../design/raw_assets/characters/viego/mixamo/viego_mixamo_claw_1_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （原 2.400s） → **拉伸比 `×1.302`**（后期还原原速倍速：`1.302x`）
- **目标输出**：✅ [`viego_anim_claw_1.mp4`](../../design/raw_assets/characters/viego/motions/viego_anim_claw_1.mp4)
```text
Transfer the exact body motion, aggressive torso angle, limb trajectories, speed cadence, and visceral weight shift from the reference motion video directly onto a single full-body figure of the pale white-haired fallen vampire king from the attached character turnaround sheet (do not split screen or show multiple turnaround views), performing a savage lunging right-hand horizontal blood-claw rake slash. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his limbs, hair, and tattered coat never clip the edges. Keep all character identity details strictly locked: jagged dark-iron crown, glowing vertical crimson chest wound, dark leather boots, razor-sharp crimson blood-clawed hands, with his wild waist-length white hair, tattered blood-stained ivory outer coat, and broken silver wrist chains whipping dynamically with the force and velocity of the motion. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors as the reference sheet, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### 17. [x] 【🔴 P0】血爪连招 2（斜劈反撕）
- **设定图 ①（全三视图）**：[`viego_ref_turnaround.jpg`](../../design/raw_assets/characters/viego/refs/viego_ref_turnaround.jpg)（可选附 [`viego_ref_side_profile.jpg`](../../design/raw_assets/characters/viego/refs/viego_ref_side_profile.jpg)）
- **参考视频 ②**：[`viego_mixamo_claw_2_ref.mp4`](../../design/raw_assets/characters/viego/mixamo/viego_mixamo_claw_2_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （原 2.267s） → **拉伸比 `×1.379`**（后期还原原速倍速：`1.379x`）
- **目标输出**：✅ [`viego_anim_claw_2.mp4`](../../design/raw_assets/characters/viego/motions/viego_anim_claw_2.mp4)
```text
Transfer the exact body motion, aggressive torso angle, limb trajectories, speed cadence, and visceral weight shift from the reference motion video directly onto a single full-body figure of the pale white-haired fallen vampire king from the attached character turnaround sheet (do not split screen or show multiple turnaround views), performing a ferocious downward diagonal cross-body blood-claw tear. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his limbs, hair, and tattered coat never clip the edges. Keep all character identity details strictly locked: jagged dark-iron crown, glowing vertical crimson chest wound, dark leather boots, razor-sharp crimson blood-clawed hands, with his wild waist-length white hair, tattered blood-stained ivory outer coat, and broken silver wrist chains whipping dynamically with the force and velocity of the motion. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors as the reference sheet, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### 18. [-] 【🔴 P0】血爪连招 2 备选（连续组合撕裂池）
- **设定图 ①（全三视图）**：[`viego_ref_turnaround.jpg`](../../design/raw_assets/characters/viego/refs/viego_ref_turnaround.jpg)（可选附 [`viego_ref_side_profile.jpg`](../../design/raw_assets/characters/viego/refs/viego_ref_side_profile.jpg)）
- **参考视频 ②**：[`viego_mixamo_claw_combo_ref.mp4`](../../design/raw_assets/characters/viego/mixamo/viego_mixamo_claw_combo_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （原 4.200s） → **拉伸比 `×0.744`**（后期还原原速倍速：`0.744x`）
- **目标输出**：`characters/viego/motions/viego_anim_claw_combo.mp4` *(⏭️ 不做：动作过于复杂，性价比不高)*
```text
Transfer the exact body motion, aggressive torso angle, limb trajectories, speed cadence, and visceral weight shift from the reference motion video directly onto a single full-body figure of the pale white-haired fallen vampire king from the attached character turnaround sheet (do not split screen or show multiple turnaround views), performing a rapid multi-hit feral blood-claw slashing combo whipping alternating clawed arms forward. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his limbs, hair, and tattered coat never clip the edges. Keep all character identity details strictly locked: jagged dark-iron crown, glowing vertical crimson chest wound, dark leather boots, razor-sharp crimson blood-clawed hands, with his wild waist-length white hair, tattered blood-stained ivory outer coat, and broken silver wrist chains whipping dynamically with the force and velocity of the motion. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors as the reference sheet, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### 19. [x] 【🔴 P0】血爪连招 3（疾跑跃扑撕裂终结技）
- **设定图 ①（全三视图）**：[`viego_ref_turnaround.jpg`](../../design/raw_assets/characters/viego/refs/viego_ref_turnaround.jpg)（可选附 [`viego_ref_side_profile.jpg`](../../design/raw_assets/characters/viego/refs/viego_ref_side_profile.jpg)）
- **参考视频 ②**：[`viego_mixamo_claw_pounce_ref.mp4`](../../design/raw_assets/characters/viego/mixamo/viego_mixamo_claw_pounce_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （原 3.667s） → **拉伸比 `×0.852`**（后期还原原速倍速：`0.852x`）
- **目标输出**：✅ [`viego_anim_claw_3.mp4`](../../design/raw_assets/characters/viego/motions/viego_anim_claw_3.mp4)
```text
Transfer the exact body motion, aggressive torso angle, limb trajectories, speed cadence, and visceral weight shift from the reference motion video directly onto a single full-body figure of the pale white-haired fallen vampire king from the attached character turnaround sheet (do not split screen or show multiple turnaround views), performing a devastating lunging leap-and-pounce double-claw X-rend finisher. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his limbs, hair, and tattered coat never clip the edges. Keep all character identity details strictly locked: jagged dark-iron crown, glowing vertical crimson chest wound, dark leather boots, razor-sharp crimson blood-clawed hands, with his wild waist-length white hair, tattered blood-stained ivory outer coat, and broken silver wrist chains whipping dynamically with the force and velocity of the motion. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors as the reference sheet, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### 20. [-] 【🔴 P0】撞击木门 / 破门冲撞（借用跃扑参考视频版）
- **设定图 ①（全三视图）**：[`viego_ref_turnaround.jpg`](../../design/raw_assets/characters/viego/refs/viego_ref_turnaround.jpg)（可选附 [`viego_ref_side_profile.jpg`](../../design/raw_assets/characters/viego/refs/viego_ref_side_profile.jpg)）
- **参考视频 ②**：[`viego_mixamo_claw_pounce_ref.mp4`](../../design/raw_assets/characters/viego/mixamo/viego_mixamo_claw_pounce_ref.mp4) *(如觉得跃起太高，改用第 28 条无 FBX 纯 Ingredients 版)*
- **时长与拉伸比**：`3.125s / 75f` （原 3.667s） → **拉伸比 `×0.852`**（后期还原原速倍速：`0.852x`）
- **目标输出**：`characters/viego/motions/viego_anim_door_bash.mp4` *(⏭️ 不做：改用游戏内顿挫效果替代，不做额外动画)*
```text
Transfer the exact body motion, aggressive torso angle, limb trajectories, speed cadence, and visceral weight shift from the reference motion video directly onto a single full-body figure of the pale white-haired fallen vampire king from the attached character turnaround sheet (do not split screen or show multiple turnaround views), performing a violent high-velocity forward shoulder-bash and double-claw ramming slam to smash straight through a heavy barrier, body driving aggressively forward with unstoppable feral momentum. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his limbs, hair, and tattered coat never clip the edges. Keep all character identity details strictly locked: jagged dark-iron crown, glowing vertical crimson chest wound, dark leather boots, razor-sharp crimson blood-clawed hands, with his wild waist-length white hair, tattered blood-stained ivory outer coat, and broken silver wrist chains whipping dynamically with the force and velocity of the motion. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors as the reference sheet, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### 21. [x] 【🔴 P0】二段跳 / 起跳（共用莫德凯跳跃参考）
- **设定图 ①（全三视图）**：[`viego_ref_turnaround.jpg`](../../design/raw_assets/characters/viego/refs/viego_ref_turnaround.jpg)（可选附 [`viego_ref_side_profile.jpg`](../../design/raw_assets/characters/viego/refs/viego_ref_side_profile.jpg)）
- **参考视频 ②**：[`mordecai_mixamo_jump_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_jump_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （原 1.000s） → **拉伸比 `×3.125`**（后期还原原速倍速：`3.125x`）
- **目标输出**：✅ [`viego_anim_jump.mp4`](../../design/raw_assets/characters/viego/motions/viego_anim_jump.mp4)
```text
Transfer the exact body motion, aggressive torso angle, limb trajectories, speed cadence, and visceral weight shift from the reference motion video directly onto a single full-body figure of the pale white-haired fallen vampire king from the attached character turnaround sheet (do not split screen or show multiple turnaround views), performing an agile feral upward leap into mid-air with claws poised. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his limbs, hair, and tattered coat never clip the edges. Keep all character identity details strictly locked: jagged dark-iron crown, glowing vertical crimson chest wound, dark leather boots, razor-sharp crimson blood-clawed hands, with his wild waist-length white hair, tattered blood-stained ivory outer coat, and broken silver wrist chains whipping dynamically with the force and velocity of the motion. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors as the reference sheet, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### 22. [x] 【🔴 P0】滞空下落循环（共用莫德凯滞空参考）
- **设定图 ①（全三视图）**：[`viego_ref_turnaround.jpg`](../../design/raw_assets/characters/viego/refs/viego_ref_turnaround.jpg)（可选附 [`viego_ref_side_profile.jpg`](../../design/raw_assets/characters/viego/refs/viego_ref_side_profile.jpg)）
- **参考视频 ②**：[`mordecai_mixamo_fall_idle_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_fall_idle_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （4 周期 × 0.700s = 2.800s） → **拉伸比 `×1.116`**（后期还原原速倍速：`1.116x`）
- **目标输出**：✅ [`viego_anim_fall_idle.mp4`](../../design/raw_assets/characters/viego/motions/viego_anim_fall_idle.mp4)
```text
Transfer the exact body motion, aggressive torso angle, limb trajectories, speed cadence, and visceral weight shift from the reference motion video directly onto a single full-body figure of the pale white-haired fallen vampire king from the attached character turnaround sheet (do not split screen or show multiple turnaround views), performing a predatory mid-air downward drop loop with hair, tattered coat, and wrist chains billowing upward in the rushing air. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his limbs, hair, and tattered coat never clip the edges. Keep all character identity details strictly locked: jagged dark-iron crown, glowing vertical crimson chest wound, dark leather boots, razor-sharp crimson blood-clawed hands, with his wild waist-length white hair, tattered blood-stained ivory outer coat, and broken silver wrist chains whipping dynamically with the force and velocity of the motion. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors as the reference sheet, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### 23. [x] 【🔴 P0】落地缓冲（共用莫德凯落地参考）
- **设定图 ①（全三视图）**：[`viego_ref_turnaround.jpg`](../../design/raw_assets/characters/viego/refs/viego_ref_turnaround.jpg)（可选附 [`viego_ref_side_profile.jpg`](../../design/raw_assets/characters/viego/refs/viego_ref_side_profile.jpg)）
- **参考视频 ②**：[`mordecai_mixamo_land_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_land_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （原 1.067s） → **拉伸比 `×2.930`**（后期还原原速倍速：`2.930x`）
- **目标输出**：✅ [`viego_anim_land.mp4`](../../design/raw_assets/characters/viego/motions/viego_anim_land.mp4)
```text
Transfer the exact body motion, aggressive torso angle, limb trajectories, speed cadence, and visceral weight shift from the reference motion video directly onto a single full-body figure of the pale white-haired fallen vampire king from the attached character turnaround sheet (do not split screen or show multiple turnaround views), performing a low feral crouched landing impact springing immediately back into poised combat stance. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his limbs, hair, and tattered coat never clip the edges. Keep all character identity details strictly locked: jagged dark-iron crown, glowing vertical crimson chest wound, dark leather boots, razor-sharp crimson blood-clawed hands, with his wild waist-length white hair, tattered blood-stained ivory outer coat, and broken silver wrist chains whipping dynamically with the force and velocity of the motion. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors as the reference sheet, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### 24. [x] 【🔴 P0】人物受击硬直（共用莫德凯受击参考）
- **设定图 ①（全三视图）**：[`viego_ref_turnaround.jpg`](../../design/raw_assets/characters/viego/refs/viego_ref_turnaround.jpg)（可选附 [`viego_ref_side_profile.jpg`](../../design/raw_assets/characters/viego/refs/viego_ref_side_profile.jpg)）
- **参考视频 ②**：[`mordecai_mixamo_hit_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_hit_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （原 1.000s） → **拉伸比 `×3.125`**（后期还原原速倍速：`3.125x`）
- **目标输出**：✅ [`viego_anim_hit.mp4`](../../design/raw_assets/characters/viego/motions/viego_anim_hit.mp4)
```text
Transfer the exact body motion, aggressive torso angle, limb trajectories, speed cadence, and visceral weight shift from the reference motion video directly onto a single full-body figure of the pale white-haired fallen vampire king from the attached character turnaround sheet (do not split screen or show multiple turnaround views), performing a sharp snarling hit-recoil stagger from a frontal strike. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his limbs, hair, and tattered coat never clip the edges. Keep all character identity details strictly locked: jagged dark-iron crown, glowing vertical crimson chest wound, dark leather boots, razor-sharp crimson blood-clawed hands, with his wild waist-length white hair, tattered blood-stained ivory outer coat, and broken silver wrist chains whipping dynamically with the force and velocity of the motion. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors as the reference sheet, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### 25. [x] 【🟡 P1】失血死亡 / 跪倒化雾（Death）
- **设定图 ①（全三视图）**：[`viego_ref_turnaround.jpg`](../../design/raw_assets/characters/viego/refs/viego_ref_turnaround.jpg)（可选附 [`viego_ref_side_profile.jpg`](../../design/raw_assets/characters/viego/refs/viego_ref_side_profile.jpg)）
- **参考视频 ②**：[`viego_mixamo_death_ref.mp4`](../../design/raw_assets/characters/viego/mixamo/viego_mixamo_death_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （原 3.900s） → **拉伸比 `×0.801`**（后期还原原速倍速：`0.801x`）
- **目标输出**：✅ [`viego_anim_death.mp4`](../../design/raw_assets/characters/viego/motions/viego_anim_death.mp4)
```text
Transfer the exact body motion, aggressive torso angle, limb trajectories, speed cadence, and visceral weight shift from the reference motion video directly onto a single full-body figure of the pale white-haired fallen vampire king from the attached character turnaround sheet (do not split screen or show multiple turnaround views), performing an agonizing collapse onto his knees and fall to the ground as the crimson aura fades from his claws. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his limbs, hair, and tattered coat never clip the edges. Keep all character identity details strictly locked: jagged dark-iron crown, glowing vertical crimson chest wound, dark leather boots, razor-sharp crimson blood-clawed hands, with his wild waist-length white hair, tattered blood-stained ivory outer coat, and broken silver wrist chains whipping dynamically with the force and velocity of the motion. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors as the reference sheet, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### 26. [x] 【🟡 P1】狂暴咆哮（Roar / 苏醒演出）
- **设定图 ①（全三视图）**：[`viego_ref_turnaround.jpg`](../../design/raw_assets/characters/viego/refs/viego_ref_turnaround.jpg)（可选附 [`viego_ref_side_profile.jpg`](../../design/raw_assets/characters/viego/refs/viego_ref_side_profile.jpg)）
- **参考视频 ②**：[`viego_mixamo_roar_ref.mp4`](../../design/raw_assets/characters/viego/mixamo/viego_mixamo_roar_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （原 2.833s） → **拉伸比 `×1.103`**（后期还原原速倍速：`1.103x`）
- **目标输出**：✅ [`viego_anim_roar.mp4`](../../design/raw_assets/characters/viego/motions/viego_anim_roar.mp4)
```text
Transfer the exact body motion, aggressive torso angle, limb trajectories, speed cadence, and visceral weight shift from the reference motion video directly onto a single full-body figure of the pale white-haired fallen vampire king from the attached character turnaround sheet (do not split screen or show multiple turnaround views), performing an unhinged chest-thrusting feral roar throwing his head back and spreading both crimson blood-clawed arms wide. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his limbs, hair, and tattered coat never clip the edges. Keep all character identity details strictly locked: jagged dark-iron crown, glowing vertical crimson chest wound, dark leather boots, razor-sharp crimson blood-clawed hands, with his wild waist-length white hair, tattered blood-stained ivory outer coat, and broken silver wrist chains whipping dynamically with the force and velocity of the motion. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors as the reference sheet, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

---

### 2.2 无 FBX 参考（锚点 / 纯 Ingredients）

#### 27. [x] 【🔴 P0】血影冲刺滞空微动（`16:9` · `3s` · 锚点已就绪 ✅）
- **说明**：[`viego_anchor_blood_dash.jpg`](../../design/raw_assets/characters/viego/anchors/viego_anchor_blood_dash.jpg)（`16:9`）静态定格本身即可直接当冲刺帧；如需飘发/残链动态再跑本条
- **Ingredient ①**：[`viego_anchor_blood_dash.jpg`](../../design/raw_assets/characters/viego/anchors/viego_anchor_blood_dash.jpg)
- **目标输出**：✅ [`viego_anim_dash.mp4`](../../design/raw_assets/characters/viego/motions/viego_anim_dash.mp4)
```text
Seamless looping 2D side-view airborne supersonic dash pose facing right, featuring the exact pale white-haired fallen vampire king in horizontal lancing dash posture from the reference ingredient. Locked static orthographic camera, zero camera movement, character stays locked horizontally in the exact center of the frame. Fierce high-speed wind violently whipping his long white hair, tattered ivory coat tails, and broken silver wrist chains straight back horizontally while subtle wisps of crimson aura trail off his forward-thrust blood-claws. Exact same crisp dark ink outlines and flat cel-shaded colors, flat neutral lighting, no floor shadow, no black ground line, completely flat solid chromakey green background (#00FF00).
```

#### 28. [-] 【备选 · 🔴 P0】撞击木门 / 破门冲撞（纯 Ingredients 版 · `16:9` · `3s`）
- **设定图 ①（全三视图）**：[`viego_ref_turnaround.jpg`](../../design/raw_assets/characters/viego/refs/viego_ref_turnaround.jpg)（可选附 [`viego_ref_side_profile.jpg`](../../design/raw_assets/characters/viego/refs/viego_ref_side_profile.jpg)）
- **目标输出**：`characters/viego/motions/viego_anim_door_bash.mp4` *(⏭️ 不做：改用游戏内顿挫效果替代，不做额外动画)*
```text
Explosive 2D side-view in-place barrier-ramming charge animation facing right, featuring a single full-body figure of the exact pale white-haired fallen vampire king from the attached turnaround reference sheet (do not show multiple turnaround views). Locked static orthographic camera, zero camera movement, wide 16:9 framing with generous empty green margin, character stays centered on an invisible horizontal baseline. Brief coiled crouch lowering his shoulder and pulling both crimson blood-clawed arms tight, instantly blasting horizontally forward in a ferocious low shoulder-bash and double-claw ramming impact with his white hair, tattered blood-stained ivory coat, and broken silver wrist chains whipping straight back horizontally, holding the crushing follow-through briefly before snapping back into poised stance. Whip-fast savage impact timing, no slow motion. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### 29. [-] 【🟢 P2】落地重砸（纯 Ingredients · `16:9` · `3s`）
- **设定图 ①（全三视图）**：[`viego_ref_turnaround.jpg`](../../design/raw_assets/characters/viego/refs/viego_ref_turnaround.jpg)（可选附 [`viego_ref_side_profile.jpg`](../../design/raw_assets/characters/viego/refs/viego_ref_side_profile.jpg)）
- **目标输出**：`characters/viego/motions/viego_anim_slam.mp4` *(⏭️ 不做：动作过于复杂，性价比不高)*
```text
Explosive 2D side-view in-place heavy ground-slam animation facing right, featuring a single full-body figure of the exact pale white-haired fallen vampire king from the attached turnaround reference sheet (do not show multiple turnaround views). Locked static orthographic camera, zero camera movement, wide 16:9 framing with generous empty green margin. Rapid downward drop crashing both crimson blood-clawed hands violently onto the invisible ground baseline in a deep feral crouch, long white hair and tattered ivory coat flaring dramatically outward from the shockwave before rising swiftly into predatory stance. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

---

## 三、怪物 1：血奴杂兵 / 狂热教徒（`blood_thrall` · 🔴 P0）

> **统一角色图 Ingredient ①**：[`blood_thrall_ref_side_profile.jpg`](../../design/raw_assets/enemies/blood_thrall/refs/blood_thrall_ref_side_profile.jpg)

### 3.1 有 Mixamo 参考视频（Motion Transfer · `16:9` · `3s`）

#### 30. [x] 【🔴 P0】佝偻狂奔循环（Run）
- **角色图 ①**：[`blood_thrall_ref_side_profile.jpg`](../../design/raw_assets/enemies/blood_thrall/refs/blood_thrall_ref_side_profile.jpg)
- **参考视频 ②**：[`blood_thrall_mixamo_run_ref.mp4`](../../design/raw_assets/enemies/blood_thrall/mixamo/blood_thrall_mixamo_run_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （4 周期 × 0.800s = 3.200s） → **拉伸比 `×0.977`**（后期还原原速倍速：`0.977x`）
- **目标输出**：✅ [`blood_thrall_anim_run.mp4`](../../design/raw_assets/enemies/blood_thrall/motions/blood_thrall_anim_run.mp4)
```text
Transfer the exact body motion, silhouette rhythm, weapon swing or stance shift, and timing from the reference motion video directly onto the medieval dark-fantasy enemy character from the reference image, performing a frenzied hunched shambling run cycle gripping his jagged rusted cleaver. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so weapons, rags, and limbs never clip the edges. Preserve every visual detail, hunched low silhouette proportion, tattered dark brown rags, rusted shackles, small glowing red eyes, and jagged rusted cleaver from the reference enemy image identically. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### 31. [x] 【🔴 P0】砍刀狂乱劈砍（Attack）
- **角色图 ①**：[`blood_thrall_ref_side_profile.jpg`](../../design/raw_assets/enemies/blood_thrall/refs/blood_thrall_ref_side_profile.jpg)
- **参考视频 ②**：[`blood_thrall_mixamo_attack_ref.mp4`](../../design/raw_assets/enemies/blood_thrall/mixamo/blood_thrall_mixamo_attack_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （原 2.633s） → **拉伸比 `×1.187`**（后期还原原速倍速：`1.187x`）
- **目标输出**：✅ [`blood_thrall_anim_attack.mp4`](../../design/raw_assets/enemies/blood_thrall/motions/blood_thrall_anim_attack.mp4)
```text
Transfer the exact body motion, silhouette rhythm, weapon swing or stance shift, and timing from the reference motion video directly onto the medieval dark-fantasy enemy character from the reference image, performing a wild telegraphed overhead rusted cleaver chop lunging forward. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so weapons, rags, and limbs never clip the edges. Preserve every visual detail, hunched low silhouette proportion, tattered dark brown rags, rusted shackles, small glowing red eyes, and jagged rusted cleaver from the reference enemy image identically. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### 32. [x] 【🔴 P0】受击硬直（共用莫德凯受击参考）
- **角色图 ①**：[`blood_thrall_ref_side_profile.jpg`](../../design/raw_assets/enemies/blood_thrall/refs/blood_thrall_ref_side_profile.jpg)
- **参考视频 ②**：[`mordecai_mixamo_hit_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_hit_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （原 1.000s） → **拉伸比 `×3.125`**（后期还原原速倍速：`3.125x`）
- **目标输出**：✅ [`blood_thrall_anim_hit.mp4`](../../design/raw_assets/enemies/blood_thrall/motions/blood_thrall_anim_hit.mp4)
```text
Transfer the exact body motion, silhouette rhythm, weapon swing or stance shift, and timing from the reference motion video directly onto the medieval dark-fantasy enemy character from the reference image, performing a sharp recoiling hit-stagger jolt from a frontal attack. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so weapons, rags, and limbs never clip the edges. Preserve every visual detail, hunched low silhouette proportion, tattered dark brown rags, rusted shackles, small glowing red eyes, and jagged rusted cleaver from the reference enemy image identically. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### 33. [x] 【🔴 P0】死亡倒地（Death）
- **角色图 ①**：[`blood_thrall_ref_side_profile.jpg`](../../design/raw_assets/enemies/blood_thrall/refs/blood_thrall_ref_side_profile.jpg)
- **参考视频 ②**：[`blood_thrall_mixamo_death_ref.mp4`](../../design/raw_assets/enemies/blood_thrall/mixamo/blood_thrall_mixamo_death_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （原 2.967s） → **拉伸比 `×1.053`**（后期还原原速倍速：`1.053x`）
- **目标输出**：✅ [`blood_thrall_anim_death.mp4`](../../design/raw_assets/enemies/blood_thrall/motions/blood_thrall_anim_death.mp4)
```text
Transfer the exact body motion, silhouette rhythm, weapon swing or stance shift, and timing from the reference motion video directly onto the medieval dark-fantasy enemy character from the reference image, performing a violent hit-recoil and limp collapse backward onto the ground in death. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so weapons, rags, and limbs never clip the edges. Preserve every visual detail, hunched low silhouette proportion, tattered dark brown rags, rusted shackles, small glowing red eyes, and jagged rusted cleaver from the reference enemy image identically. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

### 3.2 无 FBX 参考（纯 Ingredients）

#### 34. [x] 【可选 · 🔴 P0】佝偻狂躁待机循环（Idle · `1:1` 或 `16:9` · `3s`）
- **Ingredient ①**：[`blood_thrall_ref_side_profile.jpg`](../../design/raw_assets/enemies/blood_thrall/refs/blood_thrall_ref_side_profile.jpg)
- **目标输出**：✅ [`blood_thrall_anim_idle.mp4`](../../design/raw_assets/enemies/blood_thrall/motions/blood_thrall_anim_idle.mp4)
```text
Seamless looping 2D side-view in-place hunched frenzied idle stance facing right, featuring the exact blood-thrall cultist from the reference ingredient. Locked static orthographic camera, zero camera movement, generous empty green margin, character stays strictly centered on an invisible horizontal baseline. Twitching ragged hunched breathing, rusted cleaver trembling slightly in his hand, filthy dark brown rags swaying subtly. Exact same dark European medieval comic-book 2D art style, crisp dark ink linework, and flat muted cel-shaded colors as the reference, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

---

## 四、怪物 2：教廷火铳手 / 高台弩手（`inquisitor` · 🔴 P0）

> **统一角色图 Ingredient ①**：[`inquisitor_ref_side_profile.jpg`](../../design/raw_assets/enemies/inquisitor/refs/inquisitor_ref_side_profile.jpg)

### 4.1 有 Mixamo 参考视频（Motion Transfer · `16:9` · `3s`）

#### 35. [x] 【🔴 P0】持枪警戒推进循环（Walk）
- **角色图 ①**：[`inquisitor_ref_side_profile.jpg`](../../design/raw_assets/enemies/inquisitor/refs/inquisitor_ref_side_profile.jpg)
- **参考视频 ②**：[`inquisitor_mixamo_walk_ref.mp4`](../../design/raw_assets/enemies/inquisitor/mixamo/inquisitor_mixamo_walk_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （2 周期 × 1.300s = 2.600s） → **拉伸比 `×1.202`**（后期还原原速倍速：`1.202x`）
- **目标输出**：✅ [`inquisitor_anim_walk.mp4`](../../design/raw_assets/enemies/inquisitor/motions/inquisitor_anim_walk.mp4)
```text
Transfer the exact body motion, silhouette rhythm, weapon swing or stance shift, and timing from the reference motion video directly onto the medieval dark-fantasy enemy character from the reference image, performing a disciplined braced rifle-aiming patrol walk cycle keeping his long medieval matchlock arquebus aimed horizontally forward. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his long arquebus barrel and cloak never clip the edges. Preserve every visual detail, tall lean silhouette proportion, dark iron kettle helmet, weathered charcoal hooded cloak, leather bandolier, and long matchlock arquebus from the reference enemy image identically. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### 36. [x] 【🔴 P0】端枪瞄准开火后坐（Shoot）
- **角色图 ①**：[`inquisitor_ref_side_profile.jpg`](../../design/raw_assets/enemies/inquisitor/refs/inquisitor_ref_side_profile.jpg)
- **参考视频 ②**：[`inquisitor_mixamo_shoot_ref.mp4`](../../design/raw_assets/enemies/inquisitor/mixamo/inquisitor_mixamo_shoot_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （原 2.567s） → **拉伸比 `×1.218`**（后期还原原速倍速：`1.218x`）
- **目标输出**：✅ [`inquisitor_anim_shoot.mp4`](../../design/raw_assets/enemies/inquisitor/motions/inquisitor_anim_shoot.mp4)
```text
Transfer the exact body motion, silhouette rhythm, weapon swing or stance shift, and timing from the reference motion video directly onto the medieval dark-fantasy enemy character from the reference image, performing a braced medieval matchlock arquebus firing recoil kick and steady recovery. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his long arquebus barrel and cloak never clip the edges. Preserve every visual detail, tall lean silhouette proportion, dark iron kettle helmet, weathered charcoal hooded cloak, leather bandolier, and long matchlock arquebus from the reference enemy image identically. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### 37. [x] 【🔴 P0】受击硬直（共用莫德凯受击参考）
- **角色图 ①**：[`inquisitor_ref_side_profile.jpg`](../../design/raw_assets/enemies/inquisitor/refs/inquisitor_ref_side_profile.jpg)
- **参考视频 ②**：[`mordecai_mixamo_hit_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_hit_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （原 1.000s） → **拉伸比 `×3.125`**（后期还原原速倍速：`3.125x`）
- **目标输出**：✅ [`inquisitor_anim_hit.mp4`](../../design/raw_assets/enemies/inquisitor/motions/inquisitor_anim_hit.mp4)
```text
Transfer the exact body motion, silhouette rhythm, weapon swing or stance shift, and timing from the reference motion video directly onto the medieval dark-fantasy enemy character from the reference image, performing a sharp recoiling hit-stagger stumble from a frontal blow while gripping his long matchlock arquebus. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his long arquebus barrel and cloak never clip the edges. Preserve every visual detail, tall lean silhouette proportion, dark iron kettle helmet, weathered charcoal hooded cloak, leather bandolier, and long matchlock arquebus from the reference enemy image identically. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### 38. [x] 【🔴 P0】死亡倒地（Death）
- **角色图 ①**：[`inquisitor_ref_side_profile.jpg`](../../design/raw_assets/enemies/inquisitor/refs/inquisitor_ref_side_profile.jpg)
- **参考视频 ②**：[`inquisitor_mixamo_death_ref.mp4`](../../design/raw_assets/enemies/inquisitor/mixamo/inquisitor_mixamo_death_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （原 3.433s） → **拉伸比 `×0.910`**（后期还原原速倍速：`0.910x`）
- **目标输出**：✅ [`inquisitor_anim_death.mp4`](../../design/raw_assets/enemies/inquisitor/motions/inquisitor_anim_death.mp4)
```text
Transfer the exact body motion, silhouette rhythm, weapon swing or stance shift, and timing from the reference motion video directly onto the medieval dark-fantasy enemy character from the reference image, performing a fatal frontal-impact collapse falling to the ground and dropping his matchlock arquebus. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his long arquebus barrel and cloak never clip the edges. Preserve every visual detail, tall lean silhouette proportion, dark iron kettle helmet, weathered charcoal hooded cloak, leather bandolier, and long matchlock arquebus from the reference enemy image identically. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

### 4.2 无 FBX 参考（纯 Ingredients）

#### 39. [x] 【可选 · 🔴 P0】架枪警戒待机循环（Idle · `16:9` · `3s`）
- **Ingredient ①**：[`inquisitor_ref_side_profile.jpg`](../../design/raw_assets/enemies/inquisitor/refs/inquisitor_ref_side_profile.jpg)
- **目标输出**：✅ [`inquisitor_anim_idle.mp4`](../../design/raw_assets/enemies/inquisitor/motions/inquisitor_anim_idle.mp4)
```text
Seamless looping 2D side-view in-place braced marksman idle stance facing right, featuring the exact church inquisitor marksman from the reference ingredient. Locked static orthographic camera, zero camera movement, generous empty green margin, character stays strictly centered on an invisible horizontal baseline. Subtle steady breathing while aiming his long heavy matchlock arquebus horizontally straight ahead, charcoal cloak hem swaying faintly in the draft. Exact same dark European medieval comic-book 2D art style, crisp dark ink linework, and flat muted cel-shaded colors as the reference, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

---

## 五、怪物 3：圣银重盾卫兵（`silver_sentinel` · 🔴 P0）

> **统一角色图 Ingredient ①**：[`silver_sentinel_ref_side_profile.jpg`](../../design/raw_assets/enemies/silver_sentinel/refs/silver_sentinel_ref_side_profile.jpg)

### 5.1 有 Mixamo 参考视频（Motion Transfer · `16:9` · `3s`）

#### 40. [x] 【🔴 P0】举盾重装推进循环（Walk）
- **角色图 ①**：[`silver_sentinel_ref_side_profile.jpg`](../../design/raw_assets/enemies/silver_sentinel/refs/silver_sentinel_ref_side_profile.jpg)
- **参考视频 ②**：[`silver_sentinel_mixamo_walk_ref.mp4`](../../design/raw_assets/enemies/silver_sentinel/mixamo/silver_sentinel_mixamo_walk_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （3 周期 × 1.100s = 3.300s） → **拉伸比 `×0.947`**（后期还原原速倍速：`0.947x`）
- **目标输出**：✅ [`silver_sentinel_anim_walk.mp4`](../../design/raw_assets/enemies/silver_sentinel/motions/silver_sentinel_anim_walk.mp4)
```text
Transfer the exact body motion, silhouette rhythm, weapon swing or stance shift, and timing from the reference motion video directly onto the medieval dark-fantasy enemy character from the reference image, performing a heavy immovable shield-raised armored marching advance keeping his massive polished silver tower shield braced directly in front of him. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his massive silver tower shield and iron mace never clip the edges. Preserve every visual detail, bulky boxy silhouette proportion, dull gunmetal plate armor, faded tabard, massive rectangular polished silver tower shield, and short iron flanged mace from the reference enemy image identically. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### 41. [x] 【🔴 P0】重盾撞击 / 铁锤挥砸（Attack）
- **角色图 ①**：[`silver_sentinel_ref_side_profile.jpg`](../../design/raw_assets/enemies/silver_sentinel/refs/silver_sentinel_ref_side_profile.jpg)
- **参考视频 ②**：[`silver_sentinel_mixamo_attack_ref.mp4`](../../design/raw_assets/enemies/silver_sentinel/mixamo/silver_sentinel_mixamo_attack_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （原 1.000s） → **拉伸比 `×3.125`**（后期还原原速倍速：`3.125x`）
- **目标输出**：✅ [`silver_sentinel_anim_attack.mp4`](../../design/raw_assets/enemies/silver_sentinel/motions/silver_sentinel_anim_attack.mp4)
```text
Transfer the exact body motion, silhouette rhythm, weapon swing or stance shift, and timing from the reference motion video directly onto the medieval dark-fantasy enemy character from the reference image, performing a brutal heavy silver tower-shield bash and crushing iron flanged mace strike forward. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his massive silver tower shield and iron mace never clip the edges. Preserve every visual detail, bulky boxy silhouette proportion, dull gunmetal plate armor, faded tabard, massive rectangular polished silver tower shield, and short iron flanged mace from the reference enemy image identically. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### 42. [-] 【🔴 P0】破盾受击硬直（共用莫德凯受击参考）
- **角色图 ①**：[`silver_sentinel_ref_side_profile.jpg`](../../design/raw_assets/enemies/silver_sentinel/refs/silver_sentinel_ref_side_profile.jpg)
- **参考视频 ②**：[`mordecai_mixamo_hit_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_hit_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （原 1.000s） → **拉伸比 `×3.125`**（后期还原原速倍速：`3.125x`）
- **目标输出**：`enemies/silver_sentinel/motions/silver_sentinel_anim_hit.mp4` *(⏭️ 不做：改用游戏内顿挫效果替代，不做额外动画)*
```text
Transfer the exact body motion, silhouette rhythm, weapon swing or stance shift, and timing from the reference motion video directly onto the medieval dark-fantasy enemy character from the reference image, performing a heavy staggered shield-break recoil jolting backward with his massive silver tower shield knocked slightly open. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his massive silver tower shield and iron mace never clip the edges. Preserve every visual detail, bulky boxy silhouette proportion, dull gunmetal plate armor, faded tabard, massive rectangular polished silver tower shield, and short iron flanged mace from the reference enemy image identically. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### 43. [x] 【🔴 P0】重甲死亡倒地（Death）
- **角色图 ①**：[`silver_sentinel_ref_side_profile.jpg`](../../design/raw_assets/enemies/silver_sentinel/refs/silver_sentinel_ref_side_profile.jpg)
- **参考视频 ②**：[`silver_sentinel_mixamo_death_ref.mp4`](../../design/raw_assets/enemies/silver_sentinel/mixamo/silver_sentinel_mixamo_death_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （原 3.900s） → **拉伸比 `×0.801`**（后期还原原速倍速：`0.801x`）
- **目标输出**：✅ [`silver_sentinel_anim_death.mp4`](../../design/raw_assets/enemies/silver_sentinel/motions/silver_sentinel_anim_death.mp4)
```text
Transfer the exact body motion, silhouette rhythm, weapon swing or stance shift, and timing from the reference motion video directly onto the medieval dark-fantasy enemy character from the reference image, performing a heavy armored collapse falling down onto the ground with his massive silver tower shield crashing beside him. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his massive silver tower shield and iron mace never clip the edges. Preserve every visual detail, bulky boxy silhouette proportion, dull gunmetal plate armor, faded tabard, massive rectangular polished silver tower shield, and short iron flanged mace from the reference enemy image identically. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

### 5.2 无 FBX 参考（纯 Ingredients）

#### 44. [x] 【可选 · 🔴 P0】举盾守卫待机循环（Idle · `16:9` · `3s`）
- **Ingredient ①**：[`silver_sentinel_ref_side_profile.jpg`](../../design/raw_assets/enemies/silver_sentinel/refs/silver_sentinel_ref_side_profile.jpg)
- **目标输出**：✅ [`silver_sentinel_anim_idle.mp4`](../../design/raw_assets/enemies/silver_sentinel/motions/silver_sentinel_anim_idle.mp4)
```text
Seamless looping 2D side-view in-place immovable defensive guard stance facing right, featuring the exact heavy sentinel from the reference ingredient. Locked static orthographic camera, zero camera movement, generous empty green margin, character stays strictly centered on an invisible horizontal baseline. Subtle heavy armored breathing behind his massive full-body polished silver tower shield, faded tabard hem shifting slightly. Exact same dark European medieval comic-book 2D art style, crisp dark ink linework, and flat muted cel-shaded colors as the reference, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

---

## 六、怪物 4：重甲血骑 · 守关精英（`blood_knight` · 🟡 P1）

> **统一角色图 Ingredient ①**：[`blood_knight_ref_side_profile.jpg`](../../design/raw_assets/enemies/blood_knight/refs/blood_knight_ref_side_profile.jpg)  
> *(动作参考视频共用 `silver_sentinel` 与 `mordecai_mixamo_hit_ref.mp4`)*

### 6.1 有 Mixamo 参考视频（Motion Transfer · `16:9` · `3s`）

#### 45. [x] 【🟡 P1】威压重装慢步循环（Walk）
- **角色图 ①**：[`blood_knight_ref_side_profile.jpg`](../../design/raw_assets/enemies/blood_knight/refs/blood_knight_ref_side_profile.jpg)
- **参考视频 ②**：[`silver_sentinel_mixamo_walk_ref.mp4`](../../design/raw_assets/enemies/silver_sentinel/mixamo/silver_sentinel_mixamo_walk_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （3 周期 × 1.100s = 3.300s） → **拉伸比 `×0.947`**（后期还原原速倍速：`0.947x`）
- **目标输出**：✅ [`blood_knight_anim_walk.mp4`](../../design/raw_assets/enemies/blood_knight/motions/blood_knight_anim_walk.mp4)
```text
Transfer the exact body motion, silhouette rhythm, weapon swing or stance shift, and timing from the reference motion video directly onto the medieval dark-fantasy enemy character from the reference image, performing an intimidating heavy armored march advancing slowly while carrying his massive chipped two-handed greatsword. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his huge greatsword and tattered blood-red cape never clip the edges. Preserve every visual detail, towering heavy silhouette proportion, blackened jagged plate armor, horned iron great helm with glowing crimson eye slits, tattered blood-red cape, and huge chipped two-handed greatsword from the reference enemy image identically. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### 46. [x] 【🟡 P1】巨剑蓄力重劈（Cleave）
- **角色图 ①**：[`blood_knight_ref_side_profile.jpg`](../../design/raw_assets/enemies/blood_knight/refs/blood_knight_ref_side_profile.jpg)
- **参考视频 ②**：[`silver_sentinel_mixamo_attack_ref.mp4`](../../design/raw_assets/enemies/silver_sentinel/mixamo/silver_sentinel_mixamo_attack_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （原 1.000s） → **拉伸比 `×3.125`**（后期还原原速倍速：`3.125x`）
- **目标输出**：✅ [`blood_knight_anim_cleave.mp4`](../../design/raw_assets/enemies/blood_knight/motions/blood_knight_anim_cleave.mp4)
```text
Transfer the exact body motion, silhouette rhythm, weapon swing or stance shift, and timing from the reference motion video directly onto the medieval dark-fantasy enemy character from the reference image, performing a telegraphed crushing overhead two-handed greatsword cleave slashing brutally downward and forward as his tattered blood-red cape billows violently. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his huge greatsword and tattered blood-red cape never clip the edges. Preserve every visual detail, towering heavy silhouette proportion, blackened jagged plate armor, horned iron great helm with glowing crimson eye slits, tattered blood-red cape, and huge chipped two-handed greatsword from the reference enemy image identically. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### 47. [ ] 【🟡 P1】霸体受击顿挫（共用莫德凯受击参考）
- **角色图 ①**：[`blood_knight_ref_side_profile.jpg`](../../design/raw_assets/enemies/blood_knight/refs/blood_knight_ref_side_profile.jpg)
- **参考视频 ②**：[`mordecai_mixamo_hit_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_hit_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （原 1.000s） → **拉伸比 `×3.125`**（后期还原原速倍速：`3.125x`）
- **目标输出**：`enemies/blood_knight/motions/blood_knight_anim_hit.mp4` *(⬜ 暂缺：待确认是否同 #42 改用游戏内顿挫替代)*
```text
Transfer the exact body motion, silhouette rhythm, weapon swing or stance shift, and timing from the reference motion video directly onto the medieval dark-fantasy enemy character from the reference image, performing a heavy armored hit-recoil flinch bracing his huge two-handed greatsword against the impact. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his huge greatsword and tattered blood-red cape never clip the edges. Preserve every visual detail, towering heavy silhouette proportion, blackened jagged plate armor, horned iron great helm with glowing crimson eye slits, tattered blood-red cape, and huge chipped two-handed greatsword from the reference enemy image identically. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### 48. [x] 【🟡 P1】重甲跪地死亡（Death）
- **角色图 ①**：[`blood_knight_ref_side_profile.jpg`](../../design/raw_assets/enemies/blood_knight/refs/blood_knight_ref_side_profile.jpg)
- **参考视频 ②**：[`silver_sentinel_mixamo_death_ref.mp4`](../../design/raw_assets/enemies/silver_sentinel/mixamo/silver_sentinel_mixamo_death_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （原 3.900s） → **拉伸比 `×0.801`**（后期还原原速倍速：`0.801x`）
- **目标输出**：✅ [`blood_knight_anim_death.mp4`](../../design/raw_assets/enemies/blood_knight/motions/blood_knight_anim_death.mp4)
```text
Transfer the exact body motion, silhouette rhythm, weapon swing or stance shift, and timing from the reference motion video directly onto the medieval dark-fantasy enemy character from the reference image, performing a dramatic heavy armored kneeling collapse crashing down to the ground in defeat as his glowing crimson eye slits flicker out. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his huge greatsword and tattered blood-red cape never clip the edges. Preserve every visual detail, towering heavy silhouette proportion, blackened jagged plate armor, horned iron great helm with glowing crimson eye slits, tattered blood-red cape, and huge chipped two-handed greatsword from the reference enemy image identically. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

### 6.2 无 FBX 参考（纯 Ingredients）

#### 49. [x] 【可选 · 🟡 P1】扛剑威压待机循环（Idle · `16:9` · `3s`）
- **Ingredient ①**：[`blood_knight_ref_side_profile.jpg`](../../design/raw_assets/enemies/blood_knight/refs/blood_knight_ref_side_profile.jpg)
- **目标输出**：✅ [`blood_knight_anim_idle.mp4`](../../design/raw_assets/enemies/blood_knight/motions/blood_knight_anim_idle.mp4)
```text
Seamless looping 2D side-view in-place towering boss battle stance facing right, featuring the exact vampire executioner knight from the reference ingredient. Locked static orthographic camera, zero camera movement, generous empty green margin, character stays strictly centered on an invisible horizontal baseline. Heavy menacing chest breathing inside blackened jagged plate armor with his huge chipped greatsword resting on his shoulder, tattered blood-red cape billowing slowly, crimson eye slits glowing dimly. Exact same dark European medieval comic-book 2D art style, crisp dark ink linework, and flat muted cel-shaded colors as the reference, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

---

## 七、怪物 5：血蝠斥候 / 飞扑血魔（`blood_bat` · 🟡 P1）

> **统一角色图 Ingredient ①**：[`blood_bat_ref_side_profile.jpg`](../../design/raw_assets/enemies/blood_bat/refs/blood_bat_ref_side_profile.jpg)  
> *(非人形展翼怪物，全部走无 FBX 参考子类)*

### 7.1 无 FBX 参考（纯 Ingredients · `16:9` · `3s`）

#### 50. [x] 【🟡 P1】空中悬停扇翼循环（Hover）
- **Ingredient ①**：[`blood_bat_ref_side_profile.jpg`](../../design/raw_assets/enemies/blood_bat/refs/blood_bat_ref_side_profile.jpg)
- **目标输出**：✅ [`blood_bat_anim_hover.mp4`](../../design/raw_assets/enemies/blood_bat/motions/blood_bat_anim_hover.mp4)
```text
Seamless looping 2D side-view in-place menacing mid-air hovering wing-flap cycle facing right, featuring the exact giant vampire blood-bat scout from the reference ingredient. Locked static orthographic camera, zero camera movement, generous empty green margin so its wide obsidian wings never clip the frame edges, creature stays centered mid-air. Leathery tattered obsidian wings beating powerfully up and down in a crisp rhythmic loop, pale bony hunched torso bobbing slightly with each downstroke, elongated dark crimson claws poised to dive, small red eyes glaring. Exact same dark European medieval comic-book 2D art style, crisp dark ink linework, and flat muted cel-shaded colors as the reference, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### 51. [x] 【🟡 P1】斜向俯冲血爪扑咬（Dive）
- **Ingredient ①**：[`blood_bat_ref_side_profile.jpg`](../../design/raw_assets/enemies/blood_bat/refs/blood_bat_ref_side_profile.jpg)
- **目标输出**：✅ [`blood_bat_anim_dive.mp4`](../../design/raw_assets/enemies/blood_bat/motions/blood_bat_anim_dive.mp4)
```text
Explosive single-pass 2D side-view in-place aerial dive-bomb claw lunge facing right, featuring the exact giant vampire blood-bat scout from the reference ingredient. Locked static orthographic camera, zero camera movement, wide 16:9 framing with generous empty green margin. Brief upward wing-tuck anticipation coiling mid-air, followed by a razor-fast diagonal forward dive lunge thrusting its elongated dark crimson claws straight ahead with tattered obsidian wings swept sharply back, then snapping its wings wide to pull back up into hover. Whip-fast predatory combat speed, no slow motion. Exact same dark European medieval comic-book 2D art style, crisp dark ink linework, and flat muted cel-shaded colors as the reference, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### 52. [x] 【🟡 P1】空中受击坠落死亡（Hit / Death）
- **Ingredient ①**：[`blood_bat_ref_side_profile.jpg`](../../design/raw_assets/enemies/blood_bat/refs/blood_bat_ref_side_profile.jpg)
- **目标输出**：✅ [`blood_bat_anim_death.mp4`](../../design/raw_assets/enemies/blood_bat/motions/blood_bat_anim_death.mp4)
```text
Dramatic single-pass 2D side-view aerial death recoil animation facing right, featuring the exact giant vampire blood-bat scout from the reference ingredient. Locked static orthographic camera, zero camera movement, wide 16:9 framing with generous empty green margin. Struck violently from the right: the blood-bat jolts sharply backward with its tattered obsidian wings spasming and folding limply around its bony torso, spinning downward in a lifeless tumble as its glowing red eyes extinguish. Exact same dark European medieval comic-book 2D art style, crisp dark ink linework, and flat muted cel-shaded colors as the reference, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

---

## 八、怪物 6：猩红血祭司（`blood_priest` · 🟢 P2）

> **统一角色图 Ingredient ①**：[`blood_priest_ref_side_profile.jpg`](../../design/raw_assets/enemies/blood_priest/refs/blood_priest_ref_side_profile.jpg)

### 8.1 有 Mixamo 参考视频（Motion Transfer · 共用）

#### 53. [-] 【🟢 P2】受击硬直（共用莫德凯受击参考）
- **角色图 ①**：[`blood_priest_ref_side_profile.jpg`](../../design/raw_assets/enemies/blood_priest/refs/blood_priest_ref_side_profile.jpg)
- **参考视频 ②**：[`mordecai_mixamo_hit_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_hit_ref.mp4)
- **时长与拉伸比**：`3.125s / 75f` （原 1.000s） → **拉伸比 `×3.125`**（后期还原原速倍速：`3.125x`）
- **目标输出**：`enemies/blood_priest/motions/blood_priest_anim_hit.mp4` *(⏭️ 不做：简化逻辑，祭司受击即以特效消失退场)*
```text
Transfer the exact body motion, silhouette rhythm, weapon swing or stance shift, and timing from the reference motion video directly onto the medieval dark-fantasy enemy character from the reference image, performing a sharp hit-recoil flinch clutching his tall crooked black-iron staff as his tattered dark-crimson ceremonial robes whip backward. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his tall staff and crimson sigil halo never clip the edges. Preserve every visual detail, tall slender silhouette proportion, cold wrought-iron Venetian face mask, tattered dark-crimson ceremonial robes, and crooked black-iron staff topped with a glowing crimson blood sigil halo identically. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

### 8.2 无 FBX 参考（纯 Ingredients · `16:9` · `3s`）

#### 54. [x] 【🟢 P2】仪式持杖待机循环（Idle）
- **Ingredient ①**：[`blood_priest_ref_side_profile.jpg`](../../design/raw_assets/enemies/blood_priest/refs/blood_priest_ref_side_profile.jpg)
- **目标输出**：✅ [`blood_priest_anim_idle.mp4`](../../design/raw_assets/enemies/blood_priest/motions/blood_priest_anim_idle.mp4)
```text
Seamless looping 2D side-view in-place ominous ritual idle stance facing right, featuring the exact vampire blood-priest from the reference ingredient. Locked static orthographic camera, zero camera movement, generous empty green margin, character stays strictly centered on an invisible horizontal baseline. Upright eerie stillness with tattered dark-crimson ceremonial robes drifting faintly, crooked black-iron staff held steady while the small glowing crimson blood sigil halo at its tip pulses slowly. Exact same dark European medieval comic-book 2D art style, crisp dark ink linework, and flat muted cel-shaded colors as the reference, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### 55. [x] 【🟢 P2】高举血环法杖施法增幅（Cast）
- **Ingredient ①**：[`blood_priest_ref_side_profile.jpg`](../../design/raw_assets/enemies/blood_priest/refs/blood_priest_ref_side_profile.jpg)
- **目标输出**：✅ [`blood_priest_anim_cast.mp4`](../../design/raw_assets/enemies/blood_priest/motions/blood_priest_anim_cast.mp4)
```text
Crisp 2D side-view in-place dark ritual spell-casting animation facing right, featuring the exact vampire blood-priest from the reference ingredient. Locked static orthographic camera, zero camera movement, wide 16:9 framing with generous empty green margin, character stays centered on an invisible horizontal baseline. Solemn telegraphed ritual chant: drawing his tall crooked black-iron staff tight to his chest, then raising it high overhead as the glowing crimson blood sigil halo flares brightly and his tattered dark-crimson ceremonial robes billow dramatically upward, before lowering the staff back to upright stance. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### 56. [-] 【🟢 P2】仪式长袍倒地死亡（Death）
- **Ingredient ①**：[`blood_priest_ref_side_profile.jpg`](../../design/raw_assets/enemies/blood_priest/refs/blood_priest_ref_side_profile.jpg)
- **目标输出**：`enemies/blood_priest/motions/blood_priest_anim_death.mp4` *(⏭️ 不做：简化逻辑，祭司受击即以特效消失退场)*
```text
Dramatic 2D side-view in-place death collapse animation facing right, featuring the exact vampire blood-priest from the reference ingredient. Locked static orthographic camera, zero camera movement, wide 16:9 framing with generous empty green margin. Struck fatally from the right: the glowing crimson blood sigil halo atop his staff shatters and extinguishes as the slender blood-priest crumples to his knees and collapses lifelessly to the ground in a heap of tattered dark-crimson robes. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```
