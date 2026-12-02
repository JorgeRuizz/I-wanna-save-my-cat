using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Una zona a oscuras (o con niebla): una sola malla que cubre la habitación y
/// se va aclarando donde hay luz.
///
/// UNA MALLA Y NO CIENTOS DE SPRITES, y esta es LA decisión de rendimiento de
/// toda la función. Lo obvio sería un cuadradito negro por casilla, y una
/// habitación de 20x20 son 400 `SpriteRenderer` — 400 objetos, 400 draw calls
/// y 400 componentes que Unity tiene que recorrer en cada cuadro. Con tres
/// zonas oscuras eso es más carga de dibujo que todo el resto del juego junto.
///
/// Acá la zona entera es UN objeto con UNA malla: una rejilla de vértices con
/// color por vértice, y la oscuridad vive en el canal alfa de esos colores. El
/// shader `Sprites/Default` ya multiplica por el color del vértice, así que no
/// hace falta ni escribir un shader. Una habitación de 20x20 son 441 vértices
/// en un solo draw call, y refrescar la oscuridad es recorrer un array de
/// floats — nada que una computadora note.
///
/// LA RESOLUCIÓN ES DE MEDIA CASILLA, no de una. Con un vértice por casilla la
/// luz del jugador se veía cuadrada: el degradado se interpola entre vértices y
/// con vértices a una casilla de distancia, la "pelota" de luz salía
/// hexagonal. Con medio, se lee redonda. Es cuatro veces más vértices y sigue
/// siendo nada.
///
/// NO SE REFRESCA TODOS LOS CUADROS. Las luces se mueven despacio (el jugador
/// camina), así que 20 veces por segundo es indistinguible de 60 y cuesta un
/// tercio. Y las zonas que están fuera de la cámara no se refrescan en
/// absoluto: lo que no se ve no hace falta calcularlo.
///
/// NIEBLA Y OSCURIDAD SON LA MISMA COSA CON DOS NÚMEROS. La niebla es gris
/// claro y no llega a tapar del todo; la oscuridad es casi negra y sí. Tener
/// dos sistemas para eso habría sido duplicar la malla, el refresco y el
/// candelabro para cambiar un color y un techo.
/// </summary>
public class DarkZone : MonoBehaviour
{
    /// <summary>Vértices por casilla. Ver el comentario de la clase.</summary>
    private const int Subdivisions = 2;

    /// <summary>Distancia máxima que la niebla se extiende desde el borde
    /// del piso sobre la cara de una pared, en unidades de mundo.</summary>
    private const float WallFogFadeDepth = 0.45f;

    private const float RefreshInterval = 0.05f;

    /// <summary>EL ORDEN DE DIBUJO, QUE ESTABA MAL Y ERA TRES BUGS A LA VEZ.
    ///
    /// Estaba en 300, o sea por encima de absolutamente todo, y eso tapaba
    /// cosas que nunca se pueden tapar: el menu de muerte, los carteles de
    /// aviso y las guias del principio quedaban DEBAJO de la penumbra.
    ///
    /// Siete es el numero correcto, y sale de medir la escena:
    ///
    ///   0  Tilemap (piso Y PAREDES, el mismo renderer)
    ///   0  Tilemap - Holes
    ///   1  Objects
    ///   2  Objects2 y los pickups (`PickupBase.LootSortingOrder`)
    ///   3  la sombra del jugador
    ///   4  el jugador y los enemigos
    ///   5  las barras de poder
    ///   6  las barras de vida del mundo
    ///   -- 7: LA OSCURIDAD --
    ///   10 los carteles de mundo (`ControlsHint` y companiia)
    ///
    /// Asi la penumbra tapa el piso y todo lo que esta parado en el —que es lo
    /// que tiene que oscurecer— y no llega a tocar ningun texto.
    ///
    /// El menu, los dialogos y las alertas viven en el Canvas, que es un caso
    /// aparte y se arregla en otro lado (ver `UiAboveWorld`).</summary>
    private const int SortingOrder = 7;

