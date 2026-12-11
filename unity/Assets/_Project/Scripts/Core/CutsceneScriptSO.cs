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

    /// <summary>
    /// Data container for one CG cutscene (Google Flow .mp4 + dynamic bilingual subtitles + Ken Burns concept-art fallback).
    /// </summary>
    [CreateAssetMenu(menuName = "Blood Debt/Cutscene Script", fileName = "CG_Cutscene")]
    public class CutsceneScriptSO : ScriptableObject
    {
        public CutsceneId cutsceneId;
        public string videoFileName;
        public VideoClip videoClip;
        public Sprite fallbackArtwork;
        [Min(2f)] public float fallbackDurationSec = 7.0f;
        public bool loopBackgroundOnly;
        public string titleLocKey;
        public string descLocKey;
        public CutsceneSubtitleLine[] subtitleLines;
    }
}
