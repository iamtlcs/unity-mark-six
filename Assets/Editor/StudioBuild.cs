using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEditor.Build.Reporting;
using Object=UnityEngine.Object;

public static class StudioBuild
{
    const string ScenePath="Assets/Scenes/MarkSix.unity";
    const string Folder="Assets/Studio/";
    static Shader stage => Shader.Find("MarkSix/Stage");
    static T Save<T>(T source,string file) where T:Object
    {
        string path=Folder+file;
        T existing=AssetDatabase.LoadAssetAtPath<T>(path);
        if(existing==null){AssetDatabase.CreateAsset(source,path);return source;}
        if(source is Mesh from && existing is Mesh to){
            to.Clear();
            to.vertices=from.vertices;
            to.normals=from.normals;
            to.triangles=from.triangles;
            to.RecalculateBounds();
        }else EditorUtility.CopySerialized(source,existing);
        EditorUtility.SetDirty(existing);
        Object.DestroyImmediate(source);
        return existing;
    }
    static Material Surface(string key,int number=0)
    {
        string part=number>0?"Blank":key.Split('_')[1],hex="FFFFFF";
        float mode=0, metal=0, opacity=1;
        string art=null;
        switch(part){
            case "Pearl":hex="F9F7F5";if(key=="05_Pearl")mode=9;break;
            case "Inox":hex="BFC4D1";metal=.5f;if(key.StartsWith("02"))mode=7;break;
            case "Chrome":hex="E2E4EF";metal=.96f;break;
            case "Trim":hex="E4BF7F";metal=.68f;break;
            case "Casing":hex="4F5869";metal=.23f;break;
            case "Carbon":hex="222737";metal=.11f;break;
            case "Piston":hex="E15B61";mode=8;break;
            case "Ruby":hex="FF364C";mode=6;break;
            case "Lamp":hex="FFF9E4";mode=6;break;
            case "Blue":hex="C1CDFF";mode=6;break;
            case "Globe":mode=5;opacity=.87f;break;
            case "Crystal":mode=5;opacity=.69f;break;
            case "Wall":mode=1;art="Relief";break;
            case "Logo":mode=2;art="Medallion";break;
            case "Floor":mode=3;break;
            case "Blank":mode=4;art="Digits";break;
        }
        var m=new Material(stage){name=key};
        ColorUtility.TryParseHtmlString("#"+hex,out Color tint);
        tint.a=opacity;
        m.SetColor("_Tint",number>0?DrawMachine.Paint(number):tint);
        m.SetFloat("_Index",number);
        m.SetFloat("_Mode",mode);
        m.SetFloat("_Metal",metal);
        if(mode==5){m.renderQueue=3000;m.SetFloat("_Write",0);}
        if(art!=null)m.mainTexture=Resources.Load<Texture2D>(art);
        return Save(m,key+".mat");
    }
    static Transform Part(Transform root,string name,Mesh mesh,Material material)
    {
        var part=new GameObject(name);
        part.transform.SetParent(root);
        part.AddComponent<MeshFilter>().sharedMesh=mesh;
        var mr=part.AddComponent<MeshRenderer>();
        mr.sharedMaterial=material;
        mr.shadowCastingMode=ShadowCastingMode.Off;
        return part.transform;
    }
    static AudioSource Channel(GameObject obj)
    {
        var a=obj.AddComponent<AudioSource>();
        a.playOnAwake=false;
        return a;
    }
    [MenuItem("Mark Six/Rebuild studio from Blender export")]
    public static void Assemble()
    {
        if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        if(!AssetDatabase.IsValidFolder("Assets/Studio"))AssetDatabase.CreateFolder("Assets","Studio");
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        if(!stage || ShaderUtil.ShaderHasError(stage))throw new Exception("Check Studio.shader");
        var root=new GameObject("Mark Six");
        var draw=root.AddComponent<DrawMachine>();
        var camera=new GameObject("Broadcast Camera"){tag="MainCamera"};
        draw.lens=camera.AddComponent<Camera>();
        draw.lens.clearFlags=CameraClearFlags.SolidColor;
        draw.lens.backgroundColor=new Color(.09f,.1f,.14f);
        draw.lens.nearClipPlane=.035f;
        draw.lens.farClipPlane=60;
        draw.lens.allowHDR=false;
        camera.AddComponent<AudioListener>();
        draw.blower=Channel(root);
        draw.blower.loop=true;
        draw.blower.clip=Resources.Load<AudioClip>("Blower");
        draw.impacts=Channel(root);
        draw.mechanisms=Channel(root);
        draw.chime=Resources.Load<AudioClip>("Chime");
        draw.latch=Resources.Load<AudioClip>("Latch");
        draw.lift=Resources.Load<AudioClip>("Lift");
        draw.clicks=Enumerable.Range(0,4).Select(i=>Resources.Load<AudioClip>("Click"+i)).ToArray();
        draw.balls=new Transform[49];
        string[] groups={"Venue","Plinth","Drum and lift","Loading rack","Tracks","Balls"};
        Transform[] assembly=groups.Select(name=>new GameObject(name).transform).ToArray();
        foreach(var g in assembly)g.SetParent(root.transform);
        using(var input=new BinaryReader(File.OpenRead("Assets/Resources/Studio.bytes"))){
            int count=input.ReadInt32();
            while(count-->0){
                string key=input.ReadString();
                int size=input.ReadInt32(),length=input.ReadInt32();
                var vertices=new Vector3[size];var normals=new Vector3[size];var indices=new int[length];
                for(int v=0;v<size;v++){
                    vertices[v]=new Vector3(input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
                    normals[v]=new Vector3(input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
                }
                for(int t=0;t<length;t++)indices[t]=input.ReadInt32();
                // Blender Z-up to Unity Y-up swaps two axes, reversing winding.
                Array.Reverse(indices);
                var mesh=new Mesh{name=key,indexFormat=IndexFormat.UInt32,vertices=vertices,normals=normals,triangles=indices};
                mesh.RecalculateBounds();
                mesh=Save(mesh,key+".asset");
                Transform parent=assembly[int.Parse(key.Substring(0,2))-1];
                if(key.EndsWith("Blank")){
                    for(int id=1;id<=49;id++){
                        string name="Ball "+id.ToString("00");
                        var tr=Part(parent,name,mesh,Surface(key+id,id));
                        tr.localScale=Vector3.one*.122f;
                        draw.balls[id-1]=tr;
                    }
                }else{
                    var tr=Part(parent,key,mesh,Surface(key));
                    if(key.StartsWith("04_") || key.StartsWith("05_") || key.EndsWith("Globe"))tr.gameObject.layer=8;
                    if(key.EndsWith("Piston"))draw.piston=tr;
                    if(key.EndsWith("Gate"))draw.gate=tr;
                }
            }
        }
        draw.ResetDraw(131,true);
        EditorSceneManager.SaveScene(scene,ScenePath);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
        AssetDatabase.SaveAssets();
        Debug.Log("MARK SIX ASSEMBLED");
    }
    // A conservative lower bound on sphere clearance. Check each imported plinth
    // triangle separately since a single mesh can contain several stacked plates.
    static List<Bounds> PlinthBounds(DrawMachine draw)
    {
        var bounds=new List<Bounds>();
        foreach(var filter in draw.transform.Find("Plinth").GetComponentsInChildren<MeshFilter>()){
            Mesh mesh=filter.sharedMesh;
            var v=mesh.vertices;
            var t=mesh.triangles;
            for(int j=0;j<v.Length;j++)v[j]=filter.transform.TransformPoint(v[j]);
            for(int j=0;j<t.Length;j+=3){
                var b=new Bounds(v[t[j]],Vector3.zero);
                b.Encapsulate(v[t[j+1]]);
                b.Encapsulate(v[t[j+2]]);
                if(b.max.y> -1.9f && b.min.z< -.49f)bounds.Add(b);
            }
        }
        if(bounds.Count==0)throw new Exception("Missing plinth geometry");
        return bounds;
    }

    static void VerifyRack(DrawMachine draw)
    {
        // Check the rendered number as well as the transform assigned to it.
        var columns=draw.balls.GroupBy(b=>b.position.x).OrderBy(group=>group.Key).ToArray();
        if(columns.Length!=5)throw new Exception("Expected five loading tubes");
        for(int tube=0;tube<5;tube++){
            var column=columns[tube].OrderBy(b=>b.position.y).ToArray();
            if(column.Length!=(tube==4?9:10))throw new Exception($"Wrong count in tube {tube+1}");
            for(int row=0;row<column.Length;row++){
                Transform ball=column[row];
                int n=tube*10+row+1;
                float label=ball.GetComponent<MeshRenderer>().sharedMaterial.GetFloat("_Index");
                var target=new Vector3((tube-2)*.274f,1.5135f+row*.244f,.46f);
                if(ball!=draw.balls[n-1] || label!=n || Vector3.Distance(ball.position,target)>.0001f)
                    throw new Exception($"Expected ball {n} in tube {tube+1}, row {row+1}");
            }
        }
    }

    static void VerifyRolling(DrawMachine draw)
    {
        draw.ResetDraw(131,true);
        draw.StartDraw();
        var before=new Vector3[49];

        var plinth=PlinthBounds(draw);
        float clearance=float.MaxValue;
        int rolls=0,pickups=0;
        bool lifting=false;
        float queueMotion=0;
        float finalSpeed=0;
        for(int tick=1;tick<=18000 && !draw.Complete;tick++){
            int previous=draw.RollingBall;
            for(int i=0;i<49;i++){
                before[i]=draw.balls[i].position;

            }
            draw.Advance(1f/120);
            if(!lifting && draw.LiftBall>0){
                Vector3 q=draw.balls[draw.LiftBall-1].position;
                if(q.y> -1.18f || new Vector2(q.x,q.z).magnitude>.0271f)
                    throw new Exception("Pickup outside bore");
                pickups++;
            }
            lifting=draw.LiftBall>0;
            int current=draw.RollingBall;
            if(current>0 && draw.Result.Count>0 && draw.Result.Count<6 && draw.RemainingArc<.3f){
                int tail=draw.Result.Last()-1;
                queueMotion=Mathf.Max(queueMotion,Vector3.Distance(before[tail],draw.balls[tail].position));
            }
            if(current!=0 || previous!=0){
                int i=(current!=0?current:previous)-1;
                var ball=draw.balls[i];
                if(ball.position.y< -1.25f){
                    foreach(var plate in plinth){
                        float gap=Mathf.Sqrt(plate.SqrDistance(ball.position))-ball.localScale.x;
                        if(gap<.01f)throw new Exception($"Ball {i+1} too close to plinth at tick {tick}: {gap} m");
                        clearance=Mathf.Min(clearance,gap);
                    }
                }
                if(previous==0)rolls++;
                if(Vector3.Distance(ball.position,before[i])>.1f)throw new Exception("Rail jump");
            }
            if(draw.Complete){
                for(int i=0;i<49;i++)
                    finalSpeed=Mathf.Max(finalSpeed,120*Vector3.Distance(draw.balls[i].position,before[i]));
            }
        }
        Debug.Log($"Physical pickups {pickups}, queue displacement {queueMotion}");
        if(!draw.Complete || rolls!=7 || pickups!=7 || queueMotion<=0)throw new Exception("Rail sequence incomplete");
        if(finalSpeed>.05f)throw new Exception($"Drum still moving at {finalSpeed} m/s");
        Debug.Log($"Minimum rail ball clearance above or in front of plinth: {clearance:F4} m");
        Debug.Log($"Rolling verified, {rolls} runs, max final speed {finalSpeed} m/s");
    }

    [MenuItem("Mark Six/Validate and render previews")]
    public static void Verify()
    {
        if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        EditorSceneManager.OpenScene(ScenePath);
        var draw=Object.FindAnyObjectByType<DrawMachine>();
        for(int key=1;key<=24;key++){
            float wait=draw.TestBlockedSeat(key);
            Debug.Log($"Blocked seat {key} cleared at {wait}");
            if(wait>3)throw new Exception("Blocked seat timeout");
        }
        Directory.CreateDirectory("Preview");
        var rt=new RenderTexture(1440,810,24){antiAliasing=4};
        var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        draw.lens.targetTexture=rt;
        draw.ResetDraw(131,true);
        void Render(string name)
        {
            draw.lens.Render();
            RenderTexture.active=rt;
            image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
            image.Apply();
            RenderTexture.active=null;
            File.WriteAllBytes("Preview/"+name+".jpg",image.EncodeToJPG(94));
        }
        VerifyRack(draw);
        Render("Studio");
        draw.StartDraw();
        Render("Rack");
        draw.Advance(DrawMachine.RackSeconds+3);Render("Mixing");
        void Until(Func<bool> ready){
            for(int step=0;step<1800 && !ready();step++)draw.Advance(1f/30);
            if(!ready())throw new Exception("Delivery timed out");
        }
        Until(()=>draw.LiftBall!=0);
        Render("Pickup");
        draw.Advance(1.55f);Render("Lift");
        Until(()=>draw.Result.Count==1);Render("FirstBall");
        Until(()=>draw.Result.Count==5);Render("Rail");
        Until(()=>draw.Result.Count==7);Render("Extra");
        VerifyRolling(draw);
        for(int seed=1;seed<=12;seed++){
            draw.ResetDraw(seed,true);
            VerifyRack(draw);
            draw.StartDraw();
            draw.Advance(DrawMachine.RackSeconds+1.2f);
            if(draw.balls.Any(b=>b.position.magnitude>1.39f))throw new Exception($"Rack failed to empty in draw {seed}");
            draw.Advance(150);
            if(!draw.Complete || draw.Result.Distinct().Count()!=7)throw new Exception("Draw "+seed+" failed");
            for(int k=0;k<7;k++){
                if(Vector3.Distance(draw.balls[draw.Result[k]-1].position,DrawMachine.Slot(k))>.08f)
                    throw new Exception("Track mismatch");
            }
            for(int i=0;i<49;i++){
                Vector3 q=draw.balls[i].position;
                if(!draw.Result.Contains(i+1) && !(q.magnitude<1.39f && q.y<0))
                    throw new Exception($"Escaped or unsettled ball {i+1} in draw {seed} at {q}");
            }
            Debug.Log("Draw "+seed+" : "+string.Join(", ",draw.Result));
        }
        draw.lens.targetTexture=null;
        Object.DestroyImmediate(image);
        Object.DestroyImmediate(rt);
        EditorSceneManager.OpenScene(ScenePath);
        Debug.Log("MARK SIX VERIFIED");
    }
    public static void Test(){Assemble();Verify();}
    public static void Package(){Test();Build();}
    [MenuItem("Mark Six/Build Web player")]
    public static void Web()
    {
        if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.WebGL)
            throw new Exception("Switch the active build profile to Web first.");
        PlayerSettings.WebGL.template="PROJECT:MarkSix";
        PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Disabled;
        var report=BuildPipeline.BuildPlayer(new[]{ScenePath},"Build/Web",BuildTarget.WebGL,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded)throw new Exception(report.summary.result.ToString());
        Debug.Log("MARK SIX WEB BUILT");
    }
    public static void Review(){Verify();Build();DrawPreview.Render();}
    [MenuItem("Mark Six/Build Windows player")]
    public static void Build()
    {
        var report=BuildPipeline.BuildPlayer(new[]{ScenePath},"Build/MarkSix.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded)throw new Exception(report.summary.result.ToString());
        Debug.Log("MARK SIX BUILT");
    }
}
