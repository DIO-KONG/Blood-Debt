# 《血债》（*Blood Debt*）第 07 卷：Google Flow × Nano Banana 3 哥特分格漫画演出方案与提示词手册

> **文档定位**：本手册正式将 **M9 过场 CG 管线** 从易出现时序闪烁与风格崩坏的 AI 视频方案，升级为 **Google Flow × Nano Banana 3 哥特黑绘分格动态漫画（Dynamic Sequential Panel Comic）** 方案。文档涵盖 Nano Banana 3 在 Google Flow 中的核心特性调研、最契合本作的美术方案与排版规范、全部 16 张静态 PNG 交付清单（含 **P0 首批 4 张先行验证**策略）、防崩一致性 SOP 与逐格可复制 Prompt，以及 Unity 端动态拼页与双语字幕接入路线。  
> **核心原则**：所有单格图片均以 **无框全出血（Full-Bleed Borderless）.png** 导出至 `unity/Assets/_Project/Art/ComicCG/`，严禁烘焙文字或漫画边框——边框、槽隙、逐格拍入动效、轻震屏、音效节拍与可实时切换的中/英双语字幕均由 Unity 端统一驱动。

---

## 1. 方案转向原因与 Google Flow × Nano Banana 3 特性调研

### 1.1 为什么“动态分格漫画”完胜 AI 动漫视频 CG？
1. **彻底消除视频生成顽疾**：AI 视频在暗色调与高速动作下极易产生角色脸型漂移、手部多指、提灯结构融化与画风滑向低幼日系赛璐璐的问题；静态单格图像生成将全部模型精度集中在单帧构图与质感刻画上，可控度高出一个量级。
2. **高度契合独立黑魂/哥特暗黑商业标杆**：*Darkest Dungeon*（《暗黑地牢》）、*Max Payne*（《马克思佩恩》）与 *Blasphemous*（《渎神》）均已证明——**高对比度粗墨线插画 + 逐格拍入（Slam-In）+ 缓慢推拉缩放（Ken Burns）+ 精准音效/震屏/双语台词** 的分格漫画演出，质感远胜强行拉动的廉价动画短片。
3. **零平台硬解风险，文件轻量化**：macOS 与 Windows 双端无需依赖 H.264 视频硬解与分辨率适配，纹理内存与包体体积大幅收敛。

### 1.2 Google Flow 中的 Nano Banana 3 核心能力映射

| Nano Banana 3 核心特性 | 实测能力规格 | 在《血债》分格漫画管线中的关键用法 |
| :--- | :--- | :--- |
| **最多 14 张多图同时参考**<br>*(Multi-Image Consistency)* | 支持单次挂载最高 **14 张**参考图并在多轮编辑中锁定主体特征与画风 | 槽 1 固定挂载定稿封面 `cg_00_menu_cover.png` 锁死全局画风；槽 2–5 挂载角色三视图/锚点；同幕后续分格顺带挂载已成图的前一格，彻底防止人物“换脸/换帽/换盔甲”。 |
| **原生 1K/2K + 最高 8K 超分与 14 种画幅** | 原生 `1K` / `2K` 生成（可无损超分至 `8K`），原生支持 `16:9`、`4:3`、`1:1` 等 14 种比例 | 直接在 Flow 界面分别生成 **`16:9` 叙事横格** 与 **`4:3` 右侧主视觉大格**，避免后期裁剪裁掉帽檐或王冠。 |
| **精确 Hex 色值控色**<br>*(Hex Color Control)* | 支持在 Prompt 中直接识别与绑定 `#RRGGBB` 十六进制色码 | 全局锁死墨黑 `#0B0E14`、冷雨石蓝 `#2A394D`、骨白 `#E8DFCE`、提灯琥珀金 `#F2A93B` 与血债猩红 `#C81E32`，杜绝刺眼霓虹与动漫亮色污染。 |
| **3–6 层一键拆层 & RGBA 透明背景**<br>*(Layer Decomposition & Image Extract)* | 可将扁平图像自动拆解为背景/主体/前景等全画幅图层并自动补全遮挡背景，或直接抠出透明通道 Subject | 对主菜单封面 `cg_00_menu_cover.png`（可选）一键拆为远景雨夜、莫德凯主体、前景血雾幽影 3 张透明 PNG，在 Unity 中做出 **2.5D 视差呼吸效果**。 |
| **设计简报式结构化提示词**<br>*(Design-Brief Prompting)* | 按结构化 brief 编写指令时构图服从度显著高于碎片关键词 | 所有 Prompt 均按 `[用途与镜头] + [固定角色特征词] + [构图与暗部留白] + [墨绘光影风格] + [Hex 色盘与禁令]` 编排。 |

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
| **羊皮纸骨白（Parchment Bone）** | `#E8DFCE` | 莫德凯冷峻侧脸受光面、伊苏尔德幻影残丝、高光边缘线 |
| **圣油提灯琥珀金（Lantern Amber）** | `#F2A93B` | 青铜提灯圣火、燧发火铳击锤火星、铁闸碰撞火花、破晓微光 |
| **血债猩红（Blood Debt Crimson）** | `#C81E32` | 佛耶戈胸口裂痕与血爪、血雾幽影、王冠血光、猩红挂毯 |
| **炼金磷火幽绿（Phosphor Emerald）** | `#2E9B78` | **仅限第三幕 `CG_03` 使用**：地窖毒雾、玻璃炼金瓶磷火 |

