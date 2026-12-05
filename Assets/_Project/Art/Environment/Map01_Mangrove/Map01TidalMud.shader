Shader "ShadowVale/Map 1 Tidal Mud"
{
    Properties
    {
        _Shoal("Stone and silt crossing", Range(0,1)) = 0
        _TermiteClay("Weathered termite clay", Range(0,1)) = 0
        _EscortFootpath("Compacted footpath", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_EscortFootpath);
            SAMPLER(sampler_EscortFootpath);

            CBUFFER_START(UnityPerMaterial)
                float _Shoal;
                float _TermiteClay;
            CBUFFER_END

            struct Attributes { float4 position : POSITION; float3 normal : NORMAL; };
            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half fog : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.position.xyz);
                output.position = position.positionCS;
                output.world = position.positionWS;
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.fog = ComputeFogFactor(position.positionCS.z);
                return output;
            }

            float Hash(float2 p)
            {
                float3 q = frac(float3(p.xyx) * .1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float Noise(float2 p)
            {
                float2 cell = floor(p);
                float2 f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1,0)), f.x),
                            lerp(Hash(cell + float2(0,1)), Hash(cell + 1), f.x), f.y);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.world.xz;
                float3 normal = normalize(input.normal);
                float grain = Noise(p * 12);
                float silt = Noise(p * .33) * .7 + Noise(p * 1.53) * .3;
                float bank = 1 - smoothstep(7, 28, abs(p.x - sin(p.y * .036) * 9));
                float flats = smoothstep(.87, .99, normal.y);
                float dampness = smoothstep(.57, .70, silt * .79 + Noise(p * .19 + 13) * .21);
                dampness *= flats * lerp(.58, 1, bank) * (1 - _Shoal);
                half3 soil = lerp(half3(.081,.063,.046), half3(.142,.118,.087), silt);
                float2 rock = float2(dot(input.world.xz, normalize(abs(normal.zx) + float2(.01,.01))),
                                     lerp(input.world.y, input.world.z, abs(normal.y)));
                float strata = Noise(rock * float2(1.7,3.1)) * .65 + Noise(rock*8.4) * .35;
                half3 stone = lerp(half3(.071,.070,.058), half3(.203,.178,.139), strata);
                soil = lerp(soil, stone, _Shoal) * lerp(.77,1.15,grain);
                soil *= lerp(1, .69, dampness);
                // World-space mask baked from the same centreline Hùng follows.
                float footpath = SAMPLE_TEXTURE2D(_EscortFootpath, sampler_EscortFootpath,
                    (p + float2(110,100)) / float2(220,200)).r;
                half3 packedSoil = lerp(half3(.177,.128,.084), half3(.252,.191,.127),
                    silt*.65 + grain*.35);
                soil = lerp(soil, packedSoil, footpath * (1 - _Shoal) * .9);
                float clayGrain = Noise(rock * 42) * .64 + Noise(rock * 15) * .36;
                half3 clay = lerp(half3(.088,.067,.043), half3(.255,.206,.145), clayGrain);
                soil = lerp(soil, clay * lerp(.73, 1.25, strata), _TermiteClay);
                Light sun = GetMainLight(TransformWorldToShadowCoord(input.world));
                half lit = saturate(dot(normal, sun.direction)) * sun.shadowAttenuation;
                half3 ambient = max(SampleSH(normal), half3(.16,.16,.16));
                half3 color = soil * (ambient + sun.color * lit);

                return half4(MixFog(color, input.fog), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
