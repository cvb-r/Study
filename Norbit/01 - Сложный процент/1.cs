using System;
using System.Globalization;
using System.Text;

public class Function
{
    #region Methods

    /// <summary>
    /// Рассчитывает сложный процент по годам и возвращает результат в виде строки.
    /// </summary>
    public static string CalculateDeposit(float initialDeposit, int years, float interestRate)
    {
        var result = new StringBuilder();
        var currentAmount = (double)initialDeposit;
        var culture = CultureInfo.InvariantCulture;
        
        for (var i = 1; i <= years; i++)
        {
            currentAmount += currentAmount * (interestRate / 100.0);
            result.AppendLine($"Год {i}: {currentAmount.ToString("F2", culture)} руб.");
        }
        
        return result.ToString().TrimEnd();
    }

    #endregion
}