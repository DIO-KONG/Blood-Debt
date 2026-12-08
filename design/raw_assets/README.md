# `design/raw_assets/` 原始美术资产目录与统一命名规范

> **对应生产手册**：[`docs/art/04_AIGC_Prompt_Bible.md`](../../docs/art/04_AIGC_Prompt_Bible.md)

---

## 1. 目录结构

```text
design/raw_assets/
├── characters/                    # 双主角（Ch 1.1, Ch 2, Ch 3.1–3.2, Ch 4）
│   ├── mordecai/                  # 莫德凯 · 阿什福德（持灯压制态）
│   │   ├── refs/                  # 基准设定图（turnaround / side_profile）
│   │   ├── anchors/               # 按需极值/起始锚点图（16:9 绿幕）
│   │   ├── mixamo/                # Mixamo 原始动作模板（.fbx）
│   │   └── motions/               # Omni 1.2 原始绿幕动作母片（.mp4）
│   └── viego/                     # 佛耶戈 · 冯 · 卡斯坦因（狂暴接管态）
│       ├── refs/
│       ├── anchors/
│       ├── mixamo/
│       └── motions/
├── enemies/                       # 6 类双势力敌人（Ch 1.2, Ch 3.3, Ch 4）
│   ├── blood_thrall/              # [P0] 血奴杂兵 / 狂热教徒
│   ├── inquisitor/                # [P0] 教廷火铳手 / 高台弩手
│   ├── silver_sentinel/           # [P0] 圣银重盾卫兵
│   ├── blood_knight/              # [P1] 重甲血骑（守关精英）
│   ├── blood_bat/                 # [P1] 血蝠斥候（空怪）
│   └── blood_priest/              # [P2] 猩红血祭司
│       └── (各目录下统一包含 refs/、mixamo/[人形]、motions/)
├── props/                         # 核心交互物（Ch 5.1 / 08 §5.2：宝箱双态 / 可撞碎木门 / 圣油祭坛）
├── vfx/                           # 专有黑底特效（Ch 5.2：.mp4，#000000 纯黑底）
└── environments/                  # 通用结构件与三大中世纪主题地图母板/视差背景（08 §5.2–5.5）
    ├── common/                    # [P0] 跨关通用单向跳台、吊链与铁地刺三合一结构件
    ├── t01_outer_wall/            # [P0] Theme 01：雨夜外城刑场与城垛
    ├── t02_blood_fortress/        # [P1] Theme 02：血染要塞回廊与钟楼
    └── t03_alchemical_crypt/      # [P2] Theme 03：地下炼金地窖与旧王陵
```

---

## 2. 统一命名逻辑

全目录严格遵守 **全小写 `snake_case`**，禁用空格、点号（`.`）、中文、省略号及平台随机哈希后缀，确保文件即便拖入 Google Flow / Blender / 后处理脚本也能自解释：

```text
<entity_id>_<asset_type>_<name>[_<variant>].<ext>
```

| 字段 | 取值规则 | 说明 |
| :--- | :--- | :--- |
| **`<entity_id>`** | `mordecai`, `viego`, `blood_thrall`, `inquisitor`, `silver_sentinel`, `blood_knight`, `blood_bat`, `blood_priest`, `prop`, `vfx`, `env` | 角色/怪物用实体 ID；交互物/特效/场景用域前缀 |
| **`<asset_type>`** | `ref` / `anchor` / `mixamo` / `anim`（角色与怪物）；`prop` / `vfx` / `env` 已在前缀体现 | `ref`=基准设定图，`anchor`=Ch2极值锚点图，`mixamo`=Mixamo `.fbx`模板，`anim`=动作母片（`.mp4` 或 `1x4` 胶片条） |
| **`<name>`** | 简短动作或部件名，如 `side_profile`, `turnaround`, `idle`, `run`, `slash_a`, `door_bash` | 动作名去掉冗余词（不用 `holding_lantern` / `in_place` / `stance`） |
| **`[_<variant>]`** | 可选，如 `_1x4`（Ch 4.5 胶片条）、`_far` / `_mid`（视差层）、`_cracked` / `_shatter`（交互物状态） | 仅在存在多版本/多层时追加 |

---

## 3. 全资产命名清单与当前状态（对齐 `04_AIGC_Prompt_Bible.md`）

