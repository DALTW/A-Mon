using UnityEngine;
using System;
using System.Linq;
using System.Collections.Generic;
using static AMon.Hands;
using Object=UnityEngine.Object;
namespace AMon
{
    public sealed partial class BetaUI
    {
        readonly AMonBeta app;
        State s=>app.state;
        Art art=>app.art;
        Layout cfg=>app.layout;
        int me=>app.me;
        Seat self=>s.players[me];
        Color gold=>cfg.gold;
        Color mint=>cfg.accent;
        static readonly Color ivory=new Color32(255,245,224,255), fog=new Color32(205,191,181,255),
            ink=new Color32(22,15,24,255),dark=new Color32(20,14,25,241),rose=new Color32(255,119,119,255);
        readonly string[] phases={"버리기","한 장 공개","천사 기부","프리플랍","플랍","턴","리버","결과"};
        readonly Font font,title;
        readonly Texture2D shade,bottomShade;
        Texture2D keyed,source;
        readonly Dictionary<int,GUIStyle> styles=new Dictionary<int,GUIStyle>();
        int selection=-1,needed=1,gift=1;
        bool info,leave,join;
        string ip="127.0.0.1";
        float time=>Time.unscaledTime;
        float elapsed=>time-app.changed;
        bool modal=>info||leave;
        public BetaUI(AMonBeta owner){
            app=owner;
            font=Font.CreateDynamicFontFromOSFont(new[]{cfg.koreanFont,"맑은 고딕","Arial"},32);
            title=Font.CreateDynamicFontFromOSFont(new[]{cfg.titleFont,"Times New Roman"},90);
            shade=new Texture2D(256,1,TextureFormat.RGBA32,false);
            for(int i=0;i<256;i++)shade.SetPixel(i,0,new Color(.045f,.023f,.058f,Mathf.SmoothStep(1,0,i/255f)));
            shade.wrapMode=TextureWrapMode.Clamp;shade.Apply();
            bottomShade=new Texture2D(1,256,TextureFormat.RGBA32,false);
            for(int i=0;i<256;i++)bottomShade.SetPixel(0,i,shade.GetPixel(i,0));
            bottomShade.wrapMode=TextureWrapMode.Clamp;bottomShade.Apply();
        }
        public void Dispose(){foreach(var o in new Object[]{font,title,shade,bottomShade,keyed,vignette,band,ray})if(o)Object.Destroy(o);}
        // Knock out only the connected white studio background of the supplied portrait.
        Texture2D Dealer(){
            if(source==art.dealer[0])return keyed?keyed:source;
            if(keyed)Object.Destroy(keyed);
            source=art.dealer[0];if(!source||!source.isReadable)return source;
            var data=source.GetPixels32();int w=source.width,h=source.height;
            var queue=new Queue<int>();
            void Push(int i){
                var p=data[i];if(p.a==0||p.r<222||p.g<222||p.b<222)return;
                data[i].a=0;queue.Enqueue(i);
            }
            for(int i=0;i<h;i++){Push(i*w);Push(i*w+w-1);}
            for(int i=0;i<w;i++){Push(i);Push(data.Length-i-1);}
            while(queue.Count>0){
                int i=queue.Dequeue();
                if(i%w>0)Push(i-1);if(i%w<w-1)Push(i+1);
                if(i>=w)Push(i-w);if(i<data.Length-w)Push(i+w);
            }
            keyed=new Texture2D(w,h,TextureFormat.RGBA32,true);keyed.SetPixels32(data);keyed.Apply(true,true);return keyed;
        }
        public void Reset(){info=leave=join=false;selection=-1;gift=1;}
        public void Refresh(){
            if(s.step!=Step.Discard&&s.step!=Step.Reveal||selection>=self.cards.Length||self.done)selection=-1;
            if(s.step>=Step.Preflop)needed=Math.Min(self.chips,s.raise+s.Owed(self));
            gift=Mathf.Clamp(gift,1,Math.Max(1,Math.Min(5,self.chips-1)));
        }
        static Color Fade(Color c,float a){c.a*=a;return c;}
        void Box(Rect r,Color c,float radius=0,float border=0){
            GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,border,radius);
        }
        void Pic(Rect r,Texture tex,Color? color=null,ScaleMode mode=ScaleMode.StretchToFill){
            if(!tex)return;
            var prev=GUI.color;GUI.color=color??Color.white;GUI.DrawTexture(r,tex,mode);GUI.color=prev;
        }
        void Text(Rect r,string text,int size,Color col,bool bold=false,TextAnchor align=TextAnchor.MiddleCenter,bool serif=false){
            int id=size*1000+(int)align*10+(bold?1:0)+(serif?2:0);
            if(!styles.TryGetValue(id,out var st)){
                st=new GUIStyle{font=serif?title:font,fontSize=size,alignment=align,fontStyle=bold?FontStyle.Bold:FontStyle.Normal,clipping=TextClipping.Clip};
                styles.Add(id,st);
            }
            st.normal.textColor=col;GUI.Label(r,text,st);
        }
        void Label(float x,float y,float w,float h,string t,int size,Color c,bool b=false)=>Text(new Rect(x,y,w,h),t,size,c,b);
        void Line(float x,float y,float w,Color color)=>Box(new Rect(x,y,w,1.5f),color);
        bool Click(Rect r){
            var e=Event.current;
            if(e.type==EventType.MouseDown&&e.button==0&&r.Contains(e.mousePosition)){e.Use();return true;}
            return false;
        }
        bool Button(float x,float y,float w,float h,string t,bool primary=false,bool on=true,bool popup=false,Color? tint=null,int size=21){
            var r=new Rect(x,y,w,h);var c=tint??gold;
            on&=!modal||popup;
            bool hover=on&&r.Contains(Event.current.mousePosition);
            Box(new Rect(x,y+4,w,h),Fade(Color.black,.43f),10);
            Box(r,primary?(on?Color.Lerp(c,Color.white,hover?.3f:0):new Color(.31f,.25f,.25f)):hover?Color.Lerp(ink,c,.22f):dark,10);
            Box(r,Fade(c,on?(hover?1:.56f):.18f),10,1.5f);
            Label(x,y-1,w,h,t,size,primary&&on?ink:Fade(primary?ivory:c,on?1:.42f),true);
            bool hit=on&&Click(r);if(hit&&app.stage)app.Cue("button_click");return hit;
        }
        void Bust(Texture2D tex,float x,float top,float height,float fullHeight,float drift=0){
            if(!tex)return;
            float w=fullHeight*tex.width/tex.height;
            GUI.BeginGroup(new Rect(x-w/2,top,w,height));
            Pic(new Rect(0,drift,w,fullHeight),tex);
            GUI.EndGroup();
        }
        void Brand(float x,float y,float w,int size){
            Text(new Rect(x,y+5,w,size*1.4f),"A-Mon",size,Fade(Color.black,.84f),true,TextAnchor.MiddleCenter,true);
            Text(new Rect(x,y,w,size*1.4f),"A-Mon",size,gold,true,TextAnchor.MiddleCenter,true);
        }
        public void Draw(){
            float scale=Math.Min(Screen.width/1600f,Screen.height/900f);
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1600*scale)/2,(Screen.height-900*scale)/2,0),Quaternion.identity,Vector3.one*scale);
            GUI.BeginGroup(new Rect(0,0,1600,900));
            if(s==null)Lobby();else if(app.stage)StageView();else if(app.skin)VideoTable();else Game();
            if(info)Help();
            else if(leave){
                Box(new Rect(0,0,1600,900),Fade(Color.black,.75f));
                Panel(500,326,600,240);
                Label(510,357,580,62,app.room!=null&&app.Host?"방을 닫고 모두 나가시겠어요?":"게임을 나가시겠어요?",28,ivory,true);
                if(Button(545,460,240,60,"계속하기",true,true,true))leave=false;
                if(Button(815,460,240,60,"나가기",false,true,true))app.Back();
            }
            GUI.EndGroup();
        }
        void Panel(float x,float y,float w,float h,Color? c=null){
            Box(new Rect(x,y,w,h),dark,15);
            Box(new Rect(x,y,w,h),Fade(c??gold,.61f),15,1.5f);
        }
        void Lobby(){
            Pic(new Rect(0,0,1600,900),app.skin&&app.skin.hall?app.skin.hall:art.hall,new Color(.68f,.60f,.59f),ScaleMode.ScaleAndCrop);
            Box(new Rect(0,0,1600,900),Fade(ink,.2f));
            float a=4*Mathf.Sin(time*1.3f);
            Bust(art.cast[1],854,110+a,810,1270);
            Bust(art.cast[3],1375,142-a,800,1190);
            Bust(art.cast[2],1190,244+a,800,1550);
            Bust(art.cast[0],875,276-a,820,1450);
            Pic(new Rect(0,0,1080,900),shade);
            Pic(new Rect(0,0,840,900),shade);
            Pic(new Rect(0,610,1600,290),bottomShade);
            Line(116,144,105,gold);Line(521,144,105,gold);
            Label(220,119,300,48,"A N G E L    ×    D E V I L",19,gold,true);
            Brand(50,150,640,135);
            Label(70,329,600,50,"천사와 악마의 홀덤",30,ivory,true);
            Label(70,382,600,42,"4인 테이블     /     48장     /     "+app.stakes.startingChips+" 칩",20,fog);
            if(app.room!=null){
                bool host=app.Host;
                Label(90,472,560,50,app.joined==0?"연결 중…":(host?"내 방":"참가 완료")+"     "+app.joined+" / 4",27,gold,true);
                Label(10,527,720,44,host?app.room.address+"     TCP "+app.port:"방장이 시작할 때까지 기다려 주세요",19,ivory);
                if(host&&Button(137,590,466,64,app.joined==4?"게임 시작":"남은 자리 AI로 시작",true)){app.Begin();return;}
                if(Button(137,673,466,55,"돌아가기"))app.Back();
            }else if(join){
                Label(130,459,480,40,"방장의 IPv4 주소   /   포트 "+app.port,20,ivory,true);
                var style=new GUIStyle(GUI.skin.textField){fontSize=26,font=font,alignment=TextAnchor.MiddleCenter};
                ip=GUI.TextField(new Rect(137,515,466,60),ip,15,style);
                if(Button(137,596,466,63,"방 참가",true)){app.Connect(ip);return;}
                if(Button(137,674,466,55,"돌아가기"))join=false;
            }else{
                if(Button(137,475,466,74,"혼자 플레이     ·     AI  3명",true)){app.Begin();return;}
                if(Button(137,568,224,61,"LAN 방 만들기")){app.Connect(null);return;}
                if(Button(379,568,224,61,"LAN 참가")){join=true;app.notice="";}
                if(Button(137,648,466,58,"게임 방법"))info=true;
            }
            Label(15,750,710,43,app.notice,18,rose);
            Label(90,812,560,40,app.stage?"B E T A      /      0 . 3":app.skin?"B E T A      /      0 . 2":"B E T A      /      0 . 1",16,fog,true);
            if(Button(1440,805,118,50,"종료",false,true,false,null,18)){
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying=false;
#else
                Application.Quit();
#endif
            }
        }
        void Card(float x,float y,float w,int id,float rotation=0,bool focus=false,float alpha=1,float flip=1){
            float h=w*1.34f;var prev=GUI.matrix;
            Vector3 pivot=new Vector3(x,y,0);
            GUI.matrix=prev*Matrix4x4.TRS(pivot,Quaternion.Euler(0,0,rotation),Vector3.one)*Matrix4x4.Translate(-pivot);
            w*=flip;
            var r=new Rect(x-w/2,y-h/2,w,h);
            if(id==-2){
                Box(r,Fade(ink,.61f),8);Box(r,Fade(gold,.49f),8,1.6f);
                Label(r.x,r.y,w,h,"♦",22,Fade(gold,.26f));
            }else{
                if(focus)Box(new Rect(r.x-7,r.y-7,w+14,h+14),Fade(mint,.34f),11);
                Box(new Rect(r.x+2,r.y+6,w+3,h+2),Fade(Color.black,.52f*alpha),8);
                Box(new Rect(r.x-2,r.y-2,w+4,h+4),Fade(focus?mint:gold,alpha),8);
                Pic(r,id<0?art.back:art.cards[id],Fade(Color.white,alpha));
            }
            GUI.matrix=prev;
        }
        void Player(int id,Vector2 center,bool far){
            var p=s.players[id];float x=center.x,y=center.y;
            bool active=s.actor==id,fold=p.folded,done=s.step==Step.Result;
            var c=active?mint:fold?fog:gold;
            float width=far?296:270;
            if(!far)Bust(art.cast[p.avatar],x,y-213,175,588*cfg.portraitScale,2*Mathf.Sin(time*2+id));
            Panel(x-width/2,y-41,width,82,c);
            if(far)Bust(art.cast[p.avatar],x-96,y-59,96,340*cfg.portraitScale);
            float dx=far?x+32:x;
            Label(dx-108,y-35,216,34,(p.bot?"AI   ":"")+p.Name+"     "+p.chips,23,active?mint:ivory,true);
            string line=fold?"폴드":done?p.hand:active?"베팅 중":s.step<=Step.Gift?(p.done?"선택 완료":"선택 중"):p.chips==0?"올인":p.action==""?"대기":p.action;
            Label(dx-107,y,214,34,line,18,c,true);
            if(s.button==id)Badge(x+width/2-12,y-36);
            int count=s.step==Step.Discard?3:2;
            float w=far?60:78;
            for(int i=0;i<count;i++){
                int card=i<p.cards.Length?p.cards[i]:-1;
                float xx=x+(i-(count-1)*.5f)*(w+8);
                Card(xx,y+(far?95:112),w,card,0,false,fold?.27f:1);
            }
            if(!far&&p.paid>0&&!done)Label(x-100,y+173,200,33,"베팅   "+p.paid,19,ivory,true);
            if(done)Label(x-105,y+(far?141:171),210,33,Delta(p),21,p.chips>=p.start?mint:rose,true);
        }
        string Delta(Seat p)=>(p.chips-p.start).ToString("+0;-0;0");
        void Badge(float x,float y){
            Box(new Rect(x-16,y-16,32,32),gold,16);
            Label(x-16,y-17,32,32,"D",18,ink,true);
        }
        void Game(){
            bool end=s.step==Step.Result;
            int theme=s.theme;
            var d=cfg.dealerCenter;
            Bust(theme==0?Dealer():art.dealer[theme],d.x,d.y-70,196,theme==0?530*cfg.dealerScale:231*cfg.dealerScale,2*Mathf.Sin(time*1.7f));
            Box(new Rect(0,0,1600,64),dark);
            Line(0,63,1600,Fade(gold,.5f));Brand(24,5,150,37);
            Label(191,0,140,64,"제 "+s.round+" 판",22,ivory,true);
            Label(330,0,145,64,"앤티   "+s.ante,20,gold);
            Label(531,0,538,64,end?(s.show?"쇼다운    /    "+Modes[(int)s.rule]+(s.suit>=0?"    "+Suits[s.suit]:""):"폴드 승리"):phases[(int)s.step],24,mint,true);
            if(Button(1291,10,145,43,"게임 방법",false,true,false,null,17))info=true;
            if(Button(1449,10,125,43,"나가기",false,true,false,null,17))leave=true;
            Player((me+1)%4,cfg.leftSeat,false);
            Player((me+2)%4,cfg.farSeat,true);
            Player((me+3)%4,cfg.rightSeat,false);
            Panel(938,97,260,102);
            Label(948,107,240,32,end?"이번 판":s.step<=Step.Gift?"딜러  ·  아몬":"최근 행동",17,gold,true);
            Label(944,145,248,38,end?s.result:s.news==""?"카드 분배":s.news,18,ivory,true);
            Box(new Rect(780,284,176,51),dark,25);Box(new Rect(780,284,176,51),Fade(gold,.6f),25,1.5f);
            Label(784,283,168,51,"POT    "+s.pot,25,gold,true);
            if(s.step>=Step.Preflop&&s.step<Step.Result&&s.news!=""&&s.news.Any(char.IsDigit)){
                float t=Mathf.Clamp01((time-app.acted)/.46f);
                if(t<1){
                    int seat=Array.FindIndex(s.players,p=>s.news.StartsWith(p.Name));
                    var from=new[]{new Vector2(745,662),cfg.leftSeat,cfg.farSeat,cfg.rightSeat}[(seat-me+4)%4];
                    var pos=Vector2.Lerp(from,new Vector2(742,310),t);
                    pos.y-=80*Mathf.Sin(t*Mathf.PI);
                    Box(new Rect(pos.x-17,pos.y-12,34,24),gold,12);
                    Box(new Rect(pos.x-12,pos.y-9,24,18),ink,10,4);
                }
            }
            for(int i=0;i<5;i++){
                var xy=cfg.boardCenter;
                float w=cfg.boardWidth,x=xy.x+(i-2)*(w+13);
                bool face=i<s.board.Length;
                float t=Mathf.Clamp01((elapsed-.08f*i)/app.dealDuration);
                if(end||i<(s.step==Step.Turn?3:s.step==Step.River?4:0))t=1;
                Card(x,xy.y,w,face?(t<.5f?-1:s.board[i]):-2,0,false,1,face?Mathf.Max(.04f,Mathf.Abs(1-2*t)):1);
            }
            Panel(118,617,301,105,s.actor==me?mint:gold);
            Bust(art.cast[self.avatar],182,575,143,435*cfg.portraitScale);
            Label(242,628,164,40,self.Name+"   ·   나",22,mint,true);
            Label(242,672,164,37,self.chips+" 칩",23,ivory,true);
            if(s.button==me)Badge(414,619);
            if(!end){
                Panel(1181,617,301,105);
                Label(1190,628,283,36,"내 베팅     "+self.paid,21,ivory,true);
                Label(1190,669,283,36,self.folded?"폴드":self.chips==0?"올인":"콜 필요     "+s.Owed(self),19,gold);
            }
            bool choosing=s.Waiting(me)&&s.step<=Step.Reveal;
            float step=cfg.handWidth*(choosing?.91f:.78f);
            int count=self.cards.Length;
            var mouse=Event.current.mousePosition;
            int hover=choosing&&!modal&&Mathf.Abs(mouse.y-cfg.handCenter.y)<cfg.handWidth*.8f?
                Mathf.RoundToInt((mouse.x-cfg.handCenter.x)/step+(count-1)*.5f):-1;
            if(hover>=0&&hover<count&&Click(new Rect(0,0,1600,900)))selection=hover;
            for(int j=0;j<count;j++){
                int i=selection>=0&&selection<count?(j==count-1?selection:j>=selection?j+1:j):j;
                float k=i-(count-1)*.5f;
                bool focus=choosing&&selection==i;
                float t=s.step==Step.Discard?Mathf.SmoothStep(0,1,(elapsed-i*.075f)/app.dealDuration):1;
                float x=cfg.handCenter.x+k*step*t,y=cfg.handCenter.y+k*k*9-(focus?32:hover==i?17:0);
                Card(x,Mathf.Lerp(244,y,t),cfg.handWidth,self.cards[i],k*cfg.fanDegrees*t,focus,self.folded?.52f:1);
                if(s.step>=Step.Gift){
                    Box(new Rect(x-34,y+47,68,29),ink,7);
                    Label(x-34,y+46,68,29,i==0?"공개":"비밀",16,i==0?mint:gold,true);
                }
            }
            Box(new Rect(0,766,1600,134),dark);Line(0,766,1600,gold);
            if(app.useCutins&&app.cut>=0&&time-app.cutTime<app.cutinSeconds){
                float u=(time-app.cutTime)/app.cutinSeconds;
                Pic(new Rect(1130+470*Mathf.Pow(2*u-1,8),260,470,264),art.cutins[app.cut]);
            }
            if(end)Outcome();else Actions();
        }
        void Actions(){
            if(!s.Waiting(me)){
                string msg=self.folded?"폴드했습니다  ·  남은 플레이어의 경기를 관전합니다":s.actor>=0?s.players[s.actor].Name+"의 베팅 차례입니다":"다른 플레이어의 선택을 기다립니다";
                Label(0,793,1600,72,msg,26,ivory,true);return;
            }
            if(s.step<=Step.Reveal){
                bool discard=s.step==Step.Discard;
                Label(245,788,630,46,discard?"버릴 카드 한 장을 선택하세요":"공개할 카드 한 장을 선택하세요",26,ivory,true);
                Label(245,837,630,31,discard?"버린 카드는 끝까지 공개되지 않습니다":"모두 선택하면 동시에 공개합니다",18,fog);
                if(Button(948,798,325,66,discard?"한 장 버리기":"이 카드 공개",true,selection>=0)){
                    int chosen=selection;selection=-1;app.Choose(discard?"discard":"reveal",chosen);
                }
            }else if(s.step==Step.Gift){
                Label(80,784,590,49,s.players[self.target].Name+"에게 "+gift+"칩 기부",24,ivory,true);
                Label(80,834,590,37,"다음 판 천사 보장 추첨 확률   "+gift*app.live.chancePerChip+"%",18,gold);
                if(Button(690,797,74,66,"−",false,gift>1))gift--;
                if(Button(783,797,74,66,"+",false,gift<5&&gift<self.chips-1))gift++;
                if(Button(904,797,236,66,"건너뛰기"))app.Choose("gift",0);
                else if(Button(1164,797,272,66,"기부하기",true))app.Choose("gift",gift);
            }else{
                int owe=s.Owed(self),min=owe+s.raise,max=self.chips;
                bool raise=!self.acted&&max>=min;
                if(Button(62,799,157,66,"폴드",false,true,false,rose)){app.Choose("fold");return;}
                if(Button(242,799,250,66,owe==0?"체크":owe>=max?"올인 콜  "+max:"콜  "+owe,true,true,false,mint)){app.Choose("call");return;}
                Label(525,782,401,36,raise?"추가로 낼 칩     "+needed:"레이즈 불가",19,ivory,true);
                if(raise){
                    if(Button(529,824,53,45,"−",false,needed>min))needed--;
                    if(!modal&&min<max)needed=Mathf.RoundToInt(GUI.HorizontalSlider(new Rect(597,840,263,30),needed,min,max));
                    if(Button(876,824,53,45,"+",false,needed<max))needed++;
                }
                if(Button(968,799,282,66,(s.price==0?"벳  ":"레이즈  ")+needed,true,raise)){app.Choose("bet",needed);return;}
                if(Button(1274,799,261,66,"올인   "+max,false,!self.acted&&max>owe,false,rose))app.Choose("bet",max);
            }
        }
        void Ranking(){
            Panel(463,210,674,502);
            Label(470,237,660,55,"최종 순위",35,gold,true);
            int i=0;
            foreach(var p in s.players.OrderByDescending(p=>p.chips)){
                float y=318+i++*81;
                Line(515,y,566,Fade(gold,.26f));
                int rank=p.chips==0?4:1+s.players.Count(q=>q.chips>p.chips);
                Label(512,y,125,78,(s.players.Count(q=>q.chips==p.chips)>1?"공동 ":"")+rank+"위",23,gold,true);
                Label(655,y,280,78,p.Name+(p==self?"    나":""),25,p==self?mint:ivory,true);
                Label(923,y,159,78,p.chips+" 칩",23,ivory,true);
            }
        }
        void Outcome(){
            float panelX=app.skin?1243:1150,width=app.skin?326:355;
            Panel(panelX,600,width,141);
            Label(panelX+5,610,width-10,39,s.result,s.result.Length>13?18:23,gold,true);
            Label(panelX+5,653,width-10,34,(self.folded?"폴드":self.hand)+"    "+Delta(self),20,mint,true);
            Label(panelX+5,694,width-10,32,s.over?"게임 종료":"정산 완료",17,fog);
            if(s.over)Ranking();
            Label(31,783,1030,47,(s.show?Modes[(int)s.rule]+"    /    ":"")+s.result,25,gold,true);
            Label(30,831,1030,41,s.detail==""?string.Join("      ",s.players.Select(p=>p.Name+"  "+Delta(p))):s.detail,18,ivory);
            if(app.Host){
                if(Button(1110,798,379,68,s.over?"새 게임":"다음 판   →",true)){
                    if(s.over)app.Begin();else app.Choose("next");
                }
            }else Label(1080,798,440,68,"방장의 시작을 기다립니다",21,ivory,true);
        }
        float Volume(float y,string name,float value){
            Label(268,y,110,36,name,17,gold,true);Label(578,y,54,36,Mathf.RoundToInt(value*100).ToString(),17,ivory);
            return GUI.HorizontalSlider(new Rect(388,y+10,185,30),value,0,1);
        }
        void Help(){
            Box(new Rect(0,0,1600,900),Fade(Color.black,.78f));
            Panel(229,87,1142,725);
            Label(240,110,1120,60,"A-Mon   /   게임 방법",30,gold,true);
            var r=app.live;
            string[] rows={
                "각자 "+r.startingChips+"칩으로 시작합니다. 앤티는 "+r.firstAnte+"칩부터 "+r.handsPerIncrease+"판마다 "+r.anteStep+"칩씩 오릅니다. 한 명이라도 탈락하면 끝납니다.",
                "카드 3장 중 1장을 버리고 1장을 공개하세요. 프리플랍, 플랍, 턴, 리버에 베팅합니다.",
                "공개 천사   쇼다운 패배 시 "+r.refund+"% 환급     /     공개 악마   승리 시 상대 베팅의 "+r.levy+"% 추가 징수",
                "쇼다운에 남은 사람의 개인 카드만 세어 모드를 정합니다. 공용 카드는 모드를 바꾸지 않습니다.",
                "일반     특수 카드가 없으면 7장 중 가장 강한 5장으로 겨룹니다. 플러시가 풀하우스를 이깁니다.",
                "천사     숫자 패의 투페어 이상이 우선합니다. 없으면 공개 천사, 남은 칩이 적은 순입니다.",
                "역족보     악마만 있으면 가장 약한 5장이 이깁니다. 숫자 패의 7 이하 하이카드가 우선합니다.",
                "균형     특수 카드 수가 같으면 그중 한 장을 뽑아 같은 무늬의 개인 숫자 카드를 비교합니다.",
                "천사 우세     천사가 더 많으면 개인 카드 중 높은 카드부터 비교합니다.",
                "악마 우세     악마가 더 많으면 악마가 없는 사람끼리 낮은 카드부터 비교합니다."};
            for(int i=0;i<rows.Length;i++)Text(new Rect(295,182+i*51,1010,49),rows[i],19,i<3?ivory:i==3?mint:fog,false,TextAnchor.MiddleLeft);
            if(app.stage){
                float effects=Volume(706,"효과음",app.soundVolume),music=Volume(752,"배경음악",app.musicVolume);
                if(Mathf.Abs(effects-app.soundVolume)>.004f)app.SetVolume(effects);
                if(Mathf.Abs(music-app.musicVolume)>.004f)app.SetMusic(music,true);
                Text(new Rect(972,698,392,106),"배경음악   \"Deadly Roulette\" Kevin MacLeod (incompetech.com)\nLicensed under Creative Commons: By Attribution 4.0\ncreativecommons.org/licenses/by/4.0/   (Trimmed for looping)\n효과음   ElevenLabs (elevenlabs.io)",12,fog,false,TextAnchor.MiddleLeft);
            }
            if(Button(646,722,308,57,"닫기",true,true,true))info=false;
        }
    }
}
