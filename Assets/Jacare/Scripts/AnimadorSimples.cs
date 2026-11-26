using UnityEngine;

/// <summary>
/// Toca animações por nome de estado ("Parado", "Andar", "Correr", "Nadar", "Morder", "Morrer").
/// O Animator Controller é criado sozinho pelo menu Jacaré a partir das animações do modelo.
/// Se o modelo não tiver animações, este componente simplesmente não faz nada.
/// </summary>
public class AnimadorSimples : MonoBehaviour
{
    Animator anim;
    string atual;

    void Awake()
    {
        anim = GetComponentInChildren<Animator>();
        if (anim != null) anim.applyRootMotion = false;
    }

    public bool Ativo => anim != null && anim.runtimeAnimatorController != null && anim.isActiveAndEnabled;

    public bool TemEstado(string estado) =>
        Ativo && anim.HasState(0, Animator.StringToHash(estado));

    public void Tocar(string estado, float velocidade = 1f)
    {
        if (!TemEstado(estado)) return;
        anim.speed = velocidade;
        if (atual == estado)
        {
            // Se a animação não estiver em loop, recomeça quando acabar.
            var info = anim.GetCurrentAnimatorStateInfo(0);
            if (!anim.IsInTransition(0) && !info.loop && info.normalizedTime >= 1f)
                anim.Play(estado, 0, 0f);
            return;
        }
        atual = estado;
        anim.CrossFadeInFixedTime(estado, 0.2f);
    }

    public void TocarDoInicio(string estado)
    {
        if (!TemEstado(estado)) return;
        anim.speed = 1f;
        atual = estado;
        anim.CrossFadeInFixedTime(estado, 0.08f, 0, 0f);
    }
}
