using UnityEngine;

/// <summary>
/// Trigger al FONDO del pasillo de salida (ver
/// `ProceduralLevelGenerator.CarveExitCorridor`): el jugador abre la puerta
/// en la boca del pasillo, lo recorre entero, y recién al llegar acá pasa de
/// nivel. Antes la puerta pasaba de nivel en el momento de abrirla; ahora
/// ella solo se destraba (`LevelExitDoor.EnableWalkThrough`) y el cambio de
/// escena lo dispara esto.
///
/// Se arma 100% por código desde el generador (no hace falta ningún Prefab
/// ni nada en el Editor), igual que el resto de lo que agrega el nivel
/// procedural.
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class LevelExitTrigger : MonoBehaviour
{
    [SerializeField] private LevelExitDoor door;
    [SerializeField] private string playerTag = "Player";

    public void Setup(LevelExitDoor exitDoor, Vector2 size)
    {
        door = exitDoor;

        BoxCollider2D box = GetComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = size;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (door == null || !other.CompareTag(playerTag)) return;

        door.Advance();
    }
}
