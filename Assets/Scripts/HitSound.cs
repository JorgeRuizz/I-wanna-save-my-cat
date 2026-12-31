using UnityEngine;

/// <summary>
/// El golpe general se sintetiza por código; los impactos de flecha usan sus
/// grabaciones, una por material.
///
/// ====================== UNA FLECHA SUENA SEGUN DONDE PEGA ======================
///
/// Pedido: el impacto contra enemigos usa la grabación de flecha dando en el
/// blanco, y el impacto contra cajas usa la de flecha contra madera.
///
/// Las dos salen de `Resources`, y las dos SE RECORTAN AL CARGARLAS: la del
/// blanco trae TRES flechazos seguidos con el ruido de la sala entre uno y
/// otro, y la de madera trae el vuelo de la flecha antes del golpe, que son
/// casi dos décimas de retraso entre el impacto y su sonido.
///
/// El recorte se hace sobre las muestras y no sobre el archivo (ver
/// `AudioSlice`): cortado a mano, el MP3 empieza en mitad del flujo y queda
/// a merced de lo tolerante que sea el importador — y cuando no lo
/// decodifica, el clip entra con cero muestras y el impacto no suena.
///
/// QUIEN DECIDE EL MATERIAL VIVE ACA, en `SurfaceOf`, y no en quien dispara:
/// el día que algo nuevo sea de madera se agrega en un solo renglón, y no hay
/// forma de que dos lugares contesten distinto.
///
/// ====================== POR QUÉ SINTETIZADO ======================
///
/// Los golpes generales todavía usan este sonido sintetizado. Las flechas
/// tienen su clip propio y entran por `PlayArrowHit`, sin reemplazar los golpes
/// de daga, enemigos, cajas u otros objetos.
///
/// Y se crea igual que todo lo demás acá: por código. Los sprites de este juego
/// se dibujan píxel a píxel en `*SpriteFactory`, así que un clip generado
/// muestra a muestra es la misma idea aplicada al oído. La ventaja concreta es
/// la misma, además: los parámetros quedan a la vista y se afinan cambiando un
/// número, sin volver a exportar un archivo.
///
/// ====================== CÓMO SE ARMA UN GOLPE ======================
///
/// Un impacto contundente son tres cosas a la vez, y ninguna dura nada:
///
///   1. UN CHASQUIDO de ruido blanco al principio, cortísimo. Es el "tac" del
///      contacto — lo que dice que dos cosas se tocaron.
///   2. UN CUERPO grave que baja de tono mientras se apaga. Es el peso: sin
///      esto el golpe suena a clic de ratón.
///   3. UN APAGADO RÁPIDO, exponencial. Un impacto no tiene cola; si la
///      tuviera sonaría a campana.
///
/// Es la receta de un golpe de madera/cuero, que es la sensación pedida —
/// parecida a la de Minecraft sin ser la de Minecraft: aquella es más seca y
/// más aguda, con el cuerpo casi ausente. Acá el cuerpo pesa más y el chasquido
/// es más corto.
///
/// ====================== NO SE PUEDE OÍR DESDE ACÁ ======================
///
/// Y hay que decirlo: no tengo forma de escuchar el resultado, así que los
/// números de abajo son una receta razonada, no una afinada de oído. Los cuatro
/// que importan están arriba del todo y comentados uno por uno para que
/// moverlos sea cuestión de un número.
/// </summary>
public static class HitSound
{
    /// <summary>Cuánto dura todo, en segundos. Muy corto a propósito: un golpe
    /// que dura más de un parpadeo deja de leerse como impacto.</summary>
    private const float Duration = 0.12f;

    /// <summary>Qué tan rápido se apaga. Más alto, más seco.</summary>
    private const float Decay = 38f;

    /// <summary>De qué tono a qué tono cae el cuerpo, en hercios. Grave porque
    /// es lo que le da peso; la caída es lo que lo hace sonar a golpe y no a
    /// nota.</summary>
    private const float BodyStartHz = 190f;
    private const float BodyEndHz = 55f;

    /// <summary>Cuánto del total es el chasquido inicial de ruido. Un décimo:
    /// lo justo para que se oiga el contacto.</summary>
    private const float ClickPortion = 0.1f;

    /// <summary>Cuánto pesa el ruido contra el cuerpo grave.</summary>
    private const float ClickLevel = 0.55f;
    private const float BodyLevel = 0.75f;

