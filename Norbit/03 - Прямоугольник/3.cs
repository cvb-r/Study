using System;

#region Rectangle Class

/// <summary>
/// Класс, описывающий прямоугольник с вычислением периметра и площади.
/// </summary>
public class Rectangle
{
    #region Fields

    private double _x;
    private double _y;
    private double _width;
    private double _height;

    #endregion

    #region Constructor

    public Rectangle(double x, double y, double width, double height)
    {
        if (width < 0 || height < 0)
        {
            throw new ArgumentException("Ширина и высота не могут быть отрицательными!");
        }
        
        _x = x;
        _y = y;
        _width = width;
        _height = height;
    }

    #endregion

    #region Properties

    public double X => _x;
    public double Y => _y;
    public double Width => _width;
    public double Height => _height;
    public double Perimeter => 2 * (_width + _height);
    public double Area => _width * _height;

    #endregion

    #region Methods

    public override string ToString()
    {
        return $"Периметр: {Perimeter}, Площадь: {Area}";
    }

    #endregion
}

#endregion

#region Program Class

public class Program
{
    public static void Main()
    {
        var rect1 = new Rectangle(10, 20, 5, 3);
        Console.WriteLine(rect1.ToString());
        Console.WriteLine($"Периметр: {rect1.Perimeter}");
        Console.WriteLine($"Площадь: {rect1.Area}");
        Console.WriteLine();
        
        try
        {
            var rect2 = new Rectangle(0, 0, -5, 3);
        }
        catch (ArgumentException ex)
        {
            Console.WriteLine($"Ошибка: {ex.Message}");
        }
    }
}

#endregion