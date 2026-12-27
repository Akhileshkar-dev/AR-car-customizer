Shader "CarCustomizer/ElantraInterior"
{
    Properties
    {
        _BaseColor ("Colour", Color) = (1,1,1,1)
        _BaseMap ("Grain", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _BumpScale ("Relief", Float) = 0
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
                float _Repeat;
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
                // The FBX uses centimetre import scaling. Stay in mesh space so
                // the two steering sections share one projection at any view.
                float3 p = i.pos * (100.0 * _Repeat);
                float3 n = normalize(i.normal);
                float3 w = n*n;
                w *= w;
                w /= w.x+w.y+w.z;
                half2 x,y,z;
                half3 map = Grain(p.zy,x)*w.x + Grain(p.xz,y)*w.y + Grain(p.xy,z)*w.z;
                float3 slope = float3(0,x.y,x.x)*w.x + float3(y.x,0,y.y)*w.y + float3(z,0)*w.z;
                n = normalize(n + slope - n*dot(n,slope));

                InputData input = (InputData)0;
                input.positionWS = TransformObjectToWorld(i.pos);
                input.normalWS = TransformObjectToWorldNormal(n);
                input.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.clipPos);
                input.bakedGI = SampleSH(input.normalWS);
                input.shadowMask = half4(1,1,1,1);
                SurfaceData surface = (SurfaceData)0;
                surface.albedo = _BaseColor.rgb * lerp(half3(1,1,1), map, .72h);
                surface.metallic = _Metallic;
                surface.smoothness = _Smoothness;
                surface.occlusion = 1;
                surface.alpha = 1;
                surface.normalTS = half3(0,0,1);
                return UniversalFragmentPBR(input,surface);
            }
            ENDHLSL
        }
    }
}
