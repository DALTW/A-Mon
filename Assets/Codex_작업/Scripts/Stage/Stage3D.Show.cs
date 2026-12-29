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
        float Step=>Mathf.Min(.05f,Time.unscaledDeltaTime)*tempo*(hurry?3.5f:1)*(queue.Count>5?4:queue.Count>2?1.8f:1);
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
            for(int p=0;p<4;p++){var q=s.players[Real(p)];bank[p]=q.chips;bet[p]=q.bet;folded[p]=q.folded;}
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
            var c=data[name];to=Mathf.Min(to,c.Length);
            for(float t=from;t<to;t+=Step){Sample(c,t,true,limit);each?.Invoke(t);yield return null;}
            Sample(c,to,true,limit);each?.Invoke(to);
        }
        void HideArms(){foreach(var a in arms)a.Hide();}
        void Layout(bool near){close=near;HideArms();hideBank=-1;hidePot=false;Arrange();}
        IEnumerator Banner(string title,string line,float seconds,Card2D kind=Card2D.Banner,int art=0,string quote=""){
            overlay=new Overlay{kind=kind,title=title,line=line,quote=quote,art=art,start=Time.unscaledTime,length=seconds/tempo};
            float end=Time.unscaledTime+overlay.length;
            while(Time.unscaledTime<end&&!hurry)yield return null;
            overlay=default;
        }
        // ------------------------------------------------------------ cards before betting
        IEnumerator NewRound(State a,State b){
            fan=0;choice=picked=hover=-1;dealt=false;held=shownBoard=0;theme=0;caption="";idleClip="";
            for(int p=0;p<4;p++){folded[p]=openUp[p]=secretUp[p]=tossed[p]=false;bet[p]=0;older[p]=0;landed[p].Clear();bank[p]=b.players[Real(p)].chips+b.ante;}
            pot=0;swept=finale=false;showHands=null;SetMap(0,-1,default);Faces(b);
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
            yield return Play("ante",.12f,99,t=>{if(!rang&&t>.75f){rang=true;app.Ring(true);pot=b.pot;}});
            hidePot=false;pot=b.pot;
            Layout(false);caption="한 분에게 세 장씩 나눠 드립니다.";
            int done=-1;
            yield return Play("deal",0,99,t=>{int n=Mathf.FloorToInt((t-.70f)/.34f);if(n>done&&n<12){done=n;app.Ring(false);}});
            caption="";held=3;Layout(false);
        }
        // Fan slots from left to right inside the hold clips.
        static readonly string[] Slot3={"h01","h00","x0"},Slot2={"h01","h00"};
        void Fan(int count,float time,bool camera=true){
            var c=data[count==3?"hold3":"hold2"];var ids=count==3?Slot3:Slot2;float f=time*MotionData.Rate;
            Sample(c,time,camera,0,null);
            int front=picked>=0?picked:-1;
            for(int k=0;k<count;k++){
                int target=front<0?k:k==front?count-1:k>front?k-1:k;
                slide[k]=Mathf.MoveTowards(slide[k],target,Time.unscaledDeltaTime*7);
                int i=Mathf.Clamp((int)slide[k],0,count-1),j=Mathf.Min(i+1,count-1);
                var pose=Pose3.Lerp(c.Card(ids[i]).At(f,bend,out _),c.Card(ids[j]).At(f,bend,out _),slide[k]-i);
                float lift=k==picked?.13f:k==hover?.07f:0;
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
            for(float t=0;t<.18f;t+=Step){Fan(count,from);yield return null;}
            var ids=count==3?Slot3:Slot2;var c=data[clip];int n=count;
            var map=new CardView[n];
            for(int k=0;k<n;k++){int slot=k==picked?n-1:k>picked?k-1:k;map[slot]=hole[0,FanCard(n,k)];map[slot].Edge(CardGold);map[slot].Focus(0);}
            bool rang=false;
            for(float t=from;t<c.Length;t+=Step){
                Sample(c,t,true,0);
                for(int i=0;i<n;i++)map[i].Place(c.Card(ids[i]).At(t*MotionData.Rate,bend,out bool bent),bent?bend:null);
                if(!rang&&t>c.Length-1){rang=true;app.Ring(false);}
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
            fan=0;HideArms();Layout(false);
            var c=data["muck"];bool rang=false;
            for(float t=0;t<c.Length;t+=Step){
                Sample(c,t,true,0,tossed[0]&&t<1.05f?"x0":null);
                if(!rang&&t>.6f){rang=true;app.Ring(false);}
                yield return null;
            }
            for(int p=0;p<4;p++)tossed[p]=true;
            swept=true;
            held=2;Faces(b);caption="";Layout(false);
        }
        IEnumerator Place2(State b){
            yield return Release(2,"hold2",Hold2);
            Faces(b);Layout(false);
        }
        IEnumerator RevealAll(State b){
            fan=0;Faces(b);Layout(false);caption="모두 골랐네요. 하나, 둘…";
            bool rang=false;
            yield return Play("reveal",0,99,t=>{if(!rang&&t>1.25f){rang=true;app.Ring(false);caption="";for(int p=0;p<4;p++)openUp[p]=true;}},0);
            for(int p=0;p<4;p++){openUp[p]=true;tossed[p]=false;}
            caption="";Layout(false);Rest("cam_top");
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
                Layout(true);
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
                    if(!rang&&t>when){rang=true;app.Ring(true);pot=a.pot+n;}
                    yield return null;
                }
                for(int i=0;i<Mathf.Min(thrown,n);i++)landed[p].Add(c.Chip(i,c.frames-1));
                bet[p]=who.bet+n;pot=a.pot+n;hideBank=-1;Arrange();HideArms();
            }
            yield return Wait(.18f);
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
                shownBoard=from;caption=line;Layout(true);bool rang=false;
                yield return Play(clip,0,99,t=>{if(!rang&&t>.8f){rang=true;app.Ring(false);}},0);
                shownBoard=to;caption="";Arrange();HideArms();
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
            yield return Banner("쇼다운","숨긴 카드를 뒤집습니다",1.7f);
            for(int p=1;p<4;p++){
                if(folded[p])continue;
                Layout(true);bool rang=false;int q=p;
                yield return Play("show"+p,0,99,t=>{if(!rang&&t>1.45f){rang=true;app.Ring(false);}},0);
                secretUp[q]=true;Layout(true);
            }
            if(!folded[0]){
                Layout(true);caption="마지막 한 장이 남았네요.";bool hit=false;
                yield return Play("slam",0,99,t=>{if(!hit&&t>1.81f){hit=true;slamAt=Time.unscaledTime;app.Ring(false);caption="";}},0);
                secretUp[0]=true;
            }
            Layout(false);
            if(b.theme>0){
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
            if(b.rule>0)yield return Banner(RuleTitle[(int)b.rule],RuleLine[(int)b.rule]+(b.suit>=0?"  ( "+Hands.Suits[b.suit]+" )":""),2.5f,b.theme>0?Card2D.Rule:Card2D.Banner,b.theme,RuleQuote[(int)b.rule]);
            showHands=b;
            if(winners.Length==1&&winners[0]>0&&b.theme==0){for(int k=0;k<2;k++)hole[winners[0],k].Focus(.6f);yield return Play("cam_win"+winners[0],0,99,null,0);}
            else Rest("cam_res");
            foreach(int w in winners)for(int k=0;k<2;k++)hole[w,k].Focus(.6f);
            yield return Wait(1.6f);
            if(app.useCutins&&players.Any(q=>q.avatar==1&&q.chips==0))yield return Banner("탈락","바론 · 칩 0개",app.cutinSeconds*2.1f,Card2D.Cutin,2);
            if(winners.Length==1)yield return Scoop(winners[0],b);
            else{pot=b.pot;}
            for(int p=0;p<4;p++)bank[p]=players[Real(p)].chips;
            if(b.carry==0)pot=0;else pot=b.carry;
        }
        [NonSerialized]public State showHands;
        [NonSerialized]public bool finale;
        IEnumerator Scoop(int p,State b){
            hidePot=true;close=true;HideArms();Arrange();
            int gain=b.pot;string clip="scoop"+p+(gain<=40?"A":"B");bool rang=false;
            yield return Play(clip,0,99,t=>{
                float x=Ease(.6f,1.6f,t);bank[p]=Mathf.RoundToInt(Mathf.Lerp(b.players[Real(p)].chips-gain,b.players[Real(p)].chips,x));pot=Mathf.RoundToInt(gain*(1-x));
                if(!rang&&t>.7f){rang=true;app.Ring(true);}
            },Mathf.Max(gain,1));
            for(int q=0;q<4;q++)bank[q]=b.players[Real(q)].chips;
            pot=b.carry;hidePot=false;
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
