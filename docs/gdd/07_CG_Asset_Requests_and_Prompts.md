# 《血债》（*Blood Debt*）第 07 卷：Google Flow × Nano Banana 3 哥特分格漫画演出方案与提示词手册

> **文档定位**：本手册正式将 **M9 过场 CG 管线** 从易出现时序闪烁与风格崩坏的 AI 视频方案，升级为 **Google Flow × Nano Banana 3 哥特黑绘分格动态漫画（Dynamic Sequential Panel Comic）** 方案。文档涵盖 Nano Banana 3 在 Google Flow 中的核心特性调研、最契合本作的美术方案与排版规范、全部 16 张静态 PNG 交付清单（含 **P0 首批 4 张先行验证**策略）、**统一远景 `_far` + 人物设定三视图**一致性 SOP 与以剧情意境为核心的静态分格 Prompt，以及 Unity 端动态拼页与双语字幕接入路线。  
> **核心原则**：
> 1. 所有单格图片均以 **无框全出血（Full-Bleed Borderless）.png** 导出至 `unity/Assets/_Project/Art/ComicCG/`，严禁烘焙文字或漫画边框——边框、槽隙、逐格拍入动效、轻震屏、音效节拍与可实时切换的中/英双语字幕均由 Unity 端统一驱动。
> 2. **参考图极简统一原则**：背景参考全片仅使用三幕对应的 `_far.jpg` 全景远景图；人物参考全片仅使用两位主角的 `*_ref_turnaround.jpg` 设定三视图，确保人物比例、服饰与远景建筑透视高度统一。
> 3. **重剧情意境、轻战斗玩法动作**：分格画面紧贴主线剧情情绪与宿命感（采用克制、凝重、静态的电影定格画面），不硬凹“摔灯动作”“拉击锤火花”“血爪挥砍残影”等易画崩的游戏操作特写。

---

## 1. 方案转向原因与 Google Flow × Nano Banana 3 特性调研

### 1.1 为什么“动态分格漫画”完胜 AI 动漫视频 CG？
1. **彻底消除视频生成顽疾**：AI 视频在暗色调与高速动作下极易产生角色脸型漂移、手部多指、提灯结构融化与画风滑向低幼日系赛璐璐的问题；静态单格图像生成将全部模型精度集中在单帧构图与质感刻画上，可控度高出一个量级。
2. **高度契合独立黑魂/哥特暗黑商业标杆**：*Darkest Dungeon*（《暗黑地牢》）、*Max Payne*（《马克思佩恩》）与 *Blasphemous*（《渎神》）均已证明——**高对比度粗墨线插画 + 逐格拍入（Slam-In）+ 缓慢推拉缩放（Ken Burns）+ 精准音效/震屏/双语台词** 的分格漫画演出，质感远胜强行拉动的廉价动画短片。
3. **零平台硬解风险，文件轻量化**：macOS 与 Windows 双端无需依赖 H.264 视频硬解与分辨率适配，纹理内存与包体体积大幅收敛。

### 1.2 Google Flow 中的 Nano Banana 3 核心能力映射

| Nano Banana 3 核心特性 | 实测能力规格 | 在《血债》分格漫画管线中的关键用法 |
| :--- | :--- | :--- |
| **最多 14 张多图同时参考**<br>*(Multi-Image Consistency)* | 支持单次挂载最高 **14 张**参考图并在多轮编辑中锁定主体特征与画风 | 槽 1 固定挂载定稿封面 `cg_00_menu_cover.png` 锁死全局画风；人物槽统一挂载两位主角的三视图 `*_ref_turnaround.jpg`；环境槽统一挂载对应幕远景 `*_far.jpg`；同幕后续分格顺带挂载已成图的前一格，彻底防止人物“换脸/换帽/换衣”。 |
| **原生 1K/2K + 最高 8K 超分与 14 种画幅** | 原生 `1K` / `2K` 生成（可无损超分至 `8K`），原生支持 `16:9`、`4:3`、`1:1` 等 14 种比例 | 直接在 Flow 界面分别生成 **`16:9` 叙事横格** 与 **`4:3` 右侧主视觉大格**，避免后期裁剪裁掉帽檐或王冠。 |
| **精确 Hex 色值控色**<br>*(Hex Color Control)* | 支持在 Prompt 中直接识别与绑定 `#RRGGBB` 十六进制色码 | 全局锁死墨黑 `#0B0E14`、冷雨石蓝 `#2A394D`、骨白 `#E8DFCE`、提灯琥珀金 `#F2A93B` 与血债猩红 `#C81E32`，杜绝刺眼霓虹与动漫亮色污染。 |
| **3–6 层一键拆层 & RGBA 透明背景**<br>*(Layer Decomposition & Image Extract)* | 可将扁平图像自动拆解为背景/主体/前景等全画幅图层并自动补全遮挡背景，或直接抠出透明通道 Subject | 对主菜单封面 `cg_00_menu_cover.png`（可选）一键拆为远景暴雨古堡、侧背面半透明佛耶戈幽影、侧背面莫德凯实像 3 张透明 PNG，在 Unity 中做出 **2.5D 视差呼吸效果**。 |
| **设计简报式结构化提示词**<br>*(Design-Brief Prompting)* | 按结构化 brief 编写指令时构图服从度显著高于碎片关键词 | 所有 Prompt 均按 `[静态定格构图] + [固定角色特征词] + [远景环境透视] + [墨绘光影风格] + [Hex 色盘与禁令]` 编排。 |

