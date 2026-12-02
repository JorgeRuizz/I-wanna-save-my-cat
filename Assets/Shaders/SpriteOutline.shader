Shader "Custom/SpriteOutline"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _OutlineColor ("Outline Color", Color) = (1,1,1,1)
        _OutlineThickness ("Outline Thickness (px)", Range(0, 8)) = 2
        _PixelsPerAxis ("Pixelation (blocks per side)", Range(4, 128)) = 24
    }
    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            fixed4 _Color;
            fixed4 _OutlineColor;
            float _OutlineThickness;
            float _PixelsPerAxis;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            float2 Pixelate(float2 uv)
            {
                float blockSize = 1.0 / _PixelsPerAxis;
                return (floor(uv / blockSize) + 0.5) * blockSize;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = Pixelate(i.uv);
                fixed4 col = tex2D(_MainTex, uv) * i.color;

                if (col.a < 0.1)
                {
                    float blockSize = 1.0 / _PixelsPerAxis;
                    float2 texel = blockSize * _OutlineThickness;
                    float maxAlpha = 0;

                    maxAlpha = max(maxAlpha, tex2D(_MainTex, uv + float2(texel.x, 0)).a);
                    maxAlpha = max(maxAlpha, tex2D(_MainTex, uv + float2(-texel.x, 0)).a);
                    maxAlpha = max(maxAlpha, tex2D(_MainTex, uv + float2(0, texel.y)).a);
                    maxAlpha = max(maxAlpha, tex2D(_MainTex, uv + float2(0, -texel.y)).a);
                    maxAlpha = max(maxAlpha, tex2D(_MainTex, uv + float2(texel.x, texel.y)).a);
                    maxAlpha = max(maxAlpha, tex2D(_MainTex, uv + float2(-texel.x, texel.y)).a);
                    maxAlpha = max(maxAlpha, tex2D(_MainTex, uv + float2(texel.x, -texel.y)).a);
                    maxAlpha = max(maxAlpha, tex2D(_MainTex, uv + float2(-texel.x, -texel.y)).a);

                    if (maxAlpha > 0.1)
                    {
                        return _OutlineColor;
                    }

                    discard;
                }

                return col;
            }
            ENDCG
        }
    }
}
