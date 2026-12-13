// Every machine of the kit, in one material. A mesh carries everything: its colour on its corners;
// in the first texture coordinate how much a face glows and, on a line, how far along it is; and in
// the second and third what a part turns about, so that machines run with no script, animator or
// bone, on a phone as on a desktop.
//
//   TEXCOORD0  x glow; y metres along a line (less than zero: not a line); z the supply it carries
//              (0 coherence, 1 to 4 one of _UdonFaults)
//   TEXCOORD1  xyz the point a part turns about; w turns a second
//   TEXCOORD2  xyz the axis it turns about; w metres it bobs along it
Shader "Wirenook/Coherence/Kit"
{
    Properties
    {
        _Glow ("Glow strength", Range(0, 4)) = 1.4
        _Rate ("Running speed", Range(0, 3)) = 1
        _Pulse ("Metres between pulses on a line", Range(0.2, 8)) = 1.6
        _Flow ("Metres a pulse goes in a second", Range(0, 8)) = 1.2
        _Grain ("Grain (specks per metre; 0 is none)", Range(0, 32)) = 12
        _Incoherence ("Incoherence (the world's, if that is greater)", Range(0, 1)) = 0
    }
    SubShader
    {
        // What a part turns about is in the mesh's own space, so meshes may not be joined.
        Tags { "RenderType" = "Opaque" "DisableBatching" = "True" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Lambert vertex:vert addshadow nolightmap nodynlightmap nodirlightmap nometa
        #pragma target 3.0
        #pragma multi_compile_instancing
        #include "Coherence.cginc"

        float _Glow, _Rate, _Pulse, _Flow, _Grain, _Incoherence;

        struct Input
        {
            float4 own;     // where it is on the mesh; w how much it glows
            float4 tint;    // w metres along a line
            float4 world;   // w how much its supply is cut off
        };

        struct appdata
        {
            float4 vertex : POSITION;
            float3 normal : NORMAL;
            float4 tangent : TANGENT;
            fixed4 color : COLOR;
            float4 texcoord : TEXCOORD0;
            float4 texcoord1 : TEXCOORD1;
            float4 texcoord2 : TEXCOORD2;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        float3 Turn(float3 p, float3 axis, float angle)
        {
            float s, c;
            sincos(angle, s, c);
            return p * c + cross(axis, p) * s + axis * dot(axis, p) * (1 - c);
        }

        void vert(inout appdata v, out Input o)
        {
            UNITY_SETUP_INSTANCE_ID(v);
            UNITY_INITIALIZE_OUTPUT(Input, o);
            float loss = CoherenceLoss(_Incoherence);
            o.own = float4(v.vertex.xyz, v.texcoord.x);

            // Only an axis means a part that turns. A mesh must have all three coordinates even if
            // nothing in it does: for one it has not, Unity hands a shader the one before it.
            float speed = v.texcoord1.w;
            if (dot(v.texcoord2.xyz, v.texcoord2.xyz) > 0.5)
            {
                // Running, a part turns smoothly. Failing, it turns by jerks, each part to a beat of
                // its own, and not all of them forwards.
                float beat = CoherenceBeat(7 + abs(speed) * 3);
                float smooth = _Time.y * speed * _Rate;
                float jerk = smooth + (CoherenceHash(beat + speed * 91.7) - 0.5) * 0.5;
                float angle = frac(lerp(smooth, jerk, step(0.02, loss) * loss)) * 6.2831853;
                v.vertex.xyz = Turn(v.vertex.xyz - v.texcoord1.xyz, v.texcoord2.xyz, angle) + v.texcoord1.xyz;
                v.vertex.xyz += v.texcoord2.xyz * (sin(_Time.y * 1.3 * _Rate + speed * 9) * v.texcoord2.w);
                v.normal = Turn(v.normal, v.texcoord2.xyz, angle);
            }

            float3 world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
            if (loss > 0.001)
            {
                world += CoherenceSlip(world, loss);
                v.vertex.xyz = mul(unity_WorldToObject, float4(world, 1)).xyz;
            }
            float cut = v.texcoord.z < 0.5 ? loss * 0.35 : dot(_UdonFaults, abs(v.texcoord.z - float4(1, 2, 3, 4)) < 0.5);
            o.world = float4(world, saturate(cut));
            o.tint = float4(v.color.rgb, v.texcoord.y);
        }

        void surf(Input IN, inout SurfaceOutput o)
        {
            float loss = CoherenceLoss(_Incoherence);
            float3 colour = IN.tint.rgb;
            float3 speck = floor(IN.own.xyz * max(_Grain, 0.01) + 0.5);
            if (_Grain > 0.5) colour *= 0.93 + 0.07 * CoherenceHash(dot(speck, float3(1.3, 7.1, 3.7)));
            float glow = IN.own.w;
            if (IN.tint.w >= 0)
            {
                // In step, every pulse is the same and the same way apart. Out of step they bunch,
                // run back, and go missing.
                float along = IN.tint.w / _Pulse - _Time.y * _Flow / _Pulse;
                along += loss * (CoherenceHash(floor(along) + CoherenceBeat(5)) - 0.5);
                float near = abs(frac(along) - 0.5) * 2;
                float pulse = smoothstep(0.55, 1, near) * step(loss * 0.7, CoherenceHash(floor(along + 0.5) * 3.7 + 0.5));
                glow = (0.25 + pulse * 1.6) * (1 - IN.world.w);
                colour *= 1 - 0.6 * IN.world.w;
            }
            if (loss > 0.001) colour = CoherenceMistake(colour, IN.world.xyz, loss);
            o.Albedo = colour * saturate(1 - glow);
            o.Emission = colour * glow * _Glow;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
