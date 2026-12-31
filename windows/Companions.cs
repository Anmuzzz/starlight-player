using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using Path=System.IO.Path;
using Brush=System.Windows.Media.Brush;

namespace Starlight {
 public class CompanionPrefs{
  public bool Enabled{get;set;}=true;
  public bool QuickControls{get;set;}=true;
  public bool Hats{get;set;}=true;
  
  public int Corner{get;set;}
  public double? X{get;set;}
  public double? Y{get;set;}
  public double Size{get;set;}=190;
  public int[] Pets{get;set;}=new int[5];
  public int Fed{get;set;}
 }
 public sealed class Companions:IDisposable {
  readonly MainViewModel vm;
  readonly Window parent;
  Window overlay,settings,controls;
  readonly DispatcherTimer timer=new DispatcherTimer(DispatcherPriority.Background);
  readonly Stopwatch clock=Stopwatch.StartNew();
  readonly Random random=new Random();
  readonly string path=Path.Combine(AppPaths.Root,"companions.json");
  CompanionPrefs prefs=new CompanionPrefs();
  readonly int pid=Process.GetCurrentProcess().Id;
  bool disposed;
  readonly string[] names={"Искрик","Облачко","Лунолис","Мятлик","Кометка"};
  readonly string[] colors={"#FFBF78","#8FE2FF","#BE9BFF","#8FE5C1","#FE91BB"};
  static T Load<T>(string file)where T:class{
   return (T)System.Windows.Markup.XamlReader.Parse(File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,file)));
  }
  static Brush ColorOf(string c)=>(Brush)new BrushConverter().ConvertFromString(c);
  [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr h,int index);
  [DllImport("user32.dll")]static extern int SetWindowLong(IntPtr h,int index,int value);
  public Companions(Window owner,MainViewModel model){
   vm=model;parent=owner;
   try{if(File.Exists(path))prefs=new JavaScriptSerializer().Deserialize<CompanionPrefs>(File.ReadAllText(path))??new CompanionPrefs();}catch{}
   if(prefs.Pets==null||prefs.Pets.Length!=5)prefs.Pets=new int[5];
   prefs.Size=Math.Max(110,Math.Min(340,prefs.Size));prefs.Corner=Math.Max(0,Math.Min(5,prefs.Corner));
   timer.Interval=TimeSpan.FromMilliseconds(20);timer.Tick+=(s,e)=>Frame();
   SystemParameters.StaticPropertyChanged+=DisplayChanged;
   owner.Loaded+=(s,e)=>Refresh();
  }
  void DisplayChanged(object sender,System.ComponentModel.PropertyChangedEventArgs e){
   if(e.PropertyName=="WorkArea"&&!disposed)parent.Dispatcher.BeginInvoke(new Action(Refresh));
  }
  void Save(){
   try{
    string temp=path+"."+pid+".tmp";File.WriteAllText(temp,new JavaScriptSerializer().Serialize(prefs));
    if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
   }catch{vm.Notify("Не удалось сохранить настройки спутника.");}
  }
  void QuickSeek(double seconds){
   if(vm.CurrentTrack==null||vm.IsDownloading||vm.SourceBlocked||vm.DurationSeconds<=0)return;
   vm.SeekTo(vm.PositionSeconds+seconds);
  }
  Window MakeControls(){
   var w=Load<Window>("shark-controls.xaml");
   w.DataContext=vm;
   w.SourceInitialized+=(s,e)=>{
    var h=new WindowInteropHelper(w).Handle;
    SetWindowLong(h,-20,GetWindowLong(h,-20)|0x08000000|0x80);
   };
   ((Button)w.FindName("BackTen")).Click+=(s,e)=>QuickSeek(-10);
   ((Button)w.FindName("ForwardTen")).Click+=(s,e)=>QuickSeek(10);
   if(parent is Shell shell)shell.AttachSeek((Slider)w.FindName("MiniSeek"));
   w.PreviewMouseWheel+=(s,e)=>{vm.Volume+=e.Delta/120.0*4;e.Handled=true;};
   return w;
  }
  bool dragging;
  Point grab;
  Rect WorkArea(double x,double y){
   var matrix=PresentationSource.FromVisual(parent)?.CompositionTarget?.TransformToDevice??Matrix.Identity;
   var screen=System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point((int)(x*matrix.M11),(int)(y*matrix.M22))).WorkingArea;
   return new Rect(screen.X/matrix.M11,screen.Y/matrix.M22,screen.Width/matrix.M11,screen.Height/matrix.M22);
  }
  void Place(double x,double y,Rect area){
   double above=controls==null?0:controls.Height+4;
   overlay.Left=Math.Max(area.Left+5,Math.Min(area.Right-overlay.Width-5,x));
   overlay.Top=Math.Max(area.Top+above+5,Math.Min(area.Bottom-overlay.Height-5,y));
   if(controls!=null){
    controls.Left=Math.Max(area.Left+5,Math.Min(area.Right-controls.Width-5,overlay.Left+(overlay.Width-controls.Width)/2));
    controls.Top=overlay.Top-above;
   }
  }
  void Remember(){
   if(overlay==null)return;
   prefs.X=overlay.Left;prefs.Y=overlay.Top;
  }
  void UpdateInteraction(){
   bool free=prefs.Corner==4;
   overlay.IsHitTestVisible=free;
   ((Image)overlay.Content).IsHitTestVisible=free;
   overlay.Cursor=free?System.Windows.Input.Cursors.SizeAll:null;
   var handle=new WindowInteropHelper(overlay).Handle;
   if(handle==IntPtr.Zero)return;
   int style=GetWindowLong(handle,-20)|0x08000000|0x80;
   SetWindowLong(handle,-20,free?style&~0x20:style|0x20);
  }
  void AttachDrag(Window w){
   w.SourceInitialized+=(s,e)=>UpdateInteraction();
   w.MouseLeftButtonDown+=(s,e)=>{
    if(prefs.Corner!=4)return;
    grab=e.GetPosition(w);dragging=w.CaptureMouse();e.Handled=true;
   };
   w.MouseMove+=(s,e)=>{
    if(!dragging||prefs.Corner!=4||overlay!=w)return;
    if(e.LeftButton!=System.Windows.Input.MouseButtonState.Pressed){w.ReleaseMouseCapture();return;}
    var p=e.GetPosition(w);
    double x=w.Left+p.X,y=w.Top+p.Y;
    Place(x-grab.X,y-grab.Y,WorkArea(x,y));
   };
   w.MouseLeftButtonUp+=(s,e)=>{if(dragging){w.ReleaseMouseCapture();e.Handled=true;}};
   w.LostMouseCapture+=(s,e)=>{if(dragging){dragging=false;Remember();Save();}};
   w.MouseRightButtonUp+=(s,e)=>{
    if(prefs.Corner!=4)return;
    Remember();prefs.Corner=5;
    if(settings!=null)((ComboBox)settings.FindName("Corner")).SelectedIndex=5;
    Refresh();Save();e.Handled=true;
   };
  }
  void Refresh(){
   if(disposed)return;
   if(!prefs.Enabled||!prefs.QuickControls){controls?.Close();controls=null;}
   if(prefs.Enabled){
    if(overlay==null){

     overlay=new Window{WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=Brushes.Transparent,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,ShowActivated=false,Topmost=true,Focusable=false,IsHitTestVisible=false,Content=Shark(),Title="Блохэй"};
     AttachDrag(overlay);
    }
    var a=SystemParameters.WorkArea;double width=prefs.Size,height=width*0.5625;
    overlay.Height=height;overlay.Width=width;
    if(prefs.QuickControls&&controls==null)controls=MakeControls();
    if(prefs.Corner>=4){
     double x=prefs.X??a.Right-width-8,y=prefs.Y??a.Bottom-height-5;
     Place(x,y,WorkArea(x+width/2,y+height/2));
    }else{
     Place(prefs.Corner%2==1?a.Left+8:a.Right-width-8,prefs.Corner>=2?a.Top+8+(controls==null?0:controls.Height+4):a.Bottom-height-5,a);
    }
    if(!overlay.IsVisible)overlay.Show();
    UpdateInteraction();
    if(controls!=null&&!controls.IsVisible)controls.Show();
   }else if(overlay!=null){overlay.Close();overlay=null;}
   parent.Resources["HatVisibility"]=prefs.Hats?Visibility.Visible:Visibility.Collapsed;
   if(settings!=null)timer.Start();else timer.Stop();
  }
  static Image Shark(){
   var source=new System.Windows.Media.Imaging.BitmapImage();
   source.BeginInit();
   source.CacheOption=System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
   source.DecodePixelWidth=720;
   source.UriSource=new Uri(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"blahaj.png"));
   source.EndInit();source.Freeze();
   var image=new Image{Source=source,Stretch=Stretch.Uniform,IsHitTestVisible=false};
   RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.HighQuality);
   return image;
  }
  void Frame(){gameTick?.Invoke(clock.Elapsed.TotalSeconds);}
  Action<double> gameTick;
  public void Open(){
   if(settings!=null){settings.Activate();return;}
   var win=Load<Window>("companions.xaml");settings=win;win.Owner=parent;
   ((ContentControl)win.FindName("Preview")).Content=Shark();
   var enable=(CheckBox)win.FindName("EnabledModel");enable.IsChecked=prefs.Enabled;
   var quick=(CheckBox)win.FindName("Quick");quick.IsChecked=prefs.QuickControls;
   quick.Click+=(s,e)=>{prefs.QuickControls=quick.IsChecked==true;Refresh();Save();};
   var hats=(CheckBox)win.FindName("Hats");hats.IsChecked=prefs.Hats;
   var corner=(ComboBox)win.FindName("Corner");corner.SelectedIndex=prefs.Corner;
   var scale=(Slider)win.FindName("Scale");scale.Value=prefs.Size;
   enable.Click+=(s,e)=>{prefs.Enabled=enable.IsChecked==true;Refresh();Save();};
   hats.Click+=(s,e)=>{prefs.Hats=hats.IsChecked==true;Refresh();Save();};
   corner.SelectionChanged+=(s,e)=>{
    if(corner.SelectedIndex<0)return;
    if(corner.SelectedIndex>=4&&(prefs.Corner<4||corner.SelectedIndex==5))Remember();
    prefs.Corner=corner.SelectedIndex;Refresh();Save();
   };
   scale.ValueChanged+=(s,e)=>{prefs.Size=scale.Value;Refresh();};
   ((Button)win.FindName("Studio")).Click+=(s,e)=>{win.Close();vm.StudioCommand.Execute(null);};
   var food=(ComboBox)win.FindName("Food");
   var feed=(Button)win.FindName("Feed");
   var capture=(Button)win.FindName("Catch");
   var ring=(Ellipse)win.FindName("Ring");
   var hint=(TextBlock)win.FindName("Hint");
   var stock=(TextBlock)win.FindName("Stock");
   var xp=(ProgressBar)win.FindName("XP");
   var count=(TextBlock)win.FindName("Count");
   var levelLabel=(TextBlock)win.FindName("Level");
   var chew=(ScaleTransform)win.FindName("Chew");
   var bounce=(ScaleTransform)win.FindName("Bounce");
   var fur=(Rectangle)win.FindName("Fur");
   var ears=(System.Windows.Shapes.Path)win.FindName("Ears");
   var head=(Rectangle)win.FindName("ZombieHead");
   Action update=()=>{
    int total=prefs.Pets.Sum(),lv=1+prefs.Fed/5;
    stock.Text="✦  "+total;
    int selected=food.SelectedIndex;
    food.Items.Clear();
    for(int i=0;i<names.Length;i++)food.Items.Add(names[i]+"  × "+prefs.Pets[i]);
    food.SelectedIndex=selected>=0&&prefs.Pets[selected]>0?selected:Array.FindIndex(prefs.Pets,v=>v>0);
    feed.IsEnabled=total>0;
    count.Text="До уровня "+(lv+1)+" ещё "+(5-prefs.Fed%5);
    levelLabel.Text="Зомби · ур. "+lv;
    xp.Value=prefs.Fed%5;
    head.Fill=ColorOf(new[]{"#92DCAC","#73E1D2","#A0C2FF","#DCB3FF","#F9AECD"}[(lv-1)%5]);
   };
   feed.Click+=(s,e)=>{
    int i=food.SelectedIndex;if(i<0||prefs.Pets[i]<=0)return;
    prefs.Pets[i]--;prefs.Fed++;
    chew.BeginAnimation(ScaleTransform.ScaleYProperty,new DoubleAnimation(1,.7,TimeSpan.FromSeconds(.15)){AutoReverse=true,RepeatBehavior=new RepeatBehavior(2),FillBehavior=FillBehavior.Stop});
    update();Save();
   };
   double start=-1,diameter=200,period=2;
   int kind=0;
   Action<double> setRing=size=>{
    diameter=size;ring.Height=ring.Width=size;Canvas.SetLeft(ring,183-size/2);Canvas.SetTop(ring,109-size/2);
   };
   setRing(192);
   gameTick=now=>{
    if(start<0)return;
    setRing(146+53*Math.Cos((now-start)*Math.PI*2/period));
    bounce.ScaleY=1+.038*Math.Sin(now*8);
   };
   capture.Click+=(s,e)=>{
    if(start<0){
     int r=random.Next(100);kind=r<35?0:r<61?1:r<80?2:r<94?3:4;
     period=2.6-kind*.24;start=clock.Elapsed.TotalSeconds;
     fur.Fill=ears.Fill=ColorOf(colors[kind]);ring.Stroke=Brushes.White;
     hint.Text=names[kind]+" · совмести белое кольцо с зелёным";
     setRing(199);capture.Content="Поймать";return;
    }
    start=-1;bounce.ScaleY=1;capture.Content="Ещё попытка";
    if(Math.Abs(diameter-146)<=14){
     prefs.Pets[kind]++;food.SelectedIndex=kind;
     hint.Text=names[kind]+" теперь в коллекции!";ring.Stroke=Brushes.Aquamarine;
     update();Save();
    }else{hint.Text="Мимо! Попробуй ещё раз.";ring.Stroke=Brushes.LightPink;}
   };
   win.Closed+=(s,e)=>{settings=null;gameTick=null;Save();Refresh();};
   update();Refresh();win.Show();
  }
  public void Dispose(){
   disposed=true;SystemParameters.StaticPropertyChanged-=DisplayChanged;
   timer.Stop();settings?.Close();controls?.Close();overlay?.Close();
  }
 }
}
