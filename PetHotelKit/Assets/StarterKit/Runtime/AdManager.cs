using System;
using System.Collections.Concurrent;
using UnityEngine;
#if GOOGLE_MOBILE_ADS
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
#endif

namespace GameKit
{
    /// <summary>
    /// AdMob — Google policy ke mutabiq:
    ///  • Pehle UMP consent (GDPR/privacy form) — consent ke baad hi ads load hote hain.
    ///  • Rewarded ads sirf user ki marzi se (button daba kar), reward sirf poora ad dekhne par.
    ///  • Interstitial sirf "natural break" par (ride poori hone ke baad), cooldown + frequency cap ke saath.
    ///  • Banner screen ke neeche, game buttons se alag (UI banner ke upar rakha gaya hai).
    ///  • TEST mode (KIT_LIVE_ADS define nahi) mein Google ke test IDs — apne phone par testing se account safe.
    ///    Play Store release ke liye: GameKit > Ads > Use LIVE ads.
    /// </summary>
    public class AdManager : MonoBehaviour
    {
        public static AdManager Instance { get; private set; }

#if KIT_LIVE_ADS
        // REAL AdMob IDs (GameConfig.cs se) — sirf Play Store release build mein
        private static string BannerId => GameConfig.BannerId;
        private static string RewardedId => GameConfig.RewardedId;
        private static string InterstitialId => GameConfig.InterstitialId;
        public const bool IsTestMode = false;
#else
        // Google ke official TEST IDs — inpar click karne se account ko koi khatra nahi
        private const string BannerId = "ca-app-pub-3940256099942544/9214589741";
        private const string RewardedId = "ca-app-pub-3940256099942544/5224354917";
        private const string InterstitialId = "ca-app-pub-3940256099942544/1033173712";
        public const bool IsTestMode = true;
#endif

        [Header("Interstitial rules (policy-safe)")]
        public int ridesBetweenInterstitials = 5;      // har 5 rides ke baad zyada se zyada ek
        public float minSecondsBetweenInterstitials = 150f;
        public float noInterstitialFirstSeconds = 180f; // game khulte hi koi interstitial nahi

        public bool IsInitialized { get; private set; }
        public bool BannerVisible { get; private set; }
        public event Action OnAdsChanged;

        private readonly ConcurrentQueue<Action> mainThread = new ConcurrentQueue<Action>();
        private Action pendingReward;
        private bool rewardEarned;
        private int ridesSinceInterstitial;
        private float lastInterstitialTime = -9999f;
        private bool wantBanner = true;

#if GOOGLE_MOBILE_ADS
        private BannerView bannerView;
        private RewardedAd rewardedAd;
        private InterstitialAd interstitialAd;
        private bool loadingRewarded, loadingInterstitial;
#endif

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeAds();
        }

        private void Update()
        {
            while (mainThread.TryDequeue(out var a)) { try { a(); } catch (Exception e) { Debug.LogException(e); } }
        }

        private void Post(Action a) => mainThread.Enqueue(a);

        // ------------------------------------------------------------------
        // Consent + init
        // ------------------------------------------------------------------
        public void InitializeAds()
        {
#if GOOGLE_MOBILE_ADS
            var request = new ConsentRequestParameters();
            ConsentInformation.Update(request, updateError =>
            {
                Post(() =>
                {
                    if (updateError != null) Debug.LogWarning("[AdManager] Consent update error: " + updateError.Message);
                    ConsentForm.LoadAndShowConsentFormIfRequired(formError =>
                    {
                        Post(() =>
                        {
                            if (formError != null) Debug.LogWarning("[AdManager] Consent form error: " + formError.Message);
                            if (ConsentInformation.CanRequestAds()) StartSdk();
                            OnAdsChanged?.Invoke();
                        });
                    });
                });
            });
            // Pichli baar ka consent mojood ho to foran shuru
            if (ConsentInformation.CanRequestAds()) StartSdk();
#else
            Debug.Log("[AdManager] AdMob SDK nahi — ads simulated.");
            IsInitialized = true;
#endif
        }

#if GOOGLE_MOBILE_ADS
        private void StartSdk()
        {
            if (IsInitialized) return;
            IsInitialized = true;
            MobileAds.SetRequestConfiguration(new RequestConfiguration
            {
                MaxAdContentRating = MaxAdContentRating.T,
            });
            MobileAds.Initialize(status => Post(() =>
            {
                Debug.Log("[AdManager] AdMob ready (" + (IsTestMode ? "TEST ads" : "LIVE ads") + ")");
                LoadRewarded();
                LoadInterstitial();
                if (wantBanner) ShowBanner();
            }));
        }
#endif

        public bool PrivacyOptionsRequired
        {
            get
            {
#if GOOGLE_MOBILE_ADS
                return ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
#else
                return false;
#endif
            }
        }

        /// <summary>Settings > "Privacy Options" — user consent dobara badal sake (policy requirement).</summary>
        public void ShowPrivacyOptions(Action<string> done)
        {
#if GOOGLE_MOBILE_ADS
            ConsentForm.ShowPrivacyOptionsForm(err => Post(() => done?.Invoke(err?.Message)));
#else
            done?.Invoke(null);
#endif
        }

