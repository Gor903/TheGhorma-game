using System;
using Hidden.Game;
using UnityEditor;
using UnityEngine;

namespace Hidden.Editor
{
    // Command-line entry for tools/bootstrap.sh; the log marker is what the script trusts, since a batch editor can exit 0 after a failure.
    public static class ProjectBootstrap
    {
        public const string OkMarker = "[Hidden] CI step OK";

        public static void CISetup() => Run(() =>
        {
            PlaceholderArt.Create();
            FigureArtBuilder.Create();
            ConfigBuilder.LoadOrCreate();
            LevelBuilder.Write();
            LinkTogether();
            SceneBuilder.Create();
            ReleaseTool.Apply();
            AssetDatabase.SaveAssets();
        });

        // Only the drawings and the sets that name them, so the scene, the levels and the config stay as they are.
        public static void CIArt() => Run(() =>
        {
            FigureArtBuilder.Create();
            AssetDatabase.SaveAssets();
        });

        // Only the level for two and its place in the config, so the scene and the art stay as they are.
        public static void CILevels() => Run(() =>
        {
            LinkTogether();
            AssetDatabase.SaveAssets();
        });

        static void LinkTogether()
        {
            HiddenConfig config = ConfigBuilder.LoadOrCreate();
            config.togetherLevel = LevelBuilder.WriteTogether();
            EditorUtility.SetDirty(config);
        }

        static void Run(Action step)
        {
            try
            {
                step();
                Debug.Log(OkMarker);
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }
    }
}
