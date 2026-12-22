using UnityEngine;

public partial class DrawMachine
{
    bool zh;
    Font hkFont;
    static readonly string[] shots={"自動切換","攪珠室","攪珠機","俯視","軌道","環繞","排球架"};
    static readonly string[] stages={"吸球","升球","送球","滾動"};
    const string LanguageKey="MarkSix.zhHK";
    string T(string en,string hk)=>zh?hk:en;

#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern int WebLanguage(int choice);
#endif
    void LoadLanguage(){
        hkFont=Resources.Load<Font>("MarkSixHK");
#if UNITY_WEBGL && !UNITY_EDITOR
        zh=WebLanguage(-1)==1;
#else
        zh=PlayerPrefs.GetInt(LanguageKey,1)==1;
#endif
    }
    void SwitchLanguage(){
        zh=!zh;
#if UNITY_WEBGL && !UNITY_EDITOR
        WebLanguage(zh?1:0);
#else
        PlayerPrefs.SetInt(LanguageKey,zh?1:0);
        PlayerPrefs.Save();
#endif
    }
}
