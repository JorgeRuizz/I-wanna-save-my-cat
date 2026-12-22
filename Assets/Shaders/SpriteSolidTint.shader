Shader "Custom/SpriteSolidTint"
{
    // El sprite dibujado de un solo color, conservando su recorte.
    //
    // ====================== POR QUE HACE FALTA UN SHADER ======================
    //
    // El color de un `SpriteRenderer` MULTIPLICA la textura. Multiplicar
    // nunca aclara: sobre el morado del mago, el dorado de la compra daba un
    // morado sucio, y por eso "casi no se nota".
    //
    // Aca el color REEMPLAZA al pixel en vez de multiplicarlo, y lo unico que
    // se toma de la textura es su transparencia. El resultado es la silueta
    // exacta del cuadro que el personaje este dibujando —con su animacion,
    // su espejado y su giro— pintada de un color plano.
    //
    // ====================== SE USA DE ENCIMERA ======================
    //
    // No reemplaza al material del personaje: lo dibuja un `SpriteRenderer`
    // hijo que copia el sprite del cuadro y va unas capas por encima (ver
    // `PurchaseGoldOverlay`). Asi el dorado tapa al personaje entero sin que
    // haya que tocar —ni devolver despues— nada del renderer original.
    //
    // Y por eso esta en `m_AlwaysIncludedShaders` de GraphicsSettings: se
    // busca por nombre con `Shader.Find` y ningun material del proyecto lo
    // referencia, asi que sin registrarlo la compilacion lo dejaria afuera y
    // en el build saldria el rosa de "shader perdido". Mismo trato que
    // `Hidden/CRTEffect` y `Hidden/MirrorShatter`.
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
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
            fixed4 _Color;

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

            fixed4 frag(v2f i) : SV_Target
            {
                // SOLO LA TRANSPARENCIA viene de la textura; el color es el
                // que se pidio. Ese reemplazo es todo el shader.
                fixed alpha = tex2D(_MainTex, i.uv).a * i.color.a;

                // Afuera del dibujo no se escribe nada: sin esto, el borde
                // semitransparente de un pixel-art escalado deja un halo del
                // color plano alrededor de la silueta.
                clip(alpha - 0.004);

                return fixed4(i.color.rgb, alpha);
            }
            ENDCG
        }
    }
}
