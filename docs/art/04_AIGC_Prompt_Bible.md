# 04 AIGC 美术提示词手册（Prompt Bible · 基于已定稿参考图）

> **文档定位**：本文件归属于 `docs/art/`（主美方案目录），严格依据 `docs/art/01~03` 三份主美方案与仓库内已定稿的双主角三视图（`design/raw_assets/concepts/`），提供可直接复制到 **Google Flow（Nano Banana / Veo）** 的全套英文提示词。  
> **参考图画风锚定**：已提取自仓库实图——**暗黑欧洲中世纪硬派漫画 2D 游戏画风（清晰统一的纯黑墨线勾边、克制的低饱和平涂赛璐珞上色、细腻的布料褶皱线条、写实成人比例、中性平光）**。

> **重要提醒（文件名核对）**：当前 `design/raw_assets/concepts/` 中两张参考图的文件名恰好互换（`Mordecai.Ashford_character_turnaroun.jpg` 实为佛耶戈，`Viego.von.Carstein_character_turnaroun.jpg` 实为莫德凯），且佛耶戈三视图的中间侧面朝左。投喂 Google Flow 时请注意对应实际画面，所有动作提示词均已强制锁定**朝右（facing right）**。

---

## 0. 全局使用规范与通用画风前缀

- **角色单侧面与动作帧**：底色统一使用纯绿幕 `#00FF00`（无渐变、无地面投影），便于批处理抠图。
- **发光/火焰/血雾 VFX**：底色统一使用纯黑 `#000000`，通过明度提取透明通道，彻底杜绝绿边污染。
- **风格一致性技巧**：生成敌人、交互物与背景时，务必在 Google Flow 中附上**莫德凯三视图**作为 **Style Reference**，确保墨线粗细与平涂质感 100% 统一。

---

## 1. 双主角动作资产提示词（基于已定稿三视图）

### 1.1 提取纯绿幕单人正侧面站立图（作为 Veo 首尾帧与攻击帧底座）

#### 莫德凯 · 绿幕单侧面（附莫德凯三视图）
```text
Based strictly on the attached character turnaround sheet of the weathered witch hunter. Single full-body character in strict 2D side-view profile facing right, calm ready stance with feet slightly staggered. Wearing his exact wide-brimmed dark gray buckled hat, weathered dark brown leather greatcoat with shoulder capelet, steel gorget over muted olive-gray tunic, double-buckled leather belt, dark gauntlets, buckled leather boots, silver short sword sheathed at hip. Holding his heavy iron oil lantern with a small warm amber flame forward in one hand and his long-barrel flintlock pistol ready in the other. Same crisp dark ink outlines and flat muted cel-shaded colors as reference, flat diffuse neutral lighting, no floor shadow. Isolated on a completely flat solid chromakey green background (#00FF00), zero gradients, centered.
```

#### 佛耶戈 · 绿幕单侧面（附佛耶戈三视图，强制修正朝右）
```text
Based strictly on the attached character turnaround sheet of the pale white-haired fallen vampire king. Single full-body character in strict 2D side-view profile facing right (mirrored from reference side profile so he faces right), predatory poised stance with feet slightly staggered. Wearing his exact jagged dark-iron crown, wild flowing waist-length white hair, tattered blood-stained ivory outer coat with dark charcoal lapel and inner tunic, glowing vertical crimson chest wound, iron wrist shackles with short hanging broken silver chains, dark leather boots, crimson blood-clawed fingers with faint wisps of crimson energy. Same crisp dark ink outlines and flat muted cel-shaded colors as reference, flat diffuse neutral lighting, no floor shadow. Isolated on a completely flat solid chromakey green background (#00FF00), zero gradients, centered.
```

### 1.2 循环位移类动作（Google Flow Veo 图生视频，首尾锁帧抽 6–8 帧）

#### 莫德凯 · 持灯待机呼吸循环（首尾帧均设为莫德凯绿幕单侧面）
```text
Seamless looping 2D side-view idle breathing animation facing right. Locked static orthographic camera, zero camera movement, character stays strictly in place on the exact horizontal baseline. Subtle chest breathing, coat hem swaying gently, iron lantern hanging steadily with a small flickering amber flame. Exact same crisp dark ink linework and flat cel-shaded colors as the reference frame, flat neutral lighting, no ground shadow, completely uniform flat solid chromakey green background (#00FF00).
```