> **说明**：虽然 Nano Banana 3 也支持在 Flow 中输出带可编辑 `<text>` 的分层 SVG，但本作需支持运行时一键切换简中/英文双语字幕（从 `LocalizationTableSO` 实时读取），因此 **全部漫画 PNG 必须严禁出现对话气泡、文字或拟声词**。

---

## 2. 推荐美术方案、Hex 色盘与 Unity 分格排版规范

### 2.1 核心美术定调：哥特钢笔墨绘厚涂漫画（Chiaroscuro Graphic Novel）
- **视觉参照标杆**：**Mike Mignola（《地狱男爵》硬朗切割纯黑块面）× *Darkest Dungeon*（凌厉硬笔排线与沧桑阴影）× *Blasphemous*（冷峻中世纪宗教肃杀感）**。
- **核心技法准则**：
  1. **60%–70% 大面积纯黑留影（Heavy Spotted Blacks / Chiaroscuro）**：强逆光、顶光与点光源（琥珀提灯 / 猩红血光）切割人物轮廓，既极度契合游戏暗黑氛围，又自然藏住冗余碎线，大幅降低返工率。
  2. **粗糙手绘钢笔墨线 + 纸本水墨刷痕（Hand-inked Nib Lines & Ink Wash）**：拒绝日系平滑矢量赛璐璐、拒绝 3D 光滑塑料感、拒绝厚涂油腻写实风。
  3. **唯一 6 色全局 Hex 锁盘**：

| 色彩职责 | Hex 色码 | 使用场景约束 |
| :--- | :---: | :--- |
| **墨黑重影（Heavy Ink Black）** | `#0B0E14` | 占比 60% 以上的结构性暗影、斗篷褶皱、铁栏与背景阴影块 |
| **雨夜冷石蓝（Slate Rain Blue）** | `#2A394D` | 古堡外墙湿石、月光雨丝、暴雨冷雾、圣银铠甲冷反光 |
| **羊皮纸骨白（Parchment Bone）** | `#E8DFCE` | 莫德凯冷峻受光边缘、伊苏尔德幻影残丝、王后银发簪与黎明高光 |
| **圣油提灯琥珀金（Lantern Amber）** | `#F2A93B` | 青铜提灯静燃圣火、旧堡远窗残烛、破晓微光 |
| **血债猩红（Blood Debt Crimson）** | `#C81E32` | 佛耶戈胸口裂痕与血雾幽影、王冠微光、回廊血月雾气 |
| **炼金磷火幽绿（Phosphor Emerald）** | `#2E9B78` | **仅限第三幕 `CG_03` 使用**：地窖毒雾、玻璃炼金瓶磷火 |

### 2.2 为什么坚持“单格独立出图 + Unity 动态拼页”？
- **像素算力不稀释**：在一张大图里硬塞 3 个分格，会导致每格人物脸只有 100 多像素、手部和道具必然崩坏；拆分成单格独立生成，每格都是 `2K` 级特写精度。
- **精准匹配现有 `CutsceneOverlay` 视口（`1766×820`）**：Unity 端将在幕间过场面板中内置统一的 **“非对称 3 格墨绘漫画页排版”**，自动套用手绘黑墨边框、深黑槽隙（Gutter）、未激活格轻微压暗（Dimming）、激活格缓慢推镜与拍入动效：

```text
+-----------------------------------------------------------------------+
|  [顶部标题栏：幕名]                                  [长按 Space 跳过]  |
+------------------------------------+----------------------------------+
|                                    |                                  |
|        Panel 1 (p1 · 16:9)         |                                  |
|     远景环境氛围定格 (0.0s)         |                                  |
|                                    |           Panel 3 (p3 · 4:3)     |
+------------------------------------+        右侧主视觉剧情定格 (4.8s)   |
|                                    |        (占视口右半 ~55% 面积)      |
|        Panel 2 (p2 · 16:9)         |                                  |
|     剧情意象 / 人物静立 (2.4s)      |                                  |
|                                    |                                  |
+------------------------------------+----------------------------------+
|  [底部双语字幕栏 SubtitleBar：随分格拍入进度实时切换中/英文台词]         |
+-----------------------------------------------------------------------+
```

### 2.3 出口资产技术硬规范
- **统一存放目录**：`/Users/wenhao/Workspace/ECE3200/Blood Debt/unity/Assets/_Project/Art/ComicCG/`
- **文件格式**：**无损 `.png`**（sRGB）。
- **推荐分辨率（Google Flow 选用 `2K` 档，也可导出 `1K`）**：
  - `16:9` 面板（`cg_00_menu_cover` 及各幕 `p1` / `p2`）：`2048×1152` 或 `1920×1080`
  - `4:3` 面板（各幕右侧主视觉 `p3`）：`2048×1536` 或 `1600×1200`
- **绝对禁止画面内元素**：**严禁白边、严禁自带漫画黑框/分割线、严禁任何中英文文字/拟声词（如 BOOM / 轰）/对话气泡/页码/水印**。

---

## 3. 全 16 张交付文件清单与 P0→P2 分批生产策略

建议按 **P0（4 张先行实机验证） $\rightarrow$ P1（6 张幕间转场） $\rightarrow$ P2（6 张双结局）** 三批交付。先产出 **P0 的 4 张静态 `.png`** 即可在 Unity 实机验收画风与拼页效果！

