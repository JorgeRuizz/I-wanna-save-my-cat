Shader "Hidden/MirrorShatter"
{
    // La pantalla vista a traves de un cristal roto, pedazo por pedazo.
    //
    // ====================== QUEDA QUIETO ======================
    //
    // Cada pedazo se corre UNA vez al romperse y se queda ahi hasta que lo
    // paguen. Una version anterior los hacia ondular con un seno sobre el
    // tiempo y en pantalla se leia como muchas escenas moviendose a la vez:
    // ilegible. Un cristal roto esta quieto y desalineado, y es justamente la
    // quietud la que deja ver que esta mal puesto.
    //
    // ====================== Y MOLESTA POCO ======================
    //
    // El corrimiento y el suavizado son SUAVES a proposito. La primera
    // version los puso fuertes —doce por ciento de pantalla y un promedio de
    // 25 tomas— y el resultado era injugable: no se leia "hay un vidrio roto
    // delante", se leia "se rompio el juego". Lo que tiene que quedar es la
    // molestia justa para querer arreglarlo, no un impedimento.
    //
    // ====================== CADA PEDAZO LLEVA LO SUYO ======================
    //
    // `_Shards` trae uno por celda: xy = cuanto y hacia donde esta corrido,
    // z = cuanto suavizado le queda, w = CUANTO LE FALTA de 1 a 0.
    //
    // Ese `w` hace tres cosas con un solo numero, y por eso es intensidad y
    // no la bandera de "ya esta pagado" que era antes: dice cuanto oscurecer
    // el pedazo, cuanto marcar su junta, y —cuando llega a cero— que toca
    // pintarle el borde dorado del pegamento. Con la bandera hacian falta dos
    // valores que podian contradecirse.
    //
    // Viene como arreglo y no como textura de datos porque son veinticinco
    // celdas como mucho: un arreglo se escribe de una linea desde C# y no hay
    // nada que decodificar.
    //
    // OJO CON LOS NOMBRES DE VARIABLE. `line` es palabra reservada en HLSL y
    // usarla rompio este shader entero (d3d11 cortaba con "unexpected token
    // 'line'" y la pantalla salia magenta); `step`, `length` y companhia son
    // intrinsecas y taparlas es la misma trampa. Hay una prueba que las caza
    // en `Tools/sim_espejo_piezas.py`.

    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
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

            // HACE FALTA: `_Shards[index]` indexa un arreglo con un valor
            // calculado en el fragmento, y el indexado dinamico de arreglos
            // constantes pide shader model 3.0. Sin esto el shader puede
            // compilar en una maquina y no en otra, que es el peor de los
            // casos: funciona en el editor y falla en la build.
            #pragma target 3.0

            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;

            // Hasta 5x5 = 25, la grilla mas grande que puede salir en Dificil
            // (ver `MirrorShardGrid.MaxShards`). El tamanio es fijo porque un
            // arreglo de shader lo tiene que ser; se redondea a 32 para dejar
            // aire si maniana la grilla crece.
            #define MAX_SHARDS 32

            float4 _Shards[MAX_SHARDS];
            float _Cols;
            float _Rows;
            float _GlueFade;        // 1 mientras el pegamento esta, 0 cuando se fue

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float2 uv : TEXCOORD0; float4 vertex : SV_POSITION; };

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            // ====================== APENAS UN SUAVIZADO ======================
            //
            // Cuatro tomas en diagonal, promediadas. Es el desenfoque mas
            // suave que hay: cada toma cae medio texel afuera, asi que el
            // filtrado bilineal de la placa hace casi todo el trabajo y lo que
            // sale es la imagen apenas ablandada.
            //
            // REEMPLAZA UN PROMEDIO DE 5x5 QUE QUEDO MAL. Aquel juntaba
            // veinticinco tomas bien separadas, y lo que se veia no era un
            // vidrio empaniado: era la imagen pisoteada, con los pixeles del
            // juego convertidos en manchas cuadradas. El problema no era solo
            // la fuerza, era el metodo — una caja grande sobre pixel art
            // destruye justo lo que hace que el pixel art se lea.
            //
            // Cuatro tomas en diagonal no pueden hacer eso ni queriendo. Como
            // mucho ablandan el borde, que es lo que se pidio: que se note que
            // hay un vidrio delante y nada mas.
            fixed4 SoftBlur(float2 uv, float radius, float2 cellMin, float2 cellMax)
            {
                if (radius <= 0.0001) return tex2D(_MainTex, uv);

                float2 spread = _MainTex_TexelSize.xy * radius;

                // LAS TOMAS SE QUEDAN EN SU CELDA. Sin esto el suavizado chupa
                // imagen del pedazo vecino por los bordes y las juntas se
                // emborronan entre si.
                float2 a = clamp(uv + float2(-spread.x, -spread.y), cellMin, cellMax);
                float2 b = clamp(uv + float2( spread.x, -spread.y), cellMin, cellMax);
                float2 c = clamp(uv + float2(-spread.x,  spread.y), cellMin, cellMax);
                float2 d = clamp(uv + float2( spread.x,  spread.y), cellMin, cellMax);

                return (tex2D(_MainTex, a) + tex2D(_MainTex, b)
                      + tex2D(_MainTex, c) + tex2D(_MainTex, d)) * 0.25;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float cols = max(1.0, _Cols);
                float rows = max(1.0, _Rows);

                float2 cell = floor(float2(i.uv.x * cols, i.uv.y * rows));
                cell = clamp(cell, float2(0, 0), float2(cols - 1, rows - 1));

                int index = (int)(cell.y * cols + cell.x);
                index = clamp(index, 0, MAX_SHARDS - 1);

                float4 shard = _Shards[index];

                float2 offset = shard.xy;
                float blur = shard.z;

                // Cuanto le falta, de 1 (recien roto) a 0 (pagado).
                float pending = shard.w;

                // El pegamento sale cuando no falta nada.
                float glued = (pending <= 0.001) ? _GlueFade : 0.0;

                // LA MUESTRA SE QUEDA DENTRO DE SU PROPIA CELDA. Sin esto, un
                // pedazo muy corrido roba imagen del vecino y los dos se ven
                // repetidos — el error clasico de este efecto. Encerrandola,
                // el pedazo se corre y lo que le falta lo rellena estirando su
                // propio borde, que es como se ve un vidrio desencajado.
                float2 cellMin = cell / float2(cols, rows);
                float2 cellMax = (cell + 1.0) / float2(cols, rows);

                float2 uv = clamp(i.uv + offset, cellMin, cellMax);

                fixed4 col = SoftBlur(uv, blur, cellMin, cellMax);

                // ====================== EL PEDAZO ROTO SE OSCURECE ======================
                //
                // Un poco, y es lo que le da contraste a todo lo demas. Con
                // el corrimiento y el suavizado bajados a casi nada, los
                // pedazos rotos quedaban indistinguibles de los arreglados:
                // habia un cristal partido y no se veia donde estaban las
                // partes. La sombra los separa de un vistazo.
                //
                // Y hace legible lo que va encima: el cartelito de cada
                // pedazo y las juntas se leen contra un fondo mas oscuro sin
                // necesidad de taparlo con un panel opaco.
                //
                // POCO A PROPOSITO (0.76 en el peor caso): tiene que seguir
                // viendose el juego debajo para poder esquivar, que es toda
                // la razon por la que el desenfoque es suave.
                col.rgb *= lerp(1.0, 0.76, pending);

                // ====================== LAS JUNTAS ======================
                //
                // Ahora que el corrimiento y el suavizado son suaves, la linea
                // oscura entre pedazos es lo que MAS hace por que se lea como
                // un cristal partido: es la que dibuja el pedazo. Por eso se
                // marca un poco mas que antes, aunque todo lo demas baje.
                float2 f = frac(float2(i.uv.x * cols, i.uv.y * rows));
                float edge = min(min(f.x, 1.0 - f.x), min(f.y, 1.0 - f.y));

                float roughness = saturate(pending);
                float seam = smoothstep(0.0, 0.02, edge);
                col.rgb *= lerp(1.0, seam, roughness * 0.8);

                // ====================== EL PEGAMENTO ======================
                //
                // El borde amarillo del pedazo ya pagado: la energia de las
                // monedas convertida en la cola que lo sostiene. Va SOLO en los
                // pagados, asi que el borde dorado es el marcador de progreso:
                // se ve cuanto falta sin contar nada.
                if (glued > 0.001)
                {
                    float glow = 1.0 - smoothstep(0.0, 0.02, edge);
                    float3 gold = float3(1.0, 0.82, 0.28);

                    col.rgb = lerp(col.rgb, gold, glow * glued * 0.9);
                }

                col.a = 1;
                return col;
            }
            ENDCG
        }
    }

    Fallback Off
}
