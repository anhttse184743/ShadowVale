using UnityEngine;
namespace ShadowVale.Map01
{
    /// <summary>Non-interactive notification cards shared by both maps. All coordinates follow the caller's HUD scale.</summary>
    public static class HudNotice
    {
        public enum Tone { Info,Success,Warning,Danger }
        static GUIStyle surface,title,body,key,small;
        public static Color Accent(Tone tone)=>tone==Tone.Success?new Color(.58f,.78f,.49f):tone==Tone.Danger?new Color(.96f,.42f,.32f):tone==Tone.Warning?new Color(.92f,.71f,.35f):new Color(.78f,.78f,.58f);
        static void Styles()
        {
            if(surface!=null)return;
            const int n=48;var texture=new Texture2D(n,n,TextureFormat.RGBA32,false){name="HUD notification rounded mask",hideFlags=HideFlags.HideAndDontSave,wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){var q=new Vector2(Mathf.Abs(x+.5f-n/2f)-13,Mathf.Abs(y+.5f-n/2f)-13);float d=new Vector2(Mathf.Max(q.x,0),Mathf.Max(q.y,0)).magnitude+Mathf.Min(Mathf.Max(q.x,q.y),0)-10;pixels[y*n+x]=new Color(1,1,1,Mathf.Clamp01(.5f-d));}
            texture.SetPixels(pixels);texture.Apply();surface=new GUIStyle{border=new RectOffset(12,12,12,12),normal={background=texture}};
            var font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            title=new GUIStyle{font=font,fontSize=14,fontStyle=FontStyle.Bold,clipping=TextClipping.Clip,normal={textColor=Color.white}};
            body=new GUIStyle{font=font,fontSize=19,wordWrap=true,richText=false,normal={textColor=new Color(.94f,.93f,.87f)}};
            key=new GUIStyle{font=font,fontSize=15,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,normal={textColor=new Color(.96f,.88f,.64f)}};
            small=new GUIStyle(body){fontSize=16};
        }
        public static float Height(float width,string text,bool progress=false)
        {Styles();return Mathf.Max(82,49+body.CalcHeight(new GUIContent(text??""),Mathf.Max(80,width-91)))+(progress?12:0);}
        public static void Surface(Rect rect,Color color)
        {
            Styles();var old=GUI.color;GUI.color=new Color(0,0,0,old.a*.28f);GUI.Box(new Rect(rect.x,rect.y+3,rect.width,rect.height),GUIContent.none,surface);
            GUI.color=new Color(color.r,color.g,color.b,color.a*old.a);GUI.Box(rect,GUIContent.none,surface);GUI.color=old;
        }
        static void Fill(Rect r,Color color){var old=GUI.color;GUI.color=new Color(color.r,color.g,color.b,color.a*old.a);GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
        static void Stroke(Vector2 a,Vector2 b,Color color,float thickness=2)
        {var old=GUI.matrix;float angle=Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg;GUI.matrix=old*Matrix4x4.TRS(a,Quaternion.Euler(0,0,angle),Vector3.one);Fill(new Rect(0,-thickness/2,Vector2.Distance(a,b),thickness),color);GUI.matrix=old;}
        static void Icon(Rect r,Tone tone,Color color)
        {
            Surface(r,new Color(color.r*.16f,color.g*.16f,color.b*.16f,.95f));
            if(tone==Tone.Success){Stroke(new Vector2(r.x+8,r.y+17),new Vector2(r.x+14,r.y+23),color,2.5f);Stroke(new Vector2(r.x+14,r.y+23),new Vector2(r.x+25,r.y+10),color,2.5f);}
            else{Fill(new Rect(r.center.x-1,r.y+8,2,tone==Tone.Info?4:12),color);Fill(new Rect(r.center.x-1,r.y+(tone==Tone.Info?17:23),2,tone==Tone.Info?10:3),color);}
        }
        public static void Card(Rect rect,Tone tone,string heading,string text,string control=null,float progress=-1,float opacity=1)
        {
            Styles();var old=GUI.color;GUI.color=new Color(old.r,old.g,old.b,old.a*Mathf.Clamp01(opacity));var accent=Accent(tone);
            Surface(rect,new Color(.045f,.062f,.052f,.96f));Fill(new Rect(rect.x+1,rect.y+15,3,rect.height-30),accent);
            Icon(new Rect(rect.x+17,rect.y+17,34,34),tone,accent);
            float contentX=rect.x+65;float controlWidth=string.IsNullOrEmpty(control)?0:Mathf.Max(58,key.CalcSize(new GUIContent(control)).x+24);
            var headingStyle=new GUIStyle(title){normal={textColor=accent}};
            GUI.Label(new Rect(contentX,rect.y+13,rect.width-86-controlWidth,22),heading,headingStyle);
            if(controlWidth>0){var cap=new Rect(rect.xMax-controlWidth-16,rect.y+10,controlWidth,28);Surface(cap,new Color(.16f,.19f,.13f,1));GUI.Label(cap,control,key);}
            GUI.Label(new Rect(contentX,rect.y+36,rect.width-84,rect.height-44-(progress>=0?12:0)),text,body);
            if(progress>=0){var bar=new Rect(contentX,rect.yMax-14,rect.width-84,4);Fill(bar,new Color(.17f,.20f,.17f));bar.width*=Mathf.Clamp01(progress);Fill(bar,accent);}
            GUI.color=old;
        }
        public static void Action(Rect rect,string text,string control="E")
        {
            Styles();float offset=string.IsNullOrEmpty(control)?16:68;var style=new GUIStyle(body){fontSize=18};float needed=style.CalcHeight(new GUIContent(text??""),rect.width-offset-16)+24;if(needed>rect.height){rect.y-=needed-rect.height;rect.height=needed;}Surface(rect,new Color(.045f,.062f,.052f,.94f));
            if(!string.IsNullOrEmpty(control)){var cap=new Rect(rect.x+12,rect.y+9,42,32);Surface(cap,new Color(.20f,.24f,.15f));GUI.Label(cap,control,key);offset=68;}
            GUI.Label(new Rect(rect.x+offset,rect.y+12,rect.width-offset-16,rect.height-18),text,style);
        }
        public static Tone Classify(string text)
        {
            string s=(text??"").ToLowerInvariant();
            if(s.Contains("không đủ")||s.Contains("không thể")||s.StartsWith("chưa ")||s.Contains("thất bại"))return Tone.Warning;
            if(s.StartsWith("đã ")||s.Contains("thành công")||s.Contains("hoàn tất")||s.Contains("+"))return Tone.Success;
            return Tone.Info;
        }
    }
}
