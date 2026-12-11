# 《血债》（*Blood Debt*）第 07 卷：全屏 16:9 叙事插画淡入淡出过场规范与提示词手册（Google Flow × Nano Banana 3）

> [!IMPORTANT]
> **✅ 定稿接入实录（2026-12-11 · 全 12 张实拍 CG 已实装至 Unity 并验收全绿）**
> 1. **主菜单背景与通关接管（`CG_00_MenuLoop`）**：常态展示 `design/raw_assets/CG/menu.jpg`；通关唯一终局后**永久替换为主菜单背景 `ending_viego_killed_mordcai.jpg`**（佛耶戈夺舍莫德凯降临）。
> 2. **三幕关卡顺序对调（第一幕 ↔ 第三幕）**：调整为 **`第一幕 炼金地窖 (T03)` $\rightarrow$ `第二幕 血染要塞 (T02)` $\rightarrow$ `第三幕 雨夜外城 (T01)`**，匹配完整的“地窖血契醒王 $\rightarrow$ 钟楼回忆狂乱 $\rightarrow$ 外城铁闸讨债 $\rightarrow$ 古王夺舍降世”剧情闭环。
> 3. **全流程 5 幕 CG 实装编排**：
>    - **第一幕前（`CG_01_Opening`）**：`king_tomb.jpg` $\rightarrow$ `Mordecai_found_the_tomb.jpg` $\rightarrow$ `feed_blood.jpg` $\rightarrow$ `contract.jpg`（4 幕平滑淡入淡出）。
>    - **第二幕前（`CG_02_Act2Fortress`）**：以 **`towwer_entence.jpg` ↔ `queue_dead.jpg` 高频交替闪烁＋穿插 `menu.jpg` 闪屏＋屏震**演绎佛耶戈精神分裂与狂乱，最后定格于 `viego_visiting_his_sad_place.jpg`（11 拍节奏）。
>    - **第三幕前（`CG_03_Act3Crypt`）**：`mordcai_people_get_killed.jpg` $\rightarrow$ `mordcai_in_bodies.jpg` $\rightarrow$ `castle_entrence.jpg`（3 幕平滑淡入淡出）。
>    - **唯一结局（`CG_04_EndingNormal`）**：`ending_viego_killed_mordcai.jpg`（血仇得报后佛耶戈彻底侵占莫德凯躯壳、踏入长夜搜寻伊苏尔德灵魂）。

> **文档定位**（以下保留原提示词参考档案）：本手册正式确立 **M9 全屏 `16:9` 暗黑哥特叙事插画 · 淡入淡出序列演出（Fade-In / Crossfade Slideshow）** 方案——对标 *Elden Ring* 开场静画、*Darkest Dungeon* 序幕画卷与 *Blasphemous* 祭坛叙事演出。  
> **四大铁律**：
> 1. **100% 统一 `16:9` 全屏画幅**：全部 18 张图片均为完整 `16:9` 宽银幕构图，导出无框 `.png` 至 `unity/Assets/_Project/Art/CutsceneSlides/`，Unity 以平滑淡入/交叉叠化（Crossfade）+ 极轻微推进运镜播放，不缩进任何窄格。
> 2. **严禁正面怼脸，角色只准“背面 / 侧背面 / 严格正侧面”**：用大远景背影与剪影侧面拉出古堡的压迫感与史诗感，完美呼应《血债》横版 2D 动作剪影美学。
> 3. **背景与人物 100% 同源锁死**：背景只喂三幕全景 `_far.jpg`，人物只喂双主角设定三视图 `*_ref_turnaround.jpg`（且严格纠正为手绘原画实测左右手握持：莫德凯**右手提灯、左手火铳、左胯短剑**；佛耶戈**暗炭内衬外披撕裂象牙白长袍**）。
> 4. **AIGC 游戏背景三景深构图**：严格执行 `前景黑暗建筑框景 (Foreground) → 中景主角/叙事焦点 (Midground) → 远景宏伟古堡/地标与空气透视雾化 (Background)`，底部保留 ~15% 暗影区间给 Unity 实时渲染可切换的双语字幕。

---

## 1. 方案定稿与 Google Flow × Nano Banana 3 特性映射

### 1.1 为什么“全屏 `16:9` 淡入淡出插画”比多格漫画拼页更好？
- **不切割、不缩水，真正吃满 1080p/2K 银幕**：每张图都是一幅完整构图的暗黑哥特原画，配合 Unity 的 `0.6s–0.9s` 丝滑交叉叠化 / 黑场淡入淡出、极缓微动推进（`1.00 -> 1.05`）与精准环境音效，叙事气场远胜小框拼图。
- **工程与美术工作流彻底统一**：无需维护多套画幅比例，Google Flow 全程锁定 `16:9` 模板一键连产。

### 1.2 Google Flow × Nano Banana 3 核心特性利用

| Nano Banana 3 特性 | 在本作 `16:9` 淡入淡出插画中的具体用法 |
| :--- | :--- |
| **最高 14 张多图参考**<br>*(Multi-Image Consistency)* | 槽 1 固定放定稿封面 `cg_00_menu_cover.png` 锁全局画风；同时喂入 `mordecai_ref_turnaround.jpg` / `viego_ref_turnaround.jpg` 与三幕远景 `*_far.jpg`，再挂载同幕上一张已定稿插画 `s1/s2`，实现零跳戏连续镜头。 |
| **原生 `16:9` 2K 出图（可 8K 超分）** | 统一选用 Google Flow `16:9` 原生画幅，输出 `2048×1152` 或 `1920×1080` 无损 `.png`。 |
| **精确 Hex 色码锁盘** | 直接将 `env_t01/02/03_far.jpg` 实测提取的冷靛灰、尘紫灰、铜绿雾、提灯琥珀与血债猩红 Hex 写入 Prompt，画风与游戏内关卡远景严丝合缝。 |
| **3–6 层自动拆层 / RGBA 透明提取** | `cg_00_menu_cover.png` 主菜单封面可在 Flow 中一键拆分为远景古堡、半透明佛耶戈幽影、莫德凯主体 3 层透明 PNG，让主界面呈现 2.5D 视差呼吸。 |
| **设计简报式结构化 Prompt** | 严格按 `[机位与三景深分层] + [比例尺与背面/侧面姿态] + [笔触与主题 Hex 色盘] + [负空间与禁令]` 撰写。 |

---

## 2. 暗黑哥特游戏设定图构图法则 & AIGC 游戏背景生成核心技能

总结自 *Elden Ring*、*Bloodborne*、*Blasphemous*、*Darkest Dungeon* 与 *Salt and Sanctuary* 的设定图构图方法，并结合实测有效的 **AIGC 空间分层提示工程技能**，全套 18 张 Prompt 均已内置以下 5 项技法：

