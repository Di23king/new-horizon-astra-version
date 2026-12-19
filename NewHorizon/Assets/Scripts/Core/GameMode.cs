using System;

namespace NewHorizon.Core
{
    public enum GameModeType
    {
        Creative = 0,
        EasySurvival = 1,
        NormalSurvival = 2,
        HardSurvival = 3
    }

    [Serializable]
    public struct GameModeSettings
    {
        public GameModeType mode;
        public string displayName;
        public string description;
        public float hungerDrainMultiplier;
        public float thirstDrainMultiplier;
        public float staminaDrainMultiplier;
        public float damageTakenMultiplier;
        public float resourceYieldMultiplier;
        public bool requiresStoryProgression;
        public bool unlimitedResources;
        public bool godMode;

        public static GameModeSettings ForMode(GameModeType mode)
        {
            switch (mode)
            {
                case GameModeType.Creative:
                    return new GameModeSettings
                    {
                        mode = GameModeType.Creative,
                        displayName = "Creative Mode",
                        description = "Unlimited building & crafting without hunger, thirst, or story locks.",
                        hungerDrainMultiplier = 0f,
                        thirstDrainMultiplier = 0f,
                        staminaDrainMultiplier = 0f,
                        damageTakenMultiplier = 0f,
                        resourceYieldMultiplier = 2f,
                        requiresStoryProgression = false,
                        unlimitedResources = true,
                        godMode = true
                    };

                case GameModeType.EasySurvival:
                    return new GameModeSettings
                    {
                        mode = GameModeType.EasySurvival,
                        displayName = "Easy Survival",
                        description = "Relaxed hunger and thirst drain with generous resource gathering.",
                        hungerDrainMultiplier = 0.55f,
                        thirstDrainMultiplier = 0.55f,
                        staminaDrainMultiplier = 0.7f,
                        damageTakenMultiplier = 0.6f,
                        resourceYieldMultiplier = 1.5f,
                        requiresStoryProgression = true,
                        unlimitedResources = false,
                        godMode = false
                    };

                case GameModeType.HardSurvival:
                    return new GameModeSettings
                    {
                        mode = GameModeType.HardSurvival,
                        displayName = "Hard Survival",
                        description = "Unforgiving ocean survival with rapid vital drain and harsh threats.",
                        hungerDrainMultiplier = 1.5f,
                        thirstDrainMultiplier = 1.6f,
                        staminaDrainMultiplier = 1.25f,
                        damageTakenMultiplier = 1.5f,
                        resourceYieldMultiplier = 0.85f,
                        requiresStoryProgression = true,
                        unlimitedResources = false,
                        godMode = false
                    };

                case GameModeType.NormalSurvival:
                default:
                    return new GameModeSettings
                    {
                        mode = GameModeType.NormalSurvival,
                        displayName = "Normal Survival",
                        description = "The intended NEW HORIZON survival experience across the flooded world.",
                        hungerDrainMultiplier = 1.0f,
                        thirstDrainMultiplier = 1.0f,
                        staminaDrainMultiplier = 1.0f,
                        damageTakenMultiplier = 1.0f,
                        resourceYieldMultiplier = 1.0f,
                        requiresStoryProgression = true,
                        unlimitedResources = false,
                        godMode = false
                    };
            }
        }
    }
}
