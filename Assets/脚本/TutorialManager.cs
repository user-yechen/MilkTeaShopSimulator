using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 新手引导：仅新玩家触发（PlayerPrefs newbie_done=0）。
/// 流程：货架拿牛奶 → 倒入奶茶机 →（时间快进到 9:00）→ 取杯 → 放入奶茶机
///       → 选择液体 → 交给顾客 → 奖励 50 元（直接进钱包，不走营业额）→ 标记完成。
/// 顶部常驻一条任务提示；每完成一步弹一次提示框。
/// </summary>
public class TutorialManager : MonoBehaviour
{
    public static TutorialManager Instance { get; private set; }

    const string DoneKey = "newbie_done";
    const int Reward = 50;

    int step = 1;
    bool finished;
    Text guideText;
    GameObject panel;
    TeaMachine machine;

    readonly string[] tips =
    {
        "前往货架，拿取一瓶牛奶",
        "把牛奶倒入奶茶机",
        "时间快进到 9:00",
        "从杯架取一个杯子",
        "把杯子放进奶茶机",
        "在奶茶机上选择液体",
        "把做好的奶茶交给顾客",
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoAttach()
    {
        if (FindObjectOfType<TutorialManager>() != null) return;
        new GameObject("TutorialManager").AddComponent<TutorialManager>();
    }

    void Awake()
    {
        Instance = this;
        if (PlayerPrefs.GetInt(DoneKey, 0) == 1)
        {
            finished = true;
            enabled = false;
        }
    }

    void Start()
    {
        if (finished) return;

        machine = FindObjectOfType<TeaMachine>();
        EnsureUI();
        ShowStep();

        if (ShopManager.Instance != null) ShopManager.OnOrderCompleted += OnOrderCompleted;
    }

    void OnDestroy()
    {
        if (ShopManager.Instance != null) ShopManager.OnOrderCompleted -= OnOrderCompleted;
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (finished) return;
        if (machine == null) machine = FindObjectOfType<TeaMachine>();

        switch (step)
        {
            case 1:
                if (HoldingMilk()) Advance();
                break;

            case 2:
                if (machine != null && machine.GetRemaining("牛奶") > 0f)
                {
                    FastForwardToNine();
                    Advance();
                }
                break;

            case 3:
                // 时间快进是自动完成的，直接进入下一步
                Advance();
                break;

            case 4:
                if (CupInteract.Instance != null && CupInteract.Instance.HeldCup != null) Advance();
                break;

            case 5:
                if (machine != null && machine.CurrentCup != null) Advance();
                break;

            case 6:
                if (machine != null && machine.CurrentCup != null && machine.CurrentCup.isContained) Advance();
                break;
        }
    }

    static bool HoldingMilk()
    {
        GameObject held = ShelfInteract.HeldItem;
        if (held == null) return false;
        FluidProvider fp = held.GetComponent<FluidProvider>();
        return fp != null && !string.IsNullOrEmpty(fp.fluidName) && fp.fluidName.Contains("牛奶");
    }

    void FastForwardToNine()
    {
        GameClock clock = GameClock.Instance;
        if (clock == null) return;

        if (clock.Hour < 9) clock.SetTime(9, 0);
        ComingSoonTip.Show("时间快进到 9:00，顾客开始进店");
    }

    void Advance()
    {
        if (finished) return;

        step++;
        if (step > tips.Length)
        {
            Finish();
            return;
        }

        ShowStep();
        ComingSoonTip.Show(tips[step - 1]);
    }

    void ShowStep()
    {
        if (guideText == null) return;
        guideText.text = $"新手任务（{step}/{tips.Length}）：{tips[step - 1]}";
    }

    void OnOrderCompleted()
    {
        if (finished || step < 7) return;
        Finish();
    }

    void Finish()
    {
        if (finished) return;
        finished = true;

        if (GameClock.Instance != null) GameClock.Instance.AddToWallet(Reward);

        PlayerPrefs.SetInt(DoneKey, 1);
        PlayerPrefs.Save();

        if (panel != null) panel.SetActive(false);
        ComingSoonTip.Show($"新手任务完成！奖励 {Reward} 元已存入玩家余额");
        Debug.Log("[Tutorial] 新手引导完成，奖励 " + Reward + " 元");
    }

    void EnsureUI()
    {
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null) return;

        panel = new GameObject("新手引导条", typeof(RectTransform), typeof(Image));
        RectTransform rt = (RectTransform)panel.transform;
        rt.SetParent(canvas.transform, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.sizeDelta = new Vector2(760f, 72f);
        rt.anchoredPosition = new Vector2(0f, -24f);
        panel.GetComponent<Image>().color = new Color(0.35f, 0.22f, 0.15f, 0.82f);

        GameObject textGo = new GameObject("文字", typeof(RectTransform), typeof(Text));
        RectTransform tr = (RectTransform)textGo.transform;
        tr.SetParent(rt, false);
        tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
        tr.offsetMin = new Vector2(24f, 0f); tr.offsetMax = new Vector2(-24f, 0f);

        guideText = textGo.GetComponent<Text>();
        guideText.font = UIFont.Get();
        guideText.fontSize = 26;
        guideText.alignment = TextAnchor.MiddleCenter;
        guideText.color = new Color(1f, 0.94f, 0.85f);
        guideText.horizontalOverflow = HorizontalWrapMode.Overflow;
    }
}
