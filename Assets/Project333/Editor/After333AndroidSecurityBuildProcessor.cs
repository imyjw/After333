using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Xml;
using UnityEditor;
using UnityEngine;
#if UNITY_ANDROID
using UnityEditor.Android;
#endif

namespace Project333.Editor
{
    /// <summary>
    /// Applies Android manifest and Network Security Configuration hardening after Unity generates
    /// the Gradle project without overriding Unity's default UnityPlayerActivity or breaking
    /// third-party manifest merges (e.g. LevelPlay, Credential Manager, Play Integrity).
    /// - Release builds block all cleartext HTTP traffic and trust system CAs only.
    /// - Development builds preserve local/LAN HTTP testing and debug CA overrides.
    /// - Both Release and Development explicitly set android:allowBackup="false".
    /// </summary>
    public sealed class After333AndroidSecurityBuildProcessor
#if UNITY_ANDROID
        : IPostGenerateGradleAndroidProject, UnityEditor.Build.IPreprocessBuildWithReport
#endif
    {
        private const string AndroidXmlNamespace = "http://schemas.android.com/apk/res/android";
        private const string ToolsXmlNamespace = "http://schemas.android.com/tools";
        private const string NetworkSecurityConfigResourceRef = "@xml/network_security_config";

        // Run after LevelPlayAndroidManifestProcessor (callbackOrder = 0).
        public int callbackOrder => 1000;

#if UNITY_ANDROID
        // Scripted builds can differ from the last Development Build checkbox in the editor.
        private static bool _developmentBuild;

        public void OnPreprocessBuild(UnityEditor.Build.Reporting.BuildReport report)
        {
            _developmentBuild = report.summary.platform == BuildTarget.Android &&
                (report.summary.options & BuildOptions.Development) != 0;
        }

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            ApplyAndroidSecurityConfiguration(path, _developmentBuild);
        }
#endif

        public static string ApplyAndroidSecurityConfiguration(string unityLibraryPath, bool isDevelopmentBuild)
        {
            if (string.IsNullOrWhiteSpace(unityLibraryPath))
            {
                throw new ArgumentException("Unity library Gradle path cannot be empty.", nameof(unityLibraryPath));
            }

            var fullUnityLibraryPath = Path.GetFullPath(unityLibraryPath);
            var launcherModulePath = Path.GetFullPath(Path.Combine(fullUnityLibraryPath, "..", "launcher"));
            var launcherManifestPath = Path.Combine(launcherModulePath, "src", "main", "AndroidManifest.xml");

            var targetModulePath = File.Exists(launcherManifestPath)
                ? launcherModulePath
                : fullUnityLibraryPath;
            var manifestPath = Path.Combine(targetModulePath, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(manifestPath))
            {
                throw new FileNotFoundException(
                    "AndroidManifest.xml was not found in the generated Gradle project.",
                    manifestPath);
            }

            var configDirectory = Path.Combine(targetModulePath, "src", "main", "res", "xml");
            Directory.CreateDirectory(configDirectory);
            var configPath = Path.Combine(configDirectory, "network_security_config.xml");
            File.WriteAllText(configPath, BuildNetworkSecurityConfigXml(isDevelopmentBuild), new UTF8Encoding(false));

            var originalManifest = File.ReadAllText(manifestPath, Encoding.UTF8);
            var updatedManifest = PatchManifestXml(originalManifest, isDevelopmentBuild);
            File.WriteAllText(manifestPath, updatedManifest, new UTF8Encoding(false));

            Debug.Log(
                $"After333 Android security config applied (development={isDevelopmentBuild}, module={Path.GetFileName(targetModulePath)}).");
            return manifestPath;
        }

        public static string BuildNetworkSecurityConfigXml(bool isDevelopmentBuild)
        {
            if (isDevelopmentBuild)
            {
                return
                    "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" +
                    "<network-security-config>\n" +
                    "    <!-- Development build: permit local/LAN HTTP servers matching InsecureHttpOption.DevelopmentOnly -->\n" +
                    "    <base-config cleartextTrafficPermitted=\"true\">\n" +
                    "        <trust-anchors>\n" +
                    "            <certificates src=\"system\" />\n" +
                    "        </trust-anchors>\n" +
                    "    </base-config>\n" +
                    "    <debug-overrides>\n" +
                    "        <trust-anchors>\n" +
                    "            <certificates src=\"system\" />\n" +
                    "            <certificates src=\"user\" />\n" +
                    "        </trust-anchors>\n" +
                    "    </debug-overrides>\n" +
                    "</network-security-config>\n";
            }

            return
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" +
                "<network-security-config>\n" +
                "    <!-- Release build: forbid all cleartext HTTP traffic and trust system CAs only -->\n" +
                "    <base-config cleartextTrafficPermitted=\"false\">\n" +
                "        <trust-anchors>\n" +
                "            <certificates src=\"system\" />\n" +
                "        </trust-anchors>\n" +
                "    </base-config>\n" +
                "</network-security-config>\n";
        }

