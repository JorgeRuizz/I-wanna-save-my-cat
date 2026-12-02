using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// El pegamento se va: las orillas doradas se despegan en tiras rectas y
/// suben flotando hasta desaparecer.
///
/// ====================== POR QUÉ EN TIRAS Y NO TODO JUNTO ======================
///
/// Desvanecer el dorado entero de una sería un fundido, y un fundido no
/// cuenta nada: la pantalla simplemente deja de tener algo. Despegándose por
/// pedazos se lee como material que se suelta — y el jugador entiende, sin
/// que nadie se lo diga, que eso que se va es lo que pagó.
///
/// LAS TIRAS SON RECTAS Y DE HASTA TRES TRAMOS (pedido así). Las juntas del
/// cristal son todas rectas, así que una tira que las siga tiene que serlo
/// también: una que se curvara se leería como humo y no como la cola de las
/// juntas. Tres tramos es el techo porque una tira más larga que media
/// pantalla deja de leerse como un pedazo y vuelve a parecer un fundido.
///
/// ====================== DE A UNA, Y SIN DESVANECERSE ======================
///
/// Antes se iban varias a la vez y cada una se DESVANECÍA mientras subía
/// (`alpha = 1 - t²`). Eso era el defecto reportado: "no se sincroniza bien y
/// se corta la animación desapareciéndose aun cuando sigue habiendo rayas
/// doradas por desaparecer". Y mirando la cuenta se entiende por qué se veía
/// así: a mitad de su recorrido una tira ya estaba al 44% de opacidad, o sea
/// que se apagaba EN EL AIRE mientras otras seguían moviéndose. Nunca había
/// un momento en que la pantalla terminara de limpiarse; había tiras
/// apagándose por todos lados.
///
/// Lo pedido, textual: "que se coordinen para disparar en posición aleatoria
/// todas las animaciones de retirada, una tras otra pero de 1 en 1 aunque sea
/// rápido, con intervalo fijo entre cada una, cuidando de no cortar la
/// animación a medias hasta que no haya ninguna raya en pantalla: todas
/// saldrán hacia arriba sin perder opacidad, solo flotando hacia arriba de la
/// view y destruyéndose fuera de la view".
///
/// Así que ahora:
///
///   - se lanzan DE A UNA con un intervalo fijo y corto (`LaunchInterval`);
///   - suben a opacidad entera, sin fundido;
///   - cada una se destruye cuando SALE DEL CUADRO, y cuánto tiene que subir
///     para eso se CALCULA contra el alto del Canvas (ver `RiseSpeed`);
///   - y nada se repara ni se destruye hasta que no quede ninguna.
///
/// ====================== Y ESTO ES LO ÚLTIMO QUE PASA ======================
///
/// Cuando la última tira se apaga, recién ahí los espejos vuelven a estar
/// enteros. El orden es la recompensa: primero se ve que se arregló, después
/// se arregla.
/// </summary>
public class MirrorGlueFade : MonoBehaviour
{
    /// <summary>A qué velocidad flota una tira, en píxeles de Canvas por
    /// segundo.
    ///
    /// ====================== VELOCIDAD, NO DURACION ======================
    ///
    /// Antes era una DISTANCIA fija (70 px) con una DURACION fija (1.1 s).
    /// Las dos cosas estaban mal para lo que se pide ahora:
    ///
    ///   - 70 píxeles no sacan del cuadro a una tira que arranca abajo: la
    ///     pantalla de referencia mide 540 de alto. Por eso antes tenía que
    ///     desvanecerse — no se iba, se apagaba a medio camino.
    ///   - y con duración fija, una tira de abajo y una de arriba tendrían
    ///     que viajar distinto en el mismo tiempo, o sea a velocidades
    ///     distintas. "Flotando" es justo lo contrario: todas a la misma.
    ///
    /// Ahora se fija la velocidad y la distancia la calcula cada tira contra
    /// el alto real del Canvas (ver `RiseStrip`), así que la de abajo tarda
    /// más y la de arriba menos — que es lo que hace un papel que se suelta.
    ///
    /// 420 por segundo son unos ocho décimos para cruzar la pantalla de
    /// referencia entera: se ve el viaje sin que se haga esperar.</summary>
    private const float RiseSpeed = 420f;

    /// <summary>Cuánto se espera entre lanzar una tira y la siguiente.
    ///
    /// FIJO Y CORTO, las dos cosas pedidas ("una tras otra pero de 1 en 1
    /// aunque sea rápido, con intervalo fijo entre cada una"). Antes eran
    /// 0.09 con la intención opuesta —tener varias en el aire cruzándose— y
    /// el pedido nuevo lo revierte.
    ///
    /// Un sexto de segundo: se lee el "una, otra, otra" sin que una grilla
    /// de cuatro por cuatro tarde más de dos segundos en despegarse
    /// entera.</summary>
    private const float LaunchInterval = 0.16f;

