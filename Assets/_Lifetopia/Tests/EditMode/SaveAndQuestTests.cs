using System.Collections.Generic;
using Lifetopia.Farming;
using Lifetopia.Housing;
using Lifetopia.InventorySystem;
using Lifetopia.Items;
using Lifetopia.Quests;
using Lifetopia.SaveSystem;
using Lifetopia.TimeSystem;
using NUnit.Framework;
using UnityEngine;

namespace Lifetopia.Tests
{
    /// <summary>In-memory save store with switchable failures.</summary>
    internal sealed class MemorySaveStore : ISaveStore
    {
        public readonly Dictionary<string, string> Slots = new Dictionary<string, string>();
        public SaveWriteResult FailWith = SaveWriteResult.Ok;
        public int Writes;

        public bool TryRead(string slot, out string payload) => Slots.TryGetValue(slot, out payload) && !string.IsNullOrEmpty(payload);

        public SaveWriteResult Write(string slot, string payload)
        {
            if (FailWith != SaveWriteResult.Ok) return FailWith;
            Slots[slot] = payload;
            Writes++;
            return SaveWriteResult.Ok;
        }

        public void Delete(string slot) => Slots.Remove(slot);
    }

    /// <summary>M3.7: save codec, main/backup slots, combined save round trip, tutorial quest rules.</summary>
    public sealed class SaveAndQuestTests
    {
        private TestItems _items;
        private QuestDefinition _quest;

        [SetUp]
        public void SetUp()
        {
            _items = new TestItems();
            _quest = QuestDefinition.CreateRuntime("tutorial_test", "Test Quest", 50,
                new QuestDefinition.Step { objective = QuestObjective.TalkToMerchant, count = 1, text = "Talk to Rio" },
                new QuestDefinition.Step { objective = QuestObjective.PlantSeed, count = 2, text = "Plant seeds" },
                new QuestDefinition.Step { objective = QuestObjective.SellItem, count = 1, text = "Sell something" });
        }

        [TearDown]
        public void TearDown()
        {
            _items.Destroy();
            Object.DestroyImmediate(_quest);
        }

        // ---------------------------------------------------------------- helpers

        private SaveData SampleSave(int coins = 123)
        {
            var profile = new PlayerProfile();
            profile.Inventory.AddItem(_items.Seed, 7);
            profile.Inventory.AddItem(_items.Hoe, 1);
            profile.Hotbar.Assign(0, _items.Hoe);
            profile.Wallet.Load(coins);
            var progress = new QuestProgress(_quest);
            progress.Report(QuestObjective.TalkToMerchant);
            var data = new SaveData
            {
                profile = profile.ToData(),
                clock = new GameClockData { day = 3, minuteOfDay = 615.5, activePlaySeconds = 4321.25 },
                farm = new FarmFieldData(),
                house = new HouseLayoutData(),
                quest = progress.ToData(),
            };
            for (int i = 0; i < FarmField.DefaultPlotCount; i++) data.farm.plots.Add(new FarmPlotData());
            profile.Dispose();
            return data;
        }

        private bool ValidateProfile(SaveData data, out string error)
        {
            bool ok = PlayerProfile.TryFromData(data.profile, _items, out PlayerProfile p, out error);
            p?.Dispose();
            return ok;
        }

        // ---------------------------------------------------------------- codec

        [Test]
        public void Codec_RoundTrip_KeepsAllSections()
        {
            SaveData original = SampleSave();
            string text = SaveCodec.Encode(original);
            Assert.AreEqual(SaveDecodeResult.Ok, SaveCodec.Decode(text, out SaveData back));
            Assert.AreEqual(123, back.profile.coins);
            Assert.AreEqual(7, back.profile.inventory.Find(s => s.itemId == "seed_tropical").quantity);
            Assert.AreEqual(3, back.clock.day);
            Assert.AreEqual(615.5, back.clock.minuteOfDay, 1e-9);
            Assert.AreEqual(4321.25, back.clock.activePlaySeconds, 1e-9);
            Assert.AreEqual(FarmField.DefaultPlotCount, back.farm.plots.Count);
            Assert.AreEqual("tutorial_test", back.quest.questId);
            Assert.AreEqual(1, back.quest.stepIndex);
        }

