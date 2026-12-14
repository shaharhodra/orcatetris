using NUnit.Framework;

namespace OrcaTetris.Adventure.Tests
{
    /// <summary>Block Armada's tones render as the web version makes them.</summary>
    public class BlockArmadaSoundsTests
    {
        [Test]
        public void EverySoundRendersWithinRange()
        {
            foreach (var pair in BlockArmadaSounds.All)
            {
                float[] s = BlockArmadaSounds.Render(pair.Value, 22050);
                Assert.Greater(s.Length, 100, pair.Key);
                float peak = 0f;
                foreach (float v in s)
                {
                    Assert.IsFalse(float.IsNaN(v), pair.Key);
                    peak = System.Math.Max(peak, System.Math.Abs(v));
                }
                Assert.LessOrEqual(peak, 1f, pair.Key);
                Assert.Greater(peak, 0.01f, pair.Key + " is silent");
            }
        }

        [Test]
        public void LengthCoversTheLastTone()
        {
            var tones = BlockArmadaSounds.All["newBest"];
            Assert.AreEqual(0.54f + 0.5f + 0.03f, BlockArmadaSounds.Length(tones), 1e-4f);
        }

        [Test]
        public void ADelayedToneStartsLate()
        {
            var tones = new[] { new BlockArmadaSounds.Tone(440, 440, 0.1f, BlockArmadaSounds.Wave.Square, 0.1f, 0.2f) };
            float[] s = BlockArmadaSounds.Render(tones, 10000);
            for (int i = 0; i < 1990; i++) Assert.AreEqual(0f, s[i]);
            float peak = 0f;
            for (int i = 2000; i < 2300; i++) peak = System.Math.Max(peak, System.Math.Abs(s[i]));
            Assert.Greater(peak, 0.05f);
        }

        [Test]
        public void WavesHaveTheirShape()
        {
            Assert.AreEqual(1.0, BlockArmadaSounds.Sample(BlockArmadaSounds.Wave.Square, 0.1), 1e-9);
            Assert.AreEqual(-1.0, BlockArmadaSounds.Sample(BlockArmadaSounds.Wave.Square, 0.6), 1e-9);
            Assert.AreEqual(1.0, BlockArmadaSounds.Sample(BlockArmadaSounds.Wave.Triangle, 0.5), 1e-9);
            Assert.AreEqual(-1.0, BlockArmadaSounds.Sample(BlockArmadaSounds.Wave.Sawtooth, 0.0), 1e-9);
            Assert.AreEqual(1.0, BlockArmadaSounds.Sample(BlockArmadaSounds.Wave.Sine, 0.25), 1e-9);
        }
    }
}
