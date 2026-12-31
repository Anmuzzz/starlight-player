using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Web.Script.Serialization;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Starlight {
 public static class AppPaths {
  public static readonly string Root=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"StarlightNative");
  public static readonly string Covers=System.IO.Path.Combine(Root,"Covers");
  public static readonly string Cache=System.IO.Path.Combine(Root,"Cache");
  public static readonly string Images=System.IO.Path.Combine(Root,"Images");
  public static readonly string LegacyMedia=System.IO.Path.Combine(Root,"LegacyMedia");
  public static readonly string Accounts=System.IO.Path.Combine(Root,"Accounts");
  public static readonly string AccountsIndex=System.IO.Path.Combine(Root,"accounts.json");
  public static readonly string Imports=System.IO.Path.Combine(Root,"Imports");
  public static readonly string Transfers=System.IO.Path.Combine(Root,"Transfers");
  public static readonly string Telegram=System.IO.Path.Combine(Root,"Telegram");
  public static readonly string StateFile=System.IO.Path.Combine(Root,"state.json");
  public static void Ensure(){foreach(var dir in new[]{Root,Covers,Cache,Images,Accounts,Imports,Transfers,Telegram})System.IO.Directory.CreateDirectory(dir);}
  public static string AccountDir(string id){return System.IO.Path.Combine(Accounts,id);}
  public static string AccountStateFile(string id){return System.IO.Path.Combine(AccountDir(id),"state.json");}
 }
 public static class TimeText {
  public static string Clock(double seconds){
   if(double.IsNaN(seconds)||double.IsInfinity(seconds)||seconds<0)seconds=0;
   int total=(int)Math.Floor(seconds);
   return total>=3600?string.Format(CultureInfo.InvariantCulture,"{0}:{1:00}:{2:00}",total/3600,(total%3600)/60,total%60):string.Format(CultureInfo.InvariantCulture,"{0}:{1:00}",total/60,total%60);
  }
  public static string LongSpan(double seconds){
   if(double.IsNaN(seconds)||seconds<0)seconds=0;int total=(int)Math.Round(seconds);
   if(total<60)return total+" с";
   int minutes=total/60,hours=minutes/60;if(hours>0)return hours+" ч "+(minutes%60)+" мин";
   return minutes+" мин";
  }
 }
 public class Track : INotifyPropertyChanged {
  string title="",artist="",album="",url="",source="",filePath="",coverUrl="",coverPath="",playbackUrl="",format="",lyricsPath="";
  double duration; bool isVideo,isSet,isFavorite,isCurrent,isEphemeral,lockedMetadata;
  BitmapSource cover;
  public string Id {get;set;}=Guid.NewGuid().ToString();
  public string Title {get{return title;}set{title=value??"";On();}}
  public string Artist {get{return artist;}set{artist=value??"";On();On(nameof(MetaLine));}}
  public string Album {get{return album;}set{album=value??"";On();On(nameof(MetaLine));}}
  public string Url {get{return url;}set{url=value??"";On();}}
  public string Source {get{return source;}set{source=value??"";On();On(nameof(SourceLabel));On(nameof(IsOnline));}}
  public string FilePath {get{return filePath;}set{filePath=value??"";On();}}
  public string CoverUrl {get{return coverUrl;}set{coverUrl=value??"";On();}}
  public string CoverPath {get{return coverPath;}set{coverPath=value??"";On();}}
  public string PlaybackUrl {get{return playbackUrl;}set{playbackUrl=value??"";On();}}
  public string Format {get{return format;}set{format=value??"";On();}}
  public int LyricShiftMs {get;set;}
  public string LyricsPath {get{return lyricsPath;}set{lyricsPath=value??"";On();}}
  public double Duration {get{return duration;}set{duration=value;On();On(nameof(DurationLabel));}}
  public bool IsVideo {get{return isVideo;}set{isVideo=value;On();On(nameof(SourceLabel));}}
  public bool IsSet {get{return isSet;}set{isSet=value;On();}}
  public bool CatalogTitle {get{return lockedMetadata;}set{lockedMetadata=value;On();}}
  [ScriptIgnore] public BitmapSource Cover {get{return cover;}set{cover=value;On();}}
  [ScriptIgnore] public bool IsFavorite {get{return isFavorite;}set{isFavorite=value;On();}}
  [ScriptIgnore] public bool IsCurrent {get{return isCurrent;}set{isCurrent=value;On();}}
  [ScriptIgnore] public bool IsEphemeral {get{return isEphemeral;}set{isEphemeral=value;On();}}
  [ScriptIgnore] public bool IsOnline => !string.Equals(Source,"local",StringComparison.OrdinalIgnoreCase);
  [ScriptIgnore] public string RowAction => Source=="telegram"?"Скопировать ссылку на пост Telegram":"Слушать";
  [ScriptIgnore] public string SourceLabel => Source=="telegram"?"Копировать ссылку Telegram":Source=="youtube"?"YouTube":Source=="soundcloud"?"SoundCloud":Source=="catalog"?"Каталог":Source=="local"?(IsVideo?"Видео":"Файл"):"Онлайн";
  [ScriptIgnore] public string MetaLine {
   get {
    var parts=new List<string>();
    if(!string.IsNullOrWhiteSpace(Artist))parts.Add(Artist);
    if(!string.IsNullOrWhiteSpace(Album))parts.Add(Album);
    if(parts.Count==0||Source=="telegram")parts.Add(SourceLabel);
    return string.Join(" · ",parts);
   }
  }
  [ScriptIgnore] public string DurationLabel => Duration>0?TimeText.Clock(Duration):"";
  [ScriptIgnore] public string Initial {get{var s=string.IsNullOrWhiteSpace(Title)?"S":Title.Trim();return s.Substring(0,1).ToUpperInvariant();}}
  [ScriptIgnore] public string SearchText => (Title+" "+Artist+" "+Album+" "+SourceLabel).ToLowerInvariant().Replace('ё','е');
  public event PropertyChangedEventHandler PropertyChanged;
  void On([CallerMemberName]string name=null){PropertyChanged?.Invoke(this,new PropertyChangedEventArgs(name));}
 }
 public class PlaylistView : INotifyPropertyChanged {
  string name="";int count;
  public string Name {get{return name;}set{name=value??"";On();}}
  public int Count {get{return count;}set{count=value;On();}}
  public event PropertyChangedEventHandler PropertyChanged;
  void On([CallerMemberName]string name=null){PropertyChanged?.Invoke(this,new PropertyChangedEventArgs(name));}
 }
 public class TrackStat {
  public double Seconds {get;set;}
  public int Plays {get;set;}
  public int Skips {get;set;}
  public string LastPlayed {get;set;}="";
  public Dictionary<string,double> Days {get;set;}=new Dictionary<string,double>();
  public Dictionary<string,int> PlayDays {get;set;}=new Dictionary<string,int>();
  public Dictionary<string,int> SkipDays {get;set;}=new Dictionary<string,int>();
 }
 public class ListeningStats {
  public Dictionary<string,TrackStat> Tracks {get;set;}=new Dictionary<string,TrackStat>();
  public Dictionary<string,double> Days {get;set;}=new Dictionary<string,double>();
 }
 public class AppState {
  public List<string> HeardKeys {get;set;}=new List<string>();
  public List<Track> Tracks {get;set;}=new List<Track>();
  public Dictionary<string,List<string>> Playlists {get;set;}=new Dictionary<string,List<string>>();
  public List<string> History {get;set;}=new List<string>();
  public List<string> RecentSearches {get;set;}=new List<string>();
  public double Volume {get;set;}=85;
  public double Speed {get;set;}=1;
  public bool PitchWithSpeed {get;set;}
  public bool PauseOnMic {get;set;}=true;
  public bool FullVersions {get;set;}=true;
  public ListeningStats Stats {get;set;}=new ListeningStats();
  public string TelegramTokenFile {get;set;}="";
 }
 public class StatRow : INotifyPropertyChanged {
  string title="",subtitle="",value="";double bar;BitmapSource image;
  public string Title {get{return title;}set{title=value??"";On();}}
  public string Subtitle {get{return subtitle;}set{subtitle=value??"";On();}}
  public string Value {get{return value;}set{value=value??"";On();}}
  public double Bar {get{return bar;}set{bar=value;On();}}
  [ScriptIgnore] public BitmapSource Image {get{return image;}set{image=value;On();}}
  public event PropertyChangedEventHandler PropertyChanged;
  void On([CallerMemberName]string name=null){PropertyChanged?.Invoke(this,new PropertyChangedEventArgs(name));}
 }
 public class LyricLine {
  public double EndTime {get;set;}
  public double Time {get;set;} public string Text {get;set;}="";
  [ScriptIgnore] public bool IsSynced => Time>=0;
 }
 public class DayStatRow : INotifyPropertyChanged {
  string label="",value="";double bar;
  public string Label {get{return label;}set{label=value??"";On();}}
  public string Value {get{return value;}set{value=value??"";On();}}
  public double Bar {get{return bar;}set{bar=value;On();}}
  public event PropertyChangedEventHandler PropertyChanged;
  void On([CallerMemberName]string name=null){PropertyChanged?.Invoke(this,new PropertyChangedEventArgs(name));}
 }
 public class AccountInfo {
  public string Id {get;set;}=""; public string Name {get;set;}=""; public string CreatedAt {get;set;}="";
 }
 public class AccountsIndex {
  public string ActiveId {get;set;}="main"; public List<AccountInfo> Accounts {get;set;}=new List<AccountInfo>();
 }
 public class AccountView : INotifyPropertyChanged {
  string id="",name="",summary="";bool active;
  public string Id {get{return id;}set{id=value??"";On();}}
  public string Name {get{return name;}set{name=value??"";On();On(nameof(Initial));}}
  public string Summary {get{return summary;}set{summary=value??"";On();}}
  public bool IsActive {get{return active;}set{active=value;On();On(nameof(ActionLabel));}}
  public string ActionLabel => IsActive?"Активный":"Войти";
  public string Initial => string.IsNullOrWhiteSpace(Name)?"S":Name.Trim().Substring(0,1).ToUpperInvariant();
  public event PropertyChangedEventHandler PropertyChanged;
  void On([CallerMemberName]string name=null){PropertyChanged?.Invoke(this,new PropertyChangedEventArgs(name));}
 }
 public class LegacyMedia {
  public string id {get;set;} public string name {get;set;} public string type {get;set;} public string title {get;set;} public string artist {get;set;} public string album {get;set;} public string cover {get;set;} public bool video {get;set;} public long size {get;set;}
 }
 public class LegacyLink {
  public string id {get;set;} public string title {get;set;} public string artist {get;set;} public string album {get;set;} public string url {get;set;} public string image {get;set;} public bool catalogTitle {get;set;}
 }
 public class LegacyState {
  public List<LegacyLink> links {get;set;} public Dictionary<string,List<string>> lists {get;set;} public List<string> history {get;set;} public string volume {get;set;} public Dictionary<string,LegacyMedia> media {get;set;}
 }
 public class RelayCommand : System.Windows.Input.ICommand {
  readonly Action<object> run;readonly Predicate<object> can;
  public RelayCommand(Action<object> run, Predicate<object> can=null){this.run=run;this.can=can;}
  public bool CanExecute(object parameter){return can==null||can(parameter);}
  public void Execute(object parameter){run(parameter);}
  public event EventHandler CanExecuteChanged {add{System.Windows.Input.CommandManager.RequerySuggested+=value;}remove{System.Windows.Input.CommandManager.RequerySuggested-=value;}}
 }
 public class BoolNegationConverter : System.Windows.Data.IValueConverter {
  public object Convert(object value,System.Type targetType,object parameter,CultureInfo culture)=>value is bool b?!b:true;
  public object ConvertBack(object value,System.Type targetType,object parameter,CultureInfo culture)=>throw new NotImplementedException();
 }
}
