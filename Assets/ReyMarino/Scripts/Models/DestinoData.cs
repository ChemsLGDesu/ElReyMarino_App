using System;
using System.Collections.Generic;

namespace ReyMarino.Models
{
    [Serializable]
    public sealed class DestinoData
    {
        public string id;
        public string nombre;
        public TipoDestino tipo;
        public bool esLarga;

        public DestinoData(string id, string nombre, TipoDestino tipo, bool esLarga = false)
        {
            this.id = id;
            this.nombre = nombre;
            this.tipo = tipo;
            this.esLarga = esLarga;
        }
    }

    /// <summary>Plano físico del salón: Mesa 1-9, Carreta 1-3 y Para Llevar.</summary>
    public static class DestinosSalon
    {
        public const string ParaLlevarId = "LL";

        private static readonly List<DestinoData> Destinos = Crear();

        public static IReadOnlyList<DestinoData> Todos => Destinos;

        private static List<DestinoData> Crear()
        {
            var destinos = new List<DestinoData>(13);

            for (int numero = 1; numero <= 9; numero++)
            {
                destinos.Add(new DestinoData("M" + numero, "Mesa " + numero, TipoDestino.Mesa, numero >= 8));
            }

            for (int numero = 1; numero <= 3; numero++)
            {
                destinos.Add(new DestinoData("C" + numero, "Carreta " + numero, TipoDestino.Carreta));
            }

            destinos.Add(new DestinoData(ParaLlevarId, "Para Llevar", TipoDestino.ParaLlevar));
            return destinos;
        }

        public static DestinoData Buscar(string id)
        {
            for (int i = 0; i < Destinos.Count; i++)
            {
                if (Destinos[i].id == id)
                {
                    return Destinos[i];
                }
            }

            return null;
        }

        public static string Nombre(string id)
        {
            DestinoData destino = Buscar(id);
            return destino != null ? destino.nombre : id;
        }
    }
}
