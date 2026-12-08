Shader "Cursed Kitchen/Clipped Room Depth"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [HideInInspector] _RendererColor ("Sprite Tint", Color) = (1,1,1,1)
        [PerRendererData] _Pocket ("Arch X, Floor Y, Width, Height", Vector) = (0,0,8,7)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" "DisableBatching"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _Pocket;
            fixed4 _RendererColor;

            struct Input
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 tint : COLOR;
            };

            struct Output
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 world : TEXCOORD1;
                fixed4 tint : COLOR;
            };

            Output Vertex(Input input)
            {
                Output output;
                output.position = UnityObjectToClipPos(input.position);
                output.world = mul(unity_ObjectToWorld, input.position).xy;
                output.uv = input.uv;
                output.tint = input.tint * _RendererColor;
                return output;
            }

            fixed4 Fragment(Output input) : SV_Target
            {
                float2 p = (input.world - _Pocket.xy) / _Pocket.zw;
                float cap = max(0, (p.y - .565) / .282);
                float arch = length(float2(p.x / .282, cap));
                clip(.998 - arch);
                clip(p.y - .015);

                fixed4 color = tex2D(_MainTex, input.uv) * input.tint;
                float rim = smoothstep(.56, .998, arch);
                float floorShade = (1 - smoothstep(.015, .22, p.y)) * .26;
                color.rgb *= 1 - rim * .40 - floorShade;
                return color;
            }
            ENDCG
        }
    }
}
