// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Nisanur (wording), Özge (level flow).
// The one-line "what do I do now?" hint on the HUD. Pure function so it can be unit tested.
namespace Clink.UI
{
    public static class ObjectiveText
    {
        /// <param name="room">Room of the last checkpoint (1-3).</param>
        /// <param name="cellsTotal">Cells carried + cells already in the exit panel.</param>
        /// <param name="cellsInserted">Cells in the exit panel.</param>
        /// <param name="scraps">Scrap pieces carried.</param>
        /// <param name="closetOpen">The closet door of the current room is open.</param>
        public static string For(int room, int cellsTotal, int cellsInserted, int scraps, bool closetOpen)
        {
            if (cellsInserted >= 3) return "The exit is open – walk through it!";
            if (cellsTotal >= 3) return "You have all 3 cells. Insert them at the exit panel by the far wall (E).";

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
                default:
                    if (closetOpen) return "The west closet is open – grab the last cell!";
                    if (scraps == 0) return "The last cell is in the west closet. Find scrap metal (E).";
                    return "Lure the robot onto the plate in the east aisle with a thrown scrap.";
            }
        }
    }
}
