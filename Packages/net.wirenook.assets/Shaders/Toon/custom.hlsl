// Wirenook's additions to lilToon, as a lilToon custom shader. This file is
// included before lilToon's own sources and only declares: the properties,
// the vertex data the additions read, and the hooks lilToon calls. What the
// hooks do is in custom_insert.hlsl, which is included after lilToon's
// common code, where Unity's variables and lilToon's helpers exist.
//
// Seven things are added. Each rests at zero and then costs a comparison.
//
// _WirenookGlitch (0..1). Corrupts the mesh: horizontal slices torn sideways,
//   the whole surface snapped to a coarse grid in bursts, and a few vertices
//   thrown out as spikes, all re-rolled several times a second.
//
// _WirenookScreen (0..1). Draws a blue error screen with a sad face in place
//   of the surface, on the faces of one UV discard tile (_WirenookScreenTile,
//   column + 4 * row on the second UV set; -1 for none). Where on a screen a
//   point is comes from the third UV set, less one each way: (1,1) to (2,2)
//   across the picture, which is clamped beyond that, so a screen larger
//   than its picture is plain blue around it. The model's importer writes
//   those for each eye.
//
// _WirenookSign and _WirenookSignShow. A sign is geometry that turns to face
//   whoever looks at it and stands a little way out from the avatar towards
//   them. Its vertices all sit at one pivot in the mesh and carry their
//   place on the sign in the third UV set (metres right and up of the pivot)
//   and, in the fourth, which sign they belong to, negated (-1 and down;
//   anything else is ordinary geometry) and, packed into one number, the layer they are on and how
//   far out from the pivot the sign stands (layer + 16 * centimetres). A
//   sign is drawn while _WirenookSign is its number, at the size
//   _WirenookSignShow says (0 folds it away to nothing, 1 is full size).
//
//   There are three such pairs: _WirenookSign, _WirenookSignB and
//   _WirenookSignC, each with its Show. Each shows one sign at a time, on
//   purpose: features that share a pair share the avatar's mesh and
//   material and take turns. The pairs are for kinds of thing that should
//   not have to take turns with each other; ToonMaterial says which is
//   which.
//
// _WirenookParts (four amounts, 0..1 and a little over). A part is a piece
//   of a rigid mesh that grows out of a point: a flame out of its logs. A
//   mesh for each such piece is a material slot for each, and slots are what
//   a prop left standing in the world costs an avatar; this way the prop is
//   one mesh. A part's vertices all sit at its point in the mesh and carry
//   where they belong from there: right and up in the third UV set, and in
//   the fourth which part they are, negated as a sign's number is (-1 to
//   -4), and how far forward, as -(metres + 16), which is what tells a part
//   from a sign. Part n is drawn at the size the nth amount says.
//   _WirenookPartsSway leans every part to and fro, more the higher above
//   its point a vertex is (metres of lean for each metre of height), each
//   tongue out of step with the next, and stretches them up and down by 1.6
//   times as much: a flame's tips flicker and its foot stays put.
//   OnePieceProp makes such meshes.
//
// _WirenookSignature (0..1) and _WirenookSignatureMask. The signature colour:
//   the one colour a wearer chooses in game (Editor/WirenookSignature.cs). The
//   amount is a share of a full turn of the hue, and it turns the texels the
//   mask is white on, which are the ones painted in the signature colour.
//   The mask is read with the main texture's coordinates and sampler, so a
//   pixel-art atlas and its mask line up texel for texel. It is done to the
//   surface's own colour before anything is lit, so shading, and a glow that
//   takes the surface's colour, follow. No mask, or no turn, costs nothing.
//   Shaders/WirenookSignature.hlsl has the arithmetic, for other shaders.
//
// _WirenookSpectral (0..1). Draws the surface as a spectre: no longer lit or
//   textured, but light in the signature colour, brightest at the silhouette,
//   with bands climbing through it, and every other pixel left out away from
//   the silhouette so that what is behind shows through. It is what someone
//   is drawn as for the few who may see them while most people cannot
//   (presence, in net.wirenook.adventure-tools). These passes are opaque, so
//   the seeing through is done by leaving pixels out, not by blending.
//   One thing of the texture is kept: paint that is black is a hole (the
//   back of a hood, the eyes and mouth painted on a mask), and a spectre's
//   holes give no light, so a painted face is still a face.
//
// _WirenookSpectralLook (a whole number). Which look a spectre has, for a
//   surface that _WirenookSpectral draws as one. All of them are the same
//   idea, a figure that is there for a few and seen through, and each rests
//   on leaving pixels out:
//     0  the hologram, above: light in bands. The default, and the only one
//        a hologram of one thing (_WirenookHologram) is ever drawn in.
//     1  the utilitarian one, for someone who works a scene and is not in
//        it: the figure in dots of stage black, more of them where a
//        surface turns away, the dots at its outline in the signature
//        colour, and a thin level mark of that colour round it every
//        20 cm of height. Nothing in it moves.
//     2  the mist, for a vanishing by magic: a dust of pale cloud that
//        drifts up through the figure and thins to nothing at its edges,
//        with golden four-pointed motes that rise and twinkle. No bands,
//        no outline.
//   Half way (an apparition) each is laid over the figure as it is.
//   Editor/SpectralLook.cs names them, and says how an avatar or a feature
//   chooses one.
//
// _WirenookHologram (a whole number, 0 for none). Draws one thing of a mesh
//   that holds many as a spectre, and the rest as they are: a thing someone
//   is putting down, which only they can see yet. A mesh says which thing
//   each vertex belongs to in its second UV set, as (-thing, -2) (Hologram,
//   in the editor code); a vertex whose thing is this number is drawn as
//   _WirenookSpectral draws, and every other as before. Negative, so that a
//   mesh with no such set, which is handed a lower set in its place, never
//   matches. The same handing down gives a tagged mesh with no fourth set
//   its tags there, where signs and parts are looked for; -2 is what tells
//   a tag from either (wirenookVertex).
//
// _WirenookAccentGlitch (0..1) and _WirenookAccentTint (a colour, its alpha
//   how much). The glitch and a change of colour for an avatar's accents
//   alone: ears and a tail that move with a mood. An animation sets a
//   property for every material on a renderer, so these act only on a
//   material whose _WirenookAccent is 1, which is the material's own
//   setting and never animated; the rest of the renderer ignores them.
//   The tint keeps the surface's lightness and takes the colour's hue.

