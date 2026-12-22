using System;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

public partial class DrawMachine : MonoBehaviour
{
    public Transform[] balls;
    public Transform piston, gate;
    public Camera lens;
    public AudioSource blower, mechanisms, impacts;
    public AudioClip[] clicks;
    public AudioClip latch, lift, chime;
    [Range(0.6f,1.6f)] public float airPressure = 1;
    [Range(1,12)] public float mixingSeconds = 4;
    public int seed;

    const int StepsPerSecond=120;
    const float Radius=.122f, Limit=1.5f-Radius, Step=1f/StepsPerSecond, Track=1.643f;
    readonly Vector3[] p=new Vector3[49], velocity=new Vector3[49], spin=new Vector3[49];
    readonly Vector4[] centers=new Vector4[49];
    readonly Quaternion[] rotation=new Quaternion[49];
    public const int RackSeconds=2;
    readonly bool[] taken=new bool[49], inside=new bool[49];
    readonly List<int> result=new List<int>(7);
    Random random;
    readonly Vector3[] settlingPositions=new Vector3[49];
    int ticks,quietTicks;
    double budget;
    float clock, nextSound, impact, speed=1, phase, wind, lastReveal;
    bool running, paused, muted, finished, hide, testing;
    int carrier=-1;

    float Begin => 1.7f+mixingSeconds;
    public IReadOnlyList<int> Result => result;
    public bool Complete => finished;
    float Range(float min,float max)=>min+(float)random.NextDouble()*(max-min);
    Vector3 Noise()=>new Vector3(Range(-1,1),Range(-1,1),Range(-1,1));

    void Awake()
    {
        LoadLanguage();
        Application.targetFrameRate=60;
        QualitySettings.vSyncCount=0;
        QualitySettings.antiAliasing=4;
        ResetDraw(seed);
        if(!Application.isBatchMode)StartCoroutine(LoadTheme());
    }

    public void ResetDraw(int key, bool silent=false)
    {
        testing=silent;
        if(!silent){NewBook();if(theme)theme.Stop();}
        random=key==0?new Random(Guid.NewGuid().GetHashCode()):new Random(key);
        ticks=quietTicks=0;
        budget=0;
        clock=nextSound=impact=phase=wind=0;
        lastReveal=-100;
        running=finished=paused=false;
        carrier=-1;
        result.Clear();
        nextPickup=Begin;
        captured=returnAt=-10;
        throat=blockedTime=0;
        passage=Passage.Intake;
        // Viewed from the front, each decade fills one tube from the gate up.
        for(int id=0;id<balls.Length;id++){
            int tube=id/10, row=id%10;
            p[id]=new Vector3((tube-2)*.274f,1.3915f+Radius+row*Diameter,.46f);
            rotation[id]=Quaternion.Euler(20,Range(-6,6),Range(-9,9));
            spin[id]=Vector3.zero;
            pulseAge[id]=PulseDuration;
            velocity[id]=Vector3.zero;
            taken[id]=inside[id]=false;
        }
        if(!silent && Application.isPlaying){ blower.Stop(); mechanisms.Stop(); impacts.Stop(); }
        Pose();
    }

    public void StartDraw()
    {
        if(finished) ResetDraw(seed,testing);
        if(!testing){
            book.Close();
            if(theme){theme.volume=0;theme.Play();}
            if(page!=Page.Tune)ShowPage(Page.Closed);
        }
        running=true;
        ticks=-RackSeconds*StepsPerSecond;
        clock=ticks*Step;
        Pose();
    }
    void Play(AudioClip clip,float level,float pitch=1)
    {
        SoundCue?.Invoke(clip,level,pitch);
        if(testing)return;
        mechanisms.pitch=pitch;
        mechanisms.PlayOneShot(clip,level);
    }
    void Update()
    {
        if(book!=null && !book.locked && Time.unscaledTime>=nextSale){
            nextSale=Time.unscaledTime+.75f;
            book.Sales();
        }
        Controls();
        UpdateTheme();
        if(running && !paused) Advance(Mathf.Min(.12f,Time.deltaTime)*speed);
        else Pose();
    }
    public void Advance(float seconds)
    {
        budget+=seconds;
        while(budget>=Step && running){
            budget-=Step;
            Tick();
        }
        Pose();
    }
    void Tick()
    {
        clock=++ticks*Step;
        if(clock<0)return;
        if(ticks==0){
            if(!testing){blower.volume=0;blower.Play();}
            Play(latch,.62f);
        }
        phase=carrier<0?clock-nextPickup:clock-captured;
        wind=Smooth((clock-.5f)/.85f)*(result.Count==7?1-Smooth((clock-lastReveal)/1.2f):1);
        throat=Mathf.MoveTowards(throat,Open?1:0,Step*7);
        if(result.Count==7)Array.Copy(p,settlingPositions,p.Length);
        Deliver();
        Mix();
        if(result.Count==7 && clock>lastReveal+3){
            // The last pile can still be settling. Wait for a tenth of a second
            // of quiet motion before freezing the drum, with a limit for jitter.
            const float tolerance=.04f*Step;
            quietTicks++;
            for(int i=0;i<p.Length;i++){
                if((p[i]-settlingPositions[i]).sqrMagnitude>tolerance*tolerance){
                    quietTicks=0;
                    break;
                }
            }
            if(quietTicks<StepsPerSecond/10 && clock<lastReveal+7)return;
            running=false;
            finished=true;
            if(!testing){
                blower.Stop();
                book.Settle(result);
                if(page!=Page.Tune)ShowPage(Page.Pool);
            }
        }
    }
    void Pose()
    {
        for(int i=0;i<49;i++)balls[i].SetPositionAndRotation(p[i],rotation[i]);
        for(int i=0;i<49;i++)centers[i]=p[i];
        Shader.SetGlobalVectorArray("_Centers",centers);
        gate.position=Vector3.forward*GateTravel;
        Shader.SetGlobalFloat("_Valve",throat);
        piston.position=Vector3.up*(Height(clock)-Seat);
        if(!testing)blower.volume=BlowerLevel;
        FrameCamera();
    }
}
