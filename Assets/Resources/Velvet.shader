Shader "Luna/Velvet" {
 SubShader { Pass {
 Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 half4 _Carpet;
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
 if(p.x>60) return half4(color,1);
 float footprint=max(length(ddx(p.xz)),length(ddy(p.xz)));
 float2 room = float2(round(p.x/14)*14,step(9,abs(p.z))*sign(p.z)*15);
 float2 q=p.xz-room;
 float pool=1/(1+dot(q,q)*.085);
 float2 edge=abs(q);
 float lamp=pow(saturate(1-abs(p.y-3)*.32),4)*(.45+.55*pow(abs(cos((q.x+q.y)*2.15)),4));
 if(p.y<.01){
     float2 uv=p.xz*1.24;
     float2 tile=abs(frac(float2(uv.x+uv.y,uv.x-uv.y))-.5);
     float diamond=max(tile.x,tile.y);
     float fade=(1-saturate(length(_WorldSpaceCameraPos.xyz-p)*.065))*(1-smoothstep(.021,.09,footprint));
     float weave=smoothstep(.45,.49,diamond)+.7*(1-smoothstep(.02,.06,abs(length(tile)-.2)));
     float border=min(abs(abs(p.x)-2.25),abs(abs(p.z)-2.05));
     float aa=max(.012,footprint*.48);
     float borderMask=(1-smoothstep(.026-aa,.026+aa,min(border,abs(border-.135))))*saturate(.045/aa);
     color=lerp(_Carpet.rgb,_Carpet.rgb*.47,step(2.25,abs(p.x))*step(2.05,abs(p.z)));
     color+=half3(.23,.107,.045)*weave*fade;
     color=lerp(color,half3(.93,.61,.24),borderMask*.85);
     color*=.67+pool*.77;
     if(room.x<0 && room.y==0){
        float2 slot=float2(abs(q.x)-3,frac((q.y+5)/4+.5)*4-2);
        color+=half3(.46,.06,.51)/(1+dot(slot,slot));
     }
 }else if(p.y>2.62 || max(color.r,max(color.g,color.b))<.48){
     float bright=smoothstep(.57,.86,color.r);
     color*=.72+.39*pool+bright*.42;
     color+=half3(.37,.143,.036)*lamp;
     color+=half3(.37,.19,.063)*pool*max(0,p.y-5)*.44;
 }
 float depth=length(_WorldSpaceCameraPos.xyz-p);
 color=lerp(color,half3(.23,.09,.095),saturate((depth-6)*.021));
 return half4(color,1);
 }
 ENDCG
 }}
}
