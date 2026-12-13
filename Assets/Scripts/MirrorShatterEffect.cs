using UnityEngine;

/// <summary>
/// La pantalla vista a través de un cristal roto, pedazo por pedazo.
///
/// ====================== QUIETO, NO TEMBLANDO ======================
///
/// La versión anterior hacía ondular cada esquirla con un seno sobre el
/// tiempo. En pantalla no se leía como un vidrio roto: se leía como muchas
/// escenas moviéndose a la vez, y era ilegible. Ahora cada pedazo se corre
/// UNA vez al romperse y se queda exactamente ahí hasta que lo paguen.
///
/// Un cristal roto está quieto. Es justamente la quietud la que deja ver que
/// está mal puesto — lo que se mueve, el ojo lo acepta como animación.
///
/// ====================== EL DESENFOQUE DEJA JUGAR ======================
///
/// Mucho desenfoque pero sin tapar: tienen que verse las siluetas para poder
/// esquivar, y el jugador sigue moviéndose y peleando abajo. Lo que SÍ queda
/// inutilizable es la interfaz que haya detrás de un pedazo sin pagar, y eso
/// no lo hace este efecto: lo hace `MirrorShardBlockers`, tapando los clics.
/// Son dos cosas distintas —ver y poder tocar— y conviene que lo sigan
/// siendo.
///
/// ====================== POR QUÉ ALCANZA AL HUD ======================
///
/// Porque el Canvas de este juego está en **Screen Space - Camera** (ver
/// `UiAboveWorld`), así que la interfaz se dibuja DENTRO de lo que la cámara
/// entrega y este post-proceso la agarra igual que al mundo. Es lo que hace
/// posible que un pedazo roto tape de verdad el pedazo de HUD que tiene
/// detrás. El HUD de emergencia (`MirrorRepairHud`) vive aparte, en su propio
/// Canvas en Overlay, justamente para escaparle a esto.
/// </summary>
[RequireComponent(typeof(Camera))]
public class MirrorShatterEffect : MonoBehaviour
{
    /// <summary>Cuánto se corre un pedazo por cada moneda que le falta, en
    /// fracción de pantalla.
    ///
    /// ====================== BAJADO, Y MUCHO ======================
    ///
    /// Estuvo en 0.024, que para un pedazo de 5 monedas daba un 12% de
    /// pantalla. En un render aislado se veía bien; jugando era otra cosa —
    /// con la imagen entera partida y cada trozo corrido medio cuerpo, no se
    /// leía "hay un vidrio roto delante" sino "se rompió el juego".
    ///
    /// Con 0.006 el peor pedazo se corre un 3%: alcanza para ver que no
    /// encaja y no alcanza para perder de vista nada. Vale para todas las
    /// dificultades — lo que la dificultad cambia es CUÁNTOS pedazos y
    /// cuánto cuestan, no cuánto estorba cada uno.</summary>
    private const float OffsetPerLevel = 0.006f;

    /// <summary>Radio del suavizado por moneda que falta, en téxeles.
    ///
    /// CASI NADA, y es el valor pedido: "que apenas alcance a desenfocarse lo
    /// más mínimo". Estuvo en 2.6 con un promedio de 25 tomas, y eso no
    /// empañaba el vidrio: pisoteaba el pixel art hasta convertirlo en
    /// manchas. Con 0.35 y las cuatro tomas en diagonal del shader, el peor
    /// pedazo se ablanda menos de dos téxeles — se nota que hay algo delante
    /// y nada más.</summary>
    private const float BlurPerLevel = 0.35f;

    /// <summary>Qué tan rápido el pedazo se acomoda hacia su posición nueva
    /// después de un clic. No salta: se acomoda, y ese deslizamiento es lo
    /// que hace sentir que la moneda hizo algo.</summary>
    private const float SettleSpeed = 4.5f;
    private const int MaximumStackingBrokenMirrors = 5;
    /// <summary>A partir de cuántos espejos rotos SIN REPARAR el Gato se
    /// mete. Era cuatro fijo; ahora lo decide la dificultad.
    ///
    /// EN FACIL BASTAN DOS. Es donde está el jugador que todavía no entendió
    /// la mecánica del espejo, y dejarlo llegar a cuatro es dejarlo cavar el
    /// pozo entero antes de ofrecerle la escalera. En Normal y Difícil son
    /// tres: ahí romper espejos ya es una decisión, no un accidente.</summary>
    private static int BrokenMirrorCountForRestartAdvice
    {
        get
        {
            return GameDifficulty.Current == DifficultyLevel.Facil ? 2 : 3;
        }
    }
    private const int DeathsPerRestartAdvice = 5;

