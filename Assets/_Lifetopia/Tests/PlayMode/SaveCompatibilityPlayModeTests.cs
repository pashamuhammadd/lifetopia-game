using System.Collections;
using System.IO;
using Lifetopia.SaveSystem;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Lifetopia.Tests.PlayMode
{
    /// <summary>
    /// Backward compatibility with saves written by the released M3.7 build. The fixture is a real save
    /// envelope captured from the M3.7 production build (M3-07-20261203-2232) in an isolated Playwright
    /// browser on a local test origin (Tools/E2E/save-compat-1-capture.js): new game, hotbar slot 3 selected.
    /// It contains game state only (no personal data).
    /// </summary>
    public sealed class SaveCompatibilityPlayModeTests : VillageSessionFixture
    {
        private const string FixturePath = "Assets/_Lifetopia/Tests/PlayMode/Fixtures/m37-browser-save-main.txt";

        [Test]
        public void M37BrowserSave_DecodesWithValidChecksum()
        {
            string payload = File.ReadAllText(FixturePath);
            Assert.AreEqual(SaveDecodeResult.Ok, SaveCodec.Decode(payload, out SaveData data));
            Assert.AreEqual(100, data.profile.coins);
            Assert.AreEqual(2, data.profile.selectedHotbarSlot);
            Assert.AreEqual(3, data.house.placements.Count);
        }

        [UnityTest]
        public IEnumerator M37BrowserSave_LoadsIntoTheCurrentGame_AndIsRewrittenReadable()
        {
            WriteSlot(SaveSlots.MainSlot, File.ReadAllText(FixturePath));
            yield return LoadVillage();
            Assert.AreEqual(SaveLoadOutcome.LoadedMain, Save.LoadOutcome, "M3.7 save accepted without recovery");
            Assert.AreEqual(100, Profile.Wallet.Coins);
            Assert.AreEqual(2, Profile.Hotbar.SelectedIndex);
            Assert.AreEqual(3, Profile.Inventory.GetItemCount(Item("seed_tropical")));
            Assert.AreEqual(3, Housing.Layout.Count, "starter furniture restored, not granted again");
            Assert.AreEqual(0, Quest.Progress.StepIndex);

            Save.SaveNow();
            Assert.AreEqual(SaveDecodeResult.Ok, SaveCodec.Decode(ReadSlot(SaveSlots.MainSlot), out SaveData rewritten));
            Assert.AreEqual(2, rewritten.profile.selectedHotbarSlot);
            Assert.AreEqual(SaveDecodeResult.Ok, SaveCodec.Decode(ReadSlot(SaveSlots.BackupSlot), out _), "the M3.7 save becomes the backup");
        }
    }
}
