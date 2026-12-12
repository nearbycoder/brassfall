using UnityEngine;

namespace Brassfall
{
    public partial class Session
    {
        float master,musicVolume,effectsVolume,uiVolume;
        int tab;
        static readonly string[] tabs={"Audio","Controls"};
        float left=>mid-120;
        void LoadOptions()
        {
            master=PlayerPrefs.GetFloat("master",.8f);
            musicVolume=PlayerPrefs.GetFloat("music",.52f);
            effectsVolume=PlayerPrefs.GetFloat("effects",.8f);
            uiVolume=PlayerPrefs.GetFloat("interface",.68f);
        }
        void StoreOptions()
        {
            PlayerPrefs.SetFloat("master",master);
            PlayerPrefs.SetFloat("music",musicVolume);
            PlayerPrefs.SetFloat("effects",effectsVolume);
            PlayerPrefs.SetFloat("interface",uiVolume);
            PlayerPrefs.SetInt("sound",audioOn?1:0);
            PlayerPrefs.SetInt("motion",motion?1:0);
            PlayerPrefs.SetInt("automatic",auto?1:0);
            PlayerPrefs.SetInt("point",pointMode?1:0);
            PlayerPrefs.SetFloat("sensitivity",sensitivity);
            PlayerPrefs.Save();
        }
        void Row(int i,string name)
        {
            float y=144+i*57;
            Txt(left,y,226,54,name,19,Paper,body);
            Box(left,y+55,519,1,Metal);
        }
        void Switch(int i,string name,ref bool value)
        {
            Row(i,name);float y=144+i*57;
            var area=new Rect(left,y,520,55);
            if(Press(area))value=!value;
            Right(left+442,y,86,54,value?"ON":"OFF",17,value?Teal:Pale);
            Box(left+455,y+18,57,19,value?Art.Hex("496f63"):Rule);
            Box(left+(value?486:456),y+14,25,27,value?Teal:Pale);
        }
        void Slide(int i,string name,ref float value,float low=0,float high=1,string suffix="%")
        {
            Row(i,name);float y=144+i*57,x=left+225,span=211;
            var area=new Rect(x-13,y,span+26,54);
            var ev=UnityEngine.Event.current;
            int id=GUIUtility.GetControlID(FocusType.Passive,area);
            if(ev.type==EventType.MouseDown && area.Contains(ev.mousePosition))GUIUtility.hotControl=id;
            if(GUIUtility.hotControl==id)
            {
                if(ev.type==EventType.MouseDrag || ev.type==EventType.MouseDown){
                    value=Mathf.Lerp(low,high,(ev.mousePosition.x-x)/span);
                    ev.Use();
                }
                if(ev.type==EventType.MouseUp){GUIUtility.hotControl=0;ev.Use();}
            }
            float f=Mathf.InverseLerp(low,high,value);
            for(int j=0;j<=20;j++)Box(x+span*j/20f,y+11,1,j%5==0?6:3,Rule);
            Bar(x,y+25,span,5,f,Brass);
            Box(x+f*span-6,y+16,13,23,Hot(area)?Brass:Paper);
            Box(x+f*span,y+21,1,13,Ink);
            string number=suffix=="%"?Mathf.RoundToInt(value*100)+"%":value.ToString("0.00")+suffix;
            Right(left+516,y,78,54,number,18,Brass);
        }
        bool Choose(int i,string name,ref int index,string[] options)
        {
            Row(i,name);float y=144+i*57;
            bool prev=Press(new Rect(left+211,y,65,54));
            bool next=Press(new Rect(left+276,y,244,54));
            if(prev||next)index=(index+options.Length+(prev?-1:1))%options.Length;
            Center(left+242,y,52,54,"<",24,Brass);
            Center(left+366,y,187,54,options[index],18,Ivory);
            Center(left+491,y,51,54,">",24,Brass);
            return prev||next;
        }
        void Settings()
        {
            Panel(900,638);
            float x=mid-403;
            Txt(x,67,257,58,"SETTINGS",43,Paper,titleFont);
            Right(mid+401,76,365,43,"BLACK IRON    /    "+tabs[tab].ToUpper(),18,Brass);
            Box(x,132,805,2,Rule);
            for(int i=0;i<tabs.Length;i++)
            {
                float y=155+i*64;
                var area=new Rect(x-7,y,245,58);
                if(Press(area))tab=i;
                if(tab==i || Hot(area))Print(ribbon,x-7,y,245,58,tab==i?Brass:Metal);
                Txt(x+10,y,42,58,"0"+(i+1),16,tab==i?Ink:Pale);
                Txt(x+54,y,176,58,tabs[i].ToUpper(),22,tab==i?Ink:Paper);
            }
            if(tab==0)
            {
                Slide(0,"Master",ref master);
                Slide(1,"Music",ref musicVolume);
                Slide(2,"Sound effects",ref effectsVolume);
                Slide(3,"Interface",ref uiVolume);
                Switch(4,"Sound enabled",ref audioOn);
                Txt(left,453,512,63,"Levels are saved on this device.",18,Pale,body);
            }
            else
            {
                if(!mobile)Switch(0,"Cursor aim",ref pointMode);
                Slide(1,"Look speed",ref sensitivity,.3f,3f,"x");
                Switch(2,"Auto overdrive",ref auto);
                Switch(3,"Camera kick",ref motion);
            }
            if(Button(mid+167,581,237,58,"DONE",true))Show(back);
        }
    }
}
