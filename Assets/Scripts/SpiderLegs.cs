using UnityEngine;

/// <summary>
/// Las ocho patas de la Araña, resueltas por geometría en cada cuadro.
///
/// CÓMO CAMINA UNA ARAÑA, Y POR QUÉ NO ALCANZA CON ANIMAR LAS PATAS. Lo que
/// vende el movimiento de un bicho de ocho patas no es que las patas se muevan:
/// es que los PIES SE QUEDAN QUIETOS EN EL PISO mientras el cuerpo avanza, y
/// recién cuando una pata quedó demasiado estirada esa pata —y solo esa— da un
/// paso adelante. Una pata que oscila al ritmo del cuerpo se ve como un fleco;
/// un pie plantado que suelta, viaja y vuelve a plantarse se ve como un paso.
///
/// Así que cada pata guarda DÓNDE TIENE EL PIE (en coordenadas de mundo, no del
/// cuerpo) y se pregunta sola si le toca moverlo. El cuerpo no coordina nada:
/// el ritmo de ocho patas sale solo de que cada una se estira a distinto tiempo
/// porque arranca en distinto lugar. Eso es también lo que hace que al girar se
/// vea natural sin ningún caso especial — las de un lado se estiran antes.
///
/// LA RODILLA. Cada pata son dos tramos (fémur y tibia) con un codo en el
/// medio, y el codo se calcula con el truco de siempre: el punto medio entre la
/// cadera y el pie, EMPUJADO HACIA AFUERA tanto como la pata esté encogida. Con
/// el pie cerca la rodilla se levanta mucho (pata recogida), con el pie lejos
/// la pata queda casi recta. Es una línea de cuenta y da la articulación
/// entera.
///
/// POR QUÉ LINERENDERER Y NO SPRITES. Ocho patas que cambian de forma cada
/// cuadro no se pueden hornear (ver `SpiderSpriteFactory`). Un LineRenderer de
/// tres puntos por pata dibuja exactamente eso y se actualiza escribiendo tres
/// vectores.
/// </summary>
[DisallowMultipleComponent]
public class SpiderLegs : MonoBehaviour
{
    private const int LegCount = 8;

    /// <summary>Cuánto puede estirarse una pata antes de que le toque dar un
    /// paso, medido de la CADERA al PIE.
    ///
    /// ============ ESTE NUMERO ESTABA ROTO, Y SE VEIA ============
    ///
    /// Valia 0.64 mientras el pie de reposo caia entre 0.70 y 1.01 de su
    /// cadera (ver `RestFootPosition`, que lo medía desde el CUERPO y no desde
    /// la cadera). O sea que SIETE de las ocho patas nacian ya pasadas de su
    /// propio umbral: pedian un paso nuevo en el mismo cuadro en que
    /// terminaban el anterior.
    ///
    /// Las consecuencias son exactamente lo que se reporto —"las patas se ven
    /// estiradas y sin articular al caminar"— y las dos salen de ahi:
    ///
    /// - **Nunca se plantaban.** Pasaban el 86% del tiempo en el aire. Y el
    ///   pie plantado mientras el cuerpo avanza es TODO el truco de esta
    ///   animacion (ver el comentario de la clase): sin eso no hay paso, hay
    ///   ocho flecos agitandose.
    /// - **Se dibujaban rectas.** La rodilla se dobla segun lo ENCOGIDA que
    ///   este la pata (ver `DrawLeg`), y varias patas vivian con el pie MAS
    ///   lejos que `LegReach`: estiramiento 1.0, doblez en su minimo, una
    ///   linea recta de la cadera al pie. El juego de rodilla medido era 0.050
    ///   sobre un maximo posible de 0.42.
    ///
    /// Y explica lo otro que se reporto, que malherida "camina bien": el brio
    /// bajo alarga el paso (`StepDurationRange`), y el vuelo es la unica parte
    /// del ciclo donde el pie se acerca a la cadera y la rodilla se dobla. No
    /// es que herida tenga otra animacion: es que era la unica en la que se
    /// alcanzaba a ver la que hay.
    ///
    /// ===================== COMO SE ELIGE AHORA =====================
    ///
    /// La regla es simple y es la que faltaba: **el pie de reposo tiene que
    /// nacer bien ADENTRO de este radio**, para que le quede camino por
    /// recorrer antes de pedir el paso siguiente. Con el reposo entre 0.32 y
    /// 0.49 (ver `RestReach`), 0.80 deja entre 0.31 y 0.48 de margen — y como
    /// 0.80 esta apenas por debajo de `LegReach`, la pata termina de estirarse
    /// casi del todo justo antes de despegar, que es exactamente el momento en
    /// que una pata de araña se ve mas tensa.
    ///
    /// Medido: 27% del tiempo en el aire, 2.8 pasos por pata por segundo y
    /// 0.238 de juego de rodilla, a la misma velocidad de siempre. Ver
    /// `Tools/sim_patas.py`.</summary>
    private const float StepTriggerDistance = 1.24f;

