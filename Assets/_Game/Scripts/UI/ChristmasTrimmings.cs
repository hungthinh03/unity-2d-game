using NordicPlatformer.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NordicPlatformer.UI
{
    internal static class ChristmasTrimmings
    {
        private enum Ornament
        {
            Snow, Wreath, Santa, Snowman, Tree, Lights, Stocking, Cookie, Candy, Card, Gift, Holly
        }

        // Tight bounds in the 1448 x 1086 painting, measured from its top left.
        private static readonly Rect[] Frames =
        {
            new Rect(10,108,342,134), new Rect(380,14,324,336),
            new Rect(742,10,336,332), new Rect(1110,8,329,338),
            new Rect(28,365,304,344), new Rect(366,465,354,144),
            new Rect(768,367,278,350), new Rect(1111,368,313,334),
            new Rect(22,755,316,304), new Rect(382,731,322,326),
            new Rect(744,748,315,312), new Rect(1088,752,343,304)
        };

        public static void Apply(Scene scene, Texture2D atlas)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var menu in root.GetComponentsInChildren<MainMenuUI>(true))
                    Decorate(menu.transform, atlas);
                foreach (var map in root.GetComponentsInChildren<WorldMapUI>(true))
                    Decorate(map.transform, atlas);
                foreach (var hud in root.GetComponentsInChildren<HUDController>(true))
                    Decorate(hud.transform, atlas);
                foreach (var board in root.GetComponentsInChildren<LeaderboardView>(true))
                    if (board.GetComponentInParent<WorldMapUI>() == null && board.GetComponentInParent<HUDController>() == null)
                        Decorate(board.transform, atlas);
            }
        }

        // Rankings and key bindings are instantiated after sceneLoaded.
        public static void DecoratePanel(Transform panel)
        {
            var io = AdafruitIOManager.Instance;
            if (io != null && io.TryGetComponent<ThemeManager>(out var manager) && manager.Current != null)
                Decorate(panel, manager.Current.uiTrimmings);
        }

        private static void Decorate(Transform root, Texture2D atlas)
        {
            if (atlas == null)
            {
                foreach (var item in root.GetComponentsInChildren<RawImage>(true))
                    if (item.name.StartsWith("Noel_", System.StringComparison.Ordinal))
                        item.gameObject.SetActive(false);
                return;
            }

            foreach (var target in root.GetComponentsInChildren<RectTransform>(true))
            {
                void Add(Ornament ornament, float x, float y, float width, float tilt = 0)
                {
                    Place(target, atlas, ornament, new Vector2(x,y), width, tilt);
                }

                switch (target.name)
                {
                    case "SelectLevel":
                        Add(Ornament.Santa, .055f, .67f, 65, 9);
                        Add(Ornament.Snow, .84f, .99f, 93);
                        break;
                    case "ARGame":
                        Add(Ornament.Lights, .17f, .89f, 104);
                        Add(Ornament.Wreath, .94f, .59f, 54, -9);
                        break;
                    case "Quit":
                        Add(Ornament.Snowman, .054f, .53f, 57);
                        Add(Ornament.Holly, .945f, .21f, 45);
                        break;
                    case "VolumeButton":
                        Add(Ornament.Snow, .46f, .93f, 55);
                        break;
                    case "BackToMenu":
                        Add(Ornament.Stocking, .83f, .84f, 38, -12);
                        break;
                    case "LeaderboardBadge":
                        Add(Ornament.Gift, .10f, .89f, 32, 10);
                        break;
                    case "Journal":
                        Add(Ornament.Wreath, .91f, .87f, 32, -9);
                        break;
                    case "Settings":
                    case "PauseButton":
                    case "Btn_Settings":
                        Add(Ornament.Holly, .835f, .20f, 29);
                        break;
                    case "StageDetails":
                        Add(Ornament.Lights, .50f, .952f, 148);
                        Add(Ornament.Tree, .888f, .116f, 78);
                        Add(Ornament.Stocking, .146f, .888f, 48, -12);
                        break;
                    case "Runestone":
                        Add(Ornament.Snow, .50f, .92f, 62);
                        break;
                    case "EnterStage":
                        Add(Ornament.Candy, .047f, .54f, 42, 9);
                        break;
                    case "Envelope":
                        Add(Ornament.Holly, .13f, .19f, 29);
                        break;
                    case "HeaderIcon":
                        Add(Ornament.Card, .09f, .15f, 32, 12);
                        break;
                    case "Claim":
                        Add(Ornament.Gift, .06f, .63f, 42);
                        break;
                    case "Podium123":
                        Add(Ornament.Holly, .84f, .21f, 42);
                        break;
                    case "Card" when target.GetComponentInParent<ControlSettingsPanel>(true) != null:
                    case "Card" when target.GetComponentInParent<LeaderboardView>(true) != null:
                        Add(Ornament.Lights, .74f, .994f, 124);
                        break;
                    case "CoinIcon":
                        Add(Ornament.Holly, .18f, .18f, 27, 12);
                        break;
                    case "Heart_1":
                        Add(Ornament.Candy, .08f, .78f, 26, 12);
                        break;
                    case "Btn_Restart":
                    case "Btn_Replay":
                        Add(Ornament.Cookie, .88f, .15f, 39, -14);
                        break;
                    case "Btn_MenuBars":
                    case "Btn_Leaderboard":
                    case "Btn_Next":
                        Add(Ornament.Snow, .5f, .93f, 68);
                        break;
                    case "Banner" when target.parent.name == "Tablet":
                        Add(Ornament.Gift, .05f, .60f, 62, 8);
                        Add(Ornament.Holly, .95f, .66f, 55);
                        break;
                    case "Banner" when target.parent.name != "Card":
                        Add(Ornament.Lights, .5f, .925f, 144);
                        Add(Ornament.Candy, .13f, .84f, 51, 8);
                        break;
                    case "Dialog" when target.parent.name == "DialogOverlay":
                        // The title starts 41 units below the top edge of the shared map dialog.
                        Add(Ornament.Lights, .5f, 1f, 116);
                        Add(Ornament.Candy, .075f, .975f, 37, 8);
                        break;
                }
            }
        }

        private static void Place(RectTransform parent, Texture2D atlas, Ornament ornament,
            Vector2 anchor, float width, float tilt)
        {
            string name = "Noel_" + ornament;
            var existing = parent.Find(name);
            if (existing != null)
            {
                existing.gameObject.SetActive(true);
                return;
            }

            var item = new GameObject(name, typeof(RectTransform), typeof(RawImage), typeof(LayoutElement));
            item.layer = parent.gameObject.layer;
            item.GetComponent<LayoutElement>().ignoreLayout = true;
            var image = item.GetComponent<RawImage>();
            image.texture = atlas;
            image.raycastTarget = false;
            var frame = Frames[(int)ornament];
            image.uvRect = new Rect(frame.x / atlas.width, 1 - frame.yMax / atlas.height,
                frame.width / atlas.width, frame.height / atlas.height);
            var rect = image.rectTransform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(width, width * frame.height / frame.width);
            rect.localRotation = Quaternion.Euler(0, 0, tilt);
        }
    }
}
