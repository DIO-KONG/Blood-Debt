# 《血债》（*Blood Debt*）项目文档总控导航

> **项目当前里程碑**：🎨 **前置 AI 美术管线**（583 帧 HD 序列帧 ＋ 81 份图集/视差）$\rightarrow$ ✅ **M1–M5 MVP 已正式收口**（Unity `6000.6.9f1` 核心玩法闭环、全 12 EditMode + 13 PlayMode 验收、macOS & Windows 双平台出包完毕） $\rightarrow$ 🚀 **进入后 MVP 商业化完整体演进阶段（M6–M9）**。  
> **阅读原则**：所有后续游戏设计与开发以 **`docs/gdd/`** 为唯一现行真值来源（Single Source of Truth）；**`docs/pipelines/`** 为配套资产生成手册；**`docs/archive/`** 为历史只读归档。

---

## 1. 核心游戏企划（`docs/gdd/`）

| 卷号 | 文档 | 核心内容涵盖 |
| :-: | :--- | :--- |
| **01** | [`01_Narrative_and_Characters.md`](gdd/01_Narrative_and_Characters.md) | **叙事、世界观、角色与双语文本设定** —— 中世纪黑火药写实基调、莫德凯 × 佛耶戈敌对共生传记、6 类双势力敌人身份、玩法与叙事映射、关键人物正式命名定稿，以及含 `LocKey` 的中英双语文本总表。 |
| **02** | [`02_Gameplay_Level_and_Roguelike.md`](gdd/02_Gameplay_Level_and_Roguelike.md) | **核心玩法、关卡流程与肉鸽设计** —— “双重死局”博弈支柱、全 50 条动画的操控映射、血债分层数值公式与 4 大保护阀、金币驱动的 `Lv.1–Lv.3` 质变圣物强化、6 类敌人 AI 状态机、7 区块肉鸽拓扑与自动验图门禁。 |
| **03** | [`03_Unity_Assets_and_Scene_Architecture.md`](gdd/03_Unity_Assets_and_Scene_Architecture.md) | **Unity 6 游戏资产与场景架构** —— `unity/` 子目录隔离布局、UPM 依赖清单（含禁装警告）、`.asmdef` 模块拆分、Legacy Physics2D 碰撞矩阵、事件总线、局部时间减速与对象池设计。 |
| **04** | [`04_Unity_Art_and_Rendering_Pipeline.md`](gdd/04_Unity_Art_and_Rendering_Pipeline.md) | **Unity 6 美术资产与渲染管线** —— 583 帧角色与 81 份地图资产实测台账、URP `PixelPerfectCamera (PPU=64)` 与 `8192` 导入规范、8 层渲染栈、`SpriteAtlas V2` 防缝打包、动态法线/Volume 导演，以及缺失 VFX 与音频的程序化/CC0 补齐管线。 |
| **05** | [`05_Development_Roadmap.md`](gdd/05_Development_Roadmap.md) | **MVP 开发 Roadmap（M1–M5，已完成）** —— 里程碑驱动实施计划、每一阶段核心交付物与 DoD 验收门禁、风险熔断与降级预案。 |
| **06** | [`06_Post_MVP_Development_Plan.md`](gdd/06_Post_MVP_Development_Plan.md) | **后 MVP 商业化完整体演进企划（M6–M9）** —— 现状诊断与商业对标 ROI 矩阵、真·Roguelite 局外成长与 6 阶血誓厄兆、三主题关卡重构/机关与具名首领、Google Flow × Nano Banana 3 全屏 `16:9` 淡入淡出过场管线与双语字幕框架，以及高性价比 Quick Wins。 |
| **07** | [`07_CG_Asset_Requests_and_Prompts.md`](gdd/07_CG_Asset_Requests_and_Prompts.md) | **全屏 `16:9` 叙事插画淡入淡出过场规范与提示词手册** —— AIGC 三景深分层与暗黑哥特背面/正侧面构图技能、`unity/Assets/_Project/Art/CutsceneSlides/` 全 18 张统一 `16:9` `.png`（含猎人仇恨起源与待补产清单）、唯一 5 源图防崩 SOP 与全套 Prompt。 |

---

## 2. 活跃工程生产管线手册与工具（`docs/pipelines/` & `tools/`）

- [`Sprite_Sheet_Pipeline.md`](pipelines/Sprite_Sheet_Pipeline.md) —— 角色/怪物 50 条原始 `.mp4` 母片自动化抠图、`.fbx` 轨迹锁定、非均匀抽帧、CIELAB 主色盘与切线法线图集生成手册。
- [`HD_Continuous_Pixel_Rework_Guide.md`](pipelines/HD_Continuous_Pixel_Rework_Guide.md) —— 从低清离散（`PPU=32`）无缝升档至 **HD 连续像素（`PPU=64`）**的工程不变量与执行 SOP（已执行并锁定为当前正式资产标准）。
- [`Roguelike_Map_and_Tilemap_Pipeline.md`](pipelines/Roguelike_Map_and_Tilemap_Pipeline.md) —— AIGC 母板 + Dijkstra 缝合 + 双网格四象限 47-RuleTile 合成、`0.5×` 暗墙与露天/立柱原则（含地图 Phase 0–3 实时施工进度看板）。
- **核心本地脚本（`tools/`）**：
  - [`tools/build_spritesheets.py`](../tools/build_spritesheets.py) · [`tools/extract_fbx_trajectories.py`](../tools/extract_fbx_trajectories.py) · [`tools/mixamo_to_omni_ref.py`](../tools/mixamo_to_omni_ref.py)
  - [`tools/build_tilesets.py`](../tools/build_tilesets.py)
  - [`tools/unity/BloodDebtSpriteSheetImporter.cs`](../tools/unity/BloodDebtSpriteSheetImporter.cs)

---

## 3. 历史与施工期文档归档（`docs/archive/`）

- [`archive/README.md`](archive/README.md) —— 早期 4 人草案（[`GDD_and_Tech_Architecture.md`](archive/GDD_and_Tech_Architecture.md)）、旧版玩法/设定稿与 AIGC 生成期提示词手册（`01`–`05`）的只读归档目录。
