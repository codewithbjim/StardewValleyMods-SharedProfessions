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
                if (__instance.isProfessionChooser && !__instance.hasUpdatedProfessions)
                {
                    Farmer farmer = Game1.player;
                    ProfessionsData professionsData = Utils.GetCurrentPlayerData();
                    farmer.professions.Set(professionsData.Professions);
                    Utils.SaveCurrentPlayerData(farmer.professions);
                    Monitor.Log($"Reverted Farmer Professions Data Before Professions Update: {farmer.professions}", LogLevel.Trace);
                }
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
                if ((__instance.isProfessionChooser && __instance.hasUpdatedProfessions) || currentLevelField == null || currentLevelField.GetValue() % 5 != 0)
                    return;
                Farmer farmer = Game1.player;
                Utils.SaveCurrentPlayerData(farmer.professions);
                if (!Context.IsMainPlayer)
                {
                    SharedProfessionsMessage message = new();
                    message.OriginalProfessions = farmer.professions;
                    Monitor.Log($"Updating Farmhand {farmer.displayName}'s original professions: {message.OriginalProfessions}", LogLevel.Trace);
                    Helper.Multiplayer.SendMessage(message, "OnProfessionsUpdated", modIDs: new[] { ModManifest.UniqueID });
                    return;
                }
                ProfessionsData professionsData = Utils.GetPlayerDataByID(farmer.UniqueMultiplayerID);
                professionsData.Professions = farmer.professions;
                Utils.UpdateOriginalProfessions(farmer.UniqueMultiplayerID, farmer.professions);
                Monitor.Log($"Updating Farmhand {farmer.displayName}'s original professions: {farmer.professions}", LogLevel.Trace);
            }
            catch (Exception ex)
            {
                Monitor.Log($"Failed in {nameof(Update_PostFix)}:\n{ex}", LogLevel.Error);
                return;
            }
        }
    }
}
