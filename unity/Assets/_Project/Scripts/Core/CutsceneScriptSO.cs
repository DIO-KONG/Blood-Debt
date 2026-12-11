using System;
using UnityEngine;
using UnityEngine.Video;

namespace BloodDebt.Core
{
    [Serializable]
    public struct CutsceneSubtitleLine
    {
        public float startSec;
        public float endSec;
        public string locKey;
        public Color speakerColor;
    }

    [Serializable]
    public struct CutsceneSlideBeat
    {
        public Sprite sprite;
        public float startSec;
        public float fadeInSec;
        public float scaleStart;
        public float scaleEnd;
        public Vector2 panStart;
        public Vector2 panEnd;
        public float shakeIntensity;
        public Color tint;
    }

    /// <summary>
    /// Data container for one CG cutscene (multi-slide fade/strobe sequence, optional VideoClip,
    /// live bilingual subtitles, and post-clear menu replacement sprite).
    /// </summary>
    [CreateAssetMenu(menuName = "Blood Debt/Cutscene Script", fileName = "CG_Cutscene")]
    public class CutsceneScriptSO : ScriptableObject
    {
        public CutsceneId cutsceneId;
        public string videoFileName;
        public VideoClip videoClip;
        public Sprite fallbackArtwork;
        public Sprite postClearMenuSprite;
        [Min(2f)] public float fallbackDurationSec = 7.0f;
        public bool loopBackgroundOnly;
        public string titleLocKey;
        public string descLocKey;
        public CutsceneSlideBeat[] slideBeats;
        public CutsceneSubtitleLine[] subtitleLines;

        public bool HasPlayableSlides => slideBeats != null && slideBeats.Length > 0;
        public bool HasPlayableMedia => HasPlayableSlides || videoClip != null;
    }
}
