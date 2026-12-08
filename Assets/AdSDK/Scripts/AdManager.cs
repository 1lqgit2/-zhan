using System;
using System.Collections.Generic;
using UnityEngine;

// 广告平台枚举
public enum AdPlatformType
{
    [InspectorName("抖音小游戏")]
    TickTok,
    [InspectorName("TopOn聚合")]
    TopOn,
    [InspectorName("微信小游戏")]
    WebChat,
}


/// <summary>
/// 广告管理
/// </summary>
public class AdManager : MonoBehaviour
{
   // public GameObject aaa;

    private static AdManager instance;

    /// <summary>
    /// 全局唯一实例。
    /// 这里用属性而不是裸静态字段：初始场景 Loadscreen 是「additive 加载 Master → 再卸载自己」的流程，
    /// 一旦静态字段指向的物体被场景卸载销毁，属性会自动重新找一个，避免 Instance 悄悄变成 null。
    /// </summary>
    public static AdManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindObjectOfType<AdManager>();
            }

            return instance;
        }
    }

    [Header("平台（已统一到 TikTokPlatform，此字段仅保留序列化兼容）")]
    public AdPlatformType adPlatformType = AdPlatformType.TickTok;
    [Header("小游戏ID（已废弃，请统一配置到场景的 AdmobAds 组件）")]
    public string AppId;
    [Header("激励视频广告位（已废弃，请统一配置到场景的 AdmobAds 组件）")]
    public List<string> videoAdIdList = new();
    [Header("插屏广告位（已废弃，请统一配置到场景的 AdmobAds 组件）")]

    public List<string> interAdIdList = new();

    private IAdPlatform cachedPlatform = null;

    /// <summary>
    /// 复用 AdmobAds 创建的那一个平台实例。
    /// 原来这里自己 new TikTokPlatform，结果同一款游戏跑了两套广告实例：
    /// 两套各自创建插屏、各自维护 15s/30s 频控，日志里会出现两个不同广告位同时 createInterstitialAd:fail。
    /// </summary>
    private IAdPlatform platFormIns
    {
        get
        {
            var ads = GameController.Instance != null ? GameController.Instance.admobAds : null;
            var current = ads != null ? ads.Platform : null;

            // 平台实例被重建过就跟着换，避免一直用着已失效的旧对象
            if (current != cachedPlatform)
            {
                cachedPlatform = current;
            }

            return cachedPlatform;
        }
    }

    private float lastAdClickTime;

     void Awake()
    {
        if (instance != null && instance != this)
        {
            // 已经有一个实例了（通常是初始场景里的那个），本场景内的重复实例直接销毁，
            // 避免广告平台被初始化两次。
            // 先 enabled=false：Destroy 是延迟到帧末执行的，不禁用的话本帧 Start() 仍会跑，
            // 会把 TT.InitSDK 和广告平台再初始化一遍。
            enabled = false;
            Destroy(gameObject);
            return;
        }

        instance = this;

        // 关键：LoadscreenScene 用 LoadSceneAsync(1, Additive) 加载 Master，随后 UnloadSceneAsync(0)
        // 卸载初始场景。AdManager 如果留在初始场景里，会跟着一起被销毁，静态 Instance 变成
        // 「已销毁对象」（Unity 里 == null 为 true），点广告时就报「场景里没有 AdManager」。
        // 所以这里把它移到根节点并设为跨场景常驻。
        if (transform.parent != null)
        {
            transform.SetParent(null, true);
        }

        if (transform.root == transform)
        {
            DontDestroyOnLoad(gameObject);
            Debug.Log("[广告] AdManager 已设为跨场景常驻");
        }
        else
        {
            Debug.LogWarning("[广告] AdManager 不在根节点，无法跨场景常驻，切换场景后广告可能失效");
        }
    }

    private void Start()
    {
        // 广告平台实例统一由 AdmobAds 在 TT.InitSDK 成功回调之后创建，
        // 这里不再重复调用 InitSDK，也不再 new 第二个 TikTokPlatform。
        if (!string.IsNullOrEmpty(this.AppId))
        {
            Debug.Log("[广告] AdManager 上的 AppId/广告位已废弃，实际生效的是场景中 AdmobAds 组件上的配置");
        }

        this.lastAdClickTime = Time.time;
    }

    /// <summary>
    /// 播放插屏广告
    /// 广告位由 TikTokPlatform 内部持有（来自 AdmobAds 配置），这里不传 ID，
    /// 避免用 AdManager 上的旧广告位把已经预热好的实例顶掉重建。
    /// </summary>
    public void ShowInterstitialAd()
    {
        var platform = this.platFormIns;
        if (platform == null)
        {
            Debug.LogWarning("[广告] 广告平台尚未就绪，本次插屏跳过");
            return;
        }

        platform.ShowInterstitialAd(null);
    }

    /// <summary>
    /// 跳转场景
    /// </summary>
    /// <param name="onSuccess">成功回调</param>
    /// <param name="onFail">失败回调</param>
    public void NavigateToScene(Action onSuccess = null, Action<string> onFail = null)
    {
        if (this.platFormIns == null)
        {
            Debug.LogError("广告平台实例未初始化，无法跳转场景");
            onFail?.Invoke("广告平台实例未初始化");
            return;
        }
        
        try
        {
            this.platFormIns.NavigateToScene(onSuccess, onFail);
        }
        catch (Exception e)
        {
            Debug.LogError($"跳转场景时发生异常：{e.Message}");
            onFail?.Invoke($"跳转场景时发生异常：{e.Message}");
        }
    }
    public void ShareGame(Action<bool> callBack = null)
    {
        this.platFormIns?.ShareGame(callBack);
    }

    /// <summary>
    /// 播放激励视频广告
    /// </summary>
    /// <param name="onSuccess">成功回调</param>
    /// <param name="onFail">失败回调</param>
    public void ShowRewardedVideoAd(Action onSuccess, Action<string> onFail)
    {
        if (!this.CheckTimeLimit())
            return;
        
        if (this.platFormIns == null)
        {
            Debug.LogError("广告平台实例未初始化，无法显示广告");
            onFail?.Invoke("广告平台实例未初始化");
            return;
        }
        
        try
        {
            // 传空表示沿用平台内部已配置好的广告位，不触发实例重建
            this.platFormIns.ShowRewardedVideoAd(null, onSuccess, onFail);
        }
        catch (Exception e)
        {
            Debug.LogError($"显示广告时发生异常：{e.Message}");
            onFail?.Invoke($"显示广告时发生异常：{e.Message}");
        }
    }


    // 限制 0.5 秒内广告只能触发一次
    private bool CheckTimeLimit()
    {
        if (Time.time - lastAdClickTime < 0.5f)
        {
            Debug.LogWarning("广告点击过于频繁，请稍后再试。");
            return false;
        }
        lastAdClickTime = Time.time;
        return true;
    }
}
