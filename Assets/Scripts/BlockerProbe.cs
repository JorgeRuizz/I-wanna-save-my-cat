using System.Text;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Dice QUÉ está bloqueando la celda donde estás parado y las cuatro de
/// alrededor. Tecla B.
///
/// PARA QUE EXISTE. Un obstáculo invisible es de los bugs más caros de
/// perseguir: desde afuera, "una pared que no se ve" y "el juego roto" se ven
/// exactamente igual, y en la jerarquía hay cientos de objetos. Sin una forma
/// de preguntar, cada caso cuesta una partida entera de buscar a ojo.
///
/// Esto convierte eso en una línea de consola: nombra cada collider que toca la
/// celda, de qué GameObject es, si está dibujándose o no, y si el tilemap de
/// paredes tiene tile ahí. Con eso, un reporte de "acá me trabo" pasa a ser una
/// respuesta en vez de una búsqueda.
///
/// MIRA TAMBIEN LO QUE NO SE VE, que es el punto entero: un collider cuyo
/// renderer está apagado, uno sin sprite, uno de un objeto que ya "murió". Son
/// justo los que no se encuentran mirando la pantalla.
///
/// Es una herramienta de diagnóstico: no toca nada, solo informa.
/// </summary>
[DisallowMultipleComponent]
public class BlockerProbe : MonoBehaviour
{
    [Tooltip("Qué tecla pregunta. None la apaga.")]
    [SerializeField] private KeyCode probeKey = KeyCode.B;

    /// <summary>Cuánto se mira alrededor del centro de cada celda. Un pelo
    /// menos que media celda: así una celda no reporta los colliders de sus
    /// vecinas y cada respuesta habla de un solo lugar.</summary>
    private const float ProbeRadius = 0.45f;

    private static readonly Collider2D[] buffer = new Collider2D[24];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        InstallNow();

        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= HandleSceneLoaded;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private static void HandleSceneLoaded(UnityEngine.SceneManagement.Scene scene,
        UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        InstallNow();
    }

    private static void InstallNow()
    {
        if (FindObjectOfType<BlockerProbe>() != null) return;

        GameObject obj = new GameObject("BlockerProbe");
        obj.AddComponent<BlockerProbe>();
    }

    private void Update()
    {
        if (probeKey == KeyCode.None || !PlayerInputLock.Allows || !Input.GetKeyDown(probeKey)) return;

        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj == null)
        {
            Debug.LogWarning("SONDA: no hay jugador en la escena.");
            return;
        }

        Tilemap walls = LavaTerrain.Walls;
        Vector2 position = playerObj.transform.position;

        StringBuilder report = new StringBuilder();
        report.AppendLine("SONDA DE BLOQUEO desde " + position);

        Describe(report, "   AQUI  ", position, walls);
        Describe(report, "   ARRIBA", position + Vector2.up, walls);
        Describe(report, "   ABAJO ", position + Vector2.down, walls);
        Describe(report, "   IZQ   ", position + Vector2.left, walls);
        Describe(report, "   DER   ", position + Vector2.right, walls);

        Debug.Log(report.ToString());
    }

    private static void Describe(StringBuilder report, string label, Vector2 point, Tilemap walls)
    {
        report.Append(label).Append(" ").Append(Cell(walls, point)).Append(": ");

        bool wallTile = walls != null && walls.GetTile(walls.WorldToCell(point)) != null;
        if (wallTile) report.Append("[tile de pared] ");

        int count = Physics2D.OverlapCircleNonAlloc(point, ProbeRadius, buffer);
        int solid = 0;

        for (int i = 0; i < count; i++)
        {
            Collider2D col = buffer[i];
            if (col == null) continue;

            // Los disparadores no empujan: se listan igual pero marcados, para
            // que no parezca que son el culpable.
            string kind = col.isTrigger ? "disparador" : "SOLIDO";
            if (!col.isTrigger) solid++;

            // Lo importante del informe: si se VE o no. Un sólido que no se
            // dibuja es exactamente lo que se está buscando.
            SpriteRenderer renderer = col.GetComponentInChildren<SpriteRenderer>();

            string visible;
            if (renderer == null) visible = "sin dibujo";
            else if (!renderer.enabled) visible = "DIBUJO APAGADO";
            else if (renderer.sprite == null) visible = "SIN SPRITE";
            else if (renderer.color.a < 0.05f) visible = "TRANSPARENTE";
            else visible = "visible";

            report.Append("<").Append(col.gameObject.name)
                .Append(" | ").Append(kind)
                .Append(" | ").Append(visible)
                .Append("> ");
        }

        if (!wallTile && solid == 0) report.Append("libre");

        report.AppendLine();
    }

    private static string Cell(Tilemap walls, Vector2 point)
    {
        if (walls == null) return "(?)";

        Vector3Int cell = walls.WorldToCell(point);
        return "(" + cell.x + "," + cell.y + ")";
    }
}
