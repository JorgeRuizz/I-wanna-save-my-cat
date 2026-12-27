using UnityEngine;

/// <summary>
/// La regla de profundidad de la vista 2.5D: lo que está MÁS ABAJO en pantalla
/// se dibuja ADELANTE.
///
/// COMO FUNCIONA DE VERDAD, que es lo que hacía falta entender antes de tocar
/// nada. La cámara ordena por el eje Y (ver
/// `CameraFollow.ApplyTopDownDepthSorting`), pero ese criterio SOLO DESEMPATA
/// ENTRE RENDERERS DEL MISMO `sortingOrder`. Entre dos órdenes distintos gana
/// el número, y la Y no se consulta nunca.
///
/// Por eso el mapa se veía mal aunque la cámara estuviera bien configurada:
/// los muebles estaban en 2, los bichos que se arrastran en 3 y los que caminan
/// en 4. O sea que un cofre quedaba SIEMPRE detrás del jugador —aunque el
/// jugador estuviera dos celdas más arriba— y una rata SIEMPRE detrás de un
/// goblin. No era un problema del orden por Y: era que esas tres familias nunca
/// llegaban a compararse.
///
/// LA REGLA, ENTONCES: todo lo que se APOYA EN EL PISO comparte un único
/// `sortingOrder`, y la Y decide entre ellos. Muebles, bichos que se arrastran,
/// bichos que caminan y el jugador son todos lo mismo a esta altura: cuerpos
/// parados en el suelo.
///
/// Y SE ORDENA POR EL ANCLA, NO POR EL CENTRO DEL DIBUJO. Los sprites venían en
/// `SpriteSortPoint.Center`, que ordena por el medio de la imagen — con eso, de
/// dos cuerpos parados en la MISMA línea de piso, el más alto se dibuja atrás
/// solo por ser más alto. Un estante de celda y media siempre perdía contra un
/// goblin. Con `Pivot` el criterio pasa a ser dónde está parado el objeto, que
/// es lo que de verdad define la profundidad en una vista así.
///
/// LAS EXCEPCIONES NO PASAN POR ACA, Y ES A PROPOSITO:
///
///  - LAS GRIETAS y los Centros de Energía con Levitación flotan. Sin
///    Levitación, el Centro comparte la banda del suelo para que jugador y
///    enemigos puedan pasar por delante según su posición. Las Grietas y los
///    Centros levitando permanecen por encima de esa banda.
///  - LOS JEFES salen DE una Grieta y pelean pegados a ella, así que tienen que
///    taparla pase lo que pase (ver `SpawnPointObjective`).
///  - LOS PROYECTILES, LOS EFECTOS Y LOS CARTELES vuelan o son interfaz. Un
///    rayo que pasa por detrás de una caja porque "está más arriba" se lee como
///    un error, no como profundidad.
///
/// El resto del juego no se toca: esta clase solo reúne en una banda a los que
/// comparten suelo.
/// </summary>
public static class GroundDepth
{
    /// <summary>El orden único de todo lo que pisa el suelo.
    ///
    /// Es el 4 que ya tenían el jugador y los enemigos que caminan — el valor
    /// no cambia para ellos. Lo que cambia es QUIENES MAS entran acá: los
    /// muebles (venían de 2) y los que se arrastran (de 3).
    ///
    /// Se eligió el de ellos y no uno nuevo porque todo lo que está por encima
    /// —Grietas en 5, jefes y proyectiles en 6, y de ahí para arriba— ya estaba
    /// pensado para quedar por delante de un cuerpo parado, y sigue estándolo.
    /// </summary>
    public const int GroundOrder = 4;