| 优先级 | `CutsceneId` | 精确输出文件名（放入 `Art/ComicCG/`） | Flow 画幅 | 排版位置与剧情定格职责 | 对齐双语字幕与节拍 |
| :---: | :--- | :--- | :---: | :--- | :--- |
| **P0** | `MenuLoop` | `cg_00_menu_cover.png` *(可选拆层 `cg_00_layer_bg/mid/fg.png`)* | `16:9` | 主菜单封面：**莫德凯（实像）＋半透明佛耶戈（幽影）双人侧背面望向远方古堡**（兼 **Master Style Ref**） | 纯氛围静景 / 2.5D 视差（回廊标题：`CG_00_TITLE`） |
| **P0** | `Opening` | `cg_01_p1.png` | `16:9` | 左上格：暴雨夜死锁的外城铁闸与荒凉雨道（隐喻当年见死不救） | `0.0s–2.4s` 氛围入场（雨声/沉重铁门回响 SFX） |
| **P0** | `Opening` | `cg_01_p2.png` | `16:9` | 左下格：暴雨外城墙下，莫德凯手提琥珀油灯静立凝视城门 | `2.4s–4.8s` 莫德凯：`INTRO_01` *「所有人，都得死。」* |
| **P0** | `Opening` | `cg_01_p3.png` | `4:3` | 右侧大格：提灯暖光下，半透明佛耶戈静静浮现于莫德凯肩后低语共生 | `4.8s–8.8s` 佛耶戈：`INTRO_02` *「多美妙的恨意……」* |
| **P1** | `Act2Fortress` | `cg_02_p1.png` | `16:9` | 左上格：血月高悬下的钟楼回廊远景（破败高窗与静垂红旗） | `0.0s–2.4s` 第二幕建筑空间建立 |
| **P1** | `Act2Fortress` | `cg_02_p2.png` | `16:9` | 左下格：空荡血染长廊尽头，白衣王后伊苏尔德苍白虚影＋石砖上的银发簪 | `2.4s–4.8s` 回响：`CG_02_LINE1` *“百年前的钟楼回廊仍在淌血……”* |
| **P1** | `Act2Fortress` | `cg_02_p3.png` | `4:3` | 右侧大格：钟楼阴影中手扶石柱静立凝望高塔的失心古王佛耶戈 | `4.8s–8.5s` 佛耶戈：`CG_02_LINE2` *「那就拆了他的钟楼……」* |
| **P1** | `Act3Crypt` | `cg_03_p1.png` | `16:9` | 左上格：螺旋玄武石阶通往幽绿磷火缭绕的地下炼金禁窖远景 | `0.0s–2.4s` 下潜禁窖空间建立 |
| **P1** | `Act3Crypt` | `cg_03_p2.png` | `16:9` | 左下格：断裂圣银长钉、挣断铁链与破开封印的古王石棺静物定格 | `2.4s–4.8s` 莫德凯：`CG_03_LINE1` *“螺旋石阶尽头是瓦莱里乌斯的圣银封棺……”* |
| **P1** | `Act3Crypt` | `cg_03_p3.png` | `4:3` | 右侧大格：绿雾走廊入口，莫德凯左灯右铳稳立凝视深处的静肃背侧面像 | `4.8s–8.5s` 誓言：`CG_03_LINE2` *「十步之内，圣银必穿胸膛。」* |
| **P2** | `EndingNormal` | `cg_04_p1.png` | `16:9` | 左上格：地窖残垣远景——断剑与碎裂圣银甲片静卧暗红血泊 | `0.0s–2.4s` 终战落幕余烬全景 |
| **P2** | `EndingNormal` | `cg_04_p2.png` | `16:9` | 左下格：石阶上低头独坐/半跪、注视猩红余烬提灯的疲惫莫德凯 | `2.4s–4.8s` 莫德凯：`CG_04_LINE1` *“瓦莱里乌斯与康拉德伏诛了……”* |
| **P2** | `EndingNormal` | `cg_04_p3.png` | `4:3` | 右侧大格：暴雨石门前，半透明佛耶戈静静笼罩在莫德凯身后的共生剪影 | `4.8s–8.8s` 佛耶戈：`CG_04_LINE2` *「别熄灯，莫德凯……」* |
| **P2** | `EndingTrue` | `cg_05_p1.png` | `16:9` | 左上格：黑云散开、第一缕冷金破晓光穿透古堡废墟穹顶 | `0.0s–2.4s` 破晓光柱切入 |
| **P2** | `EndingTrue` | `cg_05_p2.png` | `16:9` | 左下格：晨光中静默垂首化作金红微尘的佛耶戈，石台上唯留银发簪 | `2.4s–4.8s` 余晖：`CG_05_LINE1` *“卡斯坦因最后的冠冕化作微尘……”* |
| **P2** | `EndingTrue` | `cg_05_p3.png` | `4:3` | 右侧大格：提灯熄灭飘起细烟，莫德凯独自侧背面走向破晓雾霭（首尾呼应） | `4.8s–8.8s` 莫德凯：`CG_05_LINE2` *「债已清，安息吧，陛下。」* |

---

## 4. Google Flow × Nano Banana 3 防崩与一致性 SOP

### Step 0：参考图统一约束（全局仅用 5 张核心源图）
为了杜绝不同透视角度素材导致的画风跳变，**全套 16 张漫画严格只使用以下 5 张只读设定图**：
- **人物三视图（统一角色锚）**：
  1. `design/raw_assets/characters/mordecai/refs/mordecai_ref_turnaround.jpg`
  2. `design/raw_assets/characters/viego/refs/viego_ref_turnaround.jpg`
- **三幕远景图（统一场景与色调锚）**：
  3. `design/raw_assets/environments/t01_outer_wall/env_t01_outer_wall_far.jpg`（用于主菜单 `CG 00`、第一幕 `CG 01`、真结局 `CG 05`）
  4. `design/raw_assets/environments/t02_blood_fortress/env_t02_blood_fortress_far.jpg`（用于第二幕 `CG 02`）
  5. `design/raw_assets/environments/t03_alchemical_crypt/env_t03_alchemical_crypt_far.jpg`（用于第三幕 `CG 03`、常规结局 `CG 04`）

