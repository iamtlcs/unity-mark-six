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
        string[] tabs={T("Tickets","投注"),T("My slips  ","我的彩票  ")+book.tickets.Count,T("Prize pool","獎金分配"),T("Debug","機器設定")};
        for(int i=0;i<4;i++){
            Page tab=(Page)(i+1);
            if(i==0 && book.locked){Text(new Rect(10,10,116,40),T("Sales closed","截止售票"),15,Faint);continue;}
            if(Button(new Rect(10+i*124,10,116,40),tabs[i],page==tab))
                ShowPage(page==tab?Page.Closed:tab);
        }
        Text(new Rect(510,5,202,23),book.locked?T("PUBLIC LINES  /  CLOSED","其他投注注數  /  已截止"):T("PUBLIC LINES  /  LIVE","其他投注注數  /  售票中"),12,Mint);
        Text(new Rect(510,26,202,28),book.publicLines.ToString("N0"),18,Light);
        Tile(new Rect(714,12,1,36),Slate,0);
        Text(new Rect(716,5,278,23),T("SIMULATED HK$   /   FUND + BONUS","獎金基金及金多寶（模擬港元）"),12,Faint);
        Text(new Rect(716,26,278,28),Cash(book.Fund+book.bonus),18,Gold);
        if(Button(new Rect(994,10,90,40),T("繁中","English")))SwitchLanguage();
        if(page!=Page.Closed){
            GUI.BeginGroup(new Rect(0,70,456,606));
            Tile(new Rect(0,0,456,606),Ink,18);
            string title=page==Page.Buy?T("Choose your numbers","選擇號碼"):page==Page.Tickets?T("My tickets","我的彩票"):page==Page.Tune?T("Machine controls","攪珠機設定"):T("Prize breakdown","獎金分配");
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
        Row(46,count<6?T("Pick 6 for a single or 7+ for a multiple","單式選 6 個號碼，複式選 7 個或以上"):count==6?T("SINGLE   /   6 selected","單式   /   已選 6 個號碼"):T("MULTIPLE   /   ","複式   /   已選 ")+count+T(" selected"," 個號碼"),Mint);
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
        if(Button(new Rect(20,398,162,36),T("Quick pick","電腦票"))){
            int size=Mathf.Max(6,picks.Count);
            picks.Clear();
            while(picks.Count<size)picks.Add(deskRandom.Next(1,50));
        }
        if(Button(new Rect(190,398,94,36),T("Clear","清除")))picks.Clear();
        if(picks.Count<=6)partialUnit=false;
        if(picks.Count>6){
            if(Button(new Rect(292,398,144,36),partialUnit?T("$5 half unit","$5 部份注項單位"):T("$10 full unit","$10 注項單位")))partialUnit=!partialUnit;
        }else Text(new Rect(292,398,144,36),T("$10 per line","每注 $10"),16,Faint);
        Text(new Rect(20,445,78,36),T("Copies","倍數"),16,Light);
        if(Button(new Rect(101,445,40,36),"−"))copies=Mathf.Max(1,Quantity()-1).ToString();
        GUI.SetNextControlName("copies");
        var input=new GUIStyle(GUI.skin.textField){fontSize=18,alignment=TextAnchor.MiddleCenter};
        copies=GUI.TextField(new Rect(148,445,154,36),copies,10,input);
        editing=GUI.GetNameOfFocusedControl()=="copies";
        if(Button(new Rect(309,445,40,36),"+"))copies=System.Math.Min(int.MaxValue,(long)Quantity()+1).ToString();
        if(Button(new Rect(356,445,80,36),"+10"))copies=System.Math.Min(int.MaxValue,(long)Quantity()+10).ToString();
        int qty=Quantity(),stake=partialUnit?5:10;
        long lines=DrawBook.Choose(picks.Count,6);
        Row(488,qty==0?T("Enter 1 to 2,147,483,647 copies","請輸入 1 至 2,147,483,647 倍"):(lines*qty).ToString("N0")+T(" lines   /   "," 注   /   ")+Cash((decimal)lines*qty*stake),Gold,18);
        if(lines>0 && qty>0){
            if(Button(new Rect(20,526,416,44),T("Buy simulated ticket","確認模擬投注"),true)){
                book.Buy(picks,qty,stake);
                ticketPage=(book.tickets.Count-1)/4;
                picks.Clear();copies="1";
                ShowPage(Page.Tickets);
            }
        }else Row(533,T("Select at least 6 and enter a valid quantity","請選最少 6 個號碼及輸入有效倍數"),Faint);
        Row(572,T("Simulation only   •   No real money","只供模擬，並非真實投注"),Faint,13);
    }
    int Quantity()=>int.TryParse(copies,out int n)&&n>0?n:0;
    void Slips(){
        Row(48,book.locked?T("Sales closed","截止售票"):T("Sales open   /   Start draw to lock tickets","現正售票，開始攪珠時截止售票"),Mint);
        int count=book.tickets.Count;
        ticketPage=Mathf.Clamp(ticketPage,0,Mathf.Max(0,(count-1)/4));
        if(count==0)Row(205,T("No tickets for this draw","本期尚未投注"),Faint);
        for(int j=0;j<4;j++){
            int k=ticketPage*4+j;
            if(k>=count)break;
            var t=book.tickets[k];
            int y=85+j*96;
            Tile(new Rect(14,y,428,90),Slate,10);
            Text(new Rect(16,y+2,book.locked?424:344,24),"#"+(k+1)+"   "+(t.numbers.Length==6?T("Single","單式"):T("Multiple","複式"))+"   "+t.copies+" × "+t.lines.ToString("N0")+" @ $"+t.stake,14,Gold);
            if(!book.locked && Button(new Rect(362,y+3,74,26),T("Delete","刪除"))){
                book.Remove(k);break;
            }
            Text(new Rect(21,y+28,414,36),string.Join("  ",t.numbers),t.numbers.Length>28?11:t.numbers.Length>14?14:17,Light);
            Text(new Rect(18,y+64,420,24),Cash(t.Cost)+(book.settled?T("    /    Won ","    /    派彩 ")+Cash(t.paid):""),14,Mint);
        }
        if(ticketPage>0 && Button(new Rect(16,471,80,32),T("Prev","上一頁")))ticketPage--;
        if((ticketPage+1)*4<count && Button(new Rect(360,471,80,32),T("Next","下一頁")))ticketPage++;
        Row(473,T("Page ","第 ")+(ticketPage+1)+T(" of "," / ")+Mathf.Max(1,(count+3)/4)+T(""," 頁"),Faint,14);
        Row(510,T("Spent ","投注額 ")+Cash(book.spent)+(book.settled?T("   /   Won ","   /   派彩 ")+Cash(book.won):""),Gold,16);
        if(Button(new Rect(20,550,416,40),book.locked?T("View prize pool","查看獎金分配"):T("Add another ticket","繼續投注"),true))ShowPage(book.locked?Page.Pool:Page.Buy);
    }
    void PoolPanel(){
        Row(52,T("54% fund    ","獎金基金（54%）    ")+Cash(book.Fund),Light);
        Row(81,T("Random bonus    ","模擬金多寶    ")+Cash(book.bonus),Gold);
        Row(118,book.settled?T("First division pool    ","頭獎獎金基金    ")+Cash(book.firstPool):T("Top shares after deductions   45% / 15% / 40%","扣除後頭三獎分配   45% / 15% / 40%"),Mint);
        string[] match=zh?new[]{"頭獎 6","二獎 5+特","三獎 5","四獎 4+特","五獎 4","六獎 3+特","七獎 3"}:new[]{"6","5 + EX","5","4 + EX","4","3 + EX","3"};
        string[] header=zh?new[]{"獎別 / 選中","其他注數","我的注數","每注派彩"}:new[]{"Match","Public","Yours","Per $10"};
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
        Row(478,T("Winning units   •   EX = extra ball","中獎注數   •   特 = 特別號碼"),Faint,14);
        Row(509,T("Spent ","投注額 ")+Cash(book.spent)+T("   /   Won ","   /   派彩 ")+Cash(book.won),Gold);
        Row(542,book.settled?T("Net   ","淨收益   ")+Cash(book.won-book.spent):T("Payouts calculated at the end of the draw","攪珠完畢後計算派彩"),Mint);
        Row(573,T("Simulated dividends and bonus   •   No cash value","模擬派彩及金多寶，並無現金價值"),Faint,13);
    }
    float Tune(int i,string label,float value,float min,float max){
        int y=90+66*i;
        Text(new Rect(22,y,280,26),label,16,Light);
        Text(new Rect(308,y,124,26),value.ToString("0.00"),16,Gold);
        return GUI.HorizontalSlider(new Rect(34,y+34,388,22),value,min,max);
    }
    void TunePanel(){
        Row(49,zh?$"運作狀態   /   {stages[(int)passage]}   /   堵塞 {blockedTime:0.00} 秒":"LIVE   /   "+passage+"   /   Blocked "+blockedTime.ToString("0.00")+" s",Mint);
        airPressure=Tune(0,T("Blower pressure","鼓風機氣壓"),airPressure,.6f,1.6f);
        mixingSeconds=Tune(1,T("Initial mixing (s)","首次攪珠時間（秒）"),mixingSeconds,1,12);
        if(!running && !finished)nextPickup=Begin;
        suctionStrength=Tune(2,T("Intake suction","吸入口吸力"),suctionStrength,20,44);
        jetStrength=Tune(3,T("Clearing jet","疏通氣流強度"),jetStrength,0,2);
        railDrag=Tune(4,T("Rail drag","軌道阻力"),railDrag,.6f,1.4f);
        pickupDelay=Tune(5,T("Between pickups (s)","每次取珠間隔（秒）"),pickupDelay,1.5f,7);
#if UNITY_WEBGL && !UNITY_EDITOR
        musicLevel=Tune(6,T("Local music volume","背景音樂音量"),musicLevel,0,1);
#else
        if(theme)musicLevel=Tune(6,T("Inkpot volume","Inkpot 音量"),musicLevel,0,1);
        else Row(485,T("Music/Inkpot.wav unavailable","未找到 Music/Inkpot.wav"),Faint,14);
#endif
        if(Button(new Rect(22,535,412,42),T("Restore defaults","還原預設值"))){
            airPressure=jetStrength=railDrag=1;mixingSeconds=4;
            musicLevel=.22f;
            suctionStrength=32;pickupDelay=3.5f;
            if(!running && !finished)nextPickup=Begin;
        }
    }
}
