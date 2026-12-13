using UnityEngine;

/// <summary>
/// La cámara del minijuego: filma la salita del libro y la manda a la página
/// izquierda, siguiendo a la bola.
///
/// CÁMARA SECUNDARIA + `RenderTexture` + `RawImage`, que era la sugerencia, y
/// después de mirar el proyecto es además lo que corresponde:
///
/// - La escena tiene UNA sola cámara (`Main Camera`, con máscara de capas
///   completa) y un Canvas en **Screen Space - Camera** colgado de ella. Un
///   Canvas así dibuja SOLO con su cámara asignada, así que agregar una
///   segunda no le mueve nada a la interfaz.
/// - La cámara principal está recortada a los límites del mapa (ver
///   `CameraFollow.SetBounds`), así que no puede asomarse a la salita aunque
///   quisiera, y la salita está a 5000 de distancia igual (ver
///   `AbilityBookMiniMap`).
/// - Y el libro es UI: necesita que el minijuego llegue como una imagen, no
///   como una ventana recortada del mundo. Una `RenderTexture` es exactamente
///   eso.
///
/// La alternativa sería un segundo Canvas en World Space pegado al mapa, o
/// dibujar el minijuego con sprites de UI. El primero no permite seguir a la
/// bola sin mover el libro; el segundo obliga a reimplementar colisiones de
/// tilemap a mano. Las dos son más trabajo para un resultado peor.
///
/// EL LIBRO NO SE MUEVE NUNCA. Lo que se mueve es esta cámara, allá lejos. La
/// página, las instrucciones y la cámara del jugador se quedan exactamente
/// donde están — que es la mitad del pedido.
///
/// LA TEXTURA SE LIBERA AL CERRAR. Una `RenderTexture` es memoria de video
/// reservada a mano: si no se suelta, cada vez que el jugador abre y cierra el
/// libro queda una colgada. `OnDestroy` la suelta pase lo que pase.
/// </summary>
public class AbilityBookMiniCamera : MonoBehaviour
{
    /// <summary>Resolución de la película. Generosa respecto del tamaño en
    /// pantalla (la página mide ~330 px) para que no se vea borrosa en
    /// pantallas grandes, y chica como para no costar nada.</summary>
    private const int TextureSize = 512;

    /// <summary>Cuántas casillas de ALTO se ven. Once es el número: con menos
    /// la bola llega a un tabique sin haberlo visto, y con más la bola se
    /// vuelve un punto y se pierde de vista.</summary>
    private const float VisibleCells = 11f;

    /// <summary>Qué tan rápido alcanza a la bola. Suficiente para no perderla
    /// y no tanto como para que la imagen vibre con cada rebote.</summary>
    private const float FollowSmoothTime = 0.12f;

    private Camera view;
    private Transform target;
    private Rect bounds;
    private Vector3 velocity;

    public RenderTexture Texture { get; private set; }

    /// <summary>El rectángulo donde se muestra la película. Se usa para dos
    /// cosas: corregir la deformación y convertir la posición del ratón (ver
    /// `AbilityBookDagger`).</summary>
    private RectTransform viewport;

    public void SetViewport(RectTransform rect)
    {
        viewport = rect;
    }

    /// <summary>Filmar o no filmar.
    ///
    /// EL DESAFÍO PUEDE SEGUIR CORRIENDO CON EL LIBRO CERRADO (ver
    /// `BalanceMiniGame.Detach`), y entonces esta cámara estaría dibujando 512
    /// por 512 píxeles por cuadro para una textura que nadie está mirando. Se
    /// apaga el `Camera` y nada más: la física, la bola y los meteoritos
    /// siguen igual, porque no dependen de que se los vea.
    ///
    /// Se apaga el componente y NO el objeto entero a propósito: el
    /// `LateUpdate` de esta clase tiene que seguir corriendo para que el
    /// encuadre no se quede atrás de la bola — si no, al reabrir el libro se
    /// vería un cuadro del lugar donde la bola estaba hace un minuto.</summary>
    public void SetRendering(bool value)
    {
        if (view != null) view.enabled = value;
    }

