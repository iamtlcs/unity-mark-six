using UnityEngine;

public partial class DrawMachine
{
    public enum Shot { Director, Studio, Chamber, Overhead, Rail, Orbit, Rack }
    public Shot cameraMode;
    float yaw, tilt=6, distance=8;
    readonly string[] names={"Director","Studio","Chamber","Overhead","Rail","Orbit","Rack"};
    void FrameCamera()
    {
        Shot view=cameraMode;
        int index=carrier>=0?result.Count:Mathf.Max(0,result.Count-1);
        float since=clock-lastReveal;
        if(view==Shot.Director){
            if(clock<0)view=Shot.Rack;
            else if(clock<1.62f || finished || (result.Count==7 && since>=1.91f))view=Shot.Studio;
            else if(since<1.91f || (RollingBall!=0 && RemainingArc<1.25f)) view=Shot.Rail;
            else if(result.Count<7 && phase> -1.35f && phase<1.05f) view=Shot.Overhead;
            else view=Shot.Chamber;
        }
        Vector3 focus=Vector3.zero, eye;
        float height;
        switch(view){
            case Shot.Rack:
                focus=new Vector3(0,2.53f,.46f);
                eye=new Vector3(0,5.5f,-6.1f);
                height=3.08f;break;
            case Shot.Studio:
                focus=new Vector3(-.94f,.22f,0);
                eye=new Vector3(-2.65f+.35f*Mathf.Sin(clock*.34f),1.08f,-11);
                height=8.52f;break;
            case Shot.Chamber:
                eye=new Vector3(.88f*Mathf.Sin(clock*.7f),.58f,-8.45f);
                height=4.79f;
                focus=Vector3.up*-.125f; break;
            case Shot.Overhead:
                eye=new Vector3(0,4.6f,-.18f);
                focus=Vector3.down*.77f;
                height=2.96f; break;
            case Shot.Rail:
                focus=cameraMode==Shot.Director?Slot(index):new Vector3(-.47f,-1.36f,-.75f);
                focus.y+=.09f;
                eye=focus+new Vector3(.54f,.87f,-3.65f);
                height=cameraMode==Shot.Director?1.08f:1.79f;break;
            default:
                eye=Quaternion.Euler(tilt,yaw,0)*Vector3.back*distance;
                height=distance*.607f; break;
        }
        lens.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(focus-eye,Vector3.up));
        float aspect=lens.aspect;
        // The in-drum view looks through the rack and race at the pickup.
        lens.cullingMask=view==Shot.Overhead?~(1<<8):~0;
        float scale=view==Shot.Studio?1.42f:1.05f;
        lens.fieldOfView=Mathf.Clamp(2*Mathf.Atan(.5f*height*Mathf.Max(1,scale/aspect)/Vector3.Distance(eye,focus))*Mathf.Rad2Deg,10,108);
    }
    void Toggle()
    {
        if(finished){ResetDraw(seed);return;}
        if(!running){StartDraw();return;}
        paused=!paused;
        if(theme){
            if(paused)theme.Pause();
            else {theme.UnPause();if(!theme.isPlaying)theme.Play();}
        }
        foreach(var source in new[]{blower,mechanisms,impacts}){
            if(paused)source.Pause(); else source.UnPause();
        }
    }
    void Sound()
    {
        muted=!muted;
        if(theme)theme.mute=muted;
        blower.mute=impacts.mute=mechanisms.mute=muted;
    }
    void Controls()
    {
        if(Input.GetKeyDown(KeyCode.Escape)){
            if(page!=Page.Closed)ShowPage(Page.Closed);else if(!Application.isEditor && Application.platform!=RuntimePlatform.WebGLPlayer)Application.Quit();
            return;
        }
        if(editing && !hide)return;
        if(Input.GetKeyDown(KeyCode.F2)){hide=false;ShowPage(page==Page.Tune?Page.Closed:Page.Tune);}
        if(Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.Return)) Toggle();
        if(Input.GetKeyDown(KeyCode.R)) ResetDraw(seed);
        if(Input.GetKeyDown(KeyCode.C)) NextCamera();
        if(Input.GetKeyDown(KeyCode.M)) Sound();
        if(Input.GetKeyDown(KeyCode.H)) hide=!hide;

        for(int i=0;i<names.Length;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)))cameraMode=(Shot)i;
        if(!hide && page!=Page.Closed)return;
        float wheel=Input.mouseScrollDelta.y;
        if(Input.GetMouseButton(1) || wheel!=0){
            cameraMode=Shot.Orbit;
            if(Input.GetMouseButton(1)){
                yaw+=Input.GetAxisRaw("Mouse X")*3;
                tilt=Mathf.Clamp(tilt-Input.GetAxisRaw("Mouse Y")*3,-28,84);
            }
            distance=Mathf.Clamp(distance-wheel*.54f,3.1f,14);
        }
    }
    void NextCamera(){cameraMode=(Shot)(((int)cameraMode+1)%names.Length);}
    static Color Hex(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}
    static readonly Color Dark=Hex("121823F5"), Gold=Hex("F6CA81"), Light=Hex("F5F7FF"), Faint=Hex("B8C0CF");
    public static Color Paint(int number)
    {
        switch(number){
            case 1:case 2:case 7:case 8:case 12:case 13:case 18:case 19:case 23:case 24:case 29:case 30:case 34:case 35:case 40:case 45:case 46:return Hex("E72B40");
            case 5:case 6:case 11:case 16:case 17:case 21:case 22:case 27:case 28:case 32:case 33:case 38:case 39:case 43:case 44:case 49:return Hex("1DB772");
            default:return Hex("249DE3");
        }
    }
    GUIStyle type;
    void Text(Rect r,string s,int size,Color color,bool bold=true)
    {
        bool useHK=zh || s=="繁中";
        type.font=useHK?hkFont:null;
        type.fontSize=size;
        type.fontStyle=bold && !useHK?FontStyle.Bold:FontStyle.Normal;
        type.normal.textColor=color;
        GUI.Label(r,s,type);
    }
    void Tile(Rect r,Color color,float radius=10)
    {
        GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius);
    }
    bool Button(Rect r,string name,bool primary=false)
    {
        bool hot=r.Contains(Event.current.mousePosition);
        Tile(r,primary?(hot?Color.white:Gold):hot?Hex("49576A"):Hex("2A3241"),9);
        Text(r,name,16,primary?Dark:Light);
        return GUI.Button(r,GUIContent.none,GUIStyle.none);
    }
    void OnGUI()
    {
        if(hide || testing)return;
        if(type==null)type=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,padding=new RectOffset()};
        float scale=Mathf.Min(Screen.height/810f,Screen.width/1170f);
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        float x=Screen.width/scale/2,y=Screen.height/scale-96;
        Desk(x);
        MusicCredit(x+547,y);
        Tile(new Rect(x-547,y,1094,72),Dark,18);
        string status=finished?T("COMPLETE","攪珠完畢"):paused?T("PAUSED","已暫停"):!running?T("READY","準備就緒"):clock<0?T("LOADED","已裝球"):clock<1.62f?T("LOADING","放球中"):carrier<0?(result.Count<7?T("MIXING","攪珠中"):T("FINISHING","即將完成")):RollingBall==0?T("LIFTING","升球中"):T("ROLLING","滾動中");
        Text(new Rect(x-543,y+9,124,28),T("MARK SIX","六合彩"),19,Light);
        Text(new Rect(x-543,y+36,124,24),status,12,Gold);
        Tile(new Rect(x-415,y+16,1,40),Hex("4E5664"),0);
        for(int i=0;i<7;i++){
            bool extra=i==6,drawn=i<result.Count;
            float cx=x-370+55*i+(extra?26:0);
            if(extra) Text(new Rect(cx-49,y,25,72),"+",21,Gold);
            float r=22+(drawn && i==result.Count-1?Mathf.Max(0,1-(clock-lastReveal)*3)*4:0);
            Tile(new Rect(cx-r,y+36-r,2*r,2*r),extra?Gold:drawn?Paint(result[i]):Hex("4E5767"),r);
            float q=r-(drawn?4:1.5f);
            Tile(new Rect(cx-q,y+36-q,2*q,2*q),drawn?Light:Dark,q);
            Text(new Rect(cx-22,y,44,72),drawn?result[i].ToString():extra?T("EX","特"):"–",drawn?22:extra?13:19,drawn?Dark:extra?Gold:Faint);
        }
        if(Button(new Rect(x+35,y+14,130,44),!running?(finished?T("New round","新一期"):T("Start draw","開始攪珠")):paused?T("Resume","繼續"):T("Pause","暫停"),true))Toggle();
        if(Button(new Rect(x+175,y+14,75,44),T("Reset","重設")))ResetDraw(seed);
        if(Button(new Rect(x+260,y+14,115,44),(zh?shots:names)[(int)cameraMode]))NextCamera();
        if(Button(new Rect(x+385,y+14,57,44),speed+"×"))speed=speed==1?2:speed==2?4:1;
        if(Button(new Rect(x+452,y+14,80,44),muted?T("Unmute","有聲"):T("Mute","靜音")))Sound();
        GUI.matrix=Matrix4x4.identity;
    }
}