    /// <summary>A que distancia de SU CADERA planta el pie cuando da un paso.
    ///
    /// SE MIDE DESDE LA CADERA Y NO DESDE EL CUERPO, y ese era el error de
    /// origen. Las caderas estan repartidas alrededor del nucleo y el pie se
    /// media desde el centro, asi que la distancia cadera-pie —la unica que le
    /// importa al paso y al doblez de la rodilla— salia distinta para cada
    /// pata y para casi todas, demasiado grande. Midiendo desde la cadera las
    /// ocho patas quedan en el mismo rango y se comportan igual.
    ///
    /// La mitad de `StepTriggerDistance`, mas o menos: el pie planta a mitad
    /// de camino de donde va a tener que despegar.</summary>
    private const float RestReach = 0.8f;

    /// <summary>Cuanto se adelanta el pie en la direccion de marcha al
    /// plantarlo.
    ///
    /// Es lo que hace que el pie aterrice DELANTE del cuerpo y no debajo, asi
    /// la pata tiene recorrido antes de volver a estirarse y los pasos se
    /// espacian en vez de encadenarse. Era 0.18 cuando el alcance se media
    /// desde el cuerpo (0.85); escalado al alcance nuevo queda en 0.10, que es
    /// la misma proporcion. Mas que esto y las patas de atras se plantan casi
    /// encima de su cadera.</summary>
    private const float RestForwardLead = 0.16f;

    /// <summary>CUANTO BRIO TIENE LA MARCHA, de 0 (arrastrandose) a 1 (entera).
    ///
    /// HAY UNA SOLA ANIMACION DE CAMINAR Y ESTE ES SU UNICO CONTROL. No existe
    /// una marcha "normal" y otra "de retirada": es la misma, con mas o menos
    /// ganas. Dos marchas distintas se terminan contradiciendo —una pata
    /// cerrando un ciclo mientras otra abre el del otro juego— y ademas no
    /// hacen falta: lo que cambia entre una arania entera y una malherida no es
    /// COMO camina, es con cuanta energia.
    ///
    /// Lo escribe `SpiderAI`: entera mientras pelea, apagada cuando esta herida
    /// o escapando.</summary>
    public float Liveliness
    {
        get { return liveliness; }
        set { liveliness = Mathf.Clamp01(value); }
    }

    private float liveliness = 1f;

    /// <summary>Cuanto se desvia al azar el lugar donde planta cada pie.
    ///
    /// ES LO QUE LA HACE VER CAOTICA y no mecanica. Sin esto las ocho patas
    /// aterrizan siempre en su punto exacto, y ocho puntos exactos repetidos se
    /// leen como un engranaje. Con algo de desorden, cada paso cae donde cae y
    /// el conjunto parece un bicho.
    ///
    /// Se apaga junto con el brio: una arania malherida no tiene energia para
    /// manotear, camina derecho a donde puede.</summary>
    /// Escalado junto con `RestReach`: 0.13 era el 15% de los 0.85 que se
    /// median desde el cuerpo; sobre un alcance de 0.42 ese mismo numero seria
    /// el 31%, y tanto desorden se come el paso deliberado en vez de
    /// condimentarlo.
    private const float MaxStepScatter = 0.12f;

