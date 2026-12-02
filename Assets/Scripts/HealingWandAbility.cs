using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Habilidad especial "Varita de Curación": se levanta la varita y TODO lo que
/// tenga vida alrededor se cura — tú, el Centro de Energía, las cajas, y
/// también los enemigos.
///
/// ====================== CURA A TODOS, Y ESO ES EL DISEÑO ======================
///
/// El encargo lo pide sin vueltas: "sin importar su tipo o facción" y "no
/// establecer prioridades entre objetivos". Curar también al enemigo que te
/// está pegando suena a error hasta que se mira qué habilidad es: es la única
/// del juego que no se apunta. No hay forma de usarla bien contra alguien, solo
/// a favor de lo que esté cerca — así que el jugador tiene que ELEGIR el
/// momento, y ese es todo el juego que tiene. Apretarla rodeado te salva a ti y
/// les devuelve la vida a ellos; apretarla después de limpiar la zona te cura
/// gratis a ti y al Centro.
///
/// Esa es también la razón de que no haya filtros por tipo: cualquier excepción
/// ("menos los enemigos", "menos los jefes") la convertiría en una habilidad
/// ofensiva encubierta, y de esas el juego ya tiene veinte.
///
/// ====================== UN SOLO SISTEMA PARA ENCONTRAR VIDA ======================
///
/// No hay una rama por tipo de entidad. Todo lo que puede recibir daño en este
/// juego tiene un `Health`, así que la habilidad pregunta por `Health` y se
/// acabó: el jugador, el Centro, los goblins, los jefes, las cajas, las
/// barricadas, los cofres, los gatos presos y lo que se agregue mañana. Curar
/// con `Health.Heal` además respeta solo el tope de vida de cada uno, que es la
/// otra cosa que el encargo pide y que ya estaba resuelta ahí adentro.
///
/// ====================== ROSA POR FUERA, VERDE POR DENTRO ======================
///
/// Los dos colores son del encargo y no se pisan porque cuentan cosas
/// distintas. El ROSA —el círculo del suelo, los corazones— es la MAGIA: de
/// dónde viene y de qué está hecha. El VERDE —las partículas que suben, los
/// `+X HP`— es el EFECTO: qué le está pasando a cada cuerpo. Leído de un
/// vistazo: el rosa dice "acá llega", el verde dice "esto se curó".
/// </summary>
public class HealingWandAbility : MonoBehaviour
{
    [Header("Activación")]
    [Tooltip("V de Varita. Estaba libre: Q es Lluvia de Meteoros, F es Ventisca y Trepar, Espacio es Dash, E interactúa, X prende y apaga la Sombra, C es el Cetro y G son los Dados.")]
    [SerializeField] private KeyCode activationKey = KeyCode.V;

    [Header("El alcance")]
    [Tooltip("Radio en unidades de mundo. El mismo que el Cetro: es el alcance que este juego ya usa para decir \"lo que tengo encima\", y que las dos habilidades de área compartan medida hace que el jugador no tenga que aprender dos.")]
    [SerializeField] private float radius = 5.5f;

    [Header("Cómo se ve")]
    [Tooltip("El rosa de la magia: el círculo del suelo y los corazones. Ver el comentario de la clase.")]
    [SerializeField] private Color magicColor = new Color(1f, 0.45f, 0.72f);
    [Tooltip("El verde de la curación: las partículas que suben y los +X HP.")]
    [SerializeField] private Color healColor = new Color(0.35f, 1f, 0.45f);
    [Tooltip("Cuántos segundos se queda el círculo marcado en el suelo. Pocos, como pide el encargo: lo suficiente para leer el alcance y no tanto como para tapar la pelea.")]
    [SerializeField] private float ringSeconds = 2.6f;

    /// <summary>El cooldown base, sin ninguna mejora. Un minuto entero: es una
    /// curación en área que alcanza a todo, y a menos distancia entre usos
    /// dejaría de ser un recurso para volverse una barra de vida de
    /// repuesto.</summary>
    public const float BaseCooldown = 60f;

    /// <summary>Y el del nivel máximo. Los dos números son del encargo; lo
    /// único que se eligió acá es que el camino entre ellos sea recto (ver
    /// `CooldownFor`).</summary>
    public const float MaxLevelCooldown = 30f;

    /// <summary>El porcentaje de vida que cura, de mínimo y de máximo, sin
    /// mejoras. Del encargo: "entre 5% y 10%".</summary>
    public const float BaseMinPercent = 5f;
    public const float BaseMaxPercent = 10f;

