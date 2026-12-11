# 《血债》（*Blood Debt*）第 07 卷：Google Flow 过场 CG 需求文件清单与提示词手册

> **文档定位**：本手册为你提供 **M9 最终影像收口** 所需的全部 6 支 Google Flow CG 视频交付清单、技术硬规范、风格防走偏提示词以及每支 CG 对应的原画喂图清单、中英双语字幕时间轴和可直接复制使用的 Prompt。  
> **自动接入说明**：`CutscenePlayerController` 与 `BloodDebtM9Setup` 已完整上线。在 `.mp4` 就位前，游戏自动使用设定原画 Ken Burns 动态运镜＋实时双语字幕兜底运行；将下方任意一支或多支 `.mp4` 放入指定目录后，即可一键无损升级为高清视频 CG。

---

## 1. 交付文件清单与技术规格总表

- **目标存放目录（精确路径）**：`unity/Assets/_Project/Video/CG/`
- **统一视频编码与画面硬规范**：
  - **分辨率与比例**：`1920×1080`（16:9 横屏；若 Google Flow 导出为 `1280×720` 16:9 亦可自动全屏适配）
  - **封装与编码**：**H.264 `.mp4`**（`yuv420p`），帧率 **`24fps` 或 `30fps`**（严禁 VP9 / AV1 / HEVC Alpha，确保 macOS 与 Windows 双端原生硬解零兼容问题）
  - **画面禁文字原则**：**严禁在视频中烘焙任何文字、台词、标题或水印**！运行时由 Unity 按语言设置实时从 `LocalizationTableSO` 叠加中/英双语字幕与 `speakerColor`
  - **音轨建议**：静音导出，或仅保留极微弱雨声/火光底噪；主配乐、重击音效与语音均由 Unity `AudioDirector` 统一混合控制

| 序号 | `CutsceneId` | 精确输出文件名 | 建议时长 | 循环模式 | 触发时机与播放场景 | 游戏内对齐 `CutsceneScriptSO` 资产 |
| :-: | :--- | :--- | :-: | :-: | :--- | :--- |
| **00** | `MenuLoop` | `cg_menu_loop.mp4` | `6–8s` | 无缝循环 (`loop=true`) | `MainMenu` 标题界面动态背景（及「记忆回廊」） | `CG_00_MenuLoop.asset` |
| **01** | `Opening` | `cg_opening.mp4` | `6.5–8s` | 单次播放 | 新局开场序幕 / 「记忆回廊」重温 | `CG_01_Opening.asset` |
| **02** | `Act2Fortress` | `cg_act2_fortress.mp4` | `6–7s` | 单次播放 | 第一幕通关祭坛后 $\rightarrow$ 进入第二幕「血染要塞」转场 | `CG_02_Act2Fortress.asset` |
| **03** | `Act3Crypt` | `cg_act3_crypt.mp4` | `6–7s` | 单次播放 | 第二幕通关祭坛后 $\rightarrow$ 进入第三幕「炼金地窖」转场 | `CG_03_Act3Crypt.asset` |
| **04** | `EndingNormal` | `cg_ending_normal.mp4` | `6.5–8s` | 单次播放 | 常规难度（Oath 0–IV）通关第三幕后结局演出 | `CG_04_EndingNormal.asset` |
| **05** | `EndingTrue` | `cg_ending_true.mp4` | `6.5–8s` | 单次播放 | **Blood Oath V** 最高厄兆通关后真结局演出 | `CG_05_EndingTrue.asset` |

> **提示**：当前 `CutsceneScriptSO` 中的字幕时间戳均设为 **`6.0s–6.5s`**，建议 Google Flow 直接以 **`6s–8s`** 单段生成（如 `8s`），镜头呼吸与情感节奏最贴合，后续我也会按实测视频总长微调每条字幕的 `startSec / endSec`。

---

## 2. Google Flow 统一风格锚点与负向约束（全片通用）

在生成每一支视频时，建议将以下两段固定后缀追加到 Prompt 中（或填入 Google Flow 的 Style / Negative 栏），防止模型漂移成维多利亚蒸汽朋克或日系霓虹风：

### A. 统一正向风格锚点（追加在每条主 Prompt 末尾）
```text
Style: Late medieval dark fantasy gothic chiaroscuro illustration in motion, hand-inked dark painterly pixel-detailed texture, moody rain and drifting ash, cold slate blue moonlight contrasted with warm amber lantern glow and deep crimson blood accents, dramatic slow cinema camera movement, 16:9 widescreen, high contrast silhouette readability.
```

