using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Câmera em terceira pessoa que gira em volta do jacaré (mouse ou analógico direito).
/// Clique na tela do jogo para prender o mouse; ESC solta o mouse.
/// </summary>
public class CameraTerceiraPessoa : MonoBehaviour
{
    public Transform alvo;
    public Vector3 deslocamentoAlvo = new Vector3(0f, 1.0f, 0f);

    [Header("Sensibilidade")]
    public float sensibilidadeMouse = 0.12f;
    public float sensibilidadeControle = 160f;   // graus por segundo
    public bool inverterY = false;
    public float anguloMinimo = -20f;
    public float anguloMaximo = 70f;

    [Header("Distância")]
    public float distancia = 6.5f;
    public float distanciaMinima = 2.5f;
    public float distanciaMaxima = 15f;
    public float raioColisao = 0.3f;
    public float suavidade = 10f;

    float yaw;
    float pitch = 12f;
    Vector3 centroSuave;
    float distSuave;

    void Start()
    {
        if (alvo != null)
        {
            yaw = alvo.eulerAngles.y;
            centroSuave = alvo.position + deslocamentoAlvo;
        }
        distSuave = distancia;
        TravarMouse(true);
    }

    void TravarMouse(bool travar)
    {
        Cursor.lockState = travar ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !travar;
    }

    public bool MouseTravado => Cursor.lockState == CursorLockMode.Locked;

    void LateUpdate()
    {
        if (alvo == null) return;

        var mouse = Mouse.current;
        var teclado = Keyboard.current;
        if (teclado != null && teclado.escapeKey.wasPressedThisFrame) TravarMouse(false);
        if (mouse != null && mouse.leftButton.wasPressedThisFrame && !MouseTravado) TravarMouse(true);

        Vector2 olhar = EntradaJogo.OlharGraus(sensibilidadeMouse, sensibilidadeControle, MouseTravado);
        yaw += olhar.x;
        pitch += (inverterY ? 1f : -1f) * olhar.y;
        pitch = Mathf.Clamp(pitch, anguloMinimo, anguloMaximo);

        float z = EntradaJogo.Zoom();
        if (Mathf.Abs(z) > 0.001f)
            distancia = Mathf.Clamp(distancia - z * 0.8f, distanciaMinima, distanciaMaxima);

        float k = 1f - Mathf.Exp(-suavidade * Time.deltaTime);
        centroSuave = Vector3.Lerp(centroSuave, alvo.position + deslocamentoAlvo, k);

        Quaternion rotacao = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 direcao = rotacao * Vector3.back;

        float dist = distancia;
        if (Physics.SphereCast(centroSuave, raioColisao, direcao, out RaycastHit hit, distancia,
                               Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            dist = Mathf.Max(0.6f, hit.distance);
        distSuave = dist < distSuave ? dist : Mathf.Lerp(distSuave, dist, k);

        transform.position = centroSuave + direcao * distSuave;
        transform.rotation = rotacao;
    }

    public Vector3 FrenteHorizontal => Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
    public Vector3 DireitaHorizontal => Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
}
