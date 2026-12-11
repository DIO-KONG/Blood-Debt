using System.Collections;
using BloodDebt.Core;
using BloodDebt.Gameplay.Input;
using BloodDebt.Gameplay.Player;
using BloodDebt.Level;
using BloodDebt.Presentation;
using BloodDebt.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BloodDebt.Tests.PlayMode
{
    public class BloodDebtM4PlayModeTests
    {
        private DualFormHFSM _player;
        private PlayerInputStateMachine _input;
        private RunSessionController _session;
        private MapLightingDirector _lighting;
        private PersistentBloodPool _bloodPool;
        private ThemeWeatherDirector _weather;
        private AfterimageSpawner _afterimages;
        private AudioDirector _audio;
        private IntroSequencePresenter _intro;
        private MicroBarkPresenter _barks;
        private AltarDraftPresenter _altarUi;

        private IEnumerator LoadGameplayRun(int seed = 20260320, bool showcaseOuterWall = false)
        {
            CutscenePlayerController.SuppressAutoPlayForTests = true;
            if (showcaseOuterWall)
            {
                RunLaunchConfig.ConfigureShowcase(ThemeId.T01_OuterWall, seed);
            }
            else
            {
                RunLaunchConfig.ConfigureFullRun(seed);
            }
            AsyncOperation op = SceneManager.LoadSceneAsync("Gameplay_Run", LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;
            yield return new WaitForFixedUpdate();

            _session = Object.FindAnyObjectByType<RunSessionController>();
            _player = Object.FindAnyObjectByType<DualFormHFSM>();
            _input = _player.GetComponent<PlayerInputStateMachine>();
            _lighting = Object.FindAnyObjectByType<MapLightingDirector>();
            _bloodPool = Object.FindAnyObjectByType<PersistentBloodPool>();
            _weather = Object.FindAnyObjectByType<ThemeWeatherDirector>();
            _afterimages = Object.FindAnyObjectByType<AfterimageSpawner>();
            _audio = Object.FindAnyObjectByType<AudioDirector>();
            _intro = Object.FindAnyObjectByType<IntroSequencePresenter>();
            _barks = Object.FindAnyObjectByType<MicroBarkPresenter>();
            _altarUi = Object.FindAnyObjectByType<AltarDraftPresenter>();

            Assert.IsNotNull(_lighting, "MapLightingDirector missing");
            Assert.IsNotNull(_bloodPool, "PersistentBloodPool missing");
            Assert.IsNotNull(_weather, "ThemeWeatherDirector missing");
            Assert.IsNotNull(_afterimages, "AfterimageSpawner missing");
            Assert.IsNotNull(_audio, "AudioDirector missing");
            Assert.IsNotNull(_intro, "IntroSequencePresenter missing");
            Assert.IsNotNull(_barks, "MicroBarkPresenter missing");
            _input.ClearSimulatedOverrides();
        }

        [TearDown]
        public void TearDown()
        {
            CutscenePlayerController.SuppressAutoPlayForTests = false;
            if (_input != null) _input.ClearSimulatedOverrides();
            LocalizationService.SetLanguage(GameLanguage.ZhHans);
            RunLaunchConfig.ResetToDefaults();
            LocalTimeScaleService.Reset();
            Time.timeScale = 1.0f;
        }

        [UnityTest]
        public IEnumerator LanternShatterLightingVolumeAndDualBgm_ProduceSharpAudiovisualContrast()
        {
            yield return LoadGameplayRun(showcaseOuterWall: true);

            Assert.AreEqual(PlayerForm.Mordecai, _player.CurrentForm);
            Assert.Greater(_audio.HunterBgmWeight, _audio.ViegoBgmWeight, "Mordecai must favor Hunter BGM track.");
            Assert.AreEqual(0f, _lighting.CurrentGlobalBloodScent, 0.05f, "Blood scent outline must stay off in Mordecai form.");

            // Verify Bug 1 fix: all moving thralls (especially the very first spawned mob) face their movement direction
            yield return new WaitForSeconds(0.25f);
            var thralls = Object.FindObjectsByType<BloodDebt.Gameplay.Enemies.BloodThrallAI>();
            Assert.GreaterOrEqual(thralls.Length, 1, "Expected at least one BloodThrallAI in stage.");
            foreach (var thrall in thralls)
            {
                if (thrall == null || !thrall.IsAlive) continue;
                var rb = thrall.GetComponent<Rigidbody2D>();
                if (rb != null && Mathf.Abs(rb.linearVelocity.x) > 0.15f)
                {
                    Assert.AreEqual(Mathf.Sign(rb.linearVelocity.x), Mathf.Sign(thrall.transform.localScale.x), 0.01f,
                        $"Enemy '{thrall.name}' facing sign must match movement direction (no moonwalking).");
                }
            }

            // Trigger T01 Lightning flash
            _lighting.TriggerLightningFlashNow();
            yield return null;
            Assert.IsTrue(_lighting.IsLightningFlashing, "Theme 01 lightning flash must activate.");

            // Shatter lantern -> ChromaticAberration pulse + Crimson Vignette + Blood Scent + Viego Frenzy BGM + SFX
            _player.RelicInventory.ForceSetLevelForTest(RelicId.BoilingBloodwave, 3);
            _player.ForceSetStateForTest(8, 40f); // 40% HP < 50% threshold to verify clean crescent Bloodwave without red rectangle
            _input.SimulatePress(PlayerInputCommand.ShatterLantern);
            yield return new WaitForFixedUpdate();
            yield return null;

            Assert.Greater(_lighting.CurrentChromaticAberration, 0.10f, "Shatter must spike ChromaticAberration pulse.");
            Assert.Greater(_audio.TotalSfxPlayedCount, 0, "Shatter must trigger SFX playback.");

            yield return new WaitForSeconds(0.65f);
            Assert.AreEqual(PlayerForm.Viego, _player.CurrentForm);
            Assert.GreaterOrEqual(_lighting.CurrentVignetteIntensity, 0.36f, "Viego berserk Vignette must surge crimson.");
            Assert.Greater(_lighting.CurrentGlobalBloodScent, 0.50f, "Viego must activate _GlobalBloodScent outline shader.");
            Assert.Greater(_audio.ViegoBgmWeight, _audio.HunterBgmWeight, "Viego form must switch to Frenzy BGM track.");

            // Verify Bug 2 fix: Lv.3 Boiling Bloodwave spawns crescent projectile cleanly while RelicHazardZone hides SpriteRenderer
            _input.SimulatePress(PlayerInputCommand.PrimaryAttack);
            yield return new WaitForSeconds(0.22f);
            var wave = Object.FindAnyObjectByType<BloodwaveProjectile>();
            Assert.IsNotNull(wave, "Boiling Bloodwave crescent projectile must spawn below 50% HP.");
            var waveSr = wave.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(waveSr);
            Assert.IsTrue(waveSr.enabled && waveSr.sprite != null && waveSr.sprite.name.Contains("vfx_bloodwave_crescent"),
                "BloodwaveProjectile must render crescent VFX sprite.");
            foreach (var zone in Object.FindObjectsByType<RelicHazardZone>())
            {
                var zSr = zone.GetComponent<SpriteRenderer>();
                Assert.IsFalse(zSr != null && zSr.enabled, "RelicHazardZone must not render a visible red rectangle.");
            }

            // Verify Bug 1 fix: after Viego breaks a wooden door, EVERY subsequent claw attack & one-shot thrall kill reliably triggers attack + hit flesh SFX
            DestructibleDoor highwayDoor = null;
            foreach (var d in Object.FindObjectsByType<DestructibleDoor>())
            {
                if (d.transform.position.x > 105f && !d.IsShattered) { highwayDoor = d; break; }
            }
            Assert.IsNotNull(highwayDoor, "Expected intact DestructibleDoor in BloodHighway.");

            var motor = _player.GetComponent<PlayerController2D>();
            _player.ForceSetStateForTest(14, 90f);
            motor.ResetMotor(new Vector3(highwayDoor.transform.position.x - 1.4f, 4.0f, 0f), 1);
            yield return new WaitForFixedUpdate();

            _input.SimulatePress(PlayerInputCommand.DodgeDash);
            yield return new WaitForSeconds(0.22f);
            Assert.IsTrue(highwayDoor.IsShattered, "Viego Dash must shatter wooden door.");

            // Place a fresh BloodThrall directly in claw range to verify one-shot kill also triggers HitFlesh + Attack SFX under slow-mo
            BloodDebt.Gameplay.Enemies.BloodThrallAI victim = null;
            foreach (var th in Object.FindObjectsByType<BloodDebt.Gameplay.Enemies.BloodThrallAI>())
            {
                if (th != null && th.IsAlive) { victim = th; break; }
            }
            Assert.IsNotNull(victim);
            victim.transform.position = new Vector3(_player.transform.position.x + 1.15f, 4.0f, 0f);
            yield return new WaitForFixedUpdate();

            int atkBefore = _audio.AttackSfxPlayedCount;
            int fleshBefore = _audio.HitFleshSfxPlayedCount;
            _input.SimulatePress(PlayerInputCommand.PrimaryAttack);
            yield return new WaitForSeconds(0.18f);
            _input.SimulatePress(PlayerInputCommand.PrimaryAttack);
            yield return new WaitForSeconds(0.18f);
            _input.SimulatePress(PlayerInputCommand.PrimaryAttack);
            yield return new WaitForSeconds(0.22f);

            Assert.AreEqual(atkBefore + 3, _audio.AttackSfxPlayedCount, "All 3 Viego claw swings after door breach must trigger attack SFX.");
            Assert.Greater(_audio.HitFleshSfxPlayedCount, fleshBefore, "One-shot kill after door breach must also layer hit-flesh impact SFX.");
        }

        [UnityTest]
        public IEnumerator PersistentBloodPool300CapWeatherAndAfterimages_WrapZeroGcAndScaleWithDilation()
        {
            yield return LoadGameplayRun();

            // 1. RingBuffer wraparound & coagulation curve
            _bloodPool.ClearAllDecals();
            _bloodPool.SpawnBloodSplatter(new Vector2(4.5f, 4.5f), Vector2.right, 5);
            Color freshColor = _bloodPool.GetDecalColor(0);

            yield return new WaitForSeconds(1.30f);
            Color driedColor = _bloodPool.GetDecalColor(0);
            Assert.Less(driedColor.r, freshColor.r * 0.65f, "Persistent blood must darken from bright arterial red to dried clot.");

            // Overflow beyond 300 cap (spawn 340 more => 345 total => ActiveCount=300, WriteHead=45)
            for (int i = 0; i < 68; i++)
            {
                _bloodPool.SpawnBloodSplatter(new Vector2(4.5f + (i % 6) * 0.4f, 4.5f), Vector2.right, 5);
            }
            Assert.AreEqual(300, _bloodPool.ActiveCount, "PersistentBloodPool must cap active decals at 300.");
            Assert.AreEqual(45, _bloodPool.WriteHeadIndex, "RingBuffer WriteHead must wrap modulo 300 cleanly.");

            // 2. Door breach dilation scales ThemeWeather simulationSpeed to 0.25x & Viego Dash emits afterimages
            _player.ForceSetStateForTest(8, 90f);
            _input.SimulatePress(PlayerInputCommand.ShatterLantern);
            yield return new WaitForSeconds(0.95f);

            int ghostsBefore = _afterimages.TotalSpawnedGhosts;
            _input.SimulatePress(PlayerInputCommand.DodgeDash);
            yield return new WaitForSeconds(0.22f);
            Assert.Greater(_afterimages.TotalSpawnedGhosts, ghostsBefore, "Viego Dash must emit afterimage trail ghosts.");

            LocalTimeScaleService.TriggerDilation(0.25f, 0.80f);
            yield return null;
            ParticleSystem activePs = _weather.GetActiveParticleSystem();
            Assert.IsNotNull(activePs);
            Assert.AreEqual(0.25f, activePs.main.simulationSpeed, 0.01f, "Weather simulationSpeed must sync to 0.25x dilation.");
            LocalTimeScaleService.Reset();

            // 3. Parallax full window coverage at 2nd/3rd-floor camera jump height
            ParallaxController parallax = Object.FindAnyObjectByType<ParallaxController>();
            Assert.IsNotNull(parallax, "ParallaxController missing");
            Camera mainCam = Camera.main;
            Assert.IsNotNull(mainCam);
            var prevTarget = mainCam.transform.position;
            var cmBrain = mainCam.GetComponent<Unity.Cinemachine.CinemachineBrain>();
            if (cmBrain != null) cmBrain.enabled = false;
            mainCam.transform.position = new Vector3(24f, 16.5f, -10f);
            yield return null;
            Assert.GreaterOrEqual(parallax.CurrentFarTopY, 16.5f + mainCam.orthographicSize - 0.01f,
                "Parallax background must cover top of window at 2nd/3rd-floor camera height.");
            Assert.LessOrEqual(parallax.CurrentFarBottomY, 16.5f - mainCam.orthographicSize + 0.01f,
                "Parallax background must remain below viewport bottom when lifted.");
            mainCam.transform.position = prevTarget;
            if (cmBrain != null) cmBrain.enabled = true;

            // 4. Stage advance clears blood pool & swaps weather to T01 Rain (Act II Outer Wall)
            _session.AdvanceAfterAltar();
            yield return null;
            Assert.AreEqual(0, _bloodPool.ActiveCount, "Stage advance must clear all 300 persistent blood decals.");
            Assert.AreEqual(ThemeId.T01_OuterWall, _weather.ActiveWeatherTheme);
        }

        [UnityTest]
        public IEnumerator BilingualUiLiveToggle_MainMenuIntroBarksHudAndAltarHaveZeroTofuAndZeroOverflow()
        {
            // 1. MainMenu ZH <-> EN validation
            AsyncOperation menuOp = SceneManager.LoadSceneAsync("MainMenu", LoadSceneMode.Single);
            while (!menuOp.isDone) yield return null;
            yield return null;

            MainMenuPresenter menu = Object.FindAnyObjectByType<MainMenuPresenter>();
            Assert.IsNotNull(menu);

            LocalizationService.SetLanguage(GameLanguage.ZhHans);
            yield return null;
            AssertAllCanvasTmpClean(menu.gameObject, "MainMenu ZH");

            LocalizationService.SetLanguage(GameLanguage.En);
            yield return null;
            AssertAllCanvasTmpClean(menu.gameObject, "MainMenu EN");
            LocalizationService.SetLanguage(GameLanguage.ZhHans);

            // 2. Gameplay_Run Intro -> Skip -> MicroBarks -> Altar Lore -> Live Language Toggle
            yield return LoadGameplayRun();
            Assert.IsTrue(_intro.IsIntroActive, "5s Intro curtain must appear on Stage 0 start.");
            yield return new WaitForSeconds(0.55f);
            _intro.SkipIntro();
            yield return null;
            Assert.IsFalse(_intro.IsIntroActive, "SkipIntro must dismiss black-screen curtain immediately.");

            // Stage 01 entry bark fires after intro skip, then check 12s cooldown + priority override
            _barks.ResetCooldownForTest();
            Assert.IsTrue(_barks.TriggerBark("BARK_DEBT_READY_01", bypassCooldown: false));
            Assert.IsFalse(_barks.TriggerBark("BARK_CHEST_SMASH_01", bypassCooldown: false), "12s cooldown must block second combat bark.");
            Assert.IsTrue(_barks.TriggerBark("BARK_ALTAR_RECLAIM", bypassCooldown: true), "Priority altar reclaim bark must override cooldown.");

            // Open Sacred Altar overlay & inspect ZH and EN layout without overflow or Tofu
            SacredAltar altar = Object.FindAnyObjectByType<SacredAltar>();
            _player.GetComponent<PlayerController2D>().ResetMotor(altar.transform.position, 1);
            yield return new WaitForFixedUpdate();
            _input.SimulatePress(PlayerInputCommand.Interact);
            yield return new WaitForFixedUpdate();

            Assert.AreEqual(RunPhase.AltarSanctuary, _player.CurrentRunPhase);
            Assert.AreEqual(AltarFlowStep.DraftUnlock, _altarUi.CurrentStep);

            GameObject canvasGo = GameObject.Find("_UI_OverlayCanvas");
            LocalizationService.SetLanguage(GameLanguage.ZhHans);
            yield return null;
            AssertAllCanvasTmpClean(canvasGo, "Gameplay Altar ZH");

            LocalizationService.SetLanguage(GameLanguage.En);
            yield return null;
            AssertAllCanvasTmpClean(canvasGo, "Gameplay Altar EN");
        }

        private static void AssertAllCanvasTmpClean(GameObject root, string contextLabel)
        {
            TMP_Text[] allTexts = root.GetComponentsInChildren<TMP_Text>(false);
            Assert.Greater(allTexts.Length, 0, $"[{contextLabel}] Expected active TMP_Text components");
            bool checkPureZh = contextLabel.EndsWith("ZH", System.StringComparison.Ordinal);
            string[] forbiddenZhLeaks = { "Seed", "Showcase", "Theme ", "Relics:", "Gold:", "Lv.", "MaxHP", "LMB", "RMB" };

            foreach (TMP_Text tmp in allTexts)
            {
                if (tmp == null || !tmp.gameObject.activeInHierarchy || string.IsNullOrEmpty(tmp.text))
                {
                    continue;
                }
                tmp.ForceMeshUpdate(true, true);
                Assert.IsFalse(tmp.isTextOverflowing, $"[{contextLabel}] Text overflowing on '{tmp.name}': '{tmp.text}'");
                Assert.IsFalse(tmp.text.Contains("[MISSING:"), $"[{contextLabel}] Unresolved LocKey on '{tmp.name}': '{tmp.text}'");

                if (checkPureZh)
                {
                    foreach (string leak in forbiddenZhLeaks)
                    {
                        Assert.IsFalse(tmp.text.Contains(leak), $"[{contextLabel}] Mixed English leak '{leak}' in ZH text '{tmp.name}': '{tmp.text}'");
                    }
                }

                if (tmp.font != null)
                {
                    string stripped = System.Text.RegularExpressions.Regex.Replace(tmp.text, "<[^>]+>", string.Empty);
                    foreach (char ch in stripped)
                    {
                        if (!char.IsControl(ch))
                        {
                            Assert.IsTrue(tmp.font.HasCharacter(ch, true, true),
                                $"[{contextLabel}] Missing glyph '{ch}' on TMP '{tmp.name}' font '{tmp.font.name}'");
                        }
                    }
                }
            }
        }
    }
}
