using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// El botón de la daga del celular: vive en la esquina de abajo a la
/// derecha, y al pulsarlo tira el dagazo hacia el enemigo más cercano.
///
/// ====================== DEJO DE PERSEGUIR AL MAGO ======================
///
/// El pedido original decía "un botón siempre persiguiendo al player", y así
/// estaba: pegado a su derecha, cruzando la pantalla con él. Para ver dónde
/// iba a pegar era perfecto; para APRETARLO era lo peor posible — el botón
/// principal de ataque se movía mientras uno estiraba el pulgar, y con el
/// mago caminando hacia una esquina terminaba arriba a la izquierda, del
/// lado del otro pulgar.
///
/// Pedido nuevo: "poner el botón de daga en otra posición más cómoda para el
/// pulgar derecho". Un control se aprieta sin mirar, y eso pide que esté
/// siempre en el mismo sitio. Dónde, y qué se corrió para hacerle lugar,
/// está explicado en `MobileHudSpace`.
///
/// Y no se pierde nada al despegarlo del mago: la daga apunta sola al
/// enemigo más cercano (ver `PlayerMelee.RequestSwingAtNearestEnemy`), así
/// que el botón nunca tuvo que señalar a dónde.
///
/// ====================== SE ESCONDE CUANDO NO HAY A QUIEN PEGARLE ======================
///
/// Si no hay mago —murió, todavía no nació— el botón se va. Un control que
/// no hace nada apretado es peor que no estar: el jugador lo aprieta, no pasa
/// nada, y deja de confiar en él.
/// </summary>
public class MobileDaggerButton : MonoBehaviour
{
    /// <summary>El lado del botón sale de `MobileHudSpace`, que es quien
    /// también sabe cuánto hay que correr lo que vivía en esa esquina.</summary>
    private const float ButtonSize = MobileHudSpace.DaggerSize;

    private Transform player;
    private Canvas uiCanvas;
    private RectTransform canvasRect;
    private RectTransform rootRect;
    private PlayerMelee melee;

    public static GameObject Build(Transform parent, Canvas canvas)
    {
        GameObject obj = new GameObject("BotonMovilDaga",
            typeof(RectTransform), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);

        // ANCLADO A LA ESQUINA, no a una posición de pantalla calculada: el
        // botón tiene que caer en el mismo sitio en cualquier teléfono, y de
        // eso se encarga el ancla.
        RectTransform rect = (RectTransform)obj.transform;
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(1f, 0f);
        rect.sizeDelta = new Vector2(ButtonSize, ButtonSize);

        Image face = obj.GetComponent<Image>();
        face.color = new Color(0.14f, 0.13f, 0.18f, 0.6f);

        Outline outline = obj.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
        outline.effectDistance = new Vector2(1f, -1f);

        GameObject icon = new GameObject("Daga", typeof(RectTransform), typeof(Image));
        icon.transform.SetParent(obj.transform, false);

        RectTransform iconRect = (RectTransform)icon.transform;
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.sizeDelta = new Vector2(ButtonSize * 0.62f, ButtonSize * 0.62f);

        Image iconImage = icon.GetComponent<Image>();

        // ====================== EL MISMO DIBUJO QUE LA TIENDA ======================
        //
        // Pedido: homologar el diseño con el de la Tienda, y con el de
        // VELOCIDAD DE DAGA en particular. Acá había una silueta plana de
        // `QuickShopIconFactory.Blade`, que es de la familia de íconos que la
        // Tienda ya dejó de usar.
        //
        // Y es el de velocidad y no el de daño porque eso es lo que el botón
        // hace: los rastros naranjas dicen "dale, otra vez" — un botón que se
        // aprieta seguido, no una estadística.
        iconImage.sprite = ShopStatIconFactory.DaggerSpeed;
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;

        MobileDaggerButton button = obj.AddComponent<MobileDaggerButton>();
        button.uiCanvas = canvas;
        button.canvasRect = canvas != null ? (RectTransform)canvas.transform : null;
        button.rootRect = rect;

        obj.GetComponent<Button>().onClick.AddListener(button.Swing);

        return obj;
    }

    /// <summary>El dagazo, con la puntería del mundo y no del cursor. Ver
    /// `PlayerMelee.RequestSwingAtNearestEnemy`.</summary>
    private void Swing()
    {
        if (melee == null) return;

        melee.RequestSwingAtNearestEnemy();
    }

    private void LateUpdate()
    {
        // SE BUSCA HASTA ENCONTRAR, en vez de una sola vez: este botón se
        // construye al empezar la partida y el mago puede morir y volver, con
        // lo que su objeto cambia.
        if (player == null)
        {
            GameObject found = GameObject.FindGameObjectWithTag("Player");
            if (found == null)
            {
                if (gameObject.activeSelf) gameObject.SetActive(false);
                return;
            }

            player = found.transform;
            melee = found.GetComponent<PlayerMelee>();
        }

        // ====================== LA ESQUINA SE PRESTA ======================
        //
        // Mientras se coloca una trampa, esa misma esquina es la barra de
        // confirmar / girar / cancelar (ver `PlacementControlsBar`): se ancla
        // al mismo rincón y su botón de confirmar —el de más a la derecha, el
        // que el pulgar alcanza sin estirarse— cae justo debajo de la daga.
        //
        // Apretar confirmar y que salga un dagazo es peor que quedarse unos
        // segundos sin dagazo, así que la daga se aparta. Es lo mismo que
        // hace el gato del minimapa cuando la palanca le toma el sitio (ver
        // `CatCodexButton`).
        //
        // SE LE PREGUNTA A `PlacementControls` Y NO A LA BARRA porque la
        // oferta es la verdad: la barra también la lee de ahí, y así no hay
        // un tercer estado que pueda quedar desincronizado. Acepta la oferta
        // del cuadro anterior, así que no importa quién corra primero.
        if (PlacementControls.TryTake(out PlacementControls.Pending placing)
            && placing.Valid)
        {
            if (gameObject.activeSelf) gameObject.SetActive(false);
            return;
        }

        // CON EL MENU O LA TIENDA ABIERTOS, NO ESTA. Vive en un Canvas por
        // encima de todo (ver `WorldButtonGate`), asi que si no se esconde se
        // dibuja sobre la ventana.
        //
        // NO PREGUNTA POR EL ESPEJO, a diferencia de los botones que cuelgan
        // del mundo: este es un control fijo, y esconderlo porque el trozo de
        // SU esquina todavia no se reparo dejaria al jugador sin atacar
        // durante toda la reparacion.
        if (WorldButtonGate.Hidden)
        {
            if (gameObject.activeSelf) gameObject.SetActive(false);
            return;
        }

        if (!gameObject.activeSelf) gameObject.SetActive(true);
        if (rootRect == null) return;

        // El área segura por encima del margen: en un teléfono con barra de
        // gestos, la esquina de abajo a la derecha es justo donde el sistema
        // se queda con los toques.
        Vector2 insetBottom = SafeAreaInsets.BottomLeft(uiCanvas);
        Vector2 insetRight = SafeAreaInsets.TopRight(uiCanvas);

        rootRect.anchoredPosition = new Vector2(
            -(MobileHudSpace.DaggerMargin + insetRight.x),
            MobileHudSpace.DaggerMargin + insetBottom.y);
    }

}