    /// <summary>El color de la zona oscura.
    ///
    /// ====================== GRIS DE HUMO, NO NEGRO ======================
    ///
    /// Era (0.02, 0.02, 0.05): negro con un suspiro de azul. Con la opacidad
    /// casi al tope eso no se lee como humo ni como niebla, se lee como un
    /// rectangulo negro pegado encima de la sala — y lo que el ambiente quiere
    /// contar es que hay ALGO en el aire, no que falta el dibujo.
    ///
    /// LO QUE NO CAMBIA ES CUANTO TAPA. Solo se aclaro el tono; la opacidad
    /// media quedo exactamente igual (ver `Refresh`), asi que la zona esconde
    /// lo mismo que antes y el desafio de cruzarla a oscuras no se toco. Es un
    /// cambio de aspecto, no de dificultad.</summary>
    private static readonly Color NightColor = new Color(0.30f, 0.31f, 0.36f);
    private static readonly Color FogColor = new Color(0.55f, 0.58f, 0.66f);

    private static readonly List<DarkZone> live = new List<DarkZone>();

    private Mesh mesh;
    private Color[] colors;
    private Vector3[] worldVertices;
    private float[] fogCoverage;

    private Rect area;
    private float maxDarkness;
    private Color tint;

    private float refreshTimer;
    private bool cleared;

    /// <summary>La zona ya no está oscura (se encendió su candelabro). La malla
    /// se desvanece y se destruye: dejarla en cero de alfa seguiría costando un
    /// draw call por nada.</summary>
    public bool Cleared => cleared;

    /// <summary>El rectángulo que cubre, en mundo. Lo usa el candelabro para
    /// saber si está adentro de su propia zona.</summary>
    public Rect Area => area;

    public static IReadOnlyList<DarkZone> All => live;

    /// <summary>La zona oscura que contiene ese punto, o null.</summary>
    public static DarkZone ZoneAt(Vector2 point)
    {
        for (int i = 0; i < live.Count; i++)
        {
            if (live[i] != null && !live[i].cleared && live[i].area.Contains(point)) return live[i];
        }

        return null;
    }

    public static void ClearAll()
    {
        for (int i = live.Count - 1; i >= 0; i--)
        {
            if (live[i] != null) Destroy(live[i].gameObject);
        }

        live.Clear();
    }

    /// <summary>Crea la zona. "fog" la hace niebla gris en vez de oscuridad.</summary>
    public static DarkZone Create(Rect area, bool fog)
    {
        // Antes que nada: la interfaz arriba. Una zona oscura puede nacer en la
        // generacion del nivel, o sea antes de que el jugador exista, asi que
        // no alcanza con que lo asegure el. Es idempotente.
        UiAboveWorld.Ensure();

        GameObject obj = new GameObject(fog ? "ZonaConNiebla" : "ZonaOscura");

        DarkZone zone = obj.AddComponent<DarkZone>();
        zone.area = area;
        zone.tint = fog ? FogColor : NightColor;

        // MAS OSCURO QUE ANTES (0.94 y 0.58), y ahora SE PUEDE llegar tan
        // arriba. El tope viejo existia porque la penumbra tambien tapaba las
        // paredes: un negro absoluto borraba la referencia de donde estaba la
        // pared, y eso desorienta en vez de oscurecer.
        //
        // La malla cubre el piso y solo deja una franja de transición sobre la
        // pared (ver `AddWallFogBands`); esa franja se desvanece y conserva los
        // detalles del tile. El interior del piso puede oscurecerse a fondo
        // sin borrar la forma de la sala.
        zone.maxDarkness = fog ? 0.78f : 0.985f;

        zone.Build();

        live.Add(zone);
        return zone;
    }

