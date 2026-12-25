using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
public class TrackBake {
 const int W=1024,H=6144;
 static Random rng=new Random(671);
 static double Rand(){return rng.NextDouble();}
 static double Sat(double x){return Math.Max(0,Math.Min(x,1));}
 static float[] table=new float[1024*1024];
 static double Noise(double x,double y){
  x+=1024;y+=1024;int a=(int)x,b=(int)y;x-=a;y-=b;
  x*=x*(3-2*x);y*=y*(3-2*y);
  int l=a&1023,r=(a+1)&1023,t=(b&1023)*1024,u=(b+1&1023)*1024;
  return (1-y)*(table[t+l]*(1-x)+table[t+r]*x)+y*(table[u+l]*(1-x)+table[u+r]*x);
 }
 static double Center(double d){
  double[] x={-10.65,-12.5,-14.12,-15.05,-15.55,-16.45,-17.9,-18.6,-19.8,-21.55,-23.1};
  int k=Math.Min(9,(int)(d/10));double f=d/10-k;
  return x[k]+(x[k+1]-x[k])*f;
 }
 static byte Clamp(double v){return (byte)Math.Max(0,Math.Min(255,v));}
 public static void Run(string path,string folder){
  rng=new Random(671);
  for(int i=0;i<table.Length;i++)table[i]=(float)(Rand()*2-1);
  using(var src=new Bitmap(path))
  using(var clip=src.Clone(new Rectangle(2400,3240,640,1760),PixelFormat.Format32bppArgb))
  using(var stones=new BinaryWriter(File.Create(folder+"/rocks.bytes"))){
   var data=clip.LockBits(new Rectangle(0,0,640,1760),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
   byte[] photo=new byte[640*1760*4];Marshal.Copy(data.Scan0,photo,0,photo.Length);clip.UnlockBits(data);
   for(int tile=0;tile<4;tile++){
    float[] z=new float[W*H],tone=new float[W*H],alpha=new float[W*H],rough=new float[W*H];
    byte[] rgb=new byte[W*H*4];
    for(int y=0;y<H;y++){
     double d=tile*25+25.0*y/H,c=Center(d),wander=.11*Noise(12,d*.29)+.04*Math.Sin(d*1.6);
     for(int x=0;x<W;x++){
      int i=W*y+x;
      double s=(x-512)/256.0;
      double band=Math.Abs(s-wander)-.78;
      double wear=Math.Exp(-band*band*38);
      double shoulder=Sat((1.64-Math.Abs(s)+.16*Noise(x*.002,d*.41)+.106*Noise(x*.02,d*6)+.05*Noise(x*.08,d*22))*3);
      alpha[i]=(float)(shoulder*Sat(Math.Min(d,100-d)*.45));
      double dust=Noise(x*.033,d*6), grit=Noise(x*.22,d*47),fine=Rand()-.5;
      z[i]=(float)((.7*dust+grit*.64+fine*.86)*(1-.44*wear)+.65*Noise(x*.09,d*.53)*wear);
      rough[i]=(float)(.85-.21*wear+.10*dust);
      tone[i]=(float)(6*Noise(x*.009,d*.7)+7*dust+5*grit+fine*18+wear*(11+6*Noise(x*.113,d*1.2))+5*Noise(x*.003,d*.24));
      double q=(40+c+s)*12-.5,r=(7+d)*12-.5;
      int j=4*((int)q+640*(int)r);
      q-=(int)q;r-=(int)r;
      for(int k=0;k<3;k++)rgb[i*4+k]=Clamp((1-r)*((1-q)*photo[j+k]+q*photo[j+4+k])+r*((1-q)*photo[j+2560+k]+q*photo[j+2564+k]));
      rgb[i*4+3]=255;
     }
    }
    // Angular gravel, with more coarse fragments between the wheel tracks.
    for(int p=0;p<290000;p++){
     int x=(int)(Rand()*W),y=(int)(Rand()*H);
     if(alpha[y*W+x]<.01||Rand()<(1-rough[y*W+x])*1.7)continue;
     double a=1+Math.Pow(Rand(),5)*6,b=a*(.42+.58*Rand()),co=Math.Cos(p),si=Math.Sin(p),v=Rand()*72-37;
     if(a>6.1&&Rand()<.21&&alpha[y*W+x]>.82){
      stones.Write((float)(tile*25+25.0*y/H));stones.Write((float)((x-512)/256.0));stones.Write((float)(a/256));stones.Write((float)v);
     }
     for(int j=-8;j<=8;j++)for(int k=-8;k<=8;k++){
      if(x+k<0||x+k>=W||y+j<0||y+j>=H)continue;
      double u=(k*co+j*si)/a,t=(j*co-k*si)/b,h=1-u*u-t*t;
      if(h<=0)continue;
      int i=(y+j)*W+x+k;z[i]=(float)Math.Max(z[i],Math.Sqrt(h)*a*.72);tone[i]=(float)(tone[i]*.24+v);
     }
    }
    for(int y=1;y<H-1;y++)for(int x=1;x<W-1;x++){
     int i=y*W+x;
     double dx=(z[i+1]-z[i-1])*.5,dy=(z[i+W]-z[i-W])*.5;
     double lambert=(.82+.44*dx-.36*dy)/Math.Sqrt(1+dx*dx+dy*dy);
     double ao=Math.Max(0,z[i-1]+z[i+1]+z[i-W]+z[i+W]-4*z[i]);
     double light=44*(lambert-.79)-Math.Min(28,ao*3)+(1-rough[i])*18*Math.Pow(Sat(lambert),14);
     for(int k=0;k<3;k++){
      int n=i*4+k;double baseTone=rgb[n]*.24+.76*(k==0?142:k==1?171:191);
      rgb[n]=Clamp(rgb[n]+alpha[i]*(baseTone+tone[i]+light-rgb[n]));
     }
    }
    Buffer.BlockCopy(rgb,W*4,rgb,0,W*4);
    Buffer.BlockCopy(rgb,(H-2)*W*4,rgb,(H-1)*W*4,W*4);
    using(var bmp=new Bitmap(W,H,PixelFormat.Format32bppArgb)){
     var bits=bmp.LockBits(new Rectangle(0,0,W,H),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
     Marshal.Copy(rgb,0,bits.Scan0,rgb.Length);bmp.UnlockBits(bits);
     var encoder=Array.Find(ImageCodecInfo.GetImageEncoders(),e=>e.MimeType=="image/jpeg");
     using(var param=new EncoderParameters(1)){
      param.Param[0]=new EncoderParameter(System.Drawing.Imaging.Encoder.Quality,94L);
      bmp.Save(folder+"/track"+tile+".jpg",encoder,param);
     }
    }
   }
  }
 }
}
