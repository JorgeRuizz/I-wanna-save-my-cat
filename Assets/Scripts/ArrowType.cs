/// <summary>
/// Los valores numéricos importan: se usan para mapear botones de "equipar"
/// en la UI (Button.OnClick → PlayerAttack.SelectArrowType(int)) sin necesitar
/// que Unity sepa serializar un enum en un evento de botón.
/// </summary>
public enum ArrowType
{
    Normal = 0,
    Fuego = 1,
    Veneno = 2,
    Explosiva = 3,
    Rayo = 4,
    Hielo = 5,
    Perforante = 6,
    Viento = 7,
    Vortice = 8,

    /// <summary>Flecha de Luz: no mata, CONVIERTE. Todo enemigo que toque —de
    /// frente o con la explosion de luz del final— cambia de bando: curado al
    /// 100%, con el triple de estadisticas y peleando contra todo enemigo,
    /// Grietas incluidas (ver `GoblinAI.ConvertToAlly`).</summary>
    Luz = 9,

    /// <summary>Flecha de Telarana: atrapa al blanco (y a los enemigos
    /// pegados a el) en una telarana que lo deja a un quinto de velocidad
    /// unos 12 segundos. Pegarle al envuelto quema telarana y lo libera
    /// antes (ver `Arrow.PlantWeb`). Utilitaria: pega poco a proposito.</summary>
    Telarana = 10,
    Espejismo = 11
}
