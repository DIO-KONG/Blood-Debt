# 04 AIGC 美术提示词手册（Prompt Bible · Google Flow 实测升级版 v2）

> **文档定位**：本文件归属于 `docs/art/`（主美方案目录），基于《血债》已定稿双主角设定与 Google Flow 实测结论，提供可直接复制到 **Google Flow（Nano Banana 2.1 + Gemini Omni 1.2 Flash）** 的全套原始素材生产提示词。  
> **参考图画风锚定**：暗黑欧洲中世纪硬派漫画 2D 游戏画风（清晰统一的纯黑墨线勾边、克制的低饱和平涂赛璐珞上色、细腻的布料褶皱线条、写实成人比例、中性平光）。  
> **当前仓库参考与已合格原始素材（`design/raw_assets/`）**：
> - 三视图原稿：`concepts/Mordecai.Ashford_character_turnaroun.jpg`（莫德凯）、`concepts/Viego.von.Carstein_character_turnaroun.jpg`（佛耶戈，文件名已核正）
> - 绿幕侧身基图（已合格 ✅）：`concepts/Mordecai.Ashford_in_side_profile.jpg`、`concepts/Viego.von.Carstein_in_side_profile_6dfc918f.jpg`
> - 莫德凯循环视频（已合格 ✅）：`idle/Mordecai.Ashford_idle_holding_lantern.mp4`、`run/Mordecai.Ashford_running_in_place.mp4`

---

## 0. 全局生产规范与 Google Flow 核心工作流（v2 实测升级）

实测证明：**“站立图锁首尾帧”会逼迫视频模型起步又刹车，导致跑不起来；“2×2 四宫格”在复杂打击与连招中极易出现采样过少、头身比漂移和动作割裂。** 本手册全面切换为经验证的 **Nano Banana 2.1 + Omni 1.2** 生产管线：

| 资产类型 | 推荐生成方式（Google Flow） | 画幅与参数 | 核心目的 |
| :--- | :--- | :--- | :--- |
| **基准侧身图** | **Nano Banana 2.1**（附三视图参考） | `2:3`（静立）或 `1:1`（推荐宽边距） | 锁定角色正侧面身份与画风 |
| **待机 / 沉稳慢跑** | **Omni 1.2** · **Ingredients 模式**（投喂侧身基图，**不要设为首尾帧**） | `9:16` 或 `1:1`，`3s–5s`，Draft/720p 即可 | 直接进入稳态循环，身份零漂移 |
| **高速疾跑（大幅横向）** | **Omni 1.2** · **双 Ingredient**（原侧身图 + Nano Banana 2.1 预产的 45° 前倾疾跑锚点图）<br>或 **Motion Transfer**（原侧身图 + Mixamo 3s 侧身疾跑参考视频） | **必须 `16:9` 或 `1:1` 宽边距**，`3s` | 给 45° 前倾、双脚腾空与水平飘带留足横向空间 |
| **爆发攻击 / 连招 / 变身** | **拆分为单段动作** → Nano Banana 2.1 单图链式定 1–2 张极值锚点 → **Omni 1.2 生成 `3s` 连贯动作母片（≈72 帧）**（首尾帧插值 / 多图 Ingredient / 3s 动作参考视频） | **必须 `16:9` 宽边距**，`3s`（变身可用 `5s`） | 既有完整动作连贯性，又有 72 帧大池子做非线性挑帧 |
| **杂兵极简动作（省积分）** | **Omni 1.2** `3s` 一次演完；或 Nano Banana 2.1 **`16:9` 横向 `1×4` 胶片条**（严禁再用 2×2） | `16:9` | 横向共享同一水平底线，杜绝跨行缩放错位 |
| **招牌 VFX 特效** | **Omni 1.2** 纯黑底 `3s` 视频（推荐），或 Nano Banana 2.1 `16:9` 横向 `1×4` 胶片条 | `16:9`，纯黑 `#000000` | 帧间流形自然，杜绝绿边污染 |

### 通用硬性约束（写进每条 Prompt）
1. **角色与动作绿幕底**：统一要求 `flat solid chromakey green background (#00FF00), zero gradients, no floor shadow, no black ground line`（实测莫德凯跑动视频底部容易自动画一条细黑地面线，务必显式禁止 `no black ground line`）。
2. **宽边距留白原则**：凡涉及前倾奔跑、挥刀、血爪突刺、长发/风衣大摆动的动作，**严禁使用 9:16 / 2:3 竖屏**；改用 `16:9`（或 `1:1`），并在 Prompt 写明角色仅占画面高度约 55–65%，左右留足纯绿幕，避免肢体/武器触边被模型强行“掰直”或吞掉。
3. **Omni 1.2 多轮精修（Multi-Turn Edit）**：如果某条视频画风极稳但速度、倾角或爆发力不够，**不要直接作废重抽**，直接在 Flow 里对原视频发第 2 轮微调指令（见下文专属微调模板）。
4. **省积分分辨率**：后续走像素洗版，Omni 1.2 保持 Draft / 720p 出原始母片即可，无需消耗额外积分升 4K。
5. **风格统一锚定**：生成敌人、交互物与背景时，务必附上 **莫德凯三视图或绿幕侧身图** 作为 Style Reference。

---

## 1. 双主角动作资产提示词（基于已定稿参考图）

### 1.1 绿幕单人正侧面基准图（Nano Banana 2.1）

#### 莫德凯 · 绿幕单侧面（✅ 已有 `design/raw_assets/concepts/Mordecai.Ashford_in_side_profile.jpg`）
```text
Based strictly on the attached character turnaround sheet of the weathered witch hunter. Single full-body character in strict 2D side-view profile facing right, calm ready stance with feet slightly staggered. Wearing his exact wide-brimmed dark gray buckled hat, weathered dark brown leather greatcoat with shoulder capelet, steel gorget over muted olive-gray tunic, double-buckled leather belt, dark gauntlets, buckled leather boots, silver short sword sheathed at hip. Holding his heavy iron oil lantern with a small warm amber flame forward in one hand and his long-barrel flintlock pistol ready in the other. Same crisp dark ink outlines and flat muted cel-shaded colors as reference, flat diffuse neutral lighting, no floor shadow, no ground line. Isolated on a completely flat solid chromakey green background (#00FF00), zero gradients, centered.
```

