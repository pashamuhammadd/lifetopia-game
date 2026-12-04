using System.Collections;
using System.Linq;
using Lifetopia.Economy;
using Lifetopia.Farming;
using Lifetopia.Housing;
using Lifetopia.Items;
using Lifetopia.Quests;
using Lifetopia.SaveSystem;
using Lifetopia.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lifetopia.Tests.PlayMode
{
    /// <summary>
    /// M3.8-D Play Mode regression tests for the critical M3.7 systems, run on the real village scene:
    /// local save/restore, backup recovery, inventory/coins/farm/house persistence, quest progression with a
    /// one-time reward, New Game, house scene transitions and the gameplay input lock.
    /// </summary>
    public sealed class SaveAndSessionPlayModeTests : VillageSessionFixture
    {
        [UnityTest]
        public IEnumerator NewGame_GrantsStarterKitOnce_AndWritesASave()
        {
            yield return LoadVillage();
            Assert.AreEqual(SaveLoadOutcome.NoSave, Save.LoadOutcome);
            Assert.AreEqual(100, Profile.Wallet.Coins, "starter coins");
            Assert.AreEqual(3, Profile.Inventory.GetItemCount(Item("seed_tropical")), "starter seeds");
            Assert.IsTrue(Profile.Inventory.HasItem(Item("tool_hoe")));
            Assert.AreEqual(3, Housing.Layout.Count, "starter furniture placed once");
            Assert.IsNotNull(ReadSlot(SaveSlots.MainSlot), "a new game is written on its first frame");
            Assert.AreEqual(SaveWriteResult.Ok, Save.LastWriteResult);
            Assert.AreEqual(0, Quest.Progress.StepIndex);
        }

        [UnityTest]
        public IEnumerator SaveAndReload_KeepsCoinsInventoryHotbarAndClock_WithoutRegrantingStarterKit()
        {
            yield return LoadVillage();
            Profile.Wallet.Add(37);
            Profile.Inventory.AddItem(Item("fish_reef"), 2);
            Assert.IsTrue(Profile.Hotbar.Select(2));
            int day = Clock.CaptureState().day;
            Save.SaveNow();
            Assert.AreEqual(SaveWriteResult.Ok, Save.LastWriteResult);

            yield return LoadVillage();
            Assert.AreEqual(SaveLoadOutcome.LoadedMain, Save.LoadOutcome);
            Assert.AreEqual(137, Profile.Wallet.Coins, "coins kept, starter coins not added again");
            Assert.AreEqual(2, Profile.Inventory.GetItemCount(Item("fish_reef")));
            Assert.AreEqual(3, Profile.Inventory.GetItemCount(Item("seed_tropical")), "starter seeds not granted twice");
            Assert.AreEqual(2, Profile.Hotbar.SelectedIndex, "hotbar selection kept");
            Assert.AreEqual(day, Clock.CaptureState().day);
            Assert.AreEqual(3, Housing.Layout.Count, "starter furniture not placed twice");
        }

        [UnityTest]
        public IEnumerator FarmPlot_TilledPlantedWatered_SurvivesReload()
        {
            yield return LoadVillage();
            SelectHotbarItem("tool_hoe");
            Assert.AreEqual(FarmResult.Success, Farm.Act(0));
            SelectHotbarItem("seed_tropical");
            Assert.AreEqual(FarmResult.Success, Farm.Act(0));
            SelectHotbarItem("tool_watering_can");
            Assert.AreEqual(FarmResult.Success, Farm.Act(0));
            Save.SaveNow();

            yield return LoadVillage();
            FarmPlot plot = Farm.Field.Get(0);
            Assert.IsTrue(plot.Tilled);
            Assert.IsTrue(plot.HasCrop);
            Assert.AreNotEqual(FarmPlotStage.Planted, plot.GetStage(Farm.Now), "watered state kept");
            Assert.AreEqual(2, Profile.Inventory.GetItemCount(Item("seed_tropical")), "the planted seed stays used");
            Assert.IsFalse(Farm.Field.Get(1).Tilled, "other plots unchanged");
        }

        [UnityTest]
        public IEnumerator DamagedMainSave_LoadsTheBackup()
        {
            yield return LoadVillage();
            Profile.Wallet.Add(10);
            Save.SaveNow(); // main = 110 (backup = new game 100)
            Profile.Wallet.Add(5);
            Save.SaveNow(); // main = 115, backup = 110
            string main = ReadSlot(SaveSlots.MainSlot);
            WriteSlot(SaveSlots.MainSlot, main.Substring(0, main.Length / 2)); // truncated write

            yield return LoadVillage();
            Assert.AreEqual(SaveLoadOutcome.LoadedBackup, Save.LoadOutcome);
            Assert.AreEqual(110, Profile.Wallet.Coins);
        }

        [UnityTest]
        public IEnumerator UnreadableSaves_StartANewGame_AndKeepTheDamagedCopy()
        {
            WriteSlot(SaveSlots.MainSlot, "{not a save");
            WriteSlot(SaveSlots.BackupSlot, "garbage");
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("No usable save"));
            yield return LoadVillage();
            Assert.AreEqual(SaveLoadOutcome.Unreadable, Save.LoadOutcome);
            Assert.AreEqual(100, Profile.Wallet.Coins, "new game");
            Assert.IsNotNull(ReadSlot(SaveSlots.CorruptSlot), "damaged text kept for diagnosis");
            Assert.AreEqual(SaveWriteResult.Ok, Save.LastWriteResult, "a fresh save was written");
        }

        [UnityTest]
        public IEnumerator FurniturePlacement_PersistsAfterReload()
        {
            yield return LoadVillage();
            ItemDefinition stool = Item("furniture_wooden_stool");
            Profile.Inventory.AddItem(stool, 1);
            Vector2Int cell = FindFreeCell(stool);
            Assert.AreEqual(PlacementResult.Ok, Housing.Service.Place(stool, cell, FurnitureOrientation.North, null, out int id));
            Assert.AreEqual(0, Profile.Inventory.GetItemCount(stool), "placed piece leaves the bag");
            Save.SaveNow();

            yield return LoadVillage();
            Assert.AreEqual(4, Housing.Layout.Count);
            Assert.IsTrue(Housing.Layout.Placements.Any(p => p.ItemId == "furniture_wooden_stool" && p.Cell == cell));
            Assert.AreEqual(0, Profile.Inventory.GetItemCount(stool), "no duplicate in the bag");
        }

        [UnityTest]
        public IEnumerator TutorialQuest_RealSystems_PaysRewardOnce_AndNeverAgainAfterReload()
        {
            yield return LoadVillage();
            var market = Find<MarketPanelUI>();
            int paid = 0;
            Quest.RewardPaid += amount => paid += amount;

            // 1 Talk to Rio (opening the market)
            Assert.IsTrue(market.Open());
            yield return null;
            market.Close();
            Assert.AreEqual(1, Quest.Progress.StepIndex);
            // 2-4 Till, plant, water
            SelectHotbarItem("tool_hoe"); Assert.AreEqual(FarmResult.Success, Farm.Act(0));
            SelectHotbarItem("seed_tropical"); Assert.AreEqual(FarmResult.Success, Farm.Act(0));
            SelectHotbarItem("tool_watering_can"); Assert.AreEqual(FarmResult.Success, Farm.Act(0));
            // 5 Harvest (dev growth helper instead of waiting 120 s)
            Farm.DebugAdvanceGrowth(1000);
            Assert.AreEqual(FarmResult.Success, Farm.Act(0));
            Assert.AreEqual(5, Quest.Progress.StepIndex);
            // 6 Sell the fruit, 7 buy a stool (real market service, prices from the item assets)
            yield return Trade(market, TradeMode.Sell, "crop_tropical_fruit");
            Assert.AreEqual(118, Profile.Wallet.Coins);
            yield return Trade(market, TradeMode.Buy, "furniture_wooden_stool");
            Assert.AreEqual(93, Profile.Wallet.Coins);
            Assert.AreEqual(7, Quest.Progress.StepIndex);
            // 8 Place it at home
            ItemDefinition stool = Item("furniture_wooden_stool");
            Assert.AreEqual(PlacementResult.Ok, Housing.Service.Place(stool, FindFreeCell(stool), FurnitureOrientation.North, null, out _));
            yield return null;

            Assert.IsTrue(Quest.Progress.IsComplete);
            Assert.IsTrue(Quest.Progress.RewardClaimed);
            Assert.AreEqual(50, paid, "reward paid exactly once");
            Assert.AreEqual(143, Profile.Wallet.Coins);
            Assert.IsFalse(Quest.Report(QuestObjective.PlaceFurniture), "a finished quest ignores more events");
            Save.SaveNow();

            yield return LoadVillage();
            Assert.IsTrue(Quest.Progress.IsComplete);
            Assert.IsTrue(Quest.Progress.RewardClaimed);
            yield return null;
            Assert.AreEqual(143, Profile.Wallet.Coins, "reload never pays the reward again");
        }

        [UnityTest]
        public IEnumerator NewGame_FromTheMenu_ResetsEverything()
        {
            yield return LoadVillage();
            Profile.Wallet.Add(77);
            Quest.Report(QuestObjective.TalkToMerchant);
            Save.SaveNow();

            var menu = Find<GameMenuUI>();
            Assert.IsTrue(menu.Open());
            Assert.IsTrue(Gate.IsBlocked, "menu blocks gameplay");
            menu.AskNewGame();
            // StartNewGame reloads the scene by build index. A scene opened by the test runner through the
            // Editor API is not in the runtime scene list (build index -1), so here the reload itself is done by
            // the test; the browser E2E test covers the real reload (Menu > New Game > Delete & Restart).
            SaveGameHost before = Save;
            bool inSceneList = before.gameObject.scene.buildIndex >= 0;
            if (!inSceneList) LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Cannot load scene"));
            menu.ConfirmNewGame(); // deletes the save and reloads the scene
            Assert.IsNull(ReadSlot(SaveSlots.MainSlot), "save deleted");
            Assert.IsNull(ReadSlot(SaveSlots.BackupSlot), "backup deleted");
            if (inSceneList)
            {
                yield return WaitUntil(() => Object.FindFirstObjectByType<SaveGameHost>() != before, 10f, "scene reload");
                yield return null; yield return null; yield return null;
                BindHosts();
            }
            else
            {
                before.SaveNow(); // the old session must not write anything after New Game
                yield return WaitSeconds(2f);
                Assert.IsNull(ReadSlot(SaveSlots.MainSlot), "no write after New Game");
                yield return LoadVillage();
            }
            Assert.AreEqual(SaveLoadOutcome.NoSave, Save.LoadOutcome);
            Assert.AreEqual(100, Profile.Wallet.Coins);
            Assert.AreEqual(0, Quest.Progress.StepIndex);
            Assert.IsFalse(Gate.IsBlocked);
            Assert.IsNotNull(ReadSlot(SaveSlots.MainSlot), "the new game is saved again");
        }

        [UnityTest]
        public IEnumerator House_EnterAndExit_LoadsInteriorAdditively_AndUnlocksInput()
        {
            yield return LoadVillage();
            var home = Find<HomeTransitionController>();
            yield return WaitUntil(() => home.CanEnter, 5f, "house ready");
            Assert.IsTrue(home.RequestEnter());
            Assert.IsFalse(home.RequestEnter(), "no double transition");
            yield return WaitUntil(() => home.IsInside && !home.IsTransitioning, 10f, "enter house");
            Assert.IsTrue(SceneManager.GetSceneByName("HomeInterior").isLoaded);
            Assert.IsFalse(Gate.IsBlocked, "movement unlocked inside");
            Assert.IsNotNull(Find<SaveGameHost>(), "village systems stay loaded");

            yield return WaitUntil(() => home.CanExit, 5f, "exit ready");
            Assert.IsTrue(home.RequestExit());
            yield return WaitUntil(() => !home.IsInside && !home.IsTransitioning, 10f, "leave house");
            Assert.IsFalse(SceneManager.GetSceneByName("HomeInterior").isLoaded);
            Assert.IsFalse(Gate.IsBlocked);
            Assert.AreEqual(2, home.TransitionCount);
        }

        [UnityTest]
        public IEnumerator Bag_And_Market_LockMovementAndPauseTime_ThenRelease()
        {
            yield return LoadVillage();
            var bag = Find<InventoryPanelUI>();
            var market = Find<MarketPanelUI>();
            Assert.IsFalse(Gate.IsBlocked);

            bag.Open();
            Assert.IsTrue(Gate.IsBlocked);
            Assert.IsTrue(Gate.PausesGameTime);
            Assert.IsFalse(market.Open(), "market cannot open on top of the bag");
            bag.Close();
            Assert.IsFalse(Gate.IsBlocked);
            Assert.IsFalse(Gate.PausesGameTime);

            Assert.IsTrue(market.Open());
            Assert.IsTrue(Gate.IsBlocked);
            Assert.IsTrue(Gate.PausesGameTime);
            market.Close();
            Assert.IsFalse(Gate.IsBlocked);
            yield return null;
        }

        private IEnumerator Trade(MarketPanelUI market, TradeMode mode, string itemId)
        {
            Assert.IsTrue(market.Open());
            yield return null;
            market.SetMode(mode);
            for (int i = 0; i < 40 && (market.SelectedItem == null || market.SelectedItem.ItemId != itemId); i++) market.Select(i);
            Assert.AreEqual(itemId, market.SelectedItem != null ? market.SelectedItem.ItemId : null, itemId + " not offered");
            yield return WaitSeconds(0.4f);
            market.Submit();
            yield return null;
            market.Close();
            yield return null;
        }
    }
}
