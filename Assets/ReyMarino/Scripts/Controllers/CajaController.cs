using System.Collections.Generic;
using System.IO;
using ReyMarino.Models;
using ReyMarino.Utils;
using UnityEngine;
using UnityEngine.UIElements;

namespace ReyMarino.Controllers
{
    /// <summary>Caja del turno: cobro con vuelto, KPIs, historial de tickets, exportación CSV y cierre.</summary>
    public sealed class CajaController
    {
        private readonly AppController _app;
        private readonly VisualElement _raiz;
        private readonly Dictionary<MedioPago, Button> _botonesPago = new Dictionary<MedioPago, Button>(4);

        private Label _kpiTotal;
        private Label _kpiEfectivo;
        private Label _kpiYape;
        private Label _kpiPlin;
        private Label _kpiTarjeta;
        private Label _kpiMenus;
        private Label _kpiPlatos;
        private Label _historialFecha;
        private Label _historialTotal;
        private Label _historialVacio;
        private Label _rutaExportacion;
        private VisualElement _historialTickets;

        private VisualElement _modal;
        private VisualElement _panelEfectivo;
        private VisualElement _panelDigital;
        private Label _cobroDestino;
        private Label _cobroTotal;
        private Label _cobroRecibido;
        private Label _cobroVuelto;
        private Label _cobroAviso;
        private Label _cobroDigitalTexto;
        private TextField _inputRecibido;
        private TextField _inputReferencia;
        private Button _btnConfirmar;

        private OrdenData _ordenCobro;
        private MedioPago _medio = MedioPago.Efectivo;
        private float _total;
        private float _recibido;
        private float _vuelto;
        private bool _iniciado;

        public CajaController(AppController app)
        {
            _app = app;
            _raiz = app.Raiz;
        }

        public void Inicializar()
        {
            if (_iniciado || _raiz == null)
            {
                return;
            }

            _iniciado = true;
            _kpiTotal = AsistenteUI.Buscar<Label>(_raiz, "kpi-total");
            _kpiEfectivo = AsistenteUI.Buscar<Label>(_raiz, "kpi-efectivo");
            _kpiYape = AsistenteUI.Buscar<Label>(_raiz, "kpi-yape");
            _kpiPlin = AsistenteUI.Buscar<Label>(_raiz, "kpi-plin");
            _kpiTarjeta = AsistenteUI.Buscar<Label>(_raiz, "kpi-tarjeta");
            _kpiMenus = AsistenteUI.Buscar<Label>(_raiz, "kpi-menus");
            _kpiPlatos = AsistenteUI.Buscar<Label>(_raiz, "kpi-platos");
            _historialFecha = AsistenteUI.Buscar<Label>(_raiz, "historial-fecha");
            _historialTotal = AsistenteUI.Buscar<Label>(_raiz, "historial-tickets-total");
            _historialVacio = AsistenteUI.Buscar<Label>(_raiz, "historial-vacio");
            _rutaExportacion = AsistenteUI.Buscar<Label>(_raiz, "historial-ruta-export");
            _historialTickets = AsistenteUI.Buscar<VisualElement>(_raiz, "historial-tickets");

            _modal = AsistenteUI.Buscar<VisualElement>(_raiz, "modal-cobro");
            _panelEfectivo = AsistenteUI.Buscar<VisualElement>(_raiz, "cobro-panel-efectivo");
            _panelDigital = AsistenteUI.Buscar<VisualElement>(_raiz, "cobro-panel-digital");
            _cobroDestino = AsistenteUI.Buscar<Label>(_raiz, "cobro-destino");
            _cobroTotal = AsistenteUI.Buscar<Label>(_raiz, "cobro-total");
            _cobroRecibido = AsistenteUI.Buscar<Label>(_raiz, "cobro-recibido");
            _cobroVuelto = AsistenteUI.Buscar<Label>(_raiz, "cobro-vuelto");
            _cobroAviso = AsistenteUI.Buscar<Label>(_raiz, "cobro-aviso");
            _cobroDigitalTexto = AsistenteUI.Buscar<Label>(_raiz, "cobro-digital-texto");
            _inputRecibido = AsistenteUI.Buscar<TextField>(_raiz, "input-efectivo-recibido");
            _inputReferencia = AsistenteUI.Buscar<TextField>(_raiz, "input-referencia-digital");
            _btnConfirmar = AsistenteUI.Buscar<Button>(_raiz, "btn-confirmar-cobro");

            AsistenteUI.Click(AsistenteUI.Buscar<Button>(_raiz, "btn-volver-caja"), () => _app.IrA(SeccionApp.Salon));
            AsistenteUI.Click(AsistenteUI.Buscar<Button>(_raiz, "btn-exportar-csv"), ExportarCsv);
            AsistenteUI.Click(AsistenteUI.Buscar<Button>(_raiz, "btn-cerrar-turno"), ConfirmarCierreTurno);
            AsistenteUI.Click(AsistenteUI.Buscar<Button>(_raiz, "btn-resetear-pruebas"), ConfirmarReset);

            VincularPago(MedioPago.Efectivo, "btn-pago-efectivo");
            VincularPago(MedioPago.Yape, "btn-pago-yape");
            VincularPago(MedioPago.Plin, "btn-pago-plin");
            VincularPago(MedioPago.Tarjeta, "btn-pago-tarjeta");

            AsistenteUI.Click(AsistenteUI.Buscar<Button>(_raiz, "btn-cancelar-cobro"), CerrarCobro);
            AsistenteUI.Click(_btnConfirmar, ConfirmarCobro);
            AsistenteUI.Click(AsistenteUI.Buscar<Button>(_raiz, "btn-monto-exacto"), () => AplicarRecibido(_total, true));
            AsistenteUI.Click(AsistenteUI.Buscar<Button>(_raiz, "btn-monto-20"), () => AplicarRecibido(20f, true));
            AsistenteUI.Click(AsistenteUI.Buscar<Button>(_raiz, "btn-monto-50"), () => AplicarRecibido(50f, true));
            AsistenteUI.Click(AsistenteUI.Buscar<Button>(_raiz, "btn-monto-100"), () => AplicarRecibido(100f, true));

            if (_inputRecibido != null)
            {
                _inputRecibido.RegisterValueChangedCallback(evt =>
                {
                    AplicarRecibido(Moneda.TryParsear(evt.newValue, out float monto) ? monto : 0f, false);
                });
            }

            _app.DatosCambiados += AlCambiarDatos;
        }

