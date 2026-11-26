using UnityEngine;

/// <summary>
/// Animal que passeia perto de casa, foge quando o jacaré chega perto
/// e pode ser mordido. Depois de um tempo, outro aparece.
/// </summary>
public class Presa : Alimento
{
    public float velocidadeAndar = 1.2f;
    public float velocidadeFugir = 6f;
    public float distanciaPerigo = 9f;
    [Tooltip("Dentro da água o jacaré é furtivo: a presa só percebe mais perto.")]
    public float distanciaPerigoAgua = 4f;
    public float raioPasseio = 14f;
    public float tempoRenascer = 25f;

    enum Estado { Parada, Andando, Fugindo, Morta }
    Estado estado = Estado.Parada;
    Vector3 casa, alvo;
    float timer, vel;
    JacareJogador jogador;
    AnimadorSimples anim;
    Terrain terreno;

    public override bool Viva => estado != Estado.Morta;

    void Start()
    {
        casa = transform.position;
        terreno = Terrain.activeTerrain;
        anim = GetComponent<AnimadorSimples>();
        jogador = FindAnyObjectByType<JacareJogador>();
        timer = Random.Range(0.5f, 4f);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (estado == Estado.Morta)
        {
            timer -= dt;
            if (timer <= 0f) Renascer();
            return;
        }

        Vector3 pos = transform.position;
        float distJ = 999f;
        if (jogador != null)
        {
            distJ = Vector3.Distance(jogador.transform.position, pos);
            float perigo = jogador.EstadoAtual == JacareJogador.Estado.EmTerra ? distanciaPerigo : distanciaPerigoAgua;
            if (distJ < perigo) { estado = Estado.Fugindo; timer = 3f; }
        }

        Vector3 dir = Vector3.zero;
        float velAlvo = 0f;
        switch (estado)
        {
            case Estado.Parada:
                timer -= dt;
                if (timer <= 0f) { NovoAlvo(); estado = Estado.Andando; }
                break;
            case Estado.Andando:
                dir = alvo - pos; dir.y = 0f;
                if (dir.magnitude < 0.6f) { estado = Estado.Parada; timer = Random.Range(2f, 7f); dir = Vector3.zero; }
                else velAlvo = velocidadeAndar;
                break;
            case Estado.Fugindo:
                dir = pos - jogador.transform.position; dir.y = 0f;
                velAlvo = velocidadeFugir;
                timer -= dt;
                if (timer <= 0f && distJ > distanciaPerigo * 1.6f) { estado = Estado.Parada; timer = 1.5f; }
                break;
        }

        vel = Mathf.MoveTowards(vel, velAlvo, 8f * dt);
        if (dir.sqrMagnitude > 0.001f)
        {
            dir.Normalize();
            if (EhAgua(pos + dir * 2.5f))
            {
                Vector3 lado = Quaternion.Euler(0f, 90f, 0f) * dir;
                dir = !EhAgua(pos + lado * 2.5f) ? lado : -lado;
                if (estado == Estado.Andando) NovoAlvo();
            }
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 6f * dt);
        }

        Vector3 nova = pos + transform.forward * vel * dt;
        if (!EhAgua(nova)) pos = nova;
        pos.y = Altura(pos);
        transform.position = pos;

        if (anim != null && anim.Ativo)
        {
            if (vel < 0.1f) anim.Tocar("Parado");
            else if (vel > velocidadeAndar + 1f && anim.TemEstado("Correr")) anim.Tocar("Correr");
            else anim.Tocar("Andar", Mathf.Max(0.6f, vel / velocidadeAndar));
        }
    }

    float Altura(Vector3 p) => terreno != null ? terreno.SampleHeight(p) + terreno.transform.position.y : p.y;

    bool EhAgua(Vector3 p)
    {
        if (Mathf.Abs(p.x) > 94f || Mathf.Abs(p.z) > 94f) return true;
        float h = Altura(p);
        var a = AreaDeAgua.Encontrar(new Vector3(p.x, h, p.z));
        return a != null && h < a.AlturaSuperficie - 0.1f;
    }

    void NovoAlvo()
    {
        for (int i = 0; i < 15; i++)
        {
            Vector2 c = Random.insideUnitCircle * raioPasseio;
            alvo = casa + new Vector3(c.x, 0f, c.y);
            if (!EhAgua(alvo)) return;
        }
        alvo = casa;
    }

    public override void SerMordida()
    {
        estado = Estado.Morta;
        timer = tempoRenascer;
        vel = 0f;
        if (anim != null && anim.TemEstado("Morrer")) { anim.TocarDoInicio("Morrer"); Invoke(nameof(Esconder), 3f); }
        else Esconder();
    }

    void Esconder() { Mostrar(false); }

    void Mostrar(bool visivel)
    {
        foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = visivel;
    }

    void Renascer()
    {
        CancelInvoke();
        Mostrar(true);
        for (int i = 0; i < 20; i++)
        {
            Vector2 c = Random.insideUnitCircle * raioPasseio;
            Vector3 p = casa + new Vector3(c.x, 0f, c.y);
            if (EhAgua(p)) continue;
            p.y = Altura(p);
            transform.position = p;
            break;
        }
        transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        estado = Estado.Parada;
        timer = 2f;
        vel = 0f;
    }
}
