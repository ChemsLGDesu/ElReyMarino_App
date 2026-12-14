using System;

namespace ReyMarino.Models
{
    /// <summary>Snapshot serializable de un plato de la carta.</summary>
    [Serializable]
    public sealed class ItemCartaData
    {
        public string id;
        public string nombre;
        public CategoriaCarta categoria;
        public float precio;
        public bool disponible = true;
        public int orden;
    }
}