1. **技能 1：三景深分层提示法（Explicit F-M-B Depth Staging）**
   - AIGC 默认容易把前景背景糊成一张“平面贴图”。必须在 Prompt 中拆开声明 **`Foreground（近景黑暗遮挡/门框/碎石/铁链）` $\rightarrow$ `Midground（中景主角剪影与叙事主体）` $\rightarrow$ `Background（远景古堡尖塔/巨型钟楼滚轮/炼金穹顶与大气雾化）`**，并配合广角镜头与景深词（`wide-angle architectural lens, strong spatial depth`），瞬间拉出电影空间纵深。
2. **技能 2：人小景大比例尺（Micro-Macro Gothic Scale · `1:6` ~ `1:15`）**
   - 借鉴 *Bloodborne* 与 *Elden Ring* 的“巨物压迫感”：切忌半身大头贴。将人物缩小占画面高度 `1/6` 至 `1/3`，置身于巨大的拱门、十余米高的黑铁闸门或高耸石柱廊道之中，瞬间传递孤独、肃杀与宿命感。
3. **技能 3：严格禁止正面怼脸——仅用“背面 / 侧背面 / 严格正侧面”**
   - **纯背面 / 三quarter 侧背面（Back / Rear-Side View）**：用于主封面 `CG 00`、望向铁闸 `cg_01_s2`、踏入深窖 `cg_03_s3`、永夜背影 `cg_04_s3`、独步黎明 `cg_05_s3`，将玩家视点无缝代入莫德凯的背影。
   - **严格正侧面（Strict 2D Side Profile）**：用于面对面孤光对峙 `cg_01_s3`、钟楼凝望 `cg_02_s3`、独坐残垣 `cg_04_s2`、晨光消散 `cg_05_s2`，与本作横版 2D 动作剪影和《暗黑地牢》《渎神》硬朗侧面剪影一脉相承。
4. **技能 4：建筑自然画框（Architectural Peephole Framing）& 三阶明度分离**
   - 用前景黑暗石拱门、粗大石柱、悬吊铁链或枯树枝在画面左右两侧及底部构成 `#0B0E14` 纯黑“画框”；**底部 ~15% 刻意保持低对比暗景**，保证 Unity 底部双语字幕栏清晰不打架；远景用冷色调空气透视（`atmospheric aerial haze`）主动降对比，让中景主角提灯暖光（`#F2A93B`）或猩红幽影（`#C81E32`）一眼跳脱。
5. **技能 5：与项目现有美术 100% 同源的笔触锁死**
   - 直接对齐 `design/raw_assets/environments/*_far.jpg` 与 `04_AIGC_Prompt_Bible.md` 的 **“Dark European late-medieval hand-inked comic illustration（暗黑欧洲中世纪手绘粗墨线插画 + 柔和低饱和暗水墨铺色）”**，不混用 3D 厚涂或日式赛璐璐，确保与游戏实际视差背景零割裂。

---

## 3. 全 18 张统一 `16:9` 交付文件清单与待补产清单

- **唯一投放目录**：`/Users/wenhao/Workspace/ECE3200/Blood Debt/unity/Assets/_Project/Art/CutsceneSlides/`
- **统一规格**：全部 **18 张均为 `16:9` 横屏无损 `.png`**（推荐 Google Flow `2K` 档：`2048×1152` 或 `1920×1080`；全出血无黑框、无白边、无任何文字/对话气泡/水印）。

