using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Handles player movement with server-side validation and anti-cheat measures.
/// Processes input from the owning client and applies movement on the server.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : NetworkBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 5.0f;
    [SerializeField] private float jumpHeight = 1.5f;
    [SerializeField] private float gravity = -12f;

    private PlayerInput playerInput;
    private InputAction moveAction;
    private InputAction jumpAction;
    private CharacterController controller;
    
    private Vector3 playerVelocity;
    private Vector3 lastPosition;

    public override void OnNetworkSpawn()
    {
        controller = GetComponent<CharacterController>();
        playerInput = GetComponent<PlayerInput>();

        if (IsServer)
        {
            lastPosition = transform.position;
        }

        if (IsOwner)
        {
            moveAction = playerInput.actions.FindAction("Move");
            jumpAction = playerInput.actions.FindAction("Jump");

            if (moveAction == null || jumpAction == null)
            {
                Debug.LogError("PlayerController: Could not find a 'Move' or 'Jump' action.");
                this.enabled = false;
            }
        }
        else
        {
            playerInput.enabled = false;
        }
    }

    void Update()
    {
        if (!IsOwner) return;

        Vector2 moveInput = moveAction.ReadValue<Vector2>();
        bool isJumpPressed = jumpAction.triggered;

        SubmitInputsServerRpc(moveInput, isJumpPressed);
    }
    
    /// <summary>
    /// Processes player input on the server and applies movement with validation.
    /// </summary>
    [ServerRpc]
    private void SubmitInputsServerRpc(Vector2 moveInput, bool isJumpPressed)
    {
        bool isGrounded = controller.isGrounded;

        if (isGrounded && playerVelocity.y < 0)
        {
            playerVelocity.y = -2f;
        }

        Vector3 horizontalMove = (transform.forward * moveInput.y + transform.right * moveInput.x) * moveSpeed;

        if (isJumpPressed && isGrounded)
        {
            playerVelocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        playerVelocity.y += gravity * Time.deltaTime;
        Vector3 finalVelocity = horizontalMove + new Vector3(0, playerVelocity.y, 0);
        controller.Move(finalVelocity * Time.deltaTime);
        
        ValidateMovement();
    }
    
    /// <summary>
    /// Validates movement distance for anti-cheat purposes.
    /// </summary>
    private void ValidateMovement()
    {
        float distanceMoved = Vector3.Distance(lastPosition, transform.position);
        float maxPossibleDistance = moveSpeed * Time.deltaTime + 0.1f;
        
        if (distanceMoved > maxPossibleDistance)
        {
            Debug.LogWarning($"Player {NetworkObjectId} moved suspiciously far: {distanceMoved:F3}m (max: {maxPossibleDistance:F3}m)");
        }
        
        lastPosition = transform.position;
    }
}
