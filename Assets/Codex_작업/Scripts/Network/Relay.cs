using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace AMon
{
    // A Supabase Realtime connection. It carries messages between named topics and reconnects by itself.
    // The socket runs on worker threads; everything public is for the main thread.
    public sealed class Relay : IDisposable
    {
        [Serializable] public class Note{public string k="",n="",d="";}
        [Serializable] class Reply{public string reason="";}
        [Serializable] class Body{public string status="",type="",@event="";public Reply response;public Note payload;}
        [Serializable] class Frame{public string topic="",@event="",@ref="",join_ref="";public Body payload;}
        class Topic{public bool joined;public string joinRef="";public float retry;public readonly Queue<string> waiting=new Queue<string>();}

        const float Beat=8,Silence=18;
        readonly Uri uri;
        readonly CancellationTokenSource stop=new CancellationTokenSource();
        readonly ConcurrentQueue<(int epoch,string text)> incoming=new ConcurrentQueue<(int,string)>(),outgoing=new ConcurrentQueue<(int,string)>();
        readonly SemaphoreSlim signal=new SemaphoreSlim(0);
        readonly Dictionary<string,Topic> topics=new Dictionary<string,Topic>();
        volatile int epoch;
        volatile bool linked;
        volatile string fault="";
        volatile CancellationTokenSource link;
        int seen,counter;
        float beat,heard;
        bool closed;
        public string Fault=>fault;

        public Relay(string url,string key){
            url=url.Trim().TrimEnd('/');
            if(url.StartsWith("http"))url="ws"+url.Substring(4);
            uri=new Uri(url+"/realtime/v1/websocket?apikey="+Uri.EscapeDataString(key.Trim())+"&vsn=1.0.0");
            Task.Run(Run);
        }
        async Task Run(){
            int wait=500;
            while(!stop.IsCancellationRequested){
                try{
                    using(var ws=new ClientWebSocket())
                    using(var both=CancellationTokenSource.CreateLinkedTokenSource(stop.Token)){
                        using(var limit=CancellationTokenSource.CreateLinkedTokenSource(stop.Token)){
                            limit.CancelAfter(8000);
                            await ws.ConnectAsync(uri,limit.Token).ConfigureAwait(false);
                        }
                        link=both;wait=500;
                        int mine=epoch+1;epoch=mine;linked=true;
                        var read=Read(ws,mine,both.Token);var write=Write(ws,mine,both.Token);
                        var first=await Task.WhenAny(read,write).ConfigureAwait(false);
                        if(first.IsFaulted)fault=first.Exception.GetBaseException().Message;
                        linked=false;link=null;both.Cancel();
                        try{await Task.WhenAll(read,write).ConfigureAwait(false);}catch(Exception){}
                    }
                }catch(Exception e){fault=e.GetBaseException().Message;}
                linked=false;
                try{await Task.Delay(wait,stop.Token).ConfigureAwait(false);}catch(Exception){return;}
                wait=Math.Min(wait*2,4000);
            }
        }
        async Task Read(ClientWebSocket ws,int mine,CancellationToken token){
            var part=new byte[16384];
            using(var whole=new MemoryStream())while(true){
                var got=await ws.ReceiveAsync(new ArraySegment<byte>(part),token).ConfigureAwait(false);
                if(got.MessageType==WebSocketMessageType.Close)throw new IOException("closed "+ws.CloseStatusDescription);
                whole.Write(part,0,got.Count);
                if(whole.Length>1<<20)throw new IOException("message too long");
                if(!got.EndOfMessage)continue;
                if(got.MessageType==WebSocketMessageType.Text)incoming.Enqueue((mine,Encoding.UTF8.GetString(whole.GetBuffer(),0,(int)whole.Length)));
                whole.SetLength(0);
            }
        }
        async Task Write(ClientWebSocket ws,int mine,CancellationToken token){
            while(true){
                await signal.WaitAsync(token).ConfigureAwait(false);
                if(!outgoing.TryDequeue(out var next)||next.epoch!=mine)continue;
                var b=Encoding.UTF8.GetBytes(next.text);
                await ws.SendAsync(new ArraySegment<byte>(b),WebSocketMessageType.Text,true,token).ConfigureAwait(false);
            }
        }
        void Push(string topic,string name,string payload,string joinRef,string id=null){
            outgoing.Enqueue((seen,"{\"topic\":\""+topic+"\",\"event\":\""+name+"\",\"payload\":"+payload+
                ",\"ref\":\""+(id??(++counter).ToString())+"\",\"join_ref\":\""+joinRef+"\"}"));
            signal.Release();
        }
        void Enter(string name,Topic t){
            t.joined=false;t.joinRef=(++counter).ToString();t.retry=Time.realtimeSinceStartup+6;
            Push(name,"phx_join","{\"config\":{\"broadcast\":{\"ack\":false,\"self\":false},\"presence\":{\"enabled\":false},\"private\":false}}",t.joinRef,t.joinRef);
        }
        public void Join(string name){
            if(topics.ContainsKey(name))return;
            var t=topics[name]=new Topic();
            if(seen>0&&linked)Enter(name,t);
        }
        public void Leave(string name){
            if(!topics.TryGetValue(name,out var t))return;
            if(t.joined)Push(name,"phx_leave","{}",t.joinRef);
            topics.Remove(name);
        }
        public bool Joined(string name)=>topics.TryGetValue(name,out var t)&&t.joined;
        // k, n and d must be plain text without quotes or backslashes, such as hex or base64.
        public void Send(string name,string k,string n,string d){
            if(!topics.TryGetValue(name,out var t))return;
            string payload="{\"type\":\"broadcast\",\"event\":\"m\",\"payload\":{\"k\":\""+k+"\",\"n\":\""+n+"\",\"d\":\""+d+"\"}}";
            if(t.joined&&linked)Push(name,"broadcast",payload,t.joinRef);
            else{t.waiting.Enqueue(payload);if(t.waiting.Count>32)t.waiting.Dequeue();}
        }
        public void Tick(Action<string,Note> receive){
            if(closed)return;
            float now=Time.realtimeSinceStartup;
            if(epoch!=seen){
                seen=epoch;beat=now+Beat;heard=now;
                foreach(var t in topics)Enter(t.Key,t.Value);
            }
            while(incoming.TryDequeue(out var next)){
                if(next.epoch!=seen)continue;
                heard=now;
                Frame f;
                try{f=JsonUtility.FromJson<Frame>(next.text);}catch(Exception){continue;}
                if(f?.topic==null||!topics.TryGetValue(f.topic,out var t))continue;
                if(f.@event=="broadcast"){if(f.payload?.payload!=null)receive(f.topic,f.payload.payload);}
                else if(f.@event=="phx_reply"&&f.@ref==t.joinRef){
                    if(f.payload?.status=="ok"){
                        t.joined=true;
                        while(t.waiting.Count>0)Push(f.topic,"broadcast",t.waiting.Dequeue(),t.joinRef);
                    }else{fault=f.payload?.response?.reason??"join refused";t.retry=now+1.5f;}
                }else if(f.@event=="phx_error"||f.@event=="phx_close"&&f.@ref==t.joinRef){t.joined=false;t.retry=now+1;}
            }
            if(seen==0||!linked)return;
            foreach(var t in topics)if(!t.Value.joined&&now>t.Value.retry)Enter(t.Key,t.Value);
            if(now>beat){beat=now+Beat;Push("phoenix","heartbeat","{}","");}
            if(now-heard>Silence){heard=now;try{link?.Cancel();}catch(ObjectDisposedException){}}
        }
        // Lets the last messages leave before the socket closes.
        public void Dispose(){
            if(closed)return;
            closed=true;
            Task.Run(async()=>{
                for(int i=0;i<20&&linked&&!outgoing.IsEmpty;i++)await Task.Delay(50);
                await Task.Delay(150);
                stop.Cancel();
            });
        }
    }

    // Seals the messages between the host and one player, because everyone who knows a topic can read it.
    public sealed class Seal
    {
        readonly byte[] lockKey,signKey;
        readonly char mine,theirs;
        long sent,got;
        public Seal(byte[] secret,bool host){
            using(var h=new HMACSHA256(secret)){
                lockKey=h.ComputeHash(Encoding.ASCII.GetBytes("lock"));signKey=h.ComputeHash(Encoding.ASCII.GetBytes("sign"));
            }
            mine=host?'H':'P';theirs=host?'P':'H';
        }
        public static byte[] Random(int count){
            var b=new byte[count];using(var r=RandomNumberGenerator.Create())r.GetBytes(b);return b;
        }
        public string Close(string text){
            var plain=Encoding.UTF8.GetBytes(mine+(++sent).ToString()+"|"+text);
            using(var aes=Aes.Create())using(var h=new HMACSHA256(signKey)){
                aes.Key=lockKey;aes.IV=Random(16);
                byte[] body;using(var e=aes.CreateEncryptor())body=e.TransformFinalBlock(plain,0,plain.Length);
                var all=new byte[16+body.Length+32];
                Buffer.BlockCopy(aes.IV,0,all,0,16);Buffer.BlockCopy(body,0,all,16,body.Length);
                Buffer.BlockCopy(h.ComputeHash(all,0,16+body.Length),0,all,16+body.Length,32);
                return Convert.ToBase64String(all);
            }
        }
        // Null when the message was altered, repeated, or is not for this side.
        public string Open(string sealedText){
            try{
                var all=Convert.FromBase64String(sealedText);int body=all.Length-48;
                if(body<16)return null;
                using(var aes=Aes.Create())using(var h=new HMACSHA256(signKey)){
                    var sign=h.ComputeHash(all,0,16+body);int wrong=0;
                    for(int i=0;i<32;i++)wrong|=sign[i]^all[16+body+i];
                    if(wrong!=0)return null;
                    var iv=new byte[16];Buffer.BlockCopy(all,0,iv,0,16);aes.Key=lockKey;aes.IV=iv;
                    string text;using(var d=aes.CreateDecryptor())text=Encoding.UTF8.GetString(d.TransformFinalBlock(all,16,body));
                    int bar=text.IndexOf('|');
                    if(text[0]!=theirs||!long.TryParse(text.Substring(1,bar-1),out long n)||n<=got)return null;
                    got=n;return text.Substring(bar+1);
                }
            }catch(Exception){return null;}
        }
    }
}
