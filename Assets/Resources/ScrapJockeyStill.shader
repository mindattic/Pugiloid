// A greyscale still in the game's reds (RSB-T94): two pictures, each framed by its own rectangle, mixed, in the armour's twelve steps.
Shader "ScrapJockey/Still"
{
    Properties { _MainTex ("From", 2D) = "black" {} _To ("To", 2D) = "black" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _To;
            float4 _FromAt, _ToAt;      // x, y, width, height of what's in frame
            float _Mix, _FromLight, _ToLight;
            fixed4 frag (v2f_img i) : SV_Target
            {
                float a = tex2D(_MainTex, _FromAt.xy + i.uv * _FromAt.zw).r * _FromLight;
                float b = tex2D(_To, _ToAt.xy + i.uv * _ToAt.zw).r * _ToLight;
                float v = saturate(lerp(a, b, _Mix));
                // Two-by-two dither between the steps, so a cheek isn't a contour map.
                float2 p = fmod(floor(i.pos.xy), 2);
                float d = (p.x * 2 + p.y * 3 - 4 * p.x * p.y + 0.5) / 4;
                v = min(floor(v * 12 + d) / 12, 1);
                return fixed4(v, 0, 0, 1);
            }
            ENDCG
        }
    }
}
