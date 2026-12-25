using System;
using System.Collections.Generic;
using System.Linq;
using Zurbax.Core;
using Xunit;

public class BootTests
{
    static Evidence Clean() => new Evidence
    {
        BuildTags = "release-keys", Mounts = "/dev/block/dm-5 / ext4 ro 0 0\ntmpfs /dev tmpfs rw 0 0", GameFolder = "/game", ModFolder = "/sdcard/ModData/com.zurbax.game", Exists = p => p == "/system/bin/sh" || p == "/game",
        Mapped = new[] { "/system/lib64/libc.so", "/data/app/~~x==/com.zurbax.game-1/lib/arm64/libunity.so", "/data/app/~~x==/com.zurbax.game-1/lib/arm64/libil2cpp.so", "/system/lib64/libsurfaceflinger.so", "C:\\Windows\\System32\\winhttp.dll", "C:\\Steam\\GameOverlayRenderer64.dll", "C:\\Steam\\steamclient64.dll", "C:\\game\\ZURBAX_Data\\Plugins\\x86_64\\steam_api64.dll", "[anon:libc_malloc]", "" },
        Assemblies = new[] { "mscorlib", "UnityEngine.CoreModule", "Zurbax.Core", "Zurbax.View", "Unity.InputSystem" }
    };

    [Fact]
    public void A_clean_headset_gets_in() => Assert.Equal(Tamper.None, Inspector.Check(Clean()).Kind);

    public static IEnumerable<object[]> Dirty()
    {
        object[] D(string name, Tamper kind, Action<Evidence> a) => new object[] { name, kind, a };
        Action<Evidence> File(string f) => e => { var was = e.Exists; e.Exists = p => p == f || was(p); };
        Action<Evidence> Lib(string f) => e => e.Mapped = e.Mapped.Append(f);
        yield return D("su", Tamper.Root, File("/system/xbin/su")); yield return D("magisk", Tamper.Root, File("/debug_ramdisk/.magisk"));
        yield return D("mount", Tamper.Root, e => e.Mounts += "\nmagisk /system/bin tmpfs ro 0 0"); yield return D("test keys", Tamper.Root, e => e.BuildTags = "test-keys"); yield return D("module", Tamper.Root, Lib("/data/adb/modules/x/zygisk/arm64-v8a.so"));
        yield return D("frida", Tamper.Hooked, Lib("/memfd:frida-agent-64.so (deleted)")); yield return D("debugger", Tamper.Hooked, e => e.Tracer = 4242);
        yield return D("scotland2", Tamper.Mods, Lib("/data/user/0/com.zurbax.game/files/libsl2.so")); yield return D("melon", Tamper.Mods, Lib("/data/app/x/lib/arm64/libMelonLoader.so")); yield return D("harmony", Tamper.Mods, e => e.Assemblies = e.Assemblies.Append("0Harmony"));
        yield return D("bepinex folder", Tamper.Mods, File("/game/BepInEx")); yield return D("mod folder", Tamper.Mods, File("/sdcard/ModData/com.zurbax.game")); yield return D("repacked", Tamper.Repacked, e => { e.WantedSigner = "AA11"; e.Signer = "BB22"; });
    }

    [Theory] [MemberData(nameof(Dirty))]
    public void Root_and_mods_are_stopped_at_the_door(string name, Tamper kind, Action<Evidence> make)
    {
        Evidence e = Clean(); make(e); Finding f = Inspector.Check(e);
        Assert.True(kind == f.Kind, name + " gave " + f.Kind); Assert.NotEmpty(f.Title); Assert.NotEmpty(f.Fix); Assert.NotEmpty(f.Code);
        // Everything it says can be written with the letters there are.
        foreach (char c in f.Title + f.Fix + f.Code) Assert.True(c == ' ' || Enumerable.Range(0, 35).Any(i => Ascii.Dot(c, i % 5, i / 5)), "no letter for " + c);
    }

    [Fact]
    public void The_right_signature_gets_in() { Evidence e = Clean(); e.WantedSigner = "aa11"; e.Signer = "AA11"; Assert.Equal(Tamper.None, Inspector.Check(e).Kind); }

    [Fact]
    public void The_screen_fills_up_and_goes_red()
    {
        var s = new BootScreen(); var o = new MeshData();
        float Bright(float done, Finding f) { s.Draw(o, 1.2f, done, "MAPS", "V1.0", f); Assert.True(o.Pos.Count < 65000 && o.Pos.Count > 2000); Assert.All(o.Pos, p => Assert.True(Math.Abs(p.X) <= BootScreen.Wide * 0.62f && Math.Abs(p.Y) <= BootScreen.Tall * 0.56f, p.ToString())); return o.Col.Sum(c => c.Length()); }
        float none = Bright(0, default), half = Bright(0.5f, default), all = Bright(1, default); Assert.True(none < half && half < all, $"{none} {half} {all}");
        Assert.Contains(o.Col, c => c.Y > 0.7f);
        Bright(1, new Finding { Kind = Tamper.Root, Title = "ROOT", Fix = "", Code = "R1" }); int notRed = o.Col.Count(c => c.X < c.Y + 0.05f); Assert.True(notRed < o.Col.Count / 20, notRed + " of " + o.Col.Count + " are not red");
        s.Draw(o, 1, 1, "", "", default, 1.5f); Assert.Empty(o.Pos);
    }

    [Fact]
    public void Every_sound_is_loaded_before_the_game_starts()
    {
        string root = AppContext.BaseDirectory; while (!System.IO.Directory.Exists(System.IO.Path.Combine(root, "Assets"))) root = System.IO.Path.GetDirectoryName(root);
        string code = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Assets/Zurbax/Unity/Sfx.cs")); int at = code.IndexOf("string[] Names", StringComparison.Ordinal);
        var listed = code.Substring(at, code.IndexOf("};", at, StringComparison.Ordinal) - at).Split('"').Where((_, i) => i % 2 == 1).OrderBy(x => x, StringComparer.Ordinal);
        Assert.Equal(System.IO.Directory.GetFiles(System.IO.Path.Combine(root, "Assets/Zurbax/Resources/Audio"), "*.ogg").Select(System.IO.Path.GetFileNameWithoutExtension).OrderBy(x => x, StringComparer.Ordinal), listed);
    }
}
