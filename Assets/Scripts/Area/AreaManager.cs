using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AreaManager : MonoBehaviour
{
    [SerializeField] private GameObject fences;
    
    public void BuyArea()
    {
        if (CurrencyManager.Instance.CanAfford(1000))
        {
            CurrencyManager.Instance.SpendCurrency(1000);
            fences.SetActive(false);
        }
    }
}
