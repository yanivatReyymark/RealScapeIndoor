using UnityEngine;
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using RealScapeIndoor;
public class OutdoorTest:MonoBehaviour {
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
 static void Begin(){if(!Application.isEditor)new GameObject("Bench").AddComponent<OutdoorTest>();}
 IEnumerator Start(){
 string path=Path.Combine(Path.GetDirectoryName(Application.dataPath),"Samples");Directory.CreateDirectory(path);
 Application.logMessageReceived+=(msg,trace,type)=>{if(type!=LogType.Log||msg.StartsWith("TEST")||msg.StartsWith("MEASURE")||msg.StartsWith("BENCH"))File.AppendAllText(Path.Combine(path,"outdoor.txt"),msg+"\n");}; Application.runInBackground=true;Screen.SetResolution(1920,1080,FullScreenMode.Windowed);QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
 yield return new WaitForSecondsRealtime(2);
 var site=UnityEngine.Object.FindFirstObjectByType<RealScapeIndoorSite>();var fly=site.view.GetComponent<RealScapeIndoorFly>();
 Debug.Log($"TEST {site.groundImage.width}x{site.groundImage.height} {site.houseImage.width} {site.crowns.width}  {SystemInfo.graphicsDeviceName} {SystemInfo.graphicsDeviceType} {Screen.width}x{Screen.height} quality {QualitySettings.names[QualitySettings.GetQualityLevel()]} vsync {QualitySettings.vSyncCount} colliders {site.GetComponentsInChildren<MeshCollider>().Length} shaders {site.surface.isSupported} {site.impostor.isSupported}");
 var times=new List<double>(100000);var end=new WaitForEndOfFrame();
 using(var f=new StreamWriter(Path.Combine(path,"frames.csv"))){
 f.WriteLine("pass,view,lod,full,cards,ms");

 int[] views={0,1,2,3,4,11,5,6,7,8,9,10,12,13,14,15,16};
 for(int pass=0;pass<3;pass++)for(int i=0;i<views.Length;i++){
 int view=views[pass%2==0?i:views.Length-1-i];
 fly.SendMessage("Go",(object)0);
 if(view==11)fly.SendMessage("Go",5);
 else if(view>=14){
 var tr=site.view.transform;
 tr.position=view==14?new Vector3(18,-48,-36):view==15?new Vector3(8,-52,-54):new Vector3(-2,-49,-115);
 tr.LookAt(view==14?new Vector3(5,-49,-22):view==15?new Vector3(1,-53.5f,-60):new Vector3(-12,-49,-105));
 }
 else if(view>=12){fly.EnterCottage(view-11);fly.Compare();}
 else if(view<5)fly.SendMessage("Go",view);
 else if(view<8)fly.EnterCottage(view-5);
 else {
 fly.EnterCottage(view==8?1:2);
 var tr=site.view.transform;
 tr.position=RealScapeIndoorCottage.World(view==8?1.9f:1.75f,1.53f,view==8?-1.6f:2.04f);
 tr.LookAt(RealScapeIndoorCottage.World(-2.4f,view==10?3.6f:1.13f,view==8?-1.25f:1.4f));
 }
 site.dynamicLOD=true;
  double t=Time.realtimeSinceStartupAsDouble;
 while(Time.realtimeSinceStartupAsDouble-t<.7)yield return end;
 times.Clear(); double last=Time.realtimeSinceStartupAsDouble;t=last;
 do{yield return end; double now=Time.realtimeSinceStartupAsDouble;times.Add((now-last)*1000);last=now;}while(last-t<2.0);
 Debug.Log($"MEASURE {pass} {view} {site.dynamicLOD} {site.full} {site.impostorCount} mid={site.middle} {times.Count/(last-t):F1} FPS");
 string prefix=$"{pass},{view+1},{(site.dynamicLOD?1:0)},{site.full},{site.impostorCount},";
 foreach(var ms in times)f.WriteLine(prefix+ms.ToString("F5",System.Globalization.CultureInfo.InvariantCulture));f.Flush();
 if(pass==0&&site.dynamicLOD){
 var image=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);image.Apply();File.WriteAllBytes(Path.Combine(path,"view"+(view+1)+".jpg"),image.EncodeToJPG(90));Destroy(image);}
 }}
 void Shot(string key){
 var pic=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
 pic.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);pic.Apply();
 File.WriteAllBytes(Path.Combine(path,key+".jpg"),pic.EncodeToJPG(90));Destroy(pic);
 }
 site.dynamicLOD=true;
 fly.SendMessage("Go",4);
 var camera=site.view.transform;
 int changes=0;int previous=-1;
 for(int j=0;j<=240;j++){
  camera.position=Vector3.Lerp(new Vector3(-70,15,-97),new Vector3(-130,-47,-30),j/240f);
  camera.LookAt(new Vector3(-137,-54,-22));yield return end;
  if(previous!=site.full-site.middle)changes++;
  previous=site.full-site.middle;
  if(j%60==0)Debug.Log($"TEST movement {j} near={previous} middle={site.middle} far={site.impostorCount}");
 }
 Debug.Log($"TEST LOD changes {changes}");
 Shot("orchard");
 for(int k=0;k<3;k++){
 fly.EnterCottage(k);yield return new WaitForSecondsRealtime(1);yield return end;
 double t0=Time.realtimeSinceStartupAsDouble;int nf=0;
 do{yield return end;nf++;}while(Time.realtimeSinceStartupAsDouble-t0<2);
 Debug.Log($"TEST view {k+6} {nf/(Time.realtimeSinceStartupAsDouble-t0):F1} fps {fly.transform.position}");
 Shot("indoor"+k);
 }
 fly.EnterCottage(0);yield return end;
 var legs=new[]{new Vector2(-.86f,-1.57f),new Vector2(-.86f,2.09f),new Vector2(5,2.09f)};
 bool ok=true;
 for(int j=0;j<3;j++){
 var to=RealScapeIndoorCottage.World(legs[j].x,1.54f,legs[j].y);
 for(int step=0;step<200;step++){
 var dir=to-fly.transform.position;dir.y=0;if(dir.magnitude<.03f)break;
 fly.Walk(Vector3.ClampMagnitude(dir,.05f));yield return end;
 }
 var error=Vector3.Distance(fly.transform.position,to);ok&=error<.15f;
 Debug.Log($"TEST leg {j} error {error:F3}m");
 }
 fly.EnterCottage(1);yield return end;
 for(int k=0;k<100;k++){fly.Walk(RealScapeIndoorCottage.Facing*Vector3.left*.04f);yield return end;}
 var local=Quaternion.Inverse(RealScapeIndoorCottage.Facing)*(fly.transform.position-RealScapeIndoorCottage.Center);
 Debug.Log($"TEST wall stop {local}, route {ok}, blocked {local.x> -2.8f&&local.x< -2.45f}");
 Debug.Log("BENCH_COMPLETE");Application.Quit();
 }
}