    /// <summary>El cuerpo del Centro de Energia CUANDO RUEDA (sin Levitacion).
    ///
    /// ====================== POR QUE NO ALCANZA CON `GroundOrder` ======================
    ///
    /// Estaba en 4, el mismo que los enemigos y el jugador. Y dentro de un
    /// mismo orden Unity desempata por la Y (ver
    /// `CameraFollow.ApplyTopDownDepthSorting`): el que esta mas abajo en
    /// pantalla se dibuja adelante. O sea que un Centro que rueda medio paso
    /// por debajo de un goblin le tapaba el cuerpo — y el Centro rodante es
    /// una bolita chica que esta literalmente en el piso, asi que verla
    /// adelante de alguien que camina se lee como un error de dibujo.
    ///
    /// Con un orden propio POR DEBAJO, la Y deja de tener voto: el Centro
    /// rodante queda detras de todo lo que camina en cualquier nivel y en
    /// cualquier posicion.
    ///
    /// ====================== Y POR QUE EL 2 ======================
    ///
    /// Porque 3 ya esta ocupado por las llamas, las sombras y las burbujas de
    /// lava, y el Centro SI puede compartir celda con una llama (rueda sobre el
    /// fuego). Empatar ahi dejaria que la Y decida, y eso se ve como parpadeo
    /// — el mismo motivo que explica `FlameOrder`. En 2 no hay nadie, y queda
    /// por encima del dibujo del piso (1).
    ///
    /// Con Levitacion comprada esto no se usa: un Centro que flota SI va
    /// delante, y ese comportamiento no cambia.
    ///
    /// Solo toca el cuerpo. Su barra de vida, el HUD y sus efectos tienen sus
    /// propios renderers y sus propios ordenes, y siguen adelante como antes.</summary>
    public const int RollingCenterOrder = 2;

    /// <summary>LA GRIETA FLOTA, Y LO QUE FLOTA LE GANA A TODO.
    ///
    /// Pedido: "HP de la grieta debe estar por encima de todo: miré que un
    /// slime grande estaba por encima de su hp bar y de la electricidad de la
    /// grieta, la grieta por altura gana en profundidad porque está flotando,
    /// todo está por debajo de ella (sin incluir huds, etc, a sprites del
    /// gameplay me refiero)".
    ///
    /// LO QUE ESTABA MAL, medido: el cuerpo de la Grieta en 5, su electricidad
    /// en 9 y 11, y su barra de vida en 12 — contra efectos de gameplay que
    /// llegan mucho más arriba. La tormenta de nieve y un enemigo maldito
    /// están en 20, la avalancha en 21, los tornados en 23, el ladrón de
    /// losetas en 40 y la maldición de la propia Grieta en 45. Cualquiera de
    /// ellos le pasaba por encima.
    ///
    /// EL 50 SALE DE AHI y no de un número cómodo: es el primer escalón por
    /// encima del 45, que es lo más alto que dibuja el gameplay. Arriba quedan
    /// solo los que no son gameplay: la cinemática del gato que te revive (60)
    /// y la interfaz (100 y 1000).
    ///
    /// Si mañana un efecto nuevo pasa el 50, `sim_grieta_arriba.py` lo
    /// encuentra: barre TODOS los órdenes escritos en el proyecto y falla.
    /// </summary>
    public const int FloatingRiftOrder = 50;

    /// <summary>LO QUE ESTA EN EL CIELO, que es lo unico que le gana a la
    /// Grieta.
    ///
    /// Reporte: "las nubes en profundidad a veces aparecen abajo de las
    /// grietas lo cual es incorrecto pues la nube por logica esta por encima".
    ///
    /// Y es cierto. La regla de arriba —"lo que flota le gana a todo"— se
    /// escribio mirando el PISO: un slime grande tapando la barra de vida de
    /// la Grieta, su electricidad quedando debajo de un cuerpo. Contra eso la
    /// Grieta tiene que ganar, porque esta mas alto que cualquier cosa que
    /// camina.
    ///
    /// Pero una nube de tormenta no camina: esta en el cielo, por encima de
    /// todo lo que pasa abajo, Grieta incluida. Las dos reglas no se
    /// contradicen — son dos alturas distintas, y ahora hay un numero para
    /// cada una.
    ///
    /// 55 y no mas: por encima de la Grieta (50) y por debajo del gato del
    /// respawn (59), que es una cinematica y tiene que taparlo todo.</summary>
    public const int SkyOrder = 55;

