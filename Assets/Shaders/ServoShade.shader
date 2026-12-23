// The one shader every 3D thing in Scrap Fighter draws with (RSB-T2). Meshes carry their shade in the vertex colour's
// red channel; _Tint multiplies it (a hit flash pushes it past 1). The fragment snaps the result to the four
// display levels - black, #550000, #AA0000, #FF0000 - so nothing on screen can ever be any other colour.
Shader "ScrapFighter/Shade"
{
    Properties
    {
        _Tint ("Tint", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "Shade"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.color = i.color * _Tint;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half level = floor(saturate(i.color.r) * 3.0 + 0.5) / 3.0;
                return half4(level, 0, 0, 1);
            }
            ENDHLSL
        }
    }
}