    /// <summary>Cuánto suma cada nivel de mejora A LOS DOS EXTREMOS. Del
    /// encargo, y es lo que hace que el nivel 5 quede en 30%–35% sin tener que
    /// escribir los seis casos a mano.</summary>
    public const float PercentPerLevel = 5f;

    private float cooldownRemaining;

    /// <summary>La fila del HUD, su relleno de cooldown, y si ya se cableó.
    ///
    /// POR QUÉ HAY QUE CABLEARLO POR CÓDIGO. La fila de la varita NO EXISTE en
    /// la escena: la clona `AbilitiesHudIconStyler.EnsureClonedRow` en tiempo
    /// de ejecución, igual que las de la Sombra, la Cobra, el Desvío y el
    /// Cetro. Y ese clonado DESTRUYE a propósito cualquier `Button` heredado,
    /// porque un OnClick cableado en el Inspector apunta a otra habilidad y no
    /// se puede desconectar en ejecución.
    ///
    /// O sea que la fila nace sin botón. Ese era exactamente el bug: el ícono
    /// aparecía, la habilidad estaba desbloqueada, y el clic no tenía a dónde
    /// ir. La tecla V funcionaba porque no pasa por el HUD.</summary>
    private GameObject hudRow;
    private UnityEngine.UI.Image cooldownFill;
    private bool hudBuilt;

    /// <summary>En qué nivel está la mejora. Pasa por `AbilityUpgradeRegistry`
    /// como todas las demás: no hay un contador propio de esta habilidad, así
    /// que los cofres, los libreros y el modo gatito la suben igual que al
    /// resto sin que nadie tenga que acordarse de ella.</summary>
    public static int Level => AbilityUpgradeRegistry.GetLevel(SpecialAbilityType.VaritaDeCuracion);

    /// <summary>El cooldown que corresponde a un nivel.
    ///
    /// RECTO ENTRE LOS DOS EXTREMOS. El encargo pide 60 al principio, 30 en el
    /// nivel 5 y que "se reduzca progresivamente" en el medio: eso es una
    /// recta, y escrita como interpolación los dos números siguen siendo los
    /// dos únicos que hay que tocar si alguna vez se reajusta.</summary>
    public static float CooldownFor(int level)
    {
        float t = Mathf.Clamp01(level / (float)AbilityUpgradeRegistry.MaxLevel);

        return Mathf.Lerp(BaseCooldown, MaxLevelCooldown, t);
    }

    /// <summary>La franja de curación de un nivel, en porcentaje.</summary>
    public static void PercentRangeFor(int level, out float min, out float max)
    {
        float bonus = Mathf.Clamp(level, 0, AbilityUpgradeRegistry.MaxLevel) * PercentPerLevel;

        min = BaseMinPercent + bonus;
        max = BaseMaxPercent + bonus;
    }

    public float Cooldown => CooldownFor(Level);

    /// <summary>Lo mira el HUD para dibujar el ícono listo o en espera.</summary>
    public bool IsReady => PlayerProgress.HealingWandUnlocked && cooldownRemaining <= 0f;

    public float CooldownFraction
    {
        get
        {
            float total = Cooldown;
            return total > 0f ? Mathf.Clamp01(cooldownRemaining / total) : 0f;
        }
    }

    public static void Ensure(GameObject player)
    {
        if (player == null || player.GetComponent<HealingWandAbility>() != null) return;

        player.AddComponent<HealingWandAbility>();
    }

    private void Update()
    {
        if (cooldownRemaining > 0f) cooldownRemaining -= Time.deltaTime;

        // SE REINTENTA CADA CUADRO HASTA QUE LA FILA EXISTA, y no se hace una
        // sola vez en `Start`. El HUD lo arma `AbilitiesHudIconStyler`, que a
        // su vez lo agrega `Shop.Start()`: cuando esta habilidad arranca, la
        // fila todavía puede no estar clonada. Intentarlo una vez y rendirse
        // dejaba el ícono para siempre sin botón.
        if (!hudBuilt) BuildHudButton();

        if (hudRow != null) hudRow.SetActive(PlayerProgress.HealingWandUnlocked);

        // El relleno circular del ícono: lleno = lista, vaciándose = esperando.
        if (cooldownFill != null) cooldownFill.fillAmount = 1f - CooldownFraction;

        if (!PlayerProgress.HealingWandUnlocked) return;

        // NO SE PUEDE APRETAR EN COOLDOWN, que es el pedido literal. Está acá y
        // no adentro de `Activate` para que la tecla no haga absolutamente
        // nada: una habilidad que "se activa" y no pasa nada se lee como un
        // bug, y una que ni responde se lee como lo que es.
        if (cooldownRemaining > 0f) return;

        // Igual que el resto de las habilidades con tecla: solo con el juego
        // corriendo. Si no, se gastaría el cooldown apretando V mientras lees
        // un diálogo del gato o miras la Tienda.
        if (!ScreenBannerFactory.IsLivePlay) return;

        if (PlayerInputLock.Allows && Input.GetKeyDown(activationKey)) Activate();
    }

