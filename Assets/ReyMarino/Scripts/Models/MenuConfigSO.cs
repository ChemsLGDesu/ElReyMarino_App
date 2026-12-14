using System;
using System.Collections.Generic;
using UnityEngine;

namespace ReyMarino.Models
{
    [Serializable]
    public sealed class OpcionMenuData
    {
        public string id;
        public string nombre;
        public TipoOpcionMenu tipo;
        public bool esEspecial;
        public bool activo = true;
        public int orden;

        public OpcionMenuData Clonar()
        {
            return new OpcionMenuData
            {
                id = id,
                nombre = nombre,
                tipo = tipo,
                esEspecial = esEspecial,
                activo = activo,
                orden = orden
            };
        }
    }

    [Serializable]
    public sealed class MenuHoyData
    {
        public string fecha = string.Empty;
        public float precioBase = 10f;
        public float precioEspecial = 12f;
        public string refrescoNombre = "Refresco del día (Vaso)";
        public bool refrescoIncluido = true;
        public List<OpcionMenuData> entradas = new List<OpcionMenuData>();
        public List<OpcionMenuData> segundos = new List<OpcionMenuData>();

        public List<OpcionMenuData> ObtenerEntradasActivas()
        {
            return FiltrarActivas(entradas);
        }

        public List<OpcionMenuData> ObtenerSegundosActivos()
        {
            return FiltrarActivas(segundos);
        }

        public float PrecioDe(OpcionMenuData entrada)
        {
            if (entrada == null)
            {
                return precioBase;
            }

            return entrada.esEspecial ? precioEspecial : precioBase;
        }

        public void Sanear()
        {
            SanearLista(ref entradas, TipoOpcionMenu.Entrada);
            SanearLista(ref segundos, TipoOpcionMenu.Segundo);

            if (string.IsNullOrWhiteSpace(fecha))
            {
                fecha = FechaHora.FechaLocalHoy();
            }

            if (string.IsNullOrWhiteSpace(refrescoNombre))
            {
                refrescoNombre = "Refresco del día (Vaso)";
            }

            if (precioBase <= 0f)
            {
                precioBase = 10f;
            }

            if (precioEspecial <= 0f)
            {
                precioEspecial = 12f;
            }
        }

        private static List<OpcionMenuData> FiltrarActivas(List<OpcionMenuData> opciones)
        {
            var resultado = new List<OpcionMenuData>();

            if (opciones == null)
            {
                return resultado;
            }

            for (int i = 0; i < opciones.Count; i++)
            {
                if (opciones[i] != null && opciones[i].activo)
                {
                    resultado.Add(opciones[i]);
                }
            }

            return resultado;
        }

        private static void SanearLista(ref List<OpcionMenuData> lista, TipoOpcionMenu tipo)
        {
            if (lista == null)
            {
                lista = new List<OpcionMenuData>();
                return;
            }

            for (int i = 0; i < lista.Count; i++)
            {
                if (lista[i] != null)
                {
                    lista[i].tipo = tipo;
                }
            }
        }
    }

    [CreateAssetMenu(menuName = "Rey Marino/Carta/Menú del Día", fileName = "MenuConfig")]
    public sealed class MenuConfigSO : ScriptableObject
    {
        [SerializeField] private float _precioBase = 10f;
        [SerializeField] private float _precioEspecial = 12f;
        [SerializeField] private string _refrescoNombre = "Refresco del día (Vaso)";
        [SerializeField] private bool _refrescoIncluido = true;
        [SerializeField] private List<OpcionMenuData> _entradas = new List<OpcionMenuData>();
        [SerializeField] private List<OpcionMenuData> _segundos = new List<OpcionMenuData>();

        public float PrecioBase => _precioBase;
        public float PrecioEspecial => _precioEspecial;
        public string RefrescoNombre => _refrescoNombre;
        public bool RefrescoIncluido => _refrescoIncluido;
        public IReadOnlyList<OpcionMenuData> Entradas => _entradas;
        public IReadOnlyList<OpcionMenuData> Segundos => _segundos;

        public void Configurar(float precioBase, float precioEspecial, string refrescoNombre, bool refrescoIncluido,
            List<OpcionMenuData> entradas, List<OpcionMenuData> segundos)
        {
            _precioBase = precioBase;
            _precioEspecial = precioEspecial;
            _refrescoNombre = refrescoNombre;
            _refrescoIncluido = refrescoIncluido;
            _entradas = Clonar(entradas);
            _segundos = Clonar(segundos);
        }

        public MenuHoyData CrearSnapshot()
        {
            var menu = new MenuHoyData
            {
                fecha = FechaHora.FechaLocalHoy(),
                precioBase = _precioBase,
                precioEspecial = _precioEspecial,
                refrescoNombre = _refrescoNombre,
                refrescoIncluido = _refrescoIncluido
            };

            AgregarCopias(menu.entradas, _entradas);
            AgregarCopias(menu.segundos, _segundos);
            return menu;
        }

        private static List<OpcionMenuData> Clonar(List<OpcionMenuData> origen)
        {
            var copia = new List<OpcionMenuData>();

            if (origen == null)
            {
                return copia;
            }

            for (int i = 0; i < origen.Count; i++)
            {
                if (origen[i] != null)
                {
                    copia.Add(origen[i].Clonar());
                }
            }

            return copia;
        }

        private static void AgregarCopias(List<OpcionMenuData> destino, List<OpcionMenuData> origen)
        {
            if (origen == null)
            {
                return;
            }

            for (int i = 0; i < origen.Count; i++)
            {
                if (origen[i] != null)
                {
                    destino.Add(origen[i].Clonar());
                }
            }
        }
    }
}
