using System;

public abstract class IAdPlatform
{
    /* 调起侧边栏 */
    public abstract void NavigateToScene(Action onSuccess, Action<string> onFail);

    /* 激励视频广告 */
    public abstract void ShowRewardedVideoAd(string adId, Action onSuccess, Action<string> onFail, Action onClose = null);

    /* 插屏广告 */
    public abstract void ShowInterstitialAd(string adId, Action onClose = null);

    /** 游戏分享 */
    public abstract void ShareGame(Action<bool> callBack);

    /** 每帧驱动，用于广告实例的失败重试等内部计时；不需要的实现可以不重写 */
    public virtual void Tick(float deltaTime) { }
}