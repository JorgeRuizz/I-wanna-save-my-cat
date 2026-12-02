using UnityEngine;

/// <summary>
/// La respuesta del enemigo a que el jugador se haya metido en la pared: la
/// nube grande de avalancha, una tras otra, hasta bajarlo. Ver `PLAN.md` 8.3.
///
/// POR QUÉ TIENE QUE EXISTIR. Sin esto, meterse en la pared sería una ventaja
/// gratis y permanente: nada alcanza al jugador y nada lo obliga a salir. Una
/// ventaja sin contrapartida deja de ser interesante al minuto — el jugador
/// hace lo mismo para siempre porque no hay motivo para hacer otra cosa.
///
/// LA AVALANCHA Y NO OTRO ATAQUE, y no es una elección estética: es el único
/// ataque del juego que **empuja**. Todo lo demás hace daño, y el daño no sirve
/// acá porque arriba de la pared el jugador no lo recibe. Lo que hace falta es
/// algo que lo MUEVA, y para eso ya existe exactamente la herramienta.
///
/// Los tres resultados posibles sirven igual: que lo devuelva al piso donde sí
/// lo alcanzan, que lo tire al vacío, o que lo tire a un hueco. Lo único que
/// importa es que la ventaja **no sea gratis ni permanente**.
///
/// Y DE PASO ES LA MITAD DE LA DEDUCCIÓN QUE REGALA TREPAR PAREDES. El jugador
/// aprende acá, a la fuerza, que una avalancha lo saca de la pared. El paso que
/// el juego premia es que se dé cuenta solo de que eso funciona **también al
/// revés** (ver `WallClimbProgress`). O sea que el castigo es, literalmente, la
/// pista.
/// </summary>
public static class WallRetaliation
{
    /// <summary>Cada cuánto cae otra. Corto a propósito: la idea es que
    /// insista hasta lograrlo, no que tire una y se resigne.</summary>
    private const float Interval = 5.5f;

    /// <summary>Lo que tarda la primera. No es inmediato: el jugador acaba de
    /// cerrar la ventana de error y merece un par de segundos para entender
    /// dónde está parado antes de que le caiga una montaña encima.</summary>
    private const float FirstDelay = 2.2f;

    private static Driver driver;

    public static void Begin()
    {
        if (driver != null) return;

        GameObject obj = new GameObject("RepresaliaDeLaPared");
        driver = obj.AddComponent<Driver>();
    }

    public static void End()
    {
        if (driver == null) return;

        Object.Destroy(driver.gameObject);
        driver = null;
    }

    private class Driver : MonoBehaviour
    {
        private float timer = FirstDelay;

        private void Update()
        {
            // Si el jugador ya bajó, esto se apaga solo — `WallWalkState.Exit`
            // llama a `End`, pero vale la pena no depender de eso: un driver
            // suelto tirando avalanchas para siempre sería bastante peor que
            // una avalancha de menos.
            if (!WallWalkState.IsActive)
            {
                End();
                return;
            }

            timer -= Time.deltaTime;
            if (timer > 0f) return;

            timer = Interval;

            // La nube se cuelga de la cámara y cae donde esté el jugador (ver
            // `AvalancheAttack.PositionCloud`), así que no hace falta apuntarla:
            // alcanza con lanzarla.
            AvalancheAttack.Launch(transform.position);
        }
    }
}
