using System.Collections.Generic;
using NUnit.Framework;

namespace OrcaTetris.Adventure.Tests
{
    /// <summary>The first-launch tutorial: the finger's show and the place it points to.</summary>
    public class BlockArmadaFirstMoveRulesTests
    {
        [Test]
        public void TheFingerTakesThePieceToTheBoardAndLetsGo()
        {
            var start = BlockArmadaFirstMoveRules.At(0f);
            Assert.AreEqual(0f, start.Finger);
            Assert.AreEqual(0f, start.Piece);

            bool carried = false, landed = false;
            float travel = 0f;
            for (float t = 0f; t < BlockArmadaFirstMoveRules.Length; t += 0.02f)
            {
                var m = BlockArmadaFirstMoveRules.At(t);
                foreach (float v in new[] { m.Finger, m.Press, m.Lift, m.Travel, m.Piece })
                    Assert.That(v, Is.InRange(0f, 1f));
                Assert.GreaterOrEqual(m.Travel, travel, "the piece never goes back");
                travel = m.Travel;
                if (m.Travel > 0f && m.Travel < 1f)
                {
                    carried = true;
                    Assert.AreEqual(1f, m.Press, "held all the way");
                    Assert.AreEqual(1f, m.Piece);
                }
                if (m.Travel == 1f && m.Lift == 0f && m.Piece == 1f) landed = true;
            }
            Assert.IsTrue(carried);
            Assert.IsTrue(landed);
            Assert.AreEqual(0f, BlockArmadaFirstMoveRules.At(BlockArmadaFirstMoveRules.Length - 0.01f).Finger);
        }

        [Test]
        public void APlaceThatFillsALineIsShownFirst()
        {
            bool Occupied(int x, int y) => y == 3 && x < 7;      // one gap, at (7, 3)
            float fills = BlockArmadaFirstMoveRules.Score(8, 8, Occupied, new[] { (7, 3) });
            float corner = BlockArmadaFirstMoveRules.Score(8, 8, Occupied, new[] { (0, 0) });
            Assert.Greater(fills, corner);
        }

        [Test]
        public void TheDimSheetCoversAllButTheWindows()
        {
            var windows = new List<BlockArmadaFirstMoveRules.Box>
            {
                new BlockArmadaFirstMoveRules.Box(10, 10, 30, 30),
                new BlockArmadaFirstMoveRules.Box(30, 10, 50, 30),       // side by side
                new BlockArmadaFirstMoveRules.Box(20, 20, 40, 60),       // over both
                new BlockArmadaFirstMoveRules.Box(90, 80, 120, 120),     // partly off the sheet
            };
            var sheet = BlockArmadaFirstMoveRules.Around(100, 100, windows);
            for (float x = 0.5f; x < 100f; x++)
                for (float y = 0.5f; y < 100f; y++)
                {
                    bool inWindow = windows.Exists(w => x > w.X0 && x < w.X1 && y > w.Y0 && y < w.Y1);
                    int covered = sheet.FindAll(b => x > b.X0 && x < b.X1 && y > b.Y0 && y < b.Y1).Count;
                    Assert.AreEqual(inWindow ? 0 : 1, covered, "at " + x + ", " + y);
                }
        }
    }
}