    private const float HitVolume = 0.7f;
    private const float EnemyHitVolume = 0.24f;
    private const float EnemyArrowVolume = 0.15f;
    private const int EnemyLayer = 9;

    private const int SampleRate = 44100;

    private static AudioClip clip;
    private static AudioClip arrowFleshClip;
    private static AudioClip arrowWoodClip;
    private static AudioClip daggerFleshClip;
    private static AudioSource source;

    /// <summary>Suena un golpe. `strength` de 0 a 1 ajusta el volumen, para que
    /// un golpe fuerte se oiga más fuerte sin tener que sintetizar otro clip.</summary>
    public static void Play(float strength = 1f, GameObject target = null)
    {
        AudioSource speaker = Speaker();
        if (speaker == null) return;

        // UN POCO DE TONO AL AZAR EN CADA GOLPE. Es el detalle que evita el
        // efecto ametralladora: diez golpes idénticos seguidos se oyen como un
        // bug de audio, y variar el pitch un 12% los vuelve diez golpes.
        speaker.pitch = Random.Range(0.88f, 1.12f);

        speaker.PlayOneShot(Clip(), Mathf.Clamp01(strength) * (IsEnemy(target) ? EnemyHitVolume : HitVolume));
    }

    /// <summary>Sonido de impacto para una flecha que golpeó algo. El clip
    /// sale de qué está hecho `target`; comparte el altavoz del resto de los
    /// golpes.</summary>
    public static void PlayArrowHit(float strength, GameObject target)
    {
        AudioClip hit = SurfaceOf(target) ? WoodClip() : FleshClip();
        if (hit == null) return;

        AudioSource speaker = Speaker();
        if (speaker == null) return;

        speaker.pitch = Random.Range(0.96f, 1.04f);
        speaker.PlayOneShot(hit, Mathf.Clamp01(strength) * (IsEnemy(target) ? EnemyArrowVolume : HitVolume));
    }

    public static bool HasDaggerImpact(GameObject target)
    {
        return IsEnemy(target) || (target != null && target.GetComponent<BreakableCrate>() != null);
    }

    public static void PlayDaggerHit(float strength, GameObject target)
    {
        if (target.GetComponent<BreakableCrate>() != null)
        {
            PlayArrowHit(strength, target);
            return;
        }

        if (daggerFleshClip == null) daggerFleshClip = Resources.Load<AudioClip>("flesh-impact");
        AudioSource speaker = Speaker();
        if (daggerFleshClip == null || speaker == null) return;

        speaker.pitch = Random.Range(0.95f, 1.05f);
        speaker.PlayOneShot(daggerFleshClip, Mathf.Clamp01(strength) * 0.52f);
    }

    private static bool IsEnemy(GameObject target)
    {
        return target != null && (target.layer == EnemyLayer
            || target.GetComponent<RiftScarab>() != null
            || target.GetComponent<RiftVampire>() != null
            || target.GetComponent<MirrorShade>() != null);
    }

    /// <summary>True si lo que recibió el flechazo es de madera.
    ///
    /// SE PREGUNTA POR COMPONENTE Y UNO POR UNO, en vez de mirar una clase
    /// base: de `BreakableLootObjectBase` también cuelga `SpawnPointObjective`,
    /// que es un portal de la Grieta y de madera no tiene nada. Una lista de
    /// tres renglones dice la verdad; una clase base diría una casi-verdad.</summary>
    private static bool SurfaceOf(GameObject target)
    {
        if (target == null) return false;

        return target.GetComponent<BreakableCrate>() != null
            || target.GetComponent<Bookshelf>() != null
            || target.GetComponent<Barricade>() != null;
    }

    // ====================== DONDE ESTA CADA GOLPE ======================
    //
    // Medido con `Tools/sim_sonidos_de_flecha.py`, que lee la envolvente del
    // MP3 sin decodificarlo. Son segundos dentro de la grabacion original.

    /// <summary>El primero de los tres flechazos de la grabacion del blanco.
    /// El ataque entra a los 0.288 s; se arranca un poco antes para no
    /// comerselo, y se corta cuando la cola se funde con el ruido de sala.</summary>
    private const float FleshFrom = 0.27f;
    private const float FleshTo = 0.66f;