        public static string PatchManifestXml(string manifestXml, bool isDevelopmentBuild)
        {
            if (string.IsNullOrWhiteSpace(manifestXml))
            {
                throw new ArgumentException("Manifest XML cannot be empty.", nameof(manifestXml));
            }

            var document = new XmlDocument { PreserveWhitespace = true };
            document.LoadXml(manifestXml);

            var manifestElement = document.DocumentElement;
            if (manifestElement == null || manifestElement.LocalName != "manifest")
            {
                throw new InvalidOperationException("AndroidManifest.xml is missing a root <manifest> element.");
            }

            if (string.IsNullOrEmpty(manifestElement.GetAttribute("xmlns:tools")))
            {
                manifestElement.SetAttribute("xmlns:tools", ToolsXmlNamespace);
            }

            XmlElement applicationElement = null;
            foreach (XmlNode child in manifestElement.ChildNodes)
            {
                if (child is XmlElement element && element.LocalName == "application")
                {
                    applicationElement = element;
                    break;
                }
            }

            if (applicationElement == null)
            {
                throw new InvalidOperationException("AndroidManifest.xml is missing an <application> element.");
            }

            SetAndroidAttribute(document, applicationElement, "allowBackup", "false");
            SetAndroidAttribute(document, applicationElement, "networkSecurityConfig", NetworkSecurityConfigResourceRef);
            SetAndroidAttribute(document, applicationElement, "usesCleartextTraffic", isDevelopmentBuild ? "true" : "false");

            MergeToolsReplaceAttribute(
                document,
                applicationElement,
                "android:allowBackup",
                "android:networkSecurityConfig",
                "android:usesCleartextTraffic");

            using (var writer = new Utf8StringWriter())
            {
                document.Save(writer);
                return writer.ToString();
            }
        }

        private sealed class Utf8StringWriter : StringWriter
        {
            private static readonly Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
            public override Encoding Encoding => Utf8NoBom;
        }

        private static void SetAndroidAttribute(
            XmlDocument document,
            XmlElement element,
            string localName,
            string value)
        {
            var existing = element.GetAttributeNode(localName, AndroidXmlNamespace);
            if (existing != null)
            {
                existing.Value = value;
                return;
            }

            var attribute = document.CreateAttribute("android", localName, AndroidXmlNamespace);
            attribute.Value = value;
            element.SetAttributeNode(attribute);
        }

        private static void MergeToolsReplaceAttribute(
            XmlDocument document,
            XmlElement element,
            params string[] requiredEntries)
        {
            var entries = new List<string>();
            var existingAttr = element.GetAttributeNode("replace", ToolsXmlNamespace);
            if (existingAttr != null && !string.IsNullOrWhiteSpace(existingAttr.Value))
            {
                foreach (var raw in existingAttr.Value.Split(','))
                {
                    var trimmed = raw.Trim();
                    if (!string.IsNullOrEmpty(trimmed) && !ContainsIgnoreCase(entries, trimmed))
                    {
                        entries.Add(trimmed);
                    }
                }
            }

            for (var i = 0; i < requiredEntries.Length; i++)
            {
                var required = requiredEntries[i];
                if (!ContainsIgnoreCase(entries, required))
                {
                    entries.Add(required);
                }
            }

            var merged = string.Join(",", entries);
            if (existingAttr != null)
            {
                existingAttr.Value = merged;
            }
            else
            {
                var replaceAttr = document.CreateAttribute("tools", "replace", ToolsXmlNamespace);
                replaceAttr.Value = merged;
                element.SetAttributeNode(replaceAttr);
            }
        }

        private static bool ContainsIgnoreCase(List<string> items, string candidate)
        {
            for (var i = 0; i < items.Count; i++)
            {
                if (string.Equals(items[i], candidate, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
