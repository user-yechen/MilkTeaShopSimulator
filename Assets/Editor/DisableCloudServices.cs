using UnityEditor;
using UnityEngine;

/// <summary>
/// 一键关闭 Unity 云服务统计（Analytics / Crash Reporting / Ads / Performance Reporting）。
/// 菜单：奶茶店/工具/关闭 Unity 云服务
/// 关闭后构建不再向 cdp.cloud.unity3d.com 上报事件，隐私政策里的「不联网」才成立。
/// </summary>
public static class DisableCloudServices
{
    [MenuItem("奶茶店/工具/关闭 Unity 云服务", false, 300)]
    public static void Apply()
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/UnityConnectSettings.asset");
        if (assets == null || assets.Length == 0)
        {
            Debug.LogError("[Cloud] 找不到 ProjectSettings/UnityConnectSettings.asset");
            return;
        }

        foreach (Object asset in assets)
        {
            var so = new SerializedObject(asset);

            SetBool(so, "m_Enabled", false);

            foreach (string name in new[]
            {
                "UnityAnalyticsSettings",
                "CrashReportingSettings",
                "UnityAdsSettings",
                "PerformanceReportingSettings",
                "UnityPurchasingSettings"
            })
            {
                SerializedProperty group = so.FindProperty(name);
                if (group == null) continue;
                SetBool(group, "m_Enabled", false);
                SetBool(group, "m_InitializeOnStartup", false);
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        AssetDatabase.SaveAssets();
        Debug.Log("[Cloud] 已关闭 Unity Analytics / Crash Reporting / Ads / Performance Reporting / Purchasing");
    }

    static void SetBool(SerializedObject so, string path, bool value)
    {
        SerializedProperty p = so.FindProperty(path);
        if (p != null && p.propertyType == SerializedPropertyType.Boolean) p.boolValue = value;
    }

    static void SetBool(SerializedProperty parent, string path, bool value)
    {
        SerializedProperty p = parent.FindPropertyRelative(path);
        if (p != null && p.propertyType == SerializedPropertyType.Boolean) p.boolValue = value;
    }
}
