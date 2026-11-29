using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 设置界面控制器：
/// - 自动查找子物体中的「关闭按钮」和「退出游戏」按钮
/// - 关闭按钮 → 隐藏整个设置界面 (SetActive(false))
/// - 退出游戏按钮 → Application.Quit()
/// 挂在「设置界面」预制件的根物体上。
/// </summary>
public class SettingPanelController : MonoBehaviour
{
    [Header("按钮名字匹配（子物体名包含即可）")]
    [Tooltip("关闭按钮名字关键字，找到后自动绑定关闭界面")]
    public string closeBtnKeyword = "关闭";
    [Tooltip("退出游戏按钮名字关键字，找到后自动绑定退出游戏")]
    public string quitBtnKeyword = "退出";

    [Header("手动引用（留空则自动查找）")]
    public Button closeButton;
    public Button quitButton;

    void Awake()
    {
        if (closeButton == null)
            closeButton = FindButtonByKeyword(closeBtnKeyword);
        if (quitButton == null)
            quitButton = FindButtonByKeyword(quitBtnKeyword);

        if (closeButton != null)
            closeButton.onClick.AddListener(ClosePanel);
        else
            Debug.LogWarning("[SettingPanelController] 没找到关闭按钮（名字含「" + closeBtnKeyword + "」）");

        if (quitButton != null)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            // 浏览器 / 小游戏里 Application.Quit 无效，点了会卡住；直接隐藏退出按钮
            quitButton.gameObject.SetActive(false);
#else
            quitButton.onClick.AddListener(QuitGame);
#endif
        }
        else
            Debug.LogWarning("[SettingPanelController] 没找到退出游戏按钮（名字含「" + quitBtnKeyword + "」）");

        EnsureMusicSlider();
    }

    /// <summary>设置界面右侧加一个短滑块：开/关音乐（存档 PlayerPrefs）</summary>
    void EnsureMusicSlider()
    {
        foreach (Slider existing in GetComponentsInChildren<Slider>(true))
            if (existing.name.Contains("音乐")) return;

        Font font = UIFont.Get();

        GameObject sliderGo = new GameObject("音乐滑块", typeof(RectTransform), typeof(Slider));
        RectTransform rt = (RectTransform)sliderGo.transform;
        rt.SetParent(transform, false);
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.sizeDelta = new Vector2(170f, 44f);
        rt.anchoredPosition = new Vector2(-40f, -70f);

        GameObject bgGo = new GameObject("Background", typeof(RectTransform), typeof(Image));
        RectTransform bgRt = (RectTransform)bgGo.transform;
        bgRt.SetParent(rt, false);
        bgRt.anchorMin = new Vector2(0f, 0.5f); bgRt.anchorMax = new Vector2(1f, 0.5f);
        bgRt.sizeDelta = new Vector2(0f, 12f); bgRt.anchoredPosition = Vector2.zero;
        bgGo.GetComponent<Image>().color = new Color(0.82f, 0.76f, 0.66f, 1f);

        GameObject fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        RectTransform fillRt = (RectTransform)fillGo.transform;
        fillRt.SetParent(bgRt, false);
        fillRt.anchorMin = Vector2.zero; fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = fillRt.offsetMax = Vector2.zero;
        fillGo.GetComponent<Image>().color = new Color(0.45f, 0.78f, 0.62f, 1f);

        GameObject handleGo = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        RectTransform handleRt = (RectTransform)handleGo.transform;
        handleRt.SetParent(bgRt, false);
        handleRt.sizeDelta = new Vector2(26f, 26f);
        handleGo.GetComponent<Image>().color = new Color(1f, 0.96f, 0.9f, 1f);

        Slider slider = sliderGo.GetComponent<Slider>();
        slider.fillRect = fillRt;
        slider.handleRect = handleRt;
        slider.targetGraphic = handleGo.GetComponent<Image>();
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = true;

        bool on = BgmController.Instance == null || BgmController.Instance.MusicEnabled;
        slider.value = on ? 1f : 0f;
        slider.onValueChanged.AddListener(v =>
        {
            if (BgmController.Instance != null) BgmController.Instance.SetMusicEnabled(v > 0.5f);
        });

        GameObject labelGo = new GameObject("音乐文字", typeof(RectTransform), typeof(Text));
        RectTransform labelRt = (RectTransform)labelGo.transform;
        labelRt.SetParent(rt, false);
        labelRt.anchorMin = labelRt.anchorMax = new Vector2(0f, 0.5f);
        labelRt.pivot = new Vector2(1f, 0.5f);
        labelRt.sizeDelta = new Vector2(90f, 36f);
        labelRt.anchoredPosition = new Vector2(-6f, 0f);
        Text label = labelGo.GetComponent<Text>();
        label.font = font;
        label.text = "音乐";
        label.fontSize = 26;
        label.alignment = TextAnchor.MiddleRight;
        label.color = new Color(0.35f, 0.27f, 0.2f);
    }

    /// <summary>关闭整个设置界面（SetActive(false)）</summary>
    public void ClosePanel()
    {
        gameObject.SetActive(false);
    }

    /// <summary>退出游戏（编辑器里用 EditorApplication.isPlaying = false 方便调试）</summary>
    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_WEBGL
        // 浏览器 / 小游戏无法主动退出：关掉设置面板即可，避免 QuitCleanup 卡死
        ClosePanel();
#else
        Application.Quit();
#endif
    }

    /// <summary>在所有子物体（含未激活）中找名字含关键字的 Button</summary>
    Button FindButtonByKeyword(string keyword)
    {
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            if (!t.name.Contains(keyword)) continue;
            Button btn = t.GetComponent<Button>();
            if (btn != null) return btn;
        }
        return null;
    }
}
