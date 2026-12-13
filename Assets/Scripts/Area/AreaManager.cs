using UnityEngine;

public class AreaManager : MonoBehaviour
{
    [SerializeField] private GameObject fences;

    private const int AreaPrice = 1000;

    public void SetFenceGroup(GameObject fenceGroup)
    {
        fences = fenceGroup;
    }

    public void BuyArea()
    {
        var currency = CurrencyManager.Instance;
        if (currency == null || fences == null)
        {
            Debug.LogWarning("Cannot claim the area without a currency manager and fence group.", this);
            return;
        }

        if (!fences.activeInHierarchy || !currency.CanAfford(AreaPrice))
            return;

        currency.SpendCurrency(AreaPrice);
        fences.SetActive(false);
    }
}
