using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace ReyMarino.Utils
{
    /// <summary>Ayudas cortas para consultar controles, crear elementos y alternar clases USS.</summary>
    public static class AsistenteUI
    {
        public static T Buscar<T>(VisualElement raiz, string nombre) where T : VisualElement
        {
            if (raiz == null || string.IsNullOrWhiteSpace(nombre))
            {
                return null;
            }

            T encontrado = raiz.Q<T>(nombre);

            if (encontrado == null)
            {
                Debug.LogWarning("[UI] No se encontró el control '" + nombre + "'.");
            }

            return encontrado;
        }

        public static void Click(VisualElement elemento, Action accion)
        {
            if (elemento == null || accion == null)
            {
                return;
            }

            elemento.RegisterCallback<ClickEvent>(_ => accion());
        }

        public static void Alternar(VisualElement elemento, string clase, bool activa)
        {
            if (elemento != null && !string.IsNullOrWhiteSpace(clase))
            {
                elemento.EnableInClassList(clase, activa);
            }
        }

        public static Label Etiqueta(string texto, string clase)
        {
            var etiqueta = new Label(texto);

            if (!string.IsNullOrWhiteSpace(clase))
            {
                etiqueta.AddToClassList(clase);
            }

            return etiqueta;
        }

        public static Button Boton(string texto, string clases, Action accion)
        {
            var boton = new Button(accion)
            {
                text = texto
            };

            AgregarClases(boton, clases);
            return boton;
        }

        public static void AgregarClases(VisualElement elemento, string clases)
        {
            if (elemento == null || string.IsNullOrWhiteSpace(clases))
            {
                return;
            }

            string[] partes = clases.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            for (int i = 0; i < partes.Length; i++)
            {
                elemento.AddToClassList(partes[i]);
            }
        }
    }
}