    /// <summary>Arma el botón del ícono del HUD. Ver el comentario de
    /// `hudRow`.</summary>
    private void BuildHudButton()
    {
        GameObject canvas = GameObject.Find("Canvas");
        if (canvas == null) return;

        Transform row = canvas.transform.Find(AbilitiesHudIconStyler.VaritaRowName);
        if (row == null) return;

        hudBuilt = true;
        hudRow = row.gameObject;

        // El relleno de cooldown es la Image en modo Filled que ya trae la
        // fila clonada. Se busca por su tipo y no por su nombre: el nombre
        // depende de qué fila se clonó, y el tipo no.
        foreach (UnityEngine.UI.Image candidate in row.GetComponentsInChildren<UnityEngine.UI.Image>(true))
        {
            if (candidate.type != UnityEngine.UI.Image.Type.Filled) continue;

            cooldownFill = candidate;
            break;
        }

        // UN SOLO BOTÓN Y UN SOLO LISTENER. `hudBuilt` se prende ARRIBA, antes
        // de agregarlo: si se prendiera al final y algo de acá fallara, el
        // reintento del `Update` volvería a entrar y apilaría un segundo botón
        // con un segundo listener — y entonces un clic curaría dos veces.
        UnityEngine.UI.Button existing = row.GetComponent<UnityEngine.UI.Button>();
        UnityEngine.UI.Button button = existing != null
            ? existing
            : row.gameObject.AddComponent<UnityEngine.UI.Button>();

        button.onClick.RemoveListener(TryActivate);
        button.onClick.AddListener(TryActivate);

        // La etiqueta que le dice al HUD que a este ícono se le puede hacer
        // clic, para que le ponga el resplandor y las chispas. Ver
        // `ClickableAbilityRow`: hace falta porque el styler detecta los
        // botones mirando sus listeners PERSISTENTES, y uno agregado en
        // ejecución no cuenta como tal.
        if (row.GetComponent<ClickableAbilityRow>() == null)
        {
            row.gameObject.AddComponent<ClickableAbilityRow>();
        }
    }

    /// <summary>La llama el HUD cuando el jugador hace clic en el ícono.
    ///
    /// PASA POR LAS MISMAS CONDICIONES QUE LA TECLA, y por eso comparte el
    /// `Activate` de abajo en vez de repetir la curación. Dos caminos de
    /// activación con dos juegos de condiciones serían dos formas distintas de
    /// usar la misma habilidad — y la que se olvidara una condición sería la
    /// que deja curar en cooldown.</summary>
    public void TryActivate()
    {
        if (!PlayerProgress.HealingWandUnlocked) return;
        if (cooldownRemaining > 0f) return;
        if (!ScreenBannerFactory.IsLivePlay) return;
        if (!PlayerInputLock.Allows) return;

        Activate();
    }

    private void Activate()
    {
        cooldownRemaining = Cooldown;

        float min, max;
        PercentRangeFor(Level, out min, out max);

        // EL PORCENTAJE SE SORTEA UNA VEZ POR USO Y VALE PARA TODOS. El encargo
        // dice "el porcentaje obtenido se calcula aleatoriamente en cada uso",
        // en singular: es una ola de magia, no una tirada por cuerpo. Sorteando
        // por objetivo, además, el número grande del cartel dejaría de
        // corresponderse con lo que le pasó a nadie en particular.
        float percent = Random.Range(min, max);

        Vector2 center = transform.position;

        int totalHealed = HealEverythingAround(center, percent);

        ShowEffects(center);

        // EL CARTEL Y LA FRASE SALEN AUNQUE NO SE HAYA CURADO NADA. Si todo
        // estaba al tope, el jugador igual gastó el cooldown y tiene que
        // enterarse de que la habilidad SÍ funcionó — un uso sin ninguna
        // respuesta en pantalla es indistinguible de una tecla rota.
        RisingPhrase.Play(center, HealingWandPhrases.Random(), magicColor, totalHealed,
            healColor);
    }

