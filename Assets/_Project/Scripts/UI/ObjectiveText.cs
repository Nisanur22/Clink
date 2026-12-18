// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Nisanur (wording), Özge (level flow).
// The one-line "what do I do now?" hint on the HUD. Pure function so it can be unit tested.
// AI-assisted: Claude (Anthropic), 2026-12-19: rooms 4 and 5, the number of cells comes from the level.
namespace Clink.UI
{
    public static class ObjectiveText
    {
        /// <param name="room">Room of the last checkpoint (1-5).</param>
        /// <param name="cellsTotal">Cells carried + cells already in the exit panel.</param>
        /// <param name="cellsInserted">Cells in the exit panel.</param>
        /// <param name="scraps">Scrap pieces carried.</param>
        /// <param name="closetOpen">The closet (or the Room 5 vault) door of the current room is open.</param>
        /// <param name="needed">Cells the exit panel needs (3 in the short test level, 5 in the full lab).</param>
        public static string For(int room, int cellsTotal, int cellsInserted, int scraps, bool closetOpen, int needed = 3)
        {
            if (cellsInserted >= needed) return "The exit is open – walk through it!";
            if (cellsTotal >= needed) return "You have all " + needed + " cells. Insert them at the exit panel next to the exit door (E).";

            switch (room)
            {
                case 1:
                    if (cellsTotal >= 1) return "Cell secured. Go north through the doorway to the next room.";
                    if (scraps == 0) return "Get the power cell behind the lockers. Pick up scrap metal first (E).";
                    return "Throw scrap (Left Mouse) far from you – the robot goes to the noise. Sneak with Shift.";
                case 2:
                    if (cellsTotal >= 2) return "Go north through the doorway to the archive hall.";
                    if (closetOpen) return "The closet is open – grab the cell before the robot walks off the plate!";
                    if (scraps == 0) return "The cell is in the locked closet. Find scrap metal (E) to lure the robot.";
                    return "Only the heavy robot opens the closet: throw scrap onto the glowing plate.";
                case 3:
                    if (cellsTotal >= 3) return "Go north through the doorway to the server hall.";
                    if (closetOpen) return "The west closet is open – grab the cell!";
                    if (scraps == 0) return "This cell is in the west closet. Find scrap metal (E).";
                    return "Lure the robot onto the plate in the east aisle with a thrown scrap.";
                case 4:
                    if (cellsTotal >= 4) return "Go north through the doorway to reactor control.";
                    if (scraps == 0) return "The cell is at the back of the server hall. Metal grates clang, even when you sneak.";
                    return "Cross the grates far from the robots, or throw scrap to pull them away first.";
                default:
                    if (closetOpen) return "The vault is open – grab the last cell before it shuts!";
                    return "The last cell is in the vault (west). The lever (east) opens it, but the robots will hear it.";
            }
        }
    }
}
