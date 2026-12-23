using System;
using System.Numerics;
using RipDive.Core;
using Xunit;

public class MotorTests
{
    const float Dt = 1f / 72f;

    static CollisionWorld Floor(Mat mat = Mat.Concrete, Action<MapBuilder> more = null)
    {
        var map = new MapDef();
        var b = new MapBuilder(map);
        b.Slab(0, 0, 0, 200, 1, 200, mat);
        more?.Invoke(b);
        return new CollisionWorld(map);
    }

    static ApeInput Hands(float x, float y, float z) => new ApeInput { Left = new Vector3(-x, y, z), Right = new Vector3(x, y, z) };

    static ApeMotor At(CollisionWorld w, Vector3 head)
    {
        var m = new ApeMotor(w);
        m.Teleport(head, 0, Hands(0.3f, -0.2f, 0.2f));
        return m;
    }

    [Fact]
    public void Falls_and_rests_on_its_body_when_hands_are_up()
    {
        var m = At(Floor(), new Vector3(0, 3, 0));
        for (int i = 0; i < 200; i++) m.Step(Hands(0.3f, -0.1f, 0.2f), Dt, 0);
        Assert.InRange(m.Head.Y, ApeMotor.RestHeight - 0.03f, ApeMotor.RestHeight + 0.03f);
        Assert.True(m.OnGround);
    }

    [Fact]
    public void Pushing_down_lifts_the_body()
    {
        var m = At(Floor(), new Vector3(0, 0.6f, 0));
        for (int i = 0; i < 30; i++) m.Step(Hands(0.3f, -0.3f, 0.2f), Dt, 0);
        float y = -0.3f;
        for (int i = 0; i < 60; i++) { y = Math.Max(-1.0f, y - 0.03f); m.Step(Hands(0.3f, y, 0.2f), Dt, 0); }
        Assert.InRange(m.Head.Y, 0.95f, 1.12f);
        Assert.True(m.Touching);
    }

    [Fact]
    public void Pulling_hands_back_moves_you_forward()
    {
        var m = At(Floor(), new Vector3(0, 0.62f, 0));
        for (int i = 0; i < 20; i++) m.Step(Hands(0.3f, -0.62f, 0.4f), Dt, 0);
        for (int i = 0; i < 12; i++) m.Step(Hands(0.3f, -0.66f, 0.4f - 5f * Dt * (i + 1)), Dt, 0);
        Assert.True(m.Head.Z > 0.5f, "moved " + m.Head.Z);
        m.Step(Hands(0.3f, -0.1f, 0.2f), Dt, 0); m.Step(Hands(0.3f, -0.1f, 0.2f), Dt, 0);
        Assert.InRange(M.Flat(m.Velocity).Length(), 4.5f, MoveTuning.Ape.MaxPush + 0.1f);
    }

    [Fact]
    public void Hands_stop_at_walls_and_never_pass_through()
    {
        var w = Floor(Mat.Concrete, b => b.Box(0, 2, 1.0f, 6, 4, 0.2f, Mat.Concrete));
        var m = At(w, new Vector3(0, 0.62f, 0.2f));
        var rng = new Random(5);
        for (int i = 0; i < 4000; i++)
        {
            var inp = new ApeInput
            {
                Left = new Vector3(-0.3f, (float)rng.NextDouble() * 1.4f - 0.9f, (float)rng.NextDouble() * 2.4f - 1f),
                Right = new Vector3(0.3f, (float)rng.NextDouble() * 1.4f - 0.9f, (float)rng.NextDouble() * 2.4f - 1f)
            };
            m.Step(inp, Dt, 0);
            if (Math.Abs(m.Head.X) < 2.5f && m.Head.Y < 3.5f && m.Head.Z < 0.9f)
            {
                Assert.True(m.Head.Z <= 0.9f - ApeMotor.HeadRadius + 0.02f, "head in wall at " + m.Head);
            }
            Assert.True(m.Head.Y > 0.5f, "sank to " + m.Head);
            if (M.Flat(m.Head).Length() > 60f) m.Teleport(new Vector3(0, 0.62f, 0.2f), 0, inp);
        }
    }

