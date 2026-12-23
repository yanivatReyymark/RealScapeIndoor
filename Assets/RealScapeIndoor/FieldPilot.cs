using UnityEngine;
using V=UnityEngine.Vector3;
namespace RealScapeIndoor {
internal sealed partial class FieldWorks {
 // Local ENU fit, stored in Unity order (east, up, north). Intermediate hardware is illustrative.
 void Pilot(){
  int first=root.childCount;
  V Ax=new V(-11.91788f,-44.33579f,-1.63722f);
  V A0=new V(-12.99323f,-44.22832f,-2.60894f);
  V A1=new V(-13.08979f,-44.18840f,-1.54489f);
  V A2=new V(-12.81232f,-44.19425f,-0.51428f);
  V Ab=new V(-11.91788f,-55.72532f,-1.63722f);
  V B0=new V(-113.39796f,-46.06161f,9.12470f);
  V B1=new V(-113.53980f,-46.14579f,10.52106f);
  V B2=new V(-113.41166f,-46.34720f,11.97880f);
  V Bx=new V(-113.56104f,-46.79822f,10.59795f);
  V Bb=new V(-113.56104f,-58.83912f,10.59795f);
  V F0=new V(-99.95123f,-58.60869f,22.80811f);
  V F1=new V(-111.00921f,-58.88895f,24.64797f);
  V F2=new V(-111.00921f,-56.74994f,24.64797f);
  V F3=new V(-99.95123f,-57.05602f,22.80811f);
  void Mast(string label,V foot,V top,params V[] tips){
   Tower(foot,top.y-foot.y);
   V last=top;
   foreach(V tip in tips){
    V p=new V(tip.x,top.y,tip.z);
    Bar(top,p,.15f,metal);Bar(top-up*.72f,p,.07f,dark);
    if(last!=top)Bar(last,p,.105f,metal);
    Bar(p,tip,.078f,dark,6);
    Bar(tip-up*.09f,tip,.145f,ceramic,8);
    last=p;
   }
   Flush(label);
  }
  Mast("House",Ab,Ax,A0,A1,A2);
  Mast("Orchard",Bb,Bx,B0,B1,B2);
  void Cable(int id,V a,V b,float sag){
   V last=a;
   for(int k=1;k<=96;k++){
    float t=k/96f;
    V p=V.Lerp(a,b,t)-up*(4*t*(1-t)*sag);
    Bar(last,p,.035f,wire);last=p;
   }
   Flush("Wire "+id);
  }
  Cable(1,A0,B0,0.895704f);
  Cable(2,A1,B1,1.115000f);
  Cable(3,A2,B2,1.014200f);
  for(int i=0;i<=5;i++){
   float t=i/5f;
   Bar(V.Lerp(F0,F1,t),V.Lerp(F3,F2,t)+up*.07f,.085f,metal);
  }
  Bar(F3,F2,.045f,metal);
  Flush("Fence rails");
  Panel(F0,F1,F3.y-F0.y,F2.y-F1.y);
  Face(F0+up*.11f,F1+up*.11f,F2,F3,Color.white,V.Distance(F0,F1));
  Flush("Fence net",true);
  Transform group=new GameObject("Pilot").transform;
  group.SetParent(root,false);
  while(root.GetChild(first)!=group)root.GetChild(first).SetParent(group,false);
  group.gameObject.SetActive(false);
  site.PreparePilotGrade(Ab,Bb,F0,F1);
 }
}
}
