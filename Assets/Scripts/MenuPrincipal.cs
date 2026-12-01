using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuPrincipal : MonoBehaviour
{
    [Header("Painéis e Cenas")]
    [SerializeField] private string nomeCenaJogo = "Jogo";
    [SerializeField] private GameObject painelConfig;

    private void Start()
    {
        if (painelConfig != null)
        {
            painelConfig.SetActive(false);
        }
    }

    public void Jogar()
    {
        SceneManager.LoadScene(nomeCenaJogo);
    }

    public void AbrirConfig()
    {
        if (painelConfig != null)
        {
            painelConfig.SetActive(true);
        }
    }

    public void FecharConfig()
    {
        if (painelConfig != null)
        {
            painelConfig.SetActive(false);
        }
    }
}