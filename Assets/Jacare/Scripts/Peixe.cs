using UnityEngine;

/// <summary>
/// Peixe que nada pelo lago, foge quando o jacaré chega perto
/// e pode ser comido. Depois de um tempo, outro aparece.
/// </summary>
public class Peixe : Alimento
{
    public float velocidadeNadar = 1.1f;
    public float velocidadeFugir = 4.5f;
    public float distanciaPerigo = 3.2f;
    [Tooltip("Se o jacaré estiver parado, o peixe só percebe bem de perto.")]
    public float distanciaPerigoParado = 1.6f;
    public float raioPasseio = 12f;
    public float tempoRenascer = 20f;
    [Tooltip("Profundidade mínima/máxima abaixo da superfície.")]
    public float profundidadeMin = 0.5f, profundidadeMax = 2.6f;

    enum Estado { Nadando, Fugindo, Morto }
    Estado estado = Estado.Nadando;
    Vector3 casa, alvo, ultimaPosJogador;
    float timer, vel, velJogador;
    JacareJogador jogador;
    AnimadorSimples anim;
    Terrain terreno;

    public override bool Viva => estado != Estado.Morto;

    void Start()
    {
        casa = transform.position;
        terreno = Terrain.activeTerrain;
        anim = GetComponent<AnimadorSimples>();
        jogador = FindAnyObjectByType<JacareJogador>();
        if (jogador != null) ultimaPosJogador = jogador.transform.position;
        NovoAlvo();
        vel = velocidadeNadar;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        if (estado == Estado.Morto)
        {
            timer -= dt;
            if (timer <= 0f) Renascer();
            return;
        }

        Vector3 pos = transform.position;
        float distJ = 999f;
        if (jogador != null)
        {
            Vector3 pj = jogador.transform.position;
            velJogador = Mathf.Lerp(velJogador, (pj - ultimaPosJogador).magnitude / dt, 4f * dt);
            ultimaPosJogador = pj;
            distJ = Vector3.Distance(pj, pos);
            float perigo = velJogador > 1.5f ? distanciaPerigo : distanciaPerigoParado;
            if (distJ < perigo && estado != Estado.Fugindo) { estado = Estado.Fugindo; timer = 2.5f; }
        }

        float velAlvo = velocidadeNadar;
        Vector3 dir;
        if (estado == Estado.Fugindo)
        {
            dir = pos - jogador.transform.position;
            dir.y *= 0.3f;
            velAlvo = velocidadeFugir;
            timer -= dt;
            if (timer <= 0f && distJ > distanciaPerigo * 2f) { estado = Estado.Nadando; NovoAlvo(); }
        }
        else
        {
            dir = alvo - pos;
            if (dir.magnitude < 1f) { NovoAlvo(); dir = alvo - pos; }
            // anda mais devagar de vez em quando, como peixe de verdade
            velAlvo *= 0.6f + 0.4f * Mathf.PerlinNoise(Time.time * 0.3f, casa.x);
        }

        // Desvia se o caminho à frente não for água funda
        if (dir.sqrMagnitude > 0.0001f)
        {
            dir.Normalize();
            if (!EhAgua(pos + dir * 1.5f))
            {
                Vector3 lado = Quaternion.Euler(0f, 100f, 0f) * new Vector3(dir.x, 0f, dir.z);
                dir = EhAgua(pos + lado * 1.5f) ? lado : -lado;
                if (estado == Estado.Nadando) NovoAlvo();
            }
            Quaternion alvoRot = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.Slerp(transform.rotation, alvoRot, (estado == Estado.Fugindo ? 7f : 2.2f) * dt);
        }

        vel = Mathf.MoveTowards(vel, velAlvo, 6f * dt);
        Vector3 nova = pos + transform.forward * vel * dt;
        nova.y = LimitarAltura(nova);
        if (EhAgua(nova)) transform.position = nova;
        else transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(casa - pos), 4f * dt);

        if (anim != null && anim.Ativo)
        {
            if (vel > velocidadeNadar * 1.8f && anim.TemEstado("Correr")) anim.Tocar("Correr");
            else anim.Tocar("Andar", Mathf.Clamp(vel / velocidadeNadar, 0.5f, 2f));
        }
    }

    float Fundo(Vector3 p) => terreno != null ? terreno.SampleHeight(p) + terreno.transform.position.y : -999f;

    float Superficie(Vector3 p)
    {
        var a = AreaDeAgua.Encontrar(new Vector3(p.x, Fundo(p) + 0.05f, p.z));
        return a != null ? a.AlturaSuperficie : -999f;
    }

    bool EhAgua(Vector3 p)
    {
        float s = Superficie(p);
        return s > -900f && Fundo(p) < s - 0.9f;
    }

    float LimitarAltura(Vector3 p)
    {
        float s = Superficie(p), f = Fundo(p);
        float topo = s - profundidadeMin, baixo = Mathf.Max(f + 0.35f, s - profundidadeMax);
        if (baixo > topo) baixo = topo;
        return Mathf.Clamp(p.y, baixo, topo);
    }

    void NovoAlvo()
    {
        for (int i = 0; i < 20; i++)
        {
            Vector2 c = Random.insideUnitCircle * raioPasseio;
            Vector3 p = casa + new Vector3(c.x, 0f, c.y);
            if (!EhAgua(p)) continue;
            float s = Superficie(p);
            p.y = s - Random.Range(profundidadeMin, profundidadeMax);
            p.y = LimitarAltura(p);
            alvo = p;
            return;
        }
        alvo = casa;
    }

    public override void SerMordida()
    {
        estado = Estado.Morto;
        timer = tempoRenascer;
        vel = 0f;
        foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = false;
    }

    void Renascer()
    {
        foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = true;
        transform.position = casa;
        transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        estado = Estado.Nadando;
        NovoAlvo();
    }
}
