using UnityEngine;

/// <summary>
/// Cómo queda la pantalla mientras el Menú está abierto.
///
/// ====================== SON DOS TAREAS Y TIENEN CONDICIONES DISTINTAS ======================
///
/// 1. EL HUD DE ARRIBA A LA IZQUIERDA SE VA, siempre que haya menú. No se
///    puede usar con el menú adelante, y encimado es ruido.
/// 2. EL MENU SE MUDA DE CANVAS, pero solo con el cristal roto: sin
///    post-proceso del que escaparse no hay nada que mudar.
///
/// Antes las dos colgaban de la condición 2, así que el HUD solo se escondía
/// con el espejo roto — que es el caso raro. Esta clase se llamaba
/// `ShatteredMenuLayout` por eso.
///
/// ====================== ESTO REEMPLAZA UNA SOLUCIÓN PEOR ======================
///
/// El primer intento apagaba el efecto del espejo entero mientras hubiera una
/// ventana abierta. Resolvía el problema —el menú salía legible— pero
/// tirando abajo la mitad de la escena: el cristal roto desaparecía de golpe
/// y volvía al cerrar, y el jugador perdía de vista lo que está tratando de
/// arreglar justo cuando mira sus estadísticas.
///
/// Lo que hacía falta no era apagar el vidrio: era sacar al MENÚ de adentro
/// del vidrio.
///
/// ====================== SE MUDA DE CANVAS ======================
///
/// Y es la única forma. El menú vive en el Canvas del juego, que está en
/// Screen Space - Camera: todo lo que cuelga de ahí lo dibuja la cámara y el
/// post-proceso lo agarra. No hay ajuste de orden ni de capa que lo salve —
/// mientras siga colgado de ese Canvas, sale partido en pedazos.
///
/// Así que mientras esté abierto se lo cuelga de un Canvas en Overlay (ver
/// `TopmostCanvas.Order.Menu`), que se compone DESPUÉS de la cámara. Al
/// cerrarse vuelve a su padre y a su lugar exacto en la lista de hermanos.
///
/// LA ESCALA SE COPIA, y sin eso la mudanza no sirve: el Canvas del juego
/// está en `ConstantPixelSize` y los de `TopmostCanvas` en
/// `ScaleWithScreenSize`. Un panel armado para uno y colgado del otro sale de
/// otro tamaño y en otro lugar.
///
/// ====================== Y EL HUD DE ARRIBA SE VA ======================
///
/// La vida, la energía, la ronda, la munición y la tira de habilidades
/// (pedido así). Con el menú adelante no se pueden usar, y detrás del cristal
/// roto se ven borrosas y corridas: son ruido en una pantalla que ya tiene
/// bastante. Lo que queda atrás es el mundo con su vidrio, que es justo lo
/// que vale la pena seguir viendo.
/// </summary>
public class MenuScreenLayout : MonoBehaviour
{
    // ====================== SE ESCONDE TODO, NO UNA LISTA ======================
    //
    // Antes esto apagaba dos objetos por nombre, "TopHud" y
    // "SwitchableAbilitiesHud". Funcionaba hasta que faltaba uno, y faltaban
    // varios: las flechas, el retrato, el reloj, la ventana de la próxima
    // ronda y las barras de las maldiciones activas seguían encima del menú.
    // Agregar cinco nombres más a la lista solo habría movido el problema al
    // sexto que alguien agregue.
    //
    // Así que se reusa `GameplayHudHider`, que ya existía para el minijuego y
    // hace exactamente lo que hace falta: apaga TODO hijo del Canvas y se
    // acuerda de qué apagó él para devolver solo eso. Lo que ya estaba
    // apagado por otro motivo no se toca ni al ir ni al volver.
    //
    // LA LISTA DE OBJETIVOS igual se esconde sola (ver
    // `LevelObjectivesPanel`): ese panel ya decide su propia visibilidad y un
    // segundo dueño tocándole el `SetActive` lo haría reaparecer en mitad de
    // la intro del nivel. Acá no molesta — el escondedor saltea lo que ya
    // está apagado.