#### 莫德凯 · 持灯战术奔跑循环（首尾帧均设为莫德凯绿幕单侧面）
```text
Seamless looping 2D side-view in-place treadmill run cycle facing right. Locked static orthographic camera, zero camera movement, character running briskly in place on the same horizontal ground line. Heavy purposeful medieval hunter stride, dark brown leather greatcoat flaring behind him, holding the iron oil lantern steady in front while gripping the flintlock pistol in the other hand. Exact same crisp dark ink linework and flat cel-shaded colors as the reference frame, flat neutral lighting, no ground shadow, completely uniform flat solid chromakey green background (#00FF00).
```

#### 佛耶戈 · 狂暴待机循环（首尾帧均设为佛耶戈绿幕单侧面）
```text
Seamless looping 2D side-view idle stance facing right. Locked static orthographic camera, zero camera movement, character stays strictly in place on the exact horizontal baseline. Unhinged predatory breathing, wild long white hair and tattered blood-stained ivory coat hems drifting slowly, short broken silver wrist chains swaying faintly, crimson claws flexing subtly. Exact same crisp dark ink linework and flat cel-shaded colors as the reference frame, flat neutral lighting, no ground shadow, completely uniform flat solid chromakey green background (#00FF00).
```

#### 佛耶戈 · 前倾极速疾跑循环（首尾帧均设为佛耶戈绿幕单侧面）
```text
Seamless looping 2D side-view in-place high-speed predatory sprint cycle facing right. Locked static orthographic camera, zero camera movement, character sprinting forward aggressively in place on the same horizontal ground line. Low forward-leaning feral aristocratic posture, long white hair and tattered blood-stained ivory coat streaming straight back, broken silver wrist chains whipping behind, crimson blood-claws swept back ready to strike. Exact same crisp dark ink linework and flat cel-shaded colors as the reference frame, flat neutral lighting, no ground shadow, completely uniform flat solid chromakey green background (#00FF00).
```

### 1.3 爆发打击与核心演出（Google Flow 2×2 四宫格极值关键帧）

#### 莫德凯 · 燧发火铳开火与后坐（附莫德凯绿幕单侧面）
```text
2x2 grid sprite sheet of 4 keyframes showing a 2D side-view flintlock pistol firing animation facing right, using the exact hunter character from the attached reference. No grid lines or black borders between frames, character centered in each quadrant on the same baseline. Top-left (Frame 1): raising the long-barrel flintlock pistol horizontally forward to aim, lantern held back. Top-right (Frame 2): firing recoil peak, pistol kicked slightly upward with sharp backward shoulder snap. Bottom-left (Frame 3): heavy recoil follow-through, coat flaring back. Bottom-right (Frame 4): lowering pistol back to ready stance. Same crisp dark ink outlines and flat cel-shaded colors, flat neutral lighting, no floor shadow, completely flat solid chromakey green background (#00FF00).
```

#### 莫德凯 · 圣银短剑二连斩（附莫德凯绿幕单侧面）
```text
2x2 grid sprite sheet of 4 keyframes showing a fast 2D side-view silver short sword two-hit slash animation facing right, using the exact hunter character from the attached reference. No borders between frames, character centered in each quadrant on the same baseline. Top-left (Frame 1): coiled wind-up pulling silver short sword back over shoulder. Top-right (Frame 2): explosive downward diagonal slash extended fully forward. Bottom-left (Frame 3): low backhand coil. Bottom-right (Frame 4): sharp upward horizontal reverse slash extended forward. Same crisp dark ink outlines and flat cel-shaded colors, flat neutral lighting, no floor shadow, completely flat solid chromakey green background (#00FF00).
```

#### 莫德凯 · 主动摔碎提灯核心演出（附莫德凯与佛耶戈两张参考图）
```text
2x2 grid sprite sheet of 4 keyframes showing a dramatic 2D side-view lantern-shattering transformation animation facing right, transitioning from the brown-coated witch hunter to the white-haired vampire king from the attached references. No borders between frames, character centered in each quadrant. Top-left (Frame 1): hunter raising the iron oil lantern high overhead with clenched jaw. Top-right (Frame 2): violently slamming the lantern downward to smash it, amber flame bursting out. Bottom-left (Frame 3): hunter hunched in agony as crimson energy erupts from his chest and coat tears open. Bottom-right (Frame 4): full emergence of the white-haired crowned vampire king roaring forward with crimson blood-claws extended. Same crisp dark ink outlines and flat cel-shaded colors, flat neutral lighting, no floor shadow, completely flat solid chromakey green background (#00FF00).
```

