# 《血债》（*Blood Debt*）第 08 卷：剩余美术资产补齐与新 Boss 动作生产提示词手册

> **文档定位**：本手册整合项目收尾阶段的**全部剩余美术需求（方案 A：三幕独立 Boss 差异化 + 图鉴补完 + 圣物图标 + 交互石碑与发行图标）**。  
> **核心降本设计**：
> 1. **零新增 Mixamo 下载**：两位新 Boss（大主教瓦莱里乌斯、叛主康拉德）的全部骨骼动作参考均**100% 复用**仓库内已拉伸定标的 `3.125s / 75f` 绿幕 `*_mixamo_*_ref.mp4`。
> 2. **一图两用（基准立绘兼图鉴）**：两位新 Boss 的 `1:1` 侧身基准图生成后，除用于驱动 Omni 1.2 动作母片外，程序会在导入《血债手札》时自动完成 `#00FF00` 绿幕抠图，无需额外重绘大主教与康拉德的人物图鉴。
> 3. **风格真值锁**：所有角色、道具与圣物统一沿用莫德凯/佛耶戈原画的 **“暗黑欧洲中世纪手绘粗墨线漫画插画 + 平涂低饱和赛璐璐阴影（Dark European late-medieval hand-inked comic illustration, crisp dark ink outlines, flat muted cel-shaded colors）”**，与 [`04_AIGC_Prompt_Bible.md`](../archive/art_production/04_AIGC_Prompt_Bible.md) 保持完全一致。

---

## 总交付文件清单（20 个文件：11 张静态图 + 9 段绿幕动作母片）

> 若追求更高演出丰富度，康拉德另含 **1 段可选 P2 二阶段咆哮动画**（见第 1.2 节）。

