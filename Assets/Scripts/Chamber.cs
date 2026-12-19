using UnityEngine;

public partial class DrawMachine
{
    const float Column=.16f+Radius, Diameter=2*Radius;
    readonly Vector3[] blast=new Vector3[49];
    readonly float[] pulseAge=new float[49];
    const float PulseDuration=.17f;

#if UNITY_EDITOR
    // Isolate three touching balls bridging the empty seat. Keep the rack closed.
    public float TestBlockedSeat(int key){
        ResetDraw(key,true);
        nextPickup=-4; // Negative simulation time keeps the rack gate closed.
        wind=throat=1;
        for(int i=0;i<3;i++){
            float a=key*.47f+i*2*Mathf.PI/3;
            inside[i]=true;
            p[i]=Vector3.up*Seat+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*(Diameter/Mathf.Sqrt(3));
        }
        for(int tick=0;tick<480;tick++){
            phase=tick*Step;
            clock=nextPickup+phase;
            Mix();
            if(carrier>=0)return phase;
        }
        return float.PositiveInfinity;
    }
#endif

    float blockedTime;
    Vector3 ClearSeat(){
        if(!Open){blockedTime=0;return Vector3.zero;}
        int count=0;
        for(int i=0;i<p.Length;i++){
            if(inside[i] && !taken[i] && p[i].y< -1.12f &&
                p[i].x*p[i].x+p[i].z*p[i].z<.29f*.29f)count++;
        }
        // Finish a short pulse even as the cluster begins to separate.
        if(count<2 && blockedTime<.38f)blockedTime=0;
        else blockedTime+=Step;
        if(blockedTime<.38f)return Vector3.zero;
        float t=(blockedTime-.38f)/.15f;
        if(t>=1){blockedTime=0;return Vector3.zero;}
        float a=(clock-blockedTime)*4.5f;
        return new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*Mathf.Sin(Mathf.PI*t);
    }

