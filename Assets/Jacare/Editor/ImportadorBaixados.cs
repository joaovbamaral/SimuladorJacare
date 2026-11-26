using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

// ---- Formato do arquivo Assets/Jacare/Baixados/manifesto.json ----
[Serializable] public class MaterialBaixado { public string nome; public string cor; public string normal; public string mask; public bool recorte; public bool duasFaces; }
[Serializable] public class ItemBaixado { public string arquivo; public string categoria; public string medida; public float min; public float max; public string colisor; public MaterialBaixado[] materiais; }
[Serializable] public class AnimalBaixado { public string arquivo; public string papel; public float comprimento; public bool inverter; public MaterialBaixado[] materiais; public string[] loops; }
[Serializable] public class CamadaBaixada { public string papel; public string nome; public string cor; public string normal; public string mask; public float tile; }
[Serializable] public class CeuBaixado { public string arquivo; public float[] solDir; public float[] neblina; public float exposicao; }
[Serializable] public class ManifestoBaixados { public ItemBaixado[] itens; public AnimalBaixado[] animais; public CamadaBaixada[] terreno; public CeuBaixado ceu; }

/// <summary>
/// Prepara os modelos e texturas grátis que vieram na pasta Assets/Jacare/Baixados:
/// cria materiais URP, liga texturas, marca normal maps e configura as animações.
/// </summary>
public static class ImportadorBaixados
{
    public const string Raiz = "Assets/Jacare/Baixados";

    public static ManifestoBaixados Carregar()
    {
        var ta = AssetDatabase.LoadAssetAtPath<TextAsset>(Raiz + "/manifesto.json");
        if (ta == null) return null;
        try { return JsonUtility.FromJson<ManifestoBaixados>(ta.text); }
        catch (Exception e) { Debug.LogError("[Jacaré] manifesto.json inválido: " + e.Message); return null; }
    }

    [MenuItem("Jacaré/Preparar modelos baixados", priority = 20)]
    public static void PrepararMenu()
    {
        var m = Preparar(true);
        EditorUtility.DisplayDialog("Jacaré", m == null ? "Pasta Assets/Jacare/Baixados não encontrada." : "Modelos baixados prontos!", "OK");
    }

    public static ManifestoBaixados Preparar(bool mostrarProgresso = false)
    {
        var m = Carregar();
        if (m == null) return null;
        if (!AssetDatabase.IsValidFolder(Raiz + "/Materiais")) AssetDatabase.CreateFolder(Raiz, "Materiais");

        int total = (m.itens?.Length ?? 0) + (m.animais?.Length ?? 0) + 2, n = 0;
        try
        {
            if (m.itens != null)
                foreach (var it in m.itens)
                {
                    if (mostrarProgresso) EditorUtility.DisplayProgressBar("Jacaré", "Preparando " + it.arquivo, n++ / (float)total);
                    ConfigurarModelo(Raiz + "/" + it.arquivo, it.materiais, null);
                }
            if (m.animais != null)
                foreach (var an in m.animais)
                {
                    if (mostrarProgresso) EditorUtility.DisplayProgressBar("Jacaré", "Preparando " + an.arquivo, n++ / (float)total);
                    ConfigurarModelo(Raiz + "/" + an.arquivo, an.materiais, an.loops ?? new string[0]);
                }
            if (m.terreno != null)
                foreach (var c in m.terreno)
                {
                    ConfigurarTextura(Raiz + "/" + c.cor, false, false, false, 2048);
                    ConfigurarTextura(Raiz + "/" + c.normal, true, true, false, 2048);
                    ConfigurarTextura(Raiz + "/" + c.mask, false, true, false, 2048);
                }
            if (m.ceu != null && !string.IsNullOrEmpty(m.ceu.arquivo))
            {
                var ti = AssetImporter.GetAtPath(Raiz + "/" + m.ceu.arquivo) as TextureImporter;
                if (ti != null && (ti.mipmapEnabled || ti.wrapModeV != TextureWrapMode.Clamp || ti.maxTextureSize != 4096))
                {
                    ti.textureShape = TextureImporterShape.Texture2D;
                    ti.mipmapEnabled = false;
                    ti.wrapModeU = TextureWrapMode.Repeat;
                    ti.wrapModeV = TextureWrapMode.Clamp;
                    ti.maxTextureSize = 4096;
                    ti.textureCompression = TextureImporterCompression.CompressedHQ;
                    ti.SaveAndReimport();
                }
            }
        }
        finally
        {
            if (mostrarProgresso) EditorUtility.ClearProgressBar();
        }
        AssetDatabase.SaveAssets();
        return m;
    }

    public static GameObject CarregarModelo(string arquivo) =>
        AssetDatabase.LoadAssetAtPath<GameObject>(Raiz + "/" + arquivo);

