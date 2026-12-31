using UnityEngine;

/// <summary>
/// La línea de puntería del arco: sale del mago hacia el ratón mientras se
/// carga el disparo, y mide EXACTAMENTE lo que ese disparo va a alcanzar.
///
/// ====================== EL PEDIDO ======================
///
/// "En el gui del arco, cuando player está cargando el disparo: agregar
/// visualmente una línea bonita y homologada al diseño que usamos (...) debe
/// ser del largo estimado del disparo, al empezar será cortita saliendo de
/// player hacia el mouse y se irá alargando conforme deja presionado. Pasa que
/// en niveles avanzados es confuso a veces saber dónde apunta el mouse en
/// plena pelea."
///
/// ====================== EL LARGO NO ES DECORACION ======================
///
/// No se inventa acá: lo da `PlayerAttack.ShotReach`, que es la MISMA cuenta
/// con la que nace la flecha. Si mañana se toca el alcance en la Tienda o en
/// los knobs del arco, la línea se entera sola.
///
/// Esto importa más de lo que parece. Una línea que midiera "algo parecido"
/// sería peor que no tener ninguna: el jugador aprendería a confiar en ella y
/// la línea le mentiría justo en el tiro largo, que es el que se planea.
///
/// ====================== POR QUE PUNTEADA Y NO MACIZA ======================
///
/// Porque el problema que resuelve es ver en medio de una pelea llena. Una
/// línea maciza de dos metros tapa lo que hay detrás —que son los goblins que
/// el jugador está mirando— y cambia un problema de lectura por otro. Punteada
/// deja ver a través y se sigue leyendo igual de bien: el ojo completa la
/// recta solo.
///
/// Y los puntos SON DEL MISMO TAMAÑO siempre (`LineTextureMode.Tile` reparte
/// la textura por unidad de mundo, no por largo de línea). Cargar no estira
/// los puntos: AGREGA puntos. Eso es lo que hace que crecer se lea como
/// "llega más lejos" y no como "se acerca la cámara".
///
/// ====================== Y SE AFINA HACIA LA PUNTA ======================
///
/// El pedido pide saber HASTA DONDE llega. Una línea que se desvanece deja el
/// final difuso justo donde importa, así que acá no se baja el alpha: se
/// afina el ancho hasta terminar en punta, como una lanza. Un extremo en punta
/// se lee como un final; uno que se apaga, como un "sigue".
///
/// ====================== EL COLOR ES EL DE LA FLECHA ======================
///
/// El mismo tinte que ya llevan la flecha acomodada en el arco y el proyectil
/// (`PlayerAttack.EquippedArrowTint`). Así la línea dice dos cosas con un solo
/// dibujo: adónde apunta y CON QUE va a salir. Inventarle un color propio
/// habría sumado un cuarto idioma de colores a una pantalla que ya tiene tres.
/// </summary>
public sealed class BowAimLine : MonoBehaviour
{
    /// <summary>Puntos por unidad de mundo. Tres deja un paso de 0,33 — unos
    /// diez píxeles a 32 por unidad — que a este tamaño es un guion y no una
    /// pelusa.</summary>
    private const float DashesPerUnit = 3f;

    /// <summary>Lo que mide la línea en la base, sin carga y a carga llena. La
    /// diferencia es poca a propósito: el que crece es el LARGO, que es lo
    /// pedido; el grosor solo acompaña para que el tiro cargado se sienta más
    /// firme.</summary>
    private const float WidthAtRest = 0.065f;
    private const float WidthAtFullCharge = 0.095f;

    /// <summary>Cuánto del ancho le queda a la punta.
    ///
    /// LA MITAD, Y NO UN QUINTO, QUE ERA LO PRIMERO QUE PUSE. El juego dibuja
    /// a 32 píxeles por unidad: con un quinto, la punta medía MEDIO PIXEL —
    /// o sea que el final de la línea, que es justo lo que el pedido quiere
    /// que se vea, se iba a pasar media vida parpadeando entre un píxel y
    /// ninguno según dónde cayera la rejilla.
    ///
    /// Con la mitad, el extremo más fino del caso más fino mide un píxel
    /// entero. La línea igual se afina de punta a punta —se lee que termina,
    /// que es lo que se buscaba— pero termina en algo que de verdad se puede
    /// dibujar.</summary>
    private const float TipWidthFactor = 0.5f;

    private const float BaseAlpha = 0.80f;
    private const float TipAlpha = 0.62f;

    /// <summary>Lo que se deja sin dibujar pegado al arco.
    ///
    /// NO ES ESTETICA: apuntando hacia arriba el arco se dibuja DETRAS del
    /// mago (ver `PlayerBowVisual`, que lo baja de capa) y la línea no, porque
    /// tiene que verse sobre la pelea. Sin este respiro, el primer guion
    /// aparecería encima del pelo del mago mientras el arco que lo sostiene
    /// está tapado — y eso se lee como un error de capas.
    ///
    /// El EXTREMO no se mueve: la línea termina igual donde termina el
    /// disparo. Lo único que se recorta es el arranque.</summary>
    private const float StartGap = 0.18f;

    private LineRenderer line;
    private Color lastTint;
    private float lastCharge = -1f;

    private static Texture2D dashTexture;

