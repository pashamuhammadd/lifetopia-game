using Lifetopia.Core;
using Lifetopia.Interaction;
using Lifetopia.UI;
using UnityEngine;

namespace Lifetopia.Npc
{
    /// <summary>
    /// A villager who talks (M3.8-B: Maya, Kai). Interact (E / touch) nearby turns the NPC toward the player and
    /// opens the shared dialogue box with the NPC's portrait (when local art is assigned). The dialogue blocks
    /// gameplay through the input gate; closing it returns the NPC to its resting direction.
    /// Talking gives no items, coins or quest progress and opens no other panel.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TalkingNpc : MonoBehaviour, IInteractable
    {
        [SerializeField] private DialogueUI dialogue;
        [SerializeField] private NpcView view;
        [Tooltip("Optional: refuses to talk while another modal (market, bag, fishing) holds the gate.")]
        [SerializeField] private GameplayInputGate gate;
        [SerializeField] private string speakerName = "Villager";
        [SerializeField] private string promptText = "Talk";
        [SerializeField, TextArea(2, 4)] private string[] lines = { "Hello!" };
        [Tooltip("Where the prompt distance is measured from (defaults to this transform).")]
        [SerializeField] private Transform interactionPoint;

        private bool _talking;

        public string PromptText => promptText;
        public string SpeakerName => speakerName;
        public string[] Lines => lines;
        public bool IsTalking => _talking;

        public bool CanInteract => dialogue != null && !dialogue.IsOpen && lines != null && lines.Length > 0
            && (gate == null || !gate.IsBlocked);

        public Vector2 InteractionPoint => (interactionPoint != null ? interactionPoint : transform).position;

        public void Interact(GameObject interactor)
        {
            if (!CanInteract) return;
            if (view != null && interactor != null) view.FaceTowards(interactor.transform.position);
            Sprite portrait = view != null && view.UsesArt ? view.Visuals.Portrait : null;
            dialogue.Open(speakerName, lines, portrait);
            if (!dialogue.IsOpen) { if (view != null) view.ResetFacing(); return; }
            _talking = true;
            dialogue.Closed += OnClosed;
        }

        private void OnClosed()
        {
            dialogue.Closed -= OnClosed;
            _talking = false;
            if (view != null) view.ResetFacing();
        }

        private void OnDestroy()
        {
            if (_talking && dialogue != null) dialogue.Closed -= OnClosed;
        }
    }
}
