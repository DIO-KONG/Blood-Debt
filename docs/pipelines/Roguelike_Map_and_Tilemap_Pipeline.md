# 08 肉鸽地图架构与 AIGC + CV 拓扑切砖全流程工程方案

> **文档定位**：本文件为《血债》（*Blood Debt*）地图子项目的**总控工程架构书与 Google Flow 素材需求清单**。针对传统免费 `16×16` 像素包“画风割裂、比例失调、廉价撞脸”的痛点，正式确立 **「Nano Banana 2.1 正交母板生成 $\rightarrow$ Python CV 无缝缝合与双档降采样 $\rightarrow$ 四象限 47-RuleTile 拓扑合成 $\rightarrow$ 语义区块校验与 Unity 6 动态拼接」** 的全栈自研地图方案。  
> **关联文档**：[`../gdd/02_Gameplay_Level_and_Roguelike.md`](../gdd/02_Gameplay_Level_and_Roguelike.md) · [`../gdd/04_Unity_Art_and_Rendering_Pipeline.md`](../gdd/04_Unity_Art_and_Rendering_Pipeline.md) · [`Sprite_Sheet_Pipeline.md`](Sprite_Sheet_Pipeline.md) · [`HD_Continuous_Pixel_Rework_Guide.md`](HD_Continuous_Pixel_Rework_Guide.md) · [`../archive/art_production/03_Map_and_Lighting.md`](../archive/art_production/03_Map_and_Lighting.md) · [`../archive/art_production/04_AIGC_Prompt_Bible.md`](../archive/art_production/04_AIGC_Prompt_Bible.md)

---

## 0. 当前施工进度看板（Progress Status）

| 工程阶段 | 核心交付物与路径 | 当前状态 | 关键核验指标 |
| :--- | :--- | :---: | :--- |
| **Phase 0：AIGC 原始母图收集** | `design/raw_assets/{props,environments}/` 共 **23 张静态原图**（其中三主题 `far`/`mid` 视差层已拓宽至 **`21:9` (`1584×672`)**） | ✅ **已完成** | 23/23 全数到位 |
| **Phase 1：Tilemap 与角色 HD 连续返工** | [`tools/build_tilesets.py`](../../tools/build_tilesets.py) + [`design/tilesets/`](../../design/tilesets/tileset_manifest.json)（`81` 份 **HD `64×64 @ PPU=64`** 地图资产）；同步升级 [`design/spritesheets/`](../../design/spritesheets/pipeline_manifest.json) 全 8 实体为 **HD Continuous `128px @ PPU=64`** + [`BloodDebtSpriteSheetImporter.cs`](../../tools/unity/BloodDebtSpriteSheetImporter.cs) `maxTextureSize=8192` | ✅ **已完成（HD 返工验收通过，当前暂停点）** | `empty_cells=0`，`bg/fg` 明度比 `0.37–0.43`，`1×2u` 门/`1×0.75u` 宝箱/无顶外城/`0.5×` 暗墙已核验 |
| **Phase 2：肉鸽语义房间蓝图与验图** | [`design/maps/chunks/`](../../design/maps/chunks/)（`21` 个区块）+ [`tools/validate_map_chunks.py`](../../tools/validate_map_chunks.py) | ✅ **已完成（M1 验收通过）** | `21/21` 区块 & `3` 条 `196u` 主题串联均零报错通过（最大血包间距 `12–13u <= 14u`） |
| **Phase 3A：Unity 6 地图资产与区块预制体导入** | [`tools/unity/BloodDebtMapImporter.cs`](../../tools/unity/BloodDebtMapImporter.cs) | ✅ **已完成（M1 验收通过）** | 3 主题 47-RuleTile（`27/27` 3×3 `GetSprite` 实测全绿）、3 Palettes、3 交互件、21 Chunk Prefab |
| **Phase 3B：运行时肉鸽拼接与交互逻辑** | `Scripts/Level/{ChunkStitcher,ParallaxController,DestructibleDoor,HunterChest,SacredAltar}.cs` | 🔜 **M2/M3 排期** | 见 [`05_Development_Roadmap.md`](../gdd/05_Development_Roadmap.md) |

---

## 1. 方案总纲：为什么用「AIGC 母板 + CV 拓扑切砖」替代免费像素包？

### 1.1 现成免费像素包与传统 AI 直出图集的双重死穴
1. **免费开源像素包（如常规 `16×16` 哥特包）的三大硬伤**：
   - **画风断层**：免费包多为复古抖动柔边像素，而本项目已产出的 8 实体 276 帧角色图集为**硬派黑墨勾线 + 低饱和平涂赛璐珞像素风**，同屏拼合会出现严重的“贴牌感”。
   - **世界比例失调**：角色采用 `64px @ PPU=32`（或升档 `128px @ PPU=64`），`16×16` 素材强行放大后砖块变成粗糙大积木，精细度与角色完全脱节。
   - **高度同质化**：课程评审中极易一眼认出常见 itch.io 免费地牢砖块。
2. **直接让 AIGC 生成“47 格完整 Tilemap 图集”的工程陷阱**：
   - 任何图像生成模型都**无法做到跨网格亚像素级对齐**——若让 AI 直接画一张包含 47 个边缘块的图集再做机械网格裁切，相邻砖块拼接时必然出现 `1–3px` 的砖缝错位、边缘色差与网格黑线。

### 1.2 核心破局思路：把审美交给 AIGC，把接缝拓扑交给确定性 CV
我们将“纹理美术创作”与“几何无缝拓扑”彻底解耦：
- **Google Flow（Nano Banana 2.1）只画它最擅长的 4 类高成功率母板**（通过统一纯文本画风锚点锁定黑墨描边粗细与低饱和赛璐珞质感，**严禁挂载人物参考图**，彻底杜绝场景里混入角色剪影或非预期物件）：
  1. **满幅正交砌石母板（`1:1`）**：提供高细节、无透视的中世纪石砖内部肌理；
  2. **绿幕悬浮方石母块（`1:1` `#00FF00`）**：提供顶面压顶青石板、左右隅石立边与底部拱石底边的四向边缘轮廓；
  3. **绿幕分离结构/装饰套件（`16:9` `#00FF00`）**：提供单向木铁跳台、吊链、地刺、核心交互物与主题标志性装饰物；
  4. **宽幅视差远景与中景（`21:9` 宽银幕）**：提供占画面 70% 情绪权重的宏大中世纪古堡纵深（原生 `1584×672`，切分输出 `672×288 @ PPU=32` / `1344×576 @ PPU=64`）。
- **本地 Python CV 工厂（`tools/build_tilesets.py`）接管全部严苛几何工序**：
  - 用 **2D 最短路径砖缝切割（Graph-Cut Seam Quilting）** 消除一切周期接缝；
  - 用 **双网格四象限微块合成（Dual-Grid Quadrant Synthesis）** 从母板与四向边缘确定性拼出 **100% 严丝合缝的 47 张标准 `RuleTile` 地形砖 + 16 张无缝随机内砖**；
  - 复用 `06` / `07` 号管线的**护线降采样、CIELAB 主色盘量化与砖缝凹陷切线法线（`_NormalMap`）生成**。

### 1.3 双分辨率零返工世界尺寸契约（已锁定 HD 连续像素基线）
整套地图工程锁死 **`1 Grid Cell ≡ 1.0 × 1.0 Unity World Unit`**（恰好等于主角站高 `2.0 Units` 的一半，对标《死亡细胞》黄金头身砖块比）；经视觉验片，**当前项目正式切换并产出 `hd_continuous`（`PPU=64`）为主基准**：

