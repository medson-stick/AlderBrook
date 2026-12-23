using UnityEditor;
using UnityEngine;

// Forces pixel-art import settings for every sprite placed in the props folder
// so a 32x32 replacement sprite always lines up with the 1-tile prop prefabs.
public class FarmPropSpriteImporter : AssetPostprocessor
{
    private const string PropSpriteFolder = "Assets/Sprites/Props/";
    private const float PixelsPerUnit = 32f;

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(PropSpriteFolder)) return;

        TextureImporter importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = PixelsPerUnit;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;

        TextureImporterSettings settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Center;
        settings.spritePivot = new Vector2(0.5f, 0.5f);
        importer.SetTextureSettings(settings);
    }
}
