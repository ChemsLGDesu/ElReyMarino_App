using System.Collections.Generic;
using System.IO;
using ReyMarino.Models;
using UnityEditor;
using UnityEngine;

namespace ReyMarino.EditorTools
{
    /// <summary>
    /// Genera el catálogo base completo: 34 platos de la Carta Marina y las opciones del Menú del Día.
    /// Es idempotente: actualiza los assets existentes y elimina huérfanos de la carpeta Carta.
    /// </summary>
    public static class GeneradorCatalogoEditor
    {
        private const string CarpetaData = "Assets/ReyMarino/Data";
        private const string CarpetaCarta = "Assets/ReyMarino/Data/Carta";
        private const string CarpetaRecursos = "Assets/ReyMarino/Resources";
        private const string RutaMenu = CarpetaData + "/MenuConfigSO.asset";
        private const string RutaCatalogo = CarpetaRecursos + "/CatalogoCarta.asset";

        private const float PrecioMenuBase = 10f;
        private const float PrecioMenuEspecial = 12f;
        private const string RefrescoIncluido = "Refresco del día (Vaso)";

        private readonly struct DefinicionCarta
        {
            public readonly string Id;
            public readonly string Nombre;
            public readonly CategoriaCarta Categoria;
            public readonly float Precio;

            public DefinicionCarta(string id, string nombre, CategoriaCarta categoria, float precio)
            {
                Id = id;
                Nombre = nombre;
                Categoria = categoria;
                Precio = precio;
            }
        }

        private readonly struct DefinicionMenu
        {
            public readonly string Id;
            public readonly string Nombre;
            public readonly bool EsEspecial;

            public DefinicionMenu(string id, string nombre, bool esEspecial = false)
            {
                Id = id;
                Nombre = nombre;
                EsEspecial = esEspecial;
            }
        }

        [MenuItem("ReyMarino/1. Generar Catálogo Base", false, 1)]
        public static void GenerarCatalogoBase()
        {
            AsegurarCarpeta(CarpetaData);
            AsegurarCarpeta(CarpetaCarta);
            AsegurarCarpeta(CarpetaRecursos);

            List<CartaItemSO> items = GenerarCarta();
            MenuConfigSO menu = GenerarMenu();
            CatalogoCartaSO catalogo = GenerarCatalogo(items, menu);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeObject = catalogo;
            EditorGUIUtility.PingObject(catalogo);
            Debug.Log("[ReyMarino] Catálogo base generado: " + items.Count + " platos y " +
                      (menu.Entradas.Count + menu.Segundos.Count) + " opciones de menú.");
        }

        private static List<CartaItemSO> GenerarCarta()
        {
            DefinicionCarta[] definiciones = ObtenerDefinicionesCarta();
            var items = new List<CartaItemSO>(definiciones.Length);
            var rutasValidas = new HashSet<string>();

            for (int i = 0; i < definiciones.Length; i++)
            {
                DefinicionCarta definicion = definiciones[i];
                string ruta = CarpetaCarta + "/" + definicion.Id + ".asset";
                CartaItemSO item = CargarOCrear<CartaItemSO>(ruta);

                item.Configurar(definicion.Id, definicion.Nombre, definicion.Categoria, definicion.Precio, i + 1);
                EditorUtility.SetDirty(item);

                rutasValidas.Add(ruta);
                items.Add(item);
            }

            EliminarItemsObsoletos(rutasValidas);
            return items;
        }

        private static MenuConfigSO GenerarMenu()
        {
            MenuConfigSO menu = CargarOCrear<MenuConfigSO>(RutaMenu);
            var entradas = new List<OpcionMenuData>();
            var segundos = new List<OpcionMenuData>();

            AgregarOpciones(entradas, ObtenerEntradasMenu(), TipoOpcionMenu.Entrada);
            AgregarOpciones(segundos, ObtenerSegundosMenu(), TipoOpcionMenu.Segundo);

            menu.Configurar(PrecioMenuBase, PrecioMenuEspecial, RefrescoIncluido, true, entradas, segundos);
            EditorUtility.SetDirty(menu);
            return menu;
        }

        private static CatalogoCartaSO GenerarCatalogo(List<CartaItemSO> items, MenuConfigSO menu)
        {
            CatalogoCartaSO catalogo = CargarOCrear<CatalogoCartaSO>(RutaCatalogo);
            catalogo.Configurar(items, menu);
            EditorUtility.SetDirty(catalogo);
            return catalogo;
        }