    /// <summary>De una coordenada de 0 a 1 sobre la película al punto del
    /// mundo que se está viendo ahí.
    ///
    /// Lo sabe esta clase y nadie más porque depende de dos cosas suyas: dónde
    /// está mirando y cuánto abarca. Que lo calculara el que apunta
    /// significaría tener el encuadre escrito en dos lados.</summary>
    public Vector2 UvToWorld(Vector2 uv)
    {
        if (view == null) return transform.position;

        float halfHeight = view.orthographicSize;
        float halfWidth = halfHeight * view.aspect;

        return new Vector2(
            transform.position.x + (uv.x - 0.5f) * halfWidth * 2f,
            transform.position.y + (uv.y - 0.5f) * halfHeight * 2f);
    }

    /// <summary>Dónde cae el ratón, en el mundo del minijuego.
    ///
    /// SON TRES PASOS ENCADENADOS —pantalla, rectángulo de la página, mundo—
    /// y es de las cosas que no se pueden tener escritas dos veces: el día
    /// que uno cambie, la copia apunta a otro lado. Vivía adentro de
    /// `AbilityBookDagger` con ese mismo comentario; cuando La torre de los
    /// números necesitó apuntar también, subió acá en vez de copiarse.
    ///
    /// Devuelve false si el ratón está fuera de la página: afuera no hay
    /// mundo al que convertirlo.</summary>
    public bool TryPointerWorld(RectTransform viewport, Camera canvasCamera,
        out Vector2 world)
    {
        world = transform.position;

        if (viewport == null) return false;

        // EL PUNTERO Y NO EL MOUSE. En la computadora `PlayerPointer` ES el
        // mouse; en el celular es el dedo que toco la pagina. Y como esta
        // conversion es la UNICA que pasa de pantalla al mundo del minijuego
        // (la usan la daga y el arco de luz), cambiarla aca alcanza para que
        // los tres minijuegos del piso se puedan apuntar con el dedo.
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                viewport, PlayerPointer.ScreenPosition, canvasCamera, out Vector2 local))
        {
            return false;
        }

        Rect rect = viewport.rect;
        if (rect.width <= 0.01f || rect.height <= 0.01f) return false;

        Vector2 uv = new Vector2(
            (local.x - rect.xMin) / rect.width,
            (local.y - rect.yMin) / rect.height);

        if (uv.x < 0f || uv.x > 1f || uv.y < 0f || uv.y > 1f) return false;

        world = UvToWorld(uv);
        return true;
    }

    /// <summary>La Y del borde de ARRIBA del cuadro visible, ahora mismo.
    ///
    /// Vive aca por el mismo motivo que `UvToWorld`, que esta justo arriba:
    /// depende de donde esta mirando la camara y de cuanto abarca, y las dos
    /// cosas son suyas. Que lo calculara quien lo necesita significaria tener
    /// el encuadre escrito en dos lados — y el dia que uno de los dos cambie,
    /// el otro miente.</summary>
    public float TopEdgeY => transform.position.y + (view != null ? view.orthographicSize : 0f);

    /// <summary>Cuanto hay que subir desde `worldY` para quedar por encima del
    /// borde de arriba, con `margin` de sobra.
    ///
    /// ====================== POR QUE NO ALCANZA UNA ALTURA FIJA ======================
    ///
    /// Los meteoritos del minijuego nacian a una altura constante sobre su
    /// objetivo (3.2 unidades) y eso NUNCA pudo funcionar: la camara abarca 11
    /// celdas, o sea 5.5 hacia arriba desde su centro. Una piedra 3.2 por
    /// encima del objetivo nace dos unidades DENTRO del cuadro, y el jugador la
    /// ve aparecer de la nada a media pantalla.
    ///
    /// Y no se arreglaba subiendo el numero. La camara sigue a la bola, no al
    /// objetivo del meteorito, y ademas esta recortada a los bordes del mapa
    /// (ver `Clamp`): la distancia entre un objetivo cualquiera y el borde de
    /// arriba cambia en cada caida y puede ir de casi cero a once celdas.
    /// Cualquier constante que se elija va a estar adentro del cuadro en
    /// alguna de esas situaciones.
    ///
    /// Por eso la altura se pregunta en vez de escribirse.</summary>
    public float HeightAboveTopFrom(float worldY, float margin)
    {
        if (view == null) return margin;

        return Mathf.Max(margin, TopEdgeY + margin - worldY);
    }

    public static AbilityBookMiniCamera Create(Transform target, Rect bounds)
    {
        GameObject obj = new GameObject("CamaraDelMinijuego");

        AbilityBookMiniCamera camera = obj.AddComponent<AbilityBookMiniCamera>();
        camera.target = target;
        camera.bounds = bounds;
        camera.Build();

        return camera;
    }

    private void Build()
    {
        Texture = new RenderTexture(TextureSize, TextureSize, 16)
        {
            name = "MinijuegoRT",

            // Punto y no bilineal: todo el arte de este juego es pixel art, y
            // una textura filtrada lo convierte en un borrón.
            filterMode = FilterMode.Point,
        };

        view = gameObject.AddComponent<Camera>();
        view.orthographic = true;
        view.orthographicSize = VisibleCells * 0.5f;
        view.targetTexture = Texture;

        // Fondo propio y opaco: lo que queda fuera del mapa tiene que leerse
        // como "acá no hay nada", no como un agujero transparente a la página.
        view.clearFlags = CameraClearFlags.SolidColor;
        // El vacío de la referencia, el mismo que vive en el mapa para que no
        // haya dos definiciones del mismo color.
        view.backgroundColor = AbilityBookMiniMap.VoidColor;

        // Profundidad por debajo de la principal. No cambia nada mientras
        // dibuje a una textura, pero deja claro que esta cámara no compite por
        // la pantalla.
        view.depth = -10;

        // NO DIBUJA LA INTERFAZ. El Canvas del juego es Screen Space - Camera
        // y pertenece a la cámara principal, así que no entra acá de todos
        // modos; se deja dicho igual para que agregar un Canvas en World Space
        // mañana no meta la interfaz adentro del libro.
        view.cullingMask = ~0;

        SnapToTarget();
    }

    private void LateUpdate()
    {
        MatchViewportShape();

        if (view == null || target == null) return;

        Vector3 wanted = Clamp(target.position);
        transform.position = Vector3.SmoothDamp(transform.position, wanted, ref velocity, FollowSmoothTime);
    }

    /// <summary>La cámara adopta la forma del rectángulo donde se la muestra.
    ///
    /// LA PELÍCULA ES CUADRADA Y LA PÁGINA NO, y sin esto el minijuego se veía
    /// aplastado. La textura mide 512x512; el hueco de la página mide unos
    /// 318x380. Un `RawImage` estira la textura hasta llenar su rectángulo, así
    /// que un círculo filmado en cuadrado salía ovalado.
    ///
    /// La corrección es contraintuitiva y es la estándar: se le dice a la
    /// cámara que su proporción es la del RECTÁNGULO, no la de la textura. Así
    /// filma deformado hacia adentro del cuadrado, y el estirón del `RawImage`
    /// lo endereza. Las dos deformaciones se cancelan.
    ///
    /// Se hace en cada cuadro porque el rectángulo no existe hasta que la
    /// interfaz se maqueta, y puede cambiar si cambia la resolución.</summary>
    private void MatchViewportShape()
    {
        if (view == null || viewport == null) return;

        Rect rect = viewport.rect;
        if (rect.width <= 0.01f || rect.height <= 0.01f) return;

        float wanted = rect.width / rect.height;
        if (Mathf.Abs(view.aspect - wanted) < 0.001f) return;

        view.aspect = wanted;
    }

    private void SnapToTarget()
    {
        if (target == null) return;

        transform.position = Clamp(target.position);
        velocity = Vector3.zero;
    }

    /// <summary>El encuadre, recortado para que no se asome fuera del mapa.
    ///
    /// Es la misma idea que `CameraFollow.ClampAxis` en la cámara del juego, y
    /// por el mismo motivo: media pantalla de vacío negro al lado de una pared
    /// se lee como un error de dibujo. Si el mapa fuera más angosto que la
    /// vista, se centra en vez de recortar — recortar ahí dejaría la salita
    /// pegada a un borde.</summary>
    private Vector3 Clamp(Vector3 wanted)
    {
        float halfHeight = view.orthographicSize;
        float halfWidth = halfHeight * view.aspect;

        float x = bounds.width <= halfWidth * 2f
            ? bounds.center.x
            : Mathf.Clamp(wanted.x, bounds.xMin + halfWidth, bounds.xMax - halfWidth);

        float y = bounds.height <= halfHeight * 2f
            ? bounds.center.y
            : Mathf.Clamp(wanted.y, bounds.yMin + halfHeight, bounds.yMax - halfHeight);

        return new Vector3(x, y, -10f);
    }

    private void OnDestroy()
    {
        if (Texture == null) return;

        // Ver el comentario de la clase: la memoria de video se suelta a mano.
        if (view != null) view.targetTexture = null;

        Texture.Release();
        Destroy(Texture);
        Texture = null;
    }
}
