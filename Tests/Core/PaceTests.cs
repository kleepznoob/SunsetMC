using System;
using System.Collections.Generic;
using Zurbax.Core;
using Xunit;

/// <summary>Drawing less when frames are late, and only when that helps.</summary>
public class PaceTests
{
    const float Want = 1 / 72f;

    /// <summary>Runs for some seconds on a machine that needs work(step) seconds for a picture and never shows one early. Returns every step it was told to take.</summary>
    static List<int> Run(Pace p, float seconds, Func<int, float> work)
    {
        var said = new List<int>(); var rng = new Random(4);
        for (float t = 0; t < seconds;) { float dt = Math.Max(Want, work(p.Step)) * (1 + 0.04f * (float)rng.NextDouble()); t += dt; if (p.Tick(dt, Want)) said.Add(p.Step); }
        return said;
    }

    [Fact]
    public void A_smooth_game_is_left_alone() { var p = new Pace(); Assert.Empty(Run(p, 120, _ => 0.009f)); Assert.Equal(0, p.Step); Assert.InRange(1 / p.Frame, 68, 73); }

    [Fact]
    public void Too_many_pixels_are_made_fewer_until_it_is_smooth()
    {
        var p = new Pace(); float[] size = { 1, 0.81f, 0.64f, 0.49f };
        Assert.Equal(new[] { 1, 2 }, Run(p, 12, s => 0.020f * size[s])); Assert.InRange(p.Frame, 0, Want * 1.1f);
    }

    [Fact]
    public void Slow_for_another_reason_keeps_the_sharp_picture()
    {
        var p = new Pace(); List<int> said = Run(p, 600, _ => 0.025f);
        Assert.Equal(0, p.Step); Assert.InRange(said.Count, 2, 10); Assert.DoesNotContain(2, said);
    }

    [Fact]
    public void The_sharp_picture_comes_back_after_the_busy_part_and_does_not_flicker()
    {
        var p = new Pace(); float[] size = { 1, 0.81f, 0.64f, 0.49f };
        Run(p, 20, s => 0.026f * size[s]); Assert.Equal(3, p.Step);
        Run(p, 200, s => 0.008f * size[s]); Assert.Equal(0, p.Step);
        var q = new Pace(); List<int> said = Run(q, 900, s => 0.0185f * size[s]); Assert.InRange(q.Step, 1, 2); Assert.InRange(said.Count, 1, 14);
    }

    [Fact]
    public void One_long_frame_changes_nothing()
    {
        var p = new Pace(); int i = 0; Assert.Empty(Run(p, 60, _ => ++i % 40 == 0 ? 0.12f : i % 777 == 0 ? 2f : 0.01f)); Assert.Equal(0, p.Step);
    }
}
