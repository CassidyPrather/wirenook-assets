# Wirenook Assets

The shared base for wirenook.net VRChat avatar packages: one palette, two
materials, a set of menu icons, a few sound effects, and the editor helpers
the other packages build their prefabs with. It follows the style guide at
<https://wirenook.net/style/>.

Package: `net.wirenook.assets`. Needs the VRChat Avatars SDK 3.10.6 or
newer, [Modular Avatar](https://modular-avatar.nadena.dev/) and
[lilToon](https://lilxyzw.github.io/lilToon/).

A second package lives here too, and needs neither the SDK nor the first:
[`net.wirenook.coherence`](Packages/net.wirenook.coherence/README.md), machines
and shaders for a place whose agreement with itself is plumbed in, and what it
looks like when that fails.

## Why one shared set

VRChat ranks avatars on material slots, meshes and texture memory. Props
that each bring their own materials add up quickly. Every wirenook prop
instead maps its faces onto the same small swatch texture and uses the same
material assets, so however many of them land on an avatar they collapse
into one or two material slots when the avatar is optimised at build time,
with nothing to atlas.

## What is in it

| Folder | Contents |
| --- | --- |
| `Textures/` | `wirenook-palette.png`: the site's colours as a grid of solid swatches, with `wirenook-palette-emission.png` marking the row that glows and `wirenook-palette.json` mapping swatch names to UVs. Source: `wirenook-palette.toml`. |
| `Materials/` | `wirenook` (opaque lilToon, palette-coloured, glow row emissive) and `wirenook-glow` (additive and unlit, for beams and halos). |
| `Icons/` | 211 menu icons, 256 px, each an SVG with its PNG export: one for each thing a menu can say. See `Icons/README.md`. |
| `Sounds/` | Twenty-six short effects (`pop-in`, `pop-out`, `click`, `chime`, `portal`, `megaphone`, `ping`, `bonk`, `poof`, `collect`, `unplug`, `plug`, `sizzle`, `frost`, `splash`, `whoosh`, `boing`, `nom`, `dice`, `pause`, `resume`, `rattle`, `unlock`, `thud`, `plank`, `seal`), all at one loudness, and three written to loop: `buzz`, a quiet computer whine, `crackle`, a small fire, and `hum`, a low drone four seconds long. Every one is cut from CC0 recordings. |
| `Shaders/Toon/` | `Wirenook/lilToon`: lilToon with three additions, as a lilToon custom shader. See [The shader](#the-shader). |
| `Prefabs/` | `Wirenook Signature`: the dial for the colour its wearer chooses. See [The signature colour](#the-signature-colour). |
| `Runtime/` | `WirenookFeature`, which marks and describes an optional avatar feature for upload tooling; `WirenookHandGrip`, which marks where a hand-held prop sits in a hand, when it is held and how the fingers close on it; and `WirenookHandClaim`, by which a feature says it uses a hand's gestures as buttons while one of its parameters is on, so that an avatar can keep its face still for that hand. All are editor-only and stripped from uploads. |
| `Generated/Manifolds/` | `calabi-yau-3`, `-4` and `-5`: the picture of a Calabi–Yau manifold as mesh assets, a metre across, in the palette's UVs. See [The manifolds](#the-manifolds). |
| `Editor/` | The helpers listed below. |

### Editor helpers

- **`ControllerBuilder`** builds an animator controller from code and
  keeps its GUID across rebuilds, with the clips stored inside it.
- **`FeaturePrefab`** edits a drop-in prefab in place and adds the Modular
  Avatar wiring (merge animator, parameters, menu items, bone proxy).
- **`PopToggle`** is the house toggle: a prop pops in with overshoot and
  shrinks away by scaling a bone. Renderers stay on, so an optimiser can
  merge every prop into one mesh. `FeaturePrefab.Merge` leaves each scaled
  bone resting at the scale its layer starts it at, so props are hidden
  for viewers who block the avatar's animations too.
- **`WirenookPlatform`** says which platform a build is for (the editor's
  build target, or one a build is told to pretend), and the build plugin
  turns the same prefab into an Android or iOS avatar: objects marked
  `WirenookPcOnly` are left out with their parameters kept, hidden UV
  tiles are cut from the mesh, materials become VRChat's mobile shaders,
  and audio sources, lights and colliders go. `FeaturePrefab.Describe(..., pcOnly: true)` marks
  a feature that cannot work there.
- **`ToonMaterial`** is the single lilToon configuration all materials
  start from: no minimum brightness, UV tile discard on the second UV set,
  and lilToon's Clipping Canceller switched on for the project. It also
  makes a surface mark the stencil where it is drawn (see below).
- **`SignMesh`** builds a sign: flat artwork in palette colours, with
  block capitals from a five by seven pixel face, that the shader turns to
  face each viewer. **`WirenookPalette`** looks swatches up by name.
- **`OnePieceProp`** rebuilds a prop model as one plain mesh, for a prop
  that is left in the world by an avatar with no material slots to spare.
- **`ShapeMesh`** makes a skinned mesh in code out of flat-coloured
  shapes, a bone to each thing: boxes, rings, balls, faces, and `Sheet`, a
  curved surface through a grid of points, shaded smoothly and seen from
  both sides.
- **`CalabiYau`** draws [the manifolds](#the-manifolds).
  `RigidProp` gives every bone's faces a mesh of their own, which is a
  slot each; this folds up to four parts into the root's mesh, each
  collapsed to its bone, and the shader unfolds them by the amounts in
  `_WirenookParts`. A part can then only grow from its point and shrink
  back: it cannot move or turn. PC only, since no mobile shader unfolds
  anything.
- **`StateBuilder.SpeedFrom`** and **`TransitionBuilder.StartAt`**: a
  state whose clip runs at a rate held in a parameter, backwards below
  zero, and a transition that enters a state partway through. Together
  they make a bar that fills and drains (the skill checks of net.wirenook.contacts).
- **`FeaturePrefab.AvatarMaterials`** gives a feature a stand-in for every
  renderer on the avatar (`WirenookAvatarMaterials`). Material properties
  animated on it are given, at build time, to each renderer that has a
  material with the property, so a drop-in prefab can change how the whole
  avatar is drawn without knowing its renderers.
- **`FeaturePrefab.AvatarRenderers`** gives a feature the blunter
  stand-in (`WirenookAvatarRenderers`): whatever is animated on it is
  given to every renderer on the avatar, whatever its materials. Whether
  a renderer is enabled (the invisible switch of
  `net.wirenook.adventure-tools` is the one feature that animates that),
  a material for every slot, and material properties. An optimiser will
  not merge meshes whose materials are animated, so a stand-in can mark
  its material swaps as for Android and iOS only, where no shader can be
  made to look like something else by a property; a PC build drops them.
  It can also leave the whole avatar undrawn as it rests, for one that
  is hidden from most people (`restHidden`); `WirenookRenderers.DrawAtRest`
  undoes that on a built copy, for a picture.
  A stand-in can also name the material a spectre is drawn with on
  Android and iOS (`spectre`).

  **No renderer of the figure is ever switched off in a built avatar.**
  VRChat does not run somebody else's animator while none of the
  avatar's renderers is in view, and a renderer that is switched off
  never is: an animator that switched every renderer off would stop there
  and never switch them on again. So the clips that hide the figure say
  so in `WN/Drawn` (0 not at all, 1 as it is, 2 a spectre, 3 an
  apparition), and once the optimiser has merged what it will,
  `WirenookRenderers.StayOn` turns their switching into materials, slot
  by slot: `nothing` (VRChat's additive particle shader with a black
  texture: no colour, no depth, no shadow, allowed on mobile), the
  renderer's own, or on mobile the spectre's. Until then they switch the
  renderers, so that the optimiser, which merges only meshes animated
  alike and none whose materials are animated, sees them alike. An avatar
  that rests undrawn rests switched on with `nothing` in every slot.
- **`WirenookSwatches`** on an avatar's root names the avatar's own
  material and where some palette swatches are painted on its texture.
  A renderer marked **`WirenookPaletteDrawn`**, whose mesh is coloured by
  the palette, is then moved onto those texels and that material at build
  time (`PaletteProps`), so that joined to the avatar's mesh it shares its
  slot instead of adding one. A prop that uses a swatch the avatar has not
  painted keeps its own material, and the build says so. The affliction
  tracker of net.wirenook.adventure-tools is drawn that way on the robot
  of cass-avatar.
- **`WirenookJoinAvatarMesh`** on one skinned mesh lets the build merge
  it into the avatar's own mesh, as a feature's `joinAvatarMesh` does for
  all of the feature's meshes: for a feature whose other meshes stand in
  the world and must stay apart. Merged, it is drawn when the avatar's
  body is, so it suits what the wearer alone sees about their own hands
  (world-sync's placer marks its aim and its button so).
- **`WirenookApart`** on a renderer says it is not part of the wearer's
  figure: something set down in the world, or shown to an audience of
  its own. The blunter stand-in leaves it alone, so an invisible wearer
  keeps what they have left standing (a campfire, a course of shapes,
  the zone markers of `net.wirenook.adventure-tools`), and what it draws
  is then its feature's own business. On an object with no renderer of
  its own, with `withChildren` set, it marks every renderer below: the
  anchors and placers of `net.wirenook.world-sync` mark what is built on
  them that way, so a feature that sets a thing down through one need
  not think of it. Material properties given through
  `WirenookAvatarMaterials` (the signature colour) still reach a marked
  renderer; the ones that draw the figure as a spectre
  (`_WirenookSpectral` and `_WirenookSpectralLook`) do not.
  `WirenookRenderers.Apart` lists the ones the last build found, for a
  check that runs after the marks are gone. Something that is carried
  for part of the time and left standing for the rest (a lantern) is
  marked all the same, and its feature has to hide it with the figure
  while it is carried.
- **`SpectralLook`** names the looks a spectre has (see
  `_WirenookSpectralLook` below) and says who chooses. An animation that
  draws a spectre animates the look beside `_WirenookSpectral`, through
  the same stand-in. One that leaves it at `SpectralLook.Default` is
  given the avatar's own look by the build: the number on a
  **`WirenookSpectralLook`** on the avatar's root, or the hologram when
  there is none. One that names another keeps it, on any avatar (the
  vanishing act of `net.wirenook.party-tricks` is always the mist).
- **`WirenookFreeHead`** on an avatar's root says its humanoid head bone
  carries nothing, and names the bone that carries the head people see.
  The build then sends everything features attach to the head (Modular
  Avatar bone proxies) to that bone. **`WirenookBoneTarget`** beside a
  VRChat constraint points it at one of the avatar's humanoid bones at
  build time, which a drop-in prefab cannot do for itself; one that
  would move the head of a rig without the mark is left out, with a
  warning. Together they are how a feature moves a wearer's voice
  (VRChat puts it at the head bone) without moving their head.
- **`WirenookSignature`** is the signature colour: the parameter, the
  material property, the mask and the layer. See
  [The signature colour](#the-signature-colour).
  **`FeaturePrefab.SyncedFloat`** declares a synced amount and
  **`FeaturePrefab.MenuRadial`** puts a dial for one in the menu.
- **`WirenookReplaces`** on a feature's root names other features, by
  id, that it stands in for; a build that has it leaves those out, with
  their parameters kept. For an avatar made from another avatar, which
  cannot take off what that one carries.
- **`WirenookAway`**, **`WirenookAfk`** and **`WirenookAfkChoice`**: the
  three ways an avatar shows its wearer is away (a nap, a crash, a
  vanishing; they live in `net.wirenook.locomotion` and
  `net.wirenook.party-tricks`) have their menu switch, their flavour
  names and the hand-over of the body from tracking in common here. A
  feature's root says which flavour it is; an avatar's root may say
  which one it wants, with a second choice for Android and iOS, and the
  build then leaves the others out with their parameters kept.
- **`WirenookSignals`** names the animator parameters that mean the same
  thing in every package: `WN/Away`; `WN/Unseen`, the invisible switch;
  `WN/Hidden`, `WN/Spectral` and `WN/Muted`, which a feature that
  decides who sees and hears the wearer writes on each viewer's client
  for itself; and `WN/Vanished`, which a trick that makes the wearer
  vanish writes the same way. Nothing but the invisible switch's layer
  hides the figure, so a build in which a clip writes `WN/Vanished` and
  no transition reads it stops and says so.
- **`HandGrip`** fits hand-held props to an avatar from its finger bones.
- **`HandPoses`** closes a hand round what it holds. A feature marks its
  grip (`WirenookHandGrip`) with when the prop is in the hand (`held`: a
  bool that is on, an integer with a value, or several together) and how
  far the fingers, the index finger and the thumb close. The build then
  gives each hand two layers in the Gesture playable layer: one holds a
  pose per prop, masked to that hand's fingers and resting at no weight;
  the other raises it and hands the fingers from tracking to animation
  for as long as something is held. One state machine per hand decides,
  so two tools cannot disagree, and a new prop gets its pose by being
  described.
- **`WirenookSounds`** gives a feature one audio source and plays clips on
  it from animator states, all at one volume. Its `Gain` is the one number
  that makes every sound louder or quieter. A source made with it is
  marked `WirenookSharedSound` unless told otherwise, and an avatar build
  keeps one such source for all its features and points every sound at
  it: VRChat ranks an avatar on how many sources it carries. Two cues
  that land together cut one another off, so a source that stands in the
  world or plays a loop is made with `shared: false` and kept.
- **`FeatureTags`** (in `Runtime/Core`, engine-free and unit-tested) turns
  the features on an avatar into VRChat's tag list: required tags first,
  then features by priority, within the ten-tag limit.
- **`WirenookImportRules`** applies import settings by file name to
  palettes, menu icons and prop models in any `net.wirenook.*` package.

### The manifolds

The picture everyone knows of a Calabi–Yau manifold is the surface
z1^n + z2^n = 1 in two complex dimensions, which for n = 5 is a
two-dimensional slice of the quintic threefold, drawn in three dimensions
the way Andrew Hanson first drew it: the real parts of z1 and z2 lie flat
and up is their imaginary parts, mixed at an angle. It is n x n patches,
each the same square of parameters turned through one of n angles in z1
and one of n in z2. With n = 4 it is the same slice of a K3 surface, and
with n = 3 of a torus.

- `CalabiYauCurve` (`Runtime/Core/`, no Unity in it, tested headless) is
  the arithmetic: the two coordinates of a point of a patch, the point
  in three dimensions, and the point in the four it lives in (`Four`),
  with the picture's four directions (`Axes`: the three it is drawn
  along and the one it leaves out) and a turn in any plane of the four
  (`Turned`, `Parts`).
- `CalabiYau.Shape` is the surface, sized and centred, with one normal
  for each place however many patches meet there, so it shades without
  seams. `CalabiYauOptions` chooses the power, the angle, how finely it
  is cut, its size, and the palette's swatches the patches take in turn.
- `CalabiYau.Add` adds it to a `ShapeMesh`, on a bone, for something an
  avatar sets down or carries (the wirenook bot's
  `wirenook-manifolds` in the avatar repository does).
- `CalabiYau.Mesh` makes a mesh of its own, and `Tools > Wirenook > Assets
  > Rebuild Manifolds` writes three of them to `Generated/Manifolds/`
  (n = 3, 4, 5; 10 by 14 faces a patch, so 5,040, 8,960 and 14,000
  triangles with both sides). Put one on a `MeshRenderer` with the
  `wirenook` material, or any that reads the palette, in a world or on a
  prop that stands still.

The picture is one shadow of a surface that lives in four dimensions,
and turning it round shows that one shadow from every side. Turning the
surface in a plane that holds the fourth direction changes the shadow
itself: what was hidden comes into view, and the surface flows through
itself. `CalabiYau.Moving` is the surface under such a turn
(`CalabiYauOptions.From` and `To` name the plane, hidden towards up
unless told otherwise, which is the mixing angle swept; `Plane` takes
any other). Every point is then at still + cos(angle) ahead +
sin(angle) aside, so the turn is two blendshapes whose weights follow
the cosine and the sine, moved up into 0 to 100 (`Weights`, and
`Curves` for a clip that loops without a seam): exact at every angle,
with no shader of its own. The normals go the same way, and are exact
too in a plane of the hidden direction and one the picture is drawn
along. `CalabiYau.Add` with two shape names puts such a surface in a
`ShapeMesh` (whose `Sheet` takes blendshapes that move it, `SheetMove`),
and `CalabiYau.Mesh(options, moving: true)` makes a mesh with them for
a skinned renderer. With both shapes at no weight the mesh is no
picture of the surface, so whatever draws it rests at the weights of an
angle. It is sized in four dimensions, where a turn changes no length,
so no point comes farther out than `Radius` at any angle. The three
kept assets stand still and have no shapes.

Both sides are geometry, since the shared material draws one. Nothing
here is anyone's asset: the surface is computed, and the colours are the
palette's.

### Conventions for props

A prop model is a skinned mesh with a small armature, exported to a
package's `Models/` folder with its materials named `wirenook` and
`wirenook-glow`. Its root bone sits at the hold point. `tools/blender/`
has the Blender library the props are built and validated with.

### The shader

`ToonMaterial.Configure` sets materials up on `Wirenook/lilToon` (and
`Hidden/Wirenook/lilToonOutline` where there is an outline): lilToon's
opaque shader with this package's hooks compiled in, through lilToon's own
custom shader mechanism (`Shaders/Toon/*.lilcontainer`, `custom.hlsl`,
`custom_insert.hlsl`). Everything lilToon does, its inspector included, is
unchanged. Three properties are added, all resting at nothing:

- **`_WirenookGlitch`** (0 to 1) corrupts the mesh in the vertex stage:
  level slices torn sideways, the surface snapped to a coarse grid in
  bursts, a few vertices thrown out as spikes, re-rolled eleven times a
  second and held in between. Measured in the avatar's own metres, so a
  scaled avatar glitches in proportion.
- **`_WirenookScreen`** (0 to 1) draws a blue error screen with a sad face
  on the faces of one UV discard tile (`_WirenookScreenTile`), unlit.
  Where on the screen a point is comes from the third UV set, which the
  avatar's importer writes. cass uses it for its eyes.
- **`_WirenookParts`** holds four amounts, and grows part 1 to 4 of a
  one-piece prop (`OnePieceProp`) out of its point by that much.
  **`_WirenookPartsSway`** leans the parts to and fro, more the higher
  above its point a vertex is, so a flame's tips move and its foot does
  not.
- **`_WirenookSignature`** (0 to 1) turns the hue of the texels
  `_WirenookSignatureMask` is white on: the colour the wearer chose.
  See [The signature colour](#the-signature-colour).
- **`_WirenookSpectral`** (0 to 1) draws the surface as a spectre: light
  in the signature colour, brightest at the silhouette, in bands that
  climb, with every other pixel left out away from the silhouette so
  that what is behind shows through (the passes are opaque; nothing is
  blended). What an avatar is drawn as for the few who may see it while
  most cannot. One thing of the texture is kept: paint that is black
  (below 0.02 in every channel) is a hole and gives no light, so eyes and
  a mouth painted on a mask as holes are still there on its spectre.
- **`_WirenookSpectralLook`** (a whole number) says which look a spectre
  has, for a surface `_WirenookSpectral` draws as one. 0 is the hologram
  above, and the default. 1 is the utilitarian one, for someone who works
  a scene and is not in it: the figure in dots of stage black, denser
  where a surface turns away, the dots at its outline in the signature
  colour, and a thin level mark of that colour round it every 20 cm of
  height; nothing in it moves. 2 is the mist, for a vanishing by magic: a
  dust of pale cloud that drifts up through the figure and thins to
  nothing at its edges, with golden four-pointed motes that rise and
  twinkle. Half way (an apparition) each is laid over the figure as it
  is. All three leave pixels out and blend nothing, and in looks 1 and 2
  the hull an outline is drawn with is left out altogether. A hologram
  of one thing (`_WirenookHologram`) is always look 0. Android and iOS
  have none of this: a spectre there is one swapped material.
  `Assets/Validation/Editor/SpectrePreview.cs` of cass-avatar renders a
  variant in every look.
- **`_WirenookHologram`** (a whole number; 0 for none) draws as a spectre
  only the vertices whose second UV set is (-n, -2), n being the number:
  one thing of a mesh that holds several, such as the one a placer has in
  hand. `Hologram.Tag` writes those UVs, from the bone each vertex mostly
  follows, into a copy of the mesh.
- **`_WirenookSign`** and **`_WirenookSignShow`** unfold a sign
  (`SignMesh`): geometry whose vertices all rest at one pivot and carry
  their place on the sign in the third UV set, and in the fourth the
  sign's number and, packed into one value, its layer and how far out it
  stands. The shader stands the sign that far from the pivot towards the
  viewer and faces it to them (to the point between the eyes in a
  headset), and folds it away for anyone standing inside the avatar.
  There are three such pairs (`_WirenookSign`, `_WirenookSignB`,
  `_WirenookSignC`), each showing one number at a time: the first is for
  what the wearer is doing (away, busy), the second for what is happening
  to the avatar (reactions), the third for what a tool has to say.
  Features that share a pair take turns; the pairs do not wait on each
  other. Numbers in use: 1 the AFK window (party-tricks), 10 to 22 the
  contact reactions (contacts). A sign's number is stored negative,
  because a mesh with no fourth UV set is given one of its lower sets in
  its place when meshes are merged or drawn, and the one negative thing
  those hold is a hologram's tag, which is told apart by its second
  number (-2: no sign's and no part's). Before it was, a tagged mesh with
  no fourth set of its own had its things 1 to 4 read as parts and drawn
  some fourteen metres from their bones: the shape collector's three
  shapes and its left gatepost, with the gate's lattice torn between the
  post that moved and the one that did not. A sign is nothing at all wherever the shader is not this one: on
  a client that blocks the avatar's shaders, and on Android and iOS.

Because it is not one of lilToon's own shader names, tools that know
lilToon by name treat these materials as unknown. Avatar Optimizer then
keeps every vertex channel, which is what the signs need.

### The signature colour

One colour that the wearer chooses in game, and that the trim of their
avatar and everything it carries or sets down then takes. It is a
convention, so that an avatar and a tool from another package agree on
the colour without knowing each other (`WirenookSignature`):

- **One parameter**, `WN/Signature`: a synced, saved float from 0 to 1,
  eight bits. It is how far the hue is turned from the painted one, as a
  share of a full turn; 0 shows the paint as it is.
- **One feature**, `Prefabs/Wirenook Signature.prefab`, which declares
  the parameter, puts a dial called "Colour" in the menu and carries the
  layer that applies it. An avatar wants exactly one. It costs the eight
  bits and one FX layer and nothing else.
- **One material property**, `_WirenookSignature`, a Range from 0 to 1
  resting at 0, that any shader may declare. The layer animates it on the
  stand-in for the avatar's renderers (`FeaturePrefab.AvatarMaterials`),
  and the build gives it to every renderer whose material has it:
  skinned and static meshes, trails, lines and particle systems alike.
- **One painted colour**, `#73f3ff` (a cyan, hue 185 degrees), and
  lighter and darker shades of that hue. What follows the signature is
  painted so, and a shader turns it. On `Wirenook/lilToon` a texture,
  `_WirenookSignatureMask`, is white on the texels that are
  (`WirenookSignature.Paint` sets it); it is read with the main texture's
  coordinates and sampler, so a pixel-art atlas and its mask line up. The
  turn is made to the surface's own colour before it is lit, so shading
  follows, and so does a glow that takes its colour from the surface,
  which is how `ToonMaterial.Configure` sets glow up. A shader for
  something made of light alone includes `Shaders/WirenookSignature.hlsl`
  and asks for `wirenookSignatureColour(_WirenookSignature)`.

The turn is a rotation of the colour about the grey axis in linear light
(`SignatureColour` in `Runtime/Core`, with tests; `WirenookSignature.Colour`
gives the result as a `Color` for a preview). It is not a turn in HSV: a
third of a turn swaps the channels round exactly, and in between a colour
may brighten or dim a little. It was chosen because it is what the hue
shift of VRChat's mobile Toon Standard shader does.

**On Android and iOS** a solid material with a mask becomes Toon Standard
in the build instead of Toon Lit, with the mask as its hue shift mask, and
the build drives its `_HueShift` and `_EmissionHueShift` from the same
curve, in radians. Where the PC material glows, the masked texels glow in
the signature colour there: that shader takes a glow's colour from a
texture of its own, so the glow mask is given to it as that texture and
the painted colour as its tint, and all of the glow is one shade. A
material without a mask keeps the painted colour on mobile, and so does
anything drawn by a shader of its own, which mobile does not have.

Seen in the editor's pictures on a PC build and on a mobile one, which
come out alike. Not seen in VRChat: how a synced float turns the hue for
other people, who get it eight bits at a time and smoothed.

### The stencil bit

Every opaque surface `ToonMaterial.Configure` sets up, which is the
`wirenook` material and any avatar built on it, sets stencil bit 128
(`ToonMaterial.AvatarStencil`) on the pixels it draws, outline included,
with a write mask of 128 so the other seven bits are left as they were.
`wirenook-glow` does not: light is not part of the figure. The bit is how a
later effect tells this avatar from the room behind it; the mosaic censor in
[party-tricks](https://github.com/CassidyPrather/party-tricks) draws only
where it is set, and its README lists what follows from that. Nothing else
reads it. A stencil effect of someone else's that compares all eight bits
will see its value changed by 128 where one of these surfaces is drawn.

### Project settings this package changes

Rebuilding the materials turns on lilToon's **Clipping Canceller** in the
project's shader settings (`ProjectSettings/lilToonSetting.json`). It
pushes geometry that would be cut by the camera's near plane back onto it,
so a face seen from very close does not show its inside. It is a
per-project lilToon setting, not a material property, so a project that
uses these materials needs it enabled once; `ToonMaterial.EnableClippingCanceller()`
does that.

## Regenerating

```bash
python tools/palette.py Packages/net.wirenook.assets/Textures/wirenook-palette.toml
python tools/icons.py          # SVG -> PNG through Inkscape
python tools/sfx.py            # writes Sounds/*.wav
```

then `Tools > Wirenook > Assets > Rebuild Materials` in Unity, and
`Rebuild Signature` beside it for the signature colour's prefab and
controller, and `Rebuild Manifolds` for the three mesh assets. The tools
need Python 3.11+, Pillow and numpy; `icons.py` needs Inkscape on the PATH.

Every sound is cut by `tools/sfx.py` from CC0 recordings: Kenney's sound
packs for most, and OpenGameArt for the ones Kenney has nothing like (the
fire in `crackle` and `sizzle`, the rush of air in `whoosh` and `poof`,
the water in `splash`, the ice in `frost`). None is synthesised any more.
The tool trims the silence around a recording, lays two over one another
where a cue is made of two (`poof`, `frost`, `nom`, `seal`, `sizzle`,
`dice`, `unlock`), takes the hiss off the air in `poof` and folds the end
of a stretch over its start for the loops. The recordings are in
`tools/recorded/`, decoded to mono 44.1 kHz WAV (mixed down and resampled
where they were stereo or 48 kHz) and otherwise as published;
[CREDITS.md](CREDITS.md) says where each came from. To change a sound,
put the recording there, write its function with `recording`, `lay`,
`swell`, `soften` or `loop`, and credit it. Only CC0 goes in.

### How loud the sounds are

`tools/sfx.py` writes every sound at the same loudness, so that features
can play them all at one volume and none drowns another. (`buzz` and `hum` are
the exceptions: they are beds to sit under other things, 10 and 8 dB
down, and are written without faded ends so that they loop.) The measure is the
level of a sound's loudest 200 ms after K-weighting (the filter of ITU-R
BS.1770, which follows the ear better than plain RMS), and each sound is
brought to -17 dB relative to full scale on it. The megaphone is 2 dB over
the rest, because being heard is its job. No sample goes above -6 dB:
VRChat runs avatar audio through a compressor and
[advises](https://creators.vrchat.com/worlds/components/vrc_spatialaudiosource/)
files normalised to between -6 and -12 dB. The tool prints the loudness
and peak of each file it writes.

A recorded sound's peaks stand much higher over its body than a smooth
tone's, so that ceiling alone would leave many far quieter than the rest.
Every sound is let 6 dB over the ceiling and a limiter then turns the
wave down around each peak (over 2 ms before it and 30 ms after), which
is not clipping. The tonal cues (the blips, chimes, jingles and whines)
reach the shared loudness; the sharp ones still come out under it: `click`
by about 10 dB, `rattle` by 7, and `nom`, `frost`, `dice`, `unlock` and
the impacts (`bonk`, `thud`, `plank`, `sizzle`) by 1 to 6.

`WirenookSounds` then plays them at full volume through a VRC Spatial Audio
Source with 6 dB of gain, heard out to 12 m. VRChat allows an avatar 10 dB
and 40 m. To change how loud everything is, change `WirenookSounds.Gain`
and rebuild the prefabs of each package that plays a sound; to change one
sound against the rest, give it an entry in `TRIM` in `tools/sfx.py`.

The levels are measured, not listened to in a busy instance. Two things
the measure does not cover: the laser pointer's ping is heard out to 30 m
instead of 12, so it falls off more slowly with distance than the others,
and how VRChat's compressor treats these is not known.

## Development

Requires Unity 2022.3.22f1 (see `ProjectSettings/ProjectVersion.txt`) via a VPM
client (prefer [ALCOM](https://vrc-get.anatawa12.com/en/alcom/)), and the
[.NET SDK](https://dotnet.microsoft.com/download) 11 for the headless checks.

The Unity project at the repository root is the development harness. The
packages built on this one expect it checked out beside them, which is the
layout [cass-avatar](https://github.com/CassidyPrather/cass-avatar) provides
by mounting them all as submodules under `modules/`.

```bash
scripts/check-meta.sh          # every visible file has a committed .meta
scripts/check-manifests.py     # package.json sanity across Packages/
scripts/format.sh --check      # dotnet-format over the CI-visible C#
scripts/test.sh                # headless NUnit run of Runtime/Core + Tests
scripts/build-packages.sh      # VPM .zip + .unitypackage per package -> dist/
```

Pre-commit hook and git filters: `scripts/setup-git.sh`

Release: bump `version` in the package's `package.json`, commit and push,
then push a tag named for that version (`v` and the number). CI makes the GitHub release and attaches the `.zip`
and `.unitypackage`; the listing at
[CassidyPrather/vpm](https://github.com/CassidyPrather/vpm) picks them up
once this repository is in its `githubRepos`.

## Legal

Copyright 2026 Cassidy Prather <cassidy@wirenook.net>

Everything in this repository henceforth is licensed under
[AGPLv3](https://www.gnu.org/licenses/agpl-3.0.html) (See `LICENSE`) unless
otherwise specified.

As a special exception, the copyright holders give permission to link this
Program with the VRChat SDK and with Unity Technologies' proprietary engine
components, and to convey the resulting work under terms of your choice,
provided that you also convey the Corresponding Source of this Program under
the terms of the GNU Affero General Public License version 3 in all other
respects. (This exception also in `LICENSE_ADDENDUM`.)

## Credits

Descended from https://github.com/vrchat-community/template-package
([VRCHAT DISTRO LICENSE FILE](https://github.com/vrchat-community/template-package/blob/d9cf13fe9f56867cbf7315a4dbbf1901bc1537ec/Packages/com.vrchat.core.bootstrap/License.md))

Third-party material is inventoried in [CREDITS.md](CREDITS.md).
