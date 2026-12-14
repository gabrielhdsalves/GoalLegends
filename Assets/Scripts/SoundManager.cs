using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Gerencia os efeitos sonoros da partida (chutes, trave, torcida no gol e apito final).
/// Escuta automaticamente Gol.OnGolMarcado e MatchTimer.OnTempoEsgotado (Padrão Observer).
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    [Header("Clipes de Áudio (Assets/Sounds)")]
    [SerializeField] private AudioClip somChuteForte;
    [SerializeField] private AudioClip somChuteFraco;
    [SerializeField] private AudioClip somBolaNaTrave;
    [SerializeField] private AudioClip somBolaNoChao;
    [SerializeField] private AudioClip somGolTorcida;
    [SerializeField] private AudioClip somApitoFinal;

    [Header("Volumes e Latência")]
    [SerializeField, Range(0f, 1f)] private float volumeGeral = 1f;
    [SerializeField, Range(0f, 1f)] private float volumeTrave = 0.45f;
    [SerializeField, Range(0f, 1f)] private float volumeChao = 0.55f;
    [SerializeField] private float cooldownTrave = 0.15f;
    [SerializeField] private float cooldownChao = 0.08f;
    [SerializeField, Range(0.001f, 0.2f)] private float limiarSilencio = 0.02f;
    [Tooltip("Segundos de silêncio inicial pulados no som da trave (funciona no WebGL). Calculado automaticamente no Editor.")]
    [SerializeField] private float offsetInicialTrave = 0f;

    private AudioSource _audioSource;
    private AudioSource _audioSourceTrave;
    private float _ultimoSomTrave = -10f;
    private float _ultimoSomChao = -10f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        _audioSource = GetComponent<AudioSource>();
        _audioSource.playOnAwake = false;
        _audioSource.ignoreListenerPause = true;

        // AudioSource dedicado para a trave (permite usar .time no WebGL sem depender de AudioClip.GetData)
        _audioSourceTrave = gameObject.AddComponent<AudioSource>();
        _audioSourceTrave.playOnAwake = false;
        _audioSourceTrave.ignoreListenerPause = true;

#if UNITY_EDITOR
        CarregarClipesPadraoSeVazio();
        AtualizarOffsetTraveSeVazio();
