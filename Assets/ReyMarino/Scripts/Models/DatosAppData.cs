using System;
using System.Collections.Generic;

namespace ReyMarino.Models
{
    /// <summary>Documento raíz persistido en JSON local.</summary>
    [Serializable]
    public sealed class DatosAppData
    {
        public const int VersionActual = 1;

        public int version = VersionActual;
        public string fechaTurno = FechaHora.FechaLocalHoy();
        public List<OrdenData> ordenes = new List<OrdenData>();
        public EstadoCajaDia caja = new EstadoCajaDia();
        public List<EstadoCajaDia> historialCajas = new List<EstadoCajaDia>();
        public MenuHoyData menuHoy = new MenuHoyData();
        public ConfiguracionData configuracion = new ConfiguracionData();

        public OrdenData BuscarOrdenAbierta(string destinoId)
        {
            if (string.IsNullOrWhiteSpace(destinoId) || ordenes == null)
            {
                return null;
            }

            for (int i = 0; i < ordenes.Count; i++)
            {
                OrdenData orden = ordenes[i];

                if (orden != null && orden.EstaAbierta && orden.destinoId == destinoId)
                {
                    return orden;
                }
            }

            return null;
        }

        public OrdenData BuscarOrden(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || ordenes == null)
            {
                return null;
            }

            for (int i = 0; i < ordenes.Count; i++)
            {
                if (ordenes[i] != null && ordenes[i].id == id)
                {
                    return ordenes[i];
                }
            }

            return null;
        }

        public bool QuitarOrden(string id)
        {
            OrdenData orden = BuscarOrden(id);
            return orden != null && ordenes.Remove(orden);
        }

        /// <summary>Cierra el turno anterior si cambió el día local y abre uno limpio.</summary>
        public void AsegurarTurnoActual()
        {
            if (caja == null)
            {
                caja = new EstadoCajaDia();
            }

            string hoy = FechaHora.FechaLocalHoy();

            if (caja.fecha == hoy && fechaTurno == hoy)
            {
                return;
            }

            if (historialCajas == null)
            {
                historialCajas = new List<EstadoCajaDia>();
            }

            if (caja.TieneVentas)
            {
                caja.Cerrar();
                historialCajas.Add(caja);
            }

            caja = new EstadoCajaDia();
            fechaTurno = hoy;
        }

        public void Sanear()
        {
            if (version <= 0)
            {
                version = VersionActual;
            }

            if (ordenes == null)
            {
                ordenes = new List<OrdenData>();
            }

            if (historialCajas == null)
            {
                historialCajas = new List<EstadoCajaDia>();
            }

            if (caja == null)
            {
                caja = new EstadoCajaDia();
            }

            if (menuHoy == null)
            {
                menuHoy = new MenuHoyData();
            }

            if (configuracion == null)
            {
                configuracion = new ConfiguracionData();
            }

            if (string.IsNullOrWhiteSpace(fechaTurno))
            {
                fechaTurno = FechaHora.FechaLocalHoy();
            }

            caja.Sanear();
            menuHoy.Sanear();

            for (int i = 0; i < ordenes.Count; i++)
            {
                if (ordenes[i] != null)
                {
                    ordenes[i].Sanear();
                }
            }

            for (int i = 0; i < historialCajas.Count; i++)
            {
                if (historialCajas[i] != null)
                {
                    historialCajas[i].Sanear();
                }
            }
        }
    }
}
