// The work behind the hooks declared in custom.hlsl. Included in every pass
// after lilToon's common code and before the pass itself.
#ifndef WIRENOOK_TOON_INCLUDED
#define WIRENOOK_TOON_INCLUDED

#include "Packages/net.wirenook.assets/Shaders/WirenookSignature.hlsl"

// lilToon leaves the vertex id out of the vertex data where a platform
// cannot supply it (it says so before this file is read). The glitch then
// tells vertices apart by where they are.
#if defined(LIL_NOT_SUPPORT_VERTEXID)
    #define WIRENOOK_VERTEX_ID(input) 0u
#else
    #define WIRENOOK_VERTEX_ID(input) input.vertexID
#endif

float wirenookHash(float2 seed)
{
    return frac(sin(dot(seed, float2(127.1, 311.7))) * 43758.5453);
}

float3 wirenookHash3(float2 seed)
{
    return frac(sin(float3(dot(seed, float2(127.1, 311.7)), dot(seed, float2(269.5, 183.3)), dot(seed, float2(419.2, 371.9)))) * 43758.5453);
}

// The avatar's size against the size it was modelled at, and where the
// renderer stands: the effects are measured in the avatar's own metres, so
// a scaled avatar glitches and signs in proportion.
float wirenookScale()
{
    return max(length(float3(LIL_MATRIX_M._m00, LIL_MATRIX_M._m10, LIL_MATRIX_M._m20)), 1e-5);
}

// A sign's vertex leaves the pivot it is stored at for its place on a board
// that faces the viewer. "The viewer" is the point between the eyes in a
// headset, so both eyes see one board, not two.
void wirenookSign(inout float4 positionOS, float2 place, float2 which)
{
    float scale = wirenookScale();
    float3 pivot = mul(LIL_MATRIX_M, float4(positionOS.xyz, 1.0)).xyz;
    float3 toViewer = lilHeadDirection(pivot);
    float3 level = float3(toViewer.x, 0.0, toViewer.z);
    float away = length(level);
    float3 toward = level / max(away, 1e-4);
    // Unity is left-handed: with the board's face towards the viewer, this is the viewer's right.
    float3 right = cross(toward, float3(0.0, 1.0, 0.0));

    float number = -which.x;
    float show = max(abs(number - _WirenookSign) < 0.5 ? _WirenookSignShow : 0.0,
        max(abs(number - _WirenookSignB) < 0.5 ? _WirenookSignBShow : 0.0,
            abs(number - _WirenookSignC) < 0.5 ? _WirenookSignCShow : 0.0));
    // The layer, and how far out the sign stands, in one number.
    float reach = floor(which.y / 16.0) * 0.01;
    float layer = which.y - floor(which.y / 16.0) * 16.0;
    // Someone standing in the avatar, its wearer above all, would have the
    // board in their face or behind their head. It folds away for them.
    show *= smoothstep(0.45, 0.7, away / scale);

    float3 position = pivot
        + toward * (reach + layer * 0.004) * show * scale
        + (right * place.x + float3(0.0, 1.0, 0.0) * place.y) * show * scale;
    positionOS.xyz = mul(LIL_MATRIX_I_M, float4(position, 1.0)).xyz;
}

