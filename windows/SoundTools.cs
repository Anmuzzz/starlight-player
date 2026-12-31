using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace Starlight {
 public static class SoundTools {
  public static HashSet<string> ActiveInputs(){
   using(var devices=new NAudio.CoreAudioApi.MMDeviceEnumerator()){
    var inputs=devices.EnumerateAudioEndPoints(NAudio.CoreAudioApi.DataFlow.Capture,NAudio.CoreAudioApi.DeviceState.Active);
    var active=new HashSet<string>();
    foreach(var input in inputs)using(input){
     try{
      var sessions=input.AudioSessionManager.Sessions;
      for(int i=0;i<sessions.Count;i++)using(var session=sessions[i])
       if((int)session.State==1)active.Add(session.GetSessionInstanceIdentifier);
     }catch(System.Runtime.InteropServices.COMException){}
    }
    return active;
   }
  }
  static string F(double d){return d.ToString("0.#####",CultureInfo.InvariantCulture);}
  static string Q(string file){return "\""+Path.GetFullPath(file)+"\"";}
  static void Run(string source,string args,string result,CancellationToken cancel){
   cancel.ThrowIfCancellationRequested();
   if(!File.Exists(source))throw new IOException("Аудиофайл не найден.");
   string exe=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"lib","ffmpeg.exe");
   if(!File.Exists(exe))exe=Path.Combine(Path.GetDirectoryName(typeof(SoundTools).Assembly.Location),"lib","ffmpeg.exe");
   using(var proc=new Process()){
    proc.StartInfo=new ProcessStartInfo(exe,"-nostdin -hide_banner -loglevel error -n -protocol_whitelist file,pipe -i "+Q(source)+" -map 0:a:0 -vn "+args+" "+Q(result)){
     UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true};
    proc.Start();
    using(cancel.Register(()=>{try{proc.Kill();}catch{}})){
     proc.StandardError.ReadToEnd();proc.WaitForExit();cancel.ThrowIfCancellationRequested();
     if(proc.ExitCode!=0||!File.Exists(result)||new FileInfo(result).Length<100)throw new IOException("Не удалось обработать аудио. Проверь формат и свободное место.");
    }
   }
  }
  public static string Render(string file,double rate,bool pitch,bool karaoke,CancellationToken cancel){
   var output=Path.Combine(Path.GetTempPath(),"Starlight-"+Guid.NewGuid().ToString("N")+".wav");
   try{
    string filter="aresample=44100";
    if(karaoke)filter+=",pan=stereo|c0=0.8*c0-0.8*c1|c1=0.8*c0-0.8*c1,alimiter=limit=0.95:latency=1";
    if(rate!=1)filter+=pitch?",asetrate="+F(Math.Round(44100*rate))+",aresample=44100":",atempo="+F(rate);
    Run(file,"-af \""+filter+"\" -ac 2 -c:a pcm_s16le -fs 900000000",output,cancel);
    if(new FileInfo(output).Length>=899000000)throw new IOException("Для обработки выбери трек покороче.");
    if(karaoke){
     using(var wav=new NAudio.Wave.WaveFileReader(output)){
      if(wav.Length>0){
       byte[] buf=new byte[32768];int n;bool audible=false;
       while(!audible&&(n=wav.Read(buf,0,buf.Length))>0)
        for(int i=0;i+1<n;i+=4)if(Math.Abs((int)BitConverter.ToInt16(buf,i))>128){audible=true;break;}
       if(!audible)throw new IOException("Моно или нет стереоразницы. Выбери готовую минусовку.");
      }
     }
    }
    return output;
   }catch{Delete(output);throw;}
  }
  public static void Delete(string file){try{if(file!=null)File.Delete(file);}catch{}}
  public class Note{public int Key,Start,End;public string Name=>new[]{"До","До♯","Ре","Ре♯","Ми","Фа","Фа♯","Соль","Соль♯","Ля","Ля♯","Си"}[Key%12]+(Key/12-1);}
  static int Pitch(short[] x,int pos,double[] dif){
   double power=0;
   for(int i=0;i<320;i++)power+=(double)x[pos+i]*x[pos+i];
   if(power<320*100*100)return -1;
   double sum=0;
   for(int lag=1;lag<=160;lag++){
    double d=0;
    for(int j=0;j<320;j++){double v=x[pos+j]-x[pos+j+lag];d+=v*v;}
    sum+=d;dif[lag]=sum==0?1:d*lag/sum;
   }
   for(int i=8;i<159;i++){
    if(dif[i]>.16)continue;
    while(i<159&&dif[i+1]<dif[i])i++;
    double a=dif[i-1],b=dif[i],c=dif[i+1],den=a+c-2*b;
    double period=i+(den>1e-10?(a-c)/(2*den):0);
    return (int)Math.Round(69+12*Math.Log(12000/period/440,2));
   }
   return -1;
  }
  public static List<Note> Detect(string file,double start,double seconds,CancellationToken cancel){
   var path=Path.Combine(Path.GetTempPath(),"Starlight-"+Guid.NewGuid().ToString("N")+".pcm");
   try{
    Run(file,"-ss "+F(start)+" -t "+F(seconds)+" -ac 1 -ar 12000 -f s16le",path,cancel);
    var raw=File.ReadAllBytes(path);var samples=new short[raw.Length/2];Buffer.BlockCopy(raw,0,samples,0,raw.Length);
    var keys=new List<int>();double[] dif=new double[161];
    for(int p=0;p+480<=samples.Length;p+=120){cancel.ThrowIfCancellationRequested();keys.Add(Pitch(samples,p,dif));}
    var notes=new List<Note>();int last=-1,from=0;
    for(int i=0;i<=keys.Count;i++){
     int key=i==keys.Count?-1:keys[i];
     if(i>0&&i+1<keys.Count&&keys[i-1]==keys[i+1])key=keys[i-1];
     if(key==last)continue;
     if(last>=0&&i-from>=6){
      var prev=notes.LastOrDefault();
      if(prev!=null&&prev.Key==last&&from-prev.End<=3)prev.End=i;
      else notes.Add(new Note{Key=last,Start=from,End=i});
     }
     last=key;from=i;
    }
    return notes;
   }finally{Delete(path);}
  }
  static void Delta(Stream s,int value){
   int v=value&127;
   while((value>>=7)>0)v=(v<<8)|128|(value&127);
   for(;;){s.WriteByte((byte)v);if((v&128)==0)break;v>>=8;}
  }
  public static byte[] Midi(List<Note> notes){
   using(var body=new MemoryStream()){
    body.Write(new byte[]{0,255,81,3,7,161,32},0,7);
    int end=0;
    foreach(var n in notes){
     Delta(body,(n.Start-end)*10);body.WriteByte(144);body.WriteByte((byte)n.Key);body.WriteByte(92);
     Delta(body,(n.End-n.Start)*10);body.WriteByte(128);body.WriteByte((byte)n.Key);body.WriteByte(0);end=n.End;
    }
    body.Write(new byte[]{0,255,47,0},0,4);
    int l=(int)body.Length;
    return new byte[]{77,84,104,100,0,0,0,6,0,0,0,1,1,244,77,84,114,107,(byte)(l>>24),(byte)(l>>16),(byte)(l>>8),(byte)l}.Concat(body.ToArray()).ToArray();
   }
  }
 }

 public partial class MainViewModel {
  public RelayCommand StudioCommand{get;private set;}
  bool pitchWithSpeed, karaokeEnabled, pauseOnMic=true,checkingMic,changingAudio,swapPending;
  string originalAudio,processedAudio,backingTrack;
  double playingRate=1,resumeAt;
  DateTime nextMicCheck;
  CancellationTokenSource renderCancel;
  public string StudioLabel=>changingAudio?"Обработка…":(karaokeEnabled?"Караоке · ":"Звук · ")+SpeedLabel;
  HashSet<string> previousInputs;
  async void CheckMic(){
   if(!pauseOnMic||checkingMic||DateTime.UtcNow<nextMicCheck)return;
   nextMicCheck=DateTime.UtcNow.AddMilliseconds(IsPlaying?400:1250);
   checkingMic=true;
   try{
    var inputs=await Task.Run(()=>SoundTools.ActiveInputs());
    bool started=previousInputs!=null&&inputs.Except(previousInputs).Any();
    previousInputs=inputs;
    if(started&&!disposed&&pauseOnMic&&IsPlaying){
     player.Pause();IsPlaying=false;Notify("Пауза · используется микрофон");
    }
   }catch{}finally{checkingMic=false;}
  }
  void StopAudioTools(){
   renderCancel?.Cancel();renderCancel=null;changingAudio=false;swapPending=false;
   playingRate=1;originalAudio=null;backingTrack=null;karaokeEnabled=false;
   On(nameof(StudioLabel));
  }
  void RetireFile(string old){
   if(old==null)return;
   Task.Run(async()=>{for(int i=0;i<5&&File.Exists(old);i++){await Task.Delay(900);SoundTools.Delete(old);}});
  }
  async Task ApplySoundAsync(){
   On(nameof(StudioLabel));
   if(originalAudio==null||disposed)return;
   renderCancel?.Cancel();
   var job=new CancellationTokenSource();renderCancel=job;
   var input=karaokeEnabled&&backingTrack!=null?backingTrack:originalAudio;
   bool reduce=karaokeEnabled&&backingTrack==null,shift=pitchWithSpeed;
   double ratio=Speed;
   string output=null;
   try{
    if(reduce||ratio!=1){
     changingAudio=true;On(nameof(StudioLabel));
     output=await Task.Run(()=>SoundTools.Render(input,ratio,shift,reduce,job.Token));
    }
    if(job.IsCancellationRequested||disposed){SoundTools.Delete(output);return;}
    var uri=new Uri(Path.GetFullPath(output??input),UriKind.Absolute);
    if(player.Source==uri&&playingRate==ratio)return;
    resumeAt=PositionSeconds;bool play=IsPlaying;
    player.Stop();swapPending=true;playingRate=ratio;
    player.Source=uri;player.SpeedRatio=1;
    player.Position=TimeSpan.FromSeconds(resumeAt/playingRate);
    if(play)player.Play();else player.Pause();
    RetireFile(processedAudio);processedAudio=output;
   }catch(OperationCanceledException){}
    catch(Exception ex){
     if(!job.IsCancellationRequested){
      speed=playingRate;karaokeEnabled=activeKaraoke;pitchWithSpeed=activePitch;
      backingTrack=activeBacking;
      On(nameof(Speed));On(nameof(SpeedLabel));ScheduleSave();
      Notify(ex is IOException?ex.Message:"Не удалось применить обработку звука");
     }
    }
   finally{
    if(renderCancel==job){
     activeKaraoke=karaokeEnabled;activePitch=pitchWithSpeed;activeBacking=backingTrack;
     changingAudio=false;On(nameof(StudioLabel));renderCancel=null;
    }
    job.Dispose();
   }
  }
  bool activeKaraoke,activePitch;
  string activeBacking;
  void ShowStudio(){
   var path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"studio.xaml");
   var win=(Window)System.Windows.Markup.XamlReader.Parse(File.ReadAllText(path));
   win.Owner=Application.Current.MainWindow;
   var rate=(TextBox)win.FindName("Rate");rate.Text=Speed.ToString("0.##",CultureInfo.InvariantCulture);
   var pitch=(CheckBox)win.FindName("Pitch");pitch.IsChecked=pitchWithSpeed;
   var auto=(CheckBox)win.FindName("AutoPause");auto.IsChecked=pauseOnMic;
   var sing=(CheckBox)win.FindName("Sing");sing.IsChecked=karaokeEnabled;
   var label=(TextBlock)win.FindName("Instrumental");
   var current=CurrentTrack;
   string backing=backingTrack;
   label.Text=backing==null?"Приглушение центра стерео":Path.GetFileName(backing);
   string formats="Аудио|*.wav;*.mp3;*.m4a;*.flac;*.aac;*.ogg;*.opus;*.wma";
   var status=(TextBlock)win.FindName("SoundStatus");
   ((Button)win.FindName("Backing")).Click+=(o,e)=>{
    var dlg=new OpenFileDialog{Title="Выбери свою минусовку",Filter=formats};
    if(dlg.ShowDialog(win)==true){backing=dlg.FileName;label.Text=Path.GetFileName(backing);sing.IsChecked=true;}
   };
   ((Button)win.FindName("ClearBacking")).Click+=(o,e)=>{backing=null;label.Text="Приглушение центра стерео";};
   ((Button)win.FindName("Apply")).Click+=(o,e)=>{
    double value;
    if(!double.TryParse(rate.Text.Replace(',','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out value)||value<0.5||value>2){
     status.Text="Укажи скорость от 0,50 до 2,00.";return;
    }
    if(current!=CurrentTrack){status.Text="Трек сменился. Открой настройки ещё раз.";return;}
    if(sing.IsChecked==true&&originalAudio==null){status.Text="Сначала запусти трек.";return;}
    if(backing!=null&&sing.IsChecked==true&&DurationSeconds>0){
     try{using(var tags=TagLib.File.Create(backing)){
      double length=tags.Properties.Duration.TotalSeconds;
      if(length>0&&Math.Abs(length-DurationSeconds)>4){status.Text="Длительность минусовки отличается больше чем на 4 с.";return;}
     }}catch{}
    }
    if(pauseOnMic!=(auto.IsChecked==true))previousInputs=null;
    pitchWithSpeed=pitch.IsChecked==true;pauseOnMic=auto.IsChecked==true;
    backingTrack=backing;karaokeEnabled=sing.IsChecked==true;
    double newRate=Math.Round(value,2);
    if(newRate!=speed||pitchWithSpeed!=activePitch||karaokeEnabled!=activeKaraoke||activeBacking!=backingTrack)Speed=newRate;
    else ScheduleSave();
    win.Close();
   };
   var pick=(Button)win.FindName("PickMelody");
   var detect=(Button)win.FindName("Detect");
   var save=(Button)win.FindName("SaveMidi");
   var notes=(TextBlock)win.FindName("Notes");
   var midiFile=(TextBlock)win.FindName("MidiFile");
   var begin=(TextBox)win.FindName("Begin");var lengthBox=(TextBox)win.FindName("Seconds");
   var analyze=new CancellationTokenSource();
   List<SoundTools.Note> result=null;
   string melody=current!=null&&current.Source=="local"?current.FilePath:null;
   if(melody!=null)midiFile.Text=Path.GetFileName(melody);
   win.Closed+=(o,e)=>analyze.Cancel();
   pick.Click+=(o,e)=>{
    var dlg=new OpenFileDialog{Title="Твоя мелодия",Filter=formats};
    if(dlg.ShowDialog(win)==true){melody=dlg.FileName;midiFile.Text=Path.GetFileName(melody);save.IsEnabled=false;notes.Text="";}
   };
   begin.TextChanged+=(o,e)=>save.IsEnabled=false;
   lengthBox.TextChanged+=(o,e)=>save.IsEnabled=false;
   detect.Click+=async(o,e)=>{
    double start,len;
    if(!File.Exists(melody)){notes.Text="Выбери аудиофайл.";return;}
    if(!double.TryParse(begin.Text.Replace(',','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out start)||!double.TryParse(lengthBox.Text.Replace(',','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out len)||start<0||start>86400||len<0.25||len>600){notes.Text="Начало от 0 с, длина от 0,25 до 600 с.";return;}
    save.IsEnabled=pick.IsEnabled=detect.IsEnabled=begin.IsEnabled=lengthBox.IsEnabled=false;
    notes.Text="Определяем ноты…";
    try{
     result=await Task.Run(()=>SoundTools.Detect(melody,start,len,analyze.Token));
     notes.Text=result.Count==0?"Не удалось выделить мелодию. Попробуй более чистый фрагмент.":result.Count+" нот  ·  "+string.Join("  ",result.Take(22).Select(n=>n.Name))+(result.Count>22?" …":"");
     save.IsEnabled=result.Count>0;
    }catch(OperationCanceledException){}catch{notes.Text="Проверь формат аудио и границы отрезка.";}
    finally{pick.IsEnabled=detect.IsEnabled=begin.IsEnabled=lengthBox.IsEnabled=true;}
   };
   save.Click+=(o,e)=>{
    var dlg=new SaveFileDialog{Filter="MIDI|*.mid",DefaultExt=".mid",FileName=Path.GetFileNameWithoutExtension(melody)+".mid"};
    if(dlg.ShowDialog(win)==true)try{File.WriteAllBytes(dlg.FileName,SoundTools.Midi(result));notes.Text="Сохранено · "+Path.GetFileName(dlg.FileName);}catch{notes.Text="Не удалось записать файл.";}
   };
   win.ShowDialog();
  }
 }
}