### B. 统一负向约束（Negative Prompt / Do Not Include）
```text
No text, no subtitles, no watermark, no logos, no Victorian top hats, no steampunk gears or brass goggles, no modern guns or neon cyberpunk lights, no bright anime saturation, no frame borders, no split-screen.
```

### C. 双帧控场工作流建议（First Frame $\rightarrow$ Last Frame / Reference Images）
1. 在 Google Flow 中优先使用 **Image-to-Video / Reference-to-Video（多图参考）** 模式，直接把下表列出的只读原画拖入参考槽，可最大限度锁定莫德凯的大檐帽、青铜提灯与佛耶戈的黑红战袍轮廓。
2. 如需更稳的运镜，可在图像工具把两张参考图微合成首帧与尾帧后，使用 **`First Frame -> Last Frame`** 过渡生成 `6–8s` 视频，画面不会崩坏。

---

## 3. 6 支 CG 逐条参考原画、字幕时间轴与可直接复制 Prompt

---

### CG 00 · 主菜单动态封面（`cg_menu_loop.mp4`）

- **播放与解锁**：启动游戏进入主菜单即循环展示，默认已解锁于「记忆回廊」。
- **喂给 Google Flow 的参考原画（只读路径）**：
  - `design/raw_assets/environments/t01_outer_wall/env_t01_outer_wall_far.jpg`
  - `design/raw_assets/characters/mordecai/refs/mordecai_ref_side_profile.jpg`
  - `design/raw_assets/characters/viego/refs/viego_ref_side_profile.jpg`
- **游戏内双语字幕**：无对话字幕（纯氛围背景循环）；「记忆回廊」标题为 *《血夜残碑 · 主幕景》 / Title Vigil · Rain Over Carstein*。
- **分镜说明（`6–8s` 无缝循环）**：暴雨夜古堡城垛边缘，莫德凯披风猎猎作响，单手稳持散发温暖琥珀微光的青铜提灯望向远方高塔；背景雨雾暗影中隐约浮现一缕暗红血雾与破碎王冠的半透明幽影；轻微缓慢推近与无缝呼吸晃动（尽量保证首尾光影与人物姿态接近，便于无痕循环）。
- **可直接复制的 Google Flow Prompt**：
```text
Seamless looping 16:9 dark gothic animation. On the edge of a rain-swept medieval castle battlement at midnight, the lone hunter Mordecai from the reference image stands in three-quarter silhouette, dark cloak billowing in the storm wind, holding an ornate bronze oil lantern casting flickering warm amber light on wet stone. Behind him in the cold slate-blue rain mist and towering gothic spires, the translucent crimson spectral silhouette of the Blood King Viego with a shattered crown faintly shimmers and dissolves into red mist particles. Heavy diagonal rain falls continuously, subtle slow breathing camera motion suitable for a seamless loop. Late medieval dark fantasy gothic chiaroscuro illustration in motion, hand-inked dark painterly pixel-detailed texture, moody rain and drifting ash, cold slate blue moonlight contrasted with warm amber lantern glow and deep crimson blood accents, 16:9 widescreen, no text, no subtitles, no Victorian top hats, no steampunk.
```

---

### CG 01 · 开场序幕 · 圣银封血瓶（`cg_opening.mp4`）

- **播放与解锁**：新开战局序幕（及「记忆回廊」默认解锁）。
- **喂给 Google Flow 的参考原画（只读路径）**：
  - `design/raw_assets/environments/t01_outer_wall/env_t01_outer_wall_bg_wall.jpg`
  - `design/raw_assets/characters/mordecai/anchors/mordecai_anchor_lantern_slam.jpg`
  - `design/raw_assets/characters/mordecai/anchors/mordecai_anchor_shoot_recoil.jpg`
  - `design/raw_assets/characters/viego/anchors/viego_anchor_blood_dash.jpg`
- **游戏内叠加双语字幕时间轴**（由 Unity 实时渲染，视频画面请勿加字）：
  - `0.2s – 3.2s`（莫德凯，骨白字）：`「所有人，都得死。」` / *"Every last one of them dies tonight."*
  - `3.4s – 6.4s`（佛耶戈，猩红字）：`「多美妙的恨意……带我走进那座回廊吧，猎人，我的王后伊苏尔德还等在血泊里。」` / *"What exquisite hatred... Carry me into those halls, hunter. My queen, Isolde, still waits in the blood."*
