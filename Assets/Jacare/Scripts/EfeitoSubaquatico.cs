using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Quando a câmera entra na água: neblina verde-escura e cor submersa.
/// Também atualiza a luz ambiente do céu ao iniciar.
/// </summary>
[DefaultExecutionOrder(100)]
public class EfeitoSubaquatico : MonoBehaviour
{
    public Volume volumeSubaquatico;
    public Color corNeblinaAgua = new Color(0.07f, 0.17f, 0.14f);
    public float densidadeAgua = 0.18f;

    bool fogOriginal;
    FogMode modoOriginal;
    Color corOriginal;
    float densidadeOriginal, inicioOriginal, fimOriginal;
    bool embaixo;

    void Start()
    {
        DynamicGI.UpdateEnvironment();
        fogOriginal = RenderSettings.fog;
        modoOriginal = RenderSettings.fogMode;
        corOriginal = RenderSettings.fogColor;
        densidadeOriginal = RenderSettings.fogDensity;
        inicioOriginal = RenderSettings.fogStartDistance;
        fimOriginal = RenderSettings.fogEndDistance;
        if (volumeSubaquatico != null) volumeSubaquatico.weight = 0f;
    }

    void LateUpdate()
    {
        var area = AreaDeAgua.Encontrar(transform.position);
        bool agora = area != null && transform.position.y < area.AlturaSuperficie - 0.05f;
        if (agora == embaixo) return;
        embaixo = agora;

        if (embaixo)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = corNeblinaAgua;
            RenderSettings.fogDensity = densidadeAgua;
        }
        else
        {
            RenderSettings.fog = fogOriginal;
            RenderSettings.fogMode = modoOriginal;
            RenderSettings.fogColor = corOriginal;
            RenderSettings.fogDensity = densidadeOriginal;
            RenderSettings.fogStartDistance = inicioOriginal;
            RenderSettings.fogEndDistance = fimOriginal;
        }
        if (volumeSubaquatico != null) volumeSubaquatico.weight = embaixo ? 1f : 0f;
    }
}
