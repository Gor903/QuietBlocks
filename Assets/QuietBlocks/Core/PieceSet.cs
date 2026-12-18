using System.Collections.Generic;

namespace QuietBlocks.Core
{
    // Матрица 0/1, цвет семейства и вес выдачи
    public static class PieceSet
    {
        public static readonly Piece[] All =
        {
            new Piece("single", PieceColor.Single, 10, new[,] { { 1 } }),

            new Piece("h2", PieceColor.Line, 9, new[,] { { 1, 1 } }),
            new Piece("v2", PieceColor.Line, 9, new[,] { { 1 }, { 1 } }),
            new Piece("h3", PieceColor.Line, 8, new[,] { { 1, 1, 1 } }),
            new Piece("v3", PieceColor.Line, 8, new[,] { { 1 }, { 1 }, { 1 } }),
            new Piece("h4", PieceColor.Line, 5, new[,] { { 1, 1, 1, 1 } }),
            new Piece("v4", PieceColor.Line, 5, new[,] { { 1 }, { 1 }, { 1 }, { 1 } }),
            new Piece("h5", PieceColor.Line, 3, new[,] { { 1, 1, 1, 1, 1 } }),
            new Piece("v5", PieceColor.Line, 3, new[,] { { 1 }, { 1 }, { 1 }, { 1 }, { 1 } }),

            new Piece("sq2", PieceColor.Square, 7, new[,] { { 1, 1 }, { 1, 1 } }),
            new Piece("sq3", PieceColor.Square, 2, new[,] { { 1, 1, 1 }, { 1, 1, 1 }, { 1, 1, 1 } }),

            new Piece("rect32", PieceColor.Rect, 4, new[,] { { 1, 1, 1 }, { 1, 1, 1 } }),
            new Piece("rect23", PieceColor.Rect, 4, new[,] { { 1, 1 }, { 1, 1 }, { 1, 1 } }),

            new Piece("corner-tl", PieceColor.Corner, 8, new[,] { { 1, 1 }, { 1, 0 } }),
            new Piece("corner-tr", PieceColor.Corner, 8, new[,] { { 1, 1 }, { 0, 1 } }),
            new Piece("corner-bl", PieceColor.Corner, 8, new[,] { { 1, 0 }, { 1, 1 } }),
            new Piece("corner-br", PieceColor.Corner, 8, new[,] { { 0, 1 }, { 1, 1 } }),

            new Piece("ell-0", PieceColor.Ell, 4, new[,] { { 1, 0, 0 }, { 1, 0, 0 }, { 1, 1, 1 } }),
            new Piece("ell-1", PieceColor.Ell, 4, new[,] { { 1, 1, 1 }, { 1, 0, 0 }, { 1, 0, 0 } }),
            new Piece("ell-2", PieceColor.Ell, 4, new[,] { { 1, 1, 1 }, { 0, 0, 1 }, { 0, 0, 1 } }),
            new Piece("ell-3", PieceColor.Ell, 4, new[,] { { 0, 0, 1 }, { 0, 0, 1 }, { 1, 1, 1 } }),

            new Piece("tee-up", PieceColor.Tee, 5, new[,] { { 0, 1, 0 }, { 1, 1, 1 } }),
            new Piece("tee-down", PieceColor.Tee, 5, new[,] { { 1, 1, 1 }, { 0, 1, 0 } }),
            new Piece("tee-left", PieceColor.Tee, 5, new[,] { { 0, 1 }, { 1, 1 }, { 0, 1 } }),
            new Piece("tee-right", PieceColor.Tee, 5, new[,] { { 1, 0 }, { 1, 1 }, { 1, 0 } }),

            new Piece("s-h", PieceColor.Skew, 4, new[,] { { 0, 1, 1 }, { 1, 1, 0 } }),
            new Piece("z-h", PieceColor.Skew, 4, new[,] { { 1, 1, 0 }, { 0, 1, 1 } }),
            new Piece("s-v", PieceColor.Skew, 4, new[,] { { 1, 0 }, { 1, 1 }, { 0, 1 } }),
            new Piece("z-v", PieceColor.Skew, 4, new[,] { { 0, 1 }, { 1, 1 }, { 1, 0 } }),
        };

        static readonly Dictionary<string, Piece> byId = Build();

        static Dictionary<string, Piece> Build()
        {
            var map = new Dictionary<string, Piece>(All.Length);
            foreach (var p in All) map[p.Id] = p;
            return map;
        }

        public static Piece ById(string id) => byId[id];

        public static bool TryById(string id, out Piece piece)
        {
            piece = null;
            return id != null && byId.TryGetValue(id, out piece);
        }
    }
}