### Step 1：先定 `cg_00_menu_cover.png`（滚雪球风格锁死法）
1. 在 Google Flow 中切换模型为 **Nano Banana 3**，画幅选择 **`16:9`**，分辨率选 **`2K`**。
2. 用 `CG 00` 的参考图与 Prompt 生成 2–4 张候选，确认符合**“两人均为侧背面、莫德凯实体＋佛耶戈半透明、共同望向远方古堡”**且墨线最凌厉的那张定稿为 **`cg_00_menu_cover.png`**。
3. **关键锁风格规则**：生成后续 **`cg_01` ~ `cg_05` 全部 15 张分格**时，**永远把定稿的 `cg_00_menu_cover.png` 放进 Google Flow 参考槽 #1**。
4. **同幕链式锁定**：同一幕生成 `p2` 时顺带挂入 `p1`；生成 `p3` 时顺带挂入 `p1`/`p2`（轻松在 Nano Banana 3 的 14 槽上限内锁死人物服饰与环境一致）。

### Step 2：固定角色特征锚词（Trait-Locking Tokens，严格对齐 Vol. 01 设定）
- **莫德凯·阿什福德（`Mordecai`）**：`grim middle-aged witch-hunter wearing a wide-brimmed weathered dark leather buckled hat (not a top hat), forged dark iron gorget neckguard, rain-soaked worn dark brown leather long trench coat, carrying a tarnished bronze-iron oil lantern glowing #F2A93B amber in his left hand, heavy late-medieval black-powder steel flintlock pistol at his right side.`
- **佛耶戈·冯·卡斯坦因（`Viego`）**：`gaunt ancient vampire king wearing a jagged black-iron shattered crown, waist-length tangled silver-white hair, unarmored tattered bloodstained ivory linen robe, glowing #C81E32 crimson vertical scar down his chest, snapped silver shackles and chains hanging from both wrists.`

### Step 3：全局统一负向指令（可填入 Google Flow Negative / Avoid 栏）
```text
No text, no speech bubbles, no sound-effect lettering, no comic panel borders, no white margins, no split-screen grid, no watermark, no Victorian top hats, no steampunk brass goggles or clockwork gears, no modern tactical firearms, no bright saturated anime cel shading, no 3D plastic skin, no awkward exaggerated action freeze frames.
```

---

## 5. 全 6 幕 × 16 张分格逐条喂图清单、双语字幕与可复制 Prompt

> 下方全部参考路径均已核验存在于仓库 `design/raw_assets/` 下，可直接拖入 Google Flow 参考槽。

---

### 【P0 优先】CG 00 · 主菜单封面（`cg_00_menu_cover.png`）

- **交付文件**：`unity/Assets/_Project/Art/ComicCG/cg_00_menu_cover.png`（`16:9`，`2K`）
- **构图核心**：雨夜城垛高处，莫德凯（实体）与半透明佛耶戈（幽影）**均以侧背面（three-quarter rear / side-back view）共同面向远方暴雨中的卡斯坦因古堡**，静默对望长夜。
- **喂给 Google Flow 的参考图**：
  1. `design/raw_assets/environments/t01_outer_wall/env_t01_outer_wall_far.jpg`
  2. `design/raw_assets/characters/mordecai/refs/mordecai_ref_turnaround.jpg`
  3. `design/raw_assets/characters/viego/refs/viego_ref_turnaround.jpg`
- **可直接复制的 Google Flow Prompt**：
```text
Video game key art illustration and gothic graphic novel cover, 16:9 widescreen, full-bleed borderless edge-to-edge. Seen from a dramatic three-quarter rear angle (side-back view) on a rain-slick stone overlook at midnight, both figures stand calmly facing forward away from the camera toward the towering gothic spires of the distant castle from the environment reference under pouring #2A394D storm rain. On the foreground left, the solid hunter Mordecai from the character turnaround sheet stands in three-quarter rear-side profile facing the castle—wide-brimmed weathered dark leather buckled hat (not a top hat), iron gorget, dark brown leather trench coat wet with rain, calmly holding a tarnished bronze-iron oil lantern glowing warm #F2A93B amber beside him. Standing slightly behind and to the right of him, also facing toward the same distant castle in three-quarter rear-side view, is the tall semi-transparent ghostly phantom of Viego from his turnaround sheet—translucent spectral body through which the distant castle spires and falling rain faintly show, wearing a jagged black-iron shattered crown, long flowing silver-white hair, tattered ivory robe, and broken silver wrist chains, surrounded by faint drifting #C81E32 crimson mist. Quiet, solemn, monumental stillness. Art style: Mike Mignola meets Darkest Dungeon gothic graphic novel, coarse hand-inked nib linework, ink-wash textures, 65% heavy chiaroscuro shadows in #0B0E14, crisp #E8DFCE bone edge highlights, #F2A93B amber lantern light, #C81E32 muted crimson aura, zero text, zero comic frames or borders.
```
- **【进阶可选】2.5D 主菜单拆层导出**：生成满意 `cg_00_menu_cover.png` 后，在 Google Flow 点击 **Split into Layers（拆分层）**，可将远景暴雨古堡（`cg_00_layer_bg.png`）、侧背面半透明佛耶戈幽影（`cg_00_layer_mid.png`）、侧背面莫德凯实像（`cg_00_layer_fg.png`）导成 3 张透明通道 PNG，在 Unity 中叠加呼吸视差。

