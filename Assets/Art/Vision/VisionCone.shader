// Darkens everything except a circle around the eye and a long cone in front of it. Driven by VisionCone.cs.
Shader "SuperBulltHell/Vision Cone"
{
    Properties
    {
        [HideInInspector] _MainTex ("Sprite", 2D) = "white" {}
        [HideInInspector] _Darkness ("Color and strength", Color) = (0, 0, 0, 0.8)
        [HideInInspector] _EyeAndAim ("Eye (xy), aim direction (zw)", Vector) = (0, 0, 1, 0)
        [HideInInspector] _Cone ("Half angle, its softness, length, its softness", Vector) = (1, 0.1, 16, 3)
        [HideInInspector] _Circle ("Radius, its softness", Vector) = (2.5, 0.8, 0, 0)
    }
    SubShader
    {
        // One step before other sprites, so with the same sorting order the player and shots are drawn on top.
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-1" "RenderType" = "Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        ZWrite Off
        ZTest Always
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Darkness;
                float4 _EyeAndAim;
                float4 _Cone;
                float4 _Circle;
            CBUFFER_END

            struct Varyings
            {
                float4 clip : SV_POSITION;
                float2 world : TEXCOORD0;
            };

            Varyings Vertex(float3 position : POSITION)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(position);
                o.clip = TransformWorldToHClip(world);
                o.world = world.xy;
                return o;
            }

            half4 Fragment(Varyings i) : SV_Target
            {
                float2 to = i.world - _EyeAndAim.xy;
                float dist = length(to);
                float2 aim = _EyeAndAim.zw;
                float angle = abs(atan2(aim.x * to.y - aim.y * to.x, dot(aim, to)));

                float cone = (1 - smoothstep(_Cone.x - _Cone.y, _Cone.x + _Cone.y, angle))
                           * (1 - smoothstep(_Cone.z - _Cone.w, _Cone.z, dist));
                float circle = 1 - smoothstep(_Circle.x - _Circle.y, _Circle.x, dist);
                return half4(_Darkness.rgb, _Darkness.a * (1 - max(cone, circle)));
            }
            ENDHLSL
        }
    }
}
