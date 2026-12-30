using UnityEngine;
using System.Collections.Generic;
using static AMon.Hands;

namespace AMon
{
    // Hand ranking guide on the right. It only reads cards the local player can already see.
    public sealed partial class BetaUI
    {
        static readonly string[] rankHints={"가장 높은 카드","같은 숫자 2장","2장 + 2장","같은 숫자 3장","연속 숫자 5장",
            "3장 + 2장","같은 무늬 5장","같은 숫자 4장","무늬 + 연속","7 8 9 10 A"};
        int rankShown=-1,rankRound=-1;
        float rankTime=-100f,rankBack=-100f,pageBack=-100f;
        bool rankTurned,pageTurned;
        readonly List<int> seen=new List<int>(7);

        // The devil map (Reverse and Dark) makes weak hands win: the list is turned upside down.
        bool RanksTurn=>settled&&s.show&&s.theme==2;
        float TurnProgress=>!RanksTurn||clock<flipStart?0:Unit((clock-flipStart)/Mathf.Max(.01f,stage.rankFlip));

        // These verdicts do not follow the plain list, so the card turns to their own page.
        static bool PageFor(Rule rule)=>rule==Rule.Angel||rule==Rule.Balance||rule==Rule.Light||rule==Rule.Dark;
        bool HasPage=>settled&&s.show&&PageFor(s.rule);
        float PageProgress=>!HasPage||clock<pageStart?0:Unit((clock-pageStart)/Mathf.Max(.01f,stage.rankPage));

