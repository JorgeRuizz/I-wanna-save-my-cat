using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// «Ahora eres solo tu sombra»: la Grieta le saca el cuerpo al jugador y lo
/// deja siendo su propia silueta. Puede todo lo de siempre; lo unico que
/// pierde es parte del golpe.
///
/// ====================== UN SOLO LUGAR PARA EL DANIO ======================
///
/// La penalizacion se aplica dentro de `CritSystem.Roll` y en ningun otro
/// lado. No es casualidad: el comentario de esa clase ya declaraba que es
/// "el punto unico donde ... cualquier ataque del jugador pasa su daño por aca
/// antes de aplicarlo con Health.TakeDamage". Dieciocho sistemas la llaman —
/// la flecha, la daga, el boomerang, los meteoros, las hachas, los huesos—
/// asi que poner el multiplicador ahi lo hace valer para TODOS, manuales y
/// automaticos por igual, sin tocar ninguno.
///
/// Y, sobre todo, SIN PODER DUPLICARSE. Repartir el multiplicador por las
/// dieciocho habilidades habria sido dieciocho oportunidades de aplicarlo dos
/// veces o de olvidarlo en la proxima que se agregue; en un solo lugar, una
/// habilidad nueva lo hereda sola el dia que se escriba.
///
/// LO QUE QUEDA AFUERA, y hay que decirlo: `CritSystem` excluye a proposito el
/// daño por tiempo (veneno y fuego, ver su comentario). Esos tics siguen
/// pegando entero. Es la frontera que ya tenia el sistema y no se movio para
/// esto — moverla habria cambiado tambien como funcionan los criticos.
///
/// ====================== NO SE TOCA EL DANIO BASE ======================
///
/// El multiplicador se aplica al resultado de cada tirada y nada mas. No se
/// escribe ninguna estadistica, no se guarda nada en `PlayerProgress`, no hay
/// valor que restaurar: cuando `Active` vuelve a false, el mismo calculo da el
/// numero de siempre. Un modificador que no modifica nada permanente no puede
/// dejar residuos.
/// </summary>
public static class ShadowFormCurse
{
    /// <summary>Que fraccion del daño conserva la sombra, sin ninguna mejora
    /// de la habilidad Sombra comprada.
    ///
    /// ES LA CONFIGURACION DE ESTA MALDICION Y NO LA DEL CLON. `ShadowClone`
    /// tiene su propio 50% base con +10% por nivel (ver
    /// `ShadowClone.BaseDamageFraction`), y es otra cosa: ahi la sombra es una
    /// COPIA que pega aparte, y su mejora es el unico eje que tiene. Aca la
    /// sombra sos vos, con todo tu arsenal, y lo que se te saca es una mordida
    /// — el castigo tiene que doler sin volverte inutil.
    ///
    /// Reusar el 50% del clon habria hecho dos cosas mal: dejaria al jugador
    /// pegando la mitad durante una maldicion entera, y ataria dos progresiones
    /// distintas al mismo numero, de modo que tocar una romperia la otra.</summary>
    public const float BaseDamageFraction = 0.8f;

    /// <summary>Lo que suma cada nivel de la mejora Sombra, en puntos de
    /// porcentaje.
    ///
    /// CUATRO POR NIVEL PARA LLEGAR A VEINTE EN EL CINCO, que es el tope que
    /// se pidio exacto. `AbilityUpgradeRegistry.MaxLevel` ya vale 5, asi que
    /// el maximo sale de la cuenta y no de un `Mathf.Min` puesto a mano: si
    /// manana el tope de la Tienda cambiara, este numero es el que habria que
    /// revisar, y esta escrito aca al lado para que se vea.
    ///
    /// Con el 80% de base, el nivel 5 deja el 100%: la sombra pega igual que
    /// el cuerpo. Y si alguien subiera la base, el bonus la empuja por encima
    /// del 100% sin ningun tope — a proposito, es lo que se pidio.</summary>
    public const float DamageBonusPerLevel = 0.04f;

    /// <summary>Cuanto acorta la maldicion cada nivel de la mejora.
    ///
    /// El otro premio de mejorar la Sombra: la maldicion pesa menos Y dura
    /// menos. 8% por nivel deja el nivel 5 en poco mas de la mitad del tiempo.
    /// No llega a cero por nivel 5 a proposito: una mejora que CANCELA la
    /// maldicion deja de ser una mejora y pasa a ser un interruptor.</summary>
    public const float DurationReductionPerLevel = 0.08f;

    /// <summary>Si el jugador es su sombra ahora mismo.</summary>
    public static bool Active { get; private set; }

    private static ShadowForm form;

    /// <summary>El nivel de la mejora Sombra. Sale del mismo registro que usa
    /// la Tienda, asi que comprar un nivel se nota aca sin que nadie avise.
    /// </summary>
    private static int UpgradeLevel
    {
        get { return AbilityUpgradeRegistry.GetLevel(SpecialAbilityType.Sombra); }
    }

