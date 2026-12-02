using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>Mantiene una sombra de suelo SOBRE EL SUELO.
///
/// ====================== EL DEFECTO QUE ARREGLA ======================
///
/// Reporte: "cuando player se pega de espalda a una pared que está por
/// debajo, la sombra aparece encimada a la pared y no tiene sentido".
///
/// Y es literal. Todas las sombras de este juego son un óvalo colgado del
/// dueño con un desfase fijo hacia abajo: 0.11 local en el jugador y en los
/// goblins, 0.27 en la coneja. Ese desfase supone que debajo de los pies hay
/// piso. Pegado de espaldas a un muro que está abajo, no lo hay: el óvalo
/// cae DENTRO del ladrillo y se dibuja encima de una pared, que no proyecta
/// sombras porque no es suelo.
///
/// ====================== COMO LO ARREGLA ======================
///
/// Pregunta si el punto donde va a caer el óvalo es piso. Si no lo es, lo
/// sube de a pasos hasta que lo sea — en el peor caso hasta los pies mismos,
/// desfase cero. Cuando debajo hay piso —el caso normal, casi todo el
/// tiempo— el desfase que sale es EXACTAMENTE el de antes, así que esto no
/// cambia nada en el 99% de los cuadros.
///
/// La pregunta se le hace a `GridPathfinder`, que es el embudo de "qué es
/// caminable" de todo el proyecto, pero SOLO con el tilemap de muros:
///
///   - los hoyos ya tienen su propio manejo de la sombra (`HoleFallHazard`),
///     y meterlos acá sería que dos cosas peleen por el mismo valor;
///   - los props de "Objects" (cajas, barricadas) están APOYADOS en el piso,
///     o sea que la celda sigue siendo suelo a la vista, y subir la sombra
///     al pasar junto a una caja se vería como un salto sin motivo.
///
/// ====================== POR QUE ES GRADUAL ======================
///
/// Lo delicado del arreglo no es acertar el desfase, es llegar a él. Que la
/// sombra brinque de golpe al pegarse a la pared se ve peor que el defecto
/// original, porque un brinco se lee como un error y una sombra encimada
/// apenas se lee como una sombra mal puesta. Así que el desfase se desliza a
/// velocidad constante (`SlideSeconds` para el recorrido completo, sea la
/// sombra chica o grande) y nunca se teletransporta.
///
/// Se usa `Time.deltaTime`: en pausa el deslizamiento se congela, que es
/// justo lo que se quiere.
///
/// ====================== UN SOLO LUGAR, TRES DUEÑOS ======================
///
/// El mismo defecto lo tenían el jugador, los goblins y la coneja, porque
/// los tres usan la misma clase de sombra. Vive acá y lo heredan los tres
/// con una línea cada uno (`Attach`). Lo que NO hace falta es que el dueño
/// sepa su desfase: se lee del `localPosition` que ya traía, así que cada
/// uno conserva el suyo.</summary>
public class GroundShadowHug : MonoBehaviour
{
    /// <summary>En cuántos escalones se busca el desfase bueno, entre el de
    /// siempre y cero. Cuatro alcanzan: la sombra mide 0.11 de alto, así que
    /// cada escalón son menos de tres centésimas de unidad — por debajo de
    /// un píxel a 16 por unidad.</summary>
    private const int Steps = 4;

    /// <summary>Cuánto tarda el recorrido completo del desfase. Se divide
    /// entre el desfase propio para sacar la velocidad, así que la sombra de
    /// la coneja (0.27) y la del jugador (0.11) tardan lo mismo en acomodarse
    /// y el movimiento se lee igual en las dos.</summary>
    private const float SlideSeconds = 0.12f;

    private Transform owner;
    private float baseOffset;
    private float current;

    /// <summary>Solo los muros. Ver el comentario de arriba: los hoyos y los
    /// props quedan fuera a propósito.</summary>
    private static Tilemap[] wallsOnly;

    /// <summary>Le pega el componente a una sombra ya construida y colocada.
    ///
    /// Se llama DESPUES de dejarle su `localPosition`, porque de ahí sale el
    /// desfase de siempre. Devuelve lo que haya si ya lo tenía, así que
    /// llamarlo dos veces no duplica nada.</summary>
    public static GroundShadowHug Attach(Transform shadow)
    {
        if (shadow == null) return null;

        GroundShadowHug hug = shadow.GetComponent<GroundShadowHug>();
        if (hug == null) hug = shadow.gameObject.AddComponent<GroundShadowHug>();
        return hug;
    }

    private void Awake()
    {
        owner = transform.parent;
        baseOffset = -transform.localPosition.y;
        current = baseOffset;
    }

    private void LateUpdate()
    {
        // LateUpdate y no Update: el dueño ya se movió este cuadro, así que
        // la pregunta se hace sobre donde está de verdad y la sombra no va
        // un cuadro atrasada.
        if (owner == null || baseOffset <= 0f) return;

        float desired = DesiredOffset();
        float step = baseOffset / Mathf.Max(0.01f, SlideSeconds) * Time.deltaTime;
        current = Mathf.MoveTowards(current, desired, step);

        Vector3 local = transform.localPosition;
        if (Mathf.Abs(local.y + current) > 0.0001f)
        {
            local.y = -current;
            transform.localPosition = local;
        }
    }

    /// <summary>El desfase más grande —o sea el más parecido al de siempre—
    /// que todavía cae sobre piso.</summary>
    private float DesiredOffset()
    {
        Tilemap[] maps = Walls();
        if (maps == null || maps[0] == null) return baseOffset;

        float scaleY = Mathf.Abs(owner.lossyScale.y);
        float x = owner.position.x + transform.localPosition.x
                  * Mathf.Abs(owner.lossyScale.x);
        float top = owner.position.y;

        for (int i = 0; i <= Steps; i++)
        {
            float probe = baseOffset * (1f - i / (float)Steps);
            Vector2 world = new Vector2(x, top - probe * scaleY);
            if (GridPathfinder.IsWalkableWorld(world, maps)) return probe;
        }

        // Ni los pies están sobre piso: el dueño está dentro de un muro,
        // que pasa un cuadro al empujar contra una esquina. Pegada al cuerpo
        // es lo menos raro que puede hacerse.
        return 0f;
    }

    /// <summary>El tilemap de muros, en un arreglo de uno.
    ///
    /// `GridPathfinder.SceneObstacles` devuelve muros + objetos + hoyos, y
    /// acá se quiere preguntar solo por el primero. Se cachea con la misma
    /// regla que usa el pathfinder: un `Tilemap` destruido compara `== null`
    /// en Unity, así que al cambiar de piso el cache se tira solo.</summary>
    private static Tilemap[] Walls()
    {
        if (wallsOnly != null && wallsOnly[0] != null) return wallsOnly;

        Tilemap[] all = GridPathfinder.SceneObstacles();
        if (all == null || all.Length == 0) return null;

        wallsOnly = new[] { all[0] };
        return wallsOnly;
    }
}