- **分镜说明（`6.5–8s` 两拍递进）**：
  - 前半段（`0–3.5s`）：暴雨夜外城重型铁闸轰然砸落锁死退路，火光与猩红血滴溅在湿冷石砖上；莫德凯冷峻转身，将手中圣银封血瓶猛然击碎点燃青铜提灯。
  - 后半段（`3.5–8s`）：镜头特写切入猛燃起来的琥珀灯罩——玻璃灯壁之中赫然倒映出佛耶戈冷笑的双眸与一闪而过的猩红爪影，紧接着提灯猎人拔出黑火药燧发铳蓄势迈步。
- **可直接复制的 Google Flow Prompt**：
```text
Dramatic 16:9 gothic dark fantasy cutscene in two beats. Beat one: in a pouring medieval storm beside wet stone castle arches, a massive rusted iron portcullis slams shut in sparks and mud; the hunter Mordecai crushes a small silver blood vial against his bronze lantern, igniting an intense amber flame. Beat two: the camera pushes swiftly into an extreme close-up of the glowing lantern glass, where the crimson spectral face and cold glowing eyes of the Blood King Viego appear inside the flame, grinning as crimson blood embers swirl outward and Mordecai cocks his dark steel flintlock pistol ready for slaughter. Late medieval dark fantasy gothic chiaroscuro illustration in motion, hand-inked dark painterly pixel-detailed texture, moody rain and drifting ash, cold slate blue moonlight contrasted with warm amber lantern glow and deep crimson blood accents, dramatic slow cinema camera movement, 16:9 widescreen, no text, no subtitles, no steampunk.
```

---

### CG 02 · 第二幕转场 · 血染钟楼回廊（`cg_act2_fortress.mp4`）

- **播放与解锁**：通关第一幕圣油祭坛、踏入第二幕「血染要塞」时自动播放，并解锁于「记忆回廊」。
- **喂给 Google Flow 的参考原画（只读路径）**：
  - `design/raw_assets/environments/t02_blood_fortress/env_t02_blood_fortress_far.jpg`
  - `design/raw_assets/environments/t02_blood_fortress/env_t02_blood_fortress_mid.jpg`
  - `design/raw_assets/environments/t02_blood_fortress/env_t02_blood_fortress_bg_wall.jpg`
  - `design/raw_assets/characters/viego/refs/viego_ref_turnaround.jpg`
- **游戏内叠加双语字幕时间轴**：
  - `0.2s – 2.9s`（王后回响，鎏金字）：`“百年前的钟楼回廊仍在淌血……康拉德把她的名字刻成了禁令。”` / *"The belfry cloister still bleeds after a century... Konrad carved her name into a curse."*
  - `3.1s – 5.9s`（佛耶戈，猩红字）：`佛耶戈低笑：「那就拆了他的钟楼，一寸一寸找回来。」` / *Viego whispers: "Then tear down his towers, stone by bloodstained stone."*
- **分镜说明（`6–7s`）**：镜头穿过布满斩痕的破碎木铁大门，推入血月映照的宏伟钟楼回廊，猩红挂毯与巨型齿轮暗影无风自动；短暂的悲伤红光幻象里闪过王后伊苏尔德（白衣虚影＋发簪）跌倒的一瞬记忆，紧接着一只狰狞的猩红血爪从前景横挥撕碎残影、直指深处祭坛。
- **可直接复制的 Google Flow Prompt**：
```text
Dark gothic 16:9 transition cutscene. The camera glides forward through shattered wooden fortress gates into a towering crimson stone belfry cloister bathed in blood-red moonlight through tall lancet arched windows, tattered crimson banners swaying gently in shadow. In the drifting red light at the center of the stone corridor, a brief ethereal ghostly mirage of a fallen queen in pale torn silk briefly flickers like an echo of memory—before Viego's clawed crimson spectral arm sweeps cleanly across the foreground, shattering the mirage into glowing blood embers as dark stone bells loom deeper down the hall. Late medieval dark fantasy gothic chiaroscuro illustration in motion, hand-inked dark painterly pixel-detailed texture, moody rain and drifting ash, cold slate blue moonlight contrasted with deep crimson blood accents and dim amber firelight, 16:9 widescreen, no text, no subtitles, no Victorian or steampunk goggles.
```

---

### CG 03 · 第三幕转场 · 幽绿炼金禁窖（`cg_act3_crypt.mp4`）

