namespace ChromaHide
{
    /// <summary>
    /// AdMob identifiers and round cadence. SetupAll copies AndroidAppId into the Google Mobile
    /// Ads settings asset and the plugin manifest at build time.
    /// </summary>
    public static class AdConfig
    {
        public const string AndroidAppId = "ca-app-pub-2472377294378009~8203660044";
        public const string AndroidInterstitialUnitId = "ca-app-pub-2472377294378009/7292681866";

        public const int SoloRoundsPerAd = 3;
        public const int MultiplayerRoundsPerAd = 2;

        public const string SoloRoundsKey = "chroma-ads-solo-rounds";
        public const string MultiplayerRoundsKey = "chroma-ads-mp-rounds";
    }
}
