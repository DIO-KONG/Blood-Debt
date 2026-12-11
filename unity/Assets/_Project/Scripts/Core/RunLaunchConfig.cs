namespace BloodDebt.Core
{
    /// <summary>
    /// Cross-scene launch settings populated by MainMenu and consumed by RunSessionController.
    /// Defaults to FullThreeThemeRun with a deterministic seed if Gameplay_Run is launched directly.
    /// </summary>
    public static class RunLaunchConfig
    {
        public const int DefaultSeed = 20260320;

        public static RunGameMode Mode { get; private set; } = RunGameMode.FullThreeThemeRun;
        public static ThemeId ShowcaseTheme { get; private set; } = ThemeId.T03_AlchemicalCrypt;
        public static int Seed { get; private set; } = DefaultSeed;
        public static int OathTier { get; private set; }
        public static bool IsConfigured { get; private set; }

        public static void ConfigureFullRun(int seed, int oathTier = 0)
        {
            Mode = RunGameMode.FullThreeThemeRun;
            ShowcaseTheme = ThemeId.T03_AlchemicalCrypt;
            Seed = seed;
            OathTier = UnityEngine.Mathf.Clamp(oathTier, 0, BloodOathCatalog.MaxOathTier);
            IsConfigured = true;
        }

        public static void ConfigureShowcase(ThemeId themeId, int seed)
        {
            Mode = RunGameMode.SingleStageShowcase;
            ShowcaseTheme = themeId;
            Seed = seed;
            OathTier = 0;
            IsConfigured = true;
        }

        public static void ResetToDefaults()
        {
            Mode = RunGameMode.FullThreeThemeRun;
            ShowcaseTheme = ThemeId.T03_AlchemicalCrypt;
            Seed = DefaultSeed;
            OathTier = 0;
            IsConfigured = false;
        }
    }
}
