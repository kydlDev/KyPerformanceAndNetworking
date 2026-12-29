// ShaderBundle.cs - Puts the shaders of the mod into its AssetBundle and builds it.

using System.IO;
using UnityEditor;
using UnityEngine;

namespace KyPerformanceAndNetworking.EditorTools
{
    /// <summary>
    ///     Puts the shaders of the mod into its AssetBundle and builds it. Batch mode: -executeMethod
    ///     KyPerformanceAndNetworking.EditorTools.ShaderBundle.Build
    /// </summary>
    public static class ShaderBundle
    {
        private const string Bundle = "kyperformanceandnetworking";
        private const string Folder = "Assets/Shaders";
        private const string Output = "Library/ShaderBundles";

        [MenuItem("Valheim/Build Shaders (and copy to Mod)")]
        public static void Build()
        {
            foreach (string file in Directory.GetFiles(Folder))
            {
                if (file.EndsWith(".shader") || file.EndsWith(".compute"))
                {
                    AssetImporter importer = AssetImporter.GetAtPath(file.Replace((char)92, '/'));
                    importer.assetBundleName = Bundle;
                    importer.SaveAndReimport();
                    Debug.Log("[ShaderBundle] " + file);
                }
            }

            // not through ModBundleExporter: that one also writes into the test profile of the game
            Directory.CreateDirectory(Output);
            AssetBundleManifest built = BuildPipeline.BuildAssetBundles(Output, BuildAssetBundleOptions.None,
                BuildTarget.StandaloneWindows64);
            if (built == null)
            {
                Debug.LogError("[ShaderBundle] not built");
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }

                return;
            }

            File.Copy(Path.Combine(Output, Bundle), Path.Combine("..", "KyPerformanceAndNetworking-Mod", "asset" +
                "s", Bundle),
                true);
            Debug.Log("[ShaderBundle] copied");
        }
    }
}