// A part's vertex leaves the point it is stored at for its own place, as far
// as its part's amount says.
void wirenookPart(inout float4 positionOS, float2 place, float2 which)
{
    float number = -which.x;
    float4 mine = float4(abs(number - 1.0) < 0.5, abs(number - 2.0) < 0.5, abs(number - 3.0) < 0.5, abs(number - 4.0) < 0.5);
    float3 offset = float3(place.x, place.y, -which.y - 16.0);
    // Two speeds that never line up, and each part out of step with the others.
    // Where a vertex stands across the part puts it out of step too, so each
    // tongue of a flame moves on its own instead of the fire leaning as one.
    float across = dot(offset.xz, float2(13.0, 19.0)) + number * 1.7;
    float2 lean = float2(sin(_Time.y * 6.3 + across), cos(_Time.y * 4.9 + across * 1.3));
    float high = max(offset.y, 0.0);
    offset.xz += lean * _WirenookPartsSway * high;
    // And it leaps: what is above the part's point stretches and settles at
    // two quick rates, about a sixth either way at a lean of 0.1.
    float leap = 0.6 * sin(_Time.y * 11.0 + across * 2.1) + 0.4 * sin(_Time.y * 17.3 + across * 3.7);
    offset.y += high * leap * 1.6 * _WirenookPartsSway;
    positionOS.xyz += offset * dot(mine, _WirenookParts);
}

void wirenookGlitch(inout float4 positionOS, uint vertexID, float glitch)
{
    float amount = saturate(glitch);
    float scale = wirenookScale();
    float3 origin = float3(LIL_MATRIX_M._m03, LIL_MATRIX_M._m13, LIL_MATRIX_M._m23);
    float3 position = (mul(LIL_MATRIX_M, float4(positionOS.xyz, 1.0)).xyz - origin) / scale;

    // Everything is held between ticks and jumps on them. Eased, it would
    // read as wobble; held, it reads as a machine failing.
    float tick = floor(_Time.y * 11.0);

    // Crunch: now and then the whole surface snaps to a coarse grid.
    float crunch = step(1.0 - 0.4 * amount, wirenookHash(float2(floor(_Time.y * 5.0), 17.0)));
    float grid = lerp(0.012, 0.055, wirenookHash(float2(tick, 3.0)));
    position = lerp(position, round(position / grid) * grid, crunch);

    // Tear: level slices of the figure slide sideways, a different set each tick.
    float slice = floor(position.y * 8.0 + wirenookHash(float2(tick, 5.0)) * 8.0);
    float3 roll = wirenookHash3(float2(slice, tick));
    float torn = step(1.0 - 0.25 * amount, roll.x);
    float turn = roll.z * 6.2831853;
    position += float3(cos(turn), 0.0, sin(turn)) * torn * (0.04 + 0.2 * roll.y) * amount;

    // Spikes: a vertex in a few hundred is thrown clear, dragging its triangles with it.
    #if defined(LIL_NOT_SUPPORT_VERTEXID)
        float2 id = floor(positionOS.xy * 613.0) + floor(positionOS.z * 211.0);
    #else
        float2 id = float2(float(vertexID % 4096u), float(vertexID / 4096u));
    #endif
    float3 thrown = wirenookHash3(id + floor(_Time.y * 6.0) * float2(7.31, 3.17));
    float spike = step(1.0 - 0.006 * amount, thrown.x);
    position += normalize(wirenookHash3(id * 1.7 + 0.5) - 0.5) * spike * (0.1 + 0.3 * thrown.y) * amount;

    positionOS.xyz = mul(LIL_MATRIX_I_M, float4(origin + position * scale, 1.0)).xyz;
}

void wirenookVertex(inout float4 positionOS, float2 place, float2 which, uint vertexID)
{
    // A sign's number is stored negative. A mesh without a fourth UV set is
    // handed one of its lower sets in its place, by the graphics API and by
    // optimisers that merge meshes alike. The one negative thing a lower set
    // holds is a hologram's tag, (-thing, -2) in the second (wirenookHologram),
    // and that is neither a sign nor a part: read as one, things 1 to 4 of a
    // mesh that was tagged and had no fourth set were drawn fourteen metres
    // from their bones. No part is stored that deep (a part's is -16, give or
    // take how far across it the vertex is).
    bool tagged = which.y > -2.5 && which.y < -1.5;
    if (which.x < -0.5 && !tagged)
    {
        if (which.y < -0.5)
        {
            wirenookPart(positionOS, place, which);
        }
        else
        {
            // A sign stays whole while the figure behind it falls apart: it is what says why.
            wirenookSign(positionOS, place, which);
        }
    }
    else
    {
        // An accent takes its own glitch as well as the whole surface's.
        float glitch = max(_WirenookGlitch, _WirenookAccentGlitch * _WirenookAccent);
        if (glitch > 0.0) wirenookGlitch(positionOS, vertexID, glitch);
    }
}

