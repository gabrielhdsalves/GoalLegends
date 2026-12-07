using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Controla o painel de Configurações no Menu Principal:
/// - Seleção do tempo de partida via TMP_Dropdown
/// - Remapeamento interativo de atalhos (Rebinding) para Jogador 1 e Jogador 2
/// - Botão de restaurar padrões
/// </summary>
public class ConfigUI : MonoBehaviour
{
    [Serializable]
    public class ItemAtalho
    {
        [Tooltip("Nome da Action no InputSystem_Actions (ex.: Move, Jump, Attack, Player1Attacks2, Move2, Jump2, Attack2, Player2Attacks2)")]
        public string nomeAcao;

        [Tooltip("0 para botões simples. Para Move/Move2 (1D Axis): 1 = Esquerda, 2 = Direita.")]
        public int bindingIndex;

        public Button botao;
        public TextMeshProUGUI textoTecla;
    }

    [Header("Input System")]
    [SerializeField] private InputActionAsset inputActions;
    [SerializeField] private string nomeActionMap = "Player";

    [Header("Tempo de Partida (Dropdown)")]
    [SerializeField] private TMP_Dropdown dropdownTempo;
    [SerializeField] private float[] opcoesTempoSegundos = { 30f, 60f, 90f, 120f, 180f, 300f };

    [Header("Remapeamento de Atalhos")]
    [SerializeField] private List<ItemAtalho> atalhos = new List<ItemAtalho>();
    [SerializeField] private TextMeshProUGUI textoStatusRebind;

    private InputActionRebindingExtensions.RebindingOperation _operacaoRebind;

    private void Awake()
    {
        ConfigurarDropdownTempo();
        ConfigurarBotoesAtalho();
    }

    private void OnEnable()
    {
        GameConfig.CarregarAtalhos(inputActions);
        SincronizarDropdownComConfig();
        AtualizarTodosTextosAtalho();
        DefinirStatus(string.Empty);
    }

    private void OnDisable()
    {
        CancelarRebindAtual();
    }

    private void OnDestroy()
    {
        CancelarRebindAtual();
    }

    private void ConfigurarDropdownTempo()
    {
        if (dropdownTempo == null || opcoesTempoSegundos == null || opcoesTempoSegundos.Length == 0)
        {
            return;
        }

        dropdownTempo.ClearOptions();
        List<string> labels = new List<string>(opcoesTempoSegundos.Length);
        foreach (float segundos in opcoesTempoSegundos)
        {
            labels.Add(GameConfig.FormatarTempo(segundos));
        }

        dropdownTempo.AddOptions(labels);
        dropdownTempo.onValueChanged.RemoveListener(AoMudarTempoDropdown);
        dropdownTempo.onValueChanged.AddListener(AoMudarTempoDropdown);
    }

    private void SincronizarDropdownComConfig()
    {
        if (dropdownTempo == null || opcoesTempoSegundos == null || opcoesTempoSegundos.Length == 0)
        {
            return;
        }

        float tempoSalvo = GameConfig.TempoPartidaSegundos;
        int indiceMaisProximo = 0;
        float menorDiferenca = float.MaxValue;

        for (int i = 0; i < opcoesTempoSegundos.Length; i++)
        {
            float diferenca = Mathf.Abs(opcoesTempoSegundos[i] - tempoSalvo);
            if (diferenca < menorDiferenca)
            {
                menorDiferenca = diferenca;
                indiceMaisProximo = i;
            }
        }

        dropdownTempo.SetValueWithoutNotify(indiceMaisProximo);
        dropdownTempo.RefreshShownValue();
    }

    private void AoMudarTempoDropdown(int indice)
    {
        if (opcoesTempoSegundos == null || indice < 0 || indice >= opcoesTempoSegundos.Length)
        {
            return;
        }

        GameConfig.TempoPartidaSegundos = opcoesTempoSegundos[indice];
    }

    private void ConfigurarBotoesAtalho()
    {
        foreach (ItemAtalho item in atalhos)
        {
            if (item == null || item.botao == null) continue;

            ItemAtalho itemCapturado = item;
            item.botao.onClick.RemoveAllListeners();
            item.botao.onClick.AddListener(() => IniciarRebind(itemCapturado));
        }
    }

