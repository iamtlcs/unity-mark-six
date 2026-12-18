using System.Collections;
using System.Linq;
using UnityEngine;

public partial class DrawMachine
{
    // Use -batchmode -nographics -checkDraw on Windows build agents.
    IEnumerator Start()
    {
        if(!System.Array.Exists(System.Environment.GetCommandLineArgs(),a=>a=="-checkDraw"))yield break;
        Application.runInBackground=true;
        ResetDraw(131);
        Toggle();
        Advance(2);
        Toggle();
        bool pass=running && paused;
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
        pass &= running && result.Count==0;
        ResetDraw(131);
        pass &= !running && !paused && !finished;
        Debug.Log(pass?"PLAYER CHECK PASS":"PLAYER CHECK FAIL");
        Application.Quit(pass?0:1);
    }
}