#### 佛耶戈 · 绿幕单侧面（✅ 已有 `design/raw_assets/concepts/Viego.von.Carstein_in_side_profile_6dfc918f.jpg`）
```text
Based strictly on the attached character turnaround sheet of the pale white-haired fallen vampire king. Single full-body character in strict 2D side-view profile facing right (mirrored from reference side profile so he faces right), predatory poised stance with feet slightly staggered. Wearing his exact jagged dark-iron crown, wild flowing waist-length white hair, tattered blood-stained ivory outer coat with dark charcoal lapel and inner tunic, glowing vertical crimson chest wound, iron wrist shackles with short hanging broken silver chains, dark leather boots, crimson blood-clawed fingers with faint wisps of crimson energy. Same crisp dark ink outlines and flat muted cel-shaded colors as reference, flat diffuse neutral lighting, no floor shadow, no ground line. Isolated on a completely flat solid chromakey green background (#00FF00), zero gradients, centered.
```

---

### 1.2 循环位移类动作（Omni 1.2 · Ingredients 模式）

> **操作铁律**：将侧身图放入 **Ingredients（参考素材）**，不要放到首帧/尾帧槽位。

#### 莫德凯 · 持灯待机呼吸循环（✅ 已有 `design/raw_assets/idle/Mordecai.Ashford_idle_holding_lantern.mp4`）
- **配置**：Omni 1.2 · `9:16` 或 `1:1` · `5s` · Ingredients = `Mordecai.Ashford_in_side_profile.jpg`
```text
Seamless looping 2D side-view idle breathing animation facing right, featuring the exact weathered witch hunter from the reference ingredient. Locked static orthographic camera, zero camera movement, character stays strictly in place on an invisible horizontal baseline. Subtle heavy chest breathing, dark brown leather greatcoat hem swaying gently, iron lantern held steadily forward with a softly flickering warm amber flame. Exact same crisp dark ink linework and flat cel-shaded colors as the reference, flat diffuse neutral lighting, no floor shadow, no black ground line, completely uniform flat solid chromakey green background (#00FF00).
```

#### 莫德凯 · 持灯战术奔跑循环（✅ 已有 `design/raw_assets/run/Mordecai.Ashford_running_in_place.mp4`）
- **配置**：Omni 1.2 · `1:1`（推荐，防止长剑被左边界裁切）或 `9:16` · `3s` · Ingredients = `Mordecai.Ashford_in_side_profile.jpg`
```text
Seamless looping 2D side-view in-place treadmill run cycle facing right, featuring the exact weathered witch hunter from the reference ingredient. Locked static orthographic camera, zero camera movement, generous empty green margin on left and right so his sheathed silver sword and coat tails stay completely inside the frame. Heavy purposeful medieval hunter stride on an invisible horizontal baseline, dark brown leather greatcoat flaring behind him, holding the iron oil lantern steady forward in his left hand while gripping the flintlock pistol in his right hand. Exact same crisp dark ink linework and flat cel-shaded colors as the reference, flat diffuse neutral lighting, no floor shadow, no black ground line, completely uniform flat solid chromakey green background (#00FF00).
```

#### 佛耶戈 · 狂暴待机循环（🔨 待产）
- **配置**：Omni 1.2 · `1:1` 或 `9:16` · `5s` · Ingredients = `Viego.von.Carstein_in_side_profile_6dfc918f.jpg`
```text
Seamless looping 2D side-view predatory idle stance facing right, featuring the exact pale white-haired fallen vampire king from the reference ingredient. Locked static orthographic camera, zero camera movement, character stays strictly in place on an invisible horizontal baseline with generous green margin. Unhinged feral chest heaving and tense predatory breathing, wild long white hair and tattered blood-stained ivory coat hems drifting restlessly in an unseen draft, short broken silver wrist chains swaying faintly, crimson blood-claws flexing and twitching with faint wisps of crimson aura. Exact same crisp dark ink linework and flat cel-shaded colors as the reference, flat diffuse neutral lighting, no floor shadow, no black ground line, completely uniform flat solid chromakey green background (#00FF00).
```

#### 佛耶戈 · 前倾极速疾跑循环（🔨 核心重点 · 必须 `16:9` 或 `1:1` 宽边距）

> **为什么原方案速度感不够？** 原 2:3 侧身图本身偏直立（约 15° 前倾、锁链垂地）且几乎顶满左右画幅；直接丢竖屏生成，模型没有横向空间做大跨步前倾。  
> **以下提供两条高成功率路线，优先测路线 A（纯 Flow 内闭环），若想一步拉满动捕级速度感直接用路线 B（Motion Transfer）。**

##### 路线 A · Step 1（Nano Banana 2.1 · `16:9` 或 `1:1` · 生成“45° 腾空疾跑姿态锚点图”）
- **参考图**：`Viego.von.Carstein_in_side_profile_6dfc918f.jpg`
```text
Based strictly on the attached pale white-haired fallen vampire king reference. Wide shot with generous empty solid chromakey green (#00FF00) margin on both left and right sides, character occupies about 60% of frame height. Strict 2D side-view profile facing right, captured at the airborne mid-stride peak of an explosive high-speed feral sprint. Torso aggressively leaned forward at a steep 45-degree angle like a lunging predator, head thrust forward ahead of hips, front knee driving sharply forward, back leg kicked far behind at full extension with both dark boots lifted off the ground. Wild waist-length white hair, tattered blood-stained ivory coat tails, and broken silver wrist chains whipped completely straight back horizontally by rushing wind, crimson blood-clawed arms swept dynamically back. Exact same crisp dark ink outlines and flat muted cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely uniform solid chromakey green background (#00FF00).
```

