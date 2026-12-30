using UnityEngine;

namespace AMon
{
    // The three drawings in each set share a wrist registration. Pinch is measured
    // from the top-left of the original 1024 x 1024 canvas, not the trimmed bounds.
    [System.Serializable]
    public sealed class BettingArm
    {
        [InspectorName("칩 쥐기")] public Texture2D grip;
        [InspectorName("던지기")] public Texture2D flick;
        [InspectorName("놓기")] public Texture2D open;
        [InspectorName("칩 중심 (1024px 기준)")] public Vector2 pinch;
        [InspectorName("동작 시간 (초)"), Range(.75f,1.8f)] public float duration;
        [InspectorName("손목 회전 (도)"), Range(-23,23)] public float snap;
        [InspectorName("내미는 거리"), Range(.65f,1.24f)] public float reach;
        [InspectorName("칩 높이"), Range(12,135)] public float lob;
        [InspectorName("칩 회전수"), Range(.1f,2.2f)] public float turns;
        [InspectorName("손 크기"), Range(.8f,1.2f)] public float scale=1;
        public BettingArm(Vector2 position,float seconds,float angle,float distance,float height,float spin){
            pinch=position;duration=seconds;snap=angle;reach=distance;lob=height;turns=spin;
        }
        public bool Complete=>grip&&flick&&open;
    }

