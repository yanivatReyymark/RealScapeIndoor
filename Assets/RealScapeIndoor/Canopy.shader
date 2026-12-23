Shader "RealScapeIndoor/Canopy" {
 Properties { _Branches ("Branch mode",Float) = 0
 _MainTex ("Views", 2D) = "white" {} }
 SubShader { Tags {"Queue"="AlphaTest" "RenderType"="TransparentCutout"} Cull Off
 Pass {
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 sampler2D _MainTex; float _Branches;
 struct InputData {float4 vertex:POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct Data {float4 pos:SV_POSITION; half4 tint:COLOR; float2 uv:TEXCOORD0;};
 Data vert(InputData v){
 UNITY_SETUP_INSTANCE_ID(v);
 Data o;
 float3 offset=unity_ObjectToWorld._m03_m13_m23;
 half variance=.91+.16*frac(dot(offset.xz,float2(.1351,.3747)));
 if(_Branches>.5){
  o.pos=UnityObjectToClipPos(v.vertex);
  o.tint=half4(v.color.rgb*variance,1);
  o.uv=v.uv;return o;
 }
 o.tint=half4(variance,variance,variance,1);
 float3 center=mul(unity_ObjectToWorld,float4(0,.5,0,1)).xyz;
 float3 cam=_WorldSpaceCameraPos-center;
 float3 dx=mul((float3x3)unity_ObjectToWorld,float3(1,0,0));
 float3 dz=mul((float3x3)unity_ObjectToWorld,float3(0,0,1));
 float r=length(dx),halfH=length(mul((float3x3)unity_ObjectToWorld,float3(0,.5,0)));
 float ang=atan2(-dot(cam,dx),-dot(cam,dz));
 float az=fmod(floor(ang*1.27323954+.5)+8,8);
 float el=clamp(floor(atan2(halfH*length(cam.xz),r*max(.001,cam.y))*2.5464791+.5),0,4);
 float id=v.vertex.z;
 o.uv=(float2(az+8*fmod(id,6),floor(id/6)*5+el)+float2(v.uv.x,1-v.uv.y))/float2(48,20);o.uv.y=1-o.uv.y;
 float3 front=normalize(cam);float3 side=normalize(cross(float3(0,1,0),front)+float3(.00001,0,0));float3 sky=cross(front,side);
 float2 extent=float2(r,length(float2(r*front.y,halfH*length(front.xz))));
 float2 shift=1.36*extent*v.vertex.xy;
 o.pos=UnityWorldToClipPos(center-side*shift.x+sky*shift.y);return o;}
 fixed4 frag(Data i):SV_Target{fixed4 col=tex2D(_MainTex,i.uv);
 if(i.uv.x<0)return fixed4(i.tint.rgb,1);
 clip(col.a-.39);
 return fixed4(col.rgb*i.tint.rgb*lerp(1.0,1.342,_Branches),1);}
 ENDCG
 }
 }
}
