using UnityEngine;
using UnityEngine.InputSystem;

namespace Superficie
{
    /// <summary>
    /// Controles del nivel (Input System). Teclado y control:
    ///   Moverse: A/D o flechas (stick izquierdo / cruceta)
    ///   Saltar:  Espacio, W o flecha arriba (boton Sur)
    ///   Disparar flecha: K (boton Oeste o gatillo derecho)
    ///   Pausa: Escape (Start)
    /// </summary>
    public static class Controles
    {
        public const string TeclaDisparo = "K";
        public const string TeclaSalto = "ESPACIO";
        public const string TeclasMovimiento = "A / D";

        static InputAction mover, saltar, disparar, pausa;

        // Unity deshabilita las acciones al salir de Play; se recrean en cada partida.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reiniciar()
        {
            mover?.Dispose();
            saltar?.Dispose();
            disparar?.Dispose();
            pausa?.Dispose();
            mover = saltar = disparar = pausa = null;
        }

        static void Iniciar()
        {
            if (mover != null)
            {
                if (!mover.enabled) { mover.Enable(); saltar.Enable(); disparar.Enable(); pausa.Enable(); }
                return;
            }

            mover = new InputAction("Mover", InputActionType.Value, expectedControlType: "Axis");
            mover.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/a").With("Positive", "<Keyboard>/d");
            mover.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/leftArrow").With("Positive", "<Keyboard>/rightArrow");
            mover.AddBinding("<Gamepad>/leftStick/x");
            mover.AddBinding("<Gamepad>/dpad/x");

            saltar = new InputAction("Saltar", InputActionType.Button);
            saltar.AddBinding("<Keyboard>/space");
            saltar.AddBinding("<Keyboard>/w");
            saltar.AddBinding("<Keyboard>/upArrow");
            saltar.AddBinding("<Gamepad>/buttonSouth");

            disparar = new InputAction("Disparar", InputActionType.Button);
            disparar.AddBinding("<Keyboard>/k");
            disparar.AddBinding("<Gamepad>/buttonWest");
            disparar.AddBinding("<Gamepad>/rightTrigger");

            pausa = new InputAction("Pausa", InputActionType.Button);
            pausa.AddBinding("<Keyboard>/escape");
            pausa.AddBinding("<Gamepad>/start");

            mover.Enable();
            saltar.Enable();
            disparar.Enable();
            pausa.Enable();
        }

        public static float Horizontal
        {
            get
            {
                Iniciar();
                float v = mover.ReadValue<float>();
                return Mathf.Abs(v) < 0.2f ? 0f : Mathf.Sign(v);
            }
        }

        public static bool SaltoPresionado { get { Iniciar(); return saltar.WasPressedThisFrame(); } }
        public static bool SaltoMantenido { get { Iniciar(); return saltar.IsPressed(); } }
        public static bool DisparoMantenido { get { Iniciar(); return disparar.IsPressed() || disparar.WasPressedThisFrame(); } }
        public static bool PausaPresionada { get { Iniciar(); return pausa.WasPressedThisFrame(); } }

        public static bool CualquierTecla
        {
            get
            {
                Iniciar();
                if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) return true;
                var g = Gamepad.current;
                return g != null && (g.buttonSouth.wasPressedThisFrame || g.startButton.wasPressedThisFrame);
            }
        }

        public static bool TeclaReiniciar => Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
    }
}