- **播放与解锁**：通关第二幕圣油祭坛、深入第三幕「炼金地窖」时自动播放，并解锁于「记忆回廊」。
- **喂给 Google Flow 的参考原画（只读路径）**：
  - `design/raw_assets/environments/t03_alchemical_crypt/env_t03_alchemical_crypt_far.jpg`
  - `design/raw_assets/environments/t03_alchemical_crypt/env_t03_alchemical_crypt_mid.jpg`
  - `design/raw_assets/characters/mordecai/refs/mordecai_ref_turnaround.jpg`
  - `design/raw_assets/enemies/blood_priest/refs/blood_priest_ref_side_profile.jpg`
- **游戏内叠加双语字幕时间轴**：
  - `0.2s – 2.9s`（莫德凯，骨白字）：`“螺旋石阶尽头是瓦莱里乌斯的圣银封棺——提灯也快饮饱了血。”` / *"At the bottom lies Valerius's silver seal—and the lantern thirsts for one last debt."*
  - `3.1s – 5.9s`（旁白/誓言，鎏金字）：`莫德凯拉紧燧发击锤：「十步之内，圣银必穿胸膛。」` / *Mordecai cocks his flintlock: "Ten paces. Silver answers steel."*
- **分镜说明（`6–7s`）**：镜头俯瞰并沿湿滑潮暗的螺旋石阶急遽下沉，深入笼罩着幽绿磷火与悬浮铁笼的地下炼金禁窖；石棺角落散落着被巨力扯断的圣银长钉与铁链；前景左侧莫德凯持稳火铳，大拇指干脆拉下黑火药击锤，一粒亮金火药火星与青铜灯火同时在绿雾中亮起。
- **可直接复制的 Google Flow Prompt**：
```text
Moody 16:9 descent cutscene. The camera descends smoothly down slick spiral stone steps into a subterranean alchemical crypt illuminated by eerie pale emerald phosphor mist, hanging iron cages, stone sarcophagi, and shattered glass alchemy flasks leaking faint green vapor. Heavy snapped silver chains lie around an ancient stone seal at the far end of the vault. In the foreground silhouette, the hunter Mordecai raises his heavy medieval black-powder flintlock pistol and deliberately pulls back the hammer with a tiny bright amber spark, emerald crypt fog swirling around his dark coat and glowing lantern. Late medieval dark fantasy gothic chiaroscuro illustration in motion, hand-inked dark painterly pixel-detailed texture, chiaroscuro lighting, emerald phosphor haze mixed with amber lantern glow, 16:9 widescreen, no text, no subtitles, no modern firearms.
```

---

### CG 04 · 常规结局 · 残灯永夜（`cg_ending_normal.mp4`）

- **播放与解锁**：在 `Oath 0–IV` 下击败第三幕最终首领康拉德并完成结局祭坛结算时播放，并解锁于「记忆回廊」。
- **喂给 Google Flow 的参考原画（只读路径）**：
  - `design/raw_assets/characters/mordecai/refs/mordecai_ref_side_profile.jpg`
  - `design/raw_assets/characters/viego/refs/viego_ref_side_profile.jpg`
  - `design/raw_assets/environments/t03_alchemical_crypt/env_t03_alchemical_crypt_bg_wall.jpg`
  - `design/raw_assets/enemies/blood_knight/refs/blood_knight_ref_side_profile.jpg`
- **游戏内叠加双语字幕时间轴**：
  - `0.2s – 3.2s`（莫德凯，骨白字）：`“瓦莱里乌斯与康拉德伏诛了，但玻璃灯罩里的眼神还未闭上……”` / *"Valerius and Konrad have fallen, yet the eyes behind the lantern glass refuse to close..."*
  - `3.4s – 6.4s`（佛耶戈，猩红字）：`「别熄灯，莫德凯。真正的长夜才刚刚开始。」` / *"Keep the flame lit, Mordecai. The longest night has only begun."*
