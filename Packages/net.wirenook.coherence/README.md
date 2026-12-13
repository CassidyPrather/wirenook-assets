# Wirenook Coherence Works

Machines, shaders and placeholder lore for one idea: a place stays the same
place from one moment to the next because something is making sure of it, and
that something is plumbing. It is generated, sent down lines, stepped down,
and shared out, and when it runs short you can see it.

Nothing here needs VRChat, or anything but Unity 2022.3's built-in render
pipeline. The [wirenook.net world](https://github.com/CassidyPrather/wirenook-world)
uses it for its infrastructure; it is meant for other projects too.

![The works, running](../../docs/coherence/running.jpg)
![The same, a moment after somebody put a hand in front of the witness](../../docs/coherence/failing.jpg)

## The lore (a placeholder)

**This section is a draft by Claude, for Cassidy to keep, change or throw
away.** Nothing in the code depends on it.

Things are only themselves by agreement. Left alone, a wall is *mostly* where
it was and *nearly* the colour it was; every few frames it is drawn again from
memory, and memory is cheap. Coherence is what makes the new wall the same
wall. It does not occur naturally in useful amounts.

**Generation.** Coherence is made by being looked at, properly, by more than
one party. A *Quorum* has three witnesses on three rings, watching one thing
from every side. While all three report the same thing, there is one, and the
surplus certainty is drawn off at the feet. What the thing is does not matter,
and asking makes the witnesses look at you. A *Witness* on its own legs is
the smallest generator there is. It has nobody to disagree with, so it is
always sure, and you should not rely on it.

**Storage.** A *Keep* holds a moment that has already been agreed on. It can be
let out later, when things are less clear. It comes out slightly old.

**Transmission.** A line carries agreement from where there is plenty to where
there is none. It must not be looked at on the way: an onlooker takes a share.
Hence the *Hush*, a stack of discs a line goes through, and the *Pylon*,
which holds its line in the middle of a ring and does not touch it. A line's
pulses are all the same size and the same way apart. If they are not, go
indoors.

**Redistribution.** At the far end there is too much, and a room that is too
coherent cannot change at all: doors in it are walls. The *Moderator* steps it
down through three cubes which do not quite agree about which way is up. The
*Usher* shares out what is left, six ways. A room takes its share from an
*Outlet*; a *Hatch* is how you get to the line if it does not.

**Measurement.** A *Concordometer* has two needles, one for each opinion. While
they lie on top of each other there appears to be one.

**Failure.** What was one thing becomes several, politely taking turns. Surfaces
boil: not noise, but a fresh, confident guess eight times a second. Blocks of
the picture arrive from elsewhere in it. A *Seep* is what collects under a
leak, and a *Rip* is where nobody has decided what goes there. Things that
were there all along, but were outvoted, become visible.

## The machines

Each is one mesh, in `Prefabs/`, and all of them but
the last two share one material.

| Prefab | What it is | Size |
| --- | --- | --- |
| `quorum` | Generator: three turning rings with a witness on each, and what they watch | 3.4 m tall |
| `witness` | Generator, small: a lens on three legs; looks towards -Z | 1.6 m tall |
| `keep` | Storage: a jar with a moment in it | 1.9 m tall |
| `pylon` | Transmission: three legs and a ring; the line crosses at 4.6 m, along Z | 5.4 m tall |
| `hush` | Insulator, to stand a line on | 0.9 m tall |
| `moderator` | Step-down, two bushings and three cubes | 2.6 m tall |
| `usher` | Street cabinet, six ways out | 1.7 m tall |
| `outlet` | Wall plate with an iris; its back is at z = 0 | 0.36 m across |
| `hatch` | Lid, flush with the floor | 1 m across |
| `concordometer` | Dial on a post, read from -Z | 1.3 m tall |
| `line`, `line-bend`, `line-end` | Two metres along Z; a quarter turn from +Z to +X, a metre each way; a cap | 0.12 m thick |
| `seep` | What grows under a leak (`Rip` material) | 0.75 m tall |
| `manifold-3`, `manifold-4`, `manifold-5` | What turns up when coherence is low: a Calabi–Yau manifold, turning (`Manifold` material) | 1 m across |
| `rip` | A tear, seen from both sides (`Rip` material) | 2 m tall |

## Making it fail

One number does it, from 0 (everything agrees) to 1:

```csharp
Shader.SetGlobalFloat("_UdonIncoherence", 0.4f);
```

The name is what it is because VRChat lets a world set only globals that start
`_Udon`. An avatar may set no global at all: animate the material's own
`_Incoherence` instead. Each shader uses whichever is greater.

Lines can carry something else. `_UdonFaults` is a `Vector4` saying how much of
four other supplies is cut off, and a line made with `KitShape.Supply` 1 to 4
goes dark with its own. The wirenook.net world has power, water, translation
and attention there.

## The techniques

`Shaders/Coherence.cginc` is the part to take for shaders of your own. The
aim is the look of a picture *made* again every few frames, by something that
does not remember exactly. That is different from noise, and the difference is
mostly time: every effect holds what it drew for a beat, then draws again.

| Function | What it does | Use it on |
| --- | --- | --- |
| `CoherenceBoil` | A drift half a metre across, drawn anew eight times a second | Where a texture is looked up |
| `CoherenceSlip` | Moves whole blocks of a mesh aside, some of the time | Corners, in the vertex shader |
| `CoherenceMistake` | Gives some blocks a colour nobody chose | The colour, last |
| `CoherenceBeat`, `CoherenceHash`, `CoherenceNoise` | What those are made of | |

**`Wirenook/Coherence/Kit`** runs a machine with no script, animator or bone:
each corner of the mesh says which point and axis it turns about and how fast,
and how far along a line it is, so that pulses run through pipes. It works on
a phone. Such a mesh must have all three texture coordinates, and may not be
batched.

**`Wirenook/Coherence/Rip`** shows what is behind a shape, wrongly: in blocks
taken from elsewhere on the screen, in columns that are one pixel stretched
downwards, and with the colours apart. On a desktop it reads the screen back
(a `GrabPass`, one however many Rips there are). A phone cannot, and draws the
same shapes in colours of its own.

### The manifolds

`Manifold.cginc` turns the surface z1^n + z2^n = 1 in the four real dimensions it lives in, and
drops the fourth. The mesh holds all four: the real parts of z1 and z2 in the position's x and z,
the imaginary parts in the second texture coordinate. Nothing is bent, so it needs no blendshapes
and no animation; `_Rate` and `_Second` are how fast it turns in two planes that hold the fourth
dimension. `ManifoldCorner` works out the normal as well, exactly, from where a corner is.

`ManifoldGloss` is the finish: glass, a film and lacquer, with a studio's lamps reflected in it. The
film runs between two colours you give it (`_Warm`, `_Cool`), so it stays in a palette. It
reflects the reflection probe, or whatever you define `MANIFOLD_SKY(d)` as before including it.

To have one on an avatar, where the mesh has to be skinned and the shader has to be one that
Quest allows, use the blendshapes of `net.wirenook.assets` (`CalabiYau.Moving`) instead.

## Making more

`KitShape` (editor only) builds such meshes: say `In` what colour, `Turning`
about what, then add boxes, prisms, hoops, struts, balls and lines.

```csharp
var shape = new KitShape();
shape.In("#242949").Box(Vector3.up * 0.5f, Vector3.one);
shape.Turning(Vector3.up * 1.4f, Vector3.up, 0.1f);          // a turn in ten seconds
shape.In("#73f4ff", 1f).BallFrame(Vector3.up * 1.4f, 0.3f, 0.02f);
shape.Still();
shape.Save("Assets/My Machine.asset");
```

`Editor/CoherenceKit.cs` is every machine above. After changing one, run
**Tools > Wirenook > Build Coherence Kit**. Meshes keep their identity, so
whatever uses them goes on doing so.

## Licence

AGPL-3.0-or-later with the VRChat and Unity linking exception, as the rest of
this repository. Everything in this package was made for it; nothing is
third-party.
