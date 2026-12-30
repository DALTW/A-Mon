using UnityEngine;
using static AMon.Hands;

namespace AMon
{
    // How to play: page 1 sums up the whole game, page 2 shows the order of the cards.
    public sealed partial class BetaUI
    {
        int helpPage;
        static readonly string[] helpTabs={"전체 규칙","카드 순서"};
        static readonly string[,] helpSteps={
            {"카드 받기","앤티를 내고\n카드 3장을 받습니다"},
            {"1장 버리기","버린 카드는 끝까지\n공개하지 않습니다"},
            {"1장 공개","남은 2장 중 1장을\n모두에게 보여 줍니다"},
            {"베팅 4번","프리플랍, 플랍, 턴,\n리버마다 베팅합니다"},
            {"쇼다운","비밀 카드를 열고\n승자를 정합니다"}};
        // In the order of the Rule enum: when it happens, then who wins.
        static readonly string[,] helpModes={
            {"천사와 악마가 모두 없음","가장 강한 5장이 승리"},
            {"천사만 있음","숫자 카드만 든 사람의 투페어 이상이 승리\n없으면 천사를 가진 사람이 승리"},
            {"악마만 있음","가장 약한 5장이 승리\n숫자만 든 사람의 7 이하 하이카드가 최우선"},
            {"천사와 악마의 수가 같음","뽑힌 무늬의 A~10 중 한 장씩 골라\n가장 높은 사람이 승리"},
            {"천사가 더 많음","개인 카드 2장 중\n가장 높은 카드가 승리"},
            {"악마가 더 많음","악마가 없는 사람끼리\n가장 낮은 카드가 승리"}};
        static readonly string[,] helpOrders={
            {"일반  ·  천사","높은 카드가 유리","A는 10보다 높습니다\nA-2-3-4-5에서만 1"},
            {"천사 우세","높은 카드가 승리","A는 천사 다음으로\n높습니다"},
            {"역족보  ·  균형\n악마 우세","낮은 카드가 승리","균형은 높은 카드 승리\nA는 1로 셉니다"}};

