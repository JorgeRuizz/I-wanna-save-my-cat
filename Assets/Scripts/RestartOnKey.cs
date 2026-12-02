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

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