    private static MirrorShatterEffect instance;
    private static int deathsWithSevereFracture;

    // ====================== LA AYUDA DEL GATO, UNA POR CRISTAL ======================
    //
    // Pedido: "el primer prestamo sera cuando player lleve + de 10 y entre 20
    // muertes (random sera el trigger) con el espejo roto (...) solo saldra
    // una vez ofreciendo la ayuda por espejo roto (ojo: si durante 1 espejo
    // roto se rompio otro no importa, contara como 1 solo espejo roto para
    // esta condicion)".
    //
    // Y "un solo espejo roto" ya estaba resuelto sin querer: el cristal de
    // pantalla es UNO (ver `Shatter`). Romper otro espejo con el cristal sin
    // reparar no sortea uno nuevo, encarece el que hay. Asi que el episodio
    // empieza donde nace el `Grid` y termina donde `Clear` lo borra, y las
    // tres variables de abajo viven exactamente ese rato.

    /// <summary>Muertes del jugador desde que se rompio este cristal. Cuenta
    /// con CUALQUIER espejo roto, no con los dos o tres que pide el consejo
    /// de reiniciar: el pedido dice "con el espejo roto", a secas.</summary>
    private static int deathsThisShatter;

    /// <summary>En que muerte se ofrece, sorteado al romperse el cristal.
    ///
    /// SORTEADO Y NO FIJO porque, fijo, el jugador que ya lo vio una vez
    /// sabria contar las muertes que le faltan — y la ayuda dejaria de llegar
    /// como un rescate para llegar como un trámite.</summary>
    private static int catOfferAtDeath;

    private static bool catOfferSpent;

    /// <summary>El rango del sorteo: "mas de 10 y entre 20".</summary>
    private const int CatOfferMinDeaths = 11;
    private const int CatOfferMaxDeaths = 19;

    /// <summary>El cristal roto de ahora. Null si no hay ninguno.</summary>
    public static MirrorShardGrid Grid { get; private set; }

    public static bool Active => Grid != null;

    private Material material;
    /// <summary>Tiene que medir lo mismo que `MAX_SHARDS` del shader.</summary>
    private readonly Vector4[] shardData = new Vector4[32];

    /// <summary>Lo que se está mostrando, que persigue a lo que el modelo
    /// dice. Separado del modelo porque el modelo salta de golpe al pagar y
    /// esto tiene que llegar deslizándose.</summary>
    private float[] shown;

    private float glueFade = 1f;

    /// <summary>Lo rompió alguien: se sortea el cristal y arranca todo.
    ///
    /// SI YA HABÍA UNO ROTO, NO SE SORTEA OTRO. Dos espejos rotos a la vez
    /// comparten el mismo cristal de pantalla —hay una sola pantalla— y
    /// sortear de nuevo le borraría al jugador lo que ya llevaba pagado.
    /// Del segundo al quinto espejo roto, se vuelven a cobrar piezas que ya
    /// estaban arregladas; después de cinco, ese aumento se detiene (ver
    /// `Reshatter`).</summary>
    public static void Shatter()
    {
        Ensure();
        // Cada nueva rotura devuelve al modo de combate para que el jugador
        // pueda reunir primero las monedas del coste recién añadido.
        MirrorRepairHud.SetRepairMode(false);

        if (Grid == null)
        {
            Grid = MirrorShardGrid.Roll();
            if (instance != null) instance.ResetShown();

            // Empieza el episodio: desde aca se cuentan las muertes y se
            // sortea en cual de ellas aparece el Gato.
            deathsThisShatter = 0;
            catOfferSpent = false;
            catOfferAtDeath = Random.Range(CatOfferMinDeaths, CatOfferMaxDeaths + 1);
        }
        else
        {
            // Cada espejo vuelve a cobrar los fragmentos que ya se habían
            // reparado, pero la dificultad acumulada tiene un techo. A partir
            // del sexto espejo roto, la pantalla no vuelve a encarecerse.
            if (BreakableMirror.BrokenCount <= MaximumStackingBrokenMirrors)
                Reshatter();
        }

        MirrorRepairHud.Show();
        MirrorShardBlockers.Rebuild();
    }