    /// <summary>Cura todo lo que tenga vida dentro del radio y devuelve cuánto
    /// se curó en total.
    ///
    /// SIN UNA SOLA RAMA POR TIPO. Ver el comentario de la clase: todo lo que
    /// puede recibir daño tiene un `Health`, así que preguntar por `Health` ya
    /// es preguntar por todos.
    ///
    /// LO QUE SE MUESTRA ES LO QUE DE VERDAD ENTRÓ. Se mide la vida antes y
    /// después en vez de mostrar el número calculado: `Health.Heal` recorta
    /// contra el tope, así que un cuerpo al que le faltaban 2 de vida muestra
    /// "+2" y no "+40". Mostrar el calculado sería mentirle al jugador
    /// justamente en la habilidad cuyo único efecto es un número.</summary>
    private int HealEverythingAround(Vector2 center, float percent)
    {
        int total = 0;

        foreach (Health target in FindObjectsOfType<Health>())
        {
            if (target == null) continue;

            // Un cadáver no se cura. La habilidad reparte vida, no resucita —
            // y resucitar es cosa de los gatos.
            if (target.CurrentHealth <= 0) continue;

            if (target.CurrentHealth >= target.MaxHealth) continue;

            if (Vector2.Distance(target.transform.position, center) > radius) continue;

            int before = target.CurrentHealth;

            // Al menos 1: con el 5% de un cuerpo de 10 de vida, redondear daría
            // cero y la habilidad no haría nada contra los enemigos chicos.
            int amount = Mathf.Max(1, Mathf.RoundToInt(target.MaxHealth * percent * 0.01f));

            target.Heal(amount);

            int healed = target.CurrentHealth - before;
            if (healed <= 0) continue;

            total += healed;

            ShowHealNumber(target.transform.position, healed);
        }

        return total;
    }

    /// <summary>El "+X HP" verde sobre un cuerpo.
    ///
    /// Reusa el mismo cartel flotante que usa todo el juego para los números de
    /// daño (`DamageNumber`, que ya tiene una variante de mensaje libre con
    /// color propio). Un cartel nuevo solo para esto sería un segundo sistema
    /// de texto flotante que se vería distinto del que el jugador ya lee.</summary>
    private void ShowHealNumber(Vector2 where, int amount)
    {
        DamageNumber prefab = HitFeedback.FindSharedDamageNumberPrefab();
        if (prefab == null) return;

        DamageNumber number = Instantiate(prefab, where, Quaternion.identity);
        number.Setup("+" + amount + " HP", healColor);
    }

    /// <summary>El círculo del suelo, los corazones y las partículas que
    /// suben.</summary>
    private void ShowEffects(Vector2 center)
    {
        HealingAreaRing.Play(center, radius, magicColor, ringSeconds);

        StartCoroutine(RiseRoutine(center));
    }

    /// <summary>Las partículas verdes suben POR TODA EL ÁREA y durante varios
    /// cuadros, no en un solo estallido.
    ///
    /// Es la diferencia entre "explotó algo acá" y "esto está actuando sobre la
    /// zona", que es lo que el encargo pide que se lea. Un `Burst` suelto
    /// pondría todas las partículas en el mismo instante y en el centro.
    ///
    /// Y SON POCAS POR TANDA A PROPÓSITO. El encargo avisa de no tapar la
    /// pelea: repartidas en el tiempo se ve el área entera respirando sin que
    /// en ningún cuadro haya una cortina verde delante del jugador.</summary>
    private IEnumerator RiseRoutine(Vector2 center)
    {
        const int Waves = 9;
        const int PerWave = 11;
        const float WaveGap = 0.13f;

        for (int wave = 0; wave < Waves; wave++)
        {
            for (int i = 0; i < PerWave; i++)
            {
                // Raíz cuadrada del azar para que el reparto sea PAREJO sobre
                // el disco. Sin la raíz se amontonan en el centro, porque hay
                // mucha más área en los anillos de afuera que en los de
                // adentro — y lo que hay que comunicar es justamente el borde.
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float distance = radius * Mathf.Sqrt(Random.value);

                Vector2 at = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;

                ArrowFx.Rise(at, healColor, Random.Range(0.1f, 0.17f),
                    Random.Range(0.5f, 0.9f), Random.Range(0.9f, 1.7f));
            }

            // Un corazón rosa de vez en cuando: el color de la magia, no el del
            // efecto. Pocos, porque son el adorno y las verdes son el mensaje.
            if (wave % 3 == 0) SpawnHeart(center);

            yield return new WaitForSeconds(WaveGap);
        }
    }