        private static void AgregarOpciones(List<OpcionMenuData> destino, DefinicionMenu[] definiciones, TipoOpcionMenu tipo)
        {
            for (int i = 0; i < definiciones.Length; i++)
            {
                DefinicionMenu definicion = definiciones[i];

                destino.Add(new OpcionMenuData
                {
                    id = definicion.Id,
                    nombre = definicion.Nombre,
                    tipo = tipo,
                    esEspecial = definicion.EsEspecial,
                    activo = true,
                    orden = i + 1
                });
            }
        }

        private static void EliminarItemsObsoletos(HashSet<string> rutasValidas)
        {
            string[] guids = AssetDatabase.FindAssets("t:CartaItemSO", new[] { CarpetaCarta });

            for (int i = 0; i < guids.Length; i++)
            {
                string ruta = AssetDatabase.GUIDToAssetPath(guids[i]);

                if (!rutasValidas.Contains(ruta))
                {
                    AssetDatabase.DeleteAsset(ruta);
                }
            }
        }

        private static T CargarOCrear<T>(string ruta) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(ruta);

            if (asset != null)
            {
                return asset;
            }

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, ruta);
            return asset;
        }

        private static void AsegurarCarpeta(string ruta)
        {
            if (AssetDatabase.IsValidFolder(ruta))
            {
                return;
            }

            string padre = Path.GetDirectoryName(ruta)?.Replace('\\', '/');
            string nombre = Path.GetFileName(ruta);

            if (string.IsNullOrEmpty(padre) || string.IsNullOrEmpty(nombre))
            {
                return;
            }

            AsegurarCarpeta(padre);
            AssetDatabase.CreateFolder(padre, nombre);
        }

        private static DefinicionCarta[] ObtenerDefinicionesCarta()
        {
            const CategoriaCarta ceviches = CategoriaCarta.Ceviches;
            const CategoriaCarta combinados = CategoriaCarta.Combinados;
            const CategoriaCarta chilcano = CategoriaCarta.Chilcano;
            const CategoriaCarta cevicheChilcano = CategoriaCarta.CevicheConChilcano;
            const CategoriaCarta duosChilcano = CategoriaCarta.DuosConChilcano;
            const CategoriaCarta chicharron = CategoriaCarta.Chicharron;
            const CategoriaCarta chaufa = CategoriaCarta.ChaufaYJalea;
            const CategoriaCarta pescados = CategoriaCarta.Pescados;
            const CategoriaCarta refrescos = CategoriaCarta.Refrescos;

            return new[]
            {
                new DefinicionCarta("ceviche-pota", "Ceviche de pota + chicharrón", ceviches, 10f),
                new DefinicionCarta("ceviche-mixto", "Ceviche Mixto + chicharrón", ceviches, 15f),
                new DefinicionCarta("ceviche-pescado", "Ceviche de Pescado + chicharrón", ceviches, 17f),
                new DefinicionCarta("ceviche-conchas-negras", "Ceviche de Conchas Negras + chicharrón", ceviches, 18f),
                new DefinicionCarta("combo-marino-1", "Combo Marino 1: Ceviche Mixto + Chilcanito + Media Jarra de Maracuyá", ceviches, 20f),

                new DefinicionCarta("arroz-mariscos-ceviche-pota", "Arroz c/ Mariscos + Ceviche de Pota", combinados, 12f),
                new DefinicionCarta("tallarin-ceviche-pota", "Tallarín c/ Ceviche de pota", combinados, 12f),
                new DefinicionCarta("arroz-mariscos-ceviche-mixto", "Arroz c/ Mariscos + Ceviche Mixto", combinados, 15f),
                new DefinicionCarta("arroz-marisco-ceviche-pescado", "Arroz c/ Marisco + Ceviche de Pescado", combinados, 17f),
                new DefinicionCarta("trio-marino", "Trío Marino (Chicharrón + Tallarín + Ceviche)", combinados, 18f),

                new DefinicionCarta("chilcano", "Chilcano", chilcano, 10f),

                new DefinicionCarta("ceviche-pota-chilcano", "Ceviche de pota + Chilcano", cevicheChilcano, 13f),
                new DefinicionCarta("ceviche-mixto-chilcano", "Ceviche Mixto + Chilcano", cevicheChilcano, 17f),
                new DefinicionCarta("ceviche-pescado-chilcano", "Ceviche de Pescado + Chilcano", cevicheChilcano, 19f),
                new DefinicionCarta("ceviche-conchas-chilcano", "Ceviche de Conchas Negras + Chilcano", cevicheChilcano, 20f),
                new DefinicionCarta("combo-marino-2", "Combo Marino 2: Ceviche Mixto + Arroz c/ Mariscos + Chilcano + Media Jarra de Maracuyá", cevicheChilcano, 25f),

                new DefinicionCarta("arroz-mariscos-pota-chilcano", "Arroz c/ Mariscos c/ Ceviche de pota + Chilcano", duosChilcano, 14f),
                new DefinicionCarta("arroz-mariscos-mixto-chilcano", "Arroz c/ Mariscos c/ Ceviche Mixto + Chilcano", duosChilcano, 17f),
                new DefinicionCarta("arroz-mariscos-pescado-chilcano", "Arroz c/ Mariscos c/ Ceviche de Pescado + Chilcano", duosChilcano, 19f),
                new DefinicionCarta("conchas-arroz-chilcano", "Conchas Negras + Arroz c/ Mariscos + Chilcano", duosChilcano, 25f),
                new DefinicionCarta("combo-especial", "Combo Especial: Conchas Negras + Chicharrón de Pota + Arroz c/ Mariscos + Chilcano + Gratis Vaso d/ Maracuyá", duosChilcano, 30f),

                new DefinicionCarta("chicharron-pota", "Chicharrón d/ Pota", chicharron, 12f),
                new DefinicionCarta("chicharron-pescado", "Chicharrón d/ Pescado", chicharron, 15f),

                new DefinicionCarta("chaufa-pescado", "Chaufa d/ Pescado", chaufa, 15f),
                new DefinicionCarta("chaufa-langostino", "Chaufa d/ Langostino", chaufa, 17f),
                new DefinicionCarta("jalea", "Jalea", chaufa, 18f),
                new DefinicionCarta("combo-chaufa-marisco", "Combo Chaufa-Marisco: Chaufa d/ Mariscos + Vaso de Maracuyá", chaufa, 20f),

                new DefinicionCarta("cabrilla-frita", "Cabrilla Frita", pescados, 15f),
                new DefinicionCarta("doncella-frita", "Doncella Frita", pescados, 15f),
                new DefinicionCarta("cachema-frita", "Cachema Frita", pescados, 15f),
                new DefinicionCarta("trucha-frita", "Trucha Frita", pescados, 15f),

                new DefinicionCarta("vaso-refresco", "Vaso de Refresco", refrescos, 1.5f),
                new DefinicionCarta("jarra-medio-litro", "Jarra Medio Litro", refrescos, 4f),
                new DefinicionCarta("jarra-litro", "Jarra Litro", refrescos, 8f)
            };
        }

        private static DefinicionMenu[] ObtenerEntradasMenu()
        {
            return new[]
            {
                new DefinicionMenu("entrada-chupe-pescado", "Chupe de pescado"),
                new DefinicionMenu("entrada-ensalada-palta", "Ensalada de Palta"),
                new DefinicionMenu("entrada-crema", "Crema"),
                new DefinicionMenu("entrada-ceviche", "Ceviche (Entrada)", true)
            };
        }

        private static DefinicionMenu[] ObtenerSegundosMenu()
        {
            return new[]
            {
                new DefinicionMenu("lentejas-chicharron-pollo", "Lentejas c/ Chicharrón d/ Pollo"),
                new DefinicionMenu("lentejas-chicharron-pescado", "Lentejas c/ Chicharrón d/ Pescado"),
                new DefinicionMenu("lentejas-pollo-olla", "Lentejas c/ Pollo a la olla"),
                new DefinicionMenu("lentejas-pechuga-plancha", "Lentejas c/ Pechuga a la plancha"),
                new DefinicionMenu("tallarin-pollo-crema", "Tallarín c/ pollo + crema"),
                new DefinicionMenu("tallarin-cau-cau", "Tallarín c/ Cau Cau"),
                new DefinicionMenu("pollo-olla-papas", "Pollo a la olla c/ papas"),
                new DefinicionMenu("cau-cau-arroz", "Cau Cau c/ Arroz"),
                new DefinicionMenu("chicharron-pescado-yucas", "Chicharrón de pescado c/ yucas"),
                new DefinicionMenu("chicharron-pollo-papas", "Chicharrón de pollo c/ papas s."),
                new DefinicionMenu("estofado-pollo", "Estofado de Pollo"),
                new DefinicionMenu("estofado-pavita", "Estofado de Pavita"),
                new DefinicionMenu("pollo-frito-papas", "Pollo Frito c/ Papas Doradas"),
                new DefinicionMenu("churrasco-papas", "Churrasco c/ Papas Sancochadas"),
                new DefinicionMenu("pechuga-plancha-papas", "Pechuga a la plancha c/ papas s.")
            };
        }
    }
}
