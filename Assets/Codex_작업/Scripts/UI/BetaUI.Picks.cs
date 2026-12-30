using UnityEngine;
using static AMon.Hands;

namespace AMon
{
    // Balance: ten cards of the drawn suit are mixed face down, every seat takes one, the highest wins.
    public sealed partial class BetaUI
    {
        const float Later=1e6f;
        // Seconds inside the opening part at its original length. The inspector stretches them together.
        const float PickOpening=4.5f,PickLay=.3f,PickTurnOver=2.1f,PickGather=2.65f,PickSpread=3.65f;
        const float PickWidth=106;
        static readonly Vector2 PickCentre=new Vector2(856,392);
        float pickStart=Later,pickOpen=Later,pickTurn=Later,pickMove=Later,pickShow=Later,pickWon=Later,pickEnd=Later;
        readonly float[] pickAt=new float[4];
        // Seats in the order they choose, without the folded ones.
        readonly int[] pickSeat=new int[4];
        int pickCount,pickCue;

        // From the draw of the suit until the winner has been shown.
        public bool Balancing=>stage?HasPick&&clock>=lotStart&&(s.picking||clock<pickEnd):s.picking;
        bool HasPick=>stage&&settled&&s.show&&s.rule==Rule.Balance&&pickCount>0;
        bool inPick=>HasPick&&clock>=pickStart&&clock<pickEnd;
        // The seat that is choosing on screen, or -1.
        int PickTurn=>HasPick&&s.picking&&clock>=pickOpen?s.actor:-1;
        // AI players wait until the cards are laid out, then take a moment.
        public bool BotMayPick=>!stage||clock>=pickTurn+stage.pickThink;

        void ResetPicks(){
            pickCount=pickCue=0;
            pickStart=pickOpen=pickTurn=pickMove=pickShow=pickWon=pickEnd=Later;
        }
        void BeginPicks(float t){
            ResetPicks();
            for(int j=1;j<=4;j++){
                int id=(s.button+j)%4;
                if(!s.players[id].folded)pickSeat[pickCount++]=id;
            }
            pickStart=t;pickOpen=pickTurn=t+stage.pickDeal;
            // The rest of the showdown waits for the players.
            flipStart=pageStart=lossStart=winStart=finishAt=Later;
        }
        void ObservePick(State old,State fresh){
            int id=old.actor;
            if(id<0||fresh.picks[id]<0)return;
            pickAt[id]=Mathf.Max(clock,pickOpen);
            pickTurn=pickAt[id]+.35f;
            app.DealSound();
            if(fresh.picking)return;
            pickMove=pickAt[id]+.7f;
            pickShow=pickMove+.95f;
            pickWon=pickShow+(pickCount-1)*stage.pickReveal+.5f;
            pickEnd=pickWon+stage.pickWinner;
            float t=pickEnd;
            flipStart=pageStart=t;
            if(stage.showRanks)t+=stage.rankPage;
            lossStart=t;
            bool finals=app.useCutins&&fresh.over&&stage.finalCuts;
            if(finals)t+=stage.eliminationTime;
            winStart=t;
            if(finals)t+=stage.victoryTime;
            finishAt=t;
        }
        // Skipping stops at the choice, because the players have to make it.
        void SkipShow()=>skipOffset=s.picking?pickOpen-elapsed:finishAt+1;