    /// <summary>Que fraccion del daño pega el jugador AHORA. Uno cuando la
    /// maldicion no esta activa, que es lo que la vuelve inofensiva fuera de
    /// su rato.</summary>
    public static float DamageMultiplier
    {
        get { return Active ? BaseDamageFraction + DamageBonusPerLevel * UpgradeLevel : 1f; }
    }

    /// <summary>Por cuanto se multiplica la duracion sorteada. Lo consulta
    /// `RiftCurse.RollDuration`.</summary>
    public static float DurationScale
    {
        get { return Mathf.Max(0.1f, 1f - DurationReductionPerLevel * UpgradeLevel); }
    }

    public static void Begin()
    {
        Active = true;

        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj == null) return;

        form = playerObj.GetComponent<ShadowForm>();
        if (form == null) form = playerObj.AddComponent<ShadowForm>();
    }

    public static void End()
    {
        Active = false;

        if (form != null)
        {
            form.Restore();
            form = null;
        }
    }
}

/// <summary>
/// El cuerpo del jugador vuelto silueta mientras dura la maldicion.
///
/// ESCRIBE EN `LateUpdate` Y SE ACUERDA DE LO QUE ESCRIBIO. Es el mismo
/// problema —y la misma solucion— que `RespawnImmunity`: el color del jugador
/// no es de nadie en exclusiva. El parpadeo al recibir un golpe, el fantasma
/// de la reaparicion y el tinte de los estados lo escriben en `Update`, asi
/// que oscurecer una vez al empezar lo pisaria el primer golpe que reciba.
///
/// Entonces se oscurece todos los cuadros, DESPUES que los demas, y se guarda
/// que valor se dejo. Si al cuadro siguiente el color no es ese, lo cambio su
/// dueño: ese pasa a ser la base nueva. Asi el jugador sigue parpadeando al
/// recibir daño, solo que en sombra.
///
/// Y AL TERMINAR SE DEVUELVE SOLO LO QUE SIGUE SIENDO NUESTRO. Si el color
/// actual no es el que escribimos, alguien lo cambio despues y manda el: pisar
/// su valor con una base vieja seria romperle su animacion. Misma regla que
/// en todo lo demas de este proyecto — devolver lo que uno toco, no lo que uno
/// cree que deberia ser.
///
/// ====================== NUESTRO ES EL RGB, EL ALFA ES DE OTRO ======================
///
/// Y ESO ERA UN DEFECTO, el que dejaba el arco —y al mago entero— oscuro para
/// siempre. Reporte: "cuidar de que no se mantenga el color negro cuando esta
/// maldito, que al recuperar los niveles de tension o perder la maldicion que
/// vuelva a ser color madera, que antes un bug dejaba al arco siempre
/// oscuro".
///
/// La causa es una pelea entre dos duenios del mismo campo. `RespawnImmunity`
/// hace parpadear al jugador mientras dura la gracia de reaparicion, y escribe
/// SOLO EL ALFA: deja el rgb como lo encuentra y compara solo el alfa, o sea
/// que esta bien hecho. Esta clase, en cambio, comparaba el COLOR ENTERO. Con
/// las dos corriendo a la vez —morir con la maldicion puesta es lo normal—
/// pasaba esto, cuadro a cuadro:
///
///   1. la sombra escribe (0.18, 0.18, 0.18, alfa de la base);
///   2. el parpadeo le cambia el ALFA;
///   3. la sombra ve un color distinto del que escribio, concluye "me lo
///      cambio el duenio" y toma ESE como base nueva — pero ese ya venia
///      oscurecido;
///   4. y lo vuelve a multiplicar por 0.18.
///
/// En cinco cuadros el cuerpo es negro puro, y lo peor no es eso: la base
/// guardada tambien quedo negra, asi que `Restore` "devuelve" el negro. De ahi
/// que al perder la maldicion el arco siguiera oscuro.
///
/// El arreglo es decir de quien es que: esta clase es duenia del RGB y de nada
/// mas. Compara rgb, escribe rgb, y el alfa lo deja pasar — el de AHORA, no el
/// que tenia la base. Asi el parpadeo sigue parpadeando, la sombra sigue
/// oscureciendo, y ninguno de los dos lee el trabajo del otro como un cambio
/// del duenio.
/// </summary>
public class ShadowForm : MonoBehaviour
{
    /// <summary>Cuanto se oscurece. No es negro puro: una silueta totalmente
    /// plana se pierde contra el piso oscuro y el jugador deja de encontrarse
    /// a si mismo, que es lo unico que esta maldicion NO puede hacer.</summary>
    /// <summary>Cuanto se oscurece. No es negro puro: una silueta totalmente
    /// plana se pierde contra el piso oscuro y el jugador deja de encontrarse
    /// a si mismo, que es lo unico que esta maldicion NO puede hacer.
    ///
    /// VOLVIO A SER PRIVADO. En el lote 9 se hizo publico para que el arco se
    /// tiñera con el mismo numero —"el arco negro con efecto de maldicion me
    /// gusta para usarlo siempre"— y eso se revirtio a pedido: el arco es de
    /// madera otra vez. Privado deja dicho que este factor es de la maldicion
    /// y de nadie mas.</summary>
    private const float DarkenFactor = 0.18f;

