using UnityEngine;
using System;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
namespace AMon
{
    // Turns the difference between two game states into v11 shots.
    public sealed partial class Stage3D
    {
        public enum Card2D {None,Banner,Intro,Rule,Cutin}
        public struct Overlay {public Card2D kind;public string title,line,quote;public int art;public float start,length;}
        [NonSerialized]public Overlay overlay;
        [NonSerialized]public string caption="";
        [NonSerialized]public float slamAt=-9;
        public bool Busy=>playing||queue.Count>0;
        public bool Picking=>!Busy&&fan>0;
        [NonSerialized]public int hover=-1,picked=-1;
        readonly Queue<State> queue=new Queue<State>();
        bool playing,hurry;
        int fan,choice=-1;            // fan: how many cards are held up for a choice
        readonly float[] slide=new float[3];
        string idleClip="";float idleFrom;
        const float Hold3=1.30f,Hold2=1.72f;

        public void Push(State next){queue.Enqueue(next);}
        public void Pick(int index){choice=index;}
        public void Hurry(){if(Busy)hurry=true;}
        float Step=>Mathf.Min(.05f,Time.unscaledDeltaTime)*tempo*(hurry?2.5f:1)*(queue.Count>7?3:queue.Count>4?1.5f:1);
        static float Ease(float a,float b,float t){t=Mathf.Clamp01((t-a)/(b-a));return t*t*(3-2*t);}

