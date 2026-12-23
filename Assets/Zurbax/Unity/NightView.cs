using Zurbax.Core;
using UnityEngine;
using N3 = System.Numerics.Vector3;

namespace Zurbax.View
{
    /// <summary>
    /// The blackout: tells every shader how dark it is, and puts a torch in your hand. The right one, the left one if the
    /// right one is gone, and between your teeth if you have no arms left. See Night.hlsl and SimDark.
    /// </summary>
    public sealed class NightView
    {
        private static readonly int Dark = Shader.PropertyToID("_RipDark"), Torch = Shader.PropertyToID("_RipTorch"), Way = Shader.PropertyToID("_RipTorchWay"), Fire = Shader.PropertyToID("_RipFire");
        private readonly GameObject _torch, _lens; private Quaternion _aim = Quaternion.identity; private bool _was;

        public NightView()
        {
            MeshData m = Model(out MeshData glass); _torch = Art.Object("Torch", null, Art.Make(m, false, "Torch"), Art.Flat(null, Art.Look.Solid)); Object.DontDestroyOnLoad(_torch);
            Material lit = Art.NewFlat(null, Art.Look.Solid, false); lit.SetFloat("_Glow", 1); _lens = Art.Object("Lens", _torch.transform, Art.Make(glass, false, "Lens"), lit); _torch.SetActive(false); Shader.SetGlobalVector(Dark, Vector4.zero);
        }

        public void Tick(Sim sim, Rig rig, FoeView foes)
        {
            bool on = sim.Torch && sim.Me.Alive; if (_torch.activeSelf != on) _torch.SetActive(on);
            if (sim.Dark <= 0) { if (_was) { Shader.SetGlobalVector(Dark, Vector4.zero); _was = false; } return; }
            _was = true; Ape me = sim.Me; int hand = me.RightArm ? 1 : me.LeftArm ? 0 : -1;
            Vector3 at = hand < 0 ? rig.Eye.position + rig.Eye.rotation * new Vector3(0.1f, -0.2f, 0.12f) : Art.V(hand == 1 ? me.HandR : me.HandL); Quaternion want = hand < 0 || !rig.Vr ? rig.Eye.rotation : rig.HandRot[hand];
            // A beam that shakes with every tremble of your hand makes people ill.
            _aim = _torch.activeSelf ? Quaternion.Slerp(_aim, want, Mathf.Clamp01(Time.unscaledDeltaTime * 18)) : want; Vector3 way = _aim * Vector3.forward; _torch.transform.SetPositionAndRotation(at + way * 0.05f, _aim);
            float heat = foes.FireHeat; Vector3 f = foes.FireAt;
            Shader.SetGlobalVector(Dark, new Vector4(sim.Dark, on ? 1 : 0, heat, 30)); Shader.SetGlobalVector(Torch, at + way * 0.24f); Shader.SetGlobalVector(Way, way); Shader.SetGlobalVector(Fire, heat > 0 ? f : new Vector3(0, -999, 0));
        }

        /// <summary>A fat yellow torch with a black line round it, like everything else that is drawn here.</summary>
        private static MeshData Model(out MeshData glass)
        {
            var body = new MeshData();
            void Part(int hex, params float[] zr) { var p = new N3[zr.Length / 2]; var r = new float[p.Length]; for (int i = 0; i < p.Length; i++) { p[i] = new N3(0, 0, zr[i * 2]); r[i] = zr[i * 2 + 1]; } body.Add(MeshData.Tube(p, r, hex, 8), N3.Zero, System.Numerics.Quaternion.Identity, N3.One); }
            Part(0x2b2b33, -0.12f, 0.031f, -0.09f, 0.031f); Part(0xf2b51d, -0.09f, 0.027f, 0.07f, 0.027f); Part(0x2b2b33, 0.07f, 0.03f, 0.09f, 0.03f); Part(0xf2b51d, 0.09f, 0.032f, 0.15f, 0.052f); Part(0x2b2b33, 0.15f, 0.057f, 0.175f, 0.057f);
            body.Add(MeshData.Block(new N3(0, 0.03f, 0.02f), new N3(0.018f, 0.014f, 0.036f), 0xd8342c), N3.Zero, System.Numerics.Quaternion.Identity, N3.One);
            var all = new MeshData(); all.Add(body, N3.Zero, System.Numerics.Quaternion.Identity, N3.One); all.Ink(body, 0.005f); glass = MeshData.Tube(new[] { new N3(0, 0, 0.17f), new N3(0, 0, 0.179f) }, new[] { 0.047f, 0.047f }, 0xfff6c8, 8); return all;
        }
    }
}
