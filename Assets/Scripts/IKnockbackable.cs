using UnityEngine;

/// <summary>
/// Cualquier cosa que pueda recibir un empujón (velocidad temporal aplicada
/// durante "duration" segundos) al recibir daño — hoy la implementan
/// `PlayerController`, `GoblinAI` y `EnergyCenterEffects`. `HitFeedback` la
/// usa para aplicar el empujón sin tener que conocer de antemano cada tipo
/// concreto que pueda llegar a necesitarlo (antes tenía un `if` a mano por
/// cada tipo — con esto, sumar un tipo nuevo es solo declarar la interfaz,
/// sin tocar HitFeedback).
/// </summary>
public interface IKnockbackable
{
    void ApplyKnockback(Vector2 velocity, float duration);
}
