using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Starlight {
 public static class Program {
  [STAThread]
  public static void Main(){
   if(Environment.GetEnvironmentVariable("STARLIGHT_SOFTWARE")=="1") RenderOptions.ProcessRenderMode=RenderMode.SoftwareOnly;
   var app=new Application{ShutdownMode=ShutdownMode.OnMainWindowClose};
   app.DispatcherUnhandledException+=(s,e)=>{
    try{File.AppendAllText(Path.Combine(AppPaths.Root,"error.log"),DateTime.Now+Environment.NewLine+e.Exception+Environment.NewLine);}catch{}
    MessageBox.Show(e.Exception.Message,"Starlight Player",MessageBoxButton.OK,MessageBoxImage.Warning);
    e.Handled=true;
   };
   try{AppPaths.Ensure();app.Run(new Shell());}
   catch(Exception ex){MessageBox.Show(ex.Message,"Starlight Player",MessageBoxButton.OK,MessageBoxImage.Error);}
  }
 }
 public class Shell : Window {
  readonly Grid root;
  readonly MainViewModel viewModel;
  readonly MediaElement player;
  TextBox topSearch,playlistName;
  Border playerBar,lyricsPanel,queuePanel,queueScrim,playlistDialogPanel,playlistScrim,toastBorder;
  Grid nowPlayingOverlay;
  ListBox lyricsList;
  Grid viewsHost;FrameworkElement nowPlayingLeft;
  TranslateTransform nowPlayingShift,nowPlayingLeftShift,queueShift,toastShift,playerShift,lyricsShift;
  ScaleTransform ambientScale,dialogScale;
  ThemeController theme;
  Track themeTrack;
  int themeRequest;
  ScrollViewer lyricsScroll;
  
  readonly System.Diagnostics.Stopwatch lyricClock=new System.Diagnostics.Stopwatch();
  double lyricScrollFrom,lyricScrollTo;
  int lyricScrollDuration=420;

  ScrollViewer wheel;
  double destination;
  readonly System.Diagnostics.Stopwatch wheelClock=new System.Diagnostics.Stopwatch();
  void StopWheel(){
   if(wheel==null)return;
   CompositionTarget.Rendering-=Roll;
   wheel=null;
  }
  void WheelInput(object sender,MouseWheelEventArgs e){
   if(!SystemParameters.ClientAreaAnimation||Keyboard.Modifiers!=ModifierKeys.None)return;
   var v=FindAncestor<ScrollViewer>(e.OriginalSource as DependencyObject);
   if(v==null||v.CanContentScroll||v.ScrollableHeight<=0||v.VerticalScrollBarVisibility==ScrollBarVisibility.Disabled)return;
   int lines=SystemParameters.WheelScrollLines;
   if(lines==0)return;
   if(v==lyricsScroll)StopLyricScroll();
   if(wheel!=v){
    StopWheel();wheel=v;destination=v.VerticalOffset;
    wheelClock.Restart();CompositionTarget.Rendering+=Roll;
   }
   destination=Math.Max(0,Math.Min(v.ScrollableHeight,destination-e.Delta/120.0*(lines<0?v.ViewportHeight:lines*20)));
   e.Handled=true;
  }
  void Roll(object sender,EventArgs args){
   if(!wheel.IsVisible||Mouse.LeftButton==MouseButtonState.Pressed){StopWheel();return;}
   double dt=wheelClock.Elapsed.TotalMilliseconds;wheelClock.Restart();
   destination=Math.Min(destination,wheel.ScrollableHeight);
   double remaining=destination-wheel.VerticalOffset;
   if(Math.Abs(remaining)<1){wheel.ScrollToVerticalOffset(destination);StopWheel();return;}
   double step=Math.Max(1,Math.Abs(remaining)*(1-Math.Exp(-dt/54)));
   wheel.ScrollToVerticalOffset(wheel.VerticalOffset+Math.Sign(remaining)*step);
  }
  void MeasureFrames(){
   var times=new System.Collections.Generic.List<double>();
   var clock=System.Diagnostics.Stopwatch.StartNew();
   double last=0;
   EventHandler sample=null;
   sample=(sender,args)=>{
    double now=clock.Elapsed.TotalMilliseconds;
    if(last>1000)times.Add(now-last);
    last=now;
    if(now<4500)return;
    CompositionTarget.Rendering-=sample;
    times.Sort();
    if(times.Count>0)Title=string.Format("Starlight Player | Tier {0} | {1:F1} Hz | p95 {2:F2} ms",RenderCapability.Tier>>16,1000/times.Average(),times[(int)(times.Count*.95)]);
   };
   CompositionTarget.Rendering+=sample;
   root.RenderTransform=new TranslateTransform();
   root.RenderTransform.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(0,10,TimeSpan.FromSeconds(.45)){AutoReverse=true,RepeatBehavior=new RepeatBehavior(5),FillBehavior=FillBehavior.Stop});
  }
  public Shell(){
   Title="Starlight Player";
   Width=1320;Height=860;MinWidth=1120;MinHeight=720;
   WindowStartupLocation=WindowStartupLocation.CenterScreen;
   Background=Brush("#FEF7FF");Foreground=Brush("#1D1B20");
   FontFamily=new FontFamily("Segoe UI Variable Text, Segoe UI");
   UseLayoutRounding=true;SnapsToDevicePixels=true;
   try{string iconPath=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"star.ico");if(File.Exists(iconPath))Icon=BitmapFrame.Create(new Uri(iconPath,UriKind.Absolute));}catch{}
   string fontDir=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"fonts")+Path.DirectorySeparatorChar;
   string fontUri=new Uri(fontDir,UriKind.Absolute).AbsoluteUri+"#Material Icons";
   string xaml=File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"ui.xaml"));
   xaml=xaml.Replace("__ICON_FONT__",System.Security.SecurityElement.Escape(fontUri));
   root=(Grid)XamlReader.Parse(xaml);Content=root;
   PreviewMouseWheel+=WheelInput;
   Closed+=(s,e)=>StopWheel();
   if(Environment.GetEnvironmentVariable("STARLIGHT_PROFILE")=="1") ContentRendered+=(s,e)=>MeasureFrames();
   player=Find<MediaElement>("Player");topSearch=Find<TextBox>("TopSearch");playlistName=Find<TextBox>("PlaylistNameBox");
   playerBar=Find<Border>("PlayerBar");nowPlayingOverlay=Find<Grid>("NowPlayingOverlay");lyricsPanel=Find<Border>("LyricsPanel");queuePanel=Find<Border>("QueuePanel");queueScrim=Find<Border>("QueueScrim");playlistDialogPanel=Find<Border>("PlaylistDialogPanel");playlistScrim=Find<Border>("PlaylistScrim");toastBorder=Find<Border>("ToastBorder");lyricsList=Find<ListBox>("LyricsList");viewsHost=Find<Grid>("ViewsHost");nowPlayingLeft=Find<FrameworkElement>("NowPlayingLeft");
   nowPlayingShift=Find<TranslateTransform>("NowPlayingShift");queueShift=Find<TranslateTransform>("QueueShift");toastShift=Find<TranslateTransform>("ToastShift");ambientScale=Find<ScaleTransform>("AmbientScale");dialogScale=Find<ScaleTransform>("DialogScale");
   theme=new ThemeController(root);
   root.SetResourceReference(Panel.BackgroundProperty,"BackdropBrush");
   SetResourceReference(Control.BackgroundProperty,"BgBrush");
   theme.Apply(ThemePalette.Default,false);
   viewModel=new MainViewModel(player);DataContext=viewModel;
   var companions=new Companions(this,viewModel);
   Find<Button>("CompanionSettings").Click+=(s,e)=>companions.Open();
   Closing+=(s,e)=>companions.Dispose();
   BindSourceChip("ScSourceChip","sc");BindSourceChip("YouTubeSourceChip","yt");BindSourceChip("SetsSourceChip","sets");BindSourceChip("AlbumsSourceChip","albums");
   topSearch.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){viewModel.SearchCommand.Execute(null);e.Handled=true;}};
   playlistName.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){viewModel.CreatePlaylistCommand.Execute(null);e.Handled=true;}};
   AttachSeek(Find<Slider>("SeekSlider"));AttachSeek(Find<Slider>("SeekSliderLarge"));
   if(playerBar!=null){playerShift=new TranslateTransform();playerBar.RenderTransform=playerShift;playerBar.MouseEnter+=(s,e)=>AnimateY(playerShift,-3,240);playerBar.MouseLeave+=(s,e)=>AnimateY(playerShift,0,300);playerBar.MouseLeftButtonUp+=PlayerBar_MouseLeftButtonUp;}
   if(lyricsPanel!=null){lyricsShift=new TranslateTransform();lyricsPanel.RenderTransform=lyricsShift;}
   if(nowPlayingLeft!=null){nowPlayingLeftShift=new TranslateTransform();nowPlayingLeft.RenderTransform=nowPlayingLeftShift;}
   viewModel.PropertyChanged+=ViewModel_PropertyChanged;
   PreviewKeyDown+=Window_PreviewKeyDown;
   Closing+=(s,e)=>{StopLyricScroll();if(themeTrack!=null){themeTrack.PropertyChanged-=ThemeTrack_PropertyChanged;themeTrack=null;}viewModel.Dispose();};
  }
  static SolidColorBrush Brush(string hex){return (SolidColorBrush)new BrushConverter().ConvertFromString(hex);}
  T Find<T>(string name)where T:class{return root.FindName(name)as T;}
  void BindSourceChip(string name,string source){
   var chip=Find<RadioButton>(name);if(chip!=null)chip.Checked+=(s,e)=>viewModel.SetSourceCommand.Execute(source);
  }
  internal void AttachSeek(Slider slider){
   if(slider==null)return;
   bool dragging=false;
   double grab=0;
   Track selected=null;
   Action<Point> preview=point=>{
    var track=slider.Template.FindName("PART_Track",slider) as System.Windows.Controls.Primitives.Track;
    if(track==null||track.Thumb==null)return;
    double thumb=track.Thumb.ActualWidth,span=track.ActualWidth-thumb;
    if(span<=0)return;
    double x=slider.TranslatePoint(point,track).X-grab;
    viewModel.PositionSeconds=Math.Max(0,Math.Min(1,(x-thumb/2)/span))*viewModel.DurationSeconds;
   };
   Action finish=()=>{
    if(!dragging)return;
    dragging=false;
    viewModel.SetSeeking(false,selected==viewModel.CurrentTrack);
    if(slider.IsMouseCaptured)slider.ReleaseMouseCapture();
   };
   slider.PreviewMouseLeftButtonDown+=(s,e)=>{
    e.Handled=true;
    if(viewModel.DurationSeconds<=0||viewModel.IsDownloading||viewModel.SourceBlocked||!slider.CaptureMouse())return;
    selected=viewModel.CurrentTrack;dragging=true;viewModel.SetSeeking(true);
    var thumb=FindAncestor<Thumb>(e.OriginalSource as DependencyObject);
    grab=thumb==null?0:e.GetPosition(thumb).X-thumb.ActualWidth/2;
    preview(e.GetPosition(slider));
   };
   slider.PreviewMouseMove+=(s,e)=>{
    if(!dragging)return;
    if(selected!=viewModel.CurrentTrack||e.LeftButton!=MouseButtonState.Pressed){finish();return;}
    preview(e.GetPosition(slider));e.Handled=true;
   };
   slider.PreviewMouseLeftButtonUp+=(s,e)=>{
    if(!dragging)return;
    if(selected==viewModel.CurrentTrack)preview(e.GetPosition(slider));
    finish();e.Handled=true;
   };
   slider.LostMouseCapture+=(s,e)=>finish();
   slider.PreviewKeyDown+=(s,e)=>{
    if(e.Key==Key.Left||e.Key==Key.Right||e.Key==Key.Home||e.Key==Key.End){
     viewModel.SeekTo(e.Key==Key.Home?0:e.Key==Key.End?viewModel.DurationSeconds:viewModel.PositionSeconds+(e.Key==Key.Left?-5:5));
     e.Handled=true;
    }
   };
  }
  static T FindAncestor<T>(DependencyObject source)where T:DependencyObject{
   while(source!=null){
    if(source is T)return (T)source;
    if(source is Visual||source is System.Windows.Media.Media3D.Visual3D)source=VisualTreeHelper.GetParent(source);
    else source=LogicalTreeHelper.GetParent(source);
   }
   return null;
  }
  static T FindVisualChild<T>(DependencyObject parent)where T:DependencyObject{
   if(parent==null)return null;
   int count=VisualTreeHelper.GetChildrenCount(parent);
   for(int i=0;i<count;i++){
    var child=VisualTreeHelper.GetChild(parent,i);if(child is T)return (T)child;
    var nested=FindVisualChild<T>(child);if(nested!=null)return nested;
   }
   return null;
  }

  // ── Animation helpers ────────────────────────────────────────────────
  static DoubleAnimation Anim(double from,double to,int milliseconds,int delay=0,IEasingFunction ease=null){
   return new DoubleAnimation(from,to,TimeSpan.FromMilliseconds(milliseconds)){BeginTime=TimeSpan.FromMilliseconds(delay),EasingFunction=ease??new QuarticEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop};
  }
  void AnimateOpacity(UIElement element,double from,double to,int milliseconds,int delay=0,IEasingFunction ease=null,Action completed=null){
   if(element==null)return;
   element.BeginAnimation(UIElement.OpacityProperty,null);
   element.Opacity=to;
   var animation=Anim(from,to,milliseconds,delay,ease);
   if(completed!=null)animation.Completed+=(s,e)=>completed();
   element.BeginAnimation(UIElement.OpacityProperty,animation);
  }
  void AnimateDouble(Animatable target,DependencyProperty property,double from,double to,int milliseconds,int delay=0,IEasingFunction ease=null,Action completed=null){
   if(target==null)return;
   target.BeginAnimation(property,null);
   target.SetValue(property,to);
   var animation=Anim(from,to,milliseconds,delay,ease);
   if(completed!=null)animation.Completed+=(s,e)=>completed();
   target.BeginAnimation(property,animation);
  }
  void AnimateY(TranslateTransform transform,double to,int milliseconds){
   if(transform==null)return;
   double from=transform.Y;if(Math.Abs(from-to)<0.05)return;
   AnimateDouble(transform,TranslateTransform.YProperty,from,to,milliseconds,0,new QuarticEase{EasingMode=EasingMode.EaseOut});
  }
  void PlayerBar_MouseLeftButtonUp(object sender,MouseButtonEventArgs e){
   var source=e.OriginalSource as DependencyObject;
   if(FindAncestor<ButtonBase>(source)!=null||FindAncestor<Slider>(source)!=null||FindAncestor<Thumb>(source)!=null)return;
   if(viewModel.CurrentTrack==null)return;
   viewModel.ToggleNowPlayingCommand.Execute(null);e.Handled=true;
  }
  // ── Cover-derived colour theme ───────────────────────────────────────
  void AttachCurrentTrackTheme(){
   if(themeTrack!=null)themeTrack.PropertyChanged-=ThemeTrack_PropertyChanged;
   themeTrack=viewModel.CurrentTrack;
   if(themeTrack!=null)themeTrack.PropertyChanged+=ThemeTrack_PropertyChanged;
   int request=++themeRequest;
   if(themeTrack==null){theme.Apply(ThemePalette.Default,true,700);return;}
   _=ApplyThemeForTrackAsync(themeTrack,request);
  }
  async Task ApplyThemeForTrackAsync(Track track,int request){
   try{
    var cover=track.Cover;
    if(cover==null){
     await Task.Delay(450);
     if(request!=themeRequest)return;
     cover=track.Cover;
     if(cover==null){
      await Task.Delay(1700);
      if(request!=themeRequest)return;
      cover=track.Cover;
     }
    }
    if(cover==null){if(request==themeRequest)theme.Apply(ThemePalette.Default,true,700);return;}
    var palette=await Task.Run(()=>ThemePalette.FromCover(cover));
    if(request!=themeRequest)return;
    theme.Apply(palette,true,700);
   }catch{}
  }
  void ThemeTrack_PropertyChanged(object sender,PropertyChangedEventArgs e){
   if(e.PropertyName!=nameof(Track.Cover))return;
   if(!Dispatcher.CheckAccess()){Dispatcher.BeginInvoke(new Action(UpdateThemeFromCover));return;}
   UpdateThemeFromCover();
  }
  void UpdateThemeFromCover(){
   var cover=themeTrack==null?null:themeTrack.Cover;
   if(cover==null)return;
   int request=++themeRequest;
   _=ApplyCoverThemeAsync(cover,request);
  }
  async Task ApplyCoverThemeAsync(BitmapSource cover,int request){
   try{
    var palette=await Task.Run(()=>ThemePalette.FromCover(cover));
    if(request!=themeRequest)return;
    theme.Apply(palette,true,700);
   }catch{}
  }

  // ── Views ────────────────────────────────────────────────────────────
  void AnimateViewChange(){
   if(viewsHost==null || !SystemParameters.ClientAreaAnimation)return;Dispatcher.BeginInvoke(new Action(()=>{
    foreach(var child in viewsHost.Children.OfType<FrameworkElement>()){
     if(child.Visibility!=Visibility.Visible)continue;
     AnimateOpacity(child,0.38,1,225,0,new CubicEase{EasingMode=EasingMode.EaseOut});
    }
   }),DispatcherPriority.Render);
  }

  // ── Full-window Now Playing ──────────────────────────────────────────
  void AnimateNowPlaying(bool open){
   if(nowPlayingOverlay==null)return;
   if(open){
    nowPlayingOverlay.Visibility=Visibility.Visible;
    AnimateOpacity(nowPlayingOverlay,0,1,320,0,new QuarticEase{EasingMode=EasingMode.EaseOut});
    AnimateDouble(nowPlayingShift,TranslateTransform.YProperty,58,0,500,0,new QuinticEase{EasingMode=EasingMode.EaseOut});
    AnimateOpacity(nowPlayingLeft,0,1,380,70,new CubicEase{EasingMode=EasingMode.EaseOut});
    AnimateDouble(nowPlayingLeftShift,TranslateTransform.YProperty,18,0,540,70,new QuarticEase{EasingMode=EasingMode.EaseOut});
    AnimateLyricsPanel(true);
    if(ambientScale!=null){
     var breathe=new DoubleAnimation(1,1.035,TimeSpan.FromSeconds(8)){AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever,EasingFunction=new SineEase{EasingMode=EasingMode.EaseInOut}};
     
     ambientScale.BeginAnimation(ScaleTransform.ScaleXProperty,breathe);
     ambientScale.BeginAnimation(ScaleTransform.ScaleYProperty,breathe);
    }
    Dispatcher.BeginInvoke(new Action(()=>ScrollToCurrentLyric(false)),DispatcherPriority.ContextIdle);
   }else{
    StopLyricScroll();
    AnimateLyricsPanel(false);
    if(ambientScale!=null){ambientScale.BeginAnimation(ScaleTransform.ScaleXProperty,null);ambientScale.BeginAnimation(ScaleTransform.ScaleYProperty,null);ambientScale.ScaleX=1;ambientScale.ScaleY=1;}
    AnimateDouble(nowPlayingShift,TranslateTransform.YProperty,nowPlayingShift.Y,38,280,0,new CubicEase{EasingMode=EasingMode.EaseIn});
    AnimateOpacity(nowPlayingOverlay,nowPlayingOverlay.Opacity,0,230,0,new CubicEase{EasingMode=EasingMode.EaseIn},()=>{if(!viewModel.IsNowPlayingOpen)nowPlayingOverlay.Visibility=Visibility.Collapsed;});
   }
  }
  void AnimateLyricsPanel(bool open){
   if(lyricsPanel==null||lyricsShift==null)return;
   if(open){
    AnimateOpacity(lyricsPanel,0,1,380,100,new CubicEase{EasingMode=EasingMode.EaseOut});
    AnimateDouble(lyricsShift,TranslateTransform.XProperty,26,0,520,100,new QuarticEase{EasingMode=EasingMode.EaseOut});
   }else{
    AnimateOpacity(lyricsPanel,lyricsPanel.Opacity,0,180,0,new CubicEase{EasingMode=EasingMode.EaseIn});
    AnimateDouble(lyricsShift,TranslateTransform.XProperty,lyricsShift.X,18,220,0,new CubicEase{EasingMode=EasingMode.EaseIn});
   }
  }
  void EnsureLyricsScroll(){
   if(lyricsScroll!=null||lyricsList==null)return;
   lyricsList.ApplyTemplate();
   lyricsScroll=FindVisualChild<ScrollViewer>(lyricsList);

  }
  void ScrollToCurrentLyric(bool animate){
   if(!viewModel.IsNowPlayingOpen||lyricsList==null)return;
   EnsureLyricsScroll();if(lyricsScroll==null)return;
   int index=viewModel.CurrentLyricIndex;if(index<0||index>=lyricsList.Items.Count)return;
   if(wheel==lyricsScroll)StopWheel();
   lyricsList.UpdateLayout();
   var item=lyricsList.ItemContainerGenerator.ContainerFromIndex(index)as FrameworkElement;
   if(item==null||item.ActualHeight<=0)return;
   var point=item.TranslatePoint(new Point(0,0),lyricsScroll);
   double itemTop=lyricsScroll.VerticalOffset+point.Y;
   double target=itemTop+item.ActualHeight*0.5-lyricsScroll.ViewportHeight*0.40;
   target=Math.Max(0,Math.Min(lyricsScroll.ScrollableHeight,target));
   StopLyricScroll();
   if(!animate||!SystemParameters.ClientAreaAnimation||Math.Abs(target-lyricsScroll.VerticalOffset)<1){lyricsScroll.ScrollToVerticalOffset(target);return;}
   lyricScrollFrom=lyricsScroll.VerticalOffset;lyricScrollTo=target;lyricClock.Restart();
   lyricScrollDuration=(int)Math.Min(720,460+Math.Abs(target-lyricScrollFrom)*0.65);
   CompositionTarget.Rendering+=TickLyricScroll;
  }
  void StopLyricScroll(){CompositionTarget.Rendering-=TickLyricScroll;}
  void TickLyricScroll(object sender,EventArgs args){
   if(lyricsScroll==null){StopLyricScroll();return;}
   double t=Math.Min(1,lyricClock.Elapsed.TotalMilliseconds/lyricScrollDuration);
   double eased=t*t*(3-2*t);
   lyricsScroll.ScrollToVerticalOffset(lyricScrollFrom+(lyricScrollTo-lyricScrollFrom)*eased);
   if(t>=1)StopLyricScroll();
  }

  // ── Queue, dialog and toast ──────────────────────────────────────────
  void AnimateQueue(bool open){
   if(queuePanel==null||queueShift==null||queueScrim==null)return;
   if(open){
    queueScrim.Visibility=Visibility.Visible;queuePanel.Visibility=Visibility.Visible;
    AnimateOpacity(queueScrim,0,1,240,0,new QuadraticEase{EasingMode=EasingMode.EaseOut});
    AnimateOpacity(queuePanel,0,1,280,20,new CubicEase{EasingMode=EasingMode.EaseOut});
    AnimateDouble(queueShift,TranslateTransform.XProperty,44,0,420,0,new QuinticEase{EasingMode=EasingMode.EaseOut});
   }else{
    AnimateOpacity(queueScrim,queueScrim.Opacity,0,200,0,new CubicEase{EasingMode=EasingMode.EaseIn},()=>{if(!viewModel.IsQueueOpen)queueScrim.Visibility=Visibility.Collapsed;});
    AnimateOpacity(queuePanel,queuePanel.Opacity,0,190,0,new CubicEase{EasingMode=EasingMode.EaseIn},()=>{if(!viewModel.IsQueueOpen)queuePanel.Visibility=Visibility.Collapsed;});
    AnimateDouble(queueShift,TranslateTransform.XProperty,queueShift.X,34,250,0,new CubicEase{EasingMode=EasingMode.EaseIn});
   }
  }
  void AnimateDialog(bool open){
   if(playlistDialogPanel==null||dialogScale==null||playlistScrim==null)return;
   if(open){
    playlistScrim.Visibility=Visibility.Visible;playlistDialogPanel.Visibility=Visibility.Visible;
    AnimateOpacity(playlistScrim,0,1,220,0,new QuadraticEase{EasingMode=EasingMode.EaseOut});
    AnimateOpacity(playlistDialogPanel,0,1,260,20,new CubicEase{EasingMode=EasingMode.EaseOut});
    AnimateDouble(dialogScale,ScaleTransform.ScaleXProperty,0.92,1,420,0,new QuarticEase{EasingMode=EasingMode.EaseOut});
    AnimateDouble(dialogScale,ScaleTransform.ScaleYProperty,0.92,1,420,0,new QuarticEase{EasingMode=EasingMode.EaseOut});
   }else{
    AnimateOpacity(playlistScrim,playlistScrim.Opacity,0,200,0,new CubicEase{EasingMode=EasingMode.EaseIn},()=>{if(!viewModel.IsPlaylistDialogOpen)playlistScrim.Visibility=Visibility.Collapsed;});
    AnimateOpacity(playlistDialogPanel,playlistDialogPanel.Opacity,0,190,0,new CubicEase{EasingMode=EasingMode.EaseIn},()=>{if(!viewModel.IsPlaylistDialogOpen)playlistDialogPanel.Visibility=Visibility.Collapsed;});
    AnimateDouble(dialogScale,ScaleTransform.ScaleXProperty,dialogScale.ScaleX,0.93,230,0,new CubicEase{EasingMode=EasingMode.EaseIn});
    AnimateDouble(dialogScale,ScaleTransform.ScaleYProperty,dialogScale.ScaleY,0.93,230,0,new CubicEase{EasingMode=EasingMode.EaseIn});
   }
  }
  void AnimateToast(bool show){
   if(toastBorder==null||toastShift==null)return;
   if(show){
    double start=toastBorder.Visibility==Visibility.Visible&&toastBorder.Opacity>0.5?Math.Min(toastBorder.Opacity,0.9):0;
    double shiftStart=toastShift.Y>0?toastShift.Y:12;
    toastBorder.Visibility=Visibility.Visible;
    AnimateOpacity(toastBorder,start,1,240,0,new QuadraticEase{EasingMode=EasingMode.EaseOut});
    AnimateDouble(toastShift,TranslateTransform.YProperty,shiftStart,0,360,0,new QuarticEase{EasingMode=EasingMode.EaseOut});
   }else{
    AnimateOpacity(toastBorder,toastBorder.Opacity,0,200,0,new CubicEase{EasingMode=EasingMode.EaseIn},()=>{if(!viewModel.IsToastVisible)toastBorder.Visibility=Visibility.Collapsed;});
    AnimateDouble(toastShift,TranslateTransform.YProperty,toastShift.Y,8,220,0,new CubicEase{EasingMode=EasingMode.EaseIn});
   }
  }
  void ViewModel_PropertyChanged(object sender,PropertyChangedEventArgs e){
   if(e.PropertyName==nameof(MainViewModel.CurrentTrack))AttachCurrentTrackTheme();
   if(e.PropertyName==nameof(MainViewModel.IsPlaylistDialogOpen)){
    if(viewModel.IsPlaylistDialogOpen)Dispatcher.BeginInvoke(new Action(()=>{playlistName.Focus();playlistName.SelectAll();}));
    AnimateDialog(viewModel.IsPlaylistDialogOpen);
   }
   if(e.PropertyName==nameof(MainViewModel.IsNowPlayingOpen))AnimateNowPlaying(viewModel.IsNowPlayingOpen);
   if(e.PropertyName==nameof(MainViewModel.CurrentView))AnimateViewChange();
   if(e.PropertyName==nameof(MainViewModel.IsQueueOpen))AnimateQueue(viewModel.IsQueueOpen);
   if(e.PropertyName==nameof(MainViewModel.IsToastVisible))AnimateToast(viewModel.IsToastVisible);
   if(e.PropertyName==nameof(MainViewModel.HasLyrics)&&viewModel.IsNowPlayingOpen){
    if(viewModel.HasLyrics){
     AnimateOpacity(lyricsList,0,1,260,40,new CubicEase{EasingMode=EasingMode.EaseOut});
     Dispatcher.BeginInvoke(new Action(()=>ScrollToCurrentLyric(false)),DispatcherPriority.ContextIdle);
    }
   }
   if(e.PropertyName==nameof(MainViewModel.CurrentLyricIndex))Dispatcher.BeginInvoke(new Action(()=>ScrollToCurrentLyric(true)),DispatcherPriority.ContextIdle);
  }
  void Window_PreviewKeyDown(object sender,KeyEventArgs e){
   bool typing=Keyboard.FocusedElement is TextBoxBase;
   if(e.Key==Key.K&&Keyboard.Modifiers==ModifierKeys.Control){topSearch.Focus();topSearch.SelectAll();e.Handled=true;return;}
   if(e.Key==Key.L&&Keyboard.Modifiers==ModifierKeys.Control){if(viewModel.CurrentTrack!=null)viewModel.ToggleFavoriteCommand.Execute(viewModel.CurrentTrack);e.Handled=true;return;}
   if(e.Key==Key.Escape){
    if(viewModel.IsPlaylistDialogOpen)viewModel.ClosePlaylistDialogCommand.Execute(null);
    else if(viewModel.IsQueueOpen)viewModel.CloseQueueCommand.Execute(null);
    else if(viewModel.IsNowPlayingOpen)viewModel.ToggleNowPlayingCommand.Execute(null);
    e.Handled=true;return;
   }
   if(e.Key==Key.Space&&!typing&&!(Keyboard.FocusedElement is ButtonBase)&&!(Keyboard.FocusedElement is Slider)){
    viewModel.TogglePlayPauseCommand.Execute(null);e.Handled=true;
   }
  }
 }
}