| 序号 | 优先级 | 类别 | 目标投放路径（相对 `design/raw_assets/`） | 规格 / 底色规则 | 复用 Mixamo 参考视频（及还原倍速） |
| :---: | :---: | :--- | :--- | :--- | :--- |
| 1 | 🔴 **P0** | 新 Boss 基准图 | `enemies/boss_valerius/refs/boss_valerius_ref_side_profile.jpg` | `1:1` · 纯绿幕 `#00FF00` *(兼手札立绘)* | — *(Style Ref: `mordecai_ref_side_profile.jpg` + `blood_priest_ref_side_profile.jpg`)* |
| 2 | 🔴 **P0** | 新 Boss 动作 | `enemies/boss_valerius/motions/boss_valerius_anim_idle.mp4` | `16:9` · `3s` · 纯绿幕 `#00FF00` | 无（纯 Ingredient 循环） |
| 3 | 🔴 **P0** | 新 Boss 动作 | `enemies/boss_valerius/motions/boss_valerius_anim_walk.mp4` | `16:9` · `3s` · 纯绿幕 `#00FF00` | [`inquisitor_mixamo_walk_ref.mp4`](../../design/raw_assets/enemies/inquisitor/mixamo/inquisitor_mixamo_walk_ref.mp4)（2 周期 · `×1.202`） |
| 4 | 🔴 **P0** | 新 Boss 动作 | `enemies/boss_valerius/motions/boss_valerius_anim_cast.mp4` | `16:9` · `3s` · 纯绿幕 `#00FF00` | 首选纯 Ingredient 单次施法；备选 [`viego_mixamo_roar_ref.mp4`](../../design/raw_assets/characters/viego/mixamo/viego_mixamo_roar_ref.mp4)（`×1.103`） |
| 5 | 🔴 **P0** | 新 Boss 动作 | `enemies/boss_valerius/motions/boss_valerius_anim_death.mp4` | `16:9` · `3s` · 纯绿幕 `#00FF00` | [`inquisitor_mixamo_death_ref.mp4`](../../design/raw_assets/enemies/inquisitor/mixamo/inquisitor_mixamo_death_ref.mp4)（`×0.910`） |
| 6 | 🔴 **P0** | 新 Boss 基准图 | `enemies/boss_konrad/refs/boss_konrad_ref_side_profile.jpg` | `1:1` · 纯绿幕 `#00FF00` *(兼手札立绘)* | — *(Style Ref: `viego_ref_side_profile.jpg` + `blood_knight_ref_side_profile.jpg`)* |
| 7 | 🔴 **P0** | 新 Boss 动作 | `enemies/boss_konrad/motions/boss_konrad_anim_idle.mp4` | `16:9` · `3s` · 纯绿幕 `#00FF00` | 无（纯 Ingredient 循环） |
| 8 | 🔴 **P0** | 新 Boss 动作 | `enemies/boss_konrad/motions/boss_konrad_anim_walk.mp4` | `16:9` · `3s` · 纯绿幕 `#00FF00` | [`silver_sentinel_mixamo_walk_ref.mp4`](../../design/raw_assets/enemies/silver_sentinel/mixamo/silver_sentinel_mixamo_walk_ref.mp4)（3 周期 · `×0.947`） |
| 9 | 🔴 **P0** | 新 Boss 动作 | `enemies/boss_konrad/motions/boss_konrad_anim_slash.mp4` | `16:9` · `3s` · 纯绿幕 `#00FF00` | [`mordecai_mixamo_slash_a_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_slash_a_ref.mp4)（`×2.083`） |
| 10 | 🔴 **P0** | 新 Boss 动作 | `enemies/boss_konrad/motions/boss_konrad_anim_lunge.mp4` | `16:9` · `3s` · 纯绿幕 `#00FF00` | [`viego_mixamo_claw_pounce_ref.mp4`](../../design/raw_assets/characters/viego/mixamo/viego_mixamo_claw_pounce_ref.mp4)（`×0.852`） |
| 11 | 🔴 **P0** | 新 Boss 动作 | `enemies/boss_konrad/motions/boss_konrad_anim_death.mp4` | `16:9` · `3s` · 纯绿幕 `#00FF00` | [`viego_mixamo_death_ref.mp4`](../../design/raw_assets/characters/viego/mixamo/viego_mixamo_death_ref.mp4)（`×0.801`） |
| 12 | 🟡 **P1** | 人物图鉴 | `codex/codex_isolde.jpg` | `3:4` · 暗黑哥特虚化底 `#100E14` | — *(Style Ref: `viego_ref_turnaround.jpg` + `CG/queue_dead.jpg`)* |
| 13 | 🟡 **P1** | 圣物图标 | `relics/relic_overload_shatter.png` | `1:1` · 纯绿幕 `#00FF00` *(自动抠为 `512×512` 透明)* | — *(Style Ref: `mordecai_ref_side_profile.jpg`)* |
| 14 | 🟡 **P1** | 圣物图标 | `relics/relic_piercing_silver.png` | `1:1` · 纯绿幕 `#00FF00` | — *(同上)* |
| 15 | 🟡 **P1** | 圣物图标 | `relics/relic_boiling_bloodwave.png` | `1:1` · 纯绿幕 `#00FF00` | — *(同上)* |
| 16 | 🟡 **P1** | 圣物图标 | `relics/relic_blackpowder_shrapnel.png` | `1:1` · 纯绿幕 `#00FF00` | — *(同上)* |
| 17 | 🟡 **P1** | 圣物图标 | `relics/relic_crimson_spikes.png` | `1:1` · 纯绿幕 `#00FF00` | — *(同上)* |
| 18 | 🟡 **P1** | 圣物图标 | `relics/relic_consecrated_aegis.png` | `1:1` · 纯绿幕 `#00FF00` | — *(同上)* |
| 19 | 🟢 **P2** | 场景石碑 | `props/prop_lore_tablet.jpg` | `1:1` · 纯绿幕 `#00FF00` *(自动抠透明 `PPU=64`)* | — *(Style Ref: `prop_sacred_altar_idle.jpg`)* |
| 20 | 🟢 **P2** | 应用图标 | `ui/app_icon.png` | `1:1` · `1024×1024` 暗黑满框底 `#0B0E14` | — *(无文字，macOS `.app` & Windows `.exe` 通用)* |

---

## 1. 三幕 Boss 差异化方案与两大新 Boss 美术＋动作提示词（零新 Mixamo 下载）

| 关卡 | 关底 Boss | 剧情与 CG 呼应 | 核心战斗机制定位 | 资产复用策略 |
| :--- | :--- | :--- | :--- | :--- |
| **第一幕 · 炼金地窖** (`T03`) | **禁窖守墓长 · 加文** (`blood_knight`) | 镇压古王石棺的守陵重甲卫士 | **重装压迫型**：稳步逼近 + 大剑重劈 + 代码新增二阶段蓄力震地冲击 | **0 新美术**：完全复用现有 `blood_knight` 图集，重点凸显第一关“破甲门槛” |
| **第二幕 · 雨夜外城** (`T01`) | **大主教 · 瓦莱里乌斯** (`boss_valerius`) | 第二幕 CG 下令死锁外城铁闸的教廷枢机 | **远程控场/召唤型**：走位拉距、降下天罚圣银光柱、扇形银弹幕、召唤盾卫掩护 | **1 图 + 4 动作**：复用 `inquisitor` 的行走与死亡 Mixamo 模板 |
| **第三幕 · 血染要塞** (`T02`) | **叛主 · 康拉德** (`boss_konrad`) | 第三幕 CG 在钟楼截杀王后伊苏尔德的终局死敌 | **高速多阶段剑士决斗型**：疾步压迫、快节奏挥砍、长距突刺穿斩 + 二阶段血翼狂暴 | **1 图 + 5 动作**：复用 `silver_sentinel` 行走与主角剑砍/跃扑/死亡模板 |

> **统一避坑提醒（写入所有提示词中）**：
> - 所有绿幕基准图与动画**必须严格正侧面朝右（strict 2D side-view profile facing right）**，留足四周绿幕边距，**严禁地面黑线与阴影**（`no floor shadow, no black ground line`）。
> - 使用 `Omni 1.2`（`16:9` · `3s` · `Draft/720p`）生成动作时，**Ingredient ① 只放单张侧身基准图**，不要使用全三视图（以免出现多人分屏）；如发生武器/披风裁边或脚底黑线，直接用对话精修模板追加 `generous empty green margin` / `remove black ground line`。

---

### 1.1 第二幕 Boss：大主教 · 瓦莱里乌斯·博尔吉亚（`boss_valerius` · 远程圣银术士型）

#### A. 侧身基准设定图（Nano Banana · `1:1` · 兼作《血债手札》立绘）
- **Style Reference**：[`mordecai_ref_side_profile.jpg`](../../design/raw_assets/characters/mordecai/refs/mordecai_ref_side_profile.jpg) + [`blood_priest_ref_side_profile.jpg`](../../design/raw_assets/enemies/blood_priest/refs/blood_priest_ref_side_profile.jpg)
- **输出路径**：`design/raw_assets/enemies/boss_valerius/refs/boss_valerius_ref_side_profile.jpg`
```text
Matching the exact dark European medieval comic-book 2D game art style, crisp dark ink outlines, and flat muted cel-shaded colors of the attached reference images. Square 1:1 composition with generous empty solid chromakey green margin on all four sides. Single full-body elite church boss enemy in strict 2D side-view profile facing right, upright imperious ritual stance. Corrupt aging Archbishop Valerius Borgia wearing a tall angular tarnished silver-and-obsidian papal mitre, layered heavy crimson-and-charcoal baroque inquisitorial vestments with sharp silver filigree pauldrons, weathered pallid stern jaw visible beneath the mitre shadow, and a dangling silver censer chain at his waist. Holding a tall ornate blackened-silver crozier staff crowned with a glowing pale-blue and silver Inquisition sun-halo relic angled slightly forward. Distinct tall magisterial robed boss silhouette completely distinct from blood priest, flat diffuse neutral lighting, no floor shadow, no black ground line. Isolated on a completely flat solid chromakey green background (#00FF00), zero gradients, centered.
```

#### B. 动作 1：`boss_valerius_anim_idle.mp4`（纯 Ingredients 循环 · `16:9` · `3s`）
- **输入**：Ingredient ① = `boss_valerius_ref_side_profile.jpg`（**不设参考视频与首尾帧**）
- **输出路径**：`design/raw_assets/enemies/boss_valerius/motions/boss_valerius_anim_idle.mp4`
```text
Seamless looping 2D side-view in-place ominous ritual breathing stance facing right, featuring the exact tall robed Archbishop boss holding his silver-halo crozier staff from the reference ingredient. Locked static orthographic camera, zero camera movement, wide 16:9 framing with generous empty green margin, character stays strictly centered on an invisible horizontal baseline. Subtle imperious chest breathing, heavy crimson vestments and sleeve hems swaying gently in storm wind, faint pale-silver aura pulsing softly inside the staff halo. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors as the reference, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### C. 动作 2：`boss_valerius_anim_walk.mp4`（Mixamo 迁移 · `16:9` · `3s`）
- **输入**：Ingredient ① = `boss_valerius_ref_side_profile.jpg` ＋ Reference Video ② = [`inquisitor_mixamo_walk_ref.mp4`](../../design/raw_assets/enemies/inquisitor/mixamo/inquisitor_mixamo_walk_ref.mp4)（2 周期 · `×1.202`）
- **输出路径**：`design/raw_assets/enemies/boss_valerius/motions/boss_valerius_anim_walk.mp4`
```text
Transfer the exact measured stride cadence, upright posture, and weight shift from the reference motion video directly onto the robed Archbishop boss from the reference image, performing a calm measured in-place ceremonial marching walk cycle while carrying his ornate blackened-silver crozier staff steadily forward. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his tall mitre, vestments, and staff never clip the edges. Keep his tall silver-obsidian mitre, layered crimson-charcoal vestments, silver filigree pauldrons, and glowing silver-halo crozier strictly consistent throughout. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### D. 动作 3：`boss_valerius_anim_cast.mp4`（施放圣银光柱/弹幕 · `16:9` · `3s`）
- **首选方案（纯 Ingredient 单次施法，更符合持杖神职仪态）**：Ingredient ① = `boss_valerius_ref_side_profile.jpg`
- **输出路径**：`design/raw_assets/enemies/boss_valerius/motions/boss_valerius_anim_cast.mp4`
```text
Crisp single-pass 2D side-view spellcasting animation facing right, featuring the exact robed Archbishop boss from the reference ingredient. Locked static orthographic camera, zero camera shake or zoom, wide 16:9 framing with generous empty green margin on all sides so his raised staff never touches the top edge. Action sequence on an invisible horizontal baseline: starting from his upright stance, he sharply lifts his tall blackened-silver crozier staff high overhead with both hands as its pale-blue silver sun-halo blazes brighter and his heavy crimson robes flare outward, then decisively thrusts the staff forward to unleash a judgment strike before settling cleanly back into ready stance. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```
> *备选 Mixamo 版（若纯 Ingredient 幅度不够大）*：投喂 Reference Video ② = [`viego_mixamo_roar_ref.mp4`](../../design/raw_assets/characters/viego/mixamo/viego_mixamo_roar_ref.mp4)（`×1.103`），将开头改为：`Transfer the chest-thrusting upward surge and decisive timing from the reference motion video onto the robed Archbishop boss raising his silver-halo crozier staff skyward and slamming it down in a judgment cast...`

#### E. 动作 4：`boss_valerius_anim_death.mp4`（Mixamo 迁移 · `16:9` · `3s`）
- **输入**：Ingredient ① = `boss_valerius_ref_side_profile.jpg` ＋ Reference Video ② = [`inquisitor_mixamo_death_ref.mp4`](../../design/raw_assets/enemies/inquisitor/mixamo/inquisitor_mixamo_death_ref.mp4)（`×0.910`）
- **输出路径**：`design/raw_assets/enemies/boss_valerius/motions/boss_valerius_anim_death.mp4`
```text
Transfer the exact staggering collapse trajectory and falling weight from the reference motion video directly onto the robed Archbishop boss from the reference image, performing a dramatic kneeling collapse and fall forward upon fatal defeat as his tarnished silver mitre tilts and his ornate crozier staff slips from his grasp and clatters beside him. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his fallen robes and staff never clip the edges. Keep all visual identity details strictly consistent. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

---

### 1.2 第三幕终局 Boss：叛主 · 康拉德·冯·德拉肯（`boss_konrad` · 高速多阶段剑士决斗型）

> **视觉差异化要点**：第一幕守墓长加文已占用“臃肿巨剑重甲”剪影；因此康拉德刻意设计为**修长凌厉、披风张扬的吸血鬼贵族剑士统帅（带翼饰暗钢甲 + 细长哥特双手长剑）**，一眼就能与加文彻底区分。

#### A. 侧身基准设定图（Nano Banana · `1:1` · 兼作《血债手札》立绘）
- **Style Reference**：[`viego_ref_side_profile.jpg`](../../design/raw_assets/characters/viego/refs/viego_ref_side_profile.jpg) + [`blood_knight_ref_side_profile.jpg`](../../design/raw_assets/enemies/blood_knight/refs/blood_knight_ref_side_profile.jpg)
- **输出路径**：`design/raw_assets/enemies/boss_konrad/refs/boss_konrad_ref_side_profile.jpg`
```text
Matching the exact dark European medieval comic-book 2D game art style, crisp dark ink outlines, and flat muted cel-shaded colors of the attached reference images. Square 1:1 composition with generous empty solid chromakey green margin on all four sides. Single full-body aristocratic vampire warlord final boss in strict 2D side-view profile facing right, sleek coiled duelist combat stance (visibly leaner, taller, and sharper than bulky blood knight). Wearing articulated blackened gunmetal gothic plate armor with swept bat-wing pauldrons, a cold half-visored iron war-crown leaving his cruel pale lower jaw and scar exposed, swept-back dark iron-gray hair, and a tattered royal crimson usurper cape etched with dark gold border trim. Gripping a long slender double-edged crimson-runed gothic bastard sword held angled low and back ready for a blistering lunge. Sharp predatory duelist silhouette, flat diffuse neutral lighting, no floor shadow, no black ground line. Isolated on a completely flat solid chromakey green background (#00FF00), zero gradients, centered.
```

#### B. 动作 1：`boss_konrad_anim_idle.mp4`（纯 Ingredients 循环 · `16:9` · `3s`）
- **输入**：Ingredient ① = `boss_konrad_ref_side_profile.jpg`
- **输出路径**：`design/raw_assets/enemies/boss_konrad/motions/boss_konrad_anim_idle.mp4`
```text
Seamless looping 2D side-view in-place coiled predator duelist breathing stance facing right, featuring the exact aristocratic armored vampire commander holding his long slender crimson-runed gothic sword from the reference ingredient. Locked static orthographic camera, zero camera movement, wide 16:9 framing with generous empty green margin, character stays strictly centered on an invisible horizontal baseline. Controlled lethal breathing, long tattered crimson usurper cape billowing rhythmically behind him, faint crimson glint pulsing along the sword runes. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors as the reference, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### C. 动作 2：`boss_konrad_anim_walk.mp4`（威压逼近 · Mixamo 迁移 · `16:9` · `3s`）
- **输入**：Ingredient ① = `boss_konrad_ref_side_profile.jpg` ＋ Reference Video ② = [`silver_sentinel_mixamo_walk_ref.mp4`](../../design/raw_assets/enemies/silver_sentinel/mixamo/silver_sentinel_mixamo_walk_ref.mp4)（3 周期 · `×0.947`）
- **输出路径**：`design/raw_assets/enemies/boss_konrad/motions/boss_konrad_anim_walk.mp4`
```text
Transfer the exact stalking stride cadence, shoulder weight, and balanced forward momentum from the reference motion video directly onto the aristocratic vampire warlord from the reference image, performing a menacing steady in-place duelist advance while trailing his long slender crimson-runed sword low at his side and his tattered crimson cape flowing behind. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so his cape and sword tip never clip the edges. Keep his blackened bat-wing gothic armor, iron war-crown, and crimson usurper cape strictly consistent. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### D. 动作 3：`boss_konrad_anim_slash.mp4`（快节奏剑斩 · Mixamo 迁移 · `16:9` · `3s`）
- **输入**：Ingredient ① = `boss_konrad_ref_side_profile.jpg` ＋ Reference Video ② = [`mordecai_mixamo_slash_a_ref.mp4`](../../design/raw_assets/characters/mordecai/mixamo/mordecai_mixamo_slash_a_ref.mp4)（`×2.083`）
- **输出路径**：`design/raw_assets/enemies/boss_konrad/motions/boss_konrad_anim_slash.mp4`
```text
Transfer the exact fast upper-body coil, explosive arm trajectory, and snappy strike timing from the reference motion video directly onto the aristocratic vampire warlord from the reference image, performing a blistering high-speed diagonal sword cleave with his long slender crimson-runed gothic sword as his tattered crimson cape whips violently with momentum. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so the extended sword blade and cape never clip the edges. Keep all armor, war-crown, and blade details strictly locked. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### E. 动作 4：`boss_konrad_anim_lunge.mp4`（血影突刺跳劈技 · Mixamo 迁移 · `16:9` · `3s`）
- **输入**：Ingredient ① = `boss_konrad_ref_side_profile.jpg` ＋ Reference Video ② = [`viego_mixamo_claw_pounce_ref.mp4`](../../design/raw_assets/characters/viego/mixamo/viego_mixamo_claw_pounce_ref.mp4)（`×0.852`）
- **输出路径**：`design/raw_assets/enemies/boss_konrad/motions/boss_konrad_anim_lunge.mp4`
```text
Transfer the exact aggressive crouched anticipation, explosive forward lunging trajectory, and fierce finisher strike from the reference motion video directly onto the aristocratic vampire warlord from the reference image, executing a ferocious leaping crimson sword-lunge and heavy downward execution strike with his long gothic bastard sword while his tattered crimson cape streams fiercely behind. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin so sword tip and cape stay completely inside frame. Keep all armor, iron war-crown, and sword design strictly locked. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### F. 动作 5：`boss_konrad_anim_death.mp4`（崩解败亡 · Mixamo 迁移 · `16:9` · `3s`）
- **输入**：Ingredient ① = `boss_konrad_ref_side_profile.jpg` ＋ Reference Video ② = [`viego_mixamo_death_ref.mp4`](../../design/raw_assets/characters/viego/mixamo/viego_mixamo_death_ref.mp4)（`×0.801`）
- **输出路径**：`design/raw_assets/enemies/boss_konrad/motions/boss_konrad_anim_death.mp4`
```text
Transfer the exact agonizing collapse trajectory and falling weight shift from the reference motion video directly onto the aristocratic vampire warlord from the reference image, dropping dramatically onto his knees in armor as his gothic sword plunges tip-first before slumping down motionless beneath his tattered crimson cape. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

#### G. 【可选 🟡 P2】二阶段狂暴咆哮：`boss_konrad_anim_roar.mp4`（Mixamo 迁移 · `16:9` · `3s`）
- **输入**：Ingredient ① = `boss_konrad_ref_side_profile.jpg` ＋ Reference Video ② = [`viego_mixamo_roar_ref.mp4`](../../design/raw_assets/characters/viego/mixamo/viego_mixamo_roar_ref.mp4)（`×1.103`）
- **输出路径**：`design/raw_assets/enemies/boss_konrad/motions/boss_konrad_anim_roar.mp4`
```text
Transfer the exact explosive chest-thrusting battle-cry motion from the reference motion video directly onto the aristocratic vampire warlord from the reference image, throwing his head back and raising his crimson-runed gothic sword outward as his tattered crimson cape billows violently in a Phase II rage burst. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera pan or zoom, wide 16:9 framing with generous empty green margin, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

---

## 2. 剧情人物补齐：王后 · 伊苏尔德 图鉴立绘（1 张）

- **Tools & Spec**：Nano Banana · `3:4` 竖版构图 · **直接用暗黑哥特渐暗虚化背景**（`#100E14`，无需绿幕，直接适配手札右侧竖框卡片）
- **Style Reference**：[`viego_ref_turnaround.jpg`](../../design/raw_assets/characters/viego/refs/viego_ref_turnaround.jpg) ＋ [`queue_dead.jpg`](../../design/raw_assets/CG/queue_dead.jpg)
- **输出路径**：`design/raw_assets/codex/codex_isolde.jpg`
```text
Dark European late-medieval hand-inked comic-book character codex portrait, vertical 3:4 aspect ratio, matching the coarse dark ink outlines, chiaroscuro hatching, and muted painterly washes of the attached references. Upper three-quarter portrait of tragic Queen Isolde von Carstein in melancholic stillness: pale ivory complexion, calm sorrowful dark eyes, long flowing chestnut-dark hair worn partially up with an ornate silver-filigree hairpin cracked down the middle, dressed in a high-collared muted slate-blue and tarnished silver medieval royal gown with subtle crimson silk trim at the collarbone. Faint cold silver moonlight illuminates one side of her face against a deep shadowed dark-charcoal gothic stone arch background fading cleanly into #100E14 shadows. Zero text, zero frames, zero modern makeup, zero anime gloss.
```

---

## 3. 六大圣物专属图标（6 张 · Nano Banana · `1:1` 纯绿幕）

- **统一生成规范**：`1:1` 正方形构图、物品居中占画面 `65%–75%`、四周留白、**完全纯平绿幕 `#00FF00`**（零地面阴影、零方框外框、零文字；我方脚本接入时自动抠出纯净 `512×512` 透明底 PNG，同时服务**《血债手札 · 六大圣物》与局内「圣油祭坛」抉择/锻造卡**）。
- **Style Reference**：统一挂载 [`mordecai_ref_side_profile.jpg`](../../design/raw_assets/characters/mordecai/refs/mordecai_ref_side_profile.jpg)。

### 3.1 `relic_overload_shatter.png`（过载爆裂）
- **输出路径**：`design/raw_assets/relics/relic_overload_shatter.png`
```text
Matching the exact dark European medieval hand-inked comic-book illustration style, bold dark ink outlines, and muted cel-shaded painterly textures of the attached reference. Square 1:1 isolated game relic icon centered with generous margins. An antique cast-bronze oil lantern cracked violently down its glass chamber, bursting with fierce warm #F2A93B amber core flame turning sharp #C81E32 crimson along jagged flying glass shards. Crisp iconic silhouette, zero text, zero borders, flat neutral lighting, no shadow beneath object, isolated cleanly on a completely flat uniform solid chromakey green background (#00FF00).
```

### 3.2 `relic_piercing_silver.png`（贯通银弹）
- **输出路径**：`design/raw_assets/relics/relic_piercing_silver.png`
```text
Matching the exact dark European medieval hand-inked comic-book illustration style, bold dark ink outlines, and muted cel-shaded painterly textures of the attached reference. Square 1:1 isolated game relic icon centered with generous margins. Three heavy medieval flintlock silver-lead slugs arranged diagonally at a crisp angle, etched with glowing pale-silver Inquisition runes and trailing razor-sharp ice-white pierce streaks. Crisp iconic silhouette, zero text, zero borders, flat neutral lighting, no shadow beneath object, isolated cleanly on a completely flat uniform solid chromakey green background (#00FF00).
```

### 3.3 `relic_boiling_bloodwave.png`（沸血波纹）
- **输出路径**：`design/raw_assets/relics/relic_boiling_bloodwave.png`
```text
Matching the exact dark European medieval hand-inked comic-book illustration style, bold dark ink outlines, and muted cel-shaded painterly textures of the attached reference. Square 1:1 isolated game relic icon centered with generous margins. An ornate gothic blackened-silver chalice tilted at a slight dynamic angle, overflowing with a surging crescent wave of glowing #C81E32 boiling crimson blood shaped like a razor slash arc. Crisp iconic silhouette, zero text, zero borders, flat neutral lighting, no shadow beneath object, isolated cleanly on a completely flat uniform solid chromakey green background (#00FF00).
```

### 3.4 `relic_blackpowder_shrapnel.png`（黑火药爆裂弹）
- **输出路径**：`design/raw_assets/relics/relic_blackpowder_shrapnel.png`
```text
Matching the exact dark European medieval hand-inked comic-book illustration style, bold dark ink outlines, and muted cel-shaded painterly textures of the attached reference. Square 1:1 isolated game relic icon centered with generous margins. A heavy riveted cast-iron late-medieval grenade flask bound in leather straps and jagged iron shrapnel bands, with a braided hemp fuse sparking bright #F2A93B amber embers at its neck beside two coarse blackpowder cartridges. Crisp iconic silhouette, zero text, zero borders, flat neutral lighting, no shadow beneath object, isolated cleanly on a completely flat uniform solid chromakey green background (#00FF00).
```

### 3.5 `relic_crimson_spikes.png`（血影残刺）
- **输出路径**：`design/raw_assets/relics/relic_crimson_spikes.png`
```text
Matching the exact dark European medieval hand-inked comic-book illustration style, bold dark ink outlines, and muted cel-shaded painterly textures of the attached reference. Square 1:1 isolated game relic icon centered with generous margins. A cluster of three jagged crystallized crimson blood-iron spikes erupting diagonally upward from a twisted dark obsidian base, laced with curling crimson mist and pale bone highlights. Crisp iconic silhouette, zero text, zero borders, flat neutral lighting, no shadow beneath object, isolated cleanly on a completely flat uniform solid chromakey green background (#00FF00).
```

### 3.6 `relic_consecrated_aegis.png`（圣油庇护）
- **输出路径**：`design/raw_assets/relics/relic_consecrated_aegis.png`
```text
Matching the exact dark European medieval hand-inked comic-book illustration style, bold dark ink outlines, and muted cel-shaded painterly textures of the attached reference. Square 1:1 isolated game relic icon centered with generous margins. A weathered late-medieval gothic heater shield forged from dark steel and hammered bronze, embossed with a blazing #F2A93B amber sacred-oil flame sigil at its center and glowing consecrated golden droplets along its rim. Crisp iconic silhouette, zero text, zero borders, flat neutral lighting, no shadow beneath object, isolated cleanly on a completely flat uniform solid chromakey green background (#00FF00).
```

---

## 4. 场景交互石碑与发行桌面图标（2 张）

### 4.1 三幕可交互「古旧石碑」替换原画（1 张 · `1:1` 绿幕）
- **Style Reference**：[`prop_sacred_altar_idle.jpg`](../../design/raw_assets/props/prop_sacred_altar_idle.jpg)
- **输出路径**：`design/raw_assets/props/prop_lore_tablet.jpg` *(将直接替换 `LoreTabletInteractable.cs` 中临时的 `32×48` 程序像素色块)*
```text
Matching the exact dark European late-medieval hand-inked comic-book 2D game prop art style, crisp heavy dark ink outlines, and weathered stonework palette of the attached sacred altar reference. Square 1:1 composition centered with generous empty margin. A narrow weathered medieval gothic limestone lore stele standing upright in straight front-2D orthographic game view, fractured diagonally near the top, carved with faded tarnished gold runes and a faint recessed skull-and-crown relief faintly catching #F2A93B amber glow. Flat diffuse neutral lighting, no cast floor shadow, no black ground line, isolated cleanly on a completely flat uniform solid chromakey green background (#00FF00).
```

### 4.2 游戏发行桌面图标（1 张 · `1:1` · `1024×1024` 满画幅深色徽记）
- **Style Reference**：[`menu.jpg`](../../design/raw_assets/CG/menu.jpg)
- **输出路径**：`design/raw_assets/ui/app_icon.png` *(用于 macOS `.app` `.icns` 与 Windows `.exe` `.ico`)*
```text
Video game application icon emblem, square 1:1 full-bleed composition centered on a deep obsidian #0B0E14 circular gothic stone vignette background. Bold high-contrast dark European ink-and-wash silhouette readable even at tiny 32x32 desktop sizes: a weathered bronze oil lantern burning warm #F2A93B amber fire clasped directly beneath a jagged shattered black-iron vampire crown bleeding #C81E32 crimson droplets against a subtle blood-moon crescent halo. Crisp thick dark ink linework, dramatic chiaroscuro rim lighting, zero text, zero letters, zero outer frame padding.
```

---

## 5. 素材交付后的自动工程接入步骤

你把上述素材生成并放到 `design/raw_assets/` 后，我会在代码中一键完成以下收尾：
1. **两位新 Boss 管线实装**：运行 `tools/build_spritesheets.py` 为 `boss_valerius` 与 `boss_konrad` 生成 `PPU=64` 序列帧图集 + `_normal.png` 法线贴图 + Animator Controller；编写专属 **`ValeriusBossAI`**（圣银天罚光柱、三向银弹扇射、铁闸召卫）与 **`KonradBossAI`**（快速剑连斩、瞬影长距突刺、二阶段血翼狂暴），并顺带给第一幕守墓长加文补上蓄力震地冲击波。
2. **手札与祭坛图标联动**：脚本自动抠去绿幕，生成 `512×512` 透明 PNG 圣物图标与 `codex_isolde` / `boss_valerius` / `boss_konrad` 图鉴头像，彻底清零所有 `transparent_placeholder`，并把圣物图标顺带接入局内「圣油祭坛」的二选一卡牌与锻造列表。
3. **石碑与包体收尾**：替换 `LoreTabletInteractable` 预制体贴图、配置 PlayerSettings `app_icon`，重跑全量 `EditMode` / `PlayMode` 测试后即可导出最终 macOS & Windows 发行版。
