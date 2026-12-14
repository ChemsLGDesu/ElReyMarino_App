namespace ReyMarino.Models
{
    /// <summary>Categorías de la Carta Marina, en el orden en que se muestran en el salón.</summary>
    public enum CategoriaCarta
    {
        Ceviches = 0,
        Combinados = 1,
        Chilcano = 2,
        CevicheConChilcano = 3,
        DuosConChilcano = 4,
        Chicharron = 5,
        ChaufaYJalea = 6,
        Pescados = 7,
        Refrescos = 8
    }

    public enum TipoDestino
    {
        Mesa = 0,
        Carreta = 1,
        ParaLlevar = 2
    }

    public enum EstadoOrden
    {
        Abierta = 0,
        Cobrada = 1,
        Anulada = 2
    }

    public enum MedioPago
    {
        Efectivo = 0,
        Yape = 1,
        Plin = 2,
        Tarjeta = 3
    }

    public enum TipoOpcionMenu
    {
        Entrada = 0,
        Segundo = 1
    }

    public static class CategoriaCartaExtensiones
    {
        public static string Etiqueta(this CategoriaCarta categoria)
        {
            return categoria switch
            {
                CategoriaCarta.Ceviches => "Ceviches",
                CategoriaCarta.Combinados => "Combinados",
                CategoriaCarta.Chilcano => "Chilcano",
                CategoriaCarta.CevicheConChilcano => "Ceviche + Chilcano",
                CategoriaCarta.DuosConChilcano => "Dúos + Chilcano",
                CategoriaCarta.Chicharron => "Chicharrón",
                CategoriaCarta.ChaufaYJalea => "Chaufa y Jalea",
                CategoriaCarta.Pescados => "Pescados",
                CategoriaCarta.Refrescos => "Refrescos",
                _ => "Carta"
            };
        }
    }

    public static class TipoDestinoExtensiones
    {
        public static string Etiqueta(this TipoDestino tipo)
        {
            return tipo switch
            {
                TipoDestino.Mesa => "Mesa",
                TipoDestino.Carreta => "Carreta",
                _ => "Para Llevar"
            };
        }
    }

    public static class MedioPagoExtensiones
    {
        public static string Etiqueta(this MedioPago medio)
        {
            return medio switch
            {
                MedioPago.Efectivo => "Efectivo",
                MedioPago.Yape => "Yape",
                MedioPago.Plin => "Plin",
                MedioPago.Tarjeta => "Tarjeta",
                _ => "Efectivo"
            };
        }
    }
}
