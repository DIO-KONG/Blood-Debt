# 06 Sprite Sheet 自动化生产管线与 QA 验收手册

> **文档定位**：本文件记录《血债》角色与怪物序列帧工程（从 50 份 Omni 1.2 原始绿幕 `.mp4` 到 Unity 6 URP 可直连的像素图集、法线贴图与非均匀帧率 `.anim`）的**架构设计、核心算法、7 类棘手母片旁路方案、本地命令与调参入口**。  
> **当前正式版本说明**：当前正式资产已按 [`HD_Continuous_Pixel_Rework_Guide.md`](HD_Continuous_Pixel_Rework_Guide.md) 升档至 **HD 连续像素（`PPU=64`，全 8 实体 50 动作 583 帧）**，最新正式规格与 Unity 渲染管线见 [`../gdd/04_Unity_Art_and_Rendering_Pipeline.md`](../gdd/04_Unity_Art_and_Rendering_Pipeline.md)（下文第 4 节表格保留为初版 `PPU=32` 基准记录）。  
> **配套脚本与配置**：  
> - FBX 3D 轨迹与摄影机先验提取：[`tools/extract_fbx_trajectories.py`](../../tools/extract_fbx_trajectories.py) ＋ [`tools/mixamo_jobs_config.json`](../../tools/mixamo_jobs_config.json)  
> - 主工程批处理流水线：[`tools/build_spritesheets.py`](../../tools/build_spritesheets.py)  
> - 全局参数清单（可直接微调重跑单条）：[`design/spritesheets/pipeline_manifest.json`](../../design/spritesheets/pipeline_manifest.json)  
> - Unity 6 一键切图与法线绑定导入器：[`tools/unity/BloodDebtSpriteSheetImporter.cs`](../../tools/unity/BloodDebtSpriteSheetImporter.cs)  
> - 后期升级至高清连续像素动画风格返工方法：[`HD_Continuous_Pixel_Rework_Guide.md`](HD_Continuous_Pixel_Rework_Guide.md)

---

## 1. 全量 50 份原始母片资产诊断结论

在对 `design/raw_assets/` 全部 **8 个实体、50 份 `.mp4` 动作母片**做程序化逐帧与 Blender `.fbx` 反演体检后，确认工程必须正面解决四类核心问题：

1. **规格跨度大（4 种分辨率/帧数分布）**：
   - `640×360` · `76f` (`3.167s @ 24fps`)：**36 份**（35 份 Mixamo 动作迁移 ＋ `mordecai_anim_shoot.mp4` 锚点产出）；
   - `640×360` · `72f` (`3.000s @ 24fps`)：**6 份**（`mordecai_anim_{reload,transform}`, `viego_anim_dash`, `{blood_thrall,inquisitor,silver_sentinel,blood_knight}_anim_idle` 中的部分）；
   - `360×640` 竖屏 · `24fps`：**3 份**（`mordecai_anim_idle` `120f`, `mordecai_anim_run` `72f`, `viego_anim_idle` `72f`），人物像素身高约为横屏母片的 `2.2×`；
   - `640×360` · `192f` (`8.000s @ 24fps`)：**5 份**（`blood_bat_anim_{hover,dive,death}`, `blood_priest_anim_{idle,cast}`）。
2. **`3.125s` 等比拉伸回调与多周期切片**：
   - 全部 27 份 Mixamo 参考片曾在生产时等比拉伸至 `3.125s`（`mixamo_stretch_ratios.json`）。
   - 多周期奔跑/行走/滞空片（如 `viego_anim_run` 含 6 周期、`blood_thrall_anim_run` 4 周期、`fall_idle` 4 周期）不能跨全片抽帧，必须**在内段提取单周期**并回调 `orig_single_sec`（如佛耶戈奔跑单周期精确还原为 `533ms / 6f`）。
3. **`.fbx` 相机缩放漂移与非 In-Place 位移反演**：
   - `mixamo_to_omni_ref.py` 为防裁切，按动作全包围盒动态调整正交视野 `ortho_h`（从 `fall_idle` 的 `2.46m` 到 `jump` `4.06m`、再到 `viego_mixamo_claw_pounce` 的 `4.96m`），导致同一角色跨片段人物像素大小可相差近 `1.8×`。
   - `hit`（`du=0.251`，约 `160px` 横向击退）、6 份 `death`（`inplace: "none"`，`du=0.22..0.26`）含真实根骨骼位移；`jump`/`land`/`claw_3` 含垂直离地物理（`land` 前半段尚在空中未触地）。
4. **Omni 自发生成 VFX 与环境干扰**：
   - 提灯/法杖边缘绿色混叠光晕；`mordecai_anim_shoot` / `inquisitor_anim_shoot` 悬浮的灰绿半透明硝烟孤岛；`mordecai_anim_slash_b` / `silver_sentinel_anim_idle` 脚底偶发 `1–3px` 细黑地面线；以及 `blood_priest_anim_cast` 上半屏全宽水平加色眩光条与顶边裁切红环。

