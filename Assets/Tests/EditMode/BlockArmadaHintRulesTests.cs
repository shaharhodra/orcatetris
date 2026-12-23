using NUnit.Framework;

public class BlockArmadaHintRulesTests
{
    private static bool[,] Board(params (int x, int y)[] cells)
    {
        var b = new bool[4, 4];
        foreach (var (x, y) in cells) b[x, y] = true;
        return b;
    }

    [Test]
    public void AnOpenSpotIsWorthNothing() =>
        Assert.AreEqual(0, BlockArmadaHintRules.Value(Board(), Board((1, 1))));

    [Test]
    public void WallsAndBlocksCountAsNeighbours() =>
        Assert.AreEqual(3, BlockArmadaHintRules.Value(Board((1, 0)), Board((0, 0))));

    [Test]
    public void ACompletedLineBeatsAnySnugSpot()
    {
        int line = BlockArmadaHintRules.Value(Board((0, 2), (1, 2), (2, 2)), Board((3, 2)));
        Assert.AreEqual(BlockArmadaHintRules.PerLine + 2, line);
    }

    [Test]
    public void ARowAndAColumnTogetherCountTwice()
    {
        int both = BlockArmadaHintRules.Value(Board((0, 0), (1, 0), (2, 0), (3, 1), (3, 2), (3, 3)), Board((3, 0)));
        Assert.AreEqual(2 * BlockArmadaHintRules.PerLine + 4, both);
    }
}
