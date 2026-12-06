using System.Collections;
using System.Collections.Generic;
using Lifetopia.Farming;
using Lifetopia.Fishing;
using Lifetopia.Player;
using Lifetopia.Vfx;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Lifetopia.Tests.PlayMode
{
    /// <summary>
    /// M3.8-B with the real village systems (public scene, generated test sprites — no local art):
    /// poses follow farm/fishing results, the contact frame only shows an effect, rewards and transactions
    /// happen exactly once, and every exit path returns the player to idle.
    /// </summary>
    public sealed class ActionAnimationPlayModeTests : VillageSessionFixture
    {
        private readonly List<Object> _made = new List<Object>();
        private SpriteCharacterView _view;
        private PlayerActionAnimator _anim;
        private VfxPlayer _vfx;
        private FishingController _fishing;

        [TearDown]
        public void DestroyTestObjects()
        {
            foreach (Object o in _made) if (o != null) Object.Destroy(o);
            _made.Clear();
        }

        private Sprite[] Sprites(int count)
        {
            var result = new Sprite[count];
            for (int i = 0; i < count; i++)
            {
                var tex = new Texture2D(8, 8);
                _made.Add(tex);
                result[i] = Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.125f), 64f);
                result[i].name = "test_" + count + "_" + i;
                _made.Add(result[i]);
            }
            return result;
        }

        private PlayerFacing _facing;

        private IEnumerator SetUpVillageWithPoses(bool sideFishing = false)
        {
            yield return LoadVillage();
            _fishing = Find<FishingController>();
#if UNITY_EDITOR
            var set = ScriptableObject.CreateInstance<CharacterActionSet>();
            _made.Add(set);
            var so = new UnityEditor.SerializedObject(set);
            void Fill(string clip, int frames, bool fourDirs)
            {
                foreach (string dir in fourDirs ? new[] { "down", "left", "right", "up" } : new[] { "down" })
                {
                    var arr = so.FindProperty(clip + "." + dir);
                    Sprite[] s = Sprites(frames);
                    arr.arraySize = frames;
                    for (int i = 0; i < frames; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = s[i];
                }
            }
            Fill("hoe", 5, true); Fill("plant", 4, true); Fill("water", 4, true); Fill("harvest", 4, true);
            Fill("cast", 4, false); Fill("fishWait", 3, false); Fill("reel", 4, false); Fill("fishCatch", 4, false); Fill("fail", 3, false);
            var tips = so.FindProperty("fishWait.rodTips");
            tips.arraySize = 3;
            for (int i = 0; i < 3; i++) tips.GetArrayElementAtIndex(i).vector2Value = new Vector2(0.9f, 0.7f + i * 0.01f);
            if (sideFishing)
            {
                foreach ((string clip, int n) in new[] { ("cast", 4), ("fishWait", 3), ("reel", 4), ("fishCatch", 4), ("fail", 3) })
                {
                    var arr = so.FindProperty(clip + ".right");
                    Sprite[] s = Sprites(n);
                    arr.arraySize = n;
                    for (int i = 0; i < n; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = s[i];
                }
                var rt = so.FindProperty("fishWait.rodTipsRight");
                rt.arraySize = 3;
                for (int i = 0; i < 3; i++) rt.GetArrayElementAtIndex(i).vector2Value = new Vector2(1.2f, 0.8f);
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            var vfxSet = ScriptableObject.CreateInstance<VfxSet>();
            _made.Add(vfxSet);
            var vso = new UnityEditor.SerializedObject(vfxSet);
            foreach (string k in new[] { "soil", "water", "harvest", "reward" })
            {
                var arr = vso.FindProperty(k);
                Sprite[] s = Sprites(4);
                arr.arraySize = 4;
                for (int i = 0; i < 4; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = s[i];
            }
            vso.ApplyModifiedPropertiesWithoutUndo();
#else
            Assert.Ignore("Needs the Editor to author test clips.");
            CharacterActionSet set = null; VfxSet vfxSet = null;
#endif
            var vfxGo = new GameObject("TestVfx");
            _made.Add(vfxGo);
            _vfx = vfxGo.AddComponent<VfxPlayer>();
            _vfx.SetVisuals(vfxSet);

            var go = new GameObject("TestPlayerVisual");
            _made.Add(go);
            go.SetActive(false);
            go.AddComponent<SpriteRenderer>();
            _view = go.AddComponent<SpriteCharacterView>();
            _facing = go.AddComponent<PlayerFacing>(); // no input reader: keeps its facing until told
            _anim = go.AddComponent<PlayerActionAnimator>();
            _anim.Bind(_view, _facing, set, Farm, _fishing, Quest, _vfx);
            go.SetActive(true);
            yield return null;
        }

        [UnityTest]
        public IEnumerator FarmPose_PlaysOnce_EffectAtContact_ThenIdle_WithoutRepeatingTheAction()
        {
            yield return SetUpVillageWithPoses();
            int succeeded = 0;
            Farm.ActionSucceeded += (a, i) => succeeded++;
            SelectHotbarItem("tool_hoe");

            Assert.AreEqual(FarmResult.Success, Farm.Act(0));
            Assert.AreEqual(1, succeeded);
            Assert.AreEqual(CharacterAction.Hoe, _anim.Current);
            Assert.IsTrue(_view.IsPlayingAction);
            Assert.AreEqual(0, _vfx.ActiveCount, "no effect before the contact frame");

            yield return WaitUntil(() => _vfx.ActiveCount > 0, 2f, "soil effect at the contact frame");
            yield return WaitUntil(() => !_view.IsPlayingAction, 2f, "hoe pose to end");
            Assert.AreEqual(CharacterAction.None, _anim.Current);
            Assert.IsTrue(Farm.Field.Get(0).Tilled);
            Assert.AreEqual(1, succeeded, "the animation never performs the farm action again");

            // A second press that changes nothing shows no pose.
            Assert.AreNotEqual(FarmResult.Success, Farm.Act(0));
            Assert.IsFalse(_view.IsPlayingAction);

            // Planting: one seed used, one pose; the contact frame takes nothing more.
            int seeds = Profile.Inventory.GetItemCount(Item("seed_tropical"));
            SelectHotbarItem("seed_tropical");
            Assert.AreEqual(FarmResult.Success, Farm.Act(0));
            Assert.AreEqual(CharacterAction.Plant, _anim.Current);
            yield return WaitUntil(() => !_view.IsPlayingAction, 2f, "plant pose to end");
            Assert.AreEqual(seeds - 1, Profile.Inventory.GetItemCount(Item("seed_tropical")));
            yield return WaitUntil(() => _vfx.ActiveCount == 0, 2f, "effects to finish");
        }

        [UnityTest]
        public IEnumerator Fishing_CatchPaysOnce_PosesFollowStates_AndIdleWhenClosed()
        {
            yield return SetUpVillageWithPoses();
            SelectHotbarItem("tool_fishing_rod");
            int fish = Profile.Inventory.GetItemCount(Item("fish_reef"));
            var spot = Find<FishingSpot>();

            Assert.AreEqual(FishingStartResult.Ok, _fishing.TryBegin(spot));
            Assert.AreEqual(CharacterAction.Cast, _anim.Current);
            yield return null;
            _fishing.DebugTick(_fishing.Settings.castSeconds + 0.01f);
            Assert.AreEqual(FishingState.WaitingForBite, _fishing.Session.State);
            Assert.AreEqual(CharacterAction.FishWait, _anim.Current);
            Vector2 tip = _fishing.View.CurrentRodTip();
            Assert.AreEqual(0.9f, tip.x, 1e-4f, "line starts at the rod tip of the shown frame");

            int guard = 0;
            while (_fishing.Session.State == FishingState.WaitingForBite && guard++ < 100) _fishing.DebugTick(0.1f);
            Assert.AreEqual(FishingState.Timing, _fishing.Session.State);
            Assert.AreEqual(CharacterAction.Reel, _anim.Current);
            guard = 0;
            while (!_fishing.Session.InZone(_fishing.Session.Marker) && guard++ < 400) _fishing.DebugTick(0.005f);
            _fishing.Press();
            Assert.AreEqual(FishingState.Success, _fishing.Session.State);
            Assert.AreEqual(CharacterAction.Catch, _anim.Current);
            Assert.AreEqual(fish + 1, Profile.Inventory.GetItemCount(Item("fish_reef")));

            yield return WaitUntil(() => _vfx.ActiveCount > 0, 2f, "reward sparkle at the catch contact frame");
            yield return WaitSeconds(0.45f); // catch pose done, held on its last frame
            Assert.AreEqual(CharacterAction.Catch, _anim.Current);
            Assert.AreEqual(fish + 1, Profile.Inventory.GetItemCount(Item("fish_reef")), "the pose never awards again");

            _fishing.Cancel(); // close the result
            yield return WaitUntil(() => !_fishing.IsFishing, 2f, "result to close");
            Assert.AreEqual(CharacterAction.None, _anim.Current);
            Assert.IsFalse(_view.IsPlayingAction);
            Assert.IsFalse(Gate.IsBlocked);
        }

        [UnityTest]
        public IEnumerator Fishing_CancelAndDisable_ReturnToIdle()
        {
            yield return SetUpVillageWithPoses();
            SelectHotbarItem("tool_fishing_rod");
            var spot = Find<FishingSpot>();

            Assert.AreEqual(FishingStartResult.Ok, _fishing.TryBegin(spot));
            yield return null;
            _fishing.DebugTick(_fishing.Settings.castSeconds + 0.01f);
            Assert.AreEqual(CharacterAction.FishWait, _anim.Current);
            _fishing.Cancel();
            Assert.AreEqual(CharacterAction.None, _anim.Current, "cancel = idle at once");
            Assert.IsFalse(_view.IsPlayingAction);
            Assert.IsFalse(_fishing.View.LineVisible, "no line hanging from the idle pose after cancel");
            Assert.IsFalse(_fishing.View.BobberVisible, "no bobber left behind after cancel");
            yield return WaitUntil(() => !_fishing.IsFishing, 2f, "attempt to close");

            // Scene change / New Game: the controller is disabled mid-attempt.
            Assert.AreEqual(FishingStartResult.Ok, _fishing.TryBegin(spot));
            yield return null;
            _fishing.enabled = false;
            Assert.AreEqual(CharacterAction.None, _anim.Current);
            Assert.IsFalse(_view.IsPlayingAction);
            Assert.IsFalse(Gate.IsBlocked);
            _fishing.enabled = true;

            // Disabling the player visual mid-pose stops it and unhooks the rod tip.
            SelectHotbarItem("tool_hoe");
            Assert.AreEqual(FarmResult.Success, Farm.Act(1));
            Assert.IsTrue(_view.IsPlayingAction);
            _anim.gameObject.SetActive(false);
            Assert.IsFalse(_view.IsPlayingAction);
            Assert.IsNull(_fishing.View.RodTipProvider);
        }
    
        [UnityTest]
        public IEnumerator FarmPose_FacesThePlotWorked_FromFourSides_OneTransactionEach()
        {
            yield return SetUpVillageWithPoses();
            int succeeded = 0;
            Farm.ActionSucceeded += (a, i) => succeeded++;
            SelectHotbarItem("tool_hoe");
            var sides = new[]
            {
                (offset: new Vector2(0.9f, -0.3f), expect: FacingDirection.Left),
                (offset: new Vector2(-0.9f, -0.3f), expect: FacingDirection.Right),
                (offset: new Vector2(0.1f, 0.9f), expect: FacingDirection.Down),
                (offset: new Vector2(-0.1f, -0.9f), expect: FacingDirection.Up)
            };
            for (int k = 0; k < sides.Length; k++)
            {
                Vector3 plot = Farm.PlotPosition(k).Value;
                _anim.transform.position = plot + (Vector3)sides[k].offset;
                _facing.Face(FacingDirection.Down); // the last facing must not decide the pose
                Assert.AreEqual(FarmResult.Success, Farm.Act(k));
                Assert.AreEqual(k + 1, succeeded, "one action = one transaction");
                Assert.AreEqual(CharacterAction.Hoe, _anim.Current);
                Assert.AreEqual(sides[k].expect, _anim.CurrentDirection, "pose faces plot " + k);
                Assert.AreEqual(sides[k].expect, _facing.Facing, "idle after the pose keeps facing the plot");
                yield return WaitUntil(() => !_view.IsPlayingAction, 2f, "pose to end");
                Assert.AreEqual(CharacterAction.None, _anim.Current);
            }
            Assert.AreEqual(sides.Length, succeeded);
        }

        [UnityTest]
        public IEnumerator Fishing_FacesTheBobber_WhenSideArtExists_ElseDown_FacingUntouched()
        {
            yield return SetUpVillageWithPoses(sideFishing: true);
            SelectHotbarItem("tool_fishing_rod");
            var spot = Find<FishingSpot>();
            _anim.transform.position = spot.BobberAnchor + new Vector3(-2f, 0.4f, 0f); // bobber to the right
            _facing.Face(FacingDirection.Up);

            Assert.AreEqual(FishingStartResult.Ok, _fishing.TryBegin(spot));
            Assert.AreEqual(CharacterAction.Cast, _anim.Current);
            Assert.AreEqual(FacingDirection.Right, _anim.CurrentDirection);
            yield return null;
            _fishing.DebugTick(_fishing.Settings.castSeconds + 0.01f);
            Assert.AreEqual(CharacterAction.FishWait, _anim.Current);
            Assert.AreEqual(FacingDirection.Right, _anim.CurrentDirection, "same side for every phase");
            Assert.AreEqual(1.2f, _fishing.View.CurrentRodTip().x, 1e-4f, "line starts at the side frame's rod tip");
            Assert.AreEqual(FacingDirection.Up, _facing.Facing, "fishing never changes the player's facing");
            _fishing.Cancel();
            yield return WaitUntil(() => !_fishing.IsFishing, 2f, "attempt to close");
            Assert.AreEqual(CharacterAction.None, _anim.Current);
        }
}
}
