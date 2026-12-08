using UnityEngine;
namespace Kongjwi
{
    [ExecuteAlways]
    public sealed class StorybookBackdrop:MonoBehaviour
    {
        public Camera view;
        public SpriteRenderer artwork;
        [Range(-.4f,.4f)] public float verticalOffset;
        void LateUpdate()
        {
            if(!view || !artwork || !artwork.sprite)return;
            var softened=StorybookPresentation.SpriteMaterial;
            if(softened && artwork.sharedMaterial!=softened)artwork.sharedMaterial=softened;
            float height=view.orthographicSize*2;
            float width=height*view.aspect;
            var size=artwork.sprite.bounds.size;
            // Cover the view without stretching the illustration.
            float scale=Mathf.Max(width/size.x,height/size.y);
            artwork.transform.localPosition=new Vector3(0,height*verticalOffset,16);
            artwork.transform.localScale=new Vector3(scale,scale,1);
        }
    }
}
