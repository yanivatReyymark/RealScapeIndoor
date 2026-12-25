using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
namespace RealScapeIndoor {
public sealed partial class RealScapeIndoorSite : MonoBehaviour {
 public TextAsset heights, buildings, templates, instances;
 public Texture2D groundImage, houseImage, crowns;
 public Shader surface, impostor;
 public bool vegetation=true, dynamicLOD=true;
 public float detailPixels=60;
 [NonSerialized] public int full, impostorCount, middle;
 public Camera view;
 public GameObject infrastructure {get;private set;}
 Mesh originalGrade,pilotGrade;
 MeshFilter terrainFilter;
 MeshCollider terrainCollider;
 internal void PreparePilotGrade(Vector3 a,Vector3 b,Vector3 f0,Vector3 f1){
  var terrain=transform.Find("Terrain ENU");
  terrainFilter=terrain.GetComponent<MeshFilter>();
  terrainCollider=terrain.GetComponent<MeshCollider>();
  originalGrade=terrainFilter.sharedMesh;
  pilotGrade=Keep(Instantiate(originalGrade));
  pilotGrade.name="Local pilot grade";
  var vertices=pilotGrade.vertices;
  // Preserve the central ENU heights and taper into the surrounding 1 m grid.
  void Grade(Vector3 start,Vector3 end){
   Vector3 axis=end-start;axis.y=0;
   for(int z=Mathf.FloorToInt(146-Mathf.Max(start.z,end.z))-6;z<=Mathf.CeilToInt(146-Mathf.Min(start.z,end.z))+6;z++)
   for(int x=Mathf.FloorToInt(240+Mathf.Min(start.x,end.x))-6;x<=Mathf.CeilToInt(240+Mathf.Max(start.x,end.x))+6;x++){
    if(x<0||x>600||z<0||z>488)continue;
    int k=z*601+x;
    Vector3 offset=vertices[k]-start;offset.y=0;
    float t=axis.sqrMagnitude>0?Vector3.Dot(offset,axis)/axis.sqrMagnitude:0;
    float distance=(offset-axis*Mathf.Clamp01(t)).magnitude;
    float weight=Mathf.SmoothStep(1,0,Mathf.InverseLerp(1.55f,5.5f,distance));
    vertices[k].y=Mathf.Lerp(vertices[k].y,Mathf.LerpUnclamped(start.y,end.y,t),weight);
   }
  }
  Grade(a,a);Grade(b,b);Grade(f0,f1);
  pilotGrade.vertices=vertices;
  pilotGrade.RecalculateNormals();pilotGrade.RecalculateBounds();
 }
 internal void UsePilotGrade(bool enabled){
  var next=enabled?pilotGrade:originalGrade;
  if(terrainFilter.sharedMesh==next)return;
  terrainFilter.sharedMesh=next;
  terrainCollider.sharedMesh=next;
 }
 Mesh[] meshes=new Mesh[72];
 Material ground,wall,leaf,card;
 Matrix4x4[] transforms; int[] types; byte[] detail;
 Matrix4x4[][] groups=new Matrix4x4[72][];int[] count=new int[72];
 Plane[] planes=new Plane[6];
 readonly List<UnityEngine.Object> transient=new List<UnityEngine.Object>();
 internal T Keep<T>(T x) where T:UnityEngine.Object {transient.Add(x);return x;}
 Material Mat(Shader s,Texture t){var m=Keep(new Material(s));if(t)m.mainTexture=t;m.enableInstancing=true;return m;}
 Mesh Shape(string label,Vector3[] v,Vector2[] uv,int[] faces,Color[] colors=null){
 var m=Keep(new Mesh{name=label,indexFormat=v.Length>65535?IndexFormat.UInt32:IndexFormat.UInt16});
 m.vertices=v;m.uv=uv;if(colors!=null)m.colors=colors;m.triangles=faces;m.RecalculateBounds();return m;}
 void Place(Mesh m,Material material){
 GameObject go=new GameObject(m.name);go.transform.SetParent(transform,false);
 go.AddComponent<MeshFilter>().sharedMesh=m;go.AddComponent<MeshRenderer>().sharedMaterial=material;
 var collider=go.AddComponent<MeshCollider>();collider.sharedMesh=m;}
 static int[] ReverseTriangles(int n){int[] f=new int[n];for(int i=0;i<n;i+=3){f[i]=i;f[i+1]=i+2;f[i+2]=i+1;}return f;}
 void Land(){
 Vector3[] v=new Vector3[601*489];Vector2[] uv=new Vector2[v.Length];int[] f=new int[600*488*6];int k=0;
 using(var r=new BinaryReader(new MemoryStream(heights.bytes)))for(int i=0;i<v.Length;i++){
 int x=i%601,y=i/601;v[i]=new Vector3(x-240,(float)r.ReadDouble(),146-y);v[i].y=RealScapeIndoorCottage.Level(v[i]);uv[i]=new Vector2(x/600f,1-y/488f);
 if(x<600&&y<488){f[k++]=i;f[k++]=i+1;f[k++]=i+601;f[k++]=i+1;f[k++]=i+602;f[k++]=i+601;}}
 Place(Shape("Terrain ENU",v,uv,f),ground);
 infrastructure=FieldWorks.Create(this,v);}
 void Structures(){
 byte[] src=buildings.bytes;
 for(int j=0;j<3;j++){
 var v=new List<Vector3>();var uv=new List<Vector2>();var colors=new List<Color>();
 using(var r=new BinaryReader(new MemoryStream(src)))while(r.BaseStream.Position<src.Length){
 float x=r.ReadSingle()+60,z=r.ReadSingle()-98,y=r.ReadSingle(),u=r.ReadSingle(),w=r.ReadSingle();
 var col=new Color(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
 if((z>-40?0:z>-120?1:2)!=j)continue;
 v.Add(new Vector3(x,y,z));uv.Add(new Vector2(u,1-w));colors.Add(col);}
 Place(Shape(new[]{"Stone House","White Roof","Farm and sheds"}[j],v.ToArray(),uv.ToArray(),ReverseTriangles(v.Count),colors.ToArray()),wall);}}
 void Plants(){
 // Two meshes per species and a camera-facing card for long distances.
 using(var r=new BinaryReader(new MemoryStream(templates.bytes)))for(int j=0;j<48;j++){
 int n=r.ReadInt32();var v=new Vector3[n];var c=new Color[n];var uv=new Vector2[n];
 for(int i=0;i<n;i++){
 float x=r.ReadSingle(),z=r.ReadSingle(),y=r.ReadSingle();v[i]=new Vector3(x,y,z);
 float u=r.ReadSingle(),t=r.ReadSingle();uv[i]=new Vector2(u,1-t);
 c[i]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());}
 meshes[j]=Shape("Branches "+j,v,uv,ReverseTriangles(n),c);}
 for(int j=0;j<24;j++){
 meshes[j+48]=Shape("Card "+j,new[]{new Vector3(-1,-1,j),new Vector3(1,-1,j),new Vector3(-1,1,j),new Vector3(1,1,j)},new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one},new[]{0,1,2,2,1,3});
 meshes[j+48].bounds=new Bounds(Vector3.up*.5f,new Vector3(5,4,5));}
 byte[] src=instances.bytes;int size=src.Length/32;transforms=new Matrix4x4[size];types=new int[size];detail=new byte[size];
 using(var r=new BinaryReader(new MemoryStream(src)))for(int i=0;i<size;i++){
 float e=r.ReadSingle(),north=r.ReadSingle(),z=r.ReadSingle(),radius=r.ReadSingle(),height=r.ReadSingle();types[i]=(int)r.ReadSingle();
 float angle=r.ReadSingle();r.ReadSingle();
 transforms[i]=Matrix4x4.TRS(new Vector3(e,z,north),Quaternion.Euler(0,-angle*Mathf.Rad2Deg,0),new Vector3(radius,height,radius));}
 for(int i=0;i<72;i++)groups[i]=new Matrix4x4[1023];}
 void Awake(){
 ground=Mat(surface,groundImage);wall=Mat(surface,houseImage);leaf=Mat(impostor,Resources.Load<Texture2D>("LeafSprays"));leaf.SetFloat("_Branches",1);card=Mat(impostor,crowns);
 Land();Structures();Plants();RealScapeIndoorCottage.Add(this);
 if(!view){var go=new GameObject("Survey Camera");view=go.AddComponent<Camera>();go.tag="MainCamera";}
 view.nearClipPlane=.12f;view.farClipPlane=1700;view.fieldOfView=56;
 view.clearFlags=CameraClearFlags.SolidColor;view.backgroundColor=new Color(.66f,.79f,.85f);
 view.gameObject.AddComponent<RealScapeIndoorFly>().site=this;
 Debug.Log("RealScape Indoor ready: 585600 terrain triangles, 5 structures, "+types.Length+" plants");}
 void LateUpdate(){

 full=middle=impostorCount=0;if(!vegetation||!view)return;
 GeometryUtility.CalculateFrustumPlanes(view,planes);Array.Clear(count,0,count.Length);
 float focal=view.pixelHeight*.5f/Mathf.Tan(view.fieldOfView*Mathf.Deg2Rad*.5f);
 var eye=view.transform.position;var forward=view.transform.forward;
 for(int i=0;i<types.Length;i++){
 var m=transforms[i];Vector3 p=m.GetColumn(3);float h=m.m11,r=((Vector3)m.GetColumn(0)).magnitude;
 p.y+=.5f*h;if(!GeometryUtility.TestPlanesAABB(planes,new Bounds(p,new Vector3(r*3,h*1.7f,r*3))))continue;
 float pixels=focal*Mathf.Max(2*r,h)/Mathf.Max(1,Vector3.Dot(p-eye,forward));
 // Hysteresis limits switching while the camera lingers at a boundary.
 byte level=0;
 if(dynamicLOD){
  if(pixels<detailPixels*(detail[i]==2?1.1f:.9f))level=2;
  else if(pixels<detailPixels*3f*(detail[i]==0?.9f:1.1f))level=1;
 }
 detail[i]=level;
 int g=types[i]+level*24;
 if(level==2)impostorCount++;else {full++;if(level==1)middle++;}
 groups[g][count[g]++]=m;
 }

 for(int j=0;j<72;j++)if(count[j]>0){
 var material=MapOn?(j<48?mapLeaf:mapCard):(j<48?leaf:card);
 var drawMesh=MapOn?mapTrees[j]:meshes[j];
 if(SystemInfo.supportsInstancing)Graphics.DrawMeshInstanced(drawMesh,0,material,groups[j],count[j],null,ShadowCastingMode.Off,false,0,view,LightProbeUsage.Off);
 else for(int t=0;t<count[j];t++)Graphics.DrawMesh(drawMesh,groups[j][t],material,0,view);
 }}
 void OnDestroy(){foreach(var o in transient)if(o)Destroy(o);}
}
}