    private InputAction ObterAction(string nomeAcao)
    {
        if (inputActions == null || string.IsNullOrEmpty(nomeAcao)) return null;

        InputActionMap map = inputActions.FindActionMap(nomeActionMap);
        return map != null ? map.FindAction(nomeAcao) : inputActions.FindAction(nomeAcao);
    }

    /// <summary>
    /// Inicia a captura interativa da próxima tecla ou botão do mouse para o atalho clicado.
    /// </summary>
    public void IniciarRebind(ItemAtalho item)
    {
        if (item == null || _operacaoRebind != null) return;

        InputAction action = ObterAction(item.nomeAcao);
        if (action == null)
        {
            Debug.LogWarning($"[ConfigUI] Action '{item.nomeAcao}' não encontrada no InputActionAsset.");
            return;
        }

        if (item.bindingIndex < 0 || item.bindingIndex >= action.bindings.Count)
        {
            Debug.LogWarning($"[ConfigUI] bindingIndex {item.bindingIndex} inválido para Action '{item.nomeAcao}'.");
            return;
        }

        bool estavaHabilitada = action.enabled;
        action.Disable();

        DefinirInteracaoBotoes(false);
        if (item.textoTecla != null)
        {
            item.textoTecla.text = "...";
        }
        DefinirStatus("Pressione uma tecla ou botão do mouse (ESC para cancelar)...");

        _operacaoRebind = action.PerformInteractiveRebinding(item.bindingIndex)
            .WithControlsExcluding("<Mouse>/position")
            .WithControlsExcluding("<Mouse>/delta")
            .WithControlsExcluding("<Mouse>/scroll")
            .WithCancelingThrough("<Keyboard>/escape")
            .OnMatchWaitForAnother(0.1f)
            .OnComplete(operacao =>
            {
                FinalizarRebind(operacao, action, estavaHabilitada, salvou: true);
            })
            .OnCancel(operacao =>
            {
                FinalizarRebind(operacao, action, estavaHabilitada, salvou: false);
            });

        _operacaoRebind.Start();
    }

    private void FinalizarRebind(
        InputActionRebindingExtensions.RebindingOperation operacao,
        InputAction action,
        bool reabilitar,
        bool salvou)
    {
        operacao?.Dispose();
        _operacaoRebind = null;

        if (reabilitar && action != null)
        {
            action.Enable();
        }

        if (salvou)
        {
            GameConfig.SalvarAtalhos(inputActions);
            DefinirStatus("Atalho atualizado!");
        }
        else
        {
            DefinirStatus("Alteração cancelada.");
        }

        DefinirInteracaoBotoes(true);
        AtualizarTodosTextosAtalho();
    }

    private void CancelarRebindAtual()
    {
        if (_operacaoRebind != null)
        {
            _operacaoRebind.Cancel();
            _operacaoRebind?.Dispose();
            _operacaoRebind = null;
            DefinirInteracaoBotoes(true);
        }
    }

    private void DefinirInteracaoBotoes(bool interativo)
    {
        foreach (ItemAtalho item in atalhos)
        {
            if (item != null && item.botao != null)
            {
                item.botao.interactable = interativo;
            }
        }
    }

    private void AtualizarTodosTextosAtalho()
    {
        foreach (ItemAtalho item in atalhos)
        {
            if (item == null || item.textoTecla == null) continue;

            InputAction action = ObterAction(item.nomeAcao);
            if (action != null && item.bindingIndex >= 0 && item.bindingIndex < action.bindings.Count)
            {
                item.textoTecla.text = action.GetBindingDisplayString(item.bindingIndex);
            }
            else
            {
                item.textoTecla.text = "-";
            }
        }
    }

    private void DefinirStatus(string mensagem)
    {
        if (textoStatusRebind != null)
        {
            textoStatusRebind.text = mensagem;
        }
    }

    /// <summary>
    /// Conecte este método ao OnClick de um botão "Restaurar Padrões" no painel de configurações.
    /// </summary>
    public void RestaurarPadroes()
    {
        CancelarRebindAtual();
        GameConfig.ResetarTudo(inputActions);
        SincronizarDropdownComConfig();
        AtualizarTodosTextosAtalho();
        DefinirStatus("Configurações restauradas para o padrão.");
    }
}
