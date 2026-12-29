using UnityEditor;
using UnityEngine;

namespace AMon.Editor
{
    // Key the six poses as an import step. The source PNG remains byte-identical to the artist's sheet.
    public sealed class AmonSheetImporter : AssetPostprocessor
    {
        const string Sheet="Assets/Codex_작업/Art/Dealer/Beta03_1/AmonDeal.png";
        void OnPreprocessTexture(){
            if(assetPath!=Sheet)return;
            var imp=(TextureImporter)assetImporter;
            imp.npotScale=TextureImporterNPOTScale.None;
            imp.maxTextureSize=4096;imp.alphaSource=TextureImporterAlphaSource.FromInput;
            imp.textureCompression=TextureImporterCompression.Uncompressed;
            imp.wrapMode=TextureWrapMode.Clamp;imp.mipmapEnabled=true;
            imp.filterMode=FilterMode.Trilinear;
            var platform=imp.GetDefaultPlatformTextureSettings();
            platform.format=TextureImporterFormat.RGBA32;imp.SetPlatformTextureSettings(platform);
        }
        void OnPostprocessTexture(Texture2D texture){
            if(assetPath!=Sheet)return;
            var pixels=texture.GetPixels32();
            for(int i=0;i<pixels.Length;i++){
                var p=pixels[i];int rb=Mathf.Max(p.r,p.b);
                float dominance=p.g-rb;
                if(dominance<12)continue;
                float coverage=1-Mathf.SmoothStep(0,1,(dominance-14)/214f);
                if(coverage<=.001f){pixels[i]=new Color32(0,0,0,0);continue;}
                pixels[i]=new Color32((byte)Mathf.Min(255,p.r/coverage),(byte)Mathf.Min(255,(rb+3)/coverage),
                    (byte)Mathf.Min(255,p.b/coverage),(byte)(p.a*coverage));
            }
            texture.SetPixels32(pixels);texture.Apply(true,false);
        }
    }
}
