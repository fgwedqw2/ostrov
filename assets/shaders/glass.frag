#version 440
// Liquid-glass edge for a rounded rectangle: light rim (top-left by default,
// it follows the pointer while hovered), weaker bounce on the far edge, soft
// inner glow that reads as glass thickness, a faint top sheen and a soft
// specular spot under the pointer.
layout(location = 0) in vec2 qt_TexCoord0;
layout(location = 0) out vec4 fragColor;
layout(std140, binding = 0) uniform buf {
    mat4 qt_Matrix;
    float qt_Opacity;
    vec2 size;
    float radius;
    float rim;
    float glow;
    float sheen;
    vec4 tint;
    vec2 mouse;     // pointer in item pixels
    float hover;    // 0..1
};

float sdRound(vec2 p, vec2 b, float r) {
    vec2 q = abs(p) - b + r;
    return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r;
}

void main() {
    vec2 hb = size * 0.5;
    vec2 p = qt_TexCoord0 * size - hb;
    float r = min(radius, min(hb.x, hb.y));
    float d = sdRound(p, hb, r);

    vec2 e = vec2(0.5, 0.0);
    vec2 n = vec2(sdRound(p + e.xy, hb, r) - sdRound(p - e.xy, hb, r),
                  sdRound(p + e.yx, hb, r) - sdRound(p - e.yx, hb, r));
    n = n / max(length(n), 1e-4);

    vec2 m = mouse - hb;
    vec2 Ld = normalize(vec2(-0.55, -0.83));
    vec2 Lm = length(m) > 1.0 ? normalize(m) : Ld;
    vec2 L = normalize(mix(Ld, Lm, hover * 0.85));
    float f = dot(n, L);
    float light = pow(max(f, 0.0), 1.5) + pow(max(-f, 0.0), 2.0) * 0.5;

    float inside = 1.0 - smoothstep(-0.8, 0.2, d);
    float rimBand = (1.0 - smoothstep(0.6, 1.8, -d)) * inside;
    float rimA = rimBand * (0.12 + 0.88 * light) * rim * (1.0 + 0.35 * hover);
    float glowA = exp(d / 6.0) * inside * (0.3 + 0.7 * light) * glow;
    float sh = (1.0 - smoothstep(0.0, 0.6, qt_TexCoord0.y)) * inside * sheen;
    float R = max(40.0, min(size.x, size.y) * 0.9);
    vec2 dm = p - m;
    float spot = exp(-dot(dm, dm) / (R * R)) * inside * hover * 0.07;

    float a = clamp(rimA + glowA + sh + spot, 0.0, 1.0);
    fragColor = vec4(tint.rgb * a, a) * qt_Opacity;
}