        // ------------------------------------------------------------------
        // Banner
        // ------------------------------------------------------------------
        public void ShowBanner()
        {
            wantBanner = true;
#if GOOGLE_MOBILE_ADS
            if (!IsInitialized) return;
            if (bannerView == null)
            {
                AdSize size = AdSize.GetCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(AdSize.FullWidth);
                bannerView = new BannerView(BannerId, size, AdPosition.Bottom);
                bannerView.OnBannerAdLoadFailed += e => Debug.LogWarning("[AdManager] Banner load failed: " + e.GetMessage());
                bannerView.LoadAd(new AdRequest());
            }
            bannerView.Show();
#endif
            BannerVisible = true;
            OnAdsChanged?.Invoke();
        }

        public void HideBanner()
        {
            wantBanner = false;
#if GOOGLE_MOBILE_ADS
            bannerView?.Hide();
#endif
            BannerVisible = false;
            OnAdsChanged?.Invoke();
        }

        // ------------------------------------------------------------------
        // Rewarded (sirf user ki marzi se)
        // ------------------------------------------------------------------
        public bool RewardedReady
        {
            get
            {
#if GOOGLE_MOBILE_ADS
                return rewardedAd != null && rewardedAd.CanShowAd();
#else
                return true;
#endif
            }
        }

#if GOOGLE_MOBILE_ADS
        private void LoadRewarded()
        {
            if (!IsInitialized || loadingRewarded || (rewardedAd != null && rewardedAd.CanShowAd())) return;
            loadingRewarded = true;
            RewardedAd.Load(RewardedId, new AdRequest(), (ad, error) => Post(() =>
            {
                loadingRewarded = false;
                if (error != null || ad == null)
                {
                    Debug.LogWarning("[AdManager] Rewarded load failed: " + error?.GetMessage());
                    Invoke(nameof(LoadRewarded), 30f);
                    return;
                }
                rewardedAd = ad;
                ad.OnAdFullScreenContentClosed += () => Post(OnRewardedClosed);
                ad.OnAdFullScreenContentFailed += e => Post(OnRewardedClosed);
                OnAdsChanged?.Invoke();
            }));
        }

        private void OnRewardedClosed()
        {
            rewardedAd?.Destroy();
            rewardedAd = null;
            lastInterstitialTime = Time.realtimeSinceStartup; // rewarded ke foran baad interstitial nahi
            var cb = pendingReward;
            bool earned = rewardEarned;
            pendingReward = null;
            rewardEarned = false;
            if (earned) cb?.Invoke();
            LoadRewarded();
            OnAdsChanged?.Invoke();
        }
#endif

        /// <summary>Reward tabhi milta hai jab user poora ad dekhe. Ad tayyar na ho to onUnavailable.</summary>
        public void ShowRewardedAd(Action onReward, Action onUnavailable = null)
        {
#if GOOGLE_MOBILE_ADS
            if (!RewardedReady) { LoadRewarded(); onUnavailable?.Invoke(); return; }
            pendingReward = onReward;
            rewardEarned = false;
            rewardedAd.Show(reward => Post(() => rewardEarned = true));
#else
            onReward?.Invoke();
#endif
        }

        // Purane code ke liye
        public void ShowRewardedInterstitialAd(Action onReward) => ShowRewardedAd(onReward);

        // ------------------------------------------------------------------
        // Interstitial (sirf natural break par, frequency cap ke saath)
        // ------------------------------------------------------------------
#if GOOGLE_MOBILE_ADS
        private void LoadInterstitial()
        {
            if (!IsInitialized || loadingInterstitial || (interstitialAd != null && interstitialAd.CanShowAd())) return;
            loadingInterstitial = true;
            InterstitialAd.Load(InterstitialId, new AdRequest(), (ad, error) => Post(() =>
            {
                loadingInterstitial = false;
                if (error != null || ad == null) { Invoke(nameof(LoadInterstitial), 60f); return; }
                interstitialAd = ad;
                ad.OnAdFullScreenContentClosed += () => Post(() => { interstitialAd?.Destroy(); interstitialAd = null; LoadInterstitial(); });
                ad.OnAdFullScreenContentFailed += e => Post(() => { interstitialAd?.Destroy(); interstitialAd = null; LoadInterstitial(); });
            }));
        }
#endif

        /// <summary>Ride poori hone par call karo. Sirf tab ad dikhata hai jab saari shartein poori hon. True = ad dikha.</summary>
        public bool OnRideCompleted()
        {
            ridesSinceInterstitial++;
            if (ridesSinceInterstitial < ridesBetweenInterstitials) return false;
            if (Time.realtimeSinceStartup < noInterstitialFirstSeconds) return false;
            if (Time.realtimeSinceStartup - lastInterstitialTime < minSecondsBetweenInterstitials) return false;
#if GOOGLE_MOBILE_ADS
            if (interstitialAd == null || !interstitialAd.CanShowAd()) { LoadInterstitial(); return false; }
            ridesSinceInterstitial = 0;
            lastInterstitialTime = Time.realtimeSinceStartup;
            interstitialAd.Show();
            return true;
#else
            ridesSinceInterstitial = 0;
            lastInterstitialTime = Time.realtimeSinceStartup;
            Debug.Log("[AdManager] Simulated interstitial.");
            return false;
#endif
        }

        /// <summary>Round / level khatam hone par call karo (interstitial, frequency cap ke saath).</summary>
        public bool OnRoundCompleted() => OnRideCompleted();

        private void OnDestroy()
        {
#if GOOGLE_MOBILE_ADS
            if (Instance == this) { bannerView?.Destroy(); rewardedAd?.Destroy(); interstitialAd?.Destroy(); }
#endif
        }
    }
}
