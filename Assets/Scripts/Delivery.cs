using UnityEngine;

public partial class DrawMachine
{
    const float RailZ=-.746f, Stop=.0145f+Radius, Seat=-1.255f;
    enum Passage { Intake, Lift, Bridge, Race }
    Passage passage;
    float nextPickup, captured, settled, returnAt, throat;
    public int LiftBall => passage==Passage.Lift ? carrier+1 : 0;
    public float SinceReveal => clock-lastReveal;
    public float BlowerLevel => .31f*wind;
    public event System.Action<AudioClip,float,float> SoundCue;
    float GateTravel => .33f*Smooth(clock/.15f);
    bool Open => carrier<0 && result.Count<7 && clock>=nextPickup;
    public int RollingBall => passage==Passage.Race && carrier>=0 ? carrier+1 : 0;
    public float RemainingArc => RollingBall==0 ? 10 : Vector3.Distance(p[carrier],Slot(result.Count));
    public static Vector3 Slot(int index){
        float a=Mathf.Asin(Stop/Track)+(index%6)*2*Mathf.Asin(Radius/Track);
        return new Vector3((index==6?1:-1)*Track*Mathf.Sin(a),-Track*Mathf.Cos(a),RailZ);
    }
    static float Smooth(float x)=>Mathf.SmoothStep(0,1,x);
    float Height(float time)=>Seat+(Track-Seat)*Smooth((time-captured-.24f)/1.55f)*(1-Smooth((time-returnAt)/1.3f));

    // The valve acts on every ball near the intake. Only a crossing inside
    // the one-ball bore can trip the sensor. Idle cycles simply keep mixing.
    void Intake(int i,ref Vector3 q,ref Vector3 v){
        float r=new Vector2(q.x,q.z).magnitude;
        if(q.y>-.98f || r>.55f)return;
        if(q.y<Seat && r<.24f){
            q.y=Seat;
            if(v.y<0)v.y*=-.08f;
        }
        if(Open && r<=.027f && q.y< -1.18f){
            carrier=i;
            taken[i]=true;
            captured=clock;
            returnAt=float.PositiveInfinity;
            passage=Passage.Lift;
            settled=0;
            Play(lift,.32f);
        }
    }

    void Wall(int i,Vector3 normal,float penetration,float restitution=.18f,float speed=0){
        if(penetration<=0)return;
        p[i]+=normal*penetration;
        velocity[i]-=normal*speed;
        Contact(i,-1,normal,restitution);
        velocity[i]+=normal*speed;
    }
    void Shaft(int i){
        float h=Height(clock);
        Wall(i,Vector3.up,h-p[i].y,0,(h-Height(clock-Step))/Step);
        Vector3 offset=new Vector3(p[i].x,0,p[i].z);
        Wall(i,-offset.normalized,offset.magnitude-.027f);
        if(h>=Track-.0001f && p[i].y>=Track-.001f)passage=Passage.Bridge;
    }
    void Bridge(int i){
        // A forward air jet carries the sphere off the piston across the tongue.
        velocity[i].z-=Step*7;
        Wall(i,Vector3.up,Track-p[i].y,0);
        Wall(i,Vector3.down,p[i].y-Track-.012f);
        Wall(i,Vector3.left,p[i].x-.019f);
        Wall(i,Vector3.right,-.019f-p[i].x);
        if(p[i].z<=RailZ+.02f){
            passage=Passage.Race;
            returnAt=clock;
        }
    }
    void TrackWalls(int i){
        Vector3 n=new Vector3(p[i].x,p[i].y,0);
        float r=n.magnitude;
        n/=r;
        Wall(i,-n,r-Track);
        Wall(i,n,Track-.018f-r);
        Wall(i,Vector3.forward,RailZ-.029f-p[i].z);
        Wall(i,Vector3.back,p[i].z-RailZ-.024f);
        if(p[i].y<0){
            float sign=(i==carrier?result.Count:result.IndexOf(i+1))==6?1:-1;
            Wall(i,Vector3.right*sign,Stop-sign*p[i].x,.28f);
        }
    }
    bool InRace(int i)=>taken[i] && (i!=carrier || passage==Passage.Race);

    void Deliver(){
        if(carrier<0 && result.Count==0)return;
        for(int i=0;i<49;i++){
            if(!taken[i])continue;
            Vector3 v=velocity[i]+Step*Vector3.down*9.81f;
            if(InRace(i)){
                // Diverter at the crown directs the extra ball to the right.
                if(p[i].y>1.60f)v.x+=Step*(result.Count==6?10:-10);
                v/=1+Step*railDrag*(.29f+.19f*v.magnitude+(p[i].y< -1?1.4f:0));
            }else v/=1+Step*1.8f;
            velocity[i]=v;
            p[i]+=v*Step;
            if(!InRace(i)){
                if(passage==Passage.Lift)Shaft(i);
                else Bridge(i);
            }
        }
        // Keep previous results live so a landing can move the queue.
        for(int pass=0;pass<8;pass++){
            for(int i=0;i<49;i++){
                if(!InRace(i))continue;
                for(int j=i+1;j<49;j++){
                    if(!InRace(j))continue;
                    Vector3 d=p[i]-p[j];
                    if(d.sqrMagnitude>=Diameter*Diameter)continue;
                    Vector3 n=d.normalized;
                    Vector3 shift=n*((Diameter-d.magnitude)*.5f);
                    p[i]+=shift;p[j]-=shift;
                    Contact(i,j,n,.34f);
                }
                TrackWalls(i);
            }
        }
        if(RollingBall==0)return;
        int id=carrier;
        // A momentary zero velocity at the top of a rebound is not a landing.
        bool supported=result.Count==0 || result.Count==6
            ? Mathf.Abs(p[id].x)<=Stop+.004f
            : Vector3.Distance(p[id],p[result[result.Count-1]-1])<=Diameter+.004f;
        settled=supported && p[id].y< -1 && velocity[id].sqrMagnitude<.015f ? settled+Step : 0;
        if(settled<.23f)return;
        result.Add(id+1);
        lastReveal=clock;
        nextPickup=clock+pickupDelay;
        carrier=-1;
        passage=Passage.Intake;
        Play(chime,.38f,result.Count==7?1.5f:1+.059f*(result.Count-1));
    }
}