#### 佛耶戈 · 血爪三连撕裂（附佛耶戈绿幕单侧面）
```text
2x2 grid sprite sheet of 4 keyframes showing a ferocious 2D side-view triple blood-claw slash combo facing right, using the exact white-haired vampire king from the attached reference. No borders between frames, character centered in each quadrant on the same baseline. Top-left (Frame 1): predatory crouched wind-up pulling crimson claws back. Top-right (Frame 2): sweeping wide right-hand claw lunge forward. Bottom-left (Frame 3): spinning cross-body left-hand tear forward, white hair and tattered ivory coat whipping wildly. Bottom-right (Frame 4): lunging double-claw X-rend fully extended forward. Same crisp dark ink outlines and flat cel-shaded colors, flat neutral lighting, no floor shadow, completely flat solid chromakey green background (#00FF00).
```

#### 佛耶戈 · 血影冲刺定格姿态（附佛耶戈绿幕单侧面）
```text
Based strictly on the attached white-haired vampire king reference. Single full-body 2D side-view airborne high-speed dash pose facing right. Body stretched horizontally forward like a crimson lance, one blood-clawed arm thrust straight ahead, legs trailing tightly behind, long white hair, tattered blood-stained ivory coat and broken silver wrist chains streaming straight back horizontally. Same crisp dark ink outlines and flat muted cel-shaded colors, flat neutral lighting, no floor shadow. Isolated on a completely flat solid chromakey green background (#00FF00), zero gradients, centered.
```

---

## 2. 双势力敌人阵容基准图提示词（附莫德凯三视图作 Style Reference）

所有敌人均采用与主角完全一致的 **暗黑欧洲中世纪硬派漫画墨线平涂画风**，直接生成正侧面朝右纯绿幕单图（后续按需用 Veo/2×2 衍生 4 组精简动作）。

### 2.1 血奴杂兵 / 狂热教徒（近战血包 · 佝偻低矮剪影）
```text
Matching the exact dark European medieval comic-book 2D game art style, crisp dark ink outlines, and flat muted cel-shaded colors of the attached reference sheet. Single full-body enemy in strict 2D side-view profile facing right, hunched aggressive creeping stance. Low-statured frenzied blood-thrall cultist wrapped in filthy tattered dark brown rags and rusted light iron shackles, pale gaunt limbs, small dim glowing red eyes, gripping a jagged rusted cleaver. Distinct hunched compact silhouette, flat diffuse neutral lighting, no floor shadow. Isolated on a completely flat solid chromakey green background (#00FF00), zero gradients, centered.
```

### 2.2 教廷火铳手 / 高台弩手（投降教廷 · 瘦高水平枪管剪影）
```text
Matching the exact dark European medieval comic-book 2D game art style, crisp dark ink outlines, and flat muted cel-shaded colors of the attached reference sheet. Single full-body enemy in strict 2D side-view profile facing right, braced firing stance. Tall lean corrupt church inquisitor marksman wearing a dented dark iron kettle helmet, weathered charcoal hooded cloak with tarnished silver trim, leather bandolier, aiming a long heavy medieval matchlock arquebus horizontally straight ahead. Sharp horizontal weapon silhouette, flat diffuse neutral lighting, no floor shadow. Isolated on a completely flat solid chromakey green background (#00FF00), zero gradients, centered.
```

### 2.3 圣银重盾卫兵（投降教廷 · 宽厚亮银巨盾剪影）
```text
Matching the exact dark European medieval comic-book 2D game art style, crisp dark ink outlines, and flat muted cel-shaded colors of the attached reference sheet. Single full-body enemy in strict 2D side-view profile facing right, immovable defensive guard stance. Broad-shouldered corrupt church heavy sentinel in dull gunmetal medieval plate armor and dark faded tabard, holding a massive full-body rectangular polished silver tower shield directly in front of him, short iron flanged mace held ready behind the shield. Unmistakable bulky boxy silhouette, flat diffuse neutral lighting, no floor shadow. Isolated on a completely flat solid chromakey green background (#00FF00), zero gradients, centered.
```

