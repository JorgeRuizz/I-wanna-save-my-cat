using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// La señal de que por ese hueco SUBEN COSAS.
///
/// EL PROBLEMA. En el mapa hay cuatro clases de hueco y tres se dibujan casi
/// igual: el liso, el de vigas (puro adorno), el de lava y el de ESCALERA. El
/// de escalera es el único que importa — es por donde el juego manda refuerzos
/// (ver `LadderSpawns`). Y encima, por tener una escalera dibujada, es el que
/// más se parece al hueco de salida al piso siguiente, que también lleva
/// peldaños. O sea que los dos huecos que significan cosas OPUESTAS —"por acá
/// bajás vos" y "por acá suben ellos"— eran los dos que más se parecían entre
/// sí.
///
/// POR QUE OJOS Y NO TELARAÑAS. Las telarañas ya significan algo concreto en
/// este juego: son el ataque de la Araña y FRENAN a quien las pisa (ver
/// `WebField`). Dibujarlas de adorno en los huecos le enseñaría al jugador una
/// regla falsa —"acá me voy a frenar"— y después le rompería la confianza en
/// la única señal que sí la cumple. Un vocabulario visual solo sirve si cada
/// símbolo quiere decir una cosa.
///
/// Unos ojos mirando desde la oscuridad dicen exactamente lo que hay que decir,
/// y no se confunden con nada: el hueco no está vacío, está OCUPADO. Y como no
/// tapan la escalera, el jugador sigue viendo que es un hueco por el que se
/// puede subir y bajar — que es verdad, y es justamente lo que lo hace
/// peligroso.
///
/// PARPADEAN A DISTINTO RITMO, cada par por su cuenta. Es lo que los hace leer
/// como varias criaturas y no como una lamparita: dos luces que se prenden y
/// apagan juntas son un cartel, dos que se turnan son dos bichos.
/// </summary>
public class LadderSpawnMarker : MonoBehaviour
{
    // ====================== OCUPAN EL HUECO ENTERO ======================
    //
    // Antes eran TRES pares, siempre, repartidos a mano entre x = -0.22 y
    // x = +0.22 alrededor del punto donde estaba dibujada la escalera. O sea
    // medio metro de ojos, midiera lo que midiera el hueco — y los huecos
    // llegan a 7x7 celdas (`ProceduralLevelGenerator.MaxHoleSpan`). Se veían
    // amontonados sobre la escalera en vez de mirando desde el pozo.
    //
    // Ahora el marcador recibe LAS CELDAS OSCURAS del hueco y reparte los
    // pares sobre ellas, en cantidad proporcional al área.
    //
    // ====================== QUE ES "OSCURO", SIN ADIVINARLO ======================
    //
    // No hace falta leer píxeles ni inundar el mapa: el generador ya hizo esa
    // separación y la tiene con otro nombre. Al tallar un hueco
    // (`ProceduralLevelGenerator.PaintHole`) parte sus celdas en dos:
    //
    //   - `rim`, la ceja de arriba, que lleva el ladrillo dibujado y es OPACA.
    //   - `interior`, el resto, que lleva `holeInteriorTiles` — el fondo negro
    //     por el que se cae.
    //
    // `interior` ES la zona oscura. Tan es así que `LavaPit.Create(interior)`
    // ya recibe exactamente esa lista, y por el mismo motivo escrito al lado:
    // "la ceja tiene el ladrillo dibujado y es opaca, así que taparla con lava
    // sería pintar debajo de una pared".

    /// <summary>Cuántos pares de ojos por celda oscura. Uno: un bicho por
    /// celda se lee como un pozo ocupado; dos por celda ya es un enjambre y
    /// deja de leerse cuántos son.</summary>
    private const float PairsPerCell = 1f;

    /// <summary>El piso, para que un hueco de una sola celda no quede con un
    /// solo par y parezca un bicho perdido.</summary>
    private const int MinPairs = 2;

    /// <summary>Y el techo. Un hueco de 7x7 tiene cuarenta celdas oscuras, y
    /// cuarenta pares de ojos no son un pozo ocupado: son una pared de luces
    /// naranjas que tapa el hueco entero.</summary>
    private const int MaxPairs = 10;

    /// <summary>Cuánto se corre un par del centro de su celda. Menos de media
    /// celda: pasado eso se meten en la vecina y el reparto parejo deja de
    /// serlo.</summary>
    private const float JitterInCell = 0.3f;

    /// <summary>Dónde van los ojos cuando el hueco no tiene NINGUNA celda
    /// oscura, que pasa con los huecos de una fila: ahí todas las celdas son
    /// ceja. Se usa el punto de la escalera y se los baja esto, que es lo que
    /// hacía el código viejo para todos los casos.</summary>
    private const float DepthBelowRim = 0.34f;

    private const float EyeSpacing = 0.1f;
    private const float EyeSize = 0.075f;