### 2.2 为什么坚持“单格独立出图 + Unity 动态拼页”？
- **像素算力不稀释**：在一张大图里硬塞 3 个分格，会导致每格人物脸只有 100 多像素、手部和道具必然崩坏；拆分成单格独立生成，每格都是 `2K` 级特写精度。
- **精准匹配现有 `CutsceneOverlay` 视口（`1766×820`）**：Unity 端将在幕间过场面板中内置统一的 **“非对称 3 格墨绘漫画页排版”**，自动套用手绘黑墨边框、深黑槽隙（Gutter）、未激活格轻微压暗（Dimming）、激活格缓慢推镜与冲击拍入动效：

```text
+-----------------------------------------------------------------------+
|  [顶部标题栏：幕名]                                  [长按 Space 跳过]  |
+------------------------------------+----------------------------------+
|                                    |                                  |
|        Panel 1 (p1 · 16:9)         |                                  |
|     环境建立 / 局势压迫 (0.0s)      |                                  |
|                                    |           Panel 3 (p3 · 4:3)     |
+------------------------------------+        右侧主视觉高潮大格 (4.8s)   |
|                                    |        (占视口右半 ~55% 面积)      |
|        Panel 2 (p2 · 16:9)         |                                  |
|     近景冲突 / 动作转折 (2.4s)      |                                  |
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

为避免一次性盲目出图，建议按 **P0（4 张先行实机验证） $\rightarrow$ P1（6 张幕间转场） $\rightarrow$ P2（6 张双结局）** 三批交付。你只需要先把 **P0 的 4 张 PNG** 放入目录，我就能在 Unity 里跑通主菜单封面与开场 3 格动态漫画，实机确认画风完美无误后再补齐 P1 / P2！

| 优先级 | `CutsceneId` | 精确输出文件名（放入 `Art/ComicCG/`） | Flow 画幅 | 排版位置与镜头职责 | 对齐双语字幕与节拍 |
| :---: | :--- | :--- | :---: | :--- | :--- |
| **P0** | `MenuLoop` | `cg_00_menu_cover.png` *(可选拆层 `cg_00_layer_bg/mid/fg.png`)* | `16:9` | 主菜单全屏封面（兼全片 **Master Style Ref**） | 纯氛围静景/2.5D 视差（回廊标题：`CG_00_TITLE`） |
| **P0** | `Opening` | `cg_01_p1.png` | `16:9` | 左上格：暴雨外城重型铁闸轰然落下 | `0.0s–2.4s` 环境入场（雨声/重闸砸地 SFX） |
| **P0** | `Opening` | `cg_01_p2.png` | `16:9` | 左下格：莫德凯碎瓶点燃青铜提灯 | `2.4s–4.8s` 莫德凯：`INTRO_01` *「所有人，都得死。」* |
| **P0** | `Opening` | `cg_01_p3.png` | `4:3` | 右侧大格：琥珀灯火倒映佛耶戈双眸＋拔枪特写 | `4.8s–8.8s` 佛耶戈：`INTRO_02` *「多美妙的恨意……」* |
| **P1** | `Act2Fortress` | `cg_02_p1.png` | `16:9` | 左上格：碎裂铁门后血月照耀的钟楼回廊 | `0.0s–2.4s` 进入要塞全景建立 |
| **P1** | `Act2Fortress` | `cg_02_p2.png` | `16:9` | 左下格：白衣王后伊苏尔德跌倒于石阶的苍白幻影 | `2.4s–4.8s` 回响：`CG_02_LINE1` *“百年前的钟楼回廊仍在淌血……”* |
| **P1** | `Act2Fortress` | `cg_02_p3.png` | `4:3` | 右侧大格：佛耶戈猩红血爪撕碎白衣残影 | `4.8s–8.5s` 佛耶戈：`CG_02_LINE2` *「那就拆了他的钟楼……」* |
| **P1** | `Act3Crypt` | `cg_03_p1.png` | `16:9` | 左上格：俯瞰幽绿磷火缭绕的螺旋石阶禁窖 | `0.0s–2.4s` 下潜建立镜头 |
| **P1** | `Act3Crypt` | `cg_03_p2.png` | `16:9` | 左下格：扯断的圣银长钉与旧王石棺封印特写 | `2.4s–4.8s` 莫德凯：`CG_03_LINE1` *“螺旋石阶尽头是瓦莱里乌斯的圣银封棺……”* |
| **P1** | `Act3Crypt` | `cg_03_p3.png` | `4:3` | 右侧大格：绿雾中莫德凯举起燧发火铳扣响击锤 | `4.8s–8.5s` 誓言：`CG_03_LINE2` *「十步之内，圣银必穿胸膛。」* |
| **P2** | `EndingNormal` | `cg_04_p1.png` | `16:9` | 左上格：断剑与圣银甲片散落的残破地窖祭坛 | `0.0s–2.4s` 战后余烬全景 |
| **P2** | `EndingNormal` | `cg_04_p2.png` | `16:9` | 左下格：浑身染血单膝跪地举起微颤提灯的莫德凯 | `2.4s–4.8s` 莫德凯：`CG_04_LINE1` *“瓦莱里乌斯与康拉德伏诛了……”* |
| **P2** | `EndingNormal` | `cg_04_p3.png` | `4:3` | 右侧大格：灯罩内猩红漩涡反卷、佛耶戈黑红披风重新缠身 | `4.8s–8.8s` 佛耶戈：`CG_04_LINE2` *「别熄灯，莫德凯……」* |
| **P2** | `EndingTrue` | `cg_05_p1.png` | `16:9` | 左上格：血云散开，第一缕冷金破晓光刺破崩坏穹顶 | `0.0s–2.4s` 黎明破云切入 |
| **P2** | `EndingTrue` | `cg_05_p2.png` | `16:9` | 左下格：黑铁王冠碎成光尘消散，石台静留一枚银发簪 | `2.4s–4.8s` 余晖：`CG_05_LINE1` *“卡斯坦因最后的冠冕化作微尘……”* |
| **P2** | `EndingTrue` | `cg_05_p3.png` | `4:3` | 右侧大格：莫德凯首次吹灭提灯白烟袅袅，独步走向破晓石门 | `4.8s–8.8s` 莫德凯：`CG_05_LINE2` *「债已清，安息吧，陛下。」* |

---

## 4. Google Flow × Nano Banana 3 防崩与一致性 SOP

### Step 0：先定 `cg_00_menu_cover.png`（滚雪球风格锁死法）
1. 在 Google Flow 中切换模型为 **Nano Banana 3**，画幅选择 **`16:9`**，分辨率选 **`2K`**。
2. 用第 5 节 `CG 00` 的参考原画与 Prompt 生成 2–4 张候选，挑出墨线最凌厉、光影最接近 *Darkest Dungeon / Mike Mignola* 的那张定稿为 **`cg_00_menu_cover.png`**。
3. **关键锁风格规则**：生成后续 **`cg_01` ~ `cg_05` 全部 15 张分格**时，**永远把已定稿的 `cg_00_menu_cover.png` 放进 Google Flow 参考图槽 #1**，并在描述中保持固定前缀与参考绑定。
4. **同幕链式锁定**：同一幕生成 `p2` 时顺带挂入 `p1`；生成 `p3` 时顺带挂入 `p1` 和 `p2`（轻松在 Nano Banana 3 的 14 槽上限内实现服装与光影零跳戏）。

### Step 1：固定角色特征锚词（Trait-Locking Tokens，严格对齐 Vol. 01 设定）
当某格分镜出现以下主角时，Prompt 已为你嵌入与原画严格一致的文字锁词，请勿删改关键服饰细节：
- **莫德凯·阿什福德（`Mordecai`）**：`grim middle-aged witch-hunter in a wide-brimmed weathered dark leather buckled hat (not a top hat), forged dark iron gorget neckguard, rain-soaked worn dark brown leather trench coat, tarnished bronze-iron oil lantern glowing #F2A93B amber held in left hand, heavy late-medieval black-powder steel flintlock pistol in right hand, shadowed scarred jaw.`
- **佛耶戈·冯·卡斯坦因（`Viego`）**：`gaunt ancient vampire king wearing a jagged black-iron shattered crown, waist-length tangled silver-white hair, unarmored tattered bloodstained ivory linen robe, vertical glowing #C81E32 crimson wound split down his chest, snapped silver shackles and chains hanging from both wrists, elongated bloodstained spectral claws.`

