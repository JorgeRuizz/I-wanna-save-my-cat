using System.Collections.Generic;
using UnityEngine;

public enum RiftCurseKind
{
    CamaraInvertida = 0,
    ControlesInvertidos = 1,
    SinMejoras = 2,
    PasoBorracho = 3,
    Empequenecido = 4,
    LavaCreciente = 5,
    FantasmasLadrones = 6,

    /// <summary>Se le suelta la lengua: dice frases de palabras tapadas y
    /// cada una le cuesta salud (ver `LooseTongueCurse`).</summary>
    LenguaDesatada = 7,

    /// <summary>Lo deja siendo su propia silueta: puede todo, pero pega menos
    /// (ver `ShadowFormCurse`).</summary>
    SombraPropia = 8, Orfeo=9,Midas=10,Delator=11,
}
static class RiftCurse{ public const float SpeedMultiplier=.62f; }