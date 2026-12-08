using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
#if UNITY_WEBGL && !UNITY_EDITOR
using TTSDK;
#endif

/// <summary>
/// 广告入口。
/// 对外接口保持与原 AppLovin MAX 版本一致，内部改为抖音小游戏 SDK（激励视频 + 插屏）。
/// </summary>
public class AdmobAds : MonoBehaviour
{
    #region 抖音广告配置

    [Header("抖音小游戏 AppID（用于统计回传，可留空）")]
    public string AppId = "";

    [Header("激励视频广告位 ID（可填多个，随机使用）")]
    public List<string> videoAdIdList = new List<string> { "13a9ij4f853g9a1abm" };

    [Header("插屏广告位 ID（可填多个，随机使用）")]
    public List<string> interAdIdList = new List<string> { "267opbvkyti6chi55t" };

    private IAdPlatform platform;

    #endregion

    // 以下字段保留，兼容旧代码 / 场景序列化
    public bool offBanner;
    public float countdownAds;
    public float countdownAdsOpenAppAds;
    public bool IsMRecReady;
    public bool wasShowMer;
    private bool _isInited;
    public bool canShowOpenAppAds;
    public bool wasShowOpenAppAdsInGame;
    public bool lockShowOpenAppAds;
    public int coutOpenAdsLoad;
    public bool showingMREC;

    /// <summary>
    /// 全局唯一的广告平台实例。
    /// AdManager 等旧入口通过它复用同一套实例，避免同一款游戏里创建两套广告平台
    /// （两套会重复创建广告实例、各自维护频控，还会出现不同广告位同时报错的情况）。
    /// </summary>
    public IAdPlatform Platform => platform;

    public bool IsReady => _isInited && platform != null;

    private bool _initStarted;

    public void Init()
    {
        // 幂等：GameController.SetUp 可能被重复调用，不能重复跑 InitSDK 和创建平台
        if (_initStarted)
        {
            return;
        }
        _initStarted = true;

        coutOpenAdsLoad = 0;
        lockShowOpenAppAds = false;
        canShowOpenAppAds = false;
        wasShowOpenAppAdsInGame = false;
        IsMRecReady = false;
        countdownAds = 10000;
        countdownAdsOpenAppAds = 1000;

        CheckResetCaping();
        InitTTSdkAndCreatePlatform();
    }