    /// <summary>Lo que tarda un pie en viajar, y cuanto se levanta en el
    /// camino. El primer valor es la arania arrastrandose; el segundo, entera.
    ///
    /// LO QUE **NO** TOCA EL BRIO ES CADA CUANTO DA UN PASO, y es lo mas
    /// importante de todo esto: eso lo decide la DISTANCIA (ver
    /// `StepTriggerDistance`), asi que se sincroniza solo con lo rapido que vaya
    /// el cuerpo. Si el brio tambien cambiara la frecuencia, una arania apagada
    /// escapando —que se mueve MAS rapido, ver `SpiderAI.UpdateFleeing`—
    /// arrastraria los pies por el piso: el patinaje clasico de una animacion
    /// que no sabe a que velocidad va su personaje.
    ///
    /// Lo que cambia es como es CADA paso: uno entero es un latigazo que pisa
    /// alto; uno apagado tarda mas y apenas despega. Asi una arania malherida se
    /// ve pesada AUNQUE corra, que es justo lo que tiene que leerse.</summary>
    ///
    /// EL EXTREMO APAGADO BAJO DE 0.22 A 0.15. Con la geometria arreglada cada
    /// pata da 2.8 pasos por segundo en vez de 8.7, asi que un paso de 0.22
    /// pasaba a ocupar mas de la mitad del ciclo: la arania malherida quedaba
    /// con medio juego de patas en el aire todo el tiempo y flotaba en vez de
    /// arrastrarse. Con 0.15 el paso sigue siendo claramente mas lento que el
    /// de una arania entera (0.09) —se sigue leyendo pesada— pero sin pasar de
    /// ~38% de tiempo en vuelo.
    private static readonly Vector2 StepDurationRange = new Vector2(0.15f, 0.09f);
    private static readonly Vector2 StepLiftRange = new Vector2(0.08f, 0.21f);

    private float StepDuration
    {
        get { return Mathf.Lerp(StepDurationRange.x, StepDurationRange.y, liveliness); }
    }

    private float StepLift
    {
        get { return Mathf.Lerp(StepLiftRange.x, StepLiftRange.y, liveliness); }
    }

    /// <summary>De dónde nacen las patas, medido desde el centro del cuerpo.
    /// Un poco adentro del borde: tienen que verse salir de ABAJO del bulto, no
    /// pegadas a su contorno.</summary>
    private const float HipRadius = 0.2f;

    /// <summary>EL LARGO DE LA PATA ESTIRADA DEL TODO. No es donde apoya: es
    /// hasta donde podria llegar si se enderezara entera.
    ///
    /// YA NO ES EL TAMAÑO DE LA ARAÑA, y el comentario que decia eso aca era
    /// parte del problema. El tamaño ahora lo fija `RestReach` —donde planta el
    /// pie—, y este numero quedo con el unico trabajo que de verdad tiene:
    /// ser la vara contra la que se mide cuanto le FALTA a la pata para
    /// estirarse, que es lo que decide cuanto se dobla la rodilla (ver
    /// `DrawLeg`).
    ///
    /// Que sean dos numeros distintos es justamente lo que permite ver la
    /// articulacion: la pata apoya a 0.64..0.92 de su cadera y podria llegar a
    /// 1.4, asi que en reposo esta al 46..65% de su largo —bien doblada— y se
    /// va enderezando mientras el cuerpo avanza. Cuando los dos eran el mismo
    /// numero la pata vivia estirada al maximo y se dibujaba como una linea
    /// recta.
    ///
    /// La envergadura que ve el jugador sigue siendo la de siempre (el pie
    /// cae entre 0.55 y 0.94 del centro, antes 0.67..0.98), asi que lo que
    /// `SpiderSpawner` acomoda alrededor de las patas —la barra de vida, el
    /// tamaño del nucleo— no cambia.</summary>
    private const float LegReach = 1.4f;

    private static readonly Color LegColor = new Color(0.62f, 0.07f, 0.05f);
    private static readonly Color FootColor = new Color(0.3f, 0.02f, 0.02f);

    private struct Leg
    {
        public float hipAngle;      // dónde nace, en grados respecto del frente
        public float restAngle;     // hacia dónde apunta en reposo
        public Vector2 foot;        // dónde está el pie AHORA, en mundo
        public Vector2 stepFrom;
        public Vector2 stepTo;
        public float stepTimer;     // >0 mientras el pie está en el aire

        // Con cuanto tiempo ARRANCO este paso. Hay que guardarlo porque el brio
        // cambia de a poco mientras la arania pierde vida: si el avance del pie
        // se midiera contra la duracion de AHORA, un cambio a mitad de paso
        // teletransportaria el pie. Cada paso se termina con la regla con la que
        // empezo.
        public float stepDuration;
        public LineRenderer line;
    }

