using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Esconde el HUD del juego mientras hay un minijuego, una apuesta o un panel
/// modal abierto, y lo devuelve tal cual estaba al cerrarlo.
///
/// ====================== SOLO DEVUELVE LO QUE APAGO ======================
///
/// Es la regla de todo este archivo. Se guarda la lista EXACTA de lo que se
/// apago, y al volver se prende solo eso. Lo que ya estaba apagado por otro
/// motivo —la tienda cerrada, un panel que su dueño esconde— no se toca ni al
/// ir ni al volver.
///
/// Sin esa regla, cerrar el libro "restaurando el HUD" prenderia la tienda y
/// el menu de pausa de golpe, que es peor que el problema que vino a resolver.
///
/// ====================== QUE SE DEJA PRENDIDO ======================
///
/// - La ventana que se pasó como `keep`: puede ser la página del minijuego o
///   uno de los paneles modales de trampas.
///
/// - Lo que nazca DESPUES de esconder. La vista previa del jugador
///   (`PlayerPreviewWindow`) se abre justo despues en
///   `AbilityBookWindow.Build`, asi que nunca entra en la lista — no hace
///   falta ninguna excepcion escrita para ella, alcanza con el orden.
///
/// ====================== LO QUE ESTE ARCHIVO NO TOCA ======================
///
/// LA TIRA DE HABILIDADES. En un minijuego se mantiene el comportamiento
/// existente: se corre fuera de pantalla porque cada habilidad administra sus
/// filas. `HideForModal`, en cambio, la apaga junto con todo el HUD y solo se
/// usa cuando un panel pausado debe quedar como la única interfaz visible.
///
/// EL MINIMAPA Y LA BARRA RAPIDA DE TIENDA. Ya se esconden solos cuando el
/// libro esta abierto (`Minimap`, `QuickShopBar`): preguntan por
/// `AbilityBookWindow.IsOpen` en su propio `Update`. Apagarlos ademas desde
/// aca significaria que al volver habria dos sistemas decidiendo si se ven.
///
/// ====================== Y EL MUNDO SIGUE ANDANDO ======================
///
/// Esto apaga DIBUJOS, nada mas. No toca `Time.timeScale`, no desactiva al
/// jugador ni a los enemigos y no toca el sistema de daño. Cada ventana decide
/// aparte si deja correr el juego: el libro sigue en vivo, mientras que la
/// mesa de apuesta pausa el tiempo.
/// </summary>
public static class GameplayHudHider
{
    /// <summary>Lo que apagamos NOSOTROS. Vacia cuando el HUD esta a la
    /// vista.</summary>
    private static readonly List<GameObject> hidden = new List<GameObject>();
    private sealed class HiddenGroup
    {
        public CanvasGroup Group;
        public float Alpha;
        public bool Interactable;
        public bool BlocksRaycasts;
    }
    private static readonly List<HiddenGroup> hiddenGroups = new List<HiddenGroup>();
    public static bool IsHidden => hidden.Count > 0 || hiddenGroups.Count > 0;

    /// <summary>Como terminan los nombres de las filas de la tira de
    /// habilidades. La ocultación normal las deja a su sistema; la variante
    /// modal sí las incluye.</summary>
    private const string AbilityRowSuffix = "Hud Row";

    /// <summary>Quien pidio el escondite actual. `null` es el libro y la
    /// apuesta, que son los que ya lo usaban.
    ///
    /// ====================== POR QUE HAY QUE SABER DE QUIEN ES ======================
    ///
    /// Ahora hay DOS cosas que esconden el HUD: el minijuego (desde siempre)
    /// y el menu de pausa. Pueden pasar las dos a la vez — se abre un libro y
    /// despues se pulsa pausa — y sin duenio el que cierre primero devolveria
    /// el HUD entero por encima del que sigue abierto.
    ///
    /// La regla es simple: solo lo devuelve quien lo escondio. El segundo que
    /// llega no esconde nada (ya esta escondido) y tampoco puede devolverlo.</summary>
    private static object owner;

    /// <summary>Apaga el HUD del juego. `keep` es lo que no hay que tocar —
    /// la ventana del minijuego, que ya existe cuando esto corre.</summary>
    public static void Hide(GameObject keep)
    {
        Hide(keep, null);
    }

    public static void Hide(GameObject keep, object requester,
        params GameObject[] alsoKeep)
    {
        HideInternal(keep, requester, false, alsoKeep);
    }

    /// <summary>Deja visible solo un panel modal y aparta también la tira de
    /// habilidades. Descarta los avisos que estaban flotando para que no
    /// reaparezcan al cerrar la interfaz.</summary>
    public static void HideForModal(GameObject keep, object requester)
    {
        AbilityUnlockBanner.DismissForShop();
        OverlaySpeechBubble.DismissForShop();
        RisingPhrase.DismissForShop();
        HideInternal(keep, requester, true, null);
    }

    public static void HideForMenu(GameObject keep, object requester, params GameObject[] alsoKeep)
    {
        HideInternal(keep, requester, true, alsoKeep);
    }

