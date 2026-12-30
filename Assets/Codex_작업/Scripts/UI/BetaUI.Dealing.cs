using UnityEngine;
using static AMon.Hands;
namespace AMon
{
    public sealed partial class BetaUI
    {
        static readonly Vector2 Focus=new Vector2(800,414);
        static readonly Color sun=new Color32(255,216,120,255),ember=new Color32(255,70,32,255);
        static Vector2 Dir(float degrees){
            float a=degrees*Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(a),Mathf.Sin(a));
        }
        // Centre of the rail in the table paintings. Everything on the felt uses the painting's own
        // coordinates; ToScreen and ToTable convert between those and the 1600 x 900 canvas.
        static readonly Vector2 Rail=new Vector2(798.5f,436.5f);
        Vector2 ToScreen(Vector2 p)=>stage.tableCenter+(p-Rail)*stage.tableZoom;
        Vector2 ToTable(Vector2 p)=>Rail+(p-stage.tableCenter)/stage.tableZoom;
        static Vector2 Oval(float degrees,float r){Vector2 d=Dir(degrees);d.y*=.734f;return Rail+d*r;}
        void Stroke(Vector2 a,Vector2 b,float w,Color c){
            if(w<=.01f||c.a<=0)return;
            var v=b-a;var save=GUI.matrix;
            Tilt(a,Mathf.Atan2(v.y,v.x)*Mathf.Rad2Deg);
            Box(new Rect(a.x,a.y-w*.5f,v.magnitude,w),c);
            GUI.matrix=save;
        }
        void Twinkle(Vector2 p,float size,Color col){
            var old=GUI.matrix;Tilt(p,45);
            Box(new Rect(p.x-size*.24f,p.y-size*.24f,size*.48f,size*.48f),col);
            GUI.matrix=old;
            Box(new Rect(p.x-size,p.y-1,2*size,2),col);
            Box(new Rect(p.x-1,p.y-1.43f*size,2,2.86f*size),col);
        }
        void Slice(Texture tex,Rect area,Rect uv,Color tint){
            if(!tex||area.width<=0||area.height<=0)return;
            var save=GUI.color;GUI.color=tint;
            GUI.DrawTextureWithTexCoords(area,tex,uv,true);
            GUI.color=save;
        }
        // Reveal the two registered table paintings on the same ellipse, in strips.
        void Iris(Rect r,Texture texture,float p,Color tint){
            if(p>=1){Pic(r,texture,tint);return;}
            const int rows=160;
            float radius=p*1.27f;
            for(int j=0;j<rows;j++){
                float dy=2*(j+.5f)/rows-1;
                float sq=radius*radius-dy*dy*.53f;
                if(sq<=0)continue;
                float width=Mathf.Min(1,Mathf.Sqrt(sq)),x=.5f*(1-width);
                Slice(texture,new Rect(r.x+r.width*x,r.y+j*r.height/rows,r.width*width,r.height/rows+1),
                    new Rect(x,1-(j+1f)/rows,width,1f/rows),tint);
            }
        }
        void Corona(float p,bool light){
            float a=Mathf.Sin(Mathf.PI*p),r=p*1016;
            if(a<.001f)return;
            Color c=light?sun:ember;
            for(int i=0;i<52;i++){
                float deg=i*360f/52;
                float jitter=light?0:Mathf.Sin(78*i+5*p)*21;
                Vector2 v=Oval(deg,r+jitter);
                Vector2 u=Oval((i+1)*360f/52,r+(light?0:Mathf.Sin(78*((i+1)%52)+5*p)*21));
                Stroke(v,u,27,Fade(c,.27f*a));
                Stroke(v,u,7,Fade(c,a));
                Stroke(v,u,2,Fade(ivory,a));
                if(i%2!=0)continue;
                if(light){
                    Stroke(Oval(deg,r*.48f),v,3+(i%9),Fade(sun,.45f*a));
                    Twinkle(v,9+i%16,Fade(ivory,a));
                }else{
                    var branch=Oval(deg+5,r*.76f);
                    var end=Oval(deg-3,r*.54f);
                    Stroke(v,branch,8,Fade(ink,.86f*a));Stroke(branch,end,5,Fade(ink,.94f*a));
                    Stroke(v,branch,3,Fade(ember,a));Stroke(branch,end,1.8f,Fade(gold,a));
                    Stroke(branch,Oval(deg+14,r*.67f),2,Fade(ember,a));
                }
            }
        }
        void Flecks(bool light,float intensity){
            for(int i=0;i<38;i++){
                float seed=i*73.35f;
                float t=Mathf.Repeat(seed+time*(.18f+(i%8)*.022f),1);
                float x=35+Mathf.Repeat(i*393.8f,1520)+Mathf.Sin(seed+t*3.2f)*53;
                Vector2 p=new Vector2(x,810-840*t);
                var felt=ToTable(p);
                if(felt.x>504&&felt.x<1096&&felt.y>335&&felt.y<750)continue;
                float weight=intensity*Mathf.Sin(t*Mathf.PI);
                if(light){
                    if(i%4==0){
                        // A pale plume with a gold quill.
                        var prev=GUI.matrix;Tilt(p,Mathf.Sin(seed+t*5)*54+16);
                        Box(new Rect(x-4,p.y-14,9,25),Fade(ivory,weight),5);
                        Box(new Rect(x-3,p.y-14,2,32),Fade(sun,weight),1);GUI.matrix=prev;
                    }else Twinkle(p,3+6*weight,Fade(ivory,weight));
                }else{
                    Stroke(p,p+Dir(117+Mathf.Sin(seed)*26)*(9+i%16),5,Fade(ember,.53f*weight));
                    Stroke(p,p+Dir(117+Mathf.Sin(seed)*26)*(6+i%9),2,Fade(sun,weight));
                }
            }
        }
        float mapProgress=>!settled||!s.show||!canRead?0:stage.wipe?Smooth((clock-mapStart)/look.transition):1;
        Texture CutTable(int theme){
            var cut=theme<stage.cutTables.Length?stage.cutTables[theme]:null;
            return cut?cut:look.Table(theme);
        }
        // The floor pattern is centred under the table; a plain copy fills what it leaves under the action bar.
        void Ground(int theme,float alpha){
            var tint=Fade(theme==1?new Color(.70f,.66f,.62f):new Color(.62f,.57f,.58f),alpha);
            var c=stage.tableCenter;
            float half=Mathf.Max(c.x,1600-c.x);
            if(alpha>=1)Pic(new Rect(0,0,1600,900),art.floor[theme],tint,ScaleMode.ScaleAndCrop);
            Pic(new Rect(c.x-half,c.y-half*.5625f,2*half,1.125f*half),art.floor[theme],tint,ScaleMode.ScaleAndCrop);
        }
        Matrix4x4 canvas;
        void DrawPlayfield(){
            int theme=settled&&s.show&&canRead?s.theme:0;
            float p=theme!=0?mapProgress:0;
            float surge=Mathf.Sin(p*Mathf.PI);
            float river=riverCue>=0?clock-riverCue:99;
            float punch=stage.slam&&river>=0?Mathf.Pow(1-Unit(river/.22f),2):0;
            var full=new Rect(0,0,1600,900);
            Ground(0,1);
            if(theme!=0)Ground(theme,p);
            if(theme!=0)Pic(full,look.Hall(theme),Fade(Color.white,surge),ScaleMode.ScaleAndCrop);
            var old=canvas=GUI.matrix;
            float zoom=1+stage.motion*(punch*.036f-surge*.27f);
            Vector3 focus=Focus;
            Vector3 offset=Vector3.up*(stage.motion*punch*Mathf.Cos(river*94)*10);
            Vector3 mid=stage.tableCenter,origin=Rail;
            var view=Matrix4x4.TRS(mid,Quaternion.identity,new Vector3(stage.tableZoom,stage.tableZoom,1))*Matrix4x4.Translate(-origin);
            GUI.matrix=old*view*Matrix4x4.TRS(focus+offset,Quaternion.identity,new Vector3(zoom,zoom,1))*Matrix4x4.Translate(-focus);
            var area=new Rect(800-800*cfg.tableScale,420-450*cfg.tableScale,1600*cfg.tableScale,900*cfg.tableScale);
            var color=new Color(cfg.feltLight,cfg.feltLight,cfg.feltLight,1);
            if(stage.tableShadow)Pic(area,stage.tableShadow);
            if(p<1)Pic(area,CutTable(0),color);
            if(theme!=0){
                Iris(area,CutTable(theme),p,color);
                if(look.transition>0&&stage.wipe&&p<.74f)Corona(p,theme==1);
                if(surge>.57f){
                    Color rail=Fade(theme==1?sun:ember,Smooth((surge-.57f)*3));
                    for(int i=0;i<80;i++){
                        var x=Oval(i*4.5f,541*cfg.tableScale);var y=Oval((i+1)*4.5f,541*cfg.tableScale);
                        Stroke(x,y,16,Fade(rail,.18f));Stroke(x,y,3,rail);
                    }
                }
                if(stage.particles){
                    var close=GUI.matrix;GUI.matrix=old;
                    Flecks(theme==1,p);GUI.matrix=close;
                }
            }
            if(!opening)Deck();
            Stacks();
            for(int i=1;i<4;i++)SideCards(i);
            Community();Fan();
            if(opening){DrawOpening();Airborne();}
            else if(!inCut)MotionHands();
            GUI.matrix=old;
        }
        void SideCards(int seat){
            var actor=Relative(seat);
            int n=s.step==Step.Discard?3:2;
            float w=look.otherWidth;
            float angle=seat==1?90:seat==3?-90:0;
            Color accent=Tint(seat);
            for(int k=0;k<n;k++){
                float spread=(k-(n-1)*.5f)*(w+9);
                Vector2 dst=Place(seat)+(seat==2?new Vector2(spread,0):new Vector2(0,spread));
                float t=FlightTime(seat,k)>=1?1:0;
                if(t<=0)continue;
                float f=k==1?Flip(seat):Unit((time-publicTime)/stage.flipSeconds);
                float lift=Mathf.Sin(f*Mathf.PI);
                var pos=Vector2.Lerp(new Vector2(603,226),dst,t);
                pos.y-=Mathf.Sin(t*Mathf.PI)*60+27*lift;
                int id=VisibleCard(seat,k);
                float twist=((seat==1?1:-1)*lift*10);
                VCard(pos,w*(1+.19f*lift),id,angle*t+twist,accent,actor.folded?.3f:Lent(id)?.16f:1,Mathf.Max(.035f,Mathf.Abs(2*f-1)));
                if(!actor.folded&&n==2&&s.step>=Step.Gift&&t>=1&&f>=.99f){
                    var r=new Rect(dst.x-36,dst.y+w*(seat==2?.67f:.5f)-14,72,27);
                    Box(r,ink,5);Text(r,k==0?"공개":settled?"공개됨":"비밀",19,k==0?accent:gold,true);
                }
            }
        }
        void Community(){
            float w=cfg.boardWidth;
            for(int i=0;i<5;i++){
                var dst=cfg.boardCenter+new Vector2((i-2)*(w+stage.spacing),0);
                VCard(dst,w,-2,0,gold);
                if(i>=s.board.Length)continue;
                float t=i<app.previousBoard?1:Unit((clock-runoutStart-DealDelay(i-app.previousBoard))/CardTime(i));
                if(t<=0)continue;
                bool last=i==4&&stage.slam;
                float f=Smooth((t-.24f)/.58f);
                var pos=Vector2.Lerp(new Vector2(603,226),dst,Pop(t*1.5f));
                float bend=Mathf.Sin(Unit(t/.81f)*Mathf.PI);
                pos.y-=bend*(last?94:42);
                float rot=-12*(1-t)+bend*(last?24:6);
                VCard(pos,w*(1+bend*(last?.29f:.12f)),f<.5f?-1:s.board[i],rot,gold,1,Mathf.Max(.04f,Mathf.Abs(2*f-1)));
                if(last&&riverCue>=0)Hit(dst,(clock-riverCue)/.30f);
            }
        }
        void Hit(Vector2 center,float t){
            if(t<0||t>=1)return;
            for(int i=0;i<18;i++){
                var d=Dir(i*20+4);
                Stroke(center+d*(66+Pop(t)*48),center+d*(92+Pop(t)*62+i%5*8),4*(1-t),Fade(sun,1-t));
            }
            var save=GUI.matrix;var edge=center+new Vector2(80,-76);
            Tilt(edge,-11);
            Outline(new Rect(edge.x-51,edge.y-30,102,60),"탁!",40,Fade(sun,1-t*t));
            GUI.matrix=save;
        }
        void Fan(){
            int n=self.cards.Length;
            bool pick=s.Waiting(me)&&s.step<=Step.Reveal;
            float w=cfg.handWidth*(pick?stage.fanScale:1),space=w*(pick?.78f:.99f);
            var center=cfg.handCenter-new Vector2(0,pick?5:0);
            Vector2 mouse=Event.current.mousePosition-center;
            int hover=pick&&!modal&&!opening&&Mathf.Abs(mouse.y)<w*.78f?Mathf.RoundToInt(mouse.x/space+(n-1)*.5f):-1;
            if(hover>=0&&hover<n&&Click(new Rect(0,0,1600,900)))selection=hover;
            float release=Smooth((time-discardTime)/.38f);
            if(release<1&&lastDiscard>=0){
                var launch=cfg.handCenter+new Vector2((lastDiscard-1)*cfg.handWidth*.87f,-24);
                var dst=Vector2.Lerp(launch,new Vector2(603,226),release);
                dst.y-=Mathf.Sin(release*Mathf.PI)*88;
                VCard(dst,Mathf.Lerp(cfg.handWidth,72,release),-1,release*197,gold,1-release*.9f);
            }
            for(int j=0;j<n;j++){
                int i=selection>=0&&selection<n?(j==n-1?selection:j>=selection?j+1:j):j;
                float k=i-(n-1)*.5f;
                bool selected=pick&&selection==i;
                float a=FlightTime(0,i)>=1?1:0;
                if(a<=0)continue;
                float f=i==1?Flip(0):1;
                float lift=Mathf.Sin(f*Mathf.PI);
                float offset=selected?-33:hover==i?-15:0;
                Vector2 dest=center+new Vector2(k*space,k*k*9+offset);
                Vector2 pos=Vector2.Lerp(new Vector2(603,226),dest,a);
                pos.y-=Mathf.Sin(a*Mathf.PI)*78+lift*54;
                float rot=k*cfg.fanDegrees*(pick?1.47f:.48f)*a+lift*12;
                bool hidden=a<.52f||(settled&&s.show&&i==1&&f<.5f&&!self.folded);
                VCard(pos,w*(1+lift*.25f),hidden?-1:self.cards[i],rot,selected?Color.white:Tint(0),self.folded?.58f:Lent(self.cards[i])?.16f:1,Mathf.Max(.045f,Mathf.Abs(2*f-1)));
                if(selected||s.step>=Step.Gift){
                    var r=new Rect(pos.x-46,pos.y+w*.67f-17,92,35);
                    Color c=selected||i==0?Tint(0):gold;
                    string caption=selected?(s.step==Step.Discard?"버리기":"공개"):i==0?"공개":settled&&s.show&&f>.5f&&!self.folded?"공개됨":"비밀";
                    Box(r,ink,6);Box(r,c,6,1.4f);Text(r,caption,21,c,true);
                }
                if(stage.slam&&i==1&&settled&&s.show&&!self.folded)
                    Hit(dest,(clock-faceStart-(order[0]+.95f)*stage.flipSeconds)/.32f);
            }
        }
        void MotionHands(){
            if(!look.useHands)return;
            if(Betting){DrawBet();return;}
            if(arm==null&&app.lastPayer>=0&&(s.board.Length==app.previousBoard||settled))HandsFX();
            if(!settled||!s.show||self.folded||!stage.slam||self.avatar>=look.palm.Length)return;
            float t0=(clock-faceStart)/stage.flipSeconds-order[0];
            if(t0<.35f||t0>1.65f)return;
            float drop=Smooth((t0-.35f)/.55f)*(1-Smooth((t0-1)/.65f));
            float size0=418*look.handSize;
            var pose=stage.Arm(self.avatar);
            Pic(new Rect(cfg.handCenter.x+cfg.handWidth*.5f-size0*.47f,Mathf.Lerp(ToTable(new Vector2(0,766)).y+84,cfg.handCenter.y-size0*.323f,drop),size0,size0),
                pose!=null&&pose.open?pose.open:look.palm[self.avatar]);
        }
    }
}
