using System.Globalization;

namespace ReyMarino.Models
{
    public static class Moneda
    {
        public const string Simbolo = "S/.";

        public static string Formatear(float monto)
        {
            return Simbolo + " " + monto.ToString("0.00", CultureInfo.InvariantCulture);
        }

        public static string FormatearSinSimbolo(float monto)
        {
            return monto.ToString("0.00", CultureInfo.InvariantCulture);
        }
    }
}
