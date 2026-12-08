using UnityEngine;
using UnityEngine.InputSystem;

namespace BloodDebt.Gameplay
{
    /// <summary>
    /// New Input System wrapper providing 0.12s input buffers and deterministic simulated-input hooks for tests.
    /// </summary>
    public sealed class PlayerInputHandler : MonoBehaviour
    {
        [SerializeField] private InputActionAsset inputActionsAsset;
        [SerializeField] private float bufferWindow = 0.12f;

        private InputActionAsset _runtimeAsset;
        private InputAction _moveAction;
        private InputAction _jumpAction;
        private InputAction _primaryAction;
        private InputAction _secondaryAction;
        private InputAction _dodgeAction;
        private InputAction _shatterAction;
        private InputAction _interactAction;
        private InputAction _restartAction;

        private float _jumpBufferTimer;
        private float _primaryBufferTimer;
        private float _secondaryBufferTimer;
        private float _dodgeBufferTimer;
        private float _shatterBufferTimer;
        private float _interactBufferTimer;
        private float _restartBufferTimer;

        public Vector2 MoveInput { get; private set; }
        public bool JumpHeld { get; private set; }
        public bool DownHeld => MoveInput.y < -0.5f;

        public bool HasBufferedJump => _jumpBufferTimer > 0f;
        public bool HasBufferedPrimary => _primaryBufferTimer > 0f;
        public bool HasBufferedSecondary => _secondaryBufferTimer > 0f;
        public bool HasBufferedDodge => _dodgeBufferTimer > 0f;
        public bool HasBufferedShatter => _shatterBufferTimer > 0f;
        public bool HasBufferedInteract => _interactBufferTimer > 0f;
        public bool HasBufferedRestart => _restartBufferTimer > 0f;

        // Deterministic test hooks
        public bool UseSimulatedInput { get; set; }
        public Vector2 SimMove { get; set; }
        public bool SimJumpHeld { get; set; }

        private void Awake()
        {
            InitializeActions();
        }

        private void OnEnable()
        {
            if (_runtimeAsset == null)
            {
                InitializeActions();
            }
            _runtimeAsset?.Enable();
        }

        private void OnDisable()
        {
            _runtimeAsset?.Disable();
        }

        private void OnDestroy()
        {
            if (_runtimeAsset != null)
            {
                Destroy(_runtimeAsset);
                _runtimeAsset = null;
            }
        }

        public void SetInputActionAsset(InputActionAsset asset)
        {
            inputActionsAsset = asset;
        }

        public void SetBufferWindow(float seconds)
        {
            bufferWindow = Mathf.Max(0.02f, seconds);
        }

        private void InitializeActions()
        {
            if (_runtimeAsset != null)
            {
                return;
            }

            if (inputActionsAsset != null)
            {
                _runtimeAsset = Instantiate(inputActionsAsset);
            }
            else
            {
                _runtimeAsset = BuildFallbackInputAsset();
            }

            InputActionMap map = _runtimeAsset.FindActionMap("Player", true);
            _moveAction = map.FindAction("Move", true);
            _jumpAction = map.FindAction("Jump", true);
            _primaryAction = map.FindAction("PrimaryAttack", true);
            _secondaryAction = map.FindAction("SecondaryAttack", true);
            _dodgeAction = map.FindAction("DodgeDash", true);
            _shatterAction = map.FindAction("ShatterLantern", true);
            _interactAction = map.FindAction("Interact", true);
            _restartAction = map.FindAction("Restart", false);
        }

        private static InputActionAsset BuildFallbackInputAsset()
        {
            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            var map = new InputActionMap("Player");
            var move = map.AddAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            map.AddAction("Jump", InputActionType.Button, "<Keyboard>/space");
            map.AddAction("PrimaryAttack", InputActionType.Button, "<Keyboard>/j");
            map.AddAction("SecondaryAttack", InputActionType.Button, "<Keyboard>/k");
            map.AddAction("DodgeDash", InputActionType.Button, "<Keyboard>/leftShift");
            map.AddAction("ShatterLantern", InputActionType.Button, "<Keyboard>/f");
            map.AddAction("Interact", InputActionType.Button, "<Keyboard>/e");
            map.AddAction("Restart", InputActionType.Button, "<Keyboard>/r");
            asset.AddActionMap(map);
            return asset;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_jumpBufferTimer > 0f) _jumpBufferTimer = Mathf.Max(0f, _jumpBufferTimer - dt);
            if (_primaryBufferTimer > 0f) _primaryBufferTimer = Mathf.Max(0f, _primaryBufferTimer - dt);
            if (_secondaryBufferTimer > 0f) _secondaryBufferTimer = Mathf.Max(0f, _secondaryBufferTimer - dt);
            if (_dodgeBufferTimer > 0f) _dodgeBufferTimer = Mathf.Max(0f, _dodgeBufferTimer - dt);
            if (_shatterBufferTimer > 0f) _shatterBufferTimer = Mathf.Max(0f, _shatterBufferTimer - dt);
            if (_interactBufferTimer > 0f) _interactBufferTimer = Mathf.Max(0f, _interactBufferTimer - dt);
            if (_restartBufferTimer > 0f) _restartBufferTimer = Mathf.Max(0f, _restartBufferTimer - dt);

