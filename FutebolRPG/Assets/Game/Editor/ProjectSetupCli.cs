using System;
using System.Linq;
using Game.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace FutebolRPG.EditorTools
{
    // Cria (ou atualiza) o PanelSettings, a cena Main e a lista de cenas do build.
    // Pode rodar quantas vezes quiser: reaproveita o que já existe em vez de duplicar.
    // Uso: Unity.exe -batchmode -quit -nographics -projectPath FutebolRPG
    //      -executeMethod FutebolRPG.EditorTools.ProjectSetupCli.CreateMainScene -logFile -
    public static class ProjectSetupCli
    {
        const string ThemePath = "Assets/Game/UI/Theme/DefaultRuntimeTheme.tss";
        const string PanelSettingsPath = "Assets/Game/UI/Theme/PanelSettings.asset";
        const string ScenesFolder = "Assets/Scenes";
        const string ScenePath = ScenesFolder + "/Main.unity";
        const string AppObjectName = "App";
        const string CameraObjectName = "Main Camera";

        // Resolução de referência da interface (Global Constraints do Plano 2).
        static readonly Vector2Int ReferenceResolution = new Vector2Int(1920, 1080);
        // 0.5 = meio-termo entre acompanhar a largura e a altura da janela.
        const float WidthHeightMatch = 0.5f;
        // Cor --lousa do Theme.uss, para a câmera limpar a tela com o mesmo fundo.
        static readonly Color Lousa = new Color32(0x0E, 0x1B, 0x17, 0xFF);

        public static void CreateMainScene()
        {
            try
            {
                CreateOrUpdatePanelSettings();
                CreateOrUpdateScene();
                AddSceneToBuildSettings();
                AssetDatabase.SaveAssets();
                Debug.Log("Cena Main e PanelSettings prontos em " + ScenePath);
            }
            catch (Exception e)
            {
                Debug.LogError("ProjectSetupCli falhou: " + e);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        static void CreateOrUpdatePanelSettings()
        {
            var theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
            if (theme == null) throw new InvalidOperationException("Tema não encontrado: " + ThemePath);

            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            bool isNew = panel == null;
            if (isNew) panel = ScriptableObject.CreateInstance<PanelSettings>();

            panel.themeStyleSheet = theme;
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = ReferenceResolution;
            panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            panel.match = WidthHeightMatch;

            if (isNew) AssetDatabase.CreateAsset(panel, PanelSettingsPath);
            else EditorUtility.SetDirty(panel);
            AssetDatabase.SaveAssets();
        }

        static void CreateOrUpdateScene()
        {
            if (!AssetDatabase.IsValidFolder(ScenesFolder)) AssetDatabase.CreateFolder("Assets", "Scenes");

            bool exists = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null;
            Scene scene = exists
                ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Abrir ou criar a cena descarrega os assets que nada usa; por isso o PanelSettings
            // só é carregado depois (antes disso, a cena nova salvava a referência vazia).
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            if (panel == null) throw new InvalidOperationException("PanelSettings não encontrado: " + PanelSettingsPath);

            // Câmera só para limpar a tela com a cor da lousa (a interface é toda UI Toolkit).
            var cameraObject = FindOrCreateRoot(scene, CameraObjectName);
            var camera = cameraObject.GetComponent<Camera>();
            if (camera == null) camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Lousa;

            var app = FindOrCreateRoot(scene, AppObjectName);
            var document = app.GetComponent<UIDocument>();
            if (document == null) document = app.AddComponent<UIDocument>();
            document.panelSettings = panel;
            if (app.GetComponent<GameApp>() == null) app.AddComponent<GameApp>();
            EditorSceneManager.MarkSceneDirty(scene);

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("Não foi possível salvar " + ScenePath);
            if (document.panelSettings == null)
                throw new InvalidOperationException("A cena foi salva sem o PanelSettings no UIDocument.");
        }

        static GameObject FindOrCreateRoot(Scene scene, string name)
        {
            var found = scene.GetRootGameObjects().FirstOrDefault(o => o.name == name);
            if (found != null) return found;
            var created = new GameObject(name);
            SceneManager.MoveGameObjectToScene(created, scene);
            return created;
        }

        // A cena Main fica em primeiro lugar na lista do build (é a que abre com o jogo).
        static void AddSceneToBuildSettings()
        {
            var others = EditorBuildSettings.scenes.Where(s => s.path != ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }.Concat(others).ToArray();
        }
    }
}
