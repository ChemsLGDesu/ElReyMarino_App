using System;
using ReyMarino.Models;
using ReyMarino.Services;
using ReyMarino.Utils;
using UnityEngine;
using UnityEngine.UIElements;

namespace ReyMarino.Controllers
{
    public enum SeccionApp
    {
        Portada = 0,
        Salon = 1,
        Pedido = 2,
        MenuHoy = 3,
        Caja = 4
    }

    /// <summary>
    /// Punto de composición de la aplicación: carga persistencia y catálogo, arma los controladores
    /// de cada panel y coordina la navegación entre portada, salón, pedido, menú y caja.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AppController : MonoBehaviour
    {
        [SerializeField] private UIDocument _documento;
        [SerializeField] private BatteryOptimizer _bateria;

        private IStorageService _almacenamiento;
        private CatalogoService _catalogoServicio;
        private CatalogoCartaSO _catalogo;
        private DatosAppData _datos;
        private ExportService _exportador;

        private VisualElement _raiz;
        private VisualElement _portada;
        private VisualElement _header;
        private VisualElement _panelSalon;
        private VisualElement _panelPedido;
        private VisualElement _panelMenu;
        private VisualElement _panelCaja;
        private Label _reloj;
        private Label _toast;
        private IVisualElementScheduledItem _tareaToast;
        private Button _tabSalon;
        private Button _tabMenu;
        private Button _tabCaja;
        private bool _iniciado;
        private SeccionApp _seccion = SeccionApp.Portada;

        public event Action<DatosAppData> DatosCambiados;

        public DatosAppData Datos => _datos;
        public CatalogoCartaSO Catalogo => _catalogo;
        public ExportService Exportador => _exportador;
        public VisualElement Raiz => _raiz;
        public SeccionApp SeccionActual => _seccion;
        public MesasController Mesas { get; private set; }
        public PedidoController Pedido { get; private set; }
        public MenuEditorController MenuEditor { get; private set; }
        public CajaController Caja { get; private set; }

        private void Awake()
        {
            if (_documento == null)
            {
                _documento = GetComponent<UIDocument>();
            }

            if (_bateria == null)
            {
                _bateria = GetComponent<BatteryOptimizer>();
            }
        }

        private void Start()
        {
            Iniciar();
        }

        private void OnDestroy()
        {
            CancelInvoke();

            if (_bateria != null && _bateria.ModoAtencionActivo)
            {
                _bateria.DesactivarModoAtencion();
            }
        }

        public void Guardar()
        {
            if (_datos == null || _almacenamiento == null)
            {
                return;
            }

            _almacenamiento.Guardar(_datos);
            DatosCambiados?.Invoke(_datos);
        }

        public void IrA(SeccionApp seccion)
        {
            if (!_iniciado)
            {
                return;
            }

            if (seccion == SeccionApp.Portada)
            {
                Mesas?.CancelarMovimiento();
                Pedido?.SalirDeCarta();
                Pedido?.SoltarSeleccion();
            }

            if (seccion == SeccionApp.Salon)
            {
                Pedido?.SoltarSeleccion();
                LimpiarOrdenesVacias(true);
                Mesas?.Refrescar();
            }

            if (seccion == SeccionApp.MenuHoy)
            {
                MenuEditor?.Refrescar();
            }

            if (seccion == SeccionApp.Caja)
            {
                Caja?.Refrescar();
            }

            MostrarSeccion(seccion);
        }

        public void AbrirPedido(string destinoId)
        {
            if (!_iniciado)
            {
                return;
            }

            DestinoData destino = DestinosSalon.Buscar(destinoId);

            if (destino == null)
            {
                return;
            }

            OrdenData orden = _datos.BuscarOrdenAbierta(destinoId);
            bool nueva = orden == null;

            if (nueva)
            {
                orden = new OrdenData
                {
                    destinoId = destino.id,
                    tipoDestino = destino.tipo
                };

                Mesas.CopiarDatosLlevar(orden, destino.tipo == TipoDestino.ParaLlevar);
                _datos.ordenes.Add(orden);
            }

            Mesas.CancelarMovimiento();
            Pedido.AbrirOrden(orden, nueva);
            MostrarSeccion(SeccionApp.Pedido);

            if (nueva)
            {
                Guardar();
            }
        }

        public void AbrirCartaDigital()
        {
            if (!_iniciado)
            {
                return;
            }

            Mesas.CancelarMovimiento();
            Pedido.AbrirCartaDigital();
            MostrarSeccion(SeccionApp.Pedido);
        }

        public void MostrarToast(string mensaje)
        {
            if (_toast == null || string.IsNullOrWhiteSpace(mensaje))
            {
                return;
            }

            _toast.text = mensaje;
            AsistenteUI.Alternar(_toast, "is-hidden", false);

            if (_tareaToast != null)
            {
                _tareaToast.Pause();
            }

            _tareaToast = _toast.schedule
                .Execute(() => AsistenteUI.Alternar(_toast, "is-hidden", true))
                .StartingIn(2600);
        }

        public void ActualizarContadorSalon(int ocupadas)
        {
            if (_tabSalon != null)
            {
                _tabSalon.text = "Salón (" + Mathf.Max(0, ocupadas) + ")";
            }
        }

        private void Iniciar()
        {
            if (_iniciado)
            {
                return;
            }

            if (_documento == null)
            {
                Debug.LogError("[App] Falta el componente UIDocument en la escena.");
                enabled = false;
                return;
            }

            _raiz = _documento.rootVisualElement;

            if (_raiz == null)
            {
                Debug.LogError("[App] El UIDocument no generó el árbol de UI Toolkit.");
                enabled = false;
                return;
            }

            _iniciado = true;
            _raiz.RegisterCallback<PointerDownEvent>(AlTocarPantalla, TrickleDown.TrickleDown);

            _almacenamiento = new StorageService();
            _catalogoServicio = new CatalogoService();
            _exportador = new ExportService();
            _catalogo = _catalogoServicio.Cargar();
            _datos = _almacenamiento.Cargar();
            _datos.AsegurarTurnoActual();
            PrepararMenuDelDia();
            LimpiarOrdenesVacias(false);

            ConsultarElementos();
            ConectarPortada();
            ConectarHeader();

            Mesas = new MesasController(this);
            Pedido = new PedidoController(this);
            MenuEditor = new MenuEditorController(this);
            Caja = new CajaController(this);

            Mesas.Inicializar();
            Pedido.Inicializar();
            MenuEditor.Inicializar();
            Caja.Inicializar();

            _almacenamiento.Guardar(_datos);

            Mesas.Refrescar();
            Pedido.RefrescarTicket();
            MenuEditor.Refrescar();
            Caja.Refrescar();
            MostrarSeccion(SeccionApp.Portada);

            ActualizarReloj();
            InvokeRepeating(nameof(ActualizarReloj), 30f, 30f);

            if (_bateria != null)
            {
                _bateria.ActivarModoAtencion();
            }
        }

        private void ConsultarElementos()
        {
            _portada = AsistenteUI.Buscar<VisualElement>(_raiz, "portada");
            _header = AsistenteUI.Buscar<VisualElement>(_raiz, "header-bar");
            _panelSalon = AsistenteUI.Buscar<VisualElement>(_raiz, "panel-mesas");
            _panelPedido = AsistenteUI.Buscar<VisualElement>(_raiz, "panel-pedido");
            _panelMenu = AsistenteUI.Buscar<VisualElement>(_raiz, "panel-config-menu");
            _panelCaja = AsistenteUI.Buscar<VisualElement>(_raiz, "panel-historial");
            _reloj = AsistenteUI.Buscar<Label>(_raiz, "header-reloj");
            _toast = AsistenteUI.Buscar<Label>(_raiz, "toast");
            _tabSalon = AsistenteUI.Buscar<Button>(_raiz, "tab-salon");
            _tabMenu = AsistenteUI.Buscar<Button>(_raiz, "tab-menu-hoy");
            _tabCaja = AsistenteUI.Buscar<Button>(_raiz, "tab-caja");
        }

        private void ConectarPortada()
        {
            VisualElement atender = AsistenteUI.Buscar<VisualElement>(_raiz, "btn-atender-mesas");
            VisualElement carta = AsistenteUI.Buscar<VisualElement>(_raiz, "btn-ver-carta");
            VisualElement configurar = AsistenteUI.Buscar<VisualElement>(_raiz, "btn-configurar-menu");

            AsistenteUI.Click(atender, () =>
            {
                Mesas?.CancelarMovimiento();
                IrA(SeccionApp.Salon);
            });

            AsistenteUI.Click(carta, AbrirCartaDigital);

            AsistenteUI.Click(configurar, () =>
            {
                MenuEditor?.Refrescar();
                IrA(SeccionApp.MenuHoy);
            });
        }

        private void ConectarHeader()
        {
            AsistenteUI.Click(_tabSalon, () =>
            {
                Mesas?.CancelarMovimiento();
                IrA(SeccionApp.Salon);
            });

            AsistenteUI.Click(_tabMenu, () =>
            {
                Mesas?.CancelarMovimiento();
                IrA(SeccionApp.MenuHoy);
            });

            AsistenteUI.Click(_tabCaja, () =>
            {
                Mesas?.CancelarMovimiento();
                IrA(SeccionApp.Caja);
            });
        }

        private void PrepararMenuDelDia()
        {
            string hoy = FechaHora.FechaLocalHoy();

            if (_datos.menuHoy != null && _datos.menuHoy.fecha == hoy)
            {
                _datos.menuHoy.Sanear();
                return;
            }

            _datos.menuHoy = _catalogoServicio.CrearMenuInicial(_catalogo);
            _datos.menuHoy.fecha = hoy;
            _datos.menuHoy.Sanear();
        }

        private void LimpiarOrdenesVacias(bool guardar)
        {
            if (_datos?.ordenes == null)
            {
                return;
            }

            int quitadas = 0;

            for (int i = _datos.ordenes.Count - 1; i >= 0; i--)
            {
                OrdenData orden = _datos.ordenes[i];

                if (orden != null && orden.EstaAbierta && orden.EstaVacia)
                {
                    _datos.ordenes.RemoveAt(i);
                    quitadas++;
                }
            }

            if (guardar && quitadas > 0)
            {
                Guardar();
            }
        }

        private void MostrarSeccion(SeccionApp seccion)
        {
            _seccion = seccion;
            bool esPortada = seccion == SeccionApp.Portada;

            AsistenteUI.Alternar(_portada, "is-hidden", !esPortada);
            AsistenteUI.Alternar(_header, "is-hidden", esPortada);
            AsistenteUI.Alternar(_panelSalon, "is-hidden", seccion != SeccionApp.Salon);
            AsistenteUI.Alternar(_panelPedido, "is-hidden", seccion != SeccionApp.Pedido);
            AsistenteUI.Alternar(_panelMenu, "is-hidden", seccion != SeccionApp.MenuHoy);
            AsistenteUI.Alternar(_panelCaja, "is-hidden", seccion != SeccionApp.Caja);
            MarcarTabActivo(seccion);
        }

        private void MarcarTabActivo(SeccionApp seccion)
        {
            Button activo = null;

            if (seccion == SeccionApp.Salon || seccion == SeccionApp.Pedido)
            {
                activo = _tabSalon;
            }
            else if (seccion == SeccionApp.MenuHoy)
            {
                activo = _tabMenu;
            }
            else if (seccion == SeccionApp.Caja)
            {
                activo = _tabCaja;
            }

            AsistenteUI.Alternar(_tabSalon, "header-tab-activo", _tabSalon != null && _tabSalon == activo);
            AsistenteUI.Alternar(_tabMenu, "header-tab-activo", _tabMenu != null && _tabMenu == activo);
            AsistenteUI.Alternar(_tabCaja, "header-tab-activo", _tabCaja != null && _tabCaja == activo);
        }

        private void ActualizarReloj()
        {
            if (_reloj != null)
            {
                _reloj.text = DateTime.Now.ToString("HH:mm");
            }
        }

        private void AlTocarPantalla(PointerDownEvent evt)
        {
            if (_bateria != null)
            {
                _bateria.NotificarInteraccion();
            }
        }
    }
}
