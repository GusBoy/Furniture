namespace Shipper.Application.Shipments;

/// <summary>FurnitureCommon.Utils.RoundDownToNintyNine: declared values end in .99 (under 100) or 9.99.</summary>
public static class PriceRounding
{
    public static double RoundDownToNinetyNine(double number)
    {
        if (number < 1)
        {
            return 0.99;
        }

        if (number < 100)
        {
            var whole = Math.Truncate(number);
            return number - whole < 0.5 ? whole - 1 + 0.99 : whole + 0.99;
        }

        var tens = Math.Truncate(number / 10) * 10;
        return number - tens < 5 ? tens - 10 + 9.99 : tens + 9.99;
    }
}
