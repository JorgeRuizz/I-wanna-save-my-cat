using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lo que sale del espejo cuando te parás enfrente con la Sombra encendida.
///
/// ====================== EL ESPEJO NO SABE COPIAR UNA COPIA ======================
///
/// La Sombra ya es un duplicado tuyo. Un espejo que la refleja tiene que
/// duplicar un duplicado, y eso es lo que no le sale: el reflejo vuelve mal
/// escrito —lleno de estática y cuadraditos, la misma falla que le provoca el
/// librero (ver `BookshelfJammer`)— y además vuelve HOSTIL.
///
/// Es la misma idea que el espejo roto, al revés. Romper el espejo te suelta
/// un reflejo que no se va hasta que pagues; pasar enfrente con la Sombra te
/// suelta uno que se va solo. Uno castiga un error, el otro cobra peaje por
/// caminar distraído con la habilidad prendida.
///
/// ====================== POR QUÉ HAY TOPE Y ESPERA ======================
///
/// Sin las dos cosas, esto se rompe solo: el jugador que repara un espejo
/// tiene que pararse justo enfrente, así que sin espera saldría un reflejo
/// por cuadro y sin tope la sala se llenaría de perseguidores inmortales. No
/// es dificultad, es que la mecánica dejaría de poder jugarse.
///
/// El tope y la espera son GLOBALES, no por espejo: lo que se limita es
/// cuántos reflejos tuyos puede haber sueltos a la vez, y eso no depende de
/// cuántos cristales haya colgados. Con un contador por espejo, una sala con
/// cuatro espejos daría doce reflejos.
///
/// ====================== Y DURAN SEGÚN LA DIFICULTAD ======================
///
/// En rangos sorteados, no en números fijos — la misma decisión y por el
/// mismo motivo que `GameDifficulty.GetHitsBeforeLeavingEnergyCenter`: con un
/// número exacto el jugador aprende a contar segundos y huir se vuelve
/// aritmética. Con un rango tiene que mirar lo que pasa.
/// </summary>
public static class MirrorReflectionShades
{
    /// <summary>Cuántos reflejos puede haber sueltos a la vez.
    ///
    /// SUBIO DE 3 A 6 cuando el cooldown paso a ser de cada espejo. Antes el
    /// tope casi nunca se notaba porque el cooldown compartido ya dejaba
    /// salir uno solo cada cinco segundos; ahora tres espejos seguidos sacan
    /// tres reflejos de una, y con el tope en 3 el cuarto espejo de un pasillo
    /// volveria a no hacer nada — el mismo sintoma, por otro motivo.
    ///
    /// Sigue habiendo tope porque el generador pone entre 4 y 8 espejos por
    /// nivel (y los duplica en los niveles altos, ver
    /// `ProceduralLevelGenerator.MirrorCountRange`): sin ningun limite, un
    /// cuarto lleno de espejos seria una pared de sombras.</summary>
    public const int MaxAlive = 6;

    /// <summary>Lo que ESE espejo tiene que esperar para volver a sacar uno.
    ///
    /// ====================== ES DE CADA ESPEJO ======================
    ///
    /// Era uno solo para todos, y por eso en un pasillo con tres espejos
    /// salia una sola sombra: el primero que se disparaba dejaba a los otros
    /// dos en espera cinco segundos, y para cuando se liberaba el jugador ya
    /// habia pasado de largo.
    ///
    /// Cada espejo lleva el suyo. Pasar enfrente de tres espejos saca tres
    /// sombras, que es lo que el dibujo promete: si el cristal te copia mal,
    /// te copian mal los tres.</summary>
    public const float Cooldown = 5f;

    /// <summary>A qué distancia de cualquiera de las dos losetas de enfrente
    /// se dispara. Se deja un margen pequeño porque el jugador nunca queda
    /// clavado en el centro exacto de una casilla.</summary>
    /// <summary>A cuantas CELDAS del espejo empieza a chupar.
    ///
    /// ====================== TRES CELDAS, Y SE MIDEN EN CELDAS ======================
    ///
    /// Era 1.15, que es "casi pegado": el jugador tenia que pararse encima de
    /// la loseta de enfrente. El pedido pide 3 celdas alrededor del espejo, que
    /// es una zona de verdad — se entra sin querer, que es justamente el punto.
    ///
    /// Se guarda en celdas y se convierte con el tamanio de celda del nivel
    /// (ver `CellSize`) en vez de escribir "3" en unidades de mundo: la rejilla
    /// de la escena mide 1x1 hoy, y el dia que un nivel use otra medida esto
    /// sigue queriendo decir tres losetas.</summary>
    public const float TriggerCells = 3f;

