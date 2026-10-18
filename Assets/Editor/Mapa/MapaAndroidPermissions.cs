using System.IO;
using System.Xml;
#if UNITY_ANDROID
using UnityEditor.Android;
#endif

namespace Ember.Mapa.Edytor
{
    // Changes only generated Gradle files, leaving project settings and the
    // protected authored garden scene untouched. No custom manifest is required.
    public sealed class MapaAndroidPermissions
#if UNITY_ANDROID
        : IPostGenerateGradleAndroidProject
#endif
    {
        public const string VibratePermission = "android.permission.VIBRATE";
        const string AndroidNamespace = "http://schemas.android.com/apk/res/android";
        public int callbackOrder => 0;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            EnsureVibratePermission(Path.Combine(path,"src","main","AndroidManifest.xml"));
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-mapaOfflineBuild") < 0) return;
            string settings = Path.GetFullPath(Path.Combine(path,"..","settings.gradle"));
            const string offline = "gradle.startParameter.offline = true";
            // Keep pluginManagement first; project dependencies resolve after settings.
            if (!File.ReadAllText(settings).Contains(offline))
                File.AppendAllText(settings,System.Environment.NewLine + offline + System.Environment.NewLine);
        }

        // Returns false without writing when the permission already exists.
        public static bool EnsureVibratePermission(string path)
        {
            var document = new XmlDocument { PreserveWhitespace = true };
            document.Load(path);
            var manifest = document.DocumentElement;
            if (manifest == null || manifest.Name != "manifest")
                throw new InvalidDataException("Android manifest root is missing: " + path);
            foreach (XmlNode node in manifest.SelectNodes("uses-permission"))
                if (node is XmlElement existing && existing.GetAttribute("name",AndroidNamespace) == VibratePermission)
                    return false;

            var permission = document.CreateElement("uses-permission");
            var name = document.CreateAttribute("android","name",AndroidNamespace);
            name.Value = VibratePermission;
            permission.Attributes.Append(name);
            manifest.InsertBefore(permission,manifest.SelectSingleNode("application"));
            document.Save(path);
            return true;
        }
    }
}
