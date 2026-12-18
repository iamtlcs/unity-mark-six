using System;
using System.Collections.Generic;

// Amounts are simulated HKD. Half-units are integral even for partial entries.
public sealed class DrawBook
{
    public sealed class Ticket {
        public int[] numbers;
        public int copies, stake;
        public long lines;
        public readonly long[] wins=new long[7];
        public decimal paid;
        public decimal Cost => (decimal)lines*stake*copies;
    }
    public readonly List<Ticket> tickets=new List<Ticket>();
    public readonly long[] mine=new long[7], crowd=new long[7];
    public readonly decimal[] dividend=new decimal[7];
    public long publicLines {get; private set;}
    public decimal spent {get; private set;}
    public decimal won {get; private set;}
    public decimal bonus {get; private set;}
    public decimal Fund => (publicLines*10m+spent)*.54m;
    public decimal firstPool {get; private set;}
    public bool locked {get; private set;}
    public bool settled {get; private set;}
    readonly Random rng;
    public DrawBook(int key){
        rng=new Random(key);
        publicLines=rng.Next(2400000,12000001);
        bonus=rng.Next(0,61)*500000m;
    }
    public void Sales(){
        if(!locked)publicLines+=rng.Next(650,5901);
    }
    public void Close(){locked=true;}
    public static long Choose(int n,int k){
        if(k<0 || k>n)return 0;
        long v=1;
        for(int i=1;i<=k;i++)v=v*(n+1-i)/i;
        return v;
    }
    public void Buy(SortedSet<int> picks,int copies,int stake){
        if(locked || copies<1 || picks.Count<6 || picks.Min<1 || picks.Max>49 ||
            !(stake==10 || (stake==5 && picks.Count>6)))return;
        var ticket=new Ticket{numbers=new int[picks.Count],copies=copies,stake=stake,lines=Choose(picks.Count,6)};
        picks.CopyTo(ticket.numbers);
        tickets.Add(ticket);
        spent+=ticket.Cost;
    }
    public void Remove(int index){
        if(locked)return;
        spent-=tickets[index].Cost;
        tickets.RemoveAt(index);
    }
    // Count six-number subsets directly, even for a 49-number ticket.
    static long Wins(int division,int hits,int extra,int misses){
        int main=6-(division+1)/2, special=division%2;
        return Choose(hits,main)*Choose(extra,special)*Choose(misses,6-main-special);
    }
    void SampleCrowd(){
        // Uniform independent lines. Skip losing runs geometrically and
        // sample each winning division by its exact number of combinations.
        long[] cumulative=new long[7];
        int winning=0;
        for(int d=0;d<7;d++)cumulative[d]=winning+=(int)Wins(d,6,1,42);
        double logMiss=Math.Log(1-winning/(double)Choose(49,6));
        long remaining=publicLines;
        while(remaining>0){
            remaining-=1+(long)(Math.Log(1-rng.NextDouble())/logMiss);
            if(remaining<0)break;
            int roll=rng.Next(winning),d=0;
            while(roll>=cumulative[d])d++;
            crowd[d]+=2;
        }
    }
    public void Settle(IReadOnlyList<int> draw){
        if(!locked || settled || draw.Count!=7)return;
        SampleCrowd();
        var units=new long[7];
        var main=new HashSet<int>();
        for(int i=0;i<6;i++)main.Add(draw[i]);
        foreach(var t in tickets){
            int hits=0,extra=0;
            foreach(int n in t.numbers){
                if(main.Contains(n))hits++;
                if(n==draw[6])extra++;
            }
            for(int d=0;d<7;d++)
                mine[d]+=(t.wins[d]=Wins(d,hits,extra,t.numbers.Length-hits-extra)*t.copies*(t.stake/5));
        }
        for(int d=0;d<7;d++)units[d]=mine[d]+crowd[d];
        dividend[3]=9600;dividend[4]=640;dividend[5]=320;dividend[6]=40;
        decimal fixedCost=0;
        for(int d=3;d<7;d++)fixedCost+=dividend[d]*units[d]/2;
        decimal reserve=.55m*(.6m*Fund-fixedCost);
        decimal available=Math.Max(0,.91m*(Fund-fixedCost-reserve));
        firstPool=Math.Max(8000000,available*.45m+bonus);
        decimal[] pools={firstPool,available*.15m,available*.40m};
        for(int d=0;d<3;d++)
            if(units[d]>0)dividend[d]=decimal.Floor(pools[d]*2/units[d]);
        foreach(var t in tickets){
            for(int d=0;d<7;d++)t.paid+=t.wins[d]*dividend[d]/2;
            won+=t.paid;
        }
        settled=true;
    }
}