---

### 【P0 优先】CG 01 · 开场序幕 · 锁闸雨夜与血契（`cg_01_p1` / `p2` / `p3`）

- **双语字幕时间轴**（Unity 实时渲染，画面禁止加字）：
  - `0.0s – 2.4s`（`p1` 入场，无对话，暴雨与沉重铁门冷风 SFX）
  - `2.4s – 4.8s`（`p2` 拍入，`INTRO_01` 骨白字）：`「所有人，都得死。」` / *"Every last one of them dies tonight."*
  - `4.8s – 8.8s`（`p3` 拍入，`INTRO_02` 猩红字）：`「多美妙的恨意……带我走进那座回廊吧，猎人，我的王后伊苏尔德还等在血泊里。」` / *"What exquisite hatred... Carry me into those halls, hunter. My queen, Isolde, still waits in the blood."*

#### 1) `cg_01_p1.png`（左上格 `16:9` · 紧锁的旧堡外城铁闸）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `design/raw_assets/environments/t01_outer_wall/env_t01_outer_wall_far.jpg`
- **可直接复制的 Google Flow Prompt**：
```text
Single borderless gothic comic panel, 16:9 widescreen, matching the exact inked graphic novel art style of reference image 1. Calm, oppressive static architectural establishing shot based on the outer wall environment reference: beneath pouring midnight storm rain in cold #2A394D slate-blue darkness, the colossal rusted iron portcullis gate of the outer fortress stands coldly shut and locked from within. Muddy rain-soaked cobblestones outside lie empty save for abandoned fallen shields and a dim forgotten lantern half-submerged in rain puddles, evoking abandonment and betrayal. Heavy 65% #0B0E14 chiaroscuro ink shadows, crisp #E8DFCE wet-stone highlights, coarse nib pen hatching and ink-wash stillness, full-bleed no frame, no text.
```

#### 2) `cg_01_p2.png`（左下格 `16:9` · 雨夜城墙下静立的猎人）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `design/raw_assets/characters/mordecai/refs/mordecai_ref_turnaround.jpg` + `design/raw_assets/environments/t01_outer_wall/env_t01_outer_wall_far.jpg` + 已生成 `cg_01_p1.png`
- **可直接复制的 Google Flow Prompt**：
```text
Single borderless gothic comic panel, 16:9 widescreen, matching the exact inked graphic novel style and Mordecai turnaround design in the references. Quiet, ominous static medium shot beneath cold dripping stone castle walls: Mordecai stands completely still in three-quarter view in heavy rain—wide-brimmed weathered dark leather buckled hat casting deep shadow across his eyes, forged iron gorget, drenched dark brown trench coat—calmly holding his glowing #F2A93B amber bronze oil lantern at his side as rainwater pools with faint #C81E32 crimson reflections around his boots. Still, resolute posture with zero exaggerated action. Heavy #0B0E14 ink shadows, stark #E8DFCE bone edge lighting, #2A394D cold rain mist, Mike Mignola meets Darkest Dungeon ink-wash style, full-bleed no frame, no text, no speech bubbles.
```

#### 3) `cg_01_p3.png`（右侧主视觉大格 `4:3` · 提灯低语的宿敌共生）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `design/raw_assets/characters/mordecai/refs/mordecai_ref_turnaround.jpg` + `design/raw_assets/characters/viego/refs/viego_ref_turnaround.jpg` + `design/raw_assets/environments/t01_outer_wall/env_t01_outer_wall_far.jpg` + 已生成 `cg_01_p2.png`
- **可直接复制的 Google Flow Prompt**：
```text
Single borderless hero gothic comic panel, 4:3 aspect ratio, matching the exact inked graphic novel style and character turnaround designs of Mordecai and Viego. Chilling, still, poised dual-character narrative portrait: in the left-foreground half-shadow beneath dark wet arches, Mordecai stands calmly holding his steady #F2A93B amber bronze oil lantern near shoulder height, his grim scarred jaw lit faintly from below. Looming quietly right behind his shoulder like an inseparable cold phantom is the translucent form of Viego—jagged black-iron shattered crown, waist-length silver hair, torn bloodstained ivory robe, faint vertical #C81E32 crimson chest glow, and snapped silver wrist chains—leaning slightly toward Mordecai's ear with cold aristocratic menace. Heavy 65% #0B0E14 ink shadows, #E8DFCE rim lighting, subtle #C81E32 blood mist and #2A394D storm backdrop, composed painterly stillness, full-bleed no frame, no text, no speech bubbles.
```

---

### 【P1】CG 02 · 第二幕转场 · 血染钟楼回廊（`cg_02_p1` / `p2` / `p3`）

- **双语字幕时间轴**：
  - `0.0s – 2.4s`（`p1` 入场，空荡回廊钟声余韵 SFX）
  - `2.4s – 4.8s`（`p2` 拍入，`CG_02_LINE1` 鎏金字）：`“百年前的钟楼回廊仍在淌血……康拉德把她的名字刻成了禁令。”` / *"The belfry cloister still bleeds after a century... Konrad carved her name into a curse."*
  - `4.8s – 8.5s`（`p3` 拍入，`CG_02_LINE2` 猩红字）：`佛耶戈低笑：「那就拆了他的钟楼，一寸一寸找回来。」` / *Viego whispers: "Then tear down his towers, stone by bloodstained stone."*

