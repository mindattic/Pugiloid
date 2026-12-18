// The sprite shader (RSB-T11): every boxer part is a flat sprite in 3D space cut from its own sprite sheet. The
// sheet's red channel is the shade and alpha is the cut-out; _Cell picks the frame (xy = size, zw = offset in UV)
// and _Tint brightens it for a hit flash. Like ServoBout/Shade, the result snaps to the four display levels, and
// the 1-pixel black outline baked round every frame stays black, so overlapping parts read as separate layers.
Shader "ServoBout/Sprite"
{
    Properties
    {
        _MainTex ("Sheet", 2D) = "white" {}
        _Cell ("Cell", Vector) = (1, 1, 0, 0)
        _Tint ("Tint", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" }
        Pass
        {
            Name "Sprite"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_point_clamp);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Cell;
                half4 _Tint;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.uv = i.uv * _Cell.xy + _Cell.zw;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_point_clamp, i.uv);
                // One byte a texel: 0 clear, then 0.2 per step - outline (black), dark, mid, bright.
                clip(c.r - 0.1);
                half shade = (floor(c.r * 5.0 + 0.5) - 1.0) / 3.0;
                half level = floor(saturate(shade * _Tint.r) * 3.0 + 0.5) / 3.0;
                return half4(level, 0, 0, 1);
            }
            ENDHLSL
        }
    }
}
