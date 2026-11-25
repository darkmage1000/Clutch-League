using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

namespace ClutchLeague.EditorTools
{
    /// <summary>
    /// The app icon: Assets/Icons/icon_full.png (plain square icon) + icon_background.png / icon_foreground.png (Android
    /// adaptive icon; the crest sits in the middle two thirds because launchers mask the shape). The images come from
    /// Tools/make_icon.py, which also writes Resources/UI/crest.png for the title screen and header. Called by the APK
    /// build every time; Clutch > Set App Icon to do it by hand.
    /// </summary>
    public static class AppIcon
    {
        const string Dir = "Assets/Icons/";

        [MenuItem("Clutch/Set App Icon")]
        public static void Apply()
        {
            var full = Load(Dir + "icon_full.png");
            var fg = Load(Dir + "icon_foreground.png");
            var bg = Load(Dir + "icon_background.png");
            Load("Assets/Resources/UI/crest.png", 512);
            if (full == null || fg == null || bg == null) { Debug.LogWarning("[AppIcon] icon images missing in " + Dir + " (run Tools/make_icon.py)"); return; }
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { full }, IconKind.Any);   // default icon for every platform
            var android = NamedBuildTarget.Android;
            Set(android, AndroidPlatformIconKind.Adaptive, bg, fg);
            Set(android, AndroidPlatformIconKind.Round, full);
            Set(android, AndroidPlatformIconKind.Legacy, full);
            AssetDatabase.SaveAssets();
            Debug.Log("[AppIcon] app icon set");
        }

        static void Set(NamedBuildTarget target, PlatformIconKind kind, params Texture2D[] layers)
        {
            var icons = PlayerSettings.GetPlatformIcons(target, kind);
            foreach (var icon in icons) icon.SetTextures(layers);
            PlayerSettings.SetPlatformIcons(target, kind, icons);
        }

        static Texture2D Load(string path, int maxSize = 1024)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null && (imp.mipmapEnabled || !imp.alphaIsTransparency || imp.textureCompression != TextureImporterCompression.Uncompressed || imp.npotScale != TextureImporterNPOTScale.None || imp.maxTextureSize != maxSize))
            {
                imp.textureType = TextureImporterType.Default;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.npotScale = TextureImporterNPOTScale.None;
                imp.maxTextureSize = maxSize;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
