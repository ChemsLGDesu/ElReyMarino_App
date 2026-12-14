using System;

namespace ReyMarino.Models
{
    [Serializable]
    public sealed class ConfiguracionData
    {
        public string nombreNegocio = "El Rey Marino";
        public string telefono = "999 014 300";
        public string direccion = "Las Praderas de Pariachi 3era Etapa (Ate, Lima)";
        public bool sonidoActivo = true;
        public bool vibracionActiva = true;
        public int framesObjetivo = 30;
        public string ultimaExportacion = string.Empty;
    }
}