        IEnumerator Run(){
            while(true){
                if(queue.Count==0){playing=hurry=false;yield return null;continue;}
                playing=true;
                var next=queue.Dequeue();
                if(app.state!=null&&next.revision==app.state.revision&&next.round==app.state.round&&next.step==app.state.step){app.Present(next);continue;}
                yield return Beat(app.state,next);
                app.Present(next);
                if(queue.Count==0)yield return Settle(next);
            }
        }
        IEnumerator Beat(State a,State b){
            int me=app.me;
            if(a==null||a.round!=b.round||a.step==AMon.Step.Result){yield return NewRound(a,b);yield break;}
            bool mine=choice>=0&&fan>0&&(b.step!=a.step||b.players[me].done);
            if(a.step==AMon.Step.Discard){
                if(mine)yield return Throw3(b);
                if(b.step>AMon.Step.Discard)yield return Muck(b);
            }else if(a.step==AMon.Step.Reveal){
                if(mine)yield return Place2(b);
                if(b.step>AMon.Step.Reveal)yield return RevealAll(b);
            }else if(a.step>=AMon.Step.Preflop&&a.actor>=0)yield return Act(a,b);
            if(b.step>AMon.Step.Gift&&a.step<=AMon.Step.Gift){
                Sync(b);
                if(b.news!=""&&a.step==AMon.Step.Gift){caption=b.news;yield return Wait(1.2f);caption="";}
            }
            if(b.board.Length>a.board.Length)yield return Streets(a,b);
            if(b.step==AMon.Step.Result)yield return Finish(b);
        }
        void Sync(State s){
            pot=s.pot;
            for(int p=0;p<4;p++){var q=s.players[Real(p)];bank[p]=q.chips;bet[p]=0;folded[p]=q.folded;}
        }
        void Faces(State s){
            for(int p=0;p<4;p++){
                var c=s.players[Real(p)].cards;
                for(int k=0;k<3;k++)if(k<c.Length&&c[k]>=0)hole[p,k].Face(c[k],app.art.cards[c[k]]);
            }
            for(int i=0;i<s.board.Length;i++)board[i].Face(s.board[i],app.art.cards[s.board[i]]);
        }
        IEnumerator Wait(float seconds){for(float t=0;t<seconds;t+=Step)yield return null;}
        IEnumerator Play(string name,float from=0,float to=99,Action<float> each=null,int limit=999){
            hurry=false;             // a click only speeds up the shot on screen
            var c=data[name];to=Mathf.Min(to,c.Length);
            for(float t=from;t<to;t+=Step){Sample(c,t,true,limit);each?.Invoke(t);yield return null;}
            Sample(c,to,true,limit);each?.Invoke(to);
        }
        void HideArms(){foreach(var a in arms)a.Hide();}
        void Layout(bool near){close=near;HideArms();hideBank=-1;hidePot=false;Arrange();}
        IEnumerator Banner(string title,string line,float seconds,Card2D kind=Card2D.Banner,int art=0,string quote=""){
            if(kind==Card2D.Cutin&&art<2)app.Cue("character_cutin");
            overlay=new Overlay{kind=kind,title=title,line=line,quote=quote,art=art,start=Time.unscaledTime,length=seconds/tempo};
            float end=Time.unscaledTime+overlay.length;
            hurry=false;while(Time.unscaledTime<end&&!hurry)yield return null;
            hurry=false;
            overlay=default;
        }
        // ------------------------------------------------------------ cards before betting
        IEnumerator NewRound(State a,State b){
            fan=0;choice=picked=hover=-1;dealt=false;held=shownBoard=0;theme=0;caption="";idleClip="";
            for(int p=0;p<4;p++){folded[p]=openUp[p]=secretUp[p]=tossed[p]=false;bet[p]=0;older[p]=0;landed[p].Clear();bank[p]=b.players[Real(p)].chips+b.ante;}
            pot=0;mucking=swept=finale=false;showHands=null;SetMap(0,-1,default);Faces(b);
            for(int p=0;p<4;p++)for(int side=0;side<2;side++)arms[p,side].material.SetColor("_Sleeve",sleeves[b.players[Real(p)].avatar]);
            app.Present(b);Layout(false);
            if((a==null||a.over)&&useIntro){
                caption="칩 하나씩, 테이블 위에.";
                yield return Play("cam_open");caption="";
                yield return Banner("아몬","카지노의 딜러",2.4f,Card2D.Intro,0,"아몬 : 세 장을 드리죠. 대신 한 장은 버리셔야 해요.");
            }
            // Everyone pays the ante.
            Layout(true);for(int p=0;p<4;p++)bank[p]-=b.ante;
            hidePot=true;usedChips=0;staticChips=0;TrimChips();
            bool rang=false;
            for(int p=0;p<4;p++){int extra=Visual(bank[p])-18;for(int i=1;i<4&&extra>0;i++,extra-=18)Stack(SeatPoint(p,Piles[i]+new Vector2(0,1.5f)),Mathf.Min(18,extra),1,p*7+i);}
            staticChips=usedChips;
            yield return Play("ante",.12f,99,t=>{if(!rang&&t>.75f){rang=true;TossSound();pot=b.pot;}});
            var paid=new List<Pose3>();for(int p=0;p<4;p++)paid.Add(data["ante"].Chip(p*18,data["ante"].frames-1));
            hidePot=false;yield return Gather(paid,Mathf.Max(0,b.pot-4*b.ante),b.pot);
            Layout(false);caption="한 분에게 세 장씩 나눠 드립니다.";
            int done=-1;
            yield return Play("deal",0,99,t=>{int n=Mathf.FloorToInt((t-.70f)/.34f);if(n>done&&n<12){done=n;app.Cue("card_deal",.05f);}});
            caption="";held=3;Layout(false);
        }
        // Fan slots from left to right inside the hold clips.
        static readonly string[] Slot3={"h01","h00","x0"},Slot2={"h01","h00"};
        // Cards keep their place in the hand while choosing. Only the confirmed card moves to the free hand.
        void Fan(int count,float time,bool leaving=false){
            var c=data[count==3?"hold3":"hold2"];var ids=count==3?Slot3:Slot2;float f=time*MotionData.Rate;
            Sample(c,time,true,0,null);
            int front=leaving?picked:-1;
            for(int k=0;k<count;k++){
                int target=front<0?k:k==front?count-1:k>front?k-1:k;
                slide[k]=Mathf.MoveTowards(slide[k],target,Time.unscaledDeltaTime*7);
                int i=Mathf.Clamp((int)slide[k],0,count-1),j=Mathf.Min(i+1,count-1);
                var pose=Pose3.Lerp(c.Card(ids[i]).At(f,bend,out _),c.Card(ids[j]).At(f,bend,out _),slide[k]-i);
                float lift=leaving?0:k==picked?.20f:k==hover?.08f:0;
                rise[k]=Mathf.MoveTowards(rise[k],lift,Time.unscaledDeltaTime*1.4f);
                pose.p+=pose.q*new Vector3(0,0,rise[k]);
                var card=hole[0,FanCard(count,k)];card.Place(pose);
                card.Edge(k==picked?Color.white:CardGold);card.Focus(k==picked?.55f:k==hover?.25f:0);
            }
        }
        readonly float[] rise=new float[3];
        // Which card object shows hand index k while fanned.
        static int FanCard(int count,int k)=>count==3?new[]{1,0,2}[k]:1-k;
        IEnumerator Raise(int count,State s){
            var hand=s.players[app.me].cards;
            for(int k=0;k<count;k++){hole[0,FanCard(count,k)].Face(hand[k],app.art.cards[hand[k]]);slide[k]=k;rise[k]=0;}
            picked=hover=choice=-1;fan=0;
            hole[0,0].Shown=hole[0,1].Shown=hole[0,2].Shown=false;
            float end=count==3?Hold3:Hold2;
            for(float t=0;t<end;t+=Step){Fan(count,t);yield return null;}
            fan=count;dealt=true;
        }
        // Finish the held clip with the chosen card in the right-hand slot.
        IEnumerator Release(int count,string clip,float from){
            picked=choice;
            for(float t=0;t<.45f;t+=Time.unscaledDeltaTime){Fan(count,from,true);yield return null;}
            var ids=count==3?Slot3:Slot2;var c=data[clip];int n=count;
            var map=new CardView[n];
            for(int k=0;k<n;k++){int slot=k==picked?n-1:k>picked?k-1:k;map[slot]=hole[0,FanCard(n,k)];map[slot].Edge(CardGold);map[slot].Focus(0);}
            bool rang=false;
            for(float t=from;t<c.Length;t+=Step){
                Sample(c,t,true,0);
                for(int i=0;i<n;i++)map[i].Place(c.Card(ids[i]).At(t*MotionData.Rate,bend,out bool bent),bent?bend:null);
                if(!rang&&t>c.Length-1){rang=true;app.Cue("card_deal",.05f);}
                yield return null;
            }
            fan=0;picked=hover=-1;choice=-1;HideArms();
        }
        IEnumerator Throw3(State b){
            yield return Release(3,"hold3",Hold3);
            tossed[0]=true;Faces(b);Layout(false);
        }
        IEnumerator Muck(State b){
            caption="모두 한 장씩 버립니다.";
            fan=0;HideArms();mucking=true;Layout(false);
            var c=data["muck"];bool rang=false;
            for(float t=0;t<c.Length;t+=Step){
                Sample(c,t,true,0,tossed[0]&&t<1.05f?"x0":null);
                if(!rang&&t>.6f){rang=true;app.Cue("card_deal",.05f);}
                yield return null;
            }
            for(int p=0;p<4;p++)tossed[p]=true;
            yield return TuckIn(c);
            swept=true;mucking=false;held=2;Faces(b);Layout(false);
            yield return Shuffle();
            caption="";Layout(false);
        }
        // The dealer's hand draws the four discards into the middle of the deck.
        IEnumerator TuckIn(Clip c){
            var from=new Pose3[4];for(int p=0;p<4;p++){var t=hole[p,2].body.transform;from[p]=new Pose3(t.position,t.rotation);}
            caption="버린 카드를 덱에 넣고 섞습니다.";bool rang=false;var start=view;
            for(float t=0;t<1.15f;t+=Step){
                foreach(var a in c.arms)if(a.seat==4)arms[4,a.left?1:0].Pose(a,Tuck,new Vector3(.12f,.05f,-.18f+.45f*Ease(.35f,.95f,t)));
                for(int p=0;p<4;p++){
                    float lift=Ease(0,.35f,t),slip=Ease(.35f+.05f*p,.95f+.05f*p,t);
                    var level=new Vector3(DeckSpot.x,.07f+.05f*p,DeckSpot.z-.50f-.02f*p);
                    var pose=new Pose3(Vector3.Lerp(Vector3.Lerp(from[p].p,level,lift),new Vector3(DeckSpot.x,level.y,DeckSpot.z),slip),Quaternion.Slerp(from[p].q,Yaw(DeckYaw)*Over,lift));
                    hole[p,2].Place(pose);if(slip>=1)hole[p,2].Shown=false;
                }
                float near=Ease(0,.7f,t);var shot=start;shot.pos=Vector3.Lerp(start.pos,DeckSpot+new Vector3(.45f,4.6f,-3.4f),near);
                shot.forward=Vector3.Slerp(start.forward,(DeckSpot+Vector3.right*.3f-shot.pos).normalized,near);Look(shot);
                if(!rang){rang=true;app.Cue("card_return_to_deck");}
                yield return null;
            }
            HideArms();
        }
        const float Tuck=45;
        // A Hindu shuffle. The right glove pulls the deck out by its short end while the left hand keeps a few
        // cards from the top. They fall into the palm, and the next ones land on them until the deck is used up.
        IEnumerator Shuffle(){
            hurry=false;
            var c=data["deal"];var grip=c.Card("deck").At(0,bend,out _);
            var swing=Yaw(ShuffleSwing);var rest=swing*grip.q;var up=rest*Vector3.down;var pull=rest*Vector3.forward;
            const float all=.30f,slice=all/Drops,Pinch=128;
            var held=c.Card("x3").At(Pinch,bend,out _);
            var reach=rest*Quaternion.Euler(0,90,0);if(Vector3.Dot(reach*Vector3.left,pull)<0)reach=rest*Quaternion.Euler(0,-90,0);
            var turn=reach*Quaternion.Inverse(held.q);var edge=reach*new Vector3(-.285f,.06f,0);
            var shot=c.View(0);shot.pos=Vector3.Lerp(shot.pos,grip.p,.34f)+Vector3.up*.55f;shot.forward=(grip.p+Vector3.down*.30f-shot.pos).normalized;Look(shot);
            var floor=grip.p-up*all;
            void Slab(CardView top,Transform side,Vector3 at,Quaternion q,float h){
                bool on=h>.004f;side.gameObject.SetActive(on);if(!on){top.Shown=false;return;}
                side.SetPositionAndRotation(at-up*(h*.5f),q);side.localScale=new Vector3(CardView.Width-.02f,h-.003f,CardView.Height-.02f);top.Place(new Pose3(at,q));
            }
            for(int pass=0;pass<2;pass++){
                float beat=pass==0?.46f:.36f,end=beat*(Drops-1)+.42f;int rung=-1;
                for(float t=0;t<end;t+=Step){
                    int n=Mathf.Min(Drops-1,(int)(t/beat));float x=Mathf.Clamp01((t-n*beat)/beat);bool last=n==Drops-1;
                    // Out along the long side, up a little, and back over the pile.
                    float away=last?Ease(0,1,x):Ease(.06f,.46f,x)*(1-Ease(.62f,1,x));
                    var off=pull*(.98f*away)+Vector3.up*(last?.10f*away:.17f*Ease(.42f,.62f,x)*(1-Ease(.80f,1,x)));
                    float catchUp=last?0:Mathf.Sin(Mathf.Clamp01(x/.5f)*Mathf.PI)*.035f;
                    foreach(var a in c.arms)
                        if(a.left)arms[4,1].Pose(a,0,Vector3.up*catchUp,swing,grip.p);
                        else arms[4,0].Pose(a,Pinch,grip.p+off-held.p+edge,turn,held.p);
                    for(int i=0;i<Drops;i++){
                        // Packet i leaves the top of the deck during beat i and lies on the ones before it.
                        bool free=i<n||i==n&&!last||last;
                        if(!free){Slab(packets[i],packetBodies[i],default,rest,0);continue;}
                        float fall=i<n||last?1:Ease(.40f,.60f,x),square=last?Ease(.35f,1,x):0;
                        var low=floor+up*(slice*(i+1));var high=grip.p;
                        float slip=.05f*Mathf.Sin(i*2.4f+pass)+.03f,skew=4*Mathf.Sin(i*1.9f+1+pass);
                        float drag=i<n||last?1:Ease(.06f,.40f,x);
                        var at=Vector3.Lerp(high,low,fall)+pull*(slip*drag*(1-square));
                        Slab(packets[i],packetBodies[i],at,Quaternion.AngleAxis(skew*drag*(1-square),up)*rest,slice);
                    }
                    float left=last?0:all-slice*(n+1);
                    Slab(deck,deckBody,grip.p-up*slice+off,rest,left);
                    if(n>rung&&n%2==0&&(pass>0||n>=2)){rung=n;app.Cue("card_shuffle",.05f);}
                    yield return null;
                }
            }
            HideArms();
        }
        const float ShuffleSwing=60;
        IEnumerator Place2(State b){
            yield return Release(2,"hold2",Hold2);
            Faces(b);Layout(false);
        }
        IEnumerator RevealAll(State b){
            fan=0;Faces(b);Layout(false);caption="모두 골랐네요. 하나, 둘…";
            bool rang=false,heard=false;
            yield return Play("reveal",0,99,t=>{if(!heard&&t>.25f){heard=true;app.Cue("card_reveal");}if(!rang&&t>1.25f){rang=true;caption="";for(int p=0;p<4;p++)openUp[p]=true;}},0);
            for(int p=0;p<4;p++){openUp[p]=true;tossed[p]=false;}
            caption="";Layout(false);
            yield return Wait(.9f);
            Rest("cam_top");
        }
        // ------------------------------------------------------------ betting
        IEnumerator Act(State a,State b){
            int p=(a.actor-app.me+4)%4;var who=a.players[a.actor];
            string word=b.news.StartsWith(who.Name)?b.news.Substring(who.Name.Length).Trim():"";
            if(word=="")yield break;
            int n=0;var parts=word.Split(' ');if(parts.Length>1)int.TryParse(parts[parts.Length-1],out n);
            says=p;saying=word;sayAt=Time.unscaledTime;
            if(word.StartsWith("폴드")){
                Layout(true);yield return Play("fold"+p);
                folded[p]=true;Arrange();HideArms();
            }else if(n==0){Layout(true);bool knock=false;yield return Play("check"+p,0,99,t=>{if(!knock&&t>.55f){knock=true;app.Ring(false);}});HideArms();}
            else{
                bool all=word.StartsWith("올인"),called=a.players.Any(q=>!q.folded&&q.chips==0);
                if(app.useCutins&&(all&&who.avatar==1||who.avatar==0&&word.StartsWith("콜")&&called))
                    yield return Banner(all?"올인":"콜",who.Name+(all?" · 남은 칩 "+n+"개 전부":" · 끝까지 따라간다"),app.cutinSeconds*2.1f,Card2D.Cutin,all?1:0);
                Layout(true);if(all)app.Cue("tension_heartbeat");
                older[p]+=landed[p].Count;landed[p].Clear();
                string clip;int thrown;
                if(all){clip="allin"+p;thrown=14;bank[p]-=n;hideBank=p;Arrange();}
                else{
                    thrown=new[]{1,2,3,4,6,8}.Where(k=>data.Has("throw"+p+"_"+k)).OrderBy(k=>k<n?100-k:k).First();
                    clip="throw"+p+"_"+thrown;
                    int full=bank[p];bank[p]-=n;hideBank=p;Arrange();
                    int extra=Visual(full)-18,keep=usedChips;
                    for(int i=1;i<4&&extra>0;i++,extra-=18)Stack(SeatPoint(p,Piles[i]+new Vector2(0,1.5f)),Mathf.Min(18,extra),1,p*7+i);
                    staticChips=usedChips;
                }
                var c=data[clip];bool rang=false;float when=all?.75f:c.release+.28f;
                for(float t=0;t<c.Length;t+=Step){
                    Sample(c,t);HideSpare(c,thrown,n,all);
                    if(!rang&&t>when){rang=true;TossSound();pot=a.pot+n;}
                    yield return null;
                }
                landed[p].Clear();for(int i=0;i<Mathf.Min(thrown,n);i++)landed[p].Add(c.Chip(i,c.frames-1));
                hideBank=-1;yield return Gather(landed[p],a.pot,a.pot+n);landed[p].Clear();
            }
            yield return Wait(.45f);
        }
        // The chips just paid leave the player's side and join the row in the middle.
        IEnumerator Gather(List<Pose3> from,int before,int after){
            pot=before;HideArms();Arrange();pot=after;
            int first=PotCount(before),last=Mathf.Max(first,PotCount(after)-1);var start=view;
            var aim=start.pos+start.forward*(start.pos.y/Mathf.Max(.2f,-start.forward.y));
            var shift=(new Vector3(0,0,-.6f)-aim)*.55f;shift.y=0;
            float end=.95f+.05f*from.Count;int rung=0;
            for(float t=0;t<end;t+=Step){
                usedChips=staticChips;int home=0;
                for(int i=0;i<from.Count;i++){
                    float w=Ease(.25f+.05f*i,.90f+.05f*i,t);if(w>=1)home++;
                    var pose=Pose3.Lerp(from[i],PotPose(Mathf.Min(first+i,last)),w);
                    pose.p.y+=Mathf.Sin(w*Mathf.PI)*(.10f+.057f*Mathf.Min(9,(first+i)%10));Chip(pose,1);
                }
                TrimChips();
                if(rung==0&&t>.2f){rung=1;app.Cue("chip_gather");}
                var shot=start;shot.pos+=shift*Ease(0,.7f,t);Look(shot);
                yield return null;
            }
            Arrange();yield return Wait(.35f);
        }
        [NonSerialized]public int says=-1;
        [NonSerialized]public string saying="";
        [NonSerialized]public float sayAt=-9;
        // A small bet uses the nearest recorded throw, so extra thrown chips stay hidden.
        void HideSpare(Clip c,int thrown,int amount,bool all){
            for(int i=amount;i<thrown&&staticChips+i<chips.Count;i++)chips[staticChips+i].gameObject.SetActive(false);
        }
        IEnumerator Streets(State a,State b){
            for(int p=0;p<4;p++){bet[p]=0;older[p]=0;landed[p].Clear();}
            Faces(b);
            foreach(var (from,to,clip,line) in new[]{(0,3,"flop","공용 카드 세 장."),(3,4,"turn","네 번째 카드."),(4,5,"river","마지막 공용 카드.")}){
                if(a.board.Length>from||b.board.Length<to)continue;
                shownBoard=from;caption=line;Layout(true);int turned=0;
                yield return Play(clip,0,99,t=>{
                    var plan=Plan(data[clip]);
                    while(turned<plan.Length&&t*MotionData.Rate>=plan[turned].to-(clip=="river"?1:7)){turned++;app.Cue(clip=="river"?"last_card_slam":"card_flip",clip=="river"?0:.04f);}
                },0);
                shownBoard=to;caption="";Arrange();HideArms();
                yield return Wait(.7f);
            }
        }
        // ------------------------------------------------------------ showdown
        static readonly string[] RuleTitle={"","천사의 심판","역족보","균형","천사 우세","악마 우세"};
        static readonly string[] RuleLine={"","천사만 나왔다 → 투페어 이상이 없으면 천사의 주인이 이긴다","악마만 나왔다 → 가장 약한 패가 이긴다","천사와 악마가 같다 → 뽑힌 무늬의 숫자로 겨룬다","천사가 더 많다 → 개인 카드가 높은 쪽이 이긴다","악마가 더 많다 → 악마 없는 낮은 카드가 이긴다"};
        static readonly string[] RuleQuote={"","천사 아몬 : 괜찮아요. 제가 지켜 드릴게요.","악마 아몬 : 질서를 뒤집어 볼까?","아몬 : 저울이 수평이네요.","천사 아몬 : 빛이 조금 더 밝네요.","악마 아몬 : 어둠이 더 짙은걸?"};
        IEnumerator Finish(State b){
            finale=true;var players=b.players;int alive=-1;
            for(int p=0;p<4;p++){older[p]=0;bet[p]=0;landed[p].Clear();folded[p]=players[Real(p)].folded;if(!folded[p])alive=p;}
            pot=b.pot;Faces(b);
            var winners=Enumerable.Range(0,4).Where(p=>!folded[p]&&b.result.Contains(players[Real(p)].Name)).ToArray();
            if(!b.show){
                yield return Banner("폴드 승리",players[Real(alive)].Name+"만 남았습니다",1.3f);
                yield return Scoop(alive,b);yield break;
            }
            Layout(false);Rest("cam_top");
            app.Cue("tension_heartbeat");
            yield return Banner("쇼다운","숨긴 카드를 뒤집습니다",1.7f);
            for(int p=1;p<4;p++){
                if(folded[p])continue;
                Layout(true);bool rang=false;int q=p;
                yield return Play("show"+p,0,99,t=>{if(!rang&&t>.45f){rang=true;app.Cue("card_reveal");}},0);
                secretUp[q]=true;Layout(true);
                yield return Wait(.5f);
            }
            if(!folded[0]){
                Layout(true);caption="마지막 한 장이 남았네요.";bool hit=false;
                yield return Play("slam",0,99,t=>{if(!hit&&t>1.81f){hit=true;slamAt=Time.unscaledTime;app.Cue("last_card_slam");caption="";}},0);
                secretUp[0]=true;Layout(true);
                yield return Wait(.6f);
            }
            Layout(false);
            if(b.theme>0){
                ModeSound(b);
                var center=folded[0]?Vector3.zero:HoleAt(0,1);
                if(useMapShow){
                    var c=data["cam_spread"];
                    for(float t=0;t<c.Length;t+=Step){
                        SetMap(b.theme,t<.12f?-1:.1f+17*Mathf.Pow(Ease(-.7f,3.3f,t-.12f),1.7f),center);Arrange();
                        Look(c.View(t*MotionData.Rate));yield return null;
                    }
                    SetMap(b.theme,99,center);Arrange();
                    yield return Play("cam_hall",0,99,null,0);
                }else{SetMap(b.theme,99,center);Arrange();}
            }
            Rest("cam_res");
            if(b.theme==0)ModeSound(b);
            if(b.rule>0)yield return Banner(RuleTitle[(int)b.rule],RuleLine[(int)b.rule]+(b.suit>=0?"  ( "+Hands.Suits[b.suit]+" )":""),2.5f,b.theme>0?Card2D.Rule:Card2D.Banner,b.theme,RuleQuote[(int)b.rule]);
            showHands=b;
            if(winners.Length==1&&winners[0]>0&&b.theme==0){for(int k=0;k<2;k++)hole[winners[0],k].Focus(.6f);yield return Play("cam_win"+winners[0],0,99,null,0);}
            else Rest("cam_res");
            foreach(int w in winners)for(int k=0;k<2;k++)hole[w,k].Focus(.6f);
            yield return Wait(1.6f);
            if(Enumerable.Range(0,4).Any(p=>!folded[p]&&players[Real(p)].chips==0))app.Cue("player_eliminated");
            if(app.useCutins&&players.Any(q=>q.avatar==1&&q.chips==0))yield return Banner("탈락","바론 · 칩 0개",app.cutinSeconds*2.1f,Card2D.Cutin,2);
            if(winners.Length==1)yield return Scoop(winners[0],b);
            else{pot=b.pot;}
            for(int p=0;p<4;p++)bank[p]=players[Real(p)].chips;
            if(b.carry==0)pot=0;else pot=b.carry;
            if(b.over)app.Cue("win_game");
        }
        void TossSound()=>app.Cue("chip_toss_"+UnityEngine.Random.Range(1,4),.03f);
        void ModeSound(State b){
            if(b.rule==Rule.Normal)return;
            string title=RuleTitle[(int)b.rule];
            if(title.StartsWith("천사"))app.Cue("mode_angel");else if(title=="역족보"||title.StartsWith("악마"))app.Cue("mode_demon");
        }
        [NonSerialized]public State showHands;
        [NonSerialized]public bool finale;
        IEnumerator Scoop(int p,State b){
            hidePot=true;close=true;HideArms();Arrange();app.Cue("win_hand");
            int gain=b.pot;string clip="scoop"+p+(gain<=40?"A":"B");bool rang=false;
            yield return Play(clip,0,99,t=>{
                gathered=Ease(0,.55f,t+.03f);
                float x=Ease(.6f,1.6f,t);bank[p]=Mathf.RoundToInt(Mathf.Lerp(b.players[Real(p)].chips-gain,b.players[Real(p)].chips,x));pot=Mathf.RoundToInt(gain*(1-x));
                if(!rang&&t>.7f){rang=true;app.Cue("chip_gather");}
            },Mathf.Max(gain,1));
            for(int q=0;q<4;q++)bank[q]=b.players[Real(q)].chips;
            gathered=1;pot=b.carry;hidePot=false;
        }
        // ------------------------------------------------------------ waiting for the next input
        IEnumerator Settle(State s){
            if(s.step!=AMon.Step.Result)showHands=null;
            var self=s.players[app.me];
            if(s.step<=AMon.Step.Reveal&&s.Waiting(app.me)){
                int n=s.step==AMon.Step.Discard?3:2;
                if(fan!=n){Layout(false);yield return Raise(n,s);}
                yield break;
            }
            fan=0;
            if(s.step<=AMon.Step.Reveal){dealt=true;Layout(false);Rest("cam_top");Go("");}
            else if(s.step==AMon.Step.Result){
                for(int p=0;p<4;p++)bank[p]=s.players[Real(p)].chips;
                pot=s.carry;Layout(false);Rest("cam_res");Go("");
                if(s.show)for(int p=0;p<4;p++)if(s.result.Contains(s.players[Real(p)].Name))for(int k=0;k<2;k++)hole[p,k].Focus(.6f);
            }else if(s.step==AMon.Step.Gift||s.actor==app.me){
                Sync(s);Layout(false);
                Rest("cam_top");Go("");
            }else if(!close){Sync(s);Layout(false);Rest("cam_top");Go("");}
        }
        void Go(string clip){idleClip=clip;idleFrom=0;}
        void Update(){
            if(app==null||data==null)return;
            if(Busy)return;
            if(fan>0){
                Fan(fan,(fan==3?Hold3:Hold2));
            }else if(idleClip!=""){
                idleFrom+=Time.unscaledDeltaTime;var c=data[idleClip];
                Look(c.View(Mathf.Min(idleFrom*MotionData.Rate,c.frames-1)));
            }
        }
        // Mouse position in pixels from the bottom left. Returns the hand index under it.
        public int Under(Vector2 mouse){
            if(!Picking)return -1;
            var ray=cam.ScreenPointToRay(mouse);int best=-1;float near=-1;
            for(int k=0;k<fan;k++){
                var t=hole[0,FanCard(fan,k)].body.transform;
                var plane=new Plane(t.up,t.position);
                if(!plane.Raycast(ray,out float d))continue;
                var q=t.InverseTransformPoint(ray.GetPoint(d));
                if(Mathf.Abs(q.x)<CardView.Width/2&&Mathf.Abs(q.z)<CardView.Height/2&&slide[k]>near){near=slide[k];best=k;}
            }
            return best;
        }
        public Vector3 FanTop(int k){var t=hole[0,FanCard(fan,k)].body.transform;return Screen(t.TransformPoint(new Vector3(0,0,CardView.Height/2)));}
    }
}
