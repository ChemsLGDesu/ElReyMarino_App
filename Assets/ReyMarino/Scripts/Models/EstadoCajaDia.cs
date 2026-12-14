using System;
using System.Collections.Generic;

namespace ReyMarino.Models
{
    [Serializable]
    public sealed class EstadoCajaDia
    {
        public string fecha = FechaHora.FechaLocalHoy();
        public string abiertaUtc = FechaHora.AhoraUtcIso();
        public string cerradaUtc = string.Empty;
        public bool cerrada;
        public List<VentaCerradaData> ventas = new List<VentaCerradaData>();

        public int CantidadTickets => ventas != null ? ventas.Count : 0;
        public bool TieneVentas => CantidadTickets > 0;
        public bool EsDeHoy => fecha == FechaHora.FechaLocalHoy();

        public float TotalVendido
        {
            get
            {
                float total = 0f;

                if (ventas == null)
                {
                    return total;
                }

                for (int i = 0; i < ventas.Count; i++)
                {
                    if (ventas[i] != null)
                    {
                        total += ventas[i].total;
                    }
                }

                return total;
            }
        }

        public float TotalEfectivo => TotalPor(MedioPago.Efectivo);
        public float TotalYape => TotalPor(MedioPago.Yape);
        public float TotalPlin => TotalPor(MedioPago.Plin);
        public float TotalTarjeta => TotalPor(MedioPago.Tarjeta);

        public int CantidadMenus
        {
            get
            {
                int cantidad = 0;

                if (ventas == null)
                {
                    return cantidad;
                }

                for (int i = 0; i < ventas.Count; i++)
                {
                    if (ventas[i] != null)
                    {
                        cantidad += ventas[i].CantidadMenus;
                    }
                }

                return cantidad;
            }
        }

        public int CantidadPlatos
        {
            get
            {
                int cantidad = 0;

                if (ventas == null)
                {
                    return cantidad;
                }

                for (int i = 0; i < ventas.Count; i++)
                {
                    if (ventas[i] != null)
                    {
                        cantidad += ventas[i].CantidadPlatos;
                    }
                }

                return cantidad;
            }
        }

        public float TotalPor(MedioPago medio)
        {
            float total = 0f;

            if (ventas == null)
            {
                return total;
            }

            for (int i = 0; i < ventas.Count; i++)
            {
                if (ventas[i] != null && ventas[i].medioPago == medio)
                {
                    total += ventas[i].total;
                }
            }

            return total;
        }

        public void Registrar(VentaCerradaData venta)
        {
            if (venta == null)
            {
                return;
            }

            ventas.Add(venta);
        }

        public void Cerrar()
        {
            if (cerrada)
            {
                return;
            }

            cerrada = true;
            cerradaUtc = FechaHora.AhoraUtcIso();
        }

        public void Sanear()
        {
            if (ventas == null)
            {
                ventas = new List<VentaCerradaData>();
            }

            if (string.IsNullOrWhiteSpace(fecha))
            {
                fecha = FechaHora.FechaLocalHoy();
            }

            if (string.IsNullOrWhiteSpace(abiertaUtc))
            {
                abiertaUtc = FechaHora.AhoraUtcIso();
            }

            for (int i = 0; i < ventas.Count; i++)
            {
                if (ventas[i] != null)
                {
                    ventas[i].Sanear();
                }
            }
        }
    }
}
