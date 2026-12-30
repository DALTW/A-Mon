using System;
using UnityEngine;
using static AMon.Hands;

namespace AMon
{
    public sealed partial class BetaUI
    {
        readonly ComicStage stage;
        // Presentation runs from local snapshots. Never alter the host's state or expose a hidden hand.
        int challenger=-1,cutActor=-1,cutRival=-1,cutBet,oldBet;
        bool rivalAllIn;
        int pusher=-1,commitment,seqRound=-1,lastDiscard=-1;
        string cutVerb;
        float cutStart=-100f,cutLength,discardTime=-100f,publicTime=-100f;
        float runoutStart,faceStart,mapStart,ruleStart,lossStart,winStart,finishAt;
        float skipOffset,riverCue=-1,flipStart,pageStart;
        bool riverHit,flipHeard,pageHeard;
        State beforeResult;
        int[] order=new int[4];
        static float Unit(float t)=>Mathf.Clamp01(t);
        static float Smooth(float x)=>Mathf.SmoothStep(0,1,Unit(x));
        static float Pop(float x)=>1-Mathf.Pow(1-Unit(x),3);
        static float Envelope(float x)=>Mathf.Min(Smooth(x/.15f),Smooth((1-x)/.16f));
        float clock=>elapsed+skipOffset;
        bool playingEnd=>stage&&settled&&clock<finishAt;
        float cutProgress=>(time-cutStart+skipOffset)/Mathf.Max(.01f,cutLength);
        bool inCut=>app.useCutins&&cutActor>=0&&cutProgress>=0&&cutProgress<1;
        bool canRead=>!stage||!settled||!s.show||clock>=mapStart;
        float DealDelay(int offset)=>offset*(settled?.13f:.091f);
        float CardTime(int i)=>app.dealDuration*(i==4?1.62f:1f);
        void ResetComic(){
            arm=null;
            cutActor=pusher=challenger=lastDiscard=seqRound=-1;
            discardTime=publicTime=cutStart=-100f;
            skipOffset=finishAt=runoutStart=0;
            beforeResult=null;riverCue=-1;dealtSound=-1;
            lots.Clear();lotDrawn=-1;ResetPicks();
        }
        public void Observe(State old,State fresh,bool phase){
            if(!stage)return;
            if(seqRound!=fresh.round||old==null){
                ResetComic();seqRound=fresh.round;
            }
            if(phase){skipOffset=0;runoutStart=0;riverCue=-1;riverHit=false;flipHeard=pageHeard=false;}
            if(old!=null&&old.round==fresh.round){
                if(old.step<=Step.Reveal&&fresh.step>Step.Reveal)publicTime=time;
                if(old.step==Step.Discard&&old.players[me].cards.Length==3&&fresh.players[me].cards.Length==2){
                    lastDiscard=Array.FindIndex(old.players[me].cards,c=>Array.IndexOf(fresh.players[me].cards,c)<0);
                    discardTime=time;
                }
                if(old.actor>=0&&old.step>=Step.Preflop&&fresh.revision!=old.revision){
                    int id=old.actor;
                    var prev=old.players[id];var now=fresh.players[id];
                    int amount=now.paid-prev.paid;
                    int owe=old.Owed(prev);
                    if(amount>0){
                        StartBet(old,id,amount,owe);
                        bool all=amount==prev.chips;
                        bool response=owe>0&&amount<=owe;
                        int target=pusher>=0?pusher:challenger;
                        bool match=response&&target>=0&&target!=id&&(pusher>=0||all||commitment>=10||old.step==Step.River);
                        if(all||match||(stage.raiseCuts&&amount>owe&&old.price>0)){
                            cutActor=id;cutRival=match?target:-1;
                            cutVerb=response?(all?"올인 콜":"콜"):all?"올인":"레이즈";
                            cutBet=amount;oldBet=commitment;rivalAllIn=target==pusher;
                            cutStart=time+BetRemaining;cutLength=match?stage.duelSeconds:app.cutinSeconds;
                        }
                        if(amount>owe){
                            challenger=id;commitment=amount;
                            pusher=all?id:-1;
                        }
                    }
                    if(phase){challenger=pusher=-1;}
                }
            }
            if(!phase){
                if(old!=null&&old.picking&&fresh.revision!=old.revision)ObservePick(old,fresh);
                return;
            }
            if(fresh.step==Step.Result)beforeResult=old!=null&&old.round==fresh.round?old:null;
            else beforeResult=null;
            int newCount=fresh.board.Length-app.previousBoard;
            runoutStart=Mathf.Max(BetRemaining,CutRemaining);
            if(fresh.board.Length==5&&newCount>0)
                riverCue=runoutStart+DealDelay(newCount-1)+CardTime(4)*.81f;
            if(fresh.step!=Step.Result)return;
            float t=runoutStart;
            if(fresh.show){
                if(newCount>0)t+=DealDelay(newCount-1)+CardTime(fresh.board.Length-1)+.13f;
                faceStart=t+.44f;int n=0;
                for(int k=1;k<=4;k++){
                    int seat=k%4;
                    order[seat]=fresh.players[(seat+me)%4].folded?-1:n++;
                }
                mapStart=faceStart+n*stage.flipSeconds+.09f;
                ruleStart=mapStart+(fresh.theme!=0&&stage.wipe?look.transition:0);
                t=ruleStart+(app.useCutins&&stage.ruleCuts?stage.ruleSeconds:0);
                PrepareLots(fresh);
                lotStart=t;
                if(lotDrawn>=0&&stage.showLots)t+=stage.lotSeconds*(fresh.picking?LotHand/LotScene:1);
                if(fresh.picking){BeginPicks(t);return;}
                // The verdict covers the table, so the ranking card turns over after it.
                flipStart=t;
                if(fresh.theme==2&&stage.showRanks)t+=stage.rankFlip;
                // Then the card turns to the page that explains this verdict.
                pageStart=t;
                if(PageFor(fresh.rule)&&stage.showRanks)t+=stage.rankPage;
            }else faceStart=mapStart=ruleStart=flipStart=pageStart=t;
            lossStart=t;
            bool finals=app.useCutins&&fresh.over&&stage.finalCuts;
            if(finals)t+=stage.eliminationTime;
            winStart=t;
            if(finals)t+=stage.victoryTime;
            finishAt=t;
        }
        public void TickComic(){
            if(stage&&s!=null){LotSounds();PickSounds();}
            if(arm!=null&&!chipHeard&&BetProgress>=LandAt){
                chipHeard=true;
                if(skipOffset==0)app.ChipSound();
            }
            if(stage&&s!=null&&opening&&skipOffset==0&&dealtSound<2&&clock>=Launch(dealtSound+1)){
                dealtSound++;
                app.DealSound();
            }
            if(stage&&s!=null&&stage.slam&&riverCue>=0&&!riverHit&&clock>=riverCue){
                riverHit=true;
                if(skipOffset==0)app.Impact();
            }
            if(stage&&s!=null&&stage.showRanks&&RanksTurn&&!flipHeard&&clock>=flipStart){
                flipHeard=true;
                if(skipOffset==0&&stage.rankFlip>0)app.Impact();
            }
            if(stage&&s!=null&&stage.showRanks&&HasPage&&!pageHeard&&clock>=pageStart){
                pageHeard=true;
                if(skipOffset==0)app.DealSound();
            }
        }
        float CutRemaining=>app.useCutins&&cutActor>=0?Mathf.Max(0,cutStart+cutLength-time):0;
        public float ReadTime(){
            if(!stage||s==null||settled)return 0;
            float artDelay=Mathf.Max(BetRemaining,CutRemaining);
            if(s.board.Length>app.previousBoard)
                artDelay=Mathf.Max(artDelay,runoutStart+DealDelay(s.board.Length-app.previousBoard-1)+CardTime(s.board.Length-1)-clock);
            return artDelay;
        }
        float Flip(int seat){
            if(!settled||!s.show||order[seat]<0)return 1;
            return Unit((clock-faceStart)/stage.flipSeconds-order[seat]);
        }
        int VisibleCard(int seat,int k){
            var p=Relative(seat);
            if(opening&&FlightTime(seat,k)<1)return -2;
            if(k>=p.cards.Length)return -1;
            if(k==1&&seat!=0&&settled&&s.show&&Flip(seat)<.5f)return -1;
            if(seat!=0&&k==0&&time-publicTime<stage.flipSeconds*.5f)return -1;
            return p.cards[k];
        }
        int StackValue(int seat){
            if(Betting&&seat==betSeat&&BetProgress<.32f)return bankBefore;
            if(!playingEnd||clock>=lossStart||beforeResult==null)return Relative(seat).chips;
            int i=(me+seat)%4;
            var p=beforeResult.players[i];
            return Mathf.Max(0,p.chips-Mathf.Max(0,s.players[i].paid-p.paid));
        }
        void DrawComic(){
            DrawPlayfield();
            var c=!canRead||s.theme!=2?gold:rose;
            Panel(14,15,360,64,c);
            string phase=opening?"카드 분배":phases[(int)s.step];
            if(settled)phase=!canRead?"쇼다운":s.show?Modes[(int)s.rule]+(s.suit>=0&&canJudge?" · "+Suits[s.suit]:""):"폴드 승리";
            Label(22,17,176,34,Betting?phases[(int)betStreet]:phase,21,ivory,true);
            Label(22,48,176,25,"제 "+s.round+"판  /  앤티 "+s.ante,16,fog);
            Label(204,23,164,46,"팟   "+DisplayPot,29,gold,true);
            for(int i=0;i<4;i++)PlayerCard(i);
            if(Button(1345,15,113,42,"게임 방법",false,true,false,null,17))info=true;
            if(Button(1468,15,113,42,"나가기",false,true,false,null,17))leave=true;
            if(stage.showRanks)RankPanel();
            if(stage.seatTags)for(int i=0;i<4;i++)SeatTag(i);
            if(inCut)DuelPanel();
            else if(playingEnd)RevealPanel();
            Box(new Rect(0,766,1600,134),dark);Line(0,766,1600,gold);
            if(opening)IntroBar();
            else if(Betting)BetCaption();
            else if(inPick)PickBar();
            else if(playingEnd){
                string caption=clock<runoutStart?"마지막 베팅":!s.show?"승부 결정":clock<faceStart?"쇼다운":clock<mapStart?"비밀 카드 공개":clock<ruleStart?"테이블 변화":inLots?"균형 추첨":HasPage&&stage.showRanks&&clock>=pageStart?Modes[(int)s.rule]+" 규칙":RanksTurn&&stage.showRanks&&clock>=flipStart?"족보 순서 반전":Modes[(int)s.rule]+" 판정";
                if(clock>=lossStart)caption=clock>=winStart?"최종 우승":"탈락";
                Label(260,781,1000,51,caption,25,ivory,true);
                Box(new Rect(453,852,615,4),Fade(gold,.23f),2);
                Box(new Rect(453,852,615*Unit(clock/(s.picking?pickOpen:finishAt)),4),gold,2);
                if(Button(1209,800,268,60,"연출 건너뛰기",false,true,false,null,19))SkipShow();
            }else if(settled)Outcome();else Actions();
        }
    }
}
