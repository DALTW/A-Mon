using UnityEngine;

namespace AMon
{
    [System.Serializable]
    public sealed class PlayerPlate
    {
        [InspectorName("기본 패널")] public Texture2D normal;
        [InspectorName("강조 패널")] public Texture2D active;
        [InspectorName("이름표")] public Texture2D tag;
        [InspectorName("내 이름표")] public Texture2D localTag;
        [InspectorName("이름 글자색")] public Color nameColor=new Color32(255,243,217,255);
        [InspectorName("상태 글자색")] public Color textColor=Color.white;
    }

    public sealed partial class BetaUI
    {
        // Coordinates follow the approved 360 x 134 design, with 5/6 px of transparent padding.
        // The crest sheet is ordered Mina, Jack, Kai, Baron. Index by avatar, never seat.
        static readonly Rect[] crestRegions={
            new Rect(1,625,625,625),new Rect(627,625,624,625),
            new Rect(7,1,618,623),new Rect(635,0,617,623)
        };
        static readonly Color plateGold=new Color32(245,207,131,255);
        static readonly Color plateIvory=new Color32(255,243,217,255);

        void PlatePortrait(int avatar,float x,float y,bool folded){
            var tex=art.cast[avatar];
            if(!tex)return;
            var face=avatar<stage.faces.Length?stage.faces[avatar]:new Vector2(.5f,420);
            float w=face.y*tex.width/tex.height;
            GUI.BeginGroup(new Rect(x+6,y+8,101,120));
            Pic(new Rect(50-w*face.x,2,w,face.y),tex,Fade(Color.white,folded?.48f:1));
            Pic(new Rect(0,83,101,45),bottomShade,Fade(Color.white,.73f));
            GUI.EndGroup();
            // Restore the brooch in front of the shoulder, keeping the portrait replaceable.
            if(!stage.crestAtlas)return;
            var r=crestRegions[avatar];
            var uv=new Rect(r.x/1254f,1-r.yMax/1254f,r.width/1254f,r.height/1254f);
            Box(new Rect(x+69.5f,y+80.5f,47,47),plateGold,24);
            Box(new Rect(x+71,y+82,44,44),ink,22);
            Slice(stage.crestAtlas,new Rect(x+70,y+81,46,46),uv,Color.white);
        }

        void PlayerCard(int seat){
            int id=(me+seat)%4;
            var p=s.players[id];
            var style=stage.Plate(p.avatar);
            bool choosing=s.step<=Step.Gift;
            bool active=!opening&&!p.folded&&(Betting?seat==betSeat:
                settled?PickTurn==id:Current(seat)&&(!choosing||seat==0));
            float x=stage.rosterCorner.x,y=stage.rosterCorner.y+stage.rosterStep*seat;
            var saved=GUI.matrix;
            var corner=new Vector3(x,y,0);
            GUI.matrix=saved*Matrix4x4.TRS(corner,Quaternion.identity,new Vector3(stage.panelScale,stage.panelScale,1))*Matrix4x4.Translate(-corner);
            var panel=active&&style.active?style.active:style.normal;
            if(panel)Pic(new Rect(x-5,y-6,370,146),panel);
            else{
                Box(new Rect(x,y,360,134),dark,10);
                Box(new Rect(x,y,360,134),Tint(seat),10,2);
                if(active)Box(new Rect(x+115,y+96,116,30),Tint(seat),6);
            }
            PlatePortrait(p.avatar,x,y,p.folded);
            if(s.button==id){
                Box(new Rect(x+78,y+5,32,32),ink,16);
                Box(new Rect(x+78,y+5,32,32),plateGold,16,1);
                Box(new Rect(x+80,y+7,28,28),gold,14);
                Label(x+80,y+6,28,28,"D",17,ink,true);
            }
            Label(x+118,y+9,36,36,(seat+1)+"P",16,plateIvory,true);
            Label(x+153,y+7,66,40,p.Name,stage.panelNameSize,style.nameColor,true);
            Token(new Vector2(x+134,y+72),26);
            Text(new Rect(x+160,y+48,65,44),StackValue(seat).ToString(),stage.chipTextSize,stage.chipTextColor,true,TextAnchor.MiddleLeft,true);

            int n=s.step==Step.Discard?3:2;
            for(int k=0;k<n;k++){
                int card=VisibleCard(seat,k);
                if(card==-2)continue;
                float left=x+224+(n==3?34:63)*k;
                Box(new Rect(left+1,y+19,53,71),Fade(Color.black,.5f),4);
                Box(new Rect(left,y+16,53,71),plateGold,4);
                Pic(new Rect(left+.8f,y+16.8f,51.4f,69.4f),card<0?art.back:art.cards[card]);
            }
            if(p.folded)Box(new Rect(x+5,y+5,350,124),Fade(ink,.53f),7);

            // Keep the numeric delta separate from long hand names at showdown.
            bool result=settled&&!Betting;
            string status;
            if(p.folded)status="폴드";
            else if(opening)status="분배 중";
            else if(Betting)status=active?moveName+" "+betAmount:p.action;
            else if(result&&HasPick)status=PickStatus(id);
            else if(result)status=playingEnd&&!canJudge?(Flip(seat)<.5f?"공개 대기":"공개"):
                string.IsNullOrWhiteSpace(p.hand)?"승리":p.hand;
            else if(choosing)status=p.done?"준비 완료":"선택 중";
            else if(p.chips==0)status="올인";
            else if(active)status=seat==0?"내 차례":"베팅 중";
            else status=p.action;
            if(string.IsNullOrWhiteSpace(status))status="대기";
            int size=status.Length>=8?12:status.Length>=6?14:16;
            Label(x+122,y+95,102,31,status,size,active?stage.selectedTextColor:style.textColor,true);

            int paid=p.paid-(Betting&&active&&BetProgress<LandAt?betAmount:0);
            bool revealDelta=result&&!playingEnd;
            string right=revealDelta?Delta(p):"베팅  "+paid;
            Color amount=revealDelta&&p.chips!=p.start?(p.chips>p.start?mint:rose):stage.chipTextColor;
            Label(x+236,y+95,110,31,right,16,amount,true);
            GUI.matrix=saved;
        }

        void SeatTag(int seat){
            float show=1-Smooth(Mathf.Sin(Mathf.PI*(settled&&s.theme!=0?mapProgress:0))*4);
            if(show<=0)return;
            var player=Relative(seat);
            var style=stage.Plate(player.avatar);
            bool local=seat==0,side=seat==1||seat==3;
            Vector2 at=ToScreen(Rail+stage.TagPosition(seat));
            float w=local?137:114,z=stage.tagScale*(side?stage.sideTagScale:1);
            float left=at.x-w*z*.5f;
            var tex=local?style.localTag:style.tag;
            if(tex)Pic(new Rect(left-5*z,at.y-24*z,(w+11)*z,48*z),tex,Fade(Color.white,show));
            else{
                var r=new Rect(left,at.y-16*z,w*z,32*z);
                Box(r,Fade(ink,show),8);Box(r,Fade(Tint(seat),show),8,1.6f);
            }
            Label(left+(tex?10*z:0),at.y-17*z,w*z,32*z,player.Name+(local?" · 나":""),
                Mathf.RoundToInt((stage.tagTextSize-(local?1:0))*z),Fade(style.nameColor,show),true);
        }
    }
}
