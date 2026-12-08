using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Lo que la casa se llevó: el loot perdido en los dados se va del mapa por
/// abajo, en línea recta, hasta salirse del nivel.
///
/// ====================== ANTES SE IBA A LA INTERFAZ ======================
///
/// Al perder, los objetos se destruían en el acto y volaba un dibujo de cada
/// uno hacia el ícono del dado del panel (`LootAbsorption`). Se pidió
/// cambiarlo, y el motivo se ve al mirar qué contaba cada versión:
///
/// - Volando al dado, lo que se contaba era "la interfaz se lo quedó". Pasaba
///   DENTRO de la ventana, con el juego pausado, y se terminaba antes de que
///   el jugador volviera al mundo. O sea: el piso cambiaba sin que nadie
///   viera el cambio.
/// - Yéndose por abajo, lo que se cuenta es "se fue del nivel". Pasa en el
///   mundo, con el jugador parado ahí, y lo ve irse. El loot que estaba en
///   otra sala también: atraviesa el mapa entero de arriba abajo delante de
///   él.
///
/// ====================== Y POR ESO NO SE PUEDE RECOGER ======================
///
/// Es la pieza que hace que lo de arriba sea honesto. Si el loot siguiera
/// siendo recogible mientras baja, bastaría con pararse en su línea para
/// recuperar lo que se acaba de perder — y entonces la animación no estaría
/// contando que se fue, estaría dando una segunda oportunidad.
///
/// Se apaga el COMPONENTE `PickupBase`, no el objeto, y eso cierra las dos
/// puertas de una sola vez: el jugador recoge dentro de `PickupBase.Update`,
/// que deja de correr, y el slime exige `pickup.enabled` antes de tragarse
/// nada (ver `SlimeLootStomach.TrySwallow`). Es el mismo interruptor que ese
/// estómago ya usa para marcar lo que tiene adentro.
///
/// ====================== SALE DEL MAPA, NO SE DESVANECE ======================
///
/// Pedido explícito, y es la parte fácil de hacer mal: un `Destroy` a los
/// tantos segundos, o a las tantas unidades recorridas, dejaría el loot
/// esfumándose en medio del piso — y entonces no se fue a ningún lado, se
/// borró. El final es geométrico: baja hasta pasar el borde de abajo del
/// nivel y recién ahí se destruye.
/// </summary>
public class LootWithdrawal : MonoBehaviour
{
    /// <summary>Lo que tarda cada pieza en arrancar, desde que se cierra la
    /// ventana.
    ///
    /// SORTEADO Y NO IGUAL PARA TODAS: arrancando juntas se ve un bloque
    /// bajando, que se lee como un efecto. Escalonadas se lee como varias
    /// cosas yéndose, que es lo que son. Pedido: "pocos segundos de
    /// aleatoriedad".</summary>
    private static readonly Vector2 StartDelay = new Vector2(0.15f, 1.8f);

    /// <summary>A qué velocidad baja. Lento a propósito: el loot de las salas
    /// de arriba tiene que cruzar el mapa entero DELANTE del jugador, y a
    /// velocidad de caída eso serían dos cuadros.</summary>
    private const float FallSpeed = 3.2f;

    /// <summary>Cuánto acelera mientras baja. Poco: lo justo para que no se
    /// lea como un ascensor.</summary>
    private const float FallAcceleration = 1.4f;

    /// <summary>Cuánto por debajo del borde del nivel se destruye. Un par de
    /// celdas de margen para que desaparezca fuera de cuadro y no en el
    /// borde, a la vista.</summary>
    private const float BelowEdge = 3f;

    /// <summary>Si no hay tilemap del que sacar el borde —no debería pasar—
    /// se usa esto como red de seguridad. No es el final normal: el final
    /// normal es geométrico, ver el comentario de la clase.</summary>
    private const float Fallback = 120f;

    private float delay;
    private float speed;
    private float floorY;
    private bool falling;

    /// <summary>Se lo lleva la casa: apaga la recogida y arma la bajada.
    ///
    /// La bajada NO empieza acá. Empieza cuando se cierra la ventana — ver
    /// `Update`.</summary>
    public static void Claim(IList<LuckyDiceStake.Item> items)
    {
        if (items == null) return;

        for (int i = 0; i < items.Count; i++)
        {
            if (items[i] == null) continue;

            Claim(items[i].Pickup);
        }
    }

