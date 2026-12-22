using System.Collections.Generic;
using UnityEngine;

public partial class DrawMachine
{
    enum Page { Closed, Buy, Tickets, Pool, Tune }
    Page page;
    DrawBook book;
    readonly SortedSet<int> picks=new SortedSet<int>();
    readonly System.Random deskRandom=new System.Random();
    string copies="1";
    bool partialUnit, editing;
    int ticketPage;
    float nextSale;
    float suctionStrength=32, jetStrength=1, railDrag=1, pickupDelay=3.5f;
    static readonly Color Mint=Hex("66E0BE"), Slate=Hex("242E40"), Ink=Hex("111926");
    static string Cash(decimal n)=>"$"+n.ToString("#,##0.##");
    static string Units(long n)=>(n/2m).ToString("#,##0.#");
    void NewBook(){
        book=new DrawBook(deskRandom.Next());
        picks.Clear();
        copies="1";
        ticketPage=0;
        editing=partialUnit=false;
        page=Page.Closed;
    }
    void ShowPage(Page target){
        page=target;
        editing=false;
        if(Event.current!=null)GUI.FocusControl(null);
    }
    void Desk(float center){
        if(book==null)return;
        if(editing && Event.current.type==EventType.MouseDown){GUI.FocusControl(null);editing=false;}
        float left=center-547;
        GUI.BeginGroup(new Rect(left,16,1094,676));
        Tile(new Rect(0,0,1094,60),Dark,15);
        string[] tabs={book.locked?"Closed":"Tickets","My slips  "+book.tickets.Count,"Prize pool","Debug"};
        for(int i=0;i<4;i++){
            Page tab=(Page)(i+1);
            if(i==0 && book.locked){Text(new Rect(10,10,116,40),"Sales closed",15,Faint);continue;}
            if(Button(new Rect(10+i*124,10,116,40),tabs[i],page==tab))
                ShowPage(page==tab?Page.Closed:tab);
        }
        Text(new Rect(514,5,248,23),book.locked?"PUBLIC LINES  /  CLOSED":"PUBLIC LINES  /  LIVE",12,Mint);
        Text(new Rect(514,26,248,28),book.publicLines.ToString("N0"),18,Light);
        Tile(new Rect(764,12,1,36),Slate,0);
        Text(new Rect(770,5,314,23),"SIMULATED HK$   /   FUND + BONUS",12,Faint);
        Text(new Rect(770,26,314,28),Cash(book.Fund+book.bonus),18,Gold);
        if(page!=Page.Closed){
            GUI.BeginGroup(new Rect(0,70,456,606));
            Tile(new Rect(0,0,456,606),Ink,18);
            string title=page==Page.Buy?"Choose your numbers":page==Page.Tickets?"My tickets":page==Page.Tune?"Machine controls":"Prize breakdown";
            Text(new Rect(12,10,376,38),title,22,Light);
            if(Button(new Rect(398,10,44,36),"×"))ShowPage(Page.Closed);
            switch(page){
                case Page.Buy: if(book.locked)Slips();else BuyPanel();break;
                case Page.Tickets:Slips();break;
                case Page.Pool:PoolPanel();break;
                case Page.Tune:TunePanel();break;
            }
            GUI.EndGroup();
        }
        GUI.EndGroup();
    }
    void Row(float y,string s,Color c,int size=16){
        Text(new Rect(10,y,436,28),s,size,c);
    }
    void BuyPanel(){
        int count=picks.Count;
        Row(46,count<6?"Pick 6 for a single or 7+ for a multiple":count==6?"SINGLE   /   6 selected":"MULTIPLE   /   "+count+" selected",Mint);
        for(int i=0;i<49;i++){
            int n=i+1;
            float x=32+(i%7)*59,y=82+(i/7)*44;
            bool on=picks.Contains(n);
            var rect=new Rect(x,y,38,38);
            Tile(rect,Paint(n),19);
            if(!on)Tile(new Rect(x+3,y+3,32,32),rect.Contains(Event.current.mousePosition)?Hex("435169"):Slate,16);
            Text(rect,n.ToString(),17,Light);
            if(GUI.Button(rect,GUIContent.none,GUIStyle.none)){
                if(on)picks.Remove(n);else picks.Add(n);
                GUI.FocusControl(null);
            }
        }
        if(Button(new Rect(20,398,162,36),"Quick pick")){
            int size=Mathf.Max(6,picks.Count);
            picks.Clear();
            while(picks.Count<size)picks.Add(deskRandom.Next(1,50));
        }
        if(Button(new Rect(190,398,94,36),"Clear"))picks.Clear();
        if(picks.Count<=6)partialUnit=false;
        if(picks.Count>6){
            if(Button(new Rect(292,398,144,36),partialUnit?"$5 half unit":"$10 full unit"))partialUnit=!partialUnit;
        }else Text(new Rect(292,398,144,36),"$10 per line",16,Faint);
        Text(new Rect(20,445,78,36),"Copies",16,Light);
        if(Button(new Rect(101,445,40,36),"−"))copies=Mathf.Max(1,Quantity()-1).ToString();
        GUI.SetNextControlName("copies");
        var input=new GUIStyle(GUI.skin.textField){fontSize=18,alignment=TextAnchor.MiddleCenter};
        copies=GUI.TextField(new Rect(148,445,154,36),copies,10,input);
        editing=GUI.GetNameOfFocusedControl()=="copies";
        if(Button(new Rect(309,445,40,36),"+"))copies=System.Math.Min(int.MaxValue,(long)Quantity()+1).ToString();
        if(Button(new Rect(356,445,80,36),"+10"))copies=System.Math.Min(int.MaxValue,(long)Quantity()+10).ToString();
        int qty=Quantity(),stake=partialUnit?5:10;
        long lines=DrawBook.Choose(picks.Count,6);
        Row(488,qty==0?"Enter 1 to 2,147,483,647 copies":(lines*qty).ToString("N0")+" lines   /   "+Cash((decimal)lines*qty*stake),Gold,18);
        if(lines>0 && qty>0){
            if(Button(new Rect(20,526,416,44),"Buy simulated ticket",true)){
                book.Buy(picks,qty,stake);
                ticketPage=(book.tickets.Count-1)/4;
                picks.Clear();copies="1";
                ShowPage(Page.Tickets);
            }
        }else Row(533,"Select at least 6 and enter a valid quantity",Faint);
        Row(572,"Simulation only   •   No real money",Faint,13);
    }
    int Quantity()=>int.TryParse(copies,out int n)&&n>0?n:0;
    void Slips(){
        Row(48,book.locked?"Sales closed":"Sales open   /   Start draw to lock tickets",Mint);
        int count=book.tickets.Count;
        ticketPage=Mathf.Clamp(ticketPage,0,Mathf.Max(0,(count-1)/4));
        if(count==0)Row(205,"No tickets for this draw",Faint);
        for(int j=0;j<4;j++){
            int k=ticketPage*4+j;
            if(k>=count)break;
            var t=book.tickets[k];
            int y=85+j*96;
            Tile(new Rect(14,y,428,90),Slate,10);
            Text(new Rect(16,y+2,book.locked?424:344,24),"#"+(k+1)+"   "+(t.numbers.Length==6?"Single":"Multiple")+"   "+t.copies+" × "+t.lines.ToString("N0")+" @ $"+t.stake,14,Gold);
            if(!book.locked && Button(new Rect(362,y+3,74,26),"Delete")){
                book.Remove(k);break;
            }
            Text(new Rect(21,y+28,414,36),string.Join("  ",t.numbers),t.numbers.Length>28?11:t.numbers.Length>14?14:17,Light);
            Text(new Rect(18,y+64,420,24),Cash(t.Cost)+(book.settled?"    /    Won "+Cash(t.paid):""),14,Mint);
        }
        if(ticketPage>0 && Button(new Rect(16,471,80,32),"Prev"))ticketPage--;
        if((ticketPage+1)*4<count && Button(new Rect(360,471,80,32),"Next"))ticketPage++;
        Row(473,"Page "+(ticketPage+1)+" of "+Mathf.Max(1,(count+3)/4),Faint,14);
        Row(510,"Spent "+Cash(book.spent)+(book.settled?"   /   Won "+Cash(book.won):""),Gold,16);
        if(Button(new Rect(20,550,416,40),book.locked?"View prize pool":"Add another ticket",true))ShowPage(book.locked?Page.Pool:Page.Buy);
    }
    void PoolPanel(){
        Row(52,"54% fund    "+Cash(book.Fund),Light);
        Row(81,"Random bonus    "+Cash(book.bonus),Gold);
        Row(118,book.settled?"First division pool    "+Cash(book.firstPool):"Top shares after deductions   45% / 15% / 40%",Mint);
        string[] match={"6","5 + EX","5","4 + EX","4","3 + EX","3"};
        string[] header={"Match","Public","Yours","Per $10"};
        for(int i=0;i<=7;i++){
            int d=i-1,y=163+39*i;
            if(i%2==1)Tile(new Rect(12,y,432,37),Slate,7);
            for(int c=0;c<4;c++){
                string value=i==0?header[c]:c==0?match[d]:!book.settled?
                    (c==3 && d>=3?Cash(new int[]{9600,640,320,40}[d-3]):"–"):
                    c==1?Units(book.crowd[d]):c==2?Units(book.mine[d]):
                    book.crowd[d]+book.mine[d]==0 && d<3?"–":Cash(book.dividend[d]);
                Text(new Rect(12+c*95,y,c==3?146:95,37),value,value.Length>11?11:15,i==0?Faint:c==2?Mint:Light);
            }
        }
        Row(478,"Winning units   •   EX = extra ball",Faint,14);
        Row(509,"Spent "+Cash(book.spent)+"   /   Won "+Cash(book.won),Gold);
        Row(542,book.settled?"Net   "+Cash(book.won-book.spent):"Payouts calculated at the end of the draw",Mint);
        Row(573,"Simulated dividends and bonus   •   No cash value",Faint,13);
    }
    float Tune(int i,string label,float value,float min,float max){
        int y=90+66*i;
        Text(new Rect(22,y,280,26),label,16,Light);
        Text(new Rect(308,y,124,26),value.ToString("0.00"),16,Gold);
        return GUI.HorizontalSlider(new Rect(34,y+34,388,22),value,min,max);
    }
    void TunePanel(){
        Row(49,"LIVE   /   "+passage+"   /   Blocked "+blockedTime.ToString("0.00")+" s",Mint);
        airPressure=Tune(0,"Blower pressure",airPressure,.6f,1.6f);
        mixingSeconds=Tune(1,"Initial mixing (s)",mixingSeconds,1,12);
        if(!running && !finished)nextPickup=Begin;
        suctionStrength=Tune(2,"Intake suction",suctionStrength,20,44);
        jetStrength=Tune(3,"Clearing jet",jetStrength,0,2);
        railDrag=Tune(4,"Rail drag",railDrag,.6f,1.4f);
        pickupDelay=Tune(5,"Between pickups (s)",pickupDelay,1.5f,7);
#if UNITY_WEBGL && !UNITY_EDITOR
        musicLevel=Tune(6,"Local music volume",musicLevel,0,1);
#else
        if(theme)musicLevel=Tune(6,"Inkpot volume",musicLevel,0,1);
        else Row(485,"Music/Inkpot.wav unavailable",Faint,14);
#endif
        if(Button(new Rect(22,535,412,42),"Restore defaults")){
            airPressure=jetStrength=railDrag=1;mixingSeconds=4;
            musicLevel=.22f;
            suctionStrength=32;pickupDelay=3.5f;
            if(!running && !finished)nextPickup=Begin;
        }
    }
}
