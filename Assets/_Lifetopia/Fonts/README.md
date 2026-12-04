# Lifetopia UI fonts (M3.8-A)

Both families are licensed under the **SIL Open Font License 1.1** (no Reserved Font Name). The licence
text is kept next to each font (`OFL.txt`) and must ship with the font files. The fonts are not sold on
their own; embedding them in the game is allowed by the OFL.

| Use | File | Source | SHA-256 |
|---|---|---|---|
| Headings, primary buttons | `Fredoka/Fredoka-SemiBold.ttf` | Google Fonts (fonts.google.com/specimen/Fredoka), static instance | `021e30b2bb317fa3618bad84289179f93c9607220cbf9a77ff3f83d7688e43a8` |
| Body text | `NunitoSans/NunitoSans-Regular.ttf` | github.com/googlefonts/NunitoSans, `fonts/ttf` | `cfc5795f8333c94332ec2d2634056a9a7637484f89fa0f6f7d1a4efcfdfb0efa` |
| Body bold | `NunitoSans/NunitoSans-Bold.ttf` | same | `9e031fc8f55dbc6ba253dae593f434dc52e1c0a838b4b66cd226cc6ca3463ebc` |
| Body italic (hints) | `NunitoSans/NunitoSans-Italic.ttf` | same | `286224b8f8680a086515df5c963f57d673a984cf1ffe6233254e2756370754c5` |

## TextMeshPro font assets

`Resources/LifetopiaFonts/` holds the TextMeshPro SDF assets used at runtime (`UiFonts` in
`Scripts/UI/UiText.cs`):

- `NunitoSans SDF` (default font in TMP Settings; Bold and Italic linked in its font weight table)
- `NunitoSans-Bold SDF`, `NunitoSans-Italic SDF`
- `Fredoka-SemiBold SDF`

Settings: **Static** atlas, 512 x 512, sampling 40 pt, padding 5, SDFAA. Static atlases do not need the
source font at runtime and survive High code stripping in Web builds. No fallback fonts, no emoji sprite
asset.

Character set (105 glyphs, all present in every asset): printable ASCII (U+0020 to U+007E) plus
`· × – — … ’ “ ” • °`. The EditMode test `UiSkinAndFontTests` checks the coverage and that every text
in the UI prefabs can be drawn. To add characters, regenerate the atlas in
*Window > TextMeshPro > Font Asset Creator* (or add them to the static atlas), keep the mode Static and
run the tests again.