        public void Refrescar()
        {
            if (!_iniciado || _app.Datos?.caja == null)
            {
                return;
            }

            EstadoCajaDia caja = _app.Datos.caja;

            if (_kpiTotal != null)
            {
                _kpiTotal.text = Moneda.Formatear(caja.TotalVendido);
            }

            if (_kpiEfectivo != null)
            {
                _kpiEfectivo.text = Moneda.Formatear(caja.TotalEfectivo);
            }

            if (_kpiYape != null)
            {
                _kpiYape.text = Moneda.Formatear(caja.TotalYape);
            }

            if (_kpiPlin != null)
            {
                _kpiPlin.text = Moneda.Formatear(caja.TotalPlin);
            }

            if (_kpiTarjeta != null)
            {
                _kpiTarjeta.text = Moneda.Formatear(caja.TotalTarjeta);
            }

            if (_kpiMenus != null)
            {
                _kpiMenus.text = caja.CantidadMenus.ToString();
            }

            if (_kpiPlatos != null)
            {
                _kpiPlatos.text = caja.CantidadPlatos.ToString();
            }

            if (_historialFecha != null)
            {
                _historialFecha.text = "Turno de hoy · " + FechaHora.FechaLocalHoy();
            }

            if (_historialTotal != null)
            {
                _historialTotal.text = caja.CantidadTickets + (caja.CantidadTickets == 1 ? " ticket" : " tickets");
            }

            string ruta = _app.Datos.configuracion.ultimaExportacion;

            if (_rutaExportacion != null)
            {
                _rutaExportacion.text = string.IsNullOrWhiteSpace(ruta)
                    ? "Aún no se exportó el CSV del turno."
                    : "Último CSV · " + Path.GetFileName(ruta);
            }

            RefrescarHistorial(caja);
        }

        public void AbrirCobro(OrdenData orden)
        {
            if (orden == null || orden.EstaVacia)
            {
                _app.MostrarToast("Agrega platos antes de cobrar.");
                return;
            }

            _ordenCobro = orden;
            _total = orden.Total;

            if (_cobroDestino != null)
            {
                _cobroDestino.text = orden.NombreDestino + " · " + orden.CantidadPlatos +
                                     (orden.CantidadPlatos == 1 ? " plato" : " platos");
            }

            if (_cobroTotal != null)
            {
                _cobroTotal.text = Moneda.Formatear(_total);
            }

            if (_inputReferencia != null)
            {
                _inputReferencia.SetValueWithoutNotify(string.Empty);
            }

            SeleccionarMedio(MedioPago.Efectivo);
            AplicarRecibido(_total, true);
            AsistenteUI.Alternar(_modal, "is-hidden", false);
        }

        private void VincularPago(MedioPago medio, string nombre)
        {
            Button boton = AsistenteUI.Buscar<Button>(_raiz, nombre);

            if (boton == null)
            {
                return;
            }

            _botonesPago[medio] = boton;
            MedioPago seleccionado = medio;
            AsistenteUI.Click(boton, () => SeleccionarMedio(seleccionado));
        }

