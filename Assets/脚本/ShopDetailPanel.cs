using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 商品详情面板：读取 Resources/预制件/商品详情，填充图标、名称、售价、介绍；
/// 购买按钮直接扣款并升级，取消/关闭隐藏面板。
/// 由 ShopItem 点击时调用 Show()。
/// </summary>
public class ShopDetailPanel : MonoBehaviour
{
    static ShopDetailPanel instance;

    Image icon;
    Text nameText;
    Text priceText;
    Text descText;
    Button buyButton, cancelButton, closeButton;
    ShopItem current;

    public static void Show(ShopItem item)
    {
        if (item == null) return;
        if (instance == null) Ensure();

        if (instance == null)
        {
            ShopPurchaseDialog.ShowMessage("找不到商品详情预制件\nResources/预制件/商品详情");
            return;
        }

        instance.current = item;
        instance.Fill();
        instance.gameObject.SetActive(true);
        instance.transform.SetAsLastSibling();
    }

    static void Ensure()
    {
        GameObject prefab = Resources.Load<GameObject>("预制件/商品详情");
        if (prefab == null) return;

        Canvas canvas = Object.FindObjectOfType<Canvas>();
        if (canvas == null) return;

        GameObject go = Instantiate(prefab, canvas.transform, false);
        go.name = "商品详情";
        go.SetActive(false);
        instance = go.GetComponent<ShopDetailPanel>();
        if (instance == null) instance = go.AddComponent<ShopDetailPanel>();
        instance.Init();
    }

    void Init()
    {
        icon = Find<Image>("图标");
        nameText = Find<Text>("商品名");
        priceText = Find<Text>("售价");
        descText = Find<Text>("详情");
        buyButton = Find<Button>("购买按钮");
        cancelButton = Find<Button>("取消按钮");
        closeButton = Find<Button>("关闭按钮");

        if (buyButton != null) buyButton.onClick.AddListener(OnBuy);
        if (cancelButton != null) cancelButton.onClick.AddListener(Close);
        if (closeButton != null) closeButton.onClick.AddListener(Close);
    }

    void Fill()
    {
        ShopPriceTable.Entry info = current.Info;

        if (nameText != null) nameText.text = info.name;
        if (priceText != null) priceText.text = "售价：" + info.price;
        if (descText != null) descText.text = info.description;

        if (icon != null)
        {
            Sprite sprite = null;
            if (!string.IsNullOrEmpty(info.icon)) sprite = Resources.Load<Sprite>(info.icon);
            icon.sprite = sprite;
            icon.enabled = sprite != null;
        }
    }

    void OnBuy()
    {
        if (current == null) return;

        if (current.IsOwned)
        {
            ShopPurchaseDialog.ShowMessage("已拥有「" + current.Name + "」");
            return;
        }

        if (current.TryPurchase())
        {
            Fill();
            Close();
        }
    }

    void Close()
    {
        current = null;
        gameObject.SetActive(false);
    }

    T Find<T>(string keyword) where T : Component
    {
        foreach (T c in GetComponentsInChildren<T>(true))
            if (c.name.Contains(keyword)) return c;
        return null;
    }
}
