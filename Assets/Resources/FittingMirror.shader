Shader "Luna/FittingMirror"
{
    Properties
    {
        _MirrorCenter ("Center", Vector) = (0,0,0,0)
        _MirrorSize ("Half size", Vector) = (1,1,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+5" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _MirrorCenter, _MirrorSize;
            struct Input { float4 vertex : POSITION; fixed4 color : COLOR; };
            struct Varyings { float4 position : SV_POSITION; float3 world : TEXCOORD0; fixed3 color : COLOR; };
            struct Output { fixed4 color : SV_Target; float depth : SV_Depth; };

            Varyings vert(Input v)
            {
                Varyings o;
                o.position=UnityObjectToClipPos(v.vertex);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.color=v.color.rgb;
                return o;
            }

            Output frag(Varyings i)
            {
                float3 eye=_WorldSpaceCameraPos.xyz;
                clip(eye.z-_MirrorCenter.z);
                clip(_MirrorCenter.z-i.world.z-.001);
                float3 ray=i.world-eye;
                float t=(_MirrorCenter.z-eye.z)/min(ray.z,-.0001);
                float3 hit=eye+t*ray;
                float2 edge=_MirrorSize.xy-abs(hit.xy-_MirrorCenter.xy);
                clip(min(edge.x,edge.y));

                // Preserve the internal order of the reflection while keeping it in front of the real wall.
                float planeDepth=clamp((_MirrorCenter.z-i.world.z)*.015,.002,.106);
                float compressedT=(_MirrorCenter.z-planeDepth-eye.z)/ray.z;
                float4 clipPos=UnityWorldToClipPos(eye+compressedT*ray);
                Output o;
                o.depth=clipPos.z/clipPos.w;
                #if defined(SHADER_API_GLCORE) || defined(SHADER_API_GLES) || defined(SHADER_API_GLES3)
                o.depth=o.depth*.5+.5;
                #endif
                o.color=fixed4(i.color*.90+fixed3(.035,.041,.054),1);
                return o;
            }
            ENDCG
        }
    }
}