    /// <summary>Un respiro de más al salir del cuadro, para que no se vea el
    /// último píxel apoyado en el borde cuando se destruye.</summary>
    private const float OffscreenMargin = 12f;

    /// <summary>Los cuatro rumbos por los que se puede ir una tira.
    ///
    /// Pedido (L3-10): "estas líneas doradas no solo despawnearán hacia
    /// arriba; deben poder hacerlo hacia las 4 direcciones para que se vea
    /// más random la animación".
    ///
    /// Antes era `Vector2.up` y nada más, y la distancia se medía SIEMPRE
    /// contra el alto del Canvas. Las dos cosas van juntas: una tira que se
    /// va de costado y mide su viaje contra el alto se destruiría todavía
    /// dentro del cuadro en una pantalla apaisada, que es justo el "cortar en
    /// seco" que el pedido quiere sacar.</summary>
    private static readonly Vector2[] ExitDirections =
    {
        Vector2.up, Vector2.down, Vector2.left, Vector2.right,
    };

    private static readonly Color Gold = new Color(1f, 0.84f, 0.3f);

    private static MirrorGlueFade instance;

    public static bool Running => instance != null;

    /// <summary>Arranca el desprendimiento.</summary>
    public static void Begin(MirrorShardGrid grid)
    {
        if (instance != null || grid == null) return;

        GameObject canvasObject = GameObject.Find("Canvas");
        if (canvasObject == null)
        {
            // Sin Canvas no hay animación, pero el espejo YA ESTÁ PAGADO:
            // repararlo igual es lo que impide que el jugador quede sin
            // monedas y con el cristal roto.
            Finish();
            return;
        }

        GameObject root = new GameObject("PegamentoQueSeVa", typeof(RectTransform));
        root.transform.SetParent(canvasObject.transform, false);
        root.transform.SetAsLastSibling();

        RectTransform rect = (RectTransform)root.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        CanvasGroup group = root.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        instance = root.AddComponent<MirrorGlueFade>();
        instance.StartCoroutine(instance.Run(rect, grid));
    }

    private IEnumerator Run(RectTransform parent, MirrorShardGrid grid)
    {
        List<Strip> strips = BuildStrips(grid);

        // Desordenadas: en el orden en que se generan saldrían fila por fila,
        // de izquierda a derecha, y eso se lee como un barrido.
        for (int i = strips.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            Strip swap = strips[i];
            strips[i] = strips[j];
            strips[j] = swap;
        }

        // ====================== NADA SE CORTA ======================
        //
        // `alive` cuenta las tiras que todavía están en pantalla, y de acá no
        // se sale hasta que sea cero. Es lo que garantiza lo pedido —"cuidando
        // de no cortar la animación a medias hasta que no haya ninguna raya en
        // pantalla"— porque TODO lo que viene después (apagar el dorado del
        // shader, reparar los espejos, destruirse) está detrás de esta espera.
        int alive = 0;

        for (int i = 0; i < strips.Count; i++)
        {
            alive++;
            StartCoroutine(RiseStrip(parent, strips[i], () => alive--));

            // De a una, con intervalo fijo. Ver `LaunchInterval`.
            yield return new WaitForSecondsRealtime(LaunchInterval);
        }

        while (alive > 0) yield return null;

        // El dorado que todavía dibuja el shader se apaga junto con la última
        // tira, para que no quede un borde encendido sin nada que lo sostenga.
        MirrorShatterEffect.FadeGlue(0f);

        Finish();
    }

