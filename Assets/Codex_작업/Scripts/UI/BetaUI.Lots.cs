using System.Collections.Generic;
using UnityEngine;
using static AMon.Hands;

namespace AMon
{
    // Balance: the angels and devils in play are turned over, mixed, and Amon draws one for its suit.
    public sealed partial class BetaUI
    {
        // Seconds inside the scene at its original length of LotScene. The inspector stretches them together.
        const float LotScene=6f,LotGather=.8f,LotTurn=1.35f,LotMix=1.85f,LotReach=3.35f,LotLift=3.8f,LotOpen=4.2f,LotRead=4.4f,LotLeave=5.7f;
        // The choice of ten cards takes over from here, while the drawn card is still up.
        const float LotHand=5.6f;
        const int LotSwaps=7;
        struct Lot{public int card,seat,slot;}
        readonly List<Lot> lots=new List<Lot>();
        // The two places that change over at each step.
        readonly int[] lotA=new int[LotSwaps],lotB=new int[LotSwaps];
        int lotDrawn=-1,lotCue;
        float lotStart;
        bool HasLots=>stage&&stage.showLots&&settled&&s.show&&s.rule==Rule.Balance&&lotDrawn>=0;
        float LotTime=>(clock-lotStart)*LotScene/Mathf.Max(.1f,stage.lotSeconds);
        bool inLots=>HasLots&&LotTime>=0&&LotTime<LotScene&&!inPick;
        // Before the drawn card is face up nothing on screen may name the suit.
        bool canJudge=>canRead&&(!HasLots||LotTime>=LotRead);
        bool Lent(int card)=>inLots&&LotTime<LotLeave&&lots.Exists(l=>l.card==card);