---

## 2. 六阶段自动化流水线架构

1. **阶段 A · 拓扑泛洪抠图 + 双掩码分离（`render_mask` vs `body_core_mask`）**：
   - 从四角估算精确背景绿，执行**外围四连通边界泛洪**以抠除外侧绿幕与提灯/法杖外溢绿晕，同时**严格保护被暗墨线闭合包裹的提灯暖光玻璃芯**；对四肢镂空处执行更高纯度的内部纯绿打孔；
   - 去绿边（Color Unmixing + 保护黑墨线的 Despill）＋ 剔除含绿半透明硝烟孤岛（`strip_detached_smoke`）＋ 底部 `1–3px` 细黑地面线剥离；
   - 通过颜色通道分离出高纯度血爪/火焰/光环（保留在最终成片 `render_mask` 中），同时让 `body_core_mask` **仅追踪人物实体骨架**，避免刀光与火焰拉偏身高缩放与脚底中心。
2. **阶段 B · `.fbx` 3D 先验定标与根骨/地平线锁定**：
   - `extract_fbx_trajectories.py` 在 Blender 5.3 后台重建全部 27 份 `.fbx` 场景并导出 `ortho_h`、`f0_char_height_m`、`v_ground_floor` 与 `76` 采样点骨骼轨迹；
   - 按 `root_mode` 分流：`fbx_locked`（脚底第 90 百分位锁地平线，保留冲刺自然腾空帧）、`fbx_hips_recenter`（抵消 160px 击退为严格原地受击）、`fbx_death_collapse`（横向跟随躯干重心，纵向锁初帧站立地面并钳制尸体不浮空）、`fbx_jump_strip_z`（剥离垂直位移交给引擎 `Rigidbody2D`）、`fbx_land_trim_air`（依据 `.fbx` `v_feet_min` 自动截掉未触地前的空中下落帧）、`fbx_roll_ground_contact`（平滑贴地滚翻）、`fbx_pounce_damped_z`（保留 `22%` 扑击视觉跳高）。
3. **阶段 C · `3.125s` 拉伸回调与非均匀特征抽帧**：
   - 循环动作通过掩码自相似矩阵 IoU 在内段切片 **1 个完整无缝周期**并排除尾端重复闭合帧；
   - 单次动作通过对齐后掩码 `XOR` 运动显著度权重（`salience^0.65`）与轮廓极值检测（蓄力顶点、最大斩击延展、后坐峰值）做非均匀抽帧，并将所选帧号映射回原片物理时间轴 $t_{\text{real}}(k)$，以毫秒数组 `frame_durations_ms` 保存，供游戏实现真正手绘感节奏。
4. **阶段 D · `3×` HD 母版 ＋ 护线护眼 `3×3 -> 1×1` 像素洗版 ＋ 实体统一主色盘**：
   - 先在 `3×` HD（`PPU=96`）统一画布精确定位并输出至 `strips_hd/*_hd.png`；
   - `downsample_3x3_ink_preserving` 以整数 `3×3` 块执行保边降采样：边缘/高反差块内若有 `>=2` 暗墨线子像素则优先保留黑墨轮廓，有高饱和红/琥珀发光子像素则保送提灯火苗与怪物红眼，其余区块取最接近均值的真实中位色（零模糊插值色）；
   - 按实体所有动画汇总像素（莫德凯变身动画单独用 `28` 色双形态合集色盘以免抢占本体皮衣色槽），在 **CIELAB** 空间用确定性 K-Means 拟合包含“2 墨线槽 + 3 高饱和高亮锚点槽”的 `16–20` 色统一主色盘并零抖动映射，消除帧间闪色。
5. **阶段 E · 切线空间法线合成（`*_normal.png`）**：
   - 由清洁像素 Alpha 掩码的欧氏距离场圆顶高度 $H_{\text{dome}}$ 叠加内部明度浮雕梯度，在 Unity URP `Sprite-Lit-Default` 切线约定（`+X` 右、`+Y` 上、`+Z` 朝向屏幕外）下生成时序稳定的伴生法线贴图（`design/spritesheets/<id>/*_atlas_pixel_normal.png`）。
6. **阶段 F · 整包打包、真速 GIF 预览与诊断 QA 审片表**：
   - 所有单元格尺寸与轴心均为**严格偶数像素**，彻底规避 Unity `PixelPerfectCamera` 半像素偏移。

---

## 3. 7 类纯 Ingredients / 无 `.fbx` 棘手母片旁路方案

