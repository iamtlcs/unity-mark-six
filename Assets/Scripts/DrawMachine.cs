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
    float clock, budget, nextSound, impact, speed=1, phase, wind, lastReveal;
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
        clock=budget=nextSound=impact=phase=wind=0;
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
            spin[id]=Noise()*12;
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
        clock+=Step;
        phase=clock-Begin-result.Count*Cycle;
        wind=Mathf.SmoothStep(0,1,(clock-.5f)/.85f)*(1-Mathf.SmoothStep(0,1,(clock-Begin-6*Cycle-3)/2));
        if(result.Count<7 && carrier<0 && phase>=0)Capture();
        Mix();
        if(carrier>=0) Deliver();
        if(result.Count==7 && clock>Begin+6*Cycle+6.5f){
            running=false;
            finished=true;
            if(!testing)blower.Stop();
        }
    }
    void Mix()
    {
        for(int i=0;i<49;i++){
            if(taken[i])continue;
            Vector3 q=p[i],v=velocity[i];
            if(!inside[i]){
                if(clock<.12f)continue;
                v.y-=Step*15;
                q+=v*Step;
                if(q.y>0 && q.sqrMagnitude>Limit*Limit){p[i]=q;velocity[i]=v;continue;}
                inside[i]=true;
                v+=Noise()*1.5f;
            }
            float radial=Mathf.Sqrt(q.x*q.x+q.z*q.z);
            Vector3 normal=radial>.001f?new Vector3(q.x,0,q.z)/radial:Vector3.right;
            Vector3 tangent=new Vector3(-normal.z,0,normal.x);
            // Pulsed annular jets. Each ball gets a new impulse on crossing the nozzle belt.
            float jet=wind*airPressure;
            if(q.y<-.67f && v.y<0 && random.NextDouble()<.06*jet){
                v.y=Range(3.4f,8.75f)*jet;
                v+=tangent*Range(-1.2f,1.2f)-normal*Range(.6f,4.8f)+Noise()*1.8f;
            }
            v+=Step*(Vector3.down*14+jet*(tangent*(2.6f+3*Mathf.Sin(clock*4))-normal*4+Noise()*29+Vector3.up*3.6f));
            v=Vector3.ClampMagnitude(v*(1-Step*(.69f+1.55f*(1-wind))),10);
            q+=v*Step;
            float dist=q.magnitude;
            if(dist>Limit){
                Vector3 n=q/dist;
                q=n*Limit;
                float hit=Vector3.Dot(v,n);
                if(hit>0){
                    v-=n*hit*(1.34f+.48f*wind);
                    Knock(hit);
                    spin[i]=Vector3.Cross(n,v)*5;
                }
            }
            radial=Mathf.Sqrt(q.x*q.x+q.z*q.z);
            if(radial<.16f+Radius){
                q+=normal*(.16f+Radius-radial);
                float hit=Vector3.Dot(v,normal);
                if(hit<0){v-=normal*hit*1.72f; Knock(-hit);}
            }
            p[i]=q;velocity[i]=v;
            rotation[i]=Quaternion.Euler(spin[i]*(Step*57.296f))*rotation[i];
        }
        // Equal-mass restitution and positional correction, independent of render rate.
        for(int i=0;i<48;i++){
            if(taken[i])continue;
            for(int j=i+1;j<49;j++){
                if(taken[j])continue;
                Vector3 d=p[i]-p[j];
                float d2=d.sqrMagnitude;
                if(d2>=4*Radius*Radius || d2<1e-10f)continue;
                float length=Mathf.Sqrt(d2);
                Vector3 n=d/length;
                Vector3 shift=n*((Radius*2-length)*.5f);
                p[i]+=shift; p[j]-=shift;
                float hit=Vector3.Dot(velocity[j]-velocity[i],n);
                if(hit<=0)continue;
                Vector3 impulse=n*(hit*(.64f+.25f*wind));
                velocity[i]+=impulse;velocity[j]-=impulse;
                Knock(hit);
            }
        }
        if(!testing && impact>1.7f && clock>nextSound){
            int k=(int)(clock*155)%4;
            impacts.pitch=.83f+.31f*Mathf.Repeat(clock*29,1);
            impacts.PlayOneShot(clicks[k],Mathf.Min(.29f,.023f*impact));
            nextSound=clock+.022f+.026f*Mathf.Repeat(clock*47,1);
            impact=0;
        }
    }
    void Knock(float intensity){impact=Mathf.Max(impact,intensity);}
    void Capture()
    {
        float best=float.MaxValue;
        Vector3 socket=Vector3.down*1.255f;
        for(int i=0;i<49;i++){
            float score=(p[i]-socket).sqrMagnitude;
            if(!taken[i] && score<best){best=score;carrier=i;}
        }
        taken[carrier]=true;
        origin=p[carrier]; initial=rotation[carrier];
        Play(lift,.32f);
    }
    static float Smooth(float x)=>Mathf.SmoothStep(0,1,x);
    static float LiftY(float t)=>Mathf.Lerp(-1.255f,Track,Smooth((t-.34f)/1.48f));
    public static Vector3 Slot(int index)
    {
        float a=index==6?-.09f:.09f+index*.151f;
        return new Vector3(-Mathf.Sin(a)*Track,-Mathf.Cos(a)*Track,-.746f);
    }
    void Deliver()
    {
        int id=carrier,index=result.Count;
        float t=phase;
        Vector3 slot=Slot(index);
        if(t<.34f) p[id]=Vector3.Lerp(origin,Vector3.down*1.255f,Smooth(t/.34f));
        else if(t<2.45f){
            p[id]=new Vector3(0,LiftY(t),-.746f*Smooth((t-1.82f)/.63f));
            rotation[id]=Quaternion.Slerp(initial,Quaternion.identity,Smooth((t-.35f)/1.3f));
        }else{
            float end=Mathf.Acos(slot.y/Track);
            float u=Mathf.Clamp01((t-2.45f)/1.93f);
            float a=end*(.22f*u+.78f*u*u);
            if(t>4.38f)a-=.046f*Mathf.Abs(Mathf.Sin((t-4.38f)*14))*Mathf.Exp(-9*(t-4.38f));
            float side=index==6?1:-1;
            p[id]=new Vector3(side*Track*Mathf.Sin(a),Track*Mathf.Cos(a),slot.z);
            rotation[id]=Quaternion.Euler(0,0,side*(a-end)*Track/Radius*Mathf.Rad2Deg);
        }
        if(t>=4.39f && t-Step<4.39f)Play(latch,.41f);
        if(t>=4.74f){
            p[id]=slot; rotation[id]=Quaternion.identity;
            result.Add(id+1);
            lastReveal=clock;
            carrier=-1;
            Play(chime,.38f,index==6?1.5f:1+.059f*index);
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
