using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace ChromaHide
{
    /// <summary>
    /// AdMob interstitial cadence: one full-screen ad after every 2 multiplayer rounds or every
    /// 3 solo rounds. Initialises the Google Mobile Ads SDK behind the UMP consent flow and
    /// preloads the next interstitial so it opens without a hitch at the results break.
    /// </summary>
    public class AdManager : MonoBehaviour
    {
        public static AdManager Instance;

        private const string LogTag = "[ChromaHide] ads ";
        private const float RetryBaseDelay = 30f;
        private const float RetryMaxDelay = 300f;

        private InterstitialAd interstitial;
        private bool started;
        private bool initializing;
        private bool initialized;
        private bool loading;
        private bool showing;
        private float retryAt = -1f;
        private float retryDelay = RetryBaseDelay;
        private bool pausedAudio;

        public bool PrivacyOptionsRequired { get; private set; }
        public bool AdsInitialized => initialized;

        public static bool Supported => Application.platform == RuntimePlatform.Android;

        /// <summary>Returns the persistent ad manager, creating it on first use.</summary>
        public static AdManager Ensure()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("Ad Manager");
            DontDestroyOnLoad(go);
            return go.AddComponent<AdManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            DestroyInterstitial();
        }

        public void Init()
        {
            if (!Supported)
            {
                Debug.Log(LogTag + "skipped on " + Application.platform);
                return;
            }
            if (started) return;
            started = true;
            ConsentRequestParameters request = new ConsentRequestParameters();
            ConsentInformation.Update(request, OnConsentInfoUpdated);
        }

        private void OnConsentInfoUpdated(FormError consentError)
        {
            if (consentError != null)
                Debug.LogWarning(LogTag + "consent update failed: " + consentError.Message);
            ConsentForm.LoadAndShowConsentFormIfRequired(formError =>
            {
                if (formError != null)
                    Debug.LogWarning(LogTag + "consent form failed: " + formError.Message);
                RefreshPrivacyOptions();
                if (ConsentInformation.CanRequestAds()) InitializeAds();
                else Debug.Log(LogTag + "ads not allowed by consent status");
            });
        }

        private void RefreshPrivacyOptions()
        {
            PrivacyOptionsRequired = ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
        }

        private void InitializeAds()
        {
            if (initialized || initializing) return;
            initializing = true;
            MobileAds.Initialize(status =>
            {
                GoogleMobileAds.Common.MobileAdsEventExecutor.ExecuteInUpdate(() =>
                {
                    initializing = false;
                    initialized = status != null;
                    if (!initialized)
                    {
                        Debug.LogWarning(LogTag + "initialization failed");
                        return;
                    }
                    Debug.Log(LogTag + "initialized");
                    LoadInterstitial();
                });
            });
        }

        private void Update()
        {
            if (!Supported || !initialized || interstitial != null || loading) return;
            if (retryAt > 0f && Time.unscaledTime >= retryAt)
            {
                retryAt = -1f;
                LoadInterstitial();
            }
        }

        /// <summary>
        /// Called once per completed round. Counts rounds per mode in PlayerPrefs and opens the
        /// interstitial on the 2nd multiplayer round or the 3rd solo round.
        /// </summary>
        public void OnRoundCompleted(bool multiplayer)
        {
            string mode = multiplayer ? "multiplayer" : "solo";
            int target = multiplayer ? AdConfig.MultiplayerRoundsPerAd : AdConfig.SoloRoundsPerAd;
            string key = multiplayer ? AdConfig.MultiplayerRoundsKey : AdConfig.SoloRoundsKey;
            int rounds = PlayerPrefs.GetInt(key, 0) + 1;
            if (rounds < target)
            {
                PlayerPrefs.SetInt(key, rounds);
                PlayerPrefs.Save();
                Debug.Log(LogTag + mode + " round " + rounds + "/" + target + ", no ad this round");
                return;
            }
            PlayerPrefs.SetInt(key, 0);
            PlayerPrefs.Save();
            Debug.Log(LogTag + mode + " round " + target + "/" + target + ", showing interstitial");
            ShowInterstitial();
        }

        private void ShowInterstitial()
        {
            if (!Supported)
            {
                Debug.Log(LogTag + "interstitial skipped on " + Application.platform);
                return;
            }
            if (interstitial == null || !interstitial.CanShowAd())
            {
                Debug.LogWarning(LogTag + "interstitial not ready");
                if (!loading && retryAt < 0f) LoadInterstitial();
                return;
            }
            showing = true;
            pausedAudio = AudioListener.pause;
            AudioListener.pause = true;
            try
            {
                interstitial.Show();
            }
            catch (System.Exception e)
            {
                Debug.LogWarning(LogTag + "interstitial show threw: " + e.Message);
                FinishAd();
                ScheduleRetry();
            }
        }

        private void LoadInterstitial()
        {
            if (!Supported || !initialized || loading || interstitial != null) return;
            loading = true;
            AdRequest request = new AdRequest();
            InterstitialAd.Load(AdConfig.AndroidInterstitialUnitId, request, (InterstitialAd ad, LoadAdError error) =>
            {
                GoogleMobileAds.Common.MobileAdsEventExecutor.ExecuteInUpdate(() =>
                {
                    loading = false;
                    if (error != null || ad == null)
                    {
                        Debug.LogWarning(LogTag + "interstitial load failed: " + (error != null ? error.ToString() : "no ad"));
                        ScheduleRetry();
                        return;
                    }
                    Debug.Log(LogTag + "interstitial loaded");
                    retryDelay = RetryBaseDelay;
                    interstitial = ad;
                    interstitial.OnAdFullScreenContentOpened += HandleAdOpened;
                    interstitial.OnAdFullScreenContentClosed += HandleAdClosed;
                    interstitial.OnAdFullScreenContentFailed += HandleAdFailed;
                });
            });
        }

        private void ScheduleRetry()
        {
            retryAt = Time.unscaledTime + retryDelay;
            retryDelay = Mathf.Min(retryDelay * 2f, RetryMaxDelay);
        }

        private void HandleAdOpened()
        {
            GoogleMobileAds.Common.MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                Debug.Log(LogTag + "interstitial opened");
            });
        }

        private void HandleAdClosed()
        {
            GoogleMobileAds.Common.MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                FinishAd();
                DestroyInterstitial();
                LoadInterstitial();
            });
        }

        private void HandleAdFailed(AdError error)
        {
            GoogleMobileAds.Common.MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                Debug.LogWarning(LogTag + "interstitial failed to show: " + (error != null ? error.ToString() : "unknown"));
                FinishAd();
                DestroyInterstitial();
                ScheduleRetry();
            });
        }

        private void FinishAd()
        {
            if (!showing) return;
            showing = false;
            AudioListener.pause = pausedAudio;
        }

        private void DestroyInterstitial()
        {
            if (interstitial == null) return;
            interstitial.OnAdFullScreenContentOpened -= HandleAdOpened;
            interstitial.OnAdFullScreenContentClosed -= HandleAdClosed;
            interstitial.OnAdFullScreenContentFailed -= HandleAdFailed;
            interstitial.Destroy();
            interstitial = null;
        }

        public void ShowPrivacyOptions()
        {
            if (!Supported) return;
            ConsentForm.ShowPrivacyOptionsForm(error =>
            {
                if (error != null) Debug.LogWarning(LogTag + "privacy options failed: " + error.Message);
            });
        }
    }
}
