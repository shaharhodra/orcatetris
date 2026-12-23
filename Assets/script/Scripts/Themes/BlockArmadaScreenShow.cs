using System.Collections.Generic;
using UnityEngine;

// What Pirate mode paints over the whole screen, as in the HTML game: a flash of light, the red
// pulse at the edges while time is short, and the last five seconds counted down big.
// Built by BlockArmadaHud.
[DefaultExecutionOrder(10)]
public class BlockArmadaScreenShow : MonoBehaviour
{
    public static BlockArmadaScreenShow Current { get; private set; }

    private struct Light { public Color32 color; public float alpha, at, life; }

    private const float Width = 195f;
    private const int CountFrom = 5;
    private static readonly float[] Pulse = { 0f, .22f, .4f, .22f };

    private readonly List<Light> lights = new List<Light>();
    private RectTransform root;
    private BlockArmadaPixelLayer layer;
    private float now, secondAt;                          // ms
    private int second = -1;

    public void Init(RectTransform canvasRoot) => root = canvasRoot;

    private void Awake() => Current = this;

    private void Start()
    {
        if (root != null) layer = BlockArmadaPixelLayer.Create(root, "BA_ScreenShow", new Vector2(Width, 422f));
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
        if (layer != null) Destroy(layer.gameObject);
    }

    /// <summary>The whole screen lights up in a colour and fades, over this many ms.</summary>
    public void Flash(Color32 color, float alpha, float life) =>
        lights.Add(new Light { color = color, alpha = alpha, at = now, life = life });

    private void Update()
    {
        now += Mathf.Min(Time.deltaTime, 0.05f) * 1000f;
        if (layer == null) return;
        lights.RemoveAll(l => now - l.at >= l.life);

        BlockArmadaTimer timer = BlockArmadaTimer.Current;
        bool covered = BlockArmadaFx.PopupShowing() || BlockArmadaEndScreen.Showing || BlockArmadaTutorial.Showing;
        bool low = timer != null && !timer.Over && timer.Clock.Fraction <= BlockArmadaClock.DangerFraction;
        if (covered || (!low && lights.Count == 0))
        {
            layer.Wipe();
            return;
        }

        float height = Width * root.rect.height / Mathf.Max(1f, root.rect.width);
        layer.GameSize = new Vector2(Width, height);
        layer.transform.SetAsLastSibling();
        layer.Begin();
        foreach (Light l in lights)
        {
            float left = 1f - (now - l.at) / l.life;
            layer.Fill(0f, 0f, Width, height, BlockArmadaPixelArt.Fade(l.color, l.alpha * left * left));
        }
        if (low)
        {
            float a = Pulse[Mathf.FloorToInt(now / 160f) % Pulse.Length];
            Edges(2f, a, height);
            Edges(5f, a * .5f, height);
            Edges(8f, a * .22f, height);
            CountDown(Mathf.CeilToInt(timer.Clock.Left));
        }
        layer.End();
    }

    private void Edges(float thick, float alpha, float height)
    {
        Color32 red = BlockArmadaPixelArt.Fade(BlockArmadaPixelArt.Hex(0xff2a3a), alpha);
        layer.Fill(0f, 0f, Width, thick, red);
        layer.Fill(0f, height - thick, Width, thick, red);
        layer.Fill(0f, thick, thick, height - 2f * thick, red);
        layer.Fill(Width - thick, thick, thick, height - 2f * thick, red);
    }

    private const float CountTop = 50f, CountHeight = 24f;

    private void CountDown(int seconds)
    {
        if (seconds != second)
        {
            second = seconds;
            secondAt = now;
        }
        if (seconds > CountFrom || seconds <= 0) return;
        float age = now - secondAt;
        if (age >= 800f && Mathf.FloorToInt(age / 60f) % 2 == 0) return;
        int k = age < 90f ? 4 : 3;
        // Between the HUD and the time bar, higher up where the screen is short.
        float y = Mathf.Min(CountTop, BlockArmadaLayout.BarTop - CountHeight);
        BlockArmadaPixelArt.Text(layer, seconds.ToString(), 166f, y - (k - 3) * 3f, k, BlockArmadaPixelArt.White, BlockArmadaPixelArt.Hex(0xc41c34));
    }
}