### 2.4 血蝠斥候 / 飞扑血魔（血族叛乱军 · 空中倒三角展翼剪影）
```text
Matching the exact dark European medieval comic-book 2D game art style, crisp dark ink outlines, and flat muted cel-shaded colors of the attached reference sheet. Single full-body airborne enemy in strict 2D side-view profile facing right, hovering mid-air ready to dive. Sinister feral giant vampire blood-bat scout with leathery tattered obsidian wings spread wide in a sharp triangular silhouette, pale bony hunched torso, elongated dark crimson claws, small glowing red eyes. Distinct winged aerial silhouette, flat diffuse neutral lighting, no floor shadow. Isolated on a completely flat solid chromakey green background (#00FF00), zero gradients, centered.
```

### 2.5 猩红血祭司（血族叛乱军 · 高挑红袍法环剪影）
```text
Matching the exact dark European medieval comic-book 2D game art style, crisp dark ink outlines, and flat muted cel-shaded colors of the attached reference sheet. Single full-body enemy in strict 2D side-view profile facing right, upright ritual casting stance. Tall slender vampire blood-priest wearing heavy tattered dark-crimson ceremonial robes, a cold wrought-iron Venetian-medieval face mask, holding a tall crooked black-iron staff topped with a small glowing crimson blood sigil halo. Tall narrow silhouette with bright red focal point at top, flat diffuse neutral lighting, no floor shadow. Isolated on a completely flat solid chromakey green background (#00FF00), zero gradients, centered.
```

### 2.6 重甲血骑（血族叛乱军 · 守关精英，1.6 倍重型剪影）
```text
Matching the exact dark European medieval comic-book 2D game art style, crisp dark ink outlines, and flat muted cel-shaded colors of the attached reference sheet. Single full-body elite boss enemy in strict 2D side-view profile facing right, towering intimidating battle stance. Massive broad-shouldered vampire executioner knight wearing blackened jagged late-medieval full plate armor, tattered blood-red cape, horned iron great helm with glowing crimson eye slits, resting a huge chipped two-handed greatsword over his shoulder. Towering heavy silhouette, flat diffuse neutral lighting, no floor shadow. Isolated on a completely flat solid chromakey green background (#00FF00), zero gradients, centered.
```

---

## 3. 专有招牌 VFX 序列帧提示词（纯黑底 `#000000`，按明度抠图）

*(常规火铳硝烟、基础刀光与火花直接采用 PVFX Foundry CC0 洗版；以下仅针对 3 个核心招牌大招在 Google Flow 定制生成)*

### 3.1 【主动摔碎提灯 / 过载爆裂】（2×2 爆发序列）
```text
2x2 grid 2D pixel-art-friendly game VFX sprite sheet, dark medieval fantasy style, crisp bold shapes. Dramatic lantern-shatter blood-flame shockwave explosion. No borders between frames. Top-left (Frame 1): tiny intense warm amber flame core cracking with sharp white-hot glass shards. Top-right (Frame 2): violent expanding ring of blinding crimson blood-fire swallowing the amber core. Bottom-left (Frame 3): wide jagged crimson shockwave burst with dark purple-red smoke tendrils. Bottom-right (Frame 4): dissipating crimson embers and dark ash fragments. Isolated on a completely pure flat solid black background (#000000) for luminance alpha extraction, high contrast, centered in each quadrant.
```

### 3.2 【贯通银弹】（横向贯穿光束序列）
```text
2x2 grid 2D pixel-art-friendly game VFX sprite sheet, dark medieval black-powder style, oriented strictly horizontally firing from left to right. Piercing silver flintlock shot trail. No borders between frames. Top-left (Frame 1): intense white-amber muzzle ignition spark on left. Top-right (Frame 2): razor-sharp blinding silver-white bullet streak piercing horizontally across with spiraling gunpowder smoke. Bottom-left (Frame 3): long luminous silver-orange energy wake breaking into glowing sparks. Bottom-right (Frame 4): fading wispy gray-white gunpowder smoke ribbon. Isolated on a completely pure flat solid black background (#000000) for luminance alpha extraction, centered.
```

### 3.3 【沸血波纹】（半月形贴地猩红剑气波）
```text
2x2 grid 2D pixel-art-friendly game VFX sprite sheet, dark medieval fantasy style, moving strictly left to right. Ferocious crescent crimson blood-slash energy wave. No borders between frames. Top-left (Frame 1): compact razor-sharp glowing crimson crescent forming. Top-right (Frame 2): massive jagged forward-curving crescent wave of boiling neon-crimson blood with white-hot leading edge and trailing dark droplets. Bottom-left (Frame 3): stretched roaring crimson wave shredding into sharp blood splatter arcs. Bottom-right (Frame 4): breaking crimson mist and scattered droplets. Isolated on a completely pure flat solid black background (#000000) for luminance alpha extraction, centered.
```

