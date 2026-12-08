using System;
using System.Collections.Generic;
using UnityEngine;

namespace BloodDebt.Gameplay.Animation
{
    /// <summary>
    /// Deterministic C#-driven Animator wrapper solving sparse AnimatorController transitions
    /// and normalizing long raw clip durations into snappy combat timing while preserving every frame.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class ActorAnimatorDriver : MonoBehaviour
    {
        private struct ClipEntry
        {
            public string ClipName;
            public int StateHash;
            public float ClipLength;
            public bool IsLoop;
        }

        private Animator _animator;
        private readonly Dictionary<string, ClipEntry> _clipsByAction = new Dictionary<string, ClipEntry>(StringComparer.Ordinal);
        private bool _initialized;
        private bool _hasIsRunningParam;
        private readonly int _isRunningHash = Animator.StringToHash("IsRunning");

        private string _currentAction;
        private string _currentClipName;
        private float _currentBaseSpeed = 1f;
        private float _currentWorldScale = 1f;
        private bool _hitstopFrozen;

        public string CurrentAction => _currentAction;
        public string CurrentClipName => _currentClipName;
        public float CurrentBaseSpeed => _currentBaseSpeed;
        public bool IsFrozenByHitstop => _hitstopFrozen;

        private void Awake()
        {
            EnsureInitialized();
        }

        public void EnsureInitialized()
        {
            if (_initialized)
            {
                return;
            }

            _animator = GetComponent<Animator>();
            _clipsByAction.Clear();

            if (_animator != null)
            {
                _hasIsRunningParam = false;
                AnimatorControllerParameter[] parameters = _animator.parameters;
                for (int i = 0; i < parameters.Length; i++)
                {
                    if (parameters[i].nameHash == _isRunningHash)
                    {
                        _hasIsRunningParam = true;
                        break;
                    }
                }

                if (_animator.runtimeAnimatorController != null)
                {
                    AnimationClip[] clips = _animator.runtimeAnimatorController.animationClips;
                    for (int i = 0; i < clips.Length; i++)
                    {
                        AnimationClip clip = clips[i];
                        if (clip == null) continue;

                        string action = ExtractActionName(clip.name);
                        var entry = new ClipEntry
                        {
                            ClipName = clip.name,
                            StateHash = Animator.StringToHash(clip.name),
                            ClipLength = Mathf.Max(0.05f, clip.length),
                            IsLoop = clip.isLooping
                        };
                        _clipsByAction[action] = entry;
                        _clipsByAction[clip.name] = entry;
                    }
                }
            }

            _initialized = true;
        }

        public bool HasAction(string action)
        {
            EnsureInitialized();
            return !string.IsNullOrEmpty(action) && _clipsByAction.ContainsKey(action);
        }

        public float GetClipLength(string action)
        {
            EnsureInitialized();
            return (!string.IsNullOrEmpty(action) && _clipsByAction.TryGetValue(action, out ClipEntry entry))
                ? entry.ClipLength
                : 0f;
        }

        /// <summary>
        /// Immediately rebinds after SetActive(true) and plays the requested clip on frame 0
        /// so form-switch visuals never flash the wrong frame.
        /// </summary>
        public void OnViewActivated(string action, bool isLoop, float desiredDurationSec = 0f, float worldScale = 1f)
        {
            EnsureInitialized();
            _currentAction = null;
            _currentClipName = null;
            _hitstopFrozen = false;
            _currentWorldScale = Mathf.Clamp(worldScale, 0f, 4f);

            if (_animator != null && gameObject.activeInHierarchy)
            {
                _animator.Rebind();
                _animator.Update(0f);
            }

            if (isLoop)
            {
                PlayLoop(action, 1f, forceRestart: true);
            }
            else
            {
                PlayOneShot(action, desiredDurationSec, forceRestart: true);
            }
        }

        public void PlayLoop(string action, float playbackSpeed = 1f, bool forceRestart = false)
        {
            EnsureInitialized();
            if (_animator == null || string.IsNullOrEmpty(action))
            {
                return;
            }

            if (!_clipsByAction.TryGetValue(action, out ClipEntry entry))
            {
                return;
            }

            bool isMoveLoop = string.Equals(action, "run", StringComparison.Ordinal) ||
                              string.Equals(action, "walk", StringComparison.Ordinal);

            if (!forceRestart && string.Equals(_currentAction, action, StringComparison.Ordinal))
            {
                _currentBaseSpeed = Mathf.Max(0.05f, playbackSpeed);
                ApplyAnimatorSpeed();
                return;
            }

            _currentAction = action;
            _currentClipName = entry.ClipName;
            _currentBaseSpeed = Mathf.Max(0.05f, playbackSpeed);

            if (!gameObject.activeInHierarchy)
            {
                return;
            }

            if (_hasIsRunningParam)
            {
                _animator.SetBool(_isRunningHash, isMoveLoop);
            }

            ApplyAnimatorSpeed();
            _animator.Play(entry.StateHash, 0, 0f);
            _animator.Update(0f);
        }

        public void PlayOneShot(string action, float desiredDurationSec, bool forceRestart = true)
        {
            EnsureInitialized();
            if (_animator == null || string.IsNullOrEmpty(action))
            {
                return;
            }

            if (!_clipsByAction.TryGetValue(action, out ClipEntry entry))
            {
                return;
            }

            if (!forceRestart && string.Equals(_currentAction, action, StringComparison.Ordinal))
            {
                return;
            }

            _currentAction = action;
            _currentClipName = entry.ClipName;
            _currentBaseSpeed = (desiredDurationSec > 0.005f && entry.ClipLength > 0.005f)
                ? Mathf.Clamp(entry.ClipLength / desiredDurationSec, 0.25f, 8.0f)
                : 1.0f;

            if (!gameObject.activeInHierarchy)
            {
                return;
            }

            if (_hasIsRunningParam)
            {
                _animator.SetBool(_isRunningHash, false);
            }

            ApplyAnimatorSpeed();
            _animator.Play(entry.StateHash, 0, 0f);
            _animator.Update(0f);
        }

        public void SetWorldScaleAndHitstop(bool hitstopFrozen, float worldScale = 1f)
        {
            EnsureInitialized();
            _hitstopFrozen = hitstopFrozen;
            _currentWorldScale = Mathf.Clamp(worldScale, 0f, 4f);
            ApplyAnimatorSpeed();
        }

        private void ApplyAnimatorSpeed()
        {
            if (_animator == null)
            {
                return;
            }

            _animator.speed = _hitstopFrozen ? 0f : (_currentBaseSpeed * _currentWorldScale);
        }

        private static string ExtractActionName(string clipName)
        {
            if (string.IsNullOrEmpty(clipName))
            {
                return string.Empty;
            }

            const string token = "_anim_";
            int idx = clipName.IndexOf(token, StringComparison.Ordinal);
            return idx >= 0 ? clipName.Substring(idx + token.Length) : clipName;
        }
    }
}
