using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;

namespace SharedProfessions
{
    /// <summary>The mod entry point.</summary>
    internal sealed class ModEntry : Mod
    {
        private Farmer who;
        private bool PendingLevelChangedUpdates;

        /*********
        ** Public methods
        *********/
        /// <summary>The mod entry point, called after the mod is first loaded.</summary>
        /// <param name="helper">Provides simplified APIs for writing mods.</param>
        public override void Entry(IModHelper helper)
        {
            helper.Events.GameLoop.SaveLoaded += this.OnSaveLoaded;
            helper.Events.GameLoop.Saved += this.OnSaved;
            helper.Events.GameLoop.Saving += this.OnSaving;
            helper.Events.Player.LevelChanged += this.OnLevelChanged;
            helper.Events.GameLoop.DayEnding += this.OnDayEnding;
            helper.Events.Multiplayer.ModMessageReceived += this.OnModMessageReceived;
            //helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
        }

        /*********
        ** Private methods
        *********/
        ///// <summary>The method invoked when the game updates its state.</summary>
        ///// <param name="sender">The event sender.</param>
        ///// <param name="e">The event arguments.</param>
        //private void OnUpdateTicked(object sender, EventArgs e)
        //{
        //    if (this.LastEvent != null && Game1.CurrentEvent == null)
        //        this.Monitor.Log($"Event {this.LastEvent.id} just ended!");

        //    this.LastEvent = Game1.CurrentEvent;
        //}
        /// <summary>The method called before the game ends the current day. This happens before it starts setting
        ///     up the next day and before StardewModdingAPI.Events.IGameLoopEvents.Saving.</summary>
        /// <param name="sender">The event sender.</param>
        /// <param name="e">The event arguments.</param>
        private void OnDayEnding(object sender, DayEndingEventArgs e)
        {
            if (PendingLevelChangedUpdates)
            {
                RevertFarmerProfessions();
            }
            return;
        }
        /// <summary>The method called after the player loads a save slot and the world is initialized.</summary>
        /// <param name="sender">The event sender.</param>
        /// <param name="e">The event arguments.</param>
        private void OnSaveLoaded(object sender, SaveLoadedEventArgs e)
        {
            who = Game1.player;
            if (!who.IsMainPlayer)
            {
                UpdateFarmerProfessions();
                return;
            }
            var model = new SharedProfessionsData();
            SaveSharedSkillsData(model);
            foreach (Farmer farmer in Game1.getAllFarmers())
            {
                ProfessionsData professionsData = new();
                professionsData.PlayerID = farmer.UniqueMultiplayerID;
                professionsData.Professions = farmer.professions;
                model.OriginalProfessions.Add(professionsData);
            }
            SaveSharedSkillsData(model);
            UpdateFarmerProfessions();
        }

        /// <summary>The method called before the game begins writing data to the save file.</summary>
        /// <param name="sender">The event sender.</param>
        /// <param name="e">The event arguments.</param>
        private void OnSaving(object sender, SavingEventArgs e)
        {
            if (!PendingLevelChangedUpdates)
            {
                RevertFarmerProfessions();
                return;
            }
            PendingLevelChangedUpdates = false;
            if (who.IsMainPlayer)
            {
                UpdateOriginalProfessions(who.UniqueMultiplayerID, who.professions);
                return;
            }
            SharedProfessionsMessage message = new();
            message.OriginalProfessions = who.professions;
            message.PlayerID = who.UniqueMultiplayerID;
            this.Monitor.Log($"Updating Farmhand {who.displayName} Original Professions: {message.OriginalProfessions}", LogLevel.Debug);
            this.Helper.Multiplayer.SendMessage(message, "OnUpdateProfessions", modIDs: new[] { this.ModManifest.UniqueID });
        }

        /// <summary>The method called after the game finishes writing data to the save file.</summary>
        /// <param name="sender">The event sender.</param>
        /// <param name="e">The event arguments.</param>
        private void OnSaved(object sender, SavedEventArgs e)
        {
            UpdateFarmerProfessions();
        }

        /// <summary>The method called after a player skill level changes. This happens as soon as they level
        ///     up, not when the game notifies the player after their character goes to bed.</summary>
        /// <param name="sender">The event sender.</param>
        /// <param name="e">The event arguments.</param>
        private void OnLevelChanged(object sender, LevelChangedEventArgs e)
        {
            if (e.NewLevel % 5 != 0 && (e.NewLevel % 5 > 0 && e.OldLevel > 5))
            {
                return;
            }
            PendingLevelChangedUpdates = true;
            this.Monitor.Log($"PendingLevelChangedUpdates: {PendingLevelChangedUpdates}", LogLevel.Debug);
        }

