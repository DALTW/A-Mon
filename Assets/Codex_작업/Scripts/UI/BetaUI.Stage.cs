using UnityEngine;
using System;
using System.Linq;
using static AMon.Hands;
namespace AMon
{
    // Beta03 overlay. Follows the v11 film: seat plates, my cards, captions and full-screen cut-ins over the 3D table.
    public sealed partial class BetaUI
    {
        Stage3D stage=>app.stage;
        Texture2D vignette,band;
        static readonly Color plate=new Color32(16,12,18,236),red=new Color32(214,36,58,255),violet=new Color32(112,58,190,255),sky=new Color32(38,108,196,255);
        bool deciding=>!stage.Busy&&s.step>=Step.Preflop&&s.step<Step.Result&&s.actor==me;
        void Soft(){
            if(vignette)return;
            const int n=128;vignette=new Texture2D(n,n,TextureFormat.RGBA32,false);
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                float dx=(x+.5f)/n*2-1,dy=(y+.5f)/n*2-1,r=Mathf.Sqrt(dx*dx*.86f+dy*dy*.9f);
                vignette.SetPixel(x,y,new Color(.02f,.01f,.02f,Mathf.SmoothStep(0,.62f,(r-.55f)/.8f)));
            }
            vignette.wrapMode=TextureWrapMode.Clamp;vignette.Apply();
            band=new Texture2D(256,1,TextureFormat.RGBA32,false);
            for(int i=0;i<256;i++){float x=Mathf.Abs(i/127.5f-1);band.SetPixel(i,0,new Color(.063f,.035f,.055f,Mathf.Clamp01(1.35f-Mathf.Pow(x,2.2f)*1.35f)*.88f));}
            band.wrapMode=TextureWrapMode.Clamp;band.Apply();
        }
        float Unit=>Math.Min(Screen.width/1600f,Screen.height/900f);
        Vector2 Pixels(Vector2 p)=>new Vector2((Screen.width-1600*Unit)/2+p.x*Unit,Screen.height-(Screen.height-900*Unit)/2-p.y*Unit);
        Vector2 Point(Vector3 px)=>new Vector2((px.x-(Screen.width-1600*Unit)/2)/Unit,(Screen.height-px.y-(Screen.height-900*Unit)/2)/Unit);
        void Stroke(Rect r,string text,int size,Color c,Color edge,float w,TextAnchor align=TextAnchor.MiddleCenter,bool serif=true){
            for(int i=0;i<8;i++){float a=i*Mathf.PI/4;Text(new Rect(r.x+Mathf.Cos(a)*w,r.y+Mathf.Sin(a)*w,r.width,r.height),text,size,edge,true,align,serif);}
            Text(r,text,size,c,true,align,serif);
        }
        void Tag(float cx,float y,string text,Color c,int size=16){
            float w=styleWidth(text,size)+22;
            Box(new Rect(cx-w/2,y,w,size*1.65f),c,6);Label(cx-w/2,y-1,w,size*1.65f,text,size,Color.white,true);
        }
        readonly GUIContent measured=new GUIContent();
        float styleWidth(string text,int size){
            Text(new Rect(-900,-900,1,1),"",size,Color.clear,true);
            measured.text=text;return styles[size*1000+(int)TextAnchor.MiddleCenter*10+1].CalcSize(measured).x;
        }
        // Pictures shown for a seat follow what the 3D table has revealed so far.
        int Shown(int seat,int k){
            var p=s.players[(me+seat)%4];
            if(k>=p.cards.Length)return -1;
            if(seat==0)return stage.dealt?p.cards[k]:-1;
            bool open=k==0?stage.openUp[seat]:k==1&&stage.secretUp[seat];
            int id=open?stage.CardAt(seat,k):-1;return id;
        }
        void Plate(int seat){
            int id=(me+seat)%4;var p=s.players[id];var c=stage.Accent(seat);
            bool wide=stage.Wide&&stage.Above&&stage.dealt&&s.step>Step.Reveal&&!laddered;
            float w=232,h=62;
            var at=wide?new[]{new Vector2(372,768),new Vector2(120,250),new Vector2(372,62),new Vector2(1248,250)}[seat]:new Vector2(325+240*seat,14);
            bool active=!stage.Busy&&s.actor==id&&s.step<Step.Result||stage.Busy&&stage.says==seat&&time-stage.sayAt<2;
            bool fold=stage.folded[seat];
            var r=new Rect(at.x,at.y,w,h);
            Box(r,plate,8);if(active)Box(r,Fade(c,.16f),8);
            Box(r,Fade(c,fold?.35f:1),8,active?3:1.8f);
            Text(new Rect(r.x+11,r.y+5,120,26),(seat+1)+"P  "+(seat==0?p.Name+" (나)":p.Name),16,Fade(c,fold?.5f:1),true,TextAnchor.MiddleLeft);
            Coin(new Vector2(r.x+22,r.y+44));
            Text(new Rect(r.x+37,r.y+30,80,28),stage.bank[seat].ToString(),20,Fade(ivory,fold?.5f:1),true,TextAnchor.MiddleLeft);
            if(s.button==id)Badge(r.x+103,r.y+44);
            int n=s.step==Step.Discard?3:2;float cw=n==3?30:36;
            for(int k=0;k<n;k++){
                int card=Shown(seat,k);
                Pic(new Rect(r.xMax-(n-k)*(cw+3)-6,r.y+(h-cw*1.34f)/2,cw,cw*1.34f),card<0?art.back:art.cards[card],Fade(Color.white,fold?.35f:1));
            }
            string tag="";Color tone=sky;
            var result=stage.showHands;
            if(fold){tag="폴드";tone=new Color32(78,70,80,255);}
            else if(result!=null){tag=result.players[id].hand;bool won=(result.result.EndsWith("승리")||result.result.EndsWith("분배"))&&result.result.Contains(p.Name);tone=won?new Color32(28,132,82,255):violet;if(won)tag+="  승리";if(s.step==Step.Result&&!stage.Busy)tag+="   "+Delta(p);}
            else if(stage.says==seat&&time-stage.sayAt<4.5f&&s.step>=Step.Preflop){tag=stage.saying;tone=tag.StartsWith("콜")||tag.StartsWith("체크")?sky:red;}
            else if(s.step<=Step.Reveal&&stage.dealt){tag=p.done?"준비 완료":s.step==Step.Discard?"버릴 카드 고르는 중":"공개 카드 고르는 중";tone=p.done?new Color32(28,132,82,255):new Color32(62,52,84,255);}
            else if(s.step==Step.Result&&!stage.Busy)tag=Delta(p);
            else if(p.chips==0&&s.step>Step.Gift&&s.step<Step.Result){tag="올인";tone=red;}
            if(tag!="")Tag(r.center.x,r.yMax+5,tag,tone,15);
        }
        void Coin(Vector2 p){Box(new Rect(p.x-9,p.y-9,18,18),ivory,9);Box(new Rect(p.x-9,p.y-9,18,18),new Color32(40,30,30,255),9,3);Box(new Rect(p.x-4,p.y-4,8,8),gold,4);}
        void MyCards(){
            if(!stage.dealt||stage.Picking||s.step<=Step.Discard||self.cards.Length!=2)return;
            var c=stage.Accent(0);var r=new Rect(20,690,214,194);
            Box(r,plate,11);Box(r,c,11,2.5f);Label(r.x,r.y+4,r.width,30,"내 패",19,c,true);
            for(int i=0;i<2;i++){
                int k=s.step>Step.Reveal?1-i:i;var q=new Rect(r.x+17+93*i,r.y+37,86,115);
                Pic(q,art.cards[self.cards[k]],Fade(Color.white,stage.folded[0]?.4f:1));Box(q,Fade(gold,.8f),4,1.3f);
                if(s.step>Step.Reveal)Tag(q.center.x,q.yMax+7,k==0?"공개":"비밀",k==0?new Color32(168,128,44,255):new Color32(126,30,48,255),15);
            }
        }
        void Dust(){
            if(stage.theme==0)return;
            bool devil=stage.theme==2;
            for(int i=0;i<44;i++){
                float a=Mathf.Repeat(Mathf.Sin(i*91.7f)*437.5f,1),b=Mathf.Repeat(Mathf.Sin(i*37.3f)*911.1f,1),v=.5f+b;
                float y=devil?Mathf.Repeat(b-time*.1f*v,1.1f)-.05f:Mathf.Repeat(b+time*.06f*v,1.1f)-.05f;
                float x=a+(devil?.02f:.035f)*Mathf.Sin(time*1.2f*v+i),q=devil?.55f+.45f*Mathf.Sin(time*7*v+i):.8f;
                float d=(devil?3:7)*v;
                Box(new Rect(x*1600,y*900,d,devil?d*1.5f:d*(.3f+.7f*Mathf.Abs(Mathf.Cos(time*1.7f*v+i)))),devil?new Color(1,.47f,.12f,q):new Color(1,.98f,.91f,q*.8f),d*.5f);
            }
        }
        void StageView(){
            Soft();var e=Event.current;
            Pic(new Rect(0,0,1600,900),vignette);
            Dust();
            bool full=stage.overlay.kind>=Stage3D.Card2D.Intro;
            if(!full){
                Panel(16,14,196,74);
                Label(20,17,188,32,stage.showHands!=null?"쇼다운 · "+Modes[(int)stage.showHands.rule]:stage.finale?s.step==Step.Result?"폴드 승리":"승부":phases[(int)s.step],20,ivory,true);
                Label(20,51,188,28,"제 "+s.round+"판   ·   앤티 "+s.ante,15,fog);
                for(int i=0;i<4;i++)Plate(i);
                MyCards();
                if(stage.PotShown&&s.step>Step.Reveal){var q=Point(stage.Screen(stage.PotAnchor));if(q.x>260&&q.x<1340&&q.y>120&&q.y<850)Tag(q.x,q.y-13,"팟  "+stage.pot,new Color32(128,92,24,235),18);}
                if(!deciding){
                    Box(new Rect(1404,806,176,76),plate,9);Box(new Rect(1404,806,176,76),Fade(gold,.7f),9,1.5f);
                    Label(1404,810,176,28,"팟",15,fog);Label(1404,834,176,42,stage.pot.ToString(),28,gold,true);
                }
                if(Button(1398,14,92,40,"방법",false,true,false,null,16))info=true;
                if(Button(1498,14,86,40,"나가기",false,true,false,null,16))leave=true;
            }
            if(stage.Picking)Choosing();
            else if(!stage.Busy){
                if(s.step==Step.Gift&&s.Waiting(me))GiftBox();
                else if(deciding)Betting();
                else if(s.step==Step.Result)Settled();
                else if(self.folded)Caption("폴드했습니다. 남은 승부를 지켜봅니다.");
                else if(s.step<=Step.Gift)Caption("다른 플레이어의 선택을 기다립니다.");
            }
            if(stage.caption!="")Caption(stage.caption);
            if(laddered&&!full)Ladder();
            float slam=time-stage.slamAt;
            if(slam<.9f){
                float k=1+.35f*Mathf.Exp(-slam*14);
                for(int i=0;i<26&&slam<.4f;i++){
                    var old=GUI.matrix;var p=new Vector3(800,470,0);
                    GUI.matrix=old*Matrix4x4.TRS(p,Quaternion.Euler(0,0,i*13.85f+i%3*3),Vector3.one)*Matrix4x4.Translate(-p);
                    Box(new Rect(1210+i%4*36,469,420,1.5f+i%3),Fade(Color.white,.5f*(1-slam/.4f)));GUI.matrix=old;
                }
                Stroke(new Rect(180,190,420,190),"탁!",Mathf.RoundToInt(118*k),new Color32(250,222,150,255),new Color32(40,16,12,255),5);
            }
            Cards2D();
            if(stage.Busy&&!modal&&e.type==EventType.MouseDown&&e.button==0){stage.Hurry();e.Use();}
        }
        void Caption(string text)=>Stroke(new Rect(250,846,1100,38),text,22,Color.white,Fade(Color.black,.85f),2,TextAnchor.MiddleCenter,false);
        void Choosing(){
            var e=Event.current;bool toss=s.step==Step.Discard;
            stage.hover=modal?-1:stage.Under(Pixels(e.mousePosition));
            Caption(toss?"세 장 중 버릴 한 장을 고르세요":"모두에게 보여 줄 한 장을 고르세요");
            if(stage.picked>=0){
                var p=Point(stage.FanTop(stage.picked));
                Tag(p.x,p.y-36,toss?"버리기":"이 카드 공개",toss?red:new Color32(168,128,44,255),19);
                if(Button(1300,730,280,66,toss?"한 장 버리기":"이 카드 공개",true)){Confirm(toss);return;}
            }
            if(!modal&&e.type==EventType.MouseDown&&e.button==0&&stage.hover>=0){
                e.Use();
                if(stage.hover==stage.picked)Confirm(toss);else stage.picked=stage.hover;
            }
        }
        void Confirm(bool toss){int k=stage.picked;stage.Pick(k);app.Choose(toss?"discard":"reveal",k);}
        void GiftBox(){
            Panel(560,690,1020,176);
            Label(580,703,640,46,s.players[self.target].Name+"에게 "+gift+"칩 기부",25,ivory,true);
            Label(580,750,640,34,"다음 판 천사 보장 추첨 확률   "+gift*app.live.chancePerChip+"%",18,gold);
            if(Button(790,792,90,58,"−",false,gift>1))gift--;
            if(Button(900,792,90,58,"+",false,gift<5&&gift<self.chips-1))gift++;
            if(Button(1240,708,310,62,"기부하기",true))app.Choose("gift",gift);
            else if(Button(1240,788,310,62,"건너뛰기"))app.Choose("gift",0);
        }
        void Betting(){
            int owe=s.Owed(self),min=owe+s.raise,max=self.chips;
            bool raise=!self.acted&&max>=min;const float w=156,y=810;
            float x=1580-w*4-24;var c=stage.Accent(0);
            Box(new Rect(x,y-116,w*4+24,104),plate,10);Box(new Rect(x,y-116,w*4+24,104),Fade(c,.6f),10,1.5f);
            Text(new Rect(x+18,y-110,150,38),"내 차례",22,c,true,TextAnchor.MiddleLeft);
            Text(new Rect(x+150,y-110,480,38),"팟 "+s.pot+"     콜 필요 "+owe+"     남은 칩 "+max,18,ivory,true,TextAnchor.MiddleRight);
            if(raise){
                if(Button(x+18,y-65,52,42,"−",false,needed>min))needed--;
                if(!modal&&min<max)needed=Mathf.RoundToInt(GUI.HorizontalSlider(new Rect(x+88,y-52,396,30),needed,min,max));
                if(Button(x+500,y-65,52,42,"+",false,needed<max))needed++;
                Label(x+556,y-65,86,42,needed.ToString(),24,gold,true);
            }else Label(x,y-65,w*4+24,42,"레이즈할 수 없습니다",18,fog);
            if(Button(x,y,w,66,"폴드",false,true,false,rose)){app.Choose("fold");return;}
            if(Button(x+w+8,y,w,66,owe==0?"체크":owe>=max?"올인 콜 "+max:"콜 "+owe,true)){app.Choose("call");return;}
            if(Button(x+2*(w+8),y,w,66,(s.price==0?"벳 ":"레이즈 ")+needed,false,raise)){app.Choose("bet",needed);return;}
            if(Button(x+3*(w+8),y,w,66,"올인 "+max,false,!self.acted&&max>owe,false,red))app.Choose("bet",max);
        }
        void Settled(){
            if(s.over)Ranking();
            Panel(1180,640,400,152);
            Label(1185,650,390,44,s.result,s.result.Length>13?20:27,gold,true);
            Label(1185,694,390,32,(s.show?Modes[(int)s.rule]+(s.suit>=0?" · "+Suits[s.suit]:"")+"     ":"")+"나  "+Delta(self),19,mint,true);
            Label(1185,728,390,54,s.detail==""?"정산 완료":s.detail,s.detail.Length>34?13:16,fog);
            if(app.Host){
                if(Button(1180,808,216,70,s.over?"새 게임":"다음 판  →",true)){if(s.over)app.Begin();else app.Choose("next");}
            }else Caption("방장의 시작을 기다립니다");
        }
        static readonly string[] Ladder0={"로열 · 스트레이트 플러시","포카드","플러시","풀하우스","스트레이트","트리플","투페어","원페어","하이카드"};
        float ladderAt=-1,ladderSeen=-9;
        bool laddered=>stage.showHands!=null&&stage.showHands.rule==Rule.Reverse;
        void Ladder(){
            if(time-ladderSeen>.6f&&stage.Busy)ladderAt=time;
            ladderSeen=time;
            float x=Mathf.SmoothStep(0,1,(time-ladderAt-.7f)/.7f);bool rev=x>.5f;
            var r=new Rect(1300,110,280,506);
            Box(r,new Color32(18,10,16,238),11);Box(r,new Color32(224,44,66,255),11,2.5f);
            Label(r.x,r.y+9,r.width,46,rev?"약한 패가 이긴다":"강한 패가 이긴다",24,rev?rose:gold,true);
            for(int i=0;i<9;i++){
                float j=i+(8-2*i)*x;bool top=j<.5f;var q=new Rect(r.x+13,r.y+62+j*48,r.width-26,42);
                Box(q,top?(rev?new Color32(206,30,52,255):new Color32(150,116,34,255)):new Color32(40,28,36,235),6);
                Label(q.x,q.y,q.width,q.height,Ladder0[i],i==0?17:19,Color.white,true);
            }
        }
        // ---------------------------------------------------------------- banners and cut-ins
        void Cards2D(){
            var o=stage.overlay;if(o.kind==0)return;
            float t=time-o.start,open=Mathf.SmoothStep(0,1,t/.25f),shut=1-Mathf.SmoothStep(0,1,(t-o.length+.2f)/.2f),u=open*shut;
            if(o.kind==Stage3D.Card2D.Banner){
                float y=370+18*(1-u);
                Pic(new Rect(0,y,1600,160),band,Fade(Color.white,u));
                Line(288,y+4,1024,Fade(gold,u*.85f));Line(288,y+154,1024,Fade(gold,u*.85f));
                Stroke(new Rect(200,y+14,1200,84),o.title,58,Fade(new Color32(250,222,150,255),u),Fade(new Color32(40,16,12,255),u),2.5f);
                Label(200,y+102,1200,42,o.line,24,Fade(Color.white,u),true);return;
            }
            if(o.kind==Stage3D.Card2D.Intro){
                // Split angel and devil sunburst behind the dealer.
                Box(new Rect(0,0,1600,900),Fade(new Color32(176,150,84,255),u));Box(new Rect(800,0,800,900),Fade(new Color32(128,14,32,255),u));
                Rays(800,500,u,new Color32(222,200,138,255),new Color32(74,6,20,255),true);
                Bust(Dealer(),800,30-22*(1-open),870,1900*1.0f,3*Mathf.Sin(time*1.5f));
                Pic(new Rect(0,610,1600,290),bottomShade,Fade(Color.white,u*.7f));
                Stroke(new Rect(1120,170,400,100),o.title,66,Fade(ivory,u),Fade(new Color32(50,10,16,255),u),4);
                Line(1180,274,280,Fade(gold,u));Label(1120,282,400,36,o.line,20,Fade(ivory,u),true);
                Caption(o.quote);return;
            }
            Box(new Rect(0,0,1600,900),Fade(Color.black,.68f*u));
            float dx=(1-(1-Mathf.Pow(1-Mathf.Min(1,t/.22f),3)))*1700-(1-shut)*1700;
            bool rule=o.kind==Stage3D.Card2D.Rule,angel=rule&&o.art==1;
            Color edge=angel?new Color32(236,190,84,255):rule?new Color32(236,48,62,255):o.art==0?new Color32(72,224,140,255):o.art==1?new Color32(236,92,150,255):new Color32(230,44,60,255);
            var r=new Rect(dx-30,108,1660,684);
            GUI.BeginGroup(r);
            if(!rule){float h=r.width*768/1376,z=1.05f-.05f*Mathf.Min(1,t/o.length);Pic(new Rect(r.width*(1-z)/2,(r.height-h*z)/2-10,r.width*z,h*z),art.cutins[o.art]);}
            else{
                Box(new Rect(0,0,r.width,r.height),angel?new Color32(250,232,178,255):new Color32(112,9,27,255));
                Rays(1180,360,1,angel?new Color32(255,249,226,255):new Color32(150,12,34,255),angel?new Color32(244,206,118,255):new Color32(66,4,18,255),false);
                var a=art.dealer[o.art];float h=angel?690:650;
                Pic(new Rect(1200-h*a.width/a.height/2,r.height-h+(angel?0:-8)+3*Mathf.Sin(time*2),h*a.width/a.height,h),a);
            }
            GUI.EndGroup();
            Box(new Rect(dx-30,104,1660,9),edge);Box(new Rect(dx-30,787,1660,9),edge);
            float b=Mathf.SmoothStep(0,1,(t-.16f)/.18f)*shut;
            float tx=106+50*(1-b)+dx*.5f,ty=rule?290:560;
            Color ink2=angel?new Color32(122,74,16,255):ivory,out2=angel?new Color32(255,250,232,255):new Color32(26,8,12,255);
            Stroke(new Rect(tx,ty,900,150),o.title,o.title.Length<4?112:92,Fade(ink2,b),Fade(out2,b),7,TextAnchor.MiddleLeft);
            float lw=styleWidth(o.line,25)+36;
            Box(new Rect(tx,ty+152,lw,50),Fade(angel?new Color32(122,74,16,235):new Color32(20,10,14,225),b),7);
            Label(tx,ty+151,lw,50,o.line,25,Fade(Color.white,b),true);
            if(o.quote!=""&&t>.45f)Caption(o.quote);
        }
        // A sunburst twice as large as the screen, so its centre can be moved without rotating GUI clips.
        void Rays(float x,float y,float alpha,Color a,Color b,bool split){
            if(!ray){
                const int w=1024,h=576;ray=new Texture2D(w,h,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp};
                for(int j=0;j<h;j++)for(int i=0;i<w;i++){
                    float dx=(i+.5f-w/2)/w*16,dy=(j+.5f-h/2)/h*9,arc=Mathf.Atan2(dy,dx)*9,r=Mathf.Sqrt(dx*dx+dy*dy)*30;
                    ray.SetPixel(i,j,new Color(1,1,1,Mathf.Clamp01(Mathf.Sin(arc)*Mathf.Max(r,1)*.25f+.5f)*Mathf.Clamp01(.3f+r/90)));
                }
                ray.Apply(true);
            }
            if(split){
                GUI.BeginGroup(new Rect(0,0,800,900));Pic(new Rect(x-1700,y-956,3400,1912),ray,Fade(a,alpha*.6f));GUI.EndGroup();
                GUI.BeginGroup(new Rect(800,0,800,900));Pic(new Rect(x-2500,y-956,3400,1912),ray,Fade(b,alpha*.75f));GUI.EndGroup();
            }else Pic(new Rect(x-1700,y-956,3400,1912),ray,Fade(a,alpha*.8f));
        }
        Texture2D ray;
    }
}
