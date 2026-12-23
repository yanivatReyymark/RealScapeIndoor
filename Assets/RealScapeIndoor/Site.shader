Shader "RealScapeIndoor/Site" {
 Properties { _MainTex ("Texture", 2D) = "white" {} }
 SubShader { Tags {"RenderType"="Opaque"} Cull Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 struct InputData {float4 vertex:POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct Data {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 color:COLOR;};
 Data vert(InputData v){UNITY_SETUP_INSTANCE_ID(v); Data o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;}
 fixed4 frag(Data i):SV_Target {if(i.uv.x<0) return fixed4(i.color.rgb,1);return tex2D(_MainTex,i.uv);}
 ENDCG
 }
 }
}
