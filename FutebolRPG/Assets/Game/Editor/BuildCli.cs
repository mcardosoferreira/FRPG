using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace FutebolRPG.EditorTools
{
    // Gera o jogo para Windows: Builds/Windows/FutebolRPG.exe (na raiz do repositório, fora do projeto).
    // Uso: Unity.exe -batchmode -quit -nographics -projectPath FutebolRPG
    //      -executeMethod FutebolRPG.EditorTools.BuildCli.Run -logFile -
    // Sai com código 0 só se o build der certo; qualquer falha sai com 1.
    public static class BuildCli
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string ProductName = "Futebol RPG";
        const string ExeName = "FutebolRPG.exe";
        // Janela inicial do jogo (o jogador pode redimensionar).
        const int WindowWidth = 1600;
        const int WindowHeight = 900;

        public static void Run()
        {
            int exitCode = 1;
            try
            {
                exitCode = Build() ? 0 : 1;
            }
            catch (Exception e)
            {
                Debug.LogError("BuildCli falhou: " + e);
            }
            if (Application.isBatchMode) EditorApplication.Exit(exitCode);
        }

        static bool Build()
        {
            // A pasta do projeto é FutebolRPG/; o build vai para Builds/Windows na raiz do repositório.
            string projectDir = Directory.GetParent(Application.dataPath).FullName;
            string repoRoot = Directory.GetParent(projectDir).FullName;
            string outDir = Path.Combine(repoRoot, "Builds", "Windows");
            Directory.CreateDirectory(outDir);
            string exePath = Path.Combine(outDir, ExeName);

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
            {
                Debug.LogError("Cena não encontrada: " + ScenePath + " (rode o ProjectSetupCli antes).");
                return false;
            }

            PlayerSettings.productName = ProductName;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = WindowWidth;
            PlayerSettings.defaultScreenHeight = WindowHeight;
            PlayerSettings.resizableWindow = true;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            Debug.Log($"Build: {summary.result} · {summary.totalErrors} erro(s) · {summary.totalSize / (1024 * 1024)} MB · {exePath}");

            bool ok = summary.result == BuildResult.Succeeded && File.Exists(exePath);
            if (!ok) Debug.LogError("O build do Windows não deu certo: " + summary.result);
            return ok;
        }
    }
}
