using System.Collections.Generic;
using UnityEngine;

// What a Block Armada special tile looks and sounds like when it goes off, as in the HTML game:
//   powder keg - white flash, fireball, shock rings, debris, embers and smoke, BOOM!
//   anchor     - drops down its column and lands with a splash, ANCHOR!
//   tide       - four wave fronts race out along its row and its column, TIDE!
//   hourglass  - flips and flies into the time bar
//   starfish   - leaps to the middle, spins its light, then dives into the score
//   treasure   - opens in a burst of gold and flies to where the save box will be, TREASURE!
//   ORCA A     - flies to its place in the ORC plaque
// Drawn on BlockArmadaStage. How each one charges up first is in BlockArmadaClearFx.
// Built by BlockArmadaHud.
public class BlockArmadaSpecialFx : MonoBehaviour
{
    private const int White = 0xffffff, Gold = 0xffe98f, Foam = 0xbfeeff;

    private GridBoard board;
    private BlockArmadaDecor decor;

    private static BlockArmadaStage Stage => BlockArmadaStage.Current;

    private void Start()
    {
        board = FindFirstObjectByType<GridBoard>();
        decor = BlockArmadaDecor.Load();
        BlockArmadaSpecialBlock.Fired += HandleFired;
    }

    private void OnDestroy() => BlockArmadaSpecialBlock.Fired -= HandleFired;

    // A special goes off when the cannon ball has reached it and it has charged up.
    private void HandleFired(BlockArmadaSpecial type, Vector2Int cell, Vector3 world)
    {
        if (board == null || Stage == null) return;
        float wait = BlockArmadaClearFx.Current != null ? BlockArmadaClearFx.Current.DelayFor(cell) * 1000f : 0f;
        Stage.After(wait, () => Play(type, cell));
    }

    private void Play(BlockArmadaSpecial type, Vector2Int cell)
    {
        Vector2 at = Stage.Middle(cell);
        switch (type)
        {
            case BlockArmadaSpecial.Bomb: Bomb(cell, at); break;
            case BlockArmadaSpecial.Anchor: Anchor(cell, at); break;
            case BlockArmadaSpecial.Tide: Tide(cell, at); break;
            case BlockArmadaSpecial.Hourglass: Hourglass(at); break;
            case BlockArmadaSpecial.Star: Star(at); break;
            case BlockArmadaSpecial.Chest: Chest(cell, at); break;
            case BlockArmadaSpecial.OrcaA1:
            case BlockArmadaSpecial.OrcaA2:
            case BlockArmadaSpecial.OrcaA3: Letter(type, at); break;
            case BlockArmadaSpecial.Shark: Stage.Say("ESCAPED!", cell, 0x8dffb0, 0x0b4a2c); break;
        }
    }

    // ---- the effects ----

    private void Bomb(Vector2Int cell, Vector2 at)
    {
        Flash(White, .6f, 180f);
        Stage.Shake(4f);
        int seed = Random.Range(0, 999);
        Stage.Play(BlockArmadaFxArt.BoomLife, (g, age) => BlockArmadaFxArt.Boom(g, at, age, seed));
        Stage.Ring(at, 46f, Gold, 360f);
        Stage.Ring(at, 30f, White, 220f, 1);
        Stage.Burst(at, 22, new[] { 0x5a3400, 0x8a5a2a, 0x1b2233, 0x3a2410 }, .07f, .19f, 2, 3, 650f, .06f);
        Stage.Burst(at, 16, new[] { 0xffd84a, 0xff7a28, White }, .03f, .1f, 1, 1, 900f, .04f, -.00006f);     // embers, rising
        for (int i = 0; i < 10; i++)
        {
            float a = i / 10f * 6.28f + Random.value * .4f, v = .012f + Random.value * .025f;
            var way = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            Stage.Smoke(at + way * 8f, way * v - new Vector2(0f, .018f), 3f + Random.value * 2f, 800f + Random.value * 500f, i, grey: false, delay: 140f);
        }
        Stage.Say("BOOM!", cell, 0xffb05a, 0x4a2000, 2, 60f);
        BlockArmadaSound.Play("bomb");
    }

