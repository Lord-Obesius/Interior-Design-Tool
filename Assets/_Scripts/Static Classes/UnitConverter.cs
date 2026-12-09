using UnityEngine;

public static class UnitConverter
{
    private const float CM_PER_INCH = 2.54f;
    private const int INCHES_PER_FOOT = 12;

    public static float InchesToCentimeters(float inches)
    {
        return inches * CM_PER_INCH;
    }

    public static float CentimetersToInches(float centimeters)
    {
        return centimeters / CM_PER_INCH;
    }

    public static int InchesToWholeFeet(float inches)
    {
        return (int)inches / INCHES_PER_FOOT;
    }
}
