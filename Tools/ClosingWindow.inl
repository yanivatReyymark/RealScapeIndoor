#include <commctrl.h>
#pragma comment(lib, "comctl32.lib")
// Only this player's main window. Use standard Windows accessibility for
// the IMGUI player which has no Unity accessibility hierarchy.
static LRESULT CALLBACK WindowProc(HWND h, UINT msg, WPARAM w, LPARAM l, UINT_PTR id, DWORD_PTR) {
    if(msg == WM_GETOBJECT) return DefWindowProcW(h,msg,w,l);
    if(msg == WM_NCDESTROY) RemoveWindowSubclass(h,WindowProc,id);
    return DefSubclassProc(h,msg,w,l);
}
static LRESULT CALLBACK OnCreate(int code, WPARAM w, LPARAM l) {
    if(code==HCBT_CREATEWND){
        HWND h=reinterpret_cast<HWND>(w);
        WCHAR name[64]={};
        GetClassNameW(h,name,64);
        if(!lstrcmpW(name,L"UnityWndClass")) SetWindowSubclass(h,WindowProc,1,0);
    }
    return CallNextHookEx(nullptr,code,w,l);
}
