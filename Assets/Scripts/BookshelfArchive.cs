using UnityEngine;
using System.Collections.Generic;

/// <summary>Abre el selector del archivo cuando el jugador se acerca al
/// bookshelf. La interacción vive separada del dibujo y no inicia juegos.</summary>
[DisallowMultipleComponent]
public class BookshelfArchive : MonoBehaviour
{
    private static readonly List<BookshelfArchive> ActiveArchives = new List<BookshelfArchive>();
    private static int interactKeyConsumedFrame = -1;

    [SerializeField] private float interactRange = 1.5f;
    [SerializeField] private KeyCode interactKey = KeyCode.E;

    private Transform player;
    private TextMesh prompt;
    private string cachedPromptText;
    private string cachedLegend;
    private static int cachedLegendFloor = int.MinValue;
    private static string cachedCompletedState;
    private static string cachedDeliveredState;
    private static string cachedProgressLegend;

    private void OnEnable()
    {
        if (!ActiveArchives.Contains(this)) ActiveArchives.Add(this);
    }

    private void OnDisable()
    {
        ActiveArchives.Remove(this);
    }

    /// <summary>El archivo tiene prioridad sobre las interacciones de E que
    /// también puedan estar en rango (por ejemplo, la tienda del Centro).
    /// Todos los lectores de esa tecla consultan esto antes de actuar, así el
    /// resultado no depende del orden de Update en que Unity ejecute los
    /// componentes.</summary>
    public static bool ReservesInteractKey
    {
        get
        {
            if (BookshelfArchiveWindow.IsOpen || !ScreenBannerFactory.IsLivePlay
                || !PlayerInputLock.Allows || EnergyCenterShop.AnyOpen) return false;

            for (int i = ActiveArchives.Count - 1; i >= 0; i--)
            {
                BookshelfArchive archive = ActiveArchives[i];
                if (archive == null || !archive.isActiveAndEnabled)
                {
                    ActiveArchives.RemoveAt(i);
                    continue;
                }

                if (archive.IsPlayerInRange()) return true;
            }

            return false;
        }
    }

    public static bool InteractKeyConsumedThisFrame => interactKeyConsumedFrame == Time.frameCount;

    public static bool BlocksOtherInteractKeyActions => InteractKeyConsumedThisFrame
        || BookshelfArchiveWindow.IsOpen || ReservesInteractKey;

    public static void ConsumeInteractKey()
    {
        interactKeyConsumedFrame = Time.frameCount;
    }

    private bool IsPlayerInRange()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.FindWithTag("Player");
            if (playerObject == null) return false;
            player = playerObject.transform;
        }

        return Vector2.Distance(transform.position, player.position) <= interactRange;
    }

    public static string ProgressLegend(int floor)
    {
        if (cachedProgressLegend != null && cachedLegendFloor == floor
            && cachedCompletedState == AbilityBookProgress.Completed
            && cachedDeliveredState == AbilityBookProgress.Delivered)
            return cachedProgressLegend;

        int required = 0;
        int unlocked = 0;
        int delivered = 0;
        for (int game = 0; game < AbilityBookProgress.GamesPerFloor; game++)
        {
            if (!BookshelfChallenge.IsGamePlayable(game)) continue;
            required++;
            if (AbilityBookProgress.IsDone(floor, game)) unlocked++;
            if (AbilityBookProgress.IsDelivered(floor, game)) delivered++;
        }

        cachedLegendFloor = floor;
        cachedCompletedState = AbilityBookProgress.Completed;
        cachedDeliveredState = AbilityBookProgress.Delivered;
        cachedProgressLegend = "Libros desbloqueados: " + unlocked + "/" + required
            + " · entregados: " + delivered + "/" + required;
        return cachedProgressLegend;
    }

    private void Update()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.FindWithTag("Player");
            if (playerObject == null) return;
            player = playerObject.transform;
        }

        bool near = IsPlayerInRange();
        UpdatePrompt(near);

        if (!near || BookshelfArchiveWindow.IsOpen || EnergyCenterShop.AnyOpen
            || InteractKeyConsumedThisFrame) return;
        if (!ScreenBannerFactory.IsLivePlay || !PlayerInputLock.Allows) return;
        // EL BOTON DEL ESTANTE, con el mismo alcance que la tecla.
        InteractPrompt.Offer(transform, QuickShopIconFactory.Book(28, Color.white),
            Vector2.Distance(transform.position, player.position),
            () => BookshelfArchiveWindow.Open(), 0, new Vector2(0f, 38f));

        if (Input.GetKeyDown(interactKey))
        {
            ConsumeInteractKey();
            BookshelfArchiveWindow.Open();
        }
    }

    private void UpdatePrompt(bool near)
    {
        if (!near)
        {
            if (prompt != null) prompt.gameObject.SetActive(false);
            return;
        }

        if (prompt == null) BuildPrompt();
        if (prompt == null) return;

        prompt.gameObject.SetActive(true);
        string legend = ProgressLegend(EnergyCenterBallLibrary.CurrentFloor);
        if (cachedLegend != legend)
        {
            cachedLegend = legend;
            // LO QUE QUEDA ES LO QUE INFORMA. "Archivo de minijuegos (E)"
            // decia que apretar, y eso ahora lo dice el boton del libro (ver
            // `InteractPrompt`); la cuenta de libros desbloqueados y
            // entregados no la puede decir ningun dibujo, asi que se queda.
            cachedPromptText = legend;
        }
        if (prompt.text != cachedPromptText) prompt.text = cachedPromptText;
    }

    private void BuildPrompt()
    {
        GameObject obj = new GameObject("AvisoArchivoMinijuegos");
        obj.transform.SetParent(transform, false);
        obj.transform.localPosition = new Vector3(0f, 1.8f, -0.1f);

        prompt = obj.AddComponent<TextMesh>();
        prompt.font = UiFont.Pixel;
        prompt.fontSize = 48;
        prompt.characterSize = 0.1f;
        prompt.anchor = TextAnchor.MiddleCenter;
        prompt.alignment = TextAlignment.Center;
        prompt.color = new Color(1f, 0.9f, 0.62f);

        MeshRenderer renderer = obj.GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            renderer.material = prompt.font.material;
            renderer.sortingOrder = 12;
        }
    }
}
