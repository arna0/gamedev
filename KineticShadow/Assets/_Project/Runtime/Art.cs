using UnityEngine;

namespace KineticShadow.Escape
{
    // The same small geometry library drives the rig, world silhouettes and FX.
    public sealed class Art : MonoBehaviour
    {
        public static Transform Node(Transform parent, string label, float x=0, float y=0)
        {
            var t = new GameObject(label).transform;
            t.SetParent(parent, false);
            t.localPosition = new Vector3(x,y,0);
            return t;
        }

        public static SpriteRenderer Shape(Transform parent, Sprite shape, float x, float y,
            float width, float height, Color color, int order, float angle=0, Material material=null)
        {
            var t = Node(parent, "Silhouette", x, y);
            t.localScale = new Vector3(width,height,1);
            t.localRotation = Quaternion.Euler(0,0,angle);
            var r = t.gameObject.AddComponent<SpriteRenderer>();
            r.sprite = shape;
            r.color = color;
            r.sortingOrder = order;
            if (material) r.sharedMaterial = material;
            return r;
        }

        public Sprite box, oval, taper, glow, beam;
        public Texture2D soft;
        public Material streak;
        public static Color Ink => Color.black;
        public static Color Signal => new(1f,.18f,.34f);
        public static Color NeonPurple => new(.76f,.26f,1f);
        public static Color NeonLavender => new(.89f,.70f,1f);
        public static Color DeepInk => new(.035f,.022f,.06f);
        public static Color Grey(float v) => new(v*.84f,v*.76f,v);
        public void Init(Material unlit)
        {
            soft = new Texture2D(128,128,TextureFormat.RGBA32,false);
            soft.wrapMode = TextureWrapMode.Clamp;
            for (int y=0;y<128;y++)
            for (int x=0;x<128;x++)
            {
                float d = new Vector2(x-63.5f,y-63.5f).magnitude/64;
                soft.SetPixel(x,y,new Color(1,1,1,Mathf.Pow(Mathf.Clamp01(1-d),2)));
            }
            soft.Apply();
            glow = Sprite.Create(soft,new Rect(0,0,128,128),Vector2.one*.5f,128,0,SpriteMeshType.FullRect);
            box = Polygon(new[]{new Vector2(0,0),new Vector2(0,1),Vector2.one,Vector2.right});
            beam = Polygon(new[]{new Vector2(.48f,0),Vector2.up,Vector2.one,new Vector2(.52f,0)});
            taper = Polygon(new[]{new Vector2(.26f,0),new Vector2(.07f,.43f),new Vector2(0,.82f),
                new Vector2(.18f,1),new Vector2(.82f,1),new Vector2(1,.82f),new Vector2(.92f,.48f),new Vector2(.74f,0)});
            Vector2[] circle = new Vector2[24];
            for(int i=0;i<circle.Length;i++)
            {
                float a = i*Mathf.PI/12;
                circle[i]= new Vector2(Mathf.Sin(a),Mathf.Cos(a))*.5f + Vector2.one*.5f;
            }
            oval = Polygon(circle);
            streak = new Material(unlit);
            streak.mainTexture = Texture2D.whiteTexture;
        }

        static Sprite Polygon(Vector2[] vertices)
        {
            // Rasterize the convex outline once. Runtime sprite geometry is
            // immutable on some player backends, including the web target.
            const int s=128;
            var texture=new Texture2D(s,s,TextureFormat.RGBA32,false);
            texture.wrapMode=TextureWrapMode.Clamp;
            var pixels=new Color32[s*s];
            for(int y=0;y<s;y++)
            for(int x=0;x<s;x++)
            {
                Vector2 p=new Vector2(x+.5f,y+.5f)/s;
                bool inside=true;
                for(int i=0;i<vertices.Length;i++)
                {
                    Vector2 a=vertices[i], edge=vertices[(i+1)%vertices.Length]-a;
                    if(edge.x*(p.y-a.y)>edge.y*(p.x-a.x)) { inside=false; break; }
                }
                pixels[y*s+x]=new Color32(255,255,255,inside?(byte)255:(byte)0);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false,true);
            return Sprite.Create(texture,new Rect(0,0,s,s),Vector2.one*.5f,s,0,SpriteMeshType.FullRect);
        }
        void OnDestroy()
        {
            foreach(var shape in new[]{box,oval,taper,beam}) if(shape) Destroy(shape.texture);
            Destroy(soft); Destroy(box); Destroy(oval); Destroy(taper);
            Destroy(glow); Destroy(beam); Destroy(streak);
        }
    }
}
