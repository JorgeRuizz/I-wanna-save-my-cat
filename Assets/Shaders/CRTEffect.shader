Shader "Hidden/CRTEffect"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Curvature ("Curvature", Range(0,1)) = 0.15
        _ScanlineIntensity ("Scanline Intensity", Range(0,1)) = 0.3
        _ScanlineCount ("Scanline Count", Float) = 240
        _VignetteIntensity ("Vignette Intensity", Range(0,2)) = 1.0
        _Brightness ("Brightness", Range(0.5,2)) = 1.1
        _Phosphor ("Phosphor Blend", Range(0,1)) = 0
        _PhosphorColor ("Phosphor Color", Color) = (0.35, 1, 0.45, 1)
    }
    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Curvature;
            float _ScanlineIntensity;
            float _ScanlineCount;
            float _VignetteIntensity;
            float _Brightness;
            float _Phosphor;
            float4 _PhosphorColor;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float2 CurveUV(float2 uv)
            {
                uv = uv * 2.0 - 1.0;
                float2 offset = uv.yx * _Curvature;
                uv += uv * offset * offset;
                uv = uv * 0.5 + 0.5;
                return uv;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = CurveUV(i.uv);

                if (uv.x < 0.0 || uv.x > 1.0 || uv.y < 0.0 || uv.y > 1.0)
                {
                    return fixed4(0, 0, 0, 1);
                }

                fixed4 col = tex2D(_MainTex, uv);

                // FOSFORO MONOCROMO. Un monitor verde no es la imagen con un
                // vidrio verde encima: es UN SOLO fosforo, asi que lo unico que
                // sobrevive de la imagen original es cuanta luz tenia cada
                // punto. Por eso primero se tira todo el color a luminancia y
                // recien de ahi se pinta: asi un rojo y un azul del mismo brillo
                // terminan exactamente igual de verdes, que es lo que hace que
                // se lea como pantalla y no como filtro.
                //
                // Los pesos son los de siempre (Rec. 601): el ojo ve el verde
                // mucho mas que el azul, y promediar los tres por igual deja los
                // cielos demasiado claros y el pasto demasiado oscuro.
                //
                // Va ANTES de las scanlines y la viniieta a proposito. Esas dos
                // son el vidrio y la forma del tubo, o sea que oscurecen lo que
                // el fosforo ya emitio. Al reves se veria el patron de rayas
                // pintado de verde en vez de un verde con rayas.
                float lum = dot(col.rgb, float3(0.299, 0.587, 0.114));
                col.rgb = lerp(col.rgb, _PhosphorColor.rgb * lum, _Phosphor);

                float scanline = sin(uv.y * _ScanlineCount * 3.14159265 * 2.0) * 0.5 + 0.5;
                col.rgb *= lerp(1.0, scanline, _ScanlineIntensity);

                float2 centered = uv - 0.5;
                float vig = 1.0 - dot(centered, centered) * _VignetteIntensity;
                col.rgb *= saturate(vig);

                col.rgb *= _Brightness;

                return col;
            }
            ENDCG
        }
    }
}
