using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Starlight {
 // A compact Material-like palette generated from the current cover.
 public class ThemePalette {
  public Dictionary<string,Color> Brushes {get;}=new Dictionary<string,Color>();
  public Color BackdropStart,BackdropMid,BackdropEnd;
  public Color HeroStart,HeroMid,HeroEnd;
  public Color NowStart,NowMid,NowEnd;
  public Color GlowACenter,GlowAEdge,GlowBCenter,GlowBEdge,GlowCCenter,GlowCEdge;
  public static ThemePalette Default {get;}=Create(264,306,0.55,0.52,false);

  static double Clamp(double value,double min,double max){return value<min?min:value>max?max:value;}
  static double Norm(double h){h%=360;return h<0?h+360:h;}
  static Color Hsl(double h,double s,double l,byte alpha=255){
   h=Norm(h);s=Clamp(s,0,1);l=Clamp(l,0,1);
   double c=(1-Math.Abs(2*l-1))*s;double hp=h/60;double x=c*(1-Math.Abs(hp%2-1));double m=l-c/2;
   double r=0,g=0,b=0;
   if(hp<1){r=c;g=x;}else if(hp<2){r=x;g=c;}else if(hp<3){g=c;b=x;}else if(hp<4){g=x;b=c;}else if(hp<5){r=x;b=c;}else{r=c;b=x;}
   return Color.FromArgb(alpha,(byte)Math.Round((r+m)*255),(byte)Math.Round((g+m)*255),(byte)Math.Round((b+m)*255));
  }
  static void RgbToHsl(double r,double g,double b,out double h,out double s,out double l){
   double max=Math.Max(r,Math.Max(g,b)),min=Math.Min(r,Math.Min(g,b));h=0;l=(max+min)/2;
   if(Math.Abs(max-min)<0.0001){s=0;return;}
   double d=max-min;s=l>0.5?d/(2-max-min):d/(max+min);
   if(max==r)h=(g-b)/d+(g<b?6:0);else if(max==g)h=(b-r)/d+2;else h=(r-g)/d+4;h*=60;
  }
  static double Luminance(Color c){double r=c.R/255.0,g=c.G/255.0,b=c.B/255.0;r=r<=0.03928?r/12.92:Math.Pow((r+0.055)/1.055,2.4);g=g<=0.03928?g/12.92:Math.Pow((g+0.055)/1.055,2.4);b=b<=0.03928?b/12.92:Math.Pow((b+0.055)/1.055,2.4);return 0.2126*r+0.7152*g+0.0722*b;}
  static double Contrast(Color a,Color b){double x=Luminance(a),y=Luminance(b);return (Math.Max(x,y)+0.05)/(Math.Min(x,y)+0.05);}

  static ThemePalette Create(double hueA,double hueB,double seedS,double seedL,bool fromCover){
   var p=new ThemePalette();double h=Norm(hueA),h2=Norm(hueB);
   double aS=fromCover?Clamp(seedS*1.12,0.5,0.78):0.48;
   double aL=fromCover?Clamp(seedL*0.82,0.34,0.46):0.42;
   Color primary=Hsl(h,aS,aL);
   while(aL>0.24&&Contrast(primary,Colors.White)<4.5){aL-=0.02;primary=Hsl(h,aS,aL);}

   var b=p.Brushes;
   b["BgBrush"]=Hsl(h,0.4,0.975);
   b["SurfaceBrush"]=Hsl(h,0.3,0.992);
   b["SurfaceLowBrush"]=Hsl(h,0.3,0.972);
   b["SurfaceContainerBrush"]=Hsl(h,0.28,0.946);
   b["SurfaceHighBrush"]=Hsl(h,0.26,0.918);
   b["SurfaceHighestBrush"]=Hsl(h,0.24,0.888);
   b["PrimaryBrush"]=primary;
   b["PrimaryHoverBrush"]=Hsl(h,aS,Math.Min(0.58,aL+0.055));
   b["PrimaryPressedBrush"]=Hsl(h,aS,Math.Max(0.22,aL-0.045));
   b["OnPrimaryBrush"]=Colors.White;
   b["PrimaryContainerBrush"]=Hsl(h,fromCover?0.56:0.44,0.925);
   b["OnPrimaryContainerBrush"]=Hsl(h,0.55,0.20);
   b["PrimaryContainerHoverBrush"]=Hsl(h,fromCover?0.56:0.44,0.885);
   b["PrimaryContainerPressedBrush"]=Hsl(h,fromCover?0.56:0.44,0.845);
   b["SecondaryContainerBrush"]=Hsl(h,0.40,0.925);
   b["OnSecondaryContainerBrush"]=Hsl(h,0.32,0.19);
   b["SecondaryContainerHoverBrush"]=Hsl(h,0.40,0.885);
   b["SecondaryContainerPressedBrush"]=Hsl(h,0.40,0.845);
   b["TertiaryBrush"]=Hsl(h2,0.48,0.42);
   b["TertiaryContainerBrush"]=Hsl(h2,0.48,0.925);
   b["OnTertiaryContainerBrush"]=Hsl(h2,0.50,0.20);
   b["InkBrush"]=Hsl(h,0.22,0.12);
   b["MutedBrush"]=Hsl(h,0.14,0.36);
   b["OutlineBrush"]=Hsl(h,0.10,0.52);
   b["OutlineVariantBrush"]=Hsl(h,0.20,0.82);
   b["ErrorBrush"]=Color.FromRgb(179,38,30);
   b["HeartBrush"]=Color.FromRgb(190,45,68);
   b["InverseBrush"]=Hsl(h,0.22,0.16);
   b["ScrimBrush"]=Hsl(h,0.28,0.10,0x66);
   b["HoverWashBrush"]=Hsl(h,0.62,0.40,0x16);
   b["PressWashBrush"]=Hsl(h,0.62,0.36,0x2A);
   b["SliderTrackBrush"]=Hsl(h,0.20,0.87);
   b["ScrollThumbBrush"]=Hsl(h,0.42,0.52,0x70);
   b["ScrollThumbHoverBrush"]=Hsl(h,0.50,0.44,0xC0);
   b["DividerBrush"]=Hsl(h,0.24,0.86);
   b["PanelGlassBrush"]=Hsl(h,0.48,0.945,0xD9);
   b["PlayerBarBrush"]=Hsl(h,0.38,0.972,0xEB);
   b["LyricsPanelBrush"]=Hsl(h,0.32,0.976,0xE2);
   b["DialogBrush"]=Hsl(h,0.38,0.978,0xFB);
   b["QueueBrush"]=Hsl(h,0.38,0.975,0xF7);
   b["SearchBarBrush"]=Hsl(h,0.35,0.975,0xE6);
   b["GlassBorderBrush"]=Hsl(h,0.30,0.995,0xB8);
   b["HeroInkBrush"]=Hsl(h,0.55,0.18);
   b["HeroMutedBrush"]=Hsl(h,0.38,0.32);
   b["HeroLabelBrush"]=Hsl(h,0.58,0.36);

   p.BackdropStart=Hsl(h,0.55,0.93);
   p.BackdropMid=Hsl(Norm(h+18),0.40,0.975);
   p.BackdropEnd=Hsl(h2,0.48,0.94);
   p.HeroStart=Hsl(h,0.62,0.855);
   p.HeroMid=Hsl(Norm(h+24),0.52,0.905);
   p.HeroEnd=Hsl(h2,0.56,0.865);
   p.NowStart=Hsl(h,0.52,0.91);
   p.NowMid=Hsl(Norm(h+20),0.38,0.958);
   p.NowEnd=Hsl(h2,0.46,0.92);
   p.GlowACenter=Hsl(h,0.78,0.72,0x55);p.GlowAEdge=Hsl(h,0.78,0.72,0x00);
   p.GlowBCenter=Hsl(h2,0.75,0.72,0x4A);p.GlowBEdge=Hsl(h2,0.75,0.72,0x00);
   p.GlowCCenter=Hsl(Norm((h+h2)/2),0.70,0.76,0x40);p.GlowCEdge=Hsl(Norm((h+h2)/2),0.70,0.76,0x00);
   return p;
  }

  public static ThemePalette FromCover(BitmapSource image){
   if(image==null)return Default;
   try{
    int iw=image.PixelWidth,ih=image.PixelHeight;if(iw<2||ih<2)return Default;
    BitmapSource source=image;
    if(image.Format!=PixelFormats.Bgra32&&image.Format!=PixelFormats.Pbgra32)source=new FormatConvertedBitmap(image,PixelFormats.Bgra32,null,0);
    int stride=iw*4;var pixels=new byte[stride*ih];source.CopyPixels(pixels,stride,0);
    const int bins=24;var weight=new double[bins];var sumR=new double[bins];var sumG=new double[bins];var sumB=new double[bins];
    int step=Math.Max(1,Math.Min(iw,ih)/48);
    for(int y=0;y<ih;y+=step){
     int row=y*stride;
     for(int x=0;x<iw;x+=step){
      int i=row+x*4;double a=pixels[i+3]/255.0;if(a<0.5)continue;
      double bb=pixels[i]/255.0,gg=pixels[i+1]/255.0,rr=pixels[i+2]/255.0;
      double hh,ss,ll;RgbToHsl(rr,gg,bb,out hh,out ss,out ll);
      if(ll<0.07||ll>0.94||ss<0.17)continue;
      double center=1.0-Math.Abs(ll-0.55)/0.55;
      double w=ss*(0.35+0.65*Math.Max(0,center));
      int bin=(int)(hh/360.0*bins)%bins;
      weight[bin]+=w;sumR[bin]+=rr*w;sumG[bin]+=gg*w;sumB[bin]+=bb*w;
     }
    }
    int top=-1;for(int i=0;i<bins;i++)if(top<0||weight[i]>weight[top])top=i;
    if(top<0||weight[top]<0.8)return Default;
    int second=-1;double secondWeight=0;
    for(int i=0;i<bins;i++){
     if(weight[i]<=secondWeight)continue;int dist=Math.Abs(i-top);dist=Math.Min(dist,bins-dist);if(dist>=3){second=i;secondWeight=weight[i];}
    }
    double sr=sumR[top]/weight[top],sg=sumG[top]/weight[top],sb=sumB[top]/weight[top];
    double h,s,l;RgbToHsl(sr,sg,sb,out h,out s,out l);
    double h2;
    if(second>=0&&secondWeight>=weight[top]*0.28){
     double qr=sumR[second]/weight[second],qg=sumG[second]/weight[second],qb=sumB[second]/weight[second];double qh,qs,ql;RgbToHsl(qr,qg,qb,out qh,out qs,out ql);h2=qh;
     if(Math.Abs(Norm(h2-h))<24)h2=h+38;
    }else h2=h+38;
    return Create(h,h2,s,l,true);
   }catch{return Default;}
  }
  public ThemePalette Clone(){
   var copy=new ThemePalette();
   foreach(var pair in Brushes)copy.Brushes[pair.Key]=pair.Value;
   copy.BackdropStart=BackdropStart;copy.BackdropMid=BackdropMid;copy.BackdropEnd=BackdropEnd;
   copy.HeroStart=HeroStart;copy.HeroMid=HeroMid;copy.HeroEnd=HeroEnd;
   copy.NowStart=NowStart;copy.NowMid=NowMid;copy.NowEnd=NowEnd;
   copy.GlowACenter=GlowACenter;copy.GlowAEdge=GlowAEdge;
   copy.GlowBCenter=GlowBCenter;copy.GlowBEdge=GlowBEdge;
   copy.GlowCCenter=GlowCCenter;copy.GlowCEdge=GlowCEdge;
   return copy;
  }
 }

 // Cross-fades colour resources on the UI thread. WPF may freeze brushes stored in a
 // ResourceDictionary, so instead of animating those objects we swap fresh resources each
 // frame. Every DynamicResource reference in the window then picks up the new colours.
 public class ThemeController {
  readonly FrameworkElement root;
  readonly DispatcherTimer timer;
  ThemePalette current,from,target;
  DateTime started;
  int duration=680;
  public ThemeController(FrameworkElement root){
   this.root=root;
   current=ThemePalette.Default.Clone();
   timer=new DispatcherTimer(DispatcherPriority.Render){Interval=TimeSpan.FromMilliseconds(15)};
   timer.Tick+=(s,e)=>Tick();
  }
  public void Apply(ThemePalette palette,bool animate,int milliseconds=680){
   if(palette==null)return;
   if(!animate){timer.Stop();current=palette.Clone();ApplyResources(current);return;}
   from=current.Clone();target=palette.Clone();started=DateTime.UtcNow;duration=Math.Max(100,milliseconds);
   if(!timer.IsEnabled)timer.Start();
  }
  void Tick(){
   double raw=(DateTime.UtcNow-started).TotalMilliseconds/duration;
   if(raw>=1){timer.Stop();current=target.Clone();ApplyResources(current);return;}
   double t=raw*raw*(3-2*raw);
   foreach(var key in from.Brushes.Keys)current.Brushes[key]=Lerp(from.Brushes[key],target.Brushes[key],t);
   current.BackdropStart=Lerp(from.BackdropStart,target.BackdropStart,t);current.BackdropMid=Lerp(from.BackdropMid,target.BackdropMid,t);current.BackdropEnd=Lerp(from.BackdropEnd,target.BackdropEnd,t);
   current.HeroStart=Lerp(from.HeroStart,target.HeroStart,t);current.HeroMid=Lerp(from.HeroMid,target.HeroMid,t);current.HeroEnd=Lerp(from.HeroEnd,target.HeroEnd,t);
   current.NowStart=Lerp(from.NowStart,target.NowStart,t);current.NowMid=Lerp(from.NowMid,target.NowMid,t);current.NowEnd=Lerp(from.NowEnd,target.NowEnd,t);
   current.GlowACenter=Lerp(from.GlowACenter,target.GlowACenter,t);current.GlowAEdge=Lerp(from.GlowAEdge,target.GlowAEdge,t);
   current.GlowBCenter=Lerp(from.GlowBCenter,target.GlowBCenter,t);current.GlowBEdge=Lerp(from.GlowBEdge,target.GlowBEdge,t);
   current.GlowCCenter=Lerp(from.GlowCCenter,target.GlowCCenter,t);current.GlowCEdge=Lerp(from.GlowCEdge,target.GlowCEdge,t);
   ApplyResources(current);
  }
  void ApplyResources(ThemePalette p){
   foreach(var pair in p.Brushes)root.Resources[pair.Key]=new SolidColorBrush(pair.Value);
   root.Resources["BackdropBrush"]=Linear(p.BackdropStart,p.BackdropMid,p.BackdropEnd);
   root.Resources["HeroBrush"]=Linear(p.HeroStart,p.HeroMid,p.HeroEnd);
   root.Resources["NowPlayingBrush"]=Linear(p.NowStart,p.NowMid,p.NowEnd);
   root.Resources["GlowABrush"]=Radial(p.GlowACenter,p.GlowAEdge);
   root.Resources["GlowBBrush"]=Radial(p.GlowBCenter,p.GlowBEdge);
   root.Resources["GlowCBrush"]=Radial(p.GlowCCenter,p.GlowCEdge);
  }
  static LinearGradientBrush Linear(Color a,Color b,Color c){
   var brush=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(1,1)};
   brush.GradientStops.Add(new GradientStop(a,0));brush.GradientStops.Add(new GradientStop(b,0.5));brush.GradientStops.Add(new GradientStop(c,1));
   return brush;
  }
  static RadialGradientBrush Radial(Color center,Color edge){
   var brush=new RadialGradientBrush{Center=new Point(0.5,0.5),GradientOrigin=new Point(0.5,0.5),RadiusX=0.5,RadiusY=0.5};
   brush.GradientStops.Add(new GradientStop(center,0));brush.GradientStops.Add(new GradientStop(edge,1));
   return brush;
  }
  static Color Lerp(Color a,Color b,double t){
   return Color.FromArgb((byte)Math.Round(a.A+(b.A-a.A)*t),(byte)Math.Round(a.R+(b.R-a.R)*t),(byte)Math.Round(a.G+(b.G-a.G)*t),(byte)Math.Round(a.B+(b.B-a.B)*t));
  }
 }
}
