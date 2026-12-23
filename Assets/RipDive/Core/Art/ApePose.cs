using System;
using System.Numerics;

namespace RipDive.Core
{
    public struct PartPose
    {
        public Vector3 Pos;
        public Quaternion Rot;
        public Vector3 Scale;
    }

    public enum Bone { Head, Chest, Hips, UpperL, UpperR, ForeL, ForeR, HandL, HandR, Count }

    /// <summary>Works out where every body part goes from three points: the head and two hands.</summary>
    public sealed class ApePose
    {
        public const float Upper = 0.40f, Fore = 0.40f, ShoulderX = 0.195f, ShoulderY = -0.095f;
        public readonly PartPose[] Bones = new PartPose[(int)Bone.Count];
        /// <summary>Which way the chest faces, in degrees. Follows the head lazily.</summary>
        public float BodyYaw;
        /// <summary>How far each joint is being pulled open, in metres.</summary>
        public float StretchL, StretchR, StretchHead, StretchBody;
        private bool _set;

        private void Put(Bone b, Vector3 at, Quaternion rot, Vector3 scale) => Bones[(int)b] = new PartPose { Pos = at, Rot = rot, Scale = scale };
        private void Put(Bone b, Vector3 at, Quaternion rot) => Put(b, at, rot, Vector3.One);

        /// <summary>Pass a null hand rotation to have one made up, which is what bots do.</summary>
        public void Solve(Vector3 head, Quaternion look, Vector3 handL, Vector3 handR, Quaternion? rotL, Quaternion? rotR, Vector3 vel, float dt)
        {
            Vector3 fwd = M.Rotate(look, M.Forward);
            // Looking straight down flips a flattened forward, so use the top of the head instead.
            Vector3 flat = M.Flat(fwd) - M.Flat(M.Rotate(look, M.Up)) * fwd.Y;
            float want = M.YawOf(flat);
            if (!_set) { BodyYaw = want; _set = true; }
            BodyYaw = M.Wrap(BodyYaw + M.Wrap(want - BodyYaw) * M.Clamp01(dt * 9f));
            Quaternion yaw = M.Yaw(BodyYaw);
            Vector3 local = M.Rotate(Quaternion.Conjugate(yaw), vel);
            // The body trails behind the head like a sack.
            float pitch = M.Clamp(local.Z * 3.4f, -22, 38), roll = M.Clamp(-local.X * 2.4f, -20, 20);
            Quaternion body = yaw * M.Euler(pitch, 0, roll), hips = yaw * M.Euler(pitch * 1.6f, 0, roll * 1.5f);
            Vector3 neck = head + M.Rotate(look, new Vector3(0, -0.075f, -0.045f)) + M.Down * 0.05f;
            Put(Bone.Head, head + M.Up * (StretchHead * 0.7f), look);
            Put(Bone.Chest, neck, body);
            Vector3 waist = neck + M.Rotate(body, new Vector3(0, -0.21f, -0.01f));
            Put(Bone.Hips, waist - M.Rotate(hips, new Vector3(0, -0.21f, -0.01f)) + M.Down * StretchBody, hips);
            Arm(true, neck, body, handL, rotL, fwd);
            Arm(false, neck, body, handR, rotR, fwd);
        }

        private void Arm(bool left, Vector3 neck, Quaternion body, Vector3 hand, Quaternion? rot, Vector3 fwd)
        {
            float s = left ? -1 : 1;
            Vector3 sh = neck + M.Rotate(body, new Vector3(ShoulderX * s, ShoulderY, -0.01f));
            sh += M.Norm(hand - sh, fwd) * (left ? StretchL : StretchR);
            Quaternion hr = rot ?? Look(M.Norm(M.Norm(hand - sh, fwd) + fwd * 1.1f + M.Down * 0.15f, fwd), M.Norm(M.Up + M.Rotate(body, M.Right) * (-s * 0.35f), M.Up));
            Vector3 wrist = hand - M.Rotate(hr, M.Forward) * 0.035f, d = wrist - sh;
            float dist = Math.Max(0.02f, d.Length()), up = Upper, fo = Fore, reach = (up + fo) * 0.985f;
            // Arms are rubber past their length.
            if (dist > reach) { up *= dist / reach; fo *= dist / reach; }
            Vector3 dir = d / dist, hint = M.Rotate(body, new Vector3(0.75f * s, -0.35f, -0.7f));
            hint = M.Norm(hint - dir * Vector3.Dot(hint, dir), M.Down);
            float a = (up * up - fo * fo + dist * dist) / (2 * dist), h = (float)Math.Sqrt(Math.Max(0, up * up - a * a));
            Vector3 elbow = sh + dir * a + hint * h;
            Put(left ? Bone.UpperL : Bone.UpperR, sh, Look(M.Norm(elbow - sh, dir), hint), new Vector3(1, 1, (elbow - sh).Length()));
            Put(left ? Bone.ForeL : Bone.ForeR, elbow, Look(M.Norm(wrist - elbow, dir), hint), new Vector3(1, 1, (wrist - elbow).Length()));
            Put(left ? Bone.HandL : Bone.HandR, hand, hr, new Vector3(-s < 0 ? 1 : -1, 1, 1));
        }

        /// <summary>A torn-off arm, lying limp, with the elbow at the origin. Upper arm, forearm, hand.</summary>
        public static PartPose[] LimpArm(bool left)
        {
            float s = left ? -1 : 1; Vector3 a = new Vector3(0.03f * s, 0.015f, -Upper * 0.96f), b = new Vector3(0.11f * s, -0.02f, Fore * 0.93f), h = b + new Vector3(0.005f * s, -0.012f, 0.035f);
            return new[]
            {
                new PartPose { Pos = a, Rot = Look(M.Norm(-a, M.Forward), M.Up), Scale = new Vector3(1, 1, a.Length()) },
                new PartPose { Pos = Vector3.Zero, Rot = Look(M.Norm(b, M.Forward), M.Up), Scale = new Vector3(1, 1, b.Length()) },
                new PartPose { Pos = h, Rot = Look(M.Norm(new Vector3(0.15f * s, -0.35f, 1), M.Forward), M.Up), Scale = new Vector3(left ? -1 : 1, 1, 1) }
            };
        }

        /// <summary>Rotation that points +Z along f with +Y as close to up as it can be.</summary>
        public static Quaternion Look(Vector3 f, Vector3 up)
        {
            Vector3 r = Vector3.Cross(up, f);
            if (r.LengthSquared() < 1e-6f) r = Vector3.Cross(Math.Abs(f.Y) > 0.9f ? M.Forward : M.Up, f);
            r = Vector3.Normalize(r); Vector3 u = Vector3.Cross(f, r);
            // System.Numerics uses row vectors, so the axes are the rows.
            return Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(new Matrix4x4(r.X, r.Y, r.Z, 0, u.X, u.Y, u.Z, 0, f.X, f.Y, f.Z, 0, 0, 0, 0, 1)));
        }
    }
}
