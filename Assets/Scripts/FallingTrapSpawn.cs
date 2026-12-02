using UnityEngine;

/// <summary>
/// Efecto puramente visual para algo que un goblin acaba de soltar al morir
/// (ver `GoblinAI.TryDropDeathTrap` para las trampas de la habilidad
/// "Trampas al Morir", y `GoblinAI.TryDropCrate` para las cajas rompibles):
/// en vez de aparecer de golpe ya parado en el piso, "cae" desde arriba con
/// una aceleración tipo gravedad hasta su posición final (que ya viene
/// calculada y encajada en el centro de una celda caminable del Tilemap, ver
/// `GridPathfinder.FindNearestWalkable`) — mientras cae, deja sin efecto el
/// collider (para que no pueda lastimar/recibir daño todavía) y, si lo que
/// cayó es una trampa de Pinchos, también su comportamiento (`Spike`) — las
/// cajas no tienen un componente así que apagar, así que ese chequeo
/// simplemente no encuentra nada y no hace nada. Al aterrizar levanta una
/// nube de polvo (reusando `ArrowFx.Burst`, igual que el resto de los
/// efectos del juego).
/// </summary>
public class FallingTrapSpawn : MonoBehaviour
{
    private Vector3 startPos;
    private Vector3 finalPos;
    private float duration;
    private float timer;
    private Color dustColor;
    private Collider2D col;
    private Behaviour trapBehaviour;

    public void Setup(float fallHeight, float fallDuration, Color impactDustColor)
    {
        finalPos = transform.position;
        startPos = finalPos + new Vector3(0f, fallHeight, 0f);
        transform.position = startPos;
        duration = Mathf.Max(0.05f, fallDuration);
        dustColor = impactDustColor;

        col = GetComponent<Collider2D>();
        trapBehaviour = GetComponent<Spike>();

        if (col != null) col.enabled = false;
        if (trapBehaviour != null) trapBehaviour.enabled = false;
    }

    private void Update()
    {
        timer += Time.deltaTime;
        float t = Mathf.Clamp01(timer / duration);
        float eased = t * t; // acelera con el tiempo, como una caída real

        transform.position = Vector3.Lerp(startPos, finalPos, eased);

        if (t >= 1f)
        {
            transform.position = finalPos;
            ArrowFx.Burst(finalPos, 10, dustColor, 0.12f, 0.3f, 0.25f);

            if (col != null) col.enabled = true;
            if (trapBehaviour != null) trapBehaviour.enabled = true;

            Destroy(this);
        }
    }
}