    public static T Carregar<T>(string relativo) where T : UnityEngine.Object =>
        string.IsNullOrEmpty(relativo) ? null : AssetDatabase.LoadAssetAtPath<T>(Raiz + "/" + relativo);

    // ------------------------------------------------------------------

    static void ConfigurarModelo(string caminho, MaterialBaixado[] mats, string[] loops)
    {
        var mi = AssetImporter.GetAtPath(caminho) as ModelImporter;
        if (mi == null) { Debug.LogWarning("[Jacaré] Modelo não encontrado: " + caminho); return; }

        bool animal = loops != null;
        if (mats != null)
            foreach (var mb in mats)
            {
                bool cutout = mb.recorte;
                ConfigurarTextura(Raiz + "/" + mb.cor, false, false, cutout, 2048);
                ConfigurarTextura(Raiz + "/" + mb.normal, true, true, false, 2048);
                ConfigurarTextura(Raiz + "/" + mb.mask, false, true, false, 2048);
                var mat = CriarMaterial(mb);
                mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), mb.nome), mat);
            }

        mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        mi.importCameras = false;
        mi.importLights = false;
        mi.importBlendShapes = false;
        if (animal)
        {
            mi.animationType = ModelImporterAnimationType.Generic;
            mi.importAnimation = true;
            var clips = mi.clipAnimations != null && mi.clipAnimations.Length > 0 ? mi.clipAnimations : mi.defaultClipAnimations;
            foreach (var c in clips)
            {
                string nome = c.name.ToLowerInvariant();
                c.loopTime = loops.Any(l => nome.EndsWith(l.ToLowerInvariant()));
                c.loopPose = c.loopTime;
            }
            mi.clipAnimations = clips;
        }
        else
        {
            mi.animationType = ModelImporterAnimationType.None;
            mi.importAnimation = false;
        }
        mi.SaveAndReimport();
    }

    static void ConfigurarTextura(string caminho, bool ehNormal, bool linear, bool alfa, int tamanho)
    {
        if (caminho.EndsWith("/")) return;
        var ti = AssetImporter.GetAtPath(caminho) as TextureImporter;
        if (ti == null) return;
        var tipo = ehNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        bool srgb = !linear;
        if (ti.textureType == tipo && ti.sRGBTexture == srgb && ti.alphaIsTransparency == alfa && ti.maxTextureSize == tamanho) return;
        ti.textureType = tipo;
        if (!ehNormal) ti.sRGBTexture = srgb;
        ti.alphaIsTransparency = alfa;
        ti.alphaSource = alfa ? TextureImporterAlphaSource.FromInput : ti.alphaSource;
        ti.mipMapsPreserveCoverage = alfa;
        if (alfa) ti.alphaTestReferenceValue = 0.4f;
        ti.maxTextureSize = tamanho;
        ti.anisoLevel = 4;
        ti.SaveAndReimport();
    }

    static Material CriarMaterial(MaterialBaixado mb)
    {
        string nomeArq = string.Concat(mb.nome.Select(ch => char.IsLetterOrDigit(ch) || ch == '_' || ch == '-' ? ch : '_'));
        string caminho = Raiz + "/Materiais/" + nomeArq + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(caminho);
        bool novo = mat == null;
        if (novo) mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));

        var cor = Carregar<Texture2D>(mb.cor);
        var normal = Carregar<Texture2D>(mb.normal);
        var mask = Carregar<Texture2D>(mb.mask);

        mat.SetColor("_BaseColor", string.IsNullOrEmpty(mb.cor) ? new Color(0.05f, 0.04f, 0.03f) : Color.white);
        if (cor != null) mat.SetTexture("_BaseMap", cor);
        if (normal != null) { mat.SetTexture("_BumpMap", normal); mat.SetFloat("_BumpScale", 1f); mat.EnableKeyword("_NORMALMAP"); }
        if (mask != null)
        {
            mat.SetTexture("_MetallicGlossMap", mask);
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.SetFloat("_Smoothness", 1f);
            mat.SetFloat("_SmoothnessTextureChannel", 0f);
            mat.SetTexture("_OcclusionMap", mask);
            mat.SetFloat("_OcclusionStrength", 1f);
            mat.EnableKeyword("_OCCLUSIONMAP");
        }
        else mat.SetFloat("_Smoothness", 0.3f);
        mat.SetFloat("_Metallic", 0f);

        if (mb.recorte)
        {
            mat.SetFloat("_AlphaClip", 1f);
            mat.SetFloat("_Cutoff", 0.4f);
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.SetOverrideTag("RenderType", "TransparentCutout");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
        }
        if (mb.duasFaces) mat.SetFloat("_Cull", 0f);
        mat.enableInstancing = true;

        if (novo) AssetDatabase.CreateAsset(mat, caminho);
        else EditorUtility.SetDirty(mat);
        return mat;
    }
}