    /// <summary>El tamanio de celda del nivel, preguntado a la rejilla de los
    /// tilemaps en vez de escrito a mano. Si todavia no hay tilemap, 1 — que es
    /// lo que mide la rejilla de la escena.</summary>
    private static float CellSize
    {
        get
        {
            if (cachedCellSize > 0f) return cachedCellSize;

            UnityEngine.Tilemaps.Tilemap map =
                Object.FindObjectOfType<UnityEngine.Tilemaps.Tilemap>();

            if (map != null && map.layoutGrid != null && map.layoutGrid.cellSize.x > 0f)
                cachedCellSize = map.layoutGrid.cellSize.x;

            return cachedCellSize > 0f ? cachedCellSize : 1f;
        }
    }

    private static float cachedCellSize;

    public static float TriggerRange => TriggerCells * CellSize;

    /// <summary>Cuanto se puede correr el jugador de lado y seguir estando
    /// "enfrente". Media celda: la loseta en la que esta parado y ninguna mas.
    /// Ver el bloque de `TryTrigger` que proyecta la posicion.</summary>
    public static float LaneHalfWidth => 0.5f * CellSize;

    private static readonly List<MirrorShade> alive = new List<MirrorShade>();

    /// <summary>Cuando vuelve a estar listo CADA espejo. Ver `Cooldown`.
    ///
    /// La regla sigue viviendo acá y no en el espejo —todos los espejos de la
    /// sala tienen que seguir la misma— pero la CUENTA es de cada uno.</summary>
    private static readonly Dictionary<Component, float> readyAtPerMirror =
        new Dictionary<Component, float>();

    private static Health cachedPlayerHealth;

    /// <summary>Lo que cada espejo lleva chupado y todavia no convirtio, y el
    /// reflejo al que le esta pasando la energia. Ver `Siphon`.</summary>
    private static readonly Dictionary<Component, Siphon> siphons =
        new Dictionary<Component, Siphon>();

    /// <summary>El de los que preguntan sin decir quien son. Las sobrecargas
    /// viejas de `TryTrigger` permiten no pasar el espejo, y un diccionario no
    /// puede tener la llave nula: sin esto, ese camino tiraba excepcion en vez
    /// de chupar.</summary>
    private static readonly Siphon orphanSiphon = new Siphon();

    private static Siphon SiphonFor(Component mirror)
    {
        if (mirror == null) return orphanSiphon;

        Siphon siphon;
        if (!siphons.TryGetValue(mirror, out siphon))
        {
            siphon = new Siphon();
            siphons[mirror] = siphon;
        }

        return siphon;
    }

    /// <summary>
    /// EL SIFON DE UN ESPEJO: lo que le esta chupando a tu Sombra ahora mismo.
    ///
    /// ====================== POR QUE EL DISPARO SE PARTIO EN DOS ======================
    ///
    /// Antes esto era instantaneo: pisabas la loseta de enfrente y en ese mismo
    /// cuadro aparecia un reflejo hostil a tu espalda. El pedido es que esa
    /// aparicion se GANE — que primero se vea al espejo chupandote la Sombra y
    /// que la criatura sea lo que hizo con eso.
    ///
    /// Asi que el espejo ahora junta (`charge`) mientras te refleja, y recien
    /// convierte cuando junto bastante Y paso el tiempo minimo (ver
    /// `ShadowSiphon.MinChargeSeconds`). Si te vas antes, `Stop` te devuelve lo
    /// que te habia sacado: la chupada fallo.
    ///
    /// ====================== Y DESPUES SIGUE ALIMENTANDO AL SUYO ======================
    ///
    /// Nacido el reflejo, el espejo no vuelve a cero: mientras sigas parado ahi
    /// le sigue pasando energia A ESE MISMO (`shade`). Es el pedido textual —
    /// "mientras player permanezca mas en posicion donde se refleje, el espejo
    /// podra constante y rapidamente chupar energia... solo queda una sombra
    /// enemiga atacandole con el 100% de energia que le robo".
    ///
    /// Un reflejo nuevo por cada tanda habria dado lo contrario: varios
    /// enemigos flojos en vez de uno que crece. La version que se pidio es la
    /// que da miedo, y ademas es la unica que explica que te quedes sin Sombra.
    /// </summary>
    private class Siphon
    {
        private float charge;
        private float chargeTime;

