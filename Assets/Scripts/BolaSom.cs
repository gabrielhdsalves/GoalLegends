using UnityEngine;

/// <summary>
/// Detecta colisões da bola com o travessão/trave e com o chão, disparando os sons no SoundManager.
/// Deve ficar no GameObject da Bola (que possui o Rigidbody2D).
/// </summary>
public class BolaSom : MonoBehaviour
{
    [SerializeField] private float velocidadeMinimaQuique = 1.5f;

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision == null) return;

        // Quando o pai (GolDireito/GolEsquerdo) tem Rigidbody2D,
        // collision.gameObject aponta para o pai; collision.collider aponta para o collider exato!
        string nomeCollider = collision.collider != null ? collision.collider.gameObject.name : string.Empty;
        string nomeObjeto = collision.gameObject != null ? collision.gameObject.name : string.Empty;

        if (nomeCollider.Contains("Travessao") || nomeCollider.Contains("Trave") ||
            nomeObjeto.Contains("Travessao") || nomeObjeto.Contains("Trave"))
        {
            SoundManager.Instance?.TocarBolaNaTrave();
            return;
        }

        bool bateuNoChao =
            (collision.collider != null && collision.collider.CompareTag("ColisaoChao")) ||
            (collision.gameObject != null && collision.gameObject.CompareTag("ColisaoChao"));

        if (bateuNoChao)
        {
            float velocidadeImpacto = collision.relativeVelocity.magnitude;
            if (velocidadeImpacto >= velocidadeMinimaQuique)
            {
                float intensidade = Mathf.Clamp01(velocidadeImpacto / 12f);
                SoundManager.Instance?.TocarBolaNoChao(intensidade);
            }
        }
    }
}
