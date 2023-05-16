using HarmonyLib;
using Microsoft.Xna.Framework;
using SharedProfessions.Patches;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using System.Collections.Generic;

namespace SharedProfessions
{
    /// <summary>The mod entry point.</summary>
    internal sealed class ModEntry : Mod
    {
        private Farmer farmer;
        private readonly IList<long> disconnectedFarmhands = new List<long>();

        /*********
        ** Public methods
        *********/
        /// <summary>The mod entry point, called after the mod is first loaded.</summary>
        /// <param name="helper">Provides simplified APIs for writing mods.</param>
        public override void Entry(IModHelper helper)
        {

            var harmony = new Harmony(ModManifest.UniqueID);

            LevelUpMenuPatches.Initialize(Monitor, Helper, ModManifest);
            harmony.Patch(
                original: AccessTools.Method(typeof(StardewValley.Menus.LevelUpMenu), nameof(StardewValley.Menus.LevelUpMenu.update)),
                prefix: new HarmonyMethod(typeof(LevelUpMenuPatches), nameof(LevelUpMenuPatches.Update_PreFix))
            );

            harmony.Patch(
                original: AccessTools.Method(typeof(StardewValley.Menus.IClickableMenu), nameof(StardewValley.Menus.IClickableMenu.exitThisMenu)),
                prefix: new HarmonyMethod(typeof(LevelUpMenuPatches), nameof(LevelUpMenuPatches.ExitThisMenu_PreFix))
            );

            helper.Events.GameLoop.SaveLoaded += this.OnSaveLoaded;
            helper.Events.GameLoop.Saved += this.OnSaved;
            helper.Events.GameLoop.Saving += this.OnSaving;
            helper.Events.GameLoop.DayStarted += OnDayStarted;
            helper.Events.Multiplayer.ModMessageReceived += this.OnModMessageReceived;
            helper.Events.Multiplayer.PeerDisconnected += OnPeerDisconnected;
            helper.Events.Multiplayer.PeerConnected += OnPeerConnected;

            Utils.Initialize(Monitor, helper);
        }

        /*********
        ** Private methods
        *********/
        /// <summary>The method called after the game begins a new day (including when the player loads a save).</summary>
        /// <param name="sender">The event sender.</param>
        /// <param name="e">The event arguments.</param>
        private void OnDayStarted(object sender, DayStartedEventArgs e)
        {
            var model = Utils.ReadSharedProfessionsData();
            Utils.SaveSharedProfessionsData(model, true);
        }
        /// <summary>The method called after the connection with a peer is severed.</summary>
        /// <param name="sender">The event sender.</param>
        /// <param name="e">The event arguments.</param>
        private void OnPeerDisconnected(object sender, PeerDisconnectedEventArgs e)
        {
            if (Context.IsMainPlayer)
            {
                Monitor.Log($"Peer Disconnected: {e.Peer.PlayerID}", LogLevel.Debug);
                disconnectedFarmhands.Add(e.Peer.PlayerID);
            }
        }

        /// <summary>The method called after the connection is approved by the game.</summary>
        /// <param name="sender">The event sender.</param>
        /// <param name="e">The event arguments.</param>
        private void OnPeerConnected(object sender, PeerConnectedEventArgs e)
        {
            if (Context.IsMainPlayer)
            {
                disconnectedFarmhands.Remove(e.Peer.PlayerID);
                SendOriginalProfessions(e.Peer.PlayerID);
            }
        }

        /// <summary>The method called after the player loads a save slot and the world is initialized.</summary>
        /// <param name="sender">The event sender.</param>
        /// <param name="e">The event arguments.</param>
        private void OnSaveLoaded(object sender, SaveLoadedEventArgs e)
        {
            farmer = Game1.player;
            if (!farmer.IsMainPlayer)
            {
                UpdateFarmerProfessions();
                return;
            }
            var model = new SharedProfessionsData();
            foreach (Farmer farmhand in Game1.getAllFarmers())
            {
                ProfessionsData professionsData = new();
                professionsData.DisplayName = farmhand.displayName;
                professionsData.PlayerID = farmhand.UniqueMultiplayerID;
                professionsData.Professions = farmhand.professions;
                model.OriginalProfessions.Add(professionsData);
            }
            Utils.SaveSharedProfessionsData(model, true);
            UpdateFarmerProfessions();
        }

        /// <summary>The method called before the game begins writing data to the save file.</summary>
        /// <param name="sender">The event sender.</param>
        /// <param name="e">The event arguments.</param>
        private void OnSaving(object sender, SavingEventArgs e)
        {
            RevertFarmerProfessions();
            foreach (long PlayerID in disconnectedFarmhands)
            {
                RevertFarmhandProfessions(PlayerID);
            }
            disconnectedFarmhands.Clear();
        }

        /// <summary>The method called after the game finishes writing data to the save file.</summary>
        /// <param name="sender">The event sender.</param>
        /// <param name="e">The event arguments.</param>
        private void OnSaved(object sender, SavedEventArgs e)
        {
            UpdateFarmerProfessions();
        }

