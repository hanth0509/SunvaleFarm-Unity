using UnityEngine;
using Utilities;

public class CurrencyManager : Singleton<CurrencyManager>
{
    protected override void AwakeSingleton()
    {
        startingBalance = currentBalance;
    }

    [SerializeField] private int currentBalance;
    private int startingBalance;

    public void ResetBalance() => currentBalance = startingBalance;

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
        currentBalance += amount;
    }

    public void SpendCurrency(int amount)
    {
        if (CanAfford(amount))
        {
            currentBalance -= amount;
        }
    }

}
