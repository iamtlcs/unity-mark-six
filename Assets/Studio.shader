Shader "MarkSix/Stage" {
 Properties {
  _MainTex ("Artwork",2D)="white"{}
  _Tint ("Finish",Color)=(1,1,1,1)
  _Mode ("Surface",Float)=0
  _Metal ("Polish",Float)=0
  _Index ("Ball",Float)=1
  _Write ("Depth",Float)=1
 }
 SubShader {
  Pass {
   ZWrite [_Write]
   Blend SrcAlpha OneMinusSrcAlpha
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.5
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float4 _Tint;
   float4 _Centers[49];
   float _Valve;
   float _Mode,_Metal,_Index;
   struct Input {float4 vertex:POSITION; float3 normal:NORMAL;};
   struct Data {float4 pos:SV_POSITION; float3 p:TEXCOORD0; float3 n:TEXCOORD1; float3 local:TEXCOORD2; float ao:TEXCOORD3;};
   Data vert(Input i) {
    Data o;
    o.pos=UnityObjectToClipPos(i.vertex);
    o.p=mul(unity_ObjectToWorld,i.vertex).xyz;
    o.n=UnityObjectToWorldNormal(i.normal);
    o.local=i.vertex.xyz;
    o.ao=1;
    if(_Mode==4){
     // Nearby balls occlude the diffuse studio wash near points of contact.
     float shadow=0;
     [loop] for(int j=0;j<49;j++){
      float3 delta=_Centers[j].xyz-o.p;
      float weight=saturate(dot(delta,o.n)*6);
      shadow+=weight*saturate((.083-dot(delta,delta))*14.5);
     }
     o.ao=max(.53,1-.33*shadow);
    }
    return o;
   }
   float rect(float2 p,float2 h,float softness) {
    float2 a=1-smoothstep(h-softness,h+softness,abs(p));
    return a.x*a.y;
   }
   // Virtual overhead grids, key, side softboxes and the strip lights around the set.
   float cards(float3 r) {
    float2 uv=r.xy/max(.001,-r.z);
    float left=rect(uv-float2(-.91,.65),float2(.42,.21),.028);
    float right=rect(uv-float2(1.15,.19),float2(.16,.65),.02);
    float2 top=r.xz/max(.001,r.y);
    float ceiling=rect(top,float2(1.8,.61),.04);
    return left*(.84+.16*smoothstep(.03,.09,abs(frac(uv.x*5)-.5)))+
     .77*right+ceiling*(.42+.53*smoothstep(.04,.14,abs(frac(top.x*1.7)-.5)))+
     .6*rect(r.yz-float2(.21,.52),float2(.5,.065),.015);
   }
   float3 environment(float3 r) {
    float3 c=lerp(float3(.17,.18,.23),float3(.91,.85,.72),smoothstep(-.24,.48,r.y));
    c+=.52*exp(-abs(r.y+.38)*8);
    c*=.68+.33*sin(9*r.x+3*r.z)+.14*sin(18*r.x);
    c+=float3(.64,.71,.94)*exp(-abs(r.y+.13)*55);
    c+=float3(.65,.09,.14)*exp(-abs(r.y+.62)*28);
    return c+cards(r)*.83;
   }
   float3 ball(float3 local) {
    float3 u=normalize(local),b=abs(u);
    float2 q=b.z>=max(b.x,b.y)?u.xy/b.z:(b.x>=b.y?float2(u.z,u.y)/b.x:u.xz/b.y);
    if(b.z>=max(b.x,b.y)&&u.z>0)q.x=-q.x;
    if(b.x>max(b.z,b.y)&&u.x<0)q.x=-q.x;
    if(b.y>max(b.x,b.z)&&u.y<0)q.y=-q.y;
    float2 d=abs(q)-float2(.36,.273);
    float edge=length(max(d,0))+min(max(d.x,d.y),0)-.225;
    float aa=clamp(fwidth(edge),.004,.09);
    float2 uv=(float2(fmod(_Index-1,8),7-floor((_Index-1)/8))+.5+clamp(q*.88,-.495,.495))/8;
    float ink=tex2D(_MainTex,uv).r;
    float3 c=lerp(_Tint.rgb,float3(.99,.985,.965),1-smoothstep(-aa,aa,edge));
    return c*lerp(.047,1,max(ink,smoothstep(-.04,0,edge)));
   }
   float4 frag(Data i):SV_Target {
    float3 p=i.p,n=normalize(i.n),v=normalize(_WorldSpaceCameraPos-p),r=reflect(-v,n);
    float rim=pow(1-saturate(dot(n,v)),3);
    float3 key=normalize(float3(-.45,.84,-.52));
    float diff=dot(n,key);
    float spec=pow(saturate(dot(r,key)),86);
    float soft=cards(r);
    float3 color=_Tint.rgb;
    if(_Mode==1){
     float x=atan2(p.x,p.z+4.9)*8.85;
     float y=p.y;
     float2 uv=float2(x,y)/float2(5.6,2.8)+float2(.24,.20);
     float emboss=tex2D(_MainTex,uv).r-.5;
     float d=frac(x/1.338+.5)-.5;
     float spot=exp(-d*d*(4+10*saturate(y/4)))*exp(-abs(3.42-y)*.83);
     float3 base=lerp(float3(.53,.48,.51),float3(.98,.884,.694),smoothstep(-2,2.9,y)*.62+.22*cos(.93*x));
     base+=float3(.38,.337,.23)*spot+emboss*.85;
     base+=float3(.015,.10,.51)*exp(-abs(y+1.7)*2.3);
     base-=.086*exp(-.4*x*x)*exp(-y*y*.36);
     return float4(base,1);
    }
    if(_Mode==2){
     float2 q=p.xy-float2(-3.94,.15);
     float g=tex2D(_MainTex,q/2.47+.5).r;
     return float4(float3(.038,.049,.072)+.04*saturate(q.y+.25)+g*float3(.95,1,1.14),1);
    }
    if(_Mode==3){
     float rad=length(p.xz);
     float3 c=lerp(float3(.31,.30,.36),float3(.91,.836,.713),smoothstep(1.28,2.4,rad));
     c+=float3(.2,.13,.08)*cos(3*p.x)*.43+float3(.05,.12,.3)*smoothstep(2,4,p.z);
     return float4(c,1);
    }
    if(_Mode==4){
     color=ball(i.local);
     float shade=.77+.31*diff+.10*n.y;
     float3 c=color*max(.33,shade)+.23*pow(saturate(n.y),5);
     c=c*i.ao+spec*.7+rim*float3(.15,.19,.23)+soft*.21;
     c+=float3(.03,.08,.17)*saturate(n.x-.25);
     return float4(c,1);
    }
    if(_Mode==5){
     if(length(p.xz)<.18 && p.y<0)clip(p.y+1.38-.39*_Valve);
     float f=.045+rim*.68;
     float3 c=lerp(float3(.68,.82,.92),environment(r),saturate(.28+rim))+soft*.8+spec;
     return float4(c,saturate((f+soft*.52+spec*.57)*_Tint.a));
    }
    if(_Mode==6)return float4(color,1);
    // Only the raised shaft shows through the clear fixed guide. The cap stays silver.
    if(_Mode==8){
     float cap=smoothstep(-1.414,-1.398,i.local.y);
     float shaft=smoothstep(-1.40,-1.35,p.y)*(1-cap);
     float3 steel=lerp(float3(.63,.67,.73),environment(r),.57);
     return float4(lerp(steel,color*(.84+.31*diff)+soft*.18,shaft)+spec*.35,1);
    }
    float3 albedo=color*(.79+.29*diff+.08*n.y);
    float3 c=lerp(albedo,environment(r)*color*1.26,_Metal)+spec*.48+soft*.1+rim*.095;
    if(_Mode==9){
     // The white race is lit from above. Darken only where a ball touches it.
     float d2=.1;
     [loop] for(int k=0;k<49;k++){
      float3 d=_Centers[k].xyz-p;
      d2=min(d2,dot(d,d));
     }
     float contact=exp(-max(0,d2-.122*.122)*165);
     c=min(c,.94)*float3(.986,.99,1)*(1-.54*contact);
    }
    if(_Mode==7){
     c=lerp(c,color*(.72+.21*sin(7*r.x+2*r.z)+.09*sin(16*r.x)),.67);
     c+=float3(.24,.018,.036)*exp(-abs(p.y+2)*7)*saturate((-p.y-1.95)*6);
     c+=float3(.06,.092,.18)*exp(-abs(p.y+3.36)*2);
     c*=1-.52*exp(-abs(p.y+2.1)*6);
    }
    return float4(c,1);
   }
   ENDCG
  }
 }
}
