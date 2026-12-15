using System;
using System.Collections.Generic;

namespace ReyMarino.Models
{
    /// <summary>Línea de un pedido: plato de carta o menú del día armado. Chips de cocina por línea.</summary>
    [Serializable]
    public sealed class LineaPedidoData
    {
        public const string ChipParaLlevar = "Para llevar (+S/ 1)";
        public const float RecargoDescartable = 1f;

        public string id = Guid.NewGuid().ToString("N");
        public string idReferencia = string.Empty;
        public string nombre = string.Empty;
        public float precioUnitario;
        public int cantidad = 1;
        public bool esNuevo;
        public bool esMenuDelDia;
        public bool llevaDescartable;
        public List<string> chips = new List<string>();
        public string entradaMenu = string.Empty;
        public string segundoMenu = string.Empty;
        public string nota = string.Empty;

        public float PrecioUnitarioConRecargo => precioUnitario + (llevaDescartable ? RecargoDescartable : 0f);
        public float MontoDescartable => llevaDescartable ? RecargoDescartable * Math.Max(0, cantidad) : 0f;
        public float Subtotal => PrecioUnitarioConRecargo * Math.Max(0, cantidad);
        public bool TieneContenido => !string.IsNullOrWhiteSpace(nombre);

        public bool TieneChip(string chip)
        {
            return !string.IsNullOrWhiteSpace(chip) && chips != null && chips.Contains(chip);
        }

        public void AgregarChip(string chip)
        {
            if (string.IsNullOrWhiteSpace(chip))
            {
                return;
            }

            if (chips == null)
            {
                chips = new List<string>();
            }

            if (!chips.Contains(chip))
            {
                chips.Add(chip);
            }

            SincronizarDescartable();
        }

        public void QuitarChip(string chip)
        {
            if (chips != null && !string.IsNullOrWhiteSpace(chip))
            {
                chips.Remove(chip);
            }

            SincronizarDescartable();
        }

        public void AlternarChip(string chip)
        {
            if (TieneChip(chip))
            {
                QuitarChip(chip);
            }
            else
            {
                AgregarChip(chip);
            }
        }

        private void SincronizarDescartable()
        {
            llevaDescartable = TieneChip(ChipParaLlevar);
        }

        public void Sanear()
        {
            if (chips == null)
            {
                chips = new List<string>();
            }

            SincronizarDescartable();
        }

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
                llevaDescartable = llevaDescartable,
                chips = chips != null ? new List<string>(chips) : new List<string>(),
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
