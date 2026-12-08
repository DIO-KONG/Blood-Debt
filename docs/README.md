# 《血债》（*Blood Debt*）项目文档目录索引

本目录按 **游戏总览 / 主美与 AIGC 方案 / 游戏设定** 三层结构组织（60% 美术把控 / 20% 企划设计 / 20% AI 派单协同）：

## 1. 游戏总览（`docs/overview/`）
- [`Gameplay_Design.md`](overview/Gameplay_Design.md) —— 核心玩法循环、双重死局策略支柱（宝箱补给 vs 血债苏醒）、3 发火铳近战回弹、破门局部时间减速、3 个质变圣物、双势力敌人阵容与 12.6–12.16 排期

## 2. 主美与 AIGC 生产方案（`docs/art/`）
- [`01_Character_and_Animation.md`](art/01_Character_and_Animation.md) —— 双形态主角与双势力敌人剪影定标、Google Flow（Nano Banana 2.1 + Omni 1.2）联合 Mixamo 动作迁移三轨管线、P0/P1/P2 分级动作规划与后续法线/像素收口标准
- [`02_VFX.md`](art/02_VFX.md) —— 黑火药圣银 vs 猩红血焰双色视觉体系、开源像素特效色带洗版重塑、Google Flow 专有大招特效生成、持久血迹与多层次视觉冲击设计
- [`03_Map_and_Lighting.md`](art/03_Map_and_Lighting.md) —— 《死亡细胞》式四层空间视觉剥离、三大中世纪主题色彩脚本、Google Flow 无缝视差远景 + 同系砖块洗版工作流、LDtk 自动铺陈与纯 2D 光影体积感塑造
- [`04_AIGC_Prompt_Bible.md`](art/04_AIGC_Prompt_Bible.md) —— 按章节与 P0/P1/P2 开发优先级组织的 AIGC 生产执行手册（Nano Banana 2.1 人物/怪物设定、按需极值锚点、全角色 Mixamo 检索词与本地转片参数、Omni 1.2 动作迁移统一模板、VFX 与三主题场景）
- [`05_Omni12_Production_Queue.md`](art/05_Omni12_Production_Queue.md) —— 按角色与怪物分类的 Omni 1.2 逐条投喂生产清单（56 条顺序编号，含侧身图与 `*_ref.mp4` 链接、已填好全部槽位可直接复制的完整英文提示词，无 FBX 参考子类统一置于各分类末尾）
- [`06_Sprite_Sheet_Pipeline.md`](art/06_Sprite_Sheet_Pipeline.md) —— Sprite Sheet 自动化后处理工程手册（`.fbx` 轨迹与摄影机反演、`3.125s` 拉伸回调、7 类棘手纯 Ingredients 旁路处理、CIELAB 主色盘与切线法线图集及 Unity 6 一键导入器）
- [`07_HD_Continuous_Pixel_Rework_Guide.md`](art/07_HD_Continuous_Pixel_Rework_Guide.md) —— 序列帧风格升档返工指南（从 64px 离散像素无缝升档至 128px 高清连续像素的 Unity 世界尺寸不变量、50 份母片帧池/清晰度核算、五大算法调参法则与 `--profile hd_continuous` 一键 SOP）
- [`08_Roguelike_Map_and_Tilemap_Pipeline.md`](art/08_Roguelike_Map_and_Tilemap_Pipeline.md) —— 肉鸽地图架构与 AIGC + CV 拓扑切砖全流程方案（单向双层 7 区块肉鸽拓扑、双分辨率世界尺寸契约、Dijkstra 砖缝缝合 + 双网格四象限 47-RuleTile 合成法线管线，以及按 P0/P1/P2 分批的 23 张 Google Flow 静态素材需求与即用提示词）

## 3. 配套本地生产工具（`tools/`）
- [`../tools/mixamo_to_omni_ref.py`](../tools/mixamo_to_omni_ref.py) —— 基于本机 Blender 5.3 的 Mixamo `.fbx` / `.dae` 批量无头转片脚本（自动转 In-Place、正侧面朝右、16:9 宽边距绿幕、≤3s 适配 Omni 1.2 Motion Transfer）
- [`../tools/extract_fbx_trajectories.py`](../tools/extract_fbx_trajectories.py) —— Blender 5.3 无头 `.fbx` 骨骼轨迹与摄影机 `ortho_h` 先验提取器（导出至 `design/spritesheets/_cache/mixamo_bone_trajectories.json`）
- [`../tools/build_spritesheets.py`](../tools/build_spritesheets.py) —— 全 8 实体 50 份动作母片的自动化洗版工厂（拓扑抠图、3.125s 回调抽帧、3× HD 与护线像素降采样、CIELAB 主色盘、切线法线图集、真速 GIF 与 QA 审片表）
- [`../tools/unity/BloodDebtSpriteSheetImporter.cs`](../tools/unity/BloodDebtSpriteSheetImporter.cs) —— Unity 6 URP 2D 一键切片、`_NormalMap` 次级纹理绑定与非均匀帧率 `.anim` 生成器

## 4. 游戏设定（`docs/setting/`）
- [`Narrative_and_Worldbuilding.md`](setting/Narrative_and_Worldbuilding.md) —— 中世纪黑火药写实基调、莫德凯·阿什福德 × 佛耶戈·冯·卡斯坦因双人传记、敌对共生契约、三主题交叉线与战中双色低语文案

## 归档参考
- [`../GDD_and_Tech_Architecture.md`](../GDD_and_Tech_Architecture.md) —— 早期 4 人小组设计初稿（仅参考）
