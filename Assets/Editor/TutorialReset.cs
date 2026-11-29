using UnityEditor;
using UnityEngine;

/// <summary>测试用：清掉新手引导完成标记，下次运行重新触发。</summary>
public static class TutorialReset
{
    [MenuItem("奶茶店/工具/重置新手引导", false, 301)]
    public static void ResetTutorial()
    {
        PlayerPrefs.DeleteKey("newbie_done");
        PlayerPrefs.Save();
        Debug.Log("[Tutorial] 已重置：下次运行会重新触发新手引导");
    }
}
