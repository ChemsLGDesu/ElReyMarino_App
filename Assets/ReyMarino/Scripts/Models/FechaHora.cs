using System;
using System.Globalization;

namespace ReyMarino.Models
{
    public static class FechaHora
    {
        private const string FormatoFecha = "yyyy-MM-dd";
        private const string FormatoHora = "HH:mm";

        public static string AhoraUtcIso()
        {
            return DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        }

        public static string FechaLocalHoy()
        {
            return DateTime.Now.ToString(FormatoFecha, CultureInfo.InvariantCulture);
        }

        public static DateTime ParsearUtc(string valor)
        {
            if (DateTime.TryParse(valor, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime fecha))
            {
                return fecha;
            }

            return DateTime.UtcNow;
        }

        public static string HoraLocal(string utcIso)
        {
            return ParsearUtc(utcIso).ToLocalTime().ToString(FormatoHora, CultureInfo.InvariantCulture);
        }

        public static int MinutosDesde(string utcIso)
        {
            double minutos = (DateTime.UtcNow - ParsearUtc(utcIso)).TotalMinutes;
            return minutos < 0d ? 0 : (int)minutos;
        }
    }
}