| 规格维度 | 当前正式基线：**`hd_continuous`（HD 连续像素）** | 备选回退档：`low_discrete`（低清离散像素） | Unity 世界物理尺寸（不变量） |
| :--- | :---: | :---: | :---: |
| **基础地形单格尺寸** | **`64 × 64 px`**（`2×` 母版 `128×128` 降采样，36 色） | `32 × 32 px`（`3×` 母版 `96×96` 降采样，24 色） | **`1.0 × 1.0 Unit`** |
| **纹理与角色 `PPU`** | **`64`**（角色站高 `128 px`） | `32`（角色站高 `64 px`） | 严格锁定 **`1.0 Unit = PPU`** |
| **推荐正交相机参考视口** | **`960 × 540`**（`1080p` 整 `2×`）或 **`1280 × 720`** | `480 × 270` 或 `640 × 360` | 同屏可见 **`15×8.4` ~ `20×11.25` 格** |
| **可撞碎重木门尺寸** | **`64 × 128 px`**（纵向铆钉保真裁剪拼接，居中对齐门洞） | `32 × 64 px` | **`1.0 × 2.0 Units`**（严丝合缝封堵 2 格高门洞） |
| **猎人宝箱 / 圣油祭坛** | **`64 × 48 px`**（开箱 `64×64`） / `192 × 192 px` | `32 × 24 px` / `96 × 96 px` | **`1.0 × 0.75 Units`** / **`3.0 × 3.0 Units`** |
| **`BgWall` 模块砖瓦密度** | 平铺砖 **`2×` 密度** + 拱窗/壁龛模块 **`128 × 128 px` (`2×2`)** | 平铺砖 `2×` 密度 + 模块 `64 × 64 px` (`2×2`) | **`2.0 × 2.0 Units`**（旧版 `4×4` 缩小一半） |

> **零返工收益**：后期若执行 `--profile hd_continuous` 升档，仅需重新生成高清 `64×64` 砖块图集并刷新 `RuleTile`，**所有已做好的肉鸽房间模板、碰撞体、刷怪点与跳跃距离一字不改**。

---

## 2. 肉鸽关卡拓扑架构与空间度量学（服务「双重死局」博弈）

### 2.1 单向推进双层分流结构（拒绝迷宫折返跑与锁门刷怪）
在《血债》机制下，佛耶戈每秒持续失血（$D_{\text{drain}} = 4.5\% + 0.45\% \times N$），任何“死胡同折返找钥匙”或“清空房间才开门的空档等待”都会直接判处狂暴态死刑。因此地图采用**有向无环单向推进区块流（Forward-Biased Chunk Stream）**，并在每个战斗区块内部构建**上下双层策略分流**：

```text
[上层：莫德凯贪婪做局线]   ── 单向跳台攀爬 ──▶ 高台火铳手/血祭司驻守 ──▶ 【猎人专属宝箱 C】(圣物/弹药/金币 + 叠血债)
                                  ▲                                              │
                                  │ (未摔灯前下层被捷径木门阻隔，或主动上爬贪资源)     ▼ (跳落汇入主干道)
[下层：佛耶戈失血狂飙线] ══▶ [起点端口] ══▶ 血奴杂兵群(移动血包) ══▶ 【裂纹捷径木门 D】(冲刺破门 0.8s 慢放) ══▶ [出口端口]
```

### 2.2 单关 7 区块心流编排与三主题递进
每座中世纪主题关卡由随机抽取的 **7 个标准化功能区块（Chunks）** 从左至右无缝拼接（单关总长约 `185–210 格`，单关通关时长 `75s–105s`；支持一键切换“单关速通演示模式”与“三主题完整肉鸽 Run 模式”）：

| 序号 | 区块槽位类型 | 尺寸包络（宽×高） | 模板池容量 | 核心空间结构与「莫德凯 vs 佛耶戈」战术定位 |
| :-: | :--- | :---: | :---: | :--- |
| **01** | **`Start_Porch`**<br>起点缓冲廊 | `18 × 14` | 每主题 1 个 | 安全出生点 + 标志性背景大景框（如外城暴雨绞刑场拱门），快速建立提灯动态法线光影第一印象。 |
| **02** | **`Combat_Fork_A`**<br>初阶双层分流房 | `30 × 18` | 池内 3 变体 | 下层布置 3–4 只血奴与首道捷径木门 `D`；上层单向跳台驻守 1–2 名教廷火铳手与 **1 号猎人宝箱 `C`**（稳步叠 `4–5` 层血债）。 |
| **03** | **`Greed_Vault`**<br>垂直贪婪抉择房 | `28 × 22` | 池内 3 变体 | 纵向三层脚手架结构 + 空中血蝠斥候俯冲干扰 + 地刺陷阱 `^`。顶层高风险放置**高价值宝箱 `C`**，考验猎人银弹控场与贪婪边界；若已变身佛耶戈则从底层一路横冲略过（触碰未开宝箱直接撞毁）。 |
| **04** | **`Bastion_Mid`**<br>重盾增幅防线房 | `34 × 18` | 池内 3 变体 | 正面由**圣银重盾卫兵**封路、后排高台配**猩红血祭司**施法增幅。逼迫莫德凯耗尽最后银弹或翻滚破局，自然将血债推过 **$N \ge 8$ 苏醒临界点**（UI 沸腾提示黄金摔灯时机）。 |
| **05** | **`Blood_Highway`**<br>必经破门狂飙廊 | `36 × 16` | 池内 2 变体 | 入口设**全走廊封锁型裂纹重木门 `D`**（莫德凯至此弹药见底，主动摔灯破门；若猎人撞门则弹出鲜明摔灯破门提示）。门后为连续两道慢放木门 + 密集血奴“能量豆血包链”，拉满疯王穿墙飙血爽感。 |
| **06** | **`Elite_Arena`**<br>守关精英决战厅 | `28 × 16` | 每主题 1–2 个 | 挑高无阻碍拱顶大厅（净高 `>= 8 格`），镇守 **`3.2 格` 高的重甲血骑** + 侧翼 2 只补血杂兵。低血债刮痧必死，高血债配合近战命中 `0.3s` 缓流正面撕碎精英。 |
| **07** | **`Altar_Sanctuary`**<br>终点圣油祭坛厅 | `22 × 16` | 每主题 1 个 | 庄重拱券圣所，中央矗立**圣油祭坛 `A`**。佛耶戈丝血扑入重燃提灯恢复人形、清空血债，弹出 **2 选 1 质变圣物 / 金币补给面板**，步入右侧雾门切入下一主题。 |

### 2.3 角色机动与关卡几何硬约束（Python 自动验图标准）
所有房间蓝图入库前，必须通过本地 Python 可达性与血线间距校验器检查：

| 度量项 | 硬性网格参数（`1 格 = 1 Unit`） | 设计依据 |
| :--- | :---: | :--- |
| **常规走廊净高 / 精英厅净高** | **`>= 5 格`** / **`>= 8 格`** | 主角站高 `2.0 格`、跳跃弧顶需余量；重甲血骑高 `3.2 格` 且挥巨剑上劈 |
| **垂直平台层高差（单跳 / 二段跳）** | 猎人常规层高 **`3 格`**；疯王专属高台 **`5 格`** | 莫德凯单段跳极限 `3.5 格`；佛耶戈二段跳极限 `6.0 格` |
| **水平断崖跨度** | 常规跳台间距 **`2–3 格`**；冲刺沟壑 **`5–6 格`** | 莫德凯助跑跳极限 `4 格`；佛耶戈空中血影冲刺 `6.5 格` |
| **标准门洞与拼接端口（Socket）** | 木门封堵口 **`1×2 格`**（对齐 `64×128 px` 木门）；房间衔接开口 **`5 格` 净高** | 门洞上下实墙紧贴锁死 2 格高缺口；区块左右边缘各封实墙 `>= 4 格` 杜绝黑边 |
| **露天不封顶与暗墙分隔铁律** | **Theme 01 外城禁止封顶**；室内 `.` 暗墙区必须有实墙立柱/门框与 `~` 视差厅隔开 | 避免高空砖顶压抑外城暴雨天空，同时杜绝暗墙在半空中生硬刀切截断远景 |
| **佛耶戈防断血怪物间距上限** | 主干道相邻血包怪/破门点水平间距 **`<= 14 格`** | 佛耶戈疾跑速度约 `10–12 格/秒`，确保两次击杀止血锁（`0.65s`）之间空跑不超过 `1.3s` |

