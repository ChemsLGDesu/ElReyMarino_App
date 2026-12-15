using System;
using System.Collections.Generic;
using ReyMarino.Models;
using ReyMarino.Utils;
using UnityEngine.UIElements;

namespace ReyMarino.Controllers
{
    /// <summary>
    /// Toma de pedido: pestañas de la carta, tarjetas de platos generadas desde el catálogo,
    /// ticket en vivo con cantidades, chips de cocina y armado del Menú del Día.
    /// </summary>
    public sealed class PedidoController
    {
        private readonly AppController _app;
        private readonly VisualElement _raiz;
        private readonly Dictionary<CategoriaCarta, Button> _pestanas = new Dictionary<CategoriaCarta, Button>();
        private readonly Dictionary<string, Button> _chips = new Dictionary<string, Button>();
        private readonly List<Button> _botonesEntrada = new List<Button>(4);

        private VisualElement _grid;
        private VisualElement _ticketLineas;
        private VisualElement _seccionTicket;
        private VisualElement _modalMenu;
        private VisualElement _modalMenuRaiz;
        private VisualElement _paso1;
        private VisualElement _paso2;
        private Label _destino;
        private Label _meta;
        private Label _ticketDestino;
        private Label _ticketContador;
        private Label _ticketVacio;
        private Label _ticketPlatos;
        private Label _ticketTotal;
        private Label _menuIndicador;
        private Label _menuPrecio;
        private Label _menuPrecioDetalle;
        private Label _menuResumen;
        private Label _menuRefresco;
        private Button _btnMenuRapido;
        private Button _btnMover;
        private Button _btnPedirDesdeCarta;
        private Button _btnMenuSiguiente;
        private Button _btnMenuAtras;

        private OrdenData _orden;
        private string _lineaSeleccionadaId;
        private OpcionMenuData _entradaElegida;
        private CategoriaCarta _categoriaActual = CategoriaCarta.Ceviches;
        private bool _ordenNueva;
        private bool _modoCarta;
        private bool _iniciado;

        public PedidoController(AppController app)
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
            _grid = AsistenteUI.Buscar<VisualElement>(_raiz, "platos-grid");
            _ticketLineas = AsistenteUI.Buscar<VisualElement>(_raiz, "ticket-lineas");
            _ticketVacio = AsistenteUI.Buscar<Label>(_raiz, "ticket-vacio");
            _seccionTicket = AsistenteUI.Buscar<VisualElement>(_raiz, "pedido-ticket");
            _destino = AsistenteUI.Buscar<Label>(_raiz, "pedido-destino");
            _meta = AsistenteUI.Buscar<Label>(_raiz, "pedido-meta");
            _ticketDestino = AsistenteUI.Buscar<Label>(_raiz, "ticket-destino");
            _ticketContador = AsistenteUI.Buscar<Label>(_raiz, "ticket-contador");
            _ticketPlatos = AsistenteUI.Buscar<Label>(_raiz, "ticket-platos");
            _ticketTotal = AsistenteUI.Buscar<Label>(_raiz, "ticket-total");

            if (_grid != null)
            {
                _grid.Clear();
            }

            VincularPestanas();
            VincularChips();
            VincularModalMenu();

            AsistenteUI.Click(AsistenteUI.Buscar<Button>(_raiz, "btn-volver-mesas"), Volver);
            AsistenteUI.Click(AsistenteUI.Buscar<Button>(_raiz, "btn-guardar-pedido"), GuardarPedido);
            AsistenteUI.Click(AsistenteUI.Buscar<Button>(_raiz, "btn-cobrar-pedido"), Cobrar);
            AsistenteUI.Click(_btnMenuRapido, AbrirMenuRapido);
            AsistenteUI.Click(_btnMover, MoverMesa);
            AsistenteUI.Click(_btnPedirDesdeCarta, IrAPedidoDesdeCarta);

            _app.DatosCambiados += AlCambiarDatos;
        }

        public void AbrirOrden(OrdenData orden, bool nueva)
        {
            if (orden == null)
            {
                return;
            }

            _orden = orden;
            _lineaSeleccionadaId = null;
            _ordenNueva = nueva;
            _modoCarta = false;
            ActualizarModoCarta();
            SeleccionarCategoria(ElegirCategoriaInicial());
            RefrescarChips();
            RefrescarTicket();
        }

