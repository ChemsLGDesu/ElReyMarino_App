using UnityEngine;
using UnityEngine.Rendering;

namespace ReyMarino.Utils
{
    /// <summary>
    /// Ahorro de batería para el turno de atención:
    /// 30 FPS, pantalla siempre encendida y renderizado bajo demanda.
    /// No contiene lógica en Update: usa Invoke para volver al intervalo de reposo.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BatteryOptimizer : MonoBehaviour
    {
        [SerializeField, Range(15, 60)] private int _framesObjetivo = 30;
        [SerializeField, Min(1)] private int _intervaloReposo = 6;
        [SerializeField, Min(0.1f)] private float _segundosActivos = 1.5f;

        private bool _modoAtencionActivo;

        public bool ModoAtencionActivo => _modoAtencionActivo;

        public void ActivarModoAtencion()
        {
            _modoAtencionActivo = true;
            Application.targetFrameRate = _framesObjetivo;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            OnDemandRendering.renderFrameInterval = 1;
            CancelInvoke(nameof(VolverAReposo));
        }

        /// <summary>Llamar desde eventos táctiles: mantiene 30 FPS durante la interacción y luego baja el ritmo.</summary>
        public void NotificarInteraccion()
        {
            if (!_modoAtencionActivo)
            {
                ActivarModoAtencion();
            }

            OnDemandRendering.renderFrameInterval = 1;
            CancelInvoke(nameof(VolverAReposo));
            Invoke(nameof(VolverAReposo), _segundosActivos);
        }

        public void DesactivarModoAtencion()
        {
            _modoAtencionActivo = false;
            CancelInvoke(nameof(VolverAReposo));
            OnDemandRendering.renderFrameInterval = 1;
            Application.targetFrameRate = -1;
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
        }

        private void VolverAReposo()
        {
            if (!_modoAtencionActivo)
            {
                return;
            }

            OnDemandRendering.renderFrameInterval = _intervaloReposo;
        }

        private void OnDisable()
        {
            if (_modoAtencionActivo)
            {
                DesactivarModoAtencion();
            }
        }
    }
}
