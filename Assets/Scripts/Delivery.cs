using UnityEngine;

public partial class DrawMachine
{
    const float Release=2.45f, RailZ=-.746f, DividerHalfWidth=.0145f;
    float railAngle,railSpeed,stopAngle,railSide;
    bool struck;
    public int RollingBall => carrier>=0 && phase>=Release?carrier+1:0;
    public float RemainingArc => (stopAngle-railAngle)*Track;

    // The first sphere touches the divider. The rest are one diameter apart by chord.
    static float EndAngle(int index) => Mathf.PI-Mathf.Asin((Radius+DividerHalfWidth)/Track)
        -(index==6?0:index)*2*Mathf.Asin(Radius/Track);
    static Vector3 RailPosition(float side,float angle) =>
        new Vector3(side*Track*Mathf.Sin(angle),Track*Mathf.Cos(angle),RailZ);
    public static Vector3 Slot(int index)=>RailPosition(index==6?1:-1,EndAngle(index));

    void Capture()
    {
        float best=float.MaxValue;
        Vector3 socket=Vector3.down*1.255f;
        for(int i=0;i<49;i++){
            float score=(p[i]-socket).sqrMagnitude;
            if(!taken[i] && score<best){best=score;carrier=i;}
        }
        taken[carrier]=true;
        origin=p[carrier];
        initial=rotation[carrier];
        railSide=result.Count==6?1:-1;
        stopAngle=EndAngle(result.Count);
        railAngle=0;
        railSpeed=1.1f; // The gate nudges the ball off the crown.
        struck=false;
        Play(lift,.32f);
    }

    static float Smooth(float x)=>Mathf.SmoothStep(0,1,x);
    static float LiftY(float t)=>Mathf.Lerp(-1.255f,Track,Smooth((t-.34f)/1.48f));

    // Roll on the inside of the outer rim. Align the number during the guided lift
    // so the continuous roll finishes upright, even after a rebound.
    Quaternion RailRotation(float angle) =>
        Quaternion.AngleAxis(railSide*(angle-stopAngle)*Track/Radius*Mathf.Rad2Deg,Vector3.forward);
    void Deliver()
    {
        int id=carrier,index=result.Count;
        float t=phase;
        if(t<.34f){
            p[id]=Vector3.Lerp(origin,Vector3.down*1.255f,Smooth(t/.34f));
            return;
        }
        if(t<Release){
            float z=RailZ*Smooth((t-1.82f)/(Release-1.82f));
            p[id]=new Vector3(0,LiftY(t),z);
            Quaternion feed=Quaternion.AngleAxis((z-RailZ)/Radius*Mathf.Rad2Deg,Vector3.right);
            rotation[id]=Quaternion.Slerp(initial,feed*RailRotation(0),Smooth((t-.34f)/1.48f));
            return;
        }

        // Tangential gravity for a rolling solid sphere, with speed-dependent losses.
        float acceleration=(5f/7)*9.81f*Mathf.Sin(railAngle)
                           -(.26f+.24f*Mathf.Abs(railSpeed))*railSpeed;
        railSpeed+=acceleration*Step;
        railAngle+=railSpeed*Step/Track;
        if(railAngle>=stopAngle){
            railAngle=stopAngle;
            if(!struck){
                Play(latch,.41f);
                struck=true;
            }
            // A soft stop returns less energy than another ball. Suppress tiny bounces.
            railSpeed=railSpeed<.58f?0:-railSpeed*(index==0 || index==6 ? .09f : .132f);
        }
        p[id]=RailPosition(railSide,railAngle);
        rotation[id]=RailRotation(railAngle);
        if(railAngle==stopAngle && railSpeed==0){
            result.Add(id+1);
            lastReveal=clock;
            carrier=-1;
            Play(chime,.38f,index==6?1.5f:1+.059f*index);
        }
    }
}