    /// <summary>Un espejo adicional roto con el cristal todavía sin arreglar:
    /// a los pedazos ya pagados se les vuelve a poner precio. No se agregan
    /// pedazos nuevos —la pantalla es una sola— pero romper varios espejos
    /// cuesta más, hasta el límite de cinco.</summary>
    private static void Reshatter()
    {
        int maxPrice = MirrorShardGrid.MaxPrice();

        for (int i = 0; i < Grid.Shards.Length; i++)
        {
            MirrorShardGrid.Shard shard = Grid.Shards[i];

            shard.Price += Random.Range(1, maxPrice + 1);

            float angle = Random.Range(0f, Mathf.PI * 2f);
            shard.Direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

            Grid.Shards[i] = shard;
        }
    }

    /// <summary>Se arreglaron todos: el cristal se va.</summary>
    public static void Clear()
    {
        Grid = null;
        deathsWithSevereFracture = 0;
        deathsThisShatter = 0;
        catOfferSpent = false;
        MirrorShadePhrases.ResetIntroductionSequence();

        MirrorShardBlockers.Clear();
        MirrorRepairHud.Hide();

        if (instance != null) instance.glueFade = 1f;
    }

    /// <summary>Cuenta muertes del jugador mientras hay al menos cuatro
    /// espejos rotos. Cada cinco de esas muertes recomienda empezar otra
    /// partida; reparar todos los espejos reinicia la cuenta.</summary>
    public static bool RegisterPlayerDeath()
    {
        if (Grid == null || BreakableMirror.BrokenCount < BrokenMirrorCountForRestartAdvice)
            return false;

        deathsWithSevereFracture++;
        return deathsWithSevereFracture % DeathsPerRestartAdvice == 0;
    }

    public static void ResetRunWarnings()
    {
        deathsWithSevereFracture = 0;
    }

    /// <summary>Anota una muerte con el cristal roto y contesta si AHORA es
    /// cuando el Gato se mete.
    ///
    /// Devuelve true UNA SOLA VEZ por cristal. Lo que pase despues —si
    /// ofrece el prestamo o explica por que esta vez no— lo decide
    /// `CatDebtOffer`, que es quien sabe si ya hay una deuda abierta.
    ///
    /// Va aparte de `RegisterPlayerDeath`, que es el consejo seco de empezar
    /// de nuevo y sale cada cinco muertes: son dos cosas distintas con dos
    /// ritmos distintos, y mezclarlas ataba la ayuda del Gato a un contador
    /// que no es el suyo.</summary>
    public static bool RegisterDeathAskingCat()
    {
        if (Grid == null) return false;

        deathsThisShatter++;

        if (catOfferSpent || deathsThisShatter < catOfferAtDeath) return false;

        catOfferSpent = true;
        return true;
    }

    /// <summary>Cuantas muertes lleva este cristal, y en cual aparece el
    /// Gato. Lo mira el simulador.</summary>
    public static int DeathsThisShatter => deathsThisShatter;

    public static int CatOfferAtDeath => catOfferAtDeath;

    /// <summary>Cuánto costaría pagar TODO lo que queda roto ahora mismo. Es
    /// lo que el Gato presta.</summary>
    public static int PriceToFixEverything()
    {
        return Grid != null ? Grid.RemainingPrice : 0;
    }

    /// <summary>Arranca el desvanecido del pegamento. Lo llama
    /// `MirrorGlueFade` cuando termina de soltar sus tiras.</summary>
    public static void FadeGlue(float amount)
    {
        if (instance != null) instance.glueFade = Mathf.Clamp01(amount);
    }

    private static void Ensure()
    {
        if (instance != null) return;

        Camera main = Camera.main;
        if (main == null) return;

        instance = main.GetComponent<MirrorShatterEffect>();
        if (instance == null) instance = main.gameObject.AddComponent<MirrorShatterEffect>();
    }

    private void ResetShown()
    {
        shown = new float[Grid.Count];

        for (int i = 0; i < shown.Length; i++) shown[i] = Grid.Shards[i].Intensity;
    }