        void Help(){
            Box(new Rect(0,0,1600,900),Fade(Color.black,.82f));
            Box(new Rect(170,36,1260,828),new Color32(20,14,25,252),16);
            Box(new Rect(170,36,1260,828),Fade(gold,.61f),16,1.5f);
            Text(new Rect(206,56,400,50),"게임 방법",30,gold,true,TextAnchor.MiddleLeft);
            for(int i=0;i<2;i++)
                if(Button(1014+i*196,60,184,44,(i+1)+"   "+helpTabs[i],helpPage==i,true,true,null,18))helpPage=i;
            Line(206,118,1188,Fade(gold,.35f));
            if(helpPage==0)HelpRules();else HelpOrder();
            if(helpPage==1&&Button(206,794,200,50,"←   전체 규칙",false,true,true,null,19))helpPage=0;
            if(Button(700,794,200,50,"닫기",true,true,true,null,20)){info=false;helpPage=0;}
            if(helpPage==0&&Button(1194,794,200,50,"카드 순서   →",false,true,true,null,19))helpPage=1;
        }
        void HelpTitle(float y,string text,string note){
            Box(new Rect(206,y+6,4,20),gold,2);
            Text(new Rect(222,y,300,32),text,21,gold,true,TextAnchor.MiddleLeft);
            Text(new Rect(400,y,994,32),note,17,fog,false,TextAnchor.MiddleRight);
        }
        void HelpRules(){
            var r=app.live;
            Text(new Rect(206,128,1188,34),"칩 "+r.startingChips+"개로 시작합니다. 한 명이라도 칩이 0개가 되면 게임이 끝나고, 칩이 많은 순서로 순위를 정합니다.",20,ivory,true);
            HelpTitle(172,"한 판의 흐름","앤티는 "+r.firstAnte+"칩부터 "+r.handsPerIncrease+"판마다 "+r.anteStep+"칩씩 오릅니다");
            for(int i=0;i<5;i++){
                var b=new Rect(206+i*241,212,224,118);
                Box(b,new Color32(39,28,43,255),10);Box(b,Fade(gold,.36f),10,1.2f);
                Box(new Rect(b.x+14,b.y+13,28,28),gold,14);
                Text(new Rect(b.x+14,b.y+12,28,28),(i+1).ToString(),17,ink,true);
                Text(new Rect(b.x+53,b.y+10,164,34),helpSteps[i,0],20,ivory,true,TextAnchor.MiddleLeft);
                Text(new Rect(b.x+14,b.y+50,204,58),helpSteps[i,1],17,fog,false,TextAnchor.MiddleLeft);
                if(i<4)Text(new Rect(b.xMax,b.y,17,b.height),"›",24,gold,true);
            }
            HelpTitle(342,"공개한 카드의 효과","비밀 카드로 둔 천사와 악마에는 효과가 없습니다");
            HelpEffect(206,11,"천사를 공개하면",gold,"쇼다운에서 지면 베팅한 칩의 "+r.refund+"%를 돌려받습니다.",
                "꼴찌에게 1~5칩을 기부하면 다음 판에 천사를\n받을 확률이 1칩마다 "+r.chancePerChip+"% 오릅니다.");
            HelpEffect(809,12,"악마를 공개하면",rose,"이기면 상대가 베팅한 칩의 "+r.levy+"%를 더 걷습니다.",
                "폴드한 상대에게서도 걷습니다.\n가진 칩이 모자라면 남은 만큼만 냅니다.");
            HelpTitle(522,"쇼다운에서 이기는 법","남은 사람들의 개인 카드에 있는 천사와 악마의 수로 정합니다. 공용 카드는 세지 않습니다");
            for(int i=0;i<6;i++){
                var b=new Rect(206+i%3*402,562+i/3*110,384,100);
                var c=i==1||i==4?gold:i==2||i==5?rose:ivory;
                Box(b,new Color32(39,28,43,255),10);Box(b,Fade(c,.42f),10,1.2f);
                Box(new Rect(b.x,b.y+14,4,b.height-28),c,2);
                Text(new Rect(b.x+18,b.y+7,130,30),Modes[i],20,c,true,TextAnchor.MiddleLeft);
                Text(new Rect(b.x+130,b.y+7,240,30),helpModes[i,0],16,fog,false,TextAnchor.MiddleRight);
                Text(new Rect(b.x+18,b.y+38,354,56),helpModes[i,1],18,ivory,false,TextAnchor.MiddleLeft);
            }
        }
        void HelpEffect(float x,int card,string name,Color c,string main,string more){
            var b=new Rect(x,382,585,130);
            Box(b,new Color32(39,28,43,255),10);Box(b,Fade(c,.42f),10,1.2f);
            Card(x+58,b.center.y,78,card);
            Text(new Rect(x+116,b.y+7,455,30),name,20,c,true,TextAnchor.MiddleLeft);
            Text(new Rect(x+116,b.y+37,460,28),main,18,ivory,true,TextAnchor.MiddleLeft);
            Text(new Rect(x+116,b.y+67,460,54),more,17,fog,false,TextAnchor.MiddleLeft);
        }
        // One column for each value, so the ace is seen moving from one end to the other.
        void HelpOrder(){
            const float left=426,pitch=74.5f,top=206,row=136;
            HelpTitle(128,"카드 한 장의 순서","무늬 사이에는 높낮이가 없습니다");
            Text(new Rect(left-34,164,150,28),"낮은 카드",18,rose,true,TextAnchor.MiddleLeft);
            Text(new Rect(left+12*pitch-116,164,150,28),"높은 카드",18,gold,true,TextAnchor.MiddleRight);
            Line(left+60,178,12*pitch-120,Fade(gold,.5f));
            Text(new Rect(left+12*pitch-72,163,24,28),"›",24,gold,true);
            for(int i=0;i<3;i++){
                var b=new Rect(206,top+i*row,1188,126);
                Box(b,new Color32(39,28,43,255),10);Box(b,Fade(gold,.3f),10,1.2f);
                bool two=helpOrders[i,0].Contains("\n");
                Text(new Rect(b.x+16,b.y+(two?3:8),170,two?46:30),helpOrders[i,0],two?17:20,ivory,true,TextAnchor.MiddleLeft);
                Text(new Rect(b.x+16,b.y+(two?50:40),170,24),helpOrders[i,1],15,mint,true,TextAnchor.MiddleLeft);
                Text(new Rect(b.x+16,b.y+(two?76:72),170,44),helpOrders[i,2],15,fog,false,TextAnchor.MiddleLeft);
                int suit=i==2?3:i;
                for(int k=0;k<13;k++){
                    // Columns: devil, low ace, 2 to 10, high ace, angel.
                    bool ace=k==1||k==11,low=k==1;
                    float x=left+k*pitch,y=b.y+53;
                    bool absent=low&&i==1||k==11&&i==2;
                    if(absent)continue;
                    int id=suit*12+(k==0?0:ace?1:k==12?11:k);
                    bool faint=low&&i==0;
                    Card(x,y,62,id,0,ace&&!faint,faint?.38f:1);
                    Text(new Rect(x-37,b.y+100,74,22),k==0?"악마":k==12?"천사":ace?"A":k.ToString(),16,
                        faint?Fade(mint,.6f):ace?mint:k==0?rose:k==12?gold:fog,true);
                }
            }
            HelpTitle(622,"족보의 순서","플러시가 풀하우스보다 높습니다. 역족보에서는 이 순서가 뒤집힙니다");
            for(int i=0;i<10;i++){
                int rank=9-i;var b=new Rect(206+i*119.4f,662,113.4f,104);
                Box(b,new Color32(39,28,43,255),9);Box(b,Fade(gold,.62f-.045f*i),9,1.2f);
                Text(new Rect(b.x,b.y+4,b.width,24),(i+1).ToString(),17,gold,true);
                Text(new Rect(b.x+2,b.y+30,b.width-4,44),rank==8?"스트레이트\n플러시":Titles[rank],16,ivory,true);
                Text(new Rect(b.x+2,b.y+76,b.width-4,24),rankHints[rank],14,fog);
            }
        }
    }
}
