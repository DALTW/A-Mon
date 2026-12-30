using System;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Threading.Tasks;
using UnityEngine;

namespace AMon
{
    // Its message is shown to the player as it is.
    public sealed class RoomException : Exception{public RoomException(string text):base(text){}}
    // The host alone shuffles, validates moves and settles. Each peer gets a private view.
    public sealed class Room : IDisposable
    {
        [Serializable] public class Packet
        {
            public int id,count;
            public bool playing;
            public State view;
            public Stakes rules;
        }
        // One player reached through the relay, on a topic only that player and the host use.
        // Lines starting with ~ keep the link alive and repair a lost table state.
        class Peer
        {
            const float Ping=5,Silence=25;
            public readonly string topic;
            readonly Relay relay;readonly Seal seal;readonly bool host;
            readonly Queue<string> inbox=new Queue<string>();
            string last;int number;
            float heard=Time.realtimeSinceStartup,ping;
            public bool Met{get;private set;}
            public Peer(Relay relay,string topic,byte[] secret,bool host){
                this.relay=relay;this.topic=topic;this.host=host;seal=new Seal(secret,host);relay.Join(topic);
            }
            void Post(string text)=>relay.Send(topic,"x","",seal.Close(text));
            public void Write(string msg){
                if(host){last=msg;number++;Post(number+" "+msg);}
                else Post(msg);
            }
            public void Receive(string text){
                text=seal.Open(text);if(text==null)return;
                heard=Time.realtimeSinceStartup;inbox.Enqueue(text);
            }
            public void Read(Action<string> onLine){
                float now=Time.realtimeSinceStartup;
                while(inbox.Count>0){
                    string text=inbox.Dequeue();
                    if(text=="~bye")throw new System.IO.IOException();
                    if(host){
                        if(text=="~ping")Post("~pong "+number);
                        else if(text=="~again"){if(last!=null)Post(number+" "+last);}
                        else onLine(text);
                    }else if(text.StartsWith("~pong ")){
                        if(text.Substring(6)!=number.ToString())Post("~again");
                    }else{
                        int gap=text.IndexOf(' ');number=int.Parse(text.Substring(0,gap));Met=true;
                        onLine(text.Substring(gap+1));
                    }
                }
                if(now-heard>Silence)throw new System.IO.IOException();
                if(!host&&Met&&now>ping){ping=now+Ping;Post("~ping");}
            }
            public void Close(){Post("~bye");relay.Leave(topic);}
        }
        float deadline;
        readonly Peer[] seats=new Peer[4];
        const string Letters="ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        Relay relay;
        bool hosting;
        string lobby,visit,knock;
        float retry;
        Task<RSACryptoServiceProvider> keys;
        public bool Ready=>hosting?relay.Joined(lobby)&&keys.IsCompleted:Met;
        bool Met=>seats[0]!=null&&seats[0].Met;
        public bool Host=>hosting;
        public int Count=>1+seats.Skip(1).Count(p=>p!=null);
        public bool Human(int i)=>i==0||seats[i]!=null;
        public bool updated;
        public string address;
        static Relay Dial(string url,string key){
            if(string.IsNullOrWhiteSpace(url)||string.IsNullOrWhiteSpace(key))throw new RoomException("온라인 서버가 아직 설정되지 않았습니다.");
            return new Relay(url,key);
        }
        static string Hex(byte[] b)=>BitConverter.ToString(b).Replace("-","").ToLowerInvariant();
        public void Open(string url,string key){
            relay=Dial(url,key);hosting=true;
            address=new string(Seal.Random(6).Select(b=>Letters[b%Letters.Length]).ToArray());
            keys=Task.Run(()=>{var r=new RSACryptoServiceProvider(2048);r.ExportParameters(false);return r;});
            relay.Join(lobby="realtime:amon-"+address);
            deadline=Time.realtimeSinceStartup+15;
        }
        public void Join(string url,string key,string code){
            code=(code??"").Trim().ToUpperInvariant();
            if(code.Length!=6||code.Any(c=>Letters.IndexOf(c)<0))throw new RoomException("방 코드 6자리를 확인하세요.");
            relay=Dial(url,key);address=code;visit=Hex(Seal.Random(8));
            relay.Join(lobby="realtime:amon-"+code);
            deadline=Time.realtimeSinceStartup+15;
        }
        // Meeting a room: "hi" asks for the host's public key, "key" brings it, and "join" returns
        // a fresh secret and a private topic that only the host can read. "no" refuses.
        void Greet(string topic,Relay.Note m,Table game){
            var peer=seats.FirstOrDefault(p=>p?.topic==topic);
            if(peer!=null){if(m.k=="x")peer.Receive(m.d);return;}
            if(topic!=lobby)return;
            if(hosting){
                if(!keys.IsCompleted||m.n==null||m.n.Length!=16||!m.n.All(Uri.IsHexDigit))return;
                if(m.k!="hi"&&m.k!="join")return;
                string own="realtime:amon-"+address+"-"+m.n;
                if(seats.Any(p=>p?.topic==own)){if(m.k=="join")updated=true;return;}
                if(game!=null||Count==4){relay.Send(lobby,"no",m.n,game!=null?"playing":"full");return;}
                if(m.k=="hi"){
                    var k=keys.Result.ExportParameters(false);
                    relay.Send(lobby,"key",m.n,Convert.ToBase64String(k.Exponent)+"."+Convert.ToBase64String(k.Modulus));
                }else{
                    byte[] secret;
                    try{secret=keys.Result.Decrypt(Convert.FromBase64String(m.d),true);}catch(Exception){return;}
                    if(secret.Length!=32)return;
                    seats[Array.FindIndex(seats,1,p=>p==null)]=new Peer(relay,own,secret,true);updated=true;
                }
            }else if(m.n==visit&&!Met){
                if(m.k=="no")throw new RoomException(m.d=="full"?"방이 가득 찼습니다.":"이미 게임이 시작된 방입니다.");
                if(m.k!="key"||knock!=null)return;
                var part=m.d.Split('.');var secret=Seal.Random(32);
                using(var rsa=new RSACryptoServiceProvider()){
                    rsa.ImportParameters(new RSAParameters{Exponent=Convert.FromBase64String(part[0]),Modulus=Convert.FromBase64String(part[1])});
                    knock=Convert.ToBase64String(rsa.Encrypt(secret,true));
                }
                seats[0]=new Peer(relay,lobby+"-"+visit,secret,false);retry=0;
            }
        }
        void Connect(Table game){
            relay.Tick((topic,m)=>Greet(topic,m,game));
            float now=Time.realtimeSinceStartup;
            if(Ready){if(!hosting&&lobby!=null){relay.Leave(lobby);lobby=null;}deadline=float.MaxValue;return;}
            if(now>deadline){
                if(!string.IsNullOrEmpty(relay.Fault))Debug.LogWarning("A-Mon online: "+relay.Fault);
                throw new RoomException(!relay.Joined(lobby)?"온라인 서버에 연결할 수 없습니다. 인터넷 연결이나 서버 상태를 확인하세요.":"방을 찾을 수 없습니다. 방 코드를 확인하세요.");
            }
            if(hosting||now<retry||!relay.Joined(lobby))return;
            if(knock==null){relay.Send(lobby,"hi",visit,"");retry=now+2;}
            else if(relay.Joined(seats[0].topic)){relay.Send(lobby,"join",visit,knock);retry=now+2;}
        }
        public void Send(State view,string cmd,int amount){
            seats[0]?.Write(view.round+" "+(int)view.step+" "+view.revision+" "+cmd+" "+amount);
        }
        public void Broadcast(Table game,Stakes rules){
            updated=false;
            for(int i=1;i<4;i++)if(seats[i]!=null){
                var msg=new Packet{id=i,count=Count,playing=game!=null,view=game?.s.View(i),rules=rules};
                try{seats[i].Write(JsonUtility.ToJson(msg));}
                catch(Exception){Drop(i,game);}
            }
        }
        void Drop(int i,Table game){
            seats[i]?.Close();seats[i]=null;updated=true;
            if(game!=null)game.s.players[i].bot=true;
        }
        public void Tick(Table game,Action<Packet> receive){
            Connect(game);
            if(!Host){
                seats[0]?.Read(line=>{
                    var m=JsonUtility.FromJson<Packet>(line);
                    if(m==null||m.id<1||m.id>3||m.rules==null)throw new FormatException();
                    if(!m.playing)m.view=null;
                    else if(m.view?.players?.Length!=4 || m.view.players.Any(p=>p?.cards==null||p.cards.Length<2||p.cards.Length>3))
                        throw new FormatException();
                    receive(m);
                });
                return;
            }
            for(int i=1;i<4;i++)if(seats[i]!=null){
                try{
                    seats[i].Read(line=>{
                        if(game==null||line.Length>64)return;
                        var a=line.Split(' ');
                        if(a.Length==5&&a[0]==game.s.round.ToString()&&a[1]==((int)game.s.step).ToString()
                           &&(game.s.step<=Step.Gift||a[2]==game.s.revision.ToString())
                           &&int.TryParse(a[4],out int amount)&&game.Input(i,a[3],amount))updated=true;
                    });
                }catch(Exception){Drop(i,game);}
            }
        }
        public void Dispose(){
            foreach(var p in seats)p?.Close();
            relay?.Dispose();
            keys?.ContinueWith(t=>{if(t.Status==TaskStatus.RanToCompletion)t.Result.Dispose();});
        }
    }
}
