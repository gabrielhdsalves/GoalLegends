using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Centraliza a persistência das configurações do jogo (tempo de partida e atalhos)
/// utilizando PlayerPrefs e o sistema nativo de binding overrides do Unity Input System.
/// </summary>
public static class GameConfig
{
    private const string KEY_TEMPO_PARTIDA = "GoalLegends_TempoPartida";
    private const string KEY_REBINDS = "GoalLegends_InputRebinds";

    public const float TEMPO_PADRAO = 90f;

    /// <summary>
    /// Duração configurada da partida em segundos.
    /// </summary>
    public static float TempoPartidaSegundos
    {
        get => PlayerPrefs.GetFloat(KEY_TEMPO_PARTIDA, TEMPO_PADRAO);
        set
        {
            float tempoValido = Mathf.Max(10f, value);
            PlayerPrefs.SetFloat(KEY_TEMPO_PARTIDA, tempoValido);
            PlayerPrefs.Save();
        }
    }

    /// <summary>
    /// Salva todos os atalhos customizados do InputActionAsset em JSON no PlayerPrefs.
    /// </summary>
    public static void SalvarAtalhos(InputActionAsset actions)
    {
        if (actions == null) return;

        string json = actions.SaveBindingOverridesAsJson();
        PlayerPrefs.SetString(KEY_REBINDS, json);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// Aplica os atalhos salvos ao InputActionAsset informado (ex.: PlayerInput.actions).
    /// </summary>
    public static void CarregarAtalhos(InputActionAsset actions)
    {
        if (actions == null) return;

        string json = PlayerPrefs.GetString(KEY_REBINDS, string.Empty);
        if (!string.IsNullOrEmpty(json))
        {
            actions.LoadBindingOverridesFromJson(json);
        }
    }

    /// <summary>
    /// Remove todos os atalhos customizados e restaura os padrões do InputActionAsset.
    /// </summary>
    public static void ResetarAtalhos(InputActionAsset actions)
    {
        if (actions != null)
        {
            actions.RemoveAllBindingOverrides();
        }

        PlayerPrefs.DeleteKey(KEY_REBINDS);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// Restaura tanto o tempo de partida quanto todos os atalhos para o padrão.
    /// </summary>
    public static void ResetarTudo(InputActionAsset actions)
    {
        TempoPartidaSegundos = TEMPO_PADRAO;
        ResetarAtalhos(actions);
    }

    /// <summary>
    /// Formata segundos no padrão MM:SS (ex.: 90 -> "01:30").
    /// </summary>
    public static string FormatarTempo(float segundos)
    {
        int totalSegundos = Mathf.Max(0, Mathf.CeilToInt(segundos));
        int minutos = totalSegundos / 60;
        int restoSegundos = totalSegundos % 60;
        return $"{minutos:00}:{restoSegundos:00}";
    }
}
