using UnityEngine;
using System;
using System.Runtime.InteropServices;
using System.Collections;

namespace RealScapeIndoor {
public sealed partial class RealScapeIndoorFly {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    // Use the current Unity thread's own player window; do not change other windows.
    [DllImport("user32.dll")] static extern IntPtr GetActiveWindow();
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")] static extern int ReadStyle(IntPtr h,int index);
    [DllImport("user32.dll",EntryPoint="SetWindowLongW")] static extern int SetStyle(IntPtr h,int index,int style);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h,int command);
    [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,System.Text.StringBuilder name,int count);
    const int Style=-16, ResizeFrame=0x40000, MaximizeBox=0x10000;
    IntPtr player;
    bool wasMaximized, changingDisplay, previousFull;
    int savedWidth=1280,savedHeight=720;
    bool CapturePlayer(){
        if(player!=IntPtr.Zero && IsWindow(player))return true;
        var h=GetActiveWindow();if(h==IntPtr.Zero)return false;
        var name=new System.Text.StringBuilder(128);
        GetClassName(h,name,name.Capacity);
        if(name.ToString()!="UnityWndClass")return false;
        player=h;return true;
    }
    void EnableResize(){
        if(!CapturePlayer()||Screen.fullScreen)return;
        int current=ReadStyle(player,Style),next=current|ResizeFrame|MaximizeBox;
        if(next==current)return;
        SetStyle(player,Style,next);
        SetWindowPos(player,IntPtr.Zero,0,0,0,0,0x37); // Recalculate frame without moving or activating.
    }
    IEnumerator ConfigureDisplay(bool maximize){
        changingDisplay=true;
        yield return null;yield return null;
        for(int i=0;i<180&&!CapturePlayer();i++)yield return null;
        if(CapturePlayer()&&!Screen.fullScreen){
            EnableResize();
            if(maximize)ShowWindow(player,3);
        }
        yield return null;yield return null;
        previousFull=Screen.fullScreen;changingDisplay=false;
        Debug.Log($"Display {Screen.width}x{Screen.height} full={previousFull} maximized={IsZoomed(player)} style={ReadStyle(player,Style):X}");
    }
#endif
    void InitDisplay(){
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        if(Application.isBatchMode)return;
        var args=Environment.GetCommandLineArgs();
        bool explicitSize=Array.Exists(args,x=>x=="-screen-width"||x=="-screen-height"||x=="-screen-fullscreen");
        StartCoroutine(ConfigureDisplay(!explicitSize));
#endif
    }
    void DisplayInput(){
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        if(Application.isBatchMode||changingDisplay)return;
        if(previousFull!=Screen.fullScreen){
            previousFull=Screen.fullScreen;
            if(!previousFull)StartCoroutine(ConfigureDisplay(false));
            return;
        }
        if(!Input.GetKeyDown(KeyCode.F11))return;
        if(!Screen.fullScreen){
            wasMaximized=CapturePlayer()&&IsZoomed(player);
            savedWidth=Screen.width;savedHeight=Screen.height;
            if(wasMaximized)ShowWindow(player,9);
            Screen.SetResolution(Display.main.systemWidth,Display.main.systemHeight,FullScreenMode.FullScreenWindow);
            StartCoroutine(ConfigureDisplay(false));
        }else{
            Screen.SetResolution(wasMaximized?1280:savedWidth,wasMaximized?720:savedHeight,FullScreenMode.Windowed);
            StartCoroutine(ConfigureDisplay(wasMaximized));
        }
#endif
    }
}
}
