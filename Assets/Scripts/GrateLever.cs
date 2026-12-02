using UnityEngine;

/// <summary>
/// La palanca de la pared que sube y baja su Reja de Hierro.
///
/// POR QUÉ LA PALANCA ES LA MITAD DE LA TRAMPA. Una reja que sube sola y se
/// queda arriba sería un muro: el jugador la pone y se olvida. Con la palanca,
/// la reja pasa a ser algo que se **administra** — la subís cuando te quieren
/// entrar, la bajás para salir o para que dejen de pegarle, la volvés a subir
/// después. Esa decisión repetida es el contenido de la trampa.
///
/// Y es lo que permite que la reja se vuelva a levantar sin pasar por la tienda:
/// la instalación ya está pagada, así que lo que se cobra acá es la reparación,
/// mucho más barata (ver `IronGrateTrap.raiseCost`).
/// </summary>
public class GrateLever : MonoBehaviour
{
    [SerializeField] private float interactRange = 1.6f;
    [SerializeField] private KeyCode interactKey = KeyCode.E;

    private IronGrateTrap grate;
    private SpriteRenderer spriteRenderer;
    private Transform player;
    private TextMesh prompt;

    public static GrateLever Create(Vector2 position, IronGrateTrap grate)
    {
        GameObject obj = new GameObject("PalancaDeLaReja");
        obj.transform.position = new Vector3(position.x, position.y, 0f);

        GrateLever lever = obj.AddComponent<GrateLever>();
        lever.grate = grate;

        lever.spriteRenderer = obj.AddComponent<SpriteRenderer>();

        // Por encima del piso pero por debajo de lo que camina: está pegada a la
        // pared, no en medio del paso.
        lever.spriteRenderer.sortingOrder = 3;

        lever.BuildPrompt();
        lever.RefreshSprite();

        return lever;
    }

    private void BuildPrompt()
    {
        // Mismos numeros que el cartel de la Puerta de Paga y del Cofre
        // (`PaidRoomDoor.BuildPromptLabel`), no otros parecidos: estos carteles
        // flotantes son un solo lenguaje y el jugador los lee como uno. Uno con
        // su propio tamanio se lee como de otro juego.
        GameObject obj = new GameObject("CartelDeLaPalanca");
        obj.transform.SetParent(transform, false);
        obj.transform.localPosition = new Vector3(0f, 0.6f, 0f);
        obj.transform.localScale = Vector3.one * 0.08f;

        prompt = obj.AddComponent<TextMesh>();
        prompt.text = "";
        prompt.color = Color.white;
        prompt.fontSize = 24;
        prompt.anchor = TextAnchor.LowerCenter;
        prompt.alignment = TextAlignment.Center;

        MeshRenderer renderer = obj.GetComponent<MeshRenderer>();
        if (renderer != null) renderer.sortingOrder = 10;
    }

    private void Update()
    {
        if (grate == null)
        {
            Destroy(gameObject);
            return;
        }

        if (player == null)
        {
            GameObject found = GameObject.FindWithTag("Player");
            if (found != null) player = found.transform;
            if (player == null) return;
        }

        bool inRange = Vector2.Distance(transform.position, player.position) <= interactRange;

        UpdatePrompt(inRange);

        if (SaveSlotPanel.IsNamingRun || !inRange || !Input.GetKeyDown(interactKey)
            || BookshelfArchive.BlocksOtherInteractKeyActions || EnergyCenterShop.AnyOpen) return;

        BookshelfArchive.ConsumeInteractKey();
        Use();
    }

    /// <summary>Lo que dice la palanca según en qué estado está.
    ///
    /// Dos mensajes distintos, y la diferencia importa: bajarla es gratis y
    /// volver a levantarla cuesta. Si los dos dijeran lo mismo, el jugador no
    /// sabría cuándo le van a cobrar.
    ///
    /// El precio va escrito en el cartel y no en un aviso aparte porque es la
    /// unica forma de que lo lea ANTES de apretar. Y dice "monedas" como el
    /// Cofre y la Puerta de Paga — misma palabra para la misma cosa.</summary>
    private void UpdatePrompt(bool inRange)
    {
        if (prompt == null) return;

        if (!inRange)
        {
            prompt.text = "";
            return;
        }

        if (grate.IsRaised)
        {
            prompt.text = "Bajar reja";
            return;
        }

        // Solo cuesta si hay que REPARARLA. Bajada a mano vuelve a subir
        // gratis, con los golpes que ya traia.
        prompt.text = grate.NeedsRepair
            ? $"Reparar reja ({grate.RaiseCost} monedas)"
            : "Levantar reja";
    }

    private void Use()
    {
        if (grate.IsRaised)
        {
            grate.Lower();
            RefreshSprite();
            return;
        }

        // SOLO SE COBRA LA REPARACION.
        //
        // Antes cobraba siempre, y eso rompia la trampa entera: la palanca
        // existe para bajar la reja y pasar, o para que dejen de pegarle, y
        // volver a subirla despues. Cobrar esos 40 cada vez convertia el gesto
        // normal de usarla en un gasto, asi que la jugada optima pasaba a ser
        // no tocarla nunca — o sea, no usar la mitad de la trampa.
        //
        // Lo que se paga es el destrozo: cuando se la tiraron, levantarla es
        // reponerla entera.
        if (grate.NeedsRepair && !Currency.TrySpend(grate.RaiseCost))
        {
            AbilityUnlockBanner.Alert("NO TE ALCANZA",
                $"Reparar la reja cuesta {grate.RaiseCost} monedas");
            return;
        }

        grate.Raise();
        RefreshSprite();
    }

    private void RefreshSprite()
    {
        if (spriteRenderer == null) return;

        spriteRenderer.sprite = grate != null && grate.IsRaised
            ? IronGrateSpriteFactory.LeverPulled
            : IronGrateSpriteFactory.Lever;
    }
}
