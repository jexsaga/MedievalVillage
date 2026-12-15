Shader "VillageEvolution/SunsetSky"
{
    Properties
    {
        _Zenith ("Zenith", Color) = (0.36, 0.5, 0.86, 1)
        _Upper ("Upper Sky", Color) = (0.96, 0.66, 0.5, 1)
        _Horizon ("Horizon", Color) = (1, 0.62, 0.3, 1)
        _Ground ("Below Horizon", Color) = (0.7, 0.45, 0.3, 1)
        _SunColor ("Sun Color", Color) = (1, 0.8, 0.5, 1)
        _SunPower ("Sun Glow", Float) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _Zenith;
            float4 _Upper;
            float4 _Horizon;
            float4 _Ground;
            float4 _SunColor;
            float _SunPower;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 dir : TEXCOORD0;
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float h = d.y;
                float3 c = lerp(_Horizon.rgb, _Upper.rgb, smoothstep(0.0, 0.22, h));
                c = lerp(c, _Zenith.rgb, smoothstep(0.18, 0.85, h));
                c = lerp(c, _Ground.rgb, smoothstep(0.0, 0.25, -h));
                float3 l = normalize(_WorldSpaceLightPos0.xyz);
                float s = saturate(dot(d, l));
                float glow = pow(s, 4.0) * 0.25 + pow(s, 24.0) * 0.5 + pow(s, 700.0) * 4.0;
                c += _SunColor.rgb * glow * _SunPower * (1.0 - smoothstep(0.0, 0.3, -h));
                return float4(c, 1);
            }
            ENDCG
        }
    }
}