    /// <summary>LA TABLA COMPLETA, para no tener que reconstruirla cada vez que
    /// algo se dibuja donde no va. De atrás hacia adelante:
    ///
    ///   -10  el dibujo del piso (tilemap "Objects2")
    ///     0  paredes y huecos
    ///     1  obstáculos del tilemap "Objects"  +  NIEVE / HIELO / AGUA
    ///     2  botín, puertas, trampas, auras, el Centro dormido
    ///     3  sombras (de cuerpos, de proyectiles), patas de la Araña,
    ///        burbujas de lava, llamas
    ///     4  LA BANDA DEL SUELO: muebles, enemigos, el jugador  ← esta clase
    ///     5  Grietas
    ///     6  jefes y proyectiles
    ///    7+  copas de árbol, efectos, barras de vida, carteles, meteoros
    ///
    /// LA REGLA PARA ELEGIR UN NUMERO NUEVO: fijarse con quién va a EMPATAR,
    /// no solo qué tiene arriba y abajo. Dos renderers en el mismo orden los
    /// desempata la Y, y si uno de los dos se mueve, ese desempate se da vuelta
    /// solo — que se ve como parpadeo. Un empate solo es seguro cuando los dos
    /// nunca pueden ocupar el mismo lugar.</summary>
    public const int FloorOverlayOrder = 1;

    /// <summary>EL FUEGO DEL PISO: llamas de la Tormenta, del Asalto y el
    /// fuego morado del Esqueleto.
    ///
    /// LA REGLA, que los tres ya decian querer con sus propias palabras
    /// ("encima del piso y de la nieve, debajo de lo que camina"): un cuerpo
    /// que se esta quemando tiene que dibujarse ENCIMA de la llama que pisa.
    /// Al reves, la llama le tapa la cara y deja de leerse quien se quema.
    ///
    /// POR QUE EXISTE LA CONSTANTE Y NO TRES NUMEROS. Porque ya habian
    /// derivado: `AssaultFlames` decia "mismo orden que la Tormenta" y usaba
    /// 3 mientras la Tormenta usaba 2, y el fuego morado del Esqueleto se
    /// habia quedado en 7 — por encima del jugador, que es el defecto
    /// reportado. Un numero por archivo no se puede mantener parejo.
    ///
    /// POR QUE 3 Y NO 2. En 2 estan el botin, las puertas y las trampas, y
    /// una llama SI puede caer sobre un botin tirado: empatar ahi deja que
    /// la Y decida quien va delante, y eso se ve como parpadeo. En 3 solo
    /// hay sombras y burbujas de lava, que nunca comparten celda con una
    /// llama.</summary>
    public const int FlameOrder = 3;

    // ====================== POR QUE EL ESQUELETO NO TIENE BANDA PROPIA ======================
    //
    // Se probó, se midió y se descartó (L3-04). El pedido era "la calavera
    // siempre por encima de otros enemigos porque es más grande", y subirla a
    // `GroundOrder + 1` lo cumple al pie de la letra — y es peor: un slime
    // que está CLARAMENTE delante del Esqueleto también se dibuja detrás.
    // Medido en `Tools/sim_profundidad_esqueleto.py`: 13 posiciones mal de 21
    // contra las 2 que fallaban antes.
    //
    // EL DEFECTO REAL NO ES EL ORDEN, SON LOS PIVOTES. Esta banda ordena por
    // donde cada cuerpo está parado (`spriteSortPoint = Pivot` más el eje Y
    // de la cámara), y eso funciona si el pivote de cada dibujo está en sus
    // pies. El del Esqueleto lo está (`SkeletonSpriteFactory.FeetPivot`,
    // 0.07); el del Slime está en el medio de su lienzo, así que su cuerpo se
    // dibuja medio sprite por debajo de donde el juego cree que está parado.
    // Con un Esqueleto de casi dos celdas de alto, esa diferencia cae justo a
    // la altura de su cintura — que es exactamente lo que se reportó.
    //
    // Arreglarlo es mover el ancla del Slime a sus pies sin que el dibujo se
    // mueva en pantalla, y eso hay que verlo en Unity antes de tocarlo.


