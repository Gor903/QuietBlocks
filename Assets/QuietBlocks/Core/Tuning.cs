namespace QuietBlocks.Core
{
    // Весь баланс собран здесь, подкручивается без правки логики
    public static class Tuning
    {
        // Очки за очистку: линий × линий × ClearUnit × комбо
        public static int ClearUnit = 10;

        // Потолок множителя серии
        public static int ComboMax = 10;

        // Бонус за полностью пустое поле
        public static int FullClearBonus = 300;

        // Попыток перегенерировать набор из трёх фигур
        public static int DealAttempts = 20;

        // Насколько заполненность поля давит на размер фигур
        public static double SizePressure = 0.35;
    }
}
