using System;
using System.Linq;
using System.Collections.Generic;
using static AMon.Hands;

namespace AMon
{
    [Serializable] public class Stakes
    {
        [UnityEngine.Range(10,200)] public int startingChips=100;
        [UnityEngine.Range(1,10)] public int firstAnte=1, handsPerIncrease=5;
        [UnityEngine.Range(1,5)] public int anteStep=1;
        [UnityEngine.Range(0,100)] public int refund=50, levy=20;
        [UnityEngine.Range(0,20)] public int chancePerChip=15;
    }
    public enum Step { Discard, Reveal, Gift, Preflop, Flop, Turn, River, Result }
    [Serializable] public class Seat
    {
        public int avatar, chips, paid, bet, start, gift, cooldown, target;
        public bool folded, done, acted, bot;
        public int[] cards;
        public string action="", hand="";
        public string Name=>new[]{"카이","바론","미나","잭"}[avatar];
        public bool Live=>!folded && chips>0;
        public Seat View(bool self,Step step,bool show)
        {
            var p=(Seat)MemberwiseClone();
            p.cards=(int[])cards.Clone();
            if(!self){
                p.gift=p.cooldown=0;
                if(step<=Step.Reveal)p.cards=new[]{-1,-1,-1};
                else if(!show||folded)p.cards[1]=-1;
            }
            return p;
        }
    }
    [Serializable] public class State
    {
        public Seat[] players=new Seat[4];
        public int[] board=Array.Empty<int>();
        public Step step;
        public int round,button,ante,actor=-1,price,raise=1,carry,pot,theme,suit,revision;
        // Balance: the card drawn from the angels and devils in play. It decides the suit.
        public int drawn=-1;
        // Balance: every seat still in takes one of ten face-down cards, ace to ten of that suit.
        // The table alone knows what lies where until all have chosen; values stay 0 until then.
        public bool picking;
        public int[] picks={-1,-1,-1,-1},values=new int[4];
        public Rule rule;
        public bool show,over;
        public string result="",detail="",news="";
        public int Owed(Seat p)=>Math.Max(0,price-p.bet);
        public bool Waiting(int i)=>step<=Step.Gift?!players[i].done:actor==i;
        public State View(int id){
            var s=(State)MemberwiseClone();
            s.players=players.Select((p,i)=>p.View(i==id,step,show)).ToArray();
            return s;
        }
    }
    public class Table
    {
        readonly Random rng;
        readonly Stakes rules;
        readonly List<int> deck=new List<int>();
        readonly int[] ten=Enumerable.Range(1,10).ToArray();
        public State s=new State();
        Seat[] P=>s.players;
        public Table(Stakes stakes,int humans,int seed){
            rules=stakes;rng=new Random(seed);
            var roles=Enumerable.Range(0,4).OrderBy(_=>rng.Next()).ToArray();
            for(int i=0;i<4;i++) P[i]=new Seat{avatar=roles[i],chips=stakes.startingChips,bot=i>=humans};
            s.button=rng.Next(4);
            Deal();
        }
        int Draw(bool angel=false){
            int i=angel?deck.FindIndex(c=>Rank(c)==11):0;
            var c=deck[i];deck.RemoveAt(i);return c;
        }
        void Pay(Seat p,int n){
            n=Math.Min(n,p.chips); p.chips-=n;p.bet+=n;p.paid+=n;s.pot+=n;
        }
        void Deal(){
            if(s.round>0)s.button=(s.button+1)%4;
            s.round++;s.ante=rules.firstAnte+(s.round-1)/Math.Max(1,rules.handsPerIncrease)*rules.anteStep;
            s.pot=s.carry;s.carry=0;s.show=false;s.theme=0;s.news=s.detail=s.result="";
            s.board=Array.Empty<int>();s.step=Step.Discard;s.actor=-1;
            s.picking=false;s.drawn=-1;s.picks=new[]{-1,-1,-1,-1};s.values=new int[4];
            deck.Clear();deck.AddRange(Enumerable.Range(0,48));
            for(int i=47;i>0;i--){int j=rng.Next(i+1);(deck[i],deck[j])=(deck[j],deck[i]);}
            foreach(var p in P){
                p.start=p.chips;p.paid=p.bet=0;p.folded=p.done=p.acted=false;p.action=p.hand="";
                p.cards=new[]{-1,-1,-1};
                p.cooldown=p.gift;p.gift=0;
                if(rng.Next(100)<p.cooldown*rules.chancePerChip)p.cards[rng.Next(3)]=Draw(true);
                Pay(p,s.ante);p.bet=0;
            }
            foreach(var p in P)for(int i=0;i<3;i++)if(p.cards[i]<0)p.cards[i]=Draw();
        }
        public bool Input(int id,string cmd,int value=0){
            if(id<0||id>=4)return false;
            var p=P[id];
            if(s.picking){
                if(s.actor!=id||cmd!="pick"||value<0||value>9||s.picks.Contains(value))return false;
                // A new array, because earlier views still hold the old one.
                s.picks=(int[])s.picks.Clone();s.picks[id]=value;
                NextPick(id);
            } else if(s.step==Step.Result){
                if(id!=0||cmd!="next"||s.over)return false;
                Deal();
            } else if(!s.Waiting(id))return false;
            else if(s.step<=Step.Gift){
                if(s.step==Step.Discard&&cmd=="discard"&&value>=0&&value<3)
                    p.cards=p.cards.Where((_,i)=>i!=value).ToArray();
                else if(s.step==Step.Reveal&&cmd=="reveal"&&value>=0&&value<2){
                    if(value==1)Array.Reverse(p.cards);
                } else if(s.step==Step.Gift&&cmd=="gift"&&value>=0&&value<=5&&value<p.chips)
                    p.gift=value;
                else return false;
                p.done=true;
                if(P.All(q=>q.done))NextChoice();
            } else {
                int owe=s.Owed(p);
                if(cmd=="fold") {p.folded=true;p.action="폴드";}
                else {
                    if(cmd=="call")value=Math.Min(owe,p.chips);
                    else if(cmd!="bet"||value<=owe||value>p.chips||p.acted||
                        (value-owe<s.raise&&value!=p.chips))return false;
                    p.action=value==p.chips?"올인":value==0?"체크":value==owe?"콜":s.price==0?"벳":"레이즈";
                    Pay(p,value);
                    if(p.bet>s.price){
                        int diff=p.bet-s.price;
                        if(diff>=s.raise){s.raise=diff;foreach(var q in P)q.acted=false;}
                        s.price=p.bet;
                    }
                    if(value>0)p.action+=" "+value;
                }
                p.acted=true;s.news=p.Name+"   "+p.action;
                Advance(id);
            }
            s.revision++;return true;
        }
        void NextChoice(){
            if(s.step==Step.Discard){
                s.step=Step.Reveal;foreach(var p in P)p.done=false;
                return;
            }
            if(s.step==Step.Reveal){
                s.step=Step.Gift;
                foreach(var p in P){
                    p.done=Rank(p.cards[0])!=11||p.cooldown>0||p.chips<2;
                    var pool=Enumerable.Range(0,4).Where(i=>P[i]!=p).OrderBy(i=>P[i].chips).ThenBy(i=>rng.Next());
                    p.target=pool.First();
                }
                if(P.Any(p=>!p.done))return;
            }
            foreach(var p in P)if(p.gift>0){
                p.chips-=p.gift;P[p.target].chips+=p.gift;
                s.news+=p.Name+" → "+P[p.target].Name+"  "+p.gift+" 기부   ";
            }
            s.step=Step.Preflop;s.raise=1;s.price=0;
            Advance(s.button);
        }
        void Roll(int n){
            while(s.board.Length<n)s.board=s.board.Append(Draw()).ToArray();
        }
        void Advance(int after){
            s.actor=-1;
            while(true){
                if(P.Count(p=>!p.folded)==1){Finish(false);return;}
                int active=P.Count(p=>p.Live);
                for(int j=1;j<=4;j++){
                    int id=(after+j)%4;var p=P[id];
                    if(p.Live&&(p.bet<s.price||(!p.acted&&active>1))){s.actor=id;return;}
                }
                if(s.step==Step.River||active<=1){Roll(5);Finish(true);return;}
                s.step++;Roll((int)s.step-1);
                s.price=0;s.raise=1;after=s.button;
                foreach(var p in P){p.bet=0;p.acted=false;if(p.Live)p.action="";}
            }
        }
        void Finish(bool show){
            s.step=Step.Result;s.show=show;
            var order=P.OrderByDescending(p=>p.paid).ToArray();
            int extra=order[0].paid-order[1].paid;
            order[0].paid-=extra;order[0].chips+=extra;s.pot-=extra;
            var live=P.Where(p=>!p.folded).ToList();
            if(show){
                var special=live.SelectMany(p=>p.cards).Where(c=>!Number(c)).ToArray();
                int na=special.Count(c=>Rank(c)==11);
                s.rule=Mode(na,special.Length-na);
                s.theme=s.rule==Rule.Normal||s.rule==Rule.Balance?0:na>special.Length-na?1:2;
                s.drawn=s.rule==Rule.Balance?special[rng.Next(special.Length)]:-1;
                s.suit=s.drawn<0?-1:s.drawn/12;
                if(s.rule==Rule.Balance){
                    for(int i=9;i>0;i--){int j=rng.Next(i+1);(ten[i],ten[j])=(ten[j],ten[i]);}
                    s.picking=true;NextPick(s.button);
                    return;
                }
            }
            Settle();
        }
        // Choices go round from the left of the button. The pot is settled after the last one.
        void NextPick(int after){
            s.actor=-1;
            for(int j=1;j<=4;j++){
                int id=(after+j)%4;
                if(!P[id].folded&&s.picks[id]<0){s.actor=id;return;}
            }
            s.picking=false;
            s.values=s.picks.Select(i=>i<0?0:ten[i]).ToArray();
            Settle();
        }
        void Settle(){
            bool show=s.show;
            var live=P.Where(p=>!p.folded).ToList();
            var keys=new Dictionary<Seat,long>();
            if(!show)keys[live[0]]=1;
            else foreach(var p in live){
                if(s.rule!=Rule.Balance){keys[p]=Key(s.rule,p.cards,s.board,p.chips,out p.hand);continue;}
                int n=s.values[Array.IndexOf(P,p)];
                keys[p]=n;p.hand=Suits[s.suit]+" "+(n==1?"A":n.ToString());
            }
            int prev=0,old=s.pot-P.Sum(p=>p.paid);
            var notes=new List<string>();var transfers=new List<(Seat from,Seat to,int n)>();
            var wins=new HashSet<Seat>();
            foreach(int cap in P.Select(p=>p.paid).Where(x=>x>0).Distinct().OrderBy(x=>x)){
                var paid=P.Where(p=>p.paid>=cap).ToArray();
                int slice=cap-prev, amount=slice*paid.Length+old;
                prev=cap;
                var able=paid.Where(p=>!p.folded&&keys[p]!=long.MinValue).ToList();
                if(able.Count==0){
                    if(paid.Any(p=>p.chips==0)){
                        foreach(var p in paid)p.chips+=slice;
                        s.carry+=old;notes.Add("무효 · 반환");
                    }else{s.carry+=amount;notes.Add("무효 · 이월");}
                    old=0;continue;
                }
                old=0;
                var best=able.Max(p=>keys[p]);
                var winners=able.Where(p=>keys[p]==best).ToList();
                if(show)foreach(var p in paid.Where(q=>!q.folded&&!winners.Contains(q)&&Rank(q.cards[0])==11)){
                    int n=slice*rules.refund/100;
                    p.chips+=n;amount-=n;
                    if(n>0)notes.Add(p.Name+" 환급 "+n);
                }
                foreach(var p in winners){
                    wins.Add(p);p.chips+=amount/winners.Count;
                    if(winners.Count==1&&Rank(p.cards[0])==0)
                        foreach(var q in paid.Where(q=>q!=p))transfers.Add((q,p,slice*rules.levy/100));
                }
                s.carry+=amount%winners.Count;
            }
            foreach(var t in transfers){
                int n=Math.Min(t.from.chips,t.n);t.from.chips-=n;t.to.chips+=n;
                if(n>0)notes.Add(t.from.Name+" 징수 −"+n);
            }
            s.result=wins.Count==0?"팟 무효":string.Join(" · ",wins.Select(p=>p.Name))+(wins.Count>1?" 팟 분배":" 승리");
            s.detail=string.Join("   ",notes);
            s.over=P.Any(p=>p.chips==0);
            if(s.carry>0)s.detail+=(s.over?"   소멸 ":"   이월 ")+s.carry;
        }
        public void Bot(int id){
            var p=P[id];
            if(s.picking){
                var free=Enumerable.Range(0,10).Where(i=>!s.picks.Contains(i)).ToArray();
                Input(id,"pick",free[rng.Next(free.Length)]);
            }else if(s.step==Step.Discard){
                int strength(int c)=>!Number(c)?16:Rank(c)==1?11:Rank(c);
                Input(id,"discard",Enumerable.Range(0,3).OrderBy(i=>strength(p.cards[i])+
                    (p.cards.Count(c=>Rank(c)==Rank(p.cards[i]))>1?12:0)).First());
            }else if(s.step==Step.Reveal)Input(id,"reveal",!Number(p.cards[0])?0:!Number(p.cards[1])?1:rng.Next(2));
            else if(s.step==Step.Gift)Input(id,"gift",Math.Min(p.chips-1,rng.Next(4)));
            else{
                int owe=s.Owed(p);
                bool good=p.cards.Any(c=>!Number(c)||Rank(c)==1||s.board.Any(x=>Rank(x)==Rank(c)))||Rank(p.cards[0])==Rank(p.cards[1]);
                int bet=owe+Math.Max(s.raise,Math.Min(15,s.ante+rng.Next(2,6)));
                if(!p.acted&&bet<=p.chips&&s.price<20&&rng.Next(100)<(good?25:9))Input(id,"bet",bet);
                else if(owe>0&&rng.Next(100)<(good?4:17)+Math.Min(42,owe*2))Input(id,"fold");
                else Input(id,"call");
            }
        }
    }
}
