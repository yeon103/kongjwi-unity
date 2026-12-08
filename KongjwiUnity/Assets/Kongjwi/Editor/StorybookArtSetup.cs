using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace Kongjwi.Editor
{
    public static class StorybookArtSetup
    {
        const string Input="Assets/Kongjwi/Resources/Storybook/";
        const string Output="Assets/Kongjwi/Resources/UserArt/";
        static void Import(string path)
        {
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Default;
            importer.isReadable=true;importer.npotScale=TextureImporterNPOTScale.None;
            importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.maxTextureSize=4096;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
        }
        // Atlas export only: no repainting, alpha removal, rescaling, or AI substitute generation here.
        static void Export(string atlas,string name,float x,float y,float width,float height,bool trim=true)
        {
            var t=AssetDatabase.LoadAssetAtPath<Texture2D>(Input+atlas+".png");
            int x0=Mathf.RoundToInt(x*t.width), y0=Mathf.RoundToInt((1-y-height)*t.height);
            int w=Mathf.Min(t.width,Mathf.RoundToInt((x+width)*t.width))-x0;
            int h=Mathf.Min(t.height,Mathf.RoundToInt((1-y)*t.height))-y0;
            var colors=t.GetPixels(x0,y0,w,h);
            int loX=w,loY=h,hiX=-1,hiY=-1;
            if(trim)
            {
                for(int j=0;j<h;j++)for(int i=0;i<w;i++)if(colors[j*w+i].a>.15f)
                {loX=Mathf.Min(loX,i);loY=Mathf.Min(loY,j);hiX=Mathf.Max(hiX,i);hiY=Mathf.Max(hiY,j);}
                if(hiX<loX)throw new Exception("Empty atlas cell: "+name);
            }
            else {loX=loY=0;hiX=w-1;hiY=h-1;}
            var result=new Texture2D(hiX-loX+1,hiY-loY+1,TextureFormat.RGBA32,false);
            result.SetPixels(t.GetPixels(x0+loX,y0+loY,result.width,result.height));result.Apply();
            string path=Output+name+".png";File.WriteAllBytes(path,result.EncodeToPNG());UnityEngine.Object.DestroyImmediate(result);Import(path);
        }
        [MenuItem("Kongjwi/Apply Storybook Redesign")]
        public static void Run()
        {
            foreach(string path in Directory.GetFiles(Input,"*.png"))Import(path.Replace('\\','/'));
            File.Copy(Input+"Character.png",Output+"Character.png",true);Import(Output+"Character.png");
            Export("ToadAtlas","ToadIdle",0,0,.5f,1);
            Export("ToadAtlas","ToadLaunch",.5f,0,.5f,1);
            Export("TerrainAtlas","Ground",.008f,.175f,.485f,.28f);
            Export("TerrainAtlas","Slope",.505f,.08f,.49f,.375f);
            Export("TerrainAtlas","Rock",0,.5f,.5f,.5f);
            Export("TerrainAtlas","SandTexture",.53f,.57f,.44f,.34f,false);
            string[] ui={"StarOn","StarOff","ButtonCream","ButtonPink","JarEmpty","JarLow","JarMedium","JarFull"};
            for(int i=0;i<ui.Length;i++)Export("UIAtlas",ui[i],(i%4)*.25f,i/4*.5f,.25f,.5f);
            var scene=EditorSceneManager.OpenScene("Assets/Kongjwi/Scenes/Main.unity");
            var camera=UnityEngine.Object.FindAnyObjectByType<Camera>();
            var existing=camera.GetComponentInChildren<StorybookBackdrop>(true);
            if(!existing)
            {
                var root=new GameObject("Storybook Village Backdrop");root.transform.SetParent(camera.transform,false);
                existing=root.AddComponent<StorybookBackdrop>();existing.view=camera;existing.artwork=root.AddComponent<SpriteRenderer>();
            }
            var backdrop=AssetDatabase.LoadAssetAtPath<Texture2D>(Input+"VillageBackdrop.png");
            var sprite=Sprite.Create(backdrop,new Rect(0,0,backdrop.width,backdrop.height),new Vector2(.5f,.5f),100);
            string asset=Input+"VillageBackdrop.asset";
            if(AssetDatabase.LoadAssetAtPath<Sprite>(asset)) UnityEngine.Object.DestroyImmediate(sprite);
            else AssetDatabase.CreateAsset(sprite,asset);
            existing.artwork.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(asset);existing.artwork.sortingOrder=-1000;
            var hud=UnityEngine.Object.FindAnyObjectByType<GameHud>();
            void Move(string path,Rect bounds,string caption)
            {
                var node=hud.editableUi?hud.editableUi.Find(path):null;
                if(!node)return;
                var layout=node.GetComponent<HudLayout>();
                if(layout){layout.bounds=bounds;layout.caption=caption;}
            }
            Move("Clear/Stage select",new Rect(428,650,172,58),"길 고르기");
            Move("Clear/Retry",new Rect(634,650,172,58),"다시 도전");
            Move("Clear/Primary",new Rect(840,650,172,58),"");
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            Debug.Log("STORYBOOK_ART_READY");
        }
    }
}