---

## 3. AIGC + 降采样 + Tilemap 切分核心管线（`tools/build_tilesets.py`）

```mermaid
flowchart LR
    A["Google Flow 原图<br/>(母板 + 绿幕方石 + 套件 + 视差)"] --> B["Stage 1: 拓扑抠图 &<br/>Dijkstra 砖缝无缝缝合"]
    B --> C["Stage 2: 双网格四象限<br/>47-RuleTile 拓扑合成"]
    C --> D["Stage 3: 42% 暗墙压制 &<br/>8向 Fake AO 自动烘焙"]
    D --> E["Stage 4: 护线降采样(32/64px)<br/>+ CIELAB 主题色盘量化"]
    E --> F["Stage 5: 砖缝凹陷 + 压顶斜角<br/>切线法线图 (_NormalMap)"]
    F --> G["Unity 6 一键导入:<br/>RuleTile + Chunk Prefab"]
```

### 3.1 模块 A：实心砖墙无缝化与 47-RuleTile 四象限拓扑合成
仅需每个主题 **2 张 `1:1` 母图**（`terrain_fill` 实心砖墙 + `terrain_island` 绿幕九宫格方石），即可生成零接缝完整地形集：
1. **2D 环面最短路径砖缝缝合（Toroidal Graph-Cut Seam Quilting）**：
   - 裁去 `terrain_fill` 四周 `8%` 边缘暗角后缩放到 `4×4` 宏砖块母版尺寸（`3×` 超采样下为 `384×384 px`）。
   - 在重叠带内沿暗色砖缝寻找梯度能量最低的 **Dijkstra 最短切割路径**，使图像满足严格的上下周期连续（`y=0 ↔ y=H`）与左右周期连续（`x=0 ↔ x=W`），切分为 `16` 张可任意混排不重复的实心内砖。
2. **四向收口边带提取（4-Edge Trim Extraction）**：
   - 对 `terrain_island` 执行边界泛洪绿幕抠图与去绿溢色，提取顶面压顶青石带（厚 `28%`）、底面拱石带（厚 `22%`）、左右隅石立边（厚 `24%`）及 4 个保留自然凹凸黑墨外轮廓的外凸转角块，并对直线边带做 1D 周期无缝闭合。
3. **四象限微块合成 47 张标准 `RuleTile`（Dual-Grid Composition）**：
   - 任意 8 邻域地形块均可精确拆解为 `TL / TR / BL / BR` 四个半格象限（`16×16 px @ PPU=32`），每个象限仅有 **5 种局部拓扑态**（纯内砖、水平压顶/底边、垂直隅石边、外凸角、内凹折角）。
   - 脚本在超采样分辨率下按 Unity `com.unity.2d.tilemap.extras` 标准 **47 邻域掩码表**自动拼装全部 47 张边缘过渡砖，在压顶石与内砖交界处强化 `1px` 黑墨结构线，并在内凹角自动叠乘 `0.68×` 角落暗化。**相邻 Tile 共享完全一致的周期边界像素，从数学上根绝拼接缝隙**。

### 3.2 模块 B：近景背景墙明度压制、0.5× 密砖缩放与室内/镂空隔断（`.` vs `~`）
- **42%–44% 明度剥离与 0.5× 尺度铁律**：`bg_wall_plain_16` 将砖块尺度缩小至前景石砖的 **`0.5×`（`2×` 砖层密度）**，`bg_wall_panel_2x2` 将拱窗/花窗/壁龛模块同步缩小一半至 **`2×2` 格（`128×128 px @ PPU=64`）**，CIELAB 明度上限压制在前景压顶石砖的 **`37%–44%`**，并向各主题冷暗环境色温和偏移（外城深靛蓝 `#141B29`、要塞烟熏暗褐 `#211316`、地窖玄武铜绿 `#101E1B`），配合 24 色 HD 色盘消除暗部断带。
- **8 向假环境光遮蔽（Fake AO Overlay）**：脚本自动生成一套依附在实心墙体内侧边缘的半透明像素渐变黑边 Tile，铺设在背景墙与前景地形交界处，彻底消除 2D 砖墙的扁平贴纸感。
- **露天不封顶与立柱框景原则**：Theme 01（`t01_outer_wall`）作为露天城垛战场**顶部全敞开、不封顶砖且不做突兀的半截暗墙**，完整展现暴雨天空视差；Theme 02 / Theme 03 室内关卡中，凡使用 `.` 背景暗墙的封闭偏厅与 `~` 镂空大殿之间**必须使用实心石砌立柱或门框收口分隔**，严禁无框直切遮挡视差远景。

### 3.3 模块 C：单向平台视觉语法、连通域道具拆包与破门碎屑切片
1. **单向平台严格视觉区分**：**厚重石砖 = 100% 实心阻挡墙体；薄型铆钉橡木铁梁 = 100% 可下穿/上跳单向平台**。脚本从 `env_common_structural_kit.jpg` 自动切出单向平台 `[左托架 / 中段随机木板×3 / 右托架]` 3-Slice 横向 `RuleTile`、纵向无缝吊链与地面铁刺陷阱。
2. **绿幕 `1×4` 装饰套件自动连通域拆包**：对每主题的 `props.jpg`，脚本按 `#00FF00` 背景连通域自动分割出 4 件独立装饰物，校准底部接地或顶部悬挂轴心（Pivot），统一按人物比例缩放到目标像素尺寸。
3. **可撞碎重木门零视频积分物理碎屑方案**：除生成完好裂纹门 Sprite 外，脚本自动沿 `prop_wooden_door_cracked.jpg` 裂纹切出 **8 块带独立黑墨描边的碎木板与断铁箍子图**。佛耶戈冲刺撞门触发 `0.8s` 局部时间减速时，由引擎直接给 8 块碎木赋予向右爆散的慢动作旋转刚体与灰尘粒子（若额外提供了 `prop_wooden_door_shatter.mp4` 亦可直接叠加播放）。

### 3.4 模块 D：视差背景水平圆柱无缝修补与石砖立体法线生成
- **水平无限循环修补（Cylindrical Seam Healing）**：AI 生成的 `21:9`（`1584×672`）视差图左右边缘常有 `2–8px` 断层。脚本将其缩放到 `21×9` 逻辑格（`672×288 @ PPU=32` 或 `1344×576 @ PPU=64`）并附带 `10%–12%` 重叠带宽，在接缝带执行带 Alpha 轮廓惩罚的 **DP 最短梯度路径切割 + 柔化融合**，实现 **100% 零接缝无限横滚**。
- **建筑专用凹凸法线（`_NormalMap`）**：不同于角色圆顶法线，砖块法线将**暗黑砖缝识别为凹陷沟槽（`Height = 0`）**，将石块表面映射为粗糙微斜面，并把**可站立顶面青石板赋予强朝上法线分量（`+Y = 0.85`）**——莫德凯提灯走过或火铳击发瞬间，脚下每一块石砖缝隙与台阶边缘都会亮起真实的琥珀色立体火光。

---

## 4. Unity 6 URP 2D 场景渲染分层、光影控制与接管实施路线

### 4.1 场景 8 层标准渲染栈（Sorting Layers & Physics）

