using System.Collections.Generic;
using Lifetopia.Core;
using Lifetopia.Farming;
using Lifetopia.Fishing;
using Lifetopia.Npc;
using Lifetopia.Player;
using Lifetopia.UI;
using Lifetopia.Vfx;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Lifetopia.Tests
{
    /// <summary>M3.8-B: action playback, clip fallback, state mapping, NPC idle, dialogue portrait, talking NPC.</summary>
    public sealed class ActionAnimationTests
    {
        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void CleanUp()
        {
            foreach (Object o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
        }

        private Sprite[] Sprites(int count)
        {
            var result = new Sprite[count];
            for (int i = 0; i < count; i++)
            {
                var tex = new Texture2D(4, 4);
                _made.Add(tex);
                result[i] = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.125f), 64f);
                _made.Add(result[i]);
            }
            return result;
        }

        private static void SetSprites(SerializedProperty array, Sprite[] sprites)
        {
            array.arraySize = sprites.Length;
            for (int i = 0; i < sprites.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
        }

        // ---------- ActionPlayback ----------

        [Test]
        public void OneShot_PlaysEachFrameOnce_ThenFinishes()
        {
            var p = new ActionPlayback();
            p.Start(5, 10f, false, 2);
            Assert.AreEqual(0, p.Frame);
            Assert.AreEqual(0.5f, p.Duration, 1e-5f);
            var seen = new List<int> { p.Frame };
            for (int i = 0; i < 10 && !p.Finished; i++) seen.Add(p.Advance(0.1001f));
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4, 4 }, seen);
            Assert.IsTrue(p.Finished);
            Assert.AreEqual(4, p.Advance(1f), "a finished clip stays on its last frame");
        }

        [Test]
        public void Contact_IsReportedExactlyOnce_EvenWhenAFrameIsSkipped()
        {
            var p = new ActionPlayback();
            p.Start(5, 10f, false, 2);
            int contacts = 0;
            p.Advance(0.05f); if (p.ContactReached) contacts++;
            p.Advance(0.3f); if (p.ContactReached) contacts++; // jumps from frame 0 to 3
            p.Advance(0.1f); if (p.ContactReached) contacts++;
            p.Advance(1f); if (p.ContactReached) contacts++;
            Assert.AreEqual(1, contacts);
        }

        [Test]
        public void Loop_NeverFinishes_AndHasNoContactWhenNoneIsSet()
        {
            var p = new ActionPlayback();
            p.Start(3, 4f, true, -1);
            bool contact = false;
            for (int i = 0; i < 40; i++) { p.Advance(0.1f); contact |= p.ContactReached; }
            Assert.IsFalse(p.Finished);
            Assert.IsFalse(contact);
            Assert.That(p.Frame, Is.InRange(0, 2));
        }

        [Test]
        public void Playback_IgnoresBadInput()
        {
            var p = new ActionPlayback();
            p.Start(0, 10f, false, 0);
            Assert.IsTrue(p.Finished, "no frames = nothing to play");
            p.Start(4, 10f, false, 9);
            Assert.AreEqual(-1, p.ContactFrame, "contact outside the clip is ignored");
            p.Advance(float.PositiveInfinity);
            p.Advance(-1f);
            p.Advance(float.NaN);
            Assert.AreEqual(0, p.Frame);
            Assert.IsFalse(p.Finished);
        }

        [Test]
        public void CastClip_StretchedToSessionCastTime_EndsWithTheCast()
        {
            float castSeconds = FishingSettings.Default.castSeconds;
            var p = new ActionPlayback();
            p.Start(4, 4 / castSeconds, false, 2);
            Assert.AreEqual(castSeconds, p.Duration, 1e-4f);
            p.Advance(castSeconds - 0.01f);
            Assert.IsFalse(p.Finished);
            p.Advance(0.02f);
            Assert.IsTrue(p.Finished);
        }

        // ---------- CharacterActionSet ----------

        private CharacterActionSet MakeSet(bool withRight)
        {
            var set = ScriptableObject.CreateInstance<CharacterActionSet>();
            _made.Add(set);
            var so = new SerializedObject(set);
            SetSprites(so.FindProperty("hoe.down"), Sprites(5));
            if (withRight) SetSprites(so.FindProperty("hoe.right"), Sprites(5));
            SetSprites(so.FindProperty("cast.down"), Sprites(4));
            so.ApplyModifiedPropertiesWithoutUndo();
            return set;
        }

        [Test]
        public void ActionSet_UsesRequestedDirection_ElseDown_ElseNothing()
        {
            CharacterActionSet set = MakeSet(withRight: true);
            Assert.AreEqual(5, set.Frames(CharacterAction.Hoe, FacingDirection.Right, out FacingDirection r).Length);
            Assert.AreEqual(FacingDirection.Right, r);
            Assert.IsNotNull(set.Frames(CharacterAction.Hoe, FacingDirection.Left, out r));
            Assert.AreEqual(FacingDirection.Down, r, "missing direction falls back to Down");
            Assert.IsNotNull(set.Frames(CharacterAction.Cast, FacingDirection.Up, out r), "fishing art is Down only");
            Assert.AreEqual(FacingDirection.Down, r);
            Assert.IsNull(set.Frames(CharacterAction.Water, FacingDirection.Down, out _), "no art = no pose");
            Assert.IsNull(set.Frames(CharacterAction.None, FacingDirection.Down, out _));
        }

        [Test]
        public void ActionSet_ClipWithAHole_IsTreatedAsMissing()
        {
            Sprite[] frames = Sprites(3);
            frames[1] = null;
            Assert.IsFalse(CharacterActionSet.IsComplete(frames));
            Assert.IsFalse(CharacterActionSet.IsComplete(null));
            Assert.IsFalse(CharacterActionSet.IsComplete(new Sprite[0]));
        }

        // ---------- Mapping ----------

        [Test]
        public void FarmActions_MapToPosesAndEffects()
        {
            Assert.AreEqual(CharacterAction.Hoe, PlayerActionAnimator.ForFarm(FarmAction.Till));
            Assert.AreEqual(CharacterAction.Plant, PlayerActionAnimator.ForFarm(FarmAction.Plant));
            Assert.AreEqual(CharacterAction.Water, PlayerActionAnimator.ForFarm(FarmAction.Water));
            Assert.AreEqual(CharacterAction.Harvest, PlayerActionAnimator.ForFarm(FarmAction.Harvest));
            Assert.AreEqual(CharacterAction.None, PlayerActionAnimator.ForFarm(FarmAction.Wait));
            Assert.AreEqual(CharacterAction.None, PlayerActionAnimator.ForFarm(FarmAction.None));
            Assert.AreEqual(VfxKind.Soil, PlayerActionAnimator.VfxForFarm(FarmAction.Till));
            Assert.AreEqual(VfxKind.Soil, PlayerActionAnimator.VfxForFarm(FarmAction.Plant));
            Assert.AreEqual(VfxKind.Water, PlayerActionAnimator.VfxForFarm(FarmAction.Water));
            Assert.AreEqual(VfxKind.Harvest, PlayerActionAnimator.VfxForFarm(FarmAction.Harvest));
        }

        [Test]
        public void FishingStates_MapToPoses_CancelAndIdleReturnToIdle()
        {
            Assert.AreEqual(CharacterAction.Cast, PlayerActionAnimator.ForFishing(FishingState.Casting));
            Assert.AreEqual(CharacterAction.FishWait, PlayerActionAnimator.ForFishing(FishingState.WaitingForBite));
            Assert.AreEqual(CharacterAction.Reel, PlayerActionAnimator.ForFishing(FishingState.Timing));
            Assert.AreEqual(CharacterAction.Catch, PlayerActionAnimator.ForFishing(FishingState.Success));
            Assert.AreEqual(CharacterAction.Fail, PlayerActionAnimator.ForFishing(FishingState.Failure));
            Assert.AreEqual(CharacterAction.None, PlayerActionAnimator.ForFishing(FishingState.Cancelled));
            Assert.AreEqual(CharacterAction.None, PlayerActionAnimator.ForFishing(FishingState.Idle));
        }

        // ---------- NPC idle ----------

        [Test]
        public void NpcIdleFrames_NeedACompleteLoopOfAtLeastTwo()
        {
            var set = ScriptableObject.CreateInstance<NpcVisualSet>();
            _made.Add(set);
            var so = new SerializedObject(set);
            SetSprites(so.FindProperty("idleDown"), Sprites(4));
            SetSprites(so.FindProperty("idleLeft"), Sprites(1));
            Sprite[] holed = Sprites(4); holed[2] = null;
            SetSprites(so.FindProperty("idleRight"), holed);
            so.ApplyModifiedPropertiesWithoutUndo();
            Assert.AreEqual(4, set.IdleFrames(FacingDirection.Down).Length);
            Assert.IsNull(set.IdleFrames(FacingDirection.Left), "one frame = static sprite");
            Assert.IsNull(set.IdleFrames(FacingDirection.Right), "a hole = static sprite");
            Assert.IsNull(set.IdleFrames(FacingDirection.Up), "empty = static sprite");
            Assert.AreEqual(4f, set.IdleFramesPerSecond);
        }

        // ---------- Dialogue portrait + talking NPC ----------

        private (DialogueUI ui, Image portrait, RectTransform body, GameplayInputGate gate) MakeDialogue()
        {
            var root = new GameObject("DialogueTest", typeof(RectTransform));
            _made.Add(root);
            var gate = root.AddComponent<GameplayInputGate>();
            var panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(root.transform, false);
            var body = new GameObject("Body", typeof(RectTransform)).GetComponent<RectTransform>();
            body.SetParent(panel.transform, false);
            body.anchorMin = Vector2.zero; body.anchorMax = Vector2.one;
            body.offsetMin = new Vector2(24f, 51f); body.offsetMax = new Vector2(-24f, -59f);
            var plate = new GameObject("Nameplate", typeof(RectTransform)).GetComponent<RectTransform>();
            plate.SetParent(panel.transform, false);
            plate.anchorMin = plate.anchorMax = new Vector2(0f, 1f);
            plate.sizeDelta = new Vector2(250f, 50f);
            plate.anchoredPosition = new Vector2(12f, -12f);
            var portrait = new GameObject("Portrait", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            portrait.transform.SetParent(panel.transform, false);
            portrait.gameObject.SetActive(false);
            var label = body.gameObject.AddComponent<TextMeshProUGUI>();
            var ui = root.AddComponent<DialogueUI>();
            var so = new SerializedObject(ui);
            so.FindProperty("panel").objectReferenceValue = panel;
            so.FindProperty("bodyLabel").objectReferenceValue = label;
            so.FindProperty("gate").objectReferenceValue = gate;
            so.FindProperty("portraitImage").objectReferenceValue = portrait;
            SerializedProperty shift = so.FindProperty("shiftWithPortrait");
            shift.arraySize = 2;
            shift.GetArrayElementAtIndex(0).objectReferenceValue = body;
            shift.GetArrayElementAtIndex(1).objectReferenceValue = plate;
            so.ApplyModifiedPropertiesWithoutUndo();
            return (ui, portrait, body, gate);
        }

        [Test]
        public void Dialogue_WithPortrait_ShiftsText_AndRestoresTheApprovedLayoutOnClose()
        {
            var (ui, portrait, body, _) = MakeDialogue();
            RectTransform plate = body.parent.Find("Nameplate") as RectTransform;
            Vector2 bodyMin = body.offsetMin, bodyMax = body.offsetMax, platePos = plate.anchoredPosition;

            ui.Open("Maya", new[] { "Hi" }, Sprites(1)[0]);
            Assert.IsTrue(ui.ShowsPortrait);
            Assert.AreEqual(bodyMin.x + 184f, body.offsetMin.x, 1e-3f, "stretched text: left edge moves");
            Assert.AreEqual(bodyMax.x, body.offsetMax.x, 1e-3f, "stretched text: right edge stays");
            Assert.AreEqual(platePos.x + 184f, plate.anchoredPosition.x, 1e-3f, "fixed-width nameplate moves");
            Assert.AreEqual(250f, plate.sizeDelta.x, 1e-3f, "nameplate keeps its size");

            ui.Close();
            Assert.IsFalse(portrait.gameObject.activeSelf);
            Assert.AreEqual(bodyMin, body.offsetMin);
            Assert.AreEqual(platePos, plate.anchoredPosition);

            ui.Open("Welcome Board", new[] { "Hello" });
            Assert.IsFalse(ui.ShowsPortrait, "signs keep the approved layout");
            Assert.AreEqual(bodyMin, body.offsetMin);
            ui.Close();
        }

        private TalkingNpc MakeNpc(DialogueUI ui, GameplayInputGate gate, out NpcView view)
        {
            var go = new GameObject("Npc_Test");
            _made.Add(go);
            go.SetActive(false);
            view = go.AddComponent<NpcView>();
            var npc = go.AddComponent<TalkingNpc>();
            var so = new SerializedObject(npc);
            so.FindProperty("dialogue").objectReferenceValue = ui;
            so.FindProperty("view").objectReferenceValue = view;
            so.FindProperty("gate").objectReferenceValue = gate;
            so.FindProperty("speakerName").stringValue = "Kai";
            SerializedProperty lines = so.FindProperty("lines");
            lines.arraySize = 2;
            lines.GetArrayElementAtIndex(0).stringValue = "The pier is a peaceful place to fish.";
            lines.GetArrayElementAtIndex(1).stringValue = "Don't worry if one gets away!";
            so.ApplyModifiedPropertiesWithoutUndo();
            return npc;
        }

        [Test]
        public void TalkingNpc_OpensItsLines_FacesThePlayer_AndRestsAfterClosing()
        {
            var (ui, _, _, gate) = MakeDialogue();
            TalkingNpc npc = MakeNpc(ui, gate, out NpcView view);
            var player = new GameObject("Player");
            _made.Add(player);
            player.transform.position = npc.transform.position + Vector3.right * 2f;

            Assert.IsTrue(npc.CanInteract);
            npc.Interact(player);
            Assert.IsTrue(ui.IsOpen);
            Assert.IsTrue(gate.IsBlocked, "dialogue blocks gameplay input");
            Assert.AreEqual(FacingDirection.Right, view.Facing);
            Assert.IsFalse(ui.ShowsPortrait, "no local art = no portrait");
            Assert.IsFalse(npc.CanInteract, "no second dialogue while one is open");

            ui.Advance();
            Assert.AreEqual(1, ui.LineIndex);
            ui.Advance();
            Assert.IsFalse(ui.IsOpen);
            Assert.IsFalse(gate.IsBlocked);
            Assert.AreEqual(FacingDirection.Down, view.Facing, "back to the resting direction");
        }

        [Test]
        public void TalkingNpc_RefusesWhileAnotherModalHoldsTheGate()
        {
            var (ui, _, _, gate) = MakeDialogue();
            TalkingNpc npc = MakeNpc(ui, gate, out _);
            var market = new GameObject("OtherModal");
            _made.Add(market);
            gate.Block(market);
            Assert.IsFalse(npc.CanInteract);
            npc.Interact(market);
            Assert.IsFalse(ui.IsOpen);
            gate.Unblock(market);
            Assert.IsTrue(npc.CanInteract);
        }
    
        // ---- M3.8-B revision: face the worked plot / the bobber ----

        [Test]
        public void DirectionToTarget_FromFourSides_LargerAxisWins_DeadZoneKeepsFacing()
        {
            Vector2 plot = new Vector2(-8f, -3f);
            // Player right of the plot looks Left, left of it looks Right, above looks Down, below looks Up.
            Assert.AreEqual(FacingDirection.Left, PlayerActionAnimator.DirectionToTarget(plot + new Vector2(0.9f, -0.3f), plot, FacingDirection.Down, 0.15f));
            Assert.AreEqual(FacingDirection.Right, PlayerActionAnimator.DirectionToTarget(plot + new Vector2(-0.9f, -0.3f), plot, FacingDirection.Down, 0.15f));
            Assert.AreEqual(FacingDirection.Down, PlayerActionAnimator.DirectionToTarget(plot + new Vector2(0.2f, 0.9f), plot, FacingDirection.Left, 0.15f));
            Assert.AreEqual(FacingDirection.Up, PlayerActionAnimator.DirectionToTarget(plot + new Vector2(-0.2f, -0.9f), plot, FacingDirection.Left, 0.15f));
            // Standing on top of the target: keep the current facing (no flicker).
            Assert.AreEqual(FacingDirection.Right, PlayerActionAnimator.DirectionToTarget(plot + new Vector2(0.05f, 0.05f), plot, FacingDirection.Right, 0.15f));
            // Dock end with the bobber to the right and slightly below: Right.
            Assert.AreEqual(FacingDirection.Right, PlayerActionAnimator.DirectionToTarget(new Vector2(0f, -10.6f), new Vector2(1.85f, -11f), FacingDirection.Down, 0.15f));
        }

        [Test]
        public void RodTips_BelongToTheDirectionOfTheFrames()
        {
            var clip = new CharacterActionSet.ActionClip
            {
                rodTips = new[] { new Vector2(0.9f, 0.7f) },
                rodTipsRight = new[] { new Vector2(1.1f, 0.8f) }
            };
            Assert.AreEqual(0.9f, clip.RodTipsFor(FacingDirection.Down)[0].x, 1e-5f);
            Assert.AreEqual(1.1f, clip.RodTipsFor(FacingDirection.Right)[0].x, 1e-5f);
            Assert.AreEqual(0, clip.RodTipsFor(FacingDirection.Left).Length);
            Assert.AreEqual(0, clip.RodTipsFor(FacingDirection.Up).Length);
        }

        [Test]
        public void PlayerFacing_Face_TurnsWithoutInput_AndRaisesOnlyOnChange()
        {
            var go = new GameObject("FacingTest");
            _made.Add(go);
            var f = go.AddComponent<PlayerFacing>();
            int changed = 0;
            f.StateChanged += () => changed++;
            f.Face(FacingDirection.Left);
            Assert.AreEqual(FacingDirection.Left, f.Facing);
            Assert.IsFalse(f.IsWalking);
            f.Face(FacingDirection.Left);
            Assert.AreEqual(1, changed);
        }
}
}