    /// <summary>El rojo de los enemigos.
    ///
    /// ESTE era el valor original y el que los demas copiaron: el agujero
    /// es lo primero que ve el jugador de un enemigo que llega. Vive en
    /// `EnemyEyeColor` para que el bicho que sale tenga el mismo tono.</summary>
    private static readonly Color EyeColor = EnemyEyeColor.Red;
    /// <summary>La mancha de fondo del hueco.
    ///
    /// ====================== CASI NEGRA, PEDIDO ASI ======================
    ///
    /// Era un naranja fuerte al 26% de opacidad, y se notaba poco mientras la
    /// mancha era chica. Al hacerla estirarse con el hueco (antes era de
    /// tamanio fijo) paso a ocupar pozos enteros, y ahi el mismo color se leyo
    /// como una mancha morada rara flotando en el piso.
    ///
    /// Ahora es casi negra con un tinte apenas: lo que tiene que verse son los
    /// OJOS, y la mancha solo esta para que no floten sobre nada. Un octavo de
    /// opacidad y un color oscuro: a simple vista es sombra, no color.</summary>
    private static readonly Color GlowColor = new Color(0.14f, 0.05f, 0.16f, 0.13f);

    private class EyePair
    {
        public Transform root;
        public SpriteRenderer left;
        public SpriteRenderer right;

        public float cycle;      // cuánto dura su ciclo completo
        public float phase;      // dónde arranca dentro del ciclo
        public float openFrac;   // qué fracción del ciclo pasa con los ojos abiertos
        public float drift;      // cuánto se mueve de lado
    }

    private readonly List<EyePair> pairs = new List<EyePair>();
    private SpriteRenderer glow;

    /// <summary>Los marcadores vivos, para poder barrerlos al generar un nivel
    /// nuevo. Son GameObjects sueltos: sin esto quedarían los del mapa anterior
    /// brillando sobre piso liso.</summary>
    private static readonly List<LadderSpawnMarker> live = new List<LadderSpawnMarker>();

    /// <summary>Le cuelga los ojos a un hueco.
    ///
    /// `ladderPosition` es la celda donde quedó dibujada la escalera, y
    /// `darkCenters` son los centros de las celdas oscuras del hueco (ver el
    /// comentario de arriba). Si la lista viene vacía se cae al punto de la
    /// escalera, que es lo que hacía siempre.</summary>
    public static LadderSpawnMarker Create(Vector2 ladderPosition,
        IList<Vector2> darkCenters)
    {
        GameObject obj = new GameObject("OjosEnElHueco");

        LadderSpawnMarker marker = obj.AddComponent<LadderSpawnMarker>();
        marker.Build(ladderPosition, darkCenters);

        live.Add(marker);

        return marker;
    }

    public static void ClearAll()
    {
        for (int i = 0; i < live.Count; i++)
        {
            if (live[i] != null) Destroy(live[i].gameObject);
        }

        live.Clear();
    }

    private void Build(Vector2 ladderPosition, IList<Vector2> darkCenters)
    {
        // Sin celdas oscuras —un hueco de una sola fila, donde todo es ceja—
        // se usa el punto de la escalera, bajado, igual que antes.
        List<Vector2> spots = new List<Vector2>();

        if (darkCenters != null) spots.AddRange(darkCenters);

        if (spots.Count == 0)
            spots.Add(ladderPosition + Vector2.down * DepthBelowRim);

        // El marcador se planta en el medio de lo oscuro, no en la escalera:
        // los hijos van en coordenadas locales y conviene que sean chicas.
        Vector2 center = Vector2.zero;
        Vector2 min = spots[0];
        Vector2 max = spots[0];

        for (int i = 0; i < spots.Count; i++)
        {
            center += spots[i];
            min = Vector2.Min(min, spots[i]);
            max = Vector2.Max(max, spots[i]);
        }

        center /= spots.Count;
        transform.position = new Vector3(center.x, center.y, 0f);

        // El resplandor de fondo: apenas un calor rojizo saliendo del hueco.
        // Va primero y muy tenue — lo que tiene que llamar la atención son los
        // ojos, y un resplandor fuerte competiría con ellos.
        //
        // Y AHORA SE ESTIRA CON EL HUECO. Con un tamaño fijo, en un pozo
        // grande quedaba una mancha chica en el medio y los ojos de los bordes
        // flotando sobre negro, sin nada que los uniera.
        GameObject glowObj = new GameObject("Resplandor");
        glowObj.transform.SetParent(transform, false);
        glowObj.transform.localPosition = Vector3.zero;

        float spread = Mathf.Max(max.x - min.x, max.y - min.y) + 1f;
        // Un poco mas chica que el hueco: estirada al ras, su borde difuso
        // se desbordaba por fuera y ahi es donde mas se notaba la mancha.
        glowObj.transform.localScale = Vector3.one * Mathf.Max(0.85f, spread * 0.6f);

        glow = glowObj.AddComponent<SpriteRenderer>();
        glow.sprite = GlowSpriteFactory.Halo;
        glow.color = GlowColor;

        // Encima del tilemap de huecos (0) y por debajo de los muebles (2):
        // está DENTRO del hueco, así que nada del mundo tiene que quedar
        // tapado por él.
        glow.sortingOrder = 1;

        BuildPairsOver(spots);
    }

