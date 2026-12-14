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

        if (nomeCollider.Contains("ColisionTravessao")) {
            SoundManager.Instance?.TocarBolaNaTrave();
            return;
        }

        bool bateuNoChao = (collision.collider != null && collision.collider.CompareTag("ColisaoChao"));

        if (bateuNoChao) {
            float velocidadeImpacto = collision.relativeVelocity.magnitude;
            if (velocidadeImpacto >= velocidadeMinimaQuique) {
                float intensidade = Mathf.Clamp01(velocidadeImpacto / 12f);
                SoundManager.Instance?.TocarBolaNoChao(intensidade);
            }
        }
    }
}
