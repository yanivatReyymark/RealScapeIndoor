using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;
namespace RealScapeIndoor {
// Room coordinates in metres. Tile numbers refer to the projected 4x4 video atlas.
internal sealed class CottageDetail {
 readonly List<V> verts=new List<V>();
 readonly List<Vector2> uv=new List<Vector2>();
 readonly List<Color32> tint=new List<Color32>();
 readonly List<Vector2> materialIds=new List<Vector2>();
 readonly List<int> faces=new List<int>();
 readonly System.Random random=new System.Random(2048);
 float R(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());
 struct Finish {
  public int tile,id;
  public float x,y,w,h;
  public Color col;
  public Finish(int t,float x,float y,float w,float h){id=t==3?11:t==4?14:9;tile=t;this.x=x;this.y=y;this.w=w;this.h=h;col=Color.white;}
  public Finish(int rgb,int material=14){id=material;tile=-1;x=y=w=h=0;col=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,0);}
 }
 readonly Finish wood=new Finish(14,.26f,.34f,.52f,.031f), iron=new Finish(0x383332), rust=new Finish(0x694836),
 plank=new Finish(2,.19f,.29f,.12f,.36f), stone=new Finish(3,.05f,.05f,.19f,.14f),
 rods=new Finish(4,.68f,.54f,.18f,.38f);
 Transform root;
 void Face(V a,V b,V c,V d,Finish f,float shade=1){
  int n=verts.Count;
  void Add(V p,float s,float t){
   verts.Add(p);materialIds.Add(new Vector2(f.id,0));
   uv.Add(new Vector2(((f.tile%4)+f.x+f.w*s)/4,1-((f.tile/4)+f.y+f.h*t)/4));
   Color col=f.col*shade;col.a=f.col.a;tint.Add(col);
  }
  Add(a,0,1);Add(b,1,1);Add(c,1,0);Add(d,0,0);
  faces.Add(n);faces.Add(n+1);faces.Add(n+2);faces.Add(n);faces.Add(n+2);faces.Add(n+3);
 }
 void Beam(V a,V b,float width,float height,Finish f,float shade=1){
  V dir=(b-a).normalized,s=V.Cross(dir,Mathf.Abs(dir.y)>.98f?V.forward:V.up).normalized*(width*.5f);
  V h=V.Cross(s,dir).normalized*(height*.5f);
  Face(a-s-h,b-s-h,b-s+h,a-s+h,f,.82f*shade);
  Face(a+s-h,b+s-h,b+s+h,a+s+h,f,.95f*shade);
  Face(a-s+h,b-s+h,b+s+h,a+s+h,f,shade);
  Face(a-s-h,b-s-h,b+s-h,a+s-h,f,.52f*shade);
  Face(a-s-h,a+s-h,a+s+h,a-s+h,f,.67f*shade);
  Face(b-s-h,b+s-h,b+s+h,b-s+h,f,.71f*shade);
 }
 void Block(float x,float z,float w,float d,float h){
  var box=root.gameObject.AddComponent<BoxCollider>();box.center=new V(x,h/2,z);box.size=new V(w,h,d);
 }
 void Hoop(V center,float r,float tube,Finish f,float tilt=0){
  var rot=Quaternion.Euler(tilt,0,0);
  V P(float a,float b)=>center+rot*new V(Mathf.Cos(a)*(r+tube*Mathf.Cos(b)),tube*Mathf.Sin(b),Mathf.Sin(a)*(r+tube*Mathf.Cos(b)));
  float step=Mathf.PI/12;
  for(int i=0;i<24;i++)for(int j=0;j<5;j++){
   float a=i*step,b=j*1.256637f,k=b+1.256637f;
   Face(P(a,b),P(a+step,b),P(a+step,k),P(a,k),f,.72f+.26f*Mathf.Sin(b));
  }
 }
 void Bundle(float x,float z,float r,float height){
  Block(x,z,r*1.9f,r*1.9f,height);
  V foot=new V(x,.01f,z),top=foot+new V(R(-.095f,.095f),height,R(-.095f,.095f));
  for(int i=0;i<12;i++){
   V u=Quaternion.Euler(0,i*30,0)*V.right*r,v=Quaternion.Euler(0,30,0)*u;
   Face(foot+u,foot+v,top+.68f*v,top+.68f*u,rods,R(.62f,.95f));
   Face(top,top,top+.68f*v,top+.68f*u,iron);
  }
  for(int i=0;i<27;i++){
   V u=Quaternion.Euler(0,i*13.333f,0)*V.right*r*R(.98f,1.25f);
   V tip=top+u*R(.63f,.77f)+V.up*R(-.03f,.065f);
   V middle=V.Lerp(foot+u,tip,.46f)-.12f*u;
   var mat=i%7==0?rust:(i%3==0?new Finish(0x646064):iron);
   Beam(foot+u,middle,.009f,.009f,mat);
   Beam(middle,tip,.009f,.009f,mat);
   if(i%3==0)Beam(tip,tip-u*.1f,.013f,.011f,mat);
  }
  Hoop(V.Lerp(foot,top,.67f),r*.86f,.009f,new Finish(0x448879,17));
 }
 void Crate(float x,float y,float z,int rgb){
  var plastic=new Finish(rgb,17);
  V center=new V(x,y,z);
  Beam(center-V.right*.32f,center+V.right*.32f,.43f,.033f,plastic);
  for(int i=0;i<4;i++){
   var q=Quaternion.Euler(0,i*90,0);
   float w=i%2==0?.32f:.215f,d=i%2==0?.215f:.32f;
   V p=center+q*V.forward*d,side=q*V.right*w;
   for(int j=0;j<=4;j++)Beam(p-side+V.up*(j*.065f),p+side+V.up*(j*.065f),.024f,j==4?.037f:.016f,plastic,.95f-i*.08f);
   for(int j=0;j<10;j++){
    V a=p+side*(j*.2f-1);Beam(a,a+V.up*.26f,.024f,.022f,plastic);
   }
  }
 }
 void Fit(){
  // The clear aisle follows the recorded path between the two doorways.
  foreach(float x in new[]{-2.38f,-1.91f,.12f,.66f,1.19f,1.74f,2.29f})Bundle(x,-.56f,.255f,R(1.12f,1.32f));
  foreach(float x in new[]{-.12f,.46f,.98f})Bundle(x,-2.56f,.26f,R(1.22f,1.53f));
  foreach(float x in new[]{-2.41f,-1.93f,.09f,.62f})Bundle(x,.53f,.235f,R(1.11f,1.29f));
  for(int i=0;i<3;i++)Bundle(-2.39f,1.17f+i*.4f,.214f,1.23f);
  var hose=new Finish(0x282830,18);
  for(int i=0;i<9;i++){
   Hoop(new V(-2.33f+i*.039f,.46f,2.68f),.412f,.024f,hose,65+i*2);
   Hoop(new V(.89f,.033f+i*.047f,2.85f),.37f,.022f,hose);
   Hoop(new V(2.06f,.44f,-2.78f+i*.049f),.39f,.038f,hose,83);
  }
  Block(-2.26f,2.7f,.93f,.64f,.95f);Block(.89f,2.85f,.78f,.78f,.46f);Block(2.06f,-2.55f,.94f,.67f,.88f);
  for(int i=0;i<3;i++){
   Crate(2.32f,.03f+i*.296f,.82f,i==0?0x247045:0xb13022);
   Crate(2.37f,.03f+i*.296f,2.94f,i==2?0xc04781:0x303987);
  }
  Block(2.32f,.82f,.66f,.48f,.91f);Block(2.37f,2.94f,.66f,.48f,.91f);
  Beam(new V(1.36f,.11f,2.67f),new V(2.71f,1.44f,2.97f),.26f,.055f,plank);
  Beam(new V(-.58f,.035f,2.62f),new V(-.58f,.76f,3.25f),.24f,.04f,new Finish(0x79808a));
  for(int i=0;i<6;i++)Beam(new V(.72f+i*.051f,.12f,2.71f),new V(.92f,1.01f,3.19f),.055f,.052f,new Finish(0x853533));
  // Pallet and loose leads visible beside the stacked crates.
  for(int i=0;i<6;i++)Beam(new V(1.36f,.085f,2.46f+i*.124f),new V(2.05f,.085f,2.46f+i*.124f),.093f,.047f,plank,.71f);
  for(int i=0;i<2;i++)Beam(new V(1.47f+i*.46f,.033f,2.42f),new V(1.47f+i*.46f,.033f,3.13f),.075f,.066f,wood);
  for(int i=0;i<3;i++){
   V last=new V(2.69f,2.69f,1.63f+i*.19f);
   for(int j=1;j<=10;j++){
    float t=j*.1f;
    V p=new V(2.69f-.18f*Mathf.Sin(t*3),2.69f-t*(1.08f-i*.14f),1.63f+i*.19f+.13f*Mathf.Sin(5*t+i));
    Beam(last,p,.012f,.012f,i==0?new Finish(0x397463):iron);last=p;
   }
  }
  V tub=new V(-1.65f,0,2.87f);
  var blue=new Finish(0x3868a6,17);
  for(int i=0;i<20;i++){
   V a=Quaternion.Euler(0,i*18,0)*V.right,b=Quaternion.Euler(0,(i+1)*18,0)*V.right;
   Face(tub+a*.18f,tub+b*.18f,tub+b*.27f+V.up*.47f,tub+a*.27f+V.up*.47f,blue,.72f+.25f*a.x);
   Face(tub,tub,tub+a*.18f,tub+b*.18f,blue,.35f);
  }
  Hoop(tub+V.up*.47f,.273f,.018f,blue);
  Block(tub.x,tub.z,.43f,.43f,.48f);
 }
 void Structure(bool legacy){
  for(int side=-1;side<=1;side+=2){
   if(!legacy){
  for(int j=0;j<12;j++){
    float z=-3.16f+.593f*j;
    Beam(new V(0,3.69f,z),new V(side*3.17f,2.62f,z),.076f,.122f,wood);
   }
   for(int j=1;j<=4;j++){
    float x=.685f*j;
    Beam(new V(side*x,3.61f-.376f*x,-3.24f),new V(side*x,3.61f-.376f*x,3.54f),.075f,.076f,wood);
   }
   }
   Beam(new V(side*3.16f,2.696f,-3.39f),new V(side*3.16f,2.696f,3.69f),.11f,.13f,wood);
  }
  if(!legacy)Beam(new V(0,3.59f,-3.22f),new V(0,3.59f,3.52f),.16f,.18f,wood);
  foreach(float z in new[]{-1.57f,2.09f}){
   float h=z<0?1.87f:1.91f;
   foreach(int sign in new[]{-1,1}){
    V p=new V(3.05f,0,z+sign*(z<0?.45f:.43f));
    Beam(p,p+V.up*h,.083f,.105f,wood);
   }
   Beam(new V(3.08f,h,z-.54f),new V(3.08f,h,z+.54f),.14f,.115f,wood);
   Beam(new V(3.17f,.025f,z-.54f),new V(3.17f,.025f,z+.54f),.56f,.066f,stone);
  }
  if(!legacy){
  // Open leaf rests inside the first chamber.
  for(int i=0;i<6;i++){
   V p=new V(2.736f-.144f*i,.01f,-1.061f);
   Beam(p,p+V.up*1.81f,.145f,.043f,plank,.51f+i*.026f);
  }
  foreach(float y in new[]{.11f,.68f,1.29f,1.76f})Beam(new V(1.958f,y,-1.10f),new V(2.79f,y,-1.10f),.052f,.082f,wood);
  Block(2.39f,-1.061f,.84f,.09f,1.81f);
  }
  for(int j=0;j<8;j++)Beam(new V(-.7f+j*.171f,1.8f,3.365f),new V(-.7f+j*.171f,2.41f,3.365f),.021f,.021f,rust);
  for(int j=0;j<2;j++){
   float h=1.81f+.59f*j;
   Beam(new V(-.818f,h,3.36f),new V(.632f,h,3.36f),.27f,.064f,wood);
  }
  if(legacy)return;
  for(int j=0;j<2;j++){
   float x=j==0?-1.5f:-.22f;
   Beam(new V(x,0,0),new V(x,2.26f,0),.058f,.25f,plank);
  }
  Beam(new V(-1.54f,2.26f,0),new V(-.17f,2.26f,0),.252f,.069f,wood);
 }
 void Publish(RealScapeIndoorSite site,string name,float cutoff){
  var go=new GameObject(name);go.transform.SetParent(root,false);
  var mesh=site.Keep(new Mesh{name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32});
  mesh.SetVertices(verts);mesh.SetUVs(1,materialIds);materialIds.Clear();mesh.SetUVs(0,uv);mesh.SetColors(tint);mesh.SetTriangles(faces,0);
  go.AddComponent<MeshFilter>().sharedMesh=mesh;
  var renderer=go.AddComponent<MeshRenderer>();
  renderer.sharedMaterial=site.Keep(new Material(Resources.Load<Shader>("CottageDetail")){mainTexture=Resources.Load<Texture2D>("CottageInside")});
  var lod=go.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(cutoff,new Renderer[]{renderer})});lod.RecalculateBounds();
  verts.Clear();uv.Clear();tint.Clear();faces.Clear();
 }
 public static void Add(RealScapeIndoorSite site,Transform root,bool legacy){
  var d=new CottageDetail{root=root};
  d.Structure(legacy);d.Publish(site,"Timbers and openings",.041f);
  if(legacy)return;
  d.Fit();d.Publish(site,"Stored equipment",.17f);
 }
}
}
