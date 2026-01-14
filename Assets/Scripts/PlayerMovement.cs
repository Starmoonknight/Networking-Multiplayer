using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem; 

namespace AI_Workshop01
{
    [RequireComponent(typeof(PlayerInput))]
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMovement : NetworkBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float _moveSpeed = 4f;

        [Header("Jump")]
        [SerializeField] private float _jumpSpeed = 3f;
        [SerializeField] private float _gravity = 18f;
        [SerializeField] private float _coyoteBuffer = 0.1f;
        [SerializeField] private float _jumpBuffer = 0.1f;

        [Header("Ground Check")]
        [SerializeField]  private float _groundCheckDistance = 0.2f;
        [SerializeField] private float _maxSlopeAngle = 45f;
        [SerializeField] private float _groundStickSpeed = -0.2f;

        [Header("Debug")]
        [SerializeField] private Transform _idMarker;
        [SerializeField] private bool _debug = true;

        private Vector2 _moveInput;
        private float _verticalSpeed;

        private float _coyoteTimer;
        private float _jumpBufferTimer;

        private PlayerInput _playerInput;
        private CharacterController _cc;

        private Renderer _idRenderer;
        private float _cosMaxSlope;



        private void Awake()
        {
            _playerInput = GetComponent<PlayerInput>();
            _cc          = GetComponent<CharacterController>();

            _cosMaxSlope = Mathf.Cos(_maxSlopeAngle * Mathf.Deg2Rad);

            var marker = _idMarker != null ? _idMarker : transform.Find("IDMarker");
            if (marker != null)
                _idRenderer = marker.GetComponent<Renderer>();

            if (_debug && _idRenderer == null)
                Debug.LogWarning("ID marker found but has no Renderer (or marker not found).");
        }


        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();

            if (_playerInput != null)
                _playerInput.enabled = IsOwner;
            
            enabled = IsOwner;

            if (_debug) 
                Debug.Log(IsOwner
                    ? "PlayerMovement: Owner -> enabled."
                    : "PlayerMovement: Not owner -> disabled.");

            if (_idRenderer != null)
                _idRenderer.material.color = IsOwner ? Color.green : Color.red;
            else if(_debug)
                Debug.LogWarning("No Renderer on child object found to tint.");
        }


        private void Update()
        {
            // Don't need this? After checking owenrship in OnNetworkSpawn Update, FixedUpdate and OnGUI() only run for the owner
            if (!IsOwner) return;  // keeping as a safety belt

            float dt = Time.deltaTime;

            bool grounded  = IsGroundedByRay(out RaycastHit groundHit);

            if (grounded)
            {
                _coyoteTimer = _coyoteBuffer; 
            }
            else if (_coyoteTimer > 0f)             // allow a short grace period to still jump after leaving the ground
            {
                _coyoteTimer = Mathf.Max(0f, _coyoteTimer - dt);    // coyote-buffer, minus time passed since last grounded. If the value is still above 0 player can jump
            }

            if (_jumpBufferTimer > 0)               // allows jump to be pressed in a small timeframe just before landing
                _jumpBufferTimer = Mathf.Max(0f, _jumpBufferTimer - dt);    // jump-buffer, minus time passed since pressed. If the value is still above 0 when landing player jumps

            bool wantsJump = _jumpBufferTimer > 0f;
            bool canJump  = (grounded || _coyoteTimer > 0f);

            if (wantsJump && canJump)               // can only jump if grounded and has pressed jump, + buffers giving extra leeway 
            {
                _verticalSpeed   = _jumpSpeed;
                _jumpBufferTimer = 0f;
                _coyoteTimer     = 0f;
                grounded         = false;           // keep consistent value within this ticks logic flow the rest of this frame
                if (_debug) Debug.Log("Jump performed!");
            }


            Vector2 move = _moveInput; 
            if (move.sqrMagnitude > 1f)             // should prevent diagonals from being faster than cardinal direction-movement 
                move.Normalize();

            Vector3 horizVelocity = new Vector3(move.x, 0f, move.y) * _moveSpeed;

            if (grounded && _verticalSpeed < 0f)
            {
                _verticalSpeed = _groundStickSpeed; // reset downward speed when grounded, with a small downward push to keep contact with ground
            }
            else
            {
                _verticalSpeed -= _gravity * dt;    // apply gravity when not grounded
            }

            Vector3 velocity = horizVelocity + Vector3.up * _verticalSpeed;

            _cc.Move(velocity * dt);
        }


        private bool IsGroundedByRay(out RaycastHit hit)
        {
            hit = default;

            Vector3 origin  = _cc.bounds.center;
            float rayLength = _cc.bounds.extents.y + _groundCheckDistance + _cc.skinWidth + 0.02f;

            // ~ is placeholder for future layer mask usage, cureently set to all layers. QueryTriggerInteraction.Ignore to not hit triggers
            if (!Physics.Raycast(origin, Vector3.down, out hit, rayLength, ~0, QueryTriggerInteraction.Ignore))
                return false;

            float upDot = Vector3.Dot(hit.normal, Vector3.up);
            return upDot >= _cosMaxSlope;
        }


        public void OnMove(InputAction.CallbackContext callbackContext)
        {
            if (!IsOwner) return;
            _moveInput = callbackContext.ReadValue<Vector2>();
        }

        public void OnJump(InputAction.CallbackContext callbackContext)
        {
            if (!IsOwner) return;

            if (callbackContext.performed)
            {
                _jumpBufferTimer = _jumpBuffer;
                if (_debug) Debug.Log("Jump pressed!");
            }
        }
        
    }

}