### 3.1 双主角（`characters/`）
| 角色 | 类型 | 目标文件名 | 优先级 | 状态 |
| :--- | :--- | :--- | :---: | :---: |
| 莫德凯 | 三视图 | `mordecai/refs/mordecai_ref_turnaround.jpg` | P0 | ✅ |
| 莫德凯 | 绿幕正侧面基图 | `mordecai/refs/mordecai_ref_side_profile.jpg` | P0 | ✅ |
| 莫德凯 | 极值锚点（开火后坐 `2:3` / 砸灯变身 `16:9`） | `mordecai/anchors/mordecai_anchor_shoot_recoil.jpg` ✅<br>`mordecai/anchors/mordecai_anchor_lantern_slam.jpg` ✅ | P0 / P1 | ✅ |
| 莫德凯 | Mixamo 模板（`.fbx`） | `mordecai/mixamo/mordecai_mixamo_{slash_a,slash_b,shoot,roll,fall_to_roll,jump,fall_idle,land,hit,death,interact}.fbx`（共 11 份） | P0–P1 | ✅ |
| 莫德凯 | 动作母片（`.mp4`） | 已完成（15 份 ✅）：`idle`, `run`, `slash_a`, `slash_b`, `shoot`, `roll`, `fall_to_roll`, `jump`, `fall_idle`, `land`, `hit`, `death`, `interact`, `transform`, `reload` | P0–P2 | 15/15 ✅ |
| 佛耶戈 | 三视图 | `viego/refs/viego_ref_turnaround.jpg` | P0 | ✅ |
| 佛耶戈 | 绿幕正侧面基图 | `viego/refs/viego_ref_side_profile.jpg` | P0 | ✅ |
| 佛耶戈 | 极值锚点（血影冲刺 `16:9` / 45°疾跑备选） | `viego/anchors/viego_anchor_blood_dash.jpg` ✅<br>`viego/anchors/viego_anchor_sprint_peak.jpg` *(备选暂跳过)* | P0 / 备选 | ✅（核心就绪） |
| 佛耶戈 | Mixamo 模板（`.fbx`） | `viego/mixamo/viego_mixamo_{run,claw_1,claw_2,claw_combo,claw_pounce,death,roar}.fbx`（共 7 份；跳跃/滞空共用 `mordecai/mixamo/{jump,fall_idle,land}.fbx`） | P0–P1 | ✅（待补破门） |
| 佛耶戈 | 动作母片（`.mp4`） | 已完成（12 份 ✅）：`idle`, `run`, `claw_1`, `claw_2`, `claw_3`, `jump`, `fall_idle`, `land`, `hit`, `death`, `roar`, `dash`<br>⏭️ 不做：`claw_combo` / `slam`（过复杂）、`door_bash`（游戏内顿挫替代） | P0–P2 | 12/12 ✅ |

### 3.2 六类敌人（`enemies/`）
| 敌人 | 实体 ID | 优先级 | 基准图（`refs/`） | Mixamo 模板（`mixamo/`） | 规划动作母片（`motions/<id>_anim_<action>.mp4`） |
| :--- | :--- | :---: | :--- | :--- | :--- |
| 血奴杂兵 / 狂热教徒 | `blood_thrall` | 🔴 P0 | `blood_thrall_ref_side_profile.jpg` ✅ | `blood_thrall_mixamo_{run,attack,death}.fbx` ✅ | 已完成（5/5 ✅）：`idle`, `run`, `attack`, `hit`, `death` |
| 教廷火铳手 | `inquisitor` | 🔴 P0 | `inquisitor_ref_side_profile.jpg` ✅ | `inquisitor_mixamo_{walk,shoot,death}.fbx` ✅ | 已完成（5/5 ✅）：`idle`, `walk`, `shoot`, `hit`, `death` |
| 圣银重盾卫兵 | `silver_sentinel` | 🔴 P0 | `silver_sentinel_ref_side_profile.jpg` ✅ | `silver_sentinel_mixamo_{walk,attack,death}.fbx` ✅ | 已完成（4 份 ✅）：`idle`, `walk`, `attack`, `death` ｜ ⏭️ 不做：`hit`（游戏内顿挫替代） |
| 重甲血骑（精英） | `blood_knight` | 🟡 P1 | `blood_knight_ref_side_profile.jpg` ✅ | ✅ 共用 `silver_sentinel/mixamo/{walk,attack,death}.fbx` | 已完成（4 份 ✅）：`idle`, `walk`, `cleave`, `death` ｜ ⬜ 缺：`hit`（待确认） |
| 血蝠斥候（空怪） | `blood_bat` | 🟡 P1 | `blood_bat_ref_side_profile.jpg` ✅ | — *(非人形)* | 已完成（3/3 ✅）：`hover`, `dive`, `death` |
| 猩红血祭司 | `blood_priest` | 🟢 P2 | `blood_priest_ref_side_profile.jpg` ✅ | ⬜ 待补充 | 已完成（2 份 ✅）：`idle`, `cast` ｜ ⏭️ 不做：`hit` / `death`（简化为受击特效消失退场） |

*(注：若某杂兵动作走 Ch 4.5 节 1×4 胶片条，命名追加 `_1x4`，如 `blood_thrall_anim_death_1x4.jpg`。)*

### 3.3 交互物、VFX 与三主题场景（对齐 `04` Ch 5 与 `08` §5）
- **交互物（`props/`，🔴 P0）**：
  - `prop_chest_closed.jpg` ✅
  - `prop_chest_aftermath.jpg` ✅
  - `prop_wooden_door_cracked.jpg` ✅
  - `prop_wooden_door_shatter.mp4` *(可选；未提供则走碎木刚体慢放)*
  - `prop_sacred_altar_idle.jpg` ✅
- **专有特效（`vfx/`，#000000 纯黑底）**：
  - `vfx_lantern_shatter.mp4`（🔴 P0）
  - `vfx_silver_bullet.mp4`（🟡 P1）
  - `vfx_blood_wave.mp4`（🟡 P1）
- **通用结构件与三主题地图母板/视差背景（`environments/`）**：
  - `common/env_common_structural_kit.jpg`（🔴 P0）✅
  - `t01_outer_wall/env_t01_outer_wall_{far,mid,terrain_fill,terrain_island,bg_wall,props}.jpg`（🔴 P0，6/6 ✅）
  - `t02_blood_fortress/env_t02_blood_fortress_{far,mid,terrain_fill,terrain_island,bg_wall,props}.jpg`（🟡 P1，6/6 ✅）
  - `t03_alchemical_crypt/env_t03_alchemical_crypt_{far,mid,terrain_fill,terrain_island,bg_wall,props}.jpg`（🟢 P2，6/6 ✅）
