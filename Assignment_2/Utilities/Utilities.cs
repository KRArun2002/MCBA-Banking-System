namespace Assignment_2.Utilities
{
    public static class Utilities
    {
        public static bool HasMoreThanTwoDecimalPlaces(this decimal value)
        {
            return decimal.Round(value, 2) != value;
        }
    }
}