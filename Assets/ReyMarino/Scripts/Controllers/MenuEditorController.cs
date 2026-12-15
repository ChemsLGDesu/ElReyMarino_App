using System;
using System.Collections.Generic;
using ReyMarino.Models;
using ReyMarino.Utils;
using UnityEngine.UIElements;

namespace ReyMarino.Controllers
{
    /// <summary>Activa entradas/segundos del día y agrega especiales, guardando en JSON al instante.</summary>
    public sealed class MenuEditorController
    {
        private readonly AppController _app;
        private readonly VisualElement _raiz;
        private readonly Dictionary<string, Toggle> _toggles = new Dictionary<string, Toggle>(20);

        private Label _fecha;
        private Label _precioBase;
        private Label _precioEspecial;
        private TextField _inputEspecial;
        private VisualElement _listaEspeciales;
        private bool _iniciado;
        private bool _sincronizando;

        public MenuEditorController(AppController app)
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
            _fecha = AsistenteUI.Buscar<Label>(_raiz, "config-fecha");
            _precioBase = AsistenteUI.Buscar<Label>(_raiz, "config-precio-base");
            _precioEspecial = AsistenteUI.Buscar<Label>(_raiz, "config-precio-especial");
            _inputEspecial = AsistenteUI.Buscar<TextField>(_raiz, "input-especial-dia");
            _listaEspeciales = AsistenteUI.Buscar<VisualElement>(_raiz, "config-especiales-lista");

            VincularToggle("toggle-entrada-chupe-pescado", "entrada-chupe-pescado");
            VincularToggle("toggle-entrada-ensalada-palta", "entrada-ensalada-palta");
            VincularToggle("toggle-entrada-crema", "entrada-crema");
            VincularToggle("toggle-entrada-ceviche", "entrada-ceviche");

            VincularToggle("toggle-lentejas-chicharron-pollo", "lentejas-chicharron-pollo");
            VincularToggle("toggle-lentejas-chicharron-pescado", "lentejas-chicharron-pescado");
            VincularToggle("toggle-lentejas-pollo-olla", "lentejas-pollo-olla");
            VincularToggle("toggle-lentejas-pechuga-plancha", "lentejas-pechuga-plancha");

            VincularToggle("toggle-tallarin-pollo-crema", "tallarin-pollo-crema");
            VincularToggle("toggle-tallarin-cau-cau", "tallarin-cau-cau");
            VincularToggle("toggle-pollo-olla-papas", "pollo-olla-papas");
            VincularToggle("toggle-cau-cau-arroz", "cau-cau-arroz");
            VincularToggle("toggle-chicharron-pescado-yucas", "chicharron-pescado-yucas");
            VincularToggle("toggle-chicharron-pollo-papas", "chicharron-pollo-papas");
            VincularToggle("toggle-estofado-pollo", "estofado-pollo");
            VincularToggle("toggle-estofado-pavita", "estofado-pavita");
            VincularToggle("toggle-pollo-frito-papas", "pollo-frito-papas");
            VincularToggle("toggle-churrasco-papas", "churrasco-papas");
            VincularToggle("toggle-pechuga-plancha-papas", "pechuga-plancha-papas");

            AsistenteUI.Click(AsistenteUI.Buscar<Button>(_raiz, "btn-agregar-especial"), AgregarEspecial);
            AsistenteUI.Click(AsistenteUI.Buscar<Button>(_raiz, "btn-guardar-menu"), GuardarMenu);
            AsistenteUI.Click(AsistenteUI.Buscar<Button>(_raiz, "btn-volver-config"), Volver);

            _app.DatosCambiados += AlCambiarDatos;
        }

        public void Refrescar()
        {
            if (!_iniciado)
            {
                return;
            }

            MenuHoyData menu = _app.Datos?.menuHoy;

            if (menu == null)
            {
                return;
            }

            _sincronizando = true;

            foreach (KeyValuePair<string, Toggle> par in _toggles)
            {
                OpcionMenuData opcion = BuscarOpcion(par.Key);
                par.Value.pickingMode = PickingMode.Position;
                par.Value.SetEnabled(true);
                bool activo = opcion != null && opcion.activo;
                par.Value.SetValueWithoutNotify(activo);
                par.Value.EnableInClassList("toggle-menu-activo", activo);
            }

            _sincronizando = false;

            if (_fecha != null)
            {
                _fecha.text = "Configuración de hoy · " + DateTime.Now.ToString("dd/MM/yyyy");
            }

            if (_precioBase != null)
            {
                _precioBase.text = "Normal: " + Moneda.Formatear(menu.precioBase);
            }

            if (_precioEspecial != null)
            {
                _precioEspecial.text = "Con Ceviche: " + Moneda.Formatear(menu.precioEspecial);
            }

            RefrescarEspeciales();
        }

        private void VincularToggle(string nombreControl, string idOpcion)
        {
            Toggle toggle = AsistenteUI.Buscar<Toggle>(_raiz, nombreControl);

            if (toggle == null)
            {
                return;
            }

            _toggles[idOpcion] = toggle;
            toggle.pickingMode = PickingMode.Position;
            toggle.focusable = true;
            toggle.SetEnabled(true);
            string id = idOpcion;
            toggle.RegisterValueChangedCallback(evt =>
            {
                if (_sincronizando)
                {
                    return;
                }

                CambiarOpcion(id, evt.newValue);
            });
        }