#### 1) `cg_02_p1.png`（左上格 `16:9` · 血月照耀的钟楼回廊远景）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `design/raw_assets/environments/t02_blood_fortress/env_t02_blood_fortress_far.jpg`
- **可直接复制的 Google Flow Prompt**：
```text
Single borderless gothic comic panel, 16:9 widescreen, matching the exact inked graphic novel art style of reference image 1 and the blood fortress environment reference. Symmetrical, solemn wide architectural vista looking down a towering bloodstained gothic stone belfry cloister. Tall pointed lancet arches allow cold #2A394D moonlight and muted #C81E32 crimson mist to spill across motionless tattered royal banners, iron chandeliers, and distant dark stone bell towers. Deep 65% #0B0E14 heavy ink shadow framing, crisp #E8DFCE stone highlight edges, quiet atmospheric ink-wash comic aesthetic, full-bleed no frame, no text.
```

#### 2) `cg_02_p2.png`（左下格 `16:9` · 回廊尽头的王后残影与银发簪）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `design/raw_assets/environments/t02_blood_fortress/env_t02_blood_fortress_far.jpg` + 已生成 `cg_02_p1.png`
- **可直接复制的 Google Flow Prompt**：
```text
Single borderless gothic comic panel, 16:9 widescreen, matching the exact inked graphic novel style and cloister setting of the references. Poetic, still memory tableau down the quiet empty stone corridor: far in the center mist stands the delicate pale translucent silhouette of fallen Queen Isolde in torn white silk facing away like a fading memory in #E8DFCE mist, while in the quiet lower foreground a single slender silver hairpin rests motionless on dark rain-damp flagstones beside faint dried #C81E32 bloodstains. Deep #0B0E14 shadow arches framing the composition, moody #2A394D night air and faint distant #F2A93B candle warmth, solemn tragic stillness, full-bleed no borders, no speech bubbles, no text.
```

#### 3) `cg_02_p3.png`（右侧主视觉大格 `4:3` · 钟楼阴影中凝望的失心古王）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `design/raw_assets/characters/viego/refs/viego_ref_turnaround.jpg` + `design/raw_assets/environments/t02_blood_fortress/env_t02_blood_fortress_far.jpg` + 已生成 `cg_02_p2.png`
- **可直接复制的 Google Flow Prompt**：
```text
Single borderless hero gothic comic panel, 4:3 aspect ratio, matching the exact inked graphic novel style and Viego turnaround design in the references. Static, brooding narrative portrait rather than an action pose: standing completely still beside a towering gothic stone pillar in the shadowed fortress cloister, Viego gazes coldly toward the distant blood-lit bell towers in three-quarter view—jagged black-iron shattered crown, long silver hair falling over his shoulders, tattered bloodstained ivory robe, faint glowing #C81E32 crimson chest scar, one gaunt hand resting calmly on cold carved stone with snapped silver wrist chains hanging motionless. Heavy 65% #0B0E14 chiaroscuro blacks, crisp #E8DFCE bone linework, drifting #C81E32 embers in #2A394D shadow, Mike Mignola meets Darkest Dungeon stillness, full-bleed no borders, no text.
```

---

### 【P1】CG 03 · 第三幕转场 · 幽绿炼金禁窖（`cg_03_p1` / `p2` / `p3`）

- **双语字幕时间轴**：
  - `0.0s – 2.4s`（`p1` 入场，水滴与深窖回声 SFX）
  - `2.4s – 4.8s`（`p2` 拍入，`CG_03_LINE1` 骨白字）：`“螺旋石阶尽头是瓦莱里乌斯的圣银封棺——提灯也快饮饱了血。”` / *"At the bottom lies Valerius's silver seal—and the lantern thirsts for one last debt."*
  - `4.8s – 8.5s`（`p3` 拍入，`CG_03_LINE2` 鎏金字）：`莫德凯拉紧燧发击锤：「十步之内，圣银必穿胸膛。」` / *Mordecai cocks his flintlock: "Ten paces. Silver answers steel."*

#### 1) `cg_03_p1.png`（左上格 `16:9` · 螺旋石阶下沉炼金禁窖）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `design/raw_assets/environments/t03_alchemical_crypt/env_t03_alchemical_crypt_far.jpg`
- **可直接复制的 Google Flow Prompt**：
```text
Single borderless gothic comic panel, 16:9 widescreen, matching the exact inked graphic novel art style of reference image 1 and the alchemical crypt environment reference. Static high-angle architectural vista of slick spiral basalt stone steps descending deep into a vast subterranean alchemical vault. Motionless hanging iron cages, ancient copper distillation pipes, and damp mossy arches vanish into eerie #2E9B78 pale emerald phosphor haze balanced by 65% #0B0E14 heavy abyssal ink shadows, cold #2A394D stone dampness, and #E8DFCE crisp ink edge lines. Hand-inked dark fantasy graphic novel stillness, full-bleed no frame, no text.
```

#### 2) `cg_03_p2.png`（左下格 `16:9` · 圣银封棺的百年囚牢静物）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `design/raw_assets/environments/t03_alchemical_crypt/env_t03_alchemical_crypt_far.jpg` + 已生成 `cg_03_p1.png`
- **可直接复制的 Google Flow Prompt**：
```text
Single borderless gothic comic panel, 16:9 widescreen, matching the exact inked graphic novel style and crypt setting of the references. Eerie, quiet environmental still-life inside the shadowy lower crypt chamber: an ancient broken stone sarcophagus seal rests open on wet flagstones, surrounded by heavy snapped silver chains, bent silver ritual spikes, and dusty glass alchemical flasks glowing faintly #2E9B78 emerald in the gloom, with faint dried #C81E32 stains on the stone lid. Heavy #0B0E14 ink shadows, crisp #E8DFCE edge hatching, atmospheric narrative stillness, full-bleed no borders, no text.
```