### Step 2：全局统一负向指令（可填入 Google Flow Negative / Avoid 栏）
```text
No text, no speech bubbles, no sound-effect lettering, no comic panel borders, no white margins, no split-screen grid, no watermark, no Victorian top hats, no steampunk brass goggles or clockwork gears, no modern tactical firearms, no bright saturated anime cel shading, no clean 3D CGI plastic skin.
```

---

## 5. 全 6 幕 × 16 张分格逐条喂图清单、双语字幕与可复制 Prompt

> 所有列出的只读原画路径均已核验存在于仓库 `design/raw_assets/` 下，可直接拖入 Google Flow 参考槽。

---

### 【P0 优先】CG 00 · 主菜单动态封面（`cg_00_menu_cover.png`）

- **交付文件**：`unity/Assets/_Project/Art/ComicCG/cg_00_menu_cover.png`（`16:9`，`2K`）
- **喂给 Google Flow 的参考图**：
  1. `design/raw_assets/environments/t01_outer_wall/env_t01_outer_wall_far.jpg`
  2. `design/raw_assets/characters/mordecai/refs/mordecai_ref_side_profile.jpg`
  3. `design/raw_assets/characters/viego/refs/viego_ref_side_profile.jpg`
- **可直接复制的 Google Flow Prompt**：
```text
Video game key art illustration and gothic graphic novel cover composition, 16:9 widescreen, full-bleed borderless edge-to-edge. On the wet stone battlement of a storm-lashed late-medieval castle at midnight, the hunter Mordecai from the character reference stands in three-quarter rear-profile view on the left third: wide-brimmed weathered dark leather buckled hat (not a top hat), forged iron gorget, rain-soaked dark brown trench coat billowing in fierce wind, holding up a bronze-iron oil lantern glowing sharp #F2A93B amber that illuminates wet stonework. Looming behind him across the right sky of #2A394D slate-blue storm clouds and distant gothic spires is the translucent towering spectral silhouette of Viego in tattered ivory robe, jagged black-iron shattered crown, silver-white hair whipping in mist, and glowing #C81E32 crimson chest scar dissolving into blood mist. Art style: Mike Mignola meets Darkest Dungeon gothic graphic novel, coarse hand-inked nib linework, ink-wash textures, 65% heavy chiaroscuro ink shadows in #0B0E14, crisp #E8DFCE bone highlights, #F2A93B lantern amber, #C81E32 crimson mist accents, zero text, zero comic frames or borders.
```
- **【进阶可选】2.5D 主菜单拆层导出方法**：生成满意 `cg_00_menu_cover.png` 后，直接在 Google Flow 点击 **Split into Layers（拆分层）** 或 **Image Extract**，将其拆成 3 张透明 PNG 并按以下名字保存即可自动激活 Unity 视差呼吸：
  - `cg_00_layer_bg.png`（远景暴雨古堡塔影）
  - `cg_00_layer_mid.png`（后景半透明佛耶戈血雾幽影）
  - `cg_00_layer_fg.png`（前景莫德凯提灯主体，带透明底 Alpha）

