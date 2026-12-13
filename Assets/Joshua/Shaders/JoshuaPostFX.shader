Shader "Hidden/JoshuaPostFX"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Bloom ("Bloom", 2D) = "black" {}
    }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex;
    sampler2D _Bloom;
    float4 _MainTex_TexelSize;
    float4 _Params;
    float4 _Params2;

    float3 Prefilter(float3 c)
    {
        float br = max(c.r, max(c.g, c.b));
        float soft = clamp(br - _Params.x + 0.25, 0.0, 0.5);
        soft = soft * soft / 1.0;
        float contrib = max(soft, br - _Params.x) / max(br, 0.0001);
        return c * contrib;
    }

    float4 fragPrefilter(v2f_img i) : SV_Target
    {
        float2 t = _MainTex_TexelSize.xy;
        float3 c = tex2D(_MainTex, i.uv + t * float2(-1, -1)).rgb;
        c += tex2D(_MainTex, i.uv + t * float2(1, -1)).rgb;
        c += tex2D(_MainTex, i.uv + t * float2(-1, 1)).rgb;
        c += tex2D(_MainTex, i.uv + t * float2(1, 1)).rgb;
        return float4(Prefilter(c * 0.25), 1);
    }

    float4 Blur(float2 uv, float2 dir)
    {
        float2 d = _MainTex_TexelSize.xy * dir;
        float3 c = tex2D(_MainTex, uv).rgb * 0.227;
        c += (tex2D(_MainTex, uv + d * 1.385).rgb + tex2D(_MainTex, uv - d * 1.385).rgb) * 0.316;
        c += (tex2D(_MainTex, uv + d * 3.231).rgb + tex2D(_MainTex, uv - d * 3.231).rgb) * 0.070;
        return float4(c, 1);
    }

    float4 fragBlurH(v2f_img i) : SV_Target { return Blur(i.uv, float2(1, 0)); }
    float4 fragBlurV(v2f_img i) : SV_Target { return Blur(i.uv, float2(0, 1)); }

    float3 Aces(float3 x)
    {
        return saturate((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14));
    }

    float4 fragComposite(v2f_img i) : SV_Target
    {
        float3 c = tex2D(_MainTex, i.uv).rgb;
        float3 b = tex2D(_Bloom, i.uv).rgb;
        c += b * _Params.y;
        c *= _Params.z;
        c = Aces(c);
        float l = dot(c, float3(0.299, 0.587, 0.114));
        c = saturate(lerp(float3(l, l, l), c, _Params2.y));
        float2 q = i.uv - 0.5;
        q.x *= _ScreenParams.x / _ScreenParams.y;
        float v = 1.0 - smoothstep(0.35, 0.95, length(q) * _Params.w);
        c *= lerp(1.0, v, _Params2.x);
        return float4(c, 1);
    }
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragPrefilter
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragBlurH
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragBlurV
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragComposite
            ENDCG
        }
    }
}
