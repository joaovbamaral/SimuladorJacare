using UnityEngine;

/// <summary>
/// Controle do jacaré: anda, corre, pula, nada, mergulha e morde presas.
/// Funciona com teclado/mouse e controle de Xbox (veja EntradaJogo.cs).
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class JacareJogador : MonoBehaviour
{
    public enum Estado { EmTerra, Nadando, Mergulhando }

    [Header("Referências")]
    public CameraTerceiraPessoa cameraJogo;
    [Tooltip("Segmentos da cauda do modelo provisório (balançam sozinhos).")]
    public Transform[] segmentosCauda;
    [Tooltip("Mandíbula do modelo provisório (abre ao morder).")]
    public Transform mandibula;
    [Tooltip("Modelo visual (inclina um pouco ao nadar/andar).")]
    public Transform modelo;

    [Header("Terra")]
    public float velocidadeAndar = 2.5f;
    public float velocidadeCorrer = 7f;
    public float forcaPulo = 4f;
    public float gravidade = -20f;
    public float velocidadeGiro = 5f;

    [Header("Água")]
    public float velocidadeNadar = 4f;
    public float velocidadeNadarRapido = 9f;
    public float velocidadeMergulho = 3f;
    [Tooltip("Quanto o corpo fica abaixo da superfície ao boiar (só os olhos de fora).")]
    public float profundidadeBoiar = 0.55f;

    [Header("Dança (Ctrl+P)")]
    public AudioClip musicaDanca;
    [Tooltip("Velocidade da animação para acompanhar a batida da música (~132 BPM).")]
    public float velocidadeDanca = 1.28f;
    [Range(0, 1)] public float volumeDanca = 0.8f;

    [Header("Sobrevivência")]
    public float folegoMaximo = 40f;
    public float folego;
    [Range(0, 100)] public float saciedade = 70f;
    public float fomePorSegundo = 0.4f;
    public float alcanceMordida = 1.8f;
    public float comprimentoCorpo = 3.2f;
    public int presasCacadas;

    public Estado EstadoAtual { get; private set; }
    public bool Dancando { get; private set; }

    CharacterController controle;
    AnimadorSimples animador;
    AudioSource som;
    float velocidadeVertical, velocidadeAtual, tempoMordida, mensagemTempo;
    string mensagem;
    Vector3 pontoInicial;

    void Awake()
    {
        controle = GetComponent<CharacterController>();
        animador = GetComponent<AnimadorSimples>();
        som = GetComponent<AudioSource>();
        if (som == null) som = gameObject.AddComponent<AudioSource>();
        som.playOnAwake = false;
        som.loop = true;
        som.spatialBlend = 0f;
        folego = folegoMaximo;
        pontoInicial = transform.position;
        if (cameraJogo == null) cameraJogo = FindAnyObjectByType<CameraTerceiraPessoa>();
    }

    void Update()
    {
        float dt = Time.deltaTime;
        bool mouseTravado = cameraJogo == null || cameraJogo.MouseTravado;

        Vector2 entrada = EntradaJogo.Mover();
        bool correr = EntradaJogo.Correr();
        bool subir = EntradaJogo.SubirSegurado();
        bool pularAgora = EntradaJogo.PularAgora();
        bool mergulhar = EntradaJogo.Mergulhar();
        bool morder = EntradaJogo.MorderAgora(mouseTravado);
        bool dancar = EntradaJogo.DancarAgora();

        Vector3 frente = cameraJogo != null ? cameraJogo.FrenteHorizontal : Vector3.forward;
        Vector3 direita = cameraJogo != null ? cameraJogo.DireitaHorizontal : Vector3.right;
        Vector3 direcao = frente * entrada.y + direita * entrada.x;

        // ---------- Água ----------
        AreaDeAgua agua = AreaDeAgua.Encontrar(transform.position);
        bool naAgua = agua != null && transform.position.y < agua.AlturaSuperficie - 0.4f;

        float fatorFome = saciedade <= 0f ? 0.7f : 1f;
        float alvoVel;
        if (naAgua)
        {
            float superficie = agua.AlturaSuperficie;
            float alturaBoiar = superficie - profundidadeBoiar;
            bool submerso = transform.position.y + controle.height < superficie - 0.1f;

            alvoVel = (correr ? velocidadeNadarRapido : velocidadeNadar) * fatorFome;

            if (mergulhar && folego > 0f) velocidadeVertical = -velocidadeMergulho;
            else if (subir && transform.position.y < alturaBoiar) velocidadeVertical = velocidadeMergulho;
            else velocidadeVertical = Mathf.Clamp((alturaBoiar - transform.position.y) * 2f, -2f, 2f);

            if (submerso) folego = Mathf.Max(0f, folego - dt);
            else folego = Mathf.Min(folegoMaximo, folego + dt * 6f);
            EstadoAtual = submerso ? Estado.Mergulhando : Estado.Nadando;
        }
        else
        {
            alvoVel = (correr ? velocidadeCorrer : velocidadeAndar) * fatorFome;
            if (controle.isGrounded && velocidadeVertical < 0f) velocidadeVertical = -2f;
            if (controle.isGrounded && pularAgora) velocidadeVertical = forcaPulo;
            velocidadeVertical += gravidade * dt;
            folego = Mathf.Min(folegoMaximo, folego + dt * 6f);
            EstadoAtual = Estado.EmTerra;
        }

        // ---------- Dança ----------
        // Para quando andar, correr, pular, morder, entrar na água ou apertar de novo.
        if (Dancando && (dancar || naAgua || entrada.sqrMagnitude > 0.01f || correr || pularAgora || morder))
        {
            PararDanca();
            dancar = false;
        }
        else if (dancar && !Dancando && !naAgua && controle.isGrounded) ComecarDanca();

        // ---------- Movimento ----------
        float velDesejada = direcao.sqrMagnitude > 0.01f ? alvoVel * direcao.magnitude : 0f;
        velocidadeAtual = Mathf.MoveTowards(velocidadeAtual, velDesejada, 10f * dt);
        if (direcao.sqrMagnitude > 0.01f)
        {
            Quaternion alvoRot = Quaternion.LookRotation(direcao.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, alvoRot, velocidadeGiro * dt);
        }
        controle.Move((transform.forward * velocidadeAtual + Vector3.up * velocidadeVertical) * dt);

        // ---------- Mordida ----------
        tempoMordida -= dt;
        if (morder && tempoMordida <= 0f) Morder();

        // ---------- Fome ----------
        saciedade = Mathf.Max(0f, saciedade - fomePorSegundo * dt);
        mensagemTempo -= dt;

        Animar(naAgua, dt);
        if (transform.position.y < -20f) Renascer();
    }

    void ComecarDanca()
    {
        Dancando = true;
        velocidadeAtual = 0f;
        if (animador != null) animador.TocarDoInicio("Dancar");
        if (musicaDanca != null)
        {
            som.clip = musicaDanca;
            som.volume = volumeDanca;
            som.time = 0f;
            som.Play();
        }
        if (animador == null || !animador.TemEstado("Dancar")) Avisar("Dançando! (rode Jacaré > Montar Cena de Teste de novo para ver a dança)");
    }

    void PararDanca()
    {
        Dancando = false;
        if (som != null) som.Stop();
    }

    void Morder()
    {
        tempoMordida = 0.7f;
        if (animador != null) animador.TocarDoInicio("Morder");

        Vector3 boca = transform.position + transform.forward * (comprimentoCorpo * 0.45f) + Vector3.up * 0.3f;
        Alimento melhor = null;
        float melhorDist = 999f;
        foreach (var bicho in Alimento.Todos)
        {
            if (bicho == null || !bicho.Viva) continue;
            Vector3 d = bicho.transform.position - boca;
            bool peixe = bicho is Peixe;
            float dist = peixe ? d.magnitude : new Vector2(d.x, d.z).magnitude;
            float altura = peixe ? 0f : Mathf.Abs(d.y);
            if (dist < alcanceMordida + bicho.raio && altura < 2f && dist < melhorDist) { melhor = bicho; melhorDist = dist; }
        }
        if (melhor != null)
        {
            melhor.SerMordida();
            presasCacadas++;
            saciedade = Mathf.Min(100f, saciedade + melhor.valorComida);
            Avisar("Você pegou " + melhor.nomeBicho + "! (" + presasCacadas + ")");
        }
    }

    void Avisar(string texto) { mensagem = texto; mensagemTempo = 2.5f; }

    void Animar(bool naAgua, float dt)
    {
        // Animações do modelo importado
        if (animador != null && animador.Ativo && tempoMordida <= 0f)
        {
            if (Dancando)
                animador.Tocar(animador.TemEstado("Dancar") ? "Dancar" : "Parado", velocidadeDanca);
            else if (naAgua)
                animador.Tocar(animador.TemEstado("Nadar") ? "Nadar" : "Andar",
                               velocidadeAtual > 0.2f ? Mathf.Clamp(velocidadeAtual / velocidadeNadar, 0.6f, 1.8f) : 0.4f);
            else if (velocidadeAtual < 0.15f) animador.Tocar("Parado");
            else if (velocidadeAtual > velocidadeAndar + 1.5f && animador.TemEstado("Correr"))
                animador.Tocar("Correr", Mathf.Clamp(velocidadeAtual / velocidadeCorrer, 0.7f, 1.5f));
            else animador.Tocar("Andar", Mathf.Clamp(velocidadeAtual / velocidadeAndar, 0.6f, 2.5f));
        }

        // Movimento procedural (modelo provisório ou modelo sem animação)
        float intensidade = Mathf.Clamp01(velocidadeAtual / velocidadeCorrer);
        float freq = naAgua ? 5f : 8f;
        if (segmentosCauda != null)
        {
            for (int i = 0; i < segmentosCauda.Length; i++)
            {
                if (segmentosCauda[i] == null) continue;
                float ang = Mathf.Sin(Time.time * freq - i * 0.8f) * Mathf.Lerp(4f, naAgua ? 22f : 14f, intensidade);
                segmentosCauda[i].localRotation = Quaternion.Euler(0f, ang, 0f);
            }
        }
        if (mandibula != null)
        {
            float abrir = tempoMordida > 0.35f ? 35f : 0f;
            Quaternion alvo = Quaternion.Euler(abrir, 0f, 0f);
            mandibula.localRotation = Quaternion.Slerp(mandibula.localRotation, alvo, 25f * dt);
        }
        if (modelo != null && (animador == null || !animador.Ativo))
        {
            float balanco = Mathf.Sin(Time.time * freq) * 3f * intensidade;
            modelo.localRotation = Quaternion.Slerp(modelo.localRotation, Quaternion.Euler(0f, balanco, 0f), 10f * dt);
        }
    }

    public void Renascer()
    {
        controle.enabled = false;
        transform.position = pontoInicial;
        controle.enabled = true;
        velocidadeVertical = 0f;
        velocidadeAtual = 0f;
        folego = folegoMaximo;
    }

    // ---------------- HUD ----------------
    static Texture2D fundo;

    void OnGUI()
    {
        if (fundo == null)
        {
            fundo = new Texture2D(1, 1);
            fundo.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.45f));
            fundo.Apply();
        }
        var estilo = new GUIStyle(GUI.skin.label) { fontSize = 15, richText = true };
        estilo.normal.textColor = Color.white;

        GUI.DrawTexture(new Rect(14, 14, 260, 92), fundo);
        string nomeEstado = EstadoAtual == Estado.EmTerra ? "Em terra"
                          : EstadoAtual == Estado.Nadando ? "Nadando" : "Mergulhando";
        GUI.Label(new Rect(24, 18, 250, 22), "<b>" + nomeEstado + "</b>   Presas: " + presasCacadas, estilo);
        Barra(new Rect(24, 46, 240, 14), "Fôlego", folego / folegoMaximo, new Color(0.35f, 0.75f, 1f), estilo);
        Barra(new Rect(24, 78, 240, 14), "Fome", saciedade / 100f, new Color(0.95f, 0.65f, 0.2f), estilo);

        var pequeno = new GUIStyle(estilo) { fontSize = 12 };
        string dica = EntradaJogo.UsandoControle
            ? "Analógico: andar/câmera · LT correr · A subir · B mergulhar · X/RT morder · View dançar"
            : "WASD andar · Shift correr · Espaço subir · C mergulhar · Clique/E morder · Ctrl+P dançar · Esc solta mouse";
        GUI.Label(new Rect(16, Screen.height - 26, Screen.width, 22), dica, pequeno);

        if (mensagemTempo > 0f && !string.IsNullOrEmpty(mensagem))
        {
            var grande = new GUIStyle(estilo) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
            GUI.Label(new Rect(0, Screen.height * 0.25f, Screen.width, 40), "<b>" + mensagem + "</b>", grande);
        }
        if (saciedade <= 0f)
        {
            var aviso = new GUIStyle(estilo) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
            GUI.Label(new Rect(0, 20, Screen.width, 30), "<color=#ff7766><b>Você está faminto! Cace uma presa.</b></color>", aviso);
        }
    }

    static void Barra(Rect r, string nome, float valor, Color cor, GUIStyle estilo)
    {
        var pequeno = new GUIStyle(estilo) { fontSize = 11 };
        GUI.Label(new Rect(r.x, r.y - 15, r.width, 16), nome, pequeno);
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = valor > 0.25f ? cor : new Color(1f, 0.3f, 0.25f);
        GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(valor), r.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}
