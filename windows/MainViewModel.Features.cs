using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace Starlight {
 public partial class MainViewModel {
  AccountsIndex accountsIndex;AccountInfo currentAccount;
  string newAccountName="",statsTodayText="0 мин",statsWeekText="0 мин",statsMonthText="0 мин",statsAllTimeText="0 мин",statsTotalText="0 мин",statsPlaysText="0",statsSkipsText="0",statsPeriodLabel="За всё время";
  int statsPeriodDays;
  string importPlaylistUrl="",importListText="",importStatus="",telegramToken="",telegramStatus="";
  bool isImportBusy,isTelegramConnected;
  TelegramBotService telegramBot;
  bool waveMode;string waveSeedId="";int waveFailures;

  public ObservableCollection<AccountView> AccountViews {get;}=new ObservableCollection<AccountView>();
  public ObservableCollection<StatRow> TopTracks {get;}=new ObservableCollection<StatRow>();
  public ObservableCollection<StatRow> TopArtists {get;}=new ObservableCollection<StatRow>();
  public ObservableCollection<DayStatRow> DayStats {get;}=new ObservableCollection<DayStatRow>();

  public RelayCommand SetStatsPeriodCommand {get;private set;}
  public RelayCommand SwitchAccountCommand {get;private set;}
  public RelayCommand CreateAccountCommand {get;private set;}
  public RelayCommand DeleteAccountCommand {get;private set;}
  public RelayCommand ExportLibraryCommand {get;private set;}
  public RelayCommand ImportLibraryCommand {get;private set;}
  public RelayCommand ImportPlaylistCommand {get;private set;}
  public RelayCommand ImportTextCommand {get;private set;}
  public RelayCommand ConnectTelegramCommand {get;private set;}
  public RelayCommand DisconnectTelegramCommand {get;private set;}
  public RelayCommand StartWaveCommand {get;private set;}

  public bool IsStatsView => CurrentView=="stats";
  public bool IsAccountView => CurrentView=="account";
  public bool IsImportView => CurrentView=="import";
  public string StatsTodayText {get=>statsTodayText;private set{Set(ref statsTodayText,value);}}
  public string StatsWeekText {get=>statsWeekText;private set{Set(ref statsWeekText,value);}}
  public string StatsMonthText {get=>statsMonthText;private set{Set(ref statsMonthText,value);}}
  public string StatsAllTimeText {get=>statsAllTimeText;private set{Set(ref statsAllTimeText,value);}}
  public string StatsTotalText {get=>statsTotalText;private set{Set(ref statsTotalText,value);}}
  public string StatsPlaysText {get=>statsPlaysText;private set{Set(ref statsPlaysText,value);}}
  public string StatsSkipsText {get=>statsSkipsText;private set{Set(ref statsSkipsText,value);}}
  public string StatsPeriodLabel {get=>statsPeriodLabel;private set{Set(ref statsPeriodLabel,value);}}
  public string StatsTopTracksTitle => "Топ треков · "+StatsPeriodLabel.ToLowerInvariant();
  public string StatsTopArtistsTitle => "Топ исполнителей · "+StatsPeriodLabel.ToLowerInvariant();
  public int StatsPeriodDays {get=>statsPeriodDays;private set{statsPeriodDays=value;On();On(nameof(StatsPeriodLabel));On(nameof(StatsTopTracksTitle));On(nameof(StatsTopArtistsTitle));}}
  public string CurrentAccountName => currentAccount==null?"":currentAccount.Name;
  public string NewAccountName {get=>newAccountName;set{newAccountName=value??"";On();}}
  public string AccountStorageText => "Данные сохраняются локально: "+AppPaths.Root;
  public string ImportPlaylistUrl {get=>importPlaylistUrl;set{importPlaylistUrl=value??"";On();}}
  public string ImportListText {get=>importListText;set{importListText=value??"";On();}}
  public string ImportStatus {get=>importStatus;private set{Set(ref importStatus,value??"");}}
  public bool IsImportBusy {get=>isImportBusy;private set{if(Set(ref isImportBusy,value))On(nameof(IsNotImportBusy));}}
  public bool IsNotImportBusy => !IsImportBusy;
  public string TelegramToken {get=>telegramToken;set{telegramToken=value??"";On();}}
  public string TelegramStatus {get=>telegramStatus;private set{Set(ref telegramStatus,value??"");}}
  public bool IsTelegramConnected {get=>isTelegramConnected;private set{if(Set(ref isTelegramConnected,value)){On(nameof(TelegramButtonLabel));On(nameof(IsTelegramDisconnected));}}}
  public bool IsTelegramDisconnected => !IsTelegramConnected;
  public string TelegramButtonLabel => IsTelegramConnected?"Переподключить":"Подключить бота";
  public bool IsWaveActive {get=>waveMode;private set{Set(ref waveMode,value);}}

  void InitAccountsAndStats(){
   AppPaths.Ensure();
   accountsIndex=AccountStore.LoadIndex();
   currentAccount=accountsIndex.Accounts.FirstOrDefault(a=>a.Id==accountsIndex.ActiveId)??accountsIndex.Accounts[0];
   Directory.CreateDirectory(AppPaths.AccountDir(currentAccount.Id));
   statePath=AppPaths.AccountStateFile(currentAccount.Id);
   if(currentAccount.Id=="main"&&!File.Exists(statePath)&&File.Exists(AppPaths.StateFile))File.Copy(AppPaths.StateFile,statePath,true);
   stats=new ListeningStats();lastTickUtc=DateTime.UtcNow;
  }
  void InitializeFeatures(){
   SetStatsPeriodCommand=new RelayCommand(p=>{int days;string value=Convert.ToString(p)??"all";statsPeriodDays=int.TryParse(value,out days)?days:0;On(nameof(StatsPeriodDays));On(nameof(StatsPeriodLabel));On(nameof(StatsTopTracksTitle));On(nameof(StatsTopArtistsTitle));RefreshStatsPage();});
   SwitchAccountCommand=new RelayCommand(p=>{var view=p as AccountView;if(view!=null&&!view.IsActive)_=SwitchAccountAsync(view);});
   CreateAccountCommand=new RelayCommand(p=>{_=CreateAccountAsync();});
   DeleteAccountCommand=new RelayCommand(p=>DeleteAccount(p as AccountView));
   ExportLibraryCommand=new RelayCommand(p=>ExportLibrary());
   ImportLibraryCommand=new RelayCommand(p=>{_=ImportLibraryAsync();});
   ImportPlaylistCommand=new RelayCommand(p=>{_=ImportPlaylistAsync();});
   ImportTextCommand=new RelayCommand(p=>{_=ImportTextAsync();});
   ConnectTelegramCommand=new RelayCommand(p=>{_=ConnectTelegramAsync();});
   DisconnectTelegramCommand=new RelayCommand(p=>DisconnectTelegram());
   StartWaveCommand=new RelayCommand(p=>{_=StartWaveFromCommandAsync(p as Track);});
   ChannelImportCommand=new RelayCommand(p=>{_=ImportChannelAsync();});
   TimingCommand=new RelayCommand(TimingAction);
   GeniusCommand=new RelayCommand(p=>{_=RequestGeniusAsync();});
   LoadLyricsFileCommand=new RelayCommand(p=>LoadLyricsFile());
   telegramBot=new TelegramBotService();
   telegramBot.AudioReceived=a=>RunOnUi(()=>AddTelegramAudioAsync(a));
   telegramBot.ImportRequested=(text,chatId)=>RunOnUi(()=>ImportFromBotAsync(text));
   telegramBot.WaveRequested=chatId=>RunOnUi(()=>StartWaveAsync());
   telegramBot.StatsRequested=chatId=>RunOnUi(()=>Task.FromResult(BuildStatsMessage()));
   RefreshAccountsView();RefreshStatsPage();_=RestoreTelegramAsync();
  }
  Task<T> RunOnUi<T>(Func<Task<T>> action){return System.Windows.Threading.Dispatcher.CurrentDispatcher.InvokeAsync(action).Task.Unwrap();}
  void DisposeFeatures(){try{telegramBot?.Dispose();}catch{}}
  void FlushStatsNow(){if(statsDirty){statsDirty=false;statsFlushSeconds=0;SaveState();if(CurrentView=="stats")RefreshStatsPage();}}

  void TrackListening(double delta){
   if(CurrentTrack==null||delta<=0)return;delta=Math.Min(delta,1.5);string date=DateTime.Now.ToString("yyyy-MM-dd");string id=CurrentTrack.Id;if(string.IsNullOrWhiteSpace(id))return;
   TrackStat entry;if(!stats.Tracks.TryGetValue(id,out entry)){entry=new TrackStat();stats.Tracks[id]=entry;}
   entry.Seconds+=delta;double day;entry.Days.TryGetValue(date,out day);entry.Days[date]=day+delta;entry.LastPlayed=DateTime.Now.ToString("yyyy-MM-dd HH:mm");
   double totalDay;stats.Days.TryGetValue(date,out totalDay);stats.Days[date]=totalDay+delta;statsDirty=true;statsFlushSeconds+=delta;
  }
  void RecordPlayStart(){
   waveFailures=0;
   if(CurrentTrack==null)return;string id=CurrentTrack.Id;if(string.IsNullOrWhiteSpace(id))return;string date=DateTime.Now.ToString("yyyy-MM-dd");
   TrackStat entry;if(!stats.Tracks.TryGetValue(id,out entry)){entry=new TrackStat();stats.Tracks[id]=entry;}
   entry.Plays++;int count;entry.PlayDays.TryGetValue(date,out count);entry.PlayDays[date]=count+1;entry.LastPlayed=DateTime.Now.ToString("yyyy-MM-dd HH:mm");statsDirty=true;
  }
  public void MarkSkip(){
   if(CurrentTrack==null||!IsPlaying)return;if(PositionSeconds>25||(DurationSeconds>0&&PositionSeconds>DurationSeconds*.35))return;
   string id=CurrentTrack.Id,date=DateTime.Now.ToString("yyyy-MM-dd");TrackStat entry;if(!stats.Tracks.TryGetValue(id,out entry)){entry=new TrackStat();stats.Tracks[id]=entry;}
   entry.Skips++;int count;entry.SkipDays.TryGetValue(date,out count);entry.SkipDays[date]=count+1;statsDirty=true;
  }
  static double DayValue(Dictionary<string,double> days,Func<string,bool> filter){return days==null?0:days.Where(p=>filter(p.Key)).Sum(p=>p.Value);}
  static int DayCount(Dictionary<string,int> days,Func<string,bool> filter){return days==null?0:days.Where(p=>filter(p.Key)).Sum(p=>p.Value);}
  void RefreshStatsPage(){
   DateTime today=DateTime.Today;int period=StatsPeriodDays;
   Func<string,bool> inPeriod=key=>{if(period<=0)return true;DateTime date;if(!DateTime.TryParseExact(key,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out date))return false;return date>=today.AddDays(-(period-1))&&date<=today;};
   Func<int,Func<string,bool>> inLast=days=>key=>{DateTime date;if(!DateTime.TryParseExact(key,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out date))return false;return date>=today.AddDays(-(days-1))&&date<=today;};
   var todayFilter=inLast(1);var weekFilter=inLast(7);var monthFilter=inLast(30);
   double todaySeconds=stats.Days.Where(p=>todayFilter(p.Key)).Sum(p=>p.Value);
   double weekSeconds=stats.Days.Where(p=>weekFilter(p.Key)).Sum(p=>p.Value);
   double monthSeconds=stats.Days.Where(p=>monthFilter(p.Key)).Sum(p=>p.Value);
   double allSeconds=stats.Days.Values.Sum();double periodSeconds=stats.Days.Where(p=>inPeriod(p.Key)).Sum(p=>p.Value);
   StatsTodayText=TimeText.LongSpan(todaySeconds);StatsWeekText=TimeText.LongSpan(weekSeconds);StatsMonthText=TimeText.LongSpan(monthSeconds);StatsAllTimeText=TimeText.LongSpan(allSeconds);StatsTotalText=TimeText.LongSpan(periodSeconds);
   StatsPeriodLabel=period<=0?"За всё время":("За "+period+" "+Russian.Plural(period,"день","дня","дней"));
   On(nameof(StatsPeriodLabel));On(nameof(StatsTopTracksTitle));On(nameof(StatsTopArtistsTitle));
   var trackRows=stats.Tracks.Select(pair=>new{stat=pair.Value,track=tracks.FirstOrDefault(t=>t.Id==pair.Key),seconds=DayValue(pair.Value.Days,inPeriod)}).Where(x=>x.seconds>0).OrderByDescending(x=>x.seconds).ToList();
   StatsPlaysText=trackRows.Sum(x=>DayCount(x.stat.PlayDays,inPeriod)).ToString("N0",CultureInfo.InvariantCulture);StatsSkipsText=trackRows.Sum(x=>DayCount(x.stat.SkipDays,inPeriod)).ToString("N0",CultureInfo.InvariantCulture);
   TopTracks.Clear();double maxTrack=trackRows.Count>0?trackRows[0].seconds:0;
   foreach(var item in trackRows.Take(8)){int plays=DayCount(item.stat.PlayDays,inPeriod);TopTracks.Add(new StatRow{Title=item.track!=null?item.track.Title:"Трек",Subtitle=(item.track!=null&&!string.IsNullOrWhiteSpace(item.track.Artist)?item.track.Artist:"Без исполнителя")+" · "+plays+" "+Russian.Plural(plays,"прослушивание","прослушивания","прослушиваний"),Value=TimeText.LongSpan(item.seconds),Bar=maxTrack>0?100*item.seconds/maxTrack:0,Image=item.track?.Cover});}
   var groups=trackRows.GroupBy(x=>string.IsNullOrWhiteSpace(x.track?.Artist)?"Без исполнителя":x.track.Artist).Select(g=>new{Name=g.Key,Seconds=g.Sum(x=>x.seconds),Tracks=g.Select(x=>x.track?.Title).Where(x=>x!=null).Distinct().Count()}).OrderByDescending(g=>g.Seconds).Take(6).ToList();
   TopArtists.Clear();double maxArtist=groups.Count>0?groups[0].Seconds:0;
   foreach(var group in groups)TopArtists.Add(new StatRow{Title=group.Name,Subtitle=group.Tracks+" "+Russian.Plural(group.Tracks,"трек","трека","треков"),Value=TimeText.LongSpan(group.Seconds),Bar=maxArtist>0?100*group.Seconds/maxArtist:0});
   DayStats.Clear();var days=new List<Tuple<DateTime,double>>();for(int i=6;i>=0;i--){var date=today.AddDays(-i);double seconds;stats.Days.TryGetValue(date.ToString("yyyy-MM-dd"),out seconds);days.Add(Tuple.Create(date,seconds));}
   double maxDay=days.Count>0?days.Max(d=>d.Item2):0;
   foreach(var day in days)DayStats.Add(new DayStatRow{Label=day.Item1.ToString("dd.MM",CultureInfo.InvariantCulture),Value=day.Item2>=60?Math.Round(day.Item2/60)+" мин":Math.Round(day.Item2)+" с",Bar=maxDay>0?Math.Max(day.Item2>0?3:0,124*day.Item2/maxDay):0});
  }
  string BuildStatsMessage(){
   RefreshStatsPage();string top=string.Join("; ",TopTracks.Take(3).Select(t=>t.Title+" — "+t.Value));
   return "Starlight · статистика\nСегодня: "+StatsTodayText+"\n7 дней: "+StatsWeekText+"\n30 дней: "+StatsMonthText+"\nВсего: "+StatsAllTimeText+"\nПрослушиваний за период: "+StatsPlaysText+(string.IsNullOrWhiteSpace(top)?"":"\nТоп: "+top);
  }

  readonly HashSet<string> heardKeys=new HashSet<string>(StringComparer.Ordinal);
  Track waveBasis;
  static IEnumerable<string> WaveKeys(Track t){
   if(t==null)yield break;
   if(!string.IsNullOrWhiteSpace(t.Id))yield return "id:"+t.Id;
   foreach(string url in new[]{t.Url,t.PlaybackUrl}){
    if(string.IsNullOrWhiteSpace(url))continue;
    string video=YouTubeId(url);
    if(!string.IsNullOrEmpty(video))yield return "yt:"+video;
    else yield return "url:"+url.Split('?','#')[0].TrimEnd('/').ToLowerInvariant();
   }
   if(!string.IsNullOrEmpty(t.FilePath))yield return "file:"+t.FilePath.ToLowerInvariant();
   string title=Regex.Replace(t.Title??"", @"(?i)\s*[\[(|]\s*(?:official|audio|video|lyrics|клип|премьера)\b.*","").Trim();
   string artist=Regex.Replace(t.Artist??"", @"(?i)\s*-\s*topic$","").Trim();
   var split=Regex.Split(title,@"\s+[-–—]\s+",RegexOptions.None);
   if(split.Length==2){artist=split[0];title=split[1];}
   if(title.Length>0&&artist.Length>0)yield return "song:"+Regex.Replace((artist+"|"+title).ToLowerInvariant().Replace('ё','е'),@"[^\p{L}\p{N}|]","");
  }
  void RestoreWaveHistory(){
   foreach(var t in tracks){
    TrackStat stat;
    if(history.Contains(t.Id)||(stats?.Tracks!=null&&stats.Tracks.TryGetValue(t.Id,out stat)&&stat!=null&&(stat.Plays>0||stat.Seconds>0||stat.Skips>0)))
     heardKeys.UnionWith(WaveKeys(t));
   }
  }
  List<Track> Fresh(IEnumerable<Track> candidates,Track basis,IEnumerable<Track> exclude=null){
   var seen=new HashSet<string>(heardKeys);
   seen.UnionWith(WaveKeys(CurrentTrack));seen.UnionWith(WaveKeys(basis));
   if(exclude!=null)foreach(var old in exclude)seen.UnionWith(WaveKeys(old));
   var result=new List<Track>();
   foreach(var t in candidates){
    if(t==null||t.IsSet)continue;
    var keys=WaveKeys(t).ToArray();
    if(keys.Any(seen.Contains))continue;
    seen.UnionWith(keys);result.Add(t);
   }
   return result;
  }
  async Task<MediaInfo> FindWaveSeedAsync(Track basis=null){
   Track seed=basis??CurrentTrack;
   if(seed==null){
    var recent=history.Distinct().Select(id=>tracks.FirstOrDefault(t=>t.Id==id)).Where(t=>t!=null).ToList();
    var favorites=tracks.Where(t=>t.IsFavorite).OrderBy(t=>random.Next()).ToList();
    seed=favorites.FirstOrDefault()??recent.FirstOrDefault()??tracks.FirstOrDefault();
   }
   if(seed==null)return null;
   string videoId=YouTubeId(seed.PlaybackUrl);if(videoId=="")videoId=YouTubeId(seed.Url);
   if(videoId!="")return new MediaInfo{Id=videoId,WebpageUrl="https://www.youtube.com/watch?v="+videoId};
   string query=((seed.Artist??"")+" "+(seed.Title??"")).Trim();if(query.Length==0)return null;
   var search=await yt.SearchYouTube(query,3,CancellationToken.None);var entry=search.Entries.FirstOrDefault(e=>!string.IsNullOrWhiteSpace(e.Url)&&e.Duration>0&&YouTubeId(e.Url)!="");if(entry==null)return null;
   return new MediaInfo{Id=YouTubeId(entry.Url),WebpageUrl=entry.Url};
  }
  async Task<List<Track>> BuildWaveTracksAsync(string seedId,HashSet<string> existingUrls){
   var result=new List<Track>();if(string.IsNullOrWhiteSpace(seedId))return result;
   var info=await yt.GetPlaylist("https://www.youtube.com/watch?v="+seedId+"&list=RD"+seedId,CancellationToken.None);
   foreach(var entry in info.Entries.Take(30)){
    string url=entry.Url;if(string.IsNullOrWhiteSpace(url)){string id=YouTubeId(entry.WebpageUrl);if(id!="")url="https://www.youtube.com/watch?v="+id;}
    if(string.IsNullOrWhiteSpace(url)||existingUrls.Contains(url))continue;
    existingUrls.Add(url);
    var existing=tracks.FirstOrDefault(t=>string.Equals(t.Url,url,StringComparison.OrdinalIgnoreCase));
    if(existing!=null){result.Add(existing);continue;}
    string ytId=YouTubeId(url);string cover=entry.Thumbnail;if(string.IsNullOrWhiteSpace(cover)&&ytId!="")cover="https://i.ytimg.com/vi/"+ytId+"/hqdefault.jpg";
    result.Add(new Track{Id=Guid.NewGuid().ToString(),Title=string.IsNullOrWhiteSpace(entry.Title)?"Трек":entry.Title,Artist=entry.Artist??"",Url=url,Source="youtube",Duration=entry.Duration,IsEphemeral=true,CoverUrl=cover});
   }
   return result;
  }
  static bool RequiresLogin(string message){
   return Regex.IsMatch(message??"", "sign in|not a bot|cookies-from-browser|login required",RegexOptions.IgnoreCase);
  }
  static string LocalWavePath(Track t){
   if(t==null||t.IsSet||t.Source=="catalog")return null;
   if(!t.IsOnline)return File.Exists(t.FilePath)?t.FilePath:null;
   string key=string.IsNullOrWhiteSpace(t.PlaybackUrl)?t.Url:t.PlaybackUrl;
   if(string.IsNullOrWhiteSpace(key))return null;
   string path=Path.Combine(AppPaths.Cache,CoverLoader.Hash(key)+".m4a");
   try{return File.Exists(path)&&new FileInfo(path).Length>2048?path:null;}catch(IOException){return null;}
  }
  double WaveWeight(Track t,string artist){
   double score=random.NextDouble()+(t.IsFavorite?0.48:0)+(!string.IsNullOrEmpty(artist)&&string.Equals(artist,t.Artist,StringComparison.OrdinalIgnoreCase)?0.35:0);
   TrackStat stat;
   if(stats!=null&&stats.Tracks.TryGetValue(t.Id,out stat)){
    score+=Math.Min(0.35,Math.Log(1+stat.Seconds/120)*0.13);
    score-=Math.Min(0.7,0.65*stat.Skips/Math.Max(1.0,stat.Plays));
   }
   if(history.Take(3).Contains(t.Id))score-=0.4;
   return score;
  }
  async Task AddWaveSuggestionsAsync(int startGeneration){
   try{
    var seed=await FindWaveSeedAsync(waveBasis);
    if(seed==null||disposed||generation!=startGeneration||!waveMode)return;
    string id=YouTubeId(seed.WebpageUrl);
    if(string.IsNullOrEmpty(id))id=seed.Id;
    if(string.IsNullOrEmpty(id))return;
    var urls=new HashSet<string>(queue.Select(t=>t.Url),StringComparer.OrdinalIgnoreCase);
    var suggestions=await BuildWaveTracksAsync(id,urls);
    if(disposed||generation!=startGeneration||!waveMode||suggestions.Count==0)return;
    int index=1;
    foreach(var item in Fresh(suggestions,waveBasis,queue).Take(8)){
     if(YouTubeId(item.Url)==id||queue.Any(t=>t.Id==item.Id))continue;
     queue.Insert(Math.Min(index,queue.Count),item);index+=2;
    }
    SyncQueue();ImportStatus="Моя волна · "+queue.Count;
   }catch(Exception){/* Keep the ready local queue when recommendations are unavailable. */}
  }
  List<Track> LocalWave(){
   var artist=waveBasis?.Artist??CurrentTrack?.Artist;
   return Fresh(tracks,waveBasis).Where(t=>t!=CurrentTrack&&t.Id!=CurrentTrack?.Id)
    .Select(t=>new {track=t,path=LocalWavePath(t)}).Where(x=>x.path!=null)
    .GroupBy(x=>x.path,StringComparer.OrdinalIgnoreCase).Select(g=>g.First().track)
    .OrderByDescending(t=>WaveWeight(t,artist)).ToList();
  }
  async Task<string> StartLocalWaveAsync(string reason){
   if(disposed)return "";
   var wave=LocalWave().Where(t=>waveBasis==null||string.Equals(t.Artist,waveBasis.Artist,StringComparison.OrdinalIgnoreCase)).ToList();
   if(wave.Count==0){
    ImportStatus=reason+" Добавь другие треки на компьютер для локальной волны.";
    Notify(ImportStatus);return ImportStatus;
   }
   queue.Clear();queue.AddRange(wave);queueIndex=0;SyncQueue();
   waveSeedId="";waveMode=true;waveFailures=0;On(nameof(IsWaveActive));
   ImportStatus=(reason+" Волна из медиатеки · "+wave.Count).Trim();
   Notify(ImportStatus);
   await PlayTrackAsync(wave[0],false);
   return ImportStatus;
  }
  async Task<List<Track>> ArtistWaveAsync(Track basis){
   var items=new List<Track>();
   if(basis==null||string.IsNullOrWhiteSpace(basis.Artist))return items;
   string artist=Regex.Replace(basis.Artist,@"(?i)\s*-\s*topic$","").Trim();
   if(artist.Length<2)return items;
   try{
    using(var timeout=new CancellationTokenSource(6500)){
     var result=await Task.Run(()=>Catalog.Search(0,"sc",artist,null,timeout.Token));
     var data=json.DeserializeObject(json.Serialize(result)) as Dictionary<string,object>;
     var rows=data?["hits"] as object[];
     if(rows==null)return items;
     string key=Regex.Replace(artist.ToLowerInvariant(),@"[^\p{L}\p{N}]","");
     foreach(var row in rows.OfType<Dictionary<string,object>>()){
      string name=HitValue(row,"artist"),title=HitValue(row,"title"),url=HitValue(row,"url");
      string author=Regex.Replace(name.ToLowerInvariant(),@"[^\p{L}\p{N}]","");
      if(key.Length<2||!Regex.IsMatch(author,"^"+Regex.Escape(key)+@"(?:\d{1,3}|music|official)?$")||string.IsNullOrWhiteSpace(url))continue;
      if(Regex.IsMatch(title,@"(?i)\b(reupload|sped up|slowed|перезалив)\b"))continue;
      items.Add(new Track{Id=Guid.NewGuid().ToString(),Title=title,Artist=artist,Url=url,Source="soundcloud",IsEphemeral=true});
     }
    }
   }catch(System.Net.Http.HttpRequestException){}catch(OperationCanceledException){}catch(ArgumentException){}catch(InvalidOperationException){}
   return items;
  }
  async Task<string> StartWaveAsync(Track basis=null){
   if(IsImportBusy){Notify("Подожди завершения текущего подбора или импорта.");return ImportStatus;}
   if(basis!=null&&basis.IsSet){Notify("Выбери отдельный трек для волны.");return "";}
   int start=generation;
   IsImportBusy=true;
   ImportStatus=basis==null?"Собираем «Мою волну»…":"Ищем похожие на «"+basis.Title+"»…";
   Notify(ImportStatus);
   try{
    RestoreWaveHistory();
    if(basis==null&&Fresh(tracks,null).Any(t=>LocalWavePath(t)!=null)){
     waveBasis=null;
     string status=await StartLocalWaveAsync("");
     _=AddWaveSuggestionsAsync(generation);
     return status;
    }
    string id="";
    var wave=new List<Track>();
    bool unavailable=false;
    try{
     var seed=await FindWaveSeedAsync(basis);
     if(start!=generation||disposed)return "";
     if(seed!=null){
      id=YouTubeId(seed.WebpageUrl);
      if(string.IsNullOrEmpty(id))id=seed.Id;
      if(!string.IsNullOrEmpty(id)){
       var raw=await BuildWaveTracksAsync(id,new HashSet<string>(StringComparer.OrdinalIgnoreCase));
       wave=Fresh(raw.Where(t=>YouTubeId(t.Url)!=id),basis);
      }
     }
    }catch(Exception){unavailable=true;}
    if(start!=generation||disposed)return "";
    if(wave.Count==0){
     var artistTracks=await ArtistWaveAsync(basis??CurrentTrack??tracks.FirstOrDefault(t=>t.IsFavorite)??tracks.FirstOrDefault());
     if(start!=generation||disposed)return "";
     wave=Fresh(artistTracks,basis);id="";
    }
    if(wave.Count==0&&basis!=null&&!string.IsNullOrWhiteSpace(basis.Artist)){
     wave=Fresh(tracks.Where(t=>string.Equals(t.Artist,basis.Artist,StringComparison.OrdinalIgnoreCase)&&LocalWavePath(t)!=null),basis);
     id="";
    }
    if(wave.Count==0){
     ImportStatus=unavailable?"Источник недоступен. Новых треков в медиатеке нет.":"Новых треков не нашлось. Выбери другой трек для волны.";
     Notify(ImportStatus);return ImportStatus;
    }
    waveBasis=basis;waveSeedId=id;waveMode=true;waveFailures=0;
    queue.Clear();queue.AddRange(wave);queueIndex=0;SyncQueue();On(nameof(IsWaveActive));
    ImportStatus=(basis==null?"Моя волна":"Волна по «"+basis.Title+"»")+" · "+wave.Count;
    Notify(ImportStatus);
    await PlayTrackAsync(wave[0],false);
    return ImportStatus;
   }catch(Exception){Notify("Не удалось подобрать новые треки.");return "Подбор недоступен";}finally{IsImportBusy=false;}
  }
  async Task StartWaveFromCommandAsync(Track basis){await StartWaveAsync(basis);}
  async Task SkipWaveAfterFailureAsync(int failedGeneration){
   await Task.Delay(700);if(disposed||!waveMode||failedGeneration!=generation)return;
   await NextAsync(true);
  }
  bool waveLoading;
  async Task NextFreshWaveAsync(){
   if(waveLoading)return;
   int start=generation;
   waveLoading=true;
   try{
    var fresh=Fresh(queue.Skip(queueIndex+1),waveBasis);
    if(fresh.Count==0){
     string seed=YouTubeId(CurrentTrack?.Url);
     if(string.IsNullOrEmpty(seed))seed=waveSeedId;
     if(!string.IsNullOrEmpty(seed)){
      try{
       var more=await BuildWaveTracksAsync(seed,new HashSet<string>(StringComparer.OrdinalIgnoreCase));
       fresh=Fresh(more.Where(t=>YouTubeId(t.Url)!=seed),waveBasis,queue);
      }catch(Exception){}
     }
     if(disposed||start!=generation||!waveMode)return;
     if(fresh.Count==0){
      var alternatives=await ArtistWaveAsync(waveBasis??CurrentTrack);
      if(disposed||start!=generation||!waveMode)return;
      fresh=Fresh(alternatives,waveBasis,queue);
     }
     if(fresh.Count==0)fresh=Fresh(LocalWave().Where(t=>waveBasis==null||string.Equals(t.Artist,waveBasis.Artist,StringComparison.OrdinalIgnoreCase)),waveBasis,queue);
     if(fresh.Count==0){
      Notify("Волна закончилась. Новых треков пока нет.");
      return;
     }
     queue.AddRange(fresh);SyncQueue();
    }
    var next=shuffle?fresh[random.Next(fresh.Count)]:fresh[0];
    if(shuffle){
     queue.Remove(next);queue.Insert(queueIndex+1,next);SyncQueue();
    }
    await PlayTrackAsync(next,false);
   }finally{waveLoading=false;}
  }
 }
}