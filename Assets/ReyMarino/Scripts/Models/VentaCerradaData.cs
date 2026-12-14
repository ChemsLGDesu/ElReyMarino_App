using System;
using System.Collections.Generic;

namespace ReyMarino.Models
{
    [Serializable]
    public sealed class VentaCerradaData
    {
        public string ticket = string.Empty;
        public string idOrden = string.Empty;
        public string destinoId = string.Empty;
        public TipoDestino tipoDestino;
        public string cliente = string.Empty;
        public string telefono = string.Empty;
        public string fechaUtc = FechaHora.AhoraUtcIso();
        public string fechaLocal = FechaHora.FechaLocalHoy();
        public List<LineaPedidoData> lineas = new List<LineaPedidoData>();
        public float total;
        public MedioPago medioPago;
        public float montoRecibido;
        public float vuelto;

        public string HoraLocal => FechaHora.HoraLocal(fechaUtc);
        public string NombreDestino => DestinosSalon.Nombre(destinoId);

        public int CantidadPlatos
        {
            get
            {
                int cantidad = 0;

                for (int i = 0; i < lineas.Count; i++)
                {
                    if (lineas[i] != null)
                    {
                        cantidad += Math.Max(0, lineas[i].cantidad);
                    }
                }

                return cantidad;
            }
        }

        public int CantidadMenus
        {
            get
            {
                int cantidad = 0;

                for (int i = 0; i < lineas.Count; i++)
                {
                    if (lineas[i] != null && lineas[i].esMenuDelDia)
                    {
                        cantidad += Math.Max(0, lineas[i].cantidad);
                    }
                }

                return cantidad;
            }
        }

        public void Sanear()
        {
            if (lineas == null)
            {
                lineas = new List<LineaPedidoData>();
            }

            if (string.IsNullOrWhiteSpace(fechaUtc))
            {
                fechaUtc = FechaHora.AhoraUtcIso();
            }

            if (string.IsNullOrWhiteSpace(fechaLocal))
            {
                fechaLocal = FechaHora.FechaLocalHoy();
            }
        }
    }
}