    public static void Claim(PickupBase pickup)
    {
        if (pickup == null) return;
        if (pickup.GetComponent<LootWithdrawal>() != null) return;

        // ====================== SE APAGA YA, NO AL CERRAR ======================
        //
        // La ventana tarda un segundo largo en cerrarse y el juego sigue
        // corriendo abajo. Dejar el loot recogible ese rato permitiría
        // quedárselo después de haberlo perdido, que es justo el agujero que
        // la versión vieja evitaba destruyéndolo en el acto.
        pickup.enabled = false;

        // ====================== Y SE LO SACA DE LA PANZA ======================
        //
        // `LuckyDiceStake.Gather` recoge todo lo que haya cerca del jugador
        // sin mirar de quien cuelga, asi que se puede apostar una moneda que
        // un slime ya se trago: el estomago la cuelga de si mismo
        // (`SlimeLootStomach.Take`) y la lleva a cuestas. Sin despegarla,
        // bajaria en coordenadas de mundo mientras su padre la arrastra, y
        // serian dos cosas moviendo lo mismo.
        //
        // Antes no se notaba porque el camino viejo la destruia.
        if (pickup.transform.parent != null) pickup.transform.SetParent(null, true);

        // ====================== Y SE BAJA A TAMANIO ENTERO ======================
        //
        // Despegarlo de la panza conserva su transformación de MUNDO, o sea
        // que se va encogido y apagado como estaba adentro del Slime. Eso ya
        // se veía mal cayendo, pero lo peor es si la caída se interrumpe: lo
        // que queda en el piso es el "loot chiquito y semitransparente que no
        // se puede recoger" del reporte.
        //
        // Se vuelve al tamaño de origen (y se apaga el componente otra vez,
        // porque `RestoreAppearance` lo prende: lo que se retira no se
        // recoge).
        pickup.RestoreAppearance();
        pickup.enabled = false;

        pickup.gameObject.AddComponent<LootWithdrawal>().Arm();
    }

    private void Arm()
    {
        delay = Random.Range(StartDelay.x, StartDelay.y);
        speed = FallSpeed;
        floorY = BottomOfLevel();
    }

    /// <summary>El borde de abajo del nivel, en unidades de mundo.
    ///
    /// Sale del tilemap de paredes, que es el que define hasta dónde llega el
    /// piso tallado. Se calcula UNA vez, al armar: el mapa no cambia de
    /// tamaño mientras el loot baja, y preguntarlo por cuadro sería buscar el
    /// tilemap por nombre sesenta veces por segundo.</summary>
    private static float BottomOfLevel()
    {
        GameObject wallsObj = GameObject.Find("Tilemap");
        Tilemap walls = wallsObj != null ? wallsObj.GetComponent<Tilemap>() : null;

        if (walls == null) return -Fallback;

        BoundsInt bounds = walls.cellBounds;
        Vector3 corner = walls.GetCellCenterWorld(
            new Vector3Int(bounds.xMin, bounds.yMin, 0));

        return corner.y - BelowEdge;
    }

    private float lastAdvance;

    private void Update()
    {
        // ====================== SI EL TIEMPO NO VUELVE, SE LIMPIA ======================
        //
        // Todo acá mide con `Time.deltaTime`, que vale cero con el juego
        // detenido. Y el camino que importa es justo ese: se apuesta, se
        // pierde, el jugador muere, y la pantalla de muerte pausa el juego.
        // La retirada se queda a mitad —el objeto quieto en el piso, apagado
        // y sin poder recogerse— y ahí se queda.
        //
        // El mismo límite de vida que usan las nubes congeladas. Lo que se
        // pierde al limpiar no es nada: este botín ya se lo llevó la casa, el
        // componente está apagado y lo único que faltaba era sacarlo de la
        // pantalla.
        if (FrozenEffectWatchdog.IsStuck(ref lastAdvance, "LootWithdrawal"))
        {
            Destroy(gameObject);
            return;
        }

        // ====================== ESPERA A QUE SE CIERRE LA VENTANA ======================
        //
        // Pedido así: la retirada se mira en el mundo, no detrás de un panel.
        // Se pregunta por el estado en vez de que el panel avise al cerrarse,
        // y es a propósito — la mesa no se cierra solo por el botón (la tecla
        // R recarga la escena y la destruye sin pasar por ahí, ver
        // `LuckyDicePanel.OnDestroy`), así que un aviso tendría caminos por
        // los que no llega y el loot se quedaría quieto y sin poder recogerse
        // para siempre.
        if (!falling)
        {
            if (LuckyDicePanel.IsOpen) return;

            delay -= Time.deltaTime;
            if (delay > 0f) return;

            falling = true;
        }

        speed += FallAcceleration * Time.deltaTime;

        transform.position += Vector3.down * (speed * Time.deltaTime);

        // ====================== EL FINAL ES GEOMETRICO ======================
        //
        // No por tiempo ni por distancia recorrida: por haber pasado el borde
        // del nivel. Ver el comentario de la clase — con un tope de distancia,
        // el loot de la sala de más arriba se esfumaría a mitad de camino.
        if (transform.position.y <= floorY) Destroy(gameObject);
    }
}