        public void AbrirCartaDigital()
        {
            _orden = null;
            _lineaSeleccionadaId = null;
            _ordenNueva = false;
            _modoCarta = true;
            ActualizarModoCarta();
            SeleccionarCategoria(ElegirCategoriaInicial());
            RefrescarChips();
        }

        public void SalirDeCarta()
        {
            if (!_modoCarta)
            {
                return;
            }

            _modoCarta = false;
            ActualizarModoCarta();
        }

        public void SoltarSeleccion()
        {
            _orden = null;
            _lineaSeleccionadaId = null;
            _ordenNueva = false;
            CerrarMenuRapido();
        }

        public void LimpiarTrasCobro()
        {
            _orden = null;
            _lineaSeleccionadaId = null;
            _ordenNueva = false;
            CerrarMenuRapido();
            RefrescarChips();
        }

        public void RefrescarTicket()
        {
            if (!_iniciado)
            {
                return;
            }

            if (_modoCarta)
            {
                ActualizarModoCarta();
                return;
            }

            if (_orden == null)
            {
                if (_ticketLineas != null)
                {
                    _ticketLineas.Clear();
                }

                AsistenteUI.Alternar(_ticketVacio, "is-hidden", false);

                if (_ticketDestino != null)
                {
                    _ticketDestino.text = "Sin mesa";
                }

                if (_ticketContador != null)
                {
                    _ticketContador.text = "0 platos";
                }

                if (_ticketPlatos != null)
                {
                    _ticketPlatos.text = "0 platos · 0 menús";
                }

                if (_ticketTotal != null)
                {
                    _ticketTotal.text = Moneda.Formatear(0f);
                }

                return;
            }

            int platos = _orden.CantidadPlatos;
            int menus = _orden.CantidadMenus;

            if (_destino != null)
            {
                _destino.text = NombreVisible(_orden);
            }

            if (_meta != null)
            {
                _meta.text = "Toma de pedido · " + platos + (platos == 1 ? " plato" : " platos");
            }

            if (_ticketDestino != null)
            {
                _ticketDestino.text = _orden.NombreDestino;
            }

            if (_ticketContador != null)
            {
                _ticketContador.text = platos + (platos == 1 ? " plato" : " platos");
            }

            if (_ticketPlatos != null)
            {
                _ticketPlatos.text = platos + (platos == 1 ? " plato · " : " platos · ") + menus +
                                     (menus == 1 ? " menú" : " menús");
            }

            if (_ticketTotal != null)
            {
                _ticketTotal.text = Moneda.Formatear(_orden.Total);
            }

            if (_ticketVacio != null)
            {
                _ticketVacio.EnableInClassList("is-hidden", !_orden.EstaVacia);
            }

            if (LineaSeleccionada() == null)
            {
                _lineaSeleccionadaId = null;
            }

            if (_ticketLineas == null)
            {
                return;
            }

            _ticketLineas.Clear();

            for (int i = 0; i < _orden.lineas.Count; i++)
            {
                LineaPedidoData linea = _orden.lineas[i];

                if (linea != null)
                {
                    _ticketLineas.Add(CrearFilaLinea(linea));
                }
            }

            RefrescarChips();
        }

        private void VincularPestanas()
        {
            VincularPestana(CategoriaCarta.Ceviches, "cat-ceviches");
            VincularPestana(CategoriaCarta.Combinados, "cat-combinados");
            VincularPestana(CategoriaCarta.Chilcano, "cat-chilcano");
            VincularPestana(CategoriaCarta.CevicheConChilcano, "cat-ceviche-chilcano");
            VincularPestana(CategoriaCarta.DuosConChilcano, "cat-duos-chilcano");
            VincularPestana(CategoriaCarta.Chicharron, "cat-chicharron");
            VincularPestana(CategoriaCarta.ChaufaYJalea, "cat-chaufa");
            VincularPestana(CategoriaCarta.Pescados, "cat-pescados");
            VincularPestana(CategoriaCarta.Refrescos, "cat-refrescos");
        }

