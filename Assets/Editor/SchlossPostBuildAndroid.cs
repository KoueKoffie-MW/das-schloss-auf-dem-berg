using System;
using System.IO;
using System.Xml;
using UnityEditor.Android;
using UnityEngine;

namespace Schloss.Editor
{
    /// <summary>
    /// Updates the generated Gradle AndroidManifest.xml so the launcher activity uses SchlossTvActivity
    /// (preserving all Unity-generated LEANBACK_LAUNCHER, banner, and touchscreen-optional metadata).
    /// </summary>
    public class SchlossPostBuildAndroid : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 99;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string manifestPath = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(manifestPath))
            {
                Debug.LogWarning("[SchlossPostBuildAndroid] AndroidManifest.xml not found at: " + manifestPath);
                return;
            }

            string xml = File.ReadAllText(manifestPath);
            if (xml.Contains("com.unity3d.player.UnityPlayerGameActivity"))
            {
                xml = xml.Replace("com.unity3d.player.UnityPlayerGameActivity", "com.unity3d.player.SchlossTvActivity");
            }
            else if (xml.Contains("com.unity3d.player.UnityPlayerActivity"))
            {
                xml = xml.Replace("com.unity3d.player.UnityPlayerActivity", "com.unity3d.player.SchlossTvActivity");
            }

            // Verify Android TV launcher category and optional touchscreen declaration are present
            var doc = new XmlDocument();
            doc.LoadXml(xml);
            bool hasLeanback = xml.Contains("android.intent.category.LEANBACK_LAUNCHER");
            bool hasTouchOptional = xml.Contains("android.hardware.touchscreen") && xml.Contains("android:required=\"false\"");
            if (!hasLeanback)
            {
                throw new Exception("[SchlossPostBuildAndroid] Generated AndroidManifest.xml missing LEANBACK_LAUNCHER! Ensure PlayerSettings.Android.androidTVCompatibility is true.");
            }
            if (!hasTouchOptional)
            {
                throw new Exception("[SchlossPostBuildAndroid] Generated AndroidManifest.xml missing optional android.hardware.touchscreen declaration.");
            }

            File.WriteAllText(manifestPath, xml);
            Debug.Log("[SchlossPostBuildAndroid] Patched SchlossTvActivity & verified LEANBACK_LAUNCHER + optional touchscreen in " + manifestPath);
        }
    }
}
