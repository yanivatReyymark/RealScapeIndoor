using UnityEngine;
namespace RealScapeIndoor {
public sealed partial class RealScapeIndoorFly {
 bool help;
 GUIStyle hebrew,heading,keys,button;
 Font helpFont;
 static readonly string[,] commands={
 {"T","התחלת סיור אוטומטי או חזרה לשליטה ידנית"},
 {"Space","השהיה והמשך של הסיור"},
 {"- / +","האטה והאצה של הסיור"},
 {"M / C","מפת חומרים / מפת ודאות ולחיצה לבדיקה"} ,
 {"1 – 5","מעבר לתצפיות בשטח וחזרה לטיסה"},
 {"6","הליכה בכניסה לבית"},
 {"7 / 8","מעבר לחדרים בתוך הבית"},
 {"9","מעבר בין הבתים או כניסה לבית ההשוואה מטיסה"},
 {"0","מבט על שני הבתים וחזרה לטיסה"},
 {"F5 - F8","מבט כללי, עמוד הבית, עמוד המטע וגדר"},
 {"P","השוואה לפיילוט השני מאותה זווית"},
 {"U / F9","סימון ודאות נמוכה בכתום / מעבר לשער"},
 {"F2 / F3 / F4","מסבך החצר, גדר הסככה ודרך המשק"},
 {"I","הצגה או הסתרה של גדרות ועמודים וכבלים"},
 {"W A S D","תנועה קדימה ושמאלה ואחורה וימינה"},
 {"Right drag","גרירה בלחצן הימני לסיבוב המבט"},
 {"Left Shift","החזקה לתנועה מהירה"},
 {"Q / E","ירידה ועלייה בטיסה"},
 {"Wheel","גלגלת לשינוי מהירות הטיסה"},
 {"V","הצגה או הסתרה של הצמחייה"},
 {"B","מעבר בין פירוט דינמי לפירוט מלא של העצים"},
 {"H","הצגה או הסתרה של נתוני הביצועים והמיקום"},
 {"G / J","סיור בשביל כורכר / מקור, שדרוג והשוואה"},
 {"L / K","הפעלת פיזיקה בשביל / בעיטה באבן קרובה"},
 {"F11","מעבר בין חלון למסך מלא"},
 {"Esc","סגירת ההוראות, עצירת הסיור או יציאה"}
 };
 // IMGUI draws in visual order. Keep Latin shortcuts in their own column.
 internal static string Visual(string s){var a=s.ToCharArray();System.Array.Reverse(a);return new string(a);}
 static void Fill(Rect r,Color color){var old=GUI.color;GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
 void DrawHelp(){
 if(hebrew==null){
 helpFont=Font.CreateDynamicFontFromOSFont("Arial",18);
 hebrew=new GUIStyle(GUI.skin.label){font=helpFont,fontSize=18,alignment=TextAnchor.MiddleRight};
 hebrew.normal.textColor=Color.white;
 heading=new GUIStyle(hebrew){fontSize=25,fontStyle=FontStyle.Bold};
 keys=new GUIStyle(GUI.skin.label){fontSize=16,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter};
 keys.normal.textColor=new Color(.54f,.93f,.84f);
 button=new GUIStyle(GUI.skin.button){font=helpFont,fontSize=17,fontStyle=FontStyle.Bold};
 }
 float scale=Mathf.Min(Screen.width/640f,Screen.height/1004f,Mathf.Max(1f,Screen.height/1000f));
 var previous=GUI.matrix;
 GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
 float w=Screen.width/scale,h=Screen.height/scale;
 if(!help){
 DrawTour(w,h);
 DrawMap(w,h);TrailControls(w);
 if(GUI.Button(new Rect(w-150,14,136,40),Visual("הוראות")+"   F1",button))help=true;
 }else{
 Fill(new Rect(0,0,w,h),new Color(0,0,0,.53f));
 GUI.BeginGroup(new Rect((w-600)/2,(h-966)/2,600,966));
 Fill(new Rect(0,0,600,966),new Color(.045f,.10f,.125f));
 Fill(new Rect(0,0,600,4),new Color(.31f,.83f,.69f));
 GUI.Label(new Rect(85,14,489,40),Visual("הוראות הפעלה"),heading);
 if(GUI.Button(new Rect(18,16,40,36),"X",button))help=false;
 for(int i=0;i<commands.GetLength(0);i++){
 float y=62+i*32;
 if(i%2==0)Fill(new Rect(16,y,568,32),new Color(1,1,1,.055f));
 GUI.Label(new Rect(20,y,125,32),commands[i,0],keys);
 GUI.Label(new Rect(148,y,425,32),Visual(commands[i,1]),hebrew);
 }
 if(GUI.Button(new Rect(202,906,196,42),Visual("סגירה")+"   Esc",button))help=false;
 GUI.EndGroup();
 }
 GUI.matrix=previous;
 }
}
}
