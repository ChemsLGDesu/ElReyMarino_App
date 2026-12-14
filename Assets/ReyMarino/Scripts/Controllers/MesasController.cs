using System;
using System.Collections.Generic;
using ReyMarino.Models;
using ReyMarino.Utils;
using UnityEngine.UIElements;

namespace ReyMarino.Controllers
{
    /// <summary>Mapa táctil del salón: mesas 1-9, carretas 1-3 y Para Llevar.</summary>
    public sealed class MesasController
    {
        private const string ClaseOcupada = "mesa-ocupada";
        private const string ClaseDestinoMover = "mesa-destino-mover";

        private sealed class TarjetaMesa
        {
            public DestinoData Destino;
            public VisualElement Elemento;
            public Label Estado;
            public Label Detalle;
            public Label Minutos;
            public Label Subtotal;
            public string DetalleLibre;
        }

        private readonly AppController _app;
        private readonly VisualElement _raiz;
        private readonly List<TarjetaMesa> _tarjetas = new List<TarjetaMesa>(13);

        private Label _resumen;
        private TextField _cliente;
        private TextField _telefono;
        private OrdenData _ordenParaMover;
        private bool _iniciado;

        public MesasController(AppController app)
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
            _resumen = AsistenteUI.Buscar<Label>(_raiz, "mesas-resumen");
            _cliente = AsistenteUI.Buscar<TextField>(_raiz, "input-cliente-llevar");
            _telefono = AsistenteUI.Buscar<TextField>(_raiz, "input-telefono-llevar");

            IReadOnlyList<DestinoData> destinos = DestinosSalon.Todos;

            for (int i = 0; i < destinos.Count; i++)
            {
                VincularTarjeta(destinos[i]);
            }

            AsistenteUI.Click(AsistenteUI.Buscar<Button>(_raiz, "btn-nueva-orden"), AbrirParaLlevar);
            _app.DatosCambiados += AlCambiarDatos;
        }

        public void Refrescar()
        {
            if (!_iniciado || _app.Datos == null)
            {
                return;
            }

            int ocupadas = 0;

            for (int i = 0; i < _tarjetas.Count; i++)
            {
                TarjetaMesa tarjeta = _tarjetas[i];
                OrdenData orden = _app.Datos.BuscarOrdenAbierta(tarjeta.Destino.id);
                bool ocupada = orden != null;

                if (ocupada)
                {
                    ocupadas++;
                }

                AsistenteUI.Alternar(tarjeta.Elemento, ClaseOcupada, ocupada);
                AsistenteUI.Alternar(tarjeta.Elemento, ClaseDestinoMover, _ordenParaMover != null && !ocupada);
                tarjeta.Estado.text = ocupada ? "OCUPADA" : "LIBRE";

                if (ocupada)
                {
                    tarjeta.Detalle.text = Describir(orden);
                    tarjeta.Minutos.text = orden.MinutosTranscurridos + " min";
                    tarjeta.Subtotal.text = Moneda.Formatear(orden.Total);
                }
                else
                {
                    tarjeta.Detalle.text = tarjeta.DetalleLibre;
                    tarjeta.Minutos.text = "0 min";
                    tarjeta.Subtotal.text = Moneda.Formatear(0f);
                }
            }

            if (_resumen != null)
            {
                _resumen.text = ocupadas + (ocupadas == 1 ? " ocupada" : " ocupadas");
            }

            _app.ActualizarContadorSalon(ocupadas);
        }

        public void IniciarMovimiento(OrdenData orden)
        {
            if (orden == null || orden.EstaVacia)
            {
                _app.MostrarToast("Agrega platos antes de mover el pedido.");
                return;
            }

            _ordenParaMover = orden;
            _app.IrA(SeccionApp.Salon);
            _app.MostrarToast("Toca una mesa libre para mover " + orden.NombreDestino + ".");
            Refrescar();
        }