        // Highlighted category (-1 for none) and the note under the table.
        int MyRank(out string note){
            note="";
            if(self.folded){note="폴드";return -1;}
            if(settled&&s.show&&canRead&&(!RanksTurn||TurnProgress>=.5f)){
                bool special=s.rule==Rule.Balance||s.rule==Rule.Light||s.rule==Rule.Dark;
                note=s.rule==Rule.Reverse?"가장 약한 5장이 승리\n7 이하 하이카드가 최우선":s.rule==Rule.Normal?"가장 강한 5장이 승리":"";
                if(special)return -1;
                // The label is the hand that was really judged, including the low hand of Reverse.
                if(self.hand.EndsWith(Titles[0]))return 0;
                return System.Array.IndexOf(Titles,self.hand);
            }
            seen.Clear();
            for(int k=0;k<self.cards.Length;k++)if(!opening||FlightTime(0,k)>=1)seen.Add(self.cards[k]);
            if(seen.Count==0)return -1;
            bool angel=false,devil=false;
            foreach(int c in seen){angel|=Rank(c)==11;devil|=Rank(c)==0;}
            // The third card is always thrown away, so only a kept pair counts at this point.
            if(s.step==Step.Discard&&seen.Count>2){
                int a=Rank(seen[0]),b=Rank(seen[1]),c=Rank(seen[2]);
                return a==b||b==c||a==c?1:0;
            }
            note=angel&&devil?"천사 · 악마 보유":angel?"천사 모드면 족보 대신 천사":devil?"역족보면 약한 족보가 승리":"";
            for(int i=0;i<s.board.Length;i++)
                if(i<app.previousBoard||clock-runoutStart-DealDelay(i-app.previousBoard)>=CardTime(i)*.6f)seen.Add(s.board[i]);
            return Category(seen.ToArray());
        }
        static readonly Color print=new Color32(58,29,22,255),goldLeaf=new Color32(176,128,42,255),wine=new Color32(122,22,34,255);
        void RankPanel(){
            var area=stage.rankArea;
            int mine=MyRank(out var note);
            if(Event.current.type==EventType.Repaint&&(mine!=rankShown||rankRound!=s.round)){
                rankShown=mine;rankRound=s.round;rankTime=time;
            }
            var c=stage.Accent(self.avatar);
            float turn=TurnProgress;
            if(Event.current.type==EventType.Repaint){
                if(turn>0)rankTurned=true;
                else if(rankTurned&&!RanksTurn){rankTurned=false;rankBack=time;}
            }
            // Return to the usual order when the next hand is dealt.
            bool back=!RanksTurn&&time-rankBack<.7f;
            if(back)turn=1-Unit((time-rankBack)/.7f);
            float page=PageProgress;
            if(Event.current.type==EventType.Repaint){
                if(page>0)pageTurned=true;
                else if(pageTurned&&!HasPage){pageTurned=false;pageBack=time;rankBack=-100f;}
            }
            float open=Unit((time-pageBack)/.3f);
            if(!HasPage&&open<1){turn=0;back=false;}
            float evil=Smooth(turn*2.2f),heat=back?0:Mathf.Sin(turn*Mathf.PI);
            var matrix=GUI.matrix;
            if(heat>0){
                float shake=heat*2.6f*stage.motion;
                GUI.matrix=matrix*Matrix4x4.Translate(new Vector3(Mathf.Sin(time*61)*shake,Mathf.Sin(time*47+1)*shake*.7f,0));
            }
            // Turn the whole card about its upright axis, edge-on at the half.
            float edge=page>0?Mathf.Abs(Mathf.Cos(page*Mathf.PI)):HasPage?1:Mathf.Sin(open*Mathf.PI*.5f);
            if(edge<.999f)GUI.matrix*=Matrix4x4.TRS(area.center,Quaternion.identity,new Vector3(Mathf.Max(.02f,edge),1+.035f*(1-edge),1))*Matrix4x4.Translate(-area.center);
            // Printed on the blank card. The fractions follow the plaque and the
            // corner ornaments of the artwork, so the list scales with the panel.
            for(int k=4;k>0;k--)Box(new Rect(area.x-k+2,area.y-k+4,area.width+2*k,area.height+2*k),Fade(Color.black,.13f),13+k);
            if(evil>0)for(int k=5;k>0;k--){
                float g=k*(1.5f+heat*2.2f);
                Box(new Rect(area.x-g,area.y-g,area.width+2*g,area.height+2*g),Fade(ember,evil*(.09f+.12f*heat)),13+g);
            }
            float holy=s.theme==1?Smooth(page*2-1):0;
            if(holy>0)for(int k=5;k>0;k--){
                float g=k*(1.6f+.5f*Mathf.Sin(time*2.4f));
                Box(new Rect(area.x-g,area.y-g,area.width+2*g,area.height+2*g),Fade(sun,.13f*holy),13+g);
            }
            var paper=Color.Lerp(Color.white,new Color(1,.86f,.80f),evil*.75f);
            if(stage.rankCard)LongCard(area,stage.rankCard,paper);
            else Box(area,ivory*paper,13);
            if(page>=.5f){RulePage(area,c);GUI.matrix=matrix;return;}
            string heading=turn<.5f?"족보":s.rule==Rule.Dark?"악마 우세":"역족보";
            Text(Plaque(area),heading,19,Fade(sun,Unit(Mathf.Abs(turn-.5f)*7)),true);
            float top=ListTop(area),row=ListRow(area),side=area.width*.066f;
            float burst=1-Smooth((time-rankTime)/.7f);
            for(int i=1;i<Titles.Length;i++)Box(new Rect(area.x+side+4,top+i*row-.5f,area.width-2*side-8,1),Fade(goldLeaf,.34f));
            Rect hot=default;
            // Strong hands sink first, then the weak ones climb over them.
            for(int i=0;i<Titles.Length;i++){
                int rank=Titles.Length-1-i,pair=Mathf.Min(rank,i);
                float f=Smooth((turn-pair*.085f)/.62f),swing=Mathf.Sin(f*Mathf.PI);
                bool rising=rank<Titles.Length/2;
                var r=new Rect(area.x+side+(rising?-13:9)*swing,top+Mathf.Lerp(i,rank,f)*row,area.width-2*side,row);
                if(rank==mine){hot=r;if(!rising||swing<=.01f)continue;}
                if(swing>.01f){
                    Box(new Rect(r.x+2,r.y+3,r.width,r.height),Fade(Color.black,.25f*swing),6);
                    Box(r,Color.Lerp(new Color32(246,232,212,255),new Color32(255,196,176,255),rising?swing:0),6);
                    Box(r,Fade(rising?ember:goldLeaf,swing),6,1.4f);
                }
                RankRow(r,rank,print,Fade(print,.86f),false);
            }
            // Drawn last so that the glow falls over the neighbouring rows.
            if(mine>=0){
                Glow(hot,c,burst);
                RankRow(hot,mine,ink,Fade(ink,.86f),true);
            }
            Footnote(area,note);
            if(heat>0&&stage.particles)for(int i=0;i<22;i++){
                float life=Mathf.Repeat(i*.377f+turn*1.7f,1),size=2+i%4;
                var at=new Vector2(area.x+area.width*Mathf.Repeat(i*.618f,1)+6*Mathf.Sin(time*5+i),area.yMax-area.height*1.04f*life);
                Box(new Rect(at.x-size*.5f,at.y-size*.5f,size,size),Fade(i%3==0?sun:ember,heat*Mathf.Sin(life*Mathf.PI)),size*.5f);
            }
            GUI.matrix=matrix;
        }
        // Light alone washes out on ivory paper: use the saturated colour around the bright area.
        static Color Deep(Color c){
            Color.RGBToHSV(c,out float hue,out float sat,out float val);
            return Color.HSVToRGB(hue,Mathf.Min(1,sat*1.35f),val*.86f);
        }
        void Glow(Rect r,Color c,float burst){
            var deep=Deep(c);float pulse=.5f+.5f*Mathf.Sin(time*3.4f);
            for(int k=6;k>0;k--){
                float g=k*(1.25f+burst*2);
                Box(new Rect(r.x-g,r.y-g,r.width+2*g,r.height+2*g),Fade(deep,.10f+.09f*pulse+.10f*burst),6+g);
            }
            Box(r,Color.Lerp(c,Color.white,.08f+.20f*pulse+.4f*burst),6);
            Box(r,Color.Lerp(deep,Color.black,.22f),6,1.6f);
        }
        // The plaque and the corners keep their drawn size. Only the plain paper between them gets longer.
        static float Print(Rect area)=>Mathf.Min(area.height,area.width*1.405f);
        static Rect Plaque(Rect area)=>new Rect(area.x,area.y+Print(area)*.084f,area.width,Print(area)*.08f);
        static float ListTop(Rect area)=>area.y+Print(area)*.207f;
        static float ListRow(Rect area)=>(area.height-Print(area)*.372f)/10;
        void LongCard(Rect area,Texture2D tex,Color tint){
            float h=Print(area);const float head=.22f,foot=.18f;
            if(area.height<=h+1){Pic(area,tex,tint);return;}
            Slice(tex,new Rect(area.x,area.y+h*head-3,area.width,area.height-h*(head+foot)+6),new Rect(0,foot+.01f,1,.98f-head-foot),tint);
            Slice(tex,new Rect(area.x,area.y,area.width,h*head),new Rect(0,1-head,1,head),tint);
            Slice(tex,new Rect(area.x,area.yMax-h*foot,area.width,h*foot),new Rect(0,0,1,foot),tint);
        }
        void Footnote(Rect area,string note){
            if(note=="")return;
            Text(new Rect(area.x+area.width*.1f,area.yMax-Print(area)*.158f,area.width*.8f,Print(area)*.11f),note,13,wine,true);
        }
        void RankRow(Rect r,int rank,Color name,Color hint,bool bold)=>PageRow(r,Titles[rank],rankHints[rank],name,hint,bold);
        void PageRow(Rect r,string left,string right,Color name,Color hint,bool bold){
            if(r.height>=36&&right!=""){
                // A long card has room for the explanation under the name.
                float mid=r.y+r.height*.5f;
                Text(new Rect(r.x+10,mid-22,r.width-20,25),left,18,name,true,TextAnchor.MiddleLeft);
                Text(new Rect(r.x+10,mid+1,r.width-20,18),right,13,hint,bold,TextAnchor.MiddleLeft);
                return;
            }
            Text(new Rect(r.x+8,r.y-1,r.width-16,r.height),left,16,name,bold,TextAnchor.MiddleLeft);
            Text(new Rect(r.x+8,r.y,r.width-16,r.height),right,12,hint,bold,TextAnchor.MiddleRight);
        }
    }
}
