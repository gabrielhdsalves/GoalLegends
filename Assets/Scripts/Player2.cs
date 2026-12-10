using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class Player2 : MonoBehaviour
{
    private Rigidbody2D _playerRb;
    private float _xDirection;
    [SerializeField] private float xSpeed = 8f;
    [SerializeField] private float jumpForce = 12f;
    [SerializeField] private float kickForce = 15f;
    [SerializeField] private float headForce = 12f;

    [Header("Input (opcional — usa o do PlayerInput se vazio)")]
    [SerializeField] private InputActionAsset inputActions;

    private Animator _playerAnimator;
    private Rigidbody2D _ballRb;
    private bool onJumpCount = false;
    private bool isTouchingBall = false;
    private string parteContato = ""; // Guarda "Pe" ou "Cabeca"
    private Vector3 _startPos;
    private Vector3 _startScale;

    private InputActionAsset _runtimeActions;
    private InputAction _moveAction;
    private InputAction _jumpAction;
    private InputAction _attackAction;
    private InputAction _attackFracoAction;

    private void Awake()
    {
        _playerRb = GetComponent<Rigidbody2D>();
        _playerAnimator = GetComponentInChildren<Animator>();
        _startPos = transform.position;
        _startScale = transform.localScale;

        ConfigurarInputSemConflitoWebGL();
    }

    private void ConfigurarInputSemConflitoWebGL()
    {
        PlayerInput playerInput = GetComponent<PlayerInput>();
        InputActionAsset origem = inputActions != null
            ? inputActions
            : (playerInput != null ? playerInput.actions : null);

        // Desativa o PlayerInput para evitar que os 2 jogadores disputem posse exclusiva do teclado no WebGL/itch.io
        if (playerInput != null)
        {
            playerInput.enabled = false;
        }

        if (origem == null) return;

        _runtimeActions = Instantiate(origem);
        GameConfig.CarregarAtalhos(_runtimeActions);

        InputActionMap map = _runtimeActions.FindActionMap("Player");
        if (map == null) return;

        _moveAction = map.FindAction("Move2");
        _jumpAction = map.FindAction("Jump2");
        _attackAction = map.FindAction("Attack2");
        _attackFracoAction = map.FindAction("Player2Attacks2");
    }

    private void OnEnable()
    {
        Gol.OnGolMarcado += ResetPosition;

        if (_jumpAction != null) _jumpAction.performed += AoPular;
        if (_attackAction != null) _attackAction.performed += AoChuteForte;
        if (_attackFracoAction != null) _attackFracoAction.performed += AoChuteFraco;

        _moveAction?.Enable();
        _jumpAction?.Enable();
        _attackAction?.Enable();
        _attackFracoAction?.Enable();
    }

    private void OnDisable()
    {
        Gol.OnGolMarcado -= ResetPosition;

        if (_jumpAction != null) _jumpAction.performed -= AoPular;
        if (_attackAction != null) _attackAction.performed -= AoChuteForte;
        if (_attackFracoAction != null) _attackFracoAction.performed -= AoChuteFraco;

        _moveAction?.Disable();
        _jumpAction?.Disable();
        _attackAction?.Disable();
        _attackFracoAction?.Disable();
    }

    private void OnDestroy()
    {
        if (_runtimeActions != null)
        {
            Destroy(_runtimeActions);
        }
    }

    private void AoPular(InputAction.CallbackContext _)
    {
        if (Time.timeScale == 0f) return;
        OnJump2();
    }

    private void AoChuteForte(InputAction.CallbackContext _)
    {
        if (Time.timeScale == 0f) return;
        OnAttack2();
    }

    private void AoChuteFraco(InputAction.CallbackContext _)
    {
        if (Time.timeScale == 0f) return;
        OnPlayer2Attacks2();
    }

    private void ResetPosition(int _)
    {
        transform.position = _startPos;
        transform.localScale = _startScale;
        _playerRb.linearVelocity = Vector2.zero;
        _playerRb.angularVelocity = 0f;
        onJumpCount = false;
    }

    void OnMove2(InputValue input)
    {
        _xDirection = input.Get<float>();
    }

    void FlipSprite()
    {
        float sinal = Math.Sign(_playerRb.linearVelocityX);
        if (sinal != 0)
        {
            transform.localScale = new Vector3(sinal, 1, 1);
        }
    }

    void Movimentar()
    {
        _playerRb.linearVelocityX = _xDirection * xSpeed;
        bool isRunning = Mathf.Abs(_playerRb.linearVelocityX) > 0.05f;
        _playerAnimator.SetBool("IsRunning", isRunning);
        if (isRunning)
        {
            FlipSprite();
        }
    }

    private void FixedUpdate()
    {
        if (_moveAction != null)
        {
            _xDirection = _moveAction.ReadValue<float>();
        }
        Movimentar();
    }

    void OnJump2()
    {
        if (onJumpCount) return;

        onJumpCount = true;
        _playerRb.linearVelocityY = 0;
        _playerRb.AddForceY(jumpForce, ForceMode2D.Impulse);
        _playerAnimator.SetBool("IsJump", true);
    }

    void OnAttack2()
    {
        if (isTouchingBall && _ballRb != null && parteContato == "Pe")
        {
            _ballRb.linearVelocity = Vector2.zero;
            Vector2 direcaoChute = new Vector2(transform.localScale.x, 0.8f).normalized;
            _ballRb.AddForce(direcaoChute * kickForce, ForceMode2D.Impulse);
            SoundManager.Instance?.TocarChuteForte();
        }

        _playerAnimator.SetTrigger("IsKick");
    }
    
    void OnPlayer2Attacks2()
    {
        if (isTouchingBall && _ballRb != null && parteContato == "Pe")
        {
            _ballRb.linearVelocity = Vector2.zero;
            Vector2 direcaoChute = new Vector2(transform.localScale.x, 0.0f).normalized;
            _ballRb.AddForce(direcaoChute * kickForce, ForceMode2D.Impulse);
            SoundManager.Instance?.TocarChuteFraco();
        }

        _playerAnimator.SetTrigger("IsKick");
    }
    
    private void ExecutarCabecada()
    {
        if (_ballRb != null)
        {
            // Zera o impulso anterior da bola para a cabeçada responder imediatamente
            _ballRb.linearVelocity = Vector2.zero;

            // Impulsiona na direção em que o jogador está virado
            Vector2 direcaoCabecada = new Vector2(transform.localScale.x, 0.2f).normalized;
            _ballRb.AddForce(direcaoCabecada * headForce, ForceMode2D.Impulse);
            SoundManager.Instance?.TocarChuteFraco();
        }
    }

    public void RegistrarContatoBola(Rigidbody2D ballRb, string parte)
    {
        _ballRb = ballRb;
        isTouchingBall = true;
        parteContato = parte;
        
        if (parte == "Cabeca" && onJumpCount)
        {
            ExecutarCabecada();
        }
    }

    public void LimparContatoBola(string parte)
    {
        if (parteContato == parte)
        {
            isTouchingBall = false;
            _ballRb = null;
            parteContato = "";
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("ColisaoChao"))
        {
            _playerAnimator.SetBool("IsJump", false);
            onJumpCount = false;
        }
    }
}