    private void Anchor(Vector2Int cell, Vector2 at)
    {
        int row = board.Rows - 1 - cell.y, last = board.Rows - 1;
        float fall = BlockArmadaClearRules.AnchorFall(row, board.Rows), x = cell.x * BlockArmadaPixelLayer.Cell;
        Sprite tile = Tile(BlockArmadaSpecial.Anchor);
        BlockArmadaStage.Act act = null;
        BlockArmadaStage.Picture far = null, near = null, anchor = null;
        act = Stage.Play(fall + 160f, (g, age) =>
        {
            float t = age / fall;
            if (t < 1f)
            {
                BlockArmadaFxArt.AnchorTrail(g, x, row * BlockArmadaPixelLayer.Cell, Fallen(t), Stage.Now);
                Drop(far, Mathf.Max(0f, t - .18f), 21f, .3f);
                Drop(near, Mathf.Max(0f, t - .09f), 21f, .55f);
                Drop(anchor, t, 23f, 1f);
                return;
            }
            float k = (age - fall) / 160f;                     // it lands squashed, and is gone
            if (Mathf.FloorToInt(k * 6f) % 2 == 0)
                anchor.Place(new Vector2(at.x, Fallen(1f) + 12f), 19f * (1f + .5f * (1f - k)), 19f * (1f + .3f * (1f - k)));
        });
        far = act.Show(tile);
        near = act.Show(tile);
        anchor = act.Show(tile);
        Stage.Say("ANCHOR!", cell, 0xe2e8f4, 0x26324a);
        BlockArmadaSound.Play("anchorDrop");

        Stage.After(fall, () =>
        {
            var bottom = new Vector2(at.x, last * BlockArmadaPixelLayer.Cell + 19f);
            Stage.Shake(4f);
            Flash(0xbfe9ff, .35f, 160f);
            Stage.Ring(bottom, 40f, White, 300f);
            Stage.Burst(bottom, 24, new[] { White, Foam, 0x3fe0f5, 0x9fe0ff }, .05f, .15f, 1, 2, 650f, .12f);
            BlockArmadaSound.Play("anchorLand");
        });

        float Fallen(float t) => (row + (last - row) * t * t) * BlockArmadaPixelLayer.Cell;      // the top of the tile
        void Drop(BlockArmadaStage.Picture p, float t, float size, float alpha) => p.Place(new Vector2(at.x, Fallen(t) + 10.5f), size, size, alpha);
    }

    private void Tide(Vector2Int cell, Vector2 at)
    {
        int row = board.Rows - 1 - cell.y;
        Stage.Play(BlockArmadaFxArt.TideLife, (g, age) =>
        {
            BlockArmadaFxArt.Tide(g, cell.x, row, board.Columns, board.Rows, age);
            if (age >= 240f || Random.value >= .7f) return;    // spray off the fronts
            bool across = Random.value < .5f;
            float side = Random.value < .5f ? -1f : 1f, d = age / BlockArmadaFxArt.TideMsPerCell * BlockArmadaPixelLayer.Cell * side, off = (Random.value - .5f) * 20f;
            Vector2 way = across ? new Vector2(side, 0f) : new Vector2(0f, side);
            Stage.Throw(at + (across ? new Vector2(d, off) : new Vector2(off, d)),
                way * .05f + new Vector2((Random.value - .5f) * .04f, -.06f - Random.value * .05f), Random.value < .5f ? White : Foam, 350f);
        });
        Flash(0x9fe0ff, .3f, 240f);
        Stage.Shake(2f);
        Stage.Ring(at, 22f, 0xd8fbff, 260f);
        Stage.Say("TIDE!", cell, 0xd8fbff, 0x0e5f80, 2);
        BlockArmadaSound.Play("tide");
    }

