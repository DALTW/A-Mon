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
        // The arm is drawn at the length of the artwork, so its cut end has to stay under something:
        // the player cards, the ranking card, the action bar or the top of the screen.
        bool Sheltered=>stage.showRanks&&stage.rankArea.yMax>=ToScreen(Bank(3)).y+130;
        float Exit(int seat){
            var near=ToTable(new Vector2(stage.rosterCorner.x+360,0));
            var far=ToTable(new Vector2(Sheltered?stage.rankArea.x:1600,766));
            return seat==0?far.y:seat==1?near.x:seat==2?near.y:far.x;
        }
        // How far a point is past that edge.
        float Under(int seat,Vector2 p)=>seat==0?p.y-Exit(0):seat==1?Exit(1)-p.x:seat==2?Exit(2)-p.y:p.x-Exit(3);
        // My own arm is nearest to the camera.
        static float ArmSize(int seat)=>seat==0?427*1.25f:seat==2?344*1.15f:391*1.12f;
        // Resting direction of the hand: 0 is up, 90 right, 180 down, 270 left.
        static float Lean(int seat)=>seat==0?13:seat==1?81:seat==2?189:277;
        // The arm is one rigid piece. It slides along its own length and swings from the hidden
        // elbow, and the fingers and the chips use the same wrist up to the release frame.
        void Gesture(float t,float size,out Vector2 wrist,out float angle,out Vector2 held){
            float lean=Lean(betSeat);
            Vector2 bank=Bank(betSeat),grip=arm.pinch/1024f-WristUV,hem=new Vector2(0,1-WristUV.y);
            Vector2 axis=Rotate(Vector2.up,lean);
            float along=Mathf.Max(.5f,Vector2.Dot(axis,-Edge(betSeat)));
            Vector2 elbow=bank+Rotate((hem-grip)*size,lean);
            float enter=Smooth(t/.34f),back=Smooth((t-.31f)/.11f),push=Smooth((t-.405f)/.17f),leave=Smooth((t-.69f)/.31f);
            float held01=push*(1-leave);
            float spare=Under(betSeat,elbow)/along-size*.13f*Mathf.Sqrt(1-along*along)/along-10;
            float drive=Mathf.Clamp(spare,0,84*arm.reach);
            float hide=-Under(betSeat,bank)/along+size*.25f;
            elbow+=axis*(hide*(1-enter)+hide*leave+15*back*(1-push)-drive*held01);
            // Small enough to stay off this player's own cards.
            float swing=betSeat==0?.6f:betSeat==1?-.2f:betSeat==2?.35f:.45f;
            angle=lean+swing*(-6*(1-enter)-4.5f*back*(1-push)+(6.5f+Mathf.Abs(arm.snap)*.22f)*held01-5*leave);
            wrist=elbow-Rotate(hem*size,angle);
            held=wrist+Rotate(grip*size,angle);
        }
        void DrawSleeve(Texture2D tex,Vector2 wrist,float angle,float size,Vector2 shift,Color tint){
            var matrix=GUI.matrix;
            var axis=Rotate(Vector2.up,angle);
            float along=Mathf.Max(.4f,Vector2.Dot(axis,-Edge(betSeat)));
            float under=Under(betSeat,wrist+axis*((1-WristUV.y)*size));
            // Nothing is drawn far beyond the edge, so the sleeve never shows on the other side of a panel.
            // The action bar is slightly transparent, so my own arm stops right below its top edge.
            float keep=1-Mathf.Max(0,under-(betSeat==0?34:120))/along/size;
            if(keep<=.02f)return;
            wrist+=shift;
            // Rotate a local canvas inside the GUI clip, not a long vertical
            // rectangle which IMGUI would trim before rotating at the left/right seats.
            const float magnify=1.45f;
            Vector3 origin=new Vector3(800,292,0);
            GUI.matrix=matrix*Matrix4x4.TRS(wrist,Quaternion.Euler(0,0,angle),Vector3.one*magnify)
                *Matrix4x4.Translate(-origin);
            Vector2 top=(Vector2)origin-WristUV*(size/magnify);
            // Only a seat without a panel (ranking card turned off) still needs more cloth.
            float extra=Mathf.Max(0,30-under)/along;
            if(under>0)extra=0;
            size/=magnify;extra/=magnify;
            const float hem=.817f;
            if(extra>0){
                Slice(tex,new Rect(top.x,top.y+size*hem-1,size,(1-hem)*size+extra+1),new Rect(0,0,1,1-hem),tint);
                Slice(tex,new Rect(top.x,top.y,size,size*hem),new Rect(0,1-hem,1,hem),tint);
            }else Slice(tex,new Rect(top.x,top.y,size,size*keep),new Rect(0,1-keep,1,keep),tint);
            GUI.matrix=matrix;
        }
        void DrawBet(){
            float t=Unit(BetProgress);
            float size=ArmSize(betSeat)*arm.scale*look.handSize;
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
