using HarmonyLib;
using Microsoft.Xna.Framework;
using SharedProfessions.Patches;
using SharedProfessions.ProfessionsConfig;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using System.Collections.Generic;

namespace SharedProfessions
{
    /// <summary>The mod entry point.</summary>
    internal sealed class ModEntry : Mod
    {
        /*********
        ** Properties
        *********/
        /// <summary>The mod configuration from the player.</summary>
        private ModConfig Config;
        private Farmer farmer;
        private readonly IList<long> disconnectedFarmhands = new List<long>();
        private IList<int> ExcludedProfessions = new List<int>();
        private IList<int> OriginalProfessions = new List<int>();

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
                prefix: new HarmonyMethod(typeof(LevelUpMenuPatches), nameof(LevelUpMenuPatches.Update_PreFix)),
                postfix: new HarmonyMethod(typeof(LevelUpMenuPatches), nameof(LevelUpMenuPatches.Update_PostFix))
            );

            Config = Helper.ReadConfig<ModConfig>();

            helper.Events.GameLoop.SaveLoaded += this.OnSaveLoaded;
            helper.Events.GameLoop.Saved += this.OnSaved;
            helper.Events.GameLoop.Saving += this.OnSaving;
            helper.Events.GameLoop.DayStarted += OnDayStarted;
            helper.Events.Multiplayer.ModMessageReceived += this.OnModMessageReceived;
            helper.Events.Multiplayer.PeerDisconnected += OnPeerDisconnected;
            helper.Events.Multiplayer.PeerConnected += OnPeerConnected;
            helper.Events.GameLoop.GameLaunched += OnGameLaunched;

