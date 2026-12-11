using System.Collections.Generic;
using BloodDebt.Core;
using BloodDebt.Gameplay.Player;
using UnityEngine;
using UnityEngine.Audio;

namespace BloodDebt.Presentation
{
    /// <summary>
    /// Directs synchronized dual-track BGM crossfading (Mordecai Hunter vs Viego Frenzy),
    /// low-HP heartbeat pulsing, time-dilation audio ducking, and pitch-varied pooled SFX playback.
    /// </summary>
    public class AudioDirector : MonoBehaviour
    {
        [SerializeField] private AudioBankSO bank;
        [SerializeField] private DualFormHFSM player;
        [SerializeField] private MapLightingDirector lightingDirector;
        [SerializeField] private float bgmBaseVolume = 0.52f;
        [SerializeField] private float sfxBaseVolume = 0.86f;

        private AudioSource _bgmHunterSource;
        private AudioSource _bgmViegoSource;
        private AudioSource _heartbeatSource;
        private AudioSource _ambienceSource;
        private AudioSource[] _sfxPool;
        private int _sfxCursor;

        private PlayerForm _currentForm = PlayerForm.Mordecai;
        private RunPhase _runPhase = RunPhase.Playing;
        private PlayerActionState _lastPlayerState = PlayerActionState.Idle;
        private float _hpFraction = 1f;
        private float _crossfadeBlend; // 0 = Hunter, 1 = Viego
        private readonly Dictionary<string, float> _lastPlayTimes = new Dictionary<string, float>(16);

        public float HunterBgmWeight { get; private set; } = 1f;
        public float ViegoBgmWeight { get; private set; }
        public float EffectiveBgmVolume => bgmBaseVolume * SettingsService.MasterVolume * SettingsService.BgmVolume;
        public float EffectiveSfxVolume => sfxBaseVolume * SettingsService.MasterVolume * SettingsService.SfxVolume;
        public string LastPlayedSfxName { get; private set; } = string.Empty;
        public int TotalSfxPlayedCount { get; private set; }
        public int AttackSfxPlayedCount { get; private set; }
        public int HitFleshSfxPlayedCount { get; private set; }

        private void Awake()
        {
            SettingsService.LoadIfNeeded();
            if (player == null) player = FindAnyObjectByType<DualFormHFSM>();
            if (lightingDirector == null) lightingDirector = FindAnyObjectByType<MapLightingDirector>();
            BuildAudioSources();
        }

        public void Configure(AudioBankSO audioBank, DualFormHFSM playerHfsm, MapLightingDirector lighting)
        {
            if (lightingDirector != null) lightingDirector.OnLightningFlashed -= HandleLightningFlashed;
            bank = audioBank;
            player = playerHfsm;
            lightingDirector = lighting;
            BuildAudioSources();
            if (isActiveAndEnabled && lightingDirector != null) lightingDirector.OnLightningFlashed += HandleLightningFlashed;
        }

        private void OnEnable()
        {
            _lastPlayTimes.Clear();
            GameEventBus.OnFormChanged += HandleFormChanged;
            GameEventBus.OnHealthChanged += HandleHealthChanged;
            GameEventBus.OnLanternShattered += HandleLanternShattered;
            GameEventBus.OnAltarReached += HandleAltarReached;
            GameEventBus.OnChestOpened += HandleChestOpened;
            GameEventBus.OnChestSmashed += HandleChestSmashed;
            GameEventBus.OnIntroCueTriggered += HandleIntroCueTriggered;
            GameEventBus.OnUiClickTriggered += PlayUiClick;
            GameEventBus.OnRunPhaseChanged += HandleRunPhaseChanged;
            CombatFeedbackBus.OnFlintlockFired += HandleFlintlockFired;
            CombatFeedbackBus.OnCombatHit += HandleCombatHit;
            CombatFeedbackBus.OnDoorBreached += HandleDoorBreached;
            CombatFeedbackBus.OnPlayerAttackStarted += HandlePlayerAttackStarted;
            CombatFeedbackBus.OnBloodwaveLaunched += HandleBloodwaveLaunched;
            if (lightingDirector != null)
            {
                lightingDirector.OnLightningFlashed += HandleLightningFlashed;
            }
        }

