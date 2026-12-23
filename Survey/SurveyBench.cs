using UnityEngine;
using System.IO;
using System.Collections;
using RealScapeIndoor;
[DefaultExecutionOrder(1000)]
public class SurveyBench:MonoBehaviour{
 Camera manual;
 RealScapeIndoorSite source;
 void LateUpdate(){if(manual){source.CollectPlants();manual.Render();}}
 IEnumerator Start(){
  var fly=GetComponent<RealScapeIndoorFly>();var site=fly.site;
  var path=Path.GetDirectoryName(Application.dataPath);
  Application.runInBackground=true;QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;site.dynamicLOD=true;
  yield return new WaitForSecondsRealtime(2);
  fly.SendMessage("Go",9);
  yield return new WaitForSecondsRealtime(1);
  var root=site.infrastructure;
  var cam=site.view;cam.enabled=false;
  var rt=new RenderTexture(1920,1080,24);cam.targetTexture=rt;manual=cam;source=site;
  bool updated=Path.GetFileName(path)!="Previous";
  fly.SendMessage("SetPilot",updated);
  Debug.Log($"TEST {Screen.width}x{Screen.height} {SystemInfo.graphicsDeviceName} {SystemInfo.graphicsDeviceType} LOD={site.dynamicLOD} vsync={QualitySettings.vSyncCount} colliders={root.GetComponentsInChildren<MeshCollider>().Length}");
  using(var qa=new StreamWriter(Path.Combine(path,"physics.txt"))){
   foreach(var c in root.GetComponentsInChildren<MeshCollider>())qa.WriteLine(c.name+" "+(c.enabled&&c.sharedMesh!=null&&c.bounds.size.sqrMagnitude>0)+" "+c.sharedMesh.triangles.Length/3);
  }
  var end=new WaitForEndOfFrame();
  using(var f=new StreamWriter(Path.Combine(path,"frames.csv"))){
   f.WriteLine("pass,view,ms");
   int[] views={0,2,6,7,8,9,11,12};
   for(int pass=0;pass<3;pass++)for(int i=0;i<views.Length;i++){
    int view=views[pass==1?views.Length-1-i:i];
    fly.SendMessage("Go",view);fly.SendMessage("SetPilot",updated);
    double warm=Time.realtimeSinceStartupAsDouble;
    do{yield return end;}while(Time.realtimeSinceStartupAsDouble-warm<.65);
    if(pass==0){
     RenderTexture.active=rt;
     var pic=new Texture2D(1920,1080,TextureFormat.RGB24,false);
     pic.ReadPixels(new Rect(0,0,1920,1080),0,0);pic.Apply();
     File.WriteAllBytes(Path.Combine(path,"view"+view+".jpg"),pic.EncodeToJPG(90));Destroy(pic);
     RenderTexture.active=null;
    }
    yield return end;
    double start=Time.realtimeSinceStartupAsDouble,last=start;
    do{yield return end;double now=Time.realtimeSinceStartupAsDouble;f.WriteLine(pass+","+view+","+((now-last)*1000).ToString("F5",System.Globalization.CultureInfo.InvariantCulture));last=now;}while(last-start<2);
    f.Flush();
   }
  }
  fly.SendMessage("SetPilot",false);yield return null;fly.SendMessage("SetPilot",true);yield return null;
  if(updated){
   root.transform.Find("Review").gameObject.SetActive(true);
   fly.SendMessage("Go",8);
   yield return new WaitForSecondsRealtime(.6f);yield return end;
   RenderTexture.active=rt;
   var review=new Texture2D(1920,1080,TextureFormat.RGB24,false);
   review.ReadPixels(new Rect(0,0,1920,1080),0,0);review.Apply();
   File.WriteAllBytes(Path.Combine(path,"review.jpg"),review.EncodeToJPG(90));RenderTexture.active=null;
   var ray=root.transform.Find("Survey/Track gate").GetComponent<MeshCollider>();
   Debug.Log("GATE "+ray.Raycast(new Ray(new Vector3(-7.25f,-54.76f,-101),Vector3.back),out var hit,12));
  }
  Debug.Log("BENCH DONE");Application.Quit();
 }
}
