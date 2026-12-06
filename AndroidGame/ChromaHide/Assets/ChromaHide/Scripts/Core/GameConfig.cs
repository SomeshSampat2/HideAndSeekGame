using UnityEngine;

namespace ChromaHide
{
    public static class GameConfig
    {
        public const float PrepTime = 90f;
        public const float HuntTime = 120f;
        public const float HunterPrepTime = 20f;
        public const float HunterHuntTime = 150f;
        public const int HiderCount = 3;
        public const string CharacterBaseHex = "#D5D1C6";

        public const float BaseCharacterScale = 0.78f;
        public const float PlayerCharacterScale = 0.58f;
        public const float HunterCharacterScale = 0.70f;
        public const float CuratorCharacterScale = 0.76f;
        public const float PlayerRadius = 0.2f;
        public const float SeekerRadius = 0.26f;
        public const float HiderRadius = 0.22f;
        public const float HunterRadius = 0.26f;
        public const float HunterHeight = 1.36f;
        public const float HunterEyeHeight = 1.32f;
        public const float HunterCameraHeight = 1.35f;
        public const float SeekerEyeHeight = 1.47f;
        public const float PlayerChestHeight = 0.72f;

        public const float WalkSpeed = 2.6f;
        public const float CrouchSpeed = 1.35f;
        public const float ProneSpeed = 0.6f;
        public const float CurlSpeed = 0.5f;
        public const float SitSpeed = 0f;

        public const float StepHeight = 0.36f;
        public const float Gravity = 22f;
        public const float ClimbSpeed = 1.45f;
        public const float ClimbSideSpeed = 1.2f;
        public const float ClimbGripTime = 0.16f;
        public const float ClimbReach = 0.14f;

        public const float VisionRange = 16f;
        public const float VisionDot = 0.6f;
        public const float HearingRange = 9.5f;
        public const float ShotRange = 13.5f;
        public const float AimDelay = 0.82f;
        public const float ShotCooldown = 1.35f;
        public const float HunterReloadTime = 2.1f;

        public const float SpectateWarnDistance = 6.5f;

        public const float PlayerAtlasSize = 1024f;
        public const float HiderAtlasSize = 1024f;

        public const int WorldLayer = 8;
        public const int CharacterLayer = 9;

        public const int MpMaxPlayers = 5;
        public const int MpMaxHiders = 4;
        public const int MpHunterAmmo = 6;
        public const float MpPrepTime = 90f;
        public const float MpHuntTime = 150f;
        public const float MpAvatarSendRate = 12f;
        public const float MpPaintSendRate = 8f;
        public const int MpMaxPaintBatch = 1100;

        public const string RoleKey = "chroma-hide-role";
        public const string LevelKey = "chroma-hide-level";
        public const string SettingsKey = "chroma-hide-settings-v3";
    }

    public enum PlayerRole
    {
        Hider,
        Hunter
    }

    public enum GameState
    {
        Boot,
        Menu,
        Prep,
        Hunt,
        Paused,
        Caught,
        Results
    }

    public enum PoseName
    {
        Stand,
        Crouch,
        Curl,
        Lie,
        Sit,
        Aim
    }

    public enum QualityLevel
    {
        Low,
        Balanced,
        High
    }
}