        private void VincularPestana(CategoriaCarta categoria, string nombre)
        {
            Button boton = AsistenteUI.Buscar<Button>(_raiz, nombre);

            if (boton == null)
            {
                return;
            }

            _pestanas[categoria] = boton;
            CategoriaCarta seleccionada = categoria;
            AsistenteUI.Click(boton, () => SeleccionarCategoria(seleccionada));
        }

        private void VincularChips()
        {
            VincularChip("Sin ají", "chip-sin-aji");
            VincularChip("Poco ají", "chip-poco-aji");
            VincularChip("Ají aparte", "chip-aji-aparte");
            VincularChip("Con ají", "chip-con-aji");
            VincularChip("Bien picante", "chip-bien-picante");
            VincularChip("Sin cebolla", "chip-sin-cebolla");
            VincularChip(LineaPedidoData.ChipParaLlevar, "chip-para-llevar");
        }

        private void VincularChip(string texto, string nombre)
        {
            Button boton = AsistenteUI.Buscar<Button>(_raiz, nombre);

            if (boton == null)
            {
                return;
            }

            _chips[texto] = boton;
            string chip = texto;
            AsistenteUI.Click(boton, () => AlternarChip(chip));
        }

        private void SeleccionarCategoria(CategoriaCarta categoria)
        {
            _categoriaActual = categoria;

            foreach (KeyValuePair<CategoriaCarta, Button> par in _pestanas)
            {
                AsistenteUI.Alternar(par.Value, "categoria-tab-activa", par.Key == categoria);
            }

            if (_grid == null)
            {
                return;
            }

            _grid.Clear();

            if (_modoCarta && _meta != null)
            {
                _meta.text = "Consulta de precios · " + categoria.Etiqueta();
            }

            List<CartaItemSO> items = _app.Catalogo != null
                ? _app.Catalogo.ObtenerPorCategoria(categoria)
                : new List<CartaItemSO>();

            if (items.Count == 0)
            {
                AgregarPlatoVacio();
                return;
            }

            for (int i = 0; i < items.Count; i++)
            {
                AgregarTarjetaPlato(items[i]);
            }
        }

        private void AgregarTarjetaPlato(CartaItemSO item)
        {
            var tarjeta = new VisualElement
            {
                name = "plato-" + item.Id
            };

            tarjeta.AddToClassList("plato-card");
            tarjeta.focusable = true;
            tarjeta.Add(AsistenteUI.Etiqueta(item.Nombre, "plato-nombre"));
            tarjeta.Add(AsistenteUI.Etiqueta(Moneda.Formatear(item.Precio), "plato-precio"));

            if (!_modoCarta)
            {
                CartaItemSO referencia = item;
                AsistenteUI.Click(tarjeta, () => AgregarPlato(referencia));
            }

            _grid.Add(tarjeta);
        }

        private void AgregarPlatoVacio()
        {
            var vacio = new VisualElement();
            vacio.AddToClassList("plato-vacio");
            vacio.style.width = Length.Percent(100);
            vacio.Add(AsistenteUI.Etiqueta("…", "plato-vacio-icono"));
            vacio.Add(AsistenteUI.Etiqueta("No hay platos disponibles en esta categoría.", "plato-vacio-texto"));
            _grid.Add(vacio);
        }

        private void AgregarPlato(CartaItemSO item)
        {
            if (item == null)
            {
                return;
            }

            if (_orden == null)
            {
                _app.MostrarToast("Abre una mesa o Para Llevar para tomar el pedido.");
                return;
            }

            bool esParaLlevar = _orden.tipoDestino == TipoDestino.ParaLlevar;
            LineaPedidoData existente = BuscarLineaCarta(item.Id);

            if (existente != null)
            {
                existente.Aumentar(1);

                if (!_ordenNueva)
                {
                    existente.esNuevo = true;
                }

                _lineaSeleccionadaId = existente.id;
            }
            else
            {
                var linea = new LineaPedidoData
                {
                    idReferencia = item.Id,
                    nombre = item.Nombre,
                    precioUnitario = item.Precio,
                    cantidad = 1,
                    esNuevo = !_ordenNueva,
                    esMenuDelDia = false
                };

                if (esParaLlevar)
                {
                    linea.AgregarChip(LineaPedidoData.ChipParaLlevar);
                }

                _orden.lineas.Add(linea);
                _lineaSeleccionadaId = linea.id;
            }

            _orden.MarcarActualizada();
            _app.Guardar();
            RefrescarTicket();
        }

