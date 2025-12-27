using System;
using System.Collections.Generic;
using System.IO;
using StardewModdingAPI;
using StardewValley;

namespace SharedProfessions
{
    internal class Utils
    {
        private static IModHelper Helper;
        private static IMonitor Monitor;

        internal static void Initialize(IMonitor monitor, IModHelper helper)
        {
            Monitor = monitor;
            Helper = helper;
        }

        public static void SaveSharedProfessionsData(SharedProfessionsData model, bool isBackup = false)
        {
            var oldSharedProfessionsData = ReadSharedProfessionsData();
            if (isBackup && oldSharedProfessionsData != null && oldSharedProfessionsData.OriginalProfessions.Count != 0)
            {
                Helper.Data.WriteJsonFile("backup/" + Game1.GetSaveGameName() + "-" + DateTime.Now.ToString("yyyyMMddHHmm") + ".json", oldSharedProfessionsData);
            }
            Helper.Data.WriteJsonFile(Game1.GetSaveGameName() + ".json", model);
        }

        public static SharedProfessionsData ReadSharedProfessionsData()
        {
            return Helper.Data.ReadJsonFile<SharedProfessionsData>(Game1.GetSaveGameName() + ".json");
        }

        public static void UpdateProfessionsData(ProfessionsData professionsData)
        {
            var model = ReadSharedProfessionsData();
            int PlayerIndex = GetPlayerProfessionsDataIndex(professionsData.PlayerID);
            model.OriginalProfessions[PlayerIndex] = professionsData;
            SaveSharedProfessionsData(model);
        }

        public static void UpdateOriginalProfessions(long PlayerID, IList<int> professions)
        {
            var model = ReadSharedProfessionsData();
            int PlayerIndex = GetPlayerProfessionsDataIndex(PlayerID);
            model.OriginalProfessions[PlayerIndex].Professions = professions;
            SaveSharedProfessionsData(model);
        }

        public static int GetPlayerProfessionsDataIndex(long PlayerID)
        {
            var model = ReadSharedProfessionsData();
            foreach (ProfessionsData professionsData in model.OriginalProfessions)
            {
                if (professionsData.PlayerID == PlayerID)
                {
                    return model.OriginalProfessions.IndexOf(professionsData);
                }
            }
            return -1;
        }

        public static ProfessionsData GetPlayerDataByID(long PlayerID)
        {
            var model = ReadSharedProfessionsData();
            return model.OriginalProfessions[GetPlayerProfessionsDataIndex(PlayerID)];
        }


        public static void SaveCurrentPlayerData(IList<int> professions)
        {
            string professionsFile = Game1.GetSaveGameName() + "-" + Game1.player.displayName + ".json";
            ProfessionsData professionsData = Helper.Data.ReadJsonFile<ProfessionsData>(professionsFile) ?? new();
            professionsData.DisplayName = Game1.player.displayName;
            professionsData.PlayerID = Game1.player.UniqueMultiplayerID;
            professionsData.Professions = professions;
            Helper.Data.WriteJsonFile(professionsFile, professionsData);
        }

        public static ProfessionsData GetCurrentPlayerData()
        {
            return Helper.Data.ReadJsonFile<ProfessionsData>(Game1.GetSaveGameName() + "-" + Game1.player.displayName + ".json");
        }

        // Update Farmer Professions
        //public static IList<int> GetUpdatedFarmerProfessions(Farmer farmer)
        //{
        //    Monitor.Log($"Updating Farmer Professions - Before: {farmer.professions}", LogLevel.Trace);
        //    foreach (Farmer farmhand in Game1.getAllFarmers())
        //    {
        //        foreach (int profession in farmhand.professions)
        //        {
        //            if (farmhand.UniqueMultiplayerID != farmer.UniqueMultiplayerID && !farmer.professions.Contains(profession))
        //            {
        //                farmer.professions.Add(profession);
        //            }
        //        }
        //    }
        //    Monitor.Log($"Updating Farmer Professions - After: {farmer.professions}", LogLevel.Trace);
        //    return farmer.professions;
        //}

        // Stardew Valley 1.6 Compatibility Utils
        public static IList<int> NetIntHashSetToList(Netcode.NetIntHashSet professions)
        {
            List<int> professionsList = new();
            foreach (int profession in professions)
            {
                professionsList.Add(profession);
            }
            return professionsList;
        }

        public static Farmer UpdateFarmerProfession(Farmer farmer, IList<int> items)
        {
            farmer.professions.Clear();
            foreach (var profession in items)
            {
                farmer.professions.Add(profession);
            }

            return farmer;
        }
    }
}
