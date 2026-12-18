using System.Collections;
using System.Linq;
using UnityEngine;

public partial class DrawMachine
{
    // Use -batchmode -nographics -checkDraw on Windows build agents.
    IEnumerator Start()
    {
        if(System.Environment.GetCommandLineArgs().Contains("-deskPreview")){
            Application.runInBackground=true;
            yield return new WaitForSecondsRealtime(4);
            ResetDraw(131);
            picks.UnionWith(new[]{2,8,16,19,27,33,41,45});
            partialUnit=true;
            foreach(var panel in new[]{Page.Buy,Page.Tickets,Page.Tune,Page.Pool}){
                if(panel==Page.Tickets)book.Buy(picks,3,5);
                if(panel==Page.Pool){StartDraw();Advance(150);}
                page=panel;
                yield return null;
                yield return new WaitForEndOfFrame();
                var frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                frame.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);
                frame.Apply();
                System.IO.File.WriteAllBytes("Preview/"+panel+".jpg",frame.EncodeToJPG(94));
                Destroy(frame);
            }
            Application.Quit();
            yield break;
        }
        if(!System.Array.Exists(System.Environment.GetCommandLineArgs(),a=>a=="-checkDraw"))yield break;
        Application.runInBackground=true;
        ResetDraw(131);
        var all=new System.Collections.Generic.SortedSet<int>(Enumerable.Range(1,49));
        book.Buy(all,2,5);
        var test=book;
        Toggle();
        book.Buy(all,1,10);
        Advance(2);
        Toggle();
        var sample=new DrawBook(42);
        var selected=new System.Collections.Generic.SortedSet<int>{1,2,3,8,9,10};
        sample.Buy(selected,1,10);
        selected.Add(7);
        sample.Buy(selected,1,5);
        sample.Close();
        sample.Settle(new[]{1,2,3,4,5,6,7});
        bool pass=running && paused && sample.spent==45 && sample.tickets[0].paid==40
            && sample.tickets[1].paid==500 && sample.won==540;
        Toggle();
        for(int i=0;i<150 && running;i++){
            Advance(1);
            NextCamera();
            yield return null;
        }
        pass &= finished && result.Distinct().Count()==7 && clicks.All(c=>c && c.samples>0)
            && blower.clip && chime && lift && latch;
        Debug.Log("Player draw "+string.Join(", ",result));
        Toggle();
        pass &= test.settled && test.tickets.Count==1 && test.spent==139838160m
            && test.mine.SequenceEqual(new long[]{2,12,504,1260,25830,34440,459200})
            && test.won==test.tickets[0].paid && test.won>0 && !book.locked && !running;
        Debug.Log("Desk check "+pass+" winnings "+test.won);
        Toggle();
        pass &= running && result.Count==0;
        ResetDraw(131);
        pass &= !running && !paused && !finished;
        Debug.Log(pass?"PLAYER CHECK PASS":"PLAYER CHECK FAIL");
        Application.Quit(pass?0:1);
    }
}