    private void SpawnHeart(Vector2 center)
    {
        float angle = Random.Range(0f, Mathf.PI * 2f);
        float distance = radius * Mathf.Sqrt(Random.value);

        Vector2 at = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;

        GameObject obj = new GameObject("CorazonDeLaVarita");
        obj.transform.position = at;
        obj.transform.localScale = Vector3.one * Random.Range(0.5f, 0.8f);

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = HeartSpriteFactory.Build(16, magicColor,
            magicColor * 0.75f);
        renderer.sortingOrder = 9;

        obj.AddComponent<RisingSprite>().Setup(Random.Range(1.1f, 1.6f),
            Random.Range(0.7f, 1.1f));
    }
}

/// <summary>
/// Las frases que suelta la varita.
///
/// ====================== PARA QUÉ ESTÁN ======================
///
/// El encargo pide variedad de estilos —motivacionales, cariñosas,
/// alentadoras, humorísticas, consejos— con un solo propósito común: subirle la
/// autoestima al jugador. Así que están agrupadas por estilo y el sorteo las
/// mezcla, para que dos usos seguidos no suenen al mismo tipo de frase.
///
/// NINGUNA ES NEGATIVA NI SE RÍE DEL JUGADOR. Las humorísticas se ríen de la
/// situación o de la varita, nunca de quien la aprieta: una frase graciosa a
/// costa del jugador es exactamente lo contrario de lo que se pidió, y además
/// llegaría justo en el momento en que está curándose porque le está yendo
/// mal.
///
/// ====================== POR QUÉ NO SE REPITE ======================
///
/// El sorteo recuerda las últimas que salieron y no las vuelve a elegir hasta
/// que pase un rato. Sin eso, con treinta frases y sorteo parejo, dos seguidas
/// iguales pasan más seguido de lo que la intuición dice (es el problema del
/// cumpleaños) — y la segunda vez que sale la misma frase deja de ser un
/// detalle bonito y pasa a ser una cadena de texto.
/// </summary>
public static class HealingWandPhrases
{
    private static readonly string[] Motivational =
    {
        "Llegaste hasta aquí. Eso ya dice bastante.",
        "Cada piso que bajas es uno que ya no te da miedo.",
        "No estás aguantando: estás avanzando.",
        "Lo difícil no te quedó grande.",
        "Mírate: sigues de pie.",
        "Vas a poder con el siguiente también.",
    };

    private static readonly string[] Affectionate =
    {
        "Alguien allá abajo te está esperando.",
        "Te mereces este respiro.",
        "Cuidarte también es parte de pelear.",
        "Vales mucho más que tu barra de vida.",
        "Qué bueno que estés aquí.",
    };

    private static readonly string[] Encouraging =
    {
        "Respira. La torre no se va a ningún lado.",
        "Un paso más. Nada más que uno.",
        "Ya pasaste por algo peor que esto.",
        "Estás más cerca que hace un minuto.",
        "Tómate tu tiempo. Nadie te apura.",
    };

    private static readonly string[] Funny =
    {
        "Esta varita cura a todos. Hasta a los que no se lo merecen.",
        "Magia rosa, resultados verdes. No preguntes.",
        "La varita dice que eres su favorito. No se lo cuentes a la daga.",
        "Oficialmente: estás mejor que hace dos segundos.",
        "Corazones gratis. Aprovecha.",
        "Hasta los enemigos se curaron. Qué generoso eres.",
    };

    private static readonly string[] Advice =
    {
        "Si algo te sale mal, prueba una vez más. Suele alcanzar.",
        "No tienes que ganar rápido. Solo seguir.",
        "Guarda algo para el piso que viene.",
        "Lo que aprendiste cayendo no se pierde.",
        "Mirar dónde pisas también es jugar bien.",
    };

    private static readonly string[][] Styles =
    {
        Motivational, Affectionate, Encouraging, Funny, Advice,
    };

