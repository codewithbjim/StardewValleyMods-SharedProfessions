using SharedProfessions.ProfessionsConfig;

namespace SharedProfessions
{
    public sealed class ModConfig
    {
        public ModFarmingProfessionsConfig FarmingProfessions = new();
        public ModFishingProfessionsConfig FishingProfessions = new();
        public ModForagingProfessionsConfig ForagingProfessions = new();
        public ModMiningProfessionsConfig MiningProfessions = new();
        public ModCombatProfessionsConfig CombatProfessions = new();
    }
}
