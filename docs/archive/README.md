# 《血债》（*Blood Debt*）历史与施工期文档归档索引

> **归档声明**：本目录存放《血债》早期立项草案与 AIGC 原始美术资产生产期的过程文档。上述资产生产任务已全部完结并转化为工程资产，以下文档仅作为**历史追溯与设计灵感参考（只读归档）**，不再作为后续 Unity 6 工程开发的现行规范。  
> **现行正式游戏企划**：请前往 [`../gdd/`](../README.md)（[总控导航](../README.md)）。  
> **现行自动化资产管线手册**：请前往 [`../pipelines/`](../README.md#2-活跃工程生产管线手册docspipelines)。

---

## 归档文档清单

| 归档文档 | 原始定位 | 归档原因与现行替代文档 |
| :--- | :--- | :--- |
| [`GDD_and_Tech_Architecture.md`](GDD_and_Tech_Architecture.md) | 早期 4 人小组设计初稿 | 含已废弃的 4 人协同分工、ComfyUI 3D-to-2D 与动态条漫方案；已由 [`../gdd/`](../README.md#1-核心游戏企划docsgdd) 全面替代。 |
| [`overview/Gameplay_Design.md`](overview/Gameplay_Design.md) | 单飞 MVP 玩法总览旧稿 | 含旧 LDtk 方案与旧日历排期（12.6–12.16）；核心玩法已吸收升级至 [`../gdd/02_Gameplay_Level_and_Roguelike.md`](../gdd/02_Gameplay_Level_and_Roguelike.md) 与 [`../gdd/05_Development_Roadmap.md`](../gdd/05_Development_Roadmap.md)。 |
| [`setting/Narrative_and_Worldbuilding.md`](setting/Narrative_and_Worldbuilding.md) | 叙事背景与人物传记旧稿 | 含旧 LDtk 措辞与纯中文低语表；已升级并增补双语本土化表至 [`../gdd/01_Narrative_and_Characters.md`](../gdd/01_Narrative_and_Characters.md)。 |
| [`art_production/01_Character_and_Animation.md`](art_production/01_Character_and_Animation.md) | 角色/怪物 AIGC 定标与生产方案 | 角色/怪物 583 帧 HD 序列帧已全部产齐；现行资产规格见 [`../gdd/04_Unity_Art_and_Rendering_Pipeline.md`](../gdd/04_Unity_Art_and_Rendering_Pipeline.md) 与 [`../pipelines/Sprite_Sheet_Pipeline.md`](../pipelines/Sprite_Sheet_Pipeline.md)。 |
| [`art_production/02_VFX.md`](art_production/02_VFX.md) | 特效主美方向旧稿（含 PVFX / Flow 规划） | 人工 VFX 素材未采集，后续统一由程序化像素生成 + URP Shader/粒子实现，详见 [`../gdd/04_Unity_Art_and_Rendering_Pipeline.md`](../gdd/04_Unity_Art_and_Rendering_Pipeline.md)。 |
| [`art_production/03_Map_and_Lighting.md`](art_production/03_Map_and_Lighting.md) | 地图与光影早期方向（含免费包 + LDtk） | 已被自研 AIGC + CV 47-RuleTile 管线替代，详见 [`../pipelines/Roguelike_Map_and_Tilemap_Pipeline.md`](../pipelines/Roguelike_Map_and_Tilemap_Pipeline.md) 与 [`../gdd/04_Unity_Art_and_Rendering_Pipeline.md`](../gdd/04_Unity_Art_and_Rendering_Pipeline.md)。 |
| [`art_production/04_AIGC_Prompt_Bible.md`](art_production/04_AIGC_Prompt_Bible.md) | AIGC 提示词与 Mixamo 检索执行手册 | 原始生成期已结束，保留作原始提示词溯源。 |
| [`art_production/05_Omni12_Production_Queue.md`](art_production/05_Omni12_Production_Queue.md) | Omni 1.2 动作生产 56 条逐条投喂队列 | 全部原片产出任务已收口完成，保留作母片溯源。 |