        private LineaPedidoData BuscarLineaCarta(string idReferencia)
        {
            if (_orden?.lineas == null)
            {
                return null;
            }

            for (int i = 0; i < _orden.lineas.Count; i++)
            {
                LineaPedidoData linea = _orden.lineas[i];

                if (linea != null && !linea.esMenuDelDia && linea.idReferencia == idReferencia)
                {
                    return linea;
                }
            }

            return null;
        }

        private LineaPedidoData BuscarMenu(string idReferencia)
        {
            if (_orden?.lineas == null)
            {
                return null;
            }

            for (int i = 0; i < _orden.lineas.Count; i++)
            {
                LineaPedidoData linea = _orden.lineas[i];

                if (linea != null && linea.esMenuDelDia && linea.idReferencia == idReferencia)
                {
                    return linea;
                }
            }

            return null;
        }

        private void AlternarChip(string chip)
        {
            if (_orden == null)
            {
                _app.MostrarToast("Abre una mesa para marcar indicaciones de cocina.");
                return;
            }

            LineaPedidoData linea = LineaSeleccionada();

            if (linea == null)
            {
                _app.MostrarToast("Toca una línea del ticket para aplicarle indicaciones.");
                return;
            }

            linea.AlternarChip(chip);
            _orden.MarcarActualizada();
            _app.Guardar();
            RefrescarTicket();
        }

        private LineaPedidoData LineaSeleccionada()
        {
            if (_orden?.lineas == null || string.IsNullOrEmpty(_lineaSeleccionadaId))
            {
                return null;
            }

            for (int i = 0; i < _orden.lineas.Count; i++)
            {
                if (_orden.lineas[i] != null && _orden.lineas[i].id == _lineaSeleccionadaId)
                {
                    return _orden.lineas[i];
                }
            }

            return null;
        }

        private void SeleccionarLinea(LineaPedidoData linea)
        {
            if (linea == null)
            {
                return;
            }

            _lineaSeleccionadaId = linea.id;
            RefrescarTicket();
        }

        private void RefrescarChips()
        {
            LineaPedidoData linea = LineaSeleccionada();

            foreach (KeyValuePair<string, Button> par in _chips)
            {
                bool activo = linea != null && linea.TieneChip(par.Key);
                AsistenteUI.Alternar(par.Value, "chip-activo", activo);
            }
        }

        private VisualElement CrearFilaLinea(LineaPedidoData linea)
        {
            var fila = new VisualElement();
            fila.AddToClassList("ticket-linea");
            fila.focusable = true;

            if (linea.id == _lineaSeleccionadaId)
            {
                fila.AddToClassList("ticket-linea-seleccionada");
            }

            var info = new VisualElement();
            info.AddToClassList("ticket-linea-info");
            LineaPedidoData referencia = linea;
            info.RegisterCallback<ClickEvent>(_ => SeleccionarLinea(referencia));

            var titulo = new VisualElement();
            titulo.AddToClassList("ticket-linea-titulo");
            titulo.Add(AsistenteUI.Etiqueta(linea.nombre, "ticket-linea-nombre"));

            if (linea.esNuevo)
            {
                titulo.Add(AsistenteUI.Etiqueta("NUEVO", "badge-nuevo"));
            }

            info.Add(titulo);

            string detalle = CrearDetalle(linea);

            if (!string.IsNullOrWhiteSpace(detalle))
            {
                info.Add(AsistenteUI.Etiqueta(detalle, "ticket-linea-detalle"));
            }

            var controles = new VisualElement();
            controles.AddToClassList("ticket-linea-controles");
            controles.Add(AsistenteUI.Boton("−", "ticket-btn-mini", () => CambiarCantidad(linea, -1)));
            controles.Add(AsistenteUI.Etiqueta(linea.cantidad.ToString(), "ticket-linea-cantidad"));
            controles.Add(AsistenteUI.Boton("+", "ticket-btn-mini", () => CambiarCantidad(linea, 1)));
            controles.Add(AsistenteUI.Boton("✕", "ticket-btn-mini ticket-btn-borrar", () => ConfirmarEliminar(linea)));

            fila.Add(info);
            fila.Add(controles);
            fila.Add(AsistenteUI.Etiqueta(Moneda.Formatear(linea.Subtotal), "ticket-linea-precio"));
            return fila;
        }