void wirenookAccent(inout float3 colour)
{
    float amount = saturate(_WirenookAccentTint.a) * _WirenookAccent;
    if (amount <= 0.0) return;
    float light = dot(colour, float3(0.299, 0.587, 0.114));
    colour = lerp(colour, _WirenookAccentTint.rgb * (0.35 + light), amount);
}

void wirenookSignature(inout float3 colour, float2 uv)
{
    if (_WirenookSignature <= 0.0) return;
    float painted = LIL_SAMPLE_2D(_WirenookSignatureMask, sampler_MainTex, uv).r;
    if (painted <= 0.0) return;
    colour = lerp(colour, wirenookSignatureTurn(colour, _WirenookSignature), painted);
}

// An eight by eight sad face, a row per entry from the top, a bit per pixel from the left.
static const float wirenookSadFace[8] = { 0.0, 36.0, 36.0, 0.0, 0.0, 60.0, 66.0, 0.0 };

void wirenookScreen(inout float3 colour, float2 place, float2 uv1)
{
    if (_WirenookScreen <= 0.0 || _WirenookScreenTile < 0.0) return;
    float2 tile = floor(uv1);
    if (abs(tile.x + tile.y * 4.0 - _WirenookScreenTile) > 0.5) return;
    // Stored one to the right and up, so that the set is never negative (see wirenookVertex).
    float2 at = place - 1.0;

    float2 pixel = floor(saturate(at) * 7.999);
    float row = wirenookSadFace[(int)(7.0 - pixel.y)];
    float lit = fmod(floor(row / exp2(7.0 - pixel.x)), 2.0);

    // Not shaded: a screen is its own light, and has to read in a dark room.
    float3 screen = lerp(float3(0.024, 0.34, 0.96), float3(1.0, 1.0, 1.0), lit);
    // A slow roll of brightness down the screen, as on a tube that has lost its signal.
    screen *= 0.88 + 0.12 * step(0.5, frac(at.y * 3.0 - _Time.y * 0.7));
    colour = lerp(colour, screen, saturate(_WirenookScreen));
}

// Whether a vertex's thing (its second UV set, as (-thing, -2)) is the one
// _WirenookHologram names.
float wirenookHologram(float2 tag)
{
    if (_WirenookHologram < 0.5 || tag.y > -1.5) return 0.0;
    return abs(-tag.x - _WirenookHologram) < 0.5 ? 1.0 : 0.0;
}

// Where a fragment is on the screen, in pixels, from its place in the
// world: the same for both eyes' passes and for a mirror's.
float2 wirenookPixel(float3 positionWS)
{
    float4 projected = mul(UNITY_MATRIX_VP, float4(positionWS, 1.0));
    return floor((projected.xy / projected.w * 0.5 + 0.5) * _ScreenParams.xy);
}

float wirenookHash1(float3 seed)
{
    seed = frac(seed * 0.3183099 + 0.1) * 17.0;
    return frac(seed.x * seed.y * seed.z * (seed.x + seed.y + seed.z));
}

// Smooth noise through space, 0 to 1, one lump to the unit.
float wirenookNoise(float3 at)
{
    float3 cell = floor(at);
    float3 within = frac(at);
    within = within * within * (3.0 - 2.0 * within);
    return lerp(
        lerp(lerp(wirenookHash1(cell), wirenookHash1(cell + float3(1.0, 0.0, 0.0)), within.x),
            lerp(wirenookHash1(cell + float3(0.0, 1.0, 0.0)), wirenookHash1(cell + float3(1.0, 1.0, 0.0)), within.x), within.y),
        lerp(lerp(wirenookHash1(cell + float3(0.0, 0.0, 1.0)), wirenookHash1(cell + float3(1.0, 0.0, 1.0)), within.x),
            lerp(wirenookHash1(cell + float3(0.0, 1.0, 1.0)), wirenookHash1(cell + float3(1.0, 1.0, 1.0)), within.x), within.y),
        within.z);
}

