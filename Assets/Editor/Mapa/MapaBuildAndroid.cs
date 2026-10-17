using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Ember.Mapa.Edytor
{
    // Build Android do pomiaru FPS na telefonie: APK (IL2CPP, ARM64, bez trybu development) z define
    // MAPA_POMIAR_FPS, który włącza Ember.Mapa.MapaPomiarFps. Ustawienia gracza zmienia tylko na czas
    // buildu i przywraca. Batchmode (na worktree, nie w Edytorze właściciela):
    //   Unity.exe -batchmode -quit -buildTarget Android -projectPath <wt> -executeMethod Ember.Mapa.Edytor.MapaBuildAndroid.PomiarFps [-outPath <apk>]
    public static class MapaBuildAndroid
    {
        public const string Pakiet = "com.emberisles.mojogrodek";

        [MenuItem("Tools/Ember/Mapa/Build Android (pomiar FPS)")]
        public static void PomiarFps()
        {
            string sciezka = Arg("-outPath") ?? Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "builds-android", "MojOgrodek-pomiar-fps.apk"));
            Directory.CreateDirectory(Path.GetDirectoryName(sciezka));
            var cel = NamedBuildTarget.Android;
            var backend = PlayerSettings.GetScriptingBackend(cel);
            var pakiet = PlayerSettings.GetApplicationIdentifier(cel);
            var arch = PlayerSettings.Android.targetArchitectures;
            bool czasy = PlayerSettings.enableFrameTimingStats, aab = EditorUserBuildSettings.buildAppBundle;
            BuildReport raport;
            try
            {
                if (backend != ScriptingImplementation.IL2CPP) PlayerSettings.SetScriptingBackend(cel, ScriptingImplementation.IL2CPP);
                PlayerSettings.SetApplicationIdentifier(cel, Pakiet);
                if (arch != AndroidArchitecture.ARM64) PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                // Czasy CPU/GPU klatki (FrameTimingManager) w pomiarze.
                PlayerSettings.enableFrameTimingStats = true;
                EditorUserBuildSettings.buildAppBundle = false;
                raport = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                    locationPathName = sciezka,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.None,
                    extraScriptingDefines = new[] { "MAPA_POMIAR_FPS" },
                });
            }
            finally
            {
                // Przywracane tylko to, co się zmieniło (setter zapisuje wartość wprost do ProjectSettings,
                // nawet gdy równa domyślnej). Pakiet pomiaru zostaje osobny od gry — w batchmode na worktree
                // ProjectSettings.asset przywróć z gita (`git checkout -- ProjectSettings`).
                if (backend != ScriptingImplementation.IL2CPP) PlayerSettings.SetScriptingBackend(cel, backend);
                if (pakiet != Pakiet) PlayerSettings.SetApplicationIdentifier(cel, pakiet);
                if (arch != AndroidArchitecture.ARM64) PlayerSettings.Android.targetArchitectures = arch;
                PlayerSettings.enableFrameTimingStats = czasy;
                EditorUserBuildSettings.buildAppBundle = aab;
            }
            var s = raport.summary;
            string opis = $"Mapa: build Android {s.result}, {s.totalSize / 1048576f:F1} MB, {s.totalTime.TotalMinutes:F1} min, błędy {s.totalErrors} → {sciezka}";
            if (s.result == BuildResult.Succeeded) Debug.Log(opis); else Debug.LogError(opis);
            if (Application.isBatchMode) EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
        }

        static string Arg(string nazwa)
        {
            var a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, nazwa);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
        }
    }
}
