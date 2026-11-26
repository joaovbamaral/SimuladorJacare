using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Menu "Jacaré > Montar Cena de Teste": cria a cena inteira sozinho.
/// Os modelos/texturas que você baixar vão no arquivo ConfigVisualJacare
/// (menu "Jacaré > Abrir configuração de modelos").
/// </summary>
public static class MontarCenaJacare
{
    const string PastaBase = "Assets/Jacare";
    const string PastaGerados = "Assets/Jacare/Gerados";
    const string CaminhoConfig = "Assets/Jacare/ConfigVisualJacare.asset";
    const string CaminhoCena = "Assets/Scenes/JacareTeste.unity";

    const float TamanhoTerreno = 200f;
    const float AlturaMaxTerreno = 40f;
    const float AlturaAgua = 8.2f;
    const float RaioLago = 34f;
    const int CamadaJogador = 2; // "Ignore Raycast": a câmera não bate no próprio jacaré

    // =====================================================================
    [MenuItem("Jacaré/Abrir configuração de modelos", priority = 0)]
    public static void AbrirConfig()
    {
        var cfg = PegarConfig();
        Selection.activeObject = cfg;
        EditorGUIUtility.PingObject(cfg);
    }

    static ConfigVisualJacare PegarConfig()
    {
        CriarPasta("Assets", "Jacare");
        var cfg = AssetDatabase.LoadAssetAtPath<ConfigVisualJacare>(CaminhoConfig);
        if (cfg == null)
        {
            cfg = ScriptableObject.CreateInstance<ConfigVisualJacare>();
            AssetDatabase.CreateAsset(cfg, CaminhoConfig);
            AssetDatabase.SaveAssets();
        }
        return cfg;
    }

    [MenuItem("Jacaré/Montar Cena de Teste", priority = 1)]
    public static void Montar()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        CriarPasta("Assets", "Jacare");
        CriarPasta(PastaBase, "Gerados");
        CriarPasta("Assets", "Scenes");
        var cfg = PegarConfig();

        try
        {
            EditorUtility.DisplayProgressBar("Jacaré", "Preparando qualidade gráfica...", 0.05f);
            ConfigurarQualidade();
            EditorUtility.DisplayProgressBar("Jacaré", "Preparando modelos baixados (a primeira vez demora)...", 0.07f);
            ManifestoBaixados baixados = cfg.usarModelosBaixados ? ImportadorBaixados.Preparar() : null;

            var cena = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var rnd = new System.Random(7);

            EditorUtility.DisplayProgressBar("Jacaré", "Criando materiais...", 0.1f);
            Material matPele = CriarMaterial("Pele", new Color(0.16f, 0.20f, 0.10f), 0.55f);
            Material matBarriga = CriarMaterial("Barriga", new Color(0.52f, 0.48f, 0.32f), 0.4f);
            Material matOlho = CriarMaterial("Olho", new Color(0.9f, 0.7f, 0.1f), 0.9f);
            Material matDente = CriarMaterial("Dente", new Color(0.9f, 0.88f, 0.8f), 0.5f);
            Material matTronco = CriarMaterial("Tronco", new Color(0.28f, 0.19f, 0.12f), 0.1f);
            Material[] matFolhas =
            {
                CriarMaterial("Folha1", new Color(0.10f, 0.28f, 0.08f), 0.15f),
                CriarMaterial("Folha2", new Color(0.16f, 0.34f, 0.10f), 0.15f),
                CriarMaterial("Folha3", new Color(0.22f, 0.33f, 0.09f), 0.15f),
            };
            Material matPedra = CriarMaterial("Pedra", new Color(0.36f, 0.35f, 0.32f), 0.2f);
            Material matParede = CriarMaterial("Parede", new Color(0.86f, 0.80f, 0.68f), 0.1f);
            Material matTelhado = CriarMaterial("Telhado", new Color(0.55f, 0.22f, 0.14f), 0.2f);
            Material matCapivara = CriarMaterial("Capivara", new Color(0.45f, 0.32f, 0.20f), 0.1f);

            EditorUtility.DisplayProgressBar("Jacaré", "Esculpindo o terreno (lago e rio)...", 0.2f);
            Terrain terreno = CriarTerreno(cfg, baixados);

            EditorUtility.DisplayProgressBar("Jacaré", "Criando a água...", 0.55f);
            CriarAgua();

            EditorUtility.DisplayProgressBar("Jacaré", "Plantando árvores...", 0.6f);
            CriarVegetacao(cfg, baixados, terreno, rnd, matTronco, matFolhas, matPedra);

            EditorUtility.DisplayProgressBar("Jacaré", "Construindo a vila...", 0.7f);
            var vila = new GameObject("Vila (civilizacao)").transform;
            if (!CriarVilaBaixada(baixados, terreno, vila, rnd))
            {
                Vector3[] casas = { new Vector3(58, 0, 60), new Vector3(70, 0, 63), new Vector3(57, 0, 73), new Vector3(69, 0, 76) };
                foreach (var p in casas)
                    CriarCasa(vila, new Vector3(p.x, terreno.SampleHeight(p), p.z), (float)rnd.NextDouble() * 20f - 10f, matParede, matTelhado);
            }

            var bordas = new GameObject("Bordas do mapa").transform;
            float meio = TamanhoTerreno * 0.5f - 2f;
            CriarParede(bordas, new Vector3(0, 30, meio), new Vector3(TamanhoTerreno, 80, 2));
            CriarParede(bordas, new Vector3(0, 30, -meio), new Vector3(TamanhoTerreno, 80, 2));
            CriarParede(bordas, new Vector3(meio, 30, 0), new Vector3(2, 80, TamanhoTerreno));
            CriarParede(bordas, new Vector3(-meio, 30, 0), new Vector3(2, 80, TamanhoTerreno));

            EditorUtility.DisplayProgressBar("Jacaré", "Chocando o jacaré...", 0.8f);
            Vector3 inicio = AcharMargem(terreno, new Vector3(0, 0, -1), 3f);
            var jacare = CriarJacare(cfg, baixados, inicio, matPele, matBarriga, matOlho, matDente);

            EditorUtility.DisplayProgressBar("Jacaré", "Soltando as presas...", 0.85f);
            CriarPresas(cfg, baixados, terreno, rnd, matCapivara, matOlho);

            EditorUtility.DisplayProgressBar("Jacaré", "Soltando os peixes no lago...", 0.87f);
            CriarPeixes(cfg, baixados, terreno, rnd);

            EditorUtility.DisplayProgressBar("Jacaré", "Céu, luz e pós-processamento...", 0.9f);
            var cam = ConfigurarCamera(jacare, inicio);
            ConfigurarCeuELuz(baixados);
            var subaquatico = CriarPosProcessamento();
            var efeito = cam.gameObject.AddComponent<EfeitoSubaquatico>();
            efeito.volumeSubaquatico = subaquatico;

            var sonda = new GameObject("Reflexo (Reflection Probe)").AddComponent<ReflectionProbe>();
            sonda.transform.position = new Vector3(0, AlturaAgua + 4f, 0);
            sonda.size = new Vector3(TamanhoTerreno, 60f, TamanhoTerreno);
            sonda.mode = ReflectionProbeMode.Realtime;
            sonda.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            sonda.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            sonda.resolution = 256;

            EditorSceneManager.SaveScene(cena, CaminhoCena);
            AdicionarNaBuild(CaminhoCena);
            AssetDatabase.SaveAssets();
            DynamicGI.UpdateEnvironment();
            Selection.activeGameObject = jacare;
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        bool temModelo = cfg.modeloJacare != null || (cfg.usarModelosBaixados && ImportadorBaixados.Carregar() != null);
        EditorUtility.DisplayDialog("Jacaré",
            "Cena criada em " + CaminhoCena + "!\n\nAperte Play (▶) para jogar. Funciona com teclado/mouse ou controle de Xbox.\n\n" +
            (temModelo ? "Usando os modelos 3D baixados (veja Assets/Jacare/Baixados/CREDITOS.txt)." :
             "Ainda usando o jacaré provisório. Para usar um modelo 3D de verdade: Jacaré > Abrir configuração de modelos."),
            "Bora!");
    }

    // =====================================================================
    // Qualidade, câmera, céu, luz e pós-processamento
    // =====================================================================

    static void ConfigurarQualidade()
    {
        var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (urp == null) return;
        urp.shadowDistance = 140f;
        urp.supportsCameraDepthTexture = true;
        urp.supportsCameraOpaqueTexture = true;
        urp.supportsHDR = true;
        EditorUtility.SetDirty(urp);
    }