        [Test]
        public void Codec_RejectsEmptyTruncatedEditedAndNewerSaves()
        {
            string text = SaveCodec.Encode(SampleSave());
            Assert.AreEqual(SaveDecodeResult.Empty, SaveCodec.Decode("", out _));
            Assert.AreEqual(SaveDecodeResult.Empty, SaveCodec.Decode(null, out _));
            Assert.AreEqual(SaveDecodeResult.Malformed, SaveCodec.Decode(text.Substring(0, text.Length / 2), out _));
            Assert.AreEqual(SaveDecodeResult.Malformed, SaveCodec.Decode("{\"hello\":1}", out _));
            Assert.AreEqual(SaveDecodeResult.ChecksumMismatch, SaveCodec.Decode(text.Replace("123", "999"), out _), "edited coins");

            SaveData newer = SampleSave();
            newer.version = SaveData.CurrentVersion + 1;
            Assert.AreEqual(SaveDecodeResult.UnsupportedVersion, SaveCodec.Decode(SaveCodec.Encode(newer), out SaveData none));
            Assert.IsNull(none);
        }

        [Test]
        public void Checksum_IsStableAndSensitive()
        {
            Assert.AreEqual(SaveCodec.Checksum("abc"), SaveCodec.Checksum("abc"));
            Assert.AreNotEqual(SaveCodec.Checksum("abc"), SaveCodec.Checksum("abd"));
            Assert.AreEqual(8, SaveCodec.Checksum("").Length);
        }

        // ---------------------------------------------------------------- slots

        [Test]
        public void Slots_NoSave_ThenWriteAndLoadMain()
        {
            var store = new MemorySaveStore();
            var slots = new SaveSlots(store);
            Assert.AreEqual(SaveLoadOutcome.NoSave, slots.Load(ValidateProfile, out SaveData none));
            Assert.IsNull(none);

            Assert.AreEqual(SaveWriteResult.Ok, slots.Write(SampleSave(200)));
            Assert.IsTrue(store.Slots.ContainsKey(SaveSlots.MainSlot));
            Assert.IsFalse(store.Slots.ContainsKey(SaveSlots.BackupSlot), "no backup before a second save");

            var reopened = new SaveSlots(store);
            Assert.AreEqual(SaveLoadOutcome.LoadedMain, reopened.Load(ValidateProfile, out SaveData data));
            Assert.AreEqual(200, data.profile.coins);
            Assert.AreEqual(1, reopened.WriteCount);
        }

        [Test]
        public void Slots_SecondWrite_KeepsPreviousAsBackup()
        {
            var store = new MemorySaveStore();
            var slots = new SaveSlots(store);
            slots.Write(SampleSave(100));
            slots.Write(SampleSave(150));
            Assert.AreEqual(SaveDecodeResult.Ok, SaveCodec.Decode(store.Slots[SaveSlots.BackupSlot], out SaveData backup));
            Assert.AreEqual(100, backup.profile.coins);
            Assert.AreEqual(SaveDecodeResult.Ok, SaveCodec.Decode(store.Slots[SaveSlots.MainSlot], out SaveData main));
            Assert.AreEqual(150, main.profile.coins);
            Assert.AreEqual(2, main.saveCount);
        }

        [Test]
        public void Slots_DamagedMain_LoadsBackup()
        {
            var store = new MemorySaveStore();
            var slots = new SaveSlots(store);
            slots.Write(SampleSave(100));
            slots.Write(SampleSave(150));
            store.Slots[SaveSlots.MainSlot] = store.Slots[SaveSlots.MainSlot].Substring(0, 40); // interrupted write

            var reopened = new SaveSlots(store);
            Assert.AreEqual(SaveLoadOutcome.LoadedBackup, reopened.Load(ValidateProfile, out SaveData data));
            Assert.AreEqual(100, data.profile.coins);
            Assert.IsNotNull(reopened.LastError);
        }

