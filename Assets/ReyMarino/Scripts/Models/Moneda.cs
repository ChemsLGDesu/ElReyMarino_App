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

        /// <summary>Interpreta montos escritos por el cajero: acepta "20", "20.50", "20,50" y "S/ 20".</summary>
        public static bool TryParsear(string valor, out float monto)
        {
            monto = 0f;

            if (string.IsNullOrWhiteSpace(valor))
            {
                return false;
            }

            string limpio = valor.Replace("S/.", string.Empty)
                .Replace("S/", string.Empty)
                .Replace(',', '.')
                .Trim();

            return float.TryParse(limpio, NumberStyles.Float, CultureInfo.InvariantCulture, out monto);
        }
    }
}