##### 路线 A · Step 2（Omni 1.2 · `16:9` 或 `1:1` · `3s` · 双 Ingredient 驱动极速疾跑）
- **Ingredients**：同时放入 ① `Viego.von.Carstein_in_side_profile_6dfc918f.jpg`（锁面部/皇冠/衣饰细节） + ② `Step 1 产出的 45° 疾跑姿态锚点图`（锁前倾角与水平飘带）
```text
Seamless looping 2D side-view in-place high-speed predatory sprint cycle facing right, featuring the exact pale white-haired fallen vampire king from the reference ingredients. Locked static orthographic camera, zero camera pan or zoom, wide framing with generous empty green space on left and right so limbs, hair, and coat tails never clip the frame edges. Furious explosive sprint at rapid cadence (nearly 3 powerful strides per second): torso stays aggressively leaned forward at a steep 45-degree predatory angle, wide dynamic leg cycling with high knee drive, powerful rear kick, and a crisp airborne suspension phase where both boots briefly lift off the invisible ground baseline. Long white hair, tattered blood-stained ivory coat, and broken silver wrist chains whipped straight back horizontally at 90 degrees by high speed, crimson claws swept low and back ready to slash. Rapid fierce rhythmic footfalls and rushing wind sound. Exact same crisp dark ink linework and flat cel-shaded colors as the references, flat diffuse neutral lighting, no floor shadow, no black ground line, completely uniform flat solid chromakey green background (#00FF00).
```

##### 路线 B（Omni 1.2 Motion Transfer · `16:9` · `3s` · 动作参考视频迁移，上限最高）
- **输入素材**：① Ingredient = `Viego.von.Carstein_in_side_profile_6dfc918f.jpg` + ② 3 秒动作参考视频（去免费网站 **Mixamo** 选 `Fast Run` / `Mutant Run` / `Ninja Sprint`，勾选 `In Place` 并拉高速度，切到正右侧视角录屏 3 秒）
```text
Transfer the exact high-speed forward-leaning sprinting motion, steep torso tilt, stride cadence, airborne leg extension, and limb rhythm from the reference motion video directly onto the pale white-haired fallen vampire king from the reference character image. Strict 2D side-view profile facing right, locked static orthographic camera, zero camera movement, wide framing with generous empty green margin. His wild long white hair, tattered blood-stained ivory outer coat, and broken silver wrist chains whip completely straight back horizontally in the rushing wind, crimson blood-clawed hands sweeping dynamically with the sprint. Exact same dark European medieval comic-book 2D art style, crisp dark ink outlines, and flat muted cel-shaded colors as the character image, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat uniform chromakey green background (#00FF00).
```

##### Omni 1.2 Multi-Turn 提速精修话术（若已出视频画风很稳但仍偏慢，直接第 2 轮对话修改）
```text
Keep the exact same white-haired vampire king design, crisp dark ink art style, static orthographic camera, and completely flat chromakey green background (#00FF00) with no ground line. Make his sprint significantly faster and more ferocious: double his leg turnover speed, lean his torso much further forward to a 45-degree predatory angle, add a clear airborne flight phase where both feet leave the ground mid-stride, and whip his white hair, tattered ivory coat, and broken silver chains straight back horizontally.
```

---

### 1.3 爆发打击、位移与核心演出（`16:9` 极值锚点 → Omni 1.2 `3s` 连贯母片）

> **核心用法**：彻底废弃 2×2 四宫格。所有连招拆成独立单段动作，先用 **Nano Banana 2.1（`16:9` 宽边距）** 从标准侧身图编辑出极值姿态图，再送入 **Omni 1.2（`16:9`，`3s`）** 生成约 72 帧时序连贯的动作母片（首尾帧插值或双 Ingredient 均可，也可叠加 3s Mixamo/手机自拍侧身动作参考视频），后期再从 72 帧里做**非线性挑帧（前摇 1–2 帧 + 瞬爆 Smear 1 帧 + 命中极值 1 帧 + 收招 2 帧）**。

---

#### 1.3.1 莫德凯 · 燧发火铳开火与后坐（🔨 `16:9`）

- **Step 1 · Nano Banana 2.1（极值锚点：开火后坐峰值）**（参考：`Mordecai.Ashford_in_side_profile.jpg`）
```text
Based strictly on the attached weathered witch hunter reference. Wide 16:9 shot with generous empty chromakey green (#00FF00) margin, character centered at about 60% frame height. Strict 2D side-view profile facing right, captured at the explosive firing recoil peak of his flintlock pistol. Right arm extended horizontally straight forward firing the long-barrel flintlock pistol with the barrel kicked sharply upward by heavy recoil, torso snapped slightly back bracing against the kick, left hand pulling the heavy iron oil lantern slightly back for balance, dark brown leather greatcoat flaring backward sharply. No muzzle smoke or fire VFX needed so recoil silhouette stays clean. Exact same crisp dark ink outlines and flat cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely uniform solid chromakey green background (#00FF00).
```

- **Step 2 · Omni 1.2（`16:9`，`3s`，Ingredients = 莫德凯侧身图 + Step 1 开火锚点图）**
```text
Fast crisp 2D side-view combat animation facing right, featuring the exact weathered witch hunter from the reference ingredients. Locked static orthographic camera, zero camera shake or zoom, wide 16:9 framing with generous green margin. Action sequence on an invisible horizontal baseline: starting from his calm lantern-holding stance, he swiftly whips his long-barrel flintlock pistol horizontally forward to aim (brief sharp pause), fires with an explosive instantaneous upward wrist recoil and sharp backward shoulder snap as his dark brown greatcoat flares back, then decisively lowers the pistol back into ready stance. Whip-fast snappy combat timing, no slow motion. Exact same crisp dark ink linework and flat cel-shaded colors, flat neutral lighting, no floor shadow, no black ground line, completely flat solid chromakey green background (#00FF00).
```

---

#### 1.3.2 莫德凯 · 圣银短剑二连斩（拆分为两段独立单斩 · 🔨 `16:9`）

