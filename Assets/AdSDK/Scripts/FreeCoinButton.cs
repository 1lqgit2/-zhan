using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// TopPanel 上的「激励」按钮（jiliBtn）：点击直接拉起抖音激励视频，
/// 观看成功后发放金币（UseProfile.Coin 自带 CHANGE_COIN 事件，金币 UI 会自动刷新）。
/// 编辑器内不拉广告直接发放，便于本地验证按钮链路。
/// </summary>
public class FreeCoinButton : MonoBehaviour
{
    [SerializeField]
    private int rewardAmount = 100;

    private Button button;

    private void Start()
    {
        button = GetComponent<Button>();
        if (button != null)
            button.onClick.AddListener(OnClick);
    }

    private void OnDestroy()
    {
        if (button != null)
            button.onClick.RemoveListener(OnClick);
    }

    public void OnClick()
    {
        GameController.Instance.musicManager.PlayClickSound();

#if UNITY_EDITOR
        // 编辑器内无真实抖音广告环境，直接发放便于验证按钮与金币链路
        GrantReward();
#else
        GameController.Instance.admobAds.ShowVideoReward(
            GrantReward,
            null,
            null,
            ActionWatchVideo.WinBox_Claim_Coin,
            "jiliBtn");
#endif
    }

    private void GrantReward()
    {
        UseProfile.Coin += rewardAmount;
        Debug.Log("[广告] 激励视频完成，发放金币 " + rewardAmount);
    }
}