        private static string CrearDetalle(LineaPedidoData linea)
        {
            var partes = new List<string>();

            if (linea.esMenuDelDia)
            {
                partes.Add(linea.entradaMenu + " + " + linea.segundoMenu);
            }
            else if (!string.IsNullOrWhiteSpace(linea.nota))
            {
                partes.Add(linea.nota);
            }

            if (linea.chips != null)
            {
                for (int i = 0; i < linea.chips.Count; i++)
                {
                    string chip = linea.chips[i];

                    if (!string.IsNullOrWhiteSpace(chip) && chip != LineaPedidoData.ChipParaLlevar)
                    {
                        partes.Add(chip);
                    }
                }
            }

            if (linea.llevaDescartable)
            {
                partes.Add("Para llevar (+S/. 1.00 desc.)");
            }

            return string.Join(" · ", partes);
        }

        private void CambiarCantidad(LineaPedidoData linea, int delta)
        {
            if (_orden == null || linea == null)
            {
                return;
            }

            if (delta < 0 && linea.cantidad <= 1)
            {
                ConfirmarEliminar(linea);
                return;
            }

            linea.Aumentar(delta);

            if (delta > 0 && !_ordenNueva)
            {
                linea.esNuevo = true;
            }

            if (linea.cantidad <= 0)
            {
                _orden.QuitarLinea(linea.id);
            }
            else
            {
                _orden.MarcarActualizada();
            }

            _app.Guardar();
            RefrescarTicket();
        }

        private void ConfirmarEliminar(LineaPedidoData linea)
        {
            if (_orden == null || linea == null)
            {
                return;
            }

            string idOrden = _orden.id;
            string idLinea = linea.id;
            string nombre = linea.nombre;

            DialogoConfirmacion.Mostrar(_app.Raiz, "Quitar del pedido",
                "¿Eliminar «" + nombre + "»? El cambio se guarda de inmediato.", "Quitar", "Cancelar", () =>
                {
                    if (_orden == null || _orden.id != idOrden)
                    {
                        return;
                    }

                    if (_orden.QuitarLinea(idLinea))
                    {
                        if (_lineaSeleccionadaId == idLinea)
                        {
                            _lineaSeleccionadaId = null;
                        }

                        _app.Guardar();
                        RefrescarTicket();
                    }
                });
        }

        private void GuardarPedido()
        {
            if (_orden == null)
            {
                _app.MostrarToast("Abre una mesa para guardar el pedido.");
                return;
            }

            if (_orden.EstaVacia)
            {
                _app.MostrarToast("El pedido todavía está vacío.");
                return;
            }

            _orden.MarcarTodasComoVistas();
            _ordenNueva = false;
            _app.Guardar();
            RefrescarTicket();
            _app.MostrarToast("Pedido guardado · " + Moneda.Formatear(_orden.Total));
        }

        private void Cobrar()
        {
            if (_orden == null || _orden.EstaVacia)
            {
                _app.MostrarToast("Agrega platos antes de cobrar.");
                return;
            }

            _app.Caja.AbrirCobro(_orden);
        }

        private void MoverMesa()
        {
            if (_orden == null || _orden.EstaVacia)
            {
                _app.MostrarToast("Agrega platos antes de mover el pedido.");
                return;
            }

            _app.Mesas.IniciarMovimiento(_orden);
        }

        private void Volver()
        {
            if (_modoCarta)
            {
                _app.IrA(SeccionApp.Portada);
                return;
            }

            _app.IrA(SeccionApp.Salon);
        }

        private void IrAPedidoDesdeCarta()
        {
            _app.IrA(SeccionApp.Salon);
            _app.MostrarToast("Elige una mesa o Para Llevar para tomar el pedido.");
        }

