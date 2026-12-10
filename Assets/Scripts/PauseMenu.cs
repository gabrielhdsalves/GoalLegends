using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menu de Pausa durante a partida:
/// - Aperte ESC (ou P opcionalmente) para pausar/continuar.
/// - Instancia o prefab PainelPausa no Canvas e conecta BtnJogar, BtnReiniciar e BtnMenu automaticamente.
/// </summary>
public class PauseMenu : MonoBehaviour
{
    [Header("Configuração")]
    [SerializeField] private string nomeCenaMenu = "MenuScene";
    [SerializeField] private bool permitirTeclaP = true;

    [Header("Prefab do Menu de Pausa (Assets/Prefebs)")]
    [SerializeField] private GameObject prefabPainelPausa;

    private GameObject _painelInstanciado;
    private bool _pausado;

    private void Update()
    {
        if (MatchTimer.PartidaEncerrada) return;

        Keyboard teclado = Keyboard.current;
        if (teclado == null) return;

        bool apertouPausa = teclado.escapeKey.wasPressedThisFrame ||
                            (permitirTeclaP && teclado.pKey.wasPressedThisFrame);

        if (apertouPausa)
        {
            if (_pausado) Continuar();
            else Pausar();
        }
    }

    private void OnDestroy()
    {
        if (_pausado)
        {
            Time.timeScale = 1f;
        }
    }

    public void Pausar()
    {
        if (_pausado || MatchTimer.PartidaEncerrada) return;

        _pausado = true;
        Time.timeScale = 0f;

        GarantirPainelInstanciado();
        if (_painelInstanciado != null)
        {
            _painelInstanciado.transform.SetAsLastSibling();
            _painelInstanciado.SetActive(true);
        }
    }

    /// <summary>
    /// Retoma a partida exatamente de onde parou.
    /// </summary>
    public void Continuar()
    {
        if (!_pausado) return;

        _pausado = false;
        Time.timeScale = 1f;

        if (_painelInstanciado != null)
        {
            _painelInstanciado.SetActive(false);
        }
    }

    public void ReiniciarPartida()
    {
        _pausado = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void VoltarAoMenu()
    {
        _pausado = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(nomeCenaMenu);
    }

    private void GarantirPainelInstanciado()
    {
        if (_painelInstanciado != null || prefabPainelPausa == null) return;

        Canvas canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        _painelInstanciado = Instantiate(prefabPainelPausa, canvas.transform, false);

        foreach (Button btn in _painelInstanciado.GetComponentsInChildren<Button>(true))
        {
            string nome = btn.gameObject.name;
            if (nome == "BtnJogar" || nome == "BtnContinuar")
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(Continuar);
            }
            else if (nome == "BtnReiniciar")
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(ReiniciarPartida);
            }
            else if (nome == "BtnMenu")
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(VoltarAoMenu);
            }
        }
    }
}