        /// <summary>Energia chupada que todavia no se dibujo. Hace falta
        /// porque a 60 cuadros por segundo un cuadro chupa 0.0025, o sea un
        /// cuarto de particula: sin acumular la deuda, el redondeo se comeria
        /// el chorro entero y no se veria nada.</summary>
        private float moteDebt;

        /// <summary>El reflejo al que le esta pasando la energia. Compara con
        /// null a la manera de Unity, asi que cuando el reflejo se deshace esto
        /// vuelve a dar null solo y el espejo empieza a juntar para el
        /// siguiente.</summary>
        public MirrorShade Shade;

        /// <summary>Si el jugador estaba adentro del rango el cuadro pasado.
        ///
        /// ES EL CORAZON DEL "UNA POR CRUCE": el reflejo nace en el FLANCO, o
        /// sea en el cuadro en que esto pasa de false a true. Mirando solo "esta
        /// adentro" nacerian sesenta por segundo; mirando el flanco nace uno por
        /// entrada, y volver a entrar es un flanco nuevo.</summary>
        public bool Inside;

        /// <summary>Si ya junto para fabricar. Solo se consulta FUERA del
        /// cruce: el cruce fabrica igual (ver `TryTrigger`). Sigue haciendo
        /// falta para el caso del jugador que se queda adentro mientras su
        /// reflejo se deshace — ahi el espejo junta de nuevo y el siguiente
        /// nace cuando tiene con que.</summary>
        public bool ReadyToConvert => charge >= ShadowSiphon.BirthCost;

        /// <summary>Chupa lo que le toca a este cuadro, y lo muestra. Con
        /// `instant` chupa el piso de entrada de una.</summary>
        public void Drain(Vector2 mirrorAt, float instant = 0f)
        {
            chargeTime += Time.deltaTime;

            float wanted = instant > 0f
                ? instant
                : ShadowSiphon.DrainPerSecond * Time.deltaTime;

            float got = ShadowSiphon.Hold(wanted);
            if (got <= 0f) return;

            if (Shade != null) Shade.Feed(got);
            else charge += got;

            moteDebt += got;
            int motes = Mathf.FloorToInt(moteDebt / ShadowSiphon.MoteEnergy);
            if (motes <= 0) return;

            moteDebt -= motes * ShadowSiphon.MoteEnergy;
            ShadowSiphon.Pull(ShadowClone.Position, mirrorAt, motes);
        }

        /// <summary>El jugador se fue (o se quedo sin Sombra): lo que el espejo
        /// junto y no alcanzo a convertir VUELVE. Quedarselo dejaria a la
        /// Sombra achicada sin que haya ningun reflejo por ahi que lo
        /// justifique, que es exactamente el sintoma que nadie podria
        /// explicarse.</summary>
        public void Stop()
        {
            chargeTime = 0f;
            moteDebt = 0f;

            if (charge <= 0f) return;

            ShadowSiphon.Return(charge);
            charge = 0f;
        }

        /// <summary>Entrega lo juntado para convertirlo en reflejo.</summary>
        public float TakeCharge()
        {
            float taken = charge;

            charge = 0f;
            chargeTime = 0f;
            moteDebt = 0f;

            return taken;
        }
    }

    /// <summary>Cuántos hay sueltos ahora. Poda de paso los que ya se
    /// fueron: su `Destroy` no avisa, y sin esto el tope se llenaría de
    /// fantasmas y no saldría nunca más ninguno.</summary>
    public static int Alive
    {
        get
        {
            for (int i = alive.Count - 1; i >= 0; i--)
            {
                if (alive[i] == null) alive.RemoveAt(i);
            }

            return alive.Count;
        }
    }

    /// <summary>Lo que le falta a ESE espejo. Sin espejo, cero.</summary>
    public static float CooldownRemaining(Component mirror)
    {
        float ready;
        if (mirror == null || !readyAtPerMirror.TryGetValue(mirror, out ready)) return 0f;

        return Mathf.Max(0f, ready - Time.time);
    }