        private void ActualizarModoCarta()
        {
            AsistenteUI.Alternar(_seccionTicket, "is-hidden", _modoCarta);
            AsistenteUI.Alternar(_btnMenuRapido, "is-hidden", _modoCarta);
            AsistenteUI.Alternar(_btnMover, "is-hidden", _modoCarta);
            AsistenteUI.Alternar(_btnPedirDesdeCarta, "is-hidden", !_modoCarta);

            if (_modoCarta)
            {
                if (_destino != null)
                {
                    _destino.text = "Carta Ceviche";
                }

                if (_meta != null)
                {
                    _meta.text = "Consulta de precios · " + _categoriaActual.Etiqueta();
                }
            }
        }

        private CategoriaCarta ElegirCategoriaInicial()
        {
            if (_app.Catalogo == null)
            {
                return _categoriaActual;
            }

            if (_app.Catalogo.ObtenerPorCategoria(_categoriaActual).Count > 0)
            {
                return _categoriaActual;
            }

            List<CategoriaCarta> disponibles = _app.Catalogo.ObtenerCategoriasDisponibles();
            return disponibles.Count > 0 ? disponibles[0] : _categoriaActual;
        }

        private void AlCambiarDatos(DatosAppData datos)
        {
            if (_orden != null)
            {
                _orden = datos.BuscarOrden(_orden.id);
            }

            RefrescarTicket();
        }

        private static string NombreVisible(OrdenData orden)
        {
            if (orden.tipoDestino == TipoDestino.ParaLlevar && !string.IsNullOrWhiteSpace(orden.cliente))
            {
                return "Para Llevar · " + orden.cliente.Trim();
            }

            return orden.NombreDestino;
        }

        // ---------- Modal Menú del Día ----------

        private void VincularModalMenu()
        {
            _btnMenuRapido = AsistenteUI.Buscar<Button>(_raiz, "btn-menu-rapido");
            _btnMover = AsistenteUI.Buscar<Button>(_raiz, "btn-mover-mesa");
            _btnPedirDesdeCarta = AsistenteUI.Buscar<Button>(_raiz, "btn-pedir-desde-carta");
            _modalMenu = AsistenteUI.Buscar<VisualElement>(_raiz, "modal-menu-rapido");
            _modalMenuRaiz = AsistenteUI.Buscar<VisualElement>(_raiz, "modal-menu-rapido-raiz");
            _paso1 = AsistenteUI.Buscar<VisualElement>(_raiz, "menu-paso-1");
            _paso2 = AsistenteUI.Buscar<VisualElement>(_raiz, "menu-paso-2");
            _menuIndicador = AsistenteUI.Buscar<Label>(_raiz, "menu-paso-indicador");
            _menuPrecio = AsistenteUI.Buscar<Label>(_raiz, "menu-precio");
            _menuPrecioDetalle = AsistenteUI.Buscar<Label>(_raiz, "menu-precio-detalle");
            _menuResumen = AsistenteUI.Buscar<Label>(_raiz, "menu-resumen");
            _menuRefresco = AsistenteUI.Buscar<Label>(_raiz, "menu-refresco");
            _btnMenuSiguiente = AsistenteUI.Buscar<Button>(_raiz, "btn-menu-siguiente");
            _btnMenuAtras = AsistenteUI.Buscar<Button>(_raiz, "btn-menu-volver-paso");

            AsistenteUI.Click(AsistenteUI.Buscar<Button>(_raiz, "btn-cancelar-menu"), CerrarMenuRapido);
            AsistenteUI.Click(_btnMenuSiguiente, AvanzarPasoMenu);
            AsistenteUI.Click(_btnMenuAtras, VolverPasoMenu);

            if (_modalMenuRaiz != null)
            {
                _modalMenuRaiz.RegisterCallback<ClickEvent>(evt =>
                {
                    if (evt.target == _modalMenuRaiz)
                    {
                        CerrarMenuRapido();
                    }
                });
            }
        }

        private void AbrirMenuRapido()
        {
            if (_orden == null)
            {
                _app.MostrarToast("Abre una mesa o Para Llevar para armar el menú.");
                return;
            }

            _entradaElegida = null;
            GenerarOpcionesMenu();
            MostrarPaso(1);
            ActualizarBannerMenu();
            AsistenteUI.Alternar(_modalMenu, "is-hidden", false);
        }

