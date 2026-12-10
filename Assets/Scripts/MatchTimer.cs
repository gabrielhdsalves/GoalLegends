using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Controla o cronômetro regressivo da partida utilizando o tempo definido em GameConfig.
/// Ao zerar, pausa a partida, dispara OnTempoEsgotado e instancia o prefab PainelFimDeJogo no Canvas.
/// </summary>
public class MatchTimer : MonoBehaviour
{
    public static event Action OnTempoEsgotado;
    public static bool PartidaEncerrada { get; private set; }

    [Header("Referências de UI")]
    [SerializeField] private TextMeshProUGUI textoCronometro;
    [SerializeField] private GameObject prefabPainelFimDeJogo;

    [Header("Dependências")]
    [SerializeField] private Score score;
    [SerializeField] private string nomeCenaMenu = "MenuScene";

    private float _tempoRestante;
    private bool _partidaEncerrada;
    private GameObject _painelInstanciado;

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
        PartidaEncerrada = false;

        AtualizarTextoCronometro();
    }

    private void OnDestroy()
    {
        PartidaEncerrada = false;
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
        PartidaEncerrada = true;
        Time.timeScale = 0f;

        ExibirPainelFimDeJogo();
        OnTempoEsgotado?.Invoke();
    }

    private void ExibirPainelFimDeJogo()
    {
        if (prefabPainelFimDeJogo == null) return;

        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            canvas = FindAnyObjectByType<Canvas>();
        }
        if (canvas == null) return;

        _painelInstanciado = Instantiate(prefabPainelFimDeJogo, canvas.transform, false);
        _painelInstanciado.transform.SetAsLastSibling();
        _painelInstanciado.SetActive(true);

        // Preenche o texto de resultado (vencedor + placar)
        string resultado = score != null ? score.ObterResumoResultado() : "FIM DE JOGO!";
        foreach (TextMeshProUGUI tmp in _painelInstanciado.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            if (tmp.gameObject.name == "TextoResultado")
            {
                tmp.text = resultado;
                break;
            }
        }

        // Conecta os botões do prefab automaticamente
        foreach (Button btn in _painelInstanciado.GetComponentsInChildren<Button>(true))
        {
            if (btn.gameObject.name == "BtnJogarNovamente")
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(JogarNovamente);
            }
            else if (btn.gameObject.name == "BtnMenu")
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(VoltarAoMenu);
            }
        }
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