---

### 【P0 优先】CG 01 · 开场序幕 · 圣银封血瓶（`cg_01_p1` / `p2` / `p3`）

- **双语字幕时间轴**（Unity 实时渲染，画面禁止加字）：
  - `0.0s – 2.4s`（`p1` 入场，无对话，暴雨砸闸 SFX）
  - `2.4s – 4.8s`（`p2` 拍入，`INTRO_01` 骨白字）：`「所有人，都得死。」` / *"Every last one of them dies tonight."*
  - `4.8s – 8.8s`（`p3` 爆发拍入，`INTRO_02` 猩红字）：`「多美妙的恨意……带我走进那座回廊吧，猎人，我的王后伊苏尔德还等在血泊里。」` / *"What exquisite hatred... Carry me into those halls, hunter. My queen, Isolde, still waits in the blood."*

#### 1) `cg_01_p1.png`（左上格 `16:9` · 暴雨铁闸落下）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `design/raw_assets/environments/t01_outer_wall/env_t01_outer_wall_bg_wall.jpg`
- **可直接复制的 Google Flow Prompt**：
```text
Single borderless gothic comic panel, 16:9 widescreen, matching the exact inked graphic novel art style of reference image 1. Low-angle cinematic establishing shot of a flooded medieval castle outer archway during a torrential night storm: a colossal rusted iron portcullis slams heavily down onto wet cobblestones, throwing jagged #F2A93B sparks and splashing mud tinged with #C81E32 rainwater. Heavy diagonal rain streaks under cold #2A394D slate-blue lightning flash, deep oppressive castle darkness framed by 65% #0B0E14 heavy ink shadows, stark #E8DFCE stone edge highlights, coarse hand-inked nib pen lines and dry-brush ink wash, full-bleed no comic border, no text, no speech bubbles.
```

