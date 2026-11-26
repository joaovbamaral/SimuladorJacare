using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Lê teclado + mouse E controle de Xbox (ou qualquer gamepad) ao mesmo tempo.
///
///  Ação            Teclado/Mouse          Controle Xbox
///  Mover           WASD / setas           Analógico esquerdo
///  Câmera          Mouse                  Analógico direito
///  Correr          Shift                  LT ou clicar o analógico esquerdo
///  Pular / subir   Espaço                 A
///  Mergulhar       C ou Ctrl              B
///  Morder          Botão esquerdo / E     RT ou X
///  Zoom            Roda do mouse          LB / RB
///  Dançar          Ctrl+P (no Editor: P)  Botão View (duas janelinhas)
/// </summary>
public static class EntradaJogo
{
    public static Vector2 Mover()
    {
        Vector2 v = Vector2.zero;
        var k = Keyboard.current;
        if (k != null)
        {
            if (k.wKey.isPressed || k.upArrowKey.isPressed) v.y += 1;
            if (k.sKey.isPressed || k.downArrowKey.isPressed) v.y -= 1;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) v.x += 1;
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) v.x -= 1;
        }
        var g = Gamepad.current;
        if (g != null)
        {
            Vector2 s = g.leftStick.ReadValue();
            if (s.magnitude > 0.15f) v += s;
        }
        return Vector2.ClampMagnitude(v, 1f);
    }

    /// <summary>Quanto girar a câmera neste frame (graus).</summary>
    public static Vector2 OlharGraus(float sensMouse, float sensControle, bool mouseTravado)
    {
        Vector2 v = Vector2.zero;
        var m = Mouse.current;
        if (m != null && mouseTravado) v += m.delta.ReadValue() * sensMouse;
        var g = Gamepad.current;
        if (g != null)
        {
            Vector2 s = g.rightStick.ReadValue();
            if (s.magnitude > 0.12f) v += s * sensControle * Time.deltaTime;
        }
        return v;
    }

    public static float Zoom()
    {
        float z = 0f;
        var m = Mouse.current;
        if (m != null) z += Mathf.Sign(m.scroll.ReadValue().y) * (Mathf.Abs(m.scroll.ReadValue().y) > 0.01f ? 1f : 0f);
        var g = Gamepad.current;
        if (g != null)
        {
            if (g.rightShoulder.isPressed) z += 4f * Time.deltaTime;
            if (g.leftShoulder.isPressed) z -= 4f * Time.deltaTime;
        }
        return z;
    }

    public static bool Correr()
    {
        var k = Keyboard.current; var g = Gamepad.current;
        return (k != null && k.leftShiftKey.isPressed) ||
               (g != null && (g.leftTrigger.ReadValue() > 0.4f || g.leftStickButton.isPressed));
    }

    public static bool SubirSegurado()
    {
        var k = Keyboard.current; var g = Gamepad.current;
        return (k != null && k.spaceKey.isPressed) || (g != null && g.buttonSouth.isPressed);
    }

    public static bool PularAgora()
    {
        var k = Keyboard.current; var g = Gamepad.current;
        return (k != null && k.spaceKey.wasPressedThisFrame) || (g != null && g.buttonSouth.wasPressedThisFrame);
    }

    public static bool Mergulhar()
    {
        var k = Keyboard.current; var g = Gamepad.current;
        return (k != null && (k.cKey.isPressed || k.leftCtrlKey.isPressed)) || (g != null && g.buttonEast.isPressed);
    }

    public static bool MorderAgora(bool mouseTravado)
    {
        var k = Keyboard.current; var g = Gamepad.current; var m = Mouse.current;
        return (k != null && k.eKey.wasPressedThisFrame) ||
               (m != null && mouseTravado && m.leftButton.wasPressedThisFrame) ||
               (g != null && (g.buttonWest.wasPressedThisFrame || g.rightTrigger.wasPressedThisFrame));
    }

    /// <summary>
    /// Começa/para a dança. Ctrl+P no jogo pronto (build).
    /// No Editor do Unity o Ctrl+P é o atalho de Play/Stop e fecha o jogo,
    /// então lá também vale apertar só P.
    /// </summary>
    public static bool DancarAgora()
    {
        var k = Keyboard.current; var g = Gamepad.current;
        if (k != null && k.pKey.wasPressedThisFrame)
        {
            if (k.ctrlKey.isPressed) return true;
#if UNITY_EDITOR
            return true;
#endif
        }
        return g != null && g.selectButton.wasPressedThisFrame;
    }

    public static bool UsandoControle => Gamepad.current != null;
}
