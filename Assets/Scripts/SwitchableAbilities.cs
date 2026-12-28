using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Las habilidades que el jugador prende y apaga a gusto, en un solo lugar.
///
/// POR QUE SON UNA CATEGORIA APARTE. El resto de las habilidades se desbloquean
/// y ya: a partir de ahí salen solas y lo único que cambia es su nivel. Estas
/// dos no — tenerlas no dice nada, lo que importa es si las tienes ENCENDIDAS
/// ahora. Esa diferencia no es de implementación sino de qué necesita mirar el
/// jugador: de las otras quiere saber si las tiene, de estas quiere saber cómo
/// están.
///
/// Por eso salen del listado general y se van al panel del jugador, al lado de
/// su retrato (ver `TopHud.BuildLoadoutRow`): ahí no son un inventario, son un
/// estado — lo mismo que la vida o las flechas.
///
/// ESTA LISTA ES EL UNICO LUGAR QUE HAY QUE TOCAR para sumar una tercera. El
/// panel no sabe cuáles son ni cuántas: las recorre.
/// </summary>
public static class SwitchableAbilities
{
    /// <summary>Una habilidad de prender y apagar: cómo se llama, si la tienes,
    /// cómo está y cómo se cambia.</summary>
    public class Entry
    {
        public SpecialAbilityType type;
        public Func<bool> unlocked;
        public Func<bool> isOn;
        public Action toggle;

        /// <summary>Como se llama en el cartel. Ver `Hint`.</summary>
        public string label;
        public string englishLabel;

        public string DisplayName => GameLanguage.IsEnglish && !string.IsNullOrEmpty(englishLabel)
            ? englishLabel : (string.IsNullOrEmpty(label) ? type.ToString() : label);

        /// <summary>Lo que va a pasar si lo aprietas AHORA.
        ///
        /// ====================== EN FUTURO Y EN SEGUNDA PERSONA ======================
        ///
        /// "Prender tu Sombra", no "Sombra: apagada". El icono ya dice como
        /// esta —tiene tilde cuando esta prendida— y repetirlo no agrega
        /// nada; lo que el jugador no puede saber mirandolo es QUE PASA SI
        /// HACE CLIC, que es justo lo que el pedido pide.
        ///
        /// Por eso el texto cambia con el estado: el mismo boton dice
        /// "Prender" o "Apagar" segun de que lado este.</summary>
        public string Hint
        {
            get
            {
                bool prendida = isOn != null && isOn();

                string action = GameLanguage.IsEnglish
                    ? (prendida ? "Turn off " : "Turn on ")
                    : (prendida ? "Apagar " : "Prender ");
                return action + DisplayName;
            }
        }
    }

    private static List<Entry> entries;

    public static List<Entry> All
    {
        get { return entries ?? (entries = Build()); }
    }

    private static List<Entry> Build()
    {
        return new List<Entry>
        {
            new Entry
            {
                type = SpecialAbilityType.Sombra,
                label = "tu Sombra",
                englishLabel = "your Shadow",
                unlocked = () => PlayerProgress.ShadowCloneUnlocked,
                isOn = () => ShadowCloneAbility.IsSwitchedOn,
                toggle = ShadowCloneAbility.ToggleCurrent,
            },
            new Entry
            {
                type = SpecialAbilityType.EnergiaEstatica,
                label = "el Lazo eléctrico",
                englishLabel = "the Electric Tether",
                unlocked = () => PlayerProgress.StaticPullUnlocked,
                isOn = () => StaticPullAbility.Enabled,
                toggle = StaticPullAbility.Toggle,
            },
            // ====================== EL IMAN TAMBIEN ES UNO ======================
            //
            // Se prende y se apaga igual que los otros dos, y tenia el mismo
            // problema que ellos: el icono se veia identico de las dos
            // formas. Lo que no tenia era lugar — su unico icono estaba en la
            // tira de la DERECHA, que es la de las habilidades que se invocan
            // y se enfrian, donde un tilde no significa nada.
            //
            // Entrando al registro queda donde ya estan sus pares, con el
            // tilde que le corresponde, y de paso se puede apagar con el
            // mouse y no solo con la tecla.
            new Entry
            {
                type = SpecialAbilityType.ImanDeLoot,
                label = "el Imán de botín",
                englishLabel = "the Loot Magnet",
                unlocked = () => PlayerProgress.LootMagnetUnlocked,
                isOn = () => PlayerProgress.LootMagnetEnabled,
                toggle = LuckyDiceAbility.ToggleMagnet,
            },
            // ====================== Y EL RENACER AUTOMATICO ======================
            //
            // Pedido (L3-05): "respawn automático como si fuera habilidad de
            // HUD tipo switch de las que están en gui arriba a la izquierda".
            //
            // Entra por acá y no con una interfaz propia porque esto ES la
            // lista de los interruptores: lo que se agrega es una entrada, y
            // el panel del retrato la dibuja sola con el tilde que le
            // corresponde.
            // ====================== LA DAGA DOBLE TAMBIEN SE PRENDE Y SE APAGA ======================
            //
            // Y tiene que poder apagarse de verdad, no por completismo: el
            // segundo dagazo sale hacia ATRAS, asi que con el Centro de
            // Energia pegado a la espalda lo empuja cada vez que peleas de
            // frente. Quien lo este llevando a algun lado la querra apagada.
            new Entry
            {
                type = SpecialAbilityType.DagaDoble,
                label = "la Daga Doble",
                englishLabel = "the Twin Dagger",
                unlocked = () => PlayerProgress.DoubleDaggerUnlocked,
                isOn = () => PlayerProgress.DoubleDaggerEnabled,
                toggle = () => PlayerProgress.DoubleDaggerEnabled =
                    !PlayerProgress.DoubleDaggerEnabled,
            },
            new Entry
            {
                type = SpecialAbilityType.RenacerAutomatico,
                label = "el Renacer automático",
                englishLabel = "Auto Respawn",
                unlocked = () => PlayerProgress.AutoRespawnUnlocked,
                isOn = () => PlayerProgress.AutoRespawnEnabled,
                toggle = () => PlayerProgress.AutoRespawnEnabled =
                    !PlayerProgress.AutoRespawnEnabled,
            },
        };
    }
}
