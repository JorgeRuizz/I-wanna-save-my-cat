using UnityEngine;
using UnityEngine.SceneManagement;

public class RestartOnKey : MonoBehaviour
{
    [SerializeField] private KeyCode restartKey = KeyCode.R;

    private void Update()
    {
        if (SaveSlotPanel.IsNamingRun || !Input.GetKeyDown(restartKey)) return;

        // ====================== LA R NO REINICIA MIENTRAS SE COLOCA UNA TRAMPA ======================
        //
        // Es la MISMA tecla que gira el Cañón (ver `TrapPlacer.rotateKey`), y
        // las dos se disparaban a la vez: el jugador giraba el cañón y el
        // nivel se reiniciaba debajo suyo. De las dos acciones, la que tiene
        // arreglo es esta — reiniciar es irreversible y girar no, así que en
        // caso de duda gana girar.
        //
        // SOLO SE CALLA EN ESE CONTEXTO. Fuera de la colocación, la R reinicia
        // como siempre: lo que se quita es el solapamiento, no el atajo.
        //
        // Se le pregunta a `TrapPlacer` y no se guarda una bandera propia
        // porque quien sabe si hay algo a medio colocar es el colocador, y una
        // copia de ese estado acá sería una copia que algún día se desfasa.
        if (TrapPlacer.IsPlacing) return;

        // ============ CON UN MINIJUEGO ABIERTO, LA R ES SUYA ============
        //
        // Reporte: "minijuegos abiertos al presionar R deben reiniciar
        // minijuego, no gameplay real".
        //
        // Y no es solo que reiniciara lo que no debia: recargar la escena
        // mientras se juega un desafio del libro TIRA LA PARTIDA ENTERA por
        // querer repetir un desafio. De las dos lecturas de la tecla, la que
        // el jugador quiere decir ahi es obvia.
        //
        // Se le pregunta a `BookMiniGameRuntime`, que es quien sabe cual de
        // los cinco esta vivo, igual que para pausarlo. Si contesta que si,
        // la recarga no pasa.
        if (BookMiniGameRuntime.RestartLive()) return;

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
