using System.Collections.Generic;
using System.Linq;
using Lifetopia.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Lifetopia.Tests
{
    /// <summary>M3.8-A final polish: TextMeshPro fonts and the optional UI skin with its public fallback.</summary>
    public class UiSkinAndFontTests
    {
        private static readonly string[] UiPrefabs =
        {
            "Assets/_Lifetopia/Prefabs/UI/InventoryHUD.prefab",
            "Assets/_Lifetopia/Prefabs/UI/MarketPanel.prefab",
            "Assets/_Lifetopia/Prefabs/UI/FishingPanel.prefab",
            "Assets/_Lifetopia/Prefabs/UI/TimeHUD.prefab",
        };

        [TearDown]
        public void TearDown()
        {
            if (UiSkins.Current != null) UiSkins.Unregister(UiSkins.Current);
        }

        [Test]
        public void Fonts_LoadAsStaticAtlases()
        {
            foreach (TMP_FontAsset font in new[] { UiFonts.Body, UiFonts.Heading })
            {
                Assert.IsNotNull(font, "font asset in Resources/LifetopiaFonts");
                Assert.AreEqual(AtlasPopulationMode.Static, font.atlasPopulationMode, font.name + " is static (no runtime font file)");
                Assert.IsNotNull(font.atlasTexture, font.name + " has a baked atlas");
                Assert.IsTrue(font.fallbackFontAssetTable == null || font.fallbackFontAssetTable.Count == 0, font.name + " has no fallback");
            }
        }

        [Test]
        public void Fonts_CoverPrintableAsciiAndUiPunctuation()
        {
            var needed = new List<char>();
            for (char c = ' '; c <= '~'; c++) needed.Add(c);
            needed.AddRange("·×–—…’“”•°");
            foreach (TMP_FontAsset font in new[] { UiFonts.Body, UiFonts.Heading })
            {
                string missing = new string(needed.Where(c => !font.HasCharacter(c)).ToArray());
                Assert.AreEqual("", missing, font.name + " is missing glyphs");
            }
        }

        [Test]
        public void UiPrefabs_UseTextMeshProWithLifetopiaFonts_AndNoLegacyText()
        {
            foreach (string path in UiPrefabs)
            {
                GameObject root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(root, path);
                Assert.IsEmpty(root.GetComponentsInChildren<Text>(true), path + " still has legacy Text");
                foreach (TMP_Text t in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    Assert.IsTrue(t.font == UiFonts.Body || t.font == UiFonts.Heading, $"{path}: {t.name} uses {t.font?.name}");
                    string missing = new string((t.text ?? "").Where(c => !char.IsWhiteSpace(c) && !t.font.HasCharacter(c)).ToArray());
                    Assert.AreEqual("", missing, $"{path}: {t.name} text has glyphs the font lacks");
                }
            }
        }

        [Test]
        public void ShortLabels_AreNeverHiddenByTruncate()
        {
            // TMP Truncate drops a whole line when the line height does not fit the rect; legacy Text still drew
            // it. Hotbar numbers, stack counts and key letters must stay visible.
            var shortNames = new HashSet<string> { "Key", "Count", "IconLabel", "Amount" };
            foreach (string path in UiPrefabs)
            {
                GameObject root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                foreach (TMP_Text t in root.GetComponentsInChildren<TMP_Text>(true))
                    if (shortNames.Contains(t.name))
                        Assert.AreNotEqual(TextOverflowModes.Truncate, t.overflowMode, $"{path}: {t.name}");
            }
        }

        [Test]
        public void WithoutSkin_ViewsKeepTheirPlaceholderLook()
        {
            Assert.IsNull(UiSkins.Current);
            var go = new GameObject("SkinTest", typeof(RectTransform), typeof(Image));
            try
            {
                var img = go.GetComponent<Image>();
                img.color = Color.red;
                Assert.IsFalse(UiSkins.ApplyFrame(img, UiFrame.PanelMain));
                Assert.IsFalse(UiSkins.ApplyIcon(img, UiIcon.Menu));
                Assert.IsNull(img.sprite);
                Assert.AreEqual(Color.red, img.color);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void WithSkin_FramesAreSlicedAndButtonsUseSpriteSwap()
        {
            var tex = new Texture2D(32, 32);
            Sprite normal = Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(8, 8, 8, 8));
            Sprite pressed = Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f));
            var skin = ScriptableObject.CreateInstance<UiSkin>();
            var go = new GameObject("SkinTest", typeof(RectTransform), typeof(Image), typeof(Button));
            try
            {
                skin.EditorSet(new[] { new UiSkin.Frame { role = UiFrame.ButtonLeaf, normal = normal, pressed = pressed, pixelsPerUnitMultiplier = 1.3f } },
                    new UiSkin.Icon[0], new Sprite[7]);
                bool changed = false;
                System.Action onChanged = () => changed = true;
                UiSkins.Changed += onChanged;
                UiSkins.Register(skin);
                UiSkins.Changed -= onChanged;
                Assert.IsTrue(changed, "registering raises Changed");

                var img = go.GetComponent<Image>();
                img.color = new Color(1f, 0f, 0f, 0.5f);
                Assert.IsTrue(UiSkins.ApplyFrame(img, UiFrame.ButtonLeaf));
                Assert.AreSame(normal, img.sprite);
                Assert.AreEqual(Image.Type.Sliced, img.type);
                Assert.AreEqual(1.3f, img.pixelsPerUnitMultiplier, 1e-4f);
                Assert.AreEqual(new Color(1f, 1f, 1f, 0.5f), img.color, "white tint, alpha kept");
                Assert.IsFalse(UiSkins.ApplyFrame(img, UiFrame.PanelMain), "missing role keeps the placeholder");

                var button = go.GetComponent<Button>();
                UiSkins.ApplyStates(button, img, UiFrame.ButtonLeaf);
                Assert.AreEqual(Selectable.Transition.SpriteSwap, button.transition);
                Assert.AreSame(pressed, button.spriteState.pressedSprite);
            }
            finally
            {
                UiSkins.Unregister(skin);
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(skin);
                Object.DestroyImmediate(tex);
            }
        }

        [Test]
        public void UiText_StylesHeadingAndBodyWithReadableMinimum()
        {
            var go = new GameObject("TextTest", typeof(RectTransform));
            try
            {
                TextMeshProUGUI body = UiText.Create(go.transform, "Body", "Hello", 22, FontStyles.Normal, TextAlignmentOptions.Left, Color.black);
                TextMeshProUGUI head = UiText.Create(go.transform, "Head", "Title", 30, FontStyles.Bold, TextAlignmentOptions.Center, Color.black, heading: true);
                Assert.AreSame(UiFonts.Body, body.font);
                Assert.AreSame(UiFonts.Heading, head.font);
                Assert.AreEqual(FontStyles.Normal, head.fontStyle, "Fredoka SemiBold is not faux-bolded");
                Assert.IsFalse(body.richText);
                Assert.GreaterOrEqual(body.fontSizeMin, UiText.MinAutoSize);
                Assert.AreEqual(TextAlignmentOptions.Left, UiText.Align(TextAnchor.MiddleLeft));
                Assert.AreEqual(TextAlignmentOptions.Top, UiText.Align(TextAnchor.UpperCenter));
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
