using System;
using System.IO;
using System.Globalization;
public static class SurfaceGrid {
 const int W=2400,H=1952,N=W*H;
 static double D(string s){return double.Parse(s,CultureInfo.InvariantCulture);}
 static void Disc(bool[] mask,double e,double n,double radius){
    double x=(e+240)*4,y=(146-n)*4,r=radius*4;
    for(int a=Math.Max(0,(int)(x-r));a<W&&a<x+r;a++)
    for(int b=Math.Max(0,(int)(y-r));b<H&&b<y+r;b++){
        double dx=a+.5-x,dy=b+.5-y;
        if(dx*dx+dy*dy<=r*r)mask[a+b*W]=true;
    }
 }
 public static void Path(byte[] ids,double width,int[] xy){
    for(int j=2;j<xy.Length;j+=2){
      double x0=xy[j-2]*2.4,y0=xy[j-1]*1952.0/813,x1=xy[j]*2.4,y1=xy[j+1]*1952.0/813;
      double dx=x1-x0,dy=y1-y0,r=width*2;
      for(int y=(int)System.Math.Max(0,System.Math.Min(y0,y1)-r);y<1952&&y<System.Math.Max(y0,y1)+r;y++)
      for(int x=(int)System.Math.Max(0,System.Math.Min(x0,x1)-r);x<2400&&x<System.Math.Max(x0,x1)+r;x++){
        double a=x+.5-x0,b=y+.5-y0;
        double t=System.Math.Min(1,System.Math.Max(0,(a*dx+b*dy)/(dx*dx+dy*dy)));
        if((a-t*dx)*(a-t*dx)+(b-t*dy)*(b-t*dy)<=r*r)ids[(1951-y)*2400+x]=3;
      }
    }
 }
 public static void Bake(string terrain,string assets,string destination,byte[] manual,byte[] rgb,byte[] angles,byte[] support){
    bool[] tree=new bool[N],roads=new bool[N];
    byte[] ids=new byte[N],confidence=new byte[N],source=new byte[N];
    using(var t=new BinaryReader(File.OpenRead(assets+"/RealScapeIndoor/instances.bytes"))){
        while(t.BaseStream.Position<t.BaseStream.Length){
            double e=t.ReadSingle(),n=t.ReadSingle();t.ReadSingle();double r=t.ReadSingle();
            Disc(tree,e,n,r);t.BaseStream.Position+=16;
        }
    }
    foreach(string line in File.ReadLines(terrain+"/Roads.csv")){
        string[] a=line.Split(',');if(a[0]=="route"||a.Length<6)continue;
        Disc(roads,D(a[2]),D(a[3]),D(a[5])*.5);
    }
    double[] heights=new double[601*489];int j=0,row=0;
    foreach(string line in File.ReadLines(terrain+"/Ground.asc")){
        if(row++<6)continue;
        foreach(string v in line.Split((char[])null,StringSplitOptions.RemoveEmptyEntries))heights[j++]=D(v);
    }
    if(j!=heights.Length)throw new InvalidDataException("DEM size");
    // Local 1.25 m window for illumination, contrast and texture orientation.
    for(int y=0;y<H;y++)for(int x=0;x<W;x++){
       int i=y*W+x,outIndex=(H-1-y)*W+x;
       int r=rgb[4*i+2],g=rgb[4*i+1],b=rgb[4*i];
       double l=(r+2*g+b)/4.0,sum=0,sq=0,dx=0,dy=0,green=0,warm=0;int count=0;
       for(int v=Math.Max(0,y-2);v<=Math.Min(H-1,y+2);v++)
       for(int u=Math.Max(0,x-2);u<=Math.Min(W-1,x+2);u++){
           int p=4*(u+v*W),red=rgb[p+2],gr=rgb[p+1],bl=rgb[p];
           double val=(red+gr*2+bl)/4.0;
           sum+=val;sq+=val*val;count++;
           green+=gr-red;warm+=red-bl;
           if(u>0)dx+=Math.Abs(gr-rgb[p-3]);
           if(v>0)dy+=Math.Abs(gr-rgb[p-4*W+1]);
       }
       double mean=sum/count,contrast=Math.Sqrt(Math.Max(0,sq/count-mean*mean));
       double gain=Math.Min(2.6,Math.Max(.8,95/Math.Max(1,.55*l+.45*mean)));
       double excess=(g-r)*gain,blueGap=(g-b)*gain;
       bool shade=l<48||l<mean*.7, canopy=tree[i];
       bool coarse=contrast>11 && dx+dy>count*10;
       bool directional=Math.Max(dx,dy)>1.6*(Math.Min(dx,dy)+1);
       int col=x/4,top=y/4,h=col+top*601;
       int angle=angles[4*(top*600+col)];
       int hits=0;for(int k=0;k<4;k++)if(support[4*(h+k%2+(k/2)*601)]>127)hits++;
       double slope=Math.Max(Math.Abs(heights[h]-heights[h+1]),Math.Abs(heights[h]-heights[h+601]));
       bool supported=hits>=2 && slope<.22;
       int id=0,src=0,level=0;
       if(manual[outIndex]==3){
          id=3;src=roads[i]?6:3;
       }else if(l>=19 && mean>=23){
          if(excess>2 && blueGap>3){id=6;src=shade?2:1;}
          else if(l>=41 && r>=g-2 && r-b>Math.Max(4,b*.055)){id=1;src=1;}
          else if(green/count>2 && excess>=-2 && blueGap>=-3 && (coarse||directional||canopy||green/count>5)){
              id=6;src=canopy?5:4;
          }else if(canopy && excess>1 && blueGap>=-4 && green>0 && (coarse||mean<75)){
              id=6;src=5;
          }else if(!canopy && l>=42 && excess<2 && warm/count>5 && r>=b-2 &&
                     (supported||directional||contrast<9)){id=1;src=4;}
       }
       if(id!=0){
          level=2;
          if(id==3||roads[i]||shade||angle>=78||src>=4||canopy||(!supported&&angle>=68))level=1;
          else if(supported && angle<65 && src==1 && (id==1?r-b>16:excess>8))level=3;
       }
       ids[outIndex]=(byte)id;confidence[outIndex]=(byte)level;source[outIndex]=(byte)src;
    }
    string folder=destination+"/";
    File.WriteAllBytes(folder+"MaterialENU.bin",ids);
    File.WriteAllBytes(folder+"ConfidenceENU.bin",confidence);
    File.WriteAllBytes(folder+"SourceENU.bin",source);
 }
}