#endif

        // No desktop/Editor ainda remove silêncio inicial dos demais clipes
        somBolaNoChao = RemoverSilencioInicial(somBolaNoChao);
        somChuteForte = RemoverSilencioInicial(somChuteForte);
        somChuteFraco = RemoverSilencioInicial(somChuteFraco);
    }

    /// <summary>
    /// Cria uma versão em memória do AudioClip cortando o silêncio inicial (comum em MP3s),
    /// eliminando o atraso perceptível entre a colisão e o som.
    /// </summary>
    private AudioClip RemoverSilencioInicial(AudioClip original)
    {
        if (original == null) return null;

        if (original.loadState != AudioDataLoadState.Loaded)
        {
            original.LoadAudioData();
        }

        int canais = original.channels;
        int totalFrames = original.samples;
        if (totalFrames <= 0 || canais <= 0) return original;

        float[] dados = new float[totalFrames * canais];
        if (!original.GetData(dados, 0)) return original;

        int primeiroFrameComSom = -1;
        for (int frame = 0; frame < totalFrames; frame++)
        {
            for (int c = 0; c < canais; c++)
            {
                if (Mathf.Abs(dados[frame * canais + c]) >= limiarSilencio)
                {
                    primeiroFrameComSom = frame;
                    break;
                }
            }
            if (primeiroFrameComSom >= 0) break;
        }

        // Se já começa com som logo nos primeiros 10ms, não precisa recriar
        int margemFrames = Mathf.RoundToInt(original.frequency * 0.005f);
        if (primeiroFrameComSom <= margemFrames * 2) return original;

        int inicioFrame = Mathf.Max(0, primeiroFrameComSom - margemFrames);
        int novosFrames = totalFrames - inicioFrame;
        if (novosFrames <= 0) return original;

        float[] dadosCortados = new float[novosFrames * canais];
        System.Array.Copy(dados, inicioFrame * canais, dadosCortados, 0, dadosCortados.Length);

        AudioClip clipCortado = AudioClip.Create(
            original.name + "_Trimmed",
            novosFrames,
            canais,
            original.frequency,
            false
        );
        clipCortado.SetData(dadosCortados, 0);
        return clipCortado;
    }

    private void OnEnable()
    {
        Gol.OnGolMarcado += AoMarcarGol;
        MatchTimer.OnTempoEsgotado += AoEncerrarPartida;
    }

    private void OnDisable()
    {
        Gol.OnGolMarcado -= AoMarcarGol;
        MatchTimer.OnTempoEsgotado -= AoEncerrarPartida;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void AoMarcarGol(int _)
    {
        Tocar(somGolTorcida);
    }

    private void AoEncerrarPartida()
    {
        Tocar(somApitoFinal);
    }

    public void TocarChuteForte()
    {
        Tocar(somChuteForte);
    }

    public void TocarChuteFraco()
    {
        Tocar(somChuteFraco);
    }

    public void TocarBolaNaTrave()
    {
        if (Time.unscaledTime - _ultimoSomTrave < cooldownTrave) return;
        _ultimoSomTrave = Time.unscaledTime;

        if (somBolaNaTrave == null || _audioSourceTrave == null) return;

        _audioSourceTrave.Stop();
        _audioSourceTrave.clip = somBolaNaTrave;
        _audioSourceTrave.volume = volumeGeral * volumeTrave;
        _audioSourceTrave.time = Mathf.Clamp(offsetInicialTrave, 0f, Mathf.Max(0f, somBolaNaTrave.length - 0.02f));
        _audioSourceTrave.Play();
    }

    public void TocarBolaNoChao(float intensidade = 1f)
    {
        if (Time.unscaledTime - _ultimoSomChao < cooldownChao) return;
        _ultimoSomChao = Time.unscaledTime;
        Tocar(somBolaNoChao, volumeChao * Mathf.Clamp(intensidade, 0.25f, 1f));
    }

    private void Tocar(AudioClip clip, float multiplicadorVolume = 1f)
    {
        if (clip == null || _audioSource == null) return;
        _audioSource.PlayOneShot(clip, volumeGeral * multiplicadorVolume);
    }

#if UNITY_EDITOR
    private void Reset()
    {
        CarregarClipesPadraoSeVazio();
        AtualizarOffsetTraveSeVazio();
    }

    private void OnValidate()
    {
        CarregarClipesPadraoSeVazio();
        AtualizarOffsetTraveSeVazio();
    }

    private void AtualizarOffsetTraveSeVazio()
    {
        if (offsetInicialTrave > 0f || somBolaNaTrave == null) return;

        float calculado = CalcularOffsetSilencio(somBolaNaTrave);
        if (calculado > 0.01f)
        {
            offsetInicialTrave = calculado;
        }
    }

    private float CalcularOffsetSilencio(AudioClip clip)
    {
        if (clip == null) return 0f;
        if (clip.loadState != AudioDataLoadState.Loaded)
        {
            clip.LoadAudioData();
        }

        int canais = clip.channels;
        int totalFrames = clip.samples;
        if (totalFrames <= 0 || canais <= 0 || clip.frequency <= 0) return 0f;

        float[] dados = new float[totalFrames * canais];
        if (!clip.GetData(dados, 0)) return 0f;

        for (int frame = 0; frame < totalFrames; frame++)
        {
            for (int c = 0; c < canais; c++)
            {
                if (Mathf.Abs(dados[frame * canais + c]) >= limiarSilencio)
                {
                    float segundos = (float)frame / clip.frequency;
                    return Mathf.Max(0f, segundos - 0.005f);
                }
            }
        }

        return 0f;
    }

    private void CarregarClipesPadraoSeVazio()
    {
        if (somChuteForte == null)
            somChuteForte = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/chuteforte.mp3");
        if (somChuteFraco == null)
            somChuteFraco = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/chutefraco.mp3");
        if (somBolaNaTrave == null)
            somBolaNaTrave = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/bolanatrave.mp3");
        if (somBolaNoChao == null)
            somBolaNoChao = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/bolanochao.mp3");
        if (somGolTorcida == null)
            somGolTorcida = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/torcidaaplaudindo.mp3");
        if (somApitoFinal == null)
            somApitoFinal = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/apitofinal.mp3");
    }
#endif
}