##### 斩击 A：蓄力高举 → 爆裂斜下劈
- **Step 1 · Nano Banana 2.1（打击极值锚点：下劈完全展开）**（参考：`Mordecai.Ashford_in_side_profile.jpg`）
```text
Based strictly on the attached weathered witch hunter reference. Wide 16:9 shot with generous empty chromakey green (#00FF00) margin, character centered at about 60% frame height. Strict 2D side-view profile facing right, captured at the explosive follow-through extreme of a heavy downward diagonal sword slash. Deep forward lunge step, right arm fully extended forward and slightly downward gripping his unsheathed gleaming silver short sword cleanly extended ahead of him, left arm holding his iron oil lantern swung back for counterweight, dark brown leather greatcoat whipping dramatically behind him. Exact same crisp dark ink outlines and flat cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely uniform solid chromakey green background (#00FF00).
```

- **Step 2 · Omni 1.2（`16:9`，`3s`，Ingredients = 莫德凯侧身图 + 斩击 A 极值图）**
```text
Explosive 2D side-view melee sword slash animation facing right, featuring the exact weathered witch hunter from the reference ingredients. Locked static orthographic camera, zero camera movement, wide 16:9 framing with generous green margin. Action sequence on an invisible horizontal baseline: coiled tight anticipation pulling his unsheathed silver short sword high back over his right shoulder while keeping his iron lantern braced, followed by a whip-fast explosive lunging downward diagonal slash fully extending the blade forward with brief crisp motion arc tension, coat flaring violently backward, then brief heavy follow-through before recovering toward ready stance. Snappy martial combat speed, zero floaty slow motion. Exact same crisp dark ink outlines and flat cel-shaded colors, flat neutral lighting, no floor shadow, no black ground line, completely flat solid chromakey green background (#00FF00).
```

##### 斩击 B：低姿反手蓄力 → 迅猛水平上撩反斩
- **Step 1 · Nano Banana 2.1（打击极值锚点：反手上撩展开）**（参考：`Mordecai.Ashford_in_side_profile.jpg`）
```text
Based strictly on the attached weathered witch hunter reference. Wide 16:9 shot with generous empty chromakey green (#00FF00) margin, character centered at about 60% frame height. Strict 2D side-view profile facing right, captured at the explosive peak of a fast upward horizontal reverse backhand sword slash. Aggressive forward-leaning stance with torso twisted open, right arm swept high and fully extended forward holding his gleaming silver short sword pointing diagonally up-forward, iron oil lantern tucked compactly by his left hip, dark brown greatcoat hem flaring outward dynamically. Exact same crisp dark ink outlines and flat cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely uniform solid chromakey green background (#00FF00).
```

- **Step 2 · Omni 1.2（`16:9`，`3s`，Ingredients = 莫德凯侧身图 + 斩击 B 极值图）**
```text
Explosive 2D side-view reverse sword slash animation facing right, featuring the exact weathered witch hunter from the reference ingredients. Locked static orthographic camera, zero camera movement, wide 16:9 framing with generous green margin. Action sequence on an invisible horizontal baseline: rapid low backhand coil with his silver short sword drawn low across his hip, bursting instantly into a razor-sharp upward horizontal reverse slash extending fully forward with strong torso torque, dark brown greatcoat snapping sharply, followed by clean recovery to ready stance. Whip-fast snappy combat timing, no slow motion. Exact same crisp dark ink outlines and flat cel-shaded colors, flat neutral lighting, no floor shadow, no black ground line, completely flat solid chromakey green background (#00FF00).
```

---

#### 1.3.3 莫德凯 · 战术前滚翻与起跳滞空（🔨 补齐清单动作 · `16:9`）

- **前滚翻（Omni 1.2 · `16:9` · `3s` · Ingredients = 莫德凯侧身图）**
```text
Fast crisp 2D side-view in-place combat dodge roll animation facing right, featuring the exact weathered witch hunter from the reference ingredient. Locked static orthographic camera, zero camera movement, wide 16:9 framing with generous empty green margin. Character stays centered horizontally on an invisible ground baseline: rapid low shoulder-tuck forward evasive roll keeping his iron oil lantern tucked tight to his chest, dark brown leather greatcoat wrapping and flaring sharply through the rotation, springing cleanly back up onto his boots in a low ready crouch. Snappy agile action timing, no slow motion. Exact same crisp dark ink outlines and flat cel-shaded colors, flat neutral lighting, no floor shadow, no black ground line, completely flat solid chromakey green background (#00FF00).
```

- **起跳与滞空下落（Omni 1.2 · `16:9` · `3s` · Ingredients = 莫德凯侧身图）**
```text
Clean 2D side-view vertical jump and fall cycle facing right, featuring the exact weathered witch hunter from the reference ingredient. Locked static orthographic camera, zero camera movement, wide 16:9 framing with generous vertical and horizontal green margin. Character stays centered horizontally: brief knee-bend anticipation, strong upward leap with knees tucked and coat streaming downward, brief apex hang holding his iron oil lantern forward, then downward falling posture with coat and hat brim catching upward air drag before landing firmly on his boots. Exact same crisp dark ink outlines and flat cel-shaded colors, flat neutral lighting, no floor shadow, no black ground line, completely flat solid chromakey green background (#00FF00).
```

---

#### 1.3.4 莫德凯 → 佛耶戈 · 主动摔碎提灯变身核心演出（🔨 `16:9` · `5s`）

- **Step 1 · Nano Banana 2.1（核心转折锚点：怒砸提灯爆裂瞬间）**（参考：`Mordecai.Ashford_in_side_profile.jpg`）
```text
Based strictly on the attached weathered witch hunter reference. Wide 16:9 shot with generous empty chromakey green (#00FF00) margin, character centered at about 60% frame height. Strict 2D side-view profile facing right, captured at the violent climax of slamming his heavy iron oil lantern downward into the ground. Character hunched forward aggressively on one bent knee, arm driven sharply downward smashing the iron lantern into shattering glass fragments and a compact fierce burst of warm amber flame turning crimson at the edges, his weathered dark brown greatcoat blowing violently upward and back from the shockwave. Exact same crisp dark ink outlines and flat cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely uniform solid chromakey green background (#00FF00).
```

