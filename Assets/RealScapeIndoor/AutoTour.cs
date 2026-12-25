using UnityEngine;
using C = RealScapeIndoor.RealScapeIndoorCottage;

namespace RealScapeIndoor {
public sealed partial class RealScapeIndoorFly {
    const float FlightSeconds = 32f, WalkSeconds = 10.2375f;
    static readonly float[] Rates = { .5f, 1f, 1.5f, 2f };
    static readonly Vector3[] Route = {
        new Vector3(64,75,-177), new Vector3(-80,12,-80),
        new Vector3(-60,-18,70), new Vector3(33,-27,-19),
        new Vector3(3,-33,-75), new Vector3(-19,-33,-147),
        C.World(19,9,-6), C.World(11,4,-1.57f), C.World(6,1.55f,-1.57f)
    };
    static readonly Vector3[] Interest = {
        new Vector3(-9,-55,-50), new Vector3(-100,-55,8),
        new Vector3(-62,-49,6), new Vector3(2,-51,-4),
        new Vector3(-9,-53,-106), new Vector3(-25,-54,-191),
        C.World(0,1,-6), C.World(0,1,-1.57f), C.World(0,1,-1.57f)
    };
    bool touring, paused;
    float elapsed;
    int rate = 1;

    void BeginTour() {
        trail=false;Go(0);
        elapsed = 0;
        touring = true;
        paused = false;
        Debug.Log("Auto Tour started");
    }
    void EndTour() {
        trail=touring = paused = false;
        // Resume at the current pose, including negative pitch above the horizon.
        yaw = transform.eulerAngles.y;
        pitch = Mathf.DeltaAngle(0,transform.eulerAngles.x);
    }
    static Quaternion ViewAt(int i) => i == Route.Length-1
        ? C.Facing * Quaternion.Euler(5,-90,0)
        : Quaternion.LookRotation(Interest[i]-Route[i]);

    void FlyRoute(float seconds) {
        float s = seconds * (Route.Length-1) / FlightSeconds;
        int i = Mathf.Min((int)s,Route.Length-2);
        float t = s-i, u = 1-t;
        Vector3 a=Route[i], b=Route[i+1];
        // Cubic Hermite, with a level handoff to the character controller.
        Vector3 v0 = i==0 ? Vector3.zero : (b-Route[i-1])*.5f;
        Vector3 v1 = i+2==Route.Length ? Vector3.zero : (Route[i+2]-a)*.5f;
        transform.position = Vector3.Lerp(a,b,t*t*(3-2*t)) + t*u*(u*v0-t*v1);
        transform.rotation = Quaternion.Slerp(ViewAt(i),ViewAt(i+1),Mathf.SmoothStep(0,1,t));
        site.view.fieldOfView = Mathf.SmoothStep(56,74,(seconds-FlightSeconds+4)/4);
    }
    static Vector3 IndoorTarget(float d) {
        if(d<6.86f) return C.World(6-d,1.55f,-1.57f);
        if(d<10.52f) return C.World(-.86f,1.55f,d-8.43f);
        return C.World(d-11.38f,1.55f,2.09f);
    }
    float TourDuration=>trail?TrackTime:FlightSeconds+WalkSeconds;
    void AdvanceTour(float delta) {
        if(paused || help) return;
        elapsed = Mathf.Min(TourDuration,elapsed+Mathf.Min(.05f,delta)*Rates[rate]);
        if(trail){TrailPose(elapsed*1.6f);if(elapsed>=TrackTime)EndTour();return;}
        if(elapsed<FlightSeconds) { FlyRoute(elapsed); return; }
        if(!walking) EnterCottage(0);
        float d=(elapsed-FlightSeconds)*1.6f;
        Vector3 step=IndoorTarget(d)-transform.position;
        step.y=0;
        Walk(Vector3.ClampMagnitude(step,.18f));
        float angle=-90+90*Mathf.SmoothStep(0,1,(d-5.9f)/1.6f)+90*Mathf.SmoothStep(0,1,(d-9.6f)/1.65f);
        transform.rotation=C.Facing*Quaternion.Euler(5,angle,0);
        if(elapsed>=TourDuration) {
            Debug.Log($"Auto Tour finished at {transform.position:F3}");
            EndTour();
        }
    }
    bool TourInput() {
        if(Input.GetKeyDown(KeyCode.T)) {
            if(touring) EndTour(); else BeginTour();
            return true;
        }
        if(!touring) return false;
        if(Input.GetKeyDown(KeyCode.Escape)) { EndTour(); return true; }
        if(Input.GetMouseButton(1) || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.S)
            || Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.E)
            || Input.mouseScrollDelta.y!=0) { EndTour(); return false; }
        for(int i=0;i<10;i++) {
            if(Input.GetKeyDown(KeyCode.Alpha0+i) || (i<8 && Input.GetKeyDown(KeyCode.F2+i))) {
                EndTour(); return false;
            }
        }
        if(Input.GetKeyDown(KeyCode.Space)) paused=!paused;
        if(Input.GetKeyDown(KeyCode.Equals)||Input.GetKeyDown(KeyCode.KeypadPlus)) rate=Mathf.Min(rate+1,Rates.Length-1);
        if(Input.GetKeyDown(KeyCode.Minus)||Input.GetKeyDown(KeyCode.KeypadMinus)) rate=Mathf.Max(rate-1,0);
        if(Input.GetKeyDown(KeyCode.H)) hud=!hud;
        if(Application.isFocused || Application.isBatchMode) AdvanceTour(Time.unscaledDeltaTime);
        return true;
    }
    void DrawTour(float width,float height) {
        if(!touring) {
            if(GUI.Button(new Rect(width-150,60,136,40),"Auto Tour   T",button)) BeginTour();
            return;
        }
        float x=(width-500)/2, y=height-94;
        Fill(new Rect(x,y,500,80),new Color(.045f,.10f,.125f,.94f));
        Fill(new Rect(x,y,500*elapsed/(TourDuration),4),new Color(.31f,.83f,.69f));
        GUI.Label(new Rect(x+10,y+6,480,28),$"AUTO TOUR    /    {(trail?"Gravel":walking?"House A":"Flight")}    {elapsed:0} / {TourDuration:0} s    {Rates[rate]:0.#}x",keys);
        if(GUI.Button(new Rect(x+10,y+36,140,35),paused?"Resume":"Pause",button)) paused=!paused;
        if(GUI.Button(new Rect(x+155,y+36,55,35),"-",button)) rate=Mathf.Max(0,rate-1);
        if(GUI.Button(new Rect(x+215,y+36,55,35),"+",button)) rate=Mathf.Min(Rates.Length-1,rate+1);
        if(GUI.Button(new Rect(x+275,y+36,105,35),hud?"Hide FPS":"Show FPS",button)) hud=!hud;
        if(GUI.Button(new Rect(x+385,y+36,105,35),"Stop",button)) EndTour();
    }
}
}
