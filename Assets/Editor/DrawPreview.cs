using UnityEditor.SceneManagement;
using UnityEngine;
using System.IO;

// Run with -executeMethod DrawPreview.Render in the Unity editor, then ArtSource/Preview.py.
public static class DrawPreview
{
    public static void Render()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/MarkSix.unity");
        var draw=Object.FindAnyObjectByType<DrawMachine>();
        string folder="Library/DrawPreview";
        Directory.CreateDirectory(folder);
        var rt=new RenderTexture(1280,720,24){antiAliasing=4};
        var pixels=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        draw.lens.targetTexture=rt;
        draw.ResetDraw(131,true);
        using var cues=new StreamWriter(folder+"/sound.txt");
        int frame=0;
        bool record=true;
        draw.SoundCue+=(clip,level,pitch)=>{
            if(record)cues.WriteLine(System.FormattableString.Invariant($"{frame} {clip.name} {level} {pitch}"));
        };
        for(int step=0;step<4500;step++){
            if(step==30)draw.StartDraw();
            if(step>=30)draw.Advance(1f/30);
            if(draw.Result.Count==2 && draw.SinceReveal>1.5f)record=false;
            if(draw.Result.Count==6 && draw.SinceReveal>2.5f)record=true;
            if(!record)continue;
            cues.WriteLine(System.FormattableString.Invariant($"{frame} Blower {draw.BlowerLevel} 1"));
            draw.lens.Render();
            RenderTexture.active=rt;
            pixels.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
            pixels.Apply();
            RenderTexture.active=null;
            File.WriteAllBytes(folder+"/"+frame.ToString("D4")+".jpg",pixels.EncodeToJPG(93));
            frame++;
            if(draw.Complete)break;
        }
        if(!draw.Complete)throw new System.Exception("Incomplete draw preview");
        draw.lens.targetTexture=null;
        Object.DestroyImmediate(pixels);
        Object.DestroyImmediate(rt);
        Debug.Log("PREVIEW RENDERED");
    }
}