        private void OnDisable()
        {
            GameEventBus.OnFormChanged -= HandleFormChanged;
            GameEventBus.OnHealthChanged -= HandleHealthChanged;
            GameEventBus.OnLanternShattered -= HandleLanternShattered;
            GameEventBus.OnAltarReached -= HandleAltarReached;
            GameEventBus.OnChestOpened -= HandleChestOpened;
            GameEventBus.OnChestSmashed -= HandleChestSmashed;
            GameEventBus.OnIntroCueTriggered -= HandleIntroCueTriggered;
            GameEventBus.OnUiClickTriggered -= PlayUiClick;
            GameEventBus.OnRunPhaseChanged -= HandleRunPhaseChanged;
            CombatFeedbackBus.OnFlintlockFired -= HandleFlintlockFired;
            CombatFeedbackBus.OnCombatHit -= HandleCombatHit;
            CombatFeedbackBus.OnDoorBreached -= HandleDoorBreached;
            CombatFeedbackBus.OnPlayerAttackStarted -= HandlePlayerAttackStarted;
            CombatFeedbackBus.OnBloodwaveLaunched -= HandleBloodwaveLaunched;
            if (lightingDirector != null)
            {
                lightingDirector.OnLightningFlashed -= HandleLightningFlashed;
            }
        }

        private void HandleIntroCueTriggered(int cueIndex)
        {
            if (cueIndex == 1) PlayFlintlockCock();
            else if (cueIndex == 2) PlayLanternShatter();
        }

        private void BuildAudioSources()
        {
            if (_bgmHunterSource != null) return;

            AudioMixerGroup grpHunter = ResolveGroup("BGM_Hunter");
            AudioMixerGroup grpViego = ResolveGroup("BGM_Viego");
            AudioMixerGroup grpCombat = ResolveGroup("SFX_Combat");
            AudioMixerGroup grpAmb = ResolveGroup("SFX_Ambience");

            _bgmHunterSource = CreateChildSource("BGM_Hunter", true, grpHunter);
            _bgmViegoSource = CreateChildSource("BGM_Viego", true, grpViego);
            _heartbeatSource = CreateChildSource("SFX_Heartbeat", true, grpAmb);
            _ambienceSource = CreateChildSource("SFX_Ambience", false, grpAmb);

            _sfxPool = new AudioSource[12];
            for (int i = 0; i < _sfxPool.Length; i++)
            {
                _sfxPool[i] = CreateChildSource($"SFX_Combat_{i}", false, grpCombat);
            }

            if (bank != null)
            {
                if (bank.bgmHunterAmbience != null)
                {
                    _bgmHunterSource.clip = bank.bgmHunterAmbience;
                    _bgmHunterSource.volume = bgmBaseVolume;
                    if (Application.isPlaying) _bgmHunterSource.Play();
                }
                if (bank.bgmViegoFrenzy != null)
                {
                    _bgmViegoSource.clip = bank.bgmViegoFrenzy;
                    _bgmViegoSource.volume = 0f;
                    if (Application.isPlaying) _bgmViegoSource.Play();
                }
                if (bank.sfxHeartbeatLowHp != null)
                {
                    _heartbeatSource.clip = bank.sfxHeartbeatLowHp;
                    _heartbeatSource.volume = 0f;
                    if (Application.isPlaying) _heartbeatSource.Play();
                }
            }
        }