            if (UseSimulatedInput)
            {
                MoveInput = SimMove;
                JumpHeld = SimJumpHeld;
                return;
            }

            if (_moveAction == null) return;

            MoveInput = _moveAction.ReadValue<Vector2>();
            JumpHeld = _jumpAction != null && _jumpAction.IsPressed();

            if (_jumpAction != null && _jumpAction.WasPressedThisFrame()) _jumpBufferTimer = bufferWindow;
            if (_primaryAction != null && _primaryAction.WasPressedThisFrame()) _primaryBufferTimer = bufferWindow;
            if (_secondaryAction != null && _secondaryAction.WasPressedThisFrame()) _secondaryBufferTimer = bufferWindow;
            if (_dodgeAction != null && _dodgeAction.WasPressedThisFrame()) _dodgeBufferTimer = bufferWindow;
            if (_shatterAction != null && _shatterAction.WasPressedThisFrame()) _shatterBufferTimer = bufferWindow;
            if (_interactAction != null && _interactAction.WasPressedThisFrame()) _interactBufferTimer = bufferWindow;
            if (_restartAction != null && _restartAction.WasPressedThisFrame()) _restartBufferTimer = bufferWindow;
        }

        public bool ConsumeJumpBuffer()
        {
            if (_jumpBufferTimer <= 0f) return false;
            _jumpBufferTimer = 0f;
            return true;
        }

        public bool ConsumePrimaryBuffer()
        {
            if (_primaryBufferTimer <= 0f) return false;
            _primaryBufferTimer = 0f;
            return true;
        }

        public bool ConsumeSecondaryBuffer()
        {
            if (_secondaryBufferTimer <= 0f) return false;
            _secondaryBufferTimer = 0f;
            return true;
        }

        public bool ConsumeDodgeBuffer()
        {
            if (_dodgeBufferTimer <= 0f) return false;
            _dodgeBufferTimer = 0f;
            return true;
        }

        public bool ConsumeShatterBuffer()
        {
            if (_shatterBufferTimer <= 0f) return false;
            _shatterBufferTimer = 0f;
            return true;
        }

        public bool ConsumeInteractBuffer()
        {
            if (_interactBufferTimer <= 0f) return false;
            _interactBufferTimer = 0f;
            return true;
        }

        public bool ConsumeRestartBuffer()
        {
            if (_restartBufferTimer <= 0f) return false;
            _restartBufferTimer = 0f;
            return true;
        }

        public void TriggerSimJump(bool hold = true)
        {
            UseSimulatedInput = true;
            SimJumpHeld = hold;
            JumpHeld = hold;
            _jumpBufferTimer = bufferWindow;
        }

        public void TriggerSimDropThrough()
        {
            UseSimulatedInput = true;
            SimMove = new Vector2(0f, -1f);
            MoveInput = SimMove;
            _jumpBufferTimer = bufferWindow;
        }

        public void TriggerSimPrimaryAttack()
        {
            UseSimulatedInput = true;
            _primaryBufferTimer = bufferWindow;
        }

        public void TriggerSimSecondaryAttack()
        {
            UseSimulatedInput = true;
            _secondaryBufferTimer = bufferWindow;
        }

        public void TriggerSimDodgeDash(float dirX = 1f)
        {
            UseSimulatedInput = true;
            if (Mathf.Abs(dirX) > 0.01f)
            {
                SimMove = new Vector2(Mathf.Sign(dirX), 0f);
                MoveInput = SimMove;
            }
            _dodgeBufferTimer = bufferWindow;
        }

        public void TriggerSimShatter()
        {
            UseSimulatedInput = true;
            _shatterBufferTimer = bufferWindow;
        }

        public void TriggerSimInteract()
        {
            UseSimulatedInput = true;
            _interactBufferTimer = bufferWindow;
        }

        public void ClearAllBuffers()
        {
            _jumpBufferTimer = 0f;
            _primaryBufferTimer = 0f;
            _secondaryBufferTimer = 0f;
            _dodgeBufferTimer = 0f;
            _shatterBufferTimer = 0f;
            _interactBufferTimer = 0f;
            _restartBufferTimer = 0f;
            SimMove = Vector2.zero;
            SimJumpHeld = false;
            MoveInput = Vector2.zero;
            JumpHeld = false;
        }
    }
}