        public void OnModMessageReceived(object sender, ModMessageReceivedEventArgs e)
        {
            if (e.FromModID != this.ModManifest.UniqueID)
            {
                return;
            }
            if (!who.IsMainPlayer)
            {
                if (e.Type == "OriginalProfessions")
                {
                    SharedProfessionsMessage message = e.ReadAs<SharedProfessionsMessage>();
                    if (message.PlayerID == who.UniqueMultiplayerID)
                    {
                        who.professions.Set(message.OriginalProfessions);
                    }
                    this.Monitor.Log($"Received Farmer Professions: {who.professions}", LogLevel.Debug);
                    return;
                }
            }
            var model = ReadSharedSkillsData();
            int PlayerIndex = GetPlayerProfessionsDataIndex(e.FromPlayerID);
            if (e.Type == "RequestOriginalProfessions")
            {
                this.Monitor.Log($"Farmer: {Game1.getFarmer(e.FromPlayerID).displayName} requested original professions", LogLevel.Debug);
                SharedProfessionsMessage message = new();
                message.OriginalProfessions = model.OriginalProfessions[PlayerIndex].Professions;
                message.PlayerID = model.OriginalProfessions[PlayerIndex].PlayerID;
                this.Monitor.Log($"Sending Farmer Professions: {message.OriginalProfessions}", LogLevel.Debug);
                this.Helper.Multiplayer.SendMessage(message, "OriginalProfessions", modIDs: new[] { this.ModManifest.UniqueID });
            }
            else if (e.Type == "OnUpdateProfessions")
            {
                SharedProfessionsMessage message = e.ReadAs<SharedProfessionsMessage>();
                model.OriginalProfessions[PlayerIndex].Professions = message.OriginalProfessions;
                SaveSharedSkillsData(model);
            }
            else if (e.Type == "PendingLevelChangedUpdates")
            {
                SharedProfessionsMessage message = e.ReadAs<SharedProfessionsMessage>();
                model.OriginalProfessions[PlayerIndex].PendingLevelChangedUpdates = message.PendingLevelChangedUpdates;
                SaveSharedSkillsData(model);
            }
        }

        private int GetPlayerProfessionsDataIndex(long PlayerID)
        {
            var model = ReadSharedSkillsData();
            foreach (ProfessionsData professionsData in model.OriginalProfessions)
            {
                if (professionsData.PlayerID == PlayerID)
                {
                    return model.OriginalProfessions.IndexOf(professionsData);
                }
            }
            return -1;
        }

        private void UpdateOriginalProfessions(long PlayerID, IList<int> Professions)
        {
            var model = ReadSharedSkillsData();
            int PlayerIndex = GetPlayerProfessionsDataIndex(PlayerID);
            model.OriginalProfessions[PlayerIndex].Professions = Professions;
            SaveSharedSkillsData(model);
            foreach (ProfessionsData professionsData in model.OriginalProfessions)
            {
                if (professionsData.PlayerID == PlayerID)
                {
                    int ExistingIndex = model.OriginalProfessions.IndexOf(professionsData);
                    model.OriginalProfessions.RemoveAt(ExistingIndex);
                    professionsData.Professions = Professions;
                    model.OriginalProfessions.Insert(ExistingIndex, professionsData);
                    SaveSharedSkillsData(model);
                    break;
                }
            }
        }

        private void SaveSharedSkillsData(SharedProfessionsData model)
        {
            this.Helper.Data.WriteJsonFile(Game1.GetSaveGameName() + ".json", model);
        }

        private SharedProfessionsData ReadSharedSkillsData()
        {
            return this.Helper.Data.ReadJsonFile<SharedProfessionsData>(Game1.GetSaveGameName() + ".json") ?? new SharedProfessionsData();
        }

        private void RevertFarmerProfessions()
        {
            this.Monitor.Log($"Reverting Farmer Professions", LogLevel.Debug);
            if (!who.IsMainPlayer)
            {
                SharedProfessionsMessage message = new();
                message.PlayerID = who.UniqueMultiplayerID;
                this.Helper.Multiplayer.SendMessage(message, "RequestOriginalProfessions", modIDs: new[] { this.ModManifest.UniqueID });
                return;
            }
            var model = ReadSharedSkillsData();
            foreach (ProfessionsData professionsData in model.OriginalProfessions)
            {
                if (professionsData.PlayerID == who.UniqueMultiplayerID)
                {
                    who.professions.Set(professionsData.Professions);
                }
                break;
            }
            this.Monitor.Log($"Reverted to Original Professions: {who.professions}", LogLevel.Debug);
        }

        private void UpdateFarmerProfessions()
        {
            this.Monitor.Log($"Updating Farmer Professions - Before: {who.professions}", LogLevel.Debug);
            foreach (Farmer farmhand in Game1.getAllFarmers())
            {
                foreach (int profession in farmhand.professions)
                {
                    //this.Monitor.Log($"Player ID: {farmer.UniqueMultiplayerID} | Player Has Profession?: {farmer.professions.Contains(profession)}", LogLevel.Debug);
                    if (farmhand.UniqueMultiplayerID != who.UniqueMultiplayerID && !who.professions.Contains(profession))
                    {
                        who.professions.Add(profession);
                        if (profession == 24)
                            who.maxHealth += 15;
                        if (profession == 27)
                            who.maxHealth += 25;
                        if (who.health != who.maxHealth)
                            who.health = who.maxHealth;
                    }
                }
            }
            this.Monitor.Log($"Updating Farmer Professions - After: {who.professions}", LogLevel.Debug);
        }
    }
}