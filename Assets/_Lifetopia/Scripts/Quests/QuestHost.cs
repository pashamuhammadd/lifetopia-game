using System;
using Lifetopia.Economy;
using Lifetopia.Farming;
using Lifetopia.Housing;
using Lifetopia.InventorySystem;
using Lifetopia.Items;
using Lifetopia.UI;
using UnityEngine;

namespace Lifetopia.Quests
{
    /// <summary>
    /// Owns the tutorial quest for this session and listens to the systems that complete its steps:
    /// Rio's market (talk = market opened, sell, buy furniture), the farm (till, plant, water, harvest) and
    /// the house (place furniture from the bag). Event-driven, no polling.
    /// On completion the one-time reward is paid into the player's existing wallet and the claimed flag is
    /// saved with the same save as the coins, so reloading can never pay it twice.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-40)]
    public sealed class QuestHost : MonoBehaviour
    {
        [SerializeField] private QuestDefinition quest;
        [SerializeField] private PlayerProfileHost profileHost;
        [SerializeField] private FarmFieldHost farm;
        [SerializeField] private MarketPanelUI market;
        [SerializeField] private HousingSessionHost housing;

        private QuestProgress _progress;
        private HouseDecorService _decor;
        private bool _subscribed;

        /// <summary>Raised once when the reward was paid (amount). UI and auto-save.</summary>
        public event Action<int> RewardPaid;

        /// <summary>Null when no quest is assigned.</summary>
        public QuestProgress Progress
        {
            get
            {
                if (_progress == null && quest != null) _progress = new QuestProgress(quest);
                return _progress;
            }
        }

        private void Awake()
        {
            if (quest == null) { Debug.LogWarning("[Lifetopia] QuestHost has no quest assigned.", this); return; }
            var problems = new System.Collections.Generic.List<string>();
            quest.Validate(problems);
            foreach (string p in problems) Debug.LogWarning("[Lifetopia] " + p, this);
        }

        private void Start()
        {
            if (Progress == null || profileHost == null) return;
            Progress.Completed += OnCompleted;
            if (farm != null) farm.ActionPerformed += OnFarmAction;
            if (market != null)
            {
                market.Opened += OnMarketOpened;
                market.Traded += OnTraded;
            }
            _decor = housing != null ? housing.Service : null;
            if (_decor != null) _decor.Placed += OnPlaced;
            _subscribed = true;
            OnCompleted(); // a save completed but unpaid (e.g. wallet was full) retries here
        }

        private void OnDestroy()
        {
            if (!_subscribed) return;
            Progress.Completed -= OnCompleted;
            if (farm != null) farm.ActionPerformed -= OnFarmAction;
            if (market != null)
            {
                market.Opened -= OnMarketOpened;
                market.Traded -= OnTraded;
            }
            if (_decor != null) _decor.Placed -= OnPlaced;
        }

        /// <summary>Snapshot for the local save; null without a quest.</summary>
        public QuestStateData CaptureState() => Progress?.ToData();

        public bool ValidateState(QuestStateData data, out string error)
        {
            if (Progress == null) { error = "No quest assigned."; return false; }
            return Progress.Validate(data, out error);
        }

        /// <summary>Save loader: restores progress (call before Start so no completion event is replayed).</summary>
        public bool TryRestoreState(QuestStateData data, out string error)
        {
            if (Progress == null) { error = "No quest assigned."; return false; }
            return Progress.TryLoad(data, out error);
        }

        /// <summary>Reports an objective from another system (also used by development tools).</summary>
        public bool Report(QuestObjective objective) => Progress != null && Progress.Report(objective);

        private void OnMarketOpened() => Report(QuestObjective.TalkToMerchant);

        private void OnTraded(TradeRecord record)
        {
            if (record.Mode == TradeMode.Sell) Report(QuestObjective.SellItem);
            else if (record.Item != null && record.Item.Category == ItemCategory.Furniture) Report(QuestObjective.BuyFurniture);
        }

        private void OnFarmAction(FarmAction action)
        {
            switch (action)
            {
                case FarmAction.Till: Report(QuestObjective.TillSoil); break;
                case FarmAction.Plant: Report(QuestObjective.PlantSeed); break;
                case FarmAction.Water: Report(QuestObjective.WaterCrop); break;
                case FarmAction.Harvest: Report(QuestObjective.HarvestCrop); break;
            }
        }

        private void OnPlaced(FurniturePlacement placement) => Report(QuestObjective.PlaceFurniture);

        private void OnCompleted()
        {
            if (Progress == null || !Progress.IsComplete || Progress.RewardClaimed || profileHost == null) return;
            int amount = Progress.Definition.RewardCoins;
            if (Progress.TryClaimReward(coins => profileHost.Profile.Wallet.Add(coins).Succeeded()))
            {
                profileHost.Notify(amount > 0 ? $"Quest complete! +{amount} coins" : "Quest complete!");
                RewardPaid?.Invoke(amount);
            }
            else
            {
                profileHost.Notify("Quest complete! Your wallet is full; the reward will be paid later.");
            }
        }
    }
}
