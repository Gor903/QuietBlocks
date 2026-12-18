using UnityEngine;

namespace QuietBlocks.Game
{
    // Все видимые игроку строки: русский на русской системе, английский на любой другой
    public static class Strings
    {
        static bool ru = Application.systemLanguage == SystemLanguage.Russian;

#if UNITY_INCLUDE_TESTS || UNITY_EDITOR
        // Шов для тестов и съёмки витрины, в сборку не попадает
        internal static bool TestRussian
        {
            get => ru;
            set => ru = value;
        }
#endif

        public static string Title => ru ? "Тихие блоки" : "Quiet Blocks";
        public static string HintTop => ru ? "тащите фигуры на поле" : "drag pieces onto the board";
        public static string HintBottom => ru ? "и собирайте строки и столбцы" : "and clear rows and columns";
        public static string Play => ru ? "Играть" : "Play";
        public static string Resume => ru ? "Продолжить" : "Continue";

        public static string GameOver => ru ? "Игра окончена" : "Game over";
        public static string ScoreLabel => ru ? "СЧЁТ" : "SCORE";
        public static string PlayAgain => ru ? "Играть снова" : "Play again";
        public static string NewRecord => ru ? "новый рекорд" : "new record";

        public static string RestartTitle => ru ? "Начать заново?" : "Start over?";
        public static string RestartYes => ru ? "Начать заново" : "Start over";
        public static string RestartNo => ru ? "Продолжить" : "Continue";

        public static string Exit => ru ? "Выйти" : "Exit";
        public static string ExitTitle => ru ? "Выйти из игры?" : "Leave the game?";
        public static string ExitSaved => ru ? "партия сохранится" : "your game will be saved";

        public static string PerfectClear => ru ? "ПОЛЕ ЧИСТО" : "BOARD CLEAR";

        public static string BestScore(int best) => ru ? $"лучший счёт {best}" : $"best score {best}";

        public static string Best(int best) => ru ? $"лучший {best}" : $"best {best}";

        public static string ScoreWillBeLost(int score) =>
            ru ? $"счёт {score} будет потерян" : $"score {score} will be lost";

        public static string Combo(int combo) => ru ? $"серия x{combo}" : $"streak x{combo}";

        public static string ComboBig(int combo) => ru ? $"СЕРИЯ x{combo}" : $"STREAK x{combo}";
    }
}
