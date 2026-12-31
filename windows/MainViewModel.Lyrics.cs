using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace Starlight {
 public partial class MainViewModel {
  int lyricsRequestId,currentLyricIndex=-1;bool hasLyrics;string lyricsStatus="";
  public ObservableCollection<LyricLine> Lyrics {get;}=new ObservableCollection<LyricLine>();
  CancellationTokenSource lyricsCancel;
  readonly System.Collections.Generic.List<double> stamps=new System.Collections.Generic.List<double>();
  public RelayCommand TimingCommand {get;private set;}
  public bool TimedLyrics=>HasLyrics&&Lyrics.Count>0&&Lyrics[0].Time>=0;
  public bool PlainLyrics=>HasLyrics&&!TimedLyrics;
  public string TimingLabel=>stamps.Count==0?"Начало первой строки":"Строка "+(stamps.Count+1)+" из "+Lyrics.Count;
  public string ShiftLabel=>((CurrentTrack?.LyricShiftMs??0)/1000.0).ToString("+0.0;-0.0;0.0")+" с";
  void ResetTiming(){
   stamps.Clear();On(nameof(TimingLabel));On(nameof(TimedLyrics));On(nameof(PlainLyrics));On(nameof(ShiftLabel));
  }
  void TimingAction(object param){
   if(CurrentTrack==null||!HasLyrics)return;
   string action=Convert.ToString(param);
   if(TimedLyrics){
    int step=action=="earlier"?-200:action=="later"?200:0;
    CurrentTrack.LyricShiftMs=step==0?0:Math.Max(-30000,Math.Min(30000,CurrentTrack.LyricShiftMs+step));
    On(nameof(ShiftLabel));ScheduleSave();UpdateLyricsHighlight(PositionSeconds);return;
   }
   if(action=="undo"){
    if(stamps.Count>0)stamps.RemoveAt(stamps.Count-1);
   }else{
    double now=PositionSeconds;
    if(stamps.Count>0&&now<=stamps[stamps.Count-1]){Notify("Следующая строка должна начаться позже предыдущей.");return;}
    stamps.Add(now);
   }
   if(stamps.Count==Lyrics.Count){
    try{
     var path=LyricsService.TimingPath(CurrentTrack);
     Directory.CreateDirectory(Path.GetDirectoryName(path));
     var text=new System.Text.StringBuilder();
     for(int i=0;i<stamps.Count;i++){
      long ms=(long)Math.Round(stamps[i]*1000);
      text.AppendFormat(System.Globalization.CultureInfo.InvariantCulture,"[{0:00}:{1:00}.{2:000}]{3}\n",ms/60000,ms/1000%60,ms%1000,Lyrics[i].Text);
     }
     File.WriteAllText(path,text.ToString());
     CurrentTrack.LyricsPath=path;CurrentTrack.LyricShiftMs=0;ScheduleSave();
     StartLyricsForTrack(CurrentTrack);Notify("Синхронизация сохранена");return;
    }catch{stamps.RemoveAt(stamps.Count-1);Notify("Не удалось сохранить разметку");}
   }
   On(nameof(TimingLabel));CurrentLyricIndex=stamps.Count;
  }
  string geniusLink;
  public string GeniusLabel=>geniusLink==null?"Genius":"На сайт";
  async Task RequestGeniusAsync(){
   if(geniusLink!=null){try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(geniusLink){UseShellExecute=true});}catch{Notify("Не удалось открыть браузер");}return;}
   if(CurrentTrack==null){Notify("Сначала выбери трек");return;}
   if(string.IsNullOrWhiteSpace(LyricsService.GeniusToken())){Notify("Для Genius задай GENIUS_ACCESS_TOKEN в Windows и перезапусти плеер.");return;}
   int request=++lyricsRequestId;
   LyricsStatus="Ищем в Genius…";
   await LoadLyricsAsync(CurrentTrack,request,true);
  }
  public RelayCommand GeniusCommand {get;private set;}
  public RelayCommand LoadLyricsFileCommand {get;private set;}
  public bool HasLyrics {get=>hasLyrics;private set{if(Set(ref hasLyrics,value))On(nameof(IsLyricsEmpty));}}
  public bool IsLyricsEmpty => !HasLyrics;
  public string LyricsStatus {get=>lyricsStatus;private set{Set(ref lyricsStatus,value??"");}}
  public int CurrentLyricIndex {get=>currentLyricIndex;private set{Set(ref currentLyricIndex,value);}}
  void StartLyricsForTrack(Track track){
   geniusLink=null;On(nameof(GeniusLabel));
   int request=++lyricsRequestId;Lyrics.Clear();HasLyrics=false;CurrentLyricIndex=-1;LyricsStatus=track==null?"":"Ищем текст…";
   ResetTiming();if(track==null)return;_=LoadLyricsAsync(track,request);
  }
  async Task LoadLyricsAsync(Track track,int request,bool genius=false){
   lyricsCancel?.Cancel();lyricsCancel?.Dispose();lyricsCancel=new CancellationTokenSource();
   try{
    var data=await LyricsService.GetAsync(track,lyricsCancel.Token,genius);if(request!=lyricsRequestId)return;
    if(data==null||data.Lines.Count==0){LyricsStatus=genius?"В Genius нет совпадения":"Текст не найден";return;}
    Lyrics.Clear();CurrentLyricIndex=-1;
    foreach(var line in data.Lines)Lyrics.Add(line);
    HasLyrics=true;ResetTiming();LyricsStatus=(data.IsSynced?"Синхронизированный текст":"Текст песни")+" · "+data.Source;UpdateLyricsHighlight(PositionSeconds);
   }catch(OperationCanceledException){if(request==lyricsRequestId)LyricsStatus="Сервис текстов не ответил";}
   catch(LyricsService.GeniusError ex){if(request==lyricsRequestId){LyricsStatus=ex.Message;geniusLink=ex.Link;On(nameof(GeniusLabel));}}
   catch{if(request==lyricsRequestId){LyricsStatus=genius?"Genius недоступен":"Не удалось загрузить текст";}}
  }
  void UpdateLyricsHighlight(double seconds){
   if(!HasLyrics||Lyrics.Count==0)return;
   if(Lyrics[0].Time<0)return;
   seconds-=(CurrentTrack?.LyricShiftMs??0)/1000.0;
   int index=-1;for(int i=Lyrics.Count-1;i>=0;i--){if(Lyrics[i].Time<=seconds){if(Lyrics[i].EndTime<=0||seconds<Lyrics[i].EndTime)index=i;break;}}
   if(index!=CurrentLyricIndex)CurrentLyricIndex=index;
  }
  void LoadLyricsFile(){
   if(CurrentTrack==null){Notify("Сначала включи трек");return;}
   var dialog=new OpenFileDialog{Title="Загрузить текст песни",Filter="Текст и субтитры (*.lrc;*.vtt;*.srt;*.txt;*.html;*.htm)|*.lrc;*.vtt;*.srt;*.txt;*.html;*.htm|Все файлы|*.*"};
   if(dialog.ShowDialog()!=true)return;
   try{
    var data=LyricsService.ReadFile(dialog.FileName);var lines=data?.Lines;bool synced=data!=null&&data.IsSynced;if(lines==null||lines.Count==0){Notify("В файле не нашлось текста");return;}
    lyricsRequestId++;Lyrics.Clear();foreach(var line in lines)Lyrics.Add(line);HasLyrics=true;CurrentTrack.LyricShiftMs=0;ResetTiming();CurrentLyricIndex=-1;LyricsStatus=(synced?"Синхронизированный текст":"Текст песни")+" · "+Path.GetFileName(dialog.FileName);CurrentTrack.LyricsPath=dialog.FileName;ScheduleSave();UpdateLyricsHighlight(PositionSeconds);Notify("Текст песни загружен");
   }catch(Exception ex){Notify("Не удалось загрузить текст: "+ex.Message);}
  }
 }
}
