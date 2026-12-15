using UnityEngine;
using UnityEngine.InputSystem;

namespace JuegoLenguajes.Comun
{
    /// <summary>
    /// Lee teclado, ratón y mando con el Input System. El resto de scripts del jugador
    /// solo consulta estas propiedades, así que los controles se cambian únicamente aquí.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class EntradaJugador : MonoBehaviour
    {
        InputAction mover, saltar, espada, arco, dash, curar;

        /// <summary>Ponlo en false para congelar los controles (diálogos, cinemáticas).</summary>
        public bool Habilitada { get; set; } = true;

        public float Horizontal => Habilitada ? Redondear(mover.ReadValue<Vector2>().x) : 0f;
        public float Vertical => Habilitada ? Redondear(mover.ReadValue<Vector2>().y) : 0f;
        public bool SaltarPulsado => Habilitada && saltar.WasPressedThisFrame();
        public bool SaltarMantenido => Habilitada && saltar.IsPressed();
        public bool EspadaPulsada => Habilitada && espada.WasPressedThisFrame();
        public bool ArcoPulsado => Habilitada && arco.WasPressedThisFrame();
        public bool DashPulsado => Habilitada && dash.WasPressedThisFrame();
        public bool CurarMantenido => Habilitada && curar.IsPressed();

        void Awake()
        {
            mover = new InputAction("Mover", InputActionType.Value, expectedControlType: "Vector2");
            mover.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            mover.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            mover.AddBinding("<Gamepad>/leftStick");
            mover.AddBinding("<Gamepad>/dpad");

            saltar = Boton("Saltar", "<Keyboard>/space", "<Gamepad>/buttonSouth");
            espada = Boton("Espada", "<Keyboard>/j", "<Mouse>/leftButton", "<Gamepad>/buttonWest");
            arco = Boton("Arco", "<Keyboard>/k", "<Mouse>/rightButton", "<Gamepad>/buttonNorth");
            dash = Boton("Dash", "<Keyboard>/l", "<Keyboard>/leftShift", "<Gamepad>/rightTrigger");
            curar = Boton("Curar", "<Keyboard>/q", "<Gamepad>/buttonEast");
        }

        static InputAction Boton(string nombre, params string[] teclas)
        {
            var accion = new InputAction(nombre, InputActionType.Button);
            foreach (var tecla in teclas) accion.AddBinding(tecla);
            return accion;
        }

        static float Redondear(float v) => Mathf.Abs(v) < 0.35f ? 0f : Mathf.Sign(v);

        void OnEnable()
        {
            foreach (var a in new[] { mover, saltar, espada, arco, dash, curar }) a.Enable();
        }

        void OnDisable()
        {
            foreach (var a in new[] { mover, saltar, espada, arco, dash, curar }) a.Disable();
        }
    }
}
