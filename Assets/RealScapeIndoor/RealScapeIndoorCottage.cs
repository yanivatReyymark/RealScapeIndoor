using UnityEngine;
namespace RealScapeIndoor {
// Estimated from the relative positions of the tiled and flat roofs in the video.
// Local +X points along the approach, +Z across the partition into room 2.
public static class RealScapeIndoorCottage {
 public static readonly Vector3 Center=new Vector3(-28.7f,-59.43f,-208.6f);
 public static readonly Quaternion Facing=Quaternion.Euler(0,22.25f,0);
 public static Vector3 World(float x,float y,float z)=>Center+Facing*new Vector3(x,y,z);
 public static readonly Vector3 Offset=Facing*new Vector3(0,-.57f,-12);
 public static float Level(Vector3 v){
  v.y=Grade(v,Center);
  return Grade(v,Center+Offset);
 }
 static float Grade(Vector3 v, Vector3 center){
  if(Mathf.Abs(v.x-center.x)>10 || Mathf.Abs(v.z-center.z)>10)return v.y;
  var p=Quaternion.Inverse(Facing)*(v-center);
  float margin=Mathf.Max(Mathf.Abs(p.x)-4.35f,Mathf.Abs(p.z-.15f)-4.55f);
  return Mathf.SmoothStep(center.y-.035f,v.y,Mathf.Clamp01(margin/2.6f));
 }
 [System.Serializable] class Data { public float[] pos,uv;public int[] idx; }
 public static void Add(RealScapeIndoorSite site){
  Build(site,false);
  Build(site,true);
 }
 static void Build(RealScapeIndoorSite site,bool legacy){
  Transform root=new GameObject(legacy?"B | Stage 2 interior":"A | Stage 3 interior").transform;
  root.SetParent(site.transform,false);root.localPosition=legacy?Center+Offset:Center;root.localRotation=Facing;
  foreach(string key in new[]{"CottageInside","CottageOutside"}){
   var data=JsonUtility.FromJson<Data>(Resources.Load<TextAsset>(key+"Mesh").text);
   var vertices=new Vector3[data.pos.Length/3];var uv=new Vector2[vertices.Length];
   for(int i=0;i<vertices.Length;i++){
    vertices[i]=new Vector3(data.pos[i*3],data.pos[i*3+1],data.pos[i*3+2]*(key=="CottageInside"?-1:1));
    uv[i]=new Vector2(data.uv[i*2],1-data.uv[i*2+1]);
   }
   var mesh=site.Keep(new Mesh{name=key,vertices=vertices,uv=uv,triangles=data.idx});
   mesh.RecalculateBounds();
   var go=new GameObject(key);go.transform.SetParent(root,false);
   go.AddComponent<MeshFilter>().sharedMesh=mesh;
   go.AddComponent<MeshRenderer>().sharedMaterial=site.Keep(new Material(site.surface){mainTexture=Resources.Load<Texture2D>(!legacy && key=="CottageInside"?"CottageShell":key)});
  }
  CottageDetail.Add(site,root,legacy);
  void Box(float l,float r,float y,float h,float s,float n){
   var col=root.gameObject.AddComponent<BoxCollider>();
   col.center=new Vector3((l+r)/2,(h+y)/2,(s+n)/2);col.size=new Vector3(r-l,h-y,n-s);
  }
  Box(-3.06f,3.06f,-.25f,0,-3.245f,3.545f);
  Box(-3.06f,3.06f,0,2.7f,-3.245f,-2.985f);
  Box(-3.06f,3.06f,0,1.82f,3.285f,3.545f);
  Box(-3.06f,-.784f,1.82f,2.69f,3.285f,3.545f);
  Box(.588f,3.06f,1.82f,2.69f,3.285f,3.545f);
  Box(-.784f,.588f,2.39f,2.69f,3.285f,3.545f);
  Box(-3.06f,-2.8f,0,2.69f,-2.985f,1.19f);Box(-3.06f,-2.8f,0,2.69f,2.46f,3.285f);
  Box(-3.06f,-2.8f,0,1.28f,1.19f,2.46f);Box(-3.06f,-2.8f,1.84f,2.69f,1.19f,2.46f);
  Box(2.8f,3.06f,0,2.69f,-2.985f,-2.02f);Box(2.8f,3.06f,0,2.69f,-1.12f,1.66f);
  Box(2.8f,3.06f,0,2.69f,2.52f,3.285f);
  Box(2.8f,3.06f,1.87f,2.69f,-2.02f,-1.12f);Box(2.8f,3.06f,1.91f,2.69f,1.66f,2.52f);
  Box(-2.8f,-1.49f,0,2.69f,-.115f,.115f);Box(-.23f,2.8f,0,2.69f,-.115f,.115f);Box(-1.49f,-.23f,2.26f,2.69f,-.115f,.115f);
 }
}
}

