using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Durante la gracia de reaparecer, el mago atraviesa enemigos.
///
/// ====================== EL PEDIDO ======================
///
/// (L3-06) "La inmunidad de respawn también debe dar efecto de fantasma que
/// puede atravesar a los enemigos, SOLO enemigos — objetos y paredes no —
/// esto porque a veces es mucho el caos y player se atora en rooms llenas de
/// enemigos; el objetivo es darle más respiro a estas situaciones y que
/// puedan salir de la room antes de que se les quite la inmunidad aun cuando
/// esté bloqueada por enemigos. Cuando se quita la inmunidad vuelve la
/// colisión normal."
///
/// Hacía falta: `RespawnImmunity` ya dejaba de recibir daño y dejaba de ser
/// elegible como objetivo, pero el CUERPO seguía chocando. Un mago que
/// reaparece en el medio de ocho goblins gasta la gracia entera empujando.
///
/// ====================== POR COLLIDER, NO POR CAPA ======================
///
/// `Physics2D.IgnoreLayerCollision` es una línea y es lo que ya usa
/// `GoblinAI` para que los enemigos no se empujen entre sí (capa 9 contra
/// sí misma). Acá no sirve: el mago está en la capa 0 (Default), que
/// comparte con cosas que no son él. Apagar "Default contra Goblin"
/// apagaría también esas, y es global — si dos cosas lo pidieran a la vez,
/// la primera en soltar lo soltaría para las dos.
///
/// Así que se apagan los pares UNO POR UNO, y se anota cuáles: al terminar
/// se devuelven exactamente esos. Es el mismo recaudo que toma `Arrow`
/// cuando ignora a quien la disparó y lo deshace al soltarla.
///
/// ====================== Y SE REFRESCA ======================
///
/// Porque durante la gracia siguen naciendo enemigos. Cada medio segundo se
/// vuelve a barrer: los nuevos entran, y los que ya estaban no se tocan
/// (`IgnoreCollision` es idempotente).
///
/// LAS PAREDES, LOS OBJETOS Y LOS HUECOS NO SE TOCAN: el barrido filtra por
/// la capa de los enemigos y nada más. El pedido es explícito en eso.
/// </summary>
public class RespawnGhostPass : MonoBehaviour
{
    /// <summary>La capa de los enemigos. Es la misma que `GoblinAI` ya usa
    /// para que no se empujen entre ellos; vive acá como nombre y no como
    /// número suelto.</summary>
    private const int EnemyLayer = 9;

    /// <summary>Cada cuánto se vuelve a barrer, para que los enemigos que
    /// nacen durante la gracia también se atraviesen.</summary>
    private const float RefreshSeconds = 0.5f;

    /// <summary>Hasta dónde se mira. Generoso: con la pantalla llena, lo que
    /// importa es poder salir de la sala, no esquivar al de al lado.</summary>
    private const float Reach = 14f;

    private static readonly Collider2D[] buffer = new Collider2D[64];

    private Collider2D body;
    private readonly List<Collider2D> ignored = new List<Collider2D>();
    private float refreshTimer;

    /// <summary>Lo prende. No hace nada si no es el mago: la gracia del
    /// Centro no lo vuelve fantasma — el Centro no camina.</summary>
    public static void Begin(GameObject who)
    {
        if (who == null || !who.CompareTag("Player")) return;

        RespawnGhostPass pass = who.GetComponent<RespawnGhostPass>();
        if (pass == null) pass = who.AddComponent<RespawnGhostPass>();

        pass.refreshTimer = 0f;
        pass.enabled = true;
    }

    /// <summary>Lo apaga y devuelve TODAS las colisiones que apagó.</summary>
    public static void End(GameObject who)
    {
        if (who == null) return;

        RespawnGhostPass pass = who.GetComponent<RespawnGhostPass>();
        if (pass != null) pass.Restore();
    }

    private void Awake()
    {
        body = GetComponent<Collider2D>();
        if (body == null) body = GetComponentInChildren<Collider2D>();
    }

    private void Update()
    {
        if (body == null) return;

        refreshTimer -= Time.deltaTime;
        if (refreshTimer > 0f) return;

        refreshTimer = RefreshSeconds;

        int count = Physics2D.OverlapCircleNonAlloc(transform.position, Reach,
            buffer, 1 << EnemyLayer);

        for (int i = 0; i < count; i++)
        {
            Collider2D other = buffer[i];
            buffer[i] = null;

            // Los disparadores no empujan a nadie: no hay nada que apagar, y
            // apagarlos rompería lo que SÍ tienen que detectar.
            if (other == null || other.isTrigger || other == body) continue;
            if (ignored.Contains(other)) continue;

            Physics2D.IgnoreCollision(body, other, true);
            ignored.Add(other);
        }
    }

    /// <summary>Devuelve la colisión de todo lo que se apagó.
    ///
    /// Se recorre la lista propia y no se vuelve a barrer el mapa: un enemigo
    /// que se fue de rango durante la gracia igual tiene que recuperar su
    /// colisión, y un barrido nuevo no lo encontraría.</summary>
    private void Restore()
    {
        for (int i = 0; i < ignored.Count; i++)
        {
            if (ignored[i] == null || body == null) continue;

            Physics2D.IgnoreCollision(body, ignored[i], false);
        }

        ignored.Clear();
        enabled = false;
    }

    /// <summary>Red de seguridad. Un mago que queda atravesando enemigos para
    /// siempre es peor que el atasco que esto vino a resolver.</summary>
    private void OnDisable()
    {
        Restore();
    }
}
