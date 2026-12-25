using System.Collections.Generic;
using NUnit.Framework;

namespace OrcaTetris.Adventure.Tests
{
    /// <summary>A game left in the middle comes back as it was, and a save that cannot be played on is left out.</summary>
    public class SavedGameTests
    {
        private static SavedGame Classic() => new SavedGame
        {
            columns = 8, rows = 8, score = 1234, coinSteps = 2, bestToBeat = 900, theme = 1,
            blocks = { new SavedBlock { x = 7, y = 0, look = new SavedLook { theme = 1, colour = 3 } } },
            tray = { new SavedPiece { slot = 2, name = "L 1", gift = true } }
        };

        private static SavedGame Pirate()
        {
            SavedGame game = Classic();
            game.pirate = true;
            game.armada.timeLeft = 21.5f;
            game.blocks[0].special = (int)BlockArmadaSpecial.Shark;
            game.blocks[0].count = 4;
            game.armada.boxed.Add(new SavedPiece { name = "cross" });
            return game;
        }

        [Test]
        public void ComesBackAsItWas()
        {
            SavedGame game = Pirate();
            game.targets.Add(new SavedTarget { type = 2, left = 5 });
            SavedGame back = SavedGame.Parse(game.ToJson());

            Assert.IsNotNull(back);
            Assert.AreEqual(1234, back.score);
            Assert.AreEqual(1, back.theme);
            Assert.AreEqual(7, back.blocks[0].x);
            Assert.AreEqual(-1, back.blocks[0].symbol);
            Assert.AreEqual(3, back.blocks[0].look.colour);
            Assert.AreEqual(4, back.blocks[0].count);
            Assert.AreEqual("L 1", back.tray[0].name);
            Assert.AreEqual(2, back.tray[0].slot);
            Assert.IsTrue(back.tray[0].gift);
            Assert.AreEqual(5, back.targets[0].left);
            Assert.AreEqual(21.5f, back.armada.timeLeft);
            Assert.AreEqual("cross", back.armada.boxed[0].name);
            Assert.AreEqual(game.ToJson(), back.ToJson());
        }

        [Test]
        public void WhatCannotBePlayedOnIsLeftOut()
        {
            Assert.IsNull(SavedGame.Parse(null));
            Assert.IsNull(SavedGame.Parse(""));
            Assert.IsNull(SavedGame.Parse("{ broken"));
            Assert.IsNull(SavedGame.Parse("{}"));

            SavedGame old = Classic();
            old.version = SavedGame.CurrentVersion - 1;
            Assert.IsNull(SavedGame.Parse(old.ToJson()));

            SavedGame outside = Classic();
            outside.blocks[0].x = 8;
            Assert.IsNull(SavedGame.Parse(outside.ToJson()));

            SavedGame noPieces = Classic();
            noPieces.tray.Clear();
            Assert.IsNull(SavedGame.Parse(noPieces.ToJson()));

            SavedGame outOfTime = Pirate();
            outOfTime.armada.timeLeft = 0f;
            Assert.IsNull(SavedGame.Parse(outOfTime.ToJson()));
        }

        [Test]
        public void TheClockGoesOnFromWhereItStood()
        {
            var clock = new BlockArmadaClock();
            clock.Resume(20f, BlockArmadaClock.WaveSeconds + 5f, 1);
            Assert.AreEqual(20f, clock.Left);
            Assert.IsFalse(clock.Tick(1f));         // still wave 2: it does not begin again
            Assert.AreEqual(1, clock.Wave);
            Assert.AreEqual(20f - (1f + BlockArmadaClock.DrainPerWave), clock.Left, 0.001f);

            clock.Resume(BlockArmadaClock.Total + 100f, 0f, 0);
            Assert.AreEqual(BlockArmadaClock.Total, clock.Left);        // the clock was made shorter meanwhile
        }

        [Test]
        public void TheStreakGoesOn()
        {
            var went = new BlockArmadaScoreRules();
            went.ScoreMove(3, 1, false);
            went.ScoreMove(3, 1, false);
            var back = new BlockArmadaScoreRules();
            back.Resume(went.Streak);
            Assert.AreEqual(went.ScoreMove(3, 2, false), back.ScoreMove(3, 2, false));
        }

        [Test]
        public void TheEndScreenCountsTheWholeGame()
        {
            var went = new BlockArmadaEndRules.RunStats();
            went.Cleared(2, 1);
            went.Cleared(1, 0);
            went.ShotBlocked();
            var saved = new SavedPirateGame();
            went.Save(saved);
            var back = new BlockArmadaEndRules.RunStats();
            back.Restore(saved);
            back.Cleared(1, 0);
            Assert.AreEqual(4, back.Lines);
            Assert.AreEqual(3, back.BestCombo);
            Assert.AreEqual(1, back.Powers);
            Assert.AreEqual(1, back.Blocked);
        }

        [Test]
        public void WhatWasMetStaysMet()
        {
            var went = new BlockArmadaPace(new HashSet<string>());
            went.Came("bomb", 10f);
            var saved = new SavedPirateGame();
            went.Save(saved);
            var back = new BlockArmadaPace(new HashSet<string>());
            back.Restore(saved);
            Assert.IsTrue(back.MayCome("bomb", 11f));
            Assert.IsFalse(back.MayCome("skull", 49f));
            Assert.IsTrue(back.MayCome("skull", 50f));
        }
    }
}