    private Transform menu;
    private Transform originalParent;
    private int originalSiblingIndex;
    private bool moved;
    private bool hudHidden;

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
        if (FindObjectOfType<MenuScreenLayout>() != null) return;

        new GameObject("DisposicionConMenuAbierto").AddComponent<MenuScreenLayout>();
    }

    private void Update()
    {
        // ---- el HUD: con menú, no está ----
        //
        // SOLO EN EL CAMBIO. Esconder recorre todos los hijos del Canvas y
        // devolver recorre la lista de lo apagado; la condición en cambio se
        // evalúa cada cuadro, así que sin esta guarda serían dos barridos
        // completos sesenta veces por segundo para no cambiar nada.
        //
        // El campo es de instancia y no estático a propósito: este objeto se
        // destruye y se vuelve a crear en cada escena (ver `InstallNow`), y
        // el HUD nace visible. Un estático sobreviviría a la escena y
        // quedaría mintiendo sobre un HUD que ya no es el mismo.
        bool hideHud = FullScreenPanels.MenuOpen;
        if (hideHud != hudHidden)
        {
            if (hideHud) GameplayHudHider.Hide(FindMenuRoot(), this);
            else GameplayHudHider.Show(this);

            hudHidden = hideHud;
        }

        // ---- la mudanza: solo con el cristal roto ----
        //
        // Sin él no hay post-proceso del que escaparse y el menú se queda
        // donde siempre estuvo.
        bool shouldMove = MirrorShatterEffect.Active && FullScreenPanels.AnyOpen;

        if (shouldMove == moved) return;

        if (shouldMove) MoveOut();
        else MoveBack();
    }

    private void MoveOut()
    {
        if (menu == null) menu = FindMenu();
        if (menu == null) return;

        Canvas canvas = TopmostCanvas.GetMatchingGameCanvas(
            "CanvasMenuSobreCristal", TopmostCanvas.Order.Menu);
        if (canvas == null) return;

        // SE GUARDA DÓNDE ESTABA, padre y posición entre hermanos. Volver al
        // padre sin volver al mismo lugar de la lista lo dejaría dibujándose
        // por encima o por debajo de lo que antes tenía al lado.
        originalParent = menu.parent;
        originalSiblingIndex = menu.GetSiblingIndex();

        // `false` mantiene las coordenadas LOCALES, que es lo correcto para
        // interfaz: el panel está anclado al centro de su Canvas y los dos
        // Canvas cubren la pantalla igual. Con `true` Unity intentaría
        // conservar la posición de mundo y lo movería de lugar.
        menu.SetParent(canvas.transform, false);
        moved = true;
    }

    private void MoveBack()
    {
        if (menu != null && originalParent != null)
        {
            menu.SetParent(originalParent, false);
            menu.SetSiblingIndex(originalSiblingIndex);
        }

        moved = false;
    }

    private static Transform FindMenu()
    {
        GameObject canvasObject = GameObject.Find("Canvas");
        if (canvasObject == null) return null;

        return FindDeep(canvasObject.transform, "MenuPanel");
    }

    /// <summary>El panel del menú, que es lo único que NO hay que apagar.
    ///
    /// Con el cristal roto el menú vive mudado a otro Canvas (ver `MoveOut`),
    /// así que ni siquiera es hijo del Canvas del juego y el escondedor no lo
    /// tocaría igual. Se lo pasa de todos modos: depender de que esté mudado
    /// sería depender de que el espejo esté roto.</summary>
    private GameObject FindMenuRoot()
    {
        if (menu == null) menu = FindMenu();

        return menu != null ? menu.gameObject : null;
    }

    private static Transform FindDeep(Transform root, string name)
    {
        if (root.name == name) return root;

        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindDeep(root.GetChild(i), name);
            if (found != null) return found;
        }

        return null;
    }
}