- **Step 2 · Omni 1.2（`16:9` · `5s` · Multi-Ingredient 变身母片）**
  - **Ingredients**：同时放入 ① `Mordecai.Ashford_in_side_profile.jpg` + ② `Step 1 砸灯瞬间图` + ③ `Viego.von.Carstein_in_side_profile_6dfc918f.jpg`
  - *(备选：也可把 ① 设首帧、③ 设尾帧，再把 ② 放入 Ingredient，实测视 Flow 界面支持情况二选一)*
```text
Dramatic 2D side-view transformation animation facing right, smoothly transitioning from the weathered brown-coated witch hunter (first reference) into the pale white-haired crowned vampire king (third reference). Locked static orthographic camera, zero camera movement, wide 16:9 framing with generous green margin, character stays centered on the same invisible horizontal baseline. Fast visceral sequence: (0-1.5s) the hunter fiercely raises his iron oil lantern high overhead with clenched jaw and violently slams it downward to shatter it in a sharp flash of amber-to-crimson flame; (1.5-3.5s) he hunches in sudden agony as glowing crimson energy rips vertically through his chest, his hat and dark brown greatcoat shredding away into dark wisps while wild long white hair and a jagged dark-iron crown erupt outward; (3.5-5s) the pale white-haired fallen vampire king in tattered blood-stained ivory coat and broken silver wrist chains surges upright into a roaring predatory combat stance with crimson blood-claws extended forward. Exact same crisp dark ink outlines and flat cel-shaded colors throughout, flat neutral lighting, no floor shadow, no black ground line, completely flat solid chromakey green background (#00FF00).
```

---

#### 1.3.5 佛耶戈 · 血爪三连撕裂（拆分为 3 段独立单击 · 🔨 `16:9`）

> **说明**：三连击拆成 3 条独立 3s 母片，既彻底消灭 2×2 割裂感，又天然适配 Unity 连招取消窗口。若配合 Mixamo / 自拍 3s 侧身抓击参考视频做 Motion Transfer，直接把下述对应动作描述套入路线 B 即可。

##### 连招 1：低伏蓄力 → 右血爪大弧度扑掠横撕
- **Step 1 · Nano Banana 2.1（打击极值锚点）**（参考：`Viego.von.Carstein_in_side_profile_6dfc918f.jpg`）
```text
Based strictly on the attached pale white-haired fallen vampire king reference. Wide 16:9 shot with generous empty chromakey green (#00FF00) margin, character centered at about 60% frame height. Strict 2D side-view profile facing right, captured at the ferocious full-extension peak of a wide lunging right-hand blood-claw slash. Aggressive low forward lunge, right arm whipped fully forward in a wide horizontal raking arc with elongated crimson blood-claws splayed sharply ahead, left clawed arm pulled back for torque, wild long white hair, tattered blood-stained ivory coat, and broken silver wrist chains whipping violently behind him. Exact same crisp dark ink outlines and flat cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely uniform solid chromakey green background (#00FF00).
```

- **Step 2 · Omni 1.2（`16:9`，`3s`，Ingredients = 佛耶戈侧身图 + 连招 1 极值图）**
```text
Ferocious 2D side-view beast-like claw slash animation facing right, featuring the exact pale white-haired fallen vampire king from the reference ingredients. Locked static orthographic camera, zero camera movement, wide 16:9 framing with generous green margin. Action sequence on an invisible horizontal baseline: rapid low predatory crouch pulling his crimson right blood-claw coiled back behind his hip, exploding forward in a whip-fast lunging horizontal claw rake fully extending his right arm ahead with raw feral torso torque, white hair, tattered ivory coat, and broken silver wrist chains snapping sharply behind, followed by a brief fierce follow-through. Razor-fast savage combat timing, no slow motion. Exact same crisp dark ink outlines and flat cel-shaded colors, flat neutral lighting, no floor shadow, no black ground line, completely flat solid chromakey green background (#00FF00).
```

##### 连招 2：旋身反扯 → 左血爪斜上交叉撕裂
- **Step 1 · Nano Banana 2.1（打击极值锚点）**（参考：`Viego.von.Carstein_in_side_profile_6dfc918f.jpg`）
```text
Based strictly on the attached pale white-haired fallen vampire king reference. Wide 16:9 shot with generous empty chromakey green (#00FF00) margin, character centered at about 60% frame height. Strict 2D side-view profile facing right, captured at the explosive peak of a savage cross-body upward left-hand blood-claw tear. Body lunging forward and slightly rising with dramatic shoulder twist, left arm whipped high and forward with crimson blood-claws ripping diagonally upward, right arm swept low behind, wild long white hair and tattered blood-stained ivory coat swirling fiercely with the rotational momentum, broken silver chains whipping outward. Exact same crisp dark ink outlines and flat cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely uniform solid chromakey green background (#00FF00).
```

- **Step 2 · Omni 1.2（`16:9`，`3s`，Ingredients = 佛耶戈侧身图 + 连招 2 极值图）**
```text
Ferocious 2D side-view upward reverse claw-tear animation facing right, featuring the exact pale white-haired fallen vampire king from the reference ingredients. Locked static orthographic camera, zero camera movement, wide 16:9 framing with generous green margin. Action sequence on an invisible horizontal baseline: fast cross-body wind-up coiling his left clawed arm low across his chest, bursting instantly into a violent upward diagonal backhand tear with his left crimson blood-claw reaching high forward, wild white hair, tattered ivory coat, and broken silver chains whipping dramatically with the spin, snapping cleanly into poised follow-through. Razor-fast savage combat speed, zero slow motion. Exact same crisp dark ink outlines and flat cel-shaded colors, flat neutral lighting, no floor shadow, no black ground line, completely flat solid chromakey green background (#00FF00).
```