---

## 4. 三大中世纪主题视差背景与核心交互物提示词

### 4.1 多层宽幅无缝视差背景（16:9 宽屏，正交平视，无前景地面遮挡）

#### Theme 01：雨夜外城刑场与城垛（Far 远景 + Mid 中景）
```text
Wide 16:9 horizontal seamless tileable 2D game parallax background layer (far distance), dark European late-medieval comic-book pixel-friendly style matching the attached reference. Strict orthographic side-view, no foreground ground floor. Distant looming silhouette of a colossal medieval stone fortress and jagged battlements under heavy storm clouds, muted deep indigo-blue and wet slate-gray palette, faint distant lightning glow behind the towers, low contrast atmospheric rain mist, clean dark ink silhouettes. Left and right edges seamlessly tileable.
```
```text
Wide 16:9 horizontal seamless tileable 2D game parallax midground architecture layer, dark European late-medieval style. Strict orthographic side-view, no foreground playable floor. Silhouetted ruined medieval outer castle wall arches, distant empty wooden gallows, tattered rain-soaked banners, and iron spiked palisades shrouded in cold indigo-blue rain fog. Muted low-brightness dark slate palette so foreground characters stand out clearly. Isolated on a completely flat solid chromakey green background (#00FF00) for sky transparency, left and right edges seamlessly tileable.
```

#### Theme 02：血染要塞回廊与钟楼（Far 远景）
```text
Wide 16:9 horizontal seamless tileable 2D game parallax background layer (interior grand hall), dark European late-medieval style matching the attached reference. Strict orthographic side-view, no foreground ground floor. Cavernous dark medieval fortress nave interior with towering ribbed stone arches, tall narrow arched windows letting in faint cold violet moonlight beams, distant massive clocktower gears in deep shadow, smoky dark charcoal-brown and muted deep burgundy palette, low contrast atmospheric dust haze. Left and right edges seamlessly tileable.
```

#### Theme 03：地下炼金地窖与旧王陵（Far 远景）
```text
Wide 16:9 horizontal seamless tileable 2D game parallax background layer (underground crypt), dark European late-medieval style matching the attached reference. Strict orthographic side-view, no foreground ground floor. Oppressive subterranean medieval stone crypt and sewer vaults, damp dark basalt arches, distant corroded copper alchemical pipes, hanging rusted iron cages and ancient stone sarcophagi obscured by faint murky verdigris-green low mist, very dark moody low-contrast palette. Left and right edges seamlessly tileable.
```

### 4.2 3 个高辨识度核心交互物（绿幕单图，附莫德凯三视图作 Style Reference）

#### 【猎人专属宝箱】（暖金铁边，一眼可辨）
```text
Matching the exact dark European medieval comic-book 2D game art style and crisp dark ink outlines of the attached reference. Single 2D side-view game prop: a sturdy medieval iron-bound oak supply chest with heavy tarnished brass lock and straps, subtle warm amber-gold metal highlights so it stands out in dark rooms, closed state. Flat diffuse neutral lighting, no floor shadow, isolated on a completely flat solid chromakey green background (#00FF00), centered.
```

#### 【可撞碎中世纪木门 / 铁栅】（明显裂纹，暗示可冲刺撞碎）
```text
Matching the exact dark European medieval comic-book 2D game art style and crisp dark ink outlines of the attached reference. Single 2D side-view tall vertical destructible barrier prop: a weathered rotting heavy medieval oak barricade door reinforced with rusted iron bands, visibly cracked and splintered across the middle to signal breakability. Flat diffuse neutral lighting, no floor shadow, isolated on a completely flat solid chromakey green background (#00FF00), centered.
```

#### 【终点圣油祭坛】（铸铁圣火盆座，重燃提灯地标）
```text
Matching the exact dark European medieval comic-book 2D game art style and crisp dark ink outlines of the attached reference. Single 2D side-view landmark interactive prop: a solemn medieval carved stone pedestal topped with a heavy wrought-iron sacred oil brazier basin etched with faint silver bands, unlit/ready to ignite or holding a calm warm amber sacred flame. Strong recognizable silhouette, flat diffuse neutral lighting, no floor shadow, isolated on a completely flat solid chromakey green background (#00FF00), centered.
```
