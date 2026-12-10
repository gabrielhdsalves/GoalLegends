using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// A cada 10 segundos aplica um efeito aleatório na bola:
/// - Bola Gigante (aumenta escala)
/// - Bola Pequena (2x menor)
/// - Bola Turbo (aumenta a velocidade dos chutes/movimento + destaque visual)
/// Reseta automaticamente ao final da duração ou quando sai um gol.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class EfeitosBola : MonoBehaviour
{
    private enum TipoEfeito
    {
        Nenhum = -1,
        Gigante = 0,
        Pequena = 1,
        Turbo = 2
    }

    [Header("Temporização")]
    [SerializeField] private float intervaloSegundos = 10f;
    [SerializeField] private float duracaoEfeito = 6f;

    [Header("Parâmetros dos Efeitos")]
    [Tooltip("2.5x cabe no gol; aumente até 10 se quiser modo super caótico.")]
    [SerializeField] private float multiplicadorGigante = 2.5f;
    [SerializeField] private float multiplicadorPequena = 0.5f;
    [SerializeField] private float multiplicadorVelocidade = 1.8f;
    [SerializeField] private Color corTurbo = new Color(1f, 0.55f, 0.15f, 1f);
    [SerializeField] private float velocidadeTransicaoEscala = 8f;

    [Header("UI Opcional")]
    [SerializeField] private TextMeshProUGUI textoAvisoEfeito;

    private Rigidbody2D _rb;
    private SpriteRenderer _spriteRenderer;
    private Vector3 _escalaOriginal;
    private Vector3 _escalaAlvo;
    private float _massaOriginal;
    private Color _corOriginal = Color.white;

    private TipoEfeito _ultimoEfeito = TipoEfeito.Nenhum;
    private Coroutine _rotinaCiclo;
    private Coroutine _rotinaResetEfeito;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        _escalaOriginal = transform.localScale;
        _escalaAlvo = _escalaOriginal;
        _massaOriginal = _rb != null ? _rb.mass : 1f;

        if (_spriteRenderer != null)
        {
            _corOriginal = _spriteRenderer.color;
        }
    }

    private void OnEnable()
    {
        Gol.OnGolMarcado += AoMarcarGol;
        _rotinaCiclo = StartCoroutine(CicloEfeitos());
    }

    private void OnDisable()
    {
        Gol.OnGolMarcado -= AoMarcarGol;

        if (_rotinaCiclo != null) StopCoroutine(_rotinaCiclo);
        if (_rotinaResetEfeito != null) StopCoroutine(_rotinaResetEfeito);
        RestaurarBola();
    }

    private void Update()
    {
        if (transform.localScale != _escalaAlvo)
        {
            transform.localScale = Vector3.Lerp(
                transform.localScale,
                _escalaAlvo,
                Time.deltaTime * velocidadeTransicaoEscala
            );
        }
    }

    private IEnumerator CicloEfeitos()
    {
        while (true)
        {
            yield return new WaitForSeconds(intervaloSegundos);
            AtivarEfeitoAleatorio();
        }
    }

    private void AtivarEfeitoAleatorio()
    {
        TipoEfeito escolhido;
        do
        {
            escolhido = (TipoEfeito)Random.Range(0, 3);
        } while (escolhido == _ultimoEfeito);

        _ultimoEfeito = escolhido;
        AplicarEfeito(escolhido);
    }

    private void AplicarEfeito(TipoEfeito efeito)
    {
        RestaurarBola();

        switch (efeito)
        {
            case TipoEfeito.Gigante:
                _escalaAlvo = _escalaOriginal * multiplicadorGigante;
                // Eleva levemente a bola para não prender no chão ao crescer
                transform.position += new Vector3(0f, 0.35f, 0f);
                break;

            case TipoEfeito.Pequena:
                _escalaAlvo = _escalaOriginal * multiplicadorPequena;
                break;

            case TipoEfeito.Turbo:
                if (_rb != null)
                {
                    // Reduzir a massa faz todos os chutes (ForceMode2D.Impulse) saírem mais rápidos!
                    _rb.mass = Mathf.Max(0.1f, _massaOriginal / multiplicadorVelocidade);
                    _rb.linearVelocity *= multiplicadorVelocidade;
                }
                if (_spriteRenderer != null)
                {
                    _spriteRenderer.color = corTurbo;
                }
                break;
        }

        if (_rotinaResetEfeito != null) StopCoroutine(_rotinaResetEfeito);
        _rotinaResetEfeito = StartCoroutine(AguardarERestaurar());
    }

    private IEnumerator AguardarERestaurar()
    {
        yield return new WaitForSeconds(duracaoEfeito);
        RestaurarBola();
    }

    private void AoMarcarGol(int _)
    {
        if (_rotinaResetEfeito != null) StopCoroutine(_rotinaResetEfeito);
        RestaurarBola();
        transform.localScale = _escalaOriginal;
    }

    private void RestaurarBola()
    {
        _escalaAlvo = _escalaOriginal;

        if (_rb != null)
        {
            _rb.mass = _massaOriginal;
        }

        if (_spriteRenderer != null)
        {
            _spriteRenderer.color = _corOriginal;
        }

    }
}