        private void GenerarOpcionesMenu()
        {
            LimpiarOpciones(_paso1);
            LimpiarOpciones(_paso2);
            _botonesEntrada.Clear();

            MenuHoyData menu = _app.Datos?.menuHoy;

            if (menu == null)
            {
                AgregarMensajeVacio(_paso1);
                AgregarMensajeVacio(_paso2);
                return;
            }

            int segundos = 0;

            for (int i = 0; i < menu.entradas.Count; i++)
            {
                OpcionMenuData opcion = menu.entradas[i];

                if (opcion == null || !opcion.activo)
                {
                    continue;
                }

                Button boton = CrearBotonOpcion(opcion, TipoOpcionMenu.Entrada, menu);
                _paso1.Add(boton);
                _botonesEntrada.Add(boton);
            }

            for (int i = 0; i < menu.segundos.Count; i++)
            {
                OpcionMenuData opcion = menu.segundos[i];

                if (opcion == null || !opcion.activo)
                {
                    continue;
                }

                _paso2.Add(CrearBotonOpcion(opcion, TipoOpcionMenu.Segundo, menu));
                segundos++;
            }

            if (_botonesEntrada.Count == 0)
            {
                AgregarMensajeVacio(_paso1);
            }

            if (segundos == 0)
            {
                AgregarMensajeVacio(_paso2);
            }
        }

        private Button CrearBotonOpcion(OpcionMenuData opcion, TipoOpcionMenu tipo, MenuHoyData menu)
        {
            string texto = opcion.nombre;

            if (tipo == TipoOpcionMenu.Entrada)
            {
                texto += " · " + Moneda.Formatear(menu.PrecioDe(opcion));
            }

            var boton = new Button
            {
                text = texto,
                name = NombreBotonOpcion(opcion, tipo)
            };

            boton.AddToClassList("menu-opcion");

            if (opcion.esEspecial)
            {
                boton.AddToClassList("menu-opcion-especial");
            }

            AsistenteUI.Click(boton, () => ElegirOpcion(opcion, tipo));
            return boton;
        }

        private void ElegirOpcion(OpcionMenuData opcion, TipoOpcionMenu tipo)
        {
            if (tipo == TipoOpcionMenu.Segundo)
            {
                ElegirSegundo(opcion);
                return;
            }

            ElegirEntrada(opcion);
        }

        private void ElegirEntrada(OpcionMenuData opcion)
        {
            _entradaElegida = opcion;
            string nombre = NombreBotonOpcion(opcion, TipoOpcionMenu.Entrada);

            for (int i = 0; i < _botonesEntrada.Count; i++)
            {
                AsistenteUI.Alternar(_botonesEntrada[i], "menu-opcion-activa", _botonesEntrada[i].name == nombre);
            }

            ActualizarBannerMenu();
        }

        private void ElegirSegundo(OpcionMenuData segundo)
        {
            if (_orden == null)
            {
                CerrarMenuRapido();
                return;
            }

            if (_entradaElegida == null)
            {
                MostrarPaso(1);
                _app.MostrarToast("Primero elige la entrada del menú.");
                return;
            }

            MenuHoyData menu = _app.Datos.menuHoy;
            string idReferencia = "menu-" + _entradaElegida.id + "-" + segundo.id;
            LineaPedidoData existente = BuscarMenu(idReferencia);

            if (existente != null)
            {
                existente.Aumentar(1);

                if (!_ordenNueva)
                {
                    existente.esNuevo = true;
                }

                _lineaSeleccionadaId = existente.id;
            }
            else
            {
                var lineaMenu = new LineaPedidoData
                {
                    idReferencia = idReferencia,
                    nombre = "Menú del Día",
                    precioUnitario = menu.PrecioDe(_entradaElegida),
                    cantidad = 1,
                    esNuevo = !_ordenNueva,
                    esMenuDelDia = true,
                    entradaMenu = _entradaElegida.nombre,
                    segundoMenu = segundo.nombre
                };

                if (_orden.tipoDestino == TipoDestino.ParaLlevar)
                {
                    lineaMenu.AgregarChip(LineaPedidoData.ChipParaLlevar);
                }

                _orden.lineas.Add(lineaMenu);
                _lineaSeleccionadaId = lineaMenu.id;
            }

            _orden.MarcarActualizada();
            float precio = menu.PrecioDe(_entradaElegida);
            CerrarMenuRapido();
            _app.Guardar();
            RefrescarTicket();
            _app.MostrarToast("Menú del Día agregado · " + Moneda.Formatear(precio));
        }

