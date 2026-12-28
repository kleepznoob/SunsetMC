// The pictures are tiny and every pixel of them should stay a hard little square, near or far, without crawling when your
// head moves. So a sample only leaves the middle of a pixel when it is within one screen pixel of its edge. Where a pixel of
// the picture is about as small as one on the screen that no longer helps, and the graphics chip smooths it by itself.
// Either way the place to read from never jumps by more than one pixel, so an ordinary sample still finds the right mip.
// Asking for it with SAMPLE_TEXTURE2D_GRAD, as this once did, is several times slower on a headset.
#ifndef ZURBAX_PIXELS
#define ZURBAX_PIXELS

float2 Square(float2 uv, float4 size)
{
    float2 p = uv * size.zw, wide = fwidth(p), edge = floor(p + 0.5);
    float2 hard = edge + clamp((p - edge) / max(wide, 0.0001), -0.5, 0.5);
    return lerp(hard, p, saturate(wide * 2.0 - 1.0)) * size.xy;
}

#endif