// Sixteen levels of leaving pixels out, in a pattern four pixels square:
// a fragment is kept where what it has is above this.
static const float wirenookDither[16] = { 0.0, 8.0, 2.0, 10.0, 12.0, 4.0, 14.0, 6.0, 3.0, 11.0, 1.0, 9.0, 15.0, 7.0, 13.0, 5.0 };

float wirenookThreshold(float2 pixel)
{
    float2 at = fmod(abs(pixel), 4.0);
    return (wirenookDither[(int)at.y * 4 + (int)at.x] + 0.5) / 16.0;
}

// The utilitarian spectre: someone who works the scene and is not in it.
// The figure in one ink, stage black, the way a one-colour screen draws a
// solid: dots in a square pattern, few where a surface faces the eye, more
// where it turns away or faces the floor, so that its shape is read from
// how dense they are and the room is seen between them. Where it turns
// right away, at the outline, the dots are the signature colour, and that
// and the level marks are all the colour there is: a thin line round the
// figure every twenty centimetres of height, as on a surveyor's staff.
// Nothing moves but the figure, through the marks: it is looked past for
// an evening at a time.
//
// On a figure with curved surfaces the outline is a line as well, found
// from how fast the surface turns away from the eye from one pixel to the
// next, which says how many pixels from the edge a fragment is, so the
// line keeps its width whatever the curve. A faceted figure has no such
// turn within a face, and its outline is the coloured dots alone.
void wirenookSpectralUtility(inout float3 colour, float amount, float3 positionWS, float3 normal, float facing, bool painted)
{
    #if defined(LIL_OUTLINE)
        // The hull an outline is drawn with would be a second, larger shade.
        if (amount > 0.5) discard;
        return;
    #else
        float away = 1.0 - facing;
        float inside = facing / max(fwidth(away), 1e-5);
        float outline = saturate(2.3 - inside);
        float turned = smoothstep(0.5, 0.92, away);

        // The level marks: a line a pixel and a half wide wherever the height is a multiple of 20 cm.
        float height = positionWS.y * 5.0;
        float spread = max(fwidth(height), 1e-5);
        float mark = saturate(1.25 - abs(frac(height) - 0.5) / spread) * saturate((1.0 / spread - 6.0) / 6.0);

        float3 signature = wirenookSignatureColour(_WirenookSignature);
        float3 bright = lerp(signature, float3(1.0, 1.0, 1.0), 0.15);
        float3 ink = float3(0.012, 0.013, 0.019) + signature * 0.014;

        if (amount <= 0.5)
        {
            // An apparition: the figure as it is, under a thin shade, with its outline and the marks on it.
            float shown = saturate(amount * 2.4);
            colour = lerp(colour, ink, 0.3 * shown);
            colour = lerp(colour, bright * 0.9, saturate(max(outline, mark * 0.8) + turned * 0.45) * shown);
            return;
        }

        float2 pixel = wirenookPixel(positionWS);
        // Black paint is a hole here too: cut right through, so a painted face is a face of the room behind.
        if (painted && outline < 0.5) discard;

        // How many of the dots are there: more where the surface turns from the eye, and from the light overhead.
        float tone = 0.3 + 0.34 * away + 0.14 * (0.5 - 0.5 * normal.y);
        bool there = wirenookThreshold(pixel) < tone;
        if (!there && outline < 0.5 && mark < 0.5) discard;

        // Of the dots there are, how many are coloured: another square of the same pattern, set off from the first.
        float coloured = wirenookThreshold(pixel.yx + float2(1.0, 2.0)) < turned * 0.9 ? 1.0 : 0.0;
        colour = lerp(ink, bright * 0.85, coloured);
        colour = lerp(colour, bright * 0.7, mark);
        colour = lerp(colour, bright, outline);
    #endif
}

