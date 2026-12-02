/// <summary>
/// Lo mínimo que GoblinAI necesita de "algo que anime" (`PlayAnim`/
/// `SetAnimSpeed`) — un Animator de Unity ya cumple esto por su cuenta (no
/// hace falta que implemente la interfaz, GoblinAI lo sigue usando directo
/// si está asignado). Esta interfaz es para reemplazarlo cuando un enemigo
/// no tiene ningún Animator Controller armado y en cambio anima ciclando
/// sprites generados por código (ver `ProceduralSpriteAnimator`, usado por
/// la Serpiente).
/// </summary>
public interface IEnemyAnimator
{
    /// <summary>Mismos nombres de estado que ya usa GoblinAI con un
    /// Animator real: "Walk_Down", "Walk_Up", "Walk_Side", "Death_Down".</summary>
    void Play(string state);

    /// <summary>0 = pausado (ej. mientras ataca, parado quieto), 1 = normal.</summary>
    float Speed { set; }
}
