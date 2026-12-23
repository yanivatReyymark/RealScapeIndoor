using UnityEngine;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
namespace RealScapeIndoor {
internal sealed partial class FieldWorks {
 // x = east, y = up, z = north. Keep the original and the new colliders mutually exclusive.
 Transform Group(string label,int first){
  var group=new GameObject(label).transform;
  group.SetParent(root,false);
  while(root.GetChild(first)!=group)root.GetChild(first).SetParent(group,false);
  return group;
 }
 readonly List<(V a,V b)> review=new List<(V,V)>();
 void Survey(){
  var old=Group("Original",0);
  old.Find("Line support 1").gameObject.SetActive(false);
  old.Find("Line support 2").gameObject.SetActive(false);
  old.gameObject.SetActive(false);
  Pilot();
  root.Find("Pilot").gameObject.SetActive(true);
  int first=root.childCount;
  // The southern road has a light followed by four single conductor supports.
  V[] tips={new V(10.48f,-47.15f,-50.4f),new V(8.33f,-48.54f,-68.98f),
   new V(2.49f,-48.96f,-97.59f),new V(-8.09f,-49.14f,-144.87f),new V(-18.82f,-47.83f,-189.77f)};
  void Pole(V p,string id,bool light){
   V foot=Ground(p.x,p.z);
   Bar(foot-up*.18f,p,.235f,metal,8,.6f);
   Bar(foot,foot+up*.45f,.265f,dark,8);
   if(light){
    V axis=new V(.97f,0,-.24f);
    Bar(p-axis*.86f,p+axis*.86f,.10f,metal);
    foreach(int side in new[]{-1,1}){
     V lamp=p+axis*(side*.52f);
     Bar(lamp,lamp+up*.2f,.08f,dark);
     Bar(lamp+up*.2f-V.forward*.16f,lamp+up*.16f+V.forward*.2f,.34f,metal,4);
    }
   }else Bar(p-up*.12f,p+up*.02f,.18f,ceramic,8);
   Flush(id);
  }
  Pole(new V(-6.50f,-48.21f,-49.25f),"Court floodlight",true);
  for(int i=0;i<tips.Length;i++)Pole(tips[i],"S"+i,i==0);
  review.Add((Ground(tips[4].x,tips[4].z),tips[4]));
  float[] sag={1.175f,2.15f,.175f};
  for(int j=0;j<3;j++){
   V a=tips[j+1],b=tips[j+2],last=a;
   for(int i=1;i<=48;i++){
    float t=i/48f;
    V p=V.Lerp(a,b,t)-up*(4*t*(1-t)*sag[j]);
    Bar(last,p,.035f,wire);review.Add((last,p));last=p;
   }
   Flush("Low - southern wire "+(j+1));
  }
  // Triangulated truss ends and junction. Internal braces are interpolated.
  V hub=new V(4.56f,-48.42f,-22.23f),end=new V(-5.63f,-48.45f,-21.12f),arm=new V(5.07f,-47.92f,-18.33f);
  foreach(V tip in new[]{hub,end}){
   V foot=Ground(tip.x,tip.z);
   Tower(foot,tip.y-foot.y);
  }
  foreach(V tip in new[]{end,arm}){
   V side=V.Cross(up,(tip-hub).normalized)*.32f;
   for(int i=0;i<4;i++){
    V off=side*((i&1)==0?1:-1)+up*((i&2)==0?.3f:-.3f);
    V other=(i==0||i==3)?off-2*V.Project(off,side):off-2*V.Project(off,up);
    Bar(hub+off,tip+off,.075f,metal);
    int n=Mathf.CeilToInt(V.Distance(hub,tip)/.9f);
    for(int k=0;k<n;k++){
     V a=V.Lerp(hub,tip,(float)k/n),b=V.Lerp(hub,tip,(k+1f)/n);
     Bar(a+off,a+other,.04f,rust);Bar(a+off,b+other,.04f,metal);
    }
   }
  }
  Flush("Courtyard truss");review.Add((hub,arm));
  V ga=new V(-4.99f,-54.04f,-106.87f),gb=new V(-9.51f,-53.82f,-104.96f);
  foreach(V p in new[]{ga,gb})Bar(Ground(p.x,p.z)-up*.14f,p+up*.1f,.12f,rust);
  for(int i=0;i<4;i++){
   V a=V.Lerp(ga,gb,i*.25f),b=V.Lerp(ga,gb,(i+1)*.25f);
   V c=Ground(a.x,a.z)+up*.11f,d=Ground(b.x,b.z)+up*.11f;
   Bar(a,b,.065f,metal);Bar(c,d,.065f,metal);Bar(a,c,.065f,rust);Bar(a,d,.045f,rust);
   Panel(c-up*.11f,d-up*.11f,a.y-c.y+.11f,b.y-d.y+.11f);
  }
  Flush("Track gate");
  // Control vertices store height above the local terrain in their Y component.
  void Route(string id,bool curb,params V[] path){
   for(int j=1;j<path.Length;j++){
    V a=path[j-1],b=path[j];string label=id+j;
    bool low=!label.StartsWith("ShedSouth");
    int count=Mathf.CeilToInt(V.Distance(a,b)/2.65f);
    V last=V.zero,prior=V.zero;
    for(int i=0;i<=count;i++){
     V q=V.Lerp(a,b,(float)i/count),p=Ground(q.x,q.z),top=p+up*q.y;
     if(!curb&&(i!=0||j==1))Bar(p-up*.12f,top+up*.09f,.086f,metal,6);
     if(i>0){
      if(curb){
       Bar(prior-up*.10f,top-up*.10f,.28f,new Color32(159,148,126,255));
      }else{
       Bar(prior,top,.046f,metal);Bar(last+up*.11f,p+up*.11f,.035f,rust);
       panels.Add((last,p));panels.Add((prior,top));
      }
      if(low)review.Add((prior,top));
     }
     last=p;prior=top;
    }
    if(low)label="Low - "+label;
    Flush(label);
    for(int k=0;k<panels.Count;k+=2){
     var basePair=panels[k];var rail=panels[k+1];
     Panel(basePair.a,basePair.b,rail.a.y-basePair.a.y,rail.b.y-basePair.b.y);
     Face(basePair.a+up*.11f,basePair.b+up*.11f,rail.b,rail.a,Color.white,V.Distance(basePair.a,basePair.b));
    }
    panels.Clear();Flush(label+" net",true);
   }
  }
  Route("Orchard",false,new V(-40,1.69f,6),new V(-41,1.69f,-26),new V(-41,1.69f,-56),new V(-39,1.69f,-78));
  Route("CourtWest",true,new V(-14,.24f,-22),new V(-14.3f,.22f,-33),new V(-15.8f,.23f,-48.8f),new V(-12.86f,.22f,-50.95f),new V(-6,.26f,-50.7f));
  Route("CourtEast",true,new V(-6,.26f,-50.7f),new V(5.8f,.24f,-50.8f),new V(5.6f,.24f,-40),new V(5.4f,.24f,-33));
  Route("ShedSouth",false,new V(-15.21f,2.09f,-71.08f),new V(-4,2.16f,-71.42f),new V(6.62f,2.15f,-73.61f));
  Route("Approach",false,new V(6.62f,2.15f,-73.61f),new V(7.7f,1.69f,-66),new V(8.27f,1.1f,-62.15f),new V(2.97f,1.1f,-61.15f));
  Route("Track",false,new V(-5.6f,1.69f,-83),new V(-10.3f,1.69f,-99),new V(-14.2f,1.69f,-117),new V(-17.9f,1.69f,-140),new V(-20.6f,1.69f,-158));
  Group("Survey",first);
  foreach(var s in review)Bar(s.a+.12f*up,s.b+.12f*up,.123f,new Color32(255,145,12,255));
  Flush("Review",false,true);
  root.Find("Review").gameObject.SetActive(false);
 }
}
}
