using UnityEngine;
using UnityEngine.Audio;

namespace BloodDebt.Presentation
{
    /// <summary>
    /// Data-driven container referencing optional AudioMixer and all 2 BGM + 17 SFX WAV assets.
    /// </summary>
    [CreateAssetMenu(fileName = "AudioBank", menuName = "Blood Debt/Configs/Audio Bank")]
    public class AudioBankSO : ScriptableObject
    {
        [Header("Mixer Routing (optional)")]
        public AudioMixer optionalMixer;

        [Header("Dual-Form Seamless BGM")]
        public AudioClip bgmHunterAmbience;
        public AudioClip bgmViegoFrenzy;

        [Header("Player Weapons & Shatter")]
        public AudioClip sfxFlintlockCock;
        public AudioClip sfxFlintlockBlast;
        public AudioClip sfxPiercingSilver;
        public AudioClip sfxSwordSlash;
        public AudioClip sfxShieldClang;
        public AudioClip sfxBloodClaw;
        public AudioClip sfxBloodwaveCast;
        public AudioClip sfxLanternShatter;

        [Header("Impacts & World Interactables")]
        public AudioClip sfxHitFlesh;
        public AudioClip sfxKillBurst;
        public AudioClip sfxDoorBreachSlowmo;
        public AudioClip sfxChestOpen;
        public AudioClip sfxChestSmash;
        public AudioClip sfxAltarRekindle;

        [Header("Ambience, Vitals & UI")]
        public AudioClip sfxThunderDistant;
        public AudioClip sfxHeartbeatLowHp;
        public AudioClip sfxUiClick;
    }
}