            Utils.Initialize(Monitor, helper);
        }

        /*********
        ** Private methods
        *********/
        /// <summary>The method called after the game is launched, right before the first update tick. This happens
        //     once per game session (unrelated to loading saves). All mods are loaded and initialized
        //     at this point, so this is a good time to set up mod integrations.</summary>
        /// <param name="sender">The event sender.</param>
        /// <param name="e">The event arguments.</param>
        private void OnGameLaunched(object sender, GameLaunchedEventArgs e)
        {
            // get Generic Mod Config Menu's API (if it's installed)
            var configMenu = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
            if (configMenu is null)
                return;

            // register mod
            configMenu.Register(
                mod: this.ModManifest,
                reset: () => this.Config = new ModConfig(),
                save: () => {
                    UpdateExcludedProfessions();
                    this.Helper.WriteConfig(this.Config);
                }
            );

            // Farming Professions
            configMenu.AddSectionTitle(ModManifest, () => "Farming Professions");
            configMenu.AddBoolOption(
                mod: ModManifest,
                name: () => "Rancher",
                getValue: () => Config.FarmingProfessions.Rancher,
                setValue: value => Config.FarmingProfessions.Rancher = value
            );
            configMenu.AddBoolOption(
                mod: ModManifest,
                name: () => "Tiller",
                getValue: () => Config.FarmingProfessions.Tiller,
                setValue: value => Config.FarmingProfessions.Tiller = value
            );
            configMenu.AddBoolOption(
                mod: ModManifest,
                name: () => "Coopmaster",
                getValue: () => Config.FarmingProfessions.Coopmaster,
                setValue: value => Config.FarmingProfessions.Coopmaster = value
            );
            configMenu.AddBoolOption(
                mod: ModManifest,
                name: () => "Shepherd",
                getValue: () => Config.FarmingProfessions.Shepherd,
                setValue: value => Config.FarmingProfessions.Shepherd = value
            );
            configMenu.AddBoolOption(
                mod: ModManifest,
                name: () => "Artisan",
                getValue: () => Config.FarmingProfessions.Artisan,
                setValue: value => Config.FarmingProfessions.Artisan = value
            );
            configMenu.AddBoolOption(
                mod: ModManifest,
                name: () => "Agriculturist",
                getValue: () => Config.FarmingProfessions.Agriculturist,
                setValue: value => Config.FarmingProfessions.Agriculturist = value
            );

            // Fishing Professions
            configMenu.AddSectionTitle(ModManifest, () => "Fishing Professions");
            configMenu.AddBoolOption(
                mod: ModManifest,
                name: () => "Fisher",
                getValue: () => Config.FishingProfessions.Fisher,
                setValue: value => Config.FishingProfessions.Fisher = value
            );
            configMenu.AddBoolOption(
                mod: ModManifest,
                name: () => "Trapper",
                getValue: () => Config.FishingProfessions.Trapper,
                setValue: value => Config.FishingProfessions.Trapper = value
            );
            configMenu.AddBoolOption(
                mod: ModManifest,
                name: () => "Angler",
                getValue: () => Config.FishingProfessions.Angler,
                setValue: value => Config.FishingProfessions.Angler = value
            );
            configMenu.AddBoolOption(
                mod: ModManifest,
                name: () => "Pirate",
                getValue: () => Config.FishingProfessions.Pirate,
                setValue: value => Config.FishingProfessions.Pirate = value
            );
            configMenu.AddBoolOption(
                mod: ModManifest,
                name: () => "Mariner",
                getValue: () => Config.FishingProfessions.Mariner,
                setValue: value => Config.FishingProfessions.Mariner = value
            );
            configMenu.AddBoolOption(
                mod: ModManifest,
                name: () => "Luremaster",
                getValue: () => Config.FishingProfessions.Luremaster,
                setValue: value => Config.FishingProfessions.Luremaster = value
            );

            // Foraging Professions
            configMenu.AddSectionTitle(ModManifest, () => "Foraging Professions");
            configMenu.AddBoolOption(
                mod: ModManifest,
                name: () => "Forester",
                getValue: () => Config.ForagingProfessions.Forester,
                setValue: value => Config.ForagingProfessions.Forester = value
            );
            configMenu.AddBoolOption(
                mod: ModManifest,
                name: () => "Gatherer",
                getValue: () => Config.ForagingProfessions.Gatherer,
                setValue: value => Config.ForagingProfessions.Gatherer = value
            );
            configMenu.AddBoolOption(
                mod: ModManifest,
                name: () => "Lumberjack",
                getValue: () => Config.ForagingProfessions.Lumberjack,
                setValue: value => Config.ForagingProfessions.Lumberjack = value
            );
            configMenu.AddBoolOption(
                mod: ModManifest,
                name: () => "Tapper",
                getValue: () => Config.ForagingProfessions.Tapper,
                setValue: value => Config.ForagingProfessions.Tapper = value
            );
            configMenu.AddBoolOption(
                mod: ModManifest,
                name: () => "Botanist",
                getValue: () => Config.ForagingProfessions.Botanist,
                setValue: value => Config.ForagingProfessions.Botanist = value
            );
            configMenu.AddBoolOption(
                mod: ModManifest,
                name: () => "Tracker",
                getValue: () => Config.ForagingProfessions.Tracker,
                setValue: value => Config.ForagingProfessions.Tracker = value
            );

            // Mining Professions
            configMenu.AddSectionTitle(ModManifest, () => "Mining Professions");
            configMenu.AddBoolOption(
                mod: ModManifest,
                name: () => "Miner",
                getValue: () => Config.MiningProfessions.Miner,
                setValue: value => Config.MiningProfessions.Miner = value
            );
            configMenu.AddBoolOption(
                mod: ModManifest,
                name: () => "Geologist",
                getValue: () => Config.MiningProfessions.Geologist,
                setValue: value => Config.MiningProfessions.Geologist = value
            );
            configMenu.AddBoolOption(
                mod: ModManifest,
                name: () => "Blacksmith",
                getValue: () => Config.MiningProfessions.Blacksmith,
                setValue: value => Config.MiningProfessions.Blacksmith = value
            );
            configMenu.AddBoolOption(
                mod: ModManifest,
                name: () => "Prospector",
                getValue: () => Config.MiningProfessions.Prospector,
                setValue: value => Config.MiningProfessions.Prospector = value
            );
            configMenu.AddBoolOption(
                mod: ModManifest,
                name: () => "Excavator",
                getValue: () => Config.MiningProfessions.Excavator,
                setValue: value => Config.MiningProfessions.Excavator = value
            );
            configMenu.AddBoolOption(
                mod: ModManifest,
                name: () => "Gemologist",
                getValue: () => Config.MiningProfessions.Gemologist,
                setValue: value => Config.MiningProfessions.Gemologist = value
            );

            // Combat Professions
            configMenu.AddSectionTitle(ModManifest, () => "Combat Professions");
            configMenu.AddBoolOption(
                mod: ModManifest,
                name: () => "Fighter",
                getValue: () => Config.CombatProfessions.Fighter,
                setValue: value => Config.CombatProfessions.Fighter = value
            );
            configMenu.AddBoolOption(
                mod: ModManifest,
                name: () => "Scout",
                getValue: () => Config.CombatProfessions.Scout,
                setValue: value => Config.CombatProfessions.Scout = value
            );
            configMenu.AddBoolOption(
                mod: ModManifest,
                name: () => "Brute",
                getValue: () => Config.CombatProfessions.Brute,
                setValue: value => Config.CombatProfessions.Brute = value
            );
            configMenu.AddBoolOption(
                mod: ModManifest,
                name: () => "Defender",
                getValue: () => Config.CombatProfessions.Defender,
                setValue: value => Config.CombatProfessions.Defender = value
            );
            configMenu.AddBoolOption(
                mod: ModManifest,
                name: () => "Acrobat",
                getValue: () => Config.CombatProfessions.Acrobat,
                setValue: value => Config.CombatProfessions.Acrobat = value
            );
            configMenu.AddBoolOption(
                mod: ModManifest,
                name: () => "Desperado",
                getValue: () => Config.CombatProfessions.Desperado,
                setValue: value => Config.CombatProfessions.Desperado = value
            );
        }

        /// <summary>The method called after the game begins a new day (including when the player loads a save).</summary>
        /// <param name="sender">The event sender.</param>
        /// <param name="e">The event arguments.</param>
        private void OnDayStarted(object sender, DayStartedEventArgs e)
        {
            if (!Context.IsMainPlayer)
                return;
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
                Monitor.Log($"Peer Disconnected: {e.Peer.PlayerID}", LogLevel.Trace);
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
                SendExcludedProfessions(e.Peer.PlayerID);
            }
        }

        /// <summary>The method called after the player loads a save slot and the world is initialized.</summary>
        /// <param name="sender">The event sender.</param>
        /// <param name="e">The event arguments.</param>
        private void OnSaveLoaded(object sender, SaveLoadedEventArgs e)
        {
            farmer = Game1.player;
            if (!Context.IsMainPlayer)
                return;
            ResetExcludedProfessions();
            Monitor.Log($"Excluded Professions{string.Join(',', ExcludedProfessions)}", LogLevel.Trace);
            var model = new SharedProfessionsData();
            foreach (Farmer farmer in Game1.getAllFarmers())
            {
                ProfessionsData professionsData = new();
                professionsData.DisplayName = farmer.displayName;
                professionsData.PlayerID = farmer.UniqueMultiplayerID;
                professionsData.Professions = farmer.professions;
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
            if (!Context.IsMainPlayer) // Farmhand Events
            {
                if (e.Type == "UpdateAllFarmhandsExcludedProfessions")
                {
                    ExcludedProfessionsUpdated(message.ExcludedProfessions);
                    return;
                }
                if (message.PlayerID != farmer.UniqueMultiplayerID)
                    return;
                if (e.Type == "UpdateExcludedProfessions")
                {
                    ExcludedProfessionsUpdated(message.ExcludedProfessions);
                    return;
                }
                else if (e.Type == "OriginalProfessions")
                {
                    OriginalProfessions = message.OriginalProfessions;
                    RevertFarmhandProfessions();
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
            else if (e.Type == "RequestExcludedProfessions")
            {
                SendExcludedProfessions(e.FromPlayerID);
            }
        }

        private void ExcludedProfessionsUpdated(IList<int> excludedProfessions)
        {
            Monitor.Log($"Received Excluded Professions: {string.Join(',', excludedProfessions)}", LogLevel.Trace);
            RevertFarmhandProfessions();
            ExcludedProfessions = excludedProfessions;
            UpdateFarmerProfessions();
        }

        private void SendExcludedProfessions(long PlayerID)
        {
            Farmer farmhand = Game1.getFarmer(PlayerID);
            Monitor.Log($"Farmhand {farmhand.displayName} requested excluded professions.", LogLevel.Trace);
            SharedProfessionsMessage message = new();
            message.PlayerID = PlayerID;
            message.ExcludedProfessions = ExcludedProfessions;
            Helper.Multiplayer.SendMessage(message, "UpdateExcludedProfessions", modIDs: new[] { ModManifest.UniqueID });
        }

        private void SendOriginalProfessions(long PlayerID)
        {
            ProfessionsData professionsData = Utils.GetCurrentPlayerData(PlayerID);
            Monitor.Log($"Farmhand {professionsData.DisplayName} requested original professions.", LogLevel.Trace);
            SharedProfessionsMessage newMessage = new();
            newMessage.OriginalProfessions = professionsData.Professions;
            newMessage.PlayerID = PlayerID;
            Monitor.Log($"Sending {professionsData.DisplayName}'s professions: {string.Join(",", newMessage.OriginalProfessions)}", LogLevel.Trace);
            Helper.Multiplayer.SendMessage(newMessage, "OriginalProfessions", modIDs: new[] { ModManifest.UniqueID });
        }

        private void OnUpdateOriginalProfessions(long PlayerID, IList<int> Professions)
        {
            ProfessionsData professionsData = Utils.GetCurrentPlayerData(PlayerID);
            professionsData.Professions = Professions;
            professionsData.DisplayName = Game1.getFarmer(PlayerID).displayName;
            Utils.UpdateProfessionsData(professionsData);
            Monitor.Log($"Updated Farmhand {professionsData.DisplayName} Original Professions: {string.Join(",", Professions)}", LogLevel.Trace);
        }

        private void RevertFarmhandProfessions()
        {
            farmer.professions.Set(OriginalProfessions);
            RevalidateFarmerHealth();
            Monitor.Log($"Reverted to Original Professions: {farmer.professions}", LogLevel.Trace);
        }

        private void RevertFarmerProfessions()
        {
            Monitor.Log($"Reverting Farmer Professions", LogLevel.Trace);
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
            OriginalProfessions = professionsData.Professions;
            RevalidateFarmerHealth();
            Monitor.Log($"Reverted to Original Professions: {farmer.professions}", LogLevel.Trace);
        }

        private void UpdateFarmerProfessions()
        {
            Monitor.Log($"Updating Farmer Professions - Before: {farmer.professions}", LogLevel.Trace);
            foreach (Farmer farmhand in Game1.getAllFarmers())
            {
                foreach (int profession in farmhand.professions)
                {
                    if (farmhand.UniqueMultiplayerID != farmer.UniqueMultiplayerID && !farmer.professions.Contains(profession) && !ExcludedProfessions.Contains(profession))
                    {
                        farmer.professions.Add(profession);
                    }
                }
            }
            RevalidateFarmerHealth();
            Monitor.Log($"Updated Farmer Professions - After: {farmer.professions}", LogLevel.Trace);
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
            Monitor.Log($"Reverted Disconnected Farmhand {professionsData.DisplayName}", LogLevel.Trace);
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
            Monitor.Log($"Fixing max health of: {farmer.Name} was {farmer.maxHealth} (expected: {expected_max_health})", LogLevel.Trace);
            if (farmer.maxHealth < expected_max_health)
            {
                int difference = expected_max_health - farmer.maxHealth;
                farmer.maxHealth = expected_max_health;
                farmer.health += difference;
            }
            else // Fix for not updating health values when config was changed
            {
                int difference = farmer.maxHealth - expected_max_health;
                farmer.maxHealth = expected_max_health;
                farmer.health = farmer.health > difference ? farmer.health - difference : 20;
            }
        }

        private void UpdateExcludedProfessions()
        {
            if (Context.IsMainPlayer)
                ResetExcludedProfessions();
                UpdateFarmerProfessions();
            if (!Game1.IsMultiplayer || !Context.IsMainPlayer)
                return;
            SharedProfessionsMessage newMessage = new();
            newMessage.ExcludedProfessions = ExcludedProfessions;
            Helper.Multiplayer.SendMessage(newMessage, "UpdateAllFarmhandsExcludedProfessions", modIDs: new[] { ModManifest.UniqueID });
        }

        // SetExcludedProfessions
        private void ResetExcludedProfessions()
        {
            if (!Context.IsMainPlayer)
                return;
            ExcludedProfessions = new List<int>();
            // Farming Professions
            if (!Config.FarmingProfessions.Rancher)
                ExcludedProfessions.Add(Farmer.rancher);
            if (!Config.FarmingProfessions.Tiller)
                ExcludedProfessions.Add(Farmer.tiller);
            if (!Config.FarmingProfessions.Coopmaster)
                ExcludedProfessions.Add(Farmer.butcher);
            if (!Config.FarmingProfessions.Shepherd)
                ExcludedProfessions.Add(Farmer.shepherd);
            if (!Config.FarmingProfessions.Artisan)
                ExcludedProfessions.Add(Farmer.artisan);
            if (!Config.FarmingProfessions.Agriculturist)
                ExcludedProfessions.Add(Farmer.agriculturist);

            // Fishing Professions
            if (!Config.FishingProfessions.Fisher)
                ExcludedProfessions.Add(Farmer.fisher);
            if (!Config.FishingProfessions.Trapper)
                ExcludedProfessions.Add(Farmer.trapper);
            if (!Config.FishingProfessions.Angler)
                ExcludedProfessions.Add(Farmer.angler);
            if (!Config.FishingProfessions.Pirate)
                ExcludedProfessions.Add(Farmer.pirate);
            if (!Config.FishingProfessions.Mariner)
                ExcludedProfessions.Add(Farmer.baitmaster);
            if (!Config.FishingProfessions.Luremaster)
                ExcludedProfessions.Add(Farmer.mariner);

            // Foraging Professions
            if (!Config.ForagingProfessions.Forester)
                ExcludedProfessions.Add(Farmer.forester);
            if (!Config.ForagingProfessions.Gatherer)
                ExcludedProfessions.Add(Farmer.gatherer);
            if (!Config.ForagingProfessions.Lumberjack)
                ExcludedProfessions.Add(Farmer.lumberjack);
            if (!Config.ForagingProfessions.Tapper)
                ExcludedProfessions.Add(Farmer.tapper);
            if (!Config.ForagingProfessions.Botanist)
                ExcludedProfessions.Add(Farmer.botanist);
            if (!Config.ForagingProfessions.Tracker)
                ExcludedProfessions.Add(Farmer.tracker);

            // Mining Professions
            if (!Config.MiningProfessions.Miner)
                ExcludedProfessions.Add(Farmer.miner);
            if (!Config.MiningProfessions.Geologist)
                ExcludedProfessions.Add(Farmer.geologist);
            if (!Config.MiningProfessions.Blacksmith)
                ExcludedProfessions.Add(Farmer.blacksmith);
            if (!Config.MiningProfessions.Prospector)
                ExcludedProfessions.Add(Farmer.burrower);
            if (!Config.MiningProfessions.Excavator)
                ExcludedProfessions.Add(Farmer.excavator);
            if (!Config.MiningProfessions.Gemologist)
                ExcludedProfessions.Add(Farmer.gemologist);

            // Combat Professions
            if (!Config.CombatProfessions.Fighter)
                ExcludedProfessions.Add(Farmer.fighter);
            if (!Config.CombatProfessions.Scout)
                ExcludedProfessions.Add(Farmer.scout);
            if (!Config.CombatProfessions.Brute)
                ExcludedProfessions.Add(Farmer.brute);
            if (!Config.CombatProfessions.Defender)
                ExcludedProfessions.Add(Farmer.defender);
            if (!Config.CombatProfessions.Acrobat)
                ExcludedProfessions.Add(Farmer.acrobat);
            if (!Config.CombatProfessions.Desperado)
                ExcludedProfessions.Add(Farmer.desperado);
        }
    }
}