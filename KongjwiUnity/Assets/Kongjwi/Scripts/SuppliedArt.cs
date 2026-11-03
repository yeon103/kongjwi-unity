using System.Collections.Generic;
using UnityEngine;

namespace Kongjwi
{
    // Uses the supplied PNGs directly. No generated or repainted replacement art.
    public static class SuppliedArt
    {
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        public static Texture2D Texture(string name)
        {
            if (!textures.TryGetValue(name, out var texture)) { texture = Resources.Load<Texture2D>("UserArt/" + name); textures[name] = texture; }
            return texture;
        }
        public static Sprite Sprite(string name)
        {
            if (sprites.TryGetValue(name, out var result)) return result;
            var t = Texture(name); if (!t) return null;
            int x0=t.width,y0=t.height,x1=0,y1=0;
            var pixels=t.GetPixels32();
            for(int y=0;y<t.height;y++) for(int x=0;x<t.width;x++)
                if(pixels[y*t.width+x].a>12) { x0=Mathf.Min(x0,x);y0=Mathf.Min(y0,y);x1=Mathf.Max(x1,x);y1=Mathf.Max(y1,y); }
            result=UnityEngine.Sprite.Create(t,new Rect(x0,y0,x1-x0+1,y1-y0+1),new Vector2(.5f,.5f),100);
            sprites[name]=result;return result;
        }
        public static void Fit(SpriteRenderer renderer, string name)
        {
            var size=renderer.bounds.size; var s=Sprite(name); if(!s)return;
            renderer.sprite=s;renderer.color=Color.white;
            var parent=renderer.transform.parent;
            var pscale=parent?parent.lossyScale:Vector3.one;
            renderer.transform.localScale=new Vector3(size.x/s.bounds.size.x/Mathf.Abs(pscale.x),size.y/s.bounds.size.y/Mathf.Abs(pscale.y),1);
        }
        public static void Apply(BalanceCharacter character, GameObject environment)
        {
            if(Texture("Character") && !character.GetComponent<UserCharacterArt>()) character.gameObject.AddComponent<UserCharacterArt>().character=character;
            foreach(var toad in environment.GetComponentsInChildren<ToadObstacle>())
            {
                foreach(var sr in toad.GetComponentsInChildren<SpriteRenderer>())sr.enabled=false;
                var go=new GameObject("Supplied toad art");go.transform.SetParent(toad.transform,false);
                var view=go.AddComponent<SpriteRenderer>();view.sprite=Sprite("ToadIdle");view.sortingOrder=5;
                if(view.sprite)go.transform.localScale=Vector3.one*(.65f/view.sprite.bounds.size.x);
                toad.art=view;
            }
            foreach(var sr in environment.GetComponentsInChildren<SpriteRenderer>())
            {
                if(sr.name.StartsWith("Stone"))Fit(sr,"Rock");
                else if(sr.name=="Earth")Fit(sr,"Ground");
                else if(sr.name.StartsWith("Ramp") || sr.name=="Gentle slope")Fit(sr,"Slope");
            }
        }
    }
    public sealed class UserCharacterArt : MonoBehaviour
    {
        public BalanceCharacter character;
        readonly Mesh[] meshes=new Mesh[2]; readonly GameObject[] legs=new GameObject[2];
        Material material; Sprite torsoSprite;
        Material markerMaterial;
        Transform torsoTransform;
        readonly LineRenderer[] footRings = new LineRenderer[2], targetRings = new LineRenderer[2];
        [Range(0, .08f)] public float landingDip = .035f;
        public Color leftFootColor = new Color(.13f, .53f, .64f);
        public Color rightFootColor = new Color(.87f, .48f, .23f);
        void Start()
        {
            foreach(var sr in character.GetComponentsInChildren<SpriteRenderer>())sr.enabled=false;
            character.visual.leftLeg.enabled=character.visual.rightLeg.enabled=false;
            foreach(var foot in new[]{character.leftFoot,character.rightFoot})foreach(var sr in foot.GetComponentsInChildren<SpriteRenderer>())sr.enabled=false;
            var t=SuppliedArt.Texture("Character");
            torsoSprite=UnityEngine.Sprite.Create(t,new Rect(0,t.height-1140,t.width,1140),new Vector2(.5f,0),500);
            var torso=new GameObject("Supplied Kongjwi upper body");torso.transform.SetParent(transform,false);torso.transform.localPosition=new Vector3(0,-.65f,0);
            torsoTransform = torso.transform;
            var view=torso.AddComponent<SpriteRenderer>();view.sprite=torsoSprite;view.sortingOrder=12;
            material=new Material(Shader.Find("Sprites/Default"));material.mainTexture=t;
            markerMaterial = new Material(Shader.Find("Sprites/Default"));
            for(int i=0;i<2;i++)
            {
                legs[i]=new GameObject(i==0?"Supplied left leg":"Supplied right leg");
                legs[i].transform.SetParent(transform,false);
                meshes[i]=new Mesh();legs[i].AddComponent<MeshFilter>().sharedMesh=meshes[i];
                var r=legs[i].AddComponent<MeshRenderer>();r.sharedMaterial=material;r.sortingOrder=10+i;
                footRings[i] = MakeRing("Foot contact " + i);
                targetRings[i] = MakeRing("Planned landing " + i);
            }
        }
        void LateUpdate()
        {
            if(meshes[0]==null)return;
            Draw(0,character.leftFoot.transform.position);Draw(1,character.rightFoot.transform.position);
            float age = Time.time - Mathf.Max(character.leftFoot.LandedAt, character.rightFoot.LandedAt);
            float dip = age < .22f ? Mathf.Sin(Mathf.Clamp01(age / .22f) * Mathf.PI) * landingDip : 0;
            torsoTransform.localPosition = new Vector3(0, -.65f - dip, 0);
            DrawFootFeedback(0, character.leftFoot, leftFootColor);
            DrawFootFeedback(1, character.rightFoot, rightFootColor);
        }
        LineRenderer MakeRing(string label)
        {
            var go = new GameObject(label); go.transform.SetParent(transform, false);
            var line = go.AddComponent<LineRenderer>(); line.sharedMaterial = markerMaterial;
            line.useWorldSpace = true; line.loop = true; line.positionCount = 24;
            line.startWidth = line.endWidth = .035f; line.sortingOrder = 4;
            return line;
        }
        void Ring(LineRenderer line, Vector2 at, float width, Color color)
        {
            line.startColor = line.endColor = color;
            for(int i=0;i<24;i++) { float a=i*Mathf.PI*2/24; line.SetPosition(i,new Vector3(at.x+Mathf.Cos(a)*width*.5f,at.y+Mathf.Sin(a)*.035f,-.1f)); }
        }
        void DrawFootFeedback(int side, FootMotor foot, Color color)
        {
            bool playing = character.session.State == SessionState.Playing;
            footRings[side].enabled = playing && foot.Grounded;
            targetRings[side].enabled = playing && foot.Swinging;
            float age = Time.time - foot.LandedAt;
            float pulse = age < .25f ? 1 - Mathf.Clamp01(age/.25f) : 0;
            var contactColor = color; contactColor.a = .6f + pulse*.35f;
            Ring(footRings[side], foot.body.position + Vector2.down*.09f, .42f + pulse*.18f, contactColor);
            var targetColor = color; targetColor.a = .45f + Mathf.Sin(Time.time*9)*.12f;
            Ring(targetRings[side], foot.Target + Vector2.down*.09f, .42f, targetColor);
        }
        void Draw(int side,Vector2 foot)
        {
            Vector2 hip=character.Hip+(Vector2)transform.right*(side==0?-.12f:.12f);
            var delta=foot-hip;float length=delta.magnitude;
            // Both knees bend forward. Opposite knee directions caused the old broken-waist silhouette.
            var knee=(hip+foot)*.5f+Vector2.right*Mathf.Sqrt(Mathf.Max(0,.72f*.72f-length*length*.25f))*.55f;
            Vector2[] centers={hip,knee,Vector2.Lerp(knee,foot,.8f),foot+Vector2.down*.1f};
            float[] widths={.21f,.19f,.18f,.27f};
            Vector2[] source=side==0?new[]{new Vector2(280,1120),new Vector2(260,1245),new Vector2(155,1435),new Vector2(140,1565)}:new[]{new Vector2(435,1135),new Vector2(460,1290),new Vector2(473,1475),new Vector2(490,1565)};
            float[] sourceWidths=side==0?new[]{90f,80,90,100}:new[]{95f,80,95,105};
            var v=new Vector3[8];var uv=new Vector2[8];var tri=new int[18];
            var t=SuppliedArt.Texture("Character");
            for(int i=0;i<4;i++)for(int j=0;j<2;j++)
            {
                v[i*2+j]=transform.InverseTransformPoint(centers[i]+Vector2.right*(j-.5f)*widths[i]);
                uv[i*2+j]=new Vector2((source[i].x+j*sourceWidths[i])/t.width,1-source[i].y/t.height);
            }
            for(int i=0;i<3;i++){int b=i*6,n=i*2;tri[b]=n;tri[b+1]=n+2;tri[b+2]=n+1;tri[b+3]=n+1;tri[b+4]=n+2;tri[b+5]=n+3;}
            meshes[side].vertices=v;meshes[side].uv=uv;meshes[side].triangles=tri;meshes[side].RecalculateBounds();
        }
        void OnDestroy(){foreach(var m in meshes)if(m)Destroy(m);if(material)Destroy(material);if(markerMaterial)Destroy(markerMaterial);if(torsoSprite)Destroy(torsoSprite);}
    }
}
