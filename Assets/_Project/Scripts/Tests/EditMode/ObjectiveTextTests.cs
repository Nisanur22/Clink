// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Nisanur.
using Clink.UI;
using NUnit.Framework;

namespace Clink.Tests
{
    public class ObjectiveTextTests
    {
        [Test]
        public void StartOfGameAsksForScrap()
        {
            StringAssert.Contains("scrap", ObjectiveText.For(1, 0, 0, 0, false).ToLower());
        }

        [Test]
        public void RoomTwoExplainsThePlateWhenTheClosetIsShut()
        {
            StringAssert.Contains("plate", ObjectiveText.For(2, 1, 0, 2, false));
            StringAssert.Contains("open", ObjectiveText.For(2, 1, 0, 2, true));
        }

        [Test]
        public void AllCellsPointsToThePanelThenTheExit()
        {
            StringAssert.Contains("exit panel", ObjectiveText.For(3, 3, 0, 0, false));
            StringAssert.Contains("walk through", ObjectiveText.For(3, 3, 3, 0, false));
        }

        [Test]
        public void NeverEmpty()
        {
            for (int room = 1; room <= 3; room++)
                for (int cells = 0; cells <= 3; cells++)
                    for (int ins = 0; ins <= cells; ins++)
                        for (int scraps = 0; scraps <= 3; scraps++)
                        {
                            Assert.IsNotEmpty(ObjectiveText.For(room, cells, ins, scraps, false));
                            Assert.IsNotEmpty(ObjectiveText.For(room, cells, ins, scraps, true));
                        }
        }
    }
}
