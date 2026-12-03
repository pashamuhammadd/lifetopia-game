using System;

namespace Lifetopia.Quests
{
    /// <summary>Versioned save data of one quest (JsonUtility-compatible).</summary>
    [Serializable]
    public sealed class QuestStateData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public string questId = "";
        /// <summary>Index of the active step; equals the step count once all steps are done.</summary>
        public int stepIndex;
        /// <summary>Progress inside the active step.</summary>
        public int stepProgress;
        /// <summary>True once the one-time reward was paid. Saved together with the coins it added.</summary>
        public bool rewardClaimed;
    }

    /// <summary>
    /// Runtime progress of one quest (pure C#). Events count only for the active step, in order;
    /// earlier or later objectives are ignored. The reward is claimed at most once
    /// (<see cref="TryClaimReward"/>), and the claimed flag is persisted with the save.
    /// </summary>
    public sealed class QuestProgress
    {
        public QuestDefinition Definition { get; }
        public int StepIndex { get; private set; }
        public int StepProgress { get; private set; }
        public bool RewardClaimed { get; private set; }

        public bool IsComplete => StepIndex >= Definition.StepCount;
        public bool HasActiveStep => !IsComplete;
        public QuestDefinition.Step ActiveStep => Definition.GetStep(StepIndex);
        public int ActiveStepRequired => HasActiveStep ? QuestDefinition.RequiredCount(ActiveStep) : 0;

        /// <summary>Raised after any change (progress, step, completion, reward, load).</summary>
        public event Action Changed;
        /// <summary>Raised once when the last step completes.</summary>
        public event Action Completed;

        public QuestProgress(QuestDefinition definition)
        {
            Definition = definition != null ? definition : throw new ArgumentNullException(nameof(definition));
        }

        /// <summary>Reports <paramref name="amount"/> occurrences of <paramref name="objective"/>. Returns true if it counted.</summary>
        public bool Report(QuestObjective objective, int amount = 1)
        {
            if (!HasActiveStep || objective == QuestObjective.None || amount <= 0) return false;
            QuestDefinition.Step step = ActiveStep;
            if (step.objective != objective) return false;

            StepProgress = Math.Min(StepProgress + amount, QuestDefinition.RequiredCount(step));
            bool finished = false;
            if (StepProgress >= QuestDefinition.RequiredCount(step))
            {
                StepIndex++;
                StepProgress = 0;
                finished = IsComplete;
            }
            Changed?.Invoke();
            if (finished) Completed?.Invoke();
            return true;
        }

        /// <summary>
        /// Pays the reward through <paramref name="pay"/> exactly once, only after completion. If paying
        /// fails (e.g. wallet full) nothing is marked and it can be retried later.
        /// </summary>
        public bool TryClaimReward(Func<int, bool> pay)
        {
            if (!IsComplete || RewardClaimed || pay == null) return false;
            int amount = Definition.RewardCoins;
            if (amount > 0 && !pay(amount)) return false;
            RewardClaimed = true;
            Changed?.Invoke();
            return true;
        }

        public QuestStateData ToData() => new QuestStateData
        {
            questId = Definition.QuestId,
            stepIndex = StepIndex,
            stepProgress = StepProgress,
            rewardClaimed = RewardClaimed,
        };

        /// <summary>Checks saved data against this quest without changing anything.</summary>
        public bool Validate(QuestStateData data, out string error)
        {
            error = null;
            if (data == null) error = "Missing quest data.";
            else if (data.version != QuestStateData.CurrentVersion) error = $"Unsupported quest version {data.version}.";
            else if (data.questId != Definition.QuestId) error = $"Unknown quest '{data.questId}'.";
            else if (data.stepIndex < 0 || data.stepIndex > Definition.StepCount) error = "Invalid quest step.";
            else if (data.stepIndex == Definition.StepCount && data.stepProgress != 0) error = "Progress after completion.";
            else if (data.stepIndex < Definition.StepCount &&
                     (data.stepProgress < 0 || data.stepProgress >= QuestDefinition.RequiredCount(Definition.GetStep(data.stepIndex))))
                error = "Invalid step progress.";
            else if (data.rewardClaimed && data.stepIndex < Definition.StepCount) error = "Reward claimed before completion.";
            return error == null;
        }

        /// <summary>Replaces the progress with saved data (all-or-nothing).</summary>
        public bool TryLoad(QuestStateData data, out string error)
        {
            if (!Validate(data, out error)) return false;
            StepIndex = data.stepIndex;
            StepProgress = data.stepProgress;
            RewardClaimed = data.rewardClaimed;
            Changed?.Invoke();
            return true;
        }
    }
}
