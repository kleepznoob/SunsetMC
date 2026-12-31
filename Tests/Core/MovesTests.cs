using System;
using System.Collections.Generic;
using System.Numerics;
using Zurbax.Core;
using Xunit;

/// <summary>What the arms of a bot look like: like arms, and not like a machine.</summary>
public class MovesTests
{
    private const float Dt = 1 / 72f;

    /// <summary>Hops of a bot over flat ground, like SimBots makes them.</summary>
    private static List<(Vector3 Head, Vector3 L, Vector3 R)> Gallop(float seconds, float hop, float long_, bool still = false, float step = Dt)
    {
        var m = new ApeMoves(); var all = new List<(Vector3, Vector3, Vector3)>(); float t = 0, z = 0;
        for (float now = 0; now < seconds; now += step)
        {
            if (!still) { t += step / hop; if (t >= 1) { t -= 1; z += long_; } }
            Vector3 head = new Vector3(0, 0.8f + (still ? 0 : (0.25f + 0.09f * long_) * 4 * t * (1 - t)), z + (still ? 0 : long_ * t)), hand = head + new Vector3(0, -0.6f, 0.2f);
            m.Tick(null, head, M.Forward, hand - M.Right * 0.27f, hand + M.Right * 0.27f, false, false, head.Y, 0.8f, 3, step); all.Add((head, m.HandL, m.HandR));
        }
        return all;
    }

    [Theory, InlineData(0.32f, 2f), InlineData(0.42f, 3.4f), InlineData(0.6f, 6f)]
    public void Arms_take_turns_and_stay_attached(float hop, float far)
    {
        List<(Vector3 Head, Vector3 L, Vector3 R)> p = Gallop(6, hop, far); float apart = 0, most = 0, reach = 0; int n = 0, stuckL = 0, stuckR = 0, turns = 0, front = 0;
        for (int i = 90; i < p.Count; i++)
        {
            Vector3 l = p[i].L - p[i].Head, r = p[i].R - p[i].Head; apart += Math.Abs(l.Z - r.Z) + Math.Abs(l.Y - r.Y); n++; reach = Math.Max(reach, Math.Max(l.Length(), r.Length()));
            Vector3 dl = (l - (p[i - 1].L - p[i - 1].Head)) / Dt, dr = (r - (p[i - 1].R - p[i - 1].Head)) / Dt; most = Math.Max(most, Math.Max(dl.Length(), dr.Length()));
            if ((p[i].L - p[i - 1].L).Length() < 0.012f && p[i].L.Y < 0.12f) stuckL++; if ((p[i].R - p[i - 1].R).Length() < 0.012f && p[i].R.Y < 0.12f) stuckR++;
            int who = Math.Sign(l.Z - r.Z); if (p[i].L.Y < 0.12f && p[i].R.Y < 0.12f && Math.Abs(l.Z - r.Z) > 0.1f && who != front) { front = who; turns++; }
            if (Environment.GetEnvironmentVariable("TRACE") != null && i < 150) Console.WriteLine($"{i} head {p[i].Head.Y:0.00}  L {l.Z,5:0.00} up {p[i].L.Y:0.00}  R {r.Z,5:0.00} up {p[i].R.Y:0.00}");
        }
        Assert.True(apart / n > 0.12f, $"both hands do the same thing: {apart / n:0.00} m apart");
        Assert.True(reach < 1.03f, $"an arm of {reach:0.00} m");
        Assert.True(most < far / hop + 14, $"a hand at {most:0.0} m/s");
        Assert.True(stuckL > 8 && stuckR > 8, $"hands slide over the floor: planted {stuckL} and {stuckR} frames");
        Assert.True(turns >= 4, $"the same hand is always in front: {turns}");
    }

    [Fact]
    public void Standing_still_it_breathes_and_keeps_its_hands_down()
    {
        List<(Vector3 Head, Vector3 L, Vector3 R)> p = Gallop(5, 1, 0, true);
        for (int i = 200; i < p.Count; i++) { Assert.True(p[i].L.Y < 0.1f && p[i].R.Y < 0.1f, $"hands at {p[i].L.Y:0.00} and {p[i].R.Y:0.00}"); Assert.True((p[i].L - p[i - 1].L).Length() < 0.02f); }
    }

    [Fact]
    public void Looks_the_same_on_a_slow_headset()
    {
        foreach (float step in new[] { 1 / 120f, 1 / 72f, 1 / 36f, 1 / 20f }) foreach ((Vector3 h, Vector3 l, Vector3 r) in Gallop(6, 0.42f, 3.4f, false, step)) { Assert.True((l - h).Length() < 1.06f && (r - h).Length() < 1.06f, $"{step}: {(l - h).Length()} {(r - h).Length()}"); Assert.True(l.Y > -0.1f && r.Y > -0.1f, $"{step}: through the floor, {l.Y} {r.Y}"); }
    }

    [Fact]
    public void A_busy_hand_is_drawn_where_it_is()
    {
        var m = new ApeMoves(); Vector3 head = new Vector3(0, 0.8f, 0), hand = head + new Vector3(0.3f, 0.2f, 0.4f);
        for (int i = 0; i < 60; i++) m.Tick(null, head, M.Forward, head + new Vector3(-0.27f, -0.7f, 0.2f), hand, false, true, 0.8f, 0.8f, 1, Dt);
        Assert.True((m.HandR - hand).Length() < 1e-4f); Assert.True(m.HandL.Y < 0.1f);
        Assert.True(ApeMoves.Plain(head, M.Forward, head + new Vector3(-0.27f, -0.7f, 0.2f), head + new Vector3(0.27f, -0.7f, 0.2f))); Assert.False(ApeMoves.Plain(head, M.Forward, head + new Vector3(-0.27f, -0.7f, 0.2f), hand));
    }
}
