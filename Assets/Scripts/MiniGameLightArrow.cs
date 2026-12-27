using UnityEngine;

/// <summary>
/// Las dos piezas visuales del disparo de flecha de luz dentro del minijuego:
/// el arco de apuntado y la flecha que vuela.
///
/// ====================== EL ARCO ES EL DEL JUGADOR, REDIBUJADO ======================
///
/// No se puede reusar el objeto: el arco de verdad (`PlayerAttack.aimArc`) es
/// un `LineRenderer` colgado del mago, que vive en el mundo normal, y el
/// minijuego vive a 5000 unidades y lo filma otra camara. Traerlo seria
/// moverle el arco al jugador de verdad.
///
/// Lo que si se reusa es la CURVA: los mismos cinco numeros
/// (`bowDistance`, `bowCenterHeight`, `bowWidth`, `bowCurveAmount`,
/// `bowCurveSegments`) y la misma cuenta que `PlayerAttack.UpdateAimArc`. El
/// jugador tiene que reconocer su propio arco, no ver un arco parecido.
///
/// ====================== Y SE DIBUJA SIEMPRE AL 100% ======================
///
/// Esa es la mitad del mensaje. Las flechas de luz no se cargan: salen a
/// potencia completa con un clic, y si el arco apareciera a medio tensar el
/// jugador se quedaria apretando el boton esperando que se llenara. Un arco ya
/// tenso dice "esto ya esta listo" sin una sola palabra.
///
/// El color es el de la propia flecha de luz (el mismo de su icono en el HUD,
/// ver `ArrowTypeHud`): el arco dice ademas QUE se va a disparar.
/// </summary>
public static class MiniGameLightArrow
{
    /// <summary>Los numeros del arco del jugador, copiados de `PlayerAttack`.
    /// Si alla cambian, acá hay que acompañarlos — es el precio de que el
    /// minijuego no pueda compartir el objeto.</summary>
    private const float BowDistance = 0.65f;
    private const float BowCenterHeight = 0.25f;
    private const float BowWidth = 0.3f;
    private const float BowCurveAmount = 0.03f;
    private const int BowCurveSegments = 7;

    /// <summary>El amarillo claro de la flecha de luz, el mismo que su icono
    /// en el HUD.</summary>
    public static readonly Color LightColor = new Color(1f, 0.93f, 0.55f);

    /// <summary>Arma el arco. Nace apagado: lo enciende quien lo apunte.</summary>
    public static LineRenderer CreateBow(Transform parent)
    {
        GameObject obj = new GameObject("ArcoDeLuzDelLibro");
        obj.transform.SetParent(parent, true);

        LineRenderer line = obj.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.positionCount = BowCurveSegments;
        line.widthMultiplier = 0.07f;
        line.numCapVertices = 2;

        // Sprites/Default y no el material por defecto: el material estandar
        // de un LineRenderer necesita luces, y acá no hay ninguna — saldria
        // negro. Es el mismo material que usan las demas lineas de este juego.
        line.material = new Material(Shader.Find("Sprites/Default"));

        line.startColor = LightColor;
        line.endColor = LightColor;

        // Por encima de todo lo del tablero: es una instruccion, no decorado.
        line.sortingOrder = 9;
        line.enabled = false;

        return line;
    }

    /// <summary>Pone el arco delante de la bola, mirando hacia donde se va a
    /// disparar. Misma curva que `PlayerAttack.UpdateAimArc`.</summary>
    public static void AimBow(LineRenderer line, Vector2 from, Vector2 towards)
    {
        if (line == null) return;

        Vector2 aim = (towards - from);
        if (aim.sqrMagnitude < 0.0001f) aim = Vector2.right;
        aim = aim.normalized;

        line.enabled = true;
        line.positionCount = BowCurveSegments;

        Vector2 perpendicular = new Vector2(-aim.y, aim.x);
        Vector2 origin = from + new Vector2(0f, BowCenterHeight);
        Vector2 center = origin + aim * BowDistance;

        for (int i = 0; i < BowCurveSegments; i++)
        {
            float t = (i / (float)(BowCurveSegments - 1)) * 2f - 1f;

            Vector2 point = center
                + perpendicular * (t * BowWidth * 0.5f)
                + aim * (BowCurveAmount * (1f - t * t));

            line.SetPosition(i, point);
        }

        // LATE UN POCO. Un arco tenso y quieto a la espera de un clic se
        // confunde con un dibujo de fondo; latiendo se lee como algo que esta
        // esperando que hagas algo.
        float pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f);
        Color color = new Color(LightColor.r, LightColor.g, LightColor.b, pulse);

        line.startColor = color;
        line.endColor = color;
    }

    /// <summary>La flecha en vuelo: un objeto chiquito y brillante que deja
    /// estela. Lo mueve quien lo creo.</summary>
    public static GameObject CreateArrow(Transform parent, Vector2 at, Vector2 to)
    {
        GameObject obj = new GameObject("FlechaDeLuzDelLibro");
        obj.transform.SetParent(parent, true);
        obj.transform.position = at;
        obj.transform.localScale = Vector3.one * 0.5f;

        // El glifo del selector apunta a la diagonal superior derecha.
        Vector2 delta = to - at;
        obj.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg - 45f);
        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = ArrowSelectorIconFactory.Get(ArrowType.Luz);
        renderer.sortingOrder = 9;

        return obj;
    }
}