    private void Hourglass(Vector2 from)
    {
        Vector2 to = BlockArmadaTimeBar.PortholeOnBoard;
        BlockArmadaStage.Picture glass = null;
        BlockArmadaStage.Act act = Stage.Play(620f, (g, age) =>
        {
            float t = age / 620f, size = 19f * (1.3f - .5f * t);
            BlockArmadaFxArt.Trail(g, from, to, 40f, t, 5, .04f, BlockArmadaPixelArt.Hex(Gold), BlockArmadaPixelArt.Hex(0xf5a90c));
            glass.Place(BlockArmadaFxArt.Thrown(from, to, 40f, t), Mathf.Max(1f, size * Mathf.Abs(Mathf.Cos(t * Mathf.PI * 4f))), size);
        }, () =>
        {
            if (BlockArmadaTimeBar.Current != null) BlockArmadaTimeBar.Current.Flash(BlockArmadaPixelArt.Hex(Gold));
            Stage.Ring(to, 26f, Gold, 320f);
            Stage.Burst(to, 14, new[] { Gold, White, 0xffd84a }, .04f, .1f, 1, 2, 500f, .05f);
            Stage.Text("+" + Mathf.RoundToInt(BlockArmadaClock.HourglassSeconds) + "s", new Vector2(110f, -50f), 8f, Gold, 0x5a3400, 2, 1200f);
        });
        glass = act.Show(Tile(BlockArmadaSpecial.Hourglass));
        Stage.Ring(from, 20f, Gold, 260f);
        Stage.Burst(from, 10, new[] { Gold, 0xffd84a, White }, .03f, .08f, 1, 1, 500f, .03f);
        BlockArmadaSound.Play("hourglass");
    }

    private void Star(Vector2 from)
    {
        Vector2 middle = new Vector2(88f, 80f), score = BlockArmadaScoreStars.Current != null ? Stage.FromHud(BlockArmadaScoreStars.Current.Star) : new Vector2(5f, -151f);
        BlockArmadaStage.Picture star = null;
        BlockArmadaStage.Act act = Stage.Play(1250f, (g, age) =>
        {
            Vector2 at;
            float size;
            if (age < 280f)                                    // leaps to the middle
            {
                float e = BlockArmadaPixelArt.EaseOut(age / 280f);
                at = Vector2.Lerp(from, middle, e) - new Vector2(0f, Mathf.Sin(e * Mathf.PI) * 20f);
                size = 1f + 2f * BlockArmadaPixelArt.EaseBack(age / 280f);
            }
            else if (age < 850f)
            {
                at = middle + new Vector2(0f, Mathf.Sin(age / 90f) * 1.5f);
                size = 3f;
            }
            else                                               // and dives into the score
            {
                float e = Mathf.Pow((age - 850f) / 400f, 2f);
                at = Vector2.Lerp(middle, score, e);
                size = 3f - 2.4f * e;
            }
            if (age > 200f && age < 900f)
                BlockArmadaFxArt.StarRays(g, at, Mathf.Min(1f, (age - 200f) / 150f) * (age > 780f ? 1f - (age - 780f) / 120f : 1f), age);
            size = 19f * Mathf.Max(.4f, BlockArmadaPixelArt.Round(size * 2f) / 2f);
            star.Place(at, size, size);
            if (age > 300f && age < 850f)
                BlockArmadaPixelArt.Text(Stage.Over, "x2", at.x, at.y + 30f, age < 380f ? 3 : 2, BlockArmadaPixelArt.Hex(Gold), BlockArmadaPixelArt.Hex(0x6b1fc4));
        }, () =>
        {
            Stage.Burst(score, 12, new[] { Gold, White, 0xff8ad8 }, .03f, .08f, 1, 1, 450f);
            BlockArmadaSound.Play("starLand");
        });
        star = act.Show(Tile(BlockArmadaSpecial.Star));
        Flash(Gold, .25f, 200f);
        BlockArmadaSound.Play("star");
    }