    public static BowAimLine Create(Transform owner, int sortingOrder)
    {
        // CUELGA DEL MAGO Y NO DEL ARCO. El objeto del arco se mueve, se gira
        // y se ESCALA cada cuadro (`PlayerBowVisual.UpdateAim`), así que una
        // línea hija suya heredaría ese 0,35-1 de escala y mediría cualquier
        // cosa menos el alcance. Colgada del mago, su transform no se toca
        // nunca y los dos puntos se escriben en coordenadas del mundo.
        GameObject obj = new GameObject("LineaDePunteria");
        obj.transform.SetParent(owner, false);

        BowAimLine aim = obj.AddComponent<BowAimLine>();
        aim.Build(sortingOrder);

        return aim;
    }

    private void Build(int sortingOrder)
    {
        line = gameObject.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.positionCount = 2;
        line.numCapVertices = 0;
        line.numCornerVertices = 0;
        line.alignment = LineAlignment.View;
        line.textureMode = LineTextureMode.Tile;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;

        // Sprites/Default, igual que la cuerda del arco y la soga del Látigo:
        // el material estándar necesita luces y en este juego no hay ninguna.
        Material material = new Material(Shader.Find("Sprites/Default"));
        material.mainTexture = DashTexture();
        material.mainTextureScale = new Vector2(DashesPerUnit, 1f);
        line.material = material;

        // Se afina hasta la punta. La curva va en 0..1 del largo, así que el
        // mismo perfil sirve para una línea corta y para una larga.
        line.widthCurve = new AnimationCurve(
            new Keyframe(0f, 1f), new Keyframe(1f, TipWidthFactor));

        // EN LA CAPA DEL ARCO, que es la de más adelante del mago.
        //
        // Podría ir abajo de todos, como una marca en el piso, y se vería
        // mejor en una sala vacía. Pero el pedido es exactamente el caso
        // contrario —"en plena pelea"—, y ahí una línea por debajo de los
        // cuerpos desaparece justo cuando hace falta. Empata solo con el arco
        // del que sale, que es un empate seguro: son la misma herramienta y
        // nunca compiten por el mismo píxel (ver `StartGap`).
        line.sortingOrder = sortingOrder;

        line.enabled = false;
    }

    /// <summary>Los guiones. Cinco encendidos y tres apagados sobre ocho
    /// téxeles: con la mitad y mitad se lee como una línea de puntos sueltos, y
    /// lo que tiene que leerse es una RECTA que casualmente está cortada.
    ///
    /// `Point` y `Repeat`: es pixel art y la textura se repite a lo largo de
    /// toda la línea. Con filtro bilineal los guiones salen con los bordes
    /// lavados y parecen desenfocados.</summary>
    private static Texture2D DashTexture()
    {
        if (dashTexture != null) return dashTexture;

        const int width = 8;
        const int lit = 5;

        dashTexture = new Texture2D(width, 1, TextureFormat.RGBA32, false);
        dashTexture.filterMode = FilterMode.Point;
        dashTexture.wrapMode = TextureWrapMode.Repeat;

        for (int x = 0; x < width; x++)
        {
            dashTexture.SetPixel(x, 0, new Color(1f, 1f, 1f, x < lit ? 1f : 0f));
        }

        dashTexture.Apply();

        return dashTexture;
    }

    /// <summary>Dibuja la línea desde el arco hacia donde se apunta.
    ///
    /// `from` es el centro de la flecha acomadada —de donde nace el proyectil
    /// de verdad (ver `PlayerAttack.Shoot`)— y `reach` lo que ese proyectil va
    /// a recorrer. La línea termina en el punto exacto donde la flecha se
    /// acaba.</summary>
    public void Show(Vector3 from, Vector2 aim, float reach, Color tint, float chargeT)
    {
        if (line == null) return;

        Vector2 direction = aim.sqrMagnitude > 0.0001f ? aim.normalized : Vector2.down;

        Vector3 tip = from + (Vector3)(direction * reach);
        Vector3 start = from + (Vector3)(direction * Mathf.Min(StartGap, reach * 0.35f));

        // La Z se aplana: el arco vive en el plano del juego y una línea con
        // la Z del mago heredada se dibujaría medio píxel adelante o atrás.
        start.z = 0f;
        tip.z = 0f;

        line.SetPosition(0, start);
        line.SetPosition(1, tip);

        float charge = Mathf.Clamp01(chargeT);
        line.widthMultiplier = Mathf.Lerp(WidthAtRest, WidthAtFullCharge, charge);

        // El degradado solo se rearma cuando cambia algo: construir un
        // `Gradient` por cuadro sería basura para el recolector a cambio de
        // nada, y esto corre todos los cuadros que el jugador tiene el botón
        // apretado.
        if (tint != lastTint || !Mathf.Approximately(charge, lastCharge))
        {
            lastTint = tint;
            lastCharge = charge;

            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(tint, 0f),
                    new GradientColorKey(tint, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(BaseAlpha, 0f),
                    new GradientAlphaKey(TipAlpha, 1f)
                });

            line.colorGradient = gradient;
        }

        if (!line.enabled) line.enabled = true;
    }

    public void Hide()
    {
        if (line != null && line.enabled) line.enabled = false;
    }
}
