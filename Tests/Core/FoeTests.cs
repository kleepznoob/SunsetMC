using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Zurbax.Core;
using Xunit;

/// <summary>Every enemy has one trick of its own, and every trick has a way out.</summary>
public class FoeTests
{
    const float Dt = 1 / 72f;
    static PlayerInput Look(Vector3 at) => new PlayerInput { Pose = new ApeInput { Left = new Vector3(-0.3f, -0.2f, 0.2f), Right = new Vector3(0.3f, -0.2f, 0.2f), Look = at }, Aim = at };
    static PlayerInput Idle => Look(M.Forward);

    static Sim Arena()
    {
        MapDef map = Stages.Build("skies"); var s = new Sim(map, Mode.DiveRun, new Mods(), 5, false);
        s.AddPlayer("me", 0, 0, 1, ApeClass.Diver); s.Place(s.Me, map.Spawn, 0, Idle.Pose);
        for (int i = 0; i < 40; i++) s.Step(Idle, Dt);
        s.Events.Clear(); return s;
    }

    static List<Ev> Run(Sim s, float seconds, Func<PlayerInput> input = null, Func<bool> until = null)
    {
        var all = new List<Ev>();
        for (int i = 0; i < seconds * 72; i++) { s.Events.Clear(); s.Step(input == null ? Idle : input(), Dt); all.AddRange(s.Events); if (until != null && until()) break; }
        return all;
    }

