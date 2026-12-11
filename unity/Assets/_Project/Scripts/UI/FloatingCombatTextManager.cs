using BloodDebt.Core;
using TMPro;
using UnityEngine;

namespace BloodDebt.UI
{
    /// <summary>
    /// Pre-allocated object-pooled floating combat text overlay rendering damage numbers,
    /// Silver Sentinel shield clangs &amp; breaks, Blood Debt gains, and Viego kill-stanch callouts.
    /// </summary>
    public class FloatingCombatTextManager : MonoBehaviour
    {
        private struct FloatingEntry
        {
            public TextMeshProUGUI Label;
            public RectTransform Rect;
            public Vector2 StartAnchoredPos;
            public Color BaseColor;
            public float ElapsedSec;
            public float DurationSec;
            public float RisePixels;
            public float PeakScale;
            public bool Active;
        }

        [SerializeField] private RectTransform containerRect;
        [SerializeField] private TMP_FontAsset textFont;
        [SerializeField] private int poolSize = 24;

        private FloatingEntry[] _pool;
        private int _cursor;
        private Camera _mainCam;
        private TMP_FontAsset _clonedFont;
        private TMP_FontAsset _cjkFallback;

        private static readonly Color BoneDamageColor = new Color(0.95f, 0.92f, 0.86f, 1f);
        private static readonly Color FlintlockColor = new Color(1.0f, 0.78f, 0.36f, 1f);
        private static readonly Color ViegoCrimsonColor = new Color(1.0f, 0.20f, 0.30f, 1f);
        private static readonly Color BlockedSilverColor = new Color(0.76f, 0.85f, 0.96f, 1f);
        private static readonly Color ShieldBreakGoldColor = new Color(1.0f, 0.85f, 0.30f, 1f);
        private static readonly Color DebtRedColor = new Color(0.94f, 0.14f, 0.24f, 1f);
        private static readonly Color StanchAmberColor = new Color(0.98f, 0.72f, 0.24f, 1f);
        private static readonly Color PlayerHurtColor = new Color(1.0f, 0.34f, 0.22f, 1f);

        public int ActiveLabelCount
        {
            get
            {
                if (_pool == null) return 0;
                int count = 0;
                for (int i = 0; i < _pool.Length; i++)
                {
                    if (_pool[i].Active) count++;
                }
                return count;
            }
        }

        private void Awake()
        {
            EnsurePoolBuilt();
            CjkTmpFontInstaller.Install(this, out _clonedFont, out _cjkFallback);
        }

        private void OnDestroy()
        {
            CjkTmpFontInstaller.Cleanup(ref _clonedFont, ref _cjkFallback);
        }

        private void OnEnable()
        {
            CombatFeedbackBus.OnCombatHit += HandleCombatHit;
            GameEventBus.OnFloatingStatusRequested += HandleFloatingStatus;
            GameEventBus.OnThemeStageStarted += HandleStageStarted;
        }

        private void OnDisable()
        {
            CombatFeedbackBus.OnCombatHit -= HandleCombatHit;
            GameEventBus.OnFloatingStatusRequested -= HandleFloatingStatus;
            GameEventBus.OnThemeStageStarted -= HandleStageStarted;
        }

        public void Configure(RectTransform container, TMP_FontAsset fontAsset)
        {
            containerRect = container;
            textFont = fontAsset;
            EnsurePoolBuilt();
        }

        private void EnsurePoolBuilt()
        {
            if (containerRect == null)
            {
                containerRect = GetComponent<RectTransform>();
            }
            if (_pool != null && _pool.Length > 0) return;

            int count = Mathf.Clamp(poolSize, 12, 48);
            _pool = new FloatingEntry[count];
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject($"FCT_{i}");
                go.transform.SetParent(containerRect != null ? containerRect : transform, false);
                var rt = go.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(240f, 44f);

                var tmp = go.AddComponent<TextMeshProUGUI>();
                if (textFont != null) tmp.font = textFont;
                tmp.fontSize = 24f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
                tmp.raycastTarget = false;
                go.SetActive(false);

                _pool[i] = new FloatingEntry
                {
                    Label = tmp,
                    Rect = rt,
                    Active = false
                };
            }
        }

        private void HandleStageStarted(ThemeId _, int __, int ___, int ____)
        {
            if (_pool == null) return;
            for (int i = 0; i < _pool.Length; i++)
            {
                _pool[i].Active = false;
                if (_pool[i].Label != null) _pool[i].Label.gameObject.SetActive(false);
            }
        }

        private void HandleFloatingStatus(Vector2 worldPos, string text, int styleCode)
        {
            if (string.IsNullOrEmpty(text)) return;
            Color col = styleCode == 5 ? StanchAmberColor : (styleCode == 4 ? DebtRedColor : BoneDamageColor);
            SpawnLabelAtWorld(worldPos, text, col, 22f, 0.72f, 58f, 1.15f);
        }

