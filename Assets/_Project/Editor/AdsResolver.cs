using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Hidden.Editor
{
    // Writes the ads libraries into the gradle templates once; the result is committed, and each build runs the resolver again itself.
    public static class AdsResolver
    {
        const string PluginsAndroid = "Assets/Plugins/Android";
        static readonly string[] TemplateFiles = { "mainTemplate.gradle", "gradleTemplate.properties", "settingsTemplate.gradle" };

        public static void CIResolve()
        {
            string error = Resolve();
            if (error != null)
            {
                Debug.LogError($"[Hidden] RESOLVE: {error}");
                EditorApplication.Exit(1);
                return;
            }

            Debug.Log("[Hidden] RESOLVE OK");
            EditorApplication.Exit(0);
        }

        static string Resolve()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                return $"active build target is {EditorUserBuildSettings.activeBuildTarget}; launch Unity with -buildTarget Android";

            MethodInfo resolveSync = FindResolveSync();
            if (resolveSync == null)
                return "EDM not loaded: GooglePlayServices.PlayServicesResolver.ResolveSync(bool) not found";

            CopyMissingTemplates();

            bool resolved;
            try
            {
                resolved = (bool)resolveSync.Invoke(null, new object[] { true });
            }
            catch (TargetInvocationException e)
            {
                return $"ResolveSync threw {e.InnerException}";
            }
            if (!resolved)
                return "ResolveSync(true) returned false";

            AssetDatabase.Refresh();
            string gradle = File.Exists(AndroidDependencies.MainTemplatePath) ? File.ReadAllText(AndroidDependencies.MainTemplatePath) : null;
            List<string> missing = AndroidDependencies.Missing(gradle);
            return missing.Count == 0
                ? null
                : $"{AndroidDependencies.MainTemplatePath} lacks {string.Join(", ", missing)} after resolving";
        }

        static MethodInfo FindResolveSync()
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type type = assembly.GetType("GooglePlayServices.PlayServicesResolver", false);
                MethodInfo method = type?.GetMethod("ResolveSync", BindingFlags.Public | BindingFlags.Static,
                    null, new[] { typeof(bool) }, null);
                if (method != null) return method;
            }
            return null;
        }

        // Unity only ships these under the Android playback engine, and EDM patches them in place.
        static void CopyMissingTemplates()
        {
            string source = Path.Combine(
                BuildPipeline.GetPlaybackEngineDirectory(BuildTarget.Android, BuildOptions.None),
                "Tools", "GradleTemplates");
            Directory.CreateDirectory(PluginsAndroid);
            foreach (string name in TemplateFiles)
            {
                string from = Path.Combine(source, name);
                string to = Path.Combine(PluginsAndroid, name);
                if (!File.Exists(to) && File.Exists(from)) File.Copy(from, to);
            }
            AssetDatabase.Refresh();
        }
    }
}
