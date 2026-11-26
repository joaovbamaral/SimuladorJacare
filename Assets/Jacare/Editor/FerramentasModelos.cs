using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Ajuda a usar modelos baixados: ajusta tamanho/direção, cria o Animator
/// sozinho a partir das animações e conserta materiais rosa.
/// </summary>
public static class FerramentasModelos
{
    // Palavras-chave (em inglês e português) para achar cada animação pelo nome do clip.
    static readonly (string estado, string[] chaves)[] Mapa =
    {
        ("Parado", new[] { "idle", "stand", "breath", "rest", "parado" }),
        ("Andar",  new[] { "walk", "crawl", "andar", "anda" }),
        ("Correr", new[] { "run", "gallop", "sprint", "trot", "correr" }),
        ("Nadar",  new[] { "swim", "nadar", "nada" }),
        ("Morder", new[] { "attack", "bite", "atk", "morder", "ataque" }),
        ("Morrer", new[] { "death", "die", "dead", "morrer", "morte" }),
        ("Dancar", new[] { "dance", "danc" }),
    };

    /// <summary>Coloca o modelo dentro de "pai", no tamanho certo, olhando para frente (+Z) e com o pé no chão.</summary>
    public static GameObject ColocarModelo(GameObject prefab, Transform pai, float comprimento, bool inverter, int camada)
    {
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        if (inst == null) inst = Object.Instantiate(prefab);
        inst.name = "Modelo (" + prefab.name + ")";
        inst.transform.SetParent(pai, false);
        inst.transform.localPosition = Vector3.zero;
        inst.transform.localRotation = Quaternion.identity;

        foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        foreach (var rb in inst.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(rb);

        Bounds b = Limites(inst);
        bool deitadoEmX = b.size.x > b.size.z * 1.15f;
        float giro = (deitadoEmX ? -90f : 0f) + (inverter ? 180f : 0f);
        inst.transform.localRotation = Quaternion.Euler(0f, giro, 0f);

        b = Limites(inst);
        float tamanhoAtual = Mathf.Max(b.size.x, b.size.z);
        if (tamanhoAtual > 0.0001f) inst.transform.localScale *= comprimento / tamanhoAtual;

        b = Limites(inst);
        Vector3 deslocar = pai.position - new Vector3(b.center.x, b.min.y, b.center.z);
        inst.transform.position += deslocar;

        if (camada >= 0) DefinirCamada(inst, camada);

        // Animações
        var animator = inst.GetComponentInChildren<Animator>();
        var controlador = CriarControlador(prefab);
        if (controlador != null)
        {
            if (animator == null) animator = inst.AddComponent<Animator>();
            animator.runtimeAnimatorController = controlador;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        }
        return inst;
    }

    public static Bounds Limites(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
        Bounds b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    public static void DefinirCamada(GameObject go, int camada)
    {
        foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = camada;
    }

    /// <summary>Cria um Animator Controller com estados Parado/Andar/Correr/Nadar/Morder/Morrer.</summary>
    public static RuntimeAnimatorController CriarControlador(GameObject modelo)
    {
        string caminhoModelo = AssetDatabase.GetAssetPath(modelo);
        if (string.IsNullOrEmpty(caminhoModelo)) return null;

        var clips = AssetDatabase.LoadAllAssetsAtPath(caminhoModelo)
            .OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview__") && !c.legacy)
            .ToList();

        // Prefab que já vem com Animator pronto? Usa o dele.
        if (clips.Count == 0)
        {
            var a = modelo.GetComponentInChildren<Animator>();
            if (a != null && a.runtimeAnimatorController != null) return a.runtimeAnimatorController;
            // Procura FBX de animação na mesma pasta (ex.: "Crocodile@Walk.fbx")
            string pasta = System.IO.Path.GetDirectoryName(caminhoModelo).Replace('\\', '/');
            foreach (var guid in AssetDatabase.FindAssets("t:AnimationClip", new[] { pasta }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                clips.AddRange(AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>()
                    .Where(c => !c.name.StartsWith("__preview__") && !c.legacy));
            }
            clips = clips.Distinct().ToList();
            if (clips.Count == 0) return null;
        }

        var achados = new Dictionary<string, AnimationClip>();
        foreach (var (estado, chaves) in Mapa)
        {
            var clip = clips.FirstOrDefault(c => chaves.Any(k => c.name.ToLowerInvariant().Contains(k)));
            if (clip != null) achados[estado] = clip;
        }
        AnimationClip qualquer = clips[0];
        if (!achados.ContainsKey("Parado")) achados["Parado"] = achados.ContainsKey("Andar") ? achados["Andar"] : qualquer;
        if (!achados.ContainsKey("Andar")) achados["Andar"] = achados.ContainsKey("Correr") ? achados["Correr"] : achados["Parado"];

        string pastaGerados = "Assets/Jacare/Gerados";
        string caminho = pastaGerados + "/Animador_" + modelo.name + ".controller";
        AssetDatabase.DeleteAsset(caminho);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(caminho);
        var sm = ctrl.layers[0].stateMachine;
        foreach (var (estado, _) in Mapa)
        {
            if (!achados.TryGetValue(estado, out var clip)) continue;
            var st = sm.AddState(estado);
            st.motion = clip;
            if (estado == "Parado") sm.defaultState = st;
        }
        Debug.Log("[Jacaré] Animações encontradas em " + modelo.name + ": " +
                  string.Join(", ", achados.Select(kv => kv.Key + "=" + kv.Value.name)));
        return ctrl;
    }

    // ------------------------------------------------------------------
    [MenuItem("Jacaré/Consertar materiais rosa (converter para URP)")]
    public static void ConsertarMateriais()
    {
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null) { EditorUtility.DisplayDialog("Jacaré", "Shader URP Lit não encontrado.", "OK"); return; }
        int n = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Material"))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (!p.StartsWith("Assets/")) continue;
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null || m.shader == null) continue;
            string s = m.shader.name;
            bool antigo = s == "Standard" || s == "Standard (Specular setup)" || s.StartsWith("Legacy Shaders/") ||
                          s.StartsWith("Mobile/") || s.StartsWith("Nature/") || s.StartsWith("Autodesk") ||
                          s == "Hidden/InternalErrorShader";
            if (!antigo) continue;

            Texture tex = Ler(m, "_MainTex");
            Texture normal = Ler(m, "_BumpMap");
            Color cor = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
            bool recorte = s.Contains("Cutout") || s.Contains("Leaves") || s.Contains("Leaf") ||
                           (m.HasProperty("_Mode") && Mathf.Approximately(m.GetFloat("_Mode"), 1f));

            m.shader = lit;
            if (tex != null) m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", cor);
            if (normal != null) { m.SetTexture("_BumpMap", normal); m.EnableKeyword("_NORMALMAP"); }
            if (recorte)
            {
                m.SetFloat("_AlphaClip", 1f);
                m.SetFloat("_Cutoff", 0.5f);
                m.EnableKeyword("_ALPHATEST_ON");
                m.SetFloat("_Cull", 0f);
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            }
            EditorUtility.SetDirty(m);
            n++;
        }
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("Jacaré", n + " materiais convertidos para URP.\n\n" +
            "Se ainda sobrar algo rosa, use: Window > Rendering > Render Pipeline Converter.", "OK");
    }

    static Texture Ler(Material m, string prop) => m.HasProperty(prop) ? m.GetTexture(prop) : null;
}