// A grain to leave pixels out by, with no pattern in it for the eye to
// find: a fragment is kept where what it has is above this. It turns
// over, every pixel in its own time and once in nine seconds, so that what
// is drawn through it shimmers as dust in a beam of light does.
float wirenookGrain(float2 pixel)
{
    return frac(frac(sin(dot(pixel, float2(12.9898, 78.233))) * 43758.5453) + _Time.y * 0.11);
}

// The mist: a vanishing by magic. The figure is cloud, lumps of two sizes
// that drift up through it and curl as they go, pale and thick in places,
// violet and nearly gone in others, and thinning away where the surface
// turns from the eye, so that there is no outline to it at all. Golden
// motes rise through it, four-pointed, and twinkle. How much of the cloud
// is there is how many pixels are kept, by a grain and not a pattern, so
// it is a dust of light more than a surface.
void wirenookSpectralMist(inout float3 colour, float amount, float3 positionWS, float3 toEye, float facing, bool painted)
{
    #if defined(LIL_OUTLINE)
        if (amount > 0.5) discard;
        return;
    #else
        float time = _Time.y;
        float3 drift = float3(time * 0.04, -time * 0.1, time * 0.03);
        // A slow wide lump that pushes the cloud about is what makes it curl.
        float swirl = wirenookNoise(positionWS * 1.9 + drift * 0.6 + 3.0);
        float3 at = positionWS + (swirl - 0.5) * float3(0.24, 0.1, 0.24);
        float wide = wirenookNoise(at * 3.4 + drift);
        float fine = wirenookNoise(at * 10.0 + drift * 2.3 + 7.0);
        float body = smoothstep(0.3, 0.66, wide * 0.6 + fine * 0.4);
        float density = lerp(0.2, 0.88, body) * (0.25 + 0.75 * facing);

        // Motes: a cell in two holds one, somewhere in it; they climb five centimetres a second and sway.
        float3 rising = positionWS * 10.0 + float3(0.25 * sin(time * 0.5 + positionWS.y * 3.0), -time * 0.5, 0.0);
        float3 cell = floor(rising);
        float3 roll = wirenookHash3(cell.xz + cell.y * float2(17.0, 31.0));
        float3 from = frac(rising) - (0.36 + 0.28 * roll);
        float twinkle = pow(saturate(0.5 + 0.5 * sin(time * (0.9 + 1.6 * roll.x) + roll.y * 6.2831853)), 1.5) * step(0.5, roll.z);
        // Four points, upright and level as the eye sees them, on a mote a few centimetres across.
        float3 level = normalize(cross(float3(0.0, 1.0, 0.0), toEye) + float3(1e-4, 0.0, 0.0));
        float2 arm = abs(float2(dot(from, level), from.y));
        float star = saturate(1.0 - arm.x * arm.y * 300.0 - (arm.x + arm.y) * 2.2) * smoothstep(0.45, 0.15, abs(dot(from, toEye)));
        float mote = saturate(star * 1.6) * twinkle;

        // A hole in the paint is a hole in the cloud.
        if (painted) { density = 0.0; mote = 0.0; }

        float3 signature = wirenookSignatureColour(_WirenookSignature);
        float3 thin = lerp(float3(0.46, 0.4, 0.86), signature, 0.2);
        float3 thick = lerp(float3(0.9, 0.86, 1.0), signature, 0.06);
        float3 mist = lerp(thin, thick, body * (0.35 + 0.65 * facing));
        mist = lerp(mist, lerp(float3(1.0, 0.72, 0.26), float3(1.0, 0.96, 0.8), star * star), mote);

        if (amount <= 0.5)
        {
            // An apparition: the figure as it is, with the cloud passing over it.
            colour = lerp(colour, mist, saturate(density * amount * 1.6 + mote));
            return;
        }

        if (wirenookGrain(wirenookPixel(positionWS)) >= max(density, mote)) discard;
        colour = mist;
    #endif
}