    /// <summary>Reparte los pares sobre las celdas oscuras.
    ///
    /// ====================== REPARTO, NO SORTEO ======================
    ///
    /// Sortear una celda al azar por cada par deja huecos vacíos y celdas con
    /// tres: con seis pares sobre seis celdas, la probabilidad de que cada
    /// celda reciba exactamente uno es del 1.5%. Y lo que hay que mostrar es
    /// que el pozo ENTERO está ocupado, no que hay un rincón lleno.
    ///
    /// Así que se reparte: una vuelta completa a todas las celdas antes de
    /// repetir ninguna, y las que sobran van a celdas distintas entre sí.</summary>
    private void BuildPairsOver(List<Vector2> spots)
    {
        int wanted = Mathf.Clamp(
            Mathf.RoundToInt(spots.Count * PairsPerCell), MinPairs, MaxPairs);

        // Las celdas, barajadas: con más pares que celdas el sobrante no puede
        // caer siempre en las primeras de la lista.
        List<Vector2> bag = new List<Vector2>(spots);

        for (int i = bag.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            Vector2 swap = bag[i];
            bag[i] = bag[j];
            bag[j] = swap;
        }

        for (int i = 0; i < wanted; i++)
        {
            Vector2 cell = bag[i % bag.Count];

            // Si hay más pares que celdas, a la segunda vuelta se vuelve a
            // barajar: dos pares de la misma celda no tienen por qué caer con
            // el mismo desorden.
            if (i > 0 && i % bag.Count == 0)
            {
                for (int k = bag.Count - 1; k > 0; k--)
                {
                    int j = Random.Range(0, k + 1);
                    Vector2 swap = bag[k];
                    bag[k] = bag[j];
                    bag[j] = swap;
                }
            }

            pairs.Add(BuildPair(i, cell - (Vector2)transform.position));
        }
    }

    private EyePair BuildPair(int index, Vector2 atCell)
    {
        GameObject obj = new GameObject("Ojos" + index);
        obj.transform.SetParent(transform, false);

        // Dentro de SU celda, corrido al azar. Clavados en el centro de cada
        // celda se verían como una cuadrícula de ojos, que es justo lo que no
        // puede parecer: son bichos amontonados, no una guirnalda.
        float x = atCell.x + Random.Range(-JitterInCell, JitterInCell);
        float y = atCell.y + Random.Range(-JitterInCell, JitterInCell);

        obj.transform.localPosition = new Vector3(x, y, 0f);

        EyePair pair = new EyePair
        {
            root = obj.transform,
            left = BuildEye(obj.transform, -EyeSpacing * 0.5f),
            right = BuildEye(obj.transform, EyeSpacing * 0.5f),

            // Ciclos que no son múltiplos entre sí: así los tres nunca caen en
            // el mismo compás y no se lee un patrón.
            cycle = Random.Range(2.3f, 4.1f),
            phase = Random.Range(0f, 1f),
            openFrac = Random.Range(0.45f, 0.75f),
            drift = Random.Range(0.02f, 0.05f),
        };

        return pair;
    }

    private static SpriteRenderer BuildEye(Transform parent, float offsetX)
    {
        GameObject obj = new GameObject("Ojo");
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = new Vector3(offsetX, 0f, 0f);
        obj.transform.localScale = Vector3.one * EyeSize;

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = GlowSpriteFactory.Spark;
        renderer.color = EyeColor;
        renderer.sortingOrder = 2;

        return renderer;
    }

    private void Update()
    {
        float time = Time.time;

        for (int i = 0; i < pairs.Count; i++)
        {
            EyePair pair = pairs[i];
            if (pair.root == null) continue;

            float t = Mathf.Repeat(time / pair.cycle + pair.phase, 1f);

            // ABIERTOS UN RATO Y CERRADOS UN RATO, con el cierre rápido. Un
            // desvanecido parejo se lee como una luz que baja; un corte seco al
            // cerrar se lee como un parpadeo.
            float open = t < pair.openFrac
                ? Mathf.Clamp01(Mathf.Min(t, pair.openFrac - t) * 12f)
                : 0f;

            Color c = EyeColor;
            c.a = open;

            pair.left.color = c;
            pair.right.color = c;

            // Y se mueven apenas de lado: algo que mira desde abajo no se queda
            // perfectamente quieto.
            Vector3 local = pair.root.localPosition;
            local.x += Mathf.Sin(time * 0.8f + pair.phase * 6.28f) * pair.drift * Time.deltaTime;
            pair.root.localPosition = local;
        }

        if (glow != null)
        {
            Color g = GlowColor;
            g.a = GlowColor.a * (0.75f + Mathf.Sin(time * 1.4f) * 0.25f);
            glow.color = g;
        }
    }

    private void OnDestroy()
    {
        live.Remove(this);
    }
}