#### 2) `cg_01_p2.png`（左下格 `16:9` · 碎瓶燃灯）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `design/raw_assets/characters/mordecai/anchors/mordecai_anchor_lantern_slam.jpg` + `design/raw_assets/characters/mordecai/refs/mordecai_ref_side_profile.jpg` + 已生成 `cg_01_p1.png`
- **可直接复制的 Google Flow Prompt**：
```text
Single borderless gothic comic panel, 16:9 widescreen, matching the exact inked graphic novel style and character appearance of the references. Dramatic medium-close shot beneath dripping stone arches: the grim hunter Mordecai (wide-brimmed dark leather buckled hat shadowing his eyes, forged iron gorget, wet dark brown coat) smashes a small silver-sealed glass blood vial directly against the bronze-iron cage of his oil lantern, erupting into a fierce #F2A93B amber flame mingled with flying crimson #C81E32 droplets and shattered glass shards. Harsh chiaroscuro #0B0E14 ink shadows carve across his stoic jaw and scarred knuckles in #E8DFCE bone highlights, #2A394D cold rain behind, coarse ink-wash graphic novel rendering, full-bleed no frame, no text, no SFX words.
```

#### 3) `cg_01_p3.png`（右侧主视觉大格 `4:3` · 灯火倒影与拔铳）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `design/raw_assets/characters/mordecai/anchors/mordecai_anchor_shoot_recoil.jpg` + `design/raw_assets/characters/viego/anchors/viego_anchor_blood_dash.jpg` + 已生成 `cg_01_p2.png`
- **可直接复制的 Google Flow Prompt**：
```text
Single borderless hero gothic comic panel, 4:3 aspect ratio, matching the exact inked graphic novel style and character designs of the references. Intense split-focus foreground close-up: in the lower right foreground, Mordecai holds up the blazing #F2A93B bronze-iron lantern and cocks a heavy medieval black-powder steel flintlock pistol in his right hand. Reflected clearly inside the cracked glowing lantern glass—and looming as an ominous crimson mist phantom right behind his shoulder—is the grinning gaunt face of Viego with jagged black-iron shattered crown, tangled silver hair, snapped silver wrist chains, and burning #C81E32 crimson eyes and chest scar. High-contrast #0B0E14 heavy ink blocks, #E8DFCE crisp rim lighting, swirling #C81E32 embers and #2A394D storm rain, Mike Mignola meets Darkest Dungeon ink-wash style, full-bleed no frame, no text, no speech bubbles.
```

---

### 【P1】CG 02 · 第二幕转场 · 血染钟楼回廊（`cg_02_p1` / `p2` / `p3`）

- **双语字幕时间轴**：
  - `0.0s – 2.4s`（`p1` 入场，回廊建立，钟声余韵 SFX）
  - `2.4s – 4.8s`（`p2` 拍入，`CG_02_LINE1` 鎏金字）：`“百年前的钟楼回廊仍在淌血……康拉德把她的名字刻成了禁令。”` / *"The belfry cloister still bleeds after a century... Konrad carved her name into a curse."*
  - `4.8s – 8.5s`（`p3` 爆发拍入，`CG_02_LINE2` 猩红字）：`佛耶戈低笑：「那就拆了他的钟楼，一寸一寸找回来。」` / *Viego whispers: "Then tear down his towers, stone by bloodstained stone."*

#### 1) `cg_02_p1.png`（左上格 `16:9` · 破门踏入血色回廊）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `design/raw_assets/environments/t02_blood_fortress/env_t02_blood_fortress_far.jpg` + `design/raw_assets/environments/t02_blood_fortress/env_t02_blood_fortress_mid.jpg` + `design/raw_assets/props/prop_wooden_door_cracked.jpg`
- **可直接复制的 Google Flow Prompt**：
```text
Single borderless gothic comic panel, 16:9 widescreen, matching the exact inked graphic novel art style of reference image 1. Wide gothic perspective looking past splintered iron-bound fortress doors into a cavernous bloodstained belfry cloister. Towering lancet arched windows pour cold #2A394D moonlight tainted with #C81E32 crimson fog across tattered royal banners and rusted swinging bell chains. Deep 65% #0B0E14 chiaroscuro shadows, sharp #E8DFCE ink highlights along cracked stone ribs and distant iron braziers, coarse nib linework and ink-wash graphic novel aesthetic, full-bleed no frame, no text.
```