    private IEnumerator RiseStrip(RectTransform parent, Strip strip,
        System.Action onDone)
    {
        GameObject obj = new GameObject("Tira", typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);

        RectTransform rect = (RectTransform)obj.transform;
        rect.anchorMin = strip.AnchorMin;
        rect.anchorMax = strip.AnchorMax;
        rect.offsetMin = new Vector2(-1.5f, -1.5f);
        rect.offsetMax = new Vector2(1.5f, 1.5f);

        Image image = obj.GetComponent<Image>();
        image.color = Gold;
        image.raycastTarget = false;

        Vector2 from = rect.anchoredPosition;

        // ====================== POR DONDE SE VA, Y CUANTO LE FALTA ======================
        //
        // El rumbo se sortea entre los cuatro (ver `ExitDirections`): con uno
        // solo, dieciséis tiras subiendo en paralelo se leen como una
        // persiana y no como un espejo deshaciéndose.
        //
        // LA DISTANCIA SE CALCULA CONTRA EL BORDE AL QUE VA, no contra el
        // alto siempre. La tira está anclada a una fracción de la pantalla,
        // así que lo que la separa de SU borde es lo que queda de Canvas de
        // ese lado. Sumando el margen, cuando llegue ahí su borde de atrás ya
        // cruzó: salió entera.
        //
        // Con una distancia fija eso no se puede garantizar, y era la mitad
        // del defecto original: 70 píxeles dejaban a casi todas las tiras
        // dentro del cuadro, donde la única forma de que "desaparecieran" era
        // apagarlas.
        Vector2 exit = ExitDirections[Random.Range(0, ExitDirections.Length)];

        float canvasHeight = parent != null ? parent.rect.height : 540f;
        float canvasWidth = parent != null ? parent.rect.width : 960f;

        float rise = DistanceToEdge(strip, exit, canvasWidth, canvasHeight)
            + OffscreenMargin;

        float travelled = 0f;

        while (travelled < rise)
        {
            // SIN ESCALA DE TIEMPO: el jugador puede estar en pausa con el
            // tablero de emergencia, y una animación de cierre que no termina
            // porque el mundo está detenido deja el espejo roto para siempre.
            travelled += RiseSpeed * Time.unscaledDeltaTime;

            // Flota parejo y A OPACIDAD ENTERA: lo que la saca de la pantalla
            // es salirse, no apagarse. Pedido textual: "sin perder opacidad,
            // solo flotando hacia arriba de la view".
            rect.anchoredPosition = from + exit * Mathf.Min(travelled, rise);

            yield return null;
        }

        Destroy(obj);

        if (onDone != null) onDone();
    }

    private static void Finish()
    {
        MirrorShatterEffect.Clear();
        BreakableMirror.RepairAllBroken();

        if (instance != null)
        {
            Destroy(instance.gameObject);
            instance = null;
        }
    }

    // ================================================== las tiras

    /// <summary>Lo que le falta a esta tira para cruzar el borde hacia el que
    /// va. Mide contra el eje que corresponde: el alto para arriba y abajo, el
    /// ancho para los costados.</summary>
    private static float DistanceToEdge(Strip strip, Vector2 exit,
        float canvasWidth, float canvasHeight)
    {
        if (exit == Vector2.up)
        {
            return (1f - Mathf.Min(strip.AnchorMin.y, strip.AnchorMax.y))
                * canvasHeight;
        }

        if (exit == Vector2.down)
        {
            return Mathf.Max(strip.AnchorMin.y, strip.AnchorMax.y) * canvasHeight;
        }

        if (exit == Vector2.right)
        {
            return (1f - Mathf.Min(strip.AnchorMin.x, strip.AnchorMax.x))
                * canvasWidth;
        }

        return Mathf.Max(strip.AnchorMin.x, strip.AnchorMax.x) * canvasWidth;
    }

    private struct Strip
    {
        public Vector2 AnchorMin;
        public Vector2 AnchorMax;
    }

    /// <summary>Corta las juntas del cristal en tiras rectas de hasta tres
    /// tramos.
    ///
    /// Las juntas son las líneas INTERNAS de la grilla: las verticales entre
    /// columna y columna, y las horizontales entre fila y fila. El borde de
    /// la pantalla no cuenta — ahí no hay dos pedazos que pegar.</summary>
    private static List<Strip> BuildStrips(MirrorShardGrid grid)
    {
        List<Strip> strips = new List<Strip>();

        const int maxSegments = 3;

        // --- las verticales, cortadas en tramos de alto de fila ---
        for (int column = 1; column < grid.Columns; column++)
        {
            float x = column / (float)grid.Columns;

            for (int row = 0; row < grid.Rows; row += maxSegments)
            {
                int last = Mathf.Min(row + maxSegments, grid.Rows);

                strips.Add(new Strip
                {
                    AnchorMin = new Vector2(x, row / (float)grid.Rows),
                    AnchorMax = new Vector2(x, last / (float)grid.Rows),
                });
            }
        }

        // --- las horizontales, cortadas en tramos de ancho de columna ---
        for (int row = 1; row < grid.Rows; row++)
        {
            float y = row / (float)grid.Rows;

            for (int column = 0; column < grid.Columns; column += maxSegments)
            {
                int last = Mathf.Min(column + maxSegments, grid.Columns);

                strips.Add(new Strip
                {
                    AnchorMin = new Vector2(column / (float)grid.Columns, y),
                    AnchorMax = new Vector2(last / (float)grid.Columns, y),
                });
            }
        }

        return strips;
    }
}