        [Test]
        public void Slots_InvalidContent_IsRejectedByValidator()
        {
            var store = new MemorySaveStore();
            var slots = new SaveSlots(store);
            SaveData bad = SampleSave();
            bad.profile.inventory[0] = new SlotData { itemId = "item_that_does_not_exist", quantity = 1 };
            slots.Write(bad);

            var reopened = new SaveSlots(store);
            Assert.AreEqual(SaveLoadOutcome.Unreadable, reopened.Load(ValidateProfile, out SaveData data));
            Assert.IsNull(data);
            StringAssert.Contains("unknown item", reopened.LastError);
            Assert.IsTrue(store.Slots.ContainsKey(SaveSlots.CorruptSlot), "damaged save kept for diagnosis");
        }

        [Test]
        public void Slots_StorageFailure_IsReported_AndLastGoodKept()
        {
            var store = new MemorySaveStore();
            var slots = new SaveSlots(store);
            slots.Write(SampleSave(100));
            store.FailWith = SaveWriteResult.StorageUnavailable;
            Assert.AreEqual(SaveWriteResult.StorageUnavailable, slots.Write(SampleSave(500)));
            store.FailWith = SaveWriteResult.Ok;

            Assert.AreEqual(SaveLoadOutcome.LoadedMain, new SaveSlots(store).Load(ValidateProfile, out SaveData data));
            Assert.AreEqual(100, data.profile.coins, "failed write changed nothing");
        }

        [Test]
        public void Slots_DeleteAll_StartsOver()
        {
            var store = new MemorySaveStore();
            var slots = new SaveSlots(store);
            slots.Write(SampleSave());
            slots.Write(SampleSave());
            slots.DeleteAll();
            Assert.AreEqual(0, store.Slots.Count);
            Assert.AreEqual(SaveLoadOutcome.NoSave, new SaveSlots(store).Load(ValidateProfile, out _));
        }

        // ---------------------------------------------------------------- combined restore

        [Test]
        public void FullSave_RestoresProfileClockFarmHouseAndQuest()
        {
            var crop = CropDefinition.CreateRuntime("tropical_fruit", _items.Seed, _items.Fish, 1, 120f);
            var farmConfig = FarmingConfig.CreateRuntime(_items.Hoe, _items.Can, true, crop);
            var stool = FurnitureDefinition.CreateRuntime(_items.Stool, new Vector2Int(1, 1));
            var catalog = FurnitureCatalog.CreateRuntime(stool);
            var exits = new[] { new Vector2Int(3, 0), new Vector2Int(4, 0) };
            try
            {
                // Build a session.
                var profile = new PlayerProfile();
                profile.Inventory.AddItem(_items.Seed, 5);
                profile.Inventory.AddItem(_items.Stool, 1);
                profile.Wallet.Load(77);
                var clock = new GameClock(GameClockSettings.Default);
                clock.Advance(300);
                var field = new FarmField();
                field.Get(0).Load(true, crop, true, clock.ActivePlaySeconds - 30);
                var layout = new HouseLayout(new Vector2Int(8, 8), exits);
                var service = new HouseDecorService(layout, catalog, profile.Inventory);
                Assert.AreEqual(PlacementResult.Ok, service.Place(_items.Stool, new Vector2Int(1, 5), FurnitureOrientation.North, null, out _));
                var quest = new QuestProgress(_quest);
                quest.Report(QuestObjective.TalkToMerchant);
                quest.Report(QuestObjective.PlantSeed);

                var data = new SaveData
                {
                    profile = profile.ToData(), clock = clock.ToData(), farm = field.ToData(clock.ActivePlaySeconds),
                    house = layout.ToData(), quest = quest.ToData(),
                };
                Assert.AreEqual(SaveDecodeResult.Ok, SaveCodec.Decode(SaveCodec.Encode(data), out SaveData back));

                // Restore into fresh systems.
                Assert.IsTrue(PlayerProfile.TryFromData(back.profile, _items, out PlayerProfile p2, out string err), err);
                var clock2 = new GameClock(GameClockSettings.Default);
                Assert.IsTrue(clock2.TryRestore(back.clock, out err), err);
                var field2 = new FarmField();
                Assert.IsTrue(field2.TryLoad(back.farm, farmConfig, clock2.ActivePlaySeconds, out err), err);
                var layout2 = new HouseLayout(new Vector2Int(8, 8), exits);
                Assert.IsTrue(layout2.TryLoad(back.house, catalog, out err), err);
                var quest2 = new QuestProgress(_quest);
                Assert.IsTrue(quest2.TryLoad(back.quest, out err), err);

                Assert.AreEqual(77, p2.Wallet.Coins);
                Assert.AreEqual(5, p2.Inventory.GetItemCount(_items.Seed));
                Assert.AreEqual(0, p2.Inventory.GetItemCount(_items.Stool), "placed stool is in the house, not the bag");
                Assert.AreEqual(clock.ActivePlaySeconds, clock2.ActivePlaySeconds, 1e-6);
                Assert.AreEqual(clock.TotalMinutes, clock2.TotalMinutes);
                Assert.AreEqual(30, field2.Get(0).GetGrowthSeconds(clock2.ActivePlaySeconds), 1e-6, "growth continues where it stopped");
                Assert.AreEqual(1, layout2.Count);
                Assert.AreEqual(1, quest2.StepIndex);
                Assert.AreEqual(1, quest2.StepProgress);
                p2.Dispose();
                profile.Dispose();
            }
            finally
            {
                Object.DestroyImmediate(crop);
                Object.DestroyImmediate(farmConfig);
                Object.DestroyImmediate(stool);
                Object.DestroyImmediate(catalog);
            }
        }

