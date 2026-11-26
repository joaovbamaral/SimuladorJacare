using UnityEngine;

/// <summary>
/// Aqui você coloca os modelos 3D e texturas que baixou.
/// Depois clique em  Jacaré > Montar Cena de Teste  de novo.
/// Campo vazio = o jogo usa um modelo provisório.
/// </summary>
[CreateAssetMenu(menuName = "Jacaré/Config Visual", fileName = "ConfigVisualJacare")]
public class ConfigVisualJacare : ScriptableObject
{
    [Header("Modelos grátis que já vieram no projeto")]
    [Tooltip("Usa os modelos da pasta Assets/Jacare/Baixados (Poly Haven e OpenGameArt) quando os campos abaixo estiverem vazios.")]
    public bool usarModelosBaixados = true;

    [Header("Jacaré")]
    [Tooltip("Arraste aqui o modelo (FBX ou Prefab) do jacaré.")]
    public GameObject modeloJacare;
    [Tooltip("Comprimento do jacaré em metros (o modelo é redimensionado sozinho).")]
    public float comprimentoJacare = 3.2f;
    [Tooltip("Marque se o jacaré ficar andando de costas.")]
    public bool inverterFrenteJacare;

    [Header("Presas (capivaras, veados, porcos...)")]
    public GameObject[] modelosPresas;
    public float comprimentoPresa = 1.2f;
    public bool inverterFrentePresas;
    public int quantidadePresas = 10;

    [Header("Peixes do lago (dá para comer)")]
    public int quantidadePeixes = 36;

    [Header("Vegetação e pedras")]
    [Tooltip("Prefabs de árvores (ex.: do pacote Free URP Riverside Plants & Trees).")]
    public GameObject[] arvores;
    public int quantidadeArvores = 160;
    [Tooltip("Plantas da margem: juncos, arbustos, samambaias...")]
    public GameObject[] plantasMargem;
    public int quantidadePlantas = 250;
    public GameObject[] pedras;

    [Header("Texturas do terreno (opcional, ex.: Poly Haven)")]
    public Texture2D gramaCor;
    public Texture2D gramaNormal;
    public Texture2D lamaCor;
    public Texture2D lamaNormal;
    public Texture2D rochaCor;
    public Texture2D rochaNormal;
    [Tooltip("Tamanho em metros de cada repetição da textura.")]
    public float tamanhoTextura = 6f;

    [Header("Capim do terreno (opcional)")]
    [Tooltip("Textura de capim com fundo transparente (PNG).")]
    public Texture2D texturaCapim;
}