    private struct Shaded
    {
        public SpriteRenderer Renderer;
        public Color Base;
        public Color Written;
    }

    private readonly List<Shaded> shaded = new List<Shaded>();

    private static readonly List<SpriteRenderer> buffer = new List<SpriteRenderer>();

    private void LateUpdate()
    {
        GetComponentsInChildren(true, buffer);

        for (int i = 0; i < buffer.Count; i++)
        {
            SpriteRenderer renderer = buffer[i];

            // Los apagados se quedan apagados: no estan invisibles por culpa
            // de esto, y tocarlos los haria aparecer. Misma leccion que
            // `FogCloak` y `RespawnImmunity`.
            if (renderer == null || !renderer.enabled
                || renderer.GetComponent<BarIconTintExempt>() != null)
                continue;

            Apply(renderer);
        }
    }

    private void Apply(SpriteRenderer renderer)
    {
        int index = IndexOf(renderer);
        Color current = renderer.color;

        if (index < 0)
        {
            shaded.Add(new Shaded { Renderer = renderer, Base = current, Written = current });
            index = shaded.Count - 1;
        }

        Shaded entry = shaded[index];

        // Si el COLOR —no el alfa— no es el que dejamos, lo cambio el dueño.
        // Esa es la base nueva: asi el parpadeo de daño sigue funcionando, en
        // sombra. Ver el comentario de la clase: mirar el alfa aca era el
        // defecto que dejaba el cuerpo negro para siempre.
        if (!SameRgb(current, entry.Written)) entry.Base = current;

        Color wanted = new Color(entry.Base.r * DarkenFactor,
            entry.Base.g * DarkenFactor,
            entry.Base.b * DarkenFactor,

            // EL ALFA DE AHORA Y NO EL DE LA BASE: el alfa es de quien lo
            // maneje (`RespawnImmunity`, `FogCloak`), y pisarselo con un valor
            // viejo le cortaria el parpadeo a mitad.
            current.a);

        renderer.color = wanted;

        entry.Written = wanted;
        shaded[index] = entry;
    }

    /// <summary>Si dos colores son el mismo IGNORANDO EL ALFA.
    ///
    /// Con tolerancia y no con `==` por las dudas: `Color.operator==` de Unity
    /// ya compara aproximado, pero compara los cuatro canales, y lo que hace
    /// falta aca son tres. Escrito a mano queda dicho cual es el que no
    /// cuenta.</summary>
    private static bool SameRgb(Color a, Color b)
    {
        const float Epsilon = 0.002f;

        return Mathf.Abs(a.r - b.r) < Epsilon
            && Mathf.Abs(a.g - b.g) < Epsilon
            && Mathf.Abs(a.b - b.b) < Epsilon;
    }

    private int IndexOf(SpriteRenderer renderer)
    {
        for (int i = 0; i < shaded.Count; i++)
        {
            if (shaded[i].Renderer == renderer) return i;
        }

        return -1;
    }

    /// <summary>Le devuelve el cuerpo. Idempotente y seguro de llamar de mas.
    /// </summary>
    public void Restore()
    {
        for (int i = 0; i < shaded.Count; i++)
        {
            Shaded entry = shaded[i];
            if (entry.Renderer == null) continue;

            // Solo lo que sigue como lo dejamos. Ver el comentario de la
            // clase — y por el mismo motivo que al escribir, se compara el rgb
            // y no el alfa: un cuerpo que esta parpadeando tiene otro alfa que
            // el que dejamos, y eso no significa que su COLOR sea de otro.
            if (!SameRgb(entry.Renderer.color, entry.Written)) continue;

            // Se devuelve el rgb y se deja el alfa que haya: si esta
            // parpadeando, que siga parpadeando.
            entry.Renderer.color = new Color(entry.Base.r, entry.Base.g,
                entry.Base.b, entry.Renderer.color.a);
        }

        shaded.Clear();

        Destroy(this);
    }

    /// <summary>Si al jugador lo desactivan o lo destruyen con la maldicion
    /// puesta —morir, recargar la escena— se devuelve igual. Un jugador que
    /// revive siendo una silueta negra para siempre es el residuo que esto
    /// tiene que impedir.</summary>
    private void OnDisable()
    {
        Restore();
    }
}
