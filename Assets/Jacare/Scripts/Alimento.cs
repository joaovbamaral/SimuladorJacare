using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Qualquer bicho que o jacaré pode comer (presas em terra e peixes).
/// </summary>
public abstract class Alimento : MonoBehaviour
{
    [Tooltip("Tamanho do bicho para a mordida acertar.")]
    public float raio = 0.5f;
    [Tooltip("Quanto a fome melhora ao comer este bicho (0 a 100).")]
    public float valorComida = 35f;
    public string nomeBicho = "uma presa";

    public static readonly List<Alimento> Todos = new List<Alimento>();

    protected virtual void OnEnable() { Todos.Add(this); }
    protected virtual void OnDisable() { Todos.Remove(this); }

    public abstract bool Viva { get; }
    public abstract void SerMordida();
}