    /// <summary>
    /// 广告实例必须等 TT.InitSDK 成功回调之后再创建。
    /// 之前的写法是发起 InitSDK 后立刻同步 new TikTokPlatform，
    /// 构造函数里紧接着 CreateInterstitialAd + Load，此时 SDK 尚未就绪，
    /// 插屏会直接同步返回 createInterstitialAd:fail。
    /// </summary>
    private void InitTTSdkAndCreatePlatform()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        try
        {
            TT.InitSDK((code, env) =>
            {
                if (code == 0)
                {
                    Debug.Log("[抖音SDK] 初始化完成");
                }
                else
                {
                    Debug.LogWarning($"[抖音SDK] 初始化失败，错误码 {code}（广告可能不可用）");
                }
                CreatePlatform();
            });
        }
        catch (Exception e)
        {
            Debug.LogWarning("[抖音SDK] 初始化异常：" + e.Message);
            CreatePlatform();
        }
#else
        CreatePlatform();
#endif
    }

    private void CreatePlatform()
    {
        if (platform != null)
        {
            return;
        }

        if (string.IsNullOrEmpty(GetRandVideoAdId()) || string.IsNullOrEmpty(GetRandScreenAdId()))
        {
            Debug.LogWarning("[抖音广告] 未配置广告位 ID。请在场景中 AdmobAds 组件的 videoAdIdList / interAdIdList 里填写抖音后台申请的广告位。");
        }

        platform = new TikTokPlatform(AppId, GetRandVideoAdId(), GetRandScreenAdId());
        _isInited = true;
        Debug.Log($"[抖音广告] 广告平台已就绪，AppId={AppId}，激励={GetRandVideoAdId()}，插屏={GetRandScreenAdId()}");
    }

    private static string CleanAdId(string id)
    {
        return string.IsNullOrEmpty(id) ? string.Empty : id.Trim();
    }

    // 同一次启动内固定广告位，避免每次 GetRand 都重新随机：
    // 配置了多个广告位时，随机结果变化会被 TikTokPlatform 判定成「广告位变化」而反复重建实例。
    private string fixedVideoAdId;
    private string fixedScreenAdId;

    private string GetRandVideoAdId()
    {
        if (!string.IsNullOrEmpty(fixedVideoAdId))
        {
            return fixedVideoAdId;
        }
        if (videoAdIdList == null || videoAdIdList.Count == 0)
        {
            return string.Empty;
        }
        fixedVideoAdId = CleanAdId(videoAdIdList[UnityEngine.Random.Range(0, videoAdIdList.Count)]);
        return fixedVideoAdId;
    }

    private string GetRandScreenAdId()
    {
        if (!string.IsNullOrEmpty(fixedScreenAdId))
        {
            return fixedScreenAdId;
        }
        if (interAdIdList == null || interAdIdList.Count == 0)
        {
            return string.Empty;
        }
        fixedScreenAdId = CleanAdId(interAdIdList[UnityEngine.Random.Range(0, interAdIdList.Count)]);
        return fixedScreenAdId;
    }

    #region 插屏

    public UnityAction actionInterstitialClose;

    public int amountInterClick
    {
        get { return PlayerPrefs.GetInt("Amount_Inter_Click", 0); }
        set { PlayerPrefs.SetInt("Amount_Inter_Click", value); }
    }

    public int amountLoadFailInter
    {
        get { return PlayerPrefs.GetInt("Amount_Load_Fail_Inter", 0); }
        set { PlayerPrefs.SetInt("Amount_Load_Fail_Inter", value); }
    }

    public DateTime timeLoadFailInter
    {
        get
        {
            var timeLoad = DateTime.Now.AddSeconds(0);
            if (PlayerPrefs.HasKey("Time_Load_Fail_Inter"))
            {
                var binaryDateTime = long.Parse(PlayerPrefs.GetString("Time_Load_Fail_Inter"));
                timeLoad = DateTime.FromBinary(binaryDateTime);
            }
            return timeLoad;
        }
        set { PlayerPrefs.SetString("Time_Load_Fail_Inter", DateTime.Now.ToBinary().ToString()); }
    }

    public bool IsLoadedInterstitial()
    {
        // 抖音广告由 SDK 自动预加载，广告位配置好即可尝试播放；具体的加载状态由 SDK 内部管理。
        return !string.IsNullOrEmpty(GetRandScreenAdId());
    }

    public void ShowInterstitial(bool isShowImmediatly = false, string actionWatchLog = "other", UnityAction actionIniterClose = null, string level = null)
    {
        if (GameController.Instance.useProfile.IsRemoveAds)
        {
            actionIniterClose?.Invoke();
            return;
        }

        if (isShowImmediatly)
        {
            ShowInterstitialHandle(isShowImmediatly, actionWatchLog, actionIniterClose, level);
            return;
        }

        if (UseProfile.LevelEggChest >= RemoteConfigController.GetFloatConfig(FirebaseConfig.LEVEL_START_SHOW_INITSTIALL, 1))
        {
            if (countdownAds > RemoteConfigController.GetFloatConfig(FirebaseConfig.DELAY_SHOW_INITSTIALL, 90))
            {
                ShowInterstitialHandle(isShowImmediatly, actionWatchLog, actionIniterClose, level);
            }
            else
            {
                actionIniterClose?.Invoke();
            }
        }
        else
        {
            actionIniterClose?.Invoke();
        }
    }

    private void ShowInterstitialHandle(bool isShowImmediatly = false, string actionWatchLog = "other", UnityAction actionIniterClose = null, string level = null)
    {
        lockShowOpenAppAds = true;

        if (!_isInited)
        {
            Init();
        }

        if (IsLoadedInterstitial() && platform != null)
        {
            actionInterstitialClose = actionIniterClose;
            platform.ShowInterstitialAd(GetRandScreenAdId(), OnInterstitialClosed);

            if (!isShowImmediatly)
            {
                countdownAds = 0;
            }

            GameController.Instance.AnalyticsController.LogInterShow();
            UseProfile.NumberOfAdsInDay = UseProfile.NumberOfAdsInDay + 1;
            UseProfile.NumberOfAdsInPlay = UseProfile.NumberOfAdsInPlay + 1;
            AppsFlyerManager.Instance.SendEvent(AFEvents.AF_INTERS_LOGICGAME, null);
            GameController.Instance.AnalyticsController.LogInterLoad();
        }
        else
        {
            actionIniterClose?.Invoke();
            amountLoadFailInter++;
        }
    }

    private void OnInterstitialClosed()
    {
        lockShowOpenAppAds = false;
        GameController.Instance.AnalyticsController.LogInterReady();
        GameController.Instance.AnalyticsController.HandleFireEvent_Total_Inter_Count();
        AppsFlyerManager.Instance.SendEvent(AFEvents.AF_INTERS_DISPLAYED, null);

        // 原 MAX 版本在插屏关闭时会补发激励回调（激励视频未就绪时的降级路径）
        _actionRewardVideo?.Invoke();
        _actionRewardVideo = null;

        _actionClose?.Invoke();
        _actionClose = null;

        actionInterstitialClose?.Invoke();
        actionInterstitialClose = null;
    }

    #endregion

    #region 激励视频

    private UnityAction _actionClose;
    private UnityAction _actionRewardVideo;
    private UnityAction _actionNotLoadedVideo;
    private ActionWatchVideo actionWatchVideo;

    public int amountVideoRewardClick
    {
        get { return PlayerPrefs.GetInt("Amount_VideoReward_Click", 0); }
        set { PlayerPrefs.SetInt("Amount_VideoReward_Click", value); }
    }

    public bool IsLoadedVideoReward()
    {
        return !string.IsNullOrEmpty(GetRandVideoAdId());
    }

    public bool IsLoadedAds()
    {
        return IsLoadedVideoReward() || IsLoadedInterstitial();
    }

    public bool ShowVideoReward(UnityAction actionReward, UnityAction actionNotLoadedVideo, UnityAction actionClose, ActionWatchVideo actionType, string level)
    {
        Debug.Log("[抖音广告] 请求激励视频：" + actionType);
        lockShowOpenAppAds = true;

        if (Application.internetReachability == NetworkReachability.NotReachable)
        {
            actionNotLoadedVideo?.Invoke();
            GameController.Instance.AnalyticsController.LogWatchVideo(actionType, true, false, level);
            return false;
        }

        actionWatchVideo = actionType;
        GameController.Instance.AnalyticsController.LogRequestVideoReward(actionType.ToString());

        if (!_isInited)
        {
            Init();
        }

        if (IsLoadedVideoReward() && platform != null)
        {
            _actionNotLoadedVideo = actionNotLoadedVideo;
            _actionClose = actionClose;
            _actionRewardVideo = actionReward;

            platform.ShowRewardedVideoAd(GetRandVideoAdId(),
                () =>
                {
                    var rewardAction = _actionRewardVideo;
                    _actionRewardVideo = null;
                    countdownAds = 0;
                    GameController.Instance.AnalyticsController.LogVideoRewardShowDone(actionWatchVideo.ToString());
                    rewardAction?.Invoke();
                },
                (message) =>
                {
                    Debug.LogWarning("[抖音广告] 激励视频未成功：" + message);
                    var failAction = _actionNotLoadedVideo;
                    _actionNotLoadedVideo = null;
                    GameController.Instance.AnalyticsController.LogWatchVideo(actionWatchVideo, false, true, level);
                    failAction?.Invoke();
                },
                () =>
                {
                    lockShowOpenAppAds = false;
                    var closeAction = _actionClose;
                    _actionClose = null;
                    closeAction?.Invoke();
                });

            GameController.Instance.AnalyticsController.LogWatchVideo(actionType, true, true, level);
            GameController.Instance.AnalyticsController.LogVideoRewardShow(actionWatchVideo.ToString());
            GameController.Instance.AnalyticsController.LogVideoRewardShow();
            AppsFlyerManager.Instance.SendEvent(AFEvents.AF_REWARDED_LOGICGAME, null);
            countdownAds += RemoteConfigController.GetFloatConfig(FirebaseConfig.PLUS_SECOND_AFTER_WACTH_REWARD, 30);
            GameController.Instance.AnalyticsController.HandleFireEvent_Total_Reward_Count();
            return true;
        }

        if (IsLoadedInterstitial() && platform != null)
        {
            // 激励视频不可用时，沿用原逻辑降级为插屏，关闭后发放奖励。
            _actionNotLoadedVideo = actionNotLoadedVideo;
            _actionClose = actionClose;
            _actionRewardVideo = actionReward;
            ShowInterstitial(isShowImmediatly: true, actionType.ToString(), actionIniterClose: () => { }, level);
            GameController.Instance.AnalyticsController.LogWatchVideo(actionType, true, true, level);
            return true;
        }

        Debug.LogWarning("[抖音广告] 没有可用的广告");
        actionNotLoadedVideo?.Invoke();
        GameController.Instance.AnalyticsController.LogWatchVideo(actionType, false, true, level);
        return false;
    }

    #endregion

    #region Banner（抖音小游戏无 Banner 广告位，保留接口兼容）

    public int amountBanerClick
    {
        get { return PlayerPrefs.GetInt("Amount_Baner_Click", 0); }
        set { PlayerPrefs.SetInt("Amount_Baner_Click", value); }
    }

    public int amountLoadFailBaner
    {
        get { return PlayerPrefs.GetInt("Amount_Load_Fail_Baner", 0); }
        set { PlayerPrefs.SetInt("Amount_Load_Fail_Baner", value); }
    }

    public DateTime timeLoadFailBaner
    {
        get
        {
            var timeLoad = DateTime.Now.AddSeconds(0);
            if (PlayerPrefs.HasKey("Time_Load_Fail_Baner"))
            {
                var binaryDateTime = long.Parse(PlayerPrefs.GetString("Time_Load_Fail_Baner"));
                timeLoad = DateTime.FromBinary(binaryDateTime);
            }
            return timeLoad;
        }
        set { PlayerPrefs.SetString("Time_Load_Fail_Baner", DateTime.Now.ToBinary().ToString()); }
    }

    public void InitializeBannerAds()
    {
        Debug.Log("[抖音广告] 抖音小游戏不提供 Banner 广告，已忽略 Banner 初始化");
    }

    public void DestroyBanner()
    {
        // 无 Banner，保留空实现
    }

    public void ShowBanner()
    {
        // 无 Banner，保留空实现
    }

    #endregion

    #region Limit Click

    public DateTime ToDayAds
    {
        get
        {
            if (!PlayerPrefs.HasKey("TODAY_ADS"))
                PlayerPrefs.SetString("TODAY_ADS", DateTime.Now.AddDays(-1).ToString());
            return DateTime.Parse(PlayerPrefs.GetString("TODAY_ADS"));
        }
        set { PlayerPrefs.SetString("TODAY_ADS", value.ToString()); }
    }

    public void CheckResetCaping()
    {
        amountLoadFailInter = 0;
        amountLoadFailBaner = 0;
        amountInterClick = 0;
        amountBanerClick = 0;
        amountVideoRewardClick = 0;
        ToDayAds = DateTime.Now;
    }

    #endregion

    private void OnLevelWasLoaded(int level)
    {
        _actionRewardVideo = null;
        _actionClose = null;
        actionInterstitialClose = null;
    }

    private void Update()
    {
        countdownAds += Time.unscaledDeltaTime;
        // 驱动广告平台内部的失败重试（插屏创建失败后按退避重新创建）
        platform?.Tick(Time.unscaledDeltaTime);
    }
}
