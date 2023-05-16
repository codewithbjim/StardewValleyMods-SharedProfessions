using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;

namespace SharedProfessions.Patches
{
    internal class LevelUpMenuPatches
    {
        private static IMonitor Monitor;
        private static IModHelper Helper;
        private static IManifest ModManifest;
        private static ProfessionsData FarmerProfessionsData;
        private static Farmer farmer;
        private static bool updatedProfessions;

        internal static void Initialize(IMonitor monitor, IModHelper helper, IManifest modManifest)
        {
            Monitor = monitor;
            Helper = helper;
            ModManifest = modManifest;
        }

        internal static bool Update_PreFix(StardewValley.Menus.LevelUpMenu __instance, GameTime time)
        {
            try
            {
                if (!__instance.isProfessionChooser || __instance.hasUpdatedProfessions)
                    return true;
                farmer = Game1.player;
                if (!farmer.IsMainPlayer)
                {
                    SharedProfessionsMessage message = new();
                    Monitor.Log($"Requesting Farmer {farmer.displayName} Professions", LogLevel.Trace);
                    Helper.Multiplayer.SendMessage(message, "RequestOriginalProfessions", modIDs: new[] { ModManifest.UniqueID });
                    return true;
                }
                FarmerProfessionsData = Utils.GetCurrentPlayerData(farmer.UniqueMultiplayerID);
                farmer.professions.Set(FarmerProfessionsData.Professions);
                Utils.UpdateOriginalProfessions(farmer.UniqueMultiplayerID, FarmerProfessionsData.Professions);
                Monitor.Log($"Reverted Farmer Professions Data: {farmer.professions}", LogLevel.Trace);
                return true;
            }
            catch (Exception ex)
            {
                Monitor.Log($"Failed in {nameof(Update_PreFix)}:\n{ex}", LogLevel.Error);
                return true;
            }
        }

        internal static void Update_PostFix(StardewValley.Menus.LevelUpMenu __instance, GameTime time)
        {
            try
            {
                IReflectedField<int> currentLevelField = Helper.Reflection.GetField<int>(__instance, "currentLevel", false);
                if ((__instance.isProfessionChooser && __instance.hasUpdatedProfessions) || currentLevelField == null || currentLevelField.GetValue() % 5 != 0 || updatedProfessions)
                    return;
                farmer = Game1.player;
                if (!Context.IsMainPlayer)
                {
                    SharedProfessionsMessage message = new();
                    message.OriginalProfessions = farmer.professions;
                    Monitor.Log($"Updating Farmhand {farmer.displayName}'s original professions: {message.OriginalProfessions}", LogLevel.Trace);
                    Helper.Multiplayer.SendMessage(message, "OnUpdateProfessions", modIDs: new[] { ModManifest.UniqueID });
                    return;
                }
                FarmerProfessionsData = Utils.GetCurrentPlayerData(farmer.UniqueMultiplayerID);
                FarmerProfessionsData.Professions = farmer.professions;
                Utils.UpdateOriginalProfessions(farmer.UniqueMultiplayerID, farmer.professions);
                Monitor.Log($"Updating Farmhand {farmer.displayName}'s original professions: {farmer.professions}", LogLevel.Trace);
                updatedProfessions = true;
            }
            catch (Exception ex)
            {
                Monitor.Log($"Failed in {nameof(Update_PostFix)}:\n{ex}", LogLevel.Error);
                return;
            }
        }
    }
}
