using UnityEngine;
using UnityEngine.UI;

public class AreaManager : MonoBehaviour
{
    [SerializeField] private GameObject fences;
    [SerializeField] private Button buyButton;

    internal const int AreaPrice = 1000;
    internal const int RequiredLevel = 3;

    private void OnEnable() => UpdateBuyButton();

    public void SetFenceGroup(GameObject fenceGroup)
    {
        fences = fenceGroup;
        if (isActiveAndEnabled)
            UpdateBuyButton();
    }

    private bool CanBuyArea()
    {
        var status = GameManager.Instance?.Player?.PlayerStatus;
        var currency = CurrencyManager.Instance;
        return fences != null && fences.activeInHierarchy && status != null &&
            status.Level >= RequiredLevel && currency != null && currency.CanAfford(AreaPrice);
    }

    private void UpdateBuyButton()
    {
        if (buyButton != null)
            buyButton.interactable = CanBuyArea();
    }

    public void BuyArea()
    {
        if (!CanBuyArea())
        {
            UpdateBuyButton();
            return;
        }

        CurrencyManager.Instance.SpendCurrency(AreaPrice);
        fences.SetActive(false);
        gameObject.SetActive(false);
    }
}
