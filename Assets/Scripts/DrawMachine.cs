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

    const float Radius=.122f, Limit=1.5f-Radius, Step=1f/120, Cycle=9.25f, Track=1.643f;
    readonly Vector3[] p=new Vector3[49], velocity=new Vector3[49], spin=new Vector3[49];
    readonly Vector4[] centers=new Vector4[49];
    readonly Quaternion[] rotation=new Quaternion[49];
    readonly int[] order=new int[49];
    readonly bool[] taken=new bool[49], inside=new bool[49];
    readonly List<int> result=new List<int>(7);
    Random random;
    int ticks;
    double budget;
    float clock, nextSound, impact, speed=1, phase, wind, lastReveal;
    bool running, paused, muted, finished, hide, testing;
    int carrier=-1;
    Vector3 origin;
    Quaternion initial;
    float Begin => 1.7f+mixingSeconds;
    public IReadOnlyList<int> Result => result;
    public bool Complete => finished;
    float Range(float min,float max)=>min+(float)random.NextDouble()*(max-min);
    Vector3 Noise()=>new Vector3(Range(-1,1),Range(-1,1),Range(-1,1));

    void Awake()
    {
        Application.targetFrameRate=60;
        QualitySettings.vSyncCount=0;
        QualitySettings.antiAliasing=4;
        ResetDraw(seed);
    }

    public void ResetDraw(int key, bool silent=false)
    {
        testing=silent;
        random=key==0?new Random(Guid.NewGuid().GetHashCode()):new Random(key);
        ticks=0;
        budget=0;
        clock=nextSound=impact=phase=wind=0;
        lastReveal=-100;
        running=finished=paused=false;
        carrier=-1;
        result.Clear();
        for(int i=0;i<49;i++){
            int j=random.Next(i+1);
            order[i]=order[j]; order[j]=i;
        }
        for(int i=0;i<49;i++){
            int id=order[i];
            p[id]=new Vector3((i%7-3)*.258f,1.515f+.249f*(i/7),.46f);
            rotation[id]=Quaternion.Euler(0,Range(-12,12),Range(-11,11));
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
        running=true;
        if(!testing){ blower.volume=0; blower.Play(); Play(latch,.62f); }
    }
    void Play(AudioClip clip,float level,float pitch=1)
    {
        if(testing)return;
        mechanisms.pitch=pitch;
        mechanisms.PlayOneShot(clip,level);
    }
    void Update()
    {
        Controls();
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
        phase=clock-Begin-result.Count*Cycle;
        wind=Mathf.SmoothStep(0,1,(clock-.5f)/.85f)*(1-Mathf.SmoothStep(0,1,(clock-Begin-6*Cycle-3)/2));
        if(result.Count<7 && carrier<0 && phase>=0)Capture();
        Mix();
        if(carrier>=0) Deliver();
        if(result.Count==7 && clock>Begin+6*Cycle+7.5f){
            running=false;
            finished=true;
            if(!testing)blower.Stop();
        }
    }
    void Pose()
    {
        for(int i=0;i<49;i++)balls[i].SetPositionAndRotation(p[i],rotation[i]);
        for(int i=0;i<49;i++)centers[i]=p[i];
        Shader.SetGlobalVectorArray("_Centers",centers);
        gate.position=Vector3.forward*(.33f*Smooth(clock/.15f));
        float t=carrier<0?0:phase;
        piston.position=Vector3.up*((LiftY(t)+1.255f)*(1-Smooth((t-2.16f)/1.22f)));
        if(!testing)blower.volume=.31f*wind;
        FrameCamera();
    }
}
