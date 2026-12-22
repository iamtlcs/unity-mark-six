using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

public partial class DrawMachine
{
    AudioSource theme;
    float musicLevel=.22f;
    IEnumerator LoadTheme(){
#if UNITY_WEBGL && !UNITY_EDITOR
        yield break;
#else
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
#endif
    }
#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern void DrawMusic(int state,float level);
    int lastState=-1;
    float lastLevel=-1;
#endif
    void UpdateTheme(){
#if UNITY_WEBGL && !UNITY_EDITOR
        int state=!running?0:paused?2:1;
        float level=muted?0:musicLevel;
        if(state!=lastState || level!=lastLevel){
            DrawMusic(state,level);
            lastState=state;
            lastLevel=level;
        }
#else
        if(!theme || paused)return;
        theme.volume=Mathf.MoveTowards(theme.volume,running?musicLevel:0,Time.unscaledDeltaTime*.35f);
        if(!running && theme.volume==0 && theme.isPlaying)theme.Stop();
#endif
    }
    void MusicCredit(float right,float bottom){
        if(!theme)return;
        var box=new Rect(right-360,bottom-69,360,60);
        Tile(box,Dark,12);
        Text(new Rect(box.x,box.y+3,360,28),"Inkpot  /  Shocking Blue",17,Gold);
        Text(new Rect(box.x,box.y+28,360,25),T("Instrumental loop   •   Written by Rob van Leeuwen","純音樂循環播放   •   作曲 Rob van Leeuwen"),13,Light);
        if(GUI.Button(box,GUIContent.none,GUIStyle.none))
            Application.OpenURL("https://www.youtube.com/watch?v=APJHp1ZmIj8");
    }
}