        public void CancelarMovimiento()
        {
            if (_ordenParaMover == null)
            {
                return;
            }

            _ordenParaMover = null;
            Refrescar();
        }

        public void CopiarDatosLlevar(OrdenData orden, bool esParaLlevar)
        {
            if (orden == null || !esParaLlevar)
            {
                return;
            }

            orden.cliente = _cliente != null ? (_cliente.value ?? string.Empty).Trim() : string.Empty;
            orden.telefono = _telefono != null ? (_telefono.value ?? string.Empty).Trim() : string.Empty;
        }

        private void VincularTarjeta(DestinoData destino)
        {
            VisualElement elemento = AsistenteUI.Buscar<VisualElement>(_raiz, "destino-" + destino.id);

            if (elemento == null)
            {
                return;
            }

            var tarjeta = new TarjetaMesa
            {
                Destino = destino,
                Elemento = elemento,
                Estado = AsistenteUI.Buscar<Label>(_raiz, "estado-" + destino.id),
                Detalle = AsistenteUI.Buscar<Label>(_raiz, "detalle-" + destino.id),
                Minutos = AsistenteUI.Buscar<Label>(_raiz, "minutos-" + destino.id),
                Subtotal = AsistenteUI.Buscar<Label>(_raiz, "subtotal-" + destino.id)
            };

            tarjeta.DetalleLibre = tarjeta.Detalle != null ? tarjeta.Detalle.text : "Toca para abrir";
            _tarjetas.Add(tarjeta);

            string id = destino.id;
            AsistenteUI.Click(elemento, () => AlTocarDestino(id));
        }

        private void AlTocarDestino(string destinoId)
        {
            DestinoData destino = DestinosSalon.Buscar(destinoId);

            if (destino == null)
            {
                return;
            }

            if (_ordenParaMover != null)
            {
                IntentarMover(destino);
                return;
            }

            _app.AbrirPedido(destino.id);
        }

        private void IntentarMover(DestinoData destino)
        {
            if (_ordenParaMover == null)
            {
                return;
            }

            if (destino.id == _ordenParaMover.destinoId)
            {
                _ordenParaMover = null;
                _app.MostrarToast("Movimiento cancelado.");
                Refrescar();
                return;
            }

            OrdenData ocupada = _app.Datos.BuscarOrdenAbierta(destino.id);

            if (ocupada != null)
            {
                _app.MostrarToast("Esa mesa está ocupada. Elige una libre.");
                return;
            }

            OrdenData orden = _ordenParaMover;
            _ordenParaMover = null;
            orden.destinoId = destino.id;
            orden.tipoDestino = destino.tipo;

            if (destino.tipo == TipoDestino.ParaLlevar)
            {
                CopiarDatosLlevar(orden, true);
            }

            orden.MarcarActualizada();
            _app.Guardar();
            _app.MostrarToast("Pedido movido a " + destino.nombre + ".");
        }

        private void AbrirParaLlevar()
        {
            if (_ordenParaMover != null)
            {
                _ordenParaMover = null;
                Refrescar();
                _app.MostrarToast("Movimiento cancelado.");
                return;
            }

            _app.AbrirPedido(DestinosSalon.ParaLlevarId);
        }

        private void AlCambiarDatos(DatosAppData datos)
        {
            Refrescar();
        }

        private static string Describir(OrdenData orden)
        {
            string platos = orden.CantidadPlatos + (orden.CantidadPlatos == 1 ? " plato" : " platos");

            if (orden.tipoDestino == TipoDestino.ParaLlevar && !string.IsNullOrWhiteSpace(orden.cliente))
            {
                return orden.cliente.Trim() + " · " + platos;
            }

            if (orden.CantidadMenus > 0)
            {
                return platos + " · " + orden.CantidadMenus + (orden.CantidadMenus == 1 ? " menú" : " menús");
            }

            return platos;
        }
    }
}
