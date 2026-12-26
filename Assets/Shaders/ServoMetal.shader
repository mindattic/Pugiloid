// The robots' armour (RSB-T22). Flat facets lit by one key light from the upper left of the view, some light from
// the front, a tight highlight and a rim from behind on the right, in twelve steps of red. Vertex colour is the
// material: r = how light the paint is, g = glows, b = how polished. The second pass draws each solid's back faces
// pushed out along its smoothed normal (uv1) in black, so every plate stands clear of the one behind it. The arena
// and the HUD keep the game's four shades. _Tint above 1 is a hit flash;
// _Danger 1 makes it glow, from inside and in a halo round it, for as long as it lasts: a fist that is coming.
Shader "ScrapJockey/Metal"
{
    Properties
    {
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Danger ("Danger", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Tint;
            float _Danger;
        CBUFFER_END
        float _Drunk;   // 0 clear-headed .. 1 out on its feet (RSB-T40, PixelView)

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            half4 color : COLOR;
            float3 smoothOS : TEXCOORD1;
        };
        ENDHLSL

        Pass
        {
            Name "Metal"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float3 positionVS : TEXCOORD0;
                float3 normalVS : TEXCOORD1;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(world);
                o.positionVS = TransformWorldToView(world);
                o.normalVS = TransformWorldToViewDir(TransformObjectToWorldNormal(i.normalOS));
                o.color = i.color;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                // View space: x right, y up, z toward the viewer.
                float3 n = normalize(i.normalVS), v = normalize(-i.positionVS);
                float3 key = normalize(float3(-0.45, 0.75, 0.5)), back = normalize(float3(0.85, 0.25, -0.35));
                float gloss = i.color.b;
                float light = i.color.r * (0.2 + 0.72 * saturate(dot(n, key)) + 0.34 * saturate(n.z));
                light += gloss * 0.75 * pow(saturate(dot(n, normalize(key + v))), 22.0);
                float rim = saturate(dot(n, back));
                light += gloss * 0.5 * rim * rim;
                light = lerp(light, 1.0, step(0.5, i.color.g));
                // A flash lifts dark metal as well as bright.
                light = light * _Tint.r + max(0.0, _Tint.r - 1.0) * 0.18;
                light = clamp(light, 0.09, 1.0);
                // Punch drunk, the clean steps give way to a few shades mixed in a 4x4 dither, as a 16-bit console did it.
                static const float bayer[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
                uint2 at = uint2(i.positionCS.xy) & 3;
                float spread = lerp(0.5, (bayer[at.y * 4 + at.x] + 0.5) / 16.0, saturate(_Drunk * 2.0));
                float steps = round(lerp(11.0, 4.0, saturate(_Drunk * 1.4)));
                light = floor(light * steps + spread) / steps;
                // What is about to hit glows red hot, and throbs (RSB-T146). Damage is only ever a flash, and has no halo.
                float throb = 0.5 + 0.5 * sin(_Time.y * 16.0);
                light = lerp(light, 0.62 + 0.38 * saturate(light * (0.7 + 0.6 * throb)), _Danger);
                // Red hot where the light is on it.
                float hot = _Danger * smoothstep(0.7, 1.0, light) * (0.6 + 0.4 * throb);
                return half4(light, hot * 0.36, hot * 0.28, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            float4 vert(Attributes i) : SV_POSITION
            {
                float3 world = TransformObjectToWorld(i.positionOS.xyz);
                float away = -TransformWorldToView(world).z;
                // The same width on screen near or far.
                world += TransformObjectToWorldNormal(i.smoothOS) * (max(0.0021 * saturate(1.0 - _Drunk * 1.5), _Danger * (0.006 + 0.004 * sin(_Time.y * 16.0))) * max(away, 0.3));
                return TransformWorldToHClip(world);
            }

            half4 frag() : SV_Target
            {
                return half4(_Danger * (0.42 + 0.12 * sin(_Time.y * 16.0)), 0, 0, 1);
            }
            ENDHLSL
        }
    }
}
