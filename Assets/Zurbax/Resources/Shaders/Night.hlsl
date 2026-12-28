// The blackout, shared by every shader in the game. Four globals set by NightView; nothing here runs while the
// lights are on. Which way a surface faces is worked out from how it changes on screen, so meshes need no normals.
#ifndef ZURBAX_NIGHT
#define ZURBAX_NIGHT

float4 _RipDark;     // how dark it is (0 to 1), how strong the torch is, how strong the fire is, how far the torch reaches
float4 _RipTorch;    // where the torch is
float4 _RipTorchWay; // which way it points
float4 _RipFire;     // where Corrupt burns

half3 Dark(half3 rgb, float3 at, float3 n)
{
    n *= rsqrt(max(dot(n, n), 1e-20));
    float3 to = at - _RipTorch.xyz;
    float far = max(length(to), 0.05);
    to /= far;
    // A bright middle, a wide soft edge, and a little light around your own feet.
    float mid = dot(to, _RipTorchWay.xyz);
    float beam = smoothstep(0.905, 0.985, mid) + 0.22 * smoothstep(0.72, 0.93, mid);
    beam *= saturate(1.0 - far / _RipDark.w) / (0.55 + far * far * 0.012);
    beam *= 0.35 + 0.65 * abs(dot(n, to));
    float near = 0.05 / (1.0 + far * far * 0.5);
    float3 out2 = at - _RipFire.xyz;
    float heat = 1.0 / (0.7 + dot(out2, out2) * 0.55);
    half3 light = half3(0.007, 0.008, 0.014) + (beam * _RipDark.y * 1.15 + near) * half3(1.0, 0.95, 0.80) + (heat * _RipDark.z) * half3(1.0, 0.36, 0.08);
    return lerp(rgb, rgb * light, (half)_RipDark.x);
}

half3 Night(half3 rgb, float3 at)
{
    float3 n = cross(ddy(at), ddx(at));
    UNITY_BRANCH
    if (_RipDark.x > 0) rgb = Dark(rgb, at, n);
    return rgb;
}
#endif