        private void SeleccionarMedio(MedioPago medio)
        {
            _medio = medio;

            foreach (KeyValuePair<MedioPago, Button> par in _botonesPago)
            {
                AsistenteUI.Alternar(par.Value, "metodo-pago-activo", par.Key == medio);
            }

            bool efectivo = medio == MedioPago.Efectivo;
            AsistenteUI.Alternar(_panelEfectivo, "is-hidden", !efectivo);
            AsistenteUI.Alternar(_panelDigital, "is-hidden", efectivo);

            if (efectivo)
            {
                AplicarRecibido(_total, true);
                return;
            }

            _recibido = _total;
            _vuelto = 0f;
            ActualizarResultado();

            if (_cobroDigitalTexto != null)
            {
                _cobroDigitalTexto.text = TextoDigital(medio);
            }
        }

        private static string TextoDigital(MedioPago medio)
        {
            switch (medio)
            {
                case MedioPago.Yape:
                    return "Pago con Yape. Pide al cliente confirmar la transferencia y revisa el monto en el celular.";
                case MedioPago.Plin:
                    return "Pago con Plin. Confirma la operación en el celular del cliente antes de cerrar la cuenta.";
                case MedioPago.Tarjeta:
                    return "Pago con tarjeta. Registra la operación en el POS y conserva el voucher.";
                default:
                    return "Pago digital.";
            }
        }

        private void AplicarRecibido(float monto, bool actualizarCampo)
        {
            _recibido = Mathf.Max(0f, monto);
            _vuelto = Mathf.Max(0f, _recibido - _total);

            if (actualizarCampo && _inputRecibido != null)
            {
                _inputRecibido.SetValueWithoutNotify(_recibido <= 0.001f ? string.Empty : Moneda.FormatearSinSimbolo(_recibido));
            }

            ActualizarResultado();
        }

        private void ActualizarResultado()
        {
            if (_cobroRecibido != null)
            {
                _cobroRecibido.text = Moneda.Formatear(_recibido);
            }

            if (_cobroVuelto != null)
            {
                _cobroVuelto.text = Moneda.Formatear(_vuelto);
            }

            bool insuficiente = _medio == MedioPago.Efectivo && _recibido + 0.001f < _total;
            AsistenteUI.Alternar(_cobroAviso, "is-hidden", !insuficiente);

            if (_btnConfirmar != null)
            {
                _btnConfirmar.SetEnabled(!insuficiente);
            }
        }

        private void ConfirmarCobro()
        {
            if (_ordenCobro == null)
            {
                return;
            }

            if (_medio == MedioPago.Efectivo && _recibido + 0.001f < _total)
            {
                _app.MostrarToast("El monto recibido es menor al total.");
                return;
            }

            float recibido = _medio == MedioPago.Efectivo ? _recibido : _total;
            float vuelto = _medio == MedioPago.Efectivo ? Mathf.Max(0f, _recibido - _total) : 0f;
            MedioPago medio = _medio;
            OrdenData orden = _ordenCobro;

            var venta = new VentaCerradaData
            {
                ticket = SiguienteTicket(),
                idOrden = orden.id,
                destinoId = orden.destinoId,
                tipoDestino = orden.tipoDestino,
                cliente = orden.cliente,
                telefono = orden.telefono,
                lineas = ClonarLineas(orden),
                total = orden.Total,
                medioPago = medio,
                montoRecibido = recibido,
                vuelto = vuelto
            };

            _app.Datos.caja.Registrar(venta);
            _app.Datos.QuitarOrden(orden.id);
            _app.Pedido.LimpiarTrasCobro();
            CerrarCobro();
            _app.Guardar();
            _app.IrA(SeccionApp.Salon);

            string mensaje = "Cobro registrado · " + medio.Etiqueta();

            if (vuelto > 0.001f)
            {
                mensaje += " · Vuelto " + Moneda.Formatear(vuelto);
            }

            _app.MostrarToast(mensaje);
        }

        private void CerrarCobro()
        {
            _ordenCobro = null;
            AsistenteUI.Alternar(_modal, "is-hidden", true);

            if (_inputRecibido != null)
            {
                _inputRecibido.SetValueWithoutNotify(string.Empty);
            }

            if (_inputReferencia != null)
            {
                _inputReferencia.SetValueWithoutNotify(string.Empty);
            }
        }

        private void ExportarCsv()
        {
            string ruta = _app.Exportador.ExportarCierreTurno(_app.Datos.caja, _app.Datos.historialCajas);

            if (string.IsNullOrWhiteSpace(ruta))
            {
                _app.MostrarToast("No se pudo exportar el CSV.");
                return;
            }

            _app.Datos.configuracion.ultimaExportacion = ruta;
            _app.Guardar();
            _app.MostrarToast("CSV exportado · " + Path.GetFileName(ruta));
        }