    /// <summary>Un nivel nuevo empieza limpio.
    ///
    /// LOS BORRA DE VERDAD, no solo vacía la lista. Los reflejos son objetos
    /// sueltos: no cuelgan del contenedor de espejos que el generador
    /// destruye, así que sobrevivirían al cambio de nivel y seguirían
    /// persiguiendo al jugador en un cuarto donde ya no hay ningún espejo del
    /// que hayan salido. Vaciar la lista sin destruirlos era peor todavía:
    /// quedaban sueltos Y sin contar para el tope.</summary>
    public static void Reset()
    {
        for (int i = 0; i < alive.Count; i++)
        {
            if (alive[i] != null) Object.Destroy(alive[i].gameObject);
        }

        alive.Clear();
        readyAtPerMirror.Clear();
        siphons.Clear();
        orphanSiphon.Stop();
        cachedPlayerHealth = null;

        // Y la cuenta de lo robado se pone en cero SIN animacion de
        // devolucion: en un cuarto nuevo no hay ningun reflejo devolviendo
        // nada, asi que mostrar la energia volviendo seria mentir. Va despues
        // de destruirlos para que sus `OnDestroy` no vuelvan a sumar.
        ShadowSiphon.Reset();
    }

    /// <summary>Los reflejos temporales se disipan cuando muere el jugador.
    /// La sombra ligada al espejo roto no está en esta lista y permanece
    /// hasta reparar su espejo.</summary>
    public static void ClearOnPlayerDeath()
    {
        for (int i = alive.Count - 1; i >= 0; i--)
        {
            MirrorShade shade = alive[i];
            if (shade != null) shade.Dismiss();
        }

        alive.Clear();

        // Lo que algun espejo estuviera juntando en ese momento tambien vuelve.
        // Los reflejos ya devolvieron lo suyo al deshacerse (ver
        // `MirrorShade.OnDestroy`), asi que con esto la Sombra queda entera
        // para cuando el jugador reaparezca.
        foreach (Siphon siphon in siphons.Values) siphon.Stop();
        orphanSiphon.Stop();
    }

    /// <summary>Cuánto vive un reflejo, en segundos. Sorteado, y más largo
    /// cuanto más difícil.
    ///
    /// LOS RANGOS SE SOLAPAN A PROPÓSITO: un tiro afortunado en Fácil puede
    /// durar lo que uno corto en Normal. Si no se solaparan, el jugador
    /// aprendería el número de su dificultad y dejaría de mirar.
    ///
    /// Y ninguno es eterno: el reflejo del espejo roto ya ocupa ese lugar
    /// —ese se va pagando— y dos castigos sin salida en el mismo objeto se
    /// leerían como lo mismo.</summary>
    public static float RollLifetime()
    {
        switch (GameDifficulty.Current)
        {
            case DifficultyLevel.Facil:
                return Random.Range(4f, 7f);

            case DifficultyLevel.Dificil:
                return Random.Range(9f, 17f);

            default:
                return Random.Range(6f, 11f);
        }
    }

    /// <summary>¿Se puede soltar otro ahora mismo?</summary>
    /// <summary>Si ESE espejo puede sacar un reflejo ahora.
    ///
    /// Dos preguntas distintas: su propio descanso, que es de el, y el tope
    /// de reflejos sueltos, que es de toda la sala.</summary>
    public static bool ReadyFor(Component mirror)
    {
        if (Alive >= MaxAlive) return false;

        return CooldownRemaining(mirror) <= 0f;
    }

    /// <summary>El espejo avisa que el jugador está parado enfrente. Devuelve
    /// true si de verdad salió uno.
    ///
    /// La condición de la Sombra se pregunta acá y no en el espejo para que
    /// todos los espejos de la sala sigan la misma regla sin repetirla.</summary>
    public static bool TryTrigger(Vector2 frontPoint, Vector2 playerAt)
    {
        return TryTrigger(frontPoint, frontPoint, playerAt);
    }

    public static bool TryTrigger(Vector2 firstFrontPoint, Vector2 secondFrontPoint,
        Vector2 playerAt)
    {
        return TryTrigger(firstFrontPoint, secondFrontPoint, playerAt, null);
    }

    public static bool TryTrigger(Vector2 firstFrontPoint, Vector2 secondFrontPoint,
        Vector2 playerAt, Health playerHealth)
    {
        return TryTrigger(firstFrontPoint, secondFrontPoint, playerAt, playerHealth, null);
    }

