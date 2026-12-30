using UnityEngine;
using static AMon.Hands;
namespace AMon
{
    public sealed partial class BetaUI
    {
        TableSkin look=>app.skin;
        bool settled=>s.step==Step.Result;
        Seat Relative(int seat)=>s.players[(me+seat)%4];
        // A colour belongs to the character, so it stays the same in any seat and on every screen.
        Color Tint(int seat)=>stage?stage.Accent(Relative(seat).avatar):look.SeatColor(seat);
        bool Current(int seat)=>s.Waiting((me+seat)%4);
        void Tilt(Vector2 p,float angle){
            Vector3 v=p;
            GUI.matrix=GUI.matrix*Matrix4x4.TRS(v,Quaternion.Euler(0,0,angle),Vector3.one)*Matrix4x4.Translate(-v);
        }
        void RoomArt(){
            int theme=s.theme;
            float fade=Mathf.SmoothStep(0,1,(elapsed-.28f)/look.transition);
            float w=1600*cfg.tableScale,h=900*cfg.tableScale;
            Rect r=new Rect(800-w/2,420-h/2,w,h);
            Color tone=new Color(cfg.feltLight,cfg.feltLight,cfg.feltLight,1);
            Pic(new Rect(0,0,1600,900),look.Hall(theme),new Color(.35f,.31f,.32f),ScaleMode.ScaleAndCrop);
            if(theme==0||fade<1)Pic(r,look.normal,tone);
            if(theme>0){
                Pic(r,look.Table(theme),Fade(tone,fade));
                var hall=look.Hall(theme);
                if(fade>0&&fade<1){
                    float flash=Mathf.Sin(fade*Mathf.PI);
                    Pic(new Rect(0,0,1600,900),hall,Fade(Color.white,flash*.69f),ScaleMode.ScaleAndCrop);
                }
            }
            Pic(new Rect(0,548,1600,295),bottomShade,Fade(Color.white,.42f));
        }
        void Token(Vector2 pos,float diameter,float rot=0){
            var prev=GUI.matrix;
            Tilt(pos,rot);
            float size=diameter*1.22f;
            Pic(new Rect(pos.x-size*.5f,pos.y-size*.5f,size,size),look.chip);
            GUI.matrix=prev;
        }
        void Stack(Vector2 pos,int height,float diameter,float seed){
            diameter*=look.chipSize;
            Box(new Rect(pos.x-diameter*.54f+3,pos.y-diameter*.45f+4,diameter*1.06f,diameter*.98f),Fade(Color.black,.35f),diameter);
            for(int k=0;k<height;k++)Token(pos+new Vector2(Mathf.Sin(seed+k)*.8f,-k*diameter*.103f),diameter,seed*16+k*13);
        }
        Vector2 Bank(int seat){
            switch(seat){
                case 1:return cfg.leftSeat+new Vector2(44,-188);
                case 2:return cfg.farSeat+new Vector2(206,-6);
                case 3:return cfg.rightSeat+new Vector2(-24,196);
                default:return cfg.handCenter+new Vector2(-306,4);
            }
        }
        void Stacks(){
            for(int i=0;i<4;i++){
                int n=stage?StackValue(i):Relative(i).chips;
                if(n<1)continue;
                var center=Bank(i);int count=Mathf.Clamp((n+34)/35,1,3);
                for(int k=0;k<count;k++){
                    int depth=Mathf.Clamp((n+4*count-1)/(4*count)-k/2,1,11);
                    Stack(center+new Vector2((k-(count-1)*.5f)*38*look.chipSize,k==1?9:0),depth,36,i*2+k);
                }
            }
            int pot=stage?DisplayPot:s.pot;
            int piles=PileCount(pot);
            for(int i=0;i<piles;i++){
                Stack(PileBase(i,piles),PileHeight(pot,piles),34,3*i+2);
            }
        }
        void Deck(){
            var center=new Vector2(603,239);
            for(int i=0;i<7;i++){
                var r=new Rect(center.x-37,center.y-48-2*i,74,98);
                Box(r,i%2==0?new Color(.56f,.42f,.28f):ivory,6);
            }
            VCard(new Vector2(603,226),72,-1,0,gold);
        }
        void VCard(Vector2 p,float w,int id,float angle,Color edge,float opacity=1,float flip=1){
            float h=w*1.34f;
            var old=GUI.matrix;Tilt(p,angle);w*=flip;
            var r=new Rect(p.x-w*.5f,p.y-h*.5f,w,h);
            if(id==-2){
                Box(r,new Color(.13f,.069f,.095f,.88f),7);
                Box(r,Fade(gold,.92f),7,2.2f);
            }else{
                Box(new Rect(r.x+2,r.y+6,w+4,h+4),Fade(Color.black,.43f*opacity),8);
                Box(new Rect(r.x-5,r.y-5,w+10,h+10),Fade(edge,.21f*opacity),9);
                Box(new Rect(r.x-2,r.y-2,w+4,h+4),Fade(edge,opacity),7);
                Pic(r,id<0?art.back:art.cards[id],Fade(Color.white,opacity));
                Box(r,Fade(gold,.58f*opacity),6,1);
                if(id>=0&&!Number(id)&&flip>.91f){
                    bool light=Rank(id)==11;
                    var label=new Rect(p.x-31,r.y+4,62,22);
                    Box(label,Fade(light?new Color(.28f,.17f,.075f):new Color(.34f,.018f,.068f),opacity),5);
                    Text(label,"♠♥♦♣"[id/12]+(light?" 천사":" 악마"),15,Fade(ivory,opacity),true);
                }
            }
            GUI.matrix=old;
        }
        void Board(){
            float w=cfg.boardWidth;
            for(int i=0;i<5;i++){
                var p=cfg.boardCenter+new Vector2((i-2)*(w+9),0);
                VCard(p,w,-2,0,gold);
                if(i>=s.board.Length)continue;
                float t=i<app.previousBoard?1:Mathf.Clamp01((elapsed-.072f*(i-app.previousBoard))/app.dealDuration);
                if(t<=0)continue;
                float fx=i==4?Mathf.SmoothStep(0,1,t):t;
                var pos=Vector2.Lerp(new Vector2(603,226),p,Mathf.SmoothStep(0,1,fx*1.6f));
                pos.y-=Mathf.Sin(Mathf.PI*t)*(i==4?32:18);
                VCard(pos,w,t<.5f?-1:s.board[i],(1-fx)*-11,gold,1,Mathf.Max(.045f,Mathf.Abs(2*fx-1)));
            }
        }
        Vector2 Place(int seat)=>seat==1?cfg.leftSeat:seat==2?cfg.farSeat:seat==3?cfg.rightSeat:cfg.handCenter;
        void Opponent(int seat){
            Seat p=Relative(seat);bool far=seat==2;
            int count=s.step==Step.Discard?3:2;
            float w=look.otherWidth;var c=Tint(seat);
            for(int k=0;k<count;k++){
                int card=k<p.cards.Length?p.cards[k]:-1;
                float dist=(k-(count-1)*.5f)*(w+8);
                Vector2 to=Place(seat)+(far?new Vector2(dist,0):new Vector2(0,dist));
                float t=s.step==Step.Discard?Mathf.SmoothStep(0,1,(elapsed-.075f*(seat+4*k))/app.dealDuration):1;
                float flip=1;
                if(card>=0&&((s.step==Step.Preflop&&k==0)||(s.step==Step.Gift&&k==0)||(settled&&k==1))){
                    float r=Mathf.Clamp01(elapsed/app.dealDuration);
                    if(r<.5f)card=-1;
                    flip=Mathf.Max(.05f,Mathf.Abs(2*r-1));
                }
                if(t>0)VCard(Vector2.Lerp(new Vector2(603,226),to,t),w,card,t*(far?0:seat==1?90:-90),c,p.folded?.35f:1,flip);
            }
        }
        void PrivateCards(){
            int count=self.cards.Length;
            bool picking=s.Waiting(me)&&s.step<=Step.Reveal;
            float w=cfg.handWidth,spacing=w*(picking?.90f:.95f);
            var mouse=Event.current.mousePosition-cfg.handCenter;
            int hover=picking&&!modal&&Mathf.Abs(mouse.y)<w*.79f?Mathf.RoundToInt(mouse.x/spacing+(count-1)*.5f):-1;
            if(hover>=0&&hover<count&&Click(new Rect(0,0,1600,900)))selection=hover;
            for(int j=0;j<count;j++){
                int i=selection>=0&&selection<count?(j==count-1?selection:j>=selection?j+1:j):j;
                float k=i-(count-1)*.5f;
                bool selected=picking&&selection==i;
                float t=s.step==Step.Discard?Mathf.SmoothStep(0,1,(elapsed-.075f*(4+4*i))/app.dealDuration):1;
                var target=cfg.handCenter+new Vector2(k*spacing,k*k*8-(selected?33:hover==i?15:0));
                var pos=Vector2.Lerp(new Vector2(603,226),target,t);
                if(t>0)VCard(pos,w,t<.6f?-1:self.cards[i],k*cfg.fanDegrees*t,selected?Color.white:Tint(0),self.folded?.63f:1);
                if(selected||s.step>=Step.Gift){
                    var r=new Rect(pos.x-37,pos.y+w*.67f-15,74,28);
                    Color c=selected?mint:i==0?gold:rose;
                    Box(r,ink,6);Box(r,c,6,1.4f);
                    Text(r,selected?"선택":i==0?"공개":"비밀",16,c,true);
                }
            }
        }
        void HandsFX(){
            if(!look.useHands)return;
            if(s.step==Step.Discard&&elapsed<1.2f){
                float t=Mathf.Clamp01(elapsed/1.2f);
                float reaching=Mathf.Clamp01(Mathf.Sin(t*Mathf.PI)*2);
                float side=13*Mathf.Sin(t*Mathf.PI*12);
                float w=358*look.handSize;
                var pos=Vector2.Lerp(new Vector2(655,-10),new Vector2(614+side,210),reaching);
                Pic(new Rect(pos.x-w*.50f,pos.y-w*.86f,w,w),look.glove);
            }
            if(!settled&&s.board.Length>app.previousBoard&&elapsed<app.dealDuration*1.65f){
                float t=elapsed/app.dealDuration;
                Vector2 to=cfg.boardCenter+Vector2.right*((s.board.Length-3)*(cfg.boardWidth+9));
                Vector2 contact=Vector2.Lerp(new Vector2(602,195),to+Vector2.up*(-cfg.boardWidth*.59f),Mathf.SmoothStep(0,1,t*1.65f));
                float reach=Mathf.SmoothStep(0,1,t*4)*(1-Mathf.SmoothStep(0,1,(t-.78f)/.87f));
                float size=475*look.handSize;
                Pic(new Rect(contact.x-size*.5f,contact.y*reach-size*.84f,size,size),look.glove);
            }
            if(app.lastPayer>=0){
                float t=(time-app.acted)/Mathf.Min(.73f,app.botDelay);
                if(t>=1)return;
                int seat=(app.lastPayer+4-me)%4,avatar=Relative(seat).avatar;
                var start=Bank(seat);var end=new Vector2(800,306);
                var near=Vector2.Lerp(start,end,.26f);
                Vector2 delta=seat==1?Vector2.left:seat==2?Vector2.up:seat==3?Vector2.right:Vector2.down;
                float enter=Mathf.SmoothStep(0,1,t*5),exit=Mathf.SmoothStep(0,1,(t-.51f)*2.05f);
                Vector2 hand=Vector2.Lerp(start,near,Mathf.SmoothStep(0,1,(t-.18f)*3))+delta*((1-enter+exit)*490);
                bool released=t>=.50f;float size=460*look.handSize;
                var old=GUI.matrix;Tilt(hand,seat*90);
                var images=released?look.palm:look.grip;
                if(avatar<images.Length)Pic(new Rect(hand.x-size*.47f,hand.y-size*(released?.14f:.21f),size,size),images[avatar]);
                GUI.matrix=old;
                float travel=Mathf.Clamp01((t-.5f)*2);
                Vector2 pos=released?Vector2.Lerp(near,end,travel):hand;
                if(t>=.2f){
                    pos.y-=Mathf.Sin(travel*Mathf.PI)*67;
                    Token(pos,(39+Mathf.Sin(travel*Mathf.PI)*9)*look.chipSize,travel*289);
                }
            }
        }
        void Ribbon(int seat){
            int id=(me+seat)%4;var p=s.players[id];var c=Tint(seat);
            bool active=Betting?seat==betSeat:Current(seat)&&!settled;
            float x=276+265*seat,y=15;
            var rect=new Rect(x,y,252,84);
            Box(rect,new Color(.066f,.045f,.071f,.93f),10);
            if(active)Box(rect,Fade(c,.125f),10);
            Box(rect,Fade(c,p.folded?.3f:active?1:.74f),10,active?3:1.5f);
            Label(x+8,y+7,44,32,(seat+1)+"P",19,c,true);
            Text(new Rect(x+58,y+6,93,33),seat==0?"나":p.Name,22,ivory,true,TextAnchor.MiddleLeft);
            Token(new Vector2(x+29,y+58),25);
            Text(new Rect(x+58,y+40,83,36),(stage?StackValue(seat):p.chips).ToString(),23,gold,true,TextAnchor.MiddleLeft);
            int n=s.step==Step.Discard?3:2;
            for(int k=0;k<n;k++){
                int card=stage?VisibleCard(seat,k):k<p.cards.Length?p.cards[k]:-1;
                if(card==-2)continue;
                float px=x+145+(n==3?26:50)*k;
                Pic(new Rect(px,y+12,44,60),card<0?art.back:art.cards[card],Fade(Color.white,p.folded?.28f:1));
            }
            if(s.button==id)Badge(x+112,y+56);
            if(p.folded)Box(rect,Fade(ink,.48f),10);
            string status=p.folded?"폴드":settled?p.hand+"  "+Delta(p):s.step<=Step.Gift?(p.done?"준비 완료":"선택 중"):p.chips==0?"올인":active?"내 차례":p.action;
            if(active&&seat!=0&&s.step>=Step.Preflop)status="베팅 중";
            if(stage&&opening)status="";
            if(HasPick&&!p.folded)status=PickStatus(id)+(playingEnd?"":"  "+Delta(p));
            else if(playingEnd&&!p.folded)status=canJudge?p.hand:Flip(seat)<.5f?"공개 대기":"공개";
            if(Betting)status=active?moveName+" "+betAmount:p.folded?"폴드":p.action;
            if(!string.IsNullOrWhiteSpace(status)){
                float length=settled?184:116;
                var r=new Rect(x+126-length*.5f,y+80,length,31);
                Box(r,active?c:dark,7);Box(r,Fade(c,.68f),7,1.4f);
                Text(r,status,16,active?ink:c,true);
            }
        }
        void Portrait(int seat,float x,float top){
            var p=Relative(seat);var c=Tint(seat);
            float h=seat==0?142:157;
            var name=new Rect(x-103,top+h-2,206,76);
            Bust(art.cast[p.avatar],x,top,h,509*cfg.portraitScale);
            Box(name,dark,10);Box(name,c,10,1.5f);
            Label(name.x,name.y+3,name.width,35,p.Name+(seat==0?"   ·   나":p.bot?"   ·   AI":""),22,c,true);
            Label(name.x,name.y+37,name.width,32,settled&&!playingEnd?Delta(p):p.folded?"폴드":"베팅    "+p.paid,18,ivory,true);
        }
        void VideoTable(){
            RoomArt();Deck();Stacks();
            for(int i=1;i<4;i++)Opponent(i);
            Board();PrivateCards();HandsFX();
            var c=s.theme==2?rose:gold;
            Panel(21,15,229,116,c);
            Label(23,22,225,34,settled?(s.show?Modes[(int)s.rule]+(s.suit>=0?" · "+Suits[s.suit]:""):"폴드 승리"):phases[(int)s.step],21,ivory,true);
            Label(23,54,225,40,"팟   "+s.pot,29,gold,true);
            Label(23,95,225,27,"제 "+s.round+"판     /     앤티 "+s.ante,16,fog);
            for(int i=0;i<4;i++)Ribbon(i);
            if(Button(1351,15,224,47,"게임 방법",false,true,false,null,18))info=true;
            if(Button(1351,73,224,47,"나가기",false,true,false,null,18))leave=true;
            Portrait(1,141,205);Portrait(3,1459,205);Portrait(0,141,505);
            if(!settled){
                var d=cfg.dealerCenter;
                Bust(Dealer(),d.x,d.y-122,155,483*cfg.dealerScale);
                Panel(d.x-113,d.y+30,226,87);
                Label(d.x-110,d.y+34,220,34,"아몬   ·   딜러",18,gold,true);
                string tip=s.step<=Step.Reveal?(s.step==Step.Discard?"한 장 버리기":"한 장 공개"):s.step==Step.Gift?"기부 선택":self.folded?"관전 중":"콜 필요   "+s.Owed(self);
                Label(d.x-110,d.y+68,220,39,tip,21,ivory,true);
            }else if(s.theme>0){
                var d=cfg.dealerCenter;
                Bust(art.dealer[s.theme],d.x-10,d.y-151,185,208*cfg.dealerScale);
            }
            Box(new Rect(0,766,1600,134),dark);Line(0,766,1600,gold);
            if(app.useCutins&&app.cut>=0&&time-app.cutTime<app.cutinSeconds){
                float u=(time-app.cutTime)/app.cutinSeconds;
                Pic(new Rect(1130+470*Mathf.Pow(2*u-1,8),260,470,264),art.cutins[app.cut]);
            }
            if(settled)Outcome();else Actions();
        }
    }
}