#### 2) `cg_02_p2.png`（左下格 `16:9` · 伊苏尔德惨死回廊幻象）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `design/raw_assets/environments/t02_blood_fortress/env_t02_blood_fortress_bg_wall.jpg` + 已生成 `cg_02_p1.png`
- **可直接复制的 Google Flow Prompt**：
```text
Single borderless gothic comic panel, 16:9 widescreen, matching the exact inked graphic novel style of reference image 1. Haunting memory mirage flickering in cold #E8DFCE pale mist along the bloodstained gothic stone corridor: the fragile translucent silhouette of a fallen queen in torn pale ivory silk kneeling against a pillar, a delicate silver hairpin slipping from her loose hair onto blood-soaked flagstones splashed in #C81E32 crimson. Framing shadows in heavy #0B0E14 ink, moody #2A394D cold haze and faint #F2A93B distant candle halo, solemn tragic chiaroscuro ink-wash illustration, full-bleed no borders, no speech bubbles, no text.
```

#### 3) `cg_02_p3.png`（右侧主视觉大格 `4:3` · 血爪撕裂幻象）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `design/raw_assets/characters/viego/refs/viego_ref_turnaround.jpg` + `design/raw_assets/characters/viego/refs/viego_ref_side_profile.jpg` + 已生成 `cg_02_p2.png`
- **可直接复制的 Google Flow Prompt**：
```text
Single borderless hero gothic comic panel, 4:3 aspect ratio, matching the exact inked graphic novel style and character design of Viego in the references. Explosive dynamic slash composition: from the left foreground, Viego (jagged black-iron shattered crown, whipping silver hair, tattered bloodstained ivory robe, glowing #C81E32 chest scar, snapped silver chains at his wrist) sweeps his elongated crimson claw diagonally across the frame, shattering the pale #E8DFCE ghostly mirage of the queen into razor-sharp #C81E32 blood-ember shards and flying ink spatters while towering iron belfry bells loom in #0B0E14 darkness behind. Heavy spotted blacks, coarse ink crosshatching, fierce Darkest Dungeon comic fury, full-bleed no borders, no text.
```

---

### 【P1】CG 03 · 第三幕转场 · 幽绿炼金禁窖（`cg_03_p1` / `p2` / `p3`）

- **双语字幕时间轴**：
  - `0.0s – 2.4s`（`p1` 入场，水滴与铁笼晃动 SFX）
  - `2.4s – 4.8s`（`p2` 拍入，`CG_03_LINE1` 骨白字）：`“螺旋石阶尽头是瓦莱里乌斯的圣银封棺——提灯也快饮饱了血。”` / *"At the bottom lies Valerius's silver seal—and the lantern thirsts for one last debt."*
  - `4.8s – 8.5s`（`p3` 爆发拍入，`CG_03_LINE2` 鎏金字）：`莫德凯拉紧燧发击锤：「十步之内，圣银必穿胸膛。」` / *Mordecai cocks his flintlock: "Ten paces. Silver answers steel."*

#### 1) `cg_03_p1.png`（左上格 `16:9` · 螺旋石阶下沉炼金禁窖）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `design/raw_assets/environments/t03_alchemical_crypt/env_t03_alchemical_crypt_far.jpg` + `design/raw_assets/environments/t03_alchemical_crypt/env_t03_alchemical_crypt_mid.jpg`
- **可直接复制的 Google Flow Prompt**：
```text
Single borderless gothic comic panel, 16:9 widescreen, matching the exact inked graphic novel art style of reference image 1. Vertiginous high-angle descent looking down slick spiral basalt stone steps plunging into a vast subterranean alchemical crypt. Rusted hanging iron cages, copper distillation pipes, and moss-grown arches drift in eerie #2E9B78 pale emerald phosphor haze balanced by #0B0E14 heavy abyssal shadows, cold #2A394D damp stone reflections, and sparse #E8DFCE crisp ink edge lines. Hand-inked dark fantasy graphic novel aesthetic, full-bleed no frame, no text.
```

#### 2) `cg_03_p2.png`（左下格 `16:9` · 挣断圣银长钉与封棺遗迹）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `design/raw_assets/environments/t03_alchemical_crypt/env_t03_alchemical_crypt_bg_wall.jpg` + `design/raw_assets/enemies/blood_priest/refs/blood_priest_ref_side_profile.jpg` + 已生成 `cg_03_p1.png`
- **可直接复制的 Google Flow Prompt**：
```text
Single borderless gothic comic panel, 16:9 widescreen, matching the exact inked graphic novel style of reference image 1. Dramatic foreground low-angle shot inside the vaulted crypt floor: massive shattered silver spikes and snapped heavy iron chains lie curled around a cracked ancient stone sarcophagus seal in #E8DFCE highlight and #C81E32 dried bloodstains, beside broken glass alchemy vials leaking faint #2E9B78 emerald vapor. Deep in the background green mist, the hooded silhouette of a Crimson Blood Priest holds a blood-ring staff aloft. Heavy #0B0E14 ink shadows, raw nib pen hatching, full-bleed no borders, no text.
```