        // Cards are turned from the lowest to the highest.
        int PickOrder(int id){
            int n=0;
            for(int i=0;i<pickCount;i++)if(s.values[pickSeat[i]]<s.values[id])n++;
            return n;
        }
        bool PickOpened(int id)=>!s.picking&&clock>=pickShow+PickOrder(id)*stage.pickReveal+.25f;
        int PickWinner(){
            int best=pickSeat[0];
            for(int i=1;i<pickCount;i++)if(s.values[pickSeat[i]]>s.values[best])best=pickSeat[i];
            return best;
        }
        string PickStatus(int id){
            int seat=(id+4-me)%4;
            if(clock<pickStart)return Flip(seat)<.5f?"공개 대기":"공개";
            if(s.picks[id]<0)return PickTurn==id?id==me?"내 차례":"고르는 중":"선택 대기";
            return PickOpened(id)?s.players[id].hand:"선택 완료";
        }
        static Vector2 PickPlace(int i)=>PickCentre+new Vector2((i%5-2)*128,i<5?-81:81);
        static Rect PickRect(int i){
            var p=PickPlace(i);
            return new Rect(p.x-PickWidth*.5f,p.y-PickWidth*.67f,PickWidth,PickWidth*1.34f);
        }
        float PickColumn(int i)=>PickCentre.x+(i-(pickCount-1)*.5f)*216;
        int PickHover(){
            if(PickTurn!=me||modal)return -1;
            for(int i=0;i<10;i++)
                if(System.Array.IndexOf(s.picks,i)<0&&PickRect(i).Contains(Event.current.mousePosition))return i;
            return -1;
        }
        void DrawPicks(){
            int hover=PickHover();
            if(hover>=0&&Click(PickRect(hover))){app.Choose("pick",hover);return;}
            float u=(clock-pickStart)*PickOpening/stage.pickDeal,show=1-Smooth((clock-pickEnd+.3f)/.3f);
            float go=Smooth(u/.6f);bool won=clock>=pickWon;
            string suit=Suits[s.suit];
            Box(new Rect(0,0,1600,766),Fade(ink,Mathf.Lerp(.76f,.80f,go)*show));
            // The card Amon drew moves beside the heading and keeps the suit in view.
            float from=stage.showLots&&lots.Count>0?LotWidth*1.42f:64;
            VCard(Vector2.Lerp(LotCentre+new Vector2(0,18),new Vector2(556,172),go),Mathf.Lerp(from,64,go),s.drawn,0,gold,show*(from>64?1:go));
            int turn=PickTurn,best=s.picking?-1:PickWinner();
            string head=won?s.players[best].Name+" 승리! "+s.players[best].hand:clock>=pickShow?"카드를 공개합니다":!s.picking?"모두 골랐습니다":
                turn<0?u<PickTurnOver?suit+" A부터 10까지 10장":"뒤집어 섞습니다":turn==me?"내 차례, 한 장을 고르세요":s.players[turn].Name+"의 차례";
            Color tone=won?stage.Accent(s.players[best].avatar):turn>=0?stage.Accent(s.players[turn].avatar):ivory;
            Outline(new Rect(600,140,540,72),head,won?40:36,Fade(tone,go*show));
            Box(new Rect(600,216,512,2),Fade(tone,.6f*go*show));

            float gone=Smooth((clock-pickMove)/.4f);
            // The chosen cards last, so that they pass over the others.
            for(int pass=0;pass<2;pass++)for(int i=0;i<10;i++){
                int id=System.Array.IndexOf(s.picks,i);
                if((id>=0)==(pass==1))PickCard(i,id,u,gone,hover==i,won,best,show);
            }
            if(gone>0)for(int i=0;i<pickCount;i++)PickPlayer(i,gone,won&&pickSeat[i]==best,won&&pickSeat[i]!=best?.38f:1,show);
            if(!won)return;
            float a=Smooth((clock-pickWon)/.25f)*show;
            var line=new Rect(506,618,700,58);
            Box(line,Fade(ink,.94f*a),9);Box(line,Fade(tone,a),9,2);
            Text(line,"가장 높은 숫자를 뽑은 사람이 승리합니다",24,Fade(ivory,a),true);
        }
        void PickCard(int i,int id,float u,float gone,bool hover,bool won,int best,float show){
            float lay=Smooth((u-PickLay-.05f*i)/.45f);
            if(lay<=0)return;
            float gather=Smooth((u-PickGather)/.4f)*(1-Smooth((u-PickSpread)/.6f));
            var pos=Vector2.Lerp(PickCentre,PickPlace(i),lay);
            float sway=Mathf.Sin((u-3)*26+i*2.1f)*gather;
            pos=Vector2.Lerp(pos,PickCentre+new Vector2(sway*34,(4.5f-i)*2.2f),gather);
            float over=Unit((u-PickTurnOver-.025f*i)/.3f),flip=Mathf.Abs(2*over-1),w=PickWidth,alpha=show;
            // Before the shuffle the ten cards lie in order. Afterwards only the chosen ones are ever turned.
            int face=over<.5f?s.suit*12+i+1:-1;
            var edge=gold;
            if(hover){pos.y-=11;w*=1.05f;edge=Color.white;}
            if(id<0)alpha*=1-gone;
            else{
                var c=stage.Accent(s.players[id].avatar);
                float got=Smooth((clock-pickAt[id])/.28f);
                edge=Color.Lerp(gold,c,got);
                pos.y-=13*got*(1-gone);w*=1+.07f*got;
                pos=Vector2.Lerp(pos,new Vector2(PickColumn(System.Array.IndexOf(pickSeat,id)),452),gone);
                w=Mathf.Lerp(w,128,gone);
                float open=s.picking?0:Unit((clock-pickShow-PickOrder(id)*stage.pickReveal)/.36f);
                if(open>0){
                    flip=Mathf.Abs(2*open-1);w*=1+.12f*Mathf.Sin(open*Mathf.PI);
                    if(open>=.5f)face=s.suit*12+s.values[id];
                }
                if(won&&id==best){
                    float burst=Unit((clock-pickWon)/.5f);
                    w*=1+.16f*Smooth((clock-pickWon)/.25f);
                    for(int k=0;k<24;k++){
                        var d=Dir(k*15);
                        Stroke(pos+d*(112+60*burst),pos+d*(150+120*burst),5*(1-burst),Fade(c,1-burst));
                    }
                    for(int k=6;k>0;k--){
                        float g=k*(3.4f+.8f*Mathf.Sin(time*3.4f));
                        Box(new Rect(pos.x-w*.5f-g,pos.y-w*.67f-g,w+2*g,w*1.34f+2*g),Fade(c,.11f*show),10+g);
                    }
                }else if(won){
                    float lost=Smooth((clock-pickWon)/.3f);
                    alpha*=1-.55f*lost;edge=Color.Lerp(edge,ink,lost);
                }
            }
            if(alpha>.01f)VCard(pos,w,face,sway*7,edge,alpha,Mathf.Max(.04f,flip));
            if(id<0)return;
            float tag=Smooth((clock-pickAt[id])/.25f)*(1-gone);
            if(tag<.02f)return;
            var r=new Rect(pos.x-46,pos.y+w*.67f-24,92,30);
            Box(r,Fade(ink,tag),6);Box(r,Fade(edge,tag),6,1.6f);
            Text(r,id==me?"나":s.players[id].Name,18,Fade(edge,tag),true);
        }
        void PickPlayer(int i,float gone,bool winner,float dim,float show){
            int id=pickSeat[i];var p=s.players[id];var c=stage.Accent(p.avatar);
            float x=PickColumn(i),a=gone*dim*show;
            var frame=new Rect(x-82,226+36*(1-gone),164,122);
            Box(frame,Fade(Color.Lerp(ink,c,.32f),.96f*a),10);
            var tex=art.cast[p.avatar];
            if(tex){
                var face=p.avatar<stage.faces.Length?stage.faces[p.avatar]:new Vector2(.5f,420);
                float h=face.y*1.05f,w=h*tex.width/tex.height;
                GUI.BeginGroup(new Rect(frame.x+3,frame.y+3,frame.width-6,frame.height-6));
                Pic(new Rect(79-w*face.x,6,w,h),tex,Fade(Color.white,a));
                GUI.EndGroup();
            }
            Box(frame,Fade(c,a),10,winner?4:2);
            var tag=new Rect(x-82,552,164,42);
            Box(tag,Fade(ink,.95f*a),8);Box(tag,Fade(c,a),8,winner?3:1.6f);
            string value=PickOpened(id)?"   "+CardName(s.values[id]):"";
            Text(tag,(id==me?"나 · ":"")+p.Name+value,21,Fade(c,a),true);
        }
        void PickBar(){
            int done=0;
            for(int i=0;i<pickCount;i++)if(s.picks[pickSeat[i]]>=0)done++;
            string caption=clock>=pickWon?"균형 승부 결정":!s.picking||clock<pickOpen?"균형 승부":
                PickTurn==me?"위의 카드 10장 중 한 장을 고르세요":self.folded?"관전 중":"다른 플레이어가 고르는 중입니다";
            float part=s.picking?.25f*Unit((clock-pickStart)/stage.pickDeal)+.5f*done/pickCount:.75f+.25f*Unit((clock-pickMove)/(pickEnd-pickMove));
            Label(260,781,1000,51,caption,25,ivory,true);
            Box(new Rect(453,852,615,4),Fade(gold,.23f),2);
            Box(new Rect(453,852,615*part,4),gold,2);
            if((!s.picking||clock<pickOpen)&&Button(1209,800,268,60,"연출 건너뛰기",false,true,false,null,19))SkipShow();
        }
        // Without the stage there is no scene, only ten buttons in the bar.
        void PlainPicks(){
            Label(31,781,1100,40,"균형    /    "+Suits[s.suit]+" 10장 중 "+(s.actor==me?"한 장을 고르세요":s.players[s.actor].Name+"의 차례"),23,gold,true);
            for(int i=0;i<10;i++)
                if(Button(40+i*108,828,98,50,(i+1).ToString(),false,s.actor==me&&System.Array.IndexOf(s.picks,i)<0)){app.Choose("pick",i);return;}
        }
        // Dealing out, turning over, gathering and spreading; then every card that opens, and the winner.
        void PickSounds(){
            if(!HasPick)return;
            int last=5+pickCount;
            if(pickCue>=last)return;
            float k=stage.pickDeal/PickOpening;
            float at=pickCue==0?pickStart+PickLay*k:pickCue==1?pickStart+PickTurnOver*k:pickCue==2?pickStart+(PickGather+.3f)*k:
                pickCue==3?pickStart+PickSpread*k:pickCue<last-1?pickShow+(pickCue-4)*stage.pickReveal:pickWon;
            if(clock<at)return;
            pickCue++;
            // Silent when the show was skipped past this moment.
            if(clock>at+.25f)return;
            if(pickCue==last)app.Impact();else app.DealSound();
        }
    }
}