| 排序层级（由远及近） | 组件类型 | 视差系数 | 光照与物理职责 |
| :--- | :--- | :---: | :--- |
| `1. Parallax_Far` | 循环大图 Sprite | `0.10` | 极远景天象与巨构剪影；不受提灯局部光照影响，受闪电与狂暴全局色温控制 |
| `2. Parallax_Mid` | 绿幕抠空循环 Sprite | `0.35` | 中景石拱廊柱、绞刑架、巨钟齿轮与雾气透视层 |
| `3. Bg_Wall` | `Tilemap` | `1.00` | 室内 `42%` 低明度暗砖墙，挂载 `Sprite-Lit-Default` + `_NormalMap` |
| `4. Bg_Props_And_AO` | `Tilemap` + Sprites | `1.00` | 墙角 8 向 Fake AO 暗带、战旗/壁灯架/石棺装饰、高窗斜射体积光柱贴图 |
| `5. Terrain_OneWay` | `Tilemap` | `1.00` | 单向木铁跳台（`CompositeCollider2D` + `PlatformEffector2D`）及吊链装饰 |
| `6. Terrain_Solid` | `Tilemap` (`RuleTile`) | `1.00` | 47 格前景实心石墙与地刺层；高反差法线受光 + 主物理碰撞层 |
| `7. Gameplay_Actors` | Prefabs / Dynamic | `1.00` | 宝箱、裂纹重木门、圣油祭坛、持久飙血贴花池、脚底接触影、怪物与双形态主角 |
| `8. Fg_Weather_VFX` | Particle / Volume | `1.05` | 斜向像素暴雨 / 升腾火星灰烬 / 贴地炼金绿雾、刀光枪火 VFX、URP 后处理 Volume |

### 4.2 双形态地图光影戏剧切换（`MapLightingDirector`）
- **莫德凯 · 持灯压制态**：`Global Light 2D` 压低至冷暗 `0.20`；视觉焦点完全凝聚于莫德凯左手摇曳的琥珀色 `Point Light 2D`（开启法线受光，半径 `5.5 Units`）与墙面稀疏壁灯；火铳开火瞬间爆出 `0.06s` 高强度橘白瞬时点光，照亮整条石砌走廊的砖缝法线；Theme 01 每隔 `12–18s` 触发一次惨白闪电全屏剪影脉冲。
- **佛耶戈 · 狂暴接管态**：摔灯瞬间提灯暖光熄灭；全局光切为高反差冷紫暗红底光，平滑推满 `Berserk Global Volume`（随血量呼吸脉动的猩红暗角 Vignette + 红通道微 Bloom）；同时为视野内的敌人与**可撞碎木门 `D`** 激活鲜明猩红轮廓提示，并在屏幕右缘叠加指向终点圣油祭坛的血光脉冲指引。

### 4.3 地图项目接管后的四步交付计划（无需人工手摆砖块）
1. **✅ [已完成 · HD 返工] 资产洗版工厂（[`tools/build_tilesets.py`](../../tools/build_tilesets.py)）**：已将全部 23 张 Google Flow 原图转化为 [`design/tilesets/`](../../design/tilesets/tileset_manifest.json) 下的 81 份 **HD (`PPU=64`)** 资产：
   - `common/`：`prop_chest_{closed,opened,smashed}`（`64×48` / `64×64`，`1×0.75u`）、`prop_wooden_door_cracked`（`64×128`，`1×2u`）+ `8` 块物理碎片 `prop_wooden_door_debris`、`prop_sacred_altar_idle`（`192×192`）、`oneway_platform_sheet`（`5×1` 含独栋 `1×1`）、`chain_vertical_sheet`（`3×1`）、`floor_spikes_sheet`（`3×1`）、`bg_fake_ao_sheet`（`4×3`）及配套 `_normal.png`；
   - `t01_outer_wall/` · `t02_blood_fortress/` · `t03_alchemical_crypt/`：每主题包含 `terrain_ruletile_47`（`512×384`、`8×6`）、`terrain_fill_16`（`256×256`、`4×4`）、`bg_wall_plain_16`（`256×256`、`0.5×` 密砖）、`bg_wall_panel_2x2`（`128×128`、`2×2` 盲拱/花窗/壁龛模块）、`4` 件独立场景装饰 `props/*.png`、21:9 无缝纵深衰减视差 `parallax_{far,mid}.png`（`1344×576`）、配套 `_normal.png`；
   - `previews/`：`qa_common_kit.png`、三主题 `qa_*_tileset.png` 及含真实 **HD `1:1` 莫德凯像素帧（`128px @ PPU=64`）**、无顶外城/立柱室内隔离与模拟提灯法线渲染的 `qa_*_mock_room.png`。
2. **✅ [已完成 · M1] 结构化房间蓝图库与自动验图器（[`design/maps/chunks/`](../../design/maps/chunks/) + [`tools/validate_map_chunks.py`](../../tools/validate_map_chunks.py)）**：已建成覆盖三大主题 7 槽位的 **21 个**语义网格房间模板（`196u`/主题），并通过跳跃可达性、露天不封顶、立柱框景与佛耶戈血线间距（`<= 13u`）全绿校验。
3. **✅ [已完成 · M1] Unity 6 一键地图资产导入器（[`tools/unity/BloodDebtMapImporter.cs`](../../tools/unity/BloodDebtMapImporter.cs)）**：已导入三主题 47-`RuleTile`（实测 `27/27` 3×3 邻域命中）、`GridPalette`、3 个核心交互件预制体与全部 **21 个 `Chunk Prefab`**。
4. **🔜 [M2/M3 排期] 运行时肉鸽拼接与交互系统（`Scripts/Level/`）**：在 M2/M3 里程碑交付 `ChunkStitcher`、`ParallaxController`、`DestructibleDoor`（联动 `0.8s` 局部时间减速与碎木刚体）、`HunterChest` 与 `SacredAltar`。

---

## 5. 需提供的 Google Flow 素材需求清单与即用提示词

### 5.1 全局投喂规范与分批启动策略
- **生图模型**：全部为 **Nano Banana 2.1 静态图**（**零视频积分强制消耗**；若你想顺带生成 `04` 号文档 §5.1 的破门视频 `prop_wooden_door_shatter.mp4` 亦可兼容，不生成则直接走内置碎木刚体慢放方案）。
- **纯文生图画风锁定规范（严禁附带人物参考图）**：
  - **禁止上传 `mordecai_ref_side_profile.jpg` 或任何角色图作为参考**，避免模型在石墙、视差景或道具图中混入人物剪影、宽檐帽或提灯等无关元素。
  - 下方全部 23 条提示词均已内嵌统一的**纯文本画风锚点**（硬派中世纪哥特漫画粗黑墨线 + 2–3 阶低饱和平涂赛璐珞 + 无厚涂渐变 + 显式排除人物 `no characters, no people, no human figures`），后续还会经本地 Python 护线降采样与 CIELAB 色盘统一洗版，保证与角色 100% 同源融合。
  - **仅限同物/同材质可选参考**：绝大多数条直接 **零参考图纯文本直出**；仅在同物多态或同材质对齐时（如 `M-02` 可选附 `M-01` 宝箱图、`T*-04` 方石母块可选附对应的 `T*-03` 砌石母板图），按需挂载刚生成的非人物场景图即可。
- **最小启动门槛（强烈建议分批投喂）**：
  - **第一批（🔴 P0 必做，共 `11` 张图）**：`5` 张跨主题通用机制件 + `6` 张 Theme 01（雨夜外城）全套素材。**只要交齐这 11 张图，我即可立即启动完整切砖管线与肉鸽地图代码开发！**
  - **第二批（🟡 P1 扩展，共 `6` 张图）**：Theme 02（血染要塞回廊与钟楼）全套素材。
  - **第三批（🟢 P2 扩展，共 `6` 张图）**：Theme 03（地下炼金地窖与旧王陵）全套素材。（注：若后期冲刺时间紧张，P1/P2 地形也可由脚本基于 P0 几何做主题色盘洗版应急，随时支持真图热替换。）