#### 3) `cg_03_p3.png`（右侧主视觉大格 `4:3` · 绿雾入口静立凝视的猎人）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `design/raw_assets/characters/mordecai/refs/mordecai_ref_turnaround.jpg` + `design/raw_assets/environments/t03_alchemical_crypt/env_t03_alchemical_crypt_far.jpg` + 已生成 `cg_03_p2.png`
- **可直接复制的 Google Flow Prompt**：
```text
Single borderless hero gothic comic panel, 4:3 aspect ratio, matching the exact inked graphic novel style and Mordecai turnaround design in the references. Calm, poised static portrait at the shadowed archway overlooking the #2E9B78 emerald-misted subterranean crypt: Mordecai stands completely still in three-quarter side-rear view gazing steadily into the distant glowing hall—wide-brimmed dark leather buckled hat, iron gorget, worn dark brown coat—his left hand holding out the steady #F2A93B amber bronze lantern cutting cleanly through the green fog, while his heavy black-powder steel flintlock pistol rests calmly gripped downward in his right hand. Strong contrast of #F2A93B amber against #2E9B78 phosphor haze, 65% #0B0E14 chiaroscuro blacks, crisp #E8DFCE ink highlights, zero motion blur, full-bleed no borders, no text.
```

---

### 【P2】CG 04 · 常规结局（Oath 0–IV）· 残灯永夜（`cg_04_p1` / `p2` / `p3`）

- **双语字幕时间轴**：
  - `0.0s – 2.4s`（`p1` 入场，残垣寒风声 SFX）
  - `2.4s – 4.8s`（`p2` 拍入，`CG_04_LINE1` 骨白字）：`“瓦莱里乌斯与康拉德伏诛了，但玻璃灯罩里的眼神还未闭上……”` / *"Valerius and Konrad have fallen, yet the eyes behind the lantern glass refuse to close..."*
  - `4.8s – 8.8s`（`p3` 拍入，`CG_04_LINE2` 猩红字）：`「别熄灯，莫德凯。真正的长夜才刚刚开始。」` / *"Keep the flame lit, Mordecai. The longest night has only begun."*

#### 1) `cg_04_p1.png`（左上格 `16:9` · 寂静的终局残垣）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `design/raw_assets/environments/t03_alchemical_crypt/env_t03_alchemical_crypt_far.jpg`
- **可直接复制的 Google Flow Prompt**：
```text
Single borderless gothic comic panel, 16:9 widescreen, matching the exact inked graphic novel art style of reference image 1 and the crypt far environment reference. Somber, motionless post-battle wide vista across the ruined subterranean sanctuary: broken horned iron armor pieces, a snapped greatsword blade, and torn crimson Inquisition banners lie quiet amid fallen stone pillars and stillness of dark #C81E32 blood pools under cold #2A394D subterranean gloom. Deep 65% #0B0E14 heavy ink blocks, sharp #E8DFCE ink highlights, solemn Darkest Dungeon aftermath stillness, full-bleed no frame, no text.
```

#### 2) `cg_04_p2.png`（左下格 `16:9` · 孤灯未熄的倦怠猎人）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `design/raw_assets/characters/mordecai/refs/mordecai_ref_turnaround.jpg` + `design/raw_assets/environments/t03_alchemical_crypt/env_t03_alchemical_crypt_far.jpg` + 已生成 `cg_04_p1.png`
- **可直接复制的 Google Flow Prompt**：
```text
Single borderless gothic comic panel, 16:9 widescreen, matching the exact inked graphic novel style and Mordecai turnaround design in the references. Quiet, melancholic static medium shot: exhausted and battle-worn Mordecai (wide-brimmed buckled hat tilted low, dented iron gorget, torn dark brown leather coat) sits motionless on cracked stone steps amid the dark crypt ruins, resting his elbows heavily while gazing quietly at his battered bronze oil lantern sitting on the stone beside him—its dim #F2A93B amber flame glowing uneasily around an unnatural #C81E32 crimson core. Deep #0B0E14 chiaroscuro shadows, cold #2A394D stone mist, crisp #E8DFCE ink edge work, full-bleed no frame, no text.
```

#### 3) `cg_04_p3.png`（右侧主视觉大格 `4:3` · 永夜相伴的宿敌背影）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `design/raw_assets/characters/mordecai/refs/mordecai_ref_turnaround.jpg` + `design/raw_assets/characters/viego/refs/viego_ref_turnaround.jpg` + `design/raw_assets/environments/t03_alchemical_crypt/env_t03_alchemical_crypt_far.jpg` + 已生成 `cg_04_p2.png`
- **可直接复制的 Google Flow Prompt**：
```text
Single borderless hero gothic comic panel, 4:3 aspect ratio, matching the exact inked graphic novel style and turnaround character designs of Mordecai and Viego. Haunting, still tragic finale composition echoing the cover symmetry: seen from a three-quarter rear-side view beneath the ruined crypt exit arches opening into endless cold #2A394D night rain, Mordecai stands motionless holding the glowing crimson-tainted #F2A93B bronze lantern. Standing calmly directly behind and slightly enveloping Mordecai's shoulders like an inescapable ghost is the tall semi-transparent silhouette of Viego—jagged black-iron shattered crown, long silver hair, tattered ivory cloak, broken silver wrist chains—blending silently into #C81E32 crimson mist and dark night sky. Heavy 65% #0B0E14 ink shadows, #E8DFCE rain highlights, quiet tragic inevitability, full-bleed no borders, no text.
```

---

### 【P2】CG 05 · 真结局（Blood Oath V）· 血债终偿（`cg_05_p1` / `p2` / `p3`）