    private Leg[] legs;
    private Vector2 lastBodyPosition;
    private Vector2 facing = Vector2.down;

    /// <summary>Se la agrega sola a cualquier Araña, igual que `RatAgility` con
    /// la Rata: el prefab del que se clona no sabe nada de patas.</summary>
    public static SpiderLegs Ensure(GameObject spider)
    {
        if (spider == null) return null;

        SpiderLegs existing = spider.GetComponent<SpiderLegs>();
        return existing != null ? existing : spider.AddComponent<SpiderLegs>();
    }

    private void Awake()
    {
        legs = new Leg[LegCount];
        lastBodyPosition = transform.position;

        for (int i = 0; i < LegCount; i++)
        {
            // Cuatro por lado, repartidas sobre el costado del cuerpo y NO
            // alrededor de todo el círculo: una araña no tiene patas saliendo
            // de adelante ni de atrás. El 35..145 de cada lado es justo el arco
            // que ocupan las cuatro de un flanco.
            bool rightSide = i < 4;
            float t = (i % 4) / 3f;

            float angle = Mathf.Lerp(38f, 142f, t);
            if (!rightSide) angle = -angle;

            legs[i].hipAngle = angle;

            // En reposo apuntan un poco MÁS abiertas que la cadera: las de
            // adelante hacia adelante, las de atrás hacia atrás. Es lo que le
            // da la silueta de araña en vez de la de un sol.
            legs[i].restAngle = angle * 1.25f;

            legs[i].line = BuildLine(i);
            legs[i].foot = RestFootPosition(i);
        }
    }

    /// <summary>Cuántas patas tiene, y dónde está apoyada cada una AHORA.
    ///
    /// Existe para el fuego de la Araña de Lava (ver `SpiderFlames`): las
    /// llamas tienen que salir de donde la pata toca el piso, y ese punto se
    /// mueve todo el tiempo. Pidiéndoselo a quien lo calcula, el fuego no tiene
    /// que reimplementar la marcha ni adivinar dónde están los pies.</summary>
    public int FootCount
    {
        get { return legs != null ? legs.Length : 0; }
    }

    public Vector2 FootPosition(int index)
    {
        if (legs == null || index < 0 || index >= legs.Length) return transform.position;

        return legs[index].foot;
    }

    /// <summary>Les cambia el color. La pata va de un tono en la cadera a otro
    /// en la punta —es lo que le da volumen— así que se piden los dos: con uno
    /// solo quedaría una línea plana.</summary>
    public void Tint(Color hip, Color foot)
    {
        if (legs == null) return;

        for (int i = 0; i < legs.Length; i++)
        {
            if (legs[i].line == null) continue;

            legs[i].line.startColor = hip;
            legs[i].line.endColor = foot;
        }
    }

    private LineRenderer BuildLine(int index)
    {
        GameObject obj = new GameObject("Pata" + index);
        obj.transform.SetParent(transform, false);

        LineRenderer line = obj.AddComponent<LineRenderer>();

        // TRES PUNTOS: cadera, rodilla, pie. Es el mínimo que permite ver un
        // codo, y el codo es la articulación entera.
        line.positionCount = 3;
        line.useWorldSpace = true;

        // Afinándose hacia la punta, como una pata de verdad.
        // Un poco más gruesas que antes: con el cuerpo en su tamaño correcto,
        // unas patas finitas se perdían contra el piso rayado.
        line.startWidth = 0.13f;
        line.endWidth = 0.06f;

        line.numCapVertices = 2;
        line.numCornerVertices = 2;

        line.material = new Material(Shader.Find("Sprites/Default"));
        line.startColor = LegColor;
        line.endColor = FootColor;

        // Por DEBAJO del cuerpo: las patas nacen bajo el bulto y tienen que
        // verse salir de atrás de él, no pegadas encima. El cuerpo de un
        // enemigo va en 4 (ver la tabla de orden del proyecto).
        line.sortingOrder = 3;

        return line;
    }

    private void LateUpdate()
    {
        if (legs == null) return;

        Vector2 body = transform.position;

        // Hacia dónde mira: la dirección en la que se viene moviendo. Se guarda
        // la última buena para que al frenar las patas no se desarmen de golpe
        // apuntando a cualquier lado.
        Vector2 delta = body - lastBodyPosition;
        if (delta.sqrMagnitude > 0.000001f) facing = delta.normalized;

        lastBodyPosition = body;

        for (int i = 0; i < LegCount; i++)
        {
            UpdateLeg(i, body);
        }
    }