- **分镜说明（`6.5–8s`）**：战斗平息后的地窖残垣前，散落着断裂的黑铁大剑与教廷圣银残片；浑身染血疲惫的莫德凯在碎石台阶前缓缓单膝跪地，将微微震颤的青铜提灯高举向阴霾天空；灯罩内本应消散的火焰突然再次化作深红漩涡，佛耶戈的暗影披风冷冷将他裹住，暗示二人未尽的共生漫漫长夜。
- **可直接复制的 Google Flow Prompt**：
```text
Tragic dark gothic 16:9 ending cutscene. Amid ruined stone pillars and broken iron greatswords scattered across a dark crypt altar, the battered cloak-torn hunter Mordecai slowly kneels onto one knee beside shattered silver armor fragments, raising his dented bronze oil lantern into the cold mist. For a heartbeat the flame dims, then erupts inside the glass into a fierce swirling crimson vortex as Viego's spectral dark-crimson shadow unfurls silently from the lantern, wrapping over Mordecai's shoulders while cold rain begins falling anew. Slow pull-back camera leaving both intertwined silhouettes under endless night. Late medieval dark fantasy gothic chiaroscuro illustration in motion, heavy chiaroscuro, crimson and cold ash-blue palette, 16:9 widescreen, no text, no subtitles.
```

---

### CG 05 · 真结局 · 血债终偿（`cg_ending_true.mp4`）

- **播放与解锁**：在 **Blood Oath V（血誓 V 满厄兆）** 下成功击败第三幕终局后播放，并解锁于「记忆回廊」。
- **喂给 Google Flow 的参考原画（只读路径）**：
  - `design/raw_assets/characters/viego/refs/viego_ref_side_profile.jpg`
  - `design/raw_assets/characters/mordecai/refs/mordecai_ref_side_profile.jpg`
  - `design/raw_assets/props/prop_sacred_altar_idle.jpg`
  - `design/raw_assets/environments/t01_outer_wall/env_t01_outer_wall_far.jpg`
- **游戏内叠加双语字幕时间轴**：
  - `0.2s – 3.2s`（旁白/王后余晖，鎏金字）：`“卡斯坦因最后的冠冕化作微尘，她的发簪不再冰冷。”` / *"Carstein's last crown turns to ash; her silver hairpin grows warm once more."*
  - `3.4s – 6.4s`（莫德凯，骨白字）：`莫德凯吹灭提灯，独自走向久违的黎明：「债已清，安息吧，陛下。」` / *Mordecai exhales the flame and steps into dawn: "The debt is paid. Rest now, my King."*
- **分镜说明（`6.5–8s`）**：血月散去，第一线冷金色破晓微光刺破残破古堡穹顶；原本疯狂凶戾的佛耶戈身影静静停在圣坛光柱下，染血王冠碎片化成金色与微红光尘随风散尽，露出一枚落在石台上的素雅银发簪；莫德凯低头凝视，轻吐一口气首次真正吹灭手中的青铜提灯，灯芯最后一缕白烟袅袅升起，只留他独自迎着黎明薄雾走出敞开的石门。
- **可直接复制的 Google Flow Prompt**：
```text
Bittersweet poetic dark fantasy 16:9 true-ending cutscene. Storm clouds part above a ruined gothic castle altar as the very first pale cold-gold dawn sunlight pierces down through broken arches. In the beam of dawn light, the spectral crimson Blood King Viego slowly lowers his clawed hands and dissolves peacefully into floating golden and faded rose embers, leaving only a delicate silver hairpin resting on clean wet stone. Watching quietly, the weary hunter Mordecai opens the glass hatch of his bronze lantern and gently exhales to extinguish the flame for good—a thin curl of white smoke rises as he turns alone and walks calmly out through the open archway toward the pale morning mist. Late medieval dark fantasy gothic painterly chiaroscuro illustration in motion, emotional contrast from deep night to pale dawn, 16:9 widescreen, no text, no subtitles.
```

---

## 4. 交付与一键自动接入流程

当你从 Google Flow 生成并下载完 `.mp4` 后（支持先交付其中 1–2 支，也支持一次性交付全套 6 支）：

1. 将视频重命名为第 1 节表格中的**精确文件名**，放入：
   - `/Users/wenhao/Workspace/ECE3200/Blood Debt/unity/Assets/_Project/Video/CG/`
2. 在对话中告诉我**“CG 文件已放入”**（或你更新了哪几支）。我会立即执行以下自动接入步骤（无需再改业务代码）：
   - 核验视频编码与精确时长，按每支视频的实际长度微调 `CutsceneScriptSO` 字幕时间戳；
   - 运行 `BloodDebtM4Setup.BuildAll()` 自动扫描绑定 `Assets/_Project/Video/CG/*.mp4` 至 `CG_00..05_*.asset`；
   - 跑通全套 EditMode / PlayMode 测试与双端（macOS `.app` + Windows `.exe`）商业发行版打包！
