using UnityEngine;
using static AMon.Hands;

namespace AMon
{
    // The other side of the ranking card: how this particular round is judged.
    public sealed partial class BetaUI
    {
        // Strongest first. Rank numbers follow Hands.Rank: 0 devil, 1 ace, 11 angel.
        static readonly int[] lightOrder={11,1,10,9,8,7,6,5,4,3,2,0},darkOrder={1,2,3,4,5,6,7,8,9,10,11,0},
            balanceOrder={10,9,8,7,6,5,4,3,2,1};
        static readonly string[] lightText={"개인 카드 2장만 비교","공용 카드와 족보는 쓰지 않음","같으면 두 번째 카드로 비교","악마도 참가하지만 가장 낮음"};
        static readonly string[] darkText={"개인 카드 2장만 비교","공용 카드와 족보는 쓰지 않음","같으면 두 번째 카드로 비교","악마를 1장이라도 들면 제외"};
        static readonly string[] balanceText={"개인 카드의 숫자만 비교","공용 카드와 족보는 쓰지 않음","A는 1이라 가장 낮음","아무도 없으면 팟을 나눔"};
        static string CardName(int rank)=>rank==0?"악마":rank==1?"A":rank==11?"천사":rank.ToString();

        void RulePage(Rect area,Color c){
            float burst=1-Smooth((clock-pageStart-stage.rankPage)/.7f);
            Text(Plaque(area),Modes[(int)s.rule],19,sun,true);
            if(s.rule==Rule.Angel)AngelPage(area,c,burst);else CardPage(area,c,burst);
        }
        // Angel round: two pair or better from number cards, then the public and the secret angel.
        void AngelPage(Rect area,Color c,float burst){
            float top=ListTop(area),row=ListRow(area),side=area.width*.066f;
            int mine=-1;
            if(!self.folded){
                int rank=System.Array.IndexOf(Titles,self.hand);
                mine=self.hand=="공개 천사"?8:self.hand=="비밀 천사"?9:rank>=2?Titles.Length-1-rank:-1;
            }
            for(int pass=0;pass<2;pass++)for(int i=0;i<10;i++){
                if((i==mine)!=(pass==1))continue;
                var r=new Rect(area.x+side,top+i*row,area.width-2*side,row);
                string name=i==8?"공개 천사":i==9?"비밀 천사":Titles[9-i];
                string hint=i==8?"투페어 이상 없을 때":i==9?"공개 천사 다음":rankHints[9-i];
                if(pass==1){Glow(r,c,burst);PageRow(r,name,hint,ink,Fade(ink,.86f),true);continue;}
                if(i>=8)Box(r,Fade(sun,.30f),4);
                if(i>0)Box(new Rect(r.x+4,r.y-.5f,r.width-8,1),Fade(goldLeaf,i==8?.95f:.34f));
                PageRow(r,name,hint,i>=8?wine:print,Fade(i>=8?wine:print,.86f),i>=8);
            }
            Footnote(area,self.folded?"폴드":mine<0?"내 패는 "+self.hand+"\n원페어 이하는 승리 불가":"원페어 이하는 천사가 이김\n천사 동점은 칩 적은 쪽 승리");
        }
        // Light, Dark and Balance compare private cards only. Show their order as small cards.
        void CardPage(Rect area,Color c,float burst){
            bool dark=s.rule==Rule.Dark,balance=s.rule==Rule.Balance;
            var order=balance?balanceOrder:dark?darkOrder:lightOrder;
            float side=area.width*.066f,x=area.x+side,w=area.width-2*side,y=area.y+Print(area)*.205f;
            bool tall=area.height>Print(area)+100;
            string first=balance?"뽑힌 무늬   "+Suits[Mathf.Max(0,s.suit)]:dark?"악마가 없는 사람끼리":"개인 카드 2장 중";
            string second=balance?"가장 높은 숫자가 승리":dark?"가장 낮은 카드가 승리":"가장 높은 카드가 승리";
            Text(new Rect(x,y,w,22),first,15,print,true);
            Text(new Rect(x,y+21,w,24),second,17,wine,true);
            int columns=balance?5:tall?4:6;float gap=tall?6:4,tw=(w-gap*(columns-1))/columns,th=tall?balance?74:66:27;
            // The first of my cards decides the round, the second one only breaks ties.
            int main=-1,spare=-1;
            if(!self.folded&&self.cards.Length==2){
                int a=System.Array.IndexOf(order,Rank(self.cards[0])),b=System.Array.IndexOf(order,Rank(self.cards[1]));
                if(balance){
                    if(!Number(self.cards[0])||self.cards[0]/12!=s.suit)a=-1;
                    if(!Number(self.cards[1])||self.cards[1]/12!=s.suit)b=-1;
                    main=a<0?b:b<0?a:Mathf.Min(a,b);
                }else if(!dark||Rank(self.cards[0])!=0&&Rank(self.cards[1])!=0){main=Mathf.Min(a,b);spare=Mathf.Max(a,b);}
            }
            for(int pass=0;pass<2;pass++)for(int i=0;i<order.Length;i++){
                if((i==main)!=(pass==1))continue;
                var r=new Rect(x+i%columns*(tw+gap),y+52+i/columns*(th+gap),tw,th);
                int rank=order[i];bool barred=dark&&rank==0;
                if(pass==1)Glow(r,c,burst);
                else{
                    Box(r,i==spare?Color.Lerp(c,Color.white,.55f):new Color32(255,252,243,255),5);
                    Box(r,i==spare?Deep(c):Fade(goldLeaf,barred?.35f:.8f),5,i==spare?2:1.2f);
                }
                Text(r,CardName(rank),rank==0||rank==11?tall?17:13:tall?24:17,pass==1||i==spare?ink:barred?Fade(wine,.5f):rank==0?wine:print,true);
                if(barred)Box(new Rect(r.x+5,r.center.y-.8f,r.width-10,1.6f),Fade(wine,.8f));
            }
            float line=y+52+(order.Length+columns-1)/columns*(th+gap);
            Text(new Rect(x,line-2,w,16),"왼쪽 위부터 강한 순서",11,Fade(print,.8f));
            var text=balance?balanceText:dark?darkText:lightText;
            for(int i=0;i<text.Length;i++){
                float ly=line+(tall?26+i*25:17+i*18);
                Box(new Rect(x+7,ly+7,4,4),goldLeaf,2);
                Text(new Rect(x+18,ly,w-20,18),text[i],tall?14:13,print,false,TextAnchor.MiddleLeft);
            }
            var mine=new Rect(x,area.yMax-Print(area)*(tall?.215f:.19f),w,tall?30:24);
            string result=self.folded?"폴드":balance?self.hand:main<0?"악마 제외":CardName(order[main])+(spare!=main?"  ·  "+CardName(order[spare]):"  2장");
            if(main>=0)Glow(mine,c,burst);
            else Box(mine,Fade(print,.45f),6,1.2f);
            PageRow(mine,"내 카드","",main>=0?ink:print,ink,true);
            Text(new Rect(mine.x+8,mine.y,mine.width-16,mine.height),result,15,main>=0?ink:print,true,TextAnchor.MiddleRight);
        }
    }
}