- *(附注：`04` 号文档 §5.2 的 3 条 `#000000` 黑底招牌大招特效视频 `vfx_lantern_shatter.mp4` 等仍按原特效章节排期，不在此重复占号。)*

---

### 5.2 【🔴 P0 必做 · 批次一 A】跨三主题通用核心交互物与平台机关（共 5 张静态图）

#### `M-01` 猎人专属补给/圣物宝箱（闭合完好态）
- **比例**：`1:1` ｜ **参考图**：无（纯文生图）
- **保存路径**：✅ [`design/raw_assets/props/prop_chest_closed.jpg`](../../design/raw_assets/props/prop_chest_closed.jpg)
```text
Dark European late-medieval comic-book 2D game art style inspired by Hellboy and Darkest Dungeon, crisp uniform heavy black ink outlines, flat muted 2-to-3-step cel-shaded coloring, zero painterly airbrush gradients, zero photorealism. Single 2D orthographic side-view game prop (no characters, no people): a sturdy medieval iron-bound dark oak supply chest reinforced with a heavy tarnished brass lock plate and warm amber-gold metal corner straps so its silhouette stands out clearly in dark stone rooms, closed intact state. Flat diffuse neutral lighting, no floor shadow, no black ground line, isolated and centered with generous margin on a completely flat solid chromakey green background (#00FF00).
```

#### `M-02` 猎人宝箱交互后双态套件（左：猎人已开启空箱 ｜ 右：被佛耶戈撞碎残骸）
- **比例**：`16:9` ｜ **参考图**：无，或仅可选附 `M-01` (`prop_chest_closed.jpg`) 保同箱一致性（勿附人物图）
- **保存路径**：✅ [`design/raw_assets/props/prop_chest_aftermath.jpg`](../../design/raw_assets/props/prop_chest_aftermath.jpg)
- **审片要点**：左右两件之间必须留出干净 `#00FF00` 绿底间隔，互不粘连、无脚底黑线。
```text
Dark European late-medieval comic-book 2D game art style inspired by Hellboy and Darkest Dungeon, crisp uniform heavy black ink outlines, flat muted 2-to-3-step cel-shaded coloring, zero painterly gradients. Wide 16:9 horizontal 2D game prop sheet (no characters, no people) showing 2 completely separate non-overlapping states of a medieval iron-bound dark oak supply chest with tarnished brass straps, arranged side by side with wide solid #00FF00 green space between them. Left item: opened empty supply chest with its heavy lid swung open backward, dark empty interior. Right item: violently smashed and collapsed pile of broken dark oak planks, bent brass straps, and shattered lock wreckage lying low on the ground. Strict 2D orthographic side-view, no divider lines, no frames, flat diffuse neutral lighting, no floor shadow, no black ground line, completely flat solid chromakey green background (#00FF00).
```

#### `M-03` 可撞碎中世纪裂纹重木门（封堵 `1×4` 门洞高竖版）
- **比例**：`2:3`（竖幅） ｜ **参考图**：无（纯文生图）
- **保存路径**：✅ [`design/raw_assets/props/prop_wooden_door_cracked.jpg`](../../design/raw_assets/props/prop_wooden_door_cracked.jpg)
- **审片要点**：严格正侧面/正面直立高窄厚木门截面感，中部有明显结构裂纹，提示玩家可冲刺撞破。
```text
Dark European late-medieval comic-book 2D game art style inspired by Hellboy and Darkest Dungeon, crisp uniform heavy black ink outlines, flat muted 2-to-3-step cel-shaded coloring, zero painterly gradients. Single tall vertical 2D side-view destructible barrier prop (roughly 1:3.5 width-to-height ratio, no characters, no people): a heavy weathered medieval oak barricade door reinforced with rusted horizontal wrought-iron bands and large rivets, visibly cracked, splintered, and stressed across the middle planks to clearly signal breakability. Strict orthographic 2D game elevation, zero 3D perspective depth, flat diffuse neutral lighting, no floor shadow, no black ground line, isolated and centered with clean margin on a completely flat solid chromakey green background (#00FF00).
```

#### `M-04` 终点圣油祭坛（重燃提灯核心地标）
- **比例**：`1:1` ｜ **参考图**：无（纯文生图）
- **保存路径**：✅ [`design/raw_assets/props/prop_sacred_altar_idle.jpg`](../../design/raw_assets/props/prop_sacred_altar_idle.jpg)
```text
Dark European late-medieval comic-book 2D game art style inspired by Hellboy and Darkest Dungeon, crisp uniform heavy black ink outlines, flat muted 2-to-3-step cel-shaded coloring, zero painterly gradients. Single 2D orthographic side-view landmark interactive prop (no characters, no people): a solemn medieval carved dark stone pedestal topped with a heavy wrought-iron sacred oil brazier basin inlaid with tarnished silver runes, holding a calm warm amber-orange sacred flame in the bowl. Strong iconic symmetrical silhouette, flat diffuse neutral lighting, no floor shadow, no outer glow haze bleeding into background, no black ground line, isolated and centered on a completely flat solid chromakey green background (#00FF00).
```

#### `M-05` 跨关通用单向木铁跳台、吊链与铁地刺三合一结构件
- **比例**：`16:9` ｜ **参考图**：无（纯文生图）
- **保存路径**：✅ [`design/raw_assets/environments/common/env_common_structural_kit.jpg`](../../design/raw_assets/environments/common/env_common_structural_kit.jpg)
- **审片要点**：左（水平直木铁横梁）、中（垂直铁链）、右（一排朝上铁刺）三件彼此完全被纯绿底隔开，零透视倾斜。
```text
Dark European late-medieval comic-book 2D game art style inspired by Hellboy and Darkest Dungeon, crisp uniform heavy black ink outlines, flat muted 2-to-3-step cel-shaded coloring, zero painterly gradients. Wide 16:9 horizontal 2D side-view medieval platformer structural kit (no characters, no people) showing 3 completely separate, non-overlapping game elements arranged from left to right with wide solid #00FF00 green spacing between them. Strict 2D orthographic elevation, zero 3D perspective, zero receding top planes. Item 1 (left, wide horizontal beam): a straight flat thin horizontal one-way catwalk platform plank made of weathered dark oak timber reinforced with black riveted wrought-iron end brackets on both left and right ends. Item 2 (center, vertical chain): a straight vertical heavy rusted wrought-iron suspension chain with distinct dark ink links. Item 3 (right, hazard spikes): a straight horizontal row of six sharp upward-pointing rusted wrought-iron floor spikes mounted on a low dark iron base bar. No divider lines, flat diffuse neutral lighting, no drop shadow, no black ground line, completely flat solid chromakey green background (#00FF00).
```

---

### 5.3 【🔴 P0 必做 · 批次一 B】Theme 01：雨夜外城刑场与城垛（共 6 张静态图）

#### `T1-01` Theme 01 极远景视差层（暴雨乌云与巨型要塞剪影）
- **比例**：`21:9`（实收 `1584×672`，满幅无绿幕） ｜ **参考图**：无（纯文生图） ｜ **状态**：✅ 已收集并切分 (`672×288`)
- **保存路径**：✅ [`design/raw_assets/environments/t01_outer_wall/env_t01_outer_wall_far.jpg`](../../design/raw_assets/environments/t01_outer_wall/env_t01_outer_wall_far.jpg)
```text
Wide 16:9 horizontal seamless tileable 2D game parallax far background layer in a dark European late-medieval comic-book art style inspired by Hellboy and Darkest Dungeon, crisp dark ink silhouettes, flat muted layered cel-shaded tones, zero photorealism, no characters, no people, no human figures. Strict orthographic side-view, no foreground playable floor. Distant looming silhouette of a colossal medieval stone fortress and jagged battlements under heavy storm clouds, muted deep indigo-blue and wet dark slate-gray palette, faint pale distant lightning glow behind the towers, low-contrast atmospheric rain mist. Left and right edges match in horizon height for horizontal tiling.
```