// A spectre. Whatever the surface was, it is now light of the signature
// colour: a faint fill, bright where the surface turns away from the eye,
// in bands that climb. The fragment is thrown away on every other pixel
// where that light is weak, which is all the transparency an opaque pass
// has, and kept everywhere at the silhouette, so the outline stays whole.
//
// That is the first of the looks a spectre has (_WirenookSpectralLook),
// and the one a hologram of one thing is always drawn in; the others are
// above.
void wirenookSpectral(inout float3 colour, float3 positionWS, float3 normalWS, float3 smoothNormalWS, float2 tag, float2 uvMain)
{
    float spectral = max(_WirenookSpectral, wirenookHologram(tag));
    if (spectral <= 0.0) return;

    float3 toEye = normalize(_WorldSpaceCameraPos - positionWS);
    // A pass that was not given a normal faces the eye everywhere.
    float facing = dot(normalWS, normalWS) > 0.0 ? saturate(abs(dot(normalize(normalWS), toEye))) : 1.0;

    if (_WirenookSpectral > 0.0 && _WirenookSpectralLook > 0.5)
    {
        // These go by the surface as it is modelled: a normal map's grain would roughen their lines.
        if (dot(smoothNormalWS, smoothNormalWS) > 0.0) facing = saturate(abs(dot(normalize(smoothNormalWS), toEye)));
        float3 ground = LIL_SAMPLE_2D(_MainTex, sampler_MainTex, uvMain).rgb;
        bool painted = max(ground.r, max(ground.g, ground.b)) < 0.02;
        float3 shape = dot(smoothNormalWS, smoothNormalWS) > 0.0 ? normalize(smoothNormalWS) : normalize(normalWS + float3(0.0, 1e-5, 0.0));
        if (_WirenookSpectralLook > 1.5) wirenookSpectralMist(colour, saturate(spectral), positionWS, toEye, facing, painted);
        else wirenookSpectralUtility(colour, saturate(spectral), positionWS, shape, facing, painted);
        return;
    }

    float rim = pow(1.0 - facing, 2.2) * 1.25;

    // Nine bands to the metre, climbing twelve centimetres a second.
    float along = frac(positionWS.y * 9.0 - _Time.y * 1.08);
    float band = 1.0 - 0.45 * smoothstep(0.25, 0.5, abs(along - 0.5));
    float light = (0.22 + rim) * band;

    // Paint that is black is a hole, and a hole gives no light: without
    // this a mask whose eyes and mouth are painted on would be a blank
    // plate, and one could not be told from another. Its pixels are left
    // out or left dark like any other weak ones, so it is still seen through.
    float3 paint = LIL_SAMPLE_2D(_MainTex, sampler_MainTex, uvMain).rgb;
    if (max(paint.r, max(paint.g, paint.b)) < 0.02) light = 0.0;

    // Where this fragment is on the screen, in pixels, from its place in
    // the world: the same for both eyes' passes and for a mirror's.
    float4 projected = mul(UNITY_MATRIX_VP, float4(positionWS, 1.0));
    float2 pixel = floor((projected.xy / projected.w * 0.5 + 0.5) * _ScreenParams.xy);
    float odd = fmod(abs(pixel.x + pixel.y), 2.0);
    if (spectral > 0.5 && odd > 0.5 && light < 0.6) discard;

    colour = lerp(colour, wirenookSignatureColour(_WirenookSignature) * light * 1.6, saturate(spectral));
}

#endif
