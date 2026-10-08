using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace YuanQi3D.Editor
{
    /// <summary>Build-time branding only; no dependency from gameplay or scenes.</summary>
    public static class PlayerBranding
    {
        private const string Folder = "Assets/Art/Branding";
        private static readonly int[] ExportSizes = { 16, 24, 32, 48, 64, 128, 256, 512, 1024 };

        [MenuItem("YuanQi3D/Branding/Configure Player Icons")]
        public static void Configure()
        {
            // Validate all assets before changing any PlayerSettings binding.
            foreach (int size in ExportSizes)
            {
                string path = $"{Folder}/YuanQiIcon-{size}.png";
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                    throw new InvalidOperationException($"Missing icon: {path}. Run Tools/Branding/export_player_icon.py.");
                int maxSize = Mathf.Max(32, Mathf.NextPowerOfTwo(size));
                if (importer.textureType != TextureImporterType.Default || importer.mipmapEnabled ||
                    importer.textureCompression != TextureImporterCompression.Uncompressed ||
                    importer.maxTextureSize != maxSize || !importer.alphaIsTransparency ||
                    importer.npotScale != TextureImporterNPOTScale.None)
                {
                    importer.textureType = TextureImporterType.Default;
                    importer.mipmapEnabled = false;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.maxTextureSize = maxSize;
                    importer.alphaIsTransparency = true;
                    importer.npotScale = TextureImporterNPOTScale.None;
                    importer.SaveAndReimport();
                }
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (texture == null || texture.width != size || texture.height != size)
                    throw new InvalidOperationException($"Icon size mismatch: {path}");
            }
            var defaults = LoadIcons(NamedBuildTarget.Unknown);
            var standalone = LoadIcons(NamedBuildTarget.Standalone);
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, defaults, IconKind.Application);
            PlayerSettings.SetIcons(NamedBuildTarget.Standalone, standalone, IconKind.Application);
            AssetDatabase.SaveAssets();
            Verify(NamedBuildTarget.Unknown, defaults);
            Verify(NamedBuildTarget.Standalone, standalone);
            Debug.Log("YUANQI_PLAYER_ICONS_PASS: default and Standalone application icons configured.");
        }

        private static Texture2D[] LoadIcons(NamedBuildTarget target)
        {
            int[] sizes = PlayerSettings.GetIconSizes(target, IconKind.Application);
            if (sizes.Length == 0)
                throw new InvalidOperationException($"No application icon slots for {target.TargetName}.");
            var icons = new Texture2D[sizes.Length];
            for (int i = 0; i < sizes.Length; i++)
            {
                icons[i] = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Folder}/YuanQiIcon-{sizes[i]}.png");
                if (icons[i] == null)
                    throw new InvalidOperationException($"Missing {sizes[i]}px icon for {target.TargetName}.");
            }
            Debug.Log($"YUANQI_ICON_SLOTS: {target.TargetName} [{string.Join(",", sizes)}]");
            return icons;
        }

        private static void Verify(NamedBuildTarget target, Texture2D[] expected)
        {
            var actual = PlayerSettings.GetIcons(target, IconKind.Application);
            if (actual.Length != expected.Length)
                throw new InvalidOperationException($"Icon binding count mismatch: {target.TargetName}.");
            for (int i = 0; i < actual.Length; i++)
                if (actual[i] != expected[i])
                    throw new InvalidOperationException($"Icon binding mismatch: {target.TargetName} slot {i}.");
        }
    }
}