    public sealed partial class BetaUI
    {
        const float FlickAt=.515f,OpenAt=.656f,LandAt=.845f;
        static readonly Vector2 WristUV=new Vector2(.5f,.515f);
        BettingArm arm;
        float betStart,betLength;
        int betSeat,betAmount,potBefore,bankBefore;
        bool chipHeard;
        string moveName;
        Step betStreet;
        float BetProgress=>(time-betStart)/Mathf.Max(.01f,betLength);
        bool Betting=>arm!=null&&BetProgress<1;
        float BetRemaining=>Betting?Mathf.Max(0,betStart+betLength-time):0;
        public bool SyncCoin=>Betting&&look.useHands;
        int DisplayPot=>Betting&&BetProgress<LandAt?potBefore:s.pot;
        void StartBet(State prior,int id,int amount,int owed){
            arm=stage.Arm(prior.players[id].avatar);
            if(!look.useHands||arm==null||!arm.Complete){arm=null;return;}
            betSeat=(id-me+4)%4;
            potBefore=prior.pot;bankBefore=prior.players[id].chips;betAmount=amount;
            betStart=time;betStreet=prior.step;chipHeard=false;
            bool all=amount==bankBefore;
            moveName=all?(amount<=owed?"올인 콜":"올인"):amount<=owed?"콜":prior.price>0?"레이즈":"벳";
            betLength=arm.duration*(all?1.14f:1);
        }
        void BetCaption(){
            var p=Relative(betSeat);var accent=Tint(betSeat);
            Label(220,782,1160,40,p.Name+"   ·   "+moveName,23,accent,true);
            Token(new Vector2(738,851),32);
            Label(763,825,126,50,betAmount+" 칩",26,ivory,true);
        }
        // These positions are also used by the static piles so the flight ends on a real top chip.
        static int PileCount(int pot)=>Mathf.Clamp((pot+5)/6,1,5);
        static int PileHeight(int pot,int piles)=>Mathf.Clamp((pot+piles*2-1)/(piles*2),1,10);
        static readonly Vector2 Pot=new Vector2(800,300);
        Vector2 PileBase(int k,int count)=>Pot+new Vector2(36*look.chipSize*(k-(count-1)*.5f),Mathf.Sin(k*4)*7);
        Vector2 DropTarget(int offset){
            int count=PileCount(s.pot),level=PileHeight(s.pot,count)-1;
            int near=betSeat==1?0:betSeat==3?count-1:count/2;
            int k=Mathf.Clamp(near+offset,0,count-1);
            return PileBase(k,count)+new Vector2(0,-level*34*look.chipSize*.103f);
        }
        static Vector2 Rotate(Vector2 v,float deg){
            var d=Dir(deg);
            return new Vector2(v.x*d.x-v.y*d.y,v.x*d.y+v.y*d.x);
        }
        Vector2 Edge(int seat)=>seat==0?Vector2.down:seat==1?Vector2.right:seat==2?Vector2.up:Vector2.left;
        // Where a sleeve leaves the picture, in table coordinates. The left one comes out from
        // under the player cards, the others from the edge of the screen or the action bar.
        float Exit(int seat){
            var near=ToTable(new Vector2(stage.rosterCorner.x+300,0));
            var far=ToTable(new Vector2(1600,766));
            return seat==0?far.y:seat==1?near.x:seat==2?near.y:far.x;
        }
        // GUI coordinates have +Y down. All motion is built in seat space, then the
        // fingers and the chips use the same wrist transform up to the release frame.
        void Gesture(float t,float size,out Vector2 wrist,out float angle,out Vector2 held){
            bool side=betSeat==1||betSeat==3;
            Vector2 inward=Edge(betSeat);
            Vector2 across=new Vector2(-inward.y,inward.x);
            Vector2 bank=Bank(betSeat);
            float baseline=betSeat==0?32:betSeat==1?103:betSeat==2?220:282;
            float wind=Smooth(t/.35f);
            float windBack=Smooth((t-.305f)/.105f);
            float push=Smooth((t-.405f)/.188f);
            float retract=Smooth((t-.718f)/.282f);
            float angleBack=arm.snap*windBack;
            float turn=arm.snap*.45f*(1-wind)-angleBack+arm.snap*1.57f*push-arm.snap*.72f*Smooth((t-.598f)/.35f);
            angle=baseline+turn*(side?.32f:.67f);
            var toCenter=(Pot-bank).normalized;
            float drive=betSeat==0?165:betSeat==2?98:144;
            var direction=(inward*.39f+toCenter*.61f).normalized;
            float offscreen=Mathf.Abs((side?bank.x:bank.y)-Exit(betSeat));
            float hide=offscreen+size*.4f;
            Vector2 marker=bank-inward*(hide*(1-wind)+hide*retract)
                +direction*(drive*arm.reach*push*(1-retract)-18*windBack)
                +across*(arm.snap*1.4f*Mathf.Sin(t*Mathf.PI*2)+20*retract);
            // Left passes above that player's cards and right passes below, clear of both hands.
            float elbow=bank.y+(betSeat==1?-52:52);
            if(side)marker.y+=Mathf.Lerp(elbow-bank.y,0,wind*(1-retract));
            if(betSeat==2)marker.x+=39;
            if(betSeat==0)marker.x-=16;
            Vector2 gripOffset=arm.pinch/1024f-WristUV;
            if(side){
                // Aim the upper end of the sleeve at the elbow. Allow for
                // the thumb being left of the sleeve axis on every right hand.
                Vector2 delta=marker-new Vector2(Exit(betSeat),elbow);
                float span=Vector2.Dot(delta,inward);
                float wanted=90+Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg
                    -Mathf.Asin(Mathf.Clamp(gripOffset.x*size/Mathf.Max(1,delta.magnitude),-.4f,.4f))*Mathf.Rad2Deg;
                angle=Mathf.LerpAngle(angle,wanted,.72f*Smooth((span-32)/152f));
            }
            wrist=marker-Rotate(gripOffset*size,angle);
            held=marker;
        }
        void DrawSleeve(Texture2D tex,Vector2 wrist,float angle,float size,Vector2 shift,Color tint){
            var matrix=GUI.matrix;
            wrist+=shift;
            // Rotate a local canvas inside the GUI clip, not a long vertical
            // rectangle which IMGUI would trim before rotating at the left/right seats.
            const float magnify=1.45f;
            Vector3 origin=new Vector3(800,292,0);
            GUI.matrix=matrix*Matrix4x4.TRS(wrist,Quaternion.Euler(0,0,angle),Vector3.one*magnify)
                *Matrix4x4.Translate(-origin);
            // Keep fingers, wrist and gold cuff at native proportions. Continue
            // only the cloth below the cuff to the off-screen elbow.
            const float hem=.817f;
            Vector2 top=(Vector2)origin-WristUV*(size/magnify);
            var axis=Rotate(Vector2.up,angle);
            float distance=Mathf.Abs((betSeat==1||betSeat==3?wrist.x:wrist.y)-Exit(betSeat));
            float length=(distance+size*.17f)/Mathf.Max(.28f,Vector2.Dot(axis,-Edge(betSeat)));
            float extra=Mathf.Max(0,length-(1-WristUV.y)*size);
            size/=magnify;extra/=magnify;
            Slice(tex,new Rect(top.x,top.y+size*hem-1,size,(1-hem)*size+extra+1),
                new Rect(0,0,1,1-hem),tint);
            Slice(tex,new Rect(top.x,top.y,size,size*hem),new Rect(0,1-hem,1,hem),tint);
            GUI.matrix=matrix;
        }
        void DrawBet(){
            float t=Unit(BetProgress);
            float size=(betSeat==2?344:betSeat==0?427:391)*arm.scale*look.handSize;
            Gesture(t,size,out var wrist,out float angle,out var held);
            float power=Smooth((t-.36f)/.18f);
            float shadowHeight=power*(1-Smooth((t-.57f)/.3f));
            var artFrame=t<FlickAt?arm.grip:t<OpenAt?arm.flick:arm.open;
            DrawSleeve(artFrame,wrist,angle,size,new Vector2(4,7+shadowHeight*8),Fade(Color.black,.32f));
            int tokens=betAmount>=3?3:betAmount;
            var d=42*look.chipSize;
            if(t<FlickAt){
                for(int i=0;i<tokens;i++)
                    Token(held-Edge(betSeat)*i*2.25f,d+3*power,angle+i*26);
                DrawSleeve(artFrame,wrist,angle,size,Vector2.zero,Color.white);
                return;
            }
            Gesture(FlickAt,size,out _,out float releaseAngle,out var from);
            // The chip clears the thumb on the same frame that the index and
            // middle finger extend. All chips start at that same contact point.
            Vector2 target=DropTarget(0);
            var tangent=target-from;
            var normal=new Vector2(-tangent.y,tangent.x).normalized;
            for(int k=tokens-1;k>=0;k--){
                int lane=k==0?0:k==1?-1:1;
                float start=FlickAt+k*.005f;
                float f=Unit((t-start)/(LandAt-start));
                float arc=4*f*(1-f);
                var land=DropTarget(lane);
                Vector2 offset=normal*lane*(26*arc);
                Vector2 ground=Vector2.Lerp(from,land,1-(1-f)*(1-f))+offset;
                float loft=arm.lob*arc;
                float bounce=Unit((t-LandAt)/.094f);
                if(t>=LandAt){
                    // Settle into the pile without drawing a second copy after contact.
                    if(k!=0||bounce>=1)continue;
                    loft=8*Mathf.Sin(bounce*Mathf.PI);
                    ground+=normal*(3*Mathf.Sin(bounce*Mathf.PI));
                }
                var center=ground-Vector2.up*loft;
                float diameter=Mathf.Lerp(d+3,34*look.chipSize,f)+arc*5;
                float r=diameter*.5f;
                Box(new Rect(ground.x-r,ground.y-r*.58f+6,2*r,r*1.16f),Fade(Color.black,.33f-.17f*arc),r);
                Token(center,diameter,releaseAngle+arm.turns*360*f+k*64);
            }
            DrawSleeve(artFrame,wrist,angle,size,Vector2.zero,Color.white);
        }
    }
}