    [Fact]
    public void Can_climb_a_wall_hand_over_hand()
    {
        var w = Floor(Mat.Concrete, b => b.Box(0, 10, 0.75f, 6, 20, 0.5f, Mat.Concrete));
        var m = At(w, new Vector3(0, 0.62f, 0.2f));
        float start = m.Head.Y;
        for (int i = 0; i < 72 * 6; i++)
        {
            float p = (i % 36) / 36f, q = ((i + 18) % 36) / 36f;
            // Each hand reaches up off the wall, then grabs and pulls down with a little pressure into it.
            Vector3 L = p < 0.5f ? new Vector3(-0.2f, 0.45f - p * 1.8f, 0.42f) : new Vector3(-0.2f, -0.45f + (p - 0.5f) * 1.8f, 0.1f);
            Vector3 R = q < 0.5f ? new Vector3(0.2f, 0.45f - q * 1.8f, 0.42f) : new Vector3(0.2f, -0.45f + (q - 0.5f) * 1.8f, 0.1f);
            m.Step(new ApeInput { Left = L, Right = R }, Dt, 0);
        }
        Assert.True(m.Head.Y - start > 4f, "climbed only " + (m.Head.Y - start));
    }

    [Fact]
    public void Shoving_a_wall_hard_jumps_off_it()
    {
        var w = Floor(Mat.Concrete, b => b.Box(0, 10, 0.75f, 6, 20, 0.5f, Mat.Concrete));
        var m = At(w, new Vector3(0, 5f, 0.1f));
        for (int i = 0; i < 6; i++) m.Step(Hands(0.2f, -0.1f, 0.40f), Dt, 0);
        Assert.True(m.Touching, "hangs on the wall");
        float y = m.Head.Y;
        for (int i = 0; i < 7; i++) m.Step(Hands(0.2f, -0.1f - 0.06f * i, 0.40f + 0.075f * i), Dt, 0);
        for (int i = 0; i < 3; i++) m.Step(Hands(0.2f, -0.2f, 0.0f), Dt, 0);
        Assert.True(m.Velocity.Z < -3f && m.Velocity.Y > 2f, "left the wall at " + m.Velocity);
    }

    [Fact]
    public void One_arm_still_moves_you_but_a_missing_arm_does_nothing()
    {
        var m = At(Floor(), new Vector3(0, 0.62f, 0));
        m.LeftOn = false;
        for (int i = 0; i < 20; i++) m.Step(Hands(0.3f, -0.62f, 0.4f), Dt, 0);
        Assert.False(m.Left.Touching); Assert.True(m.Right.Touching);
        for (int i = 0; i < 12; i++) m.Step(Hands(0.3f, -0.66f, 0.4f - 5f * Dt * (i + 1)), Dt, 0);
        Assert.True(m.Head.Z > 0.4f);
        m.RightOn = false;
        float z = m.Head.Z; m.Kick(Vector3.Zero);
        for (int i = 0; i < 40; i++) m.Step(Hands(0.3f, -0.66f, 0.4f - 5f * Dt * (i % 12)), Dt, 0);
        Assert.InRange(m.Head.Z, z - 0.05f, z + 0.05f);
    }

    [Theory]
    [InlineData(72)] [InlineData(90)] [InlineData(120)] [InlineData(36)]
    public void Chained_pushes_build_flow_and_stay_under_the_cap_at_any_frame_rate(int hz)
    {
        var m = At(Floor(), new Vector3(0, 0.62f, 0));
        var arms = new ArmDriver();
        float dt = 1f / hz, top = 0;
        for (int i = 0; i < hz * 6; i++)
        {
            m.Step(arms.Step(m, new Vector3(0, 1.6f, 7f), M.Forward, dt), dt, 0);
            top = Math.Max(top, M.Flat(m.Velocity).Length());
        }
        Assert.InRange(top, 9.5f, MoveTuning.Ape.MaxFlow + 0.5f);
        Assert.True(m.Head.Z > 38f, "ran only " + m.Head.Z);
    }

