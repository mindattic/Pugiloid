// The people on the benches (RSB-T92): cut-out stills, facing the ring, in four steps of red. Everybody is four cards, waiting, cheering,
// wincing and jeering, and the shader shows one of them; who does what and when is each one's own (RSB-T151). In the mesh: colour r = how much
// light reaches them, g = how slow they are to take it in, b = head end of the card, a = which card it is, 0 to 3; uv1 = what kind of
// person they are, and how easily moved.
Shader "ScrapJockey/Crowd"
{
    Properties
    {
        _MainTex ("People", 2D) = "black" {}
        _HitA ("Last hit: seconds since, power, joy, its own draw", Vector) = (99, 0, 0, 0)
        _HitB ("The one before", Vector) = (99, 0, 0, 0)
        _Mood ("Excitement, clock", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _HitA, _HitB, _Mood;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float2 person : TEXCOORD1; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half light : TEXCOORD1; half lit : TEXCOORD2; };

            // What one hit does to one person: x on their feet, y thrown back, z leaning in and shouting.
            float3 Feel(float4 hit, float slow, float2 person)
            {
                // Each hit is its own draw, so it isn't the same people cheering every time.
                slow = frac(slow + hit.w * 0.73); person = frac(person + hit.w * float2(0.61, 0.37));
                float s = hit.x - slow * 0.25;                                  // up to a quarter of a second to take it in
                if (s < 0 || person.y > 0.35 + 0.65 * hit.y) return 0;          // the harder it was, the more of them it moves
                float kind = person.x, stay = 0.9 + 0.9 * frac(slow * 7.13);
                if (kind < hit.z) return float3(step(s, stay + hit.y * 0.5), 0, 0);
                float much = 0.55 + 0.45 * hit.y;
                if (kind > 0.8) return float3(0, 0, much * smoothstep(0, 0.12, s) * (1 - smoothstep(stay, stay + 0.4, s)));
                return float3(0, much * smoothstep(0, 0.08, s) * (1 - smoothstep(0.25 + 0.3 * stay, 0.6 + 0.5 * stay, s)), 0);
            }

            Varyings vert(Attributes i)
            {
                Varyings o;
                float slow = i.color.g, head = i.color.b, own = frac(slow * 13.7 + i.person.x * 5.3), clock = _Mood.y;
                float3 a = Feel(_HitA, slow, i.person), b = Feel(_HitB, slow, i.person), feel = max(a, b);
                // A knockdown gets nearly everybody up, one after another.
                float up = max(feel.x, step(0.5 + 0.2 * slow, _Mood.x) * step(i.person.y, 0.85));
                float3 p = i.positionOS.xyz, away = normalize(float3(p.x, 0, p.z) + float3(0, 0, 1e-4)), side = float3(away.z, 0, -away.x);
                // Jumping, each at their own pace; sitting, nobody is quite still.
                p.y += up * (0.1 + 0.24 * own) * abs(sin(clock * (5 + 3.5 * own) + own * 40));
                p += side * (head * (1 - up) * 0.035 * sin(clock * (0.7 + 1.1 * own) + own * 50));
                p += away * (feel.y * (0.1 + 0.4 * head));
                p.y -= feel.y * 0.1 * head;
                p += (away * -0.28 + side * 0.09 * sin(clock * (15 + 6 * own) + own * 30)) * (feel.z * head);
                float card = up > 0.5 ? 1 : feel.y > 0.2 ? 2 : feel.z > 0.2 ? 3 : 0;
                o.positionCS = TransformObjectToHClip(p);
                // The cards they aren't using are nowhere.
                if (abs(i.color.a - card) > 0.5) o.positionCS = float4(2, 2, 2, 1);
                o.uv = i.uv;
                o.light = i.color.r;
                o.lit = saturate(max(up, max(feel.y, feel.z)));
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                clip(c.a - 0.5);
                half level = floor(saturate(c.r * i.light) * 4.0 + 0.4) / 4.0;
                return half4(0.1 + level * (0.4 + 0.12 * i.lit), 0, 0, 1);
            }
            ENDHLSL
        }
    }
}