##### 连招 3（终结技）：极度蓄力 → 双血爪交叉扑杀（X-Rend）
- **Step 1 · Nano Banana 2.1（打击极值锚点）**（参考：`Viego.von.Carstein_in_side_profile_6dfc918f.jpg`）
```text
Based strictly on the attached pale white-haired fallen vampire king reference. Wide 16:9 shot with generous empty chromakey green (#00FF00) margin, character centered at about 60% frame height. Strict 2D side-view profile facing right, captured at the devastating climax of a lunging double-claw X-rend finisher. Body stretched aggressively forward in a deep feral pounce, both arms thrust violently forward and slightly crossed outward with glowing crimson blood-claws tearing wide ahead, fangs bared in a silent snarl, glowing crimson chest wound flaring intensely, long white hair, tattered ivory coat, and broken silver wrist chains flying straight back horizontally. Exact same crisp dark ink outlines and flat cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely uniform solid chromakey green background (#00FF00).
```

- **Step 2 · Omni 1.2（`16:9`，`3s`，Ingredients = 佛耶戈侧身图 + 连招 3 极值图）**
```text
Devastating 2D side-view double-claw finisher animation facing right, featuring the exact pale white-haired fallen vampire king from the reference ingredients. Locked static orthographic camera, zero camera movement, wide 16:9 framing with generous green margin. Action sequence on an invisible horizontal baseline: deep predatory crouch pulling both crimson blood-clawed arms tight beside his ribs in lethal anticipation, then erupting forward into an explosive double-claw X-rend pounce tearing both arms wide forward at full extension, wild white hair, tattered ivory coat, and broken silver chains blasting straight back with the impact, brief feral hold before recoiling to ready stance. Explosive snapping martial speed, no slow motion. Exact same crisp dark ink outlines and flat cel-shaded colors, flat neutral lighting, no floor shadow, no black ground line, completely flat solid chromakey green background (#00FF00).
```

---

#### 1.3.6 佛耶戈 · 血影冲刺定格与滞空（🔨 `16:9`）

- **血影冲刺定格姿态（Nano Banana 2.1 · `16:9` 宽边距，附佛耶戈侧身图）**
```text
Based strictly on the attached pale white-haired fallen vampire king reference. Wide 16:9 shot with generous empty chromakey green (#00FF00) margin on all sides. Single full-body 2D side-view airborne high-speed dash pose facing right. Body stretched almost horizontally forward like a razor-sharp crimson lance suspended mid-air, lead blood-clawed arm thrust straight ahead piercing forward, trailing arm and legs streamlined tightly behind, wild long white hair, tattered blood-stained ivory coat, and broken silver wrist chains streaming completely straight back horizontally. Exact same crisp dark ink outlines and flat muted cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely uniform solid chromakey green background (#00FF00), centered.
```

- **可选 · 血影冲刺滞空微动循环（Omni 1.2 · `16:9` · `3s` · Ingredients = 上述冲刺定格图）**
```text
Seamless looping 2D side-view airborne supersonic dash pose facing right, featuring the exact pale white-haired fallen vampire king in horizontal lancing dash posture from the reference ingredient. Locked static orthographic camera, zero camera movement, character stays locked horizontally in the exact center of the frame. Fierce high-speed wind violently whipping his long white hair, tattered ivory coat tails, and broken silver wrist chains straight back horizontally while subtle wisps of crimson aura trail off his forward-thrust blood-claws. Exact same crisp dark ink outlines and flat cel-shaded colors, flat neutral lighting, no floor shadow, no black ground line, completely flat solid chromakey green background (#00FF00).
```

---

## 2. 双势力敌人阵容基准图与动作派生模板（附莫德凯三视图/侧身图作 Style Reference）

所有敌人先用 **Nano Banana 2.1（推荐 `1:1` 宽边距）** 生成正侧面朝右纯绿幕基准图，再按 **2.7 节通用动作模板** 批量派生动作。

### 2.1 血奴杂兵 / 狂热教徒（近战血包 · 佝偻低矮剪影）
```text
Matching the exact dark European medieval comic-book 2D game art style, crisp dark ink outlines, and flat muted cel-shaded colors of the attached reference sheet. Square 1:1 composition with generous empty green margin. Single full-body enemy in strict 2D side-view profile facing right, hunched aggressive creeping stance. Low-statured frenzied blood-thrall cultist wrapped in filthy tattered dark brown rags and rusted light iron shackles, pale gaunt limbs, small dim glowing red eyes, gripping a jagged rusted cleaver. Distinct hunched compact silhouette, flat diffuse neutral lighting, no floor shadow, no black ground line. Isolated on a completely flat solid chromakey green background (#00FF00), zero gradients, centered.
```

### 2.2 教廷火铳手 / 高台弩手（投降教廷 · 瘦高水平枪管剪影）
```text
Matching the exact dark European medieval comic-book 2D game art style, crisp dark ink outlines, and flat muted cel-shaded colors of the attached reference sheet. Square 1:1 composition with generous empty green margin. Single full-body enemy in strict 2D side-view profile facing right, braced firing stance. Tall lean corrupt church inquisitor marksman wearing a dented dark iron kettle helmet, weathered charcoal hooded cloak with tarnished silver trim, leather bandolier, aiming a long heavy medieval matchlock arquebus horizontally straight ahead. Sharp horizontal weapon silhouette, flat diffuse neutral lighting, no floor shadow, no black ground line. Isolated on a completely flat solid chromakey green background (#00FF00), zero gradients, centered.
```

### 2.3 圣银重盾卫兵（投降教廷 · 宽厚亮银巨盾剪影）
```text
Matching the exact dark European medieval comic-book 2D game art style, crisp dark ink outlines, and flat muted cel-shaded colors of the attached reference sheet. Square 1:1 composition with generous empty green margin. Single full-body enemy in strict 2D side-view profile facing right, immovable defensive guard stance. Broad-shouldered corrupt church heavy sentinel in dull gunmetal medieval plate armor and dark faded tabard, holding a massive full-body rectangular polished silver tower shield directly in front of him, short iron flanged mace held ready behind the shield. Unmistakable bulky boxy silhouette, flat diffuse neutral lighting, no floor shadow, no black ground line. Isolated on a completely flat solid chromakey green background (#00FF00), zero gradients, centered.
```

