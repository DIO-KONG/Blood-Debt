namespace BloodDebt.Core
{
    public enum ThemeId
    {
        T01_OuterWall = 0,
        T02_BloodFortress = 1,
        T03_AlchemicalCrypt = 2
    }

    public enum ChunkSlotType
    {
        StartPorch = 0,
        CombatFork = 1,
        GreedVault = 2,
        BastionMid = 3,
        BloodHighway = 4,
        EliteArena = 5,
        AltarSanctuary = 6
    }

    /// <summary>
    /// Project-wide immutable constants for PPU, sorting layers, and Legacy Physics2D layers.
    /// </summary>
    public static class BloodDebtConstants
    {
        public const int PixelsPerUnit = 64;
        public const int ReferenceWidth = 960;
        public const int ReferenceHeight = 540;

        public static readonly string[] SortingLayers =
        {
            "Parallax_Far",
            "Parallax_Mid",
            "Bg_Wall",
            "Bg_Props_And_AO",
            "Terrain_OneWay",
            "Terrain_Solid",
            "Gameplay_Actors",
            "Fg_Weather_VFX"
        };

        public const int LayerTerrainSolid = 8;
        public const int LayerTerrainOneWay = 9;
        public const int LayerPlayer = 10;
        public const int LayerPlayerDodge = 11;
        public const int LayerEnemy = 12;
        public const int LayerPlayerHitbox = 13;
        public const int LayerEnemyHitbox = 14;
        public const int LayerDestructibleDoor = 15;
        public const int LayerInteractable = 16;
        public const int LayerDebris = 17;
        public const int LayerHazard = 18;

        public static readonly (int index, string name)[] Physics2DLayers =
        {
            (LayerTerrainSolid, "TerrainSolid"),
            (LayerTerrainOneWay, "TerrainOneWay"),
            (LayerPlayer, "Player"),
            (LayerPlayerDodge, "PlayerDodge"),
            (LayerEnemy, "Enemy"),
            (LayerPlayerHitbox, "PlayerHitbox"),
            (LayerEnemyHitbox, "EnemyHitbox"),
            (LayerDestructibleDoor, "DestructibleDoor"),
            (LayerInteractable, "Interactable"),
            (LayerDebris, "Debris"),
            (LayerHazard, "Hazard")
        };
    }
}
