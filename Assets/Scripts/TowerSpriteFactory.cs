using UnityEngine;

/// <summary>
/// La torre de 7 pisos que se dibuja arriba del minimapa (ver
/// `TowerProgressHud`) — ladrillo azulado, un poco piramidal (los pisos de
/// abajo más anchos que los de arriba) y con una ventana por piso.
///
/// Las ventanas se dibujan acá SIEMPRE APAGADAS (un hueco oscuro con su
/// marco). Prenderlas no se hace regenerando la textura: el HUD pone encima
/// de cada hueco una imagen chiquita que se tiñe del color del Centro de
/// Energía. Por eso esta clase expone además `GetWindowCenterPixels` — así
/// las dos mitades (dónde se DIBUJA el hueco y dónde se PONE la luz) salen
/// del mismo cálculo y no pueden desalinearse si mañana se cambia el alto de
/// un piso o lo piramidal de la silueta.
///
/// Los anchos de cada piso están escritos a mano (`FloorHalfWidths`) en vez
/// de interpolados: con 7 pisos, una interpolación redondeada da saltos
/// desparejos (dos pisos seguidos del mismo ancho y después uno que baja de
/// golpe), y a esta escala eso se nota como un escalón mal hecho en vez de
/// como una pirámide.
/// </summary>
public static class TowerSpriteFactory
{
    public const int FloorCount = 7;

    public const int CanvasWidth = 48;
    public const int CanvasHeight = 76;

    /// <summary>Alto de cada piso. Son 9 píxeles para que entren EXACTAMENTE
    /// tres hiladas de ladrillo de 3 (ver `BrickRowHeight`): si no dividiera
    /// justo, la última hilada de cada piso quedaría cortada por la mitad.</summary>
    private const int FloorHeight = 9;
    private const int BrickRowHeight = 3;
    private const int BrickLength = 6;

    /// <summary>Alto del zócalo de abajo, antes del primer piso.</summary>
    private const int BaseHeight = 3;

    /// <summary>Eje de simetría de toda la torre. Los anchos son impares
    /// (2 × halfWidth + 1) justamente para que queden centrados exactos acá,
    /// sin el medio píxel de corrimiento que daría un ancho par.</summary>
    private const int CenterX = 24;

    private static readonly int[] FloorHalfWidths = { 19, 18, 16, 15, 13, 12, 10 };

    public const int WindowWidth = 5;
    public const int WindowHeight = 5;

    /// <summary>A qué altura DENTRO de su piso arranca la ventana.</summary>
    private const int WindowBottomInFloor = 2;

    private static readonly Color BrickLight = new Color(0.34f, 0.44f, 0.64f);
    private static readonly Color BrickDark = new Color(0.26f, 0.35f, 0.54f);
    private static readonly Color Mortar = new Color(0.16f, 0.21f, 0.34f);
    private static readonly Color Outline = new Color(0.07f, 0.09f, 0.16f);
    private static readonly Color BaseStone = new Color(0.2f, 0.26f, 0.4f);
    private static readonly Color WindowHole = new Color(0.04f, 0.05f, 0.09f);
    private static readonly Color WindowFrame = new Color(0.13f, 0.17f, 0.27f);

    private static readonly Color CrackColor = new Color(0.78f, 0.82f, 0.92f);

    private static Sprite tower;
    private static Sprite brokenGlass;

    public static Sprite Tower => tower != null ? tower : (tower = Build());

    /// <summary>Las grietas del vidrio reventado, del tamaño exacto de una
    /// ventana. Se dibuja ENCIMA del hueco de las ventanas ya apagadas (ver
    /// `TowerProgressHud`), no dentro del sprite de la torre: una ventana
    /// pasa de prendida a rota en pleno juego, así que tiene que poder
    /// aparecer y desaparecer sin regenerar la textura entera.</summary>
    public static Sprite BrokenGlass => brokenGlass != null ? brokenGlass : (brokenGlass = BuildBrokenGlass());

