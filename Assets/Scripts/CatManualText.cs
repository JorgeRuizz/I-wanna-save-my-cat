// Textos de las fichas. Las condiciones, mejoras y recompensas se consultan
// por separado en sus sistemas de juego, nunca se deducen del nombre traducido.
internal static class CatManualText
{
    internal static string L(string es, string en) => GameLanguage.IsEnglish ? en : es;

    internal static string[] Challenge(int game)
    {
        switch (game)
        {
            case 0: return new[]
            {
                L("Golpea el Centro por el lado opuesto al que quieres avanzar. Déjalo rodar antes de corregir el rumbo.",
                  "Strike the Core from the side opposite the direction you want to go. Let it roll before correcting its course."),
                L("Recoge la llave y llega al candado antes de que se agote el reloj. Puedes volver a intentarlo tantas veces como quieras.",
                  "Pick up the key and reach the lock before time runs out. You can try as many times as you like.")
            };
            case 1: return new[]
            {
                L("Busca tres cifras entre los pasillos de piedra y recuérdalas en orden. Las losas se hunden al pasar.",
                  "Find three digits in the stone passages and remember their order. Tiles sink as you cross them."),
                L("Reserva un camino de vuelta y sal del círculo de impacto antes de que caiga la roca.",
                  "Keep a return route open and leave the impact circle before the rock falls.")
            };
            default: return new[]
            {
                L("Une cinco piezas para escribir una resta válida, como 9 − 4 = 5. El circuito se comprueba al final.",
                  "Link five pieces to make a valid subtraction, such as 9 − 4 = 5. The circuit is checked at the end."),
                L("Avanza una losa con los controles de movimiento. Para deshacer un tramo, golpea el Centro hacia atrás con la daga.",
                  "Use the movement controls to advance one tile. To undo a step, strike the Core backwards with the dagger.")
            };
        }
    }