    /// <summary>El golpe en madera.
    ///
    /// ====================== EMPIEZA EN EL GOLPE, NO ANTES ======================
    ///
    /// Se reporto que el golpe de la caja "empieza despues de haber recibido
    /// el golpe". Vuelto a medir con `Tools/mp3_envelope.py`, granulo por
    /// granulo (12 ms cada uno): la grabacion trae primero el vuelo de la
    /// flecha —ganancia 135 subiendo a 164— y el impacto entra entre 0.192 y
    /// 0.204, cuando la ganancia salta a 181.
    ///
    /// El corte arrancaba en 0.185, o sea hasta 19 ms ANTES del impacto. En un
    /// juego a 60 cuadros eso es mas de un cuadro de vuelo de flecha sonando
    /// antes del golpe, y para un sonido percusivo cualquier arranque previo
    /// se oye como retraso: el oido marca el momento en el pico, no en el
    /// primer sample.
    ///
    /// 0.196 cae en medio de la ventana donde esta el transitorio, asi que el
    /// error maximo es de 6 ms en cualquier direccion — por debajo de lo que
    /// se nota. Mas tarde empezaria a comerse el ataque, que suena peor que
    /// llegar tarde: sin el golpe seco no queda madera, queda un golpe sordo.</summary>
    private const float WoodFrom = 0.196f;
    private const float WoodTo = 0.58f;

    private static AudioClip FleshClip()
    {
        if (arrowFleshClip == null)
        {
            arrowFleshClip = AudioSlice.Cut(
                Resources.Load<AudioClip>("arrow-hit-enemy"),
                FleshFrom, FleshTo, "FlechazoEnCarne");
        }

        return arrowFleshClip;
    }

    private static AudioClip WoodClip()
    {
        if (arrowWoodClip == null)
        {
            arrowWoodClip = AudioSlice.Cut(
                Resources.Load<AudioClip>("arrow-hit-wood"),
                WoodFrom, WoodTo, "FlechazoEnMadera");
        }

        return arrowWoodClip;
    }

    private static AudioClip Clip()
    {
        if (clip != null) return clip;

        int samples = Mathf.RoundToInt(SampleRate * Duration);
        float[] data = new float[samples];

        int clickSamples = Mathf.Max(1, Mathf.RoundToInt(samples * ClickPortion));

        float phase = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)samples;

            // El cuerpo: un seno que baja de tono. Se integra la frecuencia en
            // vez de calcular `sin(2*pi*f*t)` con una f variable — hacerlo así
            // produciría saltos de fase audibles, que es el clásico de los
            // barridos de tono mal hechos.
            float hz = Mathf.Lerp(BodyStartHz, BodyEndHz, t);
            phase += 2f * Mathf.PI * hz / SampleRate;

            float body = Mathf.Sin(phase) * BodyLevel;

            // El chasquido: ruido, solo al principio.
            float click = i < clickSamples
                ? Random.Range(-1f, 1f) * ClickLevel * (1f - i / (float)clickSamples)
                : 0f;

            // Y el apagado exponencial, que es lo que lo deja seco.
            float envelope = Mathf.Exp(-Decay * t);

            data[i] = Mathf.Clamp((body + click) * envelope, -1f, 1f);
        }

        clip = AudioClip.Create("GolpeSintetizado", samples, 1, SampleRate, false);
        clip.SetData(data, 0);

        return clip;
    }

    /// <summary>Un único `AudioSource` para todos los golpes.
    ///
    /// UNO SOLO Y NO UNO POR ENEMIGO. `PlayOneShot` mezcla varias voces sobre
    /// la misma fuente, así que un solo altavoz basta para una pelea entera —
    /// y poner un `AudioSource` en cada goblin, cada caja y cada barricada
    /// (todo lo que lleva `HitFeedback`) serían cientos de componentes para
    /// reproducir el mismo clip.
    ///
    /// SIN ESPACIALIZAR, a propósito: el golpe es información para el jugador,
    /// no un objeto del mundo. Un impacto que suena más bajo porque pasó en el
    /// borde de la pantalla es un impacto que el jugador se pierde.</summary>
    private static AudioSource Speaker()
    {
        if (source != null) return source;

        GameObject obj = new GameObject("AltavozDeGolpes");
        Object.DontDestroyOnLoad(obj);

        source = obj.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;

        // Anotado en el interruptor de efectos del menú: el jugador puede
        // callar los golpes sin callar la radio. Ver `SoundMute`.
        return SoundMute.Register(source);
    }
}
