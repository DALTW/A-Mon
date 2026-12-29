using UnityEngine;
namespace AMon
{
    // A bendable two-sided playing card. The rounded outline and coloured rim live in the shader.
    public sealed class CardView
    {
        public const int Columns=17;
        public const float Width=.66f,Height=.88f;
        public static float Column(int k)=>(k/(Columns-1f)-.5f)*Width;
        public readonly GameObject body;
        public readonly Material skin;
        public int id=-1;
        readonly Mesh mesh;
        readonly Vector3[] points=new Vector3[Columns*2],normals=new Vector3[Columns*2];
        bool flat;
        static readonly int Front=Shader.PropertyToID("_BaseMap"),Rim=Shader.PropertyToID("_Rim"),Halo=Shader.PropertyToID("_Halo"),Light=Shader.PropertyToID("_Light"),
            Turn=Shader.PropertyToID("_Turn"),Slot=Shader.PropertyToID("_Slot"),Size=Shader.PropertyToID("_Size"),RimGlow=Shader.PropertyToID("_RimGlow");
        public CardView(string name,Transform parent,Material source){
            body=new GameObject(name);body.transform.SetParent(parent,false);
            skin=new Material(source){hideFlags=HideFlags.DontSave};
            mesh=new Mesh{name=name,hideFlags=HideFlags.DontSave};mesh.MarkDynamic();
            var uv=new Vector2[Columns*2];var tri=new int[(Columns-1)*6];
            for(int k=0;k<Columns;k++){uv[k*2]=new Vector2(k/(Columns-1f),0);uv[k*2+1]=new Vector2(k/(Columns-1f),1);}
            for(int k=0;k<Columns-1;k++){int t=k*6,v=k*2;tri[t]=v;tri[t+1]=v+1;tri[t+2]=v+2;tri[t+3]=v+2;tri[t+4]=v+1;tri[t+5]=v+3;}
            Shape(null);mesh.uv=uv;mesh.triangles=tri;
            mesh.bounds=new Bounds(Vector3.zero,Vector3.one*1.4f);
            body.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=body.AddComponent<MeshRenderer>();r.sharedMaterial=skin;body.SetActive(false);
        }
        void Shape(Vector2[] bend){
            if(bend==null&&flat)return;
            flat=bend==null;
            for(int k=0;k<Columns;k++){
                var c=bend==null?new Vector2(Column(k),0):bend[k];
                points[k*2]=new Vector3(c.x,c.y,-Height/2);points[k*2+1]=new Vector3(c.x,c.y,Height/2);
                Vector2 d=bend==null?Vector2.right:bend[Mathf.Min(k+1,Columns-1)]-bend[Mathf.Max(k-1,0)];
                normals[k*2]=normals[k*2+1]=new Vector3(-d.y,d.x,0).normalized;
            }
            mesh.vertices=points;mesh.normals=normals;
        }
        public bool Shown{get=>body.activeSelf;set{if(body.activeSelf!=value)body.SetActive(value);}}
        public void Place(in Pose3 pose,Vector2[] bend=null){
            body.transform.SetPositionAndRotation(pose.p,pose.q);Shape(bend);Shown=true;
        }
        public void Face(int card,Texture art){id=card;if(art)skin.SetTexture(Front,art);}
        public void Edge(Color c){skin.SetColor(Rim,c);}
        public void Focus(float v){skin.SetFloat(Halo,v);}
        public void Dim(bool on){skin.SetFloat(Light,on?.3f:.62f);skin.SetFloat(RimGlow,on?.12f:.45f);}
        public void Rotate(bool on){skin.SetFloat(Turn,on?1:0);}
        public void Empty(Color rim,Vector4 size){skin.SetFloat(Slot,1);skin.SetColor(Rim,rim);skin.SetVector(Size,size);body.transform.localScale=new Vector3(size.x/Width,1,size.y/Height);body.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}
        public void Dispose(){Object.Destroy(mesh);Object.Destroy(skin);if(body)Object.Destroy(body);}
    }
}
