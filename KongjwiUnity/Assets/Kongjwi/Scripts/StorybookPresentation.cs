using UnityEngine;
namespace Kongjwi
{
    public static class StorybookPresentation
    {
        static RenderTexture background;
        static Material blur, spriteMaterial;
        public static Texture SoftBackground
        {
            get
            {
                if(background)return background;
                var source=Resources.Load<Texture2D>("Storybook/VillageBackdrop");
                var shader=Resources.Load<Shader>("Storybook/SoftBackdrop");
                if(!source || !shader)return source;
                blur=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
                background=new RenderTexture(source.width,source.height,0){name="Soft village backdrop",hideFlags=HideFlags.HideAndDontSave};
                background.Create();
                var temporary=RenderTexture.GetTemporary(source.width,source.height,0);
                blur.SetVector("_Direction",new Vector4(1,0,0,0));blur.SetFloat("_ApplyTone",0);
                Graphics.Blit(source,temporary,blur);
                blur.SetVector("_Direction",new Vector4(0,1,0,0));blur.SetFloat("_ApplyTone",1);
                Graphics.Blit(temporary,background,blur);
                RenderTexture.ReleaseTemporary(temporary);
                return background;
            }
        }
        public static Material SpriteMaterial
        {
            get
            {
                if(spriteMaterial)return spriteMaterial;
                var shader=Resources.Load<Shader>("Storybook/SoftBackdrop");
                if(!shader)return null;
                spriteMaterial=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
                spriteMaterial.SetTexture("_Cached",SoftBackground);spriteMaterial.SetFloat("_UseCached",1);
                return spriteMaterial;
            }
        }
    }
}
