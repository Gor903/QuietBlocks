using System;

namespace QuietBlocks.Game
{
    // Заглушка рекламы, позже сюда подключается мобильный SDK
    public static class Ads
    {
        public static void ShowInterstitial()
        {
        }

        // Награда не выдана, пока заглушка не заменена настоящим SDK
        public static void ShowRewarded(Action<bool> onFinished)
        {
            onFinished?.Invoke(false);
        }

        public static void ShowBanner()
        {
        }

        public static void HideBanner()
        {
        }
    }
}
