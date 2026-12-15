using UnityEngine;
using ReyMarino.Models;

namespace ReyMarino.Services
{
    /// <summary>Carga el catálogo base empaquetado en Resources. Funciona 100% offline.</summary>
    public sealed class CatalogoService
    {
        public const string RecursoCatalogo = "CatalogoCarta";

        public CatalogoCartaSO Cargar()
        {
            CatalogoCartaSO catalogo = Resources.Load<CatalogoCartaSO>(RecursoCatalogo);

            if (catalogo == null)
            {
                Debug.LogError("[Catálogo] No se encontró Resources/" + RecursoCatalogo +
                               ". Ejecuta 'ReyMarino/1. Generar Catálogo Base'.");
            }

            return catalogo;
        }

        public MenuHoyData CrearMenuInicial(CatalogoCartaSO catalogo)
        {
            if (catalogo != null && catalogo.Menu != null)
            {
                return catalogo.Menu.CrearSnapshot();
            }

            var menu = new MenuHoyData();
            menu.Sanear();
            menu.AsegurarOpcionesActivas();
            return menu;
        }
    }
}
