using System;
using System.Collections.Generic;
using System.IO;
using BloodDebt.Core;
using BloodDebt.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace BloodDebt.Editor
{
    /// <summary>
    /// Editor builder helpers for Milestone M9 (Non-Blocking Pipeline):
    /// Curated concept-art import to Assets/_Project/Art/Codex/, 6 CutsceneScriptSO assets,
    /// MainMenu Codex &amp; Gallery + MenuBackdropVideoController, and Gameplay_Run CutscenePlayerController.
    /// </summary>
    public static class BloodDebtM9Setup
    {
        public const string CodexArtDir = "Assets/_Project/Art/Codex";
        public const string CutscenesConfigDir = "Assets/_Project/Configs/Cutscenes";
        public const string VideoCgDir = "Assets/_Project/Video/CG";

        public static IEnumerable<LocalizationEntry> GetM9LocalizationEntries()
        {
            return new[]
            {
                // MainMenu Buttons
                L("MENU_CODEX_BTN", "血债手札", "Codex"),
                L("MENU_GALLERY_BTN", "记忆回廊", "Gallery"),

                // Cutscene Skip & Subtitles
                L("CG_SKIP_HINT", "长按 [Space] 或 [Esc] 跳过", "Hold [Space] / [Esc] to Skip"),
                L("CG_00_TITLE", "血夜残碑 · 主幕景", "Title Vigil · Rain Over Carstein"),
                L("CG_00_DESC", "暴雨古堡城垛之上，圣油提灯与绯红残影的无声对峙。", "Lantern flame and crimson shadow confronting above the storm-lashed ramparts."),
                L("CG_01_TITLE", "序幕 · 圣银封血瓶", "Opening · The Shattered Vial"),
                L("CG_01_DESC", "外城铁闸落下的雨夜，莫德凯燃尽最后誓约追讨叛徒。", "On the night the portcullis sealed, Mordecai kindled his final oath."),
                L("CG_02_TITLE", "第二幕 · 血染钟楼回廊", "Act II · Cloister of Blood"),
                L("CG_02_DESC", "穿破外城铁门踏入血染要塞，王后逝去的记忆在红光中闪现。", "Beyond the broken outer gate lies the crimson fortress where Isolde's echo lingers."),
                L("CG_02_LINE1", "“百年前的钟楼回廊仍在淌血……康拉德把她的名字刻成了禁令。”", "\"The belfry cloister still bleeds after a century... Konrad carved her name into a curse.\""),
                L("CG_02_LINE2", "佛耶戈低笑：「那就拆了他的钟楼，一寸一寸找回来。」", "Viego whispers: \"Then tear down his towers, stone by bloodstained stone.\""),
                L("CG_03_TITLE", "第三幕 · 幽绿炼金禁窖", "Act III · Alchemical Crypt"),
                L("CG_03_DESC", "沿螺旋石阶坠入圣银封窖，大主教与叛主的密谋即将终结。", "Descending the phosphor-lit crypt stairs toward the final reckoning."),
                L("CG_03_LINE1", "“螺旋石阶尽头是瓦莱里乌斯的圣银封棺——提灯也快饮饱了血。”", "\"At the bottom lies Valerius's silver seal—and the lantern thirsts for one last debt.\""),
                L("CG_03_LINE2", "莫德凯拉紧燧发击锤：「十步之内，圣银必穿胸膛。」", "Mordecai cocks his flintlock: \"Ten paces. Silver answers steel.\""),
                L("CG_04_TITLE", "终局 · 残灯永夜", "Ending · Vigil Unending"),
                L("CG_04_DESC", "叛徒虽已伏诛，提灯仍在灼烧血誓，猎人与古王的共生未完待续。", "The traitors lie fallen, yet the lantern burns on—hunter and king still bound."),
                L("CG_04_LINE1", "“瓦莱里乌斯与康拉德伏诛了，但玻璃灯罩里的眼神还未闭上……”", "\"Valerius and Konrad have fallen, yet the eyes behind the lantern glass refuse to close...\""),
                L("CG_04_LINE2", "「别熄灯，莫德凯。真正的长夜才刚刚开始。」", "\"Keep the flame lit, Mordecai. The longest night has only begun.\""),
                L("CG_05_TITLE", "真结局 · 血债终偿（Oath V）", "True Ending · Blood Debt Settled"),
                L("CG_05_DESC", "血王冠冕归于尘埃，伊苏尔德的温柔余晖散尽长夜，提灯首次真正熄灭。", "The Crown shatters to dust; Isolde's warm embers scatter the storm, and the lantern finally rests."),
                L("CG_05_LINE1", "“卡斯坦因最后的冠冕化作微尘，她的发簪不再冰冷。”", "\"Carstein's last crown turns to ash; her silver hairpin grows warm once more.\""),
                L("CG_05_LINE2", "莫德凯吹灭提灯，独自走向久违的黎明：「债已清，安息吧，陛下。」", "Mordecai exhales the flame and steps into dawn: \"The debt is paid. Rest now, my King.\""),

                // Gallery UI
                L("GALLERY_TITLE", "记 忆 回 廊 · 影 像 典 藏", "MEMORY GALLERY · CHRONICLE REELS"),
                L("GALLERY_SUMMARY_FMT", "已解锁记忆片段：{0} / {1}   （将 Google Flow .mp4 放入 Video/CG 目录即可无缝替换为高清动画）", "Unlocked Reels: {0} / {1}   (Drop Google Flow .mp4 into Video/CG to auto-upgrade from artwork fallback)"),
                L("GALLERY_LOCKED_CARD", "未解锁记忆", "Locked Memory"),
                L("GALLERY_BADGE_LOCKED", "通关对应幕/厄兆解锁", "Play Campaign / Oath V to Unlock"),
                L("GALLERY_BADGE_MP4", "高清 CG 已装填 · 点击播放", "HD Video Ready · Click to Play"),
                L("GALLERY_BADGE_KENBURNS", "原画动态运镜预览 · 点击播放", "Artwork Ken Burns Preview · Play"),

                // Codex UI
                L("CODEX_TITLE", "血 债 手 札 · 档 案 图 鉴", "BLOOD DEBT CODEX · ARCHIVE"),
                L("CODEX_TAB_CHAR", "双王与宿敌", "Characters"),
                L("CODEX_TAB_BESTIARY", "堕落敌阵", "Bestiary"),
                L("CODEX_TAB_RELICS", "六大圣物", "Relics"),
                L("CODEX_TAB_LORE", "残碑手稿", "Lore Tablets"),
                L("CODEX_ENTRY_LOCKED", "？？？ · 尚待揭晓", "??? · Uncharted Record"),
                L("CODEX_LOCKED_SUB", "尚未在血夜征途中解锁或铭读该记录", "Not yet unlocked during your campaign"),
                L("CODEX_LOCKED_BODY", "提示：通过「血誓祭台」解锁对应圣物、或于各幕开端寻获发光古旧石碑按 [E] 铭读后，此处档案将永久亮起。", "Tip: Unlock pool Relics at the Blood Sanctum or inspect glowing Lore Tablets [E] at Act entrances to reveal this folio."),

                // Codex Characters (5)
                L("CX_CHAR_MORDECAI_T", "猎人 · 莫德凯", "Mordecai · Lantern Hunter"),
                L("CX_CHAR_MORDECAI_S", "双生契约现世载体 / 圣银燧发手与长剑", "Living Vessel · Steel Blade & Silver Flintlock"),
                L("CX_CHAR_MORDECAI_B", "出身北境守夜教团的冷峻猎手。左腰悬炼金青铜提灯，右肋藏短柄圣银燧发铳。他既借提灯镇压古王狂性，又被迫以鲜血喂养灯火，在秩序与失控的刀尖上独行。",
                    "A grim witch-hunter raised by the northern vigil order. Bearing an alchemical bronze lantern and a silver flintlock, he cages an ancient king's wrath inside glass while feeding it blood to survive."),
                L("CX_CHAR_VIEGO_T", "血王 · 佛耶戈·卡斯坦因", "Viego von Carstein · Blood King"),
                L("CX_CHAR_VIEGO_S", "破碎古王 / 血债沸腾暴走形态", "Shattered Sovereign · Awakened Blood Frenzy"),
                L("CX_CHAR_VIEGO_B", "曾统御黑铁城邦的卡斯坦因末代君王。王后死于教廷阴谋后，他在绝望中以身躯化作活体圣杯。一旦提灯碎裂，他便撕碎黑袍以百战血爪扫平一切挡路叛徒。",
                    "Last sovereign of Carstein's iron bastion. After his queen fell to Inquisition treachery, he became a living chalice of vengeance. When the lantern shatters, crimson claws carve straight through shields."),
                L("CX_CHAR_ISOLDE_T", "王后 · 伊苏尔德·冯·卡斯坦因", "Isolde von Carstein"),
                L("CX_CHAR_ISOLDE_S", "逝去的卡斯坦因王后 / 一切血债的起点", "Fallen Queen · Origin of the Blood Debt"),
                L("CX_CHAR_ISOLDE_B", "伊苏尔德·冯·卡斯坦因并非病逝。百年前她在要塞回廊遭教廷截杀，心脏被锻入第一盏圣油祭坛。她留在血誓中的温柔余韵，是莫德凯唯一尚未彻底疯狂的锚点。",
                    "Isolde von Carstein did not perish of illness. Ambushed in the fortress cloister by the Inquisition, her heart kindled the first Sacred Altar. Her faint ember keeps the Pact from consuming Mordecai whole."),
                L("CX_CHAR_VALERIUS_T", "大主教 · 瓦莱里乌斯·博尔吉亚", "Archbishop Valerius Borgia"),
                L("CX_CHAR_VALERIUS_S", "圣银审判教团最高枢机 / 密契策划者", "Supreme Prelate · Architect of the Silver Pact"),
                L("CX_CHAR_VALERIUS_B", "瓦莱里乌斯·博尔吉亚宣称以圣银净化血夜，实则利用审判骑士封锁古堡，企图在炼金地窖尽头收割满盈十层的古王血债，重塑由教廷独裁的新世纪。",
                    "Valerius Borgia preaches silver salvation while sealing the castle behind iron gates—seeking to harvest the fully boiled Blood Debt at the bottom of the alchemical crypt."),
                L("CX_CHAR_KONRAD_T", "叛主 · 康拉德·冯·德拉肯", "Lord Konrad von Draken"),
                L("CX_CHAR_KONRAD_S", "第三幕终局死敌 / 篡位血翼统帅", "Act III Arch-Nemesis · Usurper Commander"),
                L("CX_CHAR_KONRAD_B", "康拉德·冯·德拉肯原是卡斯坦因最受信任的近卫伯爵，却与大主教里应外合打开城门。他佩戴篡夺来的血纹披风盘踞在炼金地窖深处，静候旧王前来算清最后血账。",
                    "Once Carstein's most trusted count, Konrad von Draken unbarred the citadel gates for Borgia's silver blades. Waiting deep inside the alchemical crypt, he guards the final reckoning."),

                // Codex Bestiary (6)
                L("CX_MOB_THRALL_T", "血奴步卒", "Blood Thrall"),
                L("CX_MOB_THRALL_S", "杂兵 ｜ 击杀 +1 血债 ｜ 提灯回血源", "Swarm | +1 Blood Debt | Basic Prey"),
                L("CX_MOB_THRALL_B", "失去神智的城堡守兵与农奴，挥舞生锈短剑扑向任何光亮。虽威胁不高，却是维持佛耶戈连杀止血锁、引爆黑火药桶链条的重要血源。",
                    "Frenzied castle levies drawn to lantern light. Fragile alone, yet vital fodder for keeping Viego's Kill-Stanch timer frozen."),
                L("CX_MOB_INQ_T", "教廷火铳手", "Silver Inquisitor"),
                L("CX_MOB_INQ_S", "高危远程 ｜ 唯一掉落银弹补给", "Ranged Marksman | Only Enemy Ammo Drop"),
                L("CX_MOB_INQ_B", "盘踞高台的异端审判弩铳手，拉出醒目猩红激光瞄准线。猎人需以二段跃或精准银弹优先点杀——击杀教廷火铳手是野战中补充圣银弹药的关键途径。",
                    "Elevated marksmen projecting crisp red laser sights. Eliminating Inquisitors is the sole combat way to replenish Silver Bullets."),
                L("CX_MOB_SENTINEL_T", "圣银重盾卫", "Silver Sentinel"),
                L("CX_MOB_SENTINEL_S", "前排铁壁 ｜ 正面免疫斩击 ｜ 需破盾或银弹", "Heavy Shield | Blocks Front Slashes"),
                L("CX_MOB_SENTINEL_B", "手持浇铸圣银方盾的教廷重装骑士。莫德凯正面劈砍会被清脆震开；唯有翻滚绕背、倾泻圣银弹，或靠狂暴血爪与爆破冲击从正面硬生生撕碎其盾牌。",
                    "Armored bulwarks deflecting frontal slashes with silver clang. Flank via Roll, pierce with Silver Bullets, or shatter head-on in Viego frenzy."),
                L("CX_MOB_BAT_T", "猩红血蝠", "Crimson Blood Bat"),
                L("CX_MOB_BAT_S", "空中袭扰 ｜ 滞空预警俯冲", "Aerial Stalker | Telegraph Dive"),
                L("CX_MOB_BAT_B", "栖息于外城垛口与拱顶暗影中的嗜血巨蝠。悬停蓄力后会沿斜线高速俯冲，逼迫玩家善用跳跃斩击或高台反制。",
                    "Winged predators clinging beneath battlements and vaulted arches, diving diagonally after a brief hover telegraph."),
                L("CX_MOB_PRIEST_T", "猩红血祭司", "Crimson Blood Priest"),
                L("CX_MOB_PRIEST_S", "核心辅助 ｜ 赐予友军 +35% 血盾与加速", "Support Caster | Grants +35% Blood Shield"),
                L("CX_MOB_PRIEST_B", "咏唱血仪的堕落神官，定期为周围 8 格内友军罩上猩红护盾与狂暴移速。一旦让祭司长期存活，重甲骑士将变得极难击穿。",
                    "Rites-chanting cultists enveloping nearby allies in Crimson Blood Shields and speed buffs. High-priority target."),
                L("CX_MOB_KNIGHT_T", "重甲血骑 · 关底首领体", "Armored Blood Knight"),
                L("CX_MOB_KNIGHT_S", "霸体大剑精英 ｜ 三幕守关首领核心", "Super-Armor Champion | Act Boss Core"),
                L("CX_MOB_KNIGHT_B", "身披百炼黑铁重甲的无头/面甲剑豪。常规轻击无法打断其巨剑横扫，低于七成血后更会连续劈出两段重斩。需靠过载爆裂 Lv.2 破防或冲刺绕身应对。",
                    "Towering greatsword champions boasting super-armor and enraged two-hit combo cleaves below 70% HP."),

                // Codex Relics (6)
                L("CX_REL_0_S", "初始圣物 ｜ 主动摔灯 AOE + 血盾转化", "Starter Relic | Active Shatter Blast + Shield"),
                L("CX_REL_1_S", "初始圣物 ｜ 火铳贯穿直线 + 双倍血债", "Starter Relic | Line Pierce + Double Debt"),
                L("CX_REL_2_S", "初始圣物 ｜ 血爪发射穿屏剑气波", "Starter Relic | Viego Ranged Bloodwave"),
                L("CX_REL_3_S", "可解锁圣物 ｜ 圣银弹命中引发火药范围爆破", "Pool Relic | Explosive Flintlock Splash"),
                L("CX_REL_4_S", "可解锁圣物 ｜ 血影冲刺穿怪引爆延迟残刺", "Pool Relic | Dash Impale + Cooldown Refund"),
                L("CX_REL_5_S", "可解锁圣物 ｜ 持灯期间周期性凝结圣油护盾", "Pool Relic | Periodic Lantern Shield"),

                // Codex Tablets Subtitle
                L("CODEX_LORE_SUB_0", "第一幕 · 雨夜外城 残碑", "Act I · Outer Wall Tablet"),
                L("CODEX_LORE_SUB_1", "第二幕 · 血染要塞 密札", "Act II · Crimson Fortress Ledger"),
                L("CODEX_LORE_SUB_2", "第三幕 · 炼金地窖 手记", "Act III · Alchemical Crypt Folio")
            };
        }

        private static LocalizationEntry L(string key, string zh, string en)
        {
            return new LocalizationEntry { key = key, speaker = BarkSpeaker.None, zh = zh, en = en };
        }

        public static Dictionary<string, Sprite> ImportCodexConceptArt()
        {
            EnsureFolder(CodexArtDir);
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
            string rawRoot = Path.Combine(projectRoot, "design", "raw_assets");

            var sources = new (string key, string relSrc)[]
            {
                ("mordecai", "characters/mordecai/refs/mordecai_ref_side_profile.jpg"),
                ("mordecai_slam", "characters/mordecai/anchors/mordecai_anchor_lantern_slam.jpg"),
                ("viego", "characters/viego/refs/viego_ref_side_profile.jpg"),
                ("viego_dash", "characters/viego/anchors/viego_anchor_blood_dash.jpg"),
                ("thrall", "enemies/blood_thrall/refs/blood_thrall_ref_side_profile.jpg"),
                ("inquisitor", "enemies/inquisitor/refs/inquisitor_ref_side_profile.jpg"),
                ("sentinel", "enemies/silver_sentinel/refs/silver_sentinel_ref_side_profile.jpg"),
                ("bat", "enemies/blood_bat/refs/blood_bat_ref_side_profile.jpg"),
                ("priest", "enemies/blood_priest/refs/blood_priest_ref_side_profile.jpg"),
                ("knight", "enemies/blood_knight/refs/blood_knight_ref_side_profile.jpg"),
                ("t01_far", "environments/t01_outer_wall/env_t01_outer_wall_far.jpg"),
                ("t02_far", "environments/t02_blood_fortress/env_t02_blood_fortress_far.jpg"),
                ("t03_far", "environments/t03_alchemical_crypt/env_t03_alchemical_crypt_far.jpg"),
                ("altar", "props/prop_sacred_altar_idle.jpg"),
                ("chest", "props/prop_chest_closed.jpg")
            };

            bool copiedAny = false;
            var destPaths = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var (key, relSrc) in sources)
            {
                string srcAbs = Path.Combine(rawRoot, relSrc);
                string dstUnity = $"{CodexArtDir}/{key}.jpg";
                string dstAbs = Path.Combine(Application.dataPath, "_Project", "Art", "Codex", $"{key}.jpg");
                destPaths[key] = dstUnity;

                if (File.Exists(srcAbs))
                {
                    bool needCopy = !File.Exists(dstAbs) || new FileInfo(srcAbs).Length != new FileInfo(dstAbs).Length;
                    if (needCopy)
                    {
                        File.Copy(srcAbs, dstAbs, overwrite: true);
                        copiedAny = true;
                    }
                }
            }

            if (copiedAny)
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }

            var sprites = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            foreach (var kv in destPaths)
            {
                TextureImporter imp = AssetImporter.GetAtPath(kv.Value) as TextureImporter;
                if (imp != null)
                {
                    bool dirty = false;
                    if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; dirty = true; }
                    if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; dirty = true; }
                    if (imp.filterMode != FilterMode.Bilinear) { imp.filterMode = FilterMode.Bilinear; dirty = true; }
                    if (imp.maxTextureSize != 1024) { imp.maxTextureSize = 1024; dirty = true; }
                    if (dirty) imp.SaveAndReimport();
                }

                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(kv.Value);
                if (sp != null) sprites[kv.Key] = sp;
            }
            return sprites;
        }

        public static CutsceneScriptSO[] BuildCutsceneScriptAssets(Dictionary<string, Sprite> art)
        {
            EnsureFolder(CutscenesConfigDir);
            EnsureFolder(VideoCgDir);

            Sprite GetArt(string k) => art != null && art.TryGetValue(k, out Sprite sp) ? sp : null;
            VideoClip FindClip(string fileName)
            {
                string vp = $"{VideoCgDir}/{fileName}";
                return AssetDatabase.LoadAssetAtPath<VideoClip>(vp);
            }

            Color bone = new Color(0.92f, 0.90f, 0.85f, 1f);
            Color crimson = new Color(0.94f, 0.24f, 0.30f, 1f);
            Color gold = new Color(0.90f, 0.76f, 0.44f, 1f);

            var cg0 = CreateOrUpdateCutscene($"{CutscenesConfigDir}/CG_00_MenuLoop.asset", so =>
            {
                so.cutsceneId = CutsceneId.MenuLoop;
                so.videoFileName = "cg_menu_loop.mp4";
                so.videoClip = FindClip(so.videoFileName);
                so.fallbackArtwork = GetArt("t01_far");
                so.fallbackDurationSec = 6.0f;
                so.loopBackgroundOnly = true;
                so.titleLocKey = "CG_00_TITLE";
                so.descLocKey = "CG_00_DESC";
                so.subtitleLines = Array.Empty<CutsceneSubtitleLine>();
            });

            var cg1 = CreateOrUpdateCutscene($"{CutscenesConfigDir}/CG_01_Opening.asset", so =>
            {
                so.cutsceneId = CutsceneId.Opening;
                so.videoFileName = "cg_opening.mp4";
                so.videoClip = FindClip(so.videoFileName);
                so.fallbackArtwork = GetArt("mordecai_slam");
                so.fallbackDurationSec = 6.5f;
                so.loopBackgroundOnly = false;
                so.titleLocKey = "CG_01_TITLE";
                so.descLocKey = "CG_01_DESC";
                so.subtitleLines = new[]
                {
                    new CutsceneSubtitleLine { startSec = 0.2f, endSec = 3.2f, locKey = "INTRO_01", speakerColor = bone },
                    new CutsceneSubtitleLine { startSec = 3.4f, endSec = 6.4f, locKey = "INTRO_02", speakerColor = crimson }
                };
            });

            var cg2 = CreateOrUpdateCutscene($"{CutscenesConfigDir}/CG_02_Act2Fortress.asset", so =>
            {
                so.cutsceneId = CutsceneId.Act2Fortress;
                so.videoFileName = "cg_act2_fortress.mp4";
                so.videoClip = FindClip(so.videoFileName);
                so.fallbackArtwork = GetArt("t02_far");
                so.fallbackDurationSec = 6.0f;
                so.loopBackgroundOnly = false;
                so.titleLocKey = "CG_02_TITLE";
                so.descLocKey = "CG_02_DESC";
                so.subtitleLines = new[]
                {
                    new CutsceneSubtitleLine { startSec = 0.2f, endSec = 2.9f, locKey = "CG_02_LINE1", speakerColor = gold },
                    new CutsceneSubtitleLine { startSec = 3.1f, endSec = 5.9f, locKey = "CG_02_LINE2", speakerColor = crimson }
                };
            });

            var cg3 = CreateOrUpdateCutscene($"{CutscenesConfigDir}/CG_03_Act3Crypt.asset", so =>
            {
                so.cutsceneId = CutsceneId.Act3Crypt;
                so.videoFileName = "cg_act3_crypt.mp4";
                so.videoClip = FindClip(so.videoFileName);
                so.fallbackArtwork = GetArt("t03_far");
                so.fallbackDurationSec = 6.0f;
                so.loopBackgroundOnly = false;
                so.titleLocKey = "CG_03_TITLE";
                so.descLocKey = "CG_03_DESC";
                so.subtitleLines = new[]
                {
                    new CutsceneSubtitleLine { startSec = 0.2f, endSec = 2.9f, locKey = "CG_03_LINE1", speakerColor = bone },
                    new CutsceneSubtitleLine { startSec = 3.1f, endSec = 5.9f, locKey = "CG_03_LINE2", speakerColor = gold }
                };
            });

            var cg4 = CreateOrUpdateCutscene($"{CutscenesConfigDir}/CG_04_EndingNormal.asset", so =>
            {
                so.cutsceneId = CutsceneId.EndingNormal;
                so.videoFileName = "cg_ending_normal.mp4";
                so.videoClip = FindClip(so.videoFileName);
                so.fallbackArtwork = GetArt("viego_dash");
                so.fallbackDurationSec = 6.5f;
                so.loopBackgroundOnly = false;
                so.titleLocKey = "CG_04_TITLE";
                so.descLocKey = "CG_04_DESC";
                so.subtitleLines = new[]
                {
                    new CutsceneSubtitleLine { startSec = 0.2f, endSec = 3.2f, locKey = "CG_04_LINE1", speakerColor = bone },
                    new CutsceneSubtitleLine { startSec = 3.4f, endSec = 6.4f, locKey = "CG_04_LINE2", speakerColor = crimson }
                };
            });

            var cg5 = CreateOrUpdateCutscene($"{CutscenesConfigDir}/CG_05_EndingTrue.asset", so =>
            {
                so.cutsceneId = CutsceneId.EndingTrue;
                so.videoFileName = "cg_ending_true.mp4";
                so.videoClip = FindClip(so.videoFileName);
                so.fallbackArtwork = GetArt("t01_far");
                so.fallbackDurationSec = 6.5f;
                so.loopBackgroundOnly = false;
                so.titleLocKey = "CG_05_TITLE";
                so.descLocKey = "CG_05_DESC";
                so.subtitleLines = new[]
                {
                    new CutsceneSubtitleLine { startSec = 0.2f, endSec = 3.2f, locKey = "CG_05_LINE1", speakerColor = gold },
                    new CutsceneSubtitleLine { startSec = 3.4f, endSec = 6.4f, locKey = "CG_05_LINE2", speakerColor = bone }
                };
            });

            return new[] { cg0, cg1, cg2, cg3, cg4, cg5 };
        }

        private static CutsceneScriptSO CreateOrUpdateCutscene(string path, Action<CutsceneScriptSO> configure)
        {
            CutsceneScriptSO so = AssetDatabase.LoadAssetAtPath<CutsceneScriptSO>(path);
            if (so == null)
            {
                so = ScriptableObject.CreateInstance<CutsceneScriptSO>();
                AssetDatabase.CreateAsset(so, path);
            }
            configure?.Invoke(so);
            EditorUtility.SetDirty(so);
            return so;
        }

        public static void WireMainMenuM9Ui(
            GameObject canvasGo,
            MainMenuPresenter presenter,
            CutsceneScriptSO[] cutscenes,
            Dictionary<string, Sprite> art,
            TMP_FontAsset cjkFont,
            Sprite panelSprite,
            Sprite cardSprite,
            Sprite btnDarkSprite,
            Sprite btnCrimsonSprite,
            Sprite barFillSprite,
            Sprite dividerSprite)
        {
            if (canvasGo == null || presenter == null) return;

            Color parchment = new Color(0.922f, 0.886f, 0.824f, 1f);
            Color gold = new Color(0.863f, 0.722f, 0.431f, 1f);
            Color crimson = new Color(0.92f, 0.24f, 0.30f, 1f);

            // 1. Menu Backdrop Video/Ken Burns Controller above BgBackdrop / BackdropArtwork
            Transform bgArtTf = canvasGo.transform.Find("BackdropArtwork");
            Transform bgVeilTf = canvasGo.transform.Find("BgVeil");
            var videoBgGo = new GameObject("BackdropVideoRaw");
            videoBgGo.transform.SetParent(canvasGo.transform, false);
            if (bgVeilTf != null)
            {
                videoBgGo.transform.SetSiblingIndex(bgVeilTf.GetSiblingIndex());
            }
            var videoBgRt = videoBgGo.AddComponent<RectTransform>();
            videoBgRt.anchorMin = Vector2.zero;
            videoBgRt.anchorMax = Vector2.one;
            videoBgRt.offsetMin = Vector2.zero;
            videoBgRt.offsetMax = Vector2.zero;
            var videoBgRaw = videoBgGo.AddComponent<RawImage>();
            videoBgRaw.color = new Color(0.68f, 0.65f, 0.72f, 1f);
            videoBgRaw.raycastTarget = false;
            videoBgGo.SetActive(false);

            var backdropCtrl = canvasGo.GetComponent<MenuBackdropVideoController>();
            if (backdropCtrl == null) backdropCtrl = canvasGo.AddComponent<MenuBackdropVideoController>();
            CutsceneScriptSO menuLoop = cutscenes != null && cutscenes.Length > 0 ? cutscenes[0] : null;
            backdropCtrl.WireReferences(menuLoop, videoBgRaw, bgArtTf != null ? bgArtTf.GetComponent<RectTransform>() : null);

            // 2. Top bar Codex & Gallery buttons (no overlap with Settings @0.11, Sanctum @0.32, Lang @0.87)
            Button codexBtn = CreateButton(canvasGo.transform, "BtnMenuCodex", "血债手札", 19, new Vector2(0.51f, 0.93f), new Vector2(210f, 54f), btnDarkSprite, gold, cjkFont, out TextMeshProUGUI codexLbl);
            Button galleryBtn = CreateButton(canvasGo.transform, "BtnMenuGallery", "记忆回廊", 19, new Vector2(0.65f, 0.93f), new Vector2(220f, 54f), btnDarkSprite, parchment, cjkFont, out TextMeshProUGUI galleryLbl);

            // 3. Shared Cutscene Overlay on _UI_MainMenuCanvas (rendered above overlays when playing from Gallery)
            CutscenePlayerController cgPlayer = BuildCutsceneOverlay(canvasGo, cutscenes, pauseGameplay: false, cjkFont, panelSprite, btnCrimsonSprite, barFillSprite);

            // 4. Codex Overlay Panel
            CodexPresenter codexPresenter = BuildCodexOverlay(canvasGo, art, cjkFont, panelSprite, cardSprite, btnDarkSprite, btnCrimsonSprite, dividerSprite, parchment, gold, crimson);

            // 5. Gallery Overlay Panel (ensure CutsceneOverlay renders above GalleryOverlay!)
            GalleryPresenter galleryPresenter = BuildGalleryOverlay(canvasGo, cutscenes, cgPlayer, cjkFont, panelSprite, cardSprite, btnCrimsonSprite, dividerSprite, parchment, gold);

            Transform cgOverlayTf = canvasGo.transform.Find("CutsceneOverlay");
            if (cgOverlayTf != null) cgOverlayTf.SetAsLastSibling();

            presenter.WireM9CodexAndGallery(codexBtn, codexLbl, codexPresenter, galleryBtn, galleryLbl, galleryPresenter);
        }

        public static void WireGameplayRunM9Ui(
            GameObject uiCanvasGo,
            CutsceneScriptSO[] cutscenes,
            TMP_FontAsset cjkFont,
            Sprite panelSprite,
            Sprite btnCrimsonSprite,
            Sprite barFillSprite)
        {
            if (uiCanvasGo == null) return;
            BuildCutsceneOverlay(uiCanvasGo, cutscenes, pauseGameplay: true, cjkFont, panelSprite, btnCrimsonSprite, barFillSprite);
        }

        private static CutscenePlayerController BuildCutsceneOverlay(
            GameObject canvasGo,
            CutsceneScriptSO[] cutscenes,
            bool pauseGameplay,
            TMP_FontAsset cjkFont,
            Sprite panelSprite,
            Sprite btnCrimsonSprite,
            Sprite barFillSprite)
        {
            Transform old = canvasGo.transform.Find("CutsceneOverlay");
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

            var overlay = CreateSolidPanel(canvasGo.transform, "CutsceneOverlay", new Color(0.01f, 0.01f, 0.015f, 0.98f), raycastTarget: true);

            var fallbackGo = new GameObject("FallbackArtImage");
            fallbackGo.transform.SetParent(overlay.transform, false);
            var fbRt = fallbackGo.AddComponent<RectTransform>();
            fbRt.anchorMin = new Vector2(0.04f, 0.14f);
            fbRt.anchorMax = new Vector2(0.96f, 0.90f);
            fbRt.offsetMin = Vector2.zero;
            fbRt.offsetMax = Vector2.zero;
            var fallbackImg = fallbackGo.AddComponent<Image>();
            fallbackImg.preserveAspect = true;
            fallbackImg.raycastTarget = false;

            var videoGo = new GameObject("VideoRawImage");
            videoGo.transform.SetParent(overlay.transform, false);
            var vidRt = videoGo.AddComponent<RectTransform>();
            vidRt.anchorMin = new Vector2(0.04f, 0.14f);
            vidRt.anchorMax = new Vector2(0.96f, 0.90f);
            vidRt.offsetMin = Vector2.zero;
            vidRt.offsetMax = Vector2.zero;
            var videoRaw = videoGo.AddComponent<RawImage>();
            videoRaw.raycastTarget = false;

            var titleBanner = CreateTmpText(
                overlay.transform, "CutsceneTitle", "CG", 24,
                new Vector2(0.06f, 0.91f), new Vector2(0.75f, 0.98f), Vector2.zero, Vector2.zero,
                TextAlignmentOptions.MidlineLeft, new Color(0.863f, 0.722f, 0.431f, 1f), cjkFont);

            var subBar = CreateSpriteBox(
                overlay.transform, "SubtitleBar",
                new Vector2(0.5f, 0.08f), new Vector2(0.5f, 0.08f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(1420f, 108f),
                panelSprite, Image.Type.Sliced, new Color(0.96f, 0.94f, 0.92f, 0.92f));
            var subTxt = CreateTmpText(
                subBar.transform, "SubtitleText", "", 24,
                new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f), Vector2.zero, Vector2.zero,
                TextAlignmentOptions.Center, new Color(0.922f, 0.886f, 0.824f, 1f), cjkFont);

            Button skipBtn = CreateButton(
                overlay.transform, "BtnSkipCutscene", "跳过", 16,
                new Vector2(0.88f, 0.94f), new Vector2(300f, 46f),
                btnCrimsonSprite, new Color(0.922f, 0.886f, 0.824f, 1f), cjkFont, out TextMeshProUGUI skipLbl);

            var ringGo = new GameObject("SkipHoldProgress");
            ringGo.transform.SetParent(skipBtn.transform, false);
            var ringRt = ringGo.AddComponent<RectTransform>();
            ringRt.anchorMin = new Vector2(0f, 0f);
            ringRt.anchorMax = new Vector2(1f, 0.14f);
            ringRt.offsetMin = new Vector2(6f, 2f);
            ringRt.offsetMax = new Vector2(-6f, -2f);
            var skipRing = ringGo.AddComponent<Image>();
            skipRing.sprite = barFillSprite;
            skipRing.type = Image.Type.Filled;
            skipRing.fillMethod = Image.FillMethod.Horizontal;
            skipRing.fillOrigin = 0;
            skipRing.fillAmount = 0f;
            skipRing.color = new Color(0.863f, 0.722f, 0.431f, 1f);

            var ctrl = canvasGo.GetComponent<CutscenePlayerController>();
            if (ctrl == null) ctrl = canvasGo.AddComponent<CutscenePlayerController>();
            ctrl.WireReferences(cutscenes, pauseGameplay, overlay, videoRaw, fallbackImg, titleBanner, subTxt, skipLbl, skipRing, skipBtn);
            return ctrl;
        }

        private static CodexPresenter BuildCodexOverlay(
            GameObject canvasGo,
            Dictionary<string, Sprite> art,
            TMP_FontAsset cjkFont,
            Sprite panelSprite,
            Sprite cardSprite,
            Sprite btnDarkSprite,
            Sprite btnCrimsonSprite,
            Sprite dividerSprite,
            Color parchment,
            Color gold,
            Color crimson)
        {
            Transform old = canvasGo.transform.Find("CodexOverlay");
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

            var overlay = CreateSolidPanel(canvasGo.transform, "CodexOverlay", new Color(0.01f, 0.01f, 0.015f, 0.86f), raycastTarget: true);
            var box = CreateSpriteBox(overlay.transform, "CodexBox", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1380f, 860f), panelSprite, Image.Type.Sliced, Color.white);

            TextMeshProUGUI titleTxt = CreateTmpText(box.transform, "CodexTitle", "血 债 手 札", 32, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -64f), new Vector2(-24f, -16f), TextAlignmentOptions.Center, gold, cjkFont);
            CreateSpriteBox(box.transform, "CodexDivider", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -72f), new Vector2(620f, 14f), dividerSprite, Image.Type.Simple, Color.white);

            var tabBtns = new Button[4];
            var tabLbls = new TextMeshProUGUI[4];
            for (int i = 0; i < 4; i++)
            {
                float ax = 0.18f + i * 0.213f;
                tabBtns[i] = CreateButton(box.transform, $"CodexTab_{i}", "分类", 18, new Vector2(ax, 0.84f), new Vector2(260f, 48f), btnDarkSprite, parchment, cjkFont, out tabLbls[i]);
            }

            var entryBtns = new Button[6];
            var entryLbls = new TextMeshProUGUI[6];
            for (int i = 0; i < 6; i++)
            {
                float ay = 0.72f - i * 0.105f;
                entryBtns[i] = CreateButton(box.transform, $"CodexEntryBtn_{i}", "条目", 17, new Vector2(0.18f, ay), new Vector2(340f, 66f), cardSprite, parchment, cjkFont, out entryLbls[i]);
            }

            var detailCard = CreateSpriteBox(box.transform, "CodexDetailCard", new Vector2(0.65f, 0.45f), new Vector2(0.65f, 0.45f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 520f), cardSprite, Image.Type.Sliced, Color.white);
            var artFrame = new GameObject("CodexArtwork");
            artFrame.transform.SetParent(detailCard.transform, false);
            var afRt = artFrame.AddComponent<RectTransform>();
            afRt.anchorMin = new Vector2(0.03f, 0.14f);
            afRt.anchorMax = new Vector2(0.45f, 0.90f);
            afRt.offsetMin = Vector2.zero;
            afRt.offsetMax = Vector2.zero;
            var artImg = artFrame.AddComponent<Image>();
            artImg.preserveAspect = true;

            TextMeshProUGUI eTitle = CreateTmpText(detailCard.transform, "EntryTitle", "", 26, new Vector2(0.48f, 0.78f), new Vector2(0.96f, 0.92f), Vector2.zero, Vector2.zero, TextAlignmentOptions.MidlineLeft, gold, cjkFont);
            TextMeshProUGUI eSub = CreateTmpText(detailCard.transform, "EntrySub", "", 16, new Vector2(0.48f, 0.66f), new Vector2(0.96f, 0.78f), Vector2.zero, Vector2.zero, TextAlignmentOptions.MidlineLeft, crimson, cjkFont);
            TextMeshProUGUI eBody = CreateTmpText(detailCard.transform, "EntryBody", "", 19, new Vector2(0.48f, 0.08f), new Vector2(0.96f, 0.65f), Vector2.zero, Vector2.zero, TextAlignmentOptions.TopLeft, parchment, cjkFont);

            Button backBtn = CreateButton(box.transform, "BtnCodexBack", "返回", 21, new Vector2(0.5f, 0.08f), new Vector2(280f, 54f), btnCrimsonSprite, parchment, cjkFont, out TextMeshProUGUI backLbl);

            Sprite GetArt(string k) => art != null && art.TryGetValue(k, out Sprite sp) ? sp : null;
            CodexItemData[] items =
            {
                // Category 0: Characters (5)
                new CodexItemData { categoryIndex = 0, titleKey = "CX_CHAR_MORDECAI_T", subtitleKey = "CX_CHAR_MORDECAI_S", bodyKey = "CX_CHAR_MORDECAI_B", artwork = GetArt("mordecai"), unlockKind = CodexUnlockKind.AlwaysUnlocked },
                new CodexItemData { categoryIndex = 0, titleKey = "CX_CHAR_VIEGO_T", subtitleKey = "CX_CHAR_VIEGO_S", bodyKey = "CX_CHAR_VIEGO_B", artwork = GetArt("viego"), unlockKind = CodexUnlockKind.AlwaysUnlocked },
                new CodexItemData { categoryIndex = 0, titleKey = "CX_CHAR_ISOLDE_T", subtitleKey = "CX_CHAR_ISOLDE_S", bodyKey = "CX_CHAR_ISOLDE_B", artwork = GetArt("t02_far"), unlockKind = CodexUnlockKind.AlwaysUnlocked },
                new CodexItemData { categoryIndex = 0, titleKey = "CX_CHAR_VALERIUS_T", subtitleKey = "CX_CHAR_VALERIUS_S", bodyKey = "CX_CHAR_VALERIUS_B", artwork = GetArt("priest"), unlockKind = CodexUnlockKind.AlwaysUnlocked },
                new CodexItemData { categoryIndex = 0, titleKey = "CX_CHAR_KONRAD_T", subtitleKey = "CX_CHAR_KONRAD_S", bodyKey = "CX_CHAR_KONRAD_B", artwork = GetArt("knight"), unlockKind = CodexUnlockKind.AlwaysUnlocked },

                // Category 1: Bestiary (6)
                new CodexItemData { categoryIndex = 1, titleKey = "CX_MOB_THRALL_T", subtitleKey = "CX_MOB_THRALL_S", bodyKey = "CX_MOB_THRALL_B", artwork = GetArt("thrall"), unlockKind = CodexUnlockKind.AlwaysUnlocked },
                new CodexItemData { categoryIndex = 1, titleKey = "CX_MOB_INQ_T", subtitleKey = "CX_MOB_INQ_S", bodyKey = "CX_MOB_INQ_B", artwork = GetArt("inquisitor"), unlockKind = CodexUnlockKind.AlwaysUnlocked },
                new CodexItemData { categoryIndex = 1, titleKey = "CX_MOB_SENTINEL_T", subtitleKey = "CX_MOB_SENTINEL_S", bodyKey = "CX_MOB_SENTINEL_B", artwork = GetArt("sentinel"), unlockKind = CodexUnlockKind.AlwaysUnlocked },
                new CodexItemData { categoryIndex = 1, titleKey = "CX_MOB_BAT_T", subtitleKey = "CX_MOB_BAT_S", bodyKey = "CX_MOB_BAT_B", artwork = GetArt("bat"), unlockKind = CodexUnlockKind.AlwaysUnlocked },
                new CodexItemData { categoryIndex = 1, titleKey = "CX_MOB_PRIEST_T", subtitleKey = "CX_MOB_PRIEST_S", bodyKey = "CX_MOB_PRIEST_B", artwork = GetArt("priest"), unlockKind = CodexUnlockKind.AlwaysUnlocked },
                new CodexItemData { categoryIndex = 1, titleKey = "CX_MOB_KNIGHT_T", subtitleKey = "CX_MOB_KNIGHT_S", bodyKey = "CX_MOB_KNIGHT_B", artwork = GetArt("knight"), unlockKind = CodexUnlockKind.AlwaysUnlocked },

                // Category 2: Relics (6, reuse existing LocKeys!)
                new CodexItemData { categoryIndex = 2, titleKey = "RELIC_OVERLOAD_NAME", subtitleKey = "CX_REL_0_S", bodyKey = "RELIC_LORE_OVERLOAD", artwork = GetArt("mordecai_slam"), unlockKind = CodexUnlockKind.PoolRelic, unlockRefIndex = 0 },
                new CodexItemData { categoryIndex = 2, titleKey = "RELIC_SILVER_NAME", subtitleKey = "CX_REL_1_S", bodyKey = "RELIC_LORE_SILVER", artwork = GetArt("inquisitor"), unlockKind = CodexUnlockKind.PoolRelic, unlockRefIndex = 1 },
                new CodexItemData { categoryIndex = 2, titleKey = "RELIC_WAVE_NAME", subtitleKey = "CX_REL_2_S", bodyKey = "RELIC_LORE_BLOODWAVE", artwork = GetArt("viego_dash"), unlockKind = CodexUnlockKind.PoolRelic, unlockRefIndex = 2 },
                new CodexItemData { categoryIndex = 2, titleKey = "META_REL_NAME_0", subtitleKey = "CX_REL_3_S", bodyKey = "RELIC_LORE_SHRAPNEL", artwork = GetArt("chest"), unlockKind = CodexUnlockKind.PoolRelic, unlockRefIndex = 3 },
                new CodexItemData { categoryIndex = 2, titleKey = "META_REL_NAME_1", subtitleKey = "CX_REL_4_S", bodyKey = "RELIC_LORE_SPIKES", artwork = GetArt("viego"), unlockKind = CodexUnlockKind.PoolRelic, unlockRefIndex = 4 },
                new CodexItemData { categoryIndex = 2, titleKey = "META_REL_NAME_2", subtitleKey = "CX_REL_5_S", bodyKey = "RELIC_LORE_AEGIS", artwork = GetArt("altar"), unlockKind = CodexUnlockKind.PoolRelic, unlockRefIndex = 5 },

                // Category 3: Lore Tablets (3, synced with MetaSaveService.IsLoreTabletDiscovered!)
                new CodexItemData { categoryIndex = 3, titleKey = "LORE_T01_TITLE", subtitleKey = "CODEX_LORE_SUB_0", bodyKey = "LORE_T01_BODY", artwork = GetArt("t01_far"), unlockKind = CodexUnlockKind.LoreTablet, unlockRefIndex = 0 },
                new CodexItemData { categoryIndex = 3, titleKey = "LORE_T02_TITLE", subtitleKey = "CODEX_LORE_SUB_1", bodyKey = "LORE_T02_BODY", artwork = GetArt("t02_far"), unlockKind = CodexUnlockKind.LoreTablet, unlockRefIndex = 1 },
                new CodexItemData { categoryIndex = 3, titleKey = "LORE_T03_TITLE", subtitleKey = "CODEX_LORE_SUB_2", bodyKey = "LORE_T03_BODY", artwork = GetArt("t03_far"), unlockKind = CodexUnlockKind.LoreTablet, unlockRefIndex = 2 }
            };

            var comp = overlay.AddComponent<CodexPresenter>();
            comp.WireReferences(overlay, titleTxt, tabBtns, tabLbls, entryBtns, entryLbls, artImg, eTitle, eSub, eBody, backBtn, backLbl, items, btnCrimsonSprite, btnDarkSprite);
            return comp;
        }

        private static GalleryPresenter BuildGalleryOverlay(
            GameObject canvasGo,
            CutsceneScriptSO[] cutscenes,
            CutscenePlayerController cgPlayer,
            TMP_FontAsset cjkFont,
            Sprite panelSprite,
            Sprite cardSprite,
            Sprite btnCrimsonSprite,
            Sprite dividerSprite,
            Color parchment,
            Color gold)
        {
            Transform old = canvasGo.transform.Find("GalleryOverlay");
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);

            var overlay = CreateSolidPanel(canvasGo.transform, "GalleryOverlay", new Color(0.01f, 0.01f, 0.015f, 0.86f), raycastTarget: true);
            var box = CreateSpriteBox(overlay.transform, "GalleryBox", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1380f, 860f), panelSprite, Image.Type.Sliced, Color.white);

            TextMeshProUGUI titleTxt = CreateTmpText(box.transform, "GalleryTitle", "记 忆 回 廊", 32, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -64f), new Vector2(-24f, -16f), TextAlignmentOptions.Center, gold, cjkFont);
            CreateSpriteBox(box.transform, "GalleryDivider", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -72f), new Vector2(620f, 14f), dividerSprite, Image.Type.Simple, Color.white);
            TextMeshProUGUI summaryTxt = CreateTmpText(box.transform, "GallerySummary", "", 16, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -108f), new Vector2(-24f, -78f), TextAlignmentOptions.Center, parchment, cjkFont);

            var cardBtns = new Button[6];
            var cardThumbs = new Image[6];
            var cardTitles = new TextMeshProUGUI[6];
            var cardBadges = new TextMeshProUGUI[6];

            for (int i = 0; i < 6; i++)
            {
                int col = i % 3;
                int row = i / 3;
                float ax = 0.19f + col * 0.31f;
                float ay = 0.65f - row * 0.32f;
                var cardGo = CreateSpriteBox(box.transform, $"GalleryCard_{i}", new Vector2(ax, ay), new Vector2(ax, ay), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400f, 240f), cardSprite, Image.Type.Sliced, Color.white);
                var btn = cardGo.AddComponent<Button>();
                btn.targetGraphic = cardGo.GetComponent<Image>();
                cardBtns[i] = btn;

                var thumbGo = new GameObject("Thumb");
                thumbGo.transform.SetParent(cardGo.transform, false);
                var thRt = thumbGo.AddComponent<RectTransform>();
                thRt.anchorMin = new Vector2(0.06f, 0.34f);
                thRt.anchorMax = new Vector2(0.94f, 0.92f);
                thRt.offsetMin = Vector2.zero;
                thRt.offsetMax = Vector2.zero;
                var thImg = thumbGo.AddComponent<Image>();
                thImg.preserveAspect = true;
                cardThumbs[i] = thImg;

                cardTitles[i] = CreateTmpText(cardGo.transform, "Title", "", 18, new Vector2(0.05f, 0.16f), new Vector2(0.95f, 0.34f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center, gold, cjkFont);
                cardBadges[i] = CreateTmpText(cardGo.transform, "Badge", "", 14, new Vector2(0.05f, 0.03f), new Vector2(0.95f, 0.17f), Vector2.zero, Vector2.zero, TextAlignmentOptions.Center, parchment, cjkFont);
            }

            Button backBtn = CreateButton(box.transform, "BtnGalleryBack", "返回", 21, new Vector2(0.5f, 0.08f), new Vector2(280f, 54f), btnCrimsonSprite, parchment, cjkFont, out TextMeshProUGUI backLbl);

            var comp = overlay.AddComponent<GalleryPresenter>();
            comp.WireReferences(overlay, titleTxt, summaryTxt, cardBtns, cardThumbs, cardTitles, cardBadges, backBtn, backLbl, cutscenes, cgPlayer);
            return comp;
        }

        private static void EnsureFolder(string assetPath)
        {
            string[] parts = assetPath.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{cur}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(cur, parts[i]);
                }
                cur = next;
            }
        }

        private static GameObject CreateSolidPanel(Transform parent, string name, Color col, bool raycastTarget)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.color = col;
            img.raycastTarget = raycastTarget;
            return go;
        }

        private static GameObject CreateSpriteBox(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 pos,
            Vector2 size,
            Sprite sprite,
            Image.Type imageType,
            Color tint)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.type = sprite != null ? imageType : Image.Type.Simple;
            img.color = tint;
            return go;
        }

        private static TextMeshProUGUI CreateTmpText(
            Transform parent,
            string name,
            string text,
            float fontSize,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            TextAlignmentOptions align,
            Color color,
            TMP_FontAsset font)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = align;
            tmp.color = color;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            if (font != null) tmp.font = font;
            return tmp;
        }

        private static Button CreateButton(
            Transform parent,
            string name,
            string labelText,
            float fontSize,
            Vector2 anchorPos,
            Vector2 size,
            Sprite bgSprite,
            Color textColor,
            TMP_FontAsset font,
            out TextMeshProUGUI labelOut)
        {
            var go = CreateSpriteBox(parent, name, anchorPos, anchorPos, new Vector2(0.5f, 0.5f), Vector2.zero, size, bgSprite, Image.Type.Sliced, Color.white);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            labelOut = CreateTmpText(go.transform, "Label", labelText, fontSize, Vector2.zero, Vector2.one, new Vector2(10f, 4f), new Vector2(-10f, -4f), TextAlignmentOptions.Center, textColor, font);
            return btn;
        }
    }
}