        private void HandleCombatHit(HitContext ctx)
        {
            if (ctx.Outcome == DamageOutcome.IgnoredInvulnerable) return;

            bool isEnemyAttack = ctx.Kind == AttackKind.EnemyMelee ||
                                 ctx.Kind == AttackKind.EnemyProjectile ||
                                 ctx.Kind == AttackKind.HazardSpike;

            if (ctx.Outcome == DamageOutcome.BlockedClang)
            {
                SpawnLabelAtWorld(ctx.Point + new Vector2(0f, 0.45f), LocalizationService.Get("FCT_BLOCKED"), BlockedSilverColor, 22f, 0.62f, 42f, 1.12f);
                return;
            }

            int dmgVal = Mathf.Max(1, Mathf.RoundToInt(ctx.AppliedDamage));
            if (isEnemyAttack)
            {
                SpawnLabelAtWorld(ctx.Point + new Vector2(0f, 0.55f), $"-{dmgVal}", PlayerHurtColor, 26f, 0.65f, 48f, 1.18f);
                return;
            }

            if (ctx.ShieldBroken)
            {
                string breakText = LocalizationService.Format("FCT_SHIELD_BREAK_FMT", dmgVal);
                SpawnLabelAtWorld(ctx.Point + new Vector2(0f, 0.55f), breakText, ShieldBreakGoldColor, 26f, 0.78f, 58f, 1.28f);
            }
            else
            {
                Color col = (ctx.Kind == AttackKind.ViegoClaw || ctx.Kind == AttackKind.RelicOverloadShatter || ctx.Kind == AttackKind.RelicBoilingBloodwave)
                    ? ViegoCrimsonColor
                    : (ctx.Kind == AttackKind.MordecaiFlintlock ? FlintlockColor : BoneDamageColor);
                float fontSize = (ctx.Kind == AttackKind.ViegoClaw || ctx.Kind == AttackKind.MordecaiFlintlock) ? 27f : 23f;
                SpawnLabelAtWorld(ctx.Point + new Vector2(0f, 0.35f), $"-{dmgVal}", col, fontSize, 0.60f, 50f, ctx.Outcome == DamageOutcome.Killed ? 1.28f : 1.14f);
            }

            if (ctx.Outcome == DamageOutcome.Killed && ctx.BloodDebtReward > 0)
            {
                string debtText = LocalizationService.Format("FCT_DEBT_GAIN_FMT", ctx.BloodDebtReward);
                SpawnLabelAtWorld(ctx.Point + new Vector2(0f, 0.95f), debtText, DebtRedColor, 21f, 0.72f, 60f, 1.15f);
            }
        }

        private void SpawnLabelAtWorld(
            Vector2 worldPos,
            string message,
            Color color,
            float fontSize,
            float durationSec,
            float risePixels,
            float peakScale)
        {
            EnsurePoolBuilt();
            if (_pool == null || _pool.Length == 0 || containerRect == null) return;

            if (_mainCam == null) _mainCam = Camera.main;
            Vector2 anchoredPos;
            if (_mainCam != null)
            {
                Vector3 screenPt = _mainCam.WorldToScreenPoint(new Vector3(worldPos.x, worldPos.y, 0f));
                RectTransformUtility.ScreenPointToLocalPointInRectangle(containerRect, screenPt, null, out anchoredPos);
            }
            else
            {
                anchoredPos = new Vector2(worldPos.x * 24f, worldPos.y * 24f);
            }

            float jitterX = UnityEngine.Random.Range(-18f, 18f);
            anchoredPos.x += jitterX;

            int idx = AcquireSlot();
            ref FloatingEntry e = ref _pool[idx];
            e.Active = true;
            e.ElapsedSec = 0f;
            e.DurationSec = durationSec;
            e.RisePixels = risePixels;
            e.PeakScale = peakScale;
            e.StartAnchoredPos = anchoredPos;
            e.BaseColor = color;

            if (e.Label != null)
            {
                e.Label.text = message;
                e.Label.fontSize = fontSize;
                e.Label.color = color;
                e.Label.gameObject.SetActive(true);
            }
            if (e.Rect != null)
            {
                e.Rect.anchoredPosition = anchoredPos;
                e.Rect.localScale = Vector3.one * peakScale;
            }
        }

        private int AcquireSlot()
        {
            for (int i = 0; i < _pool.Length; i++)
            {
                int idx = (_cursor + i) % _pool.Length;
                if (!_pool[idx].Active)
                {
                    _cursor = (idx + 1) % _pool.Length;
                    return idx;
                }
            }

            int fallback = _cursor;
            _cursor = (_cursor + 1) % _pool.Length;
            return fallback;
        }

        private void Update()
        {
            if (_pool == null || GameEventBus.IsGamePaused) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            for (int i = 0; i < _pool.Length; i++)
            {
                if (!_pool[i].Active) continue;
                ref FloatingEntry e = ref _pool[i];
                e.ElapsedSec += dt;
                float t = Mathf.Clamp01(e.ElapsedSec / Mathf.Max(0.05f, e.DurationSec));

                if (e.Rect != null)
                {
                    float easeOut = 1f - (1f - t) * (1f - t);
                    e.Rect.anchoredPosition = e.StartAnchoredPos + new Vector2(0f, e.RisePixels * easeOut);
                    float scale = t < 0.20f
                        ? Mathf.Lerp(e.PeakScale, 1.0f, t / 0.20f)
                        : 1.0f;
                    e.Rect.localScale = Vector3.one * scale;
                }

                if (e.Label != null)
                {
                    float alpha = t < 0.62f ? 1f : Mathf.Clamp01(1f - (t - 0.62f) / 0.38f);
                    Color c = e.BaseColor;
                    c.a = alpha;
                    e.Label.color = c;
                }

                if (t >= 1f)
                {
                    e.Active = false;
                    if (e.Label != null) e.Label.gameObject.SetActive(false);
                }
            }
        }
    }
}
