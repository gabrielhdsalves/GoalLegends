using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Controla o cronômetro regressivo da partida utilizando o tempo definido em GameConfig.
/// Ao zerar, pausa a partida, dispara OnTempoEsgotado e exibe o painel de fim de jogo (se atribuído).
/// </summary>
public class MatchTimer : MonoBehaviour
{
    public static event Action OnTempoEsgotado;

    [Header("Referências de UI")]
    [SerializeField] private TextMeshProUGUI textoCronometro;
    [SerializeField] private GameObject painelFimDeJogo;
    [SerializeField] private TextMeshProUGUI textoResultado;

    [Header("Dependências")]
    [SerializeField] private Score score;
    [SerializeField] private string nomeCenaMenu = "MenuScene";

    private float _tempoRestante;
    private bool _partidaEncerrada;

    private void Awake()
    {
        if (textoCronometro == null)
        {
            textoCronometro = GetComponent<TextMeshProUGUI>();
        }

        if (score == null)
        {
            score = FindAnyObjectByType<Score>();
        }
    }

    private void Start()
    {
        Time.timeScale = 1f;
        _tempoRestante = GameConfig.TempoPartidaSegundos;
        _partidaEncerrada = false;

        if (painelFimDeJogo != null)
        {
            painelFimDeJogo.SetActive(false);
        }

        AtualizarTextoCronometro();
    }

    private void Update()
    {
        if (_partidaEncerrada) return;

        _tempoRestante -= Time.deltaTime;
        if (_tempoRestante <= 0f)
        {
            _tempoRestante = 0f;
            AtualizarTextoCronometro();
            EncerrarPartida();
            return;
        }

        AtualizarTextoCronometro();
    }

    private void AtualizarTextoCronometro()
    {
        if (textoCronometro != null)
        {
            textoCronometro.text = GameConfig.FormatarTempo(_tempoRestante);
        }
    }

    private void EncerrarPartida()
    {
        _partidaEncerrada = true;
        Time.timeScale = 0f;

        if (textoResultado != null)
        {
            textoResultado.text = score != null
                ? score.ObterResumoResultado()
                : "FIM DE JOGO!";
        }

        if (painelFimDeJogo != null)
        {
            painelFimDeJogo.SetActive(true);
        }

        OnTempoEsgotado?.Invoke();
    }

    /// <summary>
    /// Reinicia a cena atual da partida (para botão "Jogar Novamente").
    /// </summary>
    public void JogarNovamente()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    /// <summary>
    /// Retorna para a cena de menu principal (para botão "Menu").
    /// </summary>
    public void VoltarAoMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(nomeCenaMenu);
    }
}
