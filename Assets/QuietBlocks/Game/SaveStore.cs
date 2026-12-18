using UnityEngine;

namespace QuietBlocks.Game
{
    // Всё хранилище обёрнуто в try/catch, игра работает и без него
    public static class SaveStore
    {
        internal const string KeyBest = "quietblocks.best";
        internal const string KeySound = "quietblocks.sound";
        internal const string KeyGame = "quietblocks.game";

        static string Read(string key, string fallback)
        {
            try { return PlayerPrefs.GetString(key, fallback); }
            catch { return fallback; }
        }

        static bool Write(string key, string value)
        {
            try
            {
                PlayerPrefs.SetString(key, value);
                PlayerPrefs.Save();
                return true;
            }
            catch { return false; }
        }

        public static int LoadBest()
        {
            if (!int.TryParse(Read(KeyBest, "0"), out int n)) return 0;
            return n > 0 ? n : 0;
        }

        public static bool SaveBest(int score)
        {
            if (score <= LoadBest()) return false;
            return Write(KeyBest, score.ToString());
        }

        // По умолчанию звук включён
        public static bool LoadSound() => Read(KeySound, "1") != "0";

        public static bool SaveSound(bool on) => Write(KeySound, on ? "1" : "0");

        // Незаконченная партия, строка из GameSnapshot. Пустая строка значит, что продолжать нечего
        public static string LoadGame() => Read(KeyGame, "");

        public static bool SaveGame(string snapshot) => Write(KeyGame, snapshot ?? "");

        public static bool ClearGame() => Write(KeyGame, "");
    }
}
