using System.Collections.Generic;
using UnityEngine;

namespace Kongjwi
{
    // Runtime art uses project PNGs; gameplay colliders are unchanged by artwork swaps.
    public static class SuppliedArt
    {
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        static Sprite tiledGround;
        public static Texture2D Texture(string name) => Resources.Load<Texture2D>("UserArt/" + name);
        // 짐마다 머리에 인 그림이 다른 콩쥐. 없으면 물동이 그림을 쓴다.
        static string CargoSuffix(CargoKind k) => k switch
        {
            CargoKind.Baby => "Baby", CargoKind.Eggs => "Eggs", CargoKind.Soup => "Soup", CargoKind.CrackedJar => "Cracked", _ => null,
        };
        public static bool HasCargoCharacter(CargoKind k) { var s = CargoSuffix(k); return s != null && Texture("Character" + s); }
        public static Texture2D CharacterFor(CargoKind k) { var s = CargoSuffix(k); var t = s != null ? Texture("Character" + s) : null; return t ? t : Texture("Character"); }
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
        public static void FitTerrain(SpriteRenderer renderer)
        {
            // Keep the source's pixel aspect and border thickness. Only the middle
            // repeats; stretching a whole platform makes every stone flat and wide.
            var texture = Texture("Ground");
            if (!texture || !renderer.sprite) return;
            if (!tiledGround)
                tiledGround = UnityEngine.Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                    new Vector2(.5f,.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(32,12,32,12));
            var scale = renderer.transform.localScale;
            Vector2 original = Vector2.Scale(renderer.sprite.bounds.size, new Vector2(Mathf.Abs(scale.x),Mathf.Abs(scale.y)));
            float height = Mathf.Max(original.y, .8f);
            float uniform = height / tiledGround.bounds.size.y;
            renderer.transform.localPosition += Vector3.down * ((height-original.y)*.5f);
            renderer.sprite = tiledGround;
            renderer.color = Color.white;
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.tileMode = SpriteTileMode.Continuous;
            renderer.size = new Vector2(original.x/uniform, tiledGround.bounds.size.y);
            renderer.transform.localScale = new Vector3(uniform,uniform,1);
        }
        public static void Apply(BalanceCharacter character, GameObject environment)
        {
            if(Texture("Character") && !character.GetComponent<UserCharacterArt>()) character.gameObject.AddComponent<UserCharacterArt>().character=character;
            ApplyScenery(environment);
        }
        // 땅·돌·두꺼비 그림만 바꾼다. 끝없는 길은 새 조각을 붙일 때마다 이것만 부른다.
        public static void ApplyScenery(GameObject environment)
        {
            foreach(var toad in environment.GetComponentsInChildren<ToadObstacle>())
            {
                if(toad.transform.Find("Supplied toad art"))continue;
                foreach(var sr in toad.GetComponentsInChildren<SpriteRenderer>())sr.enabled=false;
                var go=new GameObject("Supplied toad art");go.transform.SetParent(toad.transform,false);
                var view=go.AddComponent<SpriteRenderer>();view.sprite=Sprite("ToadIdle");view.sortingOrder=5;
                if(view.sprite)go.transform.localScale=Vector3.one*(.65f/view.sprite.bounds.size.x);
                toad.art=view;
            }
            foreach(var sr in environment.GetComponentsInChildren<SpriteRenderer>())
            {
                if(sr.name.StartsWith("Hill ") || sr.name=="Sun" || sr.name=="Grass")sr.enabled=false;
                else if(sr.drawMode==SpriteDrawMode.Tiled || (sr.sprite && sr.sprite==Sprite("Rock")))continue;
                else if(sr.name.StartsWith("Stone"))Fit(sr,"Rock");
                else if(sr.name=="Earth")FitTerrain(sr);
                else if(sr.name.StartsWith("Ramp") || sr.name=="Gentle slope")FitTerrain(sr);
            }
        }
    }
    public sealed class UserCharacterArt : MonoBehaviour
    {
        public BalanceCharacter character;
        readonly Mesh[] meshes=new Mesh[2]; readonly GameObject[] legs=new GameObject[2];
        Material material; Sprite torsoSprite;
        const int LegRows = 113;
        readonly Vector3[][] vertices = new Vector3[2][];
        readonly float[][] rowWidths = new float[2][];
        SpriteRenderer torsoView;
        Vector3 torsoRest, torsoScale;
        // Written each frame by GameFeel: jar tremble and landing squash on top of the rest pose.
        [System.NonSerialized] public Vector3 feelOffset;
        [System.NonSerialized] public Vector3 feelScale = Vector3.one;
        void Start()
        {
            foreach(var sr in character.GetComponentsInChildren<SpriteRenderer>())sr.enabled=false;
            character.visual.leftLeg.enabled=character.visual.rightLeg.enabled=false;
            foreach(var foot in new[]{character.leftFoot,character.rightFoot})foreach(var sr in foot.GetComponentsInChildren<SpriteRenderer>())sr.enabled=false;
            // 고른 옷 색으로 다시 칠한 그림(없으면 원본).
            var t=CostumeBaker.Current(SuppliedArt.CharacterFor(character.water?character.water.cargo:CargoKind.Water));
            float torsoHeight=t.height*(1140f/1599);
            torsoSprite=UnityEngine.Sprite.Create(t,new Rect(0,t.height-torsoHeight,t.width,torsoHeight),new Vector2(.5f,0),500*t.width/747f);
            var view=character.visual.artworkTorso;
            if(!view)
            {
                var torso=new GameObject("Supplied Kongjwi upper body");torso.transform.SetParent(transform,false);torso.transform.localPosition=new Vector3(0,-.65f,0);
                view=torso.AddComponent<SpriteRenderer>();view.sortingOrder=12;
            }
            view.sprite=torsoSprite;view.enabled=true;
            torsoView=view;torsoRest=view.transform.localPosition;torsoScale=view.transform.localScale;
            material=new Material(Shader.Find("Sprites/Default"));material.mainTexture=t;
            for(int i=0;i<2;i++)
            {
                var filter=i==0?character.visual.artworkLeftLeg:character.visual.artworkRightLeg;
                if(!filter)
                {
                    var node=new GameObject(i==0?"Supplied left leg":"Supplied right leg");
                    node.transform.SetParent(transform,false);
                    filter=node.AddComponent<MeshFilter>();
                    node.AddComponent<MeshRenderer>().sortingOrder=10+i;
                }
                legs[i]=filter.gameObject;
                meshes[i]=new Mesh();filter.sharedMesh=meshes[i];
                legs[i].GetComponent<MeshRenderer>().sharedMaterial=material;
                PrepareLeg(i,t);
            }
        }
        void PrepareLeg(int side, Texture2D texture)
        {
            vertices[side] = new Vector3[LegRows*2];
            rowWidths[side] = new float[LegRows];
            var uv = new Vector2[LegRows*2];
            var triangles = new int[(LegRows-1)*6];
            var pixels = texture.GetPixels32();
            int divider = Mathf.RoundToInt(texture.width*390f/747f);
            for (int row=0;row<LegRows;row++)
            {
                float referenceY = Mathf.Lerp(1142,1582,row/(float)(LegRows-1));
                int y = Mathf.Clamp(Mathf.RoundToInt((1-referenceY/1599f)*texture.height),0,texture.height-1);
                // Above the exposed legs, the skirt is a single alpha island.
                // Take the leg boundary just below it and tuck the seam behind the skirt.
                int scanY = Mathf.Min(y,Mathf.RoundToInt((1-1160f/1599f)*texture.height));
                int first = side==0 ? 0 : divider, last = side==0 ? divider : texture.width;
                int lo=last,hi=first;
                for(int x=first;x<last;x++)if(pixels[scanY*texture.width+x].a>128){lo=Mathf.Min(lo,x);hi=Mathf.Max(hi,x);}
                if(lo>=hi){lo=side==0?Mathf.RoundToInt(texture.width*.22f):Mathf.RoundToInt(texture.width*.65f);hi=lo+Mathf.RoundToInt(texture.width*.07f);}
                lo=Mathf.Max(first,lo-3);hi=Mathf.Min(last-1,hi+3);
                // Use the torso's exact horizontal pixel scale, including transparent padding.
                rowWidths[side][row]=(hi-lo)*747f/texture.width/500f;
                uv[row*2]=new Vector2(lo/(float)texture.width,1-referenceY/1599f);
                uv[row*2+1]=new Vector2(hi/(float)texture.width,1-referenceY/1599f);
                if(row==LegRows-1)continue;
                int n=row*2,b=row*6;
                triangles[b]=n;triangles[b+1]=n+2;triangles[b+2]=n+1;
                triangles[b+3]=n+1;triangles[b+4]=n+2;triangles[b+5]=n+3;
            }
            meshes[side].vertices=vertices[side];meshes[side].uv=uv;meshes[side].triangles=triangles;
        }
        void LateUpdate()
        {
            if(meshes[0]==null)return;
            if(torsoView && character.session)
            {
                float start=character.session.CryStartedAt;
                float sob=start>=0?Mathf.Abs(Mathf.Sin((Time.unscaledTime-start)*17f))*.045f:0;
                torsoView.transform.localPosition=torsoRest+Vector3.up*sob+feelOffset;
                torsoView.transform.localScale=Vector3.Scale(torsoScale,feelScale);
            }
            Draw(0,character.leftFoot.transform.position);Draw(1,character.rightFoot.transform.position);
        }
        void Draw(int side,Vector2 foot)
        {
            Vector2 hip=character.Hip+(Vector2)transform.right*(side==0?-.12f:.12f);
            SolveLeg(hip, foot, character.visual.artworkLegSegmentLength, out var knee, out foot);
            Vector2 ankle=foot+Vector2.up*.12f;
            for(int i=0;i<LegRows;i++)
            {
                float t=i/(float)(LegRows-1);
                // Dense cross sections follow the limb perpendicular to its direction.
                // The boot remains upright and keeps its original height instead of stretching.
                Vector2 center,tangent;
                if(t<.34f){center=Vector2.Lerp(hip,knee,t/.34f);tangent=knee-hip;}
                else if(t<.76f){center=Vector2.Lerp(knee,ankle,(t-.34f)/.42f);tangent=ankle-knee;}
                else{center=Vector2.Lerp(ankle,foot-Vector2.up*.09f,(t-.76f)/.24f);tangent=Vector2.down;}
                Vector2 across=tangent.sqrMagnitude>.000001f?new Vector2(-tangent.y,tangent.x).normalized:Vector2.right;
                for(int j=0;j<2;j++)
                    vertices[side][i*2+j]=legs[side].transform.InverseTransformPoint(center+across*(j-.5f)*rowWidths[side][i]);
            }
            meshes[side].vertices=vertices[side];meshes[side].RecalculateBounds();
        }
        public static void SolveLeg(Vector2 hip, Vector2 target, float segment, out Vector2 knee, out Vector2 ankle)
        {
            Vector2 delta=target-hip;
            Vector2 direction=delta.sqrMagnitude>.000001f?delta.normalized:Vector2.down;
            float distance=Mathf.Min(delta.magnitude, segment*2);
            ankle=hip+direction*distance;
            // This is a side-view drawing: forcing both segments to stay fully extended
            // when the foot comes close makes the knee jut out like a right angle.
            Vector2 normal=new Vector2(-direction.y,direction.x);
            float availableBend=Mathf.Sqrt(Mathf.Max(0,segment*segment-distance*distance*.25f));
            float softBend=Mathf.Min(availableBend,distance*.16f,segment*.18f);
            float facing=Mathf.Clamp(-direction.y*2f,-1f,1f);
            knee=(hip+ankle)*.5f+normal*(softBend*facing);
        }
        void OnDestroy(){foreach(var m in meshes)if(m)Destroy(m);if(material)Destroy(material);if(torsoSprite)Destroy(torsoSprite);}
    }
}
