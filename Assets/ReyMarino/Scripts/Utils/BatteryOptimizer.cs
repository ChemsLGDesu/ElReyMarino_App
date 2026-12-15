using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace ReyMarino.Utils
{
    /// <summary>
    /// Ahorro de batería para el turno de atención:
    /// 60 FPS, pantalla siempre encendida y renderizado bajo demanda.
    /// No contiene lógica en Update: usa Invoke para volver al intervalo de reposo.
    /// Registra PointerDown/Move/Wheel en la raíz del UIDocument para forzar
    /// renderFrameInterval = 1 inmediatamente al tocar o hacer scroll.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BatteryOptimizer : MonoBehaviour
    {
        [SerializeField, Range(15, 60)] private int _framesObjetivo = 60;
        [SerializeField, Min(1)] private int _intervaloReposo = 6;
        [SerializeField, Min(0.1f)] private float _segundosActivos = 1.5f;
        [SerializeField] private UIDocument _documento;

        private bool _modoAtencionActivo;
        private VisualElement _raizRegistrada;

        public bool ModoAtencionActivo => _modoAtencionActivo;
        public int FramesObjetivo => _framesObjetivo;

        private void Awake()
        {
            if (_documento == null)
            {
                _documento = GetComponent<UIDocument>();
            }

            if (_documento != null && _documento.rootVisualElement != null)
            {
                RegistrarEventos(_documento.rootVisualElement);
            }
        }

        public void RegistrarEventos(VisualElement raiz)
        {
            if (raiz == null || raiz == _raizRegistrada)
            {
                return;
            }

            DesregistrarEventos();
            _raizRegistrada = raiz;
            raiz.RegisterCallback<PointerDownEvent>(AlPointerDown, TrickleDown.TrickleDown);
            raiz.RegisterCallback<PointerMoveEvent>(AlPointerMove, TrickleDown.TrickleDown);
            raiz.RegisterCallback<WheelEvent>(AlWheel, TrickleDown.TrickleDown);
        }

        public void DesregistrarEventos()
        {
            if (_raizRegistrada == null)
            {
                return;
            }

            _raizRegistrada.UnregisterCallback<PointerDownEvent>(AlPointerDown, TrickleDown.TrickleDown);
            _raizRegistrada.UnregisterCallback<PointerMoveEvent>(AlPointerMove, TrickleDown.TrickleDown);
            _raizRegistrada.UnregisterCallback<WheelEvent>(AlWheel, TrickleDown.TrickleDown);
            _raizRegistrada = null;
        }

        public void ActivarModoAtencion()
        {
            _modoAtencionActivo = true;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            OnDemandRendering.renderFrameInterval = 1;
            CancelInvoke(nameof(VolverAReposo));
        }

        /// <summary>Llamar desde eventos táctiles: mantiene 60 FPS durante la interacción y luego baja el ritmo.</summary>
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

        private void AlPointerDown(PointerDownEvent evt)
        {
            NotificarInteraccion();
        }

        private void AlPointerMove(PointerMoveEvent evt)
        {
            NotificarInteraccion();
        }

        private void AlWheel(WheelEvent evt)
        {
            NotificarInteraccion();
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
            DesregistrarEventos();

            if (_modoAtencionActivo)
            {
                DesactivarModoAtencion();
            }
        }
    }
}
