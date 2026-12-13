// What going incoherent looks like, for any shader to use.
//
// _UdonIncoherence is a global from 0 (everything agrees) to 1. VRChat lets a world set only globals
// named _Udon*, hence the name; anywhere else, Shader.SetGlobalFloat does. An avatar cannot set a
// global, so each shader of this kit also has an _Incoherence of its own, and takes the greater.
//
// None of it is random from frame to frame. Each effect holds what it drew for a beat and then
// draws again: that is what a picture made anew for every few frames looks like, and it is easier
// on the eyes than noise at ninety frames a second.
#ifndef WIRENOOK_COHERENCE_INCLUDED
#define WIRENOOK_COHERENCE_INCLUDED

float _UdonIncoherence;

// Four other things a place may run on, and how much of each is cut off, from 0 (none) to 1. What
// they are is up to the place: in the world this was made for they are power, water, translation
// and attention. A line of the kit can be one of them, and then goes dead as it is cut off.
float4 _UdonFaults;

float CoherenceLoss(float own)
{
    return saturate(max(own, _UdonIncoherence));
}

float CoherenceHash(float n)
{
    return frac(sin(n * 12.9898) * 43758.5453);
}

float3 CoherenceHash3(float3 p)
{
    p = float3(dot(p, float3(127.1, 311.7, 74.7)), dot(p, float3(269.5, 183.3, 246.1)), dot(p, float3(113.5, 271.9, 124.6)));
    return frac(sin(p) * 43758.5453) * 2 - 1;
}

// The number of the beat it is, at so many a second. It wraps, so that sines of it stay exact.
float CoherenceBeat(float perSecond)
{
    return fmod(floor(_Time.y * perSecond), 4096);
}

// Three smooth noises at once, about -1 to 1, one unit to a cell.
float3 CoherenceNoise(float3 p)
{
    float3 cell = floor(p), f = p - cell;
    f = f * f * (3 - 2 * f);
    float3 a = lerp(lerp(CoherenceHash3(cell), CoherenceHash3(cell + float3(1, 0, 0)), f.x),
                    lerp(CoherenceHash3(cell + float3(0, 1, 0)), CoherenceHash3(cell + float3(1, 1, 0)), f.x), f.y);
    float3 b = lerp(lerp(CoherenceHash3(cell + float3(0, 0, 1)), CoherenceHash3(cell + float3(1, 0, 1)), f.x),
                    lerp(CoherenceHash3(cell + float3(0, 1, 1)), CoherenceHash3(cell + float3(1, 1, 1)), f.x), f.y);
    return lerp(a, b, f.z);
}

// Boil: a surface that is nearly what it was. Add it to where a texture is looked up, in metres.
// Eight draws a second, of a drift half a metre across.
float3 CoherenceBoil(float3 world, float loss)
{
    return CoherenceNoise(world * 1.7 + CoherenceBeat(8) * 17.31) * 0.22 * loss * loss;
}

// Slip: corners forget where they are, patch by patch, and snap to a coarse grid. World space; add
// it to a corner. Corners in one place slip together, so a mesh stays shut.
float3 CoherenceSlip(float3 world, float loss)
{
    float beat = CoherenceBeat(6);
    float3 patch = floor(world * 0.7 + 0.5);
    float caught = step(1 - loss * 0.4, CoherenceHash(dot(patch, float3(3.1, 17.7, 41.3)) + beat * 7.7));
    float grid = 7 - 4 * loss;
    float3 snapped = floor(world * grid + 0.5) / grid;
    return (snapped - world + CoherenceHash3(floor(world * 23 + 0.5) + beat) * 0.05 * loss) * caught;
}

// Mistake: a colour read from the wrong place. Blocks of a surface take the colour the palette
// would have had a few entries on: the channels change places.
float3 CoherenceMistake(float3 colour, float3 world, float loss)
{
    float3 block = floor(world * float3(2, 5, 2));
    float pick = CoherenceHash(dot(block, float3(5.3, 1.7, 9.1)) + CoherenceBeat(3) * 3.3);
    if (pick > loss * 0.16) return colour;
    return pick < loss * 0.05 ? colour.gbr : pick < loss * 0.11 ? colour.brg : 1 - colour;
}

#endif