        public void OnModMessageReceived(object sender, ModMessageReceivedEventArgs e)
        {
            if (e.FromModID != ModManifest.UniqueID)
                return;
            farmer = Game1.player;
            SharedProfessionsMessage message = e.ReadAs<SharedProfessionsMessage>();
            if (!farmer.IsMainPlayer) // Farmhand Events
            {
                if (message.PlayerID != farmer.UniqueMultiplayerID)
                    return;
                if (e.Type == "OriginalProfessions")
                {
                    farmer.professions.Set(message.OriginalProfessions);
                    RevalidateFarmerHealth();
                    Monitor.Log($"Reverted to Original Professions: {farmer.professions}", LogLevel.Debug);
                    return;
                }
            }
            // Host Only Events
            if (e.Type == "RequestOriginalProfessions")
            {
                SendOriginalProfessions(e.FromPlayerID);
            }
            else if (e.Type == "OnUpdateProfessions")
            {
                OnUpdateOriginalProfessions(e.FromPlayerID, message.OriginalProfessions);
            }
        }

        private void SendOriginalProfessions(long PlayerID)
        {
            ProfessionsData professionsData = Utils.GetCurrentPlayerData(PlayerID);
            Monitor.Log($"Farmhand {professionsData.DisplayName} requested original professions.", LogLevel.Debug);
            SharedProfessionsMessage newMessage = new();
            newMessage.OriginalProfessions = professionsData.Professions;
            newMessage.PlayerID = PlayerID;
            Monitor.Log($"Sending {professionsData.DisplayName}'s professions: {string.Join(",", newMessage.OriginalProfessions)}", LogLevel.Debug);
            Helper.Multiplayer.SendMessage(newMessage, "OriginalProfessions", modIDs: new[] { ModManifest.UniqueID });
        }

        private void OnUpdateOriginalProfessions(long PlayerID, IList<int> Professions)
        {
            ProfessionsData professionsData = Utils.GetCurrentPlayerData(PlayerID);
            professionsData.Professions = Professions;
            professionsData.DisplayName = Game1.getFarmer(PlayerID).displayName;
            Utils.UpdateProfessionsData(professionsData);
            Monitor.Log($"Updated Farmhand {professionsData.DisplayName} Original Professions: {string.Join(",", Professions)}", LogLevel.Debug);
        }

        private void RevertFarmerProfessions()
        {
            Monitor.Log($"Reverting Farmer Professions", LogLevel.Debug);
            if (!farmer.IsMainPlayer) // Farmhands
            {
                SharedProfessionsMessage message = new();
                message.PlayerID = farmer.UniqueMultiplayerID;
                Helper.Multiplayer.SendMessage(message, "RequestOriginalProfessions", modIDs: new[] { ModManifest.UniqueID });
                return;
            }
            // Host
            ProfessionsData professionsData = Utils.GetCurrentPlayerData(farmer.UniqueMultiplayerID);
            Monitor.Log($"{string.Join(',', professionsData.Professions)}", LogLevel.Info);
            farmer.professions.Set(professionsData.Professions);
            RevalidateFarmerHealth();
            Monitor.Log($"Reverted to Original Professions: {farmer.professions}", LogLevel.Debug);
        }

        private void UpdateFarmerProfessions()
        {
            Monitor.Log($"Updating Farmer Professions - Before: {farmer.professions}", LogLevel.Debug);
            foreach (Farmer farmhand in Game1.getAllFarmers())
            {
                foreach (int profession in farmhand.professions)
                {
                    if (farmhand.UniqueMultiplayerID != farmer.UniqueMultiplayerID && !farmer.professions.Contains(profession))
                    {
                        farmer.professions.Add(profession);
                    }
                }
            }
            RevalidateFarmerHealth();
            Monitor.Log($"Updated Farmer Professions - After: {farmer.professions}", LogLevel.Debug);
        }

        private void RevertFarmhandProfessions(long PlayerID)
        {
            ProfessionsData professionsData = Utils.GetCurrentPlayerData(PlayerID);
            foreach (Farmer farmer in Game1.getAllFarmers())
            {
                if (farmer.UniqueMultiplayerID == PlayerID)
                {
                    farmer.professions.Set(professionsData.Professions);
                }
            }
            Monitor.Log($"Reverted Disconnected Farmhand {professionsData.DisplayName}", LogLevel.Debug);
        }

        // Refer to StardewValley.Menus.LevelUpMenu.RevalidateHealth
        private void RevalidateFarmerHealth()
        {
            int expected_max_health = 100;
            if (farmer.mailReceived.Contains("qiCave"))
            {
                expected_max_health += 25;
            }
            for (int i = 1; i <= farmer.GetUnmodifiedSkillLevel(4); i++)
            {
                if (!farmer.newLevels.Contains(new Point(4, i)) && i != 5 && i != 10)
                {
                    expected_max_health += 5;
                }
            }
            if (farmer.professions.Contains(24))
            {
                expected_max_health += 15;
            }
            if (farmer.professions.Contains(27))
            {
                expected_max_health += 25;
            }
            if (farmer.maxHealth < expected_max_health)
            {
                Monitor.Log($"Fixing max health of: {farmer.Name} was {farmer.maxHealth} (expected: {expected_max_health})", LogLevel.Debug);
                int difference = expected_max_health - farmer.maxHealth;
                farmer.maxHealth = expected_max_health;
                farmer.health += difference;
            }
        }
    }
}