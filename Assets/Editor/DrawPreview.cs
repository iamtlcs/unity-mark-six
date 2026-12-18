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
        int intro=DrawMachine.RackSeconds*30;
        for(int frame=0;frame<600+intro;frame++){
            if(frame==30)draw.StartDraw();
            if(frame==405+intro)draw.Advance(48f);
            if(frame>=30)draw.Advance(1f/30);
            draw.lens.Render();
            RenderTexture.active=rt;
            pixels.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
            pixels.Apply();
            RenderTexture.active=null;
            File.WriteAllBytes(folder+"/"+frame.ToString("D4")+".jpg",pixels.EncodeToJPG(93));
        }
        draw.lens.targetTexture=null;
        Object.DestroyImmediate(pixels);
        Object.DestroyImmediate(rt);
        Debug.Log("PREVIEW RENDERED");
    }
}
