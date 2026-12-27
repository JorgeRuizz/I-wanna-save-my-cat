using System;
using System.IO;
// Herramienta de dibujo independiente del juego. Desde la raíz del proyecto se puede generar una copia.
// csc /out:Guardian.exe /r:System.Drawing.dll Tools\DungeonArt\Pixel.cs Tools\GuardianArt\*.cs
// Guardian.exe carpeta_de_salida
// El motor recorta cada hoja de izquierda a derecha y refleja el perfil al mirar a la izquierda.

internal static partial class Guardian
{
    private const int Size = 52, Frames = 8;
    private static readonly string[] Sheets = {
        "Cloaked_Down_Walk", "Cloaked_Diagonal_Walk", "Cloaked_Upward_Walk",
        "Hooded_Idle_Breathing", "Hooded_Idle", "Purple_Idle",
        "Wizard_Attack_Down", "Wizard_Attack_Up", "Wizard_Light_Dissolve", "Purple_Character_Fall"
    };

    internal static Pixel DrawFrame(int sheet, int index)
    {
        Pixel p = new Pixel(Size,Size);
        if (sheet<6) Standing(p,sheet%3,index,sheet<3);
        else if (sheet<8) Strike(p,sheet==7,index);
        else Fall(p,sheet==9,index);
        return p;
    }

    public static void Main(string[] args)
    {
        if (args.Length != 1) throw new ArgumentException("Indica la carpeta de salida.");
        Export(Path.GetFullPath(args[0]));
    }

    private static void Export(string directory)
    {
        for(int i=0;i<Sheets.Length;i++)
        {
            var sheet = new Pixel(Size*Frames,Size);
            for(int k=0;k<Frames;k++)
                sheet.Blit(DrawFrame(i,k),k*Size,0);
            sheet.Write(Path.Combine(directory,Sheets[i]+"_sheet.png"));
        }
    }
}
