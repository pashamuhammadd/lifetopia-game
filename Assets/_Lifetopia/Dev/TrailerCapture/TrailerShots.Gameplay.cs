using System;
using System.Collections;
using System.Collections.Generic;
using Lifetopia.Economy;
using Lifetopia.Farming;
using Lifetopia.Fishing;
using Lifetopia.Housing;
using Lifetopia.Interaction;
using Lifetopia.Items;
using Lifetopia.Npc;
using Lifetopia.Quests;
using Lifetopia.UI;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Lifetopia.Dev.TrailerCapture
{
    /// <summary>DEVELOPMENT ONLY. The 15 trailer shots. Every action goes through the game's real systems.</summary>
    public static partial class TrailerShots
    {
        static partial void CreateShotPartial(string id, TrailerDriver d, ref IEnumerator result)
        {
            switch (id)
            {
                case "01": result = VillageOverview(d); break;
                case "02": result = CharacterExploration(d); break;
                case "03": result = FarmingHoe(d); break;
                case "04": result = FarmingPlanting(d); break;
                case "05": result = FarmingWatering(d); break;
                case "06": result = FarmingHarvest(d); break;
                case "07": result = FishingCasting(d); break;
                case "08": result = FishingMinigame(d); break;
                case "09": result = MarketTrading(d); break;
                case "10": result = NpcInteraction(d); break;
                case "11": result = QuestCompletion(d); break;
                case "12": result = HouseInterior(d); break;
                case "13": result = FurnitureDecoration(d); break;
                case "14": result = BeachExploration(d); break;
                case "15": result = DayNightCycle(d); break;
            }
        }

        private static IEnumerator H(float s) => TrailerDriver.Hold(s);

        // ------------------------------------------------------------------ 01 / 02 / 14 / 15: exploration, no HUD

        private static IEnumerator VillageOverview(TrailerDriver d)
        {
            d.SetTime(9, 0);
            yield return H(0.5f);
            Vector2 a = d.ClampCamera(new Vector2(-6f, 6f));
            Vector2 b = d.ClampCamera(new Vector2(6f, 6f));
            Vector2 c = d.ClampCamera(new Vector2(0f, -10f));
            yield return d.Pan(a, a, 0.05f);
            yield return H(0.3f);
            d.BeginClip("01_Village_Overview.mp4", false);
            yield return H(2f);
            yield return d.Pan(a, b, 8f);
            yield return d.Pan(b, c, 8f);
            yield return H(2.2f);
            d.EndClip(null, "cinematic camera glide over the village (HUD hidden)");
        }

        private static IEnumerator CharacterExploration(TrailerDriver d)
        {
            d.SetTime(10, 0);
            d.BuildOutdoorNav();
            yield return H(0.5f);
            d.BeginClip("02_Character_Exploration.mp4", false);
            yield return H(2f);
            foreach (Vector2 p in new[] { new Vector2(0f, 4.5f), new Vector2(6f, 0.8f), new Vector2(6f, -5.2f), new Vector2(-6f, -5.4f), new Vector2(-6f, -0.6f), new Vector2(-1.5f, -1.8f) })
                yield return d.WalkTo(FreeNear(d.Nav, p), 0.85f);
            yield return d.Face(Vector2.down);
            yield return H(2f);
            d.EndClip(null, "free walk through village paths, HUD hidden");
        }

        private static IEnumerator BeachExploration(TrailerDriver d)
        {
            d.SetTime(15, 0);
            d.BuildOutdoorNav();
            d.Teleport(FreeNear(d.Nav, new Vector2(-13f, -6.9f)));
            yield return H(0.5f);
            d.BeginClip("14_Beach_Exploration.mp4", false);
            yield return H(2.5f);
            yield return d.WalkTo(FreeNear(d.Nav, new Vector2(-4.8f, -6.6f)), 0.7f);
            yield return d.WalkTo(FreeNear(d.Nav, new Vector2(0f, -7.2f)), 0.7f);
            yield return d.WalkTo(FreeNear(d.Nav, new Vector2(8.6f, -6.7f)), 0.7f);
            IInteractable shell = NearestInteractable(d, new Vector2(8.6f, -7.45f), "Gather");
            if (shell != null)
            {
                yield return d.Face(Vector2.down);
                yield return d.InteractWith(shell, 2f);
                yield return H(1f);
            }
            yield return d.WalkTo(FreeNear(d.Nav, new Vector2(13f, -6.8f)), 0.7f);
            yield return d.Face(Vector2.down);
            yield return H(3f);
            d.EndClip(null, "walk along the beach past Kai, rocks, shells and the dock; picks up a seashell; HUD hidden");
        }

        private static IEnumerator DayNightCycle(TrailerDriver d)
        {
            d.SetTime(16, 30);
            yield return H(0.5f);
            double m0 = d.Clock.Runner.Clock.TotalMinutes + d.Clock.Runner.Clock.ExactMinuteOfDay % 1.0;
            yield return H(1f);
            double rate = Math.Max(0.01, d.Clock.Runner.Clock.TotalMinutes + d.Clock.Runner.Clock.ExactMinuteOfDay % 1.0 - m0); // game minutes per second at speed 1
            d.SetTime(16, 30);
            d.Clock.Runner.Speed = Math.Min(1000.0, (390.0 / 17.0) / rate); // 16:30 -> ~23:00 in 17 s
            TrailerSession.Log($"day-night: base {rate:F2} game-min/s, speed {d.Clock.Runner.Speed:F1}");
            Vector2 a = d.ClampCamera(new Vector2(-4f, 3f));
            Vector2 b = d.ClampCamera(new Vector2(4f, -3f));
            yield return d.Pan(a, a, 0.05f);
            d.BeginClip("15_Day_Night_Cycle.mp4", false);
            yield return H(1.5f);
            yield return d.Pan(a, b, 17f);
            d.Clock.Runner.Speed = 1.0;
            yield return H(2f);
            d.EndClip(null, $"time-lapse 16:30 -> {d.Clock.Clock.Hour:00}:{d.Clock.Clock.Minute:00} with the real day/night palette (clock speed-up is a capture-only setting), HUD hidden");
        }

        // ------------------------------------------------------------------ farming

        private static readonly int[] FarmPlots = { 3, 4, 5 }; // bottom row, approached from below (facing up)

        private static FarmPlotView PlotView(int index)
        {
            foreach (var v in Object.FindObjectsByType<FarmPlotView>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (v.Index == index) return v;
            throw new InvalidOperationException("plot view " + index);
        }

        private static Vector2 PlotStand(TrailerDriver d, int index)
        {
            Vector3 p = d.Farm.PlotPosition(index) ?? Vector3.zero;
            return new Vector2(p.x, p.y - 0.75f);
        }

        private static IEnumerator FarmAt(TrailerDriver d, int index, string tool)
        {
            yield return d.WalkTo(FreeNear(d.Nav, PlotStand(d, index)), 0.7f);
            yield return d.Face(Vector2.up);
            if (tool != null) { d.Equip(tool); yield return H(0.35f); }
            yield return d.InteractWith(PlotView(index), 2f);
            yield return H(0.3f);
            yield return d.WaitUntil(() => !d.Gate.IsBlocked, 4f, "farm action");
            yield return H(1.6f);
        }

        private static void Prepare(TrailerDriver d, int upTo)
        {
            // Off-camera state for the later farming shots, through the same FarmFieldHost.Act the plots use.
            string[] seeds = { "seed_tomato", "seed_tropical", "seed_watermelon" };
            d.Give("seed_tomato", 2);
            d.Give("seed_watermelon", 2);
            for (int i = 0; i < FarmPlots.Length; i++)
            {
                int plot = FarmPlots[i];
                if (upTo >= 1) { d.Equip("tool_hoe"); Expect(d.Farm.Act(plot), "till"); }
                if (upTo >= 2) { d.Equip(seeds[i]); Expect(d.Farm.Act(plot), "plant"); }
                if (upTo >= 3) { d.Equip("tool_watering_can"); Expect(d.Farm.Act(plot), "water"); }
            }
            if (upTo >= 4) d.Farm.DebugAdvanceGrowth(250); // all three crops ready (capture-only shortcut for growth time)
            d.Equip("tool_hoe");
        }

        private static void Expect(FarmResult r, string what)
        {
            if (r != FarmResult.Success) throw new InvalidOperationException("prepare " + what + ": " + r);
        }

        private static IEnumerator FarmShot(TrailerDriver d, string file, int prepared, string tool, string[] perPlotTools, string notes)
        {
            d.SetTime(9, 30);
            d.BuildOutdoorNav();
            Prepare(d, prepared);
            d.Teleport(FreeNear(d.Nav, new Vector2(-6.5f, -3.6f)));
            yield return H(0.6f);
            d.BeginClip(file, true);
            yield return H(2.5f);
            for (int i = 0; i < FarmPlots.Length; i++)
                yield return FarmAt(d, FarmPlots[i], perPlotTools != null ? perPlotTools[i] : (i == 0 ? tool : null));
            yield return H(3f);
            d.EndClip(null, notes);
        }

        private static IEnumerator FarmingHoe(TrailerDriver d) =>
            FarmShot(d, "03_Farming_Hoe.mp4", 0, "tool_hoe", null, "tills three plots with the hoe (real input, action animation, SFX)");

        private static IEnumerator FarmingPlanting(TrailerDriver d) =>
            FarmShot(d, "04_Farming_Planting.mp4", 1, null, new[] { "seed_tomato", "seed_tropical", "seed_watermelon" },
                "plants Tomato, Tropical Fruit and Watermelon seeds on tilled plots (tilled off-camera)");

        private static IEnumerator FarmingWatering(TrailerDriver d) =>
            FarmShot(d, "05_Farming_Watering.mp4", 2, "tool_watering_can", null, "waters three planted plots (planted off-camera)");

        private static IEnumerator FarmingHarvest(TrailerDriver d) =>
            FarmShot(d, "06_Farming_Harvest.mp4", 4, null, null,
                "harvests ripe Tomato, Tropical Fruit and Watermelon (growth time skipped off-camera with the existing dev tool)");

        // ------------------------------------------------------------------ fishing

        private static Vector2 DockStand = new Vector2(0f, -11.0f);

        private static IEnumerator FishingCasting(TrailerDriver d)
        {
            d.SetTime(8, 30);
            d.BuildOutdoorNav();
            d.Equip("tool_fishing_rod");
            d.Teleport(FreeNear(d.Nav, new Vector2(0f, -4.2f)));
            yield return H(0.6f);
            d.BeginClip("07_Fishing_Casting.mp4", true);
            yield return H(2f);
            yield return d.WalkTo(FreeNear(d.Nav, DockStand), 0.7f);
            yield return d.Face(Vector2.down);
            yield return H(0.4f);
            FishingSpot spot = Object.FindFirstObjectByType<FishingSpot>();
            yield return d.InteractWith(spot, 2f);
            yield return d.WaitUntil(() => d.Fishing.IsFishing, 2f, "fishing start");
            yield return H(9.5f);
            d.EndClip(null, "walks onto the dock and casts the line; waiting bobber");
            d.Fishing.Cancel();
        }

        private static IEnumerator FishingMinigame(TrailerDriver d)
        {
            d.SetTime(8, 30);
            d.BuildOutdoorNav();
            d.Equip("tool_fishing_rod");
            d.Teleport(FreeNear(d.Nav, DockStand));
            yield return d.Face(Vector2.down);
            yield return H(0.6f);
            d.BeginClip("08_Fishing_Minigame.mp4", true);
            yield return H(2f);
            FishingSpot spot = Object.FindFirstObjectByType<FishingSpot>();
            yield return d.InteractWith(spot, 2f);
            yield return d.WaitUntil(() => d.Fishing.Session != null && d.Fishing.Session.State == FishingState.Timing, 16f, "bite");
            yield return H(0.7f);
            yield return d.WaitUntil(() => d.Fishing.Session.InZone(d.Fishing.Session.Marker), 6f, "marker in zone");
            d.Fishing.Press();
            TrailerSession.Log("fishing result: " + d.Fishing.Session.State + " / " + d.Fishing.LastStatus);
            yield return H(3f);
            d.Fishing.Cancel();
            d.Fishing.Cancel();
            yield return d.WaitUntil(() => !d.Fishing.IsFishing, 3f, "fishing closed");
            yield return H(2f);
            d.EndClip(null, "cast, bite, timing minigame (press in the zone) and the catch: " + d.Fishing.LastStatus);
        }

        // ------------------------------------------------------------------ market

        private static void SelectItem(MarketPanelUI market, string id)
        {
            for (int i = 0; i < 60; i++)
            {
                if (market.SelectedItem != null && market.SelectedItem.ItemId == id) return;
                market.Select(i);
            }
            if (market.SelectedItem == null || market.SelectedItem.ItemId != id) throw new InvalidOperationException("market has no " + id);
        }

        private static IEnumerator Trade(MarketPanelUI market, string id, int extra)
        {
            SelectItem(market, id);
            yield return H(0.9f);
            for (int i = 0; i < extra; i++) { market.ChangeQuantity(1); yield return H(0.35f); }
            yield return H(0.5f);
            market.Submit();
            yield return H(1.4f);
        }

        private static IEnumerator MarketTrading(TrailerDriver d)
        {
            d.SetTime(11, 0);
            d.BuildOutdoorNav();
            d.Give("crop_tropical_fruit", 4);
            d.Give("fish_clownfish", 2);
            MerchantNpc rio = Object.FindFirstObjectByType<MerchantNpc>();
            d.Teleport(FreeNear(d.Nav, new Vector2(5.5f, -0.6f)));
            yield return H(0.6f);
            d.BeginClip("09_Market_Trading.mp4", true);
            yield return H(2f);
            yield return d.WalkTo(FreeNear(d.Nav, rio.InteractionPoint + new Vector2(0f, -0.85f)), 0.75f);
            yield return d.Face(Vector2.up);
            yield return d.InteractWith(rio, 2f);
            yield return d.WaitUntil(() => d.Market.IsOpen, 2f, "market open");
            yield return H(1.5f);
            d.Market.SetMode(TradeMode.Sell);
            yield return H(1f);
            yield return Trade(d.Market, "crop_tropical_fruit", 2);
            yield return Trade(d.Market, "fish_clownfish", 1);
            d.Market.SetMode(TradeMode.Buy);
            yield return H(1f);
            yield return Trade(d.Market, "seed_tomato", 2);
            yield return Trade(d.Market, "furniture_monstera", 0);
            d.Market.Close();
            yield return H(2f);
            d.EndClip(null, "talks to Rio, sells fruit and fish, buys seeds and a Monstera (coins update)");
        }

        // ------------------------------------------------------------------ NPC

        private static IEnumerator NpcInteraction(TrailerDriver d)
        {
            d.SetTime(10, 30);
            d.BuildOutdoorNav();
            TalkingNpc maya = null;
            foreach (var n in Object.FindObjectsByType<TalkingNpc>(FindObjectsSortMode.None)) if (n.name.Contains("Maya")) maya = n;
            if (maya == null) throw new InvalidOperationException("Maya not found");
            d.Teleport(FreeNear(d.Nav, new Vector2(0.5f, -3.6f)));
            yield return H(0.6f);
            d.BeginClip("10_NPC_Interaction.mp4", true);
            yield return H(2f);
            yield return d.WalkTo(FreeNear(d.Nav, maya.InteractionPoint + new Vector2(0f, -0.85f)), 0.75f);
            yield return d.Face(Vector2.up);
            yield return d.InteractWith(maya, 2f);
            yield return d.WaitUntil(() => d.Dialogue.IsOpen, 2f, "dialogue");
            for (int i = 0; i < 8 && d.Dialogue.IsOpen; i++)
            {
                yield return H(2.6f);
                yield return d.Press();
                yield return H(0.1f);
            }
            yield return H(3.5f);
            d.EndClip(null, "talks to Maya: dialogue with portrait, advanced line by line");
        }

        // ------------------------------------------------------------------ housing

        private static IEnumerator EnterHomeOffCamera(TrailerDriver d)
        {
            if (!d.Home.RequestEnter()) throw new InvalidOperationException("cannot enter home");
            yield return d.WaitUntil(() => d.Home.IsInside && !d.Home.IsTransitioning, 12f, "enter home");
            yield return H(0.8f);
        }

        private static DecoratingController Decor() =>
            Object.FindFirstObjectByType<DecoratingController>(FindObjectsInactive.Include) ?? throw new InvalidOperationException("no DecoratingController");

        private static HousingHud Hud() => Object.FindFirstObjectByType<HousingHud>(FindObjectsInactive.Include);

        private static readonly Vector2Int[] PreferredCells =
        {
            new Vector2Int(5, 5), new Vector2Int(2, 5), new Vector2Int(6, 3), new Vector2Int(1, 3), new Vector2Int(5, 2), new Vector2Int(2, 2),
            new Vector2Int(6, 6), new Vector2Int(1, 6), new Vector2Int(3, 4), new Vector2Int(4, 6),
        };

        private static IEnumerator PlaceFurniture(TrailerDriver d, DecoratingController decor, string itemId, Vector2Int prefer)
        {
            ItemDefinition item = d.Item(itemId);
            decor.OnItem(item);
            yield return H(0.8f);
            DecorateSession s = decor.Session;
            if (!s.HasGhost) throw new InvalidOperationException("no ghost for " + itemId);
            var candidates = new List<Vector2Int> { prefer };
            candidates.AddRange(PreferredCells);
            for (int y = s.Layout.Size.y - 1; y >= 0; y--) for (int x = 0; x < s.Layout.Size.x; x++) candidates.Add(new Vector2Int(x, y));
            Vector2Int target = s.GhostCell;
            Vector2Int start = s.GhostCell;
            foreach (Vector2Int c in candidates)
            {
                if (!s.Layout.InBounds(c)) continue;
                s.SetGhostTarget(c);
                if (s.CanConfirm) { target = c; break; }
            }
            s.SetGhostTarget(start);
            yield return H(0.3f);
            Vector2Int cur = start;
            while (cur != target)
            {
                cur += new Vector2Int(Math.Sign(target.x - cur.x), Math.Sign(target.y - cur.y));
                decor.TapCell(cur);
                yield return H(0.22f);
            }
            yield return H(0.5f);
            decor.Submit();
            yield return H(1.4f);
        }

        private static IEnumerator OpenDecorate(DecoratingController decor)
        {
            HousingHud hud = Hud();
            if (hud != null && hud.DecorateButton != null) hud.DecorateButton.onClick.Invoke();
            else decor.Open();
            yield return H(0.3f);
            if (!decor.IsOpen) throw new InvalidOperationException("decorating did not open");
            yield return H(1.8f);
        }

        private static IEnumerator CloseDecorate(DecoratingController decor)
        {
            HousingHud hud = Hud();
            if (hud != null && hud.DoneButton != null && hud.DoneButton.gameObject.activeInHierarchy) hud.DoneButton.onClick.Invoke();
            if (decor.IsOpen) decor.Close();
            yield return H(0.3f);
        }

        private static IEnumerator QuestCompletion(TrailerDriver d)
        {
            d.SetTime(13, 0);
            yield return EnterHomeOffCamera(d);
            bool ok = d.Tutorial.TryRestoreState(new QuestStateData { questId = "tutorial_island_starter", stepIndex = 7, stepProgress = 0, rewardClaimed = false }, out string error);
            if (!ok) throw new InvalidOperationException("quest state: " + error);
            d.Give("furniture_monstera", 1);
            int coins = d.Profile.Wallet.Coins;
            yield return H(0.6f);
            d.BeginClip("11_Quest_Completion.mp4", true);
            yield return H(3f);
            DecoratingController decor = Decor();
            yield return OpenDecorate(decor);
            yield return PlaceFurniture(d, decor, "furniture_monstera", new Vector2Int(6, 5));
            yield return CloseDecorate(decor);
            yield return H(6.5f);
            d.EndClip(null, $"final Island Starter step (place furniture) completes the quest: coins {coins} -> {d.Profile.Wallet.Coins} (quest set to its last step off-camera)");
        }

        private static IEnumerator HouseInterior(TrailerDriver d)
        {
            d.SetTime(12, 0);
            d.BuildOutdoorNav();
            HomeDoor door = Object.FindFirstObjectByType<HomeDoor>();
            d.Teleport(FreeNear(d.Nav, door.InteractionPoint + new Vector2(1.2f, -3.8f)));
            yield return H(0.6f);
            d.BeginClip("12_House_Interior.mp4", true);
            yield return H(2f);
            yield return d.WalkTo(FreeNear(d.Nav, door.InteractionPoint + new Vector2(0f, -0.7f)), 0.75f);
            yield return d.Face(Vector2.up);
            yield return d.InteractWith(door, 2f);
            yield return d.WaitUntil(() => d.Home.IsInside && !d.Home.IsTransitioning, 12f, "enter home");
            yield return H(1.2f);
            Vector2 p0 = d.PlayerPos;
            d.BuildNav(new Rect(p0.x - 7f, p0.y - 2f, 14f, 12f), 0.15f);
            foreach (Vector2 off in new[] { new Vector2(1.6f, 2.2f), new Vector2(1.4f, 3.6f), new Vector2(-1.8f, 3.2f), new Vector2(-1.6f, 1.4f), new Vector2(-0.2f, 1.0f) })
                yield return d.WalkTo(FreeNear(d.Nav, p0 + off), 0.6f);
            yield return d.Face(Vector2.down);
            yield return H(2f);
            d.EndClip(null, "walks to the cottage door, enters (real transition) and walks around the furnished interior");
        }

        private static IEnumerator FurnitureDecoration(TrailerDriver d)
        {
            d.SetTime(14, 0);
            yield return EnterHomeOffCamera(d);
            d.Give("furniture_woven_rug", 1);
            d.Give("furniture_shell_lamp", 1);
            d.Give("furniture_tropical_sofa", 1);
            yield return H(0.6f);
            d.BeginClip("13_Furniture_Decoration.mp4", true);
            yield return H(2f);
            DecoratingController decor = Decor();
            yield return OpenDecorate(decor);
            yield return PlaceFurniture(d, decor, "furniture_woven_rug", new Vector2Int(3, 3));
            yield return PlaceFurniture(d, decor, "furniture_tropical_sofa", new Vector2Int(2, 5));
            yield return PlaceFurniture(d, decor, "furniture_shell_lamp", new Vector2Int(6, 6));
            yield return H(0.8f);
            yield return CloseDecorate(decor);
            yield return H(2f);
            d.EndClip(null, "Decorate mode: places Woven Rug, Tropical Sofa and Shell Lamp on the grid");
        }

        // ------------------------------------------------------------------ helpers

        private static IInteractable NearestInteractable(TrailerDriver d, Vector2 near, string typeContains)
        {
            IInteractable best = null;
            float bd = float.MaxValue;
            foreach (MonoBehaviour mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (!(mb is IInteractable it) || !mb.GetType().Name.Contains(typeContains)) continue;
                float dist = (it.InteractionPoint - near).sqrMagnitude;
                if (dist < bd) { bd = dist; best = it; }
            }
            return best;
        }
    }
}