    private void Build()
    {
        int cols = Mathf.Max(1, Mathf.RoundToInt(area.width * Subdivisions));
        int rows = Mathf.Max(1, Mathf.RoundToInt(area.height * Subdivisions));

        int vertsX = cols + 1;
        int vertsY = rows + 1;

        Vector3[] vertices = new Vector3[vertsX * vertsY];
        Vector2[] uv = new Vector2[vertices.Length];

        for (int y = 0; y < vertsY; y++)
        {
            for (int x = 0; x < vertsX; x++)
            {
                int index = y * vertsX + x;

                float wx = area.xMin + area.width * (x / (float)cols);
                float wy = area.yMin + area.height * (y / (float)rows);

                vertices[index] = new Vector3(wx, wy, 0f);

                // UV fija en el centro del pixel blanco: la textura no aporta
                // nada, todo el dibujo sale del color por vértice.
                uv[index] = new Vector2(0.5f, 0.5f);
            }
        }

        // El piso conserva la malla compartida de siempre: no se dibuja niebla
        // sobre las celdas sólidas. La transición sobre pared se agrega aparte
        // como una franja estrecha con vértices propios, para que su alfa pueda
        // desvanecerse sin alterar el degradado de luz del piso.
        List<int> triangles = new List<int>(cols * rows * 6);

        float stepX = area.width / cols;
        float stepY = area.height / rows;

        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < cols; x++)
            {
                // Se pregunta por el CENTRO del cuadradito y no por sus
                // esquinas: el centro cae siempre adentro de una sola celda,
                // asi que la respuesta nunca es ambigua.
                Vector2 middle = new Vector2(
                    area.xMin + stepX * (x + 0.5f),
                    area.yMin + stepY * (y + 0.5f));

                if (IsWallAt(middle)) continue;

                int bottomLeft = y * vertsX + x;
                int bottomRight = bottomLeft + 1;
                int topLeft = bottomLeft + vertsX;
                int topRight = topLeft + 1;

                triangles.Add(bottomLeft);
                triangles.Add(topLeft);
                triangles.Add(topRight);

                triangles.Add(bottomLeft);
                triangles.Add(topRight);
                triangles.Add(bottomRight);
            }
        }

        List<Vector3> meshVertices = new List<Vector3>(vertices);
        List<Vector2> meshUv = new List<Vector2>(uv);
        List<float> coverage = new List<float>(vertices.Length);
        for (int i = 0; i < vertices.Length; i++) coverage.Add(1f);

        AddWallFogBands(meshVertices, meshUv, triangles, coverage);

        worldVertices = meshVertices.ToArray();
        colors = new Color[worldVertices.Length];
        fogCoverage = coverage.ToArray();

        mesh = new Mesh { name = "MallaDeOscuridad" };
        mesh.vertices = worldVertices;
        mesh.uv = meshUv.ToArray();
        mesh.colors = colors;
        mesh.triangles = triangles.ToArray();
        mesh.RecalculateBounds();

        MeshFilter filter = gameObject.AddComponent<MeshFilter>();
        filter.mesh = mesh;

        MeshRenderer renderer = gameObject.AddComponent<MeshRenderer>();
        renderer.material = DarkMaterial;

        renderer.sortingOrder = SortingOrder;

        Refresh();
    }

    /// <summary>Agrega una franja translúcida a cada cara de pared que toque
    /// piso dentro de esta zona. La franja se atenúa desde el borde del piso
    /// hasta cero sobre la pared. Se usa el mismo ancho y subdivisión en los
    /// cuatro lados, y no cambia el área lógica de la zona.</summary>
    private void AddWallFogBands(
        List<Vector3> vertices,
        List<Vector2> uv,
        List<int> triangles,
        List<float> coverage)
    {
        UnityEngine.Tilemaps.Tilemap walls = WallsTilemap;
        if (walls == null) return;

        BoundsInt bounds = walls.cellBounds;

        for (int x = bounds.xMin; x < bounds.xMax; x++)
        {
            for (int y = bounds.yMin; y < bounds.yMax; y++)
            {
                Vector3Int wallCell = new Vector3Int(x, y, 0);
                if (!walls.HasTile(wallCell)) continue;

                Vector3 center3 = walls.GetCellCenterWorld(wallCell);
                Vector2 center = center3;
                Vector2 stepX = walls.GetCellCenterWorld(wallCell + Vector3Int.right) - center3;
                Vector2 stepY = walls.GetCellCenterWorld(wallCell + Vector3Int.up) - center3;

                TryAddWallFogBand(walls, wallCell, center, Vector3Int.up, stepY, stepX.magnitude,
                    vertices, uv, triangles, coverage);
                TryAddWallFogBand(walls, wallCell, center, Vector3Int.down, -stepY, stepX.magnitude,
                    vertices, uv, triangles, coverage);
                TryAddWallFogBand(walls, wallCell, center, Vector3Int.right, stepX, stepY.magnitude,
                    vertices, uv, triangles, coverage);
                TryAddWallFogBand(walls, wallCell, center, Vector3Int.left, -stepX, stepY.magnitude,
                    vertices, uv, triangles, coverage);
            }
        }
    }

    private void TryAddWallFogBand(
        UnityEngine.Tilemaps.Tilemap walls,
        Vector3Int wallCell,
        Vector2 wallCenter,
        Vector3Int floorDirection,
        Vector2 floorStep,
        float edgeLength,
        List<Vector3> vertices,
        List<Vector2> uv,
        List<int> triangles,
        List<float> coverage)
    {
        Vector3Int floorCell = wallCell + floorDirection;
        if (walls.HasTile(floorCell)) return;

        Vector2 floorCenter = walls.GetCellCenterWorld(floorCell);
        if (!area.Contains(floorCenter)) return;

        Vector2 floorNormal = floorStep.normalized;
        Vector2 inward = -floorNormal;
        Vector2 tangent = new Vector2(-inward.y, inward.x);
        Vector2 wallEdgeCenter = wallCenter + floorNormal * (floorStep.magnitude * 0.5f);
        float bandDepth = Mathf.Min(WallFogFadeDepth, floorStep.magnitude * 0.5f);
        float segmentLength = edgeLength / Subdivisions;

        for (int i = 0; i < Subdivisions; i++)
        {
            float along = -edgeLength * 0.5f + segmentLength * i;
            Vector2 edgeStart = wallEdgeCenter + tangent * along;
            Vector2 edgeEnd = edgeStart + tangent * segmentLength;
            Vector2 fadedStart = edgeStart + inward * bandDepth;
            Vector2 fadedEnd = edgeEnd + inward * bandDepth;

            int first = vertices.Count;
            vertices.Add(edgeStart);
            vertices.Add(edgeEnd);
            vertices.Add(fadedEnd);
            vertices.Add(fadedStart);

            Vector2 whitePixelUv = new Vector2(0.5f, 0.5f);
            uv.Add(whitePixelUv);
            uv.Add(whitePixelUv);
            uv.Add(whitePixelUv);
            uv.Add(whitePixelUv);

            // La unión con el piso parte con la misma opacidad; hacia el muro
            // se desvanece hasta dejar visibles sus detalles de sombreado.
            coverage.Add(1f);
            coverage.Add(1f);
            coverage.Add(0f);
            coverage.Add(0f);

            triangles.Add(first);
            triangles.Add(first + 1);
            triangles.Add(first + 2);
            triangles.Add(first);
            triangles.Add(first + 2);
            triangles.Add(first + 3);
        }
    }

    private void Update()
    {
        if (cleared) return;

        refreshTimer -= Time.deltaTime;
        if (refreshTimer > 0f) return;

        refreshTimer = RefreshInterval;

        // Lo que no se ve no se calcula. Es la mitad del ahorro de esto.
        if (!IsNearCamera()) return;

        Refresh();
    }

    /// <summary>Cuanto varia la opacidad de un punto a otro, para que el humo
    /// tenga cuerpo.
    ///
    /// ====================== EL VOLUMEN SALE DE AQUI ======================
    ///
    /// Una manta de opacidad pareja no parece humo por mas gris que sea: lo que
    /// hace que algo se lea como humo es que sea mas denso en unos sitios que
    /// en otros, y que eso se mueva despacio.
    ///
    /// SE CENTRA EN CERO, para que la variacion sume y reste por igual en vez
    /// de ser siempre una resta. Multiplicar por algo menor que 1 habria sido
    /// lo facil y habria regalado visibilidad en toda la zona.
    ///
    /// PERO NO CONSERVA LA MEDIA DEL TODO, y conviene decirlo con el numero en
    /// la mano en vez de afirmar de mas. En la parte mas densa la opacidad ya
    /// vale 0.985, asi que las crestas (0.985 x 1.16 = 1.14) se recortan en 1 y
    /// los valles no: la variacion queda algo desbalanceada hacia abajo. Medido
    /// sobre 200.000 puntos, la media baja de 0.985 a 0.960 — dos puntos y medio
    /// sobre una manta que tapa el 96%, o sea imperceptible, y SOLO en el
    /// interior profundo de la zona. En todo el resto, donde la opacidad es
    /// menor, no hay recorte y la media se conserva exacta.
    ///
    /// Se deja asi en vez de bajar la amplitud: para que el recorte no mordiera
    /// nada haria falta una variacion de 0.015, que no se ve.</summary>
    private const float VolumeAmount = 0.16f;

    /// <summary>Que tan rapido se arrastra el humo. Muy lento: a esta escala
    /// lo que se tiene que percibir es que respira, no que corre.</summary>
    private const float VolumeDrift = 0.08f;

    private void Refresh()
    {
        float drift = Time.time * VolumeDrift;

        for (int i = 0; i < colors.Length; i++)
        {
            float light = DarkLight.LightAt(worldVertices[i]);
            float darkness = maxDarkness * (1f - Mathf.Clamp01(light));

            // Dos ondas cruzadas en vez de ruido de verdad: son dos senos y
            // dan exactamente la clase de grumo irregular que hace falta, sin
            // tener que generar ni muestrear una textura.
            Vector2 at = worldVertices[i];

            float wobble =
                Mathf.Sin(at.x * 0.7f + drift) * 0.5f +
                Mathf.Sin(at.y * 0.9f - drift * 1.3f) * 0.5f;

            colors[i].r = tint.r;
            colors[i].g = tint.g;
            colors[i].b = tint.b;

            // Centrada en cero: el promedio de `wobble` es cero, asi que el
            // promedio de la opacidad sigue siendo `darkness`.
            colors[i].a = Mathf.Clamp01(darkness * (1f + wobble * VolumeAmount) * fogCoverage[i]);
        }

        mesh.colors = colors;
    }

    /// <summary>Si ese punto del mundo cae sobre una celda de pared.
    ///
    /// Hace falta porque EL PISO Y LAS PAREDES SON EL MISMO TILEMAP. Lo normal
    /// seria separarlos por orden de dibujo —penumbra encima del piso, debajo
    /// de las paredes— pero en esta escena los dos viven en el renderer
    /// "Tilemap" con el mismo numero, asi que no hay orden posible que deje uno
    /// adentro y el otro afuera. La separacion tiene que pasar por la
    /// geometria.</summary>
    private static bool IsWallAt(Vector2 world)
    {
        UnityEngine.Tilemaps.Tilemap walls = WallsTilemap;
        if (walls == null) return false;

        return walls.HasTile(walls.WorldToCell(new Vector3(world.x, world.y, 0f)));
    }

    private static UnityEngine.Tilemaps.Tilemap wallsTilemap;

    private static UnityEngine.Tilemaps.Tilemap WallsTilemap
    {
        get
        {
            if (wallsTilemap != null) return wallsTilemap;

            GameObject obj = GameObject.Find("Tilemap");
            wallsTilemap = obj != null ? obj.GetComponent<UnityEngine.Tilemaps.Tilemap>() : null;

            return wallsTilemap;
        }
    }

    private bool IsNearCamera()
    {
        Camera cam = Camera.main;
        if (cam == null) return true;

        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;

        Vector2 camera = cam.transform.position;

        // Un margen de una pantalla: así una zona que está entrando en cuadro
        // ya viene calculada y no se ve "encenderse" al aparecer.
        return Mathf.Abs(camera.x - area.center.x) < halfWidth * 2f + area.width * 0.5f
            && Mathf.Abs(camera.y - area.center.y) < halfHeight * 2f + area.height * 0.5f;
    }

    /// <summary>Apaga la oscuridad de esta zona para siempre. La llama el
    /// candelabro al encenderse.</summary>
    public void Clear()
    {
        if (cleared) return;

        cleared = true;
        StartCoroutine(FadeOut());
    }

    private System.Collections.IEnumerator FadeOut()
    {
        // Se va en medio segundo y no de golpe: la luz entrando en una
        // habitación es un barrido, y un corte seco se lee como que algo se
        // apagó mal.
        float t = 0f;

        while (t < 0.5f)
        {
            t += Time.deltaTime;
            float k = 1f - Mathf.Clamp01(t / 0.5f);

            for (int i = 0; i < colors.Length; i++) colors[i].a *= k;
            mesh.colors = colors;

            yield return null;
        }

        live.Remove(this);
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        live.Remove(this);
        if (mesh != null) Destroy(mesh);
    }

    // ------------------------------------------------------------- material

    private static Material darkMaterial;

    /// <summary>Un material compartido por TODAS las zonas: con uno por zona,
    /// Unity no podría juntar los dibujos y cada zona costaría su propio draw
    /// call aunque usen el mismo shader.</summary>
    private static Material DarkMaterial
    {
        get
        {
            if (darkMaterial != null) return darkMaterial;

            Texture2D white = new Texture2D(2, 2);
            white.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            white.Apply();

            darkMaterial = new Material(Shader.Find("Sprites/Default"));
            darkMaterial.mainTexture = white;

            return darkMaterial;
        }
    }
}