    /// <summary>Lo mismo, pero sabiendo QUE espejo pregunta.
    ///
    /// Sin el espejo el descanso no se puede separar, y los que no lo pasen
    /// comparten uno solo como antes. Las sobrecargas de arriba existen para
    /// no romper a nadie; el camino bueno es este.</summary>
    public static bool TryTrigger(Vector2 firstFrontPoint, Vector2 secondFrontPoint,
        Vector2 playerAt, Health playerHealth, Component mirror)
    {
        if (playerHealth == null) playerHealth = ResolvePlayerHealth();
        else cachedPlayerHealth = playerHealth;

        Siphon siphon = SiphonFor(mirror);

        float firstDistance = Vector2.Distance(playerAt, firstFrontPoint);
        float secondDistance = Vector2.Distance(playerAt, secondFrontPoint);

        // ====================== TRES CELDAS EN LINEA, NO UN CIRCULO ======================
        //
        // Reporte: "los espejos chupan la sombra del player aunque player no
        // este en el rango recto donde player se refleja (...) solo son 2 tipos
        // de espejos, arriba apuntando hacia abajo y abajo apuntando hacia
        // arriba, y cada uno debe chupar solo si esta en linea recta con dicho
        // espejo en direccion hacia donde mira, como si fuera una linea de 3
        // cuadriculas del piso alineadas frente al espejo".
        //
        // ANTES ERA UN CIRCULO. La version anterior tomaba la MENOR de tres
        // distancias —al cristal y a las dos losetas de enfrente— y la
        // comparaba con el alcance. Eso es un radio: pasar por el costado del
        // espejo, o por detras, o en diagonal, quedaba a tiro igual. Y tenia su
        // motivo escrito —un pedido anterior pedia "alrededor del espejo"— pero
        // un espejo que refleja lo que tiene al costado no es un espejo.
        //
        // AHORA SE PROYECTA. `firstFrontPoint` y `secondFrontPoint` son la
        // primera y la segunda loseta de enfrente (ver `BreakableMirror`), asi
        // que su diferencia ES la direccion hacia donde mira el cristal, ya
        // resuelta y sin que haya que preguntarle al espejo como esta puesto.
        // Con eso, dos cuentas: cuanto avanzo el jugador hacia adelante y
        // cuanto se corrio de lado.
        //
        // De lado se admite MEDIA CELDA, que es la loseta en la que el jugador
        // esta parado y ninguna mas: el pedido habla de una linea de losetas,
        // no de un pasillo. Hacia adelante, las mismas tres celdas de siempre.
        Vector2 forward = secondFrontPoint - firstFrontPoint;

        Vector2 origin = mirror != null
            ? (Vector2)mirror.transform.position
            : firstFrontPoint - forward;

        float along = 0f;
        float across = float.MaxValue;

        if (forward.sqrMagnitude > 0.0001f)
        {
            Vector2 ahead = forward.normalized;
            Vector2 side = new Vector2(-ahead.y, ahead.x);
            Vector2 offset = playerAt - origin;

            along = Vector2.Dot(offset, ahead);
            across = Mathf.Abs(Vector2.Dot(offset, side));
        }

        // Para los que no pasan el espejo (las sobrecargas viejas) no hay
        // origen fiable, asi que se cae a la distancia de siempre.
        bool inLane = mirror != null
            ? along > 0f && along <= TriggerRange && across <= LaneHalfWidth
            : Mathf.Min(firstDistance, secondDistance) <= TriggerRange;

        // ====================== UNA SOLA PREGUNTA: ¿TE ESTA REFLEJANDO? ======================
        //
        // Eran seis `return false` sueltos y ahora son una condicion, porque
        // con el sifon cada "no" tiene que hacer algo ademas de irse: tiene que
        // CORTAR la chupada y devolver lo que iba juntando. Repartido en seis
        // salidas, alcanzaba con que una se olvidara de `Stop` para dejar la
        // Sombra achicada sin motivo y sin forma de recuperarla.
        //
        // `ShadowClone.Active` es la condicion nueva, y es la que el sifon
        // necesita de verdad: `IsSwitchedOn` dice que el jugador la tiene
        // prendida, no que exista un cuerpo del que chupar. Con la Sombra
        // comida por un librero (o ya vaciada por otro espejo) no hay de donde
        // sacar, y antes igual salia un reflejo "copiado" de una Sombra que no
        // estaba en pantalla.
        bool reflecting = !RespawnCatCinematic.IsPlaying
            && (playerHealth == null
                || (playerHealth.CurrentHealth > 0
                    && !playerHealth.IsInvulnerable
                    && !RespawnImmunity.IsActiveFor(playerHealth)))
            && PlayerProgress.ShadowCloneUnlocked
            && ShadowCloneAbility.IsSwitchedOn
            && ShadowClone.Active
            && inLane;

        if (!reflecting)
        {
            // SALIR DEL RANGO REARMA EL CRUCE. Es la otra mitad del flanco: sin
            // esto, el jugador que entra, sale y vuelve a entrar no generaria
            // una segunda sombra, y el pedido dice que cada cruce cuenta.
            siphon.Inside = false;
            siphon.Stop();
            return false;
        }

        // El cristal en si, que es donde chocan las particulas. Con espejo se
        // pregunta; sin el se deduce dando un paso ATRAS desde el frente, que
        // es la cuenta inversa de la que hizo `BreakableMirror.TickReflection`.
        Vector2 mirrorAt = mirror != null
            ? (Vector2)mirror.transform.position
            : firstFrontPoint - (secondFrontPoint - firstFrontPoint);

        // ====================== EL CRUCE SE COBRA EN EL PRIMER CUADRO ======================
        //
        // `entering` es true solo en el cuadro en que el jugador pasa de estar
        // afuera a estar adentro. Ese cuadro arranca el 30% de una (ver
        // `ShadowSiphon.EntryDrain`) y fabrica la sombra; los siguientes siguen
        // chupando al ritmo de la dificultad hasta vaciarla.
        //
        // Mirando "esta adentro" en vez del flanco saldria una sombra POR
        // CUADRO — sesenta por segundo. El flanco es lo que convierte eso en
        // "una por cruce" sin ningun cooldown de por medio.
        bool entering = !siphon.Inside;
        siphon.Inside = true;

        siphon.Drain(mirrorAt, entering ? ShadowSiphon.EntryDrain : 0f);

        // Ya tiene el suyo: le sigue pasando energia a ese y no fabrica otro.
        if (siphon.Shade != null) return false;

        // ====================== EL CRUCE NO SE NEGOCIA ======================
        //
        // El descanso del espejo y el tope de reflejos sueltos se consultan
        // SOLO fuera del cruce. Pedido: "ajusta el cooldown por espejo y
        // MaxAlive para que no impidan generar la sombra garantizada en cada
        // cruce".
        //
        // Y el tope sigue existiendo: lo que cambia es que en vez de cancelar
        // la sombra nueva, se lleva a la MAS VIEJA. Asi la sala nunca se llena
        // de perseguidores —que es para lo que el tope esta— y el cruce igual
        // se cobra. La que se va devuelve su energia al deshacerse, asi que la
        // cuenta de lo robado sigue cerrando.
        if (!entering)
        {
            if (!ReadyFor(mirror)) return false;
            if (!siphon.ReadyToConvert) return false;
        }
        else if (Alive >= MaxAlive)
        {
            MakeRoom();
        }

        // NACE DONDE ESTÁ TU SOMBRA, no en el espejo: es ELLA la que el
        // cristal copió mal. Que aparezca encima de tu propia Sombra y recién
        // se despegue cuando caminás —porque va más lento— es justamente lo
        // que cuenta de dónde salió. Si naciera en el espejo, se leería como
        // otro bicho más que apareció por ahí.
        //
        // Por eso la conversion le devuelve las particulas a este punto (ver
        // `ShadowSiphon.Convert`): entran negras al cristal y salen moradas
        // hacia aca, que es donde se arma la criatura.
        Vector2 at = ShadowClone.Position;
        float energy = siphon.TakeCharge();

        ShadowSiphon.Convert(mirrorAt, at, energy);

        MirrorShade shade = MirrorShade.SpawnGlitched(at, RollLifetime(), energy);
        if (shade == null)
        {
            // No se pudo fabricar: la energia no se queda en el limbo.
            ShadowSiphon.Return(energy);
            return false;
        }

        siphon.Shade = shade;
        alive.Add(shade);

        // El descanso es de ESTE espejo. Los de al lado siguen listos, que es
        // todo el arreglo: un pasillo de tres espejos saca tres sombras.
        if (mirror != null) readyAtPerMirror[mirror] = Time.time + Cooldown;

        return true;
    }

    /// <summary>Se lleva al reflejo mas viejo para dejar lugar al del cruce.
    /// Ver el comentario de `TryTrigger`.</summary>
    private static void MakeRoom()
    {
        for (int i = 0; i < alive.Count; i++)
        {
            if (alive[i] == null) continue;

            alive[i].Dismiss();
            alive.RemoveAt(i);
            return;
        }
    }

    private static Health ResolvePlayerHealth()
    {
        if (cachedPlayerHealth != null) return cachedPlayerHealth;

        GameObject player = GameObject.FindWithTag("Player");
        if (player != null) cachedPlayerHealth = player.GetComponent<Health>();

        return cachedPlayerHealth;
    }
}
