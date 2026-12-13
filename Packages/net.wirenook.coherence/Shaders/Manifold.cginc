// A Calabi–Yau manifold turning through the dimension a picture of it leaves out, and a finish for
// it with rather more gloss than anything needs.
//
// The surface is z1^n + z2^n = 1 in two complex dimensions, which are four real ones. The mesh
// (Editor/Manifold.cs) keeps all four at each point: the real parts of z1 and z2 in the position's x
// and z, the imaginary parts in the second texture coordinate. Here the four are turned as one solid
// thing, in two planes at once, each holding the fourth; then the fourth is dropped. So the picture
// folds through itself and out again, and nothing is ever bent: it is one rigid shape all along.
//
// Define MANIFOLD_SKY(d) before including this, as the light that comes from the direction d
// (float3 to float3); without it, it is the reflection probe's.
#ifndef WIRENOOK_MANIFOLD_INCLUDED
#define WIRENOOK_MANIFOLD_INCLUDED

#ifndef MANIFOLD_SKY
float3 ManifoldProbe(float3 d)
{
    float4 probe = UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, d, 0);
    return DecodeHDR(probe, unity_SpecCube0_HDR);
}
#define MANIFOLD_SKY(d) ManifoldProbe(d)
#endif

float2 ManifoldTimes(float2 a, float2 b)
{
    return float2(a.x * b.x - a.y * b.y, a.x * b.y + a.y * b.x);
}

float2 ManifoldPower(float2 z, float n)
{
    float2 made = float2(1, 0);
    for (int i = 0; i < 5; i++) if (i < n - 0.5) made = ManifoldTimes(made, z);
    return made;
}

// Four dimensions (re z1, im z1, re z2, im z2), turned, and the three of them that show.
float3 ManifoldShown(float4 p, float turn, float second)
{
    float s, c;
    sincos(turn, s, c);
    float up = c * p.y + s * p.w, hidden = c * p.w - s * p.y;
    sincos(second, s, c);
    return float3(c * p.x + s * hidden, up, p.z);
}

// A corner of the mesh: where it is now, and the way it faces.
//
// No neighbours are needed for the facing. Along the surface z1^(n-1) dz1 + z2^(n-1) dz2 = 0, so one
// way along it is (z2^(n-1), -z1^(n-1)), and the other is that times i. Turn both, drop the fourth
// dimension of both, and what is square to them is the normal, at any angle.
void ManifoldCorner(float4 vertex, float2 imaginary, float degree, float turn, float second, out float3 at, out float3 normal)
{
    float2 z1 = float2(vertex.x, imaginary.x), z2 = float2(vertex.z, imaginary.y);
    float2 w1 = ManifoldPower(z2, degree - 1), w2 = -ManifoldPower(z1, degree - 1);
    at = ManifoldShown(float4(z1, z2), turn, second);
    float3 one = ManifoldShown(float4(w1, w2), turn, second);
    float3 other = ManifoldShown(float4(-w1.y, w1.x, -w2.y, w2.x), turn, second);
    normal = cross(one, other);
    normal /= max(length(normal), 1e-6);
}

// The finish: lacquer over a film over glass. own is the surface's colour, warm and cool the two
// ends the film runs between (so that it shimmers in a palette and not in every colour there is).
// normal may face either way; view points from the surface to the eye.
float3 ManifoldGloss(float3 normal, float3 view, float3 light, float3 lightColour, float3 own, float3 warm, float3 cool)
{
    float3 n = dot(normal, view) < 0 ? -normal : normal;
    float facing = saturate(dot(n, view));
    float edge = 1 - facing;
    float fresnel = 0.05 + 0.95 * edge * edge * edge * edge * edge;

    // Glass: what is behind, bent by a little more for each colour than for the last.
    float3 through = float3(MANIFOLD_SKY(refract(-view, n, 0.80)).r, MANIFOLD_SKY(refract(-view, n, 0.76)).g, MANIFOLD_SKY(refract(-view, n, 0.72)).b);
    float wrap = saturate(dot(n, light) * 0.5 + 0.5);
    float3 colour = own * (through * 0.5 + (0.25 + 0.75 * wrap * wrap) * lightColour * 0.5);

    // The film: thicker at the edge, so its colour runs.
    float film = 0.5 + 0.5 * cos(6.2831853 * (edge * 2.3 + n.y * 0.6));
    colour = lerp(colour, lerp(cool, warm, film) * (0.45 + 0.55 * wrap), 0.18 + 0.5 * edge);

    // Lacquer: the sky, and a studio that is not there: two long soft lamps, and the sun, twice.
    float3 bounce = reflect(-view, n);
    float3 mirror = MANIFOLD_SKY(bounce);
    float strip = smoothstep(0.10, 0.04, abs(bounce.y - 0.42)) * smoothstep(0.75, 0.55, abs(bounce.x));
    strip += smoothstep(0.05, 0.02, abs(bounce.x + 0.35)) * smoothstep(0.1, 0.3, bounce.y) * 0.7;
    float3 h = normalize(light + view);
    float shine = saturate(dot(n, h));
    float sun = pow(shine, 900) * 9 + pow(shine, 60) * 0.5;
    colour = lerp(colour, mirror, saturate(fresnel + 0.12)) + (strip * 0.8 + sun) * lerp(lightColour, 1, 0.5);
    return colour;
}

#endif