    private void Chest(Vector2Int cell, Vector2 from)
    {
        BlockArmadaHold hold = BlockArmadaHold.Current;
        Vector2 dock = hold != null ? Stage.FromWorld(hold.BoxPlace) : from, open = from - new Vector2(0f, 6f);
        BlockArmadaStage.Picture chest = null;
        BlockArmadaStage.Act act = Stage.Play(900f, (g, age) =>
        {
            if (age < 350f)                                    // rises, open, in its own light
            {
                float up = age / 350f, s = 1f + .5f * BlockArmadaPixelArt.EaseBack(up);
                Vector2 p = from - new Vector2(0f, 6f * BlockArmadaPixelArt.EaseOut(up));
                BlockArmadaFxArt.ChestLight(g, p - new Vector2(0f, 4f), .4f * Mathf.Min(1f, age / 150f));
                chest.Place(p, 16f * s, 15f * s);
                return;
            }
            float u = (age - 350f) / 550f, size = 1.5f - .5f * BlockArmadaPixelArt.EaseOut(u);
            BlockArmadaFxArt.Trail(g, open, dock, 30f, u, 4, .05f, BlockArmadaPixelArt.Hex(Gold), BlockArmadaPixelArt.Hex(0xf5a90c));
            chest.Place(BlockArmadaFxArt.Thrown(open, dock, 30f, u), 16f * size, 15f * size);
        }, () =>
        {
            Stage.Ring(dock, 22f, Gold, 300f);
            Stage.Burst(dock - new Vector2(0f, 3f), 12, new[] { Gold, White, 0xffcf33 }, .03f, .09f, 1, 2, 500f, .08f);
            if (hold != null) hold.Arrive();
        });
        chest = act.Show(decor != null ? decor.dockChestOpen : null);
        Flash(Gold, .3f, 220f);
        Stage.Burst(from, 18, new[] { 0xffcf33, 0xfff4c2, White }, .04f, .12f, 1, 2, 700f, .1f, .00018f);
        Stage.Ring(from, 24f, Gold, 300f);
        Stage.Say("TREASURE!", cell, Gold, 0x5a3400, 2);
        BlockArmadaSound.Play("chest");
    }

    private void Letter(BlockArmadaSpecial type, Vector2 from)
    {
        int[] colors = { White, 0xff5a64, Gold };
        Stage.Burst(from, 14, colors, .04f, .1f, 1, 2, 500f, .08f);
        Stage.Ring(from, 20f, White, 260f);
        BlockArmadaOrca orca = BlockArmadaOrca.Current;
        RectTransform slot = orca != null ? orca.NextSlot() : null;
        if (slot == null) return;

        Vector2 to = Stage.FromHud(slot);
        BlockArmadaStage.Picture letter = null;
        BlockArmadaStage.Act act = Stage.Play(650f, (g, age) =>
        {
            float t = age / 650f, size = t < .8f ? 19f : 13f;
            BlockArmadaFxArt.Trail(g, from, to, 40f, t, 4, .05f, BlockArmadaPixelArt.White, BlockArmadaPixelArt.Hex(0xff5a64));
            letter.Place(BlockArmadaFxArt.Thrown(from, to, 40f, t), size, size);
        }, () =>
        {
            Stage.Burst(to, 10, colors, .03f, .08f, 1, 1, 400f, .05f);
            orca.LetterLanded();
        });
        letter = act.Show(Tile(type));
    }

    // ---- building blocks ----

    private Sprite Tile(BlockArmadaSpecial type)
    {
        IReadOnlyList<Sprite> frames = decor != null ? decor.SpecialFrames(type) : null;
        return frames != null && frames.Count > 0 ? frames[0] : null;
    }

    private static void Flash(int color, float alpha, float life)
    {
        if (BlockArmadaScreenShow.Current != null) BlockArmadaScreenShow.Current.Flash(BlockArmadaPixelArt.Hex(color), alpha, life);
    }
}