    private void Update()
    {
        if (Grid == null) return;

        if (shown == null || shown.Length != Grid.Count) ResetShown();

        // Los bloqueadores y el tablero se arman cuando se rompe el espejo,
        // pero ahí el Canvas puede no existir todavía (primer cuadro de una
        // escena recién cargada). Reintentarlo acá es lo que impide el peor
        // caso posible: la pantalla rota sin forma de repararla.
        MirrorShardBlockers.EnsureBuilt();
        MirrorRepairHud.Show();

        for (int i = 0; i < shown.Length; i++)
        {
            shown[i] = Mathf.MoveTowards(shown[i], Grid.Shards[i].Intensity,
                SettleSpeed * Time.unscaledDeltaTime);
        }
    }

    private void OnRenderImage(RenderTexture src, RenderTexture dest)
    {
        // ====================== EL CRISTAL SIGUE AHI CON EL MENU ABIERTO ======================
        //
        // Hubo una version que apagaba el efecto entero mientras hubiera una
        // ventana grande abierta. Resolvia el problema —el menu salia
        // legible— pero tirando abajo media escena: el cristal roto
        // desaparecia de golpe y volvia al cerrar, y el jugador perdia de
        // vista lo que esta tratando de arreglar justo cuando mira sus
        // estadisticas.
        //
        // Lo que hacia falta no era apagar el vidrio: era sacar al MENU de
        // adentro del vidrio, y de eso se encarga `MenuScreenLayout`
        // mudandolo a un Canvas en Overlay mientras esta abierto.
        if (Grid == null || shown == null)
        {
            Graphics.Blit(src, dest);
            return;
        }

        if (material == null && !BuildMaterial())
        {
            Graphics.Blit(src, dest);
            return;
        }

        for (int i = 0; i < shardData.Length; i++)
        {
            if (i >= Grid.Count)
            {
                shardData[i] = Vector4.zero;
                continue;
            }

            MirrorShardGrid.Shard shard = Grid.Shards[i];

            // Lo que se muestra persigue al modelo; el precio decide cuánto.
            float level = shown[i] * shard.Price;

            // La cuarta componente es CUANTO LE FALTA, de 1 a 0 — no una
            // bandera de "ya esta". Con ese solo numero el shader decide
            // cuanto oscurecer el pedazo, cuanto marcar su junta y cuando
            // pintarle el borde dorado; con dos valores separados podian
            // contradecirse.
            shardData[i] = new Vector4(
                shard.Direction.x * level * OffsetPerLevel,
                shard.Direction.y * level * OffsetPerLevel,
                level * BlurPerLevel,
                shown[i]);
        }

        material.SetVectorArray("_Shards", shardData);
        material.SetFloat("_Cols", Grid.Columns);
        material.SetFloat("_Rows", Grid.Rows);
        material.SetFloat("_GlueFade", glueFade);

        Graphics.Blit(src, dest, material);
    }

    private bool BuildMaterial()
    {
        Shader shader = Shader.Find("Hidden/MirrorShatter");

        if (shader == null)
        {
            // ====================== EL SHADER TIENE QUE IR EN EL BUILD ======================
            //
            // ESTE AVISO EXISTE PORQUE SU AUSENCIA COSTO UN BUG ENTERO. El
            // efecto funcionaba en el editor y NO en la build, sin una sola
            // linea en la consola: al compilar, Unity saca los shaders que no
            // referencia ningun material de ninguna escena, y este solo se
            // pide por nombre en tiempo de ejecucion. La solucion esta en
            // Graphics Settings -> Always Included Shaders.
            Warn("falta el shader 'Hidden/MirrorShatter'. Agregalo en Project "
                + "Settings > Graphics > Always Included Shaders.");
            return false;
        }

        if (!shader.isSupported)
        {
            Warn("esta maquina no soporta 'Hidden/MirrorShatter'.");
            return false;
        }

        material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };

        return true;
    }

    private static bool warned;

    private static void Warn(string message)
    {
        if (warned) return;

        warned = true;
        Debug.LogWarning("MirrorShatterEffect: " + message);
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;

        if (material == null) return;

        if (Application.isPlaying) Destroy(material);
        else DestroyImmediate(material);
    }
}