| 编号 | 目标片段 | 核心难点 | 专用旁路策略（`bypass_mode`） |
| :-: | :--- | :--- | :--- |
| 1 | `mordecai_anim_run` | 竖屏 `360×640`，无 Mixamo、角色左右微漂 | 用 `IoU` 自相似矩阵自动搜出 `14..37` 最优单步循环，锁定上半身质心水平位移并按身高对齐横屏尺度 |
| 2 | `mordecai_anim_transform` | 莫德凯→佛耶戈双形态剧变 ＋ 宽幅地火、人物与色调突变 | `transform_fixed_stage`：**仅从极初帧 `0..5`（未摔灯前）标定并全局锁死缩放与地平线**，采用独立 `28` 色双形态合集色盘 |
| 3 | `viego_anim_dash` | 纯横向滞空滑翔姿态，拖尾红飘带拉宽包围盒导致常规缩尺偏小 | `airborne_dash`：显式锁定 `scale_override: 0.54` 对齐本体头身比，并将质心抬升悬停于脚底枢轴上方 `45%` 站高处 |
| 4 | `blood_bat_anim_hover` | `192f / 8s` 非人形大翼悬停，双翼大幅上下扇动易拉偏中心 | `flying_hover_cycle`：对前景掩码执行形态学腐蚀剥离双翼、仅锁躯干核心质心在中央 `(0.5, 0.5)`，并搜出单拍振翅周期 `74..112` |
| 5 | `blood_bat_anim_dive` | `192f` 俯冲斜掠位移极大 | `flying_dive_recenter`：裁剪有效攻击窗，对齐 `hover` 躯干尺度并逐帧减去躯干中心 `(cx, cy)`，化为严格原地滞空扑击 |
| 6 | `blood_bat_anim_death` | `192f` 中后段（`>f155`）直接飞出画面左下角变成纯绿空帧 | `flying_death_rescue`：自动截断至触碰画面边界 `3px` 前，按每帧躯干质心重新居中于 `(0.5, 0.5)` 保留完整空中翻滚濒死帧 |
| 7 | `blood_priest_anim_cast` | `192f` 大招伴随全宽水平绿混亮斑、红环顶边裁切、裙摆白绿风环 | `cast_flare_suppress`：由初帧 `0..14` 锁定固定机位与地面基线；上半屏外围启用强眩光剔除，并按正弦波打碎红环顶边平直裁切 |

---

## 4. 全 8 实体产出总表（50 片段 · 共 276 帧像素序列）

> 说明：统一采用像素级 `PPU = 32`（`3×` 高清无量化母版位于各实体 `strips_hd/` 下，`PPU = 96`）。

| 实体 | 动作数 / 总帧数 | 单格像素尺寸（`3× HD`） | 轴心坐标（`pivot_norm`） | 像素大师图集 & 法线 & QA 审片表 & 实速动画 |
| :--- | :---: | :---: | :---: | :--- |
| **`mordecai`** | 15 动作 / 83 帧 | `144×104`（`432×312`） | `(72, 14)` (`0.500, 0.135`) | [图集](../../design/spritesheets/mordecai/mordecai_atlas_pixel.png) · [法线](../../design/spritesheets/mordecai/mordecai_atlas_pixel_normal.png) · [QA 表](../../design/spritesheets/mordecai/preview/mordecai_qa_contact.png) · [变身GIF](../../design/spritesheets/mordecai/preview/mordecai_anim_transform.gif) |
| **`viego`** | 12 动作 / 61 帧 | `176×128`（`528×384`） | `(88, 14)` (`0.500, 0.109`) | [图集](../../design/spritesheets/viego/viego_atlas_pixel.png) · [法线](../../design/spritesheets/viego/viego_atlas_pixel_normal.png) · [QA 表](../../design/spritesheets/viego/preview/viego_qa_contact.png) · [疾跑GIF](../../design/spritesheets/viego/preview/viego_anim_run.gif) |
| **`blood_thrall`** | 5 动作 / 27 帧 | `128×96`（`384×288`） | `(64, 14)` (`0.500, 0.146`) | [图集](../../design/spritesheets/blood_thrall/blood_thrall_atlas_pixel.png) · [法线](../../design/spritesheets/blood_thrall/blood_thrall_atlas_pixel_normal.png) · [QA 表](../../design/spritesheets/blood_thrall/preview/blood_thrall_qa_contact.png) · [狂奔GIF](../../design/spritesheets/blood_thrall/preview/blood_thrall_anim_run.gif) |
| **`inquisitor`** | 5 动作 / 26 帧 | `144×104`（`432×312`） | `(72, 14)` (`0.500, 0.135`) | [图集](../../design/spritesheets/inquisitor/inquisitor_atlas_pixel.png) · [法线](../../design/spritesheets/inquisitor/inquisitor_atlas_pixel_normal.png) · [QA 表](../../design/spritesheets/inquisitor/preview/inquisitor_qa_contact.png) · [射击GIF](../../design/spritesheets/inquisitor/preview/inquisitor_anim_shoot.gif) |
| **`silver_sentinel`** | 4 动作 / 23 帧 | `144×104`（`432×312`） | `(72, 14)` (`0.500, 0.135`) | [图集](../../design/spritesheets/silver_sentinel/silver_sentinel_atlas_pixel.png) · [法线](../../design/spritesheets/silver_sentinel/silver_sentinel_atlas_pixel_normal.png) · [QA 表](../../design/spritesheets/silver_sentinel/preview/silver_sentinel_qa_contact.png) · [挥砸GIF](../../design/spritesheets/silver_sentinel/preview/silver_sentinel_anim_attack.gif) |
| **`blood_knight`** | 4 动作 / 23 帧 | `224×168`（`672×504`） | `(112, 18)` (`0.500, 0.107`) | [图集](../../design/spritesheets/blood_knight/blood_knight_atlas_pixel.png) · [法线](../../design/spritesheets/blood_knight/blood_knight_atlas_pixel_normal.png) · [QA 表](../../design/spritesheets/blood_knight/preview/blood_knight_qa_contact.png) · [重劈GIF](../../design/spritesheets/blood_knight/preview/blood_knight_anim_cleave.gif) |
| **`blood_bat`** | 3 动作 / 18 帧 | `160×128`（`480×384`） | `(80, 64)` (`0.500, 0.500`) | [图集](../../design/spritesheets/blood_bat/blood_bat_atlas_pixel.png) · [法线](../../design/spritesheets/blood_bat/blood_bat_atlas_pixel_normal.png) · [QA 表](../../design/spritesheets/blood_bat/preview/blood_bat_qa_contact.png) · [俯冲GIF](../../design/spritesheets/blood_bat/preview/blood_bat_anim_dive.gif) |
| **`blood_priest`** | 2 动作 / 15 帧 | `160×128`（`480×384`） | `(80, 14)` (`0.500, 0.109`) | [图集](../../design/spritesheets/blood_priest/blood_priest_atlas_pixel.png) · [法线](../../design/spritesheets/blood_priest/blood_priest_atlas_pixel_normal.png) · [QA 表](../../design/spritesheets/blood_priest/preview/blood_priest_qa_contact.png) · [施法GIF](../../design/spritesheets/blood_priest/preview/blood_priest_anim_cast.gif) |