    static Camera ConfigurarCamera(GameObject jacare, Vector3 inicio)
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            cam = go.AddComponent<Camera>();
        }
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 800f;
        cam.fieldOfView = 55f;
        var dados = cam.GetUniversalAdditionalCameraData();
        dados.renderPostProcessing = true;
        dados.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        dados.antialiasingQuality = AntialiasingQuality.High;
        dados.requiresDepthTexture = true;
        dados.requiresColorTexture = true;

        var cs = cam.gameObject.AddComponent<CameraTerceiraPessoa>();
        cs.alvo = jacare.transform;
        cam.transform.position = inicio + jacare.transform.rotation * new Vector3(0, 2.5f, -6.5f);
        cam.transform.LookAt(inicio + Vector3.up);
        jacare.GetComponent<JacareJogador>().cameraJogo = cs;
        return cam;
    }

    static void ConfigurarCeuELuz(ManifestoBaixados baixados)
    {
        var luz = Object.FindAnyObjectByType<Light>();
        Texture2D hdri = baixados != null && baixados.ceu != null ? ImportadorBaixados.Carregar<Texture2D>(baixados.ceu.arquivo) : null;

        if (luz != null)
        {
            luz.name = "Sol";
            luz.transform.rotation = Quaternion.Euler(32f, -48f, 0f);
            luz.color = new Color(1f, 0.92f, 0.80f);
            luz.intensity = 1.6f;
            luz.shadows = LightShadows.Soft;
            luz.shadowStrength = 0.9f;
            RenderSettings.sun = luz;
        }

        Material ceu;
        if (hdri != null)
        {
            // Céu fotográfico (HDRI da Poly Haven); o sol fica na mesma direção do sol da foto
            ceu = new Material(Shader.Find("Skybox/Panoramic"));
            ceu.SetTexture("_MainTex", hdri);
            ceu.SetFloat("_Mapping", 1f);
            ceu.SetFloat("_ImageType", 0f);
            ceu.SetFloat("_Exposure", baixados.ceu.exposicao > 0f ? baixados.ceu.exposicao : 1f);
            ceu.SetFloat("_Rotation", 0f);
            var d = baixados.ceu.solDir;
            if (luz != null && d != null && d.Length == 3)
            {
                luz.transform.rotation = Quaternion.LookRotation(-new Vector3(d[0], d[1], d[2]).normalized);
                luz.color = new Color(1f, 0.95f, 0.88f);
                luz.intensity = 2.0f;
            }
        }
        else
        {
            ceu = new Material(Shader.Find("Skybox/Procedural"));
            ceu.SetFloat("_SunDisk", 2f);
            ceu.SetFloat("_SunSize", 0.035f);
            ceu.SetFloat("_SunSizeConvergence", 6f);
            ceu.SetFloat("_AtmosphereThickness", 1.15f);
            ceu.SetColor("_SkyTint", new Color(0.52f, 0.58f, 0.66f));
            ceu.SetColor("_GroundColor", new Color(0.33f, 0.36f, 0.30f));
            ceu.SetFloat("_Exposure", 1.25f);
        }
        SalvarAsset(ceu, PastaGerados + "/Ceu.mat");
        RenderSettings.skybox = ceu;

        RenderSettings.ambientMode = AmbientMode.Skybox;
        RenderSettings.ambientIntensity = 1.1f;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        RenderSettings.reflectionIntensity = 1f;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0.004f;
        var nb = baixados != null && baixados.ceu != null ? baixados.ceu.neblina : null;
        RenderSettings.fogColor = nb != null && nb.Length == 3 ? new Color(nb[0], nb[1], nb[2]) : new Color(0.66f, 0.72f, 0.74f);
    }

    static Volume CriarPosProcessamento()
    {
        // Volume principal (sempre ligado)
        var perfil = ScriptableObject.CreateInstance<VolumeProfile>();
        SalvarAsset(perfil, PastaGerados + "/PosProcessamento.asset");

        var tm = perfil.Add<Tonemapping>();
        tm.mode.Override(TonemappingMode.ACES);

        var bloom = perfil.Add<Bloom>();
        bloom.intensity.Override(0.45f);
        bloom.threshold.Override(1.0f);
        bloom.scatter.Override(0.7f);

        var cor = perfil.Add<ColorAdjustments>();
        cor.postExposure.Override(0.35f);
        cor.contrast.Override(14f);
        cor.saturation.Override(8f);

        var wb = perfil.Add<WhiteBalance>();
        wb.temperature.Override(8f);
        wb.tint.Override(3f);

        var smh = perfil.Add<ShadowsMidtonesHighlights>();
        smh.shadows.Override(new Vector4(0.95f, 1.0f, 1.05f, 0f));
        smh.highlights.Override(new Vector4(1.05f, 1.0f, 0.95f, 0f));

        var vin = perfil.Add<Vignette>();
        vin.intensity.Override(0.22f);
        vin.smoothness.Override(0.45f);

        foreach (var c in perfil.components) AssetDatabase.AddObjectToAsset(c, perfil);
        EditorUtility.SetDirty(perfil);

        var vgo = new GameObject("Pos-processamento (Global Volume)");
        var vol = vgo.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.sharedProfile = perfil;

        // Volume embaixo d'água (ligado pelo EfeitoSubaquatico)
        var perfilAgua = ScriptableObject.CreateInstance<VolumeProfile>();
        SalvarAsset(perfilAgua, PastaGerados + "/PosProcessamentoAgua.asset");
        var corA = perfilAgua.Add<ColorAdjustments>();
        corA.colorFilter.Override(new Color(0.55f, 0.85f, 0.75f));
        corA.saturation.Override(-25f);
        corA.contrast.Override(-10f);
        var vinA = perfilAgua.Add<Vignette>();
        vinA.intensity.Override(0.45f);
        vinA.color.Override(new Color(0f, 0.08f, 0.06f));
        var bloomA = perfilAgua.Add<Bloom>();
        bloomA.intensity.Override(1.2f);
        bloomA.threshold.Override(0.6f);
        foreach (var c in perfilAgua.components) AssetDatabase.AddObjectToAsset(c, perfilAgua);
        EditorUtility.SetDirty(perfilAgua);

        var vgo2 = new GameObject("Pos-processamento (embaixo d'agua)");
        var vol2 = vgo2.AddComponent<Volume>();
        vol2.isGlobal = true;
        vol2.priority = 10f;
        vol2.weight = 0f;
        vol2.sharedProfile = perfilAgua;
        return vol2;
    }

    // =====================================================================
    // Terreno
    // =====================================================================

    static float Suave(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));

    static float CentroRio(float x) => 14f * Mathf.Sin(x * 0.055f) + 6f * Mathf.Sin(x * 0.13f + 1.3f);

    static float AlturaEm(float x, float z)
    {
        // Terreno base: planície com ondulações
        float n1 = Mathf.PerlinNoise(x * 0.018f + 31f, z * 0.018f + 17f);
        float n2 = Mathf.PerlinNoise(x * 0.06f + 5f, z * 0.06f + 9f);
        float n3 = Mathf.PerlinNoise(x * 0.2f + 2f, z * 0.2f + 4f);
        float h = 10.4f + (n1 - 0.5f) * 5f + (n2 - 0.5f) * 1.6f + (n3 - 0.5f) * 0.35f;

        // Morros nas bordas
        float borda = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) / (TamanhoTerreno * 0.5f);
        h += Suave(0.72f, 1f, borda) * 20f * (0.6f + n1 * 0.8f);

        // Lago com margem irregular
        float ang = Mathf.Atan2(z, x);
        float raio = RaioLago * (0.78f + 0.5f * Mathf.PerlinNoise(Mathf.Cos(ang) * 1.4f + 3f, Mathf.Sin(ang) * 1.4f + 3f));
        float d = Mathf.Sqrt(x * x + z * z) / raio;
        float lago = 1f - Suave(0.45f, 1.08f, d);
        float fundoLago = 3.2f + n2 * 1.5f;
        h = Mathf.Lerp(h, fundoLago, lago);

        // Rio que sai do lago para oeste
        if (x < -10f)
        {
            float dr = Mathf.Abs(z - CentroRio(x));
            float largura = 5.5f + 2f * n1;
            float rio = (1f - Suave(largura * 0.35f, largura, dr)) * Suave(-12f, -24f, x);
            h = Mathf.Min(h, Mathf.Lerp(h, 5.8f + n3, rio));
        }

        // Ilha pequena no lago
        float di = Vector2.Distance(new Vector2(x, z), new Vector2(9f, 7f));
        h = Mathf.Max(h, Mathf.Lerp(0f, 9.4f + n3, 1f - Suave(2f, 7f, di)));

        // Área plana da vila
        float dv = Vector2.Distance(new Vector2(x, z), new Vector2(64f, 68f));
        h = Mathf.Lerp(h, 10.6f, 1f - Suave(22f, 31f, dv));
        return h;
    }

    static Terrain CriarTerreno(ConfigVisualJacare cfg, ManifestoBaixados baixados)
    {
        var dados = new TerrainData();
        dados.heightmapResolution = 513;
        dados.size = new Vector3(TamanhoTerreno, AlturaMaxTerreno, TamanhoTerreno);

        int res = dados.heightmapResolution;
        var alturas = new float[res, res];
        for (int iy = 0; iy < res; iy++)
            for (int ix = 0; ix < res; ix++)
            {
                float x = (ix / (float)(res - 1) - 0.5f) * TamanhoTerreno;
                float z = (iy / (float)(res - 1) - 0.5f) * TamanhoTerreno;
                alturas[iy, ix] = AlturaEm(x, z) / AlturaMaxTerreno;
            }
        dados.SetHeights(0, 0, alturas);

        // ---- Camadas de textura ----
        EditorUtility.DisplayProgressBar("Jacaré", "Gerando texturas do terreno...", 0.3f);
        float tile = Mathf.Max(1f, cfg.tamanhoTextura);
        bool texturasProprias = cfg.gramaCor != null || cfg.lamaCor != null || cfg.rochaCor != null;
        var camadasBaixadas = (!texturasProprias && baixados != null && baixados.terreno != null && baixados.terreno.Length >= 4)
            ? baixados.terreno : null;
        int nCamadas;
        if (camadasBaixadas != null)
        {
            // Texturas fotográficas da Poly Haven: grama, margem, lama, rocha
            var lista = new TerrainLayer[4];
            for (int i = 0; i < 4; i++)
            {
                var c = camadasBaixadas[i];
                lista[i] = new TerrainLayer
                {
                    diffuseTexture = ImportadorBaixados.Carregar<Texture2D>(c.cor),
                    normalMapTexture = ImportadorBaixados.Carregar<Texture2D>(c.normal),
                    maskMapTexture = ImportadorBaixados.Carregar<Texture2D>(c.mask),
                    normalScale = 1f,
                    tileSize = new Vector2(c.tile, c.tile),
                    smoothness = 1f,
                    metallic = 0f,
                };
                SalvarAsset(lista[i], PastaGerados + "/Camada_" + c.papel + ".terrainlayer");
            }
            dados.terrainLayers = lista;
            nCamadas = 4;
        }
        else
        {
            var grama = CriarCamada("Grama", cfg.gramaCor, cfg.gramaNormal, 0, tile, 0.1f);
            var lama = CriarCamada("Lama", cfg.lamaCor, cfg.lamaNormal, 1, tile * 0.8f, 0.45f);
            var rocha = CriarCamada("Rocha", cfg.rochaCor, cfg.rochaNormal, 2, tile * 1.5f, 0.15f);
            dados.terrainLayers = new[] { grama, lama, rocha };
            nCamadas = 3;
        }

        dados.alphamapResolution = 512;
        int ar = dados.alphamapResolution;
        var mapa = new float[ar, ar, nCamadas];
        for (int iy = 0; iy < ar; iy++)
            for (int ix = 0; ix < ar; ix++)
            {
                float u = ix / (float)(ar - 1), v = iy / (float)(ar - 1);
                float h = dados.GetInterpolatedHeight(u, v);
                float inclinacao = dados.GetSteepness(u, v);
                float manchas = Mathf.PerlinNoise(u * 25f + 3f, v * 25f + 8f);
                float manchas2 = Mathf.PerlinNoise(u * 9f + 41f, v * 9f + 17f);
                float wRocha = Suave(24f, 38f, inclinacao);
                float px = (u - 0.5f) * TamanhoTerreno, pz = (v - 0.5f) * TamanhoTerreno;
                float distRua = DistanciaCaminho(new Vector2(px, pz)) + (manchas - 0.5f) * 1.2f;
                float distVila = Vector2.Distance(new Vector2(px, pz), CentroVila);
                float wTerra = Mathf.Max(1f - Suave(1.4f, 3.0f, distRua), (1f - Suave(9f, 20f, distVila + manchas * 6f)) * 0.9f);
                if (nCamadas == 4)
                {
                    float wLama = 1f - Suave(AlturaAgua + 0.1f, AlturaAgua + 0.7f + manchas * 0.6f, h);
                    float wMargem = (1f - Suave(AlturaAgua + 1.2f, AlturaAgua + 2.8f + manchas * 1.5f, h)) * (1f - wLama);
                    wMargem = Mathf.Max(wMargem, Suave(0.62f, 0.78f, manchas2) * 0.85f * (1f - wLama));
                    wMargem = Mathf.Max(wMargem, wTerra * (1f - wLama));
                    float wGrama = Mathf.Max(0f, 1f - wLama - wMargem - wRocha);
                    float soma = wGrama + wMargem + wLama + wRocha + 0.0001f;
                    mapa[iy, ix, 0] = wGrama / soma;
                    mapa[iy, ix, 1] = wMargem / soma;
                    mapa[iy, ix, 2] = wLama / soma;
                    mapa[iy, ix, 3] = wRocha / soma;
                }
                else
                {
                    float wLama = 1f - Suave(AlturaAgua + 0.2f, AlturaAgua + 1.6f + manchas * 1.2f, h);
                    wLama = Mathf.Max(wLama, Suave(0.72f, 0.85f, manchas) * 0.7f);
                    wLama = Mathf.Max(wLama, wTerra);
                    float wGrama = Mathf.Max(0f, 1f - wLama - wRocha);
                    float soma = wGrama + wLama + wRocha + 0.0001f;
                    mapa[iy, ix, 0] = wGrama / soma;
                    mapa[iy, ix, 1] = wLama / soma;
                    mapa[iy, ix, 2] = wRocha / soma;
                }
            }
        dados.SetAlphamaps(0, 0, mapa);

        // ---- Capim e juncos (folhas 3D de verdade, com vento) ----
        EditorUtility.DisplayProgressBar("Jacaré", "Plantando capim e juncos...", 0.45f);
        bool grama3D = Shader.Find("Jacare/Grama") != null && cfg.texturaCapim == null;
        if (grama3D)
        {
            var tufoCapim = CriarTufo("Capim", 30, 0.2f, 0.5f, 0.021f, 0.22f, 0.35f, 0f,
                new Color(0.09f, 0.15f, 0.05f), new Color(0.44f, 0.55f, 0.19f), 0.35f);
            var tufoAlto = CriarTufo("CapimAlto", 20, 0.55f, 1.0f, 0.024f, 0.16f, 0.5f, 0.1f,
                new Color(0.10f, 0.15f, 0.05f), new Color(0.55f, 0.58f, 0.25f), 0.55f);
            var tufoJunco = CriarTufo("Junco", 11, 1.0f, 1.8f, 0.026f, 0.11f, 0.2f, 0.6f,
                new Color(0.07f, 0.13f, 0.05f), new Color(0.36f, 0.46f, 0.16f), 0.25f);
            dados.detailPrototypes = new[]
            {
                ProtoTufo(tufoCapim, 0.75f, 1.3f),
                ProtoTufo(tufoAlto, 0.8f, 1.25f),
                ProtoTufo(tufoJunco, 0.8f, 1.3f),
            };
        }
        else
        {
            Texture2D texCapim = cfg.texturaCapim != null ? cfg.texturaCapim : GerarTexturaCapim(false);
            Texture2D texJunco = GerarTexturaCapim(true);
            dados.detailPrototypes = new[]
            {
                new DetailPrototype
                {
                    prototypeTexture = texCapim, renderMode = DetailRenderMode.Grass, usePrototypeMesh = false,
                    healthyColor = new Color(0.66f, 0.72f, 0.40f), dryColor = new Color(0.78f, 0.68f, 0.42f),
                    minWidth = 0.7f, maxWidth = 1.3f, minHeight = 0.35f, maxHeight = 0.8f, noiseSpread = 0.4f,
                },
                new DetailPrototype
                {
                    prototypeTexture = texJunco, renderMode = DetailRenderMode.Grass, usePrototypeMesh = false,
                    healthyColor = new Color(0.58f, 0.66f, 0.38f), dryColor = new Color(0.66f, 0.58f, 0.36f),
                    minWidth = 0.8f, maxWidth = 1.4f, minHeight = 1.3f, maxHeight = 2.2f, noiseSpread = 0.5f,
                },
            };
        }
        int dres = 512;
        dados.SetDetailResolution(dres, 32);
        dados.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
        var capim = new int[dres, dres];
        var capimAlto = new int[dres, dres];
        var junco = new int[dres, dres];
        var r = new System.Random(3);
        for (int iy = 0; iy < dres; iy++)
            for (int ix = 0; ix < dres; ix++)
            {
                float u = ix / (float)(dres - 1), v = iy / (float)(dres - 1);
                float h = dados.GetInterpolatedHeight(u, v);
                float incl = dados.GetSteepness(u, v);
                float manchas = Mathf.PerlinNoise(u * 18f + 11f, v * 18f + 2f);
                float manchas2 = Mathf.PerlinNoise(u * 41f + 5f, v * 41f + 9f);
                float x = (u - 0.5f) * TamanhoTerreno, z = (v - 0.5f) * TamanhoTerreno;
                bool vila = Vector2.Distance(new Vector2(x, z), new Vector2(64f, 68f)) < 21f;
                bool caminhoVila = DistanciaCaminho(new Vector2(x, z)) < 1.6f;
                if (vila || caminhoVila) continue;
                if (grama3D)
                {
                    if (h > AlturaAgua + 0.2f && incl < 30f && manchas > 0.22f)
                    {
                        double chance = 0.35 + 0.6 * Mathf.Clamp01((manchas - 0.22f) * 2.5f);
                        if (r.NextDouble() < chance) capim[iy, ix] = 1 + (manchas2 > 0.62f && r.NextDouble() < 0.5 ? 1 : 0);
                    }
                    if (h > AlturaAgua + 0.6f && incl < 25f && manchas > 0.55f && manchas2 > 0.45f && r.NextDouble() < 0.45)
                        capimAlto[iy, ix] = 1;
                    if (h > AlturaAgua - 0.8f && h < AlturaAgua + 0.7f && manchas > 0.36f && r.NextDouble() < 0.5)
                        junco[iy, ix] = 1;
                }
                else
                {
                    if (h > AlturaAgua + 0.25f && incl < 28f && manchas > 0.3f)
                        capim[iy, ix] = r.NextDouble() < 0.7 ? 1 + (int)(manchas * 3f) : 0;
                    if (h > AlturaAgua - 0.9f && h < AlturaAgua + 0.9f && manchas > 0.38f && r.NextDouble() < 0.55)
                        junco[iy, ix] = 1 + (int)(manchas * 2f);
                }
            }
        dados.SetDetailLayer(0, 0, 0, capim);
        if (grama3D) { dados.SetDetailLayer(0, 0, 1, capimAlto); dados.SetDetailLayer(0, 0, 2, junco); }
        else dados.SetDetailLayer(0, 0, 1, junco);
        dados.wavingGrassAmount = 0.35f;
        dados.wavingGrassSpeed = 0.4f;
        dados.wavingGrassStrength = 0.4f;
        dados.wavingGrassTint = new Color(0.85f, 0.85f, 0.75f);

        string caminho = PastaGerados + "/TerrenoJacare.asset";
        SalvarAsset(dados, caminho);

        var go = Terrain.CreateTerrainGameObject(dados);
        go.name = "Terreno";
        go.transform.position = new Vector3(-TamanhoTerreno * 0.5f, 0f, -TamanhoTerreno * 0.5f);

        var terreno = go.GetComponent<Terrain>();
        terreno.heightmapPixelError = 3f;
        terreno.basemapDistance = 250f;
        terreno.detailObjectDistance = 85f;
        terreno.detailObjectDensity = 1f;
        terreno.drawInstanced = true;
        var shaderTerreno = Shader.Find("Universal Render Pipeline/Terrain/Lit");
        if (shaderTerreno != null)
        {
            var mat = new Material(shaderTerreno);
            if (nCamadas == 4)
            {
                mat.SetFloat("_EnableHeightBlend", 1f);
                mat.SetFloat("_HeightTransition", 0.25f);
                mat.EnableKeyword("_TERRAIN_BLEND_HEIGHT");
            }
            SalvarAsset(mat, PastaGerados + "/MaterialTerreno.mat");
            terreno.materialTemplate = mat;
        }
        return terreno;
    }

    // ---- Texturas procedurais (usadas quando você não coloca texturas próprias) ----

    static TerrainLayer CriarCamada(string nome, Texture2D cor, Texture2D normal, int tipo, float tile, float lisura)
    {
        if (cor == null || normal == null)
        {
            GerarTexturaTerreno(nome, tipo, out var corGerada, out var normalGerada);
            if (cor == null) cor = corGerada;
            if (normal == null) normal = normalGerada;
        }
        var camada = new TerrainLayer
        {
            diffuseTexture = cor,
            normalMapTexture = normal,
            normalScale = 1f,
            tileSize = new Vector2(tile, tile),
            smoothness = lisura,
            metallic = 0f,
        };
        SalvarAsset(camada, PastaGerados + "/Camada" + nome + ".terrainlayer");
        return camada;
    }

    static float Hash(int x, int y, int s)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263 + s * 1442695041;
            h = (h ^ (h >> 13)) * 1274126177;
            h ^= h >> 16;
            return (h & 0x7fffffff) / (float)0x7fffffff;
        }
    }

    static float RuidoRepetivel(float x, float y, int periodo, int s)
    {
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);
        int W(int a) => ((a % periodo) + periodo) % periodo;
        float a00 = Hash(W(x0), W(y0), s), a10 = Hash(W(x0 + 1), W(y0), s);
        float a01 = Hash(W(x0), W(y0 + 1), s), a11 = Hash(W(x0 + 1), W(y0 + 1), s);
        return Mathf.Lerp(Mathf.Lerp(a00, a10, fx), Mathf.Lerp(a01, a11, fx), fy);
    }

    static float Fbm(float u, float v, int freq, int oitavas, int s)
    {
        float soma = 0f, amp = 1f, total = 0f;
        for (int i = 0; i < oitavas; i++)
        {
            soma += RuidoRepetivel(u * freq, v * freq, freq, s + i * 17) * amp;
            total += amp;
            amp *= 0.5f;
            freq *= 2;
        }
        return soma / total;
    }

    static void GerarTexturaTerreno(string nome, int tipo, out Texture2D cor, out Texture2D normal)
    {
        const int N = 512;
        var altura = new float[N, N];
        var cores = new Color[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float u = x / (float)N, v = y / (float)N;
                float h; Color c;
                if (tipo == 0) // grama
                {
                    float base_ = Fbm(u, v, 4, 4, 11);
                    float fios = Fbm(u * 1f, v * 1f, 64, 2, 23);
                    h = fios * 0.7f + base_ * 0.3f;
                    c = Color.Lerp(new Color(0.16f, 0.24f, 0.07f), new Color(0.36f, 0.42f, 0.16f), base_);
                    c = Color.Lerp(c, new Color(0.42f, 0.38f, 0.20f), Mathf.Clamp01((Fbm(u, v, 8, 3, 5) - 0.6f) * 3f));
                    c *= 0.7f + fios * 0.6f;
                }
                else if (tipo == 1) // lama
                {
                    float base_ = Fbm(u, v, 6, 5, 31);
                    float poca = Mathf.Clamp01((Fbm(u, v, 3, 3, 41) - 0.55f) * 4f);
                    h = base_ * (1f - poca * 0.8f);
                    c = Color.Lerp(new Color(0.16f, 0.12f, 0.08f), new Color(0.33f, 0.26f, 0.17f), base_);
                    c = Color.Lerp(c, new Color(0.10f, 0.08f, 0.05f), poca * 0.6f);
                    // folhinhas e gravetos
                    float folhas = Fbm(u, v, 32, 2, 51);
                    if (folhas > 0.72f) c = Color.Lerp(c, new Color(0.35f, 0.28f, 0.12f), 0.7f);
                }
                else // rocha
                {
                    float n = Fbm(u, v, 4, 6, 61);
                    h = 1f - Mathf.Abs(n * 2f - 1f);
                    float musgo = Mathf.Clamp01((Fbm(u, v, 6, 3, 71) - 0.55f) * 3f);
                    c = Color.Lerp(new Color(0.24f, 0.23f, 0.21f), new Color(0.48f, 0.46f, 0.42f), h);
                    c = Color.Lerp(c, new Color(0.22f, 0.28f, 0.12f), musgo * 0.6f);
                }
                altura[x, y] = h;
                c.a = 1f;
                cores[y * N + x] = c;
            }

        var normais = new Color[N * N];
        float forca = tipo == 2 ? 6f : 3.5f;
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = altura[(x + 1) % N, y] - altura[(x - 1 + N) % N, y];
                float dy = altura[x, (y + 1) % N] - altura[x, (y - 1 + N) % N];
                Vector3 n = new Vector3(-dx * forca, -dy * forca, 1f).normalized;
                normais[y * N + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
            }

        cor = SalvarPNG(nome + "_cor", N, cores, false, TextureWrapMode.Repeat, false);
        normal = SalvarPNG(nome + "_normal", N, normais, true, TextureWrapMode.Repeat, false);
    }

    // Tufo de capim: várias folhas finas e curvas (malha 3D), com cor por vértice para o vento.
    static GameObject CriarTufo(string nome, int folhas, float hMin, float hMax, float largura, float raio,
                                float inclinacao, float rigidez, Color corBase, Color corPonta, float seca)
    {
        const int seg = 4;
        var rnd = new System.Random(nome.GetHashCode());
        var verts = new System.Collections.Generic.List<Vector3>();
        var normais = new System.Collections.Generic.List<Vector3>();
        var cores = new System.Collections.Generic.List<Color>();
        var uvs = new System.Collections.Generic.List<Vector2>();
        var tris = new System.Collections.Generic.List<int>();
        for (int f = 0; f < folhas; f++)
        {
            float ang = (float)(rnd.NextDouble() * Mathf.PI * 2);
            float dist = Mathf.Sqrt((float)rnd.NextDouble()) * raio;
            var basePos = new Vector3(Mathf.Cos(ang) * dist, 0f, Mathf.Sin(ang) * dist);
            float giro = (float)(rnd.NextDouble() * Mathf.PI * 2);
            // folhas de fora inclinam mais para fora
            Vector3 fora = dist > 0.001f ? basePos.normalized : new Vector3(Mathf.Cos(giro), 0, Mathf.Sin(giro));
            Vector3 dirInclina = (fora + new Vector3(Mathf.Cos(giro), 0, Mathf.Sin(giro)) * 0.6f).normalized;
            float h = Mathf.Lerp(hMin, hMax, (float)rnd.NextDouble()) * (1f - 0.35f * dist / Mathf.Max(raio, 0.001f));
            float inc = inclinacao * (0.4f + (float)rnd.NextDouble() * 0.9f) * (0.5f + dist / Mathf.Max(raio, 0.001f));
            float w = largura * (0.75f + (float)rnd.NextDouble() * 0.5f);
            float variacao = (float)rnd.NextDouble();
            Vector3 lado = Vector3.Cross(Vector3.up, dirInclina).normalized;
            lado = Quaternion.AngleAxis((float)(rnd.NextDouble() * 50 - 25), Vector3.up) * lado;
            int inicio = verts.Count;
            for (int i = 0; i <= seg; i++)
            {
                float t = i / (float)seg;
                Vector3 centro = basePos + Vector3.up * (h * t) + dirInclina * (inc * h * t * t);
                Vector3 tangente = (Vector3.up * h + dirInclina * (2f * inc * h * t)).normalized;
                Vector3 normal = Vector3.Cross(lado, tangente).normalized;
                if (normal.y < 0f) normal = -normal;
                normal = Vector3.Lerp(normal, Vector3.up, 0.45f).normalized;
                float meia = w * 0.5f * (i == seg ? 0.04f : Mathf.Pow(1f - t, 0.65f) * (t < 0.15f ? 0.7f + 2f * t : 1f));
                verts.Add(centro - lado * meia); verts.Add(centro + lado * meia);
                normais.Add(normal); normais.Add(normal);
                var c = new Color(t, variacao, rigidez, 1f);
                cores.Add(c); cores.Add(c);
                uvs.Add(new Vector2(0f, t)); uvs.Add(new Vector2(1f, t));
            }
            for (int i = 0; i < seg; i++)
            {
                int a0 = inicio + i * 2;
                tris.Add(a0); tris.Add(a0 + 2); tris.Add(a0 + 1);
                tris.Add(a0 + 1); tris.Add(a0 + 2); tris.Add(a0 + 3);
            }
        }
        var malha = new Mesh { name = "Tufo" + nome };
        malha.SetVertices(verts); malha.SetNormals(normais); malha.SetColors(cores); malha.SetUVs(0, uvs);
        malha.SetTriangles(tris, 0);
        malha.RecalculateBounds();
        SalvarAsset(malha, PastaGerados + "/Tufo" + nome + ".asset");

        var mat = new Material(Shader.Find("Jacare/Grama")) { name = "Grama" + nome, enableInstancing = true };
        mat.SetColor("_CorBase", corBase);
        mat.SetColor("_CorPonta", corPonta);
        mat.SetFloat("_QuantidadeSeca", seca);
        SalvarAsset(mat, PastaGerados + "/MatGrama" + nome + ".mat");

        var go = new GameObject("Tufo" + nome);
        go.AddComponent<MeshFilter>().sharedMesh = malha;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        string caminhoPrefab = PastaGerados + "/Tufo" + nome + ".prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, caminhoPrefab);
        Object.DestroyImmediate(go);
        return prefab;
    }

    static DetailPrototype ProtoTufo(GameObject prefab, float min, float max) => new DetailPrototype
    {
        prototype = prefab, usePrototypeMesh = true, renderMode = DetailRenderMode.VertexLit, useInstancing = true,
        minWidth = min, maxWidth = max, minHeight = min, maxHeight = max, noiseSpread = 0.3f,
        healthyColor = Color.white, dryColor = Color.white, alignToGround = 0.3f, positionJitter = 1f,
    };

    static readonly Vector2 CentroVila = new Vector2(64f, 68f);
    static Vector2 DirRua => (-CentroVila).normalized; // da vila em direção ao lago
    static Vector2? margemVila;

    /// <summary>Primeiro ponto de terra firme saindo do centro do lago em direção à vila.</summary>
    static Vector2 MargemVila()
    {
        if (margemVila.HasValue) return margemVila.Value;
        Vector2 dir = -DirRua;
        Vector2 p = dir * 20f;
        for (float d = 20f; d < 90f; d += 0.25f)
        {
            p = dir * d;
            if (AlturaEm(p.x, p.y) > AlturaAgua + 0.15f) break;
        }
        margemVila = p;
        return p;
    }

    static float DistanciaCaminho(Vector2 p)
    {
        Vector2 a = CentroVila - DirRua * 16f, b = MargemVila() + DirRua * 1f;
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        Vector2 q = a + ab * t;
        // rua com uma leve curva
        float curva = Mathf.Sin(t * Mathf.PI * 2f) * 2.2f;
        q += new Vector2(-ab.y, ab.x).normalized * curva;
        return Vector2.Distance(p, q);
    }


    static Texture2D GerarTexturaCapim(bool junco)
    {
        const int N = 256;
        var px = new Color[N * N];
        for (int i = 0; i < px.Length; i++) px[i] = new Color(0, 0, 0, 0);
        var r = new System.Random(junco ? 99 : 42);
        int folhas = junco ? 14 : 38;
        for (int f = 0; f < folhas; f++)
        {
            float x0 = 20f + (float)r.NextDouble() * (N - 40);
            float altura = N * (0.55f + (float)r.NextDouble() * 0.43f);
            float largura = junco ? 3f + (float)r.NextDouble() * 3f : 4f + (float)r.NextDouble() * 7f;
            float curva = ((float)r.NextDouble() - 0.5f) * (junco ? 18f : 70f);
            Color baixo = junco ? new Color(0.25f, 0.30f, 0.12f) : new Color(0.12f, 0.20f, 0.05f);
            Color cima = junco ? new Color(0.55f, 0.58f, 0.30f) : new Color(0.45f, 0.58f, 0.20f);
            float variacao = 0.8f + (float)r.NextDouble() * 0.4f;
            for (int y = 0; y < (int)altura; y++)
            {
                float t = y / altura;
                float cx = x0 + curva * t * t;
                float meia = largura * (1f - t * (junco ? 0.6f : 0.95f)) * 0.5f;
                for (int x = Mathf.FloorToInt(cx - meia); x <= Mathf.CeilToInt(cx + meia); x++)
                {
                    if (x < 0 || x >= N) continue;
                    Color c = Color.Lerp(baixo, cima, t) * variacao;
                    c.a = 1f;
                    px[y * N + x] = c;
                }
            }
            // "Charuto" da taboa no topo do junco
            if (junco && r.NextDouble() < 0.6)
            {
                float cx = x0 + curva;
                for (int y = (int)(altura * 0.78f); y < (int)(altura * 0.93f); y++)
                    for (int x = (int)cx - 4; x <= (int)cx + 4; x++)
                        if (x >= 0 && x < N) px[y * N + x] = new Color(0.30f, 0.18f, 0.08f, 1f);
            }
        }
        return SalvarPNG(junco ? "Junco" : "Capim", N, px, false, TextureWrapMode.Clamp, true);
    }

    static Texture2D SalvarPNG(string nome, int n, Color[] pixels, bool ehNormal, TextureWrapMode wrap, bool transparente)
    {
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false, ehNormal);
        tex.SetPixels(pixels);
        tex.Apply();
        string caminho = PastaGerados + "/" + nome + ".png";
        string completo = Path.Combine(Directory.GetParent(Application.dataPath).FullName, caminho);
        File.WriteAllBytes(completo, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(caminho, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(caminho);
        imp.textureType = ehNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        imp.wrapMode = wrap;
        imp.alphaIsTransparency = transparente;
        imp.mipmapEnabled = true;
        imp.anisoLevel = 4;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(caminho);
    }

    // =====================================================================
    // Água
    // =====================================================================

    static void CriarAgua()
    {
        // Malha subdividida (as ondas precisam de vértices)
        const int seg = 260;
        float tam = TamanhoTerreno - 4f;
        var malha = new Mesh { name = "MalhaAgua", indexFormat = IndexFormat.UInt32 };
        var verts = new Vector3[(seg + 1) * (seg + 1)];
        var uvs = new Vector2[verts.Length];
        for (int z = 0, i = 0; z <= seg; z++)
            for (int x = 0; x <= seg; x++, i++)
            {
                verts[i] = new Vector3((x / (float)seg - 0.5f) * tam, 0f, (z / (float)seg - 0.5f) * tam);
                uvs[i] = new Vector2(x / (float)seg, z / (float)seg);
            }
        var tris = new int[seg * seg * 6];
        for (int z = 0, t = 0; z < seg; z++)
            for (int x = 0; x < seg; x++)
            {
                int a = z * (seg + 1) + x;
                tris[t++] = a; tris[t++] = a + seg + 1; tris[t++] = a + 1;
                tris[t++] = a + 1; tris[t++] = a + seg + 1; tris[t++] = a + seg + 2;
            }
        malha.vertices = verts;
        malha.uv = uvs;
        malha.triangles = tris;
        malha.RecalculateNormals();
        malha.RecalculateBounds();
        malha.bounds = new Bounds(Vector3.zero, new Vector3(tam, 2f, tam));
        SalvarAsset(malha, PastaGerados + "/MalhaAgua.asset");

        var agua = new GameObject("Agua");
        agua.transform.position = new Vector3(0f, AlturaAgua, 0f);
        agua.AddComponent<MeshFilter>().sharedMesh = malha;
        var mr = agua.AddComponent<MeshRenderer>();
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.sharedMaterial = CriarMaterialAgua();

        var volume = new GameObject("Area de agua");
        var area = volume.AddComponent<AreaDeAgua>();
        area.tamanho = new Vector3(TamanhoTerreno, AlturaAgua + 10f, TamanhoTerreno);
        volume.transform.position = new Vector3(0f, AlturaAgua - area.tamanho.y * 0.5f, 0f);
    }

    static Material CriarMaterialAgua()
    {
        var shader = Shader.Find("Jacare/Agua");
        if (shader != null && !ShaderUtil.ShaderHasError(shader))
        {
            var m = new Material(shader);
            SalvarAsset(m, PastaGerados + "/MatAgua.mat");
            return m;
        }
        Debug.LogWarning("[Jacaré] Shader de água com erro; usando água simples.");
        var mat = new Material(ShaderLit());
        var cor = new Color(0.10f, 0.25f, 0.20f, 0.75f);
        mat.SetColor("_BaseColor", cor);
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 0f);
        mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0f);
        mat.SetFloat("_Smoothness", 0.95f);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent;
        SalvarAsset(mat, PastaGerados + "/MatAgua.mat");
        return mat;
    }

    // =====================================================================
    // Vegetação
    // =====================================================================

    static Vector3 PontoAleatorio(Terrain t, System.Random r, float limite)
    {
        float x = (float)(r.NextDouble() * 2 - 1) * limite;
        float z = (float)(r.NextDouble() * 2 - 1) * limite;
        return new Vector3(x, t.SampleHeight(new Vector3(x, 0, z)), z);
    }

    static float Inclinacao(Terrain t, Vector3 p)
    {
        Vector3 local = p - t.transform.position;
        return t.terrainData.GetSteepness(local.x / TamanhoTerreno, local.z / TamanhoTerreno);
    }

    static bool PertoDaVila(Vector3 p) => Vector2.Distance(new Vector2(p.x, p.z), new Vector2(64f, 68f)) < 24f || DistanciaCaminho(new Vector2(p.x, p.z)) < 3f;

    static ItemBaixado[] ItensDe(ManifestoBaixados b, string categoria) =>
        b == null || b.itens == null ? new ItemBaixado[0]
        : System.Array.FindAll(b.itens, i => i.categoria == categoria && ImportadorBaixados.CarregarModelo(i.arquivo) != null);

    static bool Floresta(Vector3 p) => Mathf.PerlinNoise(p.x * 0.035f + 7f, p.z * 0.035f + 3f) > 0.42f;

    static bool AreaDoInicio(Vector3 p) => Mathf.Abs(p.x) < 7f && p.z < -RaioLago * 0.6f && p.z > -RaioLago * 1.7f;

    static GameObject InstanciarBaixado(ItemBaixado it, Transform pai, Vector3 pos, System.Random r, float afundar)
    {
        var prefab = ImportadorBaixados.CarregarModelo(it.arquivo);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.transform.SetParent(pai);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, (float)r.NextDouble() * 360f, 0f);

        Bounds b = FerramentasModelos.Limites(go);
        float atual = it.medida == "altura" ? b.size.y : Mathf.Max(b.size.x, b.size.z);
        float alvo = Mathf.Lerp(it.min, it.max, (float)r.NextDouble());
        if (atual > 0.0001f) go.transform.localScale *= alvo / atual;
        b = FerramentasModelos.Limites(go);
        go.transform.position += new Vector3(pos.x - b.center.x, pos.y - b.min.y - b.size.y * afundar, pos.z - b.center.z);

        var lg = go.GetComponent<LODGroup>();
        if (lg != null)
        {
            var lods = lg.GetLODs();
            if (lods.Length >= 2)
            {
                lods[0].screenRelativeTransitionHeight = it.categoria == "arvore" ? 0.22f : 0.12f;
                lods[lods.Length - 1].screenRelativeTransitionHeight = it.categoria == "arvore" ? 0.01f : 0.025f;
                lg.SetLODs(lods);
                lg.RecalculateBounds();
            }
        }

        if (it.colisor == "capsula")
        {
            var c = go.AddComponent<CapsuleCollider>();
            float esc = Mathf.Max(0.0001f, go.transform.lossyScale.y);
            c.radius = alvo * 0.035f / esc;
            c.height = alvo * 0.6f / esc;
            c.center = go.transform.InverseTransformPoint(new Vector3(b.center.x, b.min.y + alvo * 0.3f, b.center.z));
        }
        else if (it.colisor == "malha")
        {
            MeshFilter melhor = null;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                if (melhor == null || mf.name.Contains("LOD0")) melhor = mf;
            if (melhor != null) melhor.gameObject.AddComponent<MeshCollider>().sharedMesh = melhor.sharedMesh;
        }
        foreach (var t in go.GetComponentsInChildren<Transform>())
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
        return go;
    }

    static void CriarVegetacao(ConfigVisualJacare cfg, ManifestoBaixados baixados, Terrain terreno, System.Random r,
                               Material matTronco, Material[] matFolhas, Material matPedra)
    {
        var bArvores = ItensDe(baixados, "arvore");
        var bTroncos = ItensDe(baixados, "tronco");
        var bPlantas = ItensDe(baixados, "planta");
        var bPedras = ItensDe(baixados, "pedra");

        // ---------- Árvores ----------
        var pasta = new GameObject("Arvores").transform;
        bool temArvores = cfg.arvores != null && System.Array.Exists(cfg.arvores, a => a != null);
        int alvo = Mathf.Max(0, cfg.quantidadeArvores);
        if (!temArvores && bArvores.Length > 0) alvo = Mathf.Min(alvo, 130);
        for (int n = 0, tent = 0; n < alvo && tent < alvo * 40; tent++)
        {
            Vector3 p = PontoAleatorio(terreno, r, 92f);
            if (p.y < AlturaAgua + 0.8f || Inclinacao(terreno, p) > 30f || PertoDaVila(p) || AreaDoInicio(p)) continue;
            if (!Floresta(p) && r.NextDouble() < 0.8) continue; // bosques com clareiras
            float escala = 0.8f + (float)r.NextDouble() * 0.6f;
            float giro = (float)r.NextDouble() * 360f;
            if (temArvores)
            {
                var go = InstanciarPrefab(Escolher(cfg.arvores, r), pasta, p, giro, escala);
                GarantirColisor(go, 0.35f);
            }
            else if (bArvores.Length > 0) InstanciarBaixado(bArvores[r.Next(bArvores.Length)], pasta, p, r, 0.01f);
            else CriarArvoreProvisoria(pasta, p, escala, giro, matTronco, matFolhas[r.Next(matFolhas.Length)], r);
            n++;
        }

        // ---------- Troncos caídos, tocos e raízes ----------
        if (bTroncos.Length > 0)
        {
            var pt = new GameObject("Troncos e raizes").transform;
            for (int n = 0, tent = 0; n < 26 && tent < 3000; tent++)
            {
                Vector3 p = PontoAleatorio(terreno, r, 90f);
                if (p.y < AlturaAgua - 0.3f || p.y > AlturaAgua + 6f || PertoDaVila(p) || AreaDoInicio(p)) continue;
                InstanciarBaixado(bTroncos[r.Next(bTroncos.Length)], pt, p, r, 0.12f);
                n++;
            }
        }

        // ---------- Plantas ----------
        bool temPlantas = cfg.plantasMargem != null && System.Array.Exists(cfg.plantasMargem, a => a != null);
        if (temPlantas || bPlantas.Length > 0)
        {
            var pp = new GameObject("Plantas").transform;
            int qtd = temPlantas ? cfg.quantidadePlantas : 420;
            for (int n = 0, tent = 0; n < qtd && tent < qtd * 40; tent++)
            {
                Vector3 p = PontoAleatorio(terreno, r, 92f);
                bool margem = p.y > AlturaAgua - 0.3f && p.y < AlturaAgua + 2.5f;
                bool mata = p.y > AlturaAgua + 1f && Floresta(p);
                if (!(margem || (mata && r.NextDouble() < 0.5)) || PertoDaVila(p) || AreaDoInicio(p)) continue;
                if (Inclinacao(terreno, p) > 32f) continue;
                if (temPlantas)
                    InstanciarPrefab(Escolher(cfg.plantasMargem, r), pp, p, (float)r.NextDouble() * 360f, 0.8f + (float)r.NextDouble() * 0.5f);
                else
                    InstanciarBaixado(bPlantas[r.Next(bPlantas.Length)], pp, p, r, 0.03f);
                n++;
            }
        }

        // ---------- Pedras ----------
        var pedras = new GameObject("Pedras").transform;
        bool temPedras = cfg.pedras != null && System.Array.Exists(cfg.pedras, a => a != null);
        for (int n = 0, tent = 0; n < 50 && tent < 2500; tent++)
        {
            Vector3 p = PontoAleatorio(terreno, r, 92f);
            if (p.y < AlturaAgua - 2f || PertoDaVila(p) || AreaDoInicio(p)) continue;
            float s = 0.5f + (float)r.NextDouble() * 1.6f;
            if (temPedras)
            {
                var go = InstanciarPrefab(Escolher(cfg.pedras, r), pedras, p - Vector3.up * 0.2f, (float)r.NextDouble() * 360f, s);
                GarantirColisor(go, -1f);
            }
            else if (bPedras.Length > 0) InstanciarBaixado(bPedras[r.Next(bPedras.Length)], pedras, p, r, 0.2f);
            else
            {
                var pedra = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                pedra.name = "Pedra";
                pedra.transform.SetParent(pedras);
                pedra.transform.position = p - Vector3.up * s * 0.2f;
                pedra.transform.rotation = Quaternion.Euler((float)r.NextDouble() * 30f, (float)r.NextDouble() * 360f, (float)r.NextDouble() * 30f);
                pedra.transform.localScale = new Vector3(s * 1.4f, s * 0.6f, s);
                pedra.GetComponent<Renderer>().sharedMaterial = matPedra;
                GameObjectUtility.SetStaticEditorFlags(pedra, StaticEditorFlags.BatchingStatic);
            }
            n++;
        }
    }

    static GameObject Escolher(GameObject[] lista, System.Random r)
    {
        for (int i = 0; i < 20; i++)
        {
            var g = lista[r.Next(lista.Length)];
            if (g != null) return g;
        }
        return System.Array.Find(lista, a => a != null);
    }

    static GameObject InstanciarPrefab(GameObject prefab, Transform pai, Vector3 pos, float giro, float escala)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        if (go == null) go = Object.Instantiate(prefab);
        go.transform.SetParent(pai);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, giro, 0f);
        go.transform.localScale = prefab.transform.localScale * escala;
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        return go;
    }

    static void GarantirColisor(GameObject go, float raioTronco)
    {
        if (go.GetComponentInChildren<Collider>() != null) return;
        Bounds b = FerramentasModelos.Limites(go);
        if (raioTronco > 0f)
        {
            var c = go.AddComponent<CapsuleCollider>();
            c.radius = raioTronco / Mathf.Max(0.01f, go.transform.lossyScale.x);
            c.height = 4f / Mathf.Max(0.01f, go.transform.lossyScale.y);
            c.center = new Vector3(0f, c.height * 0.5f, 0f);
        }
        else
        {
            var c = go.AddComponent<BoxCollider>();
            c.center = go.transform.InverseTransformPoint(b.center);
            Vector3 s = go.transform.lossyScale;
            c.size = new Vector3(b.size.x / s.x, b.size.y / s.y, b.size.z / s.z);
        }
    }

    static void CriarArvoreProvisoria(Transform pai, Vector3 pos, float escala, float giro,
                                      Material tronco, Material folha, System.Random r)
    {
        var arvore = new GameObject("Arvore (provisoria)").transform;
        arvore.SetParent(pai);
        arvore.position = pos;
        arvore.rotation = Quaternion.Euler(0f, giro, 0f);
        arvore.localScale = Vector3.one * escala;

        var t = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        t.name = "Tronco";
        t.transform.SetParent(arvore, false);
        t.transform.localPosition = new Vector3(0, 2.5f, 0);
        t.transform.localScale = new Vector3(0.45f, 2.5f, 0.45f);
        t.transform.localRotation = Quaternion.Euler((float)r.NextDouble() * 6f - 3f, 0f, (float)r.NextDouble() * 6f - 3f);
        t.GetComponent<Renderer>().sharedMaterial = tronco;

        int bolas = 4 + r.Next(3);
        for (int i = 0; i < bolas; i++)
        {
            var c = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            c.name = "Copa";
            Object.DestroyImmediate(c.GetComponent<Collider>());
            c.transform.SetParent(arvore, false);
            float a = i / (float)bolas * Mathf.PI * 2f;
            float raio = i == 0 ? 0f : 1.3f;
            c.transform.localPosition = new Vector3(Mathf.Cos(a) * raio, 5.2f + (float)r.NextDouble() * 1.2f, Mathf.Sin(a) * raio);
            float s = 2.2f + (float)r.NextDouble() * 1.2f;
            c.transform.localScale = new Vector3(s, s * 0.8f, s);
            c.GetComponent<Renderer>().sharedMaterial = folha;
        }
        foreach (Transform filho in arvore) GameObjectUtility.SetStaticEditorFlags(filho.gameObject, StaticEditorFlags.BatchingStatic);
    }

    // Vila ribeirinha com casas de verdade, rua de terra, píer e objetos.
    static bool CriarVilaBaixada(ManifestoBaixados baixados, Terrain terreno, Transform vila, System.Random r)
    {
        var casas = ItensDe(baixados, "casa");
        if (casas.Length == 0) return false;
        var props = ItensDe(baixados, "prop");
        ItemBaixado Prop(string nome) => System.Array.Find(props, i => i.arquivo.Contains(nome));

        Vector2 dir = DirRua, lado = new Vector2(dir.y, -dir.x);
        // (posição ao longo da rua, lado da rua, casa)
        var lotes = new (float s, int lado, int casa)[]
        {
            (-9f, 1, 2), (-9f, -1, 0), (2.5f, 1, 1), (2.5f, -1, 3), (13.5f, 1, 0), (13.5f, -1, 4),
        };
        foreach (var (sPos, ladoRua, idx) in lotes)
        {
            var it = casas[idx % casas.Length];
            float afast = 8.5f + (float)r.NextDouble() * 1.2f;
            Vector2 c2 = CentroVila + dir * sPos + lado * (ladoRua * afast);
            Vector2 frente = -lado * ladoRua; // a frente da casa olha para a rua
            float giro = Mathf.Atan2(frente.x, frente.y) * Mathf.Rad2Deg + (float)(r.NextDouble() * 8 - 4);
            var pos = new Vector3(c2.x, terreno.SampleHeight(new Vector3(c2.x, 0, c2.y)), c2.y);
            var casa = ColocarFixo(it, vila, pos, giro, 0.3f);
            casa.name = "Casa (" + System.IO.Path.GetFileNameWithoutExtension(it.arquivo) + ")";

            // barris e caixotes no quintal
            var objetos = new[] { Prop("Barrel_01"), Prop("barrel_03"), Prop("wooden_crate") };
            int qtd = r.Next(1, 4);
            for (int k = 0; k < qtd; k++)
            {
                var o = objetos[r.Next(objetos.Length)];
                if (o == null) continue;
                Vector2 q = c2 + lado * ladoRua * (3.5f + (float)r.NextDouble() * 1.5f) + dir * ((float)r.NextDouble() * 6f - 3f);
                var qp = new Vector3(q.x, terreno.SampleHeight(new Vector3(q.x, 0, q.y)), q.y);
                InstanciarBaixado(o, vila, qp, r, 0.02f);
            }
        }

        // fogueira de pedra no meio da vila
        var fogueira = Prop("stone_fire_pit");
        if (fogueira != null)
        {
            Vector2 f2 = CentroVila + dir * 8f + lado * 2.8f;
            InstanciarBaixado(fogueira, vila, new Vector3(f2.x, terreno.SampleHeight(new Vector3(f2.x, 0, f2.y)), f2.y), r, 0.1f);
        }

        // píer de madeira entrando no lago, no fim da rua
        var pier = Prop("pier_madeira");
        if (pier != null)
        {
            Vector2 m = MargemVila();
            Vector2 paraLago = -m.normalized;
            Vector2 centro = m + paraLago * 4.5f;
            float giro = Mathf.Atan2(paraLago.x, paraLago.y) * Mathf.Rad2Deg;
            var go = ColocarFixo(pier, vila, new Vector3(centro.x, 0f, centro.y), giro, 0f);
            Bounds b = FerramentasModelos.Limites(go);
            // o deck fica a ~87% da altura do modelo (as estacas descem dentro d'água)
            float topoDeck = b.min.y + b.size.y * 0.868f;
            go.transform.position += Vector3.up * (AlturaAgua + 0.75f - topoDeck);
            go.name = "Pier";
            // caixotes e barril no píer
            var barril = Prop("Barrel_01");
            if (barril != null)
            {
                Vector2 bp = centro + paraLago * 3f + new Vector2(paraLago.y, -paraLago.x) * 0.8f;
                InstanciarBaixado(barril, vila, new Vector3(bp.x, AlturaAgua + 0.75f, bp.y), r, 0f);
            }
        }
        return true;
    }

    /// <summary>Coloca um modelo com tamanho e direção definidos (sem giro aleatório).</summary>
    static GameObject ColocarFixo(ItemBaixado it, Transform pai, Vector3 pos, float giro, float enterrar)
    {
        var prefab = ImportadorBaixados.CarregarModelo(it.arquivo);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.transform.SetParent(pai);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.identity;
        Bounds b = FerramentasModelos.Limites(go);
        float atual = it.medida == "altura" ? b.size.y : (it.medida == "largura" ? Mathf.Max(b.size.x, b.size.z) : 1f);
        float alvo = it.min;
        if (it.medida != "fixa" && atual > 0.0001f) go.transform.localScale *= alvo / atual;
        go.transform.rotation = Quaternion.Euler(0f, giro, 0f);
        b = FerramentasModelos.Limites(go);
        go.transform.position += new Vector3(pos.x - b.center.x, pos.y - b.min.y - enterrar, pos.z - b.center.z);
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
        foreach (var t in go.GetComponentsInChildren<Transform>())
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
        return go;
    }

    static void CriarCasa(Transform pai, Vector3 pos, float giro, Material parede, Material telhado)
    {
        var casa = new GameObject("Casa").transform;
        casa.SetParent(pai);
        casa.position = pos;
        casa.rotation = Quaternion.Euler(0f, giro, 0f);

        var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
        p.name = "Paredes";
        p.transform.SetParent(casa, false);
        p.transform.localPosition = new Vector3(0, 1.4f, 0);
        p.transform.localScale = new Vector3(6f, 3.2f, 5f);
        p.GetComponent<Renderer>().sharedMaterial = parede;

        var t = GameObject.CreatePrimitive(PrimitiveType.Cube);
        t.name = "Telhado";
        t.transform.SetParent(casa, false);
        t.transform.localPosition = new Vector3(0, 3.5f, 0);
        t.transform.localRotation = Quaternion.Euler(0, 0, 45f);
        t.transform.localScale = new Vector3(3.7f, 3.7f, 5.6f);
        t.GetComponent<Renderer>().sharedMaterial = telhado;
    }

    static void CriarParede(Transform pai, Vector3 pos, Vector3 tamanho)
    {
        var go = new GameObject("Parede invisivel");
        go.transform.SetParent(pai);
        go.transform.position = pos;
        go.AddComponent<BoxCollider>().size = tamanho;
    }

    // =====================================================================
    // Jacaré e presas
    // =====================================================================

    static Vector3 AcharMargem(Terrain t, Vector3 direcao, float recuo)
    {
        direcao.y = 0; direcao.Normalize();
        for (float d = 0f; d < 95f; d += 0.5f)
        {
            Vector3 p = direcao * d;
            if (t.SampleHeight(p) > AlturaAgua + 0.4f)
            {
                p += direcao * recuo;
                p.y = t.SampleHeight(p) + 0.3f;
                return p;
            }
        }
        return new Vector3(0, 15, -50);
    }

    static GameObject CriarJacare(ConfigVisualJacare cfg, ManifestoBaixados baixados, Vector3 posicao, Material pele, Material barriga, Material olho, Material dente)
    {
        var raiz = new GameObject("Jacare (jogador)");
        raiz.layer = CamadaJogador;
        raiz.transform.position = posicao;
        raiz.transform.rotation = Quaternion.LookRotation(-new Vector3(posicao.x, 0f, posicao.z).normalized); // olhando para o lago

        var cc = raiz.AddComponent<CharacterController>();
        cc.height = 0.8f;
        cc.radius = 0.4f;
        cc.center = new Vector3(0f, 0.4f, 0f);
        cc.stepOffset = 0.35f;
        cc.slopeLimit = 50f;
        cc.skinWidth = 0.05f;
        raiz.AddComponent<AnimadorSimples>();
        var jogador = raiz.AddComponent<JacareJogador>();
        jogador.comprimentoCorpo = cfg.comprimentoJacare;
        // Música da dança (Ctrl+P)
        var som = raiz.AddComponent<AudioSource>();
        som.playOnAwake = false;
        som.loop = true;
        som.spatialBlend = 0f;
        jogador.musicaDanca = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Jacare/Audio/danca.ogg");
        if (jogador.musicaDanca == null) Debug.LogWarning("Música da dança não encontrada em Assets/Jacare/Audio/danca.ogg");

        GameObject modeloJacare = cfg.modeloJacare;
        bool inverter = cfg.inverterFrenteJacare;
        if (modeloJacare == null && baixados != null && baixados.animais != null)
        {
            var a = System.Array.Find(baixados.animais, x => x.papel == "jacare");
            if (a != null)
            {
                modeloJacare = ImportadorBaixados.CarregarModelo(a.arquivo);
                inverter = a.inverter ^ cfg.inverterFrenteJacare;
            }
        }
        if (modeloJacare != null)
        {
            var cont = new GameObject("Modelo").transform;
            cont.SetParent(raiz.transform, false);
            FerramentasModelos.ColocarModelo(modeloJacare, cont, cfg.comprimentoJacare, inverter, CamadaJogador);
            jogador.modelo = cont;
            return raiz;
        }

        // ---------- Jacaré provisório (formas arredondadas) ----------
        var m = new GameObject("Modelo (provisorio)").transform;
        m.SetParent(raiz.transform, false);
        jogador.modelo = m;

        Parte(m, PrimitiveType.Sphere, "Corpo", new Vector3(0, 0.36f, 0), new Vector3(0.95f, 0.42f, 1.9f), pele);
        Parte(m, PrimitiveType.Sphere, "Barriga", new Vector3(0, 0.27f, 0), new Vector3(0.85f, 0.25f, 1.75f), barriga);
        Parte(m, PrimitiveType.Sphere, "Ombros", new Vector3(0, 0.36f, 0.75f), new Vector3(0.8f, 0.38f, 0.8f), pele);
        Parte(m, PrimitiveType.Sphere, "Cabeca", new Vector3(0, 0.40f, 1.2f), new Vector3(0.62f, 0.32f, 0.7f), pele);
        Parte(m, PrimitiveType.Capsule, "Focinho", new Vector3(0, 0.37f, 1.75f), new Vector3(0.38f, 0.45f, 0.14f), pele)
            .localRotation = Quaternion.Euler(90f, 0f, 0f);
        var mand = new GameObject("Mandibula (pivo)").transform;
        mand.SetParent(m, false);
        mand.localPosition = new Vector3(0, 0.3f, 1.3f);
        Parte(mand, PrimitiveType.Capsule, "Mandibula", new Vector3(0, -0.03f, 0.42f), new Vector3(0.36f, 0.42f, 0.1f), barriga)
            .localRotation = Quaternion.Euler(90f, 0f, 0f);
        for (int i = 0; i < 6; i++)
        {
            float z = 1.45f + i * 0.1f;
            Parte(m, PrimitiveType.Cube, "Dente", new Vector3(-0.16f, 0.30f, z), new Vector3(0.03f, 0.05f, 0.03f), dente);
            Parte(m, PrimitiveType.Cube, "Dente", new Vector3(0.16f, 0.30f, z), new Vector3(0.03f, 0.05f, 0.03f), dente);
        }
        Parte(m, PrimitiveType.Sphere, "Olho E", new Vector3(-0.17f, 0.56f, 1.25f), Vector3.one * 0.12f, olho);
        Parte(m, PrimitiveType.Sphere, "Olho D", new Vector3(0.17f, 0.56f, 1.25f), Vector3.one * 0.12f, olho);
        Parte(m, PrimitiveType.Sphere, "Narina", new Vector3(0, 0.47f, 2.05f), new Vector3(0.14f, 0.07f, 0.1f), pele);
        foreach (var (x, z) in new[] { (-0.5f, 0.6f), (0.5f, 0.6f), (-0.5f, -0.55f), (0.5f, -0.55f) })
        {
            Parte(m, PrimitiveType.Capsule, "Pata", new Vector3(x, 0.17f, z), new Vector3(0.2f, 0.17f, 0.2f), pele)
                .localRotation = Quaternion.Euler(0f, 0f, x < 0 ? 50f : -50f);
            Parte(m, PrimitiveType.Sphere, "Pe", new Vector3(x * 1.25f, 0.05f, z + 0.08f), new Vector3(0.22f, 0.08f, 0.28f), pele);
        }
        for (int i = 0; i < 8; i++)
        {
            float z = 0.85f - i * 0.25f;
            Parte(m, PrimitiveType.Cube, "Escama", new Vector3(-0.15f, 0.58f, z), new Vector3(0.07f, 0.08f, 0.14f), pele);
            Parte(m, PrimitiveType.Cube, "Escama", new Vector3(0.15f, 0.58f, z), new Vector3(0.07f, 0.08f, 0.14f), pele);
        }

        // Cauda em segmentos encadeados (balança em onda)
        var segmentos = new Transform[5];
        Transform paiSeg = m;
        Vector3 posSeg = new Vector3(0, 0.36f, -0.85f);
        for (int i = 0; i < segmentos.Length; i++)
        {
            float t = i / (float)(segmentos.Length - 1);
            var piv = new GameObject("Cauda " + (i + 1)).transform;
            piv.SetParent(paiSeg, false);
            piv.localPosition = posSeg;
            float largura = Mathf.Lerp(0.6f, 0.12f, t);
            float altura = Mathf.Lerp(0.32f, 0.1f, t);
            Parte(piv, PrimitiveType.Sphere, "Segmento", new Vector3(0, -t * 0.03f, -0.3f), new Vector3(largura, altura, 0.75f), pele);
            Parte(piv, PrimitiveType.Cube, "Crista", new Vector3(0, altura * 0.5f, -0.3f), new Vector3(0.05f, 0.1f, 0.4f), pele);
            segmentos[i] = piv;
            paiSeg = piv;
            posSeg = new Vector3(0, 0, -0.55f);
        }
        jogador.segmentosCauda = segmentos;
        jogador.mandibula = mand;
        return raiz;
    }

    static Transform Parte(Transform pai, PrimitiveType tipo, string nome, Vector3 pos, Vector3 escala, Material mat)
    {
        var go = GameObject.CreatePrimitive(tipo);
        go.name = nome;
        go.layer = CamadaJogador;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(pai, false);
        go.transform.localPosition = pos;
        go.transform.localScale = escala;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go.transform;
    }

    static void CriarPresas(ConfigVisualJacare cfg, ManifestoBaixados baixados, Terrain terreno, System.Random r, Material matCapivara, Material matOlho)
    {
        var pasta = new GameObject("Presas").transform;
        GameObject[] modelos = cfg.modelosPresas;
        float comprimento = cfg.comprimentoPresa;
        bool inverterPresa = cfg.inverterFrentePresas;
        bool temModelos = modelos != null && System.Array.Exists(modelos, a => a != null);
        if (!temModelos && baixados != null && baixados.animais != null)
        {
            var lista = new System.Collections.Generic.List<GameObject>();
            foreach (var a in baixados.animais)
            {
                if (a.papel != "presa") continue;
                var g = ImportadorBaixados.CarregarModelo(a.arquivo);
                if (g == null) continue;
                lista.Add(g);
                comprimento = a.comprimento;
                inverterPresa = a.inverter ^ cfg.inverterFrentePresas;
            }
            if (lista.Count > 0) { modelos = lista.ToArray(); temModelos = true; }
        }
        int qtd = Mathf.Max(0, cfg.quantidadePresas);
        for (int n = 0, tent = 0; n < qtd && tent < 3000; tent++)
        {
            float ang = (float)(r.NextDouble() * Mathf.PI * 2);
            float d = RaioLago * (0.9f + (float)r.NextDouble() * 0.9f);
            Vector3 p = new Vector3(Mathf.Cos(ang) * d, 0, Mathf.Sin(ang) * d);
            p.y = terreno.SampleHeight(p);
            if (p.y < AlturaAgua + 0.4f || Inclinacao(terreno, p) > 25f) continue;
            if (p.z < -RaioLago * 0.8f && Mathf.Abs(p.x) < 12f) continue; // não nasce em cima do jogador

            var raiz = new GameObject(temModelos ? "Presa" : "Capivara (provisoria)");
            raiz.transform.SetParent(pasta);
            raiz.transform.position = p;
            raiz.transform.rotation = Quaternion.Euler(0f, (float)r.NextDouble() * 360f, 0f);
            raiz.AddComponent<AnimadorSimples>();
            var presa = raiz.AddComponent<Presa>();
            presa.raio = comprimento * 0.4f;
            presa.nomeBicho = temModelos ? "um veado" : "uma capivara";

            if (temModelos)
                FerramentasModelos.ColocarModelo(Escolher(modelos, r), raiz.transform, comprimento, inverterPresa, -1);
            else
            {
                var m = new GameObject("Modelo (provisorio)").transform;
                m.SetParent(raiz.transform, false);
                Parte(m, PrimitiveType.Capsule, "Corpo", new Vector3(0, 0.5f, 0), new Vector3(0.55f, 0.55f, 0.5f), matCapivara)
                    .localRotation = Quaternion.Euler(90f, 0f, 0f);
                Parte(m, PrimitiveType.Sphere, "Cabeca", new Vector3(0, 0.62f, 0.55f), new Vector3(0.32f, 0.34f, 0.45f), matCapivara);
                Parte(m, PrimitiveType.Sphere, "Olho E", new Vector3(-0.12f, 0.72f, 0.65f), Vector3.one * 0.05f, matOlho);
                Parte(m, PrimitiveType.Sphere, "Olho D", new Vector3(0.12f, 0.72f, 0.65f), Vector3.one * 0.05f, matOlho);
                foreach (var (x, z) in new[] { (-0.17f, 0.25f), (0.17f, 0.25f), (-0.17f, -0.25f), (0.17f, -0.25f) })
                    Parte(m, PrimitiveType.Cylinder, "Perna", new Vector3(x, 0.15f, z), new Vector3(0.1f, 0.15f, 0.1f), matCapivara);
                FerramentasModelos.DefinirCamada(m.gameObject, 0);
            }
            n++;
        }
    }

    static void CriarPeixes(ConfigVisualJacare cfg, ManifestoBaixados baixados, Terrain terreno, System.Random r)
    {
        if (baixados == null || baixados.animais == null || cfg.quantidadePeixes <= 0) return;
        var tipos = new System.Collections.Generic.List<(GameObject modelo, AnimalBaixado info)>();
        foreach (var a in baixados.animais)
        {
            if (a.papel != "peixe") continue;
            var g = ImportadorBaixados.CarregarModelo(a.arquivo);
            if (g != null) tipos.Add((g, a));
        }
        if (tipos.Count == 0) return;

        var pasta = new GameObject("Peixes").transform;
        for (int n = 0, tent = 0; n < cfg.quantidadePeixes && tent < 5000; tent++)
        {
            float x = (float)(r.NextDouble() * 2 - 1) * TamanhoTerreno * 0.46f;
            float z = (float)(r.NextDouble() * 2 - 1) * TamanhoTerreno * 0.46f;
            var p = new Vector3(x, 0, z);
            float fundo = terreno.SampleHeight(p);
            if (fundo > AlturaAgua - 1.3f) continue;
            p.y = Mathf.Max(fundo + 0.5f, AlturaAgua - 0.6f - (float)r.NextDouble() * 1.8f);

            var tipo = tipos[r.Next(tipos.Count)];
            var raiz = new GameObject("Peixe (" + tipo.modelo.name + ")");
            raiz.transform.SetParent(pasta);
            raiz.transform.position = p;
            raiz.transform.rotation = Quaternion.Euler(0f, (float)r.NextDouble() * 360f, 0f);
            raiz.AddComponent<AnimadorSimples>();
            float tam = tipo.info.comprimento * (0.8f + (float)r.NextDouble() * 0.45f);
            var inst = FerramentasModelos.ColocarModelo(tipo.modelo, raiz.transform, tam, tipo.info.inverter, -1);
            // peixe fica com o centro no ponto (não "de pé no chão")
            inst.transform.position += p - FerramentasModelos.Limites(inst).center;
            foreach (var rend in inst.GetComponentsInChildren<Renderer>()) rend.shadowCastingMode = ShadowCastingMode.Off;
            var peixe = raiz.AddComponent<Peixe>();
            peixe.raio = tam * 0.35f;
            peixe.valorComida = Mathf.Clamp(tam * 18f, 8f, 25f);
            peixe.nomeBicho = "um peixe";
            n++;
        }
    }

    // =====================================================================
    // Utilidades
    // =====================================================================

    static Shader ShaderLit() => Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

    static Material CriarMaterial(string nome, Color cor, float lisura)
    {
        var mat = new Material(ShaderLit());
        mat.SetColor("_BaseColor", cor);
        mat.color = cor;
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", lisura);
        SalvarAsset(mat, PastaGerados + "/Mat" + nome + ".mat");
        return mat;
    }

    static void SalvarAsset(Object obj, string caminho)
    {
        AssetDatabase.DeleteAsset(caminho);
        AssetDatabase.CreateAsset(obj, caminho);
    }

    static void CriarPasta(string pai, string nome)
    {
        if (!AssetDatabase.IsValidFolder(pai + "/" + nome))
            AssetDatabase.CreateFolder(pai, nome);
    }

    static void AdicionarNaBuild(string caminho)
    {
        var lista = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (var s in lista) if (s.path == caminho) return;
        lista.Insert(0, new EditorBuildSettingsScene(caminho, true));
        EditorBuildSettings.scenes = lista.ToArray();
    }
}