        private void CambiarOpcion(string idOpcion, bool activo)
        {
            OpcionMenuData opcion = BuscarOpcion(idOpcion);

            if (opcion == null || opcion.activo == activo)
            {
                return;
            }

            opcion.activo = activo;
            if (_toggles.TryGetValue(idOpcion, out Toggle toggle))
            {
                toggle.EnableInClassList("toggle-menu-activo", activo);
            }

            _app.Guardar();
            _app.MostrarToast((activo ? "Activado: " : "Desactivado: ") + opcion.nombre);
        }

        private OpcionMenuData BuscarOpcion(string idOpcion)
        {
            MenuHoyData menu = _app.Datos?.menuHoy;

            if (menu == null)
            {
                return null;
            }

            OpcionMenuData encontrada = BuscarEnLista(menu.entradas, idOpcion);
            return encontrada ?? BuscarEnLista(menu.segundos, idOpcion);
        }

        private static OpcionMenuData BuscarEnLista(List<OpcionMenuData> lista, string idOpcion)
        {
            if (lista == null)
            {
                return null;
            }

            for (int i = 0; i < lista.Count; i++)
            {
                if (lista[i] != null && lista[i].id == idOpcion)
                {
                    return lista[i];
                }
            }

            return null;
        }

        private void AgregarEspecial()
        {
            string nombre = _inputEspecial != null ? (_inputEspecial.value ?? string.Empty).Trim() : string.Empty;

            if (string.IsNullOrWhiteSpace(nombre))
            {
                _app.MostrarToast("Escribe el nombre del especial del día.");
                return;
            }

            MenuHoyData menu = _app.Datos.menuHoy;

            for (int i = 0; i < menu.segundos.Count; i++)
            {
                OpcionMenuData existente = menu.segundos[i];

                if (existente != null && string.Equals(existente.nombre, nombre, StringComparison.OrdinalIgnoreCase))
                {
                    _app.MostrarToast("Ese especial ya está en el menú de hoy.");
                    return;
                }
            }

            menu.segundos.Add(new OpcionMenuData
            {
                id = "especial-" + Guid.NewGuid().ToString("N").Substring(0, 8),
                nombre = nombre,
                tipo = TipoOpcionMenu.Segundo,
                esEspecial = false,
                activo = true,
                orden = SiguienteOrden(menu.segundos)
            });

            if (_inputEspecial != null)
            {
                _inputEspecial.SetValueWithoutNotify(string.Empty);
            }

            _app.Guardar();
            _app.MostrarToast("Especial agregado: " + nombre);
        }

        private void QuitarEspecial(string idOpcion)
        {
            MenuHoyData menu = _app.Datos?.menuHoy;

            if (menu == null)
            {
                return;
            }

            for (int i = 0; i < menu.segundos.Count; i++)
            {
                OpcionMenuData opcion = menu.segundos[i];

                if (opcion != null && opcion.id == idOpcion)
                {
                    menu.segundos.RemoveAt(i);
                    _app.Guardar();
                    _app.MostrarToast("Especial quitado del menú de hoy.");
                    return;
                }
            }
        }

        private void RefrescarEspeciales()
        {
            if (_listaEspeciales == null || _app.Datos?.menuHoy == null)
            {
                return;
            }

            _listaEspeciales.Clear();
            MenuHoyData menu = _app.Datos.menuHoy;
            int agregados = 0;

            for (int i = 0; i < menu.segundos.Count; i++)
            {
                OpcionMenuData opcion = menu.segundos[i];

                if (opcion == null || !EsEspecialDelDia(opcion))
                {
                    continue;
                }

                agregados++;
                var fila = new VisualElement();
                fila.AddToClassList("especial-fila");
                fila.Add(AsistenteUI.Etiqueta(opcion.nombre, "especial-nombre"));
                string id = opcion.id;
                fila.Add(AsistenteUI.Boton("✕", "especial-quitar", () => QuitarEspecial(id)));
                _listaEspeciales.Add(fila);
            }

            if (agregados == 0)
            {
                _listaEspeciales.Add(AsistenteUI.Etiqueta("Sin especiales agregados hoy.", "etiqueta-mini"));
            }
        }

        private static bool EsEspecialDelDia(OpcionMenuData opcion)
        {
            return opcion != null && !string.IsNullOrEmpty(opcion.id) &&
                   opcion.id.StartsWith("especial-", StringComparison.Ordinal);
        }

        private static int SiguienteOrden(List<OpcionMenuData> lista)
        {
            int mayor = 0;

            if (lista == null)
            {
                return 1;
            }

            for (int i = 0; i < lista.Count; i++)
            {
                if (lista[i] != null && lista[i].orden > mayor)
                {
                    mayor = lista[i].orden;
                }
            }

            return mayor + 1;
        }

        private void GuardarMenu()
        {
            foreach (KeyValuePair<string, Toggle> par in _toggles)
            {
                OpcionMenuData opcion = BuscarOpcion(par.Key);

                if (opcion != null)
                {
                    opcion.activo = par.Value.value;
                }
            }

            _app.Guardar();
            _app.MostrarToast("Menú del día guardado.");
        }

        private void Volver()
        {
            _app.IrA(SeccionApp.Portada);
        }

        private void AlCambiarDatos(DatosAppData datos)
        {
            Refrescar();
        }
    }
}
