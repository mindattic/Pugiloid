// The light round a fist that's coming (RSB-T146): a soft red disc that always faces the pilot, added to whatever is behind it, throbbing
// in time with the fist itself (ServoMetal's _Danger).
Shader "ScrapJockey/Glow"
{
    Properties { _Size ("Size", Float) = 0.42 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One Cull Off ZWrite Off ZTest LEqual
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Size;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; float2 at : TEXCOORD0; };
            Varyings vert(float4 positionOS : POSITION)
            {
                Varyings o;
                // From the middle of the fist, a little toward the pilot so the robot's own arm doesn't cut it in half.
                float3 view = TransformWorldToView(TransformObjectToWorld(float3(0, 0, 0)));
                view += normalize(-view) * 0.12;
                o.at = positionOS.xy;
                view.xy += o.at * _Size * (1 + 0.12 * sin(_Time.y * 16.0));
                o.positionCS = TransformWViewToHClip(view);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float d = saturate(1 - length(i.at));
                float glow = d * d * (1.0 + 0.35 * sin(_Time.y * 16.0));
                return half4(glow, glow * glow * 0.12, glow * glow * 0.08, 0);
            }
            ENDHLSL
        }
    }
}