        [Test]
        public void StarterFlag_SurvivesSave_SoKitIsNotGrantedTwice()
        {
            var kit = StarterProfile.CreateRuntime(100, new StarterProfile.StarterItem { item = _items.Seed, quantity = 3, hotbarSlot = 3 });
            try
            {
                var profile = new PlayerProfile();
                Assert.IsTrue(profile.GrantStarterKit(kit));
                PlayerProfileData data = profile.ToData();
                Assert.IsTrue(PlayerProfile.TryFromData(data, _items, out PlayerProfile loaded, out string err), err);
                Assert.IsTrue(loaded.StarterGranted);
                Assert.IsFalse(loaded.GrantStarterKit(kit));
                Assert.AreEqual(100, loaded.Wallet.Coins);
                Assert.AreEqual(3, loaded.Inventory.GetItemCount(_items.Seed));
                profile.Dispose();
                loaded.Dispose();
            }
            finally { Object.DestroyImmediate(kit); }
        }

        // ---------------------------------------------------------------- quest

        [Test]
        public void Quest_StepsCompleteOnlyInOrder()
        {
            var q = new QuestProgress(_quest);
            Assert.IsFalse(q.Report(QuestObjective.PlantSeed), "future step ignored");
            Assert.IsFalse(q.Report(QuestObjective.SellItem));
            Assert.AreEqual(0, q.StepIndex);
            Assert.IsTrue(q.Report(QuestObjective.TalkToMerchant));
            Assert.AreEqual(1, q.StepIndex);
            Assert.IsFalse(q.Report(QuestObjective.TalkToMerchant), "past step ignored");
            Assert.IsTrue(q.Report(QuestObjective.PlantSeed));
            Assert.AreEqual(1, q.StepIndex, "step needs 2");
            Assert.AreEqual(1, q.StepProgress);
            Assert.IsTrue(q.Report(QuestObjective.PlantSeed));
            Assert.AreEqual(2, q.StepIndex);
            Assert.AreEqual(0, q.StepProgress);
            Assert.IsFalse(q.Report(QuestObjective.None));
            Assert.IsFalse(q.Report(QuestObjective.SellItem, 0));
        }

