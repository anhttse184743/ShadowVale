Shader "ShadowVale/Map 1 Tidal Flood"
{
    Properties
    {
        _FloodMask("Flood coverage", 2D) = "black" {}
        _FloodDepth("Water depth in metres", Float) = .02
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_FloodMask);
            SAMPLER(sampler_FloodMask);
            CBUFFER_START(UnityPerMaterial)
                float _FloodDepth;
            CBUFFER_END
            float _RiverTime;
            float4 _Ripples[16];

            struct Attributes { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 slope : TEXCOORD1;
                half fog : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.world = TransformObjectToWorld(input.vertex.xyz);
                float2 uv = (output.world.xz + float2(110,100)) / float2(220,200);
                float depthFraction = SAMPLE_TEXTURE2D_LOD(_FloodMask, sampler_FloodMask, uv, 0).r;
                output.world.y -= _FloodDepth * (1 - depthFraction);
                output.position = TransformWorldToHClip(output.world);
                output.slope = TransformObjectToWorldNormal(input.normal);
                output.fog = ComputeFogFactor(output.position.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.world.xz;
                float coverage = SAMPLE_TEXTURE2D(_FloodMask, sampler_FloodMask,
                    (p + float2(110,100)) / float2(220,200)).r;
                clip(coverage - .018);

                float wave1 = sin(dot(p, float2(7.2, 4.1)) - _RiverTime*.86);
                float wave2 = sin(dot(p, float2(-5.3, 8.7)) - _RiverTime*1.12);
                float2 normalOffset = float2(wave1, wave2)*.013;
                float rings = 0;
                [loop] for (int i = 0; i < 16; i++)
                {
                    float age = _RiverTime - _Ripples[i].z;
                    if (age <= 0 || age >= 2.15 || _Ripples[i].w <= 0) continue;
                    float2 offset = p - _Ripples[i].xy;
                    float radius = length(offset);
                    float wave = radius - age*1.1;
                    float energy = exp(-abs(wave)*7) * (1-age/2.15) * _Ripples[i].w;
                    normalOffset += .21 * energy * cos(wave*51) * offset / max(.06,radius);
                    rings += energy * (.5+.5*sin(wave*51));
                }

                float3 plane = normalize(lerp(float3(0,1,0), input.slope, .45));
                float3 normal = normalize(plane + float3(normalOffset.x,0,normalOffset.y));
                float3 eye = GetWorldSpaceNormalizeViewDir(input.world);
                float skyReflection = .10 + .9*pow(1-saturate(dot(normal,eye)), 2.4);
                Light sun = GetMainLight(TransformWorldToShadowCoord(input.world));
                float highlight = pow(saturate(dot(normal, normalize(eye+sun.direction))), 54)
                    * sun.shadowAttenuation;
                half3 silt = half3(.108,.124,.071) * (.48+.52*sun.shadowAttenuation);
                half3 environment = GlossyEnvironmentReflection(reflect(-eye,normal),input.world,.21,1);
                half3 sky = lerp(half3(.195,.258,.251), saturate(environment), .43)
                    * (.63+.37*sun.shadowAttenuation);
                half3 color = lerp(silt,sky,skyReflection) + sun.color*.48*highlight + rings*.19;
                float alpha = coverage * lerp(.33,.75,skyReflection) + coverage*saturate(rings)*.12;
                return half4(MixFog(color,input.fog), saturate(alpha));
            }
            ENDHLSL
        }
    }
}