#### 3) `cg_03_p3.png`（右侧主视觉大格 `4:3` · 绿雾拉击锤）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `design/raw_assets/characters/mordecai/refs/mordecai_ref_turnaround.jpg` + `design/raw_assets/characters/mordecai/anchors/mordecai_anchor_shoot_recoil.jpg` + 已生成 `cg_03_p2.png`
- **可直接复制的 Google Flow Prompt**：
```text
Single borderless hero gothic comic panel, 4:3 aspect ratio, matching the exact inked graphic novel style and character design of Mordecai in the references. Tight intense action close-up from shoulder height: emerging from swirling #2E9B78 emerald crypt mist, Mordecai (wide-brimmed buckled leather hat, iron gorget, rain-worn brown trench coat) aims his heavy black-powder steel flintlock pistol slightly angled toward the right, thumb deliberately cocking the iron hammer back as a sharp #F2A93B amber flint spark ignites beside his left bronze lantern glow, cold steel catching #E8DFCE bone highlight against 65% #0B0E14 chiaroscuro darkness and #C81E32 crimson collar rim light. Full-bleed no comic borders, no text, no sound-effect letters.
```

---

### 【P2】CG 04 · 常规结局（Oath 0–IV）· 残灯永夜（`cg_04_p1` / `p2` / `p3`）

- **双语字幕时间轴**：
  - `0.0s – 2.4s`（`p1` 入场，残垣寒风声 SFX）
  - `2.4s – 4.8s`（`p2` 拍入，`CG_04_LINE1` 骨白字）：`“瓦莱里乌斯与康拉德伏诛了，但玻璃灯罩里的眼神还未闭上……”` / *"Valerius and Konrad have fallen, yet the eyes behind the lantern glass refuse to close..."*
  - `4.8s – 8.8s`（`p3` 爆发拍入，`CG_04_LINE2` 猩红字）：`「别熄灯，莫德凯。真正的长夜才刚刚开始。」` / *"Keep the flame lit, Mordecai. The longest night has only begun."*

#### 1) `cg_04_p1.png`（左上格 `16:9` · 叛徒伏诛后的地窖废墟）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `design/raw_assets/enemies/blood_knight/refs/blood_knight_ref_side_profile.jpg` + `design/raw_assets/enemies/silver_sentinel/refs/silver_sentinel_ref_side_profile.jpg` + `design/raw_assets/props/prop_sacred_altar_idle.jpg`
- **可直接复制的 Google Flow Prompt**：
```text
Single borderless gothic comic panel, 16:9 widescreen, matching the exact inked graphic novel art style of reference image 1. Somber post-battle wide shot across a ruined stone altar chamber: a horned black-iron greatsword snapped in two and shattered silver inquisitor armor plates lie half-submerged in rain-soaked rubble and dark #C81E32 blood pools. Cold #2A394D midnight ash drifts down between broken pillars, 65% #0B0E14 heavy ink shadow masses, stark #E8DFCE edge lines, solemn Darkest Dungeon comic atmosphere, full-bleed no frame, no text.
```

#### 2) `cg_04_p2.png`（左下格 `16:9` · 浴血单膝跪地举灯）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `design/raw_assets/characters/mordecai/refs/mordecai_ref_side_profile.jpg` + 已生成 `cg_04_p1.png`
- **可直接复制的 Google Flow Prompt**：
```text
Single borderless gothic comic panel, 16:9 widescreen, matching the exact inked graphic novel style and character design of Mordecai in the references. Exhausted battered Mordecai (torn brown trench coat, dented iron gorget, wide-brimmed hat tilted low, bloodstained gauntlets) kneels heavily onto one knee beside cracked altar steps, raising his bruised bronze-iron lantern upward into the cold #2A394D storm mist. Inside the cracked lantern cage, the dying #F2A93B amber wick begins pulsing ominously with a darker #C81E32 crimson core. Deep #0B0E14 shadows, raw ink-wash emotion, #E8DFCE silver highlights, full-bleed no frame, no text.
```

