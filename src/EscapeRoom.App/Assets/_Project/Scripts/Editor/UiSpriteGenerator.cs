#if UNITY_EDITOR
using System.IO;
using EscapeRoom.App.UI;
using UnityEditor;
using UnityEngine;

namespace EscapeRoom.App.Editor
{
    /// <summary>
    /// Xuất bộ 9-Slice PNG Sprite của UiThemeSprites ra Assets/_Project/UI/Sprites/
    /// với SpriteBorder chính xác để lưu trữ cùng dự án và dùng lại trong Editor.
    /// </summary>
    public static class UiSpriteGenerator
    {
        public const string OutputFolder = "Assets/_Project/UI/Sprites";

        public static void ExportAllThemeSprites()
        {
            EnsureFolderHierarchy(OutputFolder);

            ExportSprite(UiThemeSprites.CrtTerminalFrame, "CrtTerminalFrame.png", new Vector4(22, 22, 22, 22), FilterMode.Bilinear);
            ExportSprite(UiThemeSprites.CrtScreenInset, "CrtScreenInset.png", new Vector4(10, 10, 10, 10), FilterMode.Bilinear);
            ExportSprite(UiThemeSprites.CrtCloseButton, "CrtCloseButton.png", new Vector4(8, 8, 8, 8), FilterMode.Bilinear);
            ExportSprite(UiThemeSprites.HazardStripe, "HazardStripe.png", Vector4.zero, FilterMode.Point);
            ExportSprite(UiThemeSprites.RpgIronFrame, "RpgIronFrame.png", new Vector4(28, 28, 28, 28), FilterMode.Bilinear);
            ExportSprite(UiThemeSprites.ParchmentPaper, "ParchmentPaper.png", new Vector4(22, 22, 22, 22), FilterMode.Bilinear);
            ExportSprite(UiThemeSprites.SpiralNotePaper, "SpiralNotePaper.png", new Vector4(34, 24, 20, 24), FilterMode.Bilinear);
            ExportSprite(UiThemeSprites.RpgButtonIdle, "RpgButtonIdle.png", new Vector4(18, 10, 18, 10), FilterMode.Bilinear);
            ExportSprite(UiThemeSprites.RpgButtonHover, "RpgButtonHover.png", new Vector4(18, 10, 18, 10), FilterMode.Bilinear);
            ExportSprite(UiThemeSprites.CyberHudFrame, "CyberHudFrame.png", new Vector4(28, 28, 28, 28), FilterMode.Bilinear);
            ExportSprite(UiThemeSprites.CyberInsetBox, "CyberInsetBox.png", new Vector4(14, 14, 14, 14), FilterMode.Bilinear);
            ExportSprite(UiThemeSprites.CyberDialogFrame, "CyberDialogFrame.png", new Vector4(36, 26, 36, 26), FilterMode.Bilinear);
            ExportSprite(UiThemeSprites.CyberButtonIdle, "CyberButtonIdle.png", new Vector4(24, 14, 24, 14), FilterMode.Bilinear);
            ExportSprite(UiThemeSprites.CyberButtonHover, "CyberButtonHover.png", new Vector4(24, 14, 24, 14), FilterMode.Bilinear);
            ExportSprite(UiThemeSprites.CyberCloseIcon, "CyberCloseIcon.png", Vector4.zero, FilterMode.Bilinear);
            ExportSprite(UiThemeSprites.CyberChevronIcon, "CyberChevronIcon.png", Vector4.zero, FilterMode.Bilinear);
            ExportSprite(UiThemeSprites.GetCompanionPortrait(CompanionMood.Calm), "Companion_Calm.png", Vector4.zero, FilterMode.Point);
            ExportSprite(UiThemeSprites.GetCompanionPortrait(CompanionMood.Hint), "Companion_Hint.png", Vector4.zero, FilterMode.Point);
            ExportSprite(UiThemeSprites.GetCompanionPortrait(CompanionMood.Alert), "Companion_Alert.png", Vector4.zero, FilterMode.Point);
            ExportSprite(UiThemeSprites.GetCompanionPortrait(CompanionMood.Solved), "Companion_Solved.png", Vector4.zero, FilterMode.Point);
            ExportSprite(UiThemeSprites.GetCompanionPortrait(CompanionMood.StaticSignal), "Companion_Static.png", Vector4.zero, FilterMode.Point);

            AssetDatabase.Refresh();
        }

        private static void ExportSprite(Sprite src, string fileName, Vector4 border, FilterMode filterMode)
        {
            if (src == null || src.texture == null)
            {
                return;
            }

            string assetPath = OutputFolder + "/" + fileName;
            string fullPath = Path.GetFullPath(assetPath);
            byte[] png = src.texture.EncodeToPNG();
            if (png == null || png.Length == 0)
            {
                return;
            }

            File.WriteAllBytes(fullPath, png);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spriteBorder = border;
                importer.filterMode = filterMode;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
        }

        private static void EnsureFolderHierarchy(string folderPath)
        {
            string[] parts = folderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
#endif
