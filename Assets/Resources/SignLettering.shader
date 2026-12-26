Shader "Luna/SignLettering"
{
    Properties { _MainTex ("Font atlas", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Cull Back
            ZTest LEqual
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            struct Glyph
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 tint : COLOR;
            };
            Glyph vert(appdata_full v)
            {
                Glyph g;
                g.position = UnityObjectToClipPos(v.vertex);
                g.uv = v.texcoord.xy;
                g.tint = v.color;
                return g;
            }
            fixed4 frag(Glyph g) : SV_Target
            {
                fixed4 ink = g.tint;
                ink.a *= tex2D(_MainTex, g.uv).a;
                return ink;
            }
            ENDCG
        }
    }
}