        private AudioSource CreateChildSource(string childName, bool loop, AudioMixerGroup mixerGroup)
        {
            Transform existing = transform.Find(childName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(childName);
            go.transform.SetParent(transform, false);
            AudioSource src = go.GetComponent<AudioSource>();
            if (src == null) src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 0f;
            if (mixerGroup != null) src.outputAudioMixerGroup = mixerGroup;
            return src;
        }

        private AudioMixerGroup ResolveGroup(string groupName)
        {
            if (bank == null || bank.optionalMixer == null) return null;
            AudioMixerGroup[] matches = bank.optionalMixer.FindMatchingGroups(groupName);
            if (matches != null && matches.Length > 0) return matches[0];
            AudioMixerGroup[] master = bank.optionalMixer.FindMatchingGroups("Master");
            return master != null && master.Length > 0 ? master[0] : null;
        }

        private void HandleFormChanged(PlayerForm form)
        {
            _currentForm = form;
        }

        private void HandleHealthChanged(float current, float max, bool drainFrozen)
        {
            _hpFraction = max > 0.01f ? Mathf.Clamp01(current / max) : 0f;
        }

        private void HandleRunPhaseChanged(RunPhase phase)
        {
            _runPhase = phase;
        }

        private void HandleLanternShattered(int stacks, bool isForcedLastStand)
        {
            _currentForm = PlayerForm.Viego;
            _crossfadeBlend = 1f;
            PlayLanternShatter();
        }

        private void HandleAltarReached(ThemeId completedTheme)
        {
            _currentForm = PlayerForm.Mordecai;
            if (bank != null) PlaySfxClip(bank.sfxAltarRekindle, 0.90f, 1.0f);
        }

        private void HandleChestOpened(bool isGreed)
        {
            if (bank != null) PlaySfxClip(bank.sfxChestOpen, 0.85f, isGreed ? 1.08f : 1.0f);
        }

        private void HandleChestSmashed()
        {
            if (bank != null) PlaySfxClip(bank.sfxChestSmash, 0.88f, 0.96f);
        }

        private void HandleFlintlockFired(Vector2 muzzlePos, Vector2 dir)
        {
            if (bank == null) return;
            PlaySfxClip(bank.sfxFlintlockBlast, 0.92f, UnityEngine.Random.Range(0.95f, 1.05f));
            if (player != null && player.RelicInventory != null && player.RelicInventory.GetLevel(RelicId.PiercingSilver) > 0)
            {
                PlaySfxClip(bank.sfxPiercingSilver, 0.78f, UnityEngine.Random.Range(0.98f, 1.05f));
            }
        }

        private void HandlePlayerAttackStarted(PlayerForm form, PlayerActionState state, Vector2 playerPos, int facingDir)
        {
            if (bank == null) return;
            if (state == PlayerActionState.SlashA || state == PlayerActionState.SlashB)
            {
                float pitch = state == PlayerActionState.SlashB
                    ? UnityEngine.Random.Range(1.02f, 1.10f)
                    : UnityEngine.Random.Range(0.94f, 1.02f);
                if (PlaySfxClip(bank.sfxSwordSlash, 0.95f, pitch, minCooldownSec: 0f))
                {
                    AttackSfxPlayedCount++;
                }
            }
            else if (state == PlayerActionState.Claw1 || state == PlayerActionState.Claw2 || state == PlayerActionState.Claw3)
            {
                float pitch = state == PlayerActionState.Claw3
                    ? UnityEngine.Random.Range(0.84f, 0.92f)
                    : (state == PlayerActionState.Claw2
                        ? UnityEngine.Random.Range(1.02f, 1.12f)
                        : UnityEngine.Random.Range(0.94f, 1.02f));
                if (PlaySfxClip(bank.sfxBloodClaw, 1.0f, pitch, minCooldownSec: 0f))
                {
                    AttackSfxPlayedCount++;
                }
            }
        }

        private void HandleBloodwaveLaunched(Vector2 origin, int facingDir)
        {
            if (bank == null) return;
            PlaySfxClip(bank.sfxBloodwaveCast, 0.95f, UnityEngine.Random.Range(0.95f, 1.06f), minCooldownSec: 0.05f);
        }

        private void HandleCombatHit(HitContext ctx)
        {
            if (bank == null) return;
            if (ctx.Outcome == DamageOutcome.BlockedClang)
            {
                PlaySfxClip(bank.sfxShieldClang, 0.88f, UnityEngine.Random.Range(0.94f, 1.08f), minCooldownSec: 0.03f);
            }
            else if (ctx.Outcome == DamageOutcome.Killed)
            {
                // Layer visceral slash impact WITH kill burst so one-shot kills after a door breach hit as hard as elite hits.
                if (PlaySfxClip(bank.sfxHitFlesh, 0.84f, UnityEngine.Random.Range(0.93f, 1.07f), minCooldownSec: 0.02f))
                {
                    HitFleshSfxPlayedCount++;
                }
                PlaySfxClip(bank.sfxKillBurst, 0.84f, UnityEngine.Random.Range(0.92f, 1.06f), minCooldownSec: 0.03f);
            }
            else if (ctx.Outcome == DamageOutcome.Hit)
            {
                if (PlaySfxClip(bank.sfxHitFlesh, 0.82f, UnityEngine.Random.Range(0.93f, 1.09f), minCooldownSec: 0.02f))
                {
                    HitFleshSfxPlayedCount++;
                }
            }
        }

        private void HandleDoorBreached(DoorBreachContext ctx)
        {
            if (bank != null) PlaySfxClip(bank.sfxDoorBreachSlowmo, 1.0f, 0.86f);
        }

        private void HandleLightningFlashed()
        {
            if (bank != null && bank.sfxThunderDistant != null && _ambienceSource != null)
            {
                _ambienceSource.pitch = UnityEngine.Random.Range(0.92f, 1.05f);
                _ambienceSource.PlayOneShot(bank.sfxThunderDistant, Mathf.Clamp01(0.65f * SettingsService.MasterVolume * SettingsService.SfxVolume));
                LastPlayedSfxName = bank.sfxThunderDistant.name;
                TotalSfxPlayedCount++;
            }
        }

        public void PlayFlintlockCock()
        {
            if (bank != null) PlaySfxClip(bank.sfxFlintlockCock, 0.85f, 1.0f);
        }

        public void PlayLanternShatter()
        {
            if (bank != null) PlaySfxClip(bank.sfxLanternShatter, 0.95f, 1.0f);
        }

        public void PlayUiClick()
        {
            if (bank != null) PlaySfxClip(bank.sfxUiClick, 0.65f, UnityEngine.Random.Range(0.98f, 1.04f));
        }

        private bool PlaySfxClip(AudioClip clip, float volumeScale, float pitch, float minCooldownSec = 0.045f)
        {
            if (clip == null || _sfxPool == null || _sfxPool.Length == 0) return false;
            float now = Time.unscaledTime;
            if (minCooldownSec > 0f && _lastPlayTimes.TryGetValue(clip.name, out float lastAt) && now - lastAt < minCooldownSec)
            {
                return false;
            }
            _lastPlayTimes[clip.name] = now;

            AudioSource src = AcquireFreeSfxSource();
            if (src != null)
            {
                src.pitch = pitch;
                float vol = Mathf.Clamp01(volumeScale * sfxBaseVolume * SettingsService.MasterVolume * SettingsService.SfxVolume);
                src.PlayOneShot(clip, vol);
            }
            LastPlayedSfxName = clip.name;
            TotalSfxPlayedCount++;
            return true;
        }

        private AudioSource AcquireFreeSfxSource()
        {
            for (int i = 0; i < _sfxPool.Length; i++)
            {
                int idx = (_sfxCursor + i) % _sfxPool.Length;
                AudioSource candidate = _sfxPool[idx];
                if (candidate != null && !candidate.isPlaying)
                {
                    _sfxCursor = (idx + 1) % _sfxPool.Length;
                    return candidate;
                }
            }

            AudioSource fallback = _sfxPool[_sfxCursor];
            _sfxCursor = (_sfxCursor + 1) % _sfxPool.Length;
            return fallback;
        }

        private void Update()
        {
            float targetBlend = _currentForm == PlayerForm.Viego ? 1f : 0f;
            float fadeSpeed = _currentForm == PlayerForm.Viego ? 6.5f : 2.2f;
            _crossfadeBlend = Mathf.MoveTowards(_crossfadeBlend, targetBlend, Time.unscaledDeltaTime * fadeSpeed);

            float ducking = LocalTimeScaleService.IsDilationActive ? 0.45f : (_runPhase == RunPhase.AltarSanctuary ? 0.55f : 1.0f);
            if (GameEventBus.IsGamePaused) ducking *= 0.35f;
            float bgmScaled = bgmBaseVolume * SettingsService.MasterVolume * SettingsService.BgmVolume * ducking;
            HunterBgmWeight = 1f - _crossfadeBlend;
            ViegoBgmWeight = _crossfadeBlend;

            if (_bgmHunterSource != null) _bgmHunterSource.volume = HunterBgmWeight * bgmScaled;
            if (_bgmViegoSource != null) _bgmViegoSource.volume = ViegoBgmWeight * bgmScaled;

            if (_heartbeatSource != null)
            {
                float targetHb = (_runPhase == RunPhase.Playing && _hpFraction < 0.35f && !GameEventBus.IsGamePaused)
                    ? Mathf.Lerp(0.18f, 0.72f, 1f - (_hpFraction / 0.35f)) * SettingsService.MasterVolume * SettingsService.SfxVolume
                    : 0f;
                _heartbeatSource.volume = Mathf.MoveTowards(_heartbeatSource.volume, targetHb, Time.unscaledDeltaTime * 2.5f);
            }

            if (player != null && bank != null)
            {
                PlayerActionState cur = player.CurrentState;
                if (cur != _lastPlayerState)
                {
                    _lastPlayerState = cur;
                    if (cur == PlayerActionState.Reload)
                    {
                        PlaySfxClip(bank.sfxFlintlockCock, 0.65f, 1.05f);
                    }
                }
            }
        }
    }
}
