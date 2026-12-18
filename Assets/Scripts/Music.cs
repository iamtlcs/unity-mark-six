using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

public partial class DrawMachine
{
    AudioSource theme;
    float musicLevel=.22f;
    IEnumerator LoadTheme(){
        // The recording stays outside Assets so it cannot be embedded in builds.
        string root=Path.GetDirectoryName(Application.dataPath);
        string file=Path.Combine(root,"Music","Inkpot.wav");
        if(!Application.isEditor && !File.Exists(file))
            file=Path.Combine(root,"..","Music","Inkpot.wav");
        if(!File.Exists(file))yield break;
        using(var request=UnityWebRequestMultimedia.GetAudioClip(new System.Uri(Path.GetFullPath(file)).AbsoluteUri,AudioType.WAV)){
            yield return request.SendWebRequest();
            if(request.result!=UnityWebRequest.Result.Success){
                Debug.LogWarning("Inkpot audio unavailable: "+request.error);
                yield break;
            }
            var clip=DownloadHandlerAudioClip.GetContent(request);
            if(!clip)yield break;
            theme=gameObject.AddComponent<AudioSource>();
            theme.playOnAwake=false;
            theme.loop=true;
            theme.spatialBlend=0;
            theme.clip=clip;
            theme.mute=muted;
            theme.volume=0;
            Debug.Log("Inkpot instrumental loaded, seconds "+clip.length);
            if(running && !paused)theme.Play();
        }
    }
    void UpdateTheme(){
        if(!theme || paused)return;
        theme.volume=Mathf.MoveTowards(theme.volume,running?musicLevel:0,Time.unscaledDeltaTime*.35f);
        if(!running && theme.volume==0 && theme.isPlaying)theme.Stop();
    }
    void MusicCredit(float right,float bottom){
        if(!theme)return;
        var box=new Rect(right-360,bottom-69,360,60);
        Tile(box,Dark,12);
        Text(new Rect(box.x,box.y+3,360,28),"Inkpot  /  Shocking Blue",17,Gold);
        Text(new Rect(box.x,box.y+28,360,25),"Instrumental loop   •   Written by Rob van Leeuwen",13,Light);
        if(GUI.Button(box,GUIContent.none,GUIStyle.none))
            Application.OpenURL("https://www.youtube.com/watch?v=APJHp1ZmIj8");
    }
}
