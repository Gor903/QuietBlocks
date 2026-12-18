using System;

namespace QuietBlocks.Core
{
    public static class Dealer
    {
        // Чем полнее поле, тем сильнее падает вес крупных фигур
        static double EffectiveWeight(Piece piece, double fill)
        {
            return piece.Weight * Math.Pow(1.0 - fill, (piece.Size - 1) * Tuning.SizePressure);
        }

        static Piece PickWeighted(Piece[] pool, double[] weights, IRng rng)
        {
            double total = 0;
            foreach (double w in weights) total += w;

            if (total <= 0)
            {
                int i = (int)Math.Floor(rng.NextDouble() * pool.Length);
                return pool[Math.Min(pool.Length - 1, i)];
            }

            double r = rng.NextDouble() * total;
            for (int i = 0; i < pool.Length; i++)
            {
                r -= weights[i];
                if (r < 0) return pool[i];
            }
            return pool[pool.Length - 1];
        }

        // Гарантия: хотя бы одна фигура из трёх помещается на поле в момент выдачи
        public static Piece[] DealTray(int[] board, IRng rng)
        {
            var pool = PieceSet.All;
            double fill = BoardOps.Occupancy(board);

            var weights = new double[pool.Length];
            for (int i = 0; i < pool.Length; i++) weights[i] = EffectiveWeight(pool[i], fill);

            for (int attempt = 0; attempt < Tuning.DealAttempts; attempt++)
            {
                var candidate = new Piece[BoardOps.Slots];
                for (int i = 0; i < BoardOps.Slots; i++) candidate[i] = PickWeighted(pool, weights, rng);
                if (AnyFits(board, candidate)) return candidate;
            }

            // Запасной путь: в первый слот самая большая из подходящих фигур
            var tray = new Piece[BoardOps.Slots];
            for (int i = 0; i < BoardOps.Slots; i++) tray[i] = PickWeighted(pool, weights, rng);

            Piece best = null;
            foreach (var p in pool)
            {
                if (!BoardOps.Fits(board, p)) continue;
                if (best == null || p.Size > best.Size) best = p;
            }
            if (best != null) tray[0] = best;

            return tray;
        }

        static bool AnyFits(int[] board, Piece[] tray)
        {
            foreach (var p in tray)
            {
                if (p != null && BoardOps.Fits(board, p)) return true;
            }
            return false;
        }
    }
}