    /// <summary>Cuántas frases recientes se recuerdan para no repetirlas.
    ///
    /// Seis: bastante más que las dos o tres que alcanzarían para que no salga
    /// la misma dos veces seguidas, porque lo que se nota no es la repetición
    /// inmediata sino la sensación de "esta ya la leí hoy". Y bastante menos
    /// que el total (27), o las últimas frases nuevas quedarían forzadas en vez
    /// de sorteadas.</summary>
    private const int MemorySize = 6;

    private static readonly List<string> recent = new List<string>();

    public static int Count
    {
        get
        {
            int total = 0;
            for (int i = 0; i < Styles.Length; i++) total += Styles[i].Length;
            return total;
        }
    }

    /// <summary>Una frase al azar, de un estilo al azar, que no haya salido
    /// hace poco.
    ///
    /// SE SORTEA PRIMERO EL ESTILO Y DESPUÉS LA FRASE, y no una frase de la
    /// bolsa entera. Los grupos no tienen el mismo tamaño, así que sortear
    /// sobre el total haría que los estilos con más frases salieran más seguido
    /// — y lo que el encargo pide es variedad de ESTILOS, no de frases.</summary>
    public static string Random()
    {
        for (int attempt = 0; attempt < 12; attempt++)
        {
            string[] style = Styles[UnityEngine.Random.Range(0, Styles.Length)];
            string phrase = style[UnityEngine.Random.Range(0, style.Length)];

            if (recent.Contains(phrase)) continue;

            Remember(phrase);
            return phrase;
        }

        // Doce intentos sin encontrar una nueva: se acepta la que salga. Pasa
        // solo si la memoria se comió casi todo, y es preferible a un bucle sin
        // techo dentro de algo que corre en el medio de una pelea.
        string[] fallbackStyle = Styles[UnityEngine.Random.Range(0, Styles.Length)];
        string fallback = fallbackStyle[UnityEngine.Random.Range(0, fallbackStyle.Length)];

        Remember(fallback);
        return fallback;
    }

    private static void Remember(string phrase)
    {
        recent.Add(phrase);

        while (recent.Count > MemorySize) recent.RemoveAt(0);
    }

    /// <summary>Olvida lo recién dicho. La llama "Empezar de Nuevo": una
    /// partida nueva no tiene por qué arrastrar qué frases vio la anterior.
    /// </summary>
    public static void ResetAll()
    {
        recent.Clear();
    }
}

/// <summary>
/// El círculo que queda marcado en el suelo: hasta dónde llega la curación.
///
/// ES PARIENTE DE `PulseRing` PERO NO LA MISMA COSA, y por eso no se reusa
/// aquella. `PulseRing` es una ONDA: nace en cero, se abre de golpe y se
/// diluye, que es el dibujo correcto de "esto acaba de pasar". Lo que acá hace
/// falta es lo contrario — un círculo que aparece ya del tamaño del alcance y
/// SE QUEDA unos segundos, porque su trabajo no es anunciar un golpe sino
/// informar un área. Meter las dos conductas en una clase con una bandera
/// dejaría dos dibujos distintos compartiendo nombre.
///
/// Lo que sí se copia es cómo está hecha: un `LineRenderer` cerrado en círculo,
/// por el mismo motivo documentado allá — a esta escala una línea mantiene el
/// grosor y un sprite escalado se ve borroso.
/// </summary>
public class HealingAreaRing : MonoBehaviour
{
    private const int Segments = 56;
    private const int SortingOrder = 2;

    /// <summary>Qué fracción del tiempo se queda a plena intensidad antes de
    /// empezar a irse. Tres cuartos: el círculo tiene que leerse como una marca
    /// estable, no como un parpadeo.</summary>
    private const float HoldFraction = 0.75f;

    private LineRenderer line;
    private float timer;
    private float duration;
    private Color color;

