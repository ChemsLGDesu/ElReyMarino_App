using UnityEngine;

namespace ReyMarino.Models
{
    /// <summary>Plato individual de la Carta Marina. El catálogo base vive en Assets/ReyMarino/Data.</summary>
    [CreateAssetMenu(menuName = "Rey Marino/Carta/Ítem de Carta", fileName = "CartaItem")]
    public sealed class CartaItemSO : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private string _nombre;
        [SerializeField] private CategoriaCarta _categoria;
        [SerializeField] private float _precio;
        [SerializeField] private bool _disponible = true;
        [SerializeField] private int _orden;

        public string Id => _id;
        public string Nombre => _nombre;
        public CategoriaCarta Categoria => _categoria;
        public float Precio => _precio;
        public bool Disponible => _disponible;
        public int Orden => _orden;

        public void Configurar(string id, string nombre, CategoriaCarta categoria, float precio, int orden, bool disponible = true)
        {
            _id = id;
            _nombre = nombre;
            _categoria = categoria;
            _precio = precio;
            _orden = orden;
            _disponible = disponible;
        }

        public ItemCartaData CrearSnapshot()
        {
            return new ItemCartaData
            {
                id = _id,
                nombre = _nombre,
                categoria = _categoria,
                precio = _precio,
                disponible = _disponible,
                orden = _orden
            };
        }
    }
}
