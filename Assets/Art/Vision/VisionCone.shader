// Darkens and blurs everything drawn before the sorting layer "Above Darkness", except a circle around the eye and a long cone in front of it, which walls block. Driven by VisionCone.cs.
Shader "SuperBulltHell/Vision Cone"
{
    Properties
    {
        [HideInInspector] _MainTex ("Sprite", 2D) = "white" {}
        [HideInInspector] _Darkness ("Color and strength", Color) = (0, 0, 0, 0.8)
        [HideInInspector] _EyeAndAim ("Eye (xy), aim direction (zw)", Vector) = (0, 0, 1, 0)
        [HideInInspector] _Cone ("Half angle, its softness, length, its softness", Vector) = (1, 0.1, 16, 3)
        [HideInInspector] _Circle ("Radius, its softness", Vector) = (2.5, 0.8, 0, 0)
        [HideInInspector] _NearEnd ("How far behind the eye the cone's sides meet, where its near end starts to fade in, where it is clear, 1 = trapezoid 0 = plain cone", Vector) = (0, 0, 0, 0)
        [HideInInspector] _Walls ("How much walls block, softness of their shadow, blur in cells", Vector) = (0, 0, 0, 0)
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
                float4 _NearEnd;
                float4 _Walls;
            CBUFFER_END

            // The picture of the floor so far (Renderer2D asset > Camera Sorting Layer Texture).
            TEXTURE2D(_CameraSortingLayerTexture);

            float3 Blurred(float2 uv, float cells)
            {
                float2 radius = cells * 0.5 * abs(float2(UNITY_MATRIX_P[0][0], UNITY_MATRIX_P[1][1]));
                float3 sum = 0;
                float total = 0;
                for (int i = 0; i < 64; i++) // a spiral of samples, weaker towards its edge
                {
                    float r = sqrt((i + 0.5) / 64), turn = i * 2.39996323, weight = exp(-2 * r * r);
                    sum += weight * SAMPLE_TEXTURE2D_LOD(_CameraSortingLayerTexture, sampler_LinearClamp,
                        uv + radius * r * float2(cos(turn), sin(turn)), 0).rgb;
                    total += weight;
                }
                return sum / total;
            }

            // SightReach.cs: 1 / distance to the wall in every direction, four in a vector.
            #define RAYS 720
            #define RAYS_PER_RADIAN (RAYS / 6.28318531)
            float4 _WallNearness[RAYS / 4];

            float Ray(int index)
            {
                index = (index + 2 * RAYS) % RAYS;
                return _WallNearness[index / 4][index % 4];
            }

            // Same as SightReach.Openness.
            float Openness(float2 to, float dist)
            {
                float middle = atan2(to.y, to.x) * RAYS_PER_RADIAN;
                float open = 0;
                for (int i = 0; i < 5; i++)
                {
                    float ray = middle + _Walls.y * RAYS_PER_RADIAN * (i / 4.0 - 0.5);
                    int first = (int)floor(ray);
                    float reach = 1 / lerp(Ray(first), Ray(first + 1), ray - first);
                    open += 1 - smoothstep(reach, reach + 0.1, dist);
                }
                return open / 5;
            }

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
                float along = dot(aim, to);
                bool trapezoid = _NearEnd.w > 0;
                float fromApex = along + _NearEnd.x;
                float angle = trapezoid && fromApex <= 0 ? PI : abs(atan2(aim.x * to.y - aim.y * to.x, fromApex)); // nothing behind the point where the sides meet

                // Same shape as VisionCone.Clearness, which decides where zombies are seen: change both together.
                float cone = (1 - smoothstep(_Cone.x - _Cone.y, _Cone.x + _Cone.y, angle))
                           * (1 - smoothstep(_Cone.z - _Cone.w, _Cone.z, trapezoid ? along : dist));
                if (trapezoid) cone *= smoothstep(_NearEnd.y, _NearEnd.z, along);
                if (_Walls.x > 0 && cone > 0) cone *= lerp(1, Openness(to, dist), _Walls.x);
                float circle = 1 - smoothstep(_Circle.x - _Circle.y, _Circle.x, dist);
                float outside = 1 - max(cone, circle);
                if (_Walls.z <= 0 || outside <= 0) return half4(_Darkness.rgb, _Darkness.a * outside);
                float3 blurred = Blurred(i.clip.xy / _ScaledScreenParams.xy, _Walls.z);
                return half4(lerp(blurred, _Darkness.rgb, _Darkness.a), outside);
            }
            ENDHLSL
        }
    }
}
