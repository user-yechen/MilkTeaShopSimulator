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

        EnsureMusicSwitch();
    }

    Slider musicSlider;

    /// <summary>绑定预制件里的「音乐开关」：点击切换，不响应拖动</summary>
    void EnsureMusicSwitch()
    {
        Transform sw = FindTransform("音乐开关");
        if (sw == null)
        {
            Debug.LogWarning("[SettingPanelController] 设置界面里找不到「音乐开关」");
            return;
        }

        // 预制件里的滑块只用来显示状态，禁止拖动
        musicSlider = sw.GetComponentInChildren<Slider>(true);
        if (musicSlider != null) musicSlider.interactable = false;

        // 点击区域：有 Image 就复用，没有就加一张透明图
        Image hit = sw.GetComponent<Image>();
        if (hit == null) hit = sw.gameObject.AddComponent<Image>();
        hit.raycastTarget = true;
        if (hit.color.a <= 0.001f) hit.color = new Color(1f, 1f, 1f, 0f);

        Button btn = sw.GetComponent<Button>();
        if (btn == null) btn = sw.gameObject.AddComponent<Button>();
        btn.targetGraphic = hit;
        btn.transition = Selectable.Transition.None;
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(ToggleMusic);

        RefreshMusicVisual();
    }

    void ToggleMusic()
    {
        bool on = BgmController.Instance == null || !BgmController.Instance.MusicEnabled;
        if (BgmController.Instance != null) BgmController.Instance.SetMusicEnabled(on);
        RefreshMusicVisual();
    }

    void RefreshMusicVisual()
    {
        if (musicSlider == null) return;
        bool on = BgmController.Instance == null || BgmController.Instance.MusicEnabled;
        musicSlider.SetValueWithoutNotify(on ? 1f : 0f);
    }

    Transform FindTransform(string keyword)
    {
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
            if (t.name.Contains(keyword)) return t;
        return null;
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
