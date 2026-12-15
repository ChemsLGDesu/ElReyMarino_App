using System;
using System.Collections.Generic;

namespace ReyMarino.Models
{
    /// <summary>Orden abierta de un destino del salón o para llevar.</summary>
    [Serializable]
    public sealed class OrdenData
    {
        public string id = Guid.NewGuid().ToString("N");
        public string destinoId = DestinosSalon.ParaLlevarId;
        public TipoDestino tipoDestino = TipoDestino.ParaLlevar;
        public string cliente = string.Empty;
        public string telefono = string.Empty;
        public string creadaUtc = FechaHora.AhoraUtcIso();
        public string actualizadaUtc = FechaHora.AhoraUtcIso();
        public EstadoOrden estado = EstadoOrden.Abierta;
        public List<string> chips = new List<string>();
        public List<LineaPedidoData> lineas = new List<LineaPedidoData>();

        public bool EstaAbierta => estado == EstadoOrden.Abierta;
        public bool EstaVacia => lineas == null || lineas.Count == 0;
        public DateTime Creada => FechaHora.ParsearUtc(creadaUtc);
        public int MinutosTranscurridos => FechaHora.MinutosDesde(creadaUtc);
        public string NombreDestino => DestinosSalon.Nombre(destinoId);

        public float Total
        {
            get
            {
                float total = 0f;

                if (lineas == null)
                {
                    return total;
                }

                for (int i = 0; i < lineas.Count; i++)
                {
                    if (lineas[i] != null)
                    {
                        total += lineas[i].Subtotal;
                    }
                }

                return total;
            }
        }

        public int CantidadPlatos
        {
            get
            {
                int cantidad = 0;

                if (lineas == null)
                {
                    return cantidad;
                }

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

                if (lineas == null)
                {
                    return cantidad;
                }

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

        public void MarcarActualizada()
        {
            actualizadaUtc = FechaHora.AhoraUtcIso();
        }

        public void AgregarLinea(LineaPedidoData linea)
        {
            if (linea == null)
            {
                return;
            }

            linea.esNuevo = true;
            lineas.Add(linea);
            MarcarActualizada();
        }

        public LineaPedidoData BuscarLinea(string idLinea)
        {
            if (string.IsNullOrWhiteSpace(idLinea) || lineas == null)
            {
                return null;
            }

            for (int i = 0; i < lineas.Count; i++)
            {
                if (lineas[i] != null && lineas[i].id == idLinea)
                {
                    return lineas[i];
                }
            }

            return null;
        }

        public bool QuitarLinea(string idLinea)
        {
            LineaPedidoData linea = BuscarLinea(idLinea);

            if (linea == null)
            {
                return false;
            }

            lineas.Remove(linea);
            MarcarActualizada();
            return true;
        }

        public void MarcarTodasComoVistas()
        {
            if (lineas == null)
            {
                return;
            }

            for (int i = 0; i < lineas.Count; i++)
            {
                if (lineas[i] != null)
                {
                    lineas[i].esNuevo = false;
                }
            }
        }

        public void AgregarChip(string chip)
        {
            if (string.IsNullOrWhiteSpace(chip))
            {
                return;
            }

            if (!chips.Contains(chip))
            {
                chips.Add(chip);
                MarcarActualizada();
            }
        }

        public void QuitarChip(string chip)
        {
            if (chips.Remove(chip))
            {
                MarcarActualizada();
            }
        }

        public OrdenData Clonar()
        {
            var copia = new OrdenData
            {
                id = id,
                destinoId = destinoId,
                tipoDestino = tipoDestino,
                cliente = cliente,
                telefono = telefono,
                creadaUtc = creadaUtc,
                actualizadaUtc = actualizadaUtc,
                estado = estado,
                chips = new List<string>(chips),
                lineas = new List<LineaPedidoData>()
            };

            for (int i = 0; i < lineas.Count; i++)
            {
                if (lineas[i] != null)
                {
                    copia.lineas.Add(lineas[i].Clonar());
                }
            }

            return copia;
        }

        public void Sanear()
        {
            if (lineas == null)
            {
                lineas = new List<LineaPedidoData>();
            }

            if (chips == null)
            {
                chips = new List<string>();
            }

            if (string.IsNullOrWhiteSpace(creadaUtc))
            {
                creadaUtc = FechaHora.AhoraUtcIso();
            }

            if (string.IsNullOrWhiteSpace(actualizadaUtc))
            {
                actualizadaUtc = creadaUtc;
            }

            for (int i = 0; i < lineas.Count; i++)
            {
                if (lineas[i] != null)
                {
                    lineas[i].Sanear();
                }
            }
        }
    }
}