    private void UpdateLeg(int i, Vector2 body)
    {
        Vector2 hip = HipPosition(i, body);

        if (legs[i].stepTimer > 0f)
        {
            // EL PIE EN EL AIRE. Viaja en línea recta y se levanta en el medio:
            // la parábola es lo que hace que se vea un paso y no un arrastre.
            legs[i].stepTimer -= Time.deltaTime;

            float t = Mathf.Clamp01(1f - legs[i].stepTimer / legs[i].stepDuration);
            Vector2 flat = Vector2.Lerp(legs[i].stepFrom, legs[i].stepTo, t);

            legs[i].foot = flat + Vector2.up * (Mathf.Sin(t * Mathf.PI) * StepLift);

            if (legs[i].stepTimer <= 0f) legs[i].foot = legs[i].stepTo;
        }
        else
        {
            // EL PIE PLANTADO: no se toca. El cuerpo se aleja y la pata se va
            // estirando sola — eso es exactamente lo que queremos ver. Recién
            // cuando no da más, pide un paso.
            if (Vector2.Distance(legs[i].foot, hip) > StepTriggerDistance)
            {
                legs[i].stepFrom = legs[i].foot;
                legs[i].stepTo = RestFootPosition(i);
                legs[i].stepTimer = StepDuration;
                legs[i].stepDuration = legs[i].stepTimer;
            }
        }

        DrawLeg(i, hip);
    }

    /// <summary>Dónde le gustaría tener el pie a esta pata, dado dónde está el
    /// cuerpo y hacia dónde mira.
    ///
    /// Se adelanta un poco en la dirección de marcha para que el pie aterrice
    /// DELANTE de donde está el cuerpo y no debajo: así la pata tiene recorrido
    /// por delante antes de volver a estirarse, que es lo que hace que los pasos
    /// se espacien en vez de encadenarse uno tras otro.</summary>
    private Vector2 RestFootPosition(int i)
    {
        Vector2 body = transform.position;

        // DESDE LA CADERA DE ESTA PATA, no desde el centro del cuerpo. Ver
        // `RestReach`: medirlo desde el centro era lo que dejaba a siete de las
        // ocho patas naciendo ya pasadas de su umbral de paso.
        Vector2 hip = HipPosition(i, body);

        Vector2 outward = Rotate(facing, legs[i].restAngle) * RestReach;

        // Ver `MaxStepScatter`: el desorden es lo que separa un bicho de un
        // engranaje, y se apaga junto con el brio.
        Vector2 scatter = Random.insideUnitCircle * (MaxStepScatter * liveliness);

        return hip + outward + facing * RestForwardLead + scatter;
    }

    /// <summary>Donde nace la pata `i`. Una sola cuenta para los dos lugares
    /// que la necesitan —el paso y el dibujo— porque si el pie de reposo y el
    /// disparo del paso midieran desde caderas distintas volveria exactamente
    /// el error que esto vino a arreglar.</summary>
    private Vector2 HipPosition(int i, Vector2 body)
    {
        return body + Rotate(new Vector2(0f, HipRadius), legs[i].hipAngle);
    }

    private void DrawLeg(int i, Vector2 hip)
    {
        Vector2 foot = legs[i].foot;

        // LA RODILLA. Punto medio entre cadera y pie, corrido hacia afuera
        // tanto como la pata esté encogida: pie cerca, rodilla bien alta; pie
        // lejos, pata casi recta. Una cuenta, y sale la articulación.
        Vector2 mid = (hip + foot) * 0.5f;
        float stretch = Vector2.Distance(hip, foot) / LegReach;
        float bend = Mathf.Clamp01(1f - stretch) * 0.42f + 0.1f;

        Vector2 outward = Rotate(facing, legs[i].restAngle);
        Vector2 knee = mid + outward * bend;

        legs[i].line.SetPosition(0, hip);
        legs[i].line.SetPosition(1, knee);
        legs[i].line.SetPosition(2, foot);
    }

    private static Vector2 Rotate(Vector2 v, float degrees)
    {
        float rad = degrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);

        return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
    }
}
