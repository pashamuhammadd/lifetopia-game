using System;
using System.Collections;
using System.Collections.Generic;
using Lifetopia.Core;
using Lifetopia.Farming;
using Lifetopia.Housing;
using Lifetopia.InventorySystem;
using Lifetopia.Items;
using Lifetopia.Quests;
using Lifetopia.SaveSystem;
using Lifetopia.TimeSystem;
using Lifetopia.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Lifetopia.Tests.PlayMode
{
    /// <summary>
    /// Base for Play Mode tests that run the public village scene (FirstPlayable: same systems as the local
    /// scene, placeholder art only), so these tests also run from a clean clone of the public repository.
    /// Saves go through the real <see cref="PlayerPrefsSaveStore"/> ("lifetopia.save.*"). In the Editor these
    /// are the Editor's own PlayerPrefs, never a browser save; any keys that existed before the tests are
    /// backed up and put back afterwards.
    /// </summary>
    public abstract class VillageSessionFixture
    {
        protected const string VillageScenePath = "Assets/_Lifetopia/Scenes/FirstPlayable.unity";
        protected const string Prefix = "lifetopia.save.";
        protected static readonly string[] Slots = { SaveSlots.MainSlot, SaveSlots.BackupSlot, SaveSlots.CorruptSlot };

        private readonly Dictionary<string, string> _savedKeys = new Dictionary<string, string>();

        protected SaveGameHost Save { get; private set; }
        protected PlayerProfileHost ProfileHost { get; private set; }
        protected PlayerProfile Profile => ProfileHost.Profile;
        protected GameClockHost Clock { get; private set; }
        protected FarmFieldHost Farm { get; private set; }
        protected HousingSessionHost Housing { get; private set; }
        protected QuestHost Quest { get; private set; }
        protected GameplayInputGate Gate { get; private set; }

        [OneTimeSetUp]
        public void BackUpEditorSaves()
        {
            _savedKeys.Clear();
            foreach (string slot in Slots)
                if (PlayerPrefs.HasKey(Prefix + slot)) _savedKeys[slot] = PlayerPrefs.GetString(Prefix + slot);
        }

        [OneTimeTearDown]
        public void RestoreEditorSaves()
        {
            DeleteAllSaves();
            foreach (var kv in _savedKeys) PlayerPrefs.SetString(Prefix + kv.Key, kv.Value);
            PlayerPrefs.Save();
        }

        [SetUp]
        public void StartFromNoSave() => DeleteAllSaves();

        [TearDown]
        public void CleanUp()
        {
            // The scene's SaveGameHost would write again on OnApplicationQuit when Play Mode ends,
            // after this cleanup; remove it first so no test save is left in the Editor PlayerPrefs.
            foreach (SaveGameHost host in Object.FindObjectsByType<SaveGameHost>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Object.DestroyImmediate(host);
            DeleteAllSaves();
        }

        protected static void DeleteAllSaves()
        {
            foreach (string slot in Slots) PlayerPrefs.DeleteKey(Prefix + slot);
            PlayerPrefs.Save();
        }

        protected static string ReadSlot(string slot) =>
            PlayerPrefs.HasKey(Prefix + slot) ? PlayerPrefs.GetString(Prefix + slot) : null;

        protected static void WriteSlot(string slot, string payload)
        {
            PlayerPrefs.SetString(Prefix + slot, payload);
            PlayerPrefs.Save();
        }

        /// <summary>Loads (or reloads) the village scene and waits until the first auto-save frame ran.</summary>
        protected IEnumerator LoadVillage()
        {
#if UNITY_EDITOR
            AsyncOperation op = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                VillageScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
#else
            yield return SceneManager.LoadSceneAsync(VillageScenePath, LoadSceneMode.Single);
#endif
            yield return null; // Start
            yield return null; // first Update (initial save of a new game)
            yield return null;
            BindHosts();
        }

        protected void BindHosts()
        {
            Save = Find<SaveGameHost>();
            ProfileHost = Find<PlayerProfileHost>();
            Clock = Find<GameClockHost>();
            Farm = Find<FarmFieldHost>();
            Housing = Find<HousingSessionHost>();
            Quest = Find<QuestHost>();
            Gate = Find<GameplayInputGate>();
        }

        protected static T Find<T>() where T : Object
        {
            T found = Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
            Assert.IsNotNull(found, typeof(T).Name + " not found in the village scene");
            return found;
        }

        protected ItemDefinition Item(string id)
        {
            Assert.IsTrue(ProfileHost.Catalog.TryGet(id, out ItemDefinition item), "Unknown item " + id);
            return item;
        }

        protected static IEnumerator WaitUntil(Func<bool> condition, float timeoutSeconds, string what)
        {
            float end = Time.realtimeSinceStartup + timeoutSeconds;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > end) Assert.Fail("Timed out waiting for " + what);
                yield return null;
            }
        }

        protected static IEnumerator WaitSeconds(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        /// <summary>Selects the hotbar slot that holds <paramref name="id"/>.</summary>
        protected void SelectHotbarItem(string id)
        {
            int index = Profile.Hotbar.IndexOf(Item(id));
            Assert.GreaterOrEqual(index, 0, id + " is not on the hotbar");
            Assert.IsTrue(Profile.Hotbar.Select(index) || Profile.Hotbar.SelectedIndex == index);
        }

        /// <summary>Finds a free floor cell for one piece of furniture from the bag.</summary>
        protected Vector2Int FindFreeCell(ItemDefinition item)
        {
            HouseLayout layout = Housing.Layout;
            for (int y = layout.Size.y - 1; y >= 0; y--)
                for (int x = 0; x < layout.Size.x; x++)
                {
                    var cell = new Vector2Int(x, y);
                    if (Housing.Service.CheckPlace(item, cell, FurnitureOrientation.North) == PlacementResult.Ok) return cell;
                }
            Assert.Fail("No free cell for " + item.ItemId);
            return default;
        }
    }
}
