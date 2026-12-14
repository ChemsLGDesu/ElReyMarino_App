using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using ReyMarino.Models;

namespace ReyMarino.Services
{
    /// <summary>Genera respaldos CSV compatibles con Excel (separador ';' y BOM UTF-8).</summary>
    public sealed class ExportService
    {
        private const char Separador = ';';

        private readonly string _carpetaExportaciones;

        public ExportService(string subcarpeta = "Exportaciones")
        {
            _carpetaExportaciones = Path.Combine(Application.persistentDataPath, subcarpeta);
        }

        public string ExportarCierreTurno(EstadoCajaDia cajaActual, IReadOnlyList<EstadoCajaDia> historialCerrado)
        {
            var constructor = new StringBuilder(4096);
            constructor.AppendLine("sep=;");
            constructor.AppendLine("Ticket;Fecha;Hora;Destino;Cliente;Telefono;MedioPago;Platos;Menus;Total;Recibido;Vuelto;Detalle");

            AgregarCaja(constructor, cajaActual);
            AgregarHistorial(constructor, historialCerrado);

            try
            {
                Directory.CreateDirectory(_carpetaExportaciones);
                string nombre = "Cierre_ElReyMarino_" + DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture) + ".csv";
                string ruta = Path.Combine(_carpetaExportaciones, nombre);
                File.WriteAllText(ruta, constructor.ToString(), new UTF8Encoding(true));
                Debug.Log("[Export] CSV generado en " + ruta);
                return ruta;
            }
            catch (Exception excepcion)
            {
                Debug.LogError("[Export] No se pudo generar el CSV: " + excepcion);
                return string.Empty;
            }
        }

        public string ExportarSoloCaja(EstadoCajaDia caja)
        {
            return ExportarCierreTurno(caja, Array.Empty<EstadoCajaDia>());
        }

        private static void AgregarHistorial(StringBuilder constructor, IReadOnlyList<EstadoCajaDia> historial)
        {
            if (historial == null)
            {
                return;
            }

            for (int i = 0; i < historial.Count; i++)
            {
                AgregarCaja(constructor, historial[i]);
            }
        }

        private static void AgregarCaja(StringBuilder constructor, EstadoCajaDia caja)
        {
            if (caja == null || caja.ventas == null)
            {
                return;
            }

            for (int i = 0; i < caja.ventas.Count; i++)
            {
                VentaCerradaData venta = caja.ventas[i];

                if (venta != null)
                {
                    AgregarVenta(constructor, venta);
                }
            }
        }

        private static void AgregarVenta(StringBuilder constructor, VentaCerradaData venta)
        {
            constructor.Append(Escapar(venta.ticket)).Append(Separador);
            constructor.Append(Escapar(venta.fechaLocal)).Append(Separador);
            constructor.Append(Escapar(venta.HoraLocal)).Append(Separador);
            constructor.Append(Escapar(venta.NombreDestino)).Append(Separador);
            constructor.Append(Escapar(venta.cliente)).Append(Separador);
            constructor.Append(Escapar(venta.telefono)).Append(Separador);
            constructor.Append(Escapar(venta.medioPago.Etiqueta())).Append(Separador);
            constructor.Append(venta.CantidadPlatos).Append(Separador);
            constructor.Append(venta.CantidadMenus).Append(Separador);
            constructor.Append(venta.total.ToString("0.00", CultureInfo.InvariantCulture)).Append(Separador);
            constructor.Append(venta.montoRecibido.ToString("0.00", CultureInfo.InvariantCulture)).Append(Separador);
            constructor.Append(venta.vuelto.ToString("0.00", CultureInfo.InvariantCulture)).Append(Separador);
            constructor.Append(Escapar(CrearDetalle(venta))).AppendLine();
        }

        private static string CrearDetalle(VentaCerradaData venta)
        {
            var detalle = new StringBuilder();

            for (int i = 0; i < venta.lineas.Count; i++)
            {
                LineaPedidoData linea = venta.lineas[i];

                if (linea == null)
                {
                    continue;
                }

                if (detalle.Length > 0)
                {
                    detalle.Append(" | ");
                }

                detalle.Append(linea.cantidad).Append('x').Append(' ').Append(linea.nombre);

                if (linea.esMenuDelDia)
                {
                    detalle.Append(" (").Append(linea.entradaMenu).Append(" + ").Append(linea.segundoMenu).Append(')');
                }
            }

            return detalle.ToString();
        }

        private static string Escapar(string valor)
        {
            string texto = valor ?? string.Empty;

            bool requiereComillas = texto.IndexOf(Separador) >= 0
                || texto.IndexOf('"') >= 0
                || texto.IndexOf('\r') >= 0
                || texto.IndexOf('\n') >= 0;

            if (!requiereComillas)
            {
                return texto;
            }

            return "\"" + texto.Replace("\"", "\"\"") + "\"";
        }
    }
}