    public static void Play(Vector2 center, float radius, Color color, float seconds)
    {
        GameObject obj = new GameObject("CirculoDeCuracion");
        obj.transform.position = center;

        LineRenderer line = obj.AddComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.loop = true;
        line.positionCount = Segments;
        line.startWidth = 0.09f;
        line.endWidth = 0.09f;
        line.sortingOrder = SortingOrder;
        line.material = new Material(Shader.Find("Sprites/Default"));

        // EL CÍRCULO SE DIBUJA UNA SOLA VEZ, al nacer: el radio no cambia, así
        // que recalcular los 56 puntos cada cuadro sería trabajo para no mover
        // nada. Lo único que se anima después es la transparencia.
        for (int i = 0; i < Segments; i++)
        {
            float angle = i / (float)Segments * Mathf.PI * 2f;

            line.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius,
                Mathf.Sin(angle) * radius, 0f));
        }

        HealingAreaRing ring = obj.AddComponent<HealingAreaRing>();
        ring.line = line;
        ring.color = color;
        ring.duration = Mathf.Max(0.05f, seconds);
        ring.timer = ring.duration;

        ring.Apply(1f);
    }

    private void Update()
    {
        timer -= Time.deltaTime;

        if (timer <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        float left = timer / duration;

        // A plena intensidad mientras dura el "hold", y después se va
        // apagando. Sin el hold, el círculo empieza a desaparecer desde el
        // primer cuadro y nunca llega a leerse como una marca.
        float alpha = left >= 1f - HoldFraction
            ? 1f
            : left / (1f - HoldFraction);

        Apply(alpha);
    }

    private void Apply(float alpha)
    {
        Color c = color;
        c.a = alpha;

        line.startColor = c;
        line.endColor = c;
    }
}

/// <summary>
/// Un sprite que sube y se desvanece. Lo usan los corazones de la varita.
/// </summary>
public class RisingSprite : MonoBehaviour
{
    private SpriteRenderer sprite;
    private float speed;
    private float lifetime;
    private float elapsed;
    private Color startColor;

    public void Setup(float lifetimeSeconds, float riseSpeed)
    {
        sprite = GetComponent<SpriteRenderer>();
        lifetime = Mathf.Max(0.05f, lifetimeSeconds);
        speed = riseSpeed;
        startColor = sprite != null ? sprite.color : Color.white;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;

        transform.position += Vector3.up * speed * Time.deltaTime;

        float frac = Mathf.Clamp01(elapsed / lifetime);

        if (sprite != null)
        {
            Color c = startColor;
            c.a = Mathf.Lerp(startColor.a, 0f, frac * frac);
            sprite.color = c;
        }

        if (elapsed >= lifetime) Destroy(gameObject);
    }
}

/// <summary>
/// La frase que nace en el suelo y sube hasta salir de la pantalla, con el
/// total curado colgando debajo.
///
/// ====================== POR QUÉ SUBE TANTO ======================
///
/// El encargo pide expresamente que ascienda "hasta salir de la pantalla", y
/// eso la separa de todo el resto del texto flotante del juego: un
/// `DamageNumber` sube medio metro y se apaga en un segundo. Acá el recorrido
/// ES el efecto — la frase tiene que dar tiempo a leerse entera mientras sube,
/// y después irse del todo en vez de evaporarse en el medio.
///
/// ====================== NO TAPA LA PELEA ======================
///
/// Nace a la altura de los pies y no sobre la cabeza del jugador, se va hacia
/// arriba enseguida, y el cartel del `+X HP` va DEBAJO de la frase en vez de al
/// lado: el eje vertical es el que menos cuerpo del jugador cruza. Es el
/// cuidado que el encargo pide en la última línea del apartado 4.
/// </summary>
public class RisingPhrase : MonoBehaviour
{
    private static readonly List<RisingPhrase> activePhrases = new List<RisingPhrase>();
    private static GameObject shopPanel;

    /// <summary>Dónde nace, respecto del jugador. Negativo: en el suelo, a sus
    /// pies — que es lo que pide el encargo y además la deja lo más lejos
    /// posible de la mitad de la pantalla donde pasa la pelea.</summary>
    private const float GroundOffset = -1.7f;

    /// <summary>A cuantos caracteres se parte la frase en dos renglones.
    ///
    /// ESTO SALIO DE MIRAR LA MAQUETA, no de pensarlo. En un solo renglon y al
    /// tamanio original, la frase mas larga medis mas de diez unidades de
    /// mundo —media pantalla de ancho— y pasaba por encima del jugador y de
    /// los enemigos mientras subia. El encargo pide expresamente lo contrario
    /// en la ultima linea de su apartado 4.
    ///
    /// Partida en dos y achicada, ocupa menos de la mitad y se lee como un
    /// subtitulo en vez de como un cartel atravesado en el medio de la pelea.
    /// Se corta en un ESPACIO y no a caracter fijo, para no partir palabras.</summary>
    private const int WrapAt = 26;

    private const float RiseSpeed = 1.5f;

    /// <summary>Cuánto dura el viaje. Suficiente para leer la frase más larga
    /// con calma; a esta velocidad son más de seis unidades de mundo, o sea
    /// bastante más de lo que mide la pantalla de alto.</summary>
    private const float Lifetime = 4.5f;

