// The pictures are tiny and every pixel of them should stay a hard little square, near or far, without crawling when your
// head moves. So a sample only leaves the middle of a pixel when it is within one screen pixel of its edge.
#ifndef ZURBAX_PIXELS
#define ZURBAX_PIXELS

float2 Square(float2 uv, float4 size)
{
    float2 p = uv * size.zw, wide = max(fwidth(p), 0.0001), edge = floor(p + 0.5);
    return (edge + clamp((p - edge) / wide, -0.5, 0.5)) * size.xy;
}

#endif
