Shader "Custom/MountainTerrain"
{
 Properties
 {
  [HideInInspector] _Control ("Weights", 2D) = "red" {}
  [HideInInspector] _Splat0 ("Layer 0", 2D) = "white" {}
  [HideInInspector] _Normal0 ("Normal 0", 2D) = "bump" {}
  [HideInInspector] _Splat1 ("Layer 1", 2D) = "white" {}
  [HideInInspector] _Normal1 ("Normal 1", 2D) = "bump" {}
  [HideInInspector] _Splat2 ("Layer 2", 2D) = "white" {}
  [HideInInspector] _Normal2 ("Normal 2", 2D) = "bump" {}
  [HideInInspector] _Splat3 ("Layer 3", 2D) = "white" {}
  [HideInInspector] _Normal3 ("Normal 3", 2D) = "bump" {}
  _TerrainDepth ("Terrain Length Z in metres", Float) = 1000
  _Blend ("Projection sharpness", Range(1,12)) = 4
  _Variation ("Anti-tiling strength", Range(0,1)) = 1
  _Patch ("Variation size in metres", Range(1,100)) = 18
  _Strength ("Normal strength", Range(0,2)) = 0.7
  _Gloss ("Smoothness", Range(0,1)) = 0.15
 }
 SubShader
 {
  Tags { "Queue"="Geometry-100" "RenderType"="Opaque" "TerrainCompatible"="True" "SplatCount"="4" }
  CGPROGRAM
  #pragma target 3.5
  #pragma surface surf Standard vertex:vert fullforwardshadows addshadow noinstancing
  #include "UnityCG.cginc"
  sampler2D _Control, _Splat0, _Splat1, _Splat2, _Splat3;
  sampler2D _Normal0, _Normal1, _Normal2, _Normal3;
  float4 _Control_TexelSize, _Splat0_ST, _Splat1_ST, _Splat2_ST, _Splat3_ST;
  float _TerrainDepth, _Blend, _Variation, _Patch, _Strength, _Gloss;

  struct Input {
   float2 gridUV;
   float3 worldPos;
   float3 worldNormal;
   INTERNAL_DATA
  };
  void vert(inout appdata_full v, out Input o) {
   UNITY_INITIALIZE_OUTPUT(Input,o);
   o.gridUV = v.texcoord.xy;
   v.tangent = float4(normalize(cross(v.normal,float3(0,0,1))),-1);
  }
  float hash21(float2 p) {
   float3 q = frac(p.xyx * 0.1031);
   q += dot(q,q.yzx+33.33);
   return frac((q.x+q.y)*q.z);
  }
  float noise2d(float2 p) {
   float2 i=floor(p), f=frac(p);
   f=f*f*(3-2*f);
   return lerp(lerp(hash21(i),hash21(i+float2(1,0)),f.x),
               lerp(hash21(i+float2(0,1)),hash21(i+1),f.x),f.y);
  }
  struct SamplePair { float3 rgb; float2 slope; };
  SamplePair readPair(sampler2D al, sampler2D nm, float2 uv, float k) {
   SamplePair s;
   float2 b=uv*0.473+float2(0.31,0.67);
   s.rgb=lerp(tex2D(al,uv).rgb,tex2D(al,b).rgb,k);
   s.slope=lerp(UnpackNormal(tex2D(nm,uv)).xy,UnpackNormal(tex2D(nm,b)).xy,k);
   return s;
  }
  void rock(sampler2D al, sampler2D nm, float4 st, float3 p, float3 w,
            float k, float amount, inout float3 col, inout float3 grad) {
   SamplePair a=readPair(al,nm,p.zy*st.xy+st.zw,k);
   SamplePair b=readPair(al,nm,p.xz*st.xy+st.zw,k);
   SamplePair c=readPair(al,nm,p.xy*st.xy+st.zw,k);
   col+=amount*(w.x*a.rgb+w.y*b.rgb+w.z*c.rgb);
   grad+=amount*(w.x*float3(0,a.slope.y,a.slope.x)
                +w.y*float3(b.slope.x,0,b.slope.y)+w.z*float3(c.slope,0));
  }
  void surf(Input IN, inout SurfaceOutputStandard o) {
   float2 uv=IN.gridUV;
   float2 ctrl=uv*(1-_Control_TexelSize.xy)+0.5*_Control_TexelSize.xy;
   float4 m=tex2D(_Control,ctrl);
   m/=max(dot(m,float4(1,1,1,1)),0.0001);
   float3 n=normalize(WorldNormalVector(IN,float3(0,0,1)));
   float3 w=pow(abs(n),_Blend);
   w/=max(w.x+w.y+w.z,0.0001);
   float3 pos=IN.worldPos;
   float2 q=(pos.xz+pos.y*float2(0.41,0.73))/_Patch;
   float k=_Variation*smoothstep(0.25,0.75,noise2d(q));
   float3 p=float3(uv.x,pos.y/max(_TerrainDepth,1),uv.y);
   float3 col=0, grad=0;
   rock(_Splat0,_Normal0,_Splat0_ST,p,w,k,m.r,col,grad);
   rock(_Splat2,_Normal2,_Splat2_ST,p,w,k,m.b,col,grad);
   SamplePair g=readPair(_Splat1,_Normal1,uv*_Splat1_ST.xy+_Splat1_ST.zw,k);
   float2 waterUV=uv*_Splat3_ST.xy+_Splat3_ST.zw;
   col+=m.g*g.rgb+m.a*tex2D(_Splat3,waterUV).rgb;
   float2 flatSlope=m.g*g.slope+m.a*UnpackNormal(tex2D(_Normal3,waterUV)).xy;
   grad+=float3(flatSlope.x,0,flatSlope.y);
   float3 t=normalize(WorldNormalVector(IN,float3(1,0,0)));
   float3 b=normalize(WorldNormalVector(IN,float3(0,1,0)));
   o.Normal=normalize(float3(_Strength*float2(dot(grad,t),dot(grad,b)),1));
   o.Albedo=col;
   o.Smoothness=_Gloss;
   o.Alpha=1;
  }
  ENDCG
 }
 FallBack "Diffuse"
}