    [Fact]
    public void Dive_throws_you_where_you_look_and_super_push_beats_a_normal_one()
    {
        var m = At(Floor(), new Vector3(0, 2f, 0));
        m.StartDive(new Vector3(0, 0.3f, 1), 14f);
        for (int i = 0; i < 43; i++) m.Step(Hands(0.3f, -0.1f, 0.2f), Dt, 0);
        Assert.True(m.Head.Z > 6.5f, "dive went " + m.Head.Z);

        float Jump(bool super)
        {
            var a = At(Floor(), new Vector3(0, 0.62f, 0)); var d = new ArmDriver(); float top = 0; bool used = false;
            for (int i = 0; i < 100; i++)
            {
                a.Step(d.Step(a, i < 5 ? new Vector3(0, super ? 11f : 8f, 0) : (Vector3?)null, M.Forward, Dt, super), Dt, 0);
                top = Math.Max(top, a.Head.Y); used |= a.SuperUsed;
            }
            Assert.Equal(super, used);
            return top;
        }
        float normal = Jump(false), big = Jump(true);
        Assert.True(normal > 2.6f, "normal jump " + normal);
        Assert.True(big > normal + 1.5f, "super " + big + " vs " + normal);
    }

    [Fact]
    public void Platforms_carry_you_and_bounce_pads_throw_you()
    {
        var w = Floor(Mat.Concrete, b =>
        {
            int mv = b.Mover(8, 0, 0, 8, 0);
            b.Slab(20, 2, 0, 4, 0.5f, 4, Mat.Wood, ShapeFlags.None, 0, mv);
            b.Slab(-20, 0.2f, 0, 4, 0.3f, 4, Mat.Bounce);
        });
        var m = At(w, new Vector3(20, 2.65f, 0));
        for (int i = 0; i < 72 * 4; i++) m.Step(Hands(0.3f, -0.1f, 0.2f), Dt, i * (double)Dt);
        Assert.InRange(m.Head.X, 27f, 28.6f);
        var n = At(w, new Vector3(-20, 3f, 0));
        float top = 0; bool bounced = false;
        for (int i = 0; i < 120; i++) { n.Step(Hands(0.3f, -0.1f, 0.2f), Dt, 0); bounced |= n.Bounced; if (bounced) top = Math.Max(top, n.Head.Y); }
        Assert.True(bounced && top > 5f, "bounced to " + top);
    }

    [Fact]
    public void Ice_is_slippery_and_concrete_is_not()
    {
        float Slide(Mat mat)
        {
            var m = At(Floor(mat), new Vector3(0, 0.6f, 0)); m.Kick(new Vector3(0, 0, 8));
            for (int i = 0; i < 100; i++) m.Step(Hands(0.3f, -0.1f, 0.2f), Dt, 0);
            return m.Head.Z;
        }
        Assert.True(Slide(Mat.Ice) > 6f); Assert.True(Slide(Mat.Concrete) < 2f);
    }

    [Fact]
    public void Survives_nonsense_input()
    {
        var w = Floor(Mat.Concrete, b => { for (int i = 0; i < 40; i++) b.Box((i % 7) * 1.3f - 4, i * 0.3f, (i / 7) * 1.4f - 3, 1.1f, 0.6f, 1.1f, Mat.Crate, ShapeFlags.None, i * 17, i * 5); });
        var m = At(w, new Vector3(0, 14, 0)); var r = new Random(9);
        Vector3 V() => new Vector3((float)r.NextDouble() * 6 - 3, (float)r.NextDouble() * 6 - 3, (float)r.NextDouble() * 6 - 3);
        for (int i = 0; i < 20000; i++)
        {
            m.Step(new ApeInput { Head = V() * 0.2f, Left = V(), Right = V(), Look = V(), Super = r.Next(4) == 0 }, Dt, i * 0.01);
            Assert.True(M.Finite(m.Head) && m.Head.Y > 0.3f, "step " + i + " head " + m.Head);
            Assert.True((m.Left.Pos - m.Head).Length() < 4f);
            if (M.Flat(m.Head).Length() > 60f) m.Teleport(new Vector3(0, 14, 0), 0, new ApeInput());
        }
    }
}