    [Fact]
    public void Everyone_has_a_name_a_trick_a_tip_a_price_and_a_curse()
    {
        int n = (int)Foe.Count; Assert.Equal(12, n);
        foreach (var list in new[] { Sim.FoeNames, Sim.FoeSkills, Sim.FoeTips }) { Assert.Equal(n, list.Length); Assert.Equal(n, list.Distinct().Count()); Assert.All(list, t => Assert.NotEmpty(t)); }
        Assert.Equal(n, Sim.FoePay.Length); for (int i = 0; i < n; i++) { Assert.True(Enum.IsDefined(typeof(Cause), ((Foe)i).ToString())); Assert.Contains(Shop.Curses, c => c.Id == "foe" + i); Assert.StartsWith(new[] { "EASY", "MEDIUM", "HARD" }[Sim.HardnessOf((Foe)i)], Sim.FoeTips[i]); }
        // The blackout is a secret, so nobody says a word about it.
        Assert.DoesNotContain(Sim.FoeTips.Concat(Sim.FoeSkills), t => t.Contains("DARK", StringComparison.OrdinalIgnoreCase) || t.Contains("BLACKOUT", StringComparison.OrdinalIgnoreCase) || t.Contains("TORCH", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Cubey_falls_apart_into_three_and_a_gap_between_them_is_safe()
    {
        foreach (float aside in new[] { 0f, Sim.CubeGap * 0.5f, Sim.CubeGap })
        {
            Sim s = Arena(); Enemy e = s.AddFoe(Foe.Cubey); Vector3 right = Vector3.Cross(M.Up, -M.Forward); e.Pos = s.Me.Chest + M.Forward * 8f + right * aside; e.Aim = -M.Forward; e.Go(FoeState.Strike); e.Lap = 0; float widest = 0;
            Run(s, 1.2f, null, () => { widest = Math.Max(widest, (Sim.CubeAt(e, 1) - Sim.CubeAt(e, -1)).Length()); return e.State != FoeState.Strike; });
            Assert.InRange(widest, Sim.CubeGap * 2 - 0.2f, Sim.CubeGap * 2 + 0.1f); if (aside == Sim.CubeGap * 0.5f) Assert.Equal(100, s.Me.Hp); else Assert.Equal(90, s.Me.Hp);
            Run(s, 1f); Assert.Equal(0, e.Lap);
        }
    }

    [Fact]
    public void Parrying_a_whole_crowd_does_not_add_up_to_a_speed_nobody_can_reach()
    {
        Sim s = Arena(); for (int i = 0; i < 12; i++) s.AddFoe(Foe.Disc); float top = 0;
        for (int i = 0; i < 12; i++) { s.Me.Safe = 0; s.Me.Parry = 1; s.Hurt(s.Me, 10, Cause.Disc, M.Up, out bool parried); Assert.True(parried); top = Math.Max(top, M.Flat(s.Me.Motor.Velocity).Length()); }
        Assert.InRange(top, 15f, 20.1f);
    }

    [Fact]
    public void Every_enemy_is_bigger_than_you_and_its_drawing_is_bigger_than_what_can_hit_you()
    {
        for (Foe f = 0; f < Foe.Count; f++)
        {
            var art = new FoeArt(); var e = new Enemy { Kind = f, Size = Sim.SizeOf(f), Aim = -M.Forward, State = FoeState.Warn, T = 1 }; if (f == Foe.Shreddy) { e.Rings = new Vector3[Sim.WormRings]; for (int i = 0; i < e.Rings.Length; i++) e.Rings[i] = M.Down * (i * Sim.WormGap); }
            art.Begin(M.Forward * -8f, 1, Dt); art.Draw(e, 0); float wide = art.Ink.Pos.Concat(art.Fire.Pos).Max(p => Math.Abs(p.X)); Assert.True(wide > 0.9f && wide > Sim.SizeOf(f), $"{f} is {wide * 2:0.0} m wide and hits at {Sim.SizeOf(f)}");
        }
    }

    [Fact]
    public void Nobody_stands_in_the_floor()
    {
        // The lowest corner of the paper can be a bit under it, where the picture is empty. The drawing can not.
        float Deep(FoeArt a) => a.Ink.Pos.Min(p => p.Y); int sank = 0;
        for (Foe f = 0; f < Foe.Count; f++) foreach (float head in new[] { 0.3f, 0.8f, 1.5f }) foreach (bool blood in new[] { true, false })
        {
            var free = new FoeArt { Blood = blood }; var art = new FoeArt { Blood = blood }; Vector3 eye = new Vector3(0, 1, -6);
            free.Begin(eye, 1, Dt); art.Begin(eye, 1, Dt); free.Self(f, M.Up * (head - 0.15f)); art.Self(f, M.Up * (head - 0.15f), 77, 0); if (Deep(free) < -0.3f) sank++;
            Assert.True(Deep(art) > -0.32f, $"{f} with its head at {head} is {-Deep(art):0.00} m deep"); Assert.Equal(Deep(free) + art.Lift(77), Deep(art), 3); if (Deep(free) > 0.03f) Assert.Equal(0, art.Lift(77));
            if (f == Foe.Shreddy) continue;
            // Knocked out, they sink to where you can reach them, and no further.
            var e = new Enemy { Kind = f, Size = Sim.SizeOf(f), Pos = M.Up * 1.25f, Stun = 3 }; art.Begin(eye, 1, Dt); art.Draw(e, 0, 0); Assert.True(Deep(art) > -0.85f, $"{f} lies {-Deep(art):0.00} m deep"); Assert.InRange(art.Lift(0), 0, 1.1f);
        }
        Assert.True(sank > 4);
        // Nothing under it: it stays where it is. And it comes down slowly.
        var high = new FoeArt(); high.Begin(M.Forward * -6, 1, Dt); high.Self(Foe.Corrupt, M.Up); Assert.Equal(0, high.Lift(77)); var low = new FoeArt(); low.Begin(M.Forward * -6, 1, Dt); low.Self(Foe.Corrupt, M.Up * 0.5f, 77, 0); float was = low.Lift(77); low.Begin(M.Forward * -6, 1, Dt); low.Self(Foe.Corrupt, M.Up * 9, 77, 0); Assert.InRange(low.Lift(77), was - 0.1f, was - 0.01f);
        Sim s = Arena(); Assert.True(Math.Abs(s.FloorUnder(s.Me.Head) - (s.Me.Head.Y - 1f)) < 1.2f); Assert.Equal(FoeArt.NoFloor, s.FloorUnder(M.Up * 500));
    }

    [Fact]
    public void Nobody_sticks_through_the_ceiling()
    {
        int smaller = 0, lower = 0; Vector3 eye = new Vector3(0, 1, -6);
        for (Foe f = 0; f < Foe.Count; f++) foreach (float roof in new[] { 2.6f, 3.2f, 4f, 9f }) foreach (float head in new[] { 0.8f, 1.5f, 2.2f })
        {
            if (f == Foe.Shreddy) continue;
            var e = new Enemy { Kind = f, Size = Sim.SizeOf(f), Pos = M.Up * head }; var free = new FoeArt { Blood = true }; var art = new FoeArt { Blood = true };
            free.Begin(eye, 1, Dt); free.Draw(e, 0, 0); art.Begin(eye, 1, Dt); art.Draw(e, 0, 0, roof);
            float tall = art.Ink.Pos.Max(p => p.Y) - art.Ink.Pos.Min(p => p.Y), was = free.Ink.Pos.Max(p => p.Y) - free.Ink.Pos.Min(p => p.Y);
            Assert.True(art.Top(0) < roof, $"{f} at {head} is {art.Top(0):0.00} high under {roof}"); Assert.True(art.Ink.Pos.Min(p => p.Y) > -0.7f); Assert.InRange(tall / was, 0.35f, 1.001f);
            if (tall < was * 0.99f) smaller++; else if (art.Lift(0) < free.Lift(0) - 0.01f) lower++; if (roof > 8) Assert.Equal(free.Lift(0), art.Lift(0));
        }
        Assert.True(smaller > 2 && lower > 2, smaller + " smaller, " + lower + " lower");
        // It does not shrink at once when it walks under something, and it grows back.
        var a = new FoeArt(); var c = new Enemy { Kind = Foe.Corrupt, Size = Sim.SizeOf(Foe.Corrupt), Pos = M.Up * 1.5f }; float High(float roof) { a.Begin(eye, 1, Dt); a.Draw(c, 0, 0, roof); return a.Top(0); }
        float full = High(FoeArt.NoRoof); Assert.InRange(High(2.6f), 2.6f, full); for (int i = 0; i < 40; i++) High(2.6f); Assert.True(High(2.6f) < 2.6f); for (int i = 0; i < 90; i++) High(FoeArt.NoRoof); Assert.Equal(full, High(FoeArt.NoRoof), 2);
        Sim s = Arena(); Assert.Equal(FoeArt.NoRoof, s.RoofOver(M.Up * 500));
    }

    [Fact]
    public void Toast_lands_on_you_unless_you_catch_it_and_then_it_is_breakfast()
    {
        Sim s = Arena(); Enemy e = s.AddFoe(Foe.Toasty); e.Pos = s.Me.Chest + M.Forward * 5f; e.Next = 0;
        List<Ev> ev = Run(s, 5f, null, () => s.Me.Hp < 100); Assert.Contains(ev, x => x.Kind == EvKind.Pop); Assert.Equal(92, s.Me.Hp); Assert.True(s.Me.Sticky <= 0);

        s = Arena(); s.Me.Hp = 50; Vector3 hand = s.Me.HandR; s.Shots.Add(new Shot { Pos = hand + M.Up * 0.5f + M.Forward * 0.2f, Vel = Vector3.Zero, Life = 2, Toast = true });
        ev = Run(s, 1f, () => { PlayerInput p = Idle; p.GripR = true; return p; }); Assert.Contains(ev, x => x.Kind == EvKind.Eat); Assert.Equal(50 + Sim.ToastHeals, s.Me.Hp); Assert.Empty(s.Shots);
        // Never more than full.
        s = Arena(); s.Shots.Add(new Shot { Pos = s.Me.HandR + M.Up * 0.4f, Vel = Vector3.Zero, Life = 2, Toast = true }); Run(s, 1f, () => { PlayerInput p = Idle; p.GripR = true; return p; }); Assert.Equal(100, s.Me.Hp);
    }

    [Fact]
    public void Lootie_plays_scrap_bites_runs_and_pays_double_when_caught()
    {
        Sim s = Arena(); s.Earn(100); int before = s.Scrap; Enemy e = s.AddFoe(Foe.Lootie); Run(s, 2f); Vector3 spot = e.Pos; Run(s, 1f); Assert.Equal(FoeState.Drift, e.State); Assert.True((e.Pos - spot).Length() < 0.2f, "scrap does not walk"); Assert.True((e.Pos - s.Me.Head).Length() > 5f);
        e.Spot = e.Pos = s.Me.Chest + M.Forward * 1.8f; e.Next = 0; List<Ev> ev = Run(s, 2f, null, () => e.State == FoeState.Angry);
        Assert.Contains(ev, x => x.Kind == EvKind.Steal); Assert.Equal(before - 25, s.Scrap); Assert.Equal(92, s.Me.Hp); Assert.Equal(25, e.Trick); float at = s.Map.Progress(e.Pos, out _); Run(s, 1.5f); Assert.True(s.Map.Progress(e.Pos, out _) > at + 3, "it runs ahead");
        e.Pos = s.Me.HandR; Run(s, 0.1f); Assert.True(e.Stun > 0); Assert.Equal(before + 25, s.Scrap);
        // Somebody without scrap only gets bitten.
        s = Arena(); e = s.AddFoe(Foe.Lootie); e.Spot = e.Pos = s.Me.Chest + M.Forward * 1.8f; e.Next = 0; Run(s, 2f, null, () => e.State == FoeState.Angry); Assert.Equal(0, s.Scrap); Assert.Equal(0, e.Trick);
    }

    [Fact]
    public void Magno_drags_you_in_but_not_when_you_hold_on()
    {
        Sim s = Arena(); Enemy e = s.AddFoe(Foe.Magno); e.Pos = s.Me.Chest + M.Forward * 6f + M.Up * 1.5f; e.Go(FoeState.Warn); Vector3 from = s.Me.Head;
        List<Ev> ev = Run(s, 4f, null, () => s.Me.Hp < 100 || e.State == FoeState.Drift); Assert.Contains(ev, x => x.Kind == EvKind.Pull); Assert.True(s.Me.Head.Z > from.Z + 2f, $"moved {s.Me.Head - from}"); Assert.True(s.Me.Hp == 86, $"{s.Me.Head - e.Pos} {e.State} {e.T} {s.Me.Vel}");

        // Both hands flat on the floor.
        s = Arena(); PlayerInput hold = Idle; hold.Pose.Left = new Vector3(-0.35f, -0.75f, 0.1f); hold.Pose.Right = new Vector3(0.35f, -0.75f, 0.1f); Run(s, 1f, () => hold); Assert.True(s.Me.Motor.Touching);
        e = s.AddFoe(Foe.Magno); e.Pos = s.Me.Chest + M.Forward * 6f + M.Up * 0.3f; e.Go(FoeState.Warn); from = s.Me.Head; Run(s, 4f, () => hold, () => e.State == FoeState.Drift); Assert.True((s.Me.Head - from).Length() < 1f, $"moved {s.Me.Head - from}"); Assert.Equal(100, s.Me.Hp);
    }

    [Fact]
    public void Ticky_puts_you_back_three_seconds_unless_you_get_away()
    {
        foreach (bool near in new[] { true, false })
        {
            Sim s = Arena(); var r = new Referee(); Enemy e = s.AddFoe(Foe.Ticky); e.Next = 99; var path = new List<Vector3>(); int moved = s.Me.Moved;
            // Slides over the first island on its belly, slowly, for four seconds.
            for (int i = 0; i < 72 * 4; i++) { s.Me.Motor.Kick(new Vector3(0, s.Me.Motor.Velocity.Y, 1.1f)); s.Step(Idle, Dt); r.Watch(s, s.Me, Dt); s.Events.Clear(); path.Add(s.Me.Head); }
            Vector3 now = s.Me.Head; Assert.True((now - path[0]).Length() > 3f); e.Pos = now + M.Forward * (near ? 2 : Sim.AlarmReach + 3); e.Vel = Vector3.Zero; e.Next = 0; e.Go(FoeState.Warn); e.T = Sim.AlarmTime - 0.05f;
            List<Ev> ev = Run(s, 0.2f); Assert.Equal(near, ev.Any(x => x.Kind == EvKind.Rewind)); Assert.Equal(near, s.Me.Moved > moved);
            if (near) Assert.InRange((s.Me.Head - path[path.Count - 1 - 72 * 3 + 4]).Length(), 0, 0.6f); else Assert.True((s.Me.Head - now).Length() < 0.7f);
            Assert.Equal(100, s.Me.Hp); r.Watch(s, s.Me, Dt); Assert.Equal(Foul.None, r.Out);
        }
    }

    [Fact]
    public void Ticky_never_puts_you_where_the_floor_is_gone()
    {
        Sim s = Arena(); Enemy e = s.AddFoe(Foe.Ticky); e.Next = 99; for (int i = 0; i < 72 * 4; i++) { s.Me.Motor.Kick(new Vector3(0, s.Me.Motor.Velocity.Y, 1.1f)); s.Step(Idle, Dt); }
        // In the air now, over nothing at all, and the ring goes off.
        s.Me.Motor.Shift(M.Forward * 1.5f + M.Up * 1.2f); s.Step(Idle, Dt); e.Pos = s.Me.Head + M.Forward; e.Go(FoeState.Warn); e.T = Sim.AlarmTime - 0.02f; Run(s, 0.1f);
        Assert.True(s.World.SphereCast(s.Me.Head, s.Me.Head + M.Down * 3f, 0.1f, out _)); Run(s, 1.5f); Assert.True(s.Me.Alive && s.Me.Motor.OnGround);
    }

    [Fact]
    public void Bulby_blinds_whoever_looks_and_burns_out_when_nobody_does()
    {
        foreach (bool look in new[] { true, false })
        {
            Sim s = Arena(); Enemy e = s.AddFoe(Foe.Bulby); e.Pos = s.Me.Head + M.Forward * 5f + M.Up * 0.3f; e.Go(FoeState.Warn); float most = 0; List<Ev> ev = new List<Ev>();
            ev = Run(s, 2f, () => Look(look ? M.Norm(e.Pos - s.Me.Head, M.Forward) : -M.Forward), () => { most = Math.Max(most, s.Blind); return s.Me.Hp < 100; });
            Assert.Single(ev, x => x.Kind == EvKind.Flash); Assert.Equal(look, most > 2f); Assert.Equal(look, s.Me.Hp < 100); Assert.Equal(!look, e.Stun > 0);
            if (!look) continue; Run(s, 3f); Assert.Equal(0, s.Blind);
        }
    }

    [Fact]
    public void Boxy_only_moves_while_you_do_not_look()
    {
        Sim s = Arena(); Enemy e = s.AddFoe(Foe.Boxy); e.Spot = e.Pos = s.Me.Chest + M.Forward * 4.5f; e.Next = 0;
        Run(s, 3f); Assert.Equal(FoeState.Drift, e.State); Assert.Equal(1, e.Trick); Assert.Equal(100, s.Me.Hp); Vector3 was = e.Pos; Run(s, 2f); Assert.True((M.Flat(e.Pos) - M.Flat(was)).Length() < 0.05f, "it moved while you looked");
        List<Ev> ev = Run(s, 3f, () => Look(-M.Forward), () => s.Me.Hp < 100); Assert.Contains(ev, x => x.Kind == EvKind.Scrape); Assert.Equal(72, s.Me.Hp);
    }

    [Fact]
    public void All_twelve_at_once_leave_no_mess_in_any_stage()
    {
        foreach (string id in new[] { "skies", "rust", "burn" })
        {
            MapDef map = Stages.Build(id); var s = new Sim(map, Mode.DiveRun, new Mods(), 9, false); s.AddPlayer("me", 0, 0, 1, ApeClass.Diver); s.Place(s.Me, map.Spawn, map.SpawnYaw, default); s.Spares = 99; for (Foe f = 0; f < Foe.Count; f++) s.AddFoe(f); s.AddBot("b", 1, 0, 1, 0.5f);
            var pilot = new Autopilot(); var seen = new HashSet<EvKind>(); var struck = new HashSet<Foe>();
            for (int i = 0; i < 72 * 150 && !s.Over; i++)
            {
                s.Step(pilot.Step(s, Dt), Dt); foreach (Ev e in s.Events) seen.Add(e.Kind); s.Events.Clear(); Assert.True(M.Finite(s.Me.Head)); Assert.True(s.Shots.Count < 60 && s.Scrap >= 0);
                foreach (Enemy e in s.Enemies) { Assert.True(M.Finite(e.Pos) && M.Finite(e.Aim), $"{e.Kind}"); if (e.State == FoeState.Strike) struck.Add(e.Kind); }
            }
            Assert.True(struck.Count >= 7, $"{id}: only {string.Join(" ", struck)}");
        }
    }
}
