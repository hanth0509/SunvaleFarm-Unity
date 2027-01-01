using UnityEngine;
using Utilities;

public class CurrencyManager : Singleton<CurrencyManager>
{
    private const string BalanceKey = "Sunvale.GoldBalance";
    protected override void AwakeSingleton()
    {
        startingBalance = currentBalance;
        currentBalance = PlayerPrefs.GetInt(BalanceKey, startingBalance);
    }

    [SerializeField] private int currentBalance;
    private int startingBalance;

    public void ResetBalance()
    {
        currentBalance = startingBalance;
        SaveBalance();
    }

    public int GetBalance()
    {
        return currentBalance;
    }

    public bool CanAfford(int amount)
    {
        return currentBalance >= amount;
    }

    public void AddCurrency(int amount)
    {
        currentBalance = (int)System.Math.Min((long)currentBalance + amount, int.MaxValue);
        SaveBalance();
    }

    public void SpendCurrency(int amount)
    {
        if (CanAfford(amount))
        {
            currentBalance -= amount;
            SaveBalance();
        }
    }

    private void SaveBalance()
    {
        PlayerPrefs.SetInt(BalanceKey, currentBalance);
        PlayerPrefs.Save();
    }

}
