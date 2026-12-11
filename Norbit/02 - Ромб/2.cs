using System;

public class Function
{
    #region Methods

    /// <summary>
    /// Выводит на экран ромб из символов X заданного размера.
    /// </summary>
    public static void PrintDiamond(int n)
    {
        for (var i = 0; i < n; i++)
        {
            var dist = Math.Abs(n / 2 - i);
            var spacesBefore = dist;
            var spacesBetween = n - 2 * dist - 2;
            var line = new string(' ', spacesBefore) + "X";
            
            if (spacesBetween >= 0)
            {
                line += new string(' ', spacesBetween) + "X";
            }
            
            Console.WriteLine(line);
        }
    }

    #endregion
}