using UnityEngine;
namespace AMon
{
    public sealed partial class BetaUI
    {
        const float Entrance=.38f;
        const float Release=.52f;
        int dealtSound=-1;
        bool showDealer=>stage&&stage.dealerIntro&&stage.dealSheet&&s.step==Step.Discard;
        float ExitStart=>Entrance+stage.throwPeriod*3;
        float OpeningDuration=>ExitStart+Mathf.Max(.52f,stage.flight);
        bool opening=>showDealer&&clock<OpeningDuration;
        int FlightIndex(int seat){
            int offset=(me+seat+7-s.button)%4;
            return offset;
        }
        float Launch(int round)=>Entrance+stage.throwPeriod*(round+Release);
        float FlightTime(int seat,int round){
            if(!showDealer)return 1;
            return Unit((clock-Launch(round)-FlightIndex(seat)*.048f)/stage.flight);
        }
        float Raise=>Smooth(clock/Entrance)*(1-Smooth((clock-ExitStart)/.47f));
        Vector2 StageCenter=>new Vector2(800,361+(1-Raise)*105);
        float SheetSize=>406*stage.dealerSize;
        Vector2 Fingertips=>StageCenter+new Vector2(-.293f,.202f)*SheetSize;
        void DrawOpening(){
            float cycle=(clock-Entrance)/stage.throwPeriod;
            float t=cycle<0?0:cycle>=3?1:Mathf.Repeat(cycle,1);
            int pose=t<.12f?0:t<.30f?1:t<.45f?2:t<Release?3:t<.78f?4:5;
            if(cycle>=3)pose=0;
            Vector2 center=StageCenter;
            float size=SheetSize;
            float baseY=center.y+size*.5f;
            Color edge=Fade(sun,Raise);
            float sway=Mathf.Sin(Unit(cycle/3)*Mathf.PI*6);
            // Dim the whole room. IMGUI clips to 1600 x 900 in the current space, so leave the table's.
            var close=GUI.matrix;GUI.matrix=canvas;
            Box(new Rect(0,0,1600,766),Fade(ink,.43f*Raise));
            GUI.matrix=close;
            // Draw a two-tone halo and rays behind the original six-frame sprite.
            Vector2 pivot=center-Vector2.up*23;
            float radius=size*.425f;
            Box(new Rect(pivot.x-radius,pivot.y-radius,radius*2,radius*2),Fade(ink,.81f*Raise),radius);
            Box(new Rect(pivot.x-radius,pivot.y-radius,radius*2,radius*2),edge,radius,3);
            for(int i=0;i<32;i++){
                float angle=i*11.25f+clock*8;
                var d=Dir(angle);
                float len=i%4==0?41:i%2==0?24:13;
                Stroke(pivot+d*(radius+6),pivot+d*(radius+6+len*(1+.25f*sway)),i%4==0?3:1.5f,edge);
                if(i%4==0)Twinkle(pivot+d*(radius+len+16),6+2*sway,edge);
            }
            float padX=2f/stage.dealSheet.width,padY=2f/stage.dealSheet.height;
            Rect uv=new Rect((pose%3)/3f+padX,pose<3?.5f+padY:padY,1f/3-2*padX,.5f-2*padY);
            Slice(stage.dealSheet,new Rect(center.x-size*.5f,center.y-size*.5f,size,size),uv,Fade(Color.white,Raise));
            var tag=new Rect(638,baseY-15,324,44);
            Box(tag,Fade(ink,Raise),9);Box(tag,edge,9,1.7f);
            Text(tag,"D E A L E R      아몬",20,edge,true);
            if(t>=Release&&t<.78f){
                float f=(t-Release)/.26f;
                for(int i=0;i<10;i++){
                    var d=Dir(36*i);
                    Stroke(Fingertips+d*12,Fingertips+d*(23+40*f),3,Fade(ivory,1-f));
                }
            }
        }
        void Toss(int seat,int index,Vector2 dest,float width,float angle,int id){
            float f=FlightTime(seat,index);
            if(f<=0||f>=1)return;
            float eased=1-(1-f)*(1-f);
            Vector2 mid=(Fingertips+dest)*.5f+new Vector2(seat==3?110:-92,seat==2?-145:-105);
            Vector2 point=Vector2.Lerp(Vector2.Lerp(Fingertips,mid,eased),Vector2.Lerp(mid,dest,eased),eased);
            var col=Tint(seat);
            if(f<.8f){
                var tangent=Vector2.Lerp(mid-Fingertips,dest-mid,eased).normalized;
                var side=new Vector2(-tangent.y,tangent.x);
                for(int i=-1;i<=1;i++){
                    Vector2 v=point+side*(16*i);
                    Stroke(v-tangent*14,v-tangent*(82+Mathf.Cos(f*13+i)*22),3,Fade(col,(1-f)*.74f));
                }
            }
            float spin=(seat==1||seat==2?-1:1)*318;
            float flip=seat==0?Mathf.Max(.04f,Mathf.Abs(1-2*Smooth((f-.56f)/.4f))):1;
            VCard(point,Mathf.Lerp(42,width,Pop(f))+Mathf.Sin(f*Mathf.PI)*17,seat==0&&f>=.76f?id:-1,
                angle+spin*(eased-1),col,1,flip);
        }
        void Airborne(){
            if(!opening)return;
            for(int k=0;k<3;k++){
                for(int seat=1;seat<4;seat++){
                    Vector2 offset=seat==2?Vector2.right:Vector2.up;
                    Toss(seat,k,Place(seat)+offset*((k-1)*(look.otherWidth+9)),look.otherWidth,
                        seat==2?0:seat==1?90:-90,-1);
                }
                if(k<self.cards.Length){
                    float w=cfg.handWidth*stage.fanScale;
                    var dest=cfg.handCenter+new Vector2((k-1)*w*.78f,k==1?-5:4);
                    Toss(0,k,dest,w,(k-1)*cfg.fanDegrees*1.47f,self.cards[k]);
                }
            }
        }
        void IntroBar(){
            int lap=Mathf.Clamp(Mathf.FloorToInt((clock-Entrance)/stage.throwPeriod)+1,1,3);
            Label(250,786,1040,55,"카드 분배     "+lap+"  /  3",26,ivory,true);
            Box(new Rect(460,851,620,4),Fade(gold,.24f),2);
            Box(new Rect(460,851,620*Unit(clock/OpeningDuration),4),gold,2);
            if(Button(1209,800,268,60,"연출 건너뛰기",false,true,false,null,19))skipOffset=OpeningDuration+1;
        }
    }
}
