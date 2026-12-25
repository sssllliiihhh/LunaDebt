Shader "Luna/Velvet" {
 SubShader { Pass {
 Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct app {float4 vertex:POSITION; fixed4 color:COLOR;};
 struct v2f {float4 pos:SV_POSITION; half3 col:COLOR; float3 world:TEXCOORD0;};
 v2f vert(app v){
 v2f o;o.pos=UnityObjectToClipPos(v.vertex);
 o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
 o.col=v.color.rgb;
 return o;
 }
 half4 frag(v2f i):SV_Target {
 float3 p=i.world;
 half3 color=i.col;
 if(p.y<.06){
 float2 q=float2(abs(p.x),p.z);
 float2 a=q-float2(4,3),b=q-float2(6,-2);
 float glow=1/(1+dot(a,a)*.42)+.6/(1+dot(b,b)*.6);
 float rim=abs(length(q)-2.65);
 color+=lerp(half3(1,.03,.27),half3(.01,.94,.87),step(0,p.x))*glow*.55+half3(.05,.48,.46)*(.28/(1+rim*8));
 float3 view=normalize(_WorldSpaceCameraPos.xyz-p);
 float2 reflection=p.xz-view.xz*(3/max(.04,view.y));
 float2 d=float2(abs(reflection.x)-4,reflection.y-4);
 color+=half3(.24,.11,.18)/(1+dot(d,d)*.15);
 }
 return half4(color,1);
 }
 ENDCG
 }}
}
