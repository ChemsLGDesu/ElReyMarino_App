using System;

namespace ReyMarino.Models
{
    /// <summary>Línea de un pedido: plato de carta o menú del día armado.</summary>
    [Serializable]
    public sealed class LineaPedidoData
    {
        public string id = Guid.NewGuid().ToString("N");
        public string idReferencia = string.Empty;
        public string nombre = string.Empty;
        public float precioUnitario;
        public int cantidad = 1;
        public bool esNuevo;
        public bool esMenuDelDia;
        public string entradaMenu = string.Empty;
        public string segundoMenu = string.Empty;
        public string nota = string.Empty;

        public float Subtotal => precioUnitario * Math.Max(0, cantidad);
        public bool TieneContenido => !string.IsNullOrWhiteSpace(nombre);

        public void Aumentar(int unidades = 1)
        {
            cantidad = Math.Max(0, cantidad + unidades);
        }

        public LineaPedidoData Clonar(bool marcarComoNuevo = false)
        {
            return new LineaPedidoData
            {
                id = id,
                idReferencia = idReferencia,
                nombre = nombre,
                precioUnitario = precioUnitario,
                cantidad = cantidad,
                esNuevo = marcarComoNuevo,
                esMenuDelDia = esMenuDelDia,
                entradaMenu = entradaMenu,
                segundoMenu = segundoMenu,
                nota = nota
            };
        }

        public static LineaPedidoData DesdeCarta(ItemCartaData item, int cantidad = 1)
        {
            if (item == null)
            {
                return null;
            }

            return new LineaPedidoData
            {
                idReferencia = item.id,
                nombre = item.nombre,
                precioUnitario = item.precio,
                cantidad = Math.Max(1, cantidad),
                nota = string.Empty
            };
        }

        public static LineaPedidoData CrearMenu(MenuHoyData menu, OpcionMenuData entrada, OpcionMenuData segundo)
        {
            if (menu == null || entrada == null || segundo == null)
            {
                return null;
            }

            return new LineaPedidoData
            {
                idReferencia = "MENU:" + entrada.id + "+" + segundo.id,
                nombre = "Menú del Día",
                precioUnitario = menu.PrecioDe(entrada),
                cantidad = 1,
                esMenuDelDia = true,
                entradaMenu = entrada.nombre,
                segundoMenu = segundo.nombre,
                nota = menu.refrescoIncluido ? "Incluye " + menu.refrescoNombre : string.Empty
            };
        }
    }
}