    /// <summary>Tres rajaduras saliendo de un punto de impacto descentrado.
    /// Descentrado a propósito: una estrella perfectamente simétrica se lee
    /// como un adorno, y una asimétrica se lee como algo que se rompió de un
    /// golpe.</summary>
    private static Sprite BuildBrokenGlass()
    {
        Texture2D tex = NewTransparent(WindowWidth, WindowHeight);

        int impactX = 1;
        int impactY = 3;

        tex.SetPixel(impactX, impactY, CrackColor);

        // Cada rajadura es una tirada de pasos cortos en una dirección fija;
        // con 5x5 píxeles no hay lugar para curvas, así que la variedad sale
        // de que las tres salgan hacia lados bien distintos.
        DrawCrack(tex, impactX, impactY, 1, -1, 3);
        DrawCrack(tex, impactX, impactY, 1, 1, 2);
        DrawCrack(tex, impactX, impactY, 0, -1, 2);

        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, WindowWidth, WindowHeight), new Vector2(0.5f, 0.5f), WindowWidth);
    }

    private static void DrawCrack(Texture2D tex, int startX, int startY, int stepX, int stepY, int length)
    {
        for (int i = 1; i <= length; i++)
        {
            int x = startX + stepX * i;
            int y = startY + stepY * i;

            if (x < 0 || x >= WindowWidth || y < 0 || y >= WindowHeight) return;

            tex.SetPixel(x, y, CrackColor);
        }
    }

    /// <summary>Dónde cae el piso 0-indexado dentro del lienzo (su fila de
    /// píxeles más baja).</summary>
    private static int GetFloorBottom(int floorIndex)
    {
        return BaseHeight + floorIndex * FloorHeight;
    }

    /// <summary>El centro de la ventana de ese piso, en píxeles del sprite y
    /// medido desde abajo a la izquierda. Se devuelve en coordenadas
    /// CONTINUAS (el +0.5f) porque quien lo consume posiciona una imagen por
    /// su centro, no por su esquina — sin ese medio píxel la luz queda
    /// corrida respecto del hueco.</summary>
    public static Vector2 GetWindowCenterPixels(int floorIndex)
    {
        floorIndex = Mathf.Clamp(floorIndex, 0, FloorCount - 1);

        float x = CenterX + 0.5f;
        float y = GetFloorBottom(floorIndex) + WindowBottomInFloor + WindowHeight * 0.5f;

        return new Vector2(x, y);
    }

    private static Sprite Build()
    {
        Texture2D tex = NewTransparent(CanvasWidth, CanvasHeight);

        DrawBase(tex);

        for (int i = 0; i < FloorCount; i++)
        {
            DrawFloor(tex, i);
        }

        DrawRoof(tex);
        OutlineSilhouette(tex);

        tex.Apply();

        // Pixels Per Unit = 1: así el sprite mide tantas "unidades" como
        // píxeles tiene, y quien lo muestra en el Canvas decide el tamaño
        // final con su propio RectTransform (ver `TowerProgressHud`).
        return Sprite.Create(tex, new Rect(0f, 0f, CanvasWidth, CanvasHeight), new Vector2(0.5f, 0f), 1f);
    }

    /// <summary>El zócalo: un poco más ancho que el primer piso y de piedra
    /// más oscura, para que la torre se vea apoyada en algo en vez de
    /// flotando.</summary>
    private static void DrawBase(Texture2D tex)
    {
        int halfWidth = FloorHalfWidths[0] + 1;

        for (int y = 0; y < BaseHeight; y++)
        {
            for (int x = CenterX - halfWidth; x <= CenterX + halfWidth; x++)
            {
                SetPixel(tex, x, y, BaseStone);
            }
        }
    }

    private static void DrawFloor(Texture2D tex, int floorIndex)
    {
        int halfWidth = FloorHalfWidths[floorIndex];
        int bottom = GetFloorBottom(floorIndex);

        for (int localY = 0; localY < FloorHeight; localY++)
        {
            int y = bottom + localY;

            int brickRow = localY / BrickRowHeight;

            // Las hiladas se van corriendo media ladrillo, que es lo que hace
            // que se lea como mampostería y no como una grilla.
            int rowOffset = (brickRow % 2) * (BrickLength / 2);

            // La fila de abajo de cada hilada es la junta horizontal.
            bool mortarRow = localY % BrickRowHeight == 0;

            for (int x = CenterX - halfWidth; x <= CenterX + halfWidth; x++)
            {
                Color color;

                if (mortarRow)
                {
                    color = Mortar;
                }
                else
                {
                    int brickIndex = Mathf.FloorToInt((x + rowOffset + 1000f) / BrickLength);
                    bool mortarColumn = (x + rowOffset + 1000) % BrickLength == 0;

                    if (mortarColumn) color = Mortar;
                    else color = (brickIndex + brickRow) % 2 == 0 ? BrickLight : BrickDark;
                }

                SetPixel(tex, x, y, color);
            }
        }

        DrawWindow(tex, floorIndex);
    }

    /// <summary>La ventana apagada: el hueco negro más un marco un tono más
    /// claro alrededor. El marco importa — sin él, a este tamaño el hueco se
    /// confunde con una junta de ladrillo más oscura.</summary>
    private static void DrawWindow(Texture2D tex, int floorIndex)
    {
        int bottom = GetFloorBottom(floorIndex) + WindowBottomInFloor;
        int left = CenterX - WindowWidth / 2;

        for (int y = bottom - 1; y < bottom + WindowHeight + 1; y++)
        {
            for (int x = left - 1; x < left + WindowWidth + 1; x++)
            {
                bool isFrame = y < bottom || y >= bottom + WindowHeight
                    || x < left || x >= left + WindowWidth;

                SetPixel(tex, x, y, isFrame ? WindowFrame : WindowHole);
            }
        }
    }

    /// <summary>La corona: una cornisa que sobresale y almenas encima.</summary>
    private static void DrawRoof(Texture2D tex)
    {
        int roofBottom = GetFloorBottom(FloorCount - 1) + FloorHeight;
        int halfWidth = FloorHalfWidths[FloorCount - 1] + 2;

        // Cornisa.
        for (int y = roofBottom; y < roofBottom + 3; y++)
        {
            for (int x = CenterX - halfWidth; x <= CenterX + halfWidth; x++)
            {
                SetPixel(tex, x, y, y == roofBottom ? Mortar : BrickLight);
            }
        }

        // Almenas: bloques sí, bloques no. NO se reparten sobre el ancho de
        // la cornisa sino sobre uno propio y más angosto, elegido para que el
        // patrón cierre simétrico: con bloques y huecos de 3, un ancho de 21
        // (= 2 × 10 + 1) da exactamente 4 almenas empezando y terminando en
        // bloque. Repartirlas sobre los 25 de la cornisa dejaba la última
        // almena de 1px colgando del borde derecho.
        const int merlonHalfWidth = 10;
        const int merlonBlock = 3;

        int merlonBottom = roofBottom + 3;
        int merlonTop = Mathf.Min(CanvasHeight - 2, merlonBottom + 3);

        for (int x = CenterX - merlonHalfWidth; x <= CenterX + merlonHalfWidth; x++)
        {
            int indexFromLeft = x - (CenterX - merlonHalfWidth);
            bool solid = (indexFromLeft / merlonBlock) % 2 == 0;
            if (!solid) continue;

            for (int y = merlonBottom; y <= merlonTop; y++)
            {
                SetPixel(tex, x, y, y == merlonTop ? BrickLight : BrickDark);
            }
        }
    }

    /// <summary>Un contorno negro de 1px alrededor de toda la silueta.
    /// Trabaja sobre una COPIA del estado anterior (igual que
    /// `ProceduralSpriteUtils.ApplyOutline`) para que el borde no se pise a
    /// sí mismo y termine engordando hacia adentro en vez de quedar de un
    /// píxel parejo.</summary>
    private static void OutlineSilhouette(Texture2D tex)
    {
        Color[] before = tex.GetPixels();

        for (int y = 0; y < CanvasHeight; y++)
        {
            for (int x = 0; x < CanvasWidth; x++)
            {
                if (before[y * CanvasWidth + x].a > 0.01f) continue;
                if (!TouchesSolid(before, x, y)) continue;

                tex.SetPixel(x, y, Outline);
            }
        }
    }

    private static bool TouchesSolid(Color[] pixels, int x, int y)
    {
        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dy == 0) continue;

                int nx = x + dx;
                int ny = y + dy;
                if (nx < 0 || nx >= CanvasWidth || ny < 0 || ny >= CanvasHeight) continue;

                if (pixels[ny * CanvasWidth + nx].a > 0.01f) return true;
            }
        }

        return false;
    }

    private static Texture2D NewTransparent(int width, int height)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;

        Color[] clear = new Color[width * height];
        for (int i = 0; i < clear.Length; i++) clear[i] = new Color(0f, 0f, 0f, 0f);
        tex.SetPixels(clear);

        return tex;
    }

    private static void SetPixel(Texture2D tex, int x, int y, Color color)
    {
        if (x < 0 || x >= CanvasWidth || y < 0 || y >= CanvasHeight) return;
        tex.SetPixel(x, y, color);
    }
}
