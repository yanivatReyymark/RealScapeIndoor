using UnityEngine;
namespace RealScapeIndoor {
public sealed partial class RealScapeIndoorFly : MonoBehaviour {
 public RealScapeIndoorSite site;
 float pitch,yaw,speed=18,dt=.016f;
 bool hud=true;
 CharacterController body;
 bool walking,legacy;
 int bookmark;
 bool NearB=> (transform.position-RealScapeIndoorCottage.Center-RealScapeIndoorCottage.Offset).sqrMagnitude < (transform.position-RealScapeIndoorCottage.Center).sqrMagnitude;
 public void Compare(){
  if(!walking){legacy=true;EnterCottage(0);return;}
  legacy=!NearB;
  Vector3 target=transform.position+(legacy?1:-1)*RealScapeIndoorCottage.Offset;
  body.enabled=false;
  // The old room has no equipment. Avoid landing inside a bundle on the return trip.
  if(Physics.CheckCapsule(target+Vector3.down*1.32f,target-Vector3.up*.05f,.167f)){
   EnterCottage(bookmark);return;
  }
  transform.position=target;body.enabled=true;
 }
 public void EnterCottage(int room){
  bookmark=room;
  if(!body){
   body=gameObject.AddComponent<CharacterController>();body.radius=.18f;body.height=1.68f;
   body.center=new Vector3(0,-.70f,0);body.skinWidth=.018f;body.stepOffset=.18f;body.minMoveDistance=0;
  }
  body.enabled=false;walking=true;site.view.nearClipPlane=.045f;site.view.fieldOfView=74;
  transform.position=room==0?RealScapeIndoorCottage.World(6,1.55f,-1.57f):RealScapeIndoorCottage.World(-.86f,1.55f,room==1?-1.45f:2f);
  if(legacy)transform.position+=RealScapeIndoorCottage.Offset;
  pitch=room==0?5:0;yaw=22.25f+(room==0?-90:room==1?0:180);
  transform.rotation=Quaternion.Euler(pitch,yaw,0);body.enabled=true;
 }
 public CollisionFlags Walk(Vector3 delta){return body.Move(delta+Vector3.down*(3*Time.deltaTime));}
 void Start(){InitDisplay();Go(0);BuildTrail();
 var args=System.Environment.GetCommandLineArgs();
 if(System.Array.IndexOf(args,"-gravelTour")>=0)TrailTour();
 else if(System.Array.IndexOf(args,"-autoTour")>=0)BeginTour();}
 bool pilot=true,review;
 void SetPilot(bool on){
  pilot=on;
  var r=site.infrastructure.transform;
  r.gameObject.SetActive(true);
  r.Find("Original").gameObject.SetActive(!on);
  r.Find("Survey").gameObject.SetActive(on);
  r.Find("Review").gameObject.SetActive(on&&review);
 }
 void Go(int i){walking=false;legacy=false;if(body)body.enabled=false;site.view.nearClipPlane=.12f;site.view.fieldOfView=56;
 Vector3[] from={new Vector3(64,75,-177),new Vector3(33,-38,-19),new Vector3(3,-42,-43),new Vector3(-19,-39,-147),new Vector3(-115,-29,-55)};
 Vector3[] to={new Vector3(-9,-55,-50),new Vector3(2,-51,-4),new Vector3(-5,-53,-67),new Vector3(-25,-54,-191),new Vector3(-137,-54,-22)};
 if(i==6){transform.position=new Vector3(18,-48,-36);transform.LookAt(new Vector3(5,-49,-22));}
 else if(i==7){transform.position=new Vector3(11,-51.7f,-68);transform.LookAt(new Vector3(2,-53.6f,-66));}
 else if(i==8){transform.position=new Vector3(-2,-49,-115);transform.LookAt(new Vector3(-12,-49,-105));}
 else if(i==9){SetPilot(true);transform.position=new Vector3(-60,-18,70);transform.LookAt(new Vector3(-62,-49,6));}
 else if(i==10){SetPilot(true);transform.position=new Vector3(1,-41,8);transform.LookAt(new Vector3(-12,-48,-2));}
 else if(i==11){SetPilot(true);transform.position=new Vector3(-91,-47,13);transform.LookAt(new Vector3(-109,-52,18));}
 else if(i==12){SetPilot(true);transform.position=new Vector3(-105,-55,17);transform.LookAt(new Vector3(-105,-57.5f,24));}
 else if(i==5){transform.position=RealScapeIndoorCottage.World(19,9,-6);transform.LookAt(RealScapeIndoorCottage.World(0,1,-6));}
 else {transform.position=from[i];transform.LookAt(to[i]);}pitch=transform.eulerAngles.x;yaw=transform.eulerAngles.y;
 }
 void Update(){
 DisplayInput();
 if(Input.GetKeyDown(KeyCode.F1)){help=!help;return;}
 if(help){if(Input.GetKeyDown(KeyCode.Escape))help=false;return;}
 dt=Mathf.Lerp(dt,Time.unscaledDeltaTime,.07f);
 if(Input.GetKeyDown(KeyCode.M))ToggleMap();
 if(Input.GetKeyDown(KeyCode.C))ToggleConfidence();
 if(Input.GetKeyDown(KeyCode.G)){TrailTour();return;}
 if(Input.GetKeyDown(KeyCode.J)&&!site.MapOn)gravel=(gravel+1)%3;
 if(!site.MapOn&&gravel!=0){
 if(Input.GetKeyDown(KeyCode.L))stonePhysics=!stonePhysics;
 if(Input.GetKeyDown(KeyCode.K))KickStone();
 }
 if(TourInput())return;
 for(int i=0;i<5;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)))Go(i);
 if(Input.GetKeyDown(KeyCode.F2))Go(6);
 if(Input.GetKeyDown(KeyCode.F3))Go(7);
 if(Input.GetKeyDown(KeyCode.F4))Go(8);
 if(Input.GetKeyDown(KeyCode.F5))Go(9);
 if(Input.GetKeyDown(KeyCode.F6))Go(10);
 if(Input.GetKeyDown(KeyCode.F7))Go(11);
 if(Input.GetKeyDown(KeyCode.F8))Go(12);
 if(Input.GetKeyDown(KeyCode.P))SetPilot(!pilot);
 if(Input.GetKeyDown(KeyCode.U)){review=!review;SetPilot(true);}
 if(Input.GetKeyDown(KeyCode.F9)){
  Go(8);SetPilot(true);
  transform.position=new Vector3(-2,-51,-94);transform.LookAt(new Vector3(-7,-54,-106));
  pitch=transform.eulerAngles.x;yaw=transform.eulerAngles.y;
 }
 if(Input.GetKeyDown(KeyCode.I))site.infrastructure.SetActive(!site.infrastructure.activeSelf);
 if(Input.GetKeyDown(KeyCode.Alpha0))Go(5);
 if(Input.GetKeyDown(KeyCode.Alpha9))Compare();
 if(walking)legacy=NearB;
 for(int r=0;r<3;r++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha6+r)))EnterCottage(r);
 if(Input.GetMouseButton(1)){yaw+=Input.GetAxisRaw("Mouse X")*2.5f;pitch=Mathf.Clamp(pitch-Input.GetAxisRaw("Mouse Y")*2.5f,-89,89);transform.rotation=Quaternion.Euler(pitch,yaw,0);}
 speed=Mathf.Clamp(speed*Mathf.Pow(1.23f,Input.mouseScrollDelta.y),1,160);
 Vector3 step=transform.forward*Axis(KeyCode.W,KeyCode.S)+transform.right*Axis(KeyCode.D,KeyCode.A)+Vector3.up*Axis(KeyCode.E,KeyCode.Q);
 if(walking){var dir=Quaternion.Euler(0,yaw,0)*new Vector3(Axis(KeyCode.D,KeyCode.A),0,Axis(KeyCode.W,KeyCode.S));Walk(Vector3.ClampMagnitude(dir,1)*(Input.GetKey(KeyCode.LeftShift)?3f:1.6f)*Time.deltaTime);}
 else transform.position+=Vector3.ClampMagnitude(step,1)*speed*(Input.GetKey(KeyCode.LeftShift)?3:1)*Time.deltaTime;
 if(Input.GetKeyDown(KeyCode.V))site.vegetation=!site.vegetation;
 if(Input.GetKeyDown(KeyCode.B))site.dynamicLOD=!site.dynamicLOD;
 if(Input.GetKeyDown(KeyCode.H))hud=!hud;
 if(Input.GetKeyDown(KeyCode.Escape))Application.Quit();
 }
 static int Axis(KeyCode a,KeyCode b)=>(Input.GetKey(a)?1:0)-(Input.GetKey(b)?1:0);
 void OnGUI(){
 DrawHelp();if(help||!hud)return;
 var pos=transform.position;
 GUI.Box(new Rect(14,14,425,121),"RealScape Indoor   |   "+(walking?(NearB?"B • Stage 2":"A • Stage 3"):"ENU")+"   |   "+(site.dynamicLOD?"Dynamic LOD":"Full meshes"));
 GUI.Label(new Rect(28,40,405,24),$"{1/dt:F0} FPS    |    {site.full-site.middle} near  {site.middle} mid  {site.impostorCount} far    |    {(touring ? Rates[rate] : (walking?1.6f:speed)):F1} {(touring?"x":"m/s")}");
 GUI.Label(new Rect(28,61,405,24),$"E {pos.x:F1}     N {pos.z:F1}     U {pos.y:F1} m");
 GUI.Label(new Rect(28,82,400,24),touring?"Space pause   +/- speed   T stop   H HUD":walking?"WASD walk   RMB look   Shift faster   1-5 fly":"WASD move   RMB look   Q/E down/up   Wheel speed");
 GUI.Label(new Rect(28,103,450,24),"P compare    U low confidence    F9 gate    "+(site.infrastructure.activeSelf?(pilot?(review?"SURVEY + ORANGE":"SURVEY"):"PILOT 2"):"OFF"));}
}
}
