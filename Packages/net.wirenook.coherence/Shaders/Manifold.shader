// A Calabi–Yau manifold turning through the dimension that is left out, in lacquer (Manifold.cginc).
// For the meshes manifold-3, -4 and -5 of this package; _Degree is the number in the name.
Shader "Wirenook/Coherence/Manifold"
{
    Properties
    {
        _Degree ("Degree (the mesh's number)", Float) = 5
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _Warm ("Film: one end", Color) = (1, 0.84, 0.96, 1)
        _Cool ("Film: the other", Color) = (0.45, 0.96, 1, 1)
        _Turn ("Turn (degrees)", Float) = 45
        _Rate ("Turning: up and the hidden, degrees a second", Float) = 14
        _Second ("Turning: across and the hidden, degrees a second", Float) = 5
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Cull Off

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "UnityLightingCommon.cginc"
            #include "Manifold.cginc"

            float4 _Color, _Warm, _Cool;
            float _Degree, _Turn, _Rate, _Second;

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 imaginary : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 at, normal;
                ManifoldCorner(v.vertex, v.imaginary, _Degree, radians(_Turn + fmod(_Time.y * _Rate, 360)), radians(fmod(_Time.y * _Second, 360)), at, normal);
                o.pos = UnityObjectToClipPos(at);
                o.world = mul(unity_ObjectToWorld, float4(at, 1)).xyz;
                o.normal = UnityObjectToWorldNormal(normal);
                o.color = v.color.rgb * _Color.rgb;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 view = normalize(_WorldSpaceCameraPos - i.world);
                float3 light = dot(_WorldSpaceLightPos0.xyz, _WorldSpaceLightPos0.xyz) > 0.01 ? normalize(_WorldSpaceLightPos0.xyz) : float3(0.4, 0.8, -0.3);
                return fixed4(ManifoldGloss(normalize(i.normal), view, light, max(_LightColor0.rgb, 0.4), i.color, _Warm.rgb, _Cool.rgb), 1);
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
