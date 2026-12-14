using System;
using UnityEngine.UIElements;

namespace ReyMarino.Utils
{
    /// <summary>Confirmación rápida reutilizable para quitar platos u órdenes.</summary>
    public static class DialogoConfirmacion
    {
        public static void Mostrar(VisualElement anfitrion, string titulo, string mensaje,
            string textoConfirmar, string textoCancelar, Action alConfirmar)
        {
            if (anfitrion == null)
            {
                alConfirmar?.Invoke();
                return;
            }

            var overlay = new VisualElement();
            AsistenteUI.AgregarClases(overlay, "dialogo-overlay");

            var tarjeta = new VisualElement();
            AsistenteUI.AgregarClases(tarjeta, "dialogo-tarjeta");
            tarjeta.Add(AsistenteUI.Etiqueta(titulo, "dialogo-titulo"));
            tarjeta.Add(AsistenteUI.Etiqueta(mensaje, "dialogo-mensaje"));

            var botones = new VisualElement();
            AsistenteUI.AgregarClases(botones, "dialogo-botones");

            Button cancelar = AsistenteUI.Boton(textoCancelar, "boton-tactil boton-claro dialogo-boton", Cerrar);
            Button confirmar = AsistenteUI.Boton(textoConfirmar,
                "boton-tactil boton-coral dialogo-boton dialogo-boton-ultimo", Confirmar);

            botones.Add(cancelar);
            botones.Add(confirmar);
            tarjeta.Add(botones);
            overlay.Add(tarjeta);

            overlay.RegisterCallback<ClickEvent>(evt =>
            {
                if (evt.target == overlay)
                {
                    Cerrar();
                }
            });

            anfitrion.Add(overlay);
            return;

            void Cerrar()
            {
                overlay.RemoveFromHierarchy();
            }

            void Confirmar()
            {
                Cerrar();
                alConfirmar?.Invoke();
            }
        }
    }
}
