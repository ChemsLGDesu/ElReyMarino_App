using System.Collections.Generic;
using UnityEngine;

namespace ReyMarino.Models
{
    /// <summary>Contenedor raíz del catálogo. Vive en Resources/CatalogoCarta.asset para carga offline inmediata.</summary>
    [CreateAssetMenu(menuName = "Rey Marino/Carta/Catálogo de Carta", fileName = "CatalogoCarta")]
    public sealed class CatalogoCartaSO : ScriptableObject
    {
        [SerializeField] private List<CartaItemSO> _items = new List<CartaItemSO>();
        [SerializeField] private MenuConfigSO _menu;

        public IReadOnlyList<CartaItemSO> Items => _items;
        public MenuConfigSO Menu => _menu;

        public void Configurar(List<CartaItemSO> items, MenuConfigSO menu)
        {
            _items = items != null ? new List<CartaItemSO>(items) : new List<CartaItemSO>();
            _menu = menu;
        }

        public CartaItemSO Buscar(string id)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i] != null && _items[i].Id == id)
                {
                    return _items[i];
                }
            }

            return null;
        }

        public List<CartaItemSO> ObtenerPorCategoria(CategoriaCarta categoria)
        {
            var resultado = new List<CartaItemSO>();

            for (int i = 0; i < _items.Count; i++)
            {
                CartaItemSO item = _items[i];

                if (item != null && item.Disponible && item.Categoria == categoria)
                {
                    resultado.Add(item);
                }
            }

            return resultado;
        }

        public List<CategoriaCarta> ObtenerCategoriasDisponibles()
        {
            var categorias = new List<CategoriaCarta>();

            for (int i = 0; i < _items.Count; i++)
            {
                CartaItemSO item = _items[i];

                if (item == null || !item.Disponible || categorias.Contains(item.Categoria))
                {
                    continue;
                }

                categorias.Add(item.Categoria);
            }

            return categorias;
        }
    }
}
