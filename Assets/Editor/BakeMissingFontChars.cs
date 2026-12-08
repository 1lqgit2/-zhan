using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 把 UI 中使用但不在字体图集里的汉字烘焙进 DroidSansFallback SDF 图集。
/// 背景：项目字体图集为 Dynamic 模式，但构建包运行时动态添加字形未生效，
/// 导致 WinBox「下一关」、HomeScene「主页/挑战」、NoInternetBox 文字显示空白。
/// 编辑器加载后自动执行一次；也可通过菜单 Tools/烘焙缺字到字体图集 手动执行。
/// </summary>
public static class BakeMissingFontChars
{
    private const string FontPath = "Assets/AdSDK/Font/DroidSansFallback SDF.asset";

    /// <summary>全项目 UI 文本扫描出的缺字集合</summary>
    private const string CharsToAdd = "战挑主页接查检络网请连定确提示下一";

    [InitializeOnLoadMethod]
    private static void AutoRun()
    {
        if (SessionState.GetBool("BakeMissingFontCharsDone", false)) return;
        SessionState.SetBool("BakeMissingFontCharsDone", true);
        // 延迟到编辑器空闲时执行，避免初始化阶段资源未就绪
        EditorApplication.delayCall += () => Bake(false);
    }

    [MenuItem("Tools/烘焙缺字到字体图集")]
    private static void BakeFromMenu() => Bake(true);

    private static void Bake(bool verboseWhenDone)
    {
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font == null)
        {
            Debug.LogError("[烘焙字体] 找不到字体资产: " + FontPath);
            return;
        }

        var sb = new StringBuilder();
        foreach (var c in CharsToAdd)
            if (!font.HasCharacter(c)) sb.Append(c);

        if (sb.Length == 0)
        {
            if (verboseWhenDone) Debug.Log("[烘焙字体] 所有缺字都已在图集中，无需处理。");
            return;
        }

        bool ok = font.TryAddCharacters(sb.ToString());
        if (ok)
        {
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[烘焙字体] 已把 {sb.Length} 个字烘焙进图集: {sb} (WinBox/HomeScene/NoInternetBox 文字将正常显示)");
        }
        else
        {
            Debug.LogError("[烘焙字体] TryAddCharacters 失败，请确认字体资产导入设置 (Include Font Data 必须开启)");
        }
    }
}
