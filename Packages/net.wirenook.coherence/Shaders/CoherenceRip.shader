// A place where the picture was not drawn. Put it on any shape: what is behind the shape is seen in
// it wrongly, as a screen that was not cleared, or a game that read past the end of its memory:
//
//   - blocks of it come from somewhere else on the screen, and hold for a beat;
//   - columns of it are one pixel of what is behind, stretched downwards;
//   - the three colours come apart.
//
// A desktop reads the screen back to do it (a GrabPass, one for every Rip in view together). A
// phone cannot, and draws the same blocks and columns out of colours of its own.
Shader "Wirenook/Coherence/Rip"
{
    Properties
    {
        _Strength ("How wrong", Range(0, 1)) = 1
        _Blocks ("Blocks up the screen", Range(4, 64)) = 22
        _Edge ("Edge", Color) = (0.45, 0.96, 1, 1)
        _Ink ("Colour of what was never drawn", Color) = (1, 0, 0.9, 1)
        [Toggle] _World ("Only when the world is incoherent", Float) = 0
    }

    CGINCLUDE
    #include "UnityCG.cginc"
    #include "Coherence.cginc"

    float _Strength, _Blocks, _World;
    float4 _Edge, _Ink;

    struct appdata
    {
        float4 vertex : POSITION;
        float3 normal : NORMAL;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    struct v2f
    {
        float4 pos : SV_POSITION;
        float4 grab : TEXCOORD0;
        float4 screen : TEXCOORD1;
        float3 world : TEXCOORD2;
        float3 normal : TEXCOORD3;
        UNITY_VERTEX_OUTPUT_STEREO
    };

    float Wrongness()
    {
        return _Strength * (_World > 0.5 ? smoothstep(0.1, 0.8, _UdonIncoherence) : 1);
    }

    v2f vert(appdata v)
    {
        v2f o;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_INITIALIZE_OUTPUT(v2f, o);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        float3 world = mul(unity_ObjectToWorld, v.vertex).xyz;
        float wrong = Wrongness();
        world += CoherenceSlip(world, wrong) * 0.6;
        o.pos = wrong > 0.01 ? UnityWorldToClipPos(world) : float4(0, 0, 0, -1);
        o.grab = ComputeGrabScreenPos(o.pos);
        o.screen = ComputeScreenPos(o.pos);
        o.world = world;
        o.normal = UnityObjectToWorldNormal(v.normal);
        return o;
    }

    // What to read instead of what is there: how far to move, in heights of the screen; and in z
    // whether this block was never drawn at all.
    float3 Elsewhere(float2 at, float wrong)
    {
        float2 block = floor(at * _Blocks * float2(0.5, 1));
        float beat = CoherenceBeat(7);
        float a = CoherenceHash(dot(block, float2(17.3, 5.1)) + floor(beat * 0.5) * 3.1);
        float b = CoherenceHash(dot(block, float2(3.7, 29.9)) + beat * 1.7);
        float2 move = a < 0.45 * wrong ? float2(b - 0.5, CoherenceHash(a * 99) - 0.5) * 0.3 : 0;
        // Columns: everything under a line takes the colour at the line.
        float column = floor(at.x * _Blocks * 6);
        float top = 0.35 + 0.65 * CoherenceHash(floor(column / 9) * 1.3 + floor(beat * 0.34));
        if (CoherenceHash(column * 0.7 + floor(beat * 0.34)) < 0.6 * wrong && at.y < top) move.y += (top - at.y) * 0.9;
        return float3(move, step(1 - 0.06 * wrong, b));
    }

    float Rim(v2f i)
    {
        float3 view = normalize(_WorldSpaceCameraPos - i.world);
        return pow(1 - abs(dot(normalize(i.normal), view)), 4);
    }
    ENDCG

    SubShader
    {
        Tags { "Queue" = "Transparent+50" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        GrabPass { "_CoherenceBehind" }
        Pass
        {
            ZWrite On
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #pragma exclude_renderers gles gles3 glcore vulkan metal

            UNITY_DECLARE_SCREENSPACE_TEXTURE(_CoherenceBehind);

            float3 Behind(float2 uv)
            {
                return UNITY_SAMPLE_SCREENSPACE_TEXTURE(_CoherenceBehind, UnityStereoTransformScreenSpaceTex(saturate(uv))).rgb;
            }

            float4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float wrong = Wrongness();
                float2 uv = i.grab.xy / i.grab.w, at = i.screen.xy / i.screen.w;
                float3 other = Elsewhere(at, wrong);
                // ComputeGrabScreenPos turns the picture over where the platform does.
                #if UNITY_UV_STARTS_AT_TOP
                other.y = -other.y;
                #endif
                uv += other.xy;
                float apart = 0.004 + 0.012 * wrong * CoherenceHash(CoherenceBeat(7));
                float3 colour = float3(Behind(uv + float2(apart, 0)).r, Behind(uv).g, Behind(uv - float2(apart, 0)).b);
                colour = lerp(colour, _Ink.rgb, other.z);
                return float4(colour + _Edge.rgb * Rim(i) * 0.8, 1);
            }
            ENDCG
        }
    }

    SubShader
    {
        Tags { "Queue" = "Geometry+10" "RenderType" = "Opaque" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_instancing

            float4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float wrong = Wrongness();
                float2 at = i.screen.xy / i.screen.w;
                float3 other = Elsewhere(at, wrong);
                float2 p = at + other.xy;
                float bar = CoherenceHash(floor(p.x * 60) + floor(p.y * 9) * 7.3);
                float3 colour = lerp(_Edge.rgb * 0.25, _Edge.rgb, bar * p.y);
                colour = lerp(colour, _Ink.rgb, other.z);
                return float4(colour + _Edge.rgb * Rim(i) * 0.8, 1);
            }
            ENDCG
        }
    }
}