#### `T1-02` Theme 01 中景建筑视差层（绿幕镂空：断拱、远景绞刑架与拒马）
- **比例**：`21:9`（实收 `1584×672`，上半部天空为 `#00FF00` 纯绿镂空） ｜ **参考图**：无（纯文生图） ｜ **状态**：✅ 已收集并切分 (`672×288`)
- **保存路径**：✅ [`design/raw_assets/environments/t01_outer_wall/env_t01_outer_wall_mid.jpg`](../../design/raw_assets/environments/t01_outer_wall/env_t01_outer_wall_mid.jpg)
```text
Wide 16:9 horizontal seamless tileable 2D game parallax midground architecture layer in a dark European late-medieval comic-book art style inspired by Hellboy and Darkest Dungeon, crisp heavy dark ink outlines, flat muted cel-shaded silhouettes, zero photorealism, no characters, no people, no human figures. Strict orthographic side-view, no foreground playable ground floor. Silhouetted ruined medieval outer castle wall arches, distant empty wooden gallows, tattered rain-soaked banners, and iron-spiked palisades shrouded in cold deep indigo-blue rain fog along the lower two-thirds of the frame. Muted low-brightness dark slate palette so foreground characters stand out clearly. Upper sky area isolated on a completely flat solid chromakey green background (#00FF00) for transparency, left and right edges aligned for horizontal tiling.
```

#### `T1-03` Theme 01 前景实心砌石母板（满幅正交城墙青石砖）
- **比例**：`1:1`（100% 满幅纹理，**无绿幕、无边框**） ｜ **参考图**：无（纯文生图）
- **保存路径**：✅ [`design/raw_assets/environments/t01_outer_wall/env_t01_outer_wall_terrain_fill.jpg`](../../design/raw_assets/environments/t01_outer_wall/env_t01_outer_wall_terrain_fill.jpg)
- **审片要点**：整张正方形必须 100% 填满正交石砖（从上到下约 10–12 层石砖），无天空、无地面、无四周黑框、无透视灭点。
```text
Full-frame edge-to-edge 2D orthographic medieval stone masonry texture filling 100% of the square canvas with zero borders, zero sky, zero floor, zero 3D perspective, no characters, no people. Dark European late-medieval comic-book 2D game art style inspired by Hellboy and Darkest Dungeon, crisp uniform heavy black ink mortar lines and flat muted 2-to-3-step cel-shaded stone coloring, zero painterly gradients. About 10 to 12 horizontal courses of wet weathered cold slate-gray and deep blue-gray ashlar castle stone blocks with deep crisp black ink mortar joints and occasional subtle chipped cracks, flat even diffuse neutral lighting across the entire canvas for seamless 2D game tile synthesis.
```

#### `T1-04` Theme 01 前景四向边缘收口母块（绿幕悬浮九宫格方石台）
- **比例**：`1:1`（`#00FF00` 绿幕居中） ｜ **参考图**：无，或仅可选附 `T1-03` (`env_t01_outer_wall_terrain_fill.jpg`) 对齐石色（勿附人物图）
- **保存路径**：✅ [`design/raw_assets/environments/t01_outer_wall/env_t01_outer_wall_terrain_island.jpg`](../../design/raw_assets/environments/t01_outer_wall/env_t01_outer_wall_terrain_island.jpg)
- **审片要点**：严格纯 2D 正面截面（不能画出顶面的 3D 透视斜顶面！），占画面约 75%，顶边为厚青石压顶板，左右为隅石立边，底边为粗糙拱石下沿。
```text
Dark European late-medieval comic-book 2D game art style inspired by Hellboy and Darkest Dungeon, crisp uniform heavy black ink outlines, flat muted 2-to-3-step cel-shaded coloring, wet cold slate-gray and deep blue-gray stone palette, zero painterly gradients, no characters, no people. Strict 2D orthographic side-view cross-section (zero 3D perspective, zero receding top plane, completely flat front elevation). A single thick square medieval stone platform block occupying roughly 75% of the canvas, centered and isolated on a completely flat solid chromakey green background (#00FF00) with clean green margin on all four sides. Top edge features thick heavy horizontal dressed flagstone coping slabs with subtle damp dark moss crevices forming a flat walkable rim; left and right vertical edges feature heavy chiseled cornerstone quoins with crisp dark ink stone contours; bottom edge features rough dark keystone underside blocks; interior filled with matching wet slate-gray stone masonry. Flat diffuse neutral lighting, no drop shadow, no black ground line.
```

#### `T1-05` Theme 01 近景背景暗墙母板（满幅正交低对比度盲拱内墙）
- **比例**：`1:1`（100% 满幅纹理，**无绿幕**） ｜ **参考图**：无（纯文生图）
- **保存路径**：✅ [`design/raw_assets/environments/t01_outer_wall/env_t01_outer_wall_bg_wall.jpg`](../../design/raw_assets/environments/t01_outer_wall/env_t01_outer_wall_bg_wall.jpg)
```text
Full-frame edge-to-edge 2D orthographic dark medieval background dungeon wall texture filling 100% of the square canvas with zero borders, zero 3D perspective, no characters, no people. Dark European late-medieval comic-book 2D game ink style inspired by Hellboy and Darkest Dungeon, crisp dark ink linework, flat muted cel-shaded tones, zero photorealism. Subdued low-contrast dark indigo-slate interior fortress stone wall (~10-12 horizontal stone courses) featuring subtle shallow recessed blind Gothic stone arch framing and damp dark mortar joints, deliberately dark and muted in brightness so foreground characters stand out clearly, flat even lighting across the entire canvas.
```

#### `T1-06` Theme 01 外城刑场场景装饰四件套（`1×4` 绿幕分离套件）
- **比例**：`16:9`（`#00FF00` 绿幕分离排布） ｜ **参考图**：无（纯文生图）
- **保存路径**：✅ [`design/raw_assets/environments/t01_outer_wall/env_t01_outer_wall_props.jpg`](../../design/raw_assets/environments/t01_outer_wall/env_t01_outer_wall_props.jpg)
```text
Dark European late-medieval comic-book 2D game art style inspired by Hellboy and Darkest Dungeon, crisp uniform heavy black ink outlines, flat muted 2-to-3-step cel-shaded coloring, zero painterly gradients, no characters, no people, no human figures. Wide 16:9 horizontal 2D game environment background prop kit showing 4 completely separate, non-overlapping medieval props arranged in a single horizontal row from left to right with wide solid #00FF00 green spacing between every item. Strict 2D orthographic side-view, no divider lines, no boxes, no shared floor line, no drop shadow. Item 1 (far left): a grim weathered dark timber medieval gallows frame with an empty hanging hemp noose. Item 2 (center-left): a tall vertical tattered rain-soaked dark silver-and-slate church wall banner hanging from an iron crossbar. Item 3 (center-right): a heavy wrought-iron castle wall sconce bracket holding a small dim caged oil lantern. Item 4 (far right): a cluster of two iron-hooped black-powder wooden barrels beside a spiked wooden cheval-de-frise barricade. Flat diffuse neutral lighting, completely flat solid chromakey green background (#00FF00).
```

---

### 5.4 【🟡 P1 扩展 · 批次二】Theme 02：血染要塞回廊与钟楼（共 6 张静态图）

