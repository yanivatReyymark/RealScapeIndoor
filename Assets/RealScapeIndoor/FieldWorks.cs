using UnityEngine;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
namespace RealScapeIndoor {
// Survey interpretation in local ENU metres. Positions, span profiles and fittings
// are visual approximations. Each section is batched for independent culling.
internal sealed partial class FieldWorks {
 readonly RealScapeIndoorSite site;
 readonly V[] land;
 readonly Transform root;
 readonly Material solid,net;
 readonly List<V> points=new List<V>();
 readonly List<Color32> colors=new List<Color32>();
 readonly List<Vector2> uv=new List<Vector2>();
 readonly List<int> indices=new List<int>();
 // One static, closed collision mesh per render section. Keep the physics
 // triangles separate from the open, double-sided display geometry.
 readonly List<V> hull=new List<V>();
 readonly List<int> triangles=new List<int>();
 void Triangle(int a,int b,int c){
  triangles.Add(a);triangles.Add(b);triangles.Add(c);
 }
 void Quad(int a,int b,int c,int d){
  Triangle(a,b,c);Triangle(a,c,d);
 }
 void Panel(V a,V b,float ha=1.69f,float hb=1.69f){
  // Treat chain link as a continuous 2 cm sheet, following the sloping rails.
  V side=V.Cross(b-a,up).normalized*.01f;
  int n=hull.Count;
  foreach(V delta in new[]{side,-side}){
   hull.Add(a+delta+.11f*up);hull.Add(b+delta+.11f*up);
   hull.Add(b+delta+hb*up);hull.Add(a+delta+ha*up);
  }
  Quad(n,n+1,n+2,n+3);Quad(n+7,n+6,n+5,n+4);
  for(int i=0;i<4;i++){
   int j=(i+1)%4;
   Quad(n+i,n+i+4,n+j+4,n+j);
  }
 }
 readonly List<(V a,V b)> panels=new List<(V,V)>();
 static readonly V up=V.up;
 static readonly Color metal=new Color32(156,155,141,255),rust=new Color32(115,81,60,255),
  dark=new Color32(57,59,53,255),wire=new Color32(42,42,40,255),ceramic=new Color32(102,139,132,255);
 int posts,poles,spans;
 float length;
 FieldWorks(RealScapeIndoorSite s,V[] ground){
  site=s;land=ground;
  root=new GameObject("Fences and overhead lines | ENU").transform;
  root.SetParent(s.transform,false);
  solid=s.Keep(new Material(s.surface));
  net=s.Keep(new Material(Resources.Load<Shader>("FieldMesh")));
 }
 // Interpolate on the same triangle diagonal as the terrain renderer.
 V Ground(float east,float north){
  float u=east+240,v=146-north;
  int x=Mathf.FloorToInt(u),z=Mathf.FloorToInt(v),k=x+601*z;
  u-=x;v-=z;
  float y=u+v<=1 ? land[k].y*(1-u-v)+land[k+1].y*u+land[k+601].y*v :
    land[k+602].y*(u+v-1)+land[k+1].y*(1-v)+land[k+601].y*(1-u);
  return new V(east,y,north);
 }
 void Face(V a,V b,V c,V d,Color color,float width=-1){
  int n=points.Count;points.Add(a);points.Add(b);points.Add(c);points.Add(d);
  for(int i=0;i<4;i++)colors.Add(color);
  if(width<0)for(int i=0;i<4;i++)uv.Add(Vector2.left);
  else {uv.Add(Vector2.zero);uv.Add(new Vector2(width,0));uv.Add(new Vector2(width,1.58f));uv.Add(new Vector2(0,1.58f));}
  indices.Add(n);indices.Add(n+1);indices.Add(n+2);indices.Add(n);indices.Add(n+2);indices.Add(n+3);
 }
 void Bar(V a,V b,float diameter,Color color,int sides=4,float taper=1){
  V dir=(b-a).normalized;
  V dx=V.Cross(dir,Mathf.Abs(dir.y)>.95f?V.right:up).normalized*diameter*.5f;
  V dy=V.Cross(dir,dx);
  V last=dx;
  int start=hull.Count;
  for(int j=1;j<=sides;j++){
   float angle=j*(2*Mathf.PI/sides);
   V next=dx*Mathf.Cos(angle)+dy*Mathf.Sin(angle);
   // Use the exact rings of each post, brace, insulator and wire segment.
   hull.Add(a+last);hull.Add(b+last*taper);
   int k=start+2*(j-1),l=start+2*(j%sides);
   Quad(k,l,l+1,k+1);
   if(j>1&&j<sides){
    Triangle(start,l,k);
    Triangle(start+1,k+1,l+1);
   }
   float light=.70f+.34f*V.Dot((last+next).normalized,new V(-.45f,.78f,.42f));
   Face(a+last,a+next,b+next*taper,b+last*taper,color*light);
   if(diameter>.055f)Face(b,b+last*taper,b+next*taper,b,color);
   last=next;
  }
 }
 void Flush(string name,bool mesh=false,bool overlay=false){
  if(points.Count==0)return;
  var m=site.Keep(new Mesh{name=name});
  if(points.Count>65535)m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
  m.SetVertices(points);m.SetColors(colors);m.SetUVs(0,uv);m.SetTriangles(indices,0);
  var go=new GameObject(name);go.transform.SetParent(root,false);
  if(!overlay){
  var shape=site.Keep(new Mesh{name=name+" collision"});
  if(hull.Count>65535)shape.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
  shape.SetVertices(hull);shape.SetTriangles(triangles,0);
  go.AddComponent<MeshCollider>().sharedMesh=shape;
  }
  hull.Clear();triangles.Clear();
  go.AddComponent<MeshFilter>().sharedMesh=m;
  var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=mesh?net:solid;
  r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  if(mesh){
   var lod=go.AddComponent<LODGroup>();
   lod.SetLODs(new[]{new LOD(.065f,new Renderer[]{r})});lod.RecalculateBounds();
  }
  points.Clear();colors.Clear();uv.Clear();indices.Clear();
 }
 void Fence(string name,params float[] path){
  V last=Ground(path[0],path[1]);
  void Post(V p,bool end){
   posts++;Bar(p-up*.12f,p+up*1.83f,end?.115f:.077f,end?rust:metal,6);
   Bar(p+up*1.77f,p+up*1.85f,end?.128f:.09f,dark,6);
  }
  Post(last,true);
  for(int j=2;j<path.Length;j+=2){
   V start=last,finish=Ground(path[j],path[j+1]);
   int count=Mathf.CeilToInt(V.Distance(start,finish)/2.65f);
   for(int i=1;i<=count;i++){
    V q=V.Lerp(start,finish,(float)i/count),p=Ground(q.x,q.z);
    length+=V.Distance(last,p);
    Post(p,i==count);
    Bar(last+up*1.69f,p+up*1.69f,.045f,metal);
    Bar(last+up*.11f,p+up*.11f,.028f,dark);
    if(i==1||i==count)Bar(last+up*(i==1?1.5f:.12f),p+up*(i==1?.12f:1.5f),.058f,rust);
    panels.Add((last,p));last=p;
   }
  }
  Flush(name+" posts");
  foreach(var pair in panels){
   Panel(pair.a,pair.b);
   Face(pair.a+up*.11f,pair.b+up*.11f,pair.b+up*1.69f,pair.a+up*1.69f,Color.white,V.Distance(pair.a,pair.b));
  }
  panels.Clear();Flush(name+" chain link",true);
 }
 void Tower(V p,float h){
  V Corner(int side,int n){
   float t=n/10f,r=.56f-.37f*t;
   return p+up*(h*t-.08f)+new V((side&2)==0?r:-r,0,((side+1)&2)==0?r:-r);
  }
  for(int s=0;s<4;s++){
   Bar(Corner(s,0),Corner(s,10),.112f,metal,4,.72f);
   for(int i=0;i<10;i++){
    V a=Corner(s,i),b=Corner((s+1)%4,i);
    Bar(a,b,.054f,metal);Bar(a,Corner((s+1)%4,i+1),.045f,metal);Bar(b,Corner(s,i+1),.045f,metal);
   }
  }
 }
 void Line(){
  // Mast in the courtyard, lighting poles at the white shed, then the farm track.
  V[] bases={Ground(-11.1f,-1),Ground(-6.4f,-48.8f),Ground(-5.4f,-79),Ground(-12.25f,-105),Ground(-16.4f,-143),Ground(-18.4f,-180)};
  V[] prev=new V[3];
  for(int i=0;i<bases.Length;i++){
   poles++;
   V p=bases[i],top=p+up*(i==0?10.8f:8.7f);
   if(i==0)Tower(p,10.8f);
   else {
    Bar(p-up*.23f,top+up*.42f,.314f,metal,9,.56f);
    Bar(p, p+up*.4f,.39f,dark,8);
    Bar(top-up*.62f,top-up*.44f,.225f,rust,7);
   }
   V axis=(bases[Mathf.Min(i+1,bases.Length-1)]-bases[Mathf.Max(i-1,0)]).normalized;
   V cross=V.Cross(axis,up).normalized;
   Bar(top-cross*1.65f,top+cross*1.65f,.155f,metal);
   for(int side=-1;side<=1;side+=2)Bar(top-up*.8f,top+cross*side*1.24f,.073f,dark);
   V[] ends=new V[3];
   for(int n=0;n<3;n++){
    V foot=top+cross*((n-1)*1.37f);
    Bar(foot,foot+up*.33f,.071f,dark,6);
    for(int k=0;k<3;k++)Bar(foot+up*(.1f+k*.071f),foot+up*(.15f+k*.071f),.183f,ceramic,8,.7f);
    ends[n]=foot+up*.34f;
   }
   if(i==1)Flush("South support");
   for(int n=0;n<3;n++){
    V end=ends[n];
    if(i>0){
     float sag=V.Distance(prev[n],end)*.032f;
     V a=prev[n];
     for(int j=1;j<=24;j++){
      float t=j/24f;
      V b=V.Lerp(prev[n],end,t)-up*(4*t*(1-t)*sag);
      Bar(a,b,.035f,wire);a=b;
     }
    }
    prev[n]=end;
   }
   if(i>0)spans++;
   Flush("Line support "+(i+1));
  }
 }
 void Lights(){
  V p=Ground(5.4f,-22.5f);
  Tower(p,6.6f);
  V top=p+up*6.53f;
  Bar(top-V.right*1.75f,top+V.right*1.75f,.115f,metal);
  foreach(int side in new[]{-1,1}){
   V q=top+V.right*side*1.24f;
   Bar(top-up*.84f,q,.08f,rust);
   Bar(q,q+up*.3f,.073f,dark);
   V a=q+up*.35f;
   Bar(a-V.right*.32f,a+V.right*.32f,.43f,dark);
   V center=a-V.forward*.16f-up*.03f;
   V h=up*.122f-V.forward*.122f,w=V.right*.28f;
   Face(center-h-w,center-h+w,center+h+w,center+h-w,new Color32(218,214,190,255));
  }
  Flush("Stone house floodlights");
 }
 public static GameObject Create(RealScapeIndoorSite site,V[] terrain){
  var f=new FieldWorks(site,terrain);
  f.Fence("Orchard edge",-34,6,-34.8f,-26,-35.7f,-56,-36.2f,-78);
  f.Fence("Court west",-26,-10,-26.4f,-28,-27,-46,-15,-49,-9,-49.5f);
  f.Fence("Court east",-3,-50,6,-50.7f,10,-39,13,-26);
  f.Fence("Shed south",-16,-72.3f,-4,-74.4f,5.1f,-75.7f);
  f.Fence("Shed approach",5.1f,-75.7f,6.4f,-66,7.5f,-60.2f,1,-59.5f);
  f.Fence("Track west",-5.6f,-83,-10.3f,-99,-14.2f,-117,-17.9f,-140,-20.6f,-158);
  f.Line();f.Lights();f.Survey();
  site.UsePilotGrade(true);
  Debug.Log($"Survey active. Legacy reference: {f.posts} posts, {f.length:F1} m, {f.poles} poles, {f.spans} spans");
  return f.root.gameObject;
 }
}
}
