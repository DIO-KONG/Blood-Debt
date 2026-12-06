# 《血债》（*Blood Debt*）项目文档目录索引

本目录按**游戏总览 / 技术细节 / 游戏设定**三层结构组织，面向单人主导美术管线 + AI Coding Agent 协同施工：

## 1. 游戏总览（`docs/overview/`）
- [`Gameplay_Design.md`](overview/Gameplay_Design.md) —— 核心玩法循环、圣油提灯双形态、低血债羸弱、3 发火铳近战回弹、破门局部时间减速、3 个质变圣物与 12.6–12.16 单飞 60/20/20 排期

## 2. 技术实现细节（`docs/tech/`）
- [`01_Character_and_Animation_Architecture.md`](tech/01_Character_and_Animation_Architecture.md) —— Google Flow + NormalCrafter + Python 像素化管线、高响应 2D 控制器、双形态 HFSM、通用敌人契约
- [`02_VFX_and_Juice_Architecture.md`](tech/02_VFX_and_Juice_Architecture.md) —— CC0 像素特效 + 程序化残影/闪白、`CombatFeedbackBus` 打击感总线、零 GC 对象池与环形持久贴花池
- [`03_Map_and_Lighting_Architecture.md`](tech/03_Map_and_Lighting_Architecture.md) —— LDtk 房间模板契约 + 《死亡细胞》式 Graph 拼接、`BiomeThemeSO` 4 层换皮、URP 2D 光影与假 AO 渲染栈

## 3. 游戏设定（`docs/setting/`）
- [`Narrative_and_Worldbuilding.md`](setting/Narrative_and_Worldbuilding.md) —— 中世纪黑火药基调、伊利丹式猎人 × 弗拉基米尔/佛耶戈式疯王双人传记、敌对共生契约、三主题交叉线与战中双色低语文案
- 美术风格规范与角色/怪物视觉定标（待补充）

## 归档参考
- [`../GDD_and_Tech_Architecture.md`](../GDD_and_Tech_Architecture.md) —— 早期 4 人小组设计初稿（仅参考）