---

## 5. 本地重跑、单条调参、手工兜底与 Unity 导入

### 5.1 常用 CLI 命令
```bash
# 1. 如新增 Mixamo .fbx，先更新 tools/mixamo_jobs_config.json 并重建 3D 轨迹缓存：
python3 tools/extract_fbx_trajectories.py

# 2. 全量重跑全部 8 个实体 50 条动画（约 50s）：
.venv/bin/python3 tools/build_spritesheets.py --all

# 3. 仅重跑单个实体（例如修改了 pipeline_manifest.json 中某条目的 explicit_keyframes / tempo_mult）：
.venv/bin/python3 tools/build_spritesheets.py --entity mordecai
```

### 5.2 快速微调与手工替换逃生口
- **微调单条动作节奏或强制指定关键帧**：直接编辑 [`design/spritesheets/pipeline_manifest.json`](../../design/spritesheets/pipeline_manifest.json) 中对应条目的 `tempo_mult`、`trim_frames: [start, end]`、`scale_override` 或 `explicit_keyframes: [0, 18, 32, ...]`，再跑 `--entity <entity_id>` 即可在数秒内刷新图集、法线与 GIF。
- **手工兜底 PNG 覆盖**：若极个别特殊帧需要 Photoshop / Aseprite 精修，将按实体 `cell_w × cell_h` 尺寸排列的多张透明 `.png` 放入 `design/spritesheets/overrides/<clip_id>/`（按文件名排序），流水线将自动跳过视频提取而接管色盘量化、法线合成与图集打包。

### 5.3 Unity 6 URP 一键入库流程
1. 将 [`tools/unity/BloodDebtSpriteSheetImporter.cs`](../../tools/unity/BloodDebtSpriteSheetImporter.cs) 放入 Unity 工程的 `Assets/_Project/Scripts/Editor/`。
2. 将 `design/spritesheets/<entity_id>/` 下的 `*_atlas_pixel.png`、`*_atlas_pixel_normal.png`、`*_atlas_pixel.json` 拷贝到 Unity 的 `Assets/_Project/Art/Spritesheets/<entity_id>/`。
3. 点击 Unity 顶部菜单 **`Blood Debt -> Sprites -> Import All Sprite Atlases`**，脚本将自动设置 `FilterMode.Point` + 关闭 Mipmap + 无压缩 + `PPU=32`、绑定 `_NormalMap` 次级纹理、写入精准 `pivot_norm` 切片，并按还原后的 `frame_durations_ms` 生成 `.anim` 文件。
