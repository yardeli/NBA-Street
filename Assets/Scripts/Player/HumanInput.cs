using UnityEngine;

/// <summary>
/// Reads keyboard/gamepad input and feeds it into PlayerController.
/// NBA Street-style input: directional tricks, input buffering, context-sensitive actions.
/// </summary>
[RequireComponent(typeof(PlayerController))]
public class HumanInput : MonoBehaviour
{
    private PlayerController _player;
    private Camera _mainCamera;

    // Input buffering — queue inputs so fast button presses don't get lost
    private float _shootBuffer;
    private float _dunkBuffer;
    private float _passBuffer;
    private float _trickBuffer;
    private float _stealBuffer;
    private const float BufferWindow = 0.15f; // 150ms input buffer

    void Awake()
    {
        _player = GetComponent<PlayerController>();
        _player.isHumanControlled = true;
    }

    void Update()
    {
        if (_mainCamera == null)
            _mainCamera = Camera.main;

        ReadMovement();
        ReadActions();
        ProcessBufferedInputs();
    }

    void ReadMovement()
    {
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");

        // Camera-relative movement
        if (_mainCamera != null)
        {
            Vector3 camForward = _mainCamera.transform.forward;
            Vector3 camRight = _mainCamera.transform.right;
            camForward.y = 0f;
            camRight.y = 0f;
            camForward.Normalize();
            camRight.Normalize();

            Vector3 rawInput = camForward * v + camRight * h;
            float magnitude = Mathf.Clamp01(new Vector2(h, v).magnitude);
            _player.moveInput = rawInput.normalized * magnitude;
        }
        else
        {
            _player.moveInput = new Vector3(h, 0f, v);
        }

        // Sprint — K key or Left Shift or gamepad trigger
        _player.sprintInput = Input.GetKey(KeyCode.K) || Input.GetKey(KeyCode.LeftShift) || Input.GetButton("Fire3");
    }

    void ReadActions()
    {
        // Shoot / Block — Space
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetButtonDown("Fire1"))
        {
            if (_player.hasBall)
                _shootBuffer = BufferWindow;
            else
                _shootBuffer = BufferWindow; // block on defense
        }

        // Dunk — U
        if (Input.GetKeyDown(KeyCode.U))
        {
            if (_player.hasBall)
                _dunkBuffer = BufferWindow;
        }

        // Pass — E
        if (Input.GetKeyDown(KeyCode.E) || Input.GetButtonDown("Fire2"))
        {
            _passBuffer = BufferWindow;
        }

        // Trick / Steal — Q (context-sensitive)
        if (Input.GetKeyDown(KeyCode.Q))
        {
            if (_player.hasBall)
                _trickBuffer = BufferWindow;
            else
                _stealBuffer = BufferWindow;
        }

        // Switch player — Tab (immediate, no buffer needed)
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            _player.switchInput = true;
        }

        // Gamebreaker — R (immediate)
        if (Input.GetKeyDown(KeyCode.R))
        {
            _player.gamebreakerInput = true;
        }
    }

    void ProcessBufferedInputs()
    {
        float dt = Time.deltaTime;

        // Only process buffered inputs when player isn't locked in an action
        if (!_player.isPerformingAction)
        {
            if (_shootBuffer > 0)
            {
                _player.shootInput = true;
                _shootBuffer = 0;
            }

            if (_dunkBuffer > 0 && _player.hasBall)
            {
                _player.dunkInput = true;
                _dunkBuffer = 0;
            }

            if (_passBuffer > 0 && _player.hasBall)
            {
                _player.passInput = true;
                _passBuffer = 0;
            }

            if (_trickBuffer > 0 && _player.hasBall)
            {
                _player.trickInput = true;
                _trickBuffer = 0;
            }

            if (_stealBuffer > 0 && !_player.hasBall)
            {
                _player.blockStealInput = true;
                _stealBuffer = 0;
            }
        }

        // Decay buffers
        if (_shootBuffer > 0) _shootBuffer -= dt;
        if (_dunkBuffer > 0) _dunkBuffer -= dt;
        if (_passBuffer > 0) _passBuffer -= dt;
        if (_trickBuffer > 0) _trickBuffer -= dt;
        if (_stealBuffer > 0) _stealBuffer -= dt;
    }
}
