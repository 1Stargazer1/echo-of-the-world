using System;
using System.Collections.Generic;
using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Core
{
    /// <summary>
    /// ScriptableObject-based input broker that decouples player input from gameplay logic.
    /// Create one asset via <em>Assets → Create → Game → Core → Input Reader</em> and
    /// assign the project's <c>InputActionAsset</c> to it. Other systems subscribe to
    /// the always-available events instead of polling <c>Input.*</c> or coupling to
    /// <c>UnityEngine.InputSystem</c> directly.
    /// </summary>
    /// <remarks>
    /// All input-system-specific code is wrapped in <c>#if ENABLE_INPUT_SYSTEM</c> so
    /// the asset compiles and the public event surface remains available even when the
    /// Input System package is not installed. In that scenario all methods are no-ops
    /// and events are never raised.
    /// <para>
    /// Assumes the <see cref="UnityEngine.InputSystem.InputActionAsset"/> contains two
    /// action maps named <c>"Gameplay"</c> and <c>"Dialogue"</c>. Missing maps or
    /// actions are handled gracefully.
    /// </para>
    /// </remarks>
    [CreateAssetMenu(fileName = "InputReader", menuName = "Game/Core/Input Reader")]
    public class InputReader : ScriptableObject
    {
        // ── Serialised fields (Input System only) ─────────────────────────────────

#if ENABLE_INPUT_SYSTEM
        /// <summary>
        /// The Unity Input Actions asset that defines the Gameplay and Dialogue action maps.
        /// Assign in the Inspector on the InputReader ScriptableObject asset.
        /// </summary>
        [SerializeField] private InputActionAsset inputActions;

        private InputActionMap gameplayMap;
        private InputActionMap dialogueMap;

        // Tracks every (action, delegate) pair bound during OnEnable so they can be
        // cleanly removed in OnDisable without capturing lambda identity issues.
        private readonly List<(InputAction action, Action<InputAction.CallbackContext> handler)>
            _boundCallbacks = new List<(InputAction, Action<InputAction.CallbackContext>)>();

        private readonly List<(InputAction action, Action<InputAction.CallbackContext> handler)>
            _canceledCallbacks = new List<(InputAction, Action<InputAction.CallbackContext>)>();
#endif

        // ── Always-available events ───────────────────────────────────────────────

        /// <summary>
        /// Raised when the player presses the Interact button in either the
        /// Gameplay or Dialogue action map.
        /// </summary>
        public event Action OnInteract;

        /// <summary>
        /// Raised when the player presses the advance/confirm button mapped to
        /// <c>AdvanceDialogue</c> in the Dialogue action map.
        /// </summary>
        public event Action OnAdvanceDialogue;

        /// <summary>
        /// Raised when the move axis value changes, including when the stick or
        /// keys are released (value will be <see cref="Vector2.zero"/>).
        /// </summary>
        public event Action<Vector2> OnMove;

        /// <summary>
        /// Raised when the Jump button enters the <c>performed</c> phase.
        /// </summary>
        public event Action OnJump;

        /// <summary>Raised when the Attack button enters the <c>performed</c> phase.</summary>
        public event Action OnAttack;

        /// <summary>Raised every frame while the Attack button is held (for nail-art charging).</summary>
        public event Action OnAttackHeld;

        /// <summary>Raised when the Attack button is released.</summary>
        public event Action OnAttackReleased;

        /// <summary>Raised when the Heal button starts being held.</summary>
        public event Action OnHealStarted;

        /// <summary>Raised when the Heal button is released before completion.</summary>
        public event Action OnHealCanceled;

        /// <summary>Raised when the Spell button is pressed.</summary>
        public event Action OnSpell;

        /// <summary>Raised when the Dash button is pressed.</summary>
        public event Action OnDash;

        /// <summary>Raised when the Pause button is pressed.</summary>
        public event Action OnPause;

        /// <summary>Raised when the Map button is pressed.</summary>
        public event Action OnMap;

        /// <summary>
        /// Raised when down is pressed (true) or released (false).
        /// Used by IllusoryFloor and down-spell targeting.
        /// </summary>
        public event Action<bool> OnDownHeld;

        // ── Unity ScriptableObject lifecycle ──────────────────────────────────────

        private void OnEnable()
        {
#if ENABLE_INPUT_SYSTEM
            if (inputActions == null)
            {
                Debug.LogWarning("[InputReader] No InputActionAsset assigned. Input will not function.", this);
                return;
            }

            gameplayMap = inputActions.FindActionMap("Gameplay", throwIfNotFound: false);
            dialogueMap = inputActions.FindActionMap("Dialogue", throwIfNotFound: false);

            if (gameplayMap != null)
            {
                BindAction<Vector2>(gameplayMap.FindAction("Move",     throwIfNotFound: false),
                                    v => OnMove?.Invoke(v));
                BindAction(         gameplayMap.FindAction("Jump",     throwIfNotFound: false),
                                    () => OnJump?.Invoke());
                BindAction(         gameplayMap.FindAction("Attack",   throwIfNotFound: false),
                                    () => OnAttack?.Invoke());
                BindActionHeld(     gameplayMap.FindAction("Attack",   throwIfNotFound: false),
                                    () => OnAttackHeld?.Invoke(),
                                    () => OnAttackReleased?.Invoke());
                BindActionHeld(     gameplayMap.FindAction("Heal",     throwIfNotFound: false),
                                    () => OnHealStarted?.Invoke(),
                                    () => OnHealCanceled?.Invoke());
                BindAction(         gameplayMap.FindAction("Spell",    throwIfNotFound: false),
                                    () => OnSpell?.Invoke());
                BindAction(         gameplayMap.FindAction("Dash",     throwIfNotFound: false),
                                    () => OnDash?.Invoke());
                BindAction(         gameplayMap.FindAction("Pause",    throwIfNotFound: false),
                                    () => OnPause?.Invoke());
                BindAction(         gameplayMap.FindAction("Map",      throwIfNotFound: false),
                                    () => OnMap?.Invoke());
                BindActionHeld(     gameplayMap.FindAction("CastDown", throwIfNotFound: false),
                                    () => OnDownHeld?.Invoke(true),
                                    () => OnDownHeld?.Invoke(false));
                BindAction(         gameplayMap.FindAction("Interact", throwIfNotFound: false),
                                    () => OnInteract?.Invoke());
            }

            if (dialogueMap != null)
            {
                BindAction(dialogueMap.FindAction("AdvanceDialogue", throwIfNotFound: false),
                           () => OnAdvanceDialogue?.Invoke());
                BindAction(dialogueMap.FindAction("Interact",        throwIfNotFound: false),
                           () => OnInteract?.Invoke());
            }
#endif
        }

        private void OnDisable()
        {
#if ENABLE_INPUT_SYSTEM
            UnbindAll();
            gameplayMap?.Disable();
            dialogueMap?.Disable();
#endif
        }

        // ── Input map control ─────────────────────────────────────────────────────

        /// <summary>
        /// Activates the <c>Gameplay</c> action map and deactivates the <c>Dialogue</c> map.
        /// Call this when transitioning from menus or dialogue back into live gameplay.
        /// </summary>
        public void EnableGameplayInput()
        {
#if ENABLE_INPUT_SYSTEM
            dialogueMap?.Disable();
            gameplayMap?.Enable();
#endif
        }

        /// <summary>Alias for <see cref="EnableGameplayInput"/>; called by PauseMenu.</summary>
        public void EnableGameplayMap() => EnableGameplayInput();

        /// <summary>Alias for UI contexts — currently re-enables gameplay map while UI is open.</summary>
        public void EnableUIMap() => EnableGameplayInput();

        /// <summary>
        /// Activates the <c>Dialogue</c> action map and deactivates the <c>Gameplay</c> map.
        /// Call this at the start of any dialogue sequence so gameplay actions
        /// do not fire during cutscenes or NPC conversations.
        /// </summary>
        public void EnableDialogueInput()
        {
#if ENABLE_INPUT_SYSTEM
            gameplayMap?.Disable();
            dialogueMap?.Enable();
#endif
        }

        /// <summary>
        /// Deactivates all action maps. The player receives no input until a map
        /// is re-enabled via <see cref="EnableGameplayInput"/> or <see cref="EnableDialogueInput"/>.
        /// </summary>
        public void DisableAllInput()
        {
#if ENABLE_INPUT_SYSTEM
            gameplayMap?.Disable();
            dialogueMap?.Disable();
#endif
        }

        // ── Bind / unbind helpers ─────────────────────────────────────────────────

#if ENABLE_INPUT_SYSTEM
        /// <summary>
        /// Subscribes <paramref name="callback"/> to the <c>performed</c> phase of
        /// <paramref name="action"/> and records the binding for cleanup on disable.
        /// Null action or callback are silently ignored.
        /// </summary>
        /// <param name="action">The input action to observe. May be <c>null</c>.</param>
        /// <param name="callback">The zero-argument callback to invoke on each performed event.</param>
        private void BindAction(InputAction action, Action callback)
        {
            if (action == null || callback == null) return;

            void Handler(InputAction.CallbackContext _) => callback();
            action.performed += Handler;
            _boundCallbacks.Add((action, Handler));
        }

        /// <summary>
        /// Subscribes <paramref name="callback"/> to the <c>performed</c> phase of
        /// <paramref name="action"/>, reading the action value as <typeparamref name="T"/>,
        /// and records the binding for cleanup on disable.
        /// Null action or callback are silently ignored.
        /// </summary>
        /// <typeparam name="T">
        /// The value type of the action (e.g. <see cref="Vector2"/>, <see cref="float"/>).
        /// Must be a value type.
        /// </typeparam>
        /// <param name="action">The input action to observe. May be <c>null</c>.</param>
        /// <param name="callback">The typed callback invoked with the action value on each performed event.</param>
        private void BindAction<T>(InputAction action, Action<T> callback) where T : struct
        {
            if (action == null || callback == null) return;

            void Handler(InputAction.CallbackContext ctx) => callback(ctx.ReadValue<T>());
            action.performed += Handler;
            _boundCallbacks.Add((action, Handler));
        }

        /// <summary>
        /// Subscribes <paramref name="onStart"/> to the <c>performed</c> phase and
        /// <paramref name="onRelease"/> to the <c>canceled</c> phase of <paramref name="action"/>.
        /// Used for hold-based inputs (heal, nail-art charge, down-cast).
        /// </summary>
        private void BindActionHeld(InputAction action, Action onStart, Action onRelease)
        {
            if (action == null) return;

            if (onStart != null)
            {
                void StartHandler(InputAction.CallbackContext _) => onStart();
                action.performed += StartHandler;
                _boundCallbacks.Add((action, StartHandler));
            }

            if (onRelease != null)
            {
                void CancelHandler(InputAction.CallbackContext _) => onRelease();
                action.canceled += CancelHandler;
                // Store canceled handlers with a sentinel — we store them the same way;
                // UnbindAll removes .performed; for .canceled we need separate storage.
                _canceledCallbacks.Add((action, CancelHandler));
            }
        }

        /// <summary>
        /// Removes all delegates registered via <see cref="BindAction"/> and clears
        /// the tracking list. Called automatically in <c>OnDisable</c>.
        /// </summary>
        private void UnbindAll()
        {
            foreach (var (action, handler) in _boundCallbacks)
            {
                if (action != null)
                    action.performed -= handler;
            }
            _boundCallbacks.Clear();

            foreach (var (action, handler) in _canceledCallbacks)
            {
                if (action != null)
                    action.canceled -= handler;
            }
            _canceledCallbacks.Clear();
        }
#endif
    }
}
