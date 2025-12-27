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
                    farmer = Utils.UpdateFarmerProfession(farmer, professionsData.Professions);
                    Utils.SaveCurrentPlayerData(Utils.NetIntHashSetToList(farmer.professions));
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
                IList<int> farmerProfessions = Utils.NetIntHashSetToList(farmer.professions);
                Utils.SaveCurrentPlayerData(farmerProfessions);
                if (!Context.IsMainPlayer)
                {
                    SharedProfessionsMessage message = new();
                    message.OriginalProfessions = farmerProfessions;
                    Monitor.Log($"Updating Farmhand {farmer.displayName}'s original professions: {message.OriginalProfessions}", LogLevel.Trace);
                    Helper.Multiplayer.SendMessage(message, "OnProfessionsUpdated", modIDs: new[] { ModManifest.UniqueID });
                    return;
                }
                ProfessionsData professionsData = Utils.GetPlayerDataByID(farmer.UniqueMultiplayerID);
                professionsData.Professions = farmerProfessions;
                Utils.UpdateOriginalProfessions(farmer.UniqueMultiplayerID, farmerProfessions);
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
