using UnityEngine;

/// <summary>
/// Instancia os prefabs de efeitos visuais (confetes e faíscas) saindo do lado do gol que tomou gol.
/// Escuta automaticamente Gol.OnGolMarcado (Padrão Observer).
/// </summary>
public class EfeitoGol : MonoBehaviour
{
    [Header("Prefabs dos Efeitos (Assets/Prefebs)")]
    [SerializeField] private GameObject prefabConfetes;
    [SerializeField] private GameObject prefabFaiscas;

    [Header("Referências dos Gols (opcional — busca por nome se vazio)")]
    [SerializeField] private Transform golEsquerdo;
    [SerializeField] private Transform golDireito;

    [Header("Ajustes")]
    [SerializeField] private float duracaoObjeto = 3.5f;

    private void Awake()
    {
        if (golEsquerdo == null)
        {
            GameObject go = GameObject.Find("GolEsquerdo");
            if (go != null) golEsquerdo = go.transform;
        }

        if (golDireito == null)
        {
            GameObject go = GameObject.Find("GolDireito");
            if (go != null) golDireito = go.transform;
        }
    }

    private void OnEnable()
    {
        Gol.OnGolMarcado += AoMarcarGol;
    }

    private void OnDisable()
    {
        Gol.OnGolMarcado -= AoMarcarGol;
    }

    private void AoMarcarGol(int teamQueTomouGol)
    {
        bool foiNoEsquerdo = teamQueTomouGol == 1;
        Transform golAlvo = foiNoEsquerdo ? golEsquerdo : golDireito;
        if (golAlvo == null) return;

        Vector3 origem = ObterCentroGol(golAlvo);
        Quaternion rotacao = Quaternion.Euler(0f, 0f, foiNoEsquerdo ? -35f : 35f);

        DispararPrefab(prefabConfetes, origem, rotacao);
        DispararPrefab(prefabFaiscas, origem + new Vector3(0f, 0.4f, 0f), rotacao);
    }

    private void DispararPrefab(GameObject prefab, Vector3 posicao, Quaternion rotacao)
    {
        if (prefab == null) return;

        GameObject instancia = Instantiate(prefab, posicao, rotacao);
        ParticleSystem ps = instancia.GetComponent<ParticleSystem>();
        if (ps != null && !ps.isPlaying)
        {
            ps.Play();
        }

        Destroy(instancia, duracaoObjeto);
    }

    /// <summary>
    /// Calcula o centro real do gol em coordenadas de mundo usando os colliders filhos.
    /// </summary>
    private Vector3 ObterCentroGol(Transform gol)
    {
        Collider2D[] colliders = gol.GetComponentsInChildren<Collider2D>();
        if (colliders != null && colliders.Length > 0)
        {
            Bounds bounds = colliders[0].bounds;
            for (int i = 1; i < colliders.Length; i++)
            {
                bounds.Encapsulate(colliders[i].bounds);
            }
            return new Vector3(bounds.center.x, bounds.center.y, 0f);
        }

        return new Vector3(gol.position.x, gol.position.y, 0f);
    }
}
