using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Globalization;
public sealed class MultiView {
 const int W=2400,H=1952,N=W*H;
 readonly Random rnd=new Random(261224);
 readonly List<float[]> rows=new List<float[]>();
 readonly List<int> target=new List<int>();
 sealed class Tree {
   public int feature;public float split,mean;public Tree left,right;
   public float Predict(float[] v){
      var n=this;while(n.left!=null)n=v[n.feature]<n.split?n.left:n.right;
      return n.mean;
   }
 }
 // Randomized decision forest for visible green cover vs exposed field.
 Tree Fit(List<int> ids,int depth){
   int n=ids.Count,pos=0;foreach(var i in ids)pos+=target[i];
   Tree node=new Tree{mean=(float)pos/n};
   if(depth==10||n<36||pos==0||pos==n)return node;
   double best=(double)pos*pos/n+0.05;bool found=false;
   for(int attempt=0;attempt<14;attempt++){
      int f=rnd.Next(10);float split=rows[ids[rnd.Next(n)]][f];
      int a=0,p=0;
      foreach(int i in ids)if(rows[i][f]<split){a++;p+=target[i];}
      if(a<14||a>n-14)continue;
      double score=(double)p*p/a+(double)(pos-p)*(pos-p)/(n-a);
      if(score>best){found=true;best=score;node.feature=f;node.split=split;}
   }
   if(found){
     var l=new List<int>();var r=new List<int>();
     foreach(int i in ids)(rows[i][node.feature]<node.split?l:r).Add(i);
     node.left=Fit(l,depth+1);node.right=Fit(r,depth+1);
   }
   return node;
 }
 static void Features(float[] v,float r,float g,float b){
    float t=r+g+b+1;
    v[0]=r;v[1]=g;v[2]=b;v[3]=r/t;v[4]=g/t;v[5]=b/t;
    v[6]=(g-r)/t;v[7]=(g-b)/t;v[8]=g-r;v[9]=2*g-r-b;
 }
 readonly byte[] lut=new byte[64*64*64];
 int Score(int r,int g,int b){return lut[(r>>2)*4096+(g>>2)*64+(b>>2)];}
 void Train(string folder,byte[] ortho){
    bool[] excluded=new bool[N];
    foreach(string s in File.ReadLines(folder+"/holdout.csv")){
      var a=s.Split(',');int x=int.Parse(a[0]),y=int.Parse(a[1]);
      for(int v=Math.Max(0,y-24);v<=Math.Min(H-1,y+24);v++)
      for(int u=Math.Max(0,x-24);u<=Math.Min(W-1,x+24);u++)excluded[v*W+u]=true;
    }
    // Weak polygon annotations in 1000 x 813 reference pixels, never output labels.
    int[][] boxes={
     new[]{0,523,322,745,442},new[]{0,449,443,740,512},new[]{0,462,590,779,707},
     new[]{0,32,626,180,770},new[]{0,308,730,611,801},new[]{0,241,86,411,186},
     new[]{0,558,273,632,305},new[]{0,760,337,860,441},
     new[]{1,447,31,565,177},new[]{1,692,45,853,210},new[]{1,909,363,995,745},
     new[]{1,866,581,925,763},new[]{1,369,292,397,322},new[]{1,375,351,401,368},
     new[]{1,560,11,690,161},new[]{1,53,425,145,531}};
    foreach(var box in boxes)for(int j=0;j<1800;j++){
       int x=rnd.Next(box[1]*W/1000,box[3]*W/1000);
       int y=rnd.Next(box[2]*H/813,box[4]*H/813);
       if(excluded[y*W+x])continue;
       int k=(y*W+x)*4;
       float[] v=new float[10];Features(v,ortho[k+2],ortho[k+1],ortho[k]);
       rows.Add(v);target.Add(box[0]);
    }
    Console.WriteLine("Training samples "+rows.Count+" green "+target.Sum());
    var forest=new Tree[31];
    for(int t=0;t<forest.Length;t++){
       var bag=new List<int>();for(int i=0;i<10000;i++)bag.Add(rnd.Next(rows.Count));
       forest[t]=Fit(bag,0);
    }
    float[] values=new float[10];
    for(int k=0;k<lut.Length;k++){
       Features(values,4*(k>>12)+2,4*((k>>6)&63)+2,4*(k&63)+2);
       double sum=0;foreach(var tree in forest)sum+=tree.Predict(values);
       lut[k]=(byte)Math.Round(100*sum/forest.Length);
    }
 }
 sealed class Cam {
    public string file;
    public double[] R,T,C;
    public int station;
 }
 static List<Cam> Cameras(string root){
    var list=new List<Cam>();
    using(var f=new BinaryReader(File.OpenRead(root+"/images.bin"))){
       long n=f.ReadInt64();
       for(long i=0;i<n;i++){
          f.ReadInt32();double w=f.ReadDouble(),x=f.ReadDouble(),y=f.ReadDouble(),z=f.ReadDouble();
          var T=new[]{f.ReadDouble(),f.ReadDouble(),f.ReadDouble()};f.ReadInt32();
          string name="";byte c;while((c=f.ReadByte())!=0)name+=(char)c;
          long count=f.ReadInt64();f.BaseStream.Position+=count*24;
          var R=new[]{1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w),2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w),2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)};
          double[] C=new double[3];
          for(int j=0;j<3;j++)C[j]=-T[0]*R[j]-T[1]*R[j+3]-T[2]*R[j+6];
          list.Add(new Cam{file=name,C=C,R=R,T=T});
       }
    }
    return list.OrderBy(g=>g.file,StringComparer.Ordinal).ToList();
 }

 public void Run(string folder,string root,string baseline,string output,byte[] ortho){
    Train(folder,ortho);
    var model=root+"/work/source/colmap_model_enu";
    var images=Cameras(model);
    double focal,radial,cx,cy;
    using(var f=new BinaryReader(File.OpenRead(model+"/cameras.bin"))){
      if(f.ReadInt64()!=1)throw new Exception("Need single camera");
      f.ReadInt32();
      if(f.ReadInt32()!=2||f.ReadInt64()!=8192||f.ReadInt64()!=6144)throw new Exception("Expected SIMPLE_RADIAL");
      focal=f.ReadDouble();cx=f.ReadDouble();cy=f.ReadDouble();radial=f.ReadDouble();
    }
    var stations=new List<double[]>();
    foreach(var cam in images){
       int s=stations.FindIndex(p=>Math.Pow(p[0]-cam.C[0],2)+Math.Pow(p[1]-cam.C[1],2)<16);
       if(s<0){s=stations.Count;stations.Add(cam.C);}
       cam.station=s;
    }
    if(stations.Count>31)throw new Exception("Station overflow");
    Console.WriteLine(images.Count+" images, "+stations.Count+" stations");
    var height=new double[601*489];
    using(var bin=new BinaryReader(File.OpenRead(root+"/work/RealScapeIndoor/Assets/RealScapeIndoor/h2.bytes")))
       for(int i=0;i<height.Length;i++)height[i]=bin.ReadDouble();
    var ids=File.ReadAllBytes(baseline+"/MaterialENU.bin");
    var levels=File.ReadAllBytes(baseline+"/ConfidenceENU.bin");
    var sources=File.ReadAllBytes(baseline+"/SourceENU.bin");
    var votes=new byte[N];var pos=new byte[N];var neg=new byte[N];var masks=new int[N];
    var h=new float[N];var best=new byte[N];var seen=new byte[N];var margins=new float[N];
    var tile=new byte[150994998];
    var stats=new List<string>{"photo,station,visible_samples"};
    for(int y=0;y<H;y++)for(int x=0;x<W;x++){
       int i=y*W+x,k=y/4*601+x/4;
       double a=(x%4+.5)/4,b=(y%4+.5)/4;
       h[i]=(float)((1-b)*((1-a)*height[k]+a*height[k+1])+b*((1-a)*height[k+601]+a*height[k+602]));
    }
    // One sample per station and cell. Pick the most central view in overlaps.
    for(int st=0;st<stations.Count;st++){
       Array.Clear(margins,0,N);
       foreach(var cam in images.Where(c=>c.station==st)){
          var R=cam.R;var T=cam.T;var C=cam.C;
          string path=root+"/work/full/"+cam.file+".bmp";
          using(var stream=File.OpenRead(path)){
            if(stream.Length!=tile.Length)throw new InvalidDataException(path);
            int off=0;while(off<tile.Length){int l=stream.Read(tile,off,tile.Length-off);if(l==0)throw new EndOfStreamException();off+=l;}
          }
          if(BitConverter.ToInt32(tile,18)!=8192||BitConverter.ToInt32(tile,22)!=6144||BitConverter.ToInt32(tile,10)!=54)throw new InvalidDataException(path);
          int covered=0;
          for(int y=0;y<H;y++){
             double n=145.875-y*.25;
             for(int x=0;x<W;x++){
                int i=y*W+x;
                double e=x*.25-239.875,u=h[i],dz=C[2]-u;
                double d=R[6]*e+R[7]*n+R[8]*u+T[2];
                if(d<=2||dz<=0)continue;
                double p=(R[0]*e+R[1]*n+R[2]*u+T[0])/d;
                if(Math.Abs(p)>.75)continue;
                double q=(R[3]*e+R[4]*n+R[5]*u+T[1])/d;
                if(Math.Abs(q)>.56)continue;
                double f=focal*(1+radial*(p*p+q*q));
                int col=(int)(cx+f*p+.5),row=(int)(cy+f*q+.5);
                if(col<38||col>=8154||row<38||row>=6106)continue;
                double de=e-C[0],dn=n-C[1];
                if(de*de+dn*dn>40*dz*dz)continue; // Incidence under 81 degrees.
                covered++;
                float margin=(float)(1-p*p-q*q);
                if(margin<=margins[i])continue;
                int step=Math.Max(1,Math.Min(12,(int)(.10*f/d)));
                int r=0,g=0,b=0;
                for(int a=-1;a<=1;a++)for(int l=-1;l<=1;l++){
                    int k=54+3*((6143-row+step*a)*8192+col+step*l);
                    b+=tile[k];g+=tile[k+1];r+=tile[k+2];
                }
                if(r+g+b<9*44||r+g+b>9*726)continue;
                margins[i]=margin;best[i]=(byte)Score(r/9,g/9,b/9);
             }
          }
          stats.Add(cam.file+","+st+","+covered);
       }
       var center=stations[st];
       for(int i=0;i<N;i++)if(margins[i]>0){
          seen[i]++;
          double e=(i%W)*.25-239.875,n=145.875-i/W*.25;
          double a=center[0]-e,b=center[1]-n,c=center[2]-h[i],len=a*a+b*b+c*c;
          bool different=true;
          for(int t=0;t<st;t++)if((masks[i]&(1<<t))!=0){
             double x=stations[t][0]-e,y=stations[t][1]-n,z=stations[t][2]-h[i];
             double dot=a*x+b*y+c*z;
             if(dot>0&&dot*dot>.98514786*len*(x*x+y*y+z*z)){different=false;break;}
          }
          if(!different)continue;
          masks[i]|=1<<st;votes[i]++;
          if(best[i]>=80)pos[i]++;
          if(best[i]<=20)neg[i]++;
       }
    }
    File.WriteAllLines(output+"/photos.csv",stats);

    byte[] viewGrid=new byte[N],scores=new byte[N],agreement=new byte[N];
    for(int i=0;i<N;i++){
       int j=(H-1-i/W)*W+i%W;
       int score=Score(ortho[4*i+2],ortho[4*i+1],ortho[4*i]);
       int v=votes[i],agree=Math.Max(pos[i],neg[i]),candidate=pos[i]>neg[i]?6:1;
       viewGrid[j]=(byte)v;scores[j]=(byte)score;agreement[j]=(byte)agree;
       if(ids[j]==3||levels[j]>1)continue;
       bool strong=candidate==6?score>=80:score<=20;
       bool plausible=candidate==6?score>=55:score<=45;
       int light=ortho[4*i+2]+ortho[4*i+1]+ortho[4*i];
       int red=ortho[4*i+2],green=ortho[4*i+1],blue=ortho[4*i];
       if(light<63||light>683)continue;
       // Reject bluish/neutral shadows and bright objects absent from the training classes.
       if(candidate==6 && (green<=red+1||green<blue-2))continue;
       if(candidate==1 && (red<=blue+6||green>red+1))continue;
       bool consensus=v>=2&&agree*5>=v*4;
       if(consensus && plausible){
          if(ids[j]==candidate){
             if(strong){levels[j]=2;sources[j]=7;}
          }else if(strong && (ids[j]==0||agree>=3)){
             ids[j]=(byte)candidate;
             levels[j]=(byte)(agree>=3?2:1);sources[j]=7;
          }
       }
    }
    File.WriteAllBytes(output+"/MaterialENU.bin",ids);
    File.WriteAllBytes(output+"/ConfidenceENU.bin",levels);
    File.WriteAllBytes(output+"/SourceENU.bin",sources);
    File.WriteAllBytes(output+"/ViewsENU.bin",viewGrid);
    File.WriteAllBytes(output+"/forest.lut",lut);
    File.WriteAllBytes(output+"/Score.bin",scores);
    File.WriteAllBytes(output+"/Agreement.bin",agreement);
 }
}