    private TextMesh phraseText;
    private TextMesh healText;
    private float elapsed;

    private void Awake()
    {
        if (!activePhrases.Contains(this)) activePhrases.Add(this);
    }

    private static bool IsBlockingPanelOpen()
    {
        if (FullScreenPanels.AnyOpen) return true;
        if (shopPanel == null) shopPanel = UiFind.InCanvas("ShopPanel");
        return shopPanel != null && shopPanel.activeInHierarchy;
    }

    /// <summary>Elimina las frases motivacionales que ya estaban flotando
    /// para que no reaparezcan encima de la tienda al cerrarla.</summary>
    public static void DismissForShop()
    {
        for (int i = activePhrases.Count - 1; i >= 0; i--)
        {
            RisingPhrase phrase = activePhrases[i];
            if (phrase != null) Destroy(phrase.gameObject);
            else activePhrases.RemoveAt(i);
        }

        activePhrases.Clear();
    }

    private void OnDestroy()
    {
        activePhrases.Remove(this);
    }

    public static void Play(Vector2 playerPosition, string phrase, Color phraseColor,
        int healedTotal, Color healColor)
    {
        if (IsBlockingPanelOpen()) return;

        GameObject obj = new GameObject("FraseDeLaVarita");
        obj.transform.position = new Vector3(playerPosition.x,
            playerPosition.y + GroundOffset, 0f);

        RisingPhrase rising = obj.AddComponent<RisingPhrase>();

        rising.phraseText = BuildText(obj.transform, Vector3.zero, Wrap(phrase),
            phraseColor, 0.032f);

        // EL `+X HP` VA DEBAJO Y EN VERDE, y acompaña a la frase todo el viaje:
        // el encargo pide que los dos se vean a la vez ("mientras se reproduce
        // la frase"). Colgados del mismo objeto suben juntos y no hay forma de
        // que uno se vaya antes que el otro.
        rising.healText = BuildText(obj.transform, new Vector3(0f, -0.52f, 0f),
            "+" + healedTotal + " HP", healColor, 0.045f);
    }

    /// <summary>Parte la frase en dos renglones por el espacio mas cercano al
    /// medio. Ver `WrapAt`.</summary>
    private static string Wrap(string phrase)
    {
        if (string.IsNullOrEmpty(phrase) || phrase.Length <= WrapAt) return phrase;

        // Se busca hacia atras desde el corte: hacia adelante, una frase con
        // una palabra larga justo ahi dejaria el primer renglon muy pasado.
        int cut = phrase.LastIndexOf(' ', Mathf.Min(WrapAt, phrase.Length - 1));

        if (cut <= 0) return phrase;

        return phrase.Substring(0, cut) + "\n" + phrase.Substring(cut + 1);
    }

    private static TextMesh BuildText(Transform parent, Vector3 localPosition,
        string content, Color color, float characterScale)
    {
        GameObject obj = new GameObject("Texto");
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPosition;

        TextMesh text = obj.AddComponent<TextMesh>();
        text.text = content;
        text.color = color;
        text.fontSize = 64;
        text.characterSize = characterScale;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;

        MeshRenderer renderer = obj.GetComponent<MeshRenderer>();

        if (renderer != null)
        {
            renderer.sortingLayerName = "Default";
            renderer.sortingOrder = 12;
        }

        return text;
    }

    private void Update()
    {
        // También cubre una apertura directa del panel desde otra interfaz.
        if (IsBlockingPanelOpen())
        {
            Destroy(gameObject);
            return;
        }

        elapsed += Time.deltaTime;

        transform.position += Vector3.up * RiseSpeed * Time.deltaTime;

        // SE DESVANECE RECIÉN AL FINAL, y no de a poco desde el principio: una
        // frase que empieza a borrarse apenas aparece es una frase que hay que
        // apurarse a leer.
        float frac = Mathf.Clamp01(elapsed / Lifetime);
        float alpha = frac < 0.75f ? 1f : 1f - (frac - 0.75f) / 0.25f;

        Fade(phraseText, alpha);
        Fade(healText, alpha);

        if (elapsed >= Lifetime) Destroy(gameObject);
    }

    private static void Fade(TextMesh text, float alpha)
    {
        if (text == null) return;

        Color c = text.color;
        c.a = alpha;
        text.color = c;
    }
}