    private static void HideInternal(GameObject keep, object requester,
        bool hideAbilityRows, GameObject[] alsoKeep)
    {
        // Si ya estaba escondido, no se vuelve a esconder: la lista de lo
        // apagado es de la PRIMERA vez, y pisarla perderia el estado original.
        if (IsHidden) return;

        owner = requester;

        GameObject canvasObj = GameObject.Find("Canvas");
        if (canvasObj == null) return;

        Transform canvas = canvasObj.transform;

        for (int i = 0; i < canvas.childCount; i++)
            HideBranch(canvas.GetChild(i), keep, alsoKeep, hideAbilityRows);

        // Los controles táctiles viven en otro Canvas. Al abrir un menú
        // también deben desaparecer y dejar pasar los clics del menú.
        if (hideAbilityRows)
        {
            GameObject touchCanvas = GameObject.Find("CanvasControlesTactiles");
            if (touchCanvas != null
                && !ContainsKeptObject(touchCanvas, keep, alsoKeep)
                && !IsExactKeep(touchCanvas, keep, alsoKeep))
                HideGroup(touchCanvas);
        }

        CurseStatusWindow.RefreshForHudState();
    }

    private static void HideBranch(Transform branch, GameObject keep,
        GameObject[] alsoKeep, bool hideAbilityRows)
    {
        if (branch == null || !branch.gameObject.activeSelf) return;

        GameObject candidate = branch.gameObject;
        if (IsExactKeep(candidate, keep, alsoKeep)) return;

        // Si el menú está anidado dentro de un contenedor, conserva el camino
        // hacia él pero oculta sus hermanos para que el resto del HUD tampoco
        // quede visible.
        if (ContainsKeptObject(candidate, keep, alsoKeep))
        {
            for (int i = 0; i < branch.childCount; i++)
                HideBranch(branch.GetChild(i), keep, alsoKeep, hideAbilityRows);
            return;
        }

        if (!hideAbilityRows && candidate.name.EndsWith(AbilityRowSuffix)) return;

        // Shop y el layout del menú viven en el HUD antiguo. Sus controladores
        // deben seguir activos mientras el menú está abierto.
        if (candidate.GetComponentInChildren<Shop>(true) != null
            || candidate.GetComponentInChildren<MenuPanelUI>(true) != null)
        {
            HideGroup(candidate);
            return;
        }
        candidate.SetActive(false);
        hidden.Add(candidate);
    }

    private static void HideGroup(GameObject candidate)
    {
        CanvasGroup group = candidate.GetComponent<CanvasGroup>();
        if (group == null) group = candidate.AddComponent<CanvasGroup>();
        hiddenGroups.Add(new HiddenGroup { Group = group, Alpha = group.alpha,
            Interactable = group.interactable, BlocksRaycasts = group.blocksRaycasts });
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
    }

    private static bool IsExactKeep(GameObject candidate, GameObject keep,
        GameObject[] alsoKeep)
    {
        if (candidate == keep) return true;
        if (alsoKeep == null) return false;
        for (int i = 0; i < alsoKeep.Length; i++)
        {
            if (candidate == alsoKeep[i]) return true;
        }

        return false;
    }

    private static bool ContainsKeptObject(GameObject candidate, GameObject keep,
        GameObject[] alsoKeep)
    {
        if (keep != null && keep.transform.IsChildOf(candidate.transform)) return true;
        if (alsoKeep == null) return false;

        for (int i = 0; i < alsoKeep.Length; i++)
        {
            if (alsoKeep[i] != null && alsoKeep[i].transform.IsChildOf(candidate.transform))
                return true;
        }

        return false;
    }

    /// <summary>"Este ya no quiere volver": lo saca de la lista de lo que
    /// hay que devolver.
    ///
    /// ====================== EL CARTEL QUE RESUCITABA ======================
    ///
    /// Este escondite apaga los hijos del Canvas y los anota para prenderlos
    /// de vuelta al cerrar el panel. Funciona mientras lo escondido siga
    /// queriendo estar visible — y hay cosas que NO.
    ///
    /// El caso reportado: sale el cartel "LA MARCA SE APAGO", que dura unos
    /// segundos y se apaga solo. Si en esos segundos se abre el menu o un
    /// libro, el escondite lo apaga y lo anota. La corrutina del cartel
    /// sigue corriendo igual (vive en otro objeto, con tiempo sin escalar),
    /// cumple su tiempo y hace su `SetActive(false)`... sobre algo que ya
    /// estaba apagado. Y al cerrar el panel, `Show` lo PRENDE: el cartel
    /// vuelve a pantalla ya muerto, sin nadie que lo apague nunca mas.
    ///
    /// Quien se apaga por su cuenta mientras esta escondido avisa por aca.
    /// No alcanzaba con que `Show` mirara `activeSelf`: justamente lo tiene
    /// en false porque lo apago el escondite.</summary>
    public static void Forget(GameObject what)
    {
        if (what == null) return;

        hidden.Remove(what);
    }

    /// <summary>Lo devuelve. Seguro de llamar de mas: si no hay nada anotado,
    /// no hace nada.</summary>
    public static void Show()
    {
        Show(null);
    }

    public static void Show(object requester)
    {
        // Solo lo devuelve quien lo escondio (ver `owner`).
        if (IsHidden && !ReferenceEquals(owner, requester)) return;
        foreach (HiddenGroup entry in hiddenGroups)
        {
            if (entry.Group == null) continue;
            entry.Group.alpha = entry.Alpha;
            entry.Group.interactable = entry.Interactable;
            entry.Group.blocksRaycasts = entry.BlocksRaycasts;
        }
        hiddenGroups.Clear();

        for (int i = 0; i < hidden.Count; i++)
        {
            // Pudo haberse destruido mientras tanto (una recarga de escena, un
            // panel que su dueño borro). No es un error: simplemente ya no hay
            // nada que devolver.
            if (hidden[i] != null) hidden[i].SetActive(true);
        }

        hidden.Clear();
        owner = null;
        CurseStatusWindow.RefreshForHudState();
    }
}