        [Test]
        public void Quest_CompletesOnce_AndRewardIsPaidOnce()
        {
            var q = new QuestProgress(_quest);
            int completed = 0, paid = 0;
            q.Completed += () => completed++;
            Assert.IsFalse(q.TryClaimReward(a => { paid += a; return true; }), "not complete yet");
            q.Report(QuestObjective.TalkToMerchant);
            q.Report(QuestObjective.PlantSeed, 5); // capped at the step's requirement
            q.Report(QuestObjective.SellItem);
            Assert.IsTrue(q.IsComplete);
            Assert.AreEqual(1, completed);
            Assert.IsFalse(q.Report(QuestObjective.SellItem), "nothing after completion");
            Assert.AreEqual(1, completed);

            Assert.IsTrue(q.TryClaimReward(a => { paid += a; return true; }));
            Assert.IsFalse(q.TryClaimReward(a => { paid += a; return true; }));
            Assert.AreEqual(50, paid);

            // Reload: claimed flag survives, so the reward cannot be paid again.
            var reloaded = new QuestProgress(_quest);
            Assert.IsTrue(reloaded.TryLoad(q.ToData(), out string err), err);
            Assert.IsTrue(reloaded.RewardClaimed);
            Assert.IsFalse(reloaded.TryClaimReward(a => { paid += a; return true; }));
            Assert.AreEqual(50, paid);
        }

        [Test]
        public void Quest_FailedPayment_CanBeRetried()
        {
            var q = new QuestProgress(_quest);
            q.Report(QuestObjective.TalkToMerchant);
            q.Report(QuestObjective.PlantSeed, 2);
            q.Report(QuestObjective.SellItem);
            Assert.IsFalse(q.TryClaimReward(_ => false), "wallet full");
            Assert.IsFalse(q.RewardClaimed);
            Assert.IsTrue(q.TryClaimReward(_ => true));
            Assert.IsTrue(q.RewardClaimed);
        }

        [Test]
        public void Quest_RejectsInvalidSaveData()
        {
            var q = new QuestProgress(_quest);
            q.Report(QuestObjective.TalkToMerchant);
            string err;
            Assert.IsFalse(q.TryLoad(null, out err));
            Assert.IsFalse(q.TryLoad(new QuestStateData { questId = "other" }, out err));
            Assert.IsFalse(q.TryLoad(new QuestStateData { questId = "tutorial_test", version = 99 }, out err));
            Assert.IsFalse(q.TryLoad(new QuestStateData { questId = "tutorial_test", stepIndex = 4 }, out err));
            Assert.IsFalse(q.TryLoad(new QuestStateData { questId = "tutorial_test", stepIndex = -1 }, out err));
            Assert.IsFalse(q.TryLoad(new QuestStateData { questId = "tutorial_test", stepIndex = 1, stepProgress = 2 }, out err), "progress >= required");
            Assert.IsFalse(q.TryLoad(new QuestStateData { questId = "tutorial_test", stepIndex = 1, rewardClaimed = true }, out err), "reward before completion");
            Assert.IsFalse(q.TryLoad(new QuestStateData { questId = "tutorial_test", stepIndex = 3, stepProgress = 1 }, out err));
            Assert.AreEqual(1, q.StepIndex, "rejected loads change nothing");
            Assert.IsTrue(q.TryLoad(new QuestStateData { questId = "tutorial_test", stepIndex = 3, rewardClaimed = true }, out err), err);
            Assert.IsTrue(q.IsComplete);
        }

        [Test]
        public void QuestDefinition_ValidateFindsProblems()
        {
            var problems = new List<string>();
            _quest.Validate(problems);
            Assert.IsEmpty(problems);
            var bad = QuestDefinition.CreateRuntime("", "Bad", 0, new QuestDefinition.Step { objective = QuestObjective.None, count = 1, text = "" });
            try
            {
                bad.Validate(problems);
                Assert.AreEqual(3, problems.Count);
            }
            finally { Object.DestroyImmediate(bad); }
        }
    }
}
