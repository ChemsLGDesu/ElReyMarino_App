using System;
using System.IO;
using System.Text;
using UnityEngine;
using ReyMarino.Models;

namespace ReyMarino.Services
{
    public interface IStorageService
    {
        string RutaArchivo { get; }
        string RutaRespaldo { get; }
        string RutaTemporal { get; }
        event Action<DatosAppData> DatosCargados;
        event Action<DatosAppData> DatosGuardados;

        DatosAppData Cargar();
        void Guardar(DatosAppData datos);
    }

    /// <summary>
    /// Persistencia local atómica: escribe .tmp, respalda el JSON actual en .bak y recién entonces
    /// reemplaza el archivo principal. Si el JSON se corrompe, intenta .bak y luego .tmp.
    /// </summary>
    public sealed class StorageService : IStorageService
    {
        private const string NombrePorDefecto = "estado_rey_marino.json";
        private const string ExtensionTemporal = ".tmp";
        private const string ExtensionRespaldo = ".bak";

        private readonly string _carpeta;

        public event Action<DatosAppData> DatosCargados;
        public event Action<DatosAppData> DatosGuardados;

        public string RutaArchivo { get; }
        public string RutaTemporal { get; }
        public string RutaRespaldo { get; }

        public StorageService(string nombreArchivo = NombrePorDefecto)
        {
            if (string.IsNullOrWhiteSpace(nombreArchivo))
            {
                nombreArchivo = NombrePorDefecto;
            }

            _carpeta = Application.persistentDataPath;
            RutaArchivo = Path.Combine(_carpeta, nombreArchivo);
            RutaTemporal = RutaArchivo + ExtensionTemporal;
            RutaRespaldo = RutaArchivo + ExtensionRespaldo;
        }

        public DatosAppData Cargar()
        {
            DatosAppData datos = LeerPrimerValido();

            if (datos == null)
            {
                datos = new DatosAppData();
                datos.menuHoy = new MenuHoyData();
            }

            datos.Sanear();
            DatosCargados?.Invoke(datos);
            return datos;
        }

        public void Guardar(DatosAppData datos)
        {
            if (datos == null)
            {
                Debug.LogWarning("[Storage] Se intentó guardar un documento nulo.");
                return;
            }

            datos.Sanear();

            try
            {
                Directory.CreateDirectory(_carpeta);
                EscribirTemporal(datos);
                PromoverTemporal();
                DatosGuardados?.Invoke(datos);
            }
            catch (Exception excepcion)
            {
                Debug.LogError("[Storage] Error al guardar: " + excepcion);
            }
        }

        private DatosAppData LeerPrimerValido()
        {
            string[] candidatos = { RutaArchivo, RutaRespaldo, RutaTemporal };

            for (int i = 0; i < candidatos.Length; i++)
            {
                DatosAppData datos = LeerArchivo(candidatos[i]);

                if (datos == null)
                {
                    continue;
                }

                if (i > 0)
                {
                    Debug.LogWarning("[Storage] Datos recuperados desde " + Path.GetFileName(candidatos[i]));
                }

                return datos;
            }

            return null;
        }

        private static DatosAppData LeerArchivo(string ruta)
        {
            if (!File.Exists(ruta))
            {
                return null;
            }

            try
            {
                string json = File.ReadAllText(ruta, Encoding.UTF8);

                if (string.IsNullOrWhiteSpace(json))
                {
                    return null;
                }

                return JsonUtility.FromJson<DatosAppData>(json);
            }
            catch (Exception excepcion)
            {
                Debug.LogWarning("[Storage] No se pudo leer " + Path.GetFileName(ruta) + ": " + excepcion.Message);
                return null;
            }
        }

        private void EscribirTemporal(DatosAppData datos)
        {
            string json = JsonUtility.ToJson(datos, true);

            using (var flujo = new FileStream(RutaTemporal, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var escritor = new StreamWriter(flujo, new UTF8Encoding(false)))
            {
                escritor.Write(json);
                escritor.Flush();
                flujo.Flush(true);
            }
        }

        private void PromoverTemporal()
        {
            if (!File.Exists(RutaArchivo))
            {
                File.Move(RutaTemporal, RutaArchivo);
                return;
            }

            File.Copy(RutaArchivo, RutaRespaldo, true);

            if (IntentarReemplazoAtomico())
            {
                return;
            }

            File.Copy(RutaTemporal, RutaArchivo, true);
            File.Delete(RutaTemporal);
        }

        private bool IntentarReemplazoAtomico()
        {
            try
            {
                File.Replace(RutaTemporal, RutaArchivo, null);
                return true;
            }
            catch (Exception excepcion)
            {
                Debug.LogWarning("[Storage] Reemplazo atómico no disponible, usando copia segura: " + excepcion.Message);
                return false;
            }
        }
    }
}
