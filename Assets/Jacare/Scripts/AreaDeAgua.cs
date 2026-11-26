using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Marca um volume de água (lago, rio...). O jacaré consulta estas áreas
/// para saber se está nadando. O topo da caixa é a superfície da água.
/// </summary>
public class AreaDeAgua : MonoBehaviour
{
    [Tooltip("Tamanho do volume de água (X = largura, Y = profundidade, Z = comprimento).")]
    public Vector3 tamanho = new Vector3(80f, 10f, 80f);

    public static readonly List<AreaDeAgua> Todas = new List<AreaDeAgua>();

    /// <summary>Altura (Y) da superfície da água no mundo.</summary>
    public float AlturaSuperficie => transform.position.y + tamanho.y * 0.5f;

    void OnEnable() { Todas.Add(this); }
    void OnDisable() { Todas.Remove(this); }

    /// <summary>Retorna true se o ponto estiver dentro da área (em X/Z) e abaixo da superfície.</summary>
    public bool Contem(Vector3 ponto)
    {
        Vector3 c = transform.position;
        Vector3 m = tamanho * 0.5f;
        return ponto.x > c.x - m.x && ponto.x < c.x + m.x &&
               ponto.z > c.z - m.z && ponto.z < c.z + m.z &&
               ponto.y > c.y - m.y && ponto.y < c.y + m.y;
    }

    /// <summary>Procura a área de água que contém o ponto (ou null).</summary>
    public static AreaDeAgua Encontrar(Vector3 ponto)
    {
        for (int i = 0; i < Todas.Count; i++)
            if (Todas[i] != null && Todas[i].Contem(ponto)) return Todas[i];
        return null;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.2f, 0.5f, 1f, 0.25f);
        Gizmos.DrawCube(transform.position, tamanho);
    }
}
