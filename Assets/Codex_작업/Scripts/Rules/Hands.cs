using System;
using System.Collections.Generic;
using System.Linq;

namespace AMon
{
    public enum Rule { Normal, Angel, Reverse, Balance, Light, Dark }
    public static class Hands
    {
        public static readonly string[] Modes={"일반","천사","역족보","균형","천사 우세","악마 우세"};
        public static readonly string[] Titles={"하이카드","원페어","투페어","트리플","스트레이트","풀하우스","플러시","포카드","스트레이트 플러시","로열 플러시"};
        public static readonly string[] Suits={"스페이드","하트","다이아","클로버"};
        public static int Rank(int c)=>c%12;
        public static bool Number(int c)=>Rank(c)>0 && Rank(c)<11;
        static int Value(int c,bool low)=>Rank(c)==11?12:Rank(c)==1&&!low?11:Rank(c);
        // Category + five base-16 digits, in tie-breaking order.
        public static int Five(int[] cards,bool low)
        {
            var v=cards.Select(c=>Value(c,low)).OrderByDescending(x=>x).ToArray();
            var groups=v.GroupBy(x=>x).OrderByDescending(g=>g.Count()).ToArray();
            int size=groups[0].Count(), top=0;
            bool flush=cards.All(c=>c/12==cards[0]/12);
            if(groups.Length==5 && cards.All(Number))
            {
                var n=cards.Select(Rank).OrderBy(x=>x).ToArray();
                if(n[4]-n[0]==4) top=n[4];
                if(n[0]==1 && n[1]==7) top=11;
            }
            int category=top>0&&flush?(top==11?9:8):size==4?7:flush?6:
                size==3&&groups.Length==2?5:top>0?4:size==3?3:size==2?(groups.Length==3?2:1):0;
            int score=category<<20;
            if(top>0)return score+(top<<16);
            int shift=16;
            foreach(var g in groups){score+=g.Key<<shift;shift-=4;}
            return score;
        }
        public static int Best(int[] seven,bool low)
        {
            int best=low?int.MaxValue:-1;
            var five=new int[5];
            for(int i=0;i<6;i++) for(int j=i+1;j<7;j++)
            {
                int k=0;
                for(int t=0;t<7;t++) if(t!=i&&t!=j)five[k++]=seven[t];
                var score=Five(five,low);
                best=low?Math.Min(best,score):Math.Max(best,score);
            }
            return best;
        }
        // Best category in any number of visible cards. Straights and flushes need five.
        public static int Category(int[] cards)
        {
            if(cards.Length<5){
                var n=cards.GroupBy(Rank).Select(g=>g.Count()).OrderByDescending(x=>x).ToArray();
                return n.Length==0?0:n[0]==4?7:n[0]==3?3:n[0]==2?(n.Length>1&&n[1]==2?2:1):0;
            }
            int best=0;
            for(int mask=0;mask<1<<cards.Length;mask++){
                var five=cards.Where((_,i)=>(mask>>i&1)==1).ToArray();
                if(five.Length==5)best=Math.Max(best,Five(five,false)>>20);
            }
            return best;
        }
        public static Rule Mode(int angels,int devils)
        {
            if(angels==0)return devils==0?Rule.Normal:Rule.Reverse;
            if(devils==0)return Rule.Angel;
            return angels==devils?Rule.Balance:angels>devils?Rule.Light:Rule.Dark;
        }
        // Larger keys always win. Only Dark can exclude a seat entirely.
        public static long Key(Rule mode,int suit,int[] cards,int[] board,int stack,out string label)
        {
            bool angel=cards.Any(c=>Rank(c)==11),devil=cards.Any(c=>Rank(c)==0);
            if(mode==Rule.Balance){
                var n=cards.Where(c=>Number(c)&&c/12==suit).Select(Rank).DefaultIfEmpty(0).Max();
                label=n==0?"해당 없음":Suits[suit]+" "+(n==1?"A":n.ToString());
                return n;
            }
            if(mode==Rule.Light||mode==Rule.Dark){
                bool low=mode==Rule.Dark;
                int a=Value(cards[0],low),b=Value(cards[1],low);
                label=low&&devil?"악마 제외":low?"낮은 카드":"높은 카드";
                if(low&&devil)return long.MinValue;
                return low?-(Math.Min(a,b)*16+Math.Max(a,b)):Math.Max(a,b)*16+Math.Min(a,b);
            }
            if(mode==Rule.Angel&&angel){
                label=Rank(cards[0])==11?"공개 천사":"비밀 천사";
                return (Rank(cards[0])==11?2000:1000)-stack;
            }
            bool rev=mode==Rule.Reverse;
            int score=Best(cards.Concat(board).ToArray(),rev);
            label=Titles[score>>20];
            if(mode==Rule.Angel && (score>>20)<2)return 0;
            if(!rev)return score;
            bool bonus=!devil && score<(8<<16);
            if(bonus)label="7 이하 하이카드";
            return (bonus?20000000:0)-score;
        }
    }
}
