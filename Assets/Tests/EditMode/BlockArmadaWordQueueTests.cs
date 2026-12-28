using NUnit.Framework;
using Slot = BlockArmadaWordQueue.Slot;

public class BlockArmadaWordQueueTests
{
    private static Slot Move(float at) => new Slot { at = at, duration = 1100f };
    private static Slot News(float at) => new Slot { at = at, duration = 1500f, news = true };

    [Test]
    public void AFastPlayersWordsNeverPileUp()
    {
        var queue = new BlockArmadaWordQueue();
        Slot last = null;
        for (int i = 0; i < 10; i++)
        {
            float now = i * 400f;
            last = Move(now + 370f);
            Assert.IsTrue(queue.Add(last, now));
            Assert.AreEqual(now + 370f, last.at, "each move's word comes at its own time");
            Assert.LessOrEqual(queue.Slots.Count, 2);
        }
        queue.Tidy(last.End);
        Assert.AreEqual(0, queue.Slots.Count);
    }

    [Test]
    public void AShowingWordEndsWhenTheNextMovesWordStarts()
    {
        var queue = new BlockArmadaWordQueue();
        Slot first = Move(100f), second = Move(700f);
        queue.Add(first, 0f);
        queue.Add(second, 400f);
        Assert.AreEqual(700f, first.End);
        Assert.AreEqual(700f, second.at);
    }

    [Test]
    public void NewsWaitsItsTurnAndIsNeverLost()
    {
        var queue = new BlockArmadaWordQueue();
        Slot sunk = News(100f), level = News(200f);
        queue.Add(sunk, 0f);
        queue.Add(level, 50f);
        Assert.IsTrue(queue.Add(Move(1300f), 900f) == false, "a move's word does not wait behind two pieces of news");
        Assert.AreEqual(sunk.End - BlockArmadaWordQueue.Overlap, level.at);
        CollectionAssert.AreEqual(new[] { sunk, level }, queue.Slots);
    }

    [Test]
    public void AMovesWordMayWaitALittle()
    {
        var queue = new BlockArmadaWordQueue();
        Slot news = News(0f), word = Move(1000f);
        queue.Add(news, 0f);
        Assert.IsTrue(queue.Add(word, 700f));
        Assert.AreEqual(news.End - BlockArmadaWordQueue.Overlap, word.at);
    }
}
