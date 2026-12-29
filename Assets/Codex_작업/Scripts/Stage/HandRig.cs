using UnityEngine;
using System;
namespace AMon
{
    // One v7 arm. Left arms use a mirrored mesh, so no bone ever needs a negative scale.
    public sealed class HandRig
    {
        readonly GameObject body;
        readonly Transform[] roots=new Transform[4],fingers=new Transform[MotionData.Fingers];
        readonly SkinnedMeshRenderer skin;
        readonly Mesh mirrored;
        public readonly Material material;
        static Quaternion Flip(Quaternion q)=>new Quaternion(q.x,-q.y,-q.z,q.w);
        public HandRig(string name,Transform parent,StageModels models,bool dealer,bool left,Material source,Color sleeve){
            body=new GameObject(name);body.transform.SetParent(parent,false);
            int n=models.bones.Length;
            var bones=new Transform[n];var pos=new Vector3[n];var rot=new Quaternion[n];
            for(int i=0;i<n;i++){
                pos[i]=models.restPosition[i];rot[i]=models.restRotation[i];
                if(left){pos[i].x=-pos[i].x;rot[i]=Flip(rot[i]);}
                string b=models.bones[i];
                int root=Array.IndexOf(new[]{"upper","fore","fore2","wrist"},b);
                bones[i]=new GameObject(b).transform;
                bones[i].SetParent(root>=0?body.transform:bones[models.parents[i]],false);
                if(root>=0)roots[root]=bones[i];
                else{
                    int p=models.parents[i];var inv=Quaternion.Inverse(rot[p]);
                    bones[i].localPosition=inv*(pos[i]-pos[p]);bones[i].localRotation=inv*rot[i];
                    if(b[0]=='f')fingers[(b[1]-'1')*3+b[2]-'1']=bones[i];
                }
            }
            var mesh=dealer?models.glove:models.arm;
            if(left)mesh=mirrored=Mirror(mesh,pos,rot);
            material=new Material(source){hideFlags=HideFlags.DontSave};material.SetColor("_Sleeve",sleeve);
            skin=body.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh=mesh;skin.bones=bones;skin.rootBone=roots[3];skin.sharedMaterial=material;
            skin.localBounds=new Bounds(Vector3.zero,Vector3.one*12);body.SetActive(false);
        }
        static Mesh Mirror(Mesh source,Vector3[] pos,Quaternion[] rot){
            var m=UnityEngine.Object.Instantiate(source);m.hideFlags=HideFlags.DontSave;m.name=source.name+"_L";
            Vector3[] Swap(Vector3[] v){for(int i=0;i<v.Length;i++)v[i].x=-v[i].x;return v;}
            m.vertices=Swap(m.vertices);m.normals=Swap(m.normals);
            var t=m.triangles;for(int i=0;i<t.Length;i+=3)(t[i],t[i+1])=(t[i+1],t[i]);m.triangles=t;
            var d=new Vector3[m.vertexCount];source.GetBlendShapeFrameVertices(0,0,d,null,null);
            m.ClearBlendShapes();m.AddBlendShapeFrame("elbow",100,Swap(d),null,null);
            var bind=new Matrix4x4[pos.Length];
            for(int i=0;i<pos.Length;i++)bind[i]=Matrix4x4.TRS(pos[i],rot[i],Vector3.one).inverse;
            m.bindposes=bind;return m;
        }
        public void Hide(){if(body.activeSelf)body.SetActive(false);}
        public void Pose(ArmTrack t,float frame,Vector3 shift=default,Quaternion? turn=null,Vector3 pivot=default){
            float f=frame-t.start;
            if(f<0||f>t.count-1+.01f){Hide();return;}
            int a=Mathf.Clamp((int)f,0,t.count-1),b=Mathf.Min(a+1,t.count-1);f=Mathf.Clamp01(f-a);
            if(!body.activeSelf)body.SetActive(true);
            for(int k=0;k<4;k++){var p=Pose3.Lerp(t.roots[a*4+k],t.roots[b*4+k],f);if(turn is Quaternion q){p.p=pivot+q*(p.p-pivot);p.q=q*p.q;}roots[k].SetPositionAndRotation(p.p+shift,p.q);}
            for(int k=0;k<MotionData.Fingers;k++)fingers[k].localRotation=Quaternion.Slerp(t.fingers[a*MotionData.Fingers+k],t.fingers[b*MotionData.Fingers+k],f);
            skin.SetBlendShapeWeight(0,Mathf.Lerp(t.crease[a],t.crease[b],f)*100);
        }
        public void Dispose(){UnityEngine.Object.Destroy(material);if(mirrored)UnityEngine.Object.Destroy(mirrored);if(body)UnityEngine.Object.Destroy(body);}
    }
}
