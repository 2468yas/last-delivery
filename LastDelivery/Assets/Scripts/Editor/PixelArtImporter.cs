using UnityEditor;
using UnityEngine;

// Yasin: any png under Resources/Art gets the art bible import settings automatically
// (sprite, 16 pixels per unit, point filter, no compression), so pixel art never comes out blurry.
public class PixelArtImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Replace("\\", "/").Contains("/Resources/Art/")) return;
        TextureImporter ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = 16f;
        ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;

        // ground tiles get drawn in Tiled mode, which needs a full-rect mesh
        if (assetPath.Contains("/Street/tile_"))
        {
            TextureImporterSettings settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            ti.SetTextureSettings(settings);
            ti.wrapMode = TextureWrapMode.Repeat;
        }
    }
}
