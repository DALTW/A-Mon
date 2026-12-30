using UnityEngine;
using static AMon.Hands;
namespace AMon
{
    public sealed partial class BetaUI
    {
        static readonly string[] verdicts={"일반 승부","천사의 심판","역족보","균형의 추첨","천사 우세","악마 우세"};
        static readonly string[] meaning={
            "가장 강한 다섯 장으로 겨룹니다",
            "숫자 투페어 이상이 없으면 천사 주인이 이깁니다",
            "가장 약한 다섯 장이 이깁니다",
            "뽑힌 무늬 10장에서 한 장씩 골라 겨룹니다",
            "개인 카드 두 장을 높은 순서로 비교합니다",
            "악마가 없는 사람끼리 낮은 카드로 겨룹니다"};
        void Outline(Rect r,string text,int size,Color color){
            for(int i=0;i<8;i++){
                var d=Dir(i*45)*(size*.062f);
                Label(r.x+d.x,r.y+d.y,r.width,r.height,text,size,Fade(ink,color.a),true);
            }
            Text(r,text,size,color,true);
        }
        void Cover(Texture tex,Rect rect,float zoom,float cx=.5f,float cy=.5f){
            if(!tex)return;
            float ratio=(float)tex.width/tex.height/(rect.width/rect.height);
            float width=Mathf.Min(1,1/ratio)/zoom,height=Mathf.Min(1,ratio)/zoom;
            Slice(tex,rect,new Rect(Mathf.Clamp(cx-width/2,0,1-width),Mathf.Clamp(cy-height/2,0,1-height),width,height),Color.white);
        }
        void BannerBorder(Rect panel,Color color){
            var r=new Rect(panel.x,panel.y-8,panel.width,panel.height+16);
            Box(r,ink);Box(new Rect(panel.x,panel.y-4,panel.width,panel.height+8),color);
        }
        void Caption(float x,float y,int avatar,string name,string verb,int bet,bool right){
            var c=stage.Accent(avatar);
            var r=new Rect(x,y,332,75);
            Box(r,new Color(.034f,.02f,.038f,.96f),6);
            Box(r,Fade(c,.8f),6,2);
            Box(new Rect(x+(right?323:0),y,9,75),c);
            Label(x+13,y,83,74,name,24,c,true);
            Box(new Rect(x+99,y+18,2,39),Fade(c,.6f));
            Outline(new Rect(x+109,y+1,205,72),verb+(bet>0?"  "+bet:""),32,ivory);
        }
        void Flares(float t,Color c,float top,float height){
            for(int i=0;i<34;i++){
                float f=Mathf.Repeat(i*.613f+t*1.6f,1);
                float x=i%2==0?f*390:1600-f*390;
                float y=top+22+(height-44)*Mathf.Repeat(i*.357f+.13f*t,1);
                float len=18+i%5*29;
                Stroke(new Vector2(x,y),new Vector2(x+(i%2==0?-len:len),y+3),2+i%3,Fade(c,.48f*(1-f)));
            }
        }
        void ActorShot(int id,Rect rect,float zoom){
            var p=s.players[id];
            Texture2D face=stage.Face(p.avatar);
            if(face)Cover(face,rect,zoom,.5f,p.avatar==1?.63f:.53f);
            else{
                Box(rect,ink);Pic(rect,art.cast[p.avatar],null,ScaleMode.ScaleToFit);
            }
        }
        void DuelPanel(){
            float t=Unit(cutProgress),alpha=Envelope(t);
            if(alpha<.01f)return;
            var save=GUI.matrix;
            var actor=s.players[cutActor];var col=stage.Accent(actor.avatar);
            bool pair=cutRival>=0;
            var left=pair?s.players[cutRival]:null;
            Box(new Rect(0,0,1600,766),Fade(Color.black,.52f*alpha));
            Tilt(Focus,-3.3f);
            float height=430*alpha;
            var panel=new Rect(-52,414-height*.5f,1704,height);
            BannerBorder(panel,col);
            if(pair){
                var a=new Rect(-52,panel.y,872,height);var b=new Rect(820,panel.y,840,height);
                Color second=stage.Accent(left.avatar);
                BannerBorder(a,second);
                ActorShot(cutRival,a,1+.10f*(1-t));
                ActorShot(cutActor,b,1+.10f*t);
                Vector2 top=new Vector2(820,panel.y);
                foreach(var v in new[]{new Vector2(781,414-height*.08f),new Vector2(856,414-height*.12f),new Vector2(761,panel.yMax)}){
                    Stroke(top,v,41,ink);Stroke(top,v,14,sun);Stroke(top,v,5,ivory);top=v;
                }
                if(alpha>.8f){
                    var center=new Vector2(809,416);
                    var flat=GUI.matrix;Tilt(center,45);
                    Box(new Rect(747,354,124,124),ink,6);Box(new Rect(747,354,124,124),gold,6,3);
                    GUI.matrix=flat;
                    Text(new Rect(736,363,146,100),"VS",54,sun,true,TextAnchor.MiddleCenter,true);
                    Caption(81,568,left.avatar,left.Name,rivalAllIn?"올인":"베팅",oldBet,false);
                    Caption(1187,568,actor.avatar,actor.Name,cutVerb,cutBet,true);
                }
            }else{
                ActorShot(cutActor,panel,1+.08f*(1-t));
                if(alpha>.75f)Caption(81,568,actor.avatar,actor.Name,cutVerb,cutBet,false);
            }
            Flares(t,col,panel.y,height);GUI.matrix=save;
        }
        void RevealPanel(){
            if(!s.show&&clock<lossStart)return;
            if(s.show&&clock<faceStart&&clock>=faceStart-.44f){
                float f=Envelope((clock-faceStart+.44f)/.44f);
                float x=stage.tableCenter.x-468;
                Box(new Rect(x,333,936,153),Fade(ink,.83f*f));
                Line(x,333,936,Fade(gold,f));Line(x,485,936,Fade(gold,f));
                Outline(new Rect(x,346,936,77),"쇼다운",51,Fade(sun,f));
                Label(x,426,936,42,"비밀 카드를 공개합니다",22,Fade(ivory,f),true);
            }
            if(clock>=ruleStart&&clock<lossStart)RulePanel(Unit((clock-ruleStart)/stage.ruleSeconds));
            if(inLots)DrawLots();else if(inPick)DrawPicks();
            if(clock>=lossStart&&clock<finishAt)FinalPanel(clock>=winStart);
        }
        void FinalPanel(bool won){
            // Rank from settled chip counts, independently of who won a particular side pot.
            int chips=0;
            if(won)foreach(var p in s.players)chips=Mathf.Max(chips,p.chips);
            int count=0;
            foreach(var p in s.players)if(p.chips==chips)count++;
            if(count==0)return;
            float u=won?Unit((clock-winStart)/stage.victoryTime):Unit((clock-lossStart)/stage.eliminationTime);
            float alpha=Envelope(u);
            if(alpha<.01f)return;
            var accent=won?sun:rose;
            var pictures=won?stage.victories:stage.eliminations;
            float h=492*alpha,w=1680f/count;
            Box(new Rect(0,0,1600,766),Fade(ink,.7f*alpha));
            var saved=GUI.matrix;
            Tilt(Focus,won?-2.7f:2.7f);
            var panel=new Rect(-40,421-h/2,1680,h);
            BannerBorder(panel,accent);
            int index=0;
            foreach(var p in s.players){
                if(p.chips!=chips)continue;
                var frame=new Rect(-40+w*index,panel.y,w,h);
                var tex=p.avatar<pictures.Length?pictures[p.avatar]:null;
                Cover(tex?tex:stage.Face(p.avatar),frame,1+.055f*(won?1-u:u),.5f,count==1?.637f:.54f);
                if(index>0){
                    Box(new Rect(frame.x-6,frame.y,12,h),ink);
                    Box(new Rect(frame.x-2,frame.y,4,h),accent);
                }
                if(alpha>.78f){
                    float mid=count==1?288:frame.center.x;
                    var badge=new Rect(mid-164,541,328,103);
                    Box(badge,Fade(ink,.92f),7);Box(badge,accent,7,2);
                    string title=won?(count>1?"공동 우승":"최종 우승"):"탈락";
                    Label(mid-162,548,324,49,p.Name+"   "+title,30,accent,true);
                    Label(mid-162,597,324,33,chips+" 칩",20,ivory,true);
                }
                index++;
            }
            Flares(u,accent,panel.y,h);
            if(won&&stage.particles){
                for(int i=0;i<18;i++){
                    float x=80+(i*327%1460),f=Mathf.Repeat(i*.337f+u,1);
                    Twinkle(new Vector2(x,panel.y+h*f),6+i%10,Fade(sun,Mathf.Sin(f*Mathf.PI)*alpha));
                }
            }
            GUI.matrix=saved;
        }
        void RulePanel(float t){
            float a=Envelope(t);
            if(a<.015f)return;
            int index=(int)s.rule,theme=s.theme;
            bool light=theme==1;
            var c=light?sun:theme==2?rose:mint;
            float h=440*a;
            var save=GUI.matrix;
            Box(new Rect(0,0,1600,766),Fade(ink,a*.5f));
            Tilt(Focus,-3);
            var r=new Rect(-47,414-h/2,1694,h);
            BannerBorder(r,c);
            // Reuse the table artist's wing / horn crest and the dealer artwork from the handoff.
            Cover(art.felt[theme],r,1.04f);
            Box(r,light?new Color(.99f,.79f,.38f,.62f):theme==2?new Color(.56f,.016f,.08f,.79f):new Color(.035f,.14f,.16f,.91f));
            if(a>.35f){
                for(int i=0;i<24;i++){
                    float deg=15*i+7*t;
                    Vector2 start=new Vector2(1150,414),end=start+Dir(deg)*1300;
                    float maxY=.49f*h;
                    float fraction=Mathf.Min(1,maxY/Mathf.Max(.01f,Mathf.Abs(end.y-start.y)));
                    Stroke(start,Vector2.Lerp(start,end,fraction),h*.036f,Fade(light?Color.white:c,.22f));
                }
            }
            Flares(t,light?Color.white:gold,r.y,h);
            if(a>.32f){
                var tex=theme==0?Dealer():art.dealer[theme];
                if(tex){
                    float scale=theme==0?2.95f:1.39f;
                    float height=440*scale*(1.05f-.085f*t);
                    float w=height*tex.width/tex.height;
                    var area=new Rect(1165-w/2+115*(1-a),r.y,w,h);
                    Slice(tex,area,new Rect(0,1-h/height,1,h/height),Color.white);
                }
                string hint=index==3&&!HasLots?Suits[s.suit]+"  ·  "+meaning[index]:meaning[index];
                if(a>.82f){
                    Color caption=light?ink:ivory;
                    Label(108,265,610,46,"A  -  M O N      /      판 정",22,caption,true);
                    Text(new Rect(59,303,735,130),verdicts[index],75,caption,true);
                    var line=new Rect(84,454,684,66);
                    Box(line,Fade(ink,.9f),9);Text(line,hint,23,ivory,true);
                    if(theme!=0)for(int j=0;j<8;j++)Twinkle(new Vector2(800+j*100,285+195*Mathf.Repeat(.72f*j+t,1)),7+(j%3)*5,ivory);
                }
            }
            GUI.matrix=save;
        }
    }
}
