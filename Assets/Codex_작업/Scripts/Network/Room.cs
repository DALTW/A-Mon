using System;
using System.Text;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using UnityEngine;

namespace AMon
{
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
        class Peer
        {
            public TcpClient socket;
            public byte[] buffer=new byte[32768];
            public int length;
            public Peer(TcpClient client){socket=client;socket.NoDelay=true;socket.SendTimeout=500;}
            public void Write(string msg){
                var b=Encoding.UTF8.GetBytes(msg+"\n");
                socket.GetStream().Write(b,0,b.Length);
            }
            public void Read(Action<string> onLine){
                var s=socket.Client;
                if(!s.Poll(0,SelectMode.SelectRead))return;
                int n=s.Receive(buffer,length,buffer.Length-length,SocketFlags.None);
                if(n==0)throw new System.IO.IOException();
                length+=n;int start=0;
                for(int i=0;i<length;i++)if(buffer[i]==10){
                    onLine(Encoding.UTF8.GetString(buffer,start,i-start));start=i+1;
                }
                Array.Copy(buffer,start,buffer,0,length-start);
                length-=start;
                if(length==buffer.Length)throw new System.IO.IOException();
            }
        }
        TcpListener server;
        TcpClient pending;
        Task connecting;
        float deadline;
        readonly Peer[] seats=new Peer[4];
        public bool Host=>server!=null;
        public int Count=>1+seats.Skip(1).Count(p=>p!=null);
        public bool Human(int i)=>i==0||seats[i]!=null;
        public bool updated;
        public string address;
        public void Open(int port){
            server=new TcpListener(IPAddress.Any,port);server.Start(4);
            address=string.Join(" / ",Dns.GetHostAddresses(Dns.GetHostName())
              .Where(ip=>ip.AddressFamily==AddressFamily.InterNetwork&&!IPAddress.IsLoopback(ip)).Select(ip=>ip.ToString()));
        }
        public void Join(string ip,int port){
            var a=IPAddress.Parse(ip.Trim());
            if(a.AddressFamily!=AddressFamily.InterNetwork)throw new FormatException();
            pending=new TcpClient();connecting=pending.ConnectAsync(a,port);
            deadline=Time.realtimeSinceStartup+7;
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
            seats[i]?.socket.Close();seats[i]=null;updated=true;
            if(game!=null)game.s.players[i].bot=true;
        }
        public void Tick(Table game,Action<Packet> receive){
            if(!Host){
                if(connecting!=null){
                    if(Time.realtimeSinceStartup>deadline)throw new TimeoutException();
                    if(!connecting.IsCompleted)return;
                    connecting.GetAwaiter().GetResult();seats[0]=new Peer(pending);connecting=null;
                }
                seats[0].Read(line=>{
                    var m=JsonUtility.FromJson<Packet>(line);
                    if(m==null||m.id<1||m.id>3||m.rules==null)throw new FormatException();
                    if(!m.playing)m.view=null;
                    else if(m.view?.players?.Length!=4 || m.view.players.Any(p=>p?.cards==null||p.cards.Length<2||p.cards.Length>3))
                        throw new FormatException();
                    receive(m);
                });
                return;
            }
            if(server.Pending()){
                var socket=server.AcceptTcpClient();
                if(Count==4||game!=null)socket.Close();
                else{seats[Array.FindIndex(seats,1,p=>p==null)]=new Peer(socket);updated=true;}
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
            server?.Stop();pending?.Close();
            foreach(var p in seats)p?.socket.Close();
        }
    }
}