### 2.4 血蝠斥候 / 飞扑血魔（血族叛乱军 · 空中倒三角展翼剪影）
```text
Matching the exact dark European medieval comic-book 2D game art style, crisp dark ink outlines, and flat muted cel-shaded colors of the attached reference sheet. Wide 16:9 or 1:1 composition with generous empty green margin. Single full-body airborne enemy in strict 2D side-view profile facing right, hovering mid-air ready to dive. Sinister feral giant vampire blood-bat scout with leathery tattered obsidian wings spread wide in a sharp triangular silhouette, pale bony hunched torso, elongated dark crimson claws, small glowing red eyes. Distinct winged aerial silhouette, flat diffuse neutral lighting, no floor shadow, no black ground line. Isolated on a completely flat solid chromakey green background (#00FF00), zero gradients, centered.
```

### 2.5 猩红血祭司（血族叛乱军 · 高挑红袍法环剪影）
```text
Matching the exact dark European medieval comic-book 2D game art style, crisp dark ink outlines, and flat muted cel-shaded colors of the attached reference sheet. Square 1:1 composition with generous empty green margin. Single full-body enemy in strict 2D side-view profile facing right, upright ritual casting stance. Tall slender vampire blood-priest wearing heavy tattered dark-crimson ceremonial robes, a cold wrought-iron Venetian-medieval face mask, holding a tall crooked black-iron staff topped with a small glowing crimson blood sigil halo. Tall narrow silhouette with bright red focal point at top, flat diffuse neutral lighting, no floor shadow, no black ground line. Isolated on a completely flat solid chromakey green background (#00FF00), zero gradients, centered.
```

### 2.6 重甲血骑（血族叛乱军 · 守关精英，1.6 倍重型剪影）
```text
Matching the exact dark European medieval comic-book 2D game art style, crisp dark ink outlines, and flat muted cel-shaded colors of the attached reference sheet. Wide 16:9 or 1:1 composition with generous empty green margin. Single full-body elite boss enemy in strict 2D side-view profile facing right, towering intimidating battle stance. Massive broad-shouldered vampire executioner knight wearing blackened jagged late-medieval full plate armor, tattered blood-red cape, horned iron great helm with glowing crimson eye slits, resting a huge chipped two-handed greatsword over his shoulder. Towering heavy silhouette, flat diffuse neutral lighting, no floor shadow, no black ground line. Isolated on a completely flat solid chromakey green background (#00FF00), zero gradients, centered.
```

### 2.7 通用敌人动作派生模板（复用至上述 6 类敌人）

#### 模板 A · 移动 / 巡逻 / 扇翼循环（Omni 1.2 · `16:9` 或 `1:1` · `3s` · Ingredients = 敌人基准图）
```text
Seamless looping 2D side-view in-place [ACTION: e.g. hunched shambling run cycle / steady marching advance / menacing mid-air wing-flapping hover] facing right, featuring the exact enemy character from the reference ingredient. Locked static orthographic camera, zero camera movement, generous empty green margin so weapons, capes, or wings never clip the frame edges, character stays strictly in place on an invisible horizontal baseline. Exact same crisp dark ink outlines and flat muted cel-shaded colors as the reference, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat solid chromakey green background (#00FF00).
```

#### 模板 B · 单段蓄力攻击母片（Omni 1.2 · `16:9` · `3s` · Ingredients = 敌人基准图）
```text
Crisp 2D side-view enemy attack animation facing right, featuring the exact enemy character from the reference ingredient. Locked static orthographic camera, zero camera movement, wide 16:9 framing with generous green margin. Action sequence on an invisible horizontal baseline: clear telegraphed wind-up anticipation [TELEGRAPH: e.g. raising rusted cleaver high / bracing heavy arquebus / raising massive greatsword overhead] held briefly for visual readability, followed by a sudden explosive strike [STRIKE: e.g. wild forward chop / firing recoil kick / crushing overhead cleave] fully extended forward, then brief heavy recovery back to guard stance. Snappy readable combat timing, no slow motion. Exact same crisp dark ink outlines and flat cel-shaded colors, flat neutral lighting, no floor shadow, no black ground line, completely flat solid chromakey green background (#00FF00).
```

#### 模板 C · 省积分纯图备选：横向 `1×4` 胶片条（Nano Banana 2.1 · `16:9` · 仅限极简受击/死亡或杂兵单段攻击）
```text
Wide 16:9 horizontal 1x4 filmstrip sprite sheet of 4 evenly spaced keyframes arranged in a single horizontal row from left to right, showing a 2D side-view [ACTION: e.g. hit recoil and collapse death / simple overhead cleaver chop] facing right, using the exact enemy from the attached reference. No divider lines, no frames or borders. Every figure strictly shares the exact same height, identical scale, and identical invisible horizontal ground baseline across all 4 positions. Frame 1 (far left): [POSE 1]. Frame 2: [POSE 2]. Frame 3: [POSE 3]. Frame 4 (far right): [POSE 4]. Exact same crisp dark ink outlines and flat muted cel-shaded colors, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat solid chromakey green background (#00FF00).
```

---

## 3. 专有招牌 VFX 序列提示词（纯黑底 `#000000`）

*(常规火铳硝烟、基础刀光与火花直接采用 PVFX Foundry CC0 洗版；以下 3 个核心大招优先用 **Omni 1.2 `16:9` `3s` 纯黑底视频** 一次性产连续序列，也可直接将提示词开头改为横向 `1×4` 胶片条用 Nano Banana 2.1 速出)*

### 3.1 【主动摔碎提灯 / 过载爆裂】（Omni 1.2 · `16:9` · `3s` · 纯黑底）
```text
Crisp 2D dark medieval fantasy game VFX animation, bold cel-shaded comic-book ink shapes, locked static orthographic camera, centered on a completely pure flat solid black background (#000000). Explosive lantern-shatter blood-flame shockwave sequence: starts as a tiny intense warm amber flame core cracking outward with sharp white-hot glass shards, instantly erupts into a violent expanding jagged ring of blinding crimson blood-fire swallowing the amber core, expands into a wide turbulent crimson shockwave with dark purple-red smoke tendrils, and rapidly dissipates into crisp floating crimson embers and dark ash sparks. High contrast, zero background glow haze touching frame edges, pure solid #000000 background.
```

