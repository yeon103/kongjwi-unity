using UnityEditor;
using UnityEngine;
namespace Kongjwi.Editor
{
 public static class UserArtSetup
 {
  [MenuItem("Kongjwi/Import supplied artwork")]
  public static void Run()
  {
   AssetDatabase.Refresh();
   foreach(var path in System.IO.Directory.GetFiles("Assets/Kongjwi/Resources/UserArt","*.png"))
   {
    var i=(TextureImporter)AssetImporter.GetAtPath(path.Replace('\\','/'));
    i.textureType=TextureImporterType.Default;i.npotScale=TextureImporterNPOTScale.None;i.mipmapEnabled=false;i.isReadable=true;i.alphaIsTransparency=true;i.maxTextureSize=4096;i.textureCompression=TextureImporterCompression.Uncompressed;i.SaveAndReimport();
   }
   AssetDatabase.SaveAssets(); Debug.Log("USER_ART_IMPORTED");
  }
 }
}