- **双语字幕时间轴**：
  - `0.0s – 2.4s`（`p1` 入场，风暴散去、破晓微风 SFX）
  - `2.4s – 4.8s`（`p2` 拍入，`CG_05_LINE1` 鎏金字）：`“卡斯坦因最后的冠冕化作微尘，她的发簪不再冰冷。”` / *"Carstein's last crown turns to ash; her silver hairpin grows warm once more."*
  - `4.8s – 8.8s`（`p3` 拍入，`CG_05_LINE2` 骨白字）：`莫德凯吹灭提灯，独自走向久违的黎明：「债已清，安息吧，陛下。」` / *Mordecai exhales the flame and steps into dawn: "The debt is paid. Rest now, my King."*

#### 1) `cg_05_p1.png`（左上格 `16:9` · 血云散尽、冷金破晓刺破穹顶）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `design/raw_assets/environments/t01_outer_wall/env_t01_outer_wall_far.jpg`
- **可直接复制的 Google Flow Prompt**：
```text
Single borderless gothic comic panel, 16:9 widescreen, matching the exact inked graphic novel art style of reference image 1 and the outer castle far environment reference. Serene, poetic architectural wide shot as midnight storm clouds finally break apart above the ruined outer battlements of the gothic castle: a quiet diagonal shaft of pale golden #F2A93B early dawn sunlight pierces cleanly through broken stone arches onto wet stone steps, pushing back the receding #2A394D night sky and #0B0E14 foreground pillars, gentle dust motes glowing in #E8DFCE morning air. Coarse hand-inked nib linework with peaceful chiaroscuro stillness, full-bleed no frame, no text.
```

#### 2) `cg_05_p2.png`（左下格 `16:9` · 化作微尘的冠冕与素雅银发簪）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `design/raw_assets/characters/viego/refs/viego_ref_turnaround.jpg` + `design/raw_assets/environments/t01_outer_wall/env_t01_outer_wall_far.jpg` + 已生成 `cg_05_p1.png`
- **可直接复制的 Google Flow Prompt**：
```text
Single borderless gothic comic panel, 16:9 widescreen, matching the exact inked graphic novel style and Viego turnaround design in the references. Quiet, bittersweet narrative tableau inside the pale golden #F2A93B dawn beam: the translucent phantom of Viego stands peacefully with head slightly bowed, hands calmly lowered at his sides as his tattered ivory form and jagged black-iron crown dissolve gently upward into weightless #E8DFCE pale gold ash and faded rose-crimson #C81E32 embers—leaving one delicate unblemished #E8DFCE silver hairpin resting quietly on clean rain-washed stone beside soft #0B0E14 shadow edges. Still, poetic graphic novel illustration, full-bleed no borders, no text.
```

#### 3) `cg_05_p3.png`（右侧主视觉大格 `4:3` · 熄灯独步黎明 · 首尾呼应背影）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `design/raw_assets/characters/mordecai/refs/mordecai_ref_turnaround.jpg` + `design/raw_assets/environments/t01_outer_wall/env_t01_outer_wall_far.jpg` + 已生成 `cg_05_p1.png` + 已生成 `cg_05_p2.png`
- **可直接复制的 Google Flow Prompt**：
```text
Single borderless hero gothic comic panel, 4:3 aspect ratio, matching the exact inked graphic novel style and Mordecai turnaround design, directly mirroring the rear-view composition of reference image 1. Bittersweet poetic finale composition: framed by the tall dark #0B0E14 silhouette of an open ruined stone castle archway leading out into pale #E8DFCE morning mist and soft #F2A93B dawn horizon, the lone weary hunter Mordecai stands in three-quarter rear-side view walking calmly away from the dark ruins toward the dawn—wide-brimmed weathered buckled hat, worn dark brown coat, iron gorget—holding his unlit bronze-iron lantern quietly at his side with a single thin curl of white smoke rising from the extinguished glass hatch. Complete solitude, zero crimson mist, zero ghostly figure beside him—only peace and morning light. Iconic Darkest Dungeon / Mignola hand-inked finale, full-bleed no frame, no text.
```

---

## 6. 交付与 Unity 端自动升级接入步骤

1. **分批生成与投放**：
   - 先用第 5 节 Prompt 在 Google Flow × Nano Banana 3 生成 **P0 首批 4 张（`cg_00_menu_cover.png` + `cg_01_p1..p3.png`）**；
   - 按精确文件名放入：
     `/Users/wenhao/Workspace/ECE3200/Blood Debt/unity/Assets/_Project/Art/ComicCG/`
2. **对话通知我验货接入**：告诉我“**P0 漫画图已放入**”（或全部 16 张已就位）。我将立即为你完成以下 Unity 端无缝升级：
   - 扩展 `CutsceneScriptSO` 增加 `ComicPanelEntry[] comicPanels`（3 格静态 Sprite、登场时间、轻震屏与音效 cue），保留旧版 Ken Burns 与 `VideoClip` 向下兼容；
   - 升级 `CutscenePlayerController` 为 **3 格非对称墨绘动态漫画播放器**（统一暗黑墨边框 + 深黑 Gutter + 逐格拍入、旧格压暗聚焦、激活格轻微推镜、点击/`Space` 快进下一格及长按跳过 + 实时双语字幕）；
   - 升级 `MenuBackdropVideoController` 原生显示 `cg_00_menu_cover.png`（若你同时导出了 `cg_00_layer_bg/mid/fg.png` 则自动切换 2.5D 视差呼吸模式）；
   - 跑通全套 EditMode / PlayMode 测试与 macOS / Windows 商业双端构建！
