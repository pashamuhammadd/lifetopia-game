using UnityEngine;
using UnityEngine.UI;

namespace Lifetopia.UI
{
    /// <summary>
    /// Marks an Image in a tracked prefab or scene with a skin role. When a skin is registered (local
    /// artwork), the Image gets that frame (and the Selectable its Sprite Swap states); optional placeholder
    /// graphics (inner fill, rings, text that the icon replaces) are hidden. Without a skin nothing changes.
    /// Runs after <see cref="LocalArtBindings"/> (-200) and before <see cref="RoundedImage"/> (0).
    /// </summary>
    [DefaultExecutionOrder(-150)]
    [RequireComponent(typeof(Image))]
    public sealed class UiSkinPart : MonoBehaviour
    {
        [SerializeField] private UiFrame frame;
        [SerializeField] private UiIcon icon;
        [Tooltip("Selectable whose transition becomes Sprite Swap on this Image (pressed/disabled states).")]
        [SerializeField] private Selectable states;
        [Tooltip("Placeholder graphics turned off when the skin applies (e.g. inner fill of a wooden button).")]
        [SerializeField] private Graphic[] hideWhenSkinned = new Graphic[0];
        [Tooltip("Objects activated when the skin applies (e.g. an icon child).")]
        [SerializeField] private GameObject[] showWhenSkinned = new GameObject[0];
        [Tooltip("Objects deactivated when the skin applies (e.g. a text label an icon replaces).")]
        [SerializeField] private GameObject[] hideObjectsWhenSkinned = new GameObject[0];
        [Tooltip("Texts/graphics recoloured when the skin applies (e.g. light text that moves onto a light panel).")]
        [SerializeField] private Graphic[] recolorWhenSkinned = new Graphic[0];
        [SerializeField] private Color recolorTo = new Color(0.396f, 0.267f, 0.180f, 1f); // Ink #65442E

        public UiFrame Frame => frame;
        public UiIcon Icon => icon;
        public bool Applied { get; private set; }

        private void Awake() => Apply();

        public void Apply()
        {
            if (Applied) return;
            var image = GetComponent<Image>();
            bool ok = frame != UiFrame.None ? UiSkins.ApplyFrame(image, frame) : UiSkins.ApplyIcon(image, icon);
            if (!ok) return;
            Applied = true;
            image.enabled = true; // optional decorations start disabled so the public build never shows them blank
            if (frame != UiFrame.None && states != null) UiSkins.ApplyStates(states, image, frame);
            foreach (Graphic g in hideWhenSkinned)
            {
                if (g == null) continue;
                // Keep raycasting placeholders as invisible hit targets so the clickable area never shrinks.
                if (g.raycastTarget) g.color = Color.clear;
                else g.enabled = false;
            }
            foreach (Graphic g in recolorWhenSkinned) if (g != null) g.color = recolorTo;
            foreach (GameObject go in showWhenSkinned) if (go != null) go.SetActive(true);
            foreach (GameObject go in hideObjectsWhenSkinned) if (go != null) go.SetActive(false);
        }

#if UNITY_EDITOR
        /// <summary>Editor setup only.</summary>
        public void EditorConfigure(UiFrame newFrame, UiIcon newIcon, Selectable newStates, Graphic[] hide, GameObject[] show, GameObject[] hideObjects,
            Graphic[] recolor = null)
        {
            recolorWhenSkinned = recolor ?? new Graphic[0];
            frame = newFrame;
            icon = newIcon;
            states = newStates;
            hideWhenSkinned = hide ?? new Graphic[0];
            showWhenSkinned = show ?? new GameObject[0];
            hideObjectsWhenSkinned = hideObjects ?? new GameObject[0];
        }
#endif
    }
}
