using UnityEngine;
using static AMon.Hands;
namespace AMon
{
    // The left column. Each player has one card with the face, chips, cards, last move and bet.
    public sealed partial class BetaUI
    {
        void PlayerCard(int seat){
            int id=(me+seat)%4;var p=s.players[id];var c=Tint(seat);
            bool active=Betting?seat==betSeat:Current(seat)&&!settled;
            float x=stage.rosterCorner.x,y=stage.rosterCorner.y+stage.rosterStep*seat;
            var rect=new Rect(x,y,360,122);
            Box(rect,new Color(.066f,.045f,.071f,.93f),12);
            Box(new Rect(x,y,112,122),Fade(c,.16f),12);
            if(active)Box(rect,Fade(c,.125f),12);
            var tex=art.cast[p.avatar];
            if(tex){
                var face=p.avatar<stage.faces.Length?stage.faces[p.avatar]:new Vector2(.5f,420);
                float width=face.y*tex.width/tex.height;
                GUI.BeginGroup(new Rect(x+3,y+3,109,116));
                Pic(new Rect(54-width*face.x,8,width,face.y),tex,Fade(Color.white,p.folded?.4f:1));
                GUI.EndGroup();
            }
            Box(rect,Fade(c,p.folded?.3f:active?1:.74f),12,active?3:1.5f);
            Text(new Rect(x+124,y+10,34,32),(seat+1)+"P",18,c,true,TextAnchor.MiddleLeft);
            Text(new Rect(x+160,y+10,72,32),p.Name,22,ivory,true,TextAnchor.MiddleLeft);
            Token(new Vector2(x+138,y+67),27);
            Text(new Rect(x+160,y+48,72,38),StackValue(seat).ToString(),25,gold,true,TextAnchor.MiddleLeft);
            int n=s.step==Step.Discard?3:2;
            for(int k=0;k<n;k++){
                int card=VisibleCard(seat,k);
                if(card==-2)continue;
                Pic(new Rect(x+232+(n==3?33:61)*k,y+14,56,76),card<0?art.back:art.cards[card],Fade(Color.white,p.folded?.28f:1));
            }
            if(s.button==id)Badge(x+94,y+21);
            if(p.folded)Box(rect,Fade(ink,.4f),12);
            string status=p.folded?"폴드":settled?p.hand+"  "+Delta(p):s.step<=Step.Gift?(p.done?"준비 완료":"선택 중"):p.chips==0?"올인":active?"내 차례":p.action;
            if(active&&seat!=0&&s.step>=Step.Preflop)status="베팅 중";
            if(opening)status="";
            if(playingEnd&&!p.folded)status=canRead?p.hand:Flip(seat)<.5f?"공개 대기":"공개";
            if(Betting)status=active?moveName+" "+betAmount:p.folded?"폴드":p.action;
            if(!string.IsNullOrWhiteSpace(status)){
                var r=new Rect(x+122,y+103,settled&&!Betting?224:112,31);
                Box(r,active?c:dark,7);Box(r,Fade(c,.68f),7,1.4f);Text(r,status,16,active?ink:c,true);
            }
            if(opening||settled&&!Betting)return;
            int paid=p.paid-(Betting&&active&&BetProgress<LandAt?betAmount:0);
            var bet=new Rect(x+242,y+103,104,31);
            Box(bet,dark,7);Box(bet,Fade(gold,.5f),7,1.4f);Text(bet,"베팅  "+paid,16,gold,true);
        }
        // The faces are away from the table, so a small tag on the rail tells whose side it is.
        void SeatTag(int seat){
            float show=1-Smooth(Mathf.Sin(Mathf.PI*(settled&&s.theme!=0?mapProgress:0))*4);
            if(show<=0)return;
            var c=Fade(Tint(seat),show);
            Vector2 at=ToScreen(Rail+(seat==0?new Vector2(0,412):seat==1?new Vector2(-537,15):seat==2?new Vector2(0,-356):new Vector2(537,15)));
            float w=seat==0?112:94;
            var r=new Rect(at.x-w*.5f,at.y-15,w,30);
            Box(r,Fade(ink,show),8);Box(r,c,8,1.6f);Text(r,Relative(seat).Name+(seat==0?"  ·  나":""),17,c,true);
        }
    }
}