#### `T2-01` Theme 02 极远景视差层（肋架石拱大殿、冷紫高窗与巨钟齿轮）
- **比例**：`21:9`（实收 `1584×672`，满幅） ｜ **参考图**：无（纯文生图） ｜ **状态**：✅ 已收集并切分 (`672×288`) ｜ **保存路径**：✅ [`design/raw_assets/environments/t02_blood_fortress/env_t02_blood_fortress_far.jpg`](../../design/raw_assets/environments/t02_blood_fortress/env_t02_blood_fortress_far.jpg)
```text
Wide 16:9 horizontal seamless tileable 2D game parallax far background layer (interior grand hall) in a dark European late-medieval comic-book art style inspired by Hellboy and Darkest Dungeon, crisp dark ink silhouettes, flat muted layered cel-shaded tones, zero photorealism, no characters, no people, no human figures. Strict orthographic side-view, no foreground ground floor. Cavernous dark medieval fortress nave interior with towering ribbed stone arches, tall narrow lancet windows letting in faint cold violet moonlight, distant massive iron clocktower gears in deep shadow, smoky dark charcoal-brown and muted deep burgundy palette, low-contrast atmospheric dust haze. Left and right edges aligned for horizontal tiling.
```

#### `T2-02` Theme 02 中景建筑视差层（绿幕镂空：回廊石柱、残破酒红挂毯与吊灯铁架）
- **比例**：`21:9`（实收 `1584×672`，镂空区为 `#00FF00`） ｜ **参考图**：无（纯文生图） ｜ **状态**：✅ 已收集并切分 (`672×288`) ｜ **保存路径**：✅ [`design/raw_assets/environments/t02_blood_fortress/env_t02_blood_fortress_mid.jpg`](../../design/raw_assets/environments/t02_blood_fortress/env_t02_blood_fortress_mid.jpg)
```text
Wide 16:9 horizontal seamless tileable 2D game parallax midground architecture layer in a dark European late-medieval comic-book art style inspired by Hellboy and Darkest Dungeon, crisp heavy dark ink outlines, flat muted cel-shaded silhouettes, zero photorealism, no characters, no people, no human figures. Strict orthographic side-view, no playable floor. Row of heavy smoky-brown Gothic colonnade stone pillars and pointed archways spanning the frame, draped with torn deep burgundy velvet tapestries and wrought-iron chandelier chains in muted shadow. Open arch cutouts filled with completely flat solid chromakey green (#00FF00) so the far background shows through cleanly, low brightness and low contrast, left and right edges aligned for seamless horizontal tiling.
```

#### `T2-03` Theme 02 前景实心砌石母板（烟熏深褐要塞切石砖）
- **比例**：`1:1`（100% 满幅，无绿幕） ｜ **参考图**：无（纯文生图） ｜ **保存路径**：✅ [`design/raw_assets/environments/t02_blood_fortress/env_t02_blood_fortress_terrain_fill.jpg`](../../design/raw_assets/environments/t02_blood_fortress/env_t02_blood_fortress_terrain_fill.jpg)
```text
Full-frame edge-to-edge 2D orthographic medieval fortress stone masonry texture filling 100% of the square canvas with zero borders, zero sky, zero floor, zero 3D perspective, no characters, no people. Dark European late-medieval comic-book 2D game art style inspired by Hellboy and Darkest Dungeon, crisp uniform heavy black ink mortar lines and flat muted 2-to-3-step cel-shaded stone coloring, zero painterly gradients. About 10 to 12 horizontal courses of smoky dark charcoal-brown and warm umber-gray dressed cathedral stone blocks with deep crisp black ink mortar joints and subtle battle-scarred chips, flat even diffuse neutral lighting across the entire canvas.
```

#### `T2-04` Theme 02 前景四向边缘收口母块（绿幕悬浮暗红挂毯压顶石台）
- **比例**：`1:1`（`#00FF00` 绿幕居中） ｜ **参考图**：无，或仅可选附 `T2-03` 对齐石色 ｜ **保存路径**：✅ [`design/raw_assets/environments/t02_blood_fortress/env_t02_blood_fortress_terrain_island.jpg`](../../design/raw_assets/environments/t02_blood_fortress/env_t02_blood_fortress_terrain_island.jpg)
```text
Dark European late-medieval comic-book 2D game art style inspired by Hellboy and Darkest Dungeon, crisp uniform heavy black ink outlines, flat muted 2-to-3-step cel-shaded coloring, smoky charcoal-brown stone palette, zero painterly gradients, no characters, no people. Strict 2D orthographic side-view cross-section (zero 3D perspective, zero receding top plane, flat front elevation). A single thick square medieval cathedral stone platform block occupying roughly 75% of the canvas, centered and isolated on a completely flat solid chromakey green background (#00FF00). Top edge features heavy carved cornice stone floor slabs trimmed with a thin worn dark burgundy runner edge forming a crisp flat walkable rim; left and right vertical edges feature chiseled Gothic quoin cornerstones; bottom edge features carved dark keystone molding; interior filled with smoky charcoal-brown masonry. Flat diffuse neutral lighting, no drop shadow, no black ground line.
```

#### `T2-05` Theme 02 近景背景暗墙母板（烟熏肋拱暗褐内墙）
- **比例**：`1:1`（100% 满幅，无绿幕） ｜ **参考图**：无（纯文生图） ｜ **保存路径**：✅ [`design/raw_assets/environments/t02_blood_fortress/env_t02_blood_fortress_bg_wall.jpg`](../../design/raw_assets/environments/t02_blood_fortress/env_t02_blood_fortress_bg_wall.jpg)
```text
Full-frame edge-to-edge 2D orthographic dark medieval cathedral interior wall texture filling 100% of the square canvas with zero borders, zero 3D perspective, no characters, no people. Dark European late-medieval comic-book 2D game ink style inspired by Hellboy and Darkest Dungeon, crisp dark ink linework, flat muted cel-shaded tones, zero photorealism. Subdued low-contrast smoky dark umber-brown stone masonry (~10-12 horizontal courses) with recessed blind pointed Gothic tracery panels, deliberately dark and muted so foreground characters pop clearly, flat even lighting.
```

#### `T2-06` Theme 02 血染要塞场景装饰四件套（`1×4` 绿幕分离套件）
- **比例**：`16:9`（`#00FF00` 绿幕分离） ｜ **参考图**：无（纯文生图） ｜ **保存路径**：✅ [`design/raw_assets/environments/t02_blood_fortress/env_t02_blood_fortress_props.jpg`](../../design/raw_assets/environments/t02_blood_fortress/env_t02_blood_fortress_props.jpg)
```text
Dark European late-medieval comic-book 2D game art style inspired by Hellboy and Darkest Dungeon, crisp uniform heavy black ink outlines, flat muted 2-to-3-step cel-shaded coloring, zero painterly gradients, no characters, no people, no human figures. Wide 16:9 horizontal 2D game environment prop kit showing 4 completely separate, non-overlapping medieval fortress props arranged in a single horizontal row from left to right with wide solid #00FF00 green spacing between every item. Strict 2D orthographic side-view, no divider lines, no floor shadow, no black ground line. Item 1 (far left): a heavy standing wrought-iron floor brazier bowl glowing with dim dark-red coal embers. Item 2 (center-left): a torn crimson-and-black gothic heraldic tapestry hanging over a defaced silver church crest banner. Item 3 (center-right): an exposed antique bronze-and-iron clockwork gear cluster mounted in a stone frame. Item 4 (far right): a wooden rack of medieval halberd polearms and an empty battered iron display stand. Flat diffuse neutral lighting, completely flat solid chromakey green background (#00FF00).
```

---

### 5.5 【🟢 P2 扩展 · 批次三】Theme 03：地下炼金地窖与旧王陵（共 6 张静态图）