#define LIL_REQUIRE_APP_TEXCOORD1
#define LIL_REQUIRE_APP_TEXCOORD2
#define LIL_REQUIRE_APP_TEXCOORD3
#define LIL_REQUIRE_APP_VERTEXID

#define LIL_CUSTOM_PROPERTIES \
    float _WirenookGlitch; \
    float _WirenookScreen; \
    float _WirenookScreenTile; \
    float _WirenookSign; \
    float _WirenookSignShow; \
    float _WirenookSignB; \
    float _WirenookSignBShow; \
    float _WirenookSignC; \
    float _WirenookSignCShow; \
    float4 _WirenookParts; \
    float _WirenookPartsSway; \
    float _WirenookSignature; \
    float _WirenookSpectral; \
    float _WirenookSpectralLook; \
    float _WirenookHologram; \
    float _WirenookAccent; \
    float _WirenookAccentGlitch; \
    float4 _WirenookAccentTint;

#define LIL_CUSTOM_TEXTURES \
    TEXTURE2D(_WirenookSignatureMask);

#define LIL_CUSTOM_VERTEX_OS \
    wirenookVertex(positionOS, input.uv2, input.uv3, WIRENOOK_VERTEX_ID(input));

// After the surface's own colour is read, and before a second layer, shading or glow.
#define BEFORE_MAIN2ND \
    wirenookSignature(fd.col.rgb, fd.uvMain);

// lilToon's passes that shade a surface fill `fd`; the others (shadows,
// depth) have no colour to replace.
#define BEFORE_OUTPUT \
    wirenookScreen(fd.col.rgb, fd.uv2, fd.uv1); \
    wirenookAccent(fd.col.rgb); \
    wirenookSpectral(fd.col.rgb, fd.positionWS, fd.N, fd.origN, fd.uv1, fd.uvMain);
