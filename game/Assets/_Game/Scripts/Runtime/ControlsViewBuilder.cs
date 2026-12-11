using UnityEngine.UIElements;

namespace GamePK.Runtime
{
    public static class ControlsViewBuilder
    {
        private static readonly string[,] Rows =
        {
            { "ACTION", "PLAYER 1 (KB)", "PLAYER 2 (KB)", "GAMEPAD" },
            { "Move", "A / D", "LEFT / RIGHT", "D-PAD / L-STICK" },
            { "Jump", "W", "UP", "UP" },
            { "Crouch", "S", "DOWN", "DOWN" },
            { "Light / Medium / Heavy", "J / K / L", "1 / 2 / 3", "X / Y / RB" },
            { "Special", "U", "4", "A" },
            { "Super", "I", "5", "B" },
            { "Throw", "J + K", "1 + 2", "X + Y" },
            { "Block", "Hold Back / Down-Back", "Hold Back / Down-Back", "Hold Back / Down-Back" }
        };

        private const string SpecialsLine =
            "Fireball: U   |   Rush: -> + U   |   Anti-air: v + U   |   Super: I  (P2: 4/5, Gamepad: A/B)";

        private const string DebugLine =
            "Debug keys F1-F9: F1 Hitboxes | F2 Shake | F3 Slow-mo | F4 Debug HUD | F5 Reset | F6 Versus/Training | F7 Dummy | F8 Tech | F9 Opponent";

        public static void Populate(VisualElement root)
        {
            if (root == null)
            {
                return;
            }

            VisualElement table = root.Q<VisualElement>("controls-table");
            if (table != null && table.childCount == 0)
            {
                int rowCount = Rows.GetLength(0);
                for (int r = 0; r < rowCount; r++)
                {
                    VisualElement row = new VisualElement();
                    row.pickingMode = PickingMode.Ignore;
                    row.AddToClassList("controls-row");
                    if (r == 0)
                    {
                        row.AddToClassList("controls-row--header");
                    }

                    for (int c = 0; c < 4; c++)
                    {
                        Label cell = new Label(Rows[r, c]);
                        cell.pickingMode = PickingMode.Ignore;
                        cell.AddToClassList(c == 0 ? "controls-col-action" : "controls-col-key");
                        if (r == 0)
                        {
                            cell.AddToClassList("controls-col-header");
                        }

                        row.Add(cell);
                    }

                    table.Add(row);
                }
            }

            Label specials = root.Q<Label>("controls-specials");
            if (specials != null)
            {
                specials.text = SpecialsLine;
            }

            Label debug = root.Q<Label>("controls-debug");
            if (debug != null)
            {
                debug.text = DebugLine;
            }
        }
    }
}
