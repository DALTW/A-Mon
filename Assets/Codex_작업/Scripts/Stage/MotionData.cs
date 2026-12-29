using UnityEngine;
using System.IO;
using System.Text;
using System.Collections.Generic;
namespace AMon
{
    public struct Pose3
    {
        public Vector3 p;public Quaternion q;
        public Pose3(Vector3 pos,Quaternion rot){p=pos;q=rot;}
        public static Pose3 Lerp(in Pose3 a,in Pose3 b,float t)=>new Pose3(Vector3.LerpUnclamped(a.p,b.p,t),Quaternion.SlerpUnclamped(a.q,b.q,t));
    }
    public struct Shot {public Vector3 pos,forward,up;public float lens;}
    public sealed class ArmTrack
    {
        public int seat,start,count;       // seat 4 is the dealer
        public bool left;
        public Pose3[] roots;              // upper arm, forearm, lower forearm, wrist
        public Quaternion[] fingers;
        public float[] crease;
    }
    public sealed class CardTrack
    {
        public string id;public int start,count;
        public Pose3[] pose;public Vector2[][] bend;
        public Pose3 At(float frame,Vector2[] buffer,out bool bent){
            float f=Mathf.Clamp(frame-start,0,count-1);int i=Mathf.Min((int)f,Mathf.Max(0,count-2)),j=Mathf.Min(i+1,count-1);f-=i;
            bent=bend[i]!=null||bend[j]!=null;
            if(bent)for(int k=0;k<CardView.Columns;k++){
                var flat=new Vector2(CardView.Column(k),0);
                buffer[k]=Vector2.Lerp(bend[i]!=null?bend[i][k]:flat,bend[j]!=null?bend[j][k]:flat,f);
            }
            return Pose3.Lerp(pose[i],pose[j],f);
        }
    }
    public sealed class Clip
    {
        public string name;public int frames,chips;public float release;
        public Shot[] camera;public ArmTrack[] arms;public CardTrack[] cards;public Pose3[] chip;
        public float Length=>(frames-1)/MotionData.Rate;
        public CardTrack Card(string id){foreach(var c in cards)if(c.id==id)return c;return null;}
        public Pose3 Chip(int i,float frame){
            int a=Mathf.Clamp((int)frame,0,frames-1),b=Mathf.Min(a+1,frames-1);
            return Pose3.Lerp(chip[a*chips+i],chip[b*chips+i],Mathf.Clamp01(frame-a));
        }
        public Shot View(float frame){
            int a=Mathf.Clamp((int)frame,0,frames-1),b=Mathf.Min(a+1,frames-1);
            var x=camera[a];var y=camera[b];
            if((x.pos-y.pos).sqrMagnitude>.8f)return x;   // hard cut inside the clip
            float t=Mathf.Clamp01(frame-a);
            return new Shot{pos=Vector3.Lerp(x.pos,y.pos,t),forward=Vector3.Slerp(x.forward,y.forward,t),up=Vector3.Slerp(x.up,y.up,t),lens=Mathf.Lerp(x.lens,y.lens,t)};
        }
    }
    // Reads the motions recorded from the v11 film: hands, cards, chips and camera at 30 frames per second.
    public sealed class MotionData
    {
        public const float Rate=30;
        public const int Fingers=15;
        readonly Dictionary<string,Clip> clips=new Dictionary<string,Clip>();
        public Clip this[string name]=>clips[name];
        public bool Has(string name)=>clips.ContainsKey(name);
        public IEnumerable<string> Names=>clips.Keys;
        public MotionData(byte[] data){
            using var r=new BinaryReader(new MemoryStream(data),Encoding.UTF8);
            if(Encoding.ASCII.GetString(r.ReadBytes(4))!="AMV3")throw new InvalidDataException("A-Mon motion file");
            int n=r.ReadInt32();r.ReadInt32();r.ReadInt32();
            while(n-->0){var c=Read(r);clips.Add(c.name,c);}
        }
        static string Name(BinaryReader r)=>Encoding.UTF8.GetString(r.ReadBytes(r.ReadByte()));
        static Vector3 Vec(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        static Quaternion Rot(BinaryReader r)=>new Quaternion(r.ReadInt16()/32767f,r.ReadInt16()/32767f,r.ReadInt16()/32767f,r.ReadInt16()/32767f).normalized;
        static Clip Read(BinaryReader r){
            var c=new Clip{name=Name(r),frames=r.ReadInt32()};
            c.camera=new Shot[c.frames];
            for(int i=0;i<c.frames;i++)c.camera[i]=new Shot{pos=Vec(r),forward=Vec(r),up=Vec(r),lens=r.ReadSingle()};
            c.arms=new ArmTrack[r.ReadInt32()];
            for(int a=0;a<c.arms.Length;a++){
                string key=Name(r);var t=c.arms[a]=new ArmTrack{seat=key.EndsWith("D")?4:key[key.Length-1]-'0',left=r.ReadBoolean(),start=r.ReadInt32(),count=r.ReadInt32()};
                t.roots=new Pose3[t.count*4];t.fingers=new Quaternion[t.count*Fingers];t.crease=new float[t.count];
                for(int i=0;i<t.count;i++){
                    for(int k=0;k<4;k++)t.roots[i*4+k]=new Pose3(Vec(r),Rot(r));
                    for(int k=0;k<Fingers;k++)t.fingers[i*Fingers+k]=Rot(r);
                    t.crease[i]=r.ReadSingle();
                }
            }
            c.cards=new CardTrack[r.ReadInt32()];
            for(int a=0;a<c.cards.Length;a++){
                var t=c.cards[a]=new CardTrack{id=Name(r),start=r.ReadInt32(),count=r.ReadInt32()};
                t.pose=new Pose3[t.count];t.bend=new Vector2[t.count][];
                for(int i=0;i<t.count;i++){
                    t.pose[i]=new Pose3(Vec(r),Rot(r));
                    if(!r.ReadBoolean())continue;
                    t.bend[i]=new Vector2[CardView.Columns];
                    for(int k=0;k<CardView.Columns;k++)t.bend[i][k]=new Vector2(r.ReadSingle(),r.ReadSingle());
                }
            }
            c.chips=r.ReadInt32();c.chip=new Pose3[c.chips*c.frames];
            for(int i=0;i<c.chip.Length;i++)c.chip[i]=new Pose3(Vec(r),Rot(r));
            c.release=r.ReadSingle();return c;
        }
    }
}
