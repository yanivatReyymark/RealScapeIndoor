Shader "RealScapeIndoor/FieldMesh" {
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" }
  Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct V { float4 p:POSITION; float2 uv:TEXCOORD0; };
   struct F { float4 p:SV_POSITION; float2 grid:TEXCOORD0; float dist:TEXCOORD1; };
   F vert(V v){
    F o; o.p=UnityObjectToClipPos(v.p);
    o.grid=float2(v.uv.x+v.uv.y,v.uv.x-v.uv.y)*8;
    o.dist=length(WorldSpaceViewDir(v.p));return o;
   }
   fixed4 frag(F i):SV_Target{
    float2 delta=abs(frac(i.grid+.5)-.5);
    float2 w=max(.0001,fwidth(i.grid));
    float2 a=saturate((.019-delta)/w+.5)*min(1,.038/w);
    a=lerp(a,.038,saturate(w*2-1));
    return fixed4(.23,.255,.235,max(a.x,a.y)*.92*(1-smoothstep(42,95,i.dist)));
   }
   ENDCG
  }
 }
}