    /// <summary>POR DEBAJO DE LA NIEVE: para los muebles bajos, que la nevada
    /// tiene que tapar.
    ///
    /// POR QUE -1 Y NO 0, que seria lo obvio estando la nieve en 1. Porque en 0
    /// estan las paredes y los huecos, y los dos son TILEMAPS EN MODO CHUNK
    /// (`m_Mode: 0` en la escena). Un tilemap asi no se ordena por tile: se
    /// ordena por el centro de un bloque de 32x32 celdas, que cae donde caiga.
    /// Empatar ahi no es empatar con "la pared de al lado", es empatar con el
    /// promedio de medio mapa — y el resultado se da vuelta segun donde quede
    /// ese centro. Es la misma trampa que ya nos costo una vez (ver
    /// `LootDropperBase.LiftAboveTheTilemaps`).
    ///
    /// En -1 no hay empate con nada. Queda arriba del dibujo del piso (-10) y
    /// debajo de todo lo demas, que es justo lo que se pidio.
    ///
    /// EL PRECIO, QUE NO ES GRATIS: un mueble aca tambien queda por debajo del
    /// botin, de las sombras y de los cuerpos. O sea que el jugador parado
    /// DETRAS de una caja ya no queda tapado por ella; se dibuja entero encima.
    /// Se banca porque una caja mide 0.94 de celda: lo que deberia taparse son
    /// los pies, y son pocos pixeles. En un mueble alto el mismo error se come
    /// medio cuerpo, y por eso los altos no vienen para aca.</summary>
    public const int UnderFloorOverlayOrder = -1;

    /// <summary>Mete a este dibujo en la banda del suelo.</summary>
    public static void Apply(SpriteRenderer renderer)
    {
        if (renderer == null) return;

        renderer.sortingOrder = GroundOrder;
        renderer.spriteSortPoint = SpriteSortPoint.Pivot;
    }

    /// <summary>Igual, pero conservando la distancia que los dibujos de un
    /// mismo objeto tengan entre sí.
    ///
    /// Hace falta para los objetos de varias piezas: un Estante son dos
    /// dibujos —la madera y los libros— y los libros van un orden por encima
    /// para verse apoyados en ella. Subiendo a todos por el MISMO salto, esa
    /// relación no cambia. Es la diferencia entre mover un objeto y
    /// desarmarlo.</summary>
    public static void ApplyKeepingOffsets(GameObject root)
    {
        MoveKeepingOffsets(root, GroundOrder);
    }

    /// <summary>Igual que `ApplyKeepingOffsets` pero hacia un orden cualquiera.
    /// Existe para los muebles bajos, que van a `UnderFloorOverlayOrder` en vez
    /// de a la banda del suelo.</summary>
    public static void MoveKeepingOffsets(GameObject root, int targetOrder)
    {
        if (root == null) return;

        SpriteRenderer body = root.GetComponent<SpriteRenderer>();
        if (body == null) body = root.GetComponentInChildren<SpriteRenderer>();
        if (body == null) return;

        int lift = targetOrder - body.sortingOrder;

        // LA BARRA DE VIDA NO BAJA CON EL CUERPO.
        //
        // Una barra no es parte del mueble: es un cartel que se lee POR ENCIMA
        // de todo, y vive en la banda de arriba (7 para adelante). Si siguiera
        // al cuerpo como los demas dibujos, un mueble que se va debajo de la
        // nieve se llevaria su barra a 5 — detras de los proyectiles y de todos
        // los efectos. El jugador le estaria pegando a algo cuya vida queda
        // tapada justo por los golpes que le da.
        //
        // Asi que la barra se mide SIEMPRE contra la banda del suelo, vaya el
        // cuerpo a donde vaya. Para los muebles que se quedan arriba las dos
        // cuentas dan lo mismo, o sea que esto no les cambia nada.
        int barLift = GroundOrder - body.sortingOrder;

        SpriteRenderer[] all = root.GetComponentsInChildren<SpriteRenderer>(true);

        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] == null) continue;

            // El componente vive en el ancla de la barra, nunca en la raiz del
            // mueble (ver cualquiera de los prefabs), asi que preguntar hacia
            // arriba distingue sus dibujos sin tocar el cuerpo.
            bool isHealthBar = all[i].GetComponentInParent<WorldHealthBar>() != null;

            all[i].sortingOrder += isHealthBar ? barLift : lift;
            all[i].spriteSortPoint = SpriteSortPoint.Pivot;
        }
    }
}