#### 3) `cg_04_p3.png`（右侧主视觉大格 `4:3` · 血影缠身永夜重临）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `design/raw_assets/characters/mordecai/refs/mordecai_ref_side_profile.jpg` + `design/raw_assets/characters/viego/refs/viego_ref_side_profile.jpg` + 已生成 `cg_04_p2.png`
- **可直接复制的 Google Flow Prompt**：
```text
Single borderless hero gothic comic panel, 4:3 aspect ratio, matching the exact inked graphic novel style and dual character designs in the references. Tragic haunting climax composition: from the fractured bronze lantern held by the kneeling Mordecai, a violent swirling #C81E32 crimson vortex erupts—unfolding into Viego's looming spectral torso (jagged black-iron crown, tangled silver hair, broken chains, bloodstained ivory tatters) towering directly behind Mordecai and draping spectral crimson shadows possessively over the hunter's shoulders beneath endless #2A394D cold night rain. Stark #0B0E14 chiaroscuro contrast, razor ink hatching, #F2A93B dying ember reflection in glass, full-bleed no borders, no text.
```

---

### 【P2】CG 05 · 真结局（Blood Oath V）· 血债终偿（`cg_05_p1` / `p2` / `p3`）

- **双语字幕时间轴**：
  - `0.0s – 2.4s`（`p1` 入场，风暴散去、破晓微风 SFX）
  - `2.4s – 4.8s`（`p2` 拍入，`CG_05_LINE1` 鎏金字）：`“卡斯坦因最后的冠冕化作微尘，她的发簪不再冰冷。”` / *"Carstein's last crown turns to ash; her silver hairpin grows warm once more."*
  - `4.8s – 8.8s`（`p3` 爆发拍入，`CG_05_LINE2` 骨白字）：`莫德凯吹灭提灯，独自走向久违的黎明：「债已清，安息吧，陛下。」` / *Mordecai exhales the flame and steps into dawn: "The debt is paid. Rest now, my King."*

#### 1) `cg_05_p1.png`（左上格 `16:9` · 血云散尽、冷金破晓刺破穹顶）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `design/raw_assets/environments/t01_outer_wall/env_t01_outer_wall_far.jpg` + `design/raw_assets/props/prop_sacred_altar_idle.jpg`
- **可直接复制的 Google Flow Prompt**：
```text
Single borderless gothic comic panel, 16:9 widescreen, matching the exact inked graphic novel art style of reference image 1. Poetic cathedral-ruin wide shot as midnight storm clouds finally break apart: a sharp pale golden-amber #F2A93B ray of early dawn sunlight pierces diagonally down through shattered gothic stone arches onto a rain-washed sacred altar, pushing back the receding #2A394D night sky and #0B0E14 foreground pillars, gentle dust motes sparkling in #E8DFCE and pale #C81E32 fading mist. Coarse hand-inked nib linework with serene chiaroscuro contrast, full-bleed no frame, no text.
```

#### 2) `cg_05_p2.png`（左下格 `16:9` · 冠冕化尘与素雅银发簪）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `design/raw_assets/characters/viego/refs/viego_ref_side_profile.jpg` + 已生成 `cg_05_p1.png`
- **可直接复制的 Google Flow Prompt**：
```text
Single borderless gothic comic panel, 16:9 widescreen, matching the exact inked graphic novel style and character design of Viego in the references. Emotional close-up inside the pale golden #F2A93B beam of dawn: Viego quietly lowers his scarred hands and peacefully dissolves into rising #E8DFCE pale gold and faded #C81E32 rose-crimson embers, his jagged black-iron shattered crown crumbling into weightless ash—leaving one delicate unblemished #E8DFCE silver hairpin resting gently on clean rain-washed altar stone against soft #0B0E14 shadow edges. Full-bleed no comic borders, no text.
```

#### 3) `cg_05_p3.png`（右侧主视觉大格 `4:3` · 吹灭提灯独步黎明）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `design/raw_assets/characters/mordecai/refs/mordecai_ref_side_profile.jpg` + 已生成 `cg_05_p1.png` + 已生成 `cg_05_p2.png`
- **可直接复制的 Google Flow Prompt**：
```text
Single borderless hero gothic comic panel, 4:3 aspect ratio, matching the exact inked graphic novel style and character design of Mordecai in the references. Bittersweet poetic finale composition: framed by the tall dark #0B0E14 silhouette of an open ruined castle archway opening onto #E8DFCE pale morning mist and faint #F2A93B dawn horizon, the lone weary hunter Mordecai (wide-brimmed buckled hat, worn dark brown coat, iron gorget) tilts back the glass hatch of his tarnished bronze oil lantern and gently exhales to extinguish the flame for good—a single thin curl of white smoke rising in stillness as he turns calmly toward the dawn light, no crimson left in the frame. Iconic Darkest Dungeon / Mignola hand-inked graphic novel finale, full-bleed no frame, no text.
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
