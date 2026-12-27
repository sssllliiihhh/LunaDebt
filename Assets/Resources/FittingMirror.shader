Shader "Luna/FittingMirror"
{
    Properties { _MainTex ("Reflection", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Input { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            sampler2D _MainTex;
            Varyings vert(Input v)
            {
                Varyings o;
                o.position=UnityObjectToClipPos(v.vertex);
                o.uv=v.uv;
                return o;
            }
            fixed4 frag(Varyings i) : SV_Target
            {
                return fixed4(tex2D(_MainTex,i.uv).rgb * .91 + fixed3(.016,.022,.033),1);
            }
            ENDCG
        }
    }
}