    void Mix()
    {
        Vector3 jet=ClearSeat();
        for(int i=0;i<49;i++){
            if(taken[i]) continue;
            if(!inside[i]){
                // The rearward sliding gate supports each stack until its
                // leading edge clears the bottom sphere.
                if(GateTravel<.145f+Radius)continue;
                velocity[i].y-=Step*9.81f;
                p[i]+=velocity[i]*Step;
                if(p[i].sqrMagnitude<=Limit*Limit) inside[i]=true;
                continue;
            }

            Vector3 q=p[i],v=velocity[i];
            Vector3 radial=new Vector3(q.x,0,q.z).normalized;
            Vector3 tangent=new Vector3(-radial.z,0,radial.x);
            // A burst has a finite rise and fall. Never replace a falling ball's velocity.
            float suction=Open?Smooth((-q.y-.68f)/.38f)*Smooth((.91f-new Vector2(q.x,q.z).magnitude)/.52f):0;
            // Lift the downstream side of a bridge while the opposite side
            // rolls across the seat. The jet acts on positions, never IDs.
            if(jet.sqrMagnitude>0 && suction>0){
                float side=Smooth(.5f+Vector3.Dot(radial,jet));
                v+=Step*suction*jetStrength*(jet*24+Vector3.up*(side*jet.magnitude*51));
                suction*=1-side*jet.magnitude*Mathf.Min(1,jetStrength);
            }
            // Keep the longer blower cycle as a fallback.
            if(Open && phase>2 && Mathf.Repeat(phase-2,2)<.32f)suction=0;
            float pressure=wind*airPressure*(1-suction);
            v-=Step*suction*(radial*suctionStrength+v*8);
            if(pulseAge[i]>=PulseDuration && pressure>0 && q.y<-.86f && v.y<1 &&
               random.NextDouble()<Step*17*pressure){
                pulseAge[i]=0;
                blast[i]=Vector3.up*Range(55,104)-radial*Range(6,30)+tangent*Range(-17,28);
            }
            float envelope=0;
            if(pulseAge[i]<PulseDuration){
                envelope=Mathf.Sin(Mathf.PI*pulseAge[i]/PulseDuration);
                pulseAge[i]+=Step;
            }
            Vector3 flow=tangent*(3.8f+1.8f*Mathf.Sin(clock*3+q.y*4))-radial*3.2f;
            v+=Step*(Vector3.down*9.81f+pressure*(flow+envelope*blast[i]));
            float drag=.24f+.044f*v.magnitude+2.6f*(1-wind);
            velocity[i]=Vector3.ClampMagnitude(v/(1+drag*Step),10);
            p[i]+=velocity[i]*Step;
            spin[i]*=Mathf.Exp(-Step*(.5f+4*(1-wind)));
        }

        // Recheck the shell after pair correction, especially under the weight of a pile.
        int passes=wind<.25f?5:2;
        for(int pass=0;pass<passes;pass++){
            for(int i=0;i<49;i++){
                if(!inside[i] || taken[i]) continue;
                for(int j=i+1;j<49;j++){
                    if(!inside[j] || taken[j])continue;
                    Vector3 d=p[i]-p[j];
                    float d2=d.sqrMagnitude;
                    if(d2>=Diameter*Diameter)continue;
                    float length=Mathf.Sqrt(d2);
                    Vector3 n=length>1e-6f?d/length:Vector3.right;
                    Vector3 shift=n*((Diameter-length)*.5f);
                    p[i]+=shift; p[j]-=shift;
                    Contact(i,j,n);
                }
            }
            for(int i=0;i<49;i++){
                if(!inside[i] || taken[i])continue;
                Vector3 q=p[i];
                if(q.sqrMagnitude>Limit*Limit){
                    Vector3 outward=q.normalized;
                    q=outward*Limit;
                    Contact(i,-1,-outward);
                }
                Vector3 axisOffset=new Vector3(q.x,0,q.z);
                float exclusion=Column*(1-throat*Smooth((-q.y-.91f)/.23f));
                if(axisOffset.sqrMagnitude<exclusion*exclusion){
                    Vector3 n=axisOffset.sqrMagnitude>1e-10f?axisOffset.normalized:Vector3.right;
                    q=n*exclusion+Vector3.up*q.y;
                    Contact(i,-1,n);
                }
                if(throat>0 && carrier>=0){
                    Vector3 d=q-p[carrier];
                    if(d.sqrMagnitude<Diameter*Diameter){
                        q=p[carrier]+d.normalized*Diameter;
                        Contact(i,-1,d.normalized);
                    }
                }
                if(throat>0) Intake(i,ref q,ref velocity[i]);
                p[i]=q;
            }
        }
        for(int i=0;i<49;i++){
            if(!inside[i])continue;
            if(taken[i])spin[i]*=Mathf.Exp(-Step*(p[i].y< -1?3:.5f));
            float rate=spin[i].magnitude;
            if(rate>1e-4f)
                rotation[i]=Quaternion.AngleAxis(rate*Step*Mathf.Rad2Deg,spin[i]/rate)*rotation[i];
        }
        if(impact>1.7f && clock>nextSound){
            int k=(int)(clock*155)%4;
            float pitch=.83f+.31f*Mathf.Repeat(clock*29,1);
            float level=Mathf.Min(.29f,.023f*impact);
            SoundCue?.Invoke(clicks[k],level,pitch);
            if(!testing){
                impacts.pitch=pitch;
                impacts.PlayOneShot(clicks[k],level);
            }
            nextSound=clock+.022f+.026f*Mathf.Repeat(clock*47,1);
            impact=0;
        }
    }

    // n points toward i. A negative j is a stationary surface. Unit mass, I=2mr²/5.
    void Contact(int i,int j,Vector3 n,float bounce=-1)
    {
        bool pair=j>=0;
        Vector3 relative=pair?velocity[i]-velocity[j]:velocity[i];
        float approach=-Vector3.Dot(relative,n);
        if(approach<=0)return;
        float restitution=approach<.45f?0:bounce>=0?bounce:(pair ? .78f : .72f)*(.36f+.64f*wind);
        float impulse=approach*(1+restitution)*(pair ? .5f : 1);
        Vector3 omega=pair?spin[i]+spin[j]:spin[i];
        Vector3 slip=relative+approach*n-Radius*Vector3.Cross(omega,n);
        float frictionCoefficient=pair ? .25f : .22f;
        Vector3 friction=Vector3.ClampMagnitude(-slip/(pair?7f:3.5f),frictionCoefficient*impulse);
        Vector3 change=n*impulse+friction;
        Vector3 torque=Vector3.Cross(friction,n)*(2.5f/Radius);
        velocity[i]+=change;
        spin[i]+=torque;
        if(pair){
            velocity[j]-=change;
            spin[j]+=torque;
        }
        if(taken[i] && approach>1.2f && (pair || p[i].y< -1))Play(latch,.09f*approach);
        impact=Mathf.Max(impact,approach);
    }
}