        private void ConfirmarCierreTurno()
        {
            EstadoCajaDia caja = _app.Datos?.caja;

            if (caja == null || !caja.TieneVentas)
            {
                _app.MostrarToast("Todavía no hay ventas en este turno.");
                return;
            }

            DialogoConfirmacion.Mostrar(_app.Raiz, "Cerrar turno",
                "Se archivarán " + caja.CantidadTickets + " tickets del turno. Las cuentas abiertas se mantienen.",
                "Cerrar turno", "Cancelar", CerrarTurnoActual);
        }

        private void ConfirmarReset()
        {
            DialogoConfirmacion.Mostrar(_app.Raiz, "Resetear pruebas",
                "¿Borrar ventas y mesas de prueba?", "Confirmar Reset", "Cancelar", EjecutarReset);
        }

        private void EjecutarReset()
        {
            _app.Datos.caja = new EstadoCajaDia();

            if (_app.Datos.historialCajas != null)
            {
                _app.Datos.historialCajas.Clear();
            }

            if (_app.Datos.ordenes != null)
            {
                _app.Datos.ordenes.Clear();
            }
            _app.Datos.fechaTurno = FechaHora.FechaLocalHoy();
            _app.Pedido.LimpiarTrasCobro();
            _app.Mesas.CancelarMovimiento();
            CerrarCobro();
            _app.Guardar();
            Refrescar();
            _app.MostrarToast("Pruebas reseteadas · Total S/. 0.00");
        }

        private void CerrarTurnoActual()
        {
            EstadoCajaDia caja = _app.Datos.caja;
            int tickets = caja != null ? caja.CantidadTickets : 0;

            if (caja != null)
            {
                caja.Cerrar();
                _app.Datos.historialCajas.Add(caja);
            }

            _app.Datos.caja = new EstadoCajaDia();
            _app.Datos.fechaTurno = FechaHora.FechaLocalHoy();
            _app.Guardar();
            _app.MostrarToast("Turno cerrado · " + tickets + " tickets archivados.");
        }

        private void RefrescarHistorial(EstadoCajaDia caja)
        {
            if (_historialTickets == null)
            {
                return;
            }

            for (int i = _historialTickets.childCount - 1; i >= 0; i--)
            {
                VisualElement hijo = _historialTickets.ElementAt(i);

                if (hijo.ClassListContains("historial-ticket"))
                {
                    hijo.RemoveFromHierarchy();
                }
            }

            bool vacio = caja.ventas == null || caja.ventas.Count == 0;
            AsistenteUI.Alternar(_historialVacio, "is-hidden", !vacio);

            if (vacio)
            {
                return;
            }

            for (int i = caja.ventas.Count - 1; i >= 0; i--)
            {
                VentaCerradaData venta = caja.ventas[i];

                if (venta != null)
                {
                    _historialTickets.Add(CrearFilaHistorial(venta));
                }
            }
        }

        private static VisualElement CrearFilaHistorial(VentaCerradaData venta)
        {
            var fila = new VisualElement();
            fila.AddToClassList("historial-ticket");
            fila.Add(AsistenteUI.Etiqueta(venta.ticket, "historial-col-ticket"));
            fila.Add(AsistenteUI.Etiqueta(venta.NombreDestino, "historial-col-destino"));
            fila.Add(AsistenteUI.Etiqueta(venta.medioPago.Etiqueta(), "historial-col-pago"));
            fila.Add(AsistenteUI.Etiqueta(Moneda.Formatear(venta.total), "historial-col-total"));
            return fila;
        }

        private string SiguienteTicket()
        {
            int numero = 1;

            if (_app.Datos.caja != null)
            {
                numero += _app.Datos.caja.CantidadTickets;
            }

            if (_app.Datos.historialCajas != null)
            {
                string hoy = FechaHora.FechaLocalHoy();

                for (int i = 0; i < _app.Datos.historialCajas.Count; i++)
                {
                    EstadoCajaDia caja = _app.Datos.historialCajas[i];

                    if (caja != null && caja.fecha == hoy)
                    {
                        numero += caja.CantidadTickets;
                    }
                }
            }

            return "T" + numero.ToString("000");
        }

        private static List<LineaPedidoData> ClonarLineas(OrdenData orden)
        {
            var lineas = new List<LineaPedidoData>(orden.lineas.Count);

            for (int i = 0; i < orden.lineas.Count; i++)
            {
                if (orden.lineas[i] != null)
                {
                    lineas.Add(orden.lineas[i].Clonar());
                }
            }

            return lineas;
        }

        private void AlCambiarDatos(DatosAppData datos)
        {
            Refrescar();
        }
    }
}