> **📌 当前待生成 / 修订清单（仅剩 4 张，已出图的 14 张文件名与内容均保留不变，无需重绘！）**
> 1. **新增猎人仇恨起源（2 张）**：[`cg_01_s1b.png`](#2-cg_01_s1bpng纯远景惨案--外城高墙死锁与雨夜屠杀)（大主教死锁铁闸、城外袍泽难民遭血族夜袭屠戮）＋ [`cg_01_s1c.png`](#3-cg_01_s1cpng纯背面-15-比例--尸堆爬出与焚烧教廷誓言)（莫德凯从尸堆爬出、焚毁教廷誓言誓书望向古堡）
> 2. **修订分镜（2 张）**：[`cg_01_s3.png`](#5-cg_01_s3png面对面正侧面--提灯孤光半明半暗对峙)（缩小化面对面正侧面、极暗近黑背景、唯一提灯光源仅照亮半边身躯、猎人不笑 vs 吸血鬼险恶冷笑）＋ [`cg_02_s2.png`](#2-cg_02_s2png大远景惨死回廊--王后刺喉两排叛军侍卫与画外凶手投射长影)（大远景小人、王后刺喉而死、两侧柱廊两排隐约叛军侍卫、不画凶手康拉德本体而以拉长带角黑影＋血迹离场暗示）

| 优先级 | `CutsceneId` | 精确输出文件名（`Art/CutsceneSlides/`） | 统一画幅 | 机位角度与空间景别 | 淡入淡出时间轴与双语字幕 |
| :---: | :--- | :--- | :---: | :--- | :--- |
| **P0** | `MenuLoop` | `cg_00_menu_cover.png` *(可选拆层 `cg_00_layer_bg/mid/fg.png`)* | `16:9` | **侧背面**（`1:5` 中远景）：莫德凯实像＋半透明佛耶戈并立面向远方古堡 | 主菜单静景/呼吸/2.5D 视差（兼全片风格锚） |
| **P0** | `Opening` | `cg_01_s1.png` | `16:9` | **纯环境远景**：暴雨夜死锁的外城铁闸与遗落盾灯 | `0.0s–2.4s` 淡入（雨声与冷风 SFX） |
| **🆕** | `Opening` | `cg_01_s1b.png` | `16:9` | **大远景屠杀闪回**：高墙冷炬下死锁铁闸，墙外袍泽难民被暗红血影吞没 | `2.4s–5.6s` 叠化，`INTRO_ORIGIN_01` *“暴雨之夜，大主教死锁铁闸——城外袍泽与难民，无一生还。”* |
| **🆕** | `Opening` | `cg_01_s1c.png` | `16:9` | **纯背面 `1:5` 仇恨觉醒**：莫德凯从尸堆爬出，焚烧教廷誓书望向古堡 | `5.6s–8.8s` 叠化，`INTRO_ORIGIN_02` *“我从尸堆里爬了出来，把教廷的誓言烧成了灰。”* |
| **P0** | `Opening` | `cg_01_s2.png` | `16:9` | **纯背面**（`1:6` 远景压迫）：城墙外雨中提灯静立的猎人背影 | `8.8s–11.6s` 叠化，`INTRO_01` *「所有人，都得死。」* |
| **✏️** | `Opening` | `cg_01_s3.png` | `16:9` | **面对面正侧面（缩小＋极暗单灯半身照亮）**：不笑的莫德凯 vs 险恶冷笑的佛耶戈 | `11.6s–15.0s` 叠化，`INTRO_02` *「多美妙的恨意……」* |
| **P1** | `Act2Fortress` | `cg_02_s1.png` | `16:9` | **纯建筑纵深全景**：高拱石柱走廊、冷紫窄窗、破旗与雾中巨型钟楼木铁滚轮 | `0.0s–2.6s` 淡入（沉重钟声余韵 SFX） |
| **✏️** | `Act2Fortress` | `cg_02_s2.png` | `16:9` | **大远景刺喉死局＋隐喻投射**：两排隐约叛军侍卫、刺喉倒地的王后＋画外凶手拉长黑影与血迹 | `2.6s–5.8s` 叠化，`CG_02_LINE1` *“百年前的钟楼回廊仍在淌血……”* |
| **P1** | `Act2Fortress` | `cg_02_s3.png` | `16:9` | **正侧面微偏背（朝右）**：手扶石柱望向钟楼高窗的佛耶戈剪影 | `5.8s–9.2s` 叠化，`CG_02_LINE2` *「那就拆了他的钟楼……」* |
| **P1** | `Act3Crypt` | `cg_03_s1.png` | `16:9` | **纯地下建筑纵深景**：玄武石阶坠入铜绿石拱地窖、铜管、铁笼与低层绿雾 | `0.0s–2.6s` 淡入（地窖滴水与铁链声 SFX） |
| **P1** | `Act3Crypt` | `cg_03_s2.png` | `16:9` | **纯环境静物中远景**：破封古王石棺、断银链与歪斜石碑 | `2.6s–5.8s` 叠化，`CG_03_LINE1` *“螺旋石阶尽头是瓦莱里乌斯的圣银封棺……”* |
| **P1** | `Act3Crypt` | `cg_03_s3.png` | `16:9` | **纯背面**（`1:6` 拱门框景）：地窖入口右灯左铳望向幽绿长廊深处的猎人背影 | `5.8s–9.2s` 叠化，`CG_03_LINE2` *「十步之内，圣银必穿胸膛。」* |
| **P2** | `EndingNormal` | `cg_04_s1.png` | `16:9` | **纯战后残垣全景**：地窖断剑、碎圣银盾与暗红血洼静景 | `0.0s–2.6s` 淡入（死寂风声 SFX） |
| **P2** | `EndingNormal` | `cg_04_s2.png` | `16:9` | **严格正侧面（朝右）**：坐于碎石阶低头垂首的疲惫莫德凯，身侧提灯泛猩红心焰 | `2.6s–5.8s` 叠化，`CG_04_LINE1` *“瓦莱里乌斯与康拉德伏诛了……”* |
| **P2** | `EndingNormal` | `cg_04_s3.png` | `16:9` | **纯背面（呼应 `CG 00`）**：地窖破拱门外长夜暴雨，莫德凯与身后半透明佛耶戈双背影 | `5.8s–9.2s` 叠化，`CG_04_LINE2` *「别熄灯，莫德凯……」* |
| **P2** | `EndingTrue` | `cg_05_s1.png` | `16:9` | **纯破晓大远景**：卡斯坦因高堡乌云散开、冷金晨光斜照湿冷山壁与城垛 | `0.0s–2.6s` 淡入（晨风清鸣 SFX） |
| **P2** | `EndingTrue` | `cg_05_s2.png` | `16:9` | **严格正侧面**：晨光光柱中垂首化作金红微尘的佛耶戈，石台唯留银发簪 | `2.6s–5.8s` 叠化，`CG_05_LINE1` *“卡斯坦因最后的冠冕化作微尘……”* |
| **P2** | `EndingTrue` | `cg_05_s3.png` | `16:9` | **纯背面（诗意呼应 `CG 00`）**：大黑门框外白色晨雾，提灯熄灭冒细烟、莫德凯独自背影走入黎明 | `5.8s–9.2s` 叠化，`CG_05_LINE2` *「债已清，安息吧，陛下。」* |

---

## 4. Google Flow × Nano Banana 3 防崩 SOP（唯一 5 张源图 + 原画实测特征锁）

### Step 0：全局仅用 5 张核心源图（禁止混用其他杂图）
- **人物三视图**：
  1. `design/raw_assets/characters/mordecai/refs/mordecai_ref_turnaround.jpg`
  2. `design/raw_assets/characters/viego/refs/viego_ref_turnaround.jpg`
- **三幕全景远景图**：
  3. `design/raw_assets/environments/t01_outer_wall/env_t01_outer_wall_far.jpg`（`CG 00` / `CG 01` / `CG 05`）
  4. `design/raw_assets/environments/t02_blood_fortress/env_t02_blood_fortress_far.jpg`（`CG 02`）
  5. `design/raw_assets/environments/t03_alchemical_crypt/env_t03_alchemical_crypt_far.jpg`（`CG 03` / `CG 04`）

### Step 1：固定风格锚定与参考槽排布
1. 先生成并挑选出墨线最锐利、最符合**双人侧背面望向古堡**构图的 **`cg_00_menu_cover.png`**。
2. 生成其余 17 张时，**参考槽 #1 永远放入 `cg_00_menu_cover.png`**，槽 #2 放对应环境 `_far.jpg`，槽 #3–4 放人物三视图（纯景图可不放人物），最后顺带挂入同幕前一张成图（`s1 -> s2 -> s3`）。

### Step 2：经原画实测核对的精确角色锁词（Trait-Locking Tokens）
> **严格对齐 `mordecai_ref_turnaround.jpg` 与 `viego_ref_turnaround.jpg` 真实外观，尤其注意左右手道具位置一致：**
- **莫德凯（`Mordecai`）**：`grim witch-hunter in a dark charcoal-brown wide-brimmed buckled hat (not a top hat), weathered dark brown leather greatcoat with shoulder capelet over steel gorget and muted olive tunic, dark leather gauntlets and boots, iron oil lantern glowing warm #F2A93B amber carried in his RIGHT hand, flintlock pistol carried in his LEFT hand, straight silver short sword sheathed at his left hip.`
- **佛耶戈（`Viego`）**：`tall gaunt ancient vampire king wearing a jagged five-pointed dark-iron crown, wild waist-length tangled pure silver-white hair, open tattered ivory-cream long coat with dark charcoal lapel over a dark charcoal inner tunic and dark-crimson bloodstained ragged hems and sleeve cuffs, vertical glowing #C81E32 crimson scar down his chest, silver wrist shackles with short dangling broken chains, blood-stained clawed fingers, dark leather boots.`

### Step 3：主题实测 Hex 色盘 & 全局负向指令
- **T01 外城夜雨 / T05 黎明**：暗靛灰暴雨夜空 `#2A3548` / `#526074`，闪电青白 `#DCE6F2`，黑墨重影 `#0B0E14`，提灯/破晓暖金 `#F2A93B`，骨白 `#E8DFCE`。
- **T02 血染钟楼**：烟熏尘紫石廊 `#3D2F3A` / `#64586E`，暗褐红破旗 `#5E242E`，猩红雾光 `#C81E32`，黑墨重影 `#0B0E14`（允许背景雾中出现原画自带的巨型中世纪木铁钟楼滚轮与脚手架）。
- **T03 炼金地窖**：暗铜绿玄武石拱 `#1D3333` / `#2E5852`，低层淡绿雾气 `#5F8578`，锈蚀铜管 `#7A543E`，黑墨 `#0B0E14`，按需加琥珀提灯 `#F2A93B` 或血渍 `#C81E32`。
- **全局负向指令（可填入 Google Flow Avoid / Negative 栏）**：
```text
No front-facing portrait staring at camera, no three-quarter front face, no text, no subtitles, no speech bubbles, no comic grid or split-screen, no borders or white margins, no watermark, no Victorian top hats, no brass steampunk goggles, no bright saturated neon anime colors, no 3D CGI plastic skin.
```

---

## 5. 全 6 幕 × 18 张全屏 `16:9` 逐张喂图清单、字幕时间轴与可复制 Prompt

---

### 【P0 优先】CG 00 · 主菜单封面（`cg_00_menu_cover.png`）

- **交付路径**：`unity/Assets/_Project/Art/CutsceneSlides/cg_00_menu_cover.png`（`16:9`，`2K`）
- **参考槽**：`env_t01_outer_wall_far.jpg` + `mordecai_ref_turnaround.jpg` + `viego_ref_turnaround.jpg`
- **可直接复制的 Google Flow Prompt**：
```text
Wide-angle dark fantasy game key art painting, strictly 16:9 widescreen, full-bleed edge-to-edge, dark European late-medieval hand-inked comic illustration matching the attached environment and turnaround sheets. Explicit 3-plane depth composition with three-quarter rear-side view (both figures seen from side-back looking away toward the castle):
Foreground: rain-slick dark rugged rock overlook framing the bottom 15% in deep #0B0E14 chiaroscuro ink shadow.
Midground (left-of-center, human scale ~1:5 to landscape): seen in three-quarter rear-side view facing toward the distant castle, the solid hunter Mordecai (wide-brimmed dark buckled hat, weathered dark brown leather greatcoat with shoulder capelet, steel gorget, sword at left hip, holding an iron oil lantern glowing #F2A93B amber in his RIGHT hand and a flintlock pistol lowered in his LEFT hand). Standing right beside and slightly behind him, ALSO seen in three-quarter rear-side view facing the exact same distant castle, is the tall semi-transparent ghostly phantom of Viego (translucent mist body letting storm cliffs show subtly behind him, jagged 5-point dark-iron crown, wild waist-length silver-white hair, open tattered bloodstained ivory-cream coat over dark charcoal tunic, broken silver wrist chains, faint #C81E32 crimson aura drifting into rain).
Background: towering hilltop gothic fortress silhouette from the T01 environment reference shrouded in swirling #2A3548 / #526074 storm clouds and a distant pale #DCE6F2 forked lightning bolt under driving diagonal rain.
Style: bold hand-inked outlines, muted ink-wash chiaroscuro, heavy black shadows, zero front-facing stares, zero text, zero borders, zero split panels.
```
- **【进阶可选】2.5D 视差拆层**：在 Flow 对定稿封面点击 **Split into Layers**，另存为 `cg_00_layer_bg.png`（暴雨远堡）、`cg_00_layer_mid.png`（侧背面半透明佛耶戈）、`cg_00_layer_fg.png`（侧背面莫德凯实体）即可激活主菜单 2.5D 视差呼吸。

---

### 【P0 / 补产优先】CG 01 · 开场序幕 · 锁闸屠杀、焚誓仇恨与宿敌共生（`cg_01_s1 / s1b / s1c / s2 / s3`，共 5 张）

- **全屏淡入淡出字幕轴**：
  - `0.0s – 2.4s`（`cg_01_s1.png` 淡入，无对白，暴雨狂风 SFX）
  - `2.4s – 5.6s`（`cg_01_s1b.png` 叠化，`INTRO_ORIGIN_01` 鎏金旁白）：`“暴雨之夜，大主教死锁铁闸——城外袍泽与难民，无一生还。”` / *"That storm-drenched night, the Archbishop barred the gate—not a soul outside survived."*
  - `5.6s – 8.8s`（`cg_01_s1c.png` 叠化，`INTRO_ORIGIN_02` 莫德凯骨白）：`“我从尸堆里爬了出来，把教廷的誓言烧成了灰。”` / *"I crawled out of the mud and burned my knight's oath to ash."*
  - `8.8s – 11.6s`（`cg_01_s2.png` 叠化，`INTRO_01` 莫德凯骨白）：`「所有人，都得死。」` / *"Every last one of them dies tonight."*
  - `11.6s – 15.0s`（`cg_01_s3.png` 叠化，`INTRO_02` 佛耶戈猩红）：`「多美妙的恨意……带我走进那座回廊吧，猎人，我的王后伊苏尔德还等在血泊里。」` / *"What exquisite hatred... Carry me into those halls, hunter. My queen, Isolde, still waits in the blood."*

#### 1) `cg_01_s1.png`（纯景远景 · 暴雨夜紧锁的外城铁闸）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `env_t01_outer_wall_far.jpg`
- **可直接复制的 Google Flow Prompt**：
```text
Wide-angle dark fantasy game background painting, strictly 16:9 widescreen, full-bleed borderless, matching the exact hand-inked comic style of reference 1 and T01 outer wall reference. Pure atmospheric environment shot with ZERO characters:
Foreground: dark #0B0E14 craggy wet stone parapet and gnarled dead tree silhouettes framing the left and right edges, muddy rain-soaked cobbles across the bottom 15% holding discarded rusted shields and an unlit fallen lantern in puddles.
Midground: colossal towering medieval outer fortress wall with heavy rusted iron portcullis gate slammed tightly shut and barred from within, cold iron spikes glistening under rain.
Background: looming silhouettes of inner Carstein castle towers rising behind dark battlements under #2A3548 / #526074 storm clouds and a faint pale #DCE6F2 distant lightning flash.
Style: bold hand-inked linework, deep chiaroscuro ink shadows, moody desaturated indigo-slate rain haze, zero text, zero borders.
```

#### 2) `cg_01_s1b.png`（🆕 大远景惨案 · 外城高墙死锁与雨夜屠杀）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `env_t01_outer_wall_far.jpg` + 已生成 `cg_01_s1.png`
- **可直接复制的 Google Flow Prompt**：
```text
Wide-angle tragic dark fantasy cutscene painting, strictly 16:9 widescreen, full-bleed borderless, matching the exact hand-inked gothic comic style of reference 1 and the T01 outer wall reference. Micro-macro monumental scale (all human figures very small ~1:9 scene height, NO close-up front faces):
Foreground: dark #0B0E14 jagged boulders and twisted dead trees framing the bottom 15% and lower corners in deep rain shadow, scattered broken wooden wagon wheels and fallen muddy cloaks in puddles.
Midground: outside a colossal locked iron fortress gate in the pouring #2A3548 midnight storm, tiny silhouetted border knights and fleeing hooded refugees are trapped in the mud as predatory shadowy vampire silhouettes with dim #C81E32 glowing red eyes sweep out of the storm mist to slaughter them—restrained grim chiaroscuro silhouette violence seen from afar rather than messy close-up gore.
Background: high atop the towering inaccessible outer battlements, faint dim #F2A93B torchlight silhouettes of a robed Church bishop and silent iron-helmed fortress guards watching coldly from behind sealed crenellations without lowering the drawbridge, Carstein towers looming under #DCE6F2 distant storm lightning.
Style: crisp hand-inked European comic linework, overwhelming architectural dread and betrayal, zero front-facing portraits, zero text, zero borders.
```

#### 3) `cg_01_s1c.png`（🆕 纯背面 `1:5` 比例 · 尸堆爬出与焚烧教廷誓言）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `env_t01_outer_wall_far.jpg` + `mordecai_ref_turnaround.jpg` + 已生成 `cg_01_s1b.png`
- **可直接复制的 Google Flow Prompt**：
```text
Wide-angle dark fantasy narrative illustration, strictly 16:9 widescreen, full-bleed borderless, matching reference 1 and the Mordecai turnaround sheet. Pure BACK VIEW composition (Mordecai seen strictly from behind facing toward the distant fortress, ZERO face visible):
Foreground: dark #0B0E14 rain-churned battlefield mud across the bottom 15% strewn with battered border-guard iron helmets, splintered spears, and torn wet garrison banners; beside Mordecai's left knee in the wet mud lies a crumpled white Church knight-oath parchment half-consumed by small dying #F2A93B orange-amber flames and wisps of black smoke.
Midground (left-of-center, scale ~1:5): seen strictly from behind rising slowly on one knee from among fallen comrades in the mud, battered Mordecai (mud-splattered dark brown leather trench coat with shoulder capelet, wide-brimmed dark buckled hat tilted low, steel sword scabbard at his left hip, no lantern lit yet) clenches his gloved fist and stares unyieldingly forward toward the sealed castle.
Background: across the rain-choked dead valley in cold #2A3548 / #526074 storm fog rises the dark unyielding silhouette of Castle Carstein's outer battlements.
Style: raw hand-inked dark comic linework, heavy chiaroscuro silence, tragic grim determination, zero front-facing views, zero text, zero borders.
```

#### 4) `cg_01_s2.png`（纯背面 `1:6` 比例 · 雨夜提灯孤影）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `env_t01_outer_wall_far.jpg` + `mordecai_ref_turnaround.jpg` + 已生成 `cg_01_s1.png`
- **可直接复制的 Google Flow Prompt**：
```text
Wide-angle dark fantasy game cutscene illustration, strictly 16:9 widescreen, full-bleed borderless, matching reference 1 and the Mordecai turnaround sheet. Micro-macro gothic scale composition (character ~1:6 scene height) showing Mordecai strictly from BEHIND (pure back view, facing away from camera, ZERO face visible):
Foreground: dark shadowed cobbled causeway and jagged wet stones framing the bottom 15% in #0B0E14 deep shadow.
Midground: seen purely from behind on the rain-lashed stone bridge, the lone hunter Mordecai stands motionless facing the locked fortress gate—dark buckled wide-brimmed hat silhouette, broad rain-soaked dark brown greatcoat capelet, steel sword scabbard at his left hip, holding his warm #F2A93B amber iron lantern in his RIGHT hand casting golden-amber highlights onto nearby wet stones, and flintlock pistol lowered in his LEFT hand.
Background: massive towering outer stone walls and closed iron gate rising hugely above him against dark #2A3548 storm sky and cold #526074 rain mist.
Style: hand-inked gothic comic aesthetic, stark chiaroscuro contrast, zero front-facing views, zero text, zero borders.
```

#### 5) `cg_01_s3.png`（✏️ 面对面正侧面 · 提灯孤光半明半暗对峙）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `mordecai_ref_turnaround.jpg` + `viego_ref_turnaround.jpg` + `env_t01_outer_wall_far.jpg`
- **可直接复制的 Google Flow Prompt**：
```text
Ultra-high-contrast chiaroscuro dark fantasy cutscene illustration, strictly 16:9 widescreen, full-bleed borderless, matching the hand-inked comic linework of reference 1 and both turnaround sheets. Shrunken small-scale FACE-TO-FACE strict 2D side-profile confrontation centered in vast oppressive pitch darkness (characters occupy only ~1/4 of frame height, strict 90-degree side profiles facing EACH OTHER, ZERO front-facing camera stares):
Background: 90% of the entire canvas is near-total #0B0E14 pitch-black darkness with barely discernible, ultra-low-visibility silhouettes of distant dark stone pillars and cold rain almost completely swallowed by black void—NO moonlight, NO sky glow, NO ambient fill light.
Sole Light Source & Midground: suspended between the two small facing figures in dead center is the ONLY light source in the entire scene—Mordecai's iron oil lantern burning warm #F2A93B amber-gold, held forward by his outstretched right hand. Only the inner lantern-facing front-edge half of each figure is carved out by stark #F2A93B and #E8DFCE rim light, while the outer rear halves of both characters dissolve completely seamless into pure #0B0E14 pitch black:
On the left facing right in strict side profile, the hunter Mordecai wears a deadpan, unsmiling, stone-cold grim expression beneath the shadow of his wide-brimmed buckled hat, flat clenched mouth, weathered brown coat half-lit.
On the right facing left in strict side profile, the spectral vampire king Viego (jagged 5-point dark-iron crown, waist-length silver hair fading into darkness behind him, torn ivory coat collar and subtle #C81E32 crimson chest wound glimmer on his lit half) wears a chilling, sinister, wicked cruel grin with narrowed faintly glowing #C81E32 eyes, mocking the hunter across the flame.
Style: extreme Mike Mignola / Darkest Dungeon tenebrism, only lit halves visible against pitch blackness, zero text, zero borders.
```

---

### 【P1】CG 02 · 第二幕转场 · 血染钟楼回廊（`cg_02_s1` / `s2` / `s3`）

- **全屏淡入淡出字幕轴**：
  - `0.0s – 2.6s`（`cg_02_s1.png` 淡入，沉闷大钟回响 SFX）
  - `2.6s – 5.8s`（`cg_02_s2.png` 叠化，`CG_02_LINE1` 鎏金字）：`“百年前的钟楼回廊仍在淌血……康拉德把她的名字刻成了禁令。”` / *"The belfry cloister still bleeds after a century... Konrad carved her name into a curse."*
  - `5.8s – 9.2s`（`cg_02_s3.png` 叠化，`CG_02_LINE2` 猩红字）：`佛耶戈低笑：「那就拆了他的钟楼，一寸一寸找回来。」` / *Viego whispers: "Then tear down his towers, stone by bloodstained stone."*

#### 1) `cg_02_s1.png`（纯建筑纵深全景 · 钟楼大回廊与雾中巨轮）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `env_t02_blood_fortress_far.jpg`
- **可直接复制的 Google Flow Prompt**：
```text
Wide-angle dark fantasy architectural concept art, strictly 16:9 widescreen, full-bleed borderless, matching the exact hand-inked comic linework and palette of reference 1 and the T02 blood fortress reference. Pure empty interior cathedral fortress vista with ZERO characters:
Foreground: huge dark #0B0E14 carved gothic stone pillars and pointed arch vaults framing the left, right, and bottom 15% of the view, tattered dark burgundy banners (#5E242E) and rusted iron chains hanging motionless from the vaults.
Midground: cavernous receding stone arcade cloister shrouded in smoky dusty-plum haze (#3D2F3A) and swirling muted crimson floor fog (#C81E32 at low saturation).
Background: tall narrow gothic lancet stained-glass windows casting faint cold dusty violet-grey moonlight (#64586E), revealing silhouetted gigantic medieval wooden-and-iron belltower wheels and timber scaffolding deep within the misty height.
Style: crisp hand-inked architectural lines, heavy chiaroscuro shadows, atmospheric perspective separation, zero text, zero borders.
```

#### 2) `cg_02_s2.png`（✏️ 大远景惨死回廊 · 王后刺喉、两排叛军侍卫与画外凶手投射长影）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `env_t02_blood_fortress_far.jpg` + 已生成 `cg_02_s1.png`
- **可直接复制的 Google Flow Prompt**：
```text
Wide-angle distant gothic cathedral-cloister crime scene painting, strictly 16:9 widescreen, full-bleed borderless, matching reference 1 and the T02 blood fortress reference. Vast LONG SHOT architectural scale (all human figures tiny ~1:9–1:10 scene height, NO close-ups, killer NOT physically shown inside the frame):
Foreground: towering #0B0E14 dark stone pillars and shadowed arch edges framing the left, right, and bottom 15% of the hall. Stretching ominously from just off-frame in the lower-right foreground corner across the moonlit flagstones toward the center lies ONLY the long, sharp, towering #0B0E14 cast shadow of a cloaked, horned-helmed killer holding a slender dagger/rapier (the killer's body remains unseen outside the frame), paired with a thin retreating trail of dark #C81E32 blood drops leading away from the victim toward that shadowy corner.
Midground (distant center floor): dwarfed by the colossal corridor, the small fragile body of Queen Isolde in a torn pale ivory-white silk gown lies crumpled motionless on the cold wet flagstones—killed by a fatal throat-stab wound with a stark vivid #C81E32 crimson pool blooming outward from her neck across her pale collar and stones, and one delicate fallen silver hairpin glinting inches beside her outstretched hand. Flanking both left and right sides along the tall stone colonnades stand TWO DIM, SYMMETRICAL ROWS of motionless dark-armored rebel vampire guards half-swallowed in smoky #3D2F3A shadow mist, upright silhouettes holding vertical halberds/spears in chilling complicit silence.
Background: soaring gothic arcade vaults, tattered #5E242E burgundy banners, and tall narrow lancet stained-glass windows pouring cold #64586E violet moonlight down onto the murder floor.
Style: bold hand-inked European graphic novel art, devastating silent betrayal conveyed through distance, flanking guard rows, and off-frame killer shadow, zero text, zero borders.
```

#### 3) `cg_02_s3.png`（正侧面微偏背朝右 · 石柱旁遥望钟楼的古王）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `env_t02_blood_fortress_far.jpg` + `viego_ref_turnaround.jpg` + 已生成 `cg_02_s2.png`
- **可直接复制的 Google Flow Prompt**：
```text
Dark fantasy game cutscene painting, strictly 16:9 widescreen, full-bleed borderless, matching reference 1 and the Viego turnaround sheet. Three-quarter rear-side profile composition facing toward the RIGHT (looking away down the fortress hall, NO front-facing camera look):
Foreground: colossal dark #0B0E14 foreground stone column on the left and deep shadowed steps along the bottom 15%.
Midground (left-third, scale ~1:4): standing motionless beside the stone pillar looking rightward into the cavernous fortress hall is Viego in side-rear profile—jagged 5-point dark-iron crown, waist-length flowing silver-white hair, open tattered bloodstained ivory-cream coat over dark charcoal inner tunic, vertical #C81E32 crimson chest glimmer barely visible at edge, one gaunt bloodstained clawed hand with dangling broken silver wrist chains resting still against cold carved stone.
Background: receding gothic arched cloister and towering lancet windows filled with #64586E dusty violet moonlight, tattered #5E242E banners, and huge dark belltower wheels looming in misty depth on the right.
Style: crisp bold hand-inked comic lines, heavy chiaroscuro contrast, zero front views, zero text, zero borders.
```

---

### 【P1】CG 03 · 第三幕转场 · 幽绿炼金禁窖（`cg_03_s1` / `s2` / `s3`）

- **全屏淡入淡出字幕轴**：
  - `0.0s – 2.6s`（`cg_03_s1.png` 淡入，地下滴水与铁笼轻晃 SFX）
  - `2.6s – 5.8s`（`cg_03_s2.png` 叠化，`CG_03_LINE1` 骨白字）：`“螺旋石阶尽头是瓦莱里乌斯的圣银封棺——提灯也快饮饱了血。”` / *"At the bottom lies Valerius's silver seal—and the lantern thirsts for one last debt."*
  - `5.8s – 9.2s`（`cg_03_s3.png` 叠化，`CG_03_LINE2` 鎏金字）：`莫德凯拉紧燧发击锤：「十步之内，圣银必穿胸膛。」` / *Mordecai cocks his flintlock: "Ten paces. Silver answers steel."*

#### 1) `cg_03_s1.png`（纯地下建筑纵深景 · 螺旋石阶与幽绿禁窖）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `env_t03_alchemical_crypt_far.jpg`
- **可直接复制的 Google Flow Prompt**：
```text
Wide-angle dark fantasy game background painting, strictly 16:9 widescreen, full-bleed borderless, matching the exact hand-inked comic linework and palette of reference 1 and the T03 alchemical crypt reference. Pure empty subterranean architectural vista with ZERO characters:
Foreground: heavy damp #0B0E14 basalt stone archway and slick descending spiral steps at the bottom-left and bottom 15% rimmed with dripping verdigris stone (#1D3333).
Midground: vaulted subterranean stone crypt pillars lined with corroded copper alchemical pipes (#7A543E with green patina) and rusted iron hanging cages drifting above dense low pale green-grey floor mist (#5F8578).
Background: deep dark verdigris-teal underground vaults (#2E5852) lined with weathered stone tomb recesses and leaning gravestones vanishing into pale emerald fog haze.
Style: crisp dark hand-inked comic illustration, heavy #0B0E14 ink shadows, muted painterly washes, zero text, zero borders.
```

#### 2) `cg_03_s2.png`（纯环境静物中远景 · 破封古王石棺与断银链）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `env_t03_alchemical_crypt_far.jpg` + 已生成 `cg_03_s1.png`
- **可直接复制的 Google Flow Prompt**：
```text
Moody dark fantasy environmental still-life painting, strictly 16:9 widescreen, full-bleed borderless, matching reference 1 and the T03 alchemical crypt setting. Pure atmospheric story frame with ZERO characters:
Foreground: dark #0B0E14 stone crypt columns framing left and right edges, coiled snapped silver chains and heavy bent silver ritual spikes lying across the foggy bottom-15% stone floor.
Midground: set inside a recessed dark verdigris stone arch (#1D3333 / #2E5852), an ancient heavy carved stone sarcophagus lies unsealed with its cracked stone lid pushed half ajar, glowing faintly cold #E8DFCE edge light with tiny dark #C81E32 dried stains, bathed in drifting pale green-grey ground fog (#5F8578).
Background: corroded copper pipes (#7A543E), hanging iron cages, and shadowy subterranean stone vaults fading into eerie damp mist.
Style: bold hand-inked comic linework, strong chiaroscuro depth separation, zero text, zero borders.
```

#### 3) `cg_03_s3.png`（纯背面 `1:6` 比例 · 踏入幽绿深窖的猎人背影）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `env_t03_alchemical_crypt_far.jpg` + `mordecai_ref_turnaround.jpg` + 已生成 `cg_03_s2.png`
- **可直接复制的 Google Flow Prompt**：
```text
Wide-angle dark fantasy cutscene painting, strictly 16:9 widescreen, full-bleed borderless, matching reference 1 and the Mordecai turnaround sheet. Micro-macro gothic scale (~1:6 height) showing Mordecai strictly from BEHIND (pure back view facing forward into the deep crypt, ZERO face visible):
Foreground: towering #0B0E14 black vaulted stone archway framing the entire outer perimeter and bottom 15% wet steps.
Midground: seen purely from behind on the crypt threshold looking down into the green mist, Mordecai stands calm and steady—dark buckled wide-brimmed hat, dark brown leather greatcoat with shoulder capelet, silver short sword at his left hip—raising his iron oil lantern slightly in his RIGHT hand so a warm #F2A93B amber pool cuts sharply through the pale green floor fog (#5F8578), while his LEFT hand grips his flintlock pistol lowered calmly at his left side.
Background: vast vaulted #1D3333 / #2E5852 verdigris stone crypt receding deep ahead with oxidized #7A543E copper pipes, hanging rusted iron cages, and distant sarcophagi in mist.
Style: crisp hand-inked dark comic art, strong amber-vs-verdigris lighting separation, zero front-facing turns, zero text, zero borders.
```

---

### 【P2】CG 04 · 常规结局（Oath 0–IV）· 残灯永夜（`cg_04_s1` / `s2` / `s3`）

- **全屏淡入淡出字幕轴**：
  - `0.0s – 2.6s`（`cg_04_s1.png` 淡入，荒墟寒风 SFX）
  - `2.6s – 5.8s`（`cg_04_s2.png` 叠化，`CG_04_LINE1` 骨白字）：`“瓦莱里乌斯与康拉德伏诛了，但玻璃灯罩里的眼神还未闭上……”` / *"Valerius and Konrad have fallen, yet the eyes behind the lantern glass refuse to close..."*
  - `5.8s – 9.2s`（`cg_04_s3.png` 叠化，`CG_04_LINE2` 猩红字）：`「别熄灯，莫德凯。真正的长夜才刚刚开始。」` / *"Keep the flame lit, Mordecai. The longest night has only begun."*

#### 1) `cg_04_s1.png`（纯战后残垣全景 · 断剑碎盾与血洼）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `env_t03_alchemical_crypt_far.jpg`
- **可直接复制的 Google Flow Prompt**：
```text
Wide-angle dark fantasy aftermath painting, strictly 16:9 widescreen, full-bleed borderless, matching reference 1 and the T03 alchemical crypt far reference. Pure silent post-battle still-life vista with ZERO characters:
Foreground: shattered stone rubble and deep #0B0E14 shadows across the bottom 15%, shattered silver sentinel shield plates and broken iron helmet fragments resting half-buried in wet dust.
Midground: a massive blackened greatsword blade snapped cleanly in two beside a fallen torn #5E242E / #C81E32 crimson Inquisition banner soaking in still dark blood pools across cracked crypt flagstones.
Background: dark ruined #1D3333 / #2E5852 stone arches, broken copper pipes, and hanging iron cages vanishing into cold pale #5F8578 mist.
Style: crisp hand-inked gothic illustration, heavy chiaroscuro shadows, solemn desolate stillness, zero text, zero borders.
```

#### 2) `cg_04_s2.png`（严格正侧面朝右 · 残垣独坐的孤灯猎人）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `env_t03_alchemical_crypt_far.jpg` + `mordecai_ref_turnaround.jpg` + 已生成 `cg_04_s1.png`
- **可直接复制的 Google Flow Prompt**：
```text
Dark fantasy game cutscene illustration, strictly 16:9 widescreen, full-bleed borderless, matching reference 1 and the Mordecai turnaround sheet. Strict 2D side-profile composition facing RIGHT (character seated in crisp side profile, hat brim pulled low concealing eyes, ZERO front-facing turn):
Foreground: cracked dark #0B0E14 stone steps and foreground pillar shadows covering the bottom 15% and left frame edge.
Midground: seated motionless in side profile on the ruined crypt steps facing right, the battered exhausted hunter Mordecai (wide-brimmed buckled hat tilted downward, scarred weathered brown leather greatcoat stained with soot, iron gorget, sheathed sword resting beside him) rests his gloved hands heavily on his knees. Placed on the wet stone floor just to his right sits his dented iron oil lantern—its dim #F2A93B amber wick burning uneasily around an ominous glowing #C81E32 crimson core.
Background: vast cold empty #1D3333 stone crypt vaults and fading green-grey mist receding behind him.
Style: bold hand-inked gothic comic aesthetic, heavy chiaroscuro, muted desaturated washes, zero text, zero borders.
```

#### 3) `cg_04_s3.png`（纯背面 · 暴雨长夜的双人共生背影，呼应 `CG 00`）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `env_t03_alchemical_crypt_far.jpg` + `mordecai_ref_turnaround.jpg` + `viego_ref_turnaround.jpg` + 已生成 `cg_04_s2.png`
- **可直接复制的 Google Flow Prompt**：
```text
Wide-angle dark fantasy ending painting, strictly 16:9 widescreen, full-bleed borderless, matching reference 1 and both character turnaround sheets. Dark tragic mirror of CG 00 shown purely from BEHIND (both figures seen in pure back view facing outward into the endless night storm, ZERO faces visible):
Foreground: colossal towering #0B0E14 black ruined crypt exit archway framing the left, right, and bottom 15% of the canvas.
Midground: standing calmly inside the dark stone threshold seen strictly from behind facing outward into the pouring rain, Mordecai (wide-brimmed buckled hat, tattered brown greatcoat, short sword at left hip) holds the #F2A93B / #C81E32 crimson-tainted glowing lantern in his RIGHT hand. Standing directly behind and slightly towering over him—ALSO in pure back view facing the night—is the tall semi-transparent phantom of Viego (jagged 5-point iron crown, tangled silver-white hair drifting in wind, tattered bloodstained ivory coat, broken silver chains), silently wrapping #C81E32 crimson mist around Mordecai's shoulders.
Background: endless driving diagonal storm rain over a pitch-dark #2A3548 midnight valley with no dawn in sight.
Style: crisp hand-inked dark comic art, monumental chiaroscuro silhouette contrast, zero front views, zero text, zero borders.
```

---

### 【P2】CG 05 · 真结局（Blood Oath V）· 血债终偿（`cg_05_s1` / `s2` / `s3`）

- **全屏淡入淡出字幕轴**：
  - `0.0s – 2.6s`（`cg_05_s1.png` 淡入，暴雨停歇与晨风 SFX）
  - `2.6s – 5.8s`（`cg_05_s2.png` 叠化，`CG_05_LINE1` 鎏金字）：`“卡斯坦因最后的冠冕化作微尘，她的发簪不再冰冷。”` / *"Carstein's last crown turns to ash; her silver hairpin grows warm once more."*
  - `5.8s – 9.2s`（`cg_05_s3.png` 叠化，`CG_05_LINE2` 骨白字）：`莫德凯吹灭提灯，独自走向久违的黎明：「债已清，安息吧，陛下。」` / *Mordecai exhales the flame and steps into dawn: "The debt is paid. Rest now, my King."*

#### 1) `cg_05_s1.png`（纯破晓大远景 · 云散见光的卡斯坦因古堡）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `env_t01_outer_wall_far.jpg`
- **可直接复制的 Google Flow Prompt**：
```text
Wide-angle dark-to-dawn landscape painting, strictly 16:9 widescreen, full-bleed borderless, matching the exact hand-inked comic linework of reference 1 and the T01 outer wall reference. Pure serene architectural vista with ZERO characters:
Foreground: rain-washed dark craggy stone battlements framing the left, right, and bottom 15% in clean #0B0E14 ink silhouettes.
Midground: quiet glistening wet stone causeway leading toward the ruined outer wall ramparts, storm puddles reflecting clean light.
Background: the distant hilltop gothic Castle Carstein from T01 far reference now silent after the storm—heavy #2A3548 night clouds parting across the sky to let a peaceful diagonal shaft of pale golden #F2A93B and #E8DFCE early dawn sunlight wash gently over the high stone towers.
Style: crisp bold hand-inked comic lines, balanced calm chiaroscuro, atmospheric haze receding cleanly, zero text, zero borders.
```

#### 2) `cg_05_s2.png`（严格正侧面 · 晨光中化尘消散的古王与银发簪）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `env_t01_outer_wall_far.jpg` + `viego_ref_turnaround.jpg` + 已生成 `cg_05_s1.png`
- **可直接复制的 Google Flow Prompt**：
```text
Poetic dark fantasy cutscene illustration, strictly 16:9 widescreen, full-bleed borderless, matching reference 1 and the Viego turnaround sheet. Strict 2D side-profile composition inside a quiet morning light shaft (profile view only, head bowed peacefully, ZERO camera-facing look):
Foreground: dark #0B0E14 ruined stone archway shadows along the edges and bottom 15%, with one delicate clean #E8DFCE silver hairpin resting quietly on a wet carved stone ledge in the foreground right.
Midground: standing peacefully in strict side profile inside a soft diagonal shaft of pale golden #F2A93B dawn sunlight, the translucent figure of Viego lowers his head and lets his arms drop calmly at his sides—his jagged 5-point iron crown, silver-white hair, broken chains, and tattered ivory coat serenely dissolving upward into weightless drifting #E8DFCE pale gold ash and faded soft rose-crimson dust.
Background: open gothic stone arches revealing pale #E8DFCE morning mist and calm #526074 clearing sky outside.
Style: refined hand-inked gothic comic aesthetic, serene emotional chiaroscuro contrast, zero text, zero borders.
```

#### 3) `cg_05_s3.png`（纯背面 · 熄灯独步黎明，与 `CG 00` 完美首尾呼应）
- **参考槽**：定稿 `cg_00_menu_cover.png` + `env_t01_outer_wall_far.jpg` + `mordecai_ref_turnaround.jpg` + 已生成 `cg_05_s1.png` + 已生成 `cg_05_s2.png`
- **可直接复制的 Google Flow Prompt**：
```text
Wide-angle dark fantasy finale painting, strictly 16:9 widescreen, full-bleed borderless, matching reference 1 and the Mordecai turnaround sheet, serving as a quiet poetic bookend to CG 00. Pure BACK VIEW composition (Mordecai walking slowly away from camera, ZERO face visible):
Foreground: towering #0B0E14 pure black ruined stone exit archway framing the left, right, and bottom 15% like a monumental gothic keyhole.
Midground (human scale ~1:5): seen strictly from behind walking calmly away toward the open morning road, the lone hunter Mordecai (wide-brimmed dark buckled hat, worn brown leather greatcoat with capelet, sword at left hip) carries his iron lantern in his RIGHT hand completely EXTINGUISHED—no amber fire, no crimson glow, only a thin delicate wisp of pale white smoke curling gently up into the still morning air. Complete solitude: NO ghost or crimson mist stands beside him.
Background: luminous #E8DFCE pale morning valley mist and soft #F2A93B early dawn horizon stretching peacefully beyond the dark castle gate.
Style: iconic hand-inked graphic novel finale, pure solitude and stillness, heavy chiaroscuro door frame, zero front-facing views, zero text, zero borders.
```

---

## 6. 交付与 Unity 端全屏 `16:9` 淡入淡出序列接入路线

1. **补齐剩余 4 张后完整投放**：
   - 将 **14 张已生成图片 + 本次新增/修订 4 张（`cg_01_s1b.png`、`cg_01_s1c.png`、`cg_01_s3.png`、`cg_02_s2.png`）共 18 张**按精确文件名放入：
     `/Users/wenhao/Workspace/ECE3200/Blood Debt/unity/Assets/_Project/Art/CutsceneSlides/`
2. **对话通知我验货接入**：告诉我“**全部 18 张插画已放入**”（或先放入已产出批次）。我将立即为你完成以下 Unity 端无缝升级：
   - 扩展 `CutsceneScriptSO` 增加 `CutsceneSlideEntry[] slides`（每张 `16:9` Sprite、驻留时长、淡入/交叉叠化时长、极轻微运镜方向与 SFX 节点），保留 `fallbackArtwork` 与可选 `VideoClip` 向下兼容；
   - 升级 `CutscenePlayerController` 为 **双层全屏 `16:9` 淡入淡出叙事播放器**（平滑 Crossfade / 黑场淡入淡出、极缓微动推进、底部柔暗遮罩、点击/`Space` 切换下一张与长按跳过 + 实时中/英双语字幕）；
   - 升级 `MenuBackdropVideoController` 原生显示 `cg_00_menu_cover.png`（若你同时导出了 `cg_00_layer_bg/mid/fg.png` 则自动激活 2.5D 视差呼吸模式）；
   - 跑通全套 EditMode / PlayMode 测试与 macOS / Windows 商业双端出包！