        void PrepareLots(State fresh){
            lots.Clear();lotDrawn=-1;lotCue=0;
            if(!fresh.show||fresh.rule!=Rule.Balance)return;
            for(int seat=0;seat<4;seat++){
                var p=fresh.players[(me+seat)%4];
                if(p.folded)continue;
                foreach(int c in p.cards)if(c>=0&&!Number(c))lots.Add(new Lot{card=c,seat=seat});
            }
            // Local randomness for the look only. The host has already drawn the card.
            var rng=new System.Random(fresh.round*7919+fresh.revision*31+fresh.drawn);
            for(int i=lots.Count-1;i>0;i--){int j=rng.Next(i+1);(lots[i],lots[j])=(lots[j],lots[i]);}
            for(int i=0;i<lots.Count;i++){
                var l=lots[i];l.slot=i;lots[i]=l;
                if(l.card==fresh.drawn)lotDrawn=i;
            }
            if(lots.Count<2){lotDrawn=-1;return;}
            for(int i=0;i<LotSwaps;i++){
                lotA[i]=rng.Next(lots.Count);
                lotB[i]=(lotA[i]+1+rng.Next(lots.Count-1))%lots.Count;
                // The same pair twice in a row would look like a pause, except with only two cards.
                if(i>0&&lots.Count>2&&Mathf.Min(lotA[i],lotB[i])==Mathf.Min(lotA[i-1],lotB[i-1])&&Mathf.Max(lotA[i],lotB[i])==Mathf.Max(lotA[i-1],lotB[i-1]))
                    lotB[i]=(lotB[i]+1)%lots.Count==lotA[i]?(lotB[i]+2)%lots.Count:(lotB[i]+1)%lots.Count;
            }
        }
        Vector2 LotHome(Lot l){
            var p=Relative(l.seat);int k=System.Array.IndexOf(p.cards,l.card);
            float shift=k-.5f;
            if(l.seat==0)return ToScreen(cfg.handCenter+new Vector2(shift*cfg.handWidth*.99f,0));
            float spread=shift*(look.otherWidth+9);
            return ToScreen(Place(l.seat)+(l.seat==2?new Vector2(spread,0):new Vector2(0,spread)));
        }
        static readonly Vector2 LotCentre=new Vector2(856,396);
        float LotWidth=>Mathf.Min(stage.lotCard,(930f-24*lots.Count)/lots.Count);
        Vector2 LotPlace(float slot)=>LotCentre+new Vector2((slot-(lots.Count-1)*.5f)*(LotWidth+24),0);
        void DrawLots(){
            float t=LotTime;
            if(t<0||t>=LotScene)return;
            float show=Smooth(t/.35f)*(1-Smooth((t-LotLeave)/(LotScene-LotLeave)));
            Box(new Rect(0,0,1600,766),Fade(ink,.76f*show));
            float w=LotWidth,mix=(t-LotMix)/(LotReach-LotMix)*LotSwaps;
            int suit=lots[lotDrawn].card/12;bool light=Rank(lots[lotDrawn].card)==11;
            Color tone=light?sun:rose;
            float open=Unit((t-LotLift-.15f)/(LotRead-LotLift-.15f)),seen=Smooth((t-LotRead)/.18f)*show;
            float rule=.7f*show*(1-Smooth((t-LotReach+.15f)/.15f)*(1-Smooth((t-LotRead)/.15f)));
            Line(436,134,840,Fade(gold,rule));Line(436,220,840,Fade(gold,rule));
            // While the glove is over the table its line moves under the cards.
            bool below=t>=LotReach&&t<LotRead;
            string head=t<LotTurn?"천사와 악마의 수가 같습니다":t<LotReach?"카드를 섞습니다":below?"아몬이 한 장을 뽑습니다":Suits[suit]+" "+(light?"천사":"악마");
            Outline(new Rect(436,below?584:140,840,76),head,38,Fade(t<LotRead?ivory:tone,show));
            // The drawn card last, so that it passes over the others.
            for(int pass=0;pass<2;pass++)for(int i=0;i<lots.Count;i++){
                bool drawn=i==lotDrawn;
                if(drawn!=(pass==1))continue;
                var l=lots[i];
                float slot=l.slot,hop=0;
                if(mix>0)for(int m=0;m<LotSwaps&&m<mix;m++){
                    int from=Mathf.RoundToInt(slot);
                    bool first=from==lotA[m];
                    if(!first&&from!=lotB[m])continue;
                    float f=Smooth(mix-m);
                    slot=Mathf.Lerp(from,first?lotB[m]:lotA[m],f);
                    hop=Mathf.Sin(f*Mathf.PI)*(first?-1:1);
                }
                float go=Smooth((t-.07f*i)/(LotGather-.07f*(lots.Count-1)));
                var pos=Vector2.Lerp(LotHome(l),LotPlace(slot),go);
                pos.y+=hop*w*.48f-Mathf.Sin(go*Mathf.PI)*46;
                float turn=Unit((t-LotTurn-.05f*i)/.32f),size=Mathf.Lerp(look.otherWidth*stage.tableZoom,w,go)*(1-.07f*hop);
                float tilt=hop*7+(1-go)*(l.seat==1?90:l.seat==3?-90:0),flip=Mathf.Abs(2*turn-1);
                bool face=turn<.5f;float alpha=1;
                var edge=Rank(l.card)==11?sun:rose;
                if(!face)edge=gold;
                if(drawn){
                    float lift=Smooth((t-LotLift)/(LotRead-LotLift));
                    pos=Vector2.Lerp(pos,LotCentre+new Vector2(0,18),lift);
                    size*=1+.42f*lift;
                    if(t>=LotLift+.15f){face=open>=.5f;flip=Mathf.Abs(2*open-1);edge=face?tone:gold;}
                    if(seen>0){
                        float burst=Unit((t-LotRead)/.42f),ray=size*.9f;
                        for(int k=0;k<24;k++){
                            var d=Dir(k*15+4);
                            Stroke(pos+d*(ray+Pop(burst)*60),pos+d*(ray+44+Pop(burst)*96+k%4*13),5*(1-burst),Fade(tone,1-burst));
                        }
                        for(int k=6;k>0;k--){
                            float g=k*(3.2f+.8f*Mathf.Sin(time*3.4f));
                            Box(new Rect(pos.x-size*.5f-g,pos.y-size*.67f-g,size+2*g,size*1.34f+2*g),Fade(tone,.09f*seen),10+g);
                        }
                    }
                }else if(t>LotLift){
                    float away=Smooth((t-LotLift)/.45f);
                    pos.y+=62*away;alpha=1-away;
                }
                alpha*=t>LotLeave?show:1;
                if(alpha>.01f)VCard(pos,size,face?l.card:-1,tilt,edge,alpha,Mathf.Max(.04f,flip));
            }
            // Amon's glove comes down to the chosen card, takes it and leaves.
            float reach=Smooth((t-LotReach)/(LotLift-LotReach))*(1-Smooth((t-LotLift-.1f)/.4f));
            if(reach>0&&look.useHands&&look.glove){
                float slot=lots[lotDrawn].slot;
                for(int m=0;m<LotSwaps;m++){int at=Mathf.RoundToInt(slot);slot=at==lotA[m]?lotB[m]:at==lotB[m]?lotA[m]:at;}
                var tip=LotPlace(slot)-new Vector2(0,w*.40f);
                float hand=430*look.handSize;
                Pic(new Rect(tip.x-hand*.5f,Mathf.Lerp(-hand,tip.y-hand*.84f,reach),hand,hand),look.glove);
            }
            if(seen>0){
                var line=new Rect(456,592,800,60);
                Box(line,Fade(ink,.94f*seen),9);Box(line,Fade(tone,seen),9,2);
                Text(line,Suits[suit]+" 숫자 카드 10장에서 한 장씩 고릅니다",25,Fade(ivory,seen),true);
            }
        }
        // Card sounds: gathering, turning over, every swap, and the reveal.
        void LotSounds(){
            if(!HasLots||lotCue>LotSwaps+2)return;
            float at=lotCue==0?.1f:lotCue==1?LotTurn+.1f:lotCue<LotSwaps+2?LotMix+(LotReach-LotMix)*(lotCue-2)/LotSwaps:LotOpen;
            if(LotTime<at)return;
            lotCue++;
            if(skipOffset>0)return;
            if(lotCue==LotSwaps+3)app.Impact();else app.DealSound();
        }
    }
}