        private void AvanzarPasoMenu()
        {
            if (_entradaElegida == null)
            {
                _app.MostrarToast("Elige la entrada del menú para continuar.");
                return;
            }

            MostrarPaso(2);

            if (_menuResumen != null)
            {
                _menuResumen.text = "Entrada: " + _entradaElegida.nombre + " · Elige el segundo.";
            }
        }

        private void VolverPasoMenu()
        {
            MostrarPaso(1);
            ActualizarBannerMenu();
        }

        private void MostrarPaso(int paso)
        {
            bool primero = paso == 1;
            AsistenteUI.Alternar(_paso1, "is-hidden", !primero);
            AsistenteUI.Alternar(_paso2, "is-hidden", primero);
            AsistenteUI.Alternar(_btnMenuAtras, "is-hidden", primero);
            AsistenteUI.Alternar(_btnMenuSiguiente, "is-hidden", !primero);

            if (_menuIndicador != null)
            {
                _menuIndicador.text = primero
                    ? "Paso 1 de 2 · Elige la entrada"
                    : "Paso 2 de 2 · Elige el segundo";
            }
        }

        private void ActualizarBannerMenu()
        {
            MenuHoyData menu = _app.Datos?.menuHoy;

            if (menu == null)
            {
                return;
            }

            if (_menuPrecio != null)
            {
                _menuPrecio.text = Moneda.Formatear(menu.PrecioDe(_entradaElegida));
            }

            if (_menuPrecioDetalle != null)
            {
                bool especial = _entradaElegida != null && _entradaElegida.esEspecial;
                _menuPrecioDetalle.text = especial
                    ? "Menú con ceviche + refresco incluido"
                    : "Menú completo + refresco incluido";
            }

            if (_menuResumen != null)
            {
                _menuResumen.text = _entradaElegida == null
                    ? "Selecciona una entrada para continuar"
                    : "Entrada: " + _entradaElegida.nombre + " · Toca «Elegir segundo».";
            }

            if (_menuRefresco != null)
            {
                _menuRefresco.text = "Incluye " + menu.refrescoNombre;
            }
        }

        private void CerrarMenuRapido()
        {
            _entradaElegida = null;
            AsistenteUI.Alternar(_modalMenu, "is-hidden", true);
        }

        private static string NombreBotonOpcion(OpcionMenuData opcion, TipoOpcionMenu tipo)
        {
            if (tipo == TipoOpcionMenu.Entrada)
            {
                return "menu-entrada-" + RecortarPrefijo(opcion.id, "entrada-");
            }

            return "menu-segundo-" + opcion.id;
        }

        private static string RecortarPrefijo(string texto, string prefijo)
        {
            if (!string.IsNullOrEmpty(texto) && texto.StartsWith(prefijo, StringComparison.Ordinal))
            {
                return texto.Substring(prefijo.Length);
            }

            return texto ?? string.Empty;
        }

        private static void LimpiarOpciones(VisualElement contenedor)
        {
            if (contenedor == null)
            {
                return;
            }

            for (int i = contenedor.childCount - 1; i >= 0; i--)
            {
                VisualElement hijo = contenedor.ElementAt(i);

                if (hijo.ClassListContains("menu-opcion") || hijo.ClassListContains("menu-vacio"))
                {
                    hijo.RemoveFromHierarchy();
                }
            }
        }

        private static void AgregarMensajeVacio(VisualElement contenedor)
        {
            if (contenedor == null)
            {
                return;
            }

            contenedor.Add(AsistenteUI.Etiqueta("No hay opciones activas hoy. Actívalas en Menú Hoy.", "menu-vacio"));
        }
    }
}