    internal static void Describe(CatCodex.Entry entry, SpecialAbilityType type)
    {
        string english;
        string effect;
        switch (type)
        {
            case SpecialAbilityType.DagaAutomatica:
                english = "Auto Dagger";
                effect = L("Tu daga ataca sola a los enemigos cercanos. Mantente en movimiento mientras despeja el paso.",
                    "Your dagger strikes nearby enemies on its own. Keep moving while it clears a path.");
                break;
            case SpecialAbilityType.Boomerang:
                english = "Magic Boomerang";
                effect = L("El búmeran vuelve a ti. Muévete para que el regreso atraviese la fila de enemigos.",
                    "The boomerang flies back to you. Move so its return path cuts through the crowd.");
                break;
            case SpecialAbilityType.LluviaDeMeteoros:
                english = "Meteor Shower";
                effect = L("Invoca una lluvia de rocas. Quédate cerca del punto de partida y evita los círculos de impacto.",
                    "Call down a shower of rocks. Stay near your starting point and avoid the impact circles.");
                break;
            case SpecialAbilityType.MeteorosDirigidos:
                english = "Targeted Meteors";
                effect = L("Los meteoros buscan enemigos. Aléjate del lugar marcado antes de que caiga la roca.",
                    "Meteors target enemies. Step out of the marked area before the rock lands.");
                break;
            case SpecialAbilityType.HachaVoladora:
                english = "Flying Axe";
                effect = L("Las hachas cortan a los enemigos a su paso. También puedes aprovecharlas para romper cajas.",
                    "Axes cut through enemies along their path. They can also break crates.");
                break;
            case SpecialAbilityType.DagasArrojadizas:
                english = "Throwing Daggers";
                effect = L("Las dagas salen disparadas a distancia. Puedes seguir combatiendo sin entrar en contacto con la horda.",
                    "Daggers fly out at range, so you can fight without stepping into the horde.");
                break;
            case SpecialAbilityType.DisparoTriple:
                english = "Triple Shot";
                effect = L("Dispara un abanico de flechas. Acércate si quieres concentrar los tiros en un mismo frente.",
                    "Fire a fan of arrows. Move closer to concentrate the shots on a narrower front.");
                break;
            case SpecialAbilityType.CrossbowAutomatico:
                english = "Auto Crossbow";
                effect = L("La ballesta dispara por su cuenta. Aprovecha esos disparos para cambiar de posición.",
                    "The crossbow fires on its own. Use that cover to reposition.");
                break;
            case SpecialAbilityType.VentiscaHelada:
                english = "Blizzard";
                effect = L("Desata una ventisca para congelar enemigos. Cruza el hueco que dejen antes de que se descongelen.",
                    "Unleash a blizzard to freeze enemies. Slip through the gap before they thaw.");
                break;
            case SpecialAbilityType.Dash:
                english = "Dash";
                effect = L("Da un impulso corto para escapar de un ataque. Busca una losa libre antes de lanzarte.",
                    "Dash to escape an attack. Pick a clear tile before you commit.");
                break;
            case SpecialAbilityType.HuesoRebotante:
                english = "Bouncing Bone";
                effect = L("El hueso se lanza solo al recargarse y rebota. En pasillos estrechos puede volver a cruzarse con la horda.",
                    "The bone fires automatically when ready and bounces. In narrow halls it can cross the crowd again.");
                break;
            case SpecialAbilityType.RafagaDeHuesos:
                english = "Bone Barrage";
                effect = L("Lanza varios huesos para abrirte espacio cuando la horda se agrupa.",
                    "Launch a burst of bones to make room when the horde bunches up.");
                break;
            case SpecialAbilityType.TormentaElectrica:
                english = "Lightning Storm";
                effect = L("Haz caer rayos sobre la horda. Espera a que se junten varios enemigos para aprovechar la tormenta.",
                    "Call down lightning on the horde. Wait for enemies to gather to make the most of the storm.");
                break;
            case SpecialAbilityType.AuraDeEspinas:
                english = "Thorn Aura";
                effect = L("Las espinas hieren a los enemigos que se acercan demasiado. Vigila tu vida si te rodean.",
                    "Thorns hurt enemies that get too close. Watch your health when surrounded.");
                break;
            case SpecialAbilityType.OrbeOrbital:
                english = "Orbiting Orb";
                effect = L("Los orbes giran a tu alrededor. Roza con su órbita a los enemigos mientras te apartas.",
                    "Orbs circle you. Brush enemies with their orbit as you move away.");
                break;
            case SpecialAbilityType.VampiroAcompanante:
                english = "Vampire Companion";
                effect = L("Un vampiro te acompaña y ataca por su cuenta. Deja que te cubra mientras apuntas.",
                    "A vampire fights by your side. Let it cover you as you aim.");
                break;
            case SpecialAbilityType.ImanDeLoot:
                english = "Loot Magnet";
                effect = L("Enciende el imán para atraer monedas, flechas y otros objetos cuando terminan de caer.",
                    "Switch on the magnet to draw in coins, arrows and other loot after they land.");
                break;
            case SpecialAbilityType.TrampasAlMorir:
                english = "Death Traps";
                effect = L("Los goblins derrotados pueden dejar trampas. Mira dónde caen antes de ir por el botín.",
                    "Defeated goblins may leave traps. Watch where they fall before grabbing the loot.");
                break;
            case SpecialAbilityType.FlechasTridente:
                english = "Trident Arrows";
                effect = L("Tus flechas ganan fuerza y atraviesan enemigos. Busca un tiro que los deje en fila.",
                    "Your arrows hit harder and pierce enemies. Line up your shot to hit several.");
                break;
            case SpecialAbilityType.GolpeCongelante:
                english = "Freezing Hit";
                effect = L("Tus impactos pueden congelar al enemigo. Usa esa pausa para alejarte o acertar otro golpe.",
                    "Your hits can freeze enemies. Use the pause to retreat or land another hit.");
                break;
            case SpecialAbilityType.Sombra:
                english = "Shadow";
                effect = L("Activa la sombra y atacará a tu espalda. Apunta hacia un extremo del pasillo para cubrir los dos.",
                    "Switch on your shadow to attack behind you. Aim down a hallway to cover both ends.");
                break;
            case SpecialAbilityType.Cobra:
                english = "Cobra";
                effect = L("Busca una serpiente para encantarla. Tu compañera escupe veneno y se refugia en ti para curarse.",
                    "Find a snake to charm. Your companion spits venom and takes shelter with you to heal.");
                break;
            case SpecialAbilityType.Desvio:
                english = "Deflection";
                effect = L("Mira de frente al proyectil enemigo. Al desviarlo, puede golpear a quien te atacó.",
                    "Face an incoming projectile. Once deflected, it can hit the attacker.");
                break;
            case SpecialAbilityType.Cetro:
                english = "Persuasive Scepter";
                effect = L("Haz que los enemigos cercanos vuelvan a su grieta por unos instantes. Es tu oportunidad para escapar.",
                    "Send nearby enemies back to their rift for a moment. That is your chance to escape.");
                break;
            case SpecialAbilityType.VaritaDeCuracion:
                english = "Healing Wand";
                effect = L("Cura a quienes están cerca, incluso a los enemigos. Separa al Centro de la horda antes de usarla.",
                    "Heal those nearby, even enemies. Get the Core away from the horde before using the wand.");
                break;
            case SpecialAbilityType.EnergiaEstatica:
                english = "Electric Tether";
                effect = L("Acércate al Centro con el lazo encendido. Te seguirá mientras estén conectados. Golpéalo con la daga para lanzarlo como un yoyó.",
                    "Move close with the tether on. The Core follows while linked. Strike it with your dagger to launch it like a yo-yo.");
                break;
            case SpecialAbilityType.CentroDagaAutomatica:
                english = "Core Dagger";
                effect = L("El Centro se defiende con una daga automática cuando un enemigo entra en su alcance.",
                    "The Core defends itself with an automatic dagger when enemies come within reach.");
                break;
            case SpecialAbilityType.CentroVampiroGuardia:
                english = "Vampire Guard";
                effect = L("Un vampiro protege al Centro. Puedes separarte un momento mientras monta guardia.",
                    "A vampire protects the Core. You can step away briefly while it stands guard.");
                break;
            case SpecialAbilityType.CentroBarreraDeEspinas:
                english = "Thorn Barrier";
                effect = L("Las espinas castigan a los enemigos que atacan al Centro de cerca.",
                    "Thorns punish enemies that attack the Core up close.");
                break;
            case SpecialAbilityType.CentroGolpeCongelante:
                english = "Core Frost Burst";
                effect = L("Al recibir un golpe, el Centro congela a los enemigos cercanos. Sácalo del grupo antes del deshielo.",
                    "When hit, the Core freezes nearby enemies. Pull it free before they thaw.");
                break;
            case SpecialAbilityType.CentroContragolpeElectrico:
                english = "Electric Counter";
                effect = L("Cuando lo golpean, el Centro responde con una descarga de área.",
                    "When struck, the Core releases an electric burst around itself.");
                break;
            case SpecialAbilityType.CentroCampoDeRalentizacion:
                english = "Slowing Field";
                effect = L("Los enemigos cerca del Centro se mueven y atacan más despacio. Aprovecha el campo para apuntar.",
                    "Enemies near the Core move and attack more slowly. Take your time to aim inside the field.");
                break;
            case SpecialAbilityType.Latigo:
                english = "Whip";
                effect = L("El látigo ataca por turnos en varias direcciones. Pega fuerte pero tarda en volver a cargar. Su daño mejora con el de la daga.",
                    "The whip strikes in several directions in turn. It hits hard but takes a while to reload. Its damage scales with your dagger.");
                break;
            case SpecialAbilityType.NinjaDelSol:
                english = "Sun Ninja";
                effect = L("Al recargarse, lanza estrellas solares a los enemigos cercanos. Sus efectos los desorientan y te dejan escapar.",
                    "When ready, it throws sun stars at nearby enemies. They disrupt pursuit and help you escape.");
                break;
            case SpecialAbilityType.Escudo:
                english = "Shield";
                effect = L("El escudo reduce el daño y puede hacer que un golpe falle por completo.",
                    "The shield reduces damage and can make an incoming hit miss entirely.");
                break;
            case SpecialAbilityType.Proyectada:
                english = "Projected Beam";
                effect = L("Activa un rayo rojo continuo. Alinea a los enemigos en su trayectoria.",
                    "Activate a continuous red beam. Line up enemies in its path.");
                break;
            case SpecialAbilityType.DagaDoble:
                english = "Twin Dagger";
                effect = L("Cada dagazo sale dos veces: el tuyo hacia adelante y el de tu sombra hacia atrás. Lo que tengas encima se come los dos.",
                    "Every dagger swing comes out twice: yours forward and your shadow's backward. Anything right on top of you takes both.");
                break;
            case SpecialAbilityType.RenacerAutomatico:
                english = "Cat Revival";
                effect = L("Enciéndelo para que el gato te levante automáticamente. Si lo apagas, verás el menú de derrota al morir.",
                    "Switch this on for the cat to revive you automatically. Switch it off to see the game over menu when you die.");
                break;
            case SpecialAbilityType.CentroEsquiva:
                english = "Core Dodge";
                effect = L("Ante el peligro, el Centro puede apartarse por su cuenta. Déjale espacio alrededor.",
                    "In danger, the Core can dodge on its own. Leave some open space around it.");
                break;
            case SpecialAbilityType.CentroEclipseLunar:
                english = "Lunar Eclipse";
                effect = L("En el piso de la Luna, su gravedad atrae a los enemigos y los aturde al soltarlos.",
                    "On the Moon floor, gravity draws enemies in and stuns them on release.");
                break;
            case SpecialAbilityType.CentroEcoLunar:
                english = "Lunar Echo";
                effect = L("En el piso de la Luna, el Centro repite algunos de tus ataques con menos fuerza y un poco de retraso.",
                    "On the Moon floor, the Core echoes some of your attacks a little later and with less force.");
                break;
            default:
                english = GameLanguage.Translate(AbilityPickup.GetLabel(type));
                effect = L("Ya puedes ver su icono en el juego.", "You can now find its icon in the game.");
                break;
        }
        entry.Title = L(AbilityPickup.GetLabel(type), english);
        entry.Body = new[] { effect };
    }
}
