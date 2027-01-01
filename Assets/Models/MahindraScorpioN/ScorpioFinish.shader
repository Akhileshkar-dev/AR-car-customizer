Shader "AR Car Customizer/Scorpio Finish"
{
    Properties
    {
        [MainColor] _BaseColor ("Colour", Color) = (1,1,1,1)
        [MainTexture] _BaseMap ("Grain", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _BumpScale ("Relief", Float) = 0
        _Contrast ("Grain strength",Float)=1
        _Repeat ("Repeats per model unit", Float) = 1
        _Metallic ("Metallic", Range(0,1)) = 0
        _Smoothness ("Smoothness", Range(0,1)) = .5
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Contrast;
                float _Repeat; float4x4 _WorldToCar;
                half _Metallic, _Smoothness, _BumpScale;
            CBUFFER_END

            struct Varyings
            {
                float4 clipPos : SV_POSITION;
                float3 pos : TEXCOORD0;
                float3 normal : TEXCOORD1;
            };

            Varyings Vert(float3 pos : POSITION, float3 normal : NORMAL)
            {
                Varyings o;
                o.clipPos = TransformObjectToHClip(pos);
                o.pos = pos;
                o.normal = normal;
                return o;
            }

            half3 Grain(float2 uv, out half2 slope)
            {
                slope = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv), _BumpScale).xy;
                return SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // Local coordinates keep the finish fixed when the car moves.
                float3 positionWS = TransformObjectToWorld(i.pos); float3 p = mul(_WorldToCar,float4(positionWS,1)).xyz * _Repeat;
                float3 n = normalize(mul((float3x3)_WorldToCar,TransformObjectToWorldNormal(i.normal)));
                float3 w = n*n;
                w *= w;
                w /= w.x+w.y+w.z;
                half2 x,y,z;
                half3 map = Grain(p.zy,x)*w.x + Grain(p.xz,y)*w.y + Grain(p.xy,z)*w.z;
                float3 slope = float3(0,x.y,x.x)*w.x + float3(y.x,0,y.y)*w.y + float3(z,0)*w.z;
                n = normalize(n + slope - n*dot(n,slope));

                InputData input = (InputData)0;
                input.positionWS = TransformObjectToWorld(i.pos);
                input.normalWS = normalize(mul(n,(float3x3)_WorldToCar));
                input.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.clipPos);
                input.bakedGI = SampleSH(input.normalWS);
                input.shadowMask = half4(1,1,1,1);
                SurfaceData surface = (SurfaceData)0;
                half luma = dot(map,half3(.21,.72,.07));
                surface.albedo = saturate(_BaseColor.rgb * clamp(.76h + (luma-.22h)*_Contrast,.38h,1.2h));
                surface.smoothness = saturate(_Smoothness + (luma-.25h)*.16h);
                surface.metallic = _Metallic;

                surface.occlusion = 1;
                surface.alpha = 1;
                surface.normalTS = half3(0,0,1);
                return UniversalFragmentPBR(input,surface);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}

