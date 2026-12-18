using System.Collections.Generic;

namespace QuietBlocks.Core
{
    public readonly struct Cell
    {
        public readonly int X;
        public readonly int Y;

        public Cell(int x, int y)
        {
            X = x;
            Y = y;
        }
    }

    // Семейства фигур, индекс цвета хранится в поле и в фигуре
    public static class PieceColor
    {
        public const int Single = 0;
        public const int Line = 1;
        public const int Square = 2;
        public const int Rect = 3;
        public const int Corner = 4;
        public const int Ell = 5;
        public const int Tee = 6;
        public const int Skew = 7;

        public const int Count = 8;

        // Спокойные тона на тёмном фоне, порядок совпадает с константами выше
        public static readonly string[] Hex =
        {
            "#4ec9b0",
            "#5aa9e6",
            "#e8a857",
            "#a07be0",
            "#8fcf6b",
            "#7c83e8",
            "#e8798f",
            "#58c4d6",
        };
    }

    // Фигуры не вращаются, каждый поворот задан отдельной фигурой
    public sealed class Piece
    {
        public readonly string Id;
        public readonly int ColorIndex;
        public readonly int Weight;
        public readonly Cell[] Cells;
        public readonly int W;
        public readonly int H;
        public readonly int Size;

        public Piece(string id, int colorIndex, int weight, int[,] matrix)
        {
            Id = id;
            ColorIndex = colorIndex;
            Weight = weight;
            H = matrix.GetLength(0);
            W = matrix.GetLength(1);

            var cells = new List<Cell>();
            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    if (matrix[y, x] != 0) cells.Add(new Cell(x, y));
                }
            }

            Cells = cells.ToArray();
            Size = Cells.Length;
        }

        public override string ToString() => Id;
    }
}