#### `T3-01` Theme 03 极远景视差层（幽暗地下王陵拱券与铜绿毒雾）
- **比例**：`21:9`（实收 `1584×672`，满幅） ｜ **参考图**：无（纯文生图） ｜ **状态**：✅ 已收集并切分 (`672×288`) ｜ **保存路径**：✅ [`design/raw_assets/environments/t03_alchemical_crypt/env_t03_alchemical_crypt_far.jpg`](../../design/raw_assets/environments/t03_alchemical_crypt/env_t03_alchemical_crypt_far.jpg)
```text
Wide 16:9 horizontal seamless tileable 2D game parallax far background layer (underground crypt) in a dark European late-medieval comic-book art style inspired by Hellboy and Darkest Dungeon, crisp dark ink silhouettes, flat muted layered cel-shaded tones, zero photorealism, no characters, no people, no human figures. Strict orthographic side-view, no foreground ground floor. Oppressive subterranean medieval stone crypt and sewer vaults, damp dark basalt arches, distant corroded copper alchemical pipes, hanging empty rusted iron cages and ancient stone sarcophagi obscured by faint murky verdigris-green low mist, very dark moody low-contrast palette. Left and right edges aligned for horizontal tiling.
```

#### `T3-02` Theme 03 中景建筑视差层（绿幕镂空：玄武岩地下水道柱、炼金铜管与吊笼）
- **比例**：`21:9`（实收 `1584×672`，镂空区为 `#00FF00`） ｜ **参考图**：无（纯文生图） ｜ **状态**：✅ 已收集并切分 (`672×288`) ｜ **保存路径**：✅ [`design/raw_assets/environments/t03_alchemical_crypt/env_t03_alchemical_crypt_mid.jpg`](../../design/raw_assets/environments/t03_alchemical_crypt/env_t03_alchemical_crypt_mid.jpg)
```text
Wide 16:9 horizontal seamless tileable 2D game parallax midground architecture layer in a dark European late-medieval comic-book art style inspired by Hellboy and Darkest Dungeon, crisp heavy dark ink outlines, flat muted cel-shaded silhouettes, zero photorealism, no characters, no people, no human figures. Strict orthographic side-view, no playable floor. Damp black basalt subterranean vault pillars connected by corroded verdigris copper distillation pipes and hanging empty rusted iron prisoner cages shrouded in dark verdigris haze. Vault openings isolated on completely flat solid chromakey green (#00FF00) for far-layer transparency, very low brightness and low contrast, left and right edges aligned for horizontal tiling.
```

#### `T3-03` Theme 03 前景实心砌石母板（潮湿玄武黑石与铜锈苔缝）
- **比例**：`1:1`（100% 满幅，无绿幕） ｜ **参考图**：无（纯文生图） ｜ **保存路径**：✅ [`design/raw_assets/environments/t03_alchemical_crypt/env_t03_alchemical_crypt_terrain_fill.jpg`](../../design/raw_assets/environments/t03_alchemical_crypt/env_t03_alchemical_crypt_terrain_fill.jpg)
```text
Full-frame edge-to-edge 2D orthographic subterranean crypt masonry texture filling 100% of the square canvas with zero borders, zero sky, zero floor, zero 3D perspective, no characters, no people. Dark European late-medieval comic-book 2D game art style inspired by Hellboy and Darkest Dungeon, crisp uniform heavy black ink mortar lines and flat muted 2-to-3-step cel-shaded stone coloring, zero painterly gradients. About 10 to 12 horizontal courses of damp dark basalt-black and oxidized verdigris-gray ancient tomb stone blocks with deep black ink mortar joints and faint mossy mineral streaks, flat even diffuse neutral lighting across the entire canvas.
```

#### `T3-04` Theme 03 前景四向边缘收口母块（绿幕悬浮铜绿包边玄武岩方台）
- **比例**：`1:1`（`#00FF00` 绿幕居中） ｜ **参考图**：无，或仅可选附 `T3-03` 对齐石色 ｜ **保存路径**：✅ [`design/raw_assets/environments/t03_alchemical_crypt/env_t03_alchemical_crypt_terrain_island.jpg`](../../design/raw_assets/environments/t03_alchemical_crypt/env_t03_alchemical_crypt_terrain_island.jpg)
```text
Dark European late-medieval comic-book 2D game art style inspired by Hellboy and Darkest Dungeon, crisp uniform heavy black ink outlines, flat muted 2-to-3-step cel-shaded coloring, damp basalt-black and oxidized verdigris stone palette, zero painterly gradients, no characters, no people. Strict 2D orthographic side-view cross-section (zero 3D perspective, zero receding top plane, flat front elevation). A single thick square subterranean tomb stone platform block occupying roughly 75% of the canvas, centered and isolated on a completely flat solid chromakey green background (#00FF00). Top edge features heavy worn basalt tomb slabs accented with corroded verdigris bronze drain trim forming a flat walkable rim; left and right vertical edges feature ancient carved tomb quoins; bottom edge features damp rough vault keystones; interior filled with dark basalt masonry. Flat diffuse neutral lighting, no drop shadow, no black ground line.
```

#### `T3-05` Theme 03 近景背景暗墙母板（潮湿王陵壁龛玄武暗墙）
- **比例**：`1:1`（100% 满幅，无绿幕） ｜ **参考图**：无（纯文生图） ｜ **保存路径**：✅ [`design/raw_assets/environments/t03_alchemical_crypt/env_t03_alchemical_crypt_bg_wall.jpg`](../../design/raw_assets/environments/t03_alchemical_crypt/env_t03_alchemical_crypt_bg_wall.jpg)
```text
Full-frame edge-to-edge 2D orthographic dark subterranean crypt interior wall texture filling 100% of the square canvas with zero borders, zero 3D perspective, no characters, no people. Dark European late-medieval comic-book 2D game ink style inspired by Hellboy and Darkest Dungeon, crisp dark ink linework, flat muted cel-shaded tones, zero photorealism. Very dark low-contrast damp basalt-charcoal tomb brickwork (~10-12 horizontal courses) with subtle recessed burial alcoves and dark verdigris moisture stains, deliberately muted so foreground characters stand out clearly, flat even lighting.
```

#### `T3-06` Theme 03 地下炼金地窖与王陵装饰四件套（`1×4` 绿幕分离套件）
- **比例**：`16:9`（`#00FF00` 绿幕分离） ｜ **参考图**：无（纯文生图） ｜ **保存路径**：✅ [`design/raw_assets/environments/t03_alchemical_crypt/env_t03_alchemical_crypt_props.jpg`](../../design/raw_assets/environments/t03_alchemical_crypt/env_t03_alchemical_crypt_props.jpg)
```text
Dark European late-medieval comic-book 2D game art style inspired by Hellboy and Darkest Dungeon, crisp uniform heavy black ink outlines, flat muted 2-to-3-step cel-shaded coloring, zero painterly gradients, no characters, no people, no human figures. Wide 16:9 horizontal 2D game environment prop kit showing 4 completely separate, non-overlapping medieval crypt and alchemy props arranged in a single horizontal row from left to right with wide solid #00FF00 green spacing between every item. Strict 2D orthographic side-view, no divider lines, no floor shadow, no black ground line. Item 1 (far left): an upright sealed ancient carved stone coffin sarcophagus bound with heavy iron chains and driven through with tarnished silver spikes. Item 2 (center-left): a medieval copper alchemical distillation stand with dark glass retorts holding faint eerie verdigris-green phosphor liquid. Item 3 (center-right): a hanging empty rusted wrought-iron cage with top chain hook. Item 4 (far right): an iron-framed subterranean phosphor wall lantern emitting a muted pale green core. Flat diffuse neutral lighting, completely flat solid chromakey green background (#00FF00).
```
