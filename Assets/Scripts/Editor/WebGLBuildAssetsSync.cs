#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public class WebGLBuildAssetsSync : IPreprocessBuildWithReport, IPostprocessBuildWithReport
{
    private const string GeneratedDataResourcesDir = "Assets/Resources/GameData";
    private const string GeneratedSpritesResourcesDir = "Assets/Resources/WebGLSprites";

    private static readonly string[] StreamingJsonFiles =
    {
        "contacts.json",
        "messages.json",
        "narrativeNodes.json",
        "objectives.json"
    };

    private static readonly string[] RootStreamingImages =
    {
        "AppStore.png",
        "ConenctSocialMedia.png"
    };

    public int callbackOrder => -100;

    public void OnPreprocessBuild(BuildReport report)
    {
        if (report == null)
        {
            return;
        }

        if (report.summary.platform == BuildTarget.WebGL)
        {
            ConfigureRecommendedWebGLSettings();
            SyncResourcesForWebGL();
        }
    }

    public void OnPostprocessBuild(BuildReport report)
    {
        CleanupSyncedWebGLResources();
    }

    [MenuItem("Tools/WebGL/Configure WebGL Build Settings")]
    public static void ConfigureWebGLSettingsMenu()
    {
        ConfigureRecommendedWebGLSettings();
        AssetDatabase.SaveAssets();
        Debug.Log(
            "[WebGLBuildAssetsSync] WebGL PlayerSettings configured: " +
            $"decompressionFallback={PlayerSettings.WebGL.decompressionFallback}, " +
            $"initialMemorySize={PlayerSettings.WebGL.initialMemorySize} MB, " +
            $"memoryGrowthMode={PlayerSettings.WebGL.memoryGrowthMode}. " +
            "Checklist: File > Build Profiles > Web (WebGL) > Build.");
    }

    public static void ConfigureRecommendedWebGLSettings()
    {
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.memoryGrowthMode = WebGLMemoryGrowthMode.Geometric;
        if (PlayerSettings.WebGL.initialMemorySize < 64)
        {
            PlayerSettings.WebGL.initialMemorySize = 64;
        }
    }

    public static void SyncResourcesForWebGL()
    {
        CleanupSyncedWebGLResources();

        string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string dataTargetRoot = Path.Combine(projectRoot, GeneratedDataResourcesDir);
        string spritesTargetRoot = Path.Combine(projectRoot, GeneratedSpritesResourcesDir);

        Directory.CreateDirectory(dataTargetRoot);
        Directory.CreateDirectory(spritesTargetRoot);

        for (int i = 0; i < StreamingJsonFiles.Length; i++)
        {
            string fileName = StreamingJsonFiles[i];
            string src = Path.Combine(Application.streamingAssetsPath, fileName);
            if (!File.Exists(src))
            {
                continue;
            }

            string dst = Path.Combine(dataTargetRoot, fileName);
            File.Copy(src, dst, overwrite: true);
        }

        string saImagesDir = Path.Combine(Application.streamingAssetsPath, "Images");
        if (Directory.Exists(saImagesDir))
        {
            string dstImagesDir = Path.Combine(spritesTargetRoot, "Images");
            Directory.CreateDirectory(dstImagesDir);
            string[] files = Directory.GetFiles(saImagesDir);
            for (int i = 0; i < files.Length; i++)
            {
                string ext = Path.GetExtension(files[i]);
                if (string.Equals(ext, ".png", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(ext, ".jpg", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(ext, ".jpeg", StringComparison.OrdinalIgnoreCase))
                {
                    File.Copy(files[i], Path.Combine(dstImagesDir, Path.GetFileName(files[i])), overwrite: true);
                }
            }
        }

        for (int i = 0; i < RootStreamingImages.Length; i++)
        {
            string fileName = RootStreamingImages[i];
            string src = Path.Combine(Application.streamingAssetsPath, fileName);
            if (File.Exists(src))
            {
                File.Copy(src, Path.Combine(spritesTargetRoot, fileName), overwrite: true);
            }
        }

        string phoneSpritesSrc = Path.Combine(Application.dataPath, "Sprites/Phone");
        if (Directory.Exists(phoneSpritesSrc))
        {
            string[] pngFiles = Directory.GetFiles(phoneSpritesSrc, "*.png", SearchOption.AllDirectories);
            for (int i = 0; i < pngFiles.Length; i++)
            {
                string rel = Path.GetRelativePath(phoneSpritesSrc, pngFiles[i]);
                string dst = Path.Combine(spritesTargetRoot, "Sprites/Phone", rel);
                string dstDir = Path.GetDirectoryName(dst);
                if (!string.IsNullOrEmpty(dstDir) && !Directory.Exists(dstDir))
                {
                    Directory.CreateDirectory(dstDir);
                }
                File.Copy(pngFiles[i], dst, overwrite: true);
            }
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { GeneratedSpritesResourcesDir });
        for (int i = 0; i < guids.Length; i++)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
            if (string.IsNullOrEmpty(assetPath))
            {
                continue;
            }

            if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer &&
                importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.SaveAndReimport();
            }
        }
    }

    public static void CleanupSyncedWebGLResources()
    {
        DeleteAssetDirectoryIfExists(GeneratedDataResourcesDir);
        DeleteAssetDirectoryIfExists(GeneratedSpritesResourcesDir);
    }

    private static void DeleteAssetDirectoryIfExists(string assetPath)
    {
        if (AssetDatabase.IsValidFolder(assetPath))
        {
            AssetDatabase.DeleteAsset(assetPath);
        }
    }
}
#endif
