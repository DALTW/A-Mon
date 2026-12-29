using UnityEngine;
using System.Collections.Generic;
namespace AMon
{
    // Orthographic 3D table, with screen positions expressed on a 1600 x 900 design grid.
    public sealed class CasinoTable
    {
        readonly Transform root;
        readonly Material felt,floor;
        readonly List<GameObject> chips=new List<GameObject>();
        readonly List<Object> owned=new List<Object>();
        readonly Shader shader;
        readonly Camera cam;
        Material Paint(Color c,Texture t=null){
            var m=new Material(shader);owned.Add(m);
            m.SetColor("_BaseColor",c);if(t)m.SetTexture("_BaseMap",t);
            m.SetFloat("_Cull",0);return m;
        }
        GameObject Disc(string name,float x,float y,float z,float rx,float ry,Material mat,Transform parent=null){
            const int n=144;
            var v=new Vector3[n+1];var uv=new Vector2[n+1];var tri=new int[3*n];
            uv[0]=new Vector2(.5f,.5f);
            for(int i=0;i<n;i++){
                float a=i*Mathf.PI*2/n,dx=Mathf.Cos(a),dy=Mathf.Sin(a);
                v[i+1]=new Vector3(dx*rx,dy*ry,0);
                uv[i+1]=new Vector2(.5f+dx*.5f,.5f+dy*.5f);
                tri[i*3+1]=1+(i+1)%n;tri[i*3+2]=i+1;
            }
            var mesh=new Mesh{vertices=v,uv=uv,triangles=tri};owned.Add(mesh);
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(parent?parent:root,false);go.transform.localPosition=new Vector3(x,y,z);
            go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=mat;
            return go;
        }
        public CasinoTable(Camera camera,Shader surface){
            cam=camera;shader=surface;cam.orthographic=true;cam.nearClipPlane=1;cam.farClipPlane=3000;
            cam.transform.SetPositionAndRotation(new Vector3(0,0,-1600),Quaternion.identity);
            cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.03f,.02f,.05f);
            root=new GameObject("Casino • Table").transform;
            floor=Paint(Color.white);felt=Paint(Color.white);
            Disc("Marble",0,0,50,1180,685,floor);
            var edge=Paint(new Color(.105f,.063f,.08f));var gold=Paint(new Color(.81f,.585f,.31f));
            Disc("Underside",0,-33,27,732,376,Paint(new Color(.04f,.018f,.03f)));
            Disc("Brass",0,-11,24,730,379,gold);
            Disc("Leather",0,-10,21,727,376,edge);
            Disc("Stitch",0,-10,18,710,360,Paint(new Color(.37f,.215f,.147f)));
            Disc("Padding",0,-10,15,708,358,edge);
            Disc("Gold trim",0,-10,12,682,339,gold);
            Disc("Velvet",0,-10,9,678,335,felt);
            var ivory=Paint(new Color(1,.89f,.62f));var red=Paint(new Color(.58f,.078f,.13f));
            for(int i=0;i<18;i++){
                int k=i%6;var c=Disc("Chip", -128+42*(i/6),125+5*k,-8-3*k,19,12,edge);
                Disc("Rim",0,2,-1,19,12,i<6?red:gold,c.transform);
                Disc("Face",0,2,-2,13,8,ivory,c.transform);
                Disc("Inlay",0,2,-2.5f,9,5,i<6?red:edge,c.transform);
                chips.Add(c);
            }
        }
        public void Set(State s,Art art,Layout layout){
            cam.orthographicSize=Mathf.Max(450,800/cam.aspect);
            root.gameObject.SetActive(s!=null);
            if(s==null)return;
            int t=s.theme;
            felt.SetTexture("_BaseMap",art.felt[t]);floor.SetTexture("_BaseMap",art.floor[t]);
            felt.SetColor("_BaseColor",Color.white*layout.feltLight);
            floor.SetColor("_BaseColor",Color.white*layout.floorLight);
            root.localScale=new Vector3(layout.tableScale,layout.tableScale,1);
            for(int i=0;i<chips.Count;i++)chips[i].SetActive(i<Mathf.Clamp(2+s.pot/3,1,18));
        }
        public void Dispose(){foreach(var o in owned)Object.Destroy(o);if(root)Object.Destroy(root.gameObject);}
    }
}
