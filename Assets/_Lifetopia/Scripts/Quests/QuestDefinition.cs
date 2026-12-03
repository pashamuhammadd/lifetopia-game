using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lifetopia.Quests
{
    /// <summary>Gameplay events a quest step can wait for (reported by the systems that perform them).</summary>
    public enum QuestObjective
    {
        None = 0,
        TalkToMerchant = 1,
        TillSoil = 2,
        PlantSeed = 3,
        WaterCrop = 4,
        HarvestCrop = 5,
        SellItem = 6,
        BuyFurniture = 7,
        PlaceFurniture = 8,
    }

    /// <summary>
    /// Authored quest: an ordered list of steps and a one-time coin reward (founder decision: tutorial
    /// reward 50 coins). Steps complete only in order and only from events that happen while the step is
    /// active. Definitions are immutable at runtime; progress lives in <see cref="QuestProgress"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Lifetopia/Quests/Quest Definition", fileName = "Quest")]
    public sealed class QuestDefinition : ScriptableObject
    {
        [Serializable]
        public struct Step
        {
            public QuestObjective objective;
            [Min(1)] public int count;
            [Tooltip("Shown in the quest tracker (English).")]
            public string text;
        }

        [SerializeField] private string questId = "tutorial_island_starter";
        [SerializeField] private string title = "Island Starter";
        [SerializeField] private List<Step> steps = new List<Step>();
        [Min(0)] [SerializeField] private int rewardCoins = 50;

        public string QuestId => questId;
        public string Title => title;
        public IReadOnlyList<Step> Steps => steps;
        public int StepCount => steps.Count;
        public int RewardCoins => Mathf.Max(0, rewardCoins);

        public Step GetStep(int index) => steps[index];

        public static int RequiredCount(Step step) => Mathf.Max(1, step.count);

        /// <summary>Adds problems (English) for missing IDs, empty steps or unknown objectives.</summary>
        public void Validate(List<string> problems)
        {
            if (problems == null) return;
            if (string.IsNullOrWhiteSpace(questId)) problems.Add($"Quest '{name}' has no ID.");
            if (steps.Count == 0) problems.Add($"Quest '{questId}' has no steps.");
            for (int i = 0; i < steps.Count; i++)
            {
                if (steps[i].objective == QuestObjective.None) problems.Add($"Quest '{questId}' step {i} has no objective.");
                if (string.IsNullOrWhiteSpace(steps[i].text)) problems.Add($"Quest '{questId}' step {i} has no text.");
            }
        }

        internal static QuestDefinition CreateRuntime(string id, string questTitle, int reward, params Step[] stepList)
        {
            var quest = CreateInstance<QuestDefinition>();
            quest.questId = id;
            quest.title = questTitle;
            quest.rewardCoins = reward;
            quest.steps = new List<Step>(stepList);
            return quest;
        }
    }
}
