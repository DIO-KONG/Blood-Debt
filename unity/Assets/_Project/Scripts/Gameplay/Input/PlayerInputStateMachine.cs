using BloodDebt.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BloodDebt.Gameplay.Input
{
    /// <summary>
    /// Key & Input Buffer State Machine sampling Unity InputSystem strictly in Update()
    /// and exposing deterministic single-consumer buffers for FixedUpdate physics & combat transitions.
    /// </summary>
    public class PlayerInputStateMachine : MonoBehaviour
    {
        private struct InputBufferSlot
        {
            public bool Pending;
            public float ExpiresAtUnscaled;
            public bool Flag;

            public void Arm(float bufferDurationSec, bool flag = false)
            {
                Pending = true;
                ExpiresAtUnscaled = Time.time + bufferDurationSec;
                Flag = flag;
            }

            public bool IsValid => Pending && Time.time <= ExpiresAtUnscaled;

            public bool Consume(out bool flag)
            {
                if (!IsValid)
                {
                    Pending = false;
                    flag = false;
                    return false;
                }

                Pending = false;
                flag = Flag;
                return true;
            }

            public void Clear()
            {
                Pending = false;
                Flag = false;
            }
        }

        [Header("Input Action Asset (New Input System)")]
        [SerializeField] private InputActionAsset inputActionsAsset;

        [Header("Buffer Windows (seconds)")]
        [SerializeField] private float jumpBufferWindowSec = 0.12f;
        [SerializeField] private float primaryAttackBufferWindowSec = 0.18f;
        [SerializeField] private float secondaryAttackBufferWindowSec = 0.16f;
        [SerializeField] private float dodgeDashBufferWindowSec = 0.15f;
        [SerializeField] private float shatterBufferWindowSec = 0.20f;
        [SerializeField] private float interactBufferWindowSec = 0.15f;

        private InputAction _moveAction;
        private InputAction _jumpAction;
        private InputAction _primaryAction;
        private InputAction _secondaryAction;
        private InputAction _dodgeAction;
        private InputAction _shatterAction;
        private InputAction _interactAction;
        private InputAction _restartAction;
        private bool _ownsRuntimeActions;

        private InputBufferSlot _jumpBuffer;
        private InputBufferSlot _primaryBuffer;
        private InputBufferSlot _secondaryBuffer;
        private InputBufferSlot _dodgeBuffer;
        private InputBufferSlot _shatterBuffer;
        private InputBufferSlot _interactBuffer;
        private InputBufferSlot _restartBuffer;

        private bool _jumpCutLatched;
        private bool _prevJumpHeld;

        // Deterministic PlayMode test override support
        private bool _hasSimulatedOverride;
        private Vector2 _simMoveAxis;
        private bool _simJumpHeld;

        public Vector2 MoveAxis { get; private set; }
        public float HorizontalAxis => Mathf.Abs(MoveAxis.x) > 0.15f ? Mathf.Sign(MoveAxis.x) : 0f;
        public bool HoldingDown => MoveAxis.y < -0.5f;
        public bool JumpHeld { get; private set; }

        private void Awake()
        {
            InitializeActions();
        }

        private void OnEnable()
        {
            InitializeActions();
            EnableActions(true);
        }

        private void OnDisable()
        {
            EnableActions(false);
            FlushAllBuffers();
        }

        private void OnDestroy()
        {
            if (_ownsRuntimeActions)
            {
                _moveAction?.Dispose();
                _jumpAction?.Dispose();
                _primaryAction?.Dispose();
                _secondaryAction?.Dispose();
                _dodgeAction?.Dispose();
                _shatterAction?.Dispose();
                _interactAction?.Dispose();
                _restartAction?.Dispose();
            }
        }

        public void ConfigureInputActions(InputActionAsset asset)
        {
            if (asset == null) return;
            inputActionsAsset = asset;
            _moveAction = null;
            InitializeActions();
            if (isActiveAndEnabled)
            {
                EnableActions(true);
            }
        }

        private void InitializeActions()
        {
            if (_moveAction != null)
            {
                return;
            }

            if (inputActionsAsset != null)
            {
                InputActionMap map = inputActionsAsset.FindActionMap("Gameplay", throwIfNotFound: false);
                if (map != null)
                {
                    _moveAction = map.FindAction("Move", false);
                    _jumpAction = map.FindAction("Jump", false);
                    _primaryAction = map.FindAction("PrimaryAttack", false);
                    _secondaryAction = map.FindAction("SecondaryAttack", false);
                    _dodgeAction = map.FindAction("DodgeDash", false);
                    _shatterAction = map.FindAction("ShatterLantern", false);
                    _interactAction = map.FindAction("Interact", false);
                    _restartAction = map.FindAction("Restart", false);
                    _ownsRuntimeActions = false;
                }
            }

            if (_moveAction != null)
            {
                return;
            }

            // Runtime fallback bindings aligned with GDD Vol.2 Section 2.3
            _ownsRuntimeActions = true;

            _moveAction = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
            _moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            _moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");
            _moveAction.AddBinding("<Gamepad>/leftStick");
            _moveAction.AddBinding("<Gamepad>/dpad");

            _jumpAction = new InputAction("Jump", InputActionType.Button);
            _jumpAction.AddBinding("<Keyboard>/space");
            _jumpAction.AddBinding("<Keyboard>/w");
            _jumpAction.AddBinding("<Keyboard>/upArrow");
            _jumpAction.AddBinding("<Gamepad>/buttonSouth");

            _primaryAction = new InputAction("PrimaryAttack", InputActionType.Button);
            _primaryAction.AddBinding("<Mouse>/leftButton");
            _primaryAction.AddBinding("<Keyboard>/j");
            _primaryAction.AddBinding("<Gamepad>/buttonWest");

            _secondaryAction = new InputAction("SecondaryAttack", InputActionType.Button);
            _secondaryAction.AddBinding("<Mouse>/rightButton");
            _secondaryAction.AddBinding("<Keyboard>/k");
            _secondaryAction.AddBinding("<Gamepad>/rightTrigger");
            _secondaryAction.AddBinding("<Gamepad>/rightShoulder");

            _dodgeAction = new InputAction("DodgeDash", InputActionType.Button);
            _dodgeAction.AddBinding("<Keyboard>/leftShift");
            _dodgeAction.AddBinding("<Keyboard>/l");
            _dodgeAction.AddBinding("<Gamepad>/buttonEast");
            _dodgeAction.AddBinding("<Gamepad>/leftTrigger");

            _shatterAction = new InputAction("ShatterLantern", InputActionType.Button);
            _shatterAction.AddBinding("<Keyboard>/f");
            _shatterAction.AddBinding("<Gamepad>/buttonNorth");

            _interactAction = new InputAction("Interact", InputActionType.Button);
            _interactAction.AddBinding("<Keyboard>/e");
            _interactAction.AddBinding("<Gamepad>/leftShoulder");

            _restartAction = new InputAction("Restart", InputActionType.Button);
            _restartAction.AddBinding("<Keyboard>/r");
            _restartAction.AddBinding("<Gamepad>/select");
        }

        private void EnableActions(bool enable)
        {
            if (enable)
            {
                _moveAction?.Enable();
                _jumpAction?.Enable();
                _primaryAction?.Enable();
                _secondaryAction?.Enable();
                _dodgeAction?.Enable();
                _shatterAction?.Enable();
                _interactAction?.Enable();
                _restartAction?.Enable();
            }
            else
            {
                _moveAction?.Disable();
                _jumpAction?.Disable();
                _primaryAction?.Disable();
                _secondaryAction?.Disable();
                _dodgeAction?.Disable();
                _shatterAction?.Disable();
                _interactAction?.Disable();
                _restartAction?.Disable();
            }
        }

        private void Update()
        {
            if (!_hasSimulatedOverride && GameEventBus.IsGamePaused)
            {
                MoveAxis = Vector2.zero;
                JumpHeld = false;
                _prevJumpHeld = false;
                FlushAllBuffers();
                return;
            }

            DetectActiveInputDevice();

            if (_hasSimulatedOverride)
            {
                MoveAxis = _simMoveAxis;
                JumpHeld = _simJumpHeld;
                if (_prevJumpHeld && !JumpHeld)
                {
                    _jumpCutLatched = true;
                }
                _prevJumpHeld = JumpHeld;
                return;
            }

            Vector2 rawMove = _moveAction != null ? _moveAction.ReadValue<Vector2>() : Vector2.zero;
            MoveAxis = Vector2.ClampMagnitude(rawMove, 1f);

            bool jumpNow = _jumpAction != null && _jumpAction.IsPressed();
            if (_jumpAction != null && _jumpAction.WasPressedThisFrame())
            {
                bool explicitUpKey = IsExplicitUpKeyControl(_jumpAction.activeControl);
                _jumpBuffer.Arm(jumpBufferWindowSec, explicitUpKey);
                _jumpCutLatched = false;
            }
            if ((_jumpAction != null && _jumpAction.WasReleasedThisFrame()) || (_prevJumpHeld && !jumpNow))
            {
                _jumpCutLatched = true;
            }
            JumpHeld = jumpNow;
            _prevJumpHeld = jumpNow;

            if (_primaryAction != null && _primaryAction.WasPressedThisFrame())
            {
                _primaryBuffer.Arm(primaryAttackBufferWindowSec);
            }
            if (_secondaryAction != null && _secondaryAction.WasPressedThisFrame())
            {
                _secondaryBuffer.Arm(secondaryAttackBufferWindowSec);
            }
            if (_dodgeAction != null && _dodgeAction.WasPressedThisFrame())
            {
                _dodgeBuffer.Arm(dodgeDashBufferWindowSec);
            }
            if (_shatterAction != null && _shatterAction.WasPressedThisFrame())
            {
                _shatterBuffer.Arm(shatterBufferWindowSec);
            }
            if (_interactAction != null && _interactAction.WasPressedThisFrame())
            {
                _interactBuffer.Arm(interactBufferWindowSec);
            }
            if (_restartAction != null && _restartAction.WasPressedThisFrame())
            {
                _restartBuffer.Arm(0.25f);
            }
        }

        private static bool IsExplicitUpKeyControl(InputControl control)
        {
            if (control == null) return false;
            string n = control.name;
            return string.Equals(n, "w", System.StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(n, "upArrow", System.StringComparison.OrdinalIgnoreCase);
        }

        private static void DetectActiveInputDevice()
        {
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            if ((kb != null && kb.anyKey.wasPressedThisFrame) ||
                (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)))
            {
                GameEventBus.SetUsingGamepad(false);
                return;
            }

            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                if (pad.buttonSouth.wasPressedThisFrame ||
                    pad.buttonWest.wasPressedThisFrame ||
                    pad.buttonEast.wasPressedThisFrame ||
                    pad.buttonNorth.wasPressedThisFrame ||
                    pad.leftShoulder.wasPressedThisFrame ||
                    pad.rightShoulder.wasPressedThisFrame ||
                    pad.startButton.wasPressedThisFrame ||
                    pad.leftStick.ReadValue().sqrMagnitude > 0.12f ||
                    pad.dpad.ReadValue().sqrMagnitude > 0.12f)
                {
                    GameEventBus.SetUsingGamepad(true);
                }
            }
        }

        /// <summary>
        /// Disambiguates S + Space on one-way platforms from normal jumps.
        /// Consumes the jump buffer only if drop-through is valid so a single key press never triggers both.
        /// </summary>
        public bool TryConsumeDropThrough(bool isOnOneWayOnly)
        {
            if (!isOnOneWayOnly || !HoldingDown || !_jumpBuffer.IsValid)
            {
                return false;
            }

            if (_jumpBuffer.Flag) // Explicit W / UpArrow always means upward jump
            {
                return false;
            }

            _jumpBuffer.Clear();
            _jumpCutLatched = false;
            return true;
        }

        public bool Peek(PlayerInputCommand cmd)
        {
            return cmd switch
            {
                PlayerInputCommand.Jump => _jumpBuffer.IsValid,
                PlayerInputCommand.PrimaryAttack => _primaryBuffer.IsValid,
                PlayerInputCommand.SecondaryAttack => _secondaryBuffer.IsValid,
                PlayerInputCommand.DodgeDash => _dodgeBuffer.IsValid,
                PlayerInputCommand.ShatterLantern => _shatterBuffer.IsValid,
                PlayerInputCommand.Interact => _interactBuffer.IsValid,
                PlayerInputCommand.Restart => _restartBuffer.IsValid,
                _ => false
            };
        }

        public bool TryConsume(PlayerInputCommand cmd)
        {
            switch (cmd)
            {
                case PlayerInputCommand.Jump:
                    if (_jumpBuffer.Consume(out _))
                    {
                        _jumpCutLatched = false;
                        return true;
                    }
                    return false;
                case PlayerInputCommand.PrimaryAttack:
                    return _primaryBuffer.Consume(out _);
                case PlayerInputCommand.SecondaryAttack:
                    return _secondaryBuffer.Consume(out _);
                case PlayerInputCommand.DodgeDash:
                    return _dodgeBuffer.Consume(out _);
                case PlayerInputCommand.ShatterLantern:
                    return _shatterBuffer.Consume(out _);
                case PlayerInputCommand.Interact:
                    return _interactBuffer.Consume(out _);
                case PlayerInputCommand.Restart:
                    return _restartBuffer.Consume(out _);
                default:
                    return false;
            }
        }

        public bool TryConsumeJumpCut()
        {
            if (!_jumpCutLatched)
            {
                return false;
            }

            _jumpCutLatched = false;
            return true;
        }

        public void FlushAllBuffers()
        {
            _jumpBuffer.Clear();
            _primaryBuffer.Clear();
            _secondaryBuffer.Clear();
            _dodgeBuffer.Clear();
            _shatterBuffer.Clear();
            _interactBuffer.Clear();
            _restartBuffer.Clear();
            _jumpCutLatched = false;
        }

        public void SetSimulatedMove(Vector2 moveAxis, bool jumpHeld)
        {
            _hasSimulatedOverride = true;
            _simMoveAxis = Vector2.ClampMagnitude(moveAxis, 1f);
            _simJumpHeld = jumpHeld;
            MoveAxis = _simMoveAxis;
            if (_prevJumpHeld && !jumpHeld)
            {
                _jumpCutLatched = true;
            }
            JumpHeld = jumpHeld;
            _prevJumpHeld = jumpHeld;
        }

        public void SimulatePress(PlayerInputCommand cmd, bool explicitUpKey = false)
        {
            _hasSimulatedOverride = true;
            switch (cmd)
            {
                case PlayerInputCommand.Jump:
                    _jumpBuffer.Arm(jumpBufferWindowSec, explicitUpKey);
                    _simJumpHeld = true;
                    JumpHeld = true;
                    _prevJumpHeld = true;
                    _jumpCutLatched = false;
                    break;
                case PlayerInputCommand.PrimaryAttack:
                    _primaryBuffer.Arm(primaryAttackBufferWindowSec);
                    break;
                case PlayerInputCommand.SecondaryAttack:
                    _secondaryBuffer.Arm(secondaryAttackBufferWindowSec);
                    break;
                case PlayerInputCommand.DodgeDash:
                    _dodgeBuffer.Arm(dodgeDashBufferWindowSec);
                    break;
                case PlayerInputCommand.ShatterLantern:
                    _shatterBuffer.Arm(shatterBufferWindowSec);
                    break;
                case PlayerInputCommand.Interact:
                    _interactBuffer.Arm(interactBufferWindowSec);
                    break;
                case PlayerInputCommand.Restart:
                    _restartBuffer.Arm(0.25f);
                    break;
            }
        }

        public void ClearSimulatedOverrides()
        {
            _hasSimulatedOverride = false;
            _simMoveAxis = Vector2.zero;
            _simJumpHeld = false;
            _prevJumpHeld = false;
            FlushAllBuffers();
        }
    }
}
