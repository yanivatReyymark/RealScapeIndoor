Shader "RealScapeIndoor/CottageDetail" {
 Properties { _MainTex ("Projected video", 2D) = "white" {} }
 SubShader { Cull Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 struct V { float4 p:POSITION; float2 uv:TEXCOORD0; fixed4 c:COLOR; };
 struct F { float4 p:SV_POSITION; float2 uv:TEXCOORD0; fixed4 c:COLOR; };
 F vert(V v){F o;o.p=UnityObjectToClipPos(v.p);o.uv=v.uv;o.c=v.c;return o;}
 fixed4 frag(F i):SV_Target {return fixed4(lerp(i.c.rgb,tex2D(_MainTex,i.uv).rgb*i.c.rgb,i.c.a),1);}
 ENDCG
 }
 }
}
