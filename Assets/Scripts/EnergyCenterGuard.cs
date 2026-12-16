using UnityEngine;

public class EnergyCenterGuard : MonoBehaviour
{
    internal const string PlayerDeathCause = "El Centro de Energia";

    [SerializeField] private Health playerHealth;
    [SerializeField] private string energyCenterTag = "EnergyCenter";

    private void Start()
    {
        foreach (GameObject center in GameObject.FindGameObjectsWithTag(energyCenterTag))
        {
            Health health = center.GetComponent<Health>();
            if (health != null) health.OnDied.AddListener(() => HandleCenterDied(health));
        }
    }

    private void HandleCenterDied(Health center)
    {
        if (playerHealth == null) return;

        // EN EL TECHO, PERDER EL CENTRO NO ES PERDER LA PARTIDA.
        //
        // Normalmente que el Centro muera ES que muere el jugador, y esta bien
        // que lo sea: es su compania y su objetivo a la vez. Pero el tutorial
        // termina pidiendole al jugador exactamente eso —que empuje el Centro
        // al agujero de salida para que baje antes que el (ver
        // `RooftopTutorial.SendTheCenterDown`)—, y ahi tirarlo es ACERTAR.
        //
        // Sin esta linea, hacer bien el ultimo ejercicio del tutorial
        // terminaba la partida con una pantalla de Game Over. Y equivocarse
        // tambien, porque mandarlo al agujero equivocado es la misma muerte.
        if (TutorialLevel.IsActive) return;

        // NI DURANTE LA PRESENTACION DEL NIVEL.
        //
        // La camara pasea por las Grietas y la puerta antes de darle el control
        // al jugador, y durante esos segundos el no puede hacer absolutamente
        // nada. Perder la partida ahi —por lo que sea que le haya pasado al
        // Centro— no es una derrota, es que el juego se termino solo.
        //
        // Esto aparecio de verdad: un Centro mal ubicado se caia a un hueco
        // durante la animacion de entrada, mataba al jugador, y respawnear
        // volvia a la misma escena con el mismo final. La causa de fondo ya
        // esta arreglada (ver `EnergyCenterEffects.Start`), pero la regla vale
        // igual por si mismo: durante la intro no se pierde.
        if (LevelIntroSequence.IsPlaying) return;

        RunStats.PendingDeathCauseSprite = center.LastDamageSourceSprite;

        // Marca de que la partida terminó por el Centro y no por un golpe al
        // jugador. Sin esto, el Game Over muestra el ícono de lo que destruyó
        // al Centro y se lee como "me mató ese goblin", aunque el jugador
        // estuviera lejos y sin un rasguño.
        // EL SPRITE SE PIDE AL COMPONENTE, NO AL RENDERER DE LA RAIZ.
        //
        // El renderer de la raiz tiene el sprite viejo del prefab y encima esta
        // APAGADO: lo que se ve de verdad se dibuja en un hijo (ver
        // EnergyCenterEffects.CoreSprite, que existe exactamente por esto). Al
        // agarrar el de la raiz, el resumen de "como perdiste" mostraba una
        // imagen que no es la del Centro que el jugador tuvo toda la partida.
        EnergyCenterEffects effects = center.GetComponent<EnergyCenterEffects>();

        Sprite portrait = effects != null ? effects.CoreSprite : null;

        if (portrait == null)
        {
            SpriteRenderer renderer = center.GetComponent<SpriteRenderer>();
            portrait = renderer != null ? renderer.sprite : null;
        }

        RunStats.MarkEnergyCenterDeath(portrait);

        // ES UNA REGLA, NO UN GOLPE: murio el Centro, se acabo la partida. Pasa
        // aunque el jugador acabe de reaparecer y este invulnerable.
        playerHealth.Kill(PlayerDeathCause, true);
    }
}