### 3.2 【贯通银弹】（Omni 1.2 · `16:9` · `3s` · 横向从左向右贯穿 · 纯黑底）
```text
Crisp 2D dark medieval black-powder game VFX animation, bold cel-shaded comic-book shapes, locked static orthographic camera, oriented strictly horizontally firing from left to right on a completely pure flat solid black background (#000000). Piercing silver flintlock shot trail sequence: intense white-amber muzzle ignition flash on the left, instantly launching a razor-sharp blinding silver-white bullet streak piercing horizontally across the frame with spiraling crisp gunpowder smoke rings, breaking into a luminous silver-orange energy wake and sharp sparks, then swiftly fading into wispy gray-white smoke ribbons. High contrast, pure solid #000000 background.
```

### 3.3 【沸血波纹】（Omni 1.2 · `16:9` · `3s` · 半月形猩红剑气波 · 纯黑底）
```text
Crisp 2D dark medieval fantasy game VFX animation, bold cel-shaded comic-book shapes, locked static orthographic camera, centered and oriented strictly facing right on a completely pure flat solid black background (#000000). Ferocious crescent crimson blood-slash energy wave sequence: a compact razor-sharp glowing crimson crescent ignites, surging forward into a massive jagged forward-curving crescent wave of boiling neon-crimson blood with a blazing white-hot leading edge and whipping dark blood droplets, stretching and shredding into fierce crimson splatter arcs before dissipating into dark blood mist. High contrast, pure solid #000000 background.
```

---

## 4. 三大中世纪主题视差背景与核心交互物提示词（Nano Banana 2.1）

### 4.1 多层宽幅无缝视差背景（`16:9` 宽屏，正交平视，附莫德凯三视图作 Style Reference）

#### Theme 01：雨夜外城刑场与城垛（Far 远景 + Mid 中景）
```text
Wide 16:9 horizontal seamless tileable 2D game parallax background layer (far distance), dark European late-medieval comic-book style matching the attached reference. Strict orthographic side-view, no foreground ground floor. Distant looming silhouette of a colossal medieval stone fortress and jagged battlements under heavy storm clouds, muted deep indigo-blue and wet slate-gray palette, faint distant lightning glow behind the towers, low contrast atmospheric rain mist, clean dark ink silhouettes. Left and right edges seamlessly tileable.
```
```text
Wide 16:9 horizontal seamless tileable 2D game parallax midground architecture layer, dark European late-medieval style matching the attached reference. Strict orthographic side-view, no foreground playable floor. Silhouetted ruined medieval outer castle wall arches, distant empty wooden gallows, tattered rain-soaked banners, and iron spiked palisades shrouded in cold indigo-blue rain fog. Muted low-brightness dark slate palette so foreground characters stand out clearly. Isolated on a completely flat solid chromakey green background (#00FF00) for sky transparency, left and right edges seamlessly tileable.
```

#### Theme 02：血染要塞回廊与钟楼（Far 远景）
```text
Wide 16:9 horizontal seamless tileable 2D game parallax background layer (interior grand hall), dark European late-medieval style matching the attached reference. Strict orthographic side-view, no foreground ground floor. Cavernous dark medieval fortress nave interior with towering ribbed stone arches, tall narrow arched windows letting in faint cold violet moonlight beams, distant massive clocktower gears in deep shadow, smoky dark charcoal-brown and muted deep burgundy palette, low contrast atmospheric dust haze. Left and right edges seamlessly tileable.
```

#### Theme 03：地下炼金地窖与旧王陵（Far 远景）
```text
Wide 16:9 horizontal seamless tileable 2D game parallax background layer (underground crypt), dark European late-medieval style matching the attached reference. Strict orthographic side-view, no foreground ground floor. Oppressive subterranean medieval stone crypt and sewer vaults, damp dark basalt arches, distant corroded copper alchemical pipes, hanging rusted iron cages and ancient stone sarcophagi obscured by faint murky verdigris-green low mist, very dark moody low-contrast palette. Left and right edges seamlessly tileable.
```

### 4.2 3 个高辨识度核心交互物（`1:1` 绿幕单图，附莫德凯三视图作 Style Reference）

#### 【猎人专属宝箱】（暖金铁边，一眼可辨）
```text
Matching the exact dark European medieval comic-book 2D game art style and crisp dark ink outlines of the attached reference. Single 2D side-view game prop: a sturdy medieval iron-bound oak supply chest with heavy tarnished brass lock and straps, subtle warm amber-gold metal highlights so it stands out in dark rooms, closed state. Flat diffuse neutral lighting, no floor shadow, no black ground line, isolated on a completely flat solid chromakey green background (#00FF00), centered.
```

#### 【可撞碎中世纪木门 / 铁栅】（明显裂纹，暗示可冲刺撞碎）
```text
Matching the exact dark European medieval comic-book 2D game art style and crisp dark ink outlines of the attached reference. Single 2D side-view tall vertical destructible barrier prop: a weathered rotting heavy medieval oak barricade door reinforced with rusted iron bands, visibly cracked and splintered across the middle to signal breakability. Flat diffuse neutral lighting, no floor shadow, no black ground line, isolated on a completely flat solid chromakey green background (#00FF00), centered.
```

#### 【终点圣油祭坛】（铸铁圣火盆座，重燃提灯地标）
```text
Matching the exact dark European medieval comic-book 2D game art style and crisp dark ink outlines of the attached reference. Single 2D side-view landmark interactive prop: a solemn medieval carved stone pedestal topped with a heavy wrought-iron sacred oil brazier basin etched with faint silver bands, unlit/ready to ignite or holding a calm warm amber sacred flame. Strong recognizable silhouette, flat diffuse neutral lighting, no floor shadow, no black ground line, isolated on a completely flat solid chromakey green background (#00FF00), centered.
```
