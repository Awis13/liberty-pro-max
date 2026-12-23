#pragma once

// Sample the scene before the game draws its HUD. The sampler uses linear
// filtering and clamps at the edge so nine taps cover a 4x4 footprint.
inline constexpr char kBicubicMsl[] = R"(
#include <metal_stdlib>
using namespace metal;
float4 pc_bicubic(texture2d<float> tex, sampler s, float2 uv) {
    // Catmull-Rom. Merge the two positive inner weights on each axis
    // into one linear sample.
    float2 size = float2(tex.get_width(), tex.get_height());
    float2 p = uv * size - 0.5f;
    float2 base = floor(p) + 0.5f;
    float2 f = fract(p);
    float2 left = -0.5f * f * (1.0f - f) * (1.0f - f);
    float2 right = -0.5f * f * f * (1.0f - f);
    float2 middle = 1.0f - left - right;
    float2 offset = f * (0.5f + f * (2.0f - 1.5f * f)) / middle;
    float2 a = (base - 1.0f) / size;
    float2 b = (base + offset) / size;
    float2 c = (base + 2.0f) / size;
    float4 x = left.x * tex.sample(s, a, level(0.0f))
             + middle.x * tex.sample(s, float2(b.x, a.y), level(0.0f))
             + right.x * tex.sample(s, float2(c.x, a.y), level(0.0f));
    float4 y = left.x * tex.sample(s, float2(a.x, b.y), level(0.0f))
             + middle.x * tex.sample(s, b, level(0.0f))
             + right.x * tex.sample(s, float2(c.x, b.y), level(0.0f));
    float4 z = left.x * tex.sample(s, float2(a.x, c.y), level(0.0f))
             + middle.x * tex.sample(s, float2(b.x, c.y), level(0.0f))
             + right.x * tex.sample(s, c, level(0.0f));
    return saturate(left.y * x + middle.y * y + right.y * z);
}
)";
