using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Starlight {
 public partial class MainViewModel : INotifyPropertyChanged, IDisposable {
  public const string FavoritesName="♥ Любимые";
  readonly MediaElement player;
  readonly YtDlpService yt;
  readonly JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=32000000,RecursionLimit=128};
  readonly List<Track> tracks=new List<Track>();
  readonly Dictionary<string,List<string>> playlists=new Dictionary<string,List<string>>();
  readonly List<string> history=new List<string>();
  readonly List<string> recentSearchList=new List<string>();
  readonly List<Track> queue=new List<Track>();
  readonly DispatcherTimer timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(50)};
  readonly DispatcherTimer saveTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(650)};
  readonly DispatcherTimer toastTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(3.2)};
  readonly DispatcherTimer sleepTimer=new DispatcherTimer{Interval=TimeSpan.FromMinutes(1)};
  readonly Random random=new Random();
  CancellationTokenSource searchCts,playCts;
  string statePath;
  ListeningStats stats=new ListeningStats();
  bool statsDirty;
  double statsFlushSeconds;
  DateTime lastTickUtc=DateTime.UtcNow;
  int searchId,generation,queueIndex=-1,repeatMode,sleepMinutes,sleepRemaining;
  bool shuffle,seeking,historyRecorded,disposed;
  string currentView="home",searchService="sc",onlineQuery="",libraryFilter="",libraryTitle="Медиатека",librarySubtitle="";
  string libraryEmptyText="Добавь музыку из поиска или файлы с компьютера.",searchStatus="",searchSummary="",downloadStatus="",toastMessage="",dialogError="",newPlaylistName="",activePlaylist,dialogTitle="Новый плейлист";
  double volume=85,speed=1,positionSeconds,durationSeconds,downloadPercent;
  bool isPlaying,isDownloading,isSearchBusy,isNowPlayingOpen,isQueueOpen,isPlaylistDialogOpen,hasPlaylistTarget,fullVersions=true;
  Track currentTrack,playlistTarget;
  readonly Stack<ViewState> viewBackStack=new Stack<ViewState>();
  ArtistCard currentArtist,albumArtistCard;AlbumCard currentAlbum;
  string artistName="",artistGenre="",artistMeta="",artistLink="",albumTitle="",albumArtist="",albumYear="",albumMeta="";
  BitmapSource artistImage,albumCover;
  class ViewState {public string View,Playlist;public ArtistCard Artist;public AlbumCard Album;}

  public ObservableCollection<Track> SearchResults {get;}=new ObservableCollection<Track>();
  public ObservableCollection<Track> LibraryTracks {get;}=new ObservableCollection<Track>();
  public ObservableCollection<Track> HomeTracks {get;}=new ObservableCollection<Track>();
  public ObservableCollection<Track> RecentTracks {get;}=new ObservableCollection<Track>();
  public ObservableCollection<Track> QueueItems {get;}=new ObservableCollection<Track>();
  public ObservableCollection<PlaylistView> UserPlaylists {get;}=new ObservableCollection<PlaylistView>();
  public ObservableCollection<string> RecentSearches {get;}=new ObservableCollection<string>();
  public ObservableCollection<ArtistCard> AlbumSearchArtists {get;}=new ObservableCollection<ArtistCard>();
  public ObservableCollection<AlbumCard> AlbumSearchAlbums {get;}=new ObservableCollection<AlbumCard>();
  public ObservableCollection<AlbumCard> ArtistAlbums {get;}=new ObservableCollection<AlbumCard>();
  public ObservableCollection<Track> ArtistSongs {get;}=new ObservableCollection<Track>();
  public ObservableCollection<Track> AlbumTracks {get;}=new ObservableCollection<Track>();

  public RelayCommand NavigateCommand {get;}
  public RelayCommand OpenPlaylistCommand {get;}
  public RelayCommand SearchCommand {get;}
  public RelayCommand SearchTermCommand {get;}
  public RelayCommand SetSourceCommand {get;}
  public RelayCommand ToggleFavoriteCommand {get;}
  public RelayCommand OpenPlaylistDialogCommand {get;}
  public RelayCommand OpenNewPlaylistCommand {get;}
  public RelayCommand AddToPlaylistCommand {get;}
  public RelayCommand CreatePlaylistCommand {get;}
  public RelayCommand ClosePlaylistDialogCommand {get;}
  public RelayCommand PlayCommand {get;}
  public RelayCommand PlayFromQueueCommand {get;}
  public RelayCommand TogglePlayPauseCommand {get;}
  public RelayCommand NextCommand {get;}
  public RelayCommand PreviousCommand {get;}
  public RelayCommand ToggleShuffleCommand {get;}
  public RelayCommand CycleRepeatCommand {get;}
  public RelayCommand ToggleNowPlayingCommand {get;}
  public RelayCommand OpenQueueCommand {get;}
  public RelayCommand CloseQueueCommand {get;}
  public RelayCommand OpenFilesCommand {get;}
  public RelayCommand PlayFavoritesCommand {get;}
  public RelayCommand CycleSleepCommand {get;}
  public RelayCommand SetSpeedCommand {get;}
  public RelayCommand BackCommand {get;}
  public RelayCommand OpenArtistCommand {get;}
  public RelayCommand OpenAlbumCommand {get;}
  public RelayCommand PlayAlbumCommand {get;}
  public RelayCommand PlayArtistCommand {get;}

  public MainViewModel(MediaElement media){
   player=media;
   yt=new YtDlpService(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"lib"));
   AppPaths.Ensure();
   InitAccountsAndStats();
   NavigateCommand=new RelayCommand(p=>Navigate(Convert.ToString(p)));
   OpenPlaylistCommand=new RelayCommand(p=>NavigatePlaylist(Convert.ToString(p)));
   liveSearch.Tick+=(s,e)=>{liveSearch.Stop();if(!disposed)_=RunSearchAsync(OnlineQuery,true);};
   SearchCommand=new RelayCommand(p=>{_=RunSearchAsync(OnlineQuery);});
   SearchTermCommand=new RelayCommand(p=>{string term=Convert.ToString(p)??"";OnlineQuery=term;NavigateCore("search");_=RunSearchAsync(term);});
   SetSourceCommand=new RelayCommand(p=>{string value=Convert.ToString(p)??"sc";if(SearchService==value)return;SearchService=value;if(!string.IsNullOrWhiteSpace(OnlineQuery))_=RunSearchAsync(OnlineQuery);});
   ToggleFavoriteCommand=new RelayCommand(p=>{_=ToggleFavoriteAsync(p as Track);});
   OpenPlaylistDialogCommand=new RelayCommand(p=>{_=OpenPlaylistDialogAsync(p as Track);});
   OpenNewPlaylistCommand=new RelayCommand(p=>OpenPlaylistDialog(null));
   AddToPlaylistCommand=new RelayCommand(p=>AddToPlaylist(p as PlaylistView));
   CreatePlaylistCommand=new RelayCommand(p=>CreatePlaylist());
   ClosePlaylistDialogCommand=new RelayCommand(p=>IsPlaylistDialogOpen=false);
   OtherSourceCommand=new RelayCommand(p=>OtherSource());
   CopySourceCommand=new RelayCommand(p=>{
    string id=YouTubeId(CurrentTrack?.PlaybackUrl);
    if(string.IsNullOrEmpty(id))id=YouTubeId(CurrentTrack?.Url);
    if(!string.IsNullOrEmpty(id))CopySource("https://www.youtube.com/watch?v="+id);
    else CopySource("https://www.youtube.com/results?search_query="+Uri.EscapeDataString(CurrentTrack.Artist+" "+CurrentTrack.Title));
   });
   PlayCommand=new RelayCommand(p=>{_=PlayTrackAsync(p as Track,true);});
   PlayFromQueueCommand=new RelayCommand(p=>{_=PlayTrackAsync(p as Track,false);});
   TogglePlayPauseCommand=new RelayCommand(p=>{_=TogglePlayPauseAsync();});
   NextCommand=new RelayCommand(p=>{_=NextAsync(false);});
   PreviousCommand=new RelayCommand(p=>{_=PreviousAsync();});
   ToggleShuffleCommand=new RelayCommand(p=>ToggleShuffle());
   CycleRepeatCommand=new RelayCommand(p=>CycleRepeat());
   ToggleNowPlayingCommand=new RelayCommand(p=>IsNowPlayingOpen=!IsNowPlayingOpen);
   OpenQueueCommand=new RelayCommand(p=>{IsQueueOpen=true;IsNowPlayingOpen=false;});
   CloseQueueCommand=new RelayCommand(p=>IsQueueOpen=false);
   OpenFilesCommand=new RelayCommand(p=>{_=PickFilesAsync();});
   PlayFavoritesCommand=new RelayCommand(p=>{var first=tracks.FirstOrDefault(t=>t.IsFavorite);if(first!=null)_=PlayTrackAsync(first,true);else Notify("В избранном пока пусто");});
   CycleSleepCommand=new RelayCommand(p=>CycleSleep());
   StudioCommand=new RelayCommand(p=>ShowStudio());
   SetSpeedCommand=new RelayCommand(p=>{double value;if(double.TryParse(Convert.ToString(p),NumberStyles.Float,CultureInfo.InvariantCulture,out value))Speed=value;});
   BackCommand=new RelayCommand(p=>{_=GoBackAsync();});
   OpenArtistCommand=new RelayCommand(p=>{_=OpenArtistAsync(p as ArtistCard,true);});
   OpenAlbumCommand=new RelayCommand(p=>{_=OpenAlbumAsync(p as AlbumCard,true);});
   PlayAlbumCommand=new RelayCommand(p=>{if(AlbumTracks.Count>0)_=PlayTrackAsync(AlbumTracks[0],true);});
   PlayArtistCommand=new RelayCommand(p=>{if(ArtistSongs.Count>0)_=PlayTrackAsync(ArtistSongs[0],true);});
   player.MediaOpened+=(s,e)=>OnMediaOpened();
   player.MediaEnded+=(s,e)=>OnMediaEnded();
   player.MediaFailed+=(s,e)=>{IsPlaying=false;IsDownloading=false;Notify("Не удалось воспроизвести этот формат. Попробуй другой трек.");};
   timer.Tick+=(s,e)=>Tick();
   saveTimer.Tick+=(s,e)=>{saveTimer.Stop();SaveState();};
   toastTimer.Tick+=(s,e)=>{toastTimer.Stop();ToastMessage="";};
   sleepTimer.Tick+=(s,e)=>SleepTick();
   LoadState();
   ApplyVolume();
   timer.Start();
   NavigateCore("home");
   StartLibraryCovers();
   UpdateHome();
   UpdatePlaylists();
   _=EnsureCoreReadyAsync();
   InitializeFeatures();
  }
  public event PropertyChangedEventHandler PropertyChanged;
  void On([CallerMemberName]string name=null){PropertyChanged?.Invoke(this,new PropertyChangedEventArgs(name));}
  bool Set<T>(ref T field,T value,[CallerMemberName]string name=null){if(EqualityComparer<T>.Default.Equals(field,value))return false;field=value;On(name);return true;}

  public string CurrentView {get=>currentView;private set{liveSearch.Stop();currentView=value;On();On(nameof(IsHomeView));On(nameof(IsSearchView));On(nameof(IsLibraryView));On(nameof(IsArtistView));On(nameof(IsAlbumView));On(nameof(IsStatsView));On(nameof(IsAccountView));On(nameof(IsImportView));}}
  public bool IsHomeView => CurrentView=="home";
  public bool IsSearchView => CurrentView=="search";
  public bool IsLibraryView => CurrentView=="library"||CurrentView=="favorites"||CurrentView=="playlist";
  public bool IsArtistView => CurrentView=="artist";
  public bool IsAlbumView => CurrentView=="album";
  public string SearchService {get=>searchService;set{searchService=value;On();On(nameof(IsScSource));On(nameof(IsYouTubeSource));On(nameof(IsSetsSource));On(nameof(IsAlbumsSource));On(nameof(IsAlbumMode));On(nameof(IsSearchEmpty));On(nameof(HasSearchResults));On(nameof(HasAlbumResults));On(nameof(HasAlbumArtists));On(nameof(HasAlbumAlbums));On(nameof(IsSearchRecentVisible));On(nameof(SearchEmptyTitle));On(nameof(SearchEmptyHint));}}
  public bool IsScSource => SearchService=="sc";
  public bool IsYouTubeSource => SearchService=="yt";
  public bool IsSetsSource => SearchService=="sets";
  public bool IsAlbumsSource => SearchService=="albums";
  public bool IsAlbumMode => SearchService=="albums";
  public string OnlineQuery {get=>onlineQuery;set{if(Set(ref onlineQuery,value??"")&&!disposed)UpdateLiveSearch();}}
  public string LibraryFilter {get=>libraryFilter;set{libraryFilter=value??"";On();if(IsLibraryView)RebuildLibrary();}}
  public string LibraryTitle {get=>libraryTitle;private set{libraryTitle=value??"";On();}}
  public string LibrarySubtitle {get=>librarySubtitle;private set{librarySubtitle=value??"";On();}}
  public string LibraryEmptyText {get=>libraryEmptyText;private set{libraryEmptyText=value??"";On();}}
  public string SearchStatus {get=>searchStatus;private set{searchStatus=value??"";On();}}
  public string SearchSummary {get=>searchSummary;private set{searchSummary=value??"";On();}}
  public string DownloadStatus {get=>downloadStatus;private set{downloadStatus=value??"";On();}}
  public string ToastMessage {get=>toastMessage;private set{if(Set(ref toastMessage,value??""))On(nameof(IsToastVisible));}}
  public bool IsToastVisible => !string.IsNullOrWhiteSpace(ToastMessage);
  public string DialogError {get=>dialogError;private set{dialogError=value??"";On();}}
  public string DialogTitle {get=>dialogTitle;private set{dialogTitle=value??"";On();}}
  public string NewPlaylistName {get=>newPlaylistName;set{newPlaylistName=value??"";On();}}
  public bool HasPlaylistTarget {get=>hasPlaylistTarget;private set{hasPlaylistTarget=value;On();}}
  public Track PlaylistTarget {get=>playlistTarget;private set{playlistTarget=value;On();On(nameof(PlaylistTargetTitle));}}
  public string PlaylistTargetTitle => PlaylistTarget==null?"":PlaylistTarget.Title;
  public bool IsNowPlayingOpen {get=>isNowPlayingOpen;set{Set(ref isNowPlayingOpen,value);}}
  public bool IsQueueOpen {get=>isQueueOpen;set{Set(ref isQueueOpen,value);}}
  public bool IsPlaylistDialogOpen {get=>isPlaylistDialogOpen;set{Set(ref isPlaylistDialogOpen,value);}}
  public bool IsSearchEmpty => !IsSearchBusy&&(IsAlbumMode?AlbumSearchArtists.Count==0&&AlbumSearchAlbums.Count==0:SearchResults.Count==0);
  public bool HasSearchResults => !IsAlbumMode&&SearchResults.Count>0;
  public bool HasAlbumResults => IsAlbumMode&&(AlbumSearchArtists.Count>0||AlbumSearchAlbums.Count>0);
  public bool HasAlbumArtists => IsAlbumMode&&AlbumSearchArtists.Count>0;
  public bool HasAlbumAlbums => IsAlbumMode&&AlbumSearchAlbums.Count>0;
  public string SearchEmptyTitle => IsAlbumMode?"Найди альбомы исполнителя":"Найди свой следующий трек";
  public string SearchEmptyHint => IsAlbumMode?"Введи имя автора в строку сверху — покажем подходящих исполнителей, их альбомы и песни.":"Введи название или исполнителя в строку сверху. Поиск останется открытым, пока играет музыка.";
  public bool IsLibraryEmpty => LibraryTracks.Count==0;
  public bool HasLibraryItems => LibraryTracks.Count>0;
  public bool IsRepeatActive => repeatMode!=0;
  public bool IsSearchBusy {get=>isSearchBusy;private set{if(Set(ref isSearchBusy,value))On(nameof(IsSearchEmpty));}}
  public bool IsDownloading {get=>isDownloading;private set{Set(ref isDownloading,value);On(nameof(IsNotDownloading));}}
  public bool IsNotDownloading => !IsDownloading;
  public double DownloadPercent {get=>downloadPercent;private set{Set(ref downloadPercent,value);}}
  public Track CurrentTrack {get=>currentTrack;private set{Set(ref currentTrack,value);On(nameof(IsLikedCurrent));On(nameof(CurrentSourceLabel));}}
  public bool IsLikedCurrent => CurrentTrack?.IsFavorite==true;
  public string CurrentSourceLabel => CurrentTrack==null?"":CurrentTrack.SourceLabel;
  public bool IsPlaying {get=>isPlaying;private set{if(Set(ref isPlaying,value))On(nameof(PlayPauseGlyph));}}
  public string PlayPauseGlyph => IsPlaying?"\ue034":"\ue037";
  public string RepeatGlyph => repeatMode==2?"\ue041":"\ue040";
  public string RepeatLabel => repeatMode==0?"Повтор выключен":repeatMode==1?"Повтор очереди":"Повтор одного трека";
  public bool IsShuffle {get=>shuffle;private set{Set(ref shuffle,value);}}
  public double PositionSeconds {get=>positionSeconds;set{positionSeconds=value;On();On(nameof(PositionLabel));}}
  public double DurationSeconds {get=>durationSeconds;private set{durationSeconds=value;On();On(nameof(DurationLabel));On(nameof(SeekMaximum));}}
  public double SeekMaximum => Math.Max(1,DurationSeconds);
  public string PositionLabel => TimeText.Clock(PositionSeconds);
  public string DurationLabel => TimeText.Clock(DurationSeconds);
  public double Volume {get=>volume;set{volume=Math.Max(0,Math.Min(100,value));On();ApplyVolume();ScheduleSave();}}
  public double Speed {get=>speed;set{speed=Math.Max(0.5,Math.Min(2,value));On();On(nameof(SpeedLabel));ScheduleSave();_=ApplySoundAsync();}}
  public string SpeedLabel => Speed.ToString("0.##",CultureInfo.InvariantCulture)+"×";
  public bool FullVersionsEnabled {get=>fullVersions;set{Set(ref fullVersions,value);ScheduleSave();}}
  public string SleepLabel => sleepRemaining>0?("Сон · "+sleepRemaining+" мин"):"Таймер сна";
  public string HomeStats => tracks.Count==0?"Добавь первый трек — он появится здесь":(tracks.Count+" "+RussianPlural(tracks.Count,"трек","трека","треков")+" · "+tracks.Count(t=>t.IsFavorite)+" в избранном");
  public bool IsRecentEmpty => RecentTracks.Count==0;
  public bool IsHomeTracksEmpty => HomeTracks.Count==0;
  public bool IsSearchRecentVisible => IsSearchEmpty&&RecentSearches.Count>0;
  public bool IsLibraryFilterEmpty => !string.IsNullOrWhiteSpace(LibraryFilter)&&LibraryTracks.Count==0;
  public string ArtistName {get=>artistName;private set{if(Set(ref artistName,value??""))On(nameof(ArtistInitial));}}
  public string ArtistInitial => string.IsNullOrWhiteSpace(ArtistName)?"A":ArtistName.Trim().Substring(0,1).ToUpperInvariant();
  public string ArtistGenre {get=>artistGenre;private set{Set(ref artistGenre,value??"");}}
  public string ArtistMeta {get=>artistMeta;private set{Set(ref artistMeta,value??"");}}
  public string ArtistLink {get=>artistLink;private set{Set(ref artistLink,value??"");}}
  public BitmapSource ArtistImage {get=>artistImage;private set{Set(ref artistImage,value);}}
  public ArtistCard AlbumArtistCard {get=>albumArtistCard;private set{Set(ref albumArtistCard,value);}}
  public string AlbumTitle {get=>albumTitle;private set{Set(ref albumTitle,value??"");}}
  public string AlbumArtist {get=>albumArtist;private set{Set(ref albumArtist,value??"");}}
  public string AlbumYear {get=>albumYear;private set{Set(ref albumYear,value??"");}}
  public string AlbumMeta {get=>albumMeta;private set{Set(ref albumMeta,value??"");}}
  public BitmapSource AlbumCover {get=>albumCover;private set{Set(ref albumCover,value);}}

  void LoadState(){
   heardKeys.Clear();waveBasis=null;generation++;
   try{
     if(File.Exists(statePath)){
      var state=json.Deserialize<AppState>(File.ReadAllText(statePath));
     if(state==null)state=new AppState();
     tracks.Clear();if(state.Tracks!=null)tracks.AddRange(state.Tracks);
     playlists.Clear();if(state.Playlists!=null)foreach(var pair in state.Playlists)playlists[pair.Key]=pair.Value??new List<string>();
     if(state.HeardKeys!=null)heardKeys.UnionWith(state.HeardKeys);
     history.Clear();if(state.History!=null)history.AddRange(state.History);
     recentSearchList.Clear();if(state.RecentSearches!=null)recentSearchList.AddRange(state.RecentSearches);
     volume=state.Volume>0?state.Volume:85;speed=state.Speed>=0.5&&state.Speed<=2?state.Speed:1;pitchWithSpeed=state.PitchWithSpeed;pauseOnMic=state.PauseOnMic;fullVersions=state.FullVersions;
     stats=state.Stats??new ListeningStats();
    }else if(File.Exists(Path.Combine(AppPaths.Root,"LegacyState.json"))){
     LoadLegacy();
    }
   }catch(Exception ex){
     try{File.Copy(statePath,statePath+".broken",true);}catch{}
    Notify("Не удалось прочитать сохранённую медиатеку: "+ex.Message);
     tracks.Clear();playlists.Clear();history.Clear();stats=new ListeningStats();
   }
   if(!playlists.ContainsKey(FavoritesName))playlists[FavoritesName]=new List<string>();
   foreach(var track in tracks){
    if(track.Id==null)track.Id=Guid.NewGuid().ToString();
    if(string.IsNullOrWhiteSpace(track.Source))track.Source=SourceFromUrl(track.Url,false);
    if(track.Source=="youtube")track.IsSet=YtDlpService.LooksLikePlaylist(track.Url);
    if(track.Source=="soundcloud")track.IsSet=YtDlpService.LooksLikePlaylist(track.Url);
    if(track.Source=="youtube"&&string.IsNullOrWhiteSpace(track.CoverUrl)){string ytId=YouTubeId(track.Url);if(ytId!="")track.CoverUrl="https://i.ytimg.com/vi/"+ytId+"/hqdefault.jpg";}
    if(!string.IsNullOrWhiteSpace(track.CoverUrl))track.CoverUrl=CoverLoader.UpgradeUrl(track.CoverUrl);
    track.IsFavorite=playlists[FavoritesName].Contains(track.Id);
    track.IsCurrent=false;
   }
   RestoreWaveHistory();
   foreach(var name in playlists.Keys.ToList()){
    playlists[name]=playlists[name].Where(id=>tracks.Any(t=>t.Id==id)).Distinct().ToList();
   }
   if(!fullVersions)FullVersionsEnabled=false;
   SaveState();
  }
  void LoadLegacy(){
   string file=Path.Combine(AppPaths.Root,"LegacyState.json");
   var state=json.Deserialize<LegacyState>(File.ReadAllText(file));
   tracks.Clear();playlists.Clear();history.Clear();stats=new ListeningStats();
   if(state==null)return;
   if(state.links!=null)foreach(var link in state.links){
    var track=new Track{Id=string.IsNullOrWhiteSpace(link.id)?Guid.NewGuid().ToString():link.id,Title=link.title??"",Artist=link.artist??"",Album=link.album??"",Url=link.url??"",CoverUrl=link.image??"",CatalogTitle=link.catalogTitle};
    track.Source=SourceFromUrl(track.Url,false);track.IsSet=YtDlpService.LooksLikePlaylist(track.Url);
    if(track.Source=="youtube"&&string.IsNullOrWhiteSpace(track.CoverUrl)){string ytId=YouTubeId(track.Url);if(ytId!="")track.CoverUrl="https://i.ytimg.com/vi/"+ytId+"/hqdefault.jpg";}
    tracks.Add(track);
   }
   if(state.media!=null){
    foreach(var pair in state.media){
     var media=pair.Value;if(media==null)continue;
     string source=null;string id=pair.Key;
     if(Directory.Exists(AppPaths.LegacyMedia)){
      source=Directory.GetFiles(AppPaths.LegacyMedia,id+".*").FirstOrDefault();
     }
     if(source==null)continue;
     string cover=null;if(!string.IsNullOrWhiteSpace(media.cover))cover=Directory.GetFiles(AppPaths.LegacyMedia,media.cover+".*").FirstOrDefault();
     string title=media.title;if(string.IsNullOrWhiteSpace(title))title=Path.GetFileNameWithoutExtension(media.name??source);
     var track=new Track{Id=id,Title=title,Artist=media.artist??"",Album=media.album??"",Source="local",FilePath=source,CoverPath=cover??"",IsVideo=media.video,Format=Path.GetExtension(source).TrimStart('.').ToUpperInvariant(),Duration=0};
     tracks.Add(track);
    }
   }
   if(state.lists!=null)foreach(var pair in state.lists)playlists[pair.Key]=pair.Value??new List<string>();
   if(state.history!=null)history.AddRange(state.history);
   double v;volume=double.TryParse(state.volume,NumberStyles.Float,CultureInfo.InvariantCulture,out v)&&v>0?v*100:85;
   if(!playlists.ContainsKey(FavoritesName))playlists[FavoritesName]=new List<string>();
  }
  static string SourceFromUrl(string url,bool isSet){
   if(string.IsNullOrWhiteSpace(url))return "local";
   Uri uri;if(!Uri.TryCreate(url,UriKind.Absolute,out uri))return "local";
   string host=uri.Host.ToLowerInvariant();
   if(host=="youtube.com"||host.EndsWith(".youtube.com")||host=="youtu.be")return "youtube";
   if(host=="soundcloud.com"||host.EndsWith(".soundcloud.com"))return "soundcloud";
   return "online";
  }
  void SaveState(){
   try{
    var state=new AppState{Tracks=tracks,Playlists=playlists,History=history,HeardKeys=heardKeys.ToList(),RecentSearches=recentSearchList,Volume=Volume,Speed=Speed,PitchWithSpeed=pitchWithSpeed,PauseOnMic=pauseOnMic,FullVersions=FullVersionsEnabled,Stats=stats};
    string temp=statePath+".tmp";File.WriteAllText(temp,json.Serialize(state),new System.Text.UTF8Encoding(false));
    if(File.Exists(statePath))File.Replace(temp,statePath,null);else File.Move(temp,statePath);
   }catch{}
  }
  void ScheduleSave(){saveTimer.Stop();saveTimer.Start();}
  void ApplyVolume(){try{player.Volume=Math.Max(0,Math.Min(1,Volume/100));}catch{}}

  void StartLibraryCovers(){
   foreach(var track in tracks)_=LoadCoverAsync(track);
   var missing=tracks.Where(t=>t.Source=="soundcloud"&&string.IsNullOrWhiteSpace(t.CoverUrl)).Take(12).ToList();
   if(missing.Count>0)_=HydrateSearchArtworkAsync(missing,CancellationToken.None);
  }
  async Task LoadCoverAsync(Track track){
   if(track==null||track.Cover!=null)return;
   try{
    if(!string.IsNullOrWhiteSpace(track.CoverPath)&&File.Exists(track.CoverPath)){
     track.Cover=CoverLoader.DecodeFile(track.CoverPath,900);return;
    }
    if(!string.IsNullOrWhiteSpace(track.CoverUrl)){
     string url=CoverLoader.UpgradeUrl(track.CoverUrl);
     var bytes=await CoverLoader.GetBytesAsync(url,CancellationToken.None);
     if(bytes!=null){track.Cover=CoverLoader.Decode(bytes,900);if(!string.Equals(url,track.CoverUrl,StringComparison.OrdinalIgnoreCase)){track.CoverUrl=url;ScheduleSave();}}
    }
   }catch{}
  }
  async Task EnsureCoreReadyAsync(){
   try{
    if(!File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"lib","yt-dlp.exe"))&&!File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"lib","yt-dlp-bootstrap.exe")))Notify("Не найден yt-dlp — онлайн-треки могут не воспроизводиться.");
   }catch{}
   await Task.CompletedTask;
  }
  public void Notify(string text){ToastMessage=text;toastTimer.Stop();toastTimer.Start();}
  static string RussianPlural(int n,string one,string few,string many){int mod100=n%100,mod10=n%10;if(mod100>=11&&mod100<=14)return many;if(mod10==1)return one;if(mod10>=2&&mod10<=4)return few;return many;}

  public void Navigate(string view){
   if(string.IsNullOrWhiteSpace(view))return;
   NavigateCore(view);
  }
  void NavigateCore(string view){
   if(view=="search"||view=="home"||view=="library"||view=="favorites"||view=="playlist"||view=="stats"||view=="account"||view=="import"){
    viewBackStack.Clear();
    activePlaylist=null;
    if(view=="library"||view=="favorites"||view=="playlist"){LibraryFilter="";}
    CurrentView=view;
    if(view=="home")UpdateHome();
    if(view=="library"||view=="favorites"||view=="playlist")RebuildLibrary();
    if(view=="stats")RefreshStatsPage();
    if(view=="account")RefreshAccountsView();
    IsNowPlayingOpen=false;IsQueueOpen=false;IsPlaylistDialogOpen=false;
   }
  }
  public void NavigatePlaylist(string name){
   if(string.IsNullOrWhiteSpace(name)||!playlists.ContainsKey(name)||name==FavoritesName)return;
   viewBackStack.Clear();
   activePlaylist=name;LibraryFilter="";CurrentView="playlist";RebuildLibrary();IsNowPlayingOpen=false;IsQueueOpen=false;IsPlaylistDialogOpen=false;
  }
  static ArtistCard ToArtistCard(ArtistInfo artist){
   return new ArtistCard{Id=artist.Id,Name=artist.Name,Genre=artist.Genre,Link=artist.Link,ImageUrl=artist.ImageUrl,AlbumCount=artist.AlbumCount};
  }
  static AlbumCard ToAlbumCard(AlbumInfo album){
   return new AlbumCard{Id=album.Id,Title=album.Title,Artist=album.Artist,ArtistId=album.ArtistId,Genre=album.Genre,ReleaseDate=album.ReleaseDate,ArtworkUrl=album.ArtworkUrl,TrackCount=album.TrackCount};
  }
  async Task LoadAlbumCardImageAsync(AlbumCard album){
   if(album==null||album.Image!=null||string.IsNullOrWhiteSpace(album.ArtworkUrl))return;
   try{
    string url=CoverLoader.UpgradeUrl(album.ArtworkUrl);var bytes=await CoverLoader.GetBytesAsync(url,CancellationToken.None);
    if(bytes!=null)album.Image=CoverLoader.Decode(bytes,900);
   }catch{}
  }
  async Task LoadArtistCardImageAsync(ArtistCard artist){
   if(artist==null||artist.Image!=null||string.IsNullOrWhiteSpace(artist.ImageUrl))return;
   try{
    string url=CoverLoader.UpgradeUrl(artist.ImageUrl);var bytes=await CoverLoader.GetBytesAsync(url,CancellationToken.None);
    if(bytes!=null)artist.Image=CoverLoader.Decode(bytes,700);
   }catch{}
  }
  Track CatalogTrack(SongInfo song,string artist,string album,string artworkUrl){
   var existing=tracks.FirstOrDefault(t=>t.Source!="catalog"&&string.Equals(t.Title,song.Title,StringComparison.OrdinalIgnoreCase)&&string.Equals(t.Album,album,StringComparison.OrdinalIgnoreCase)&&string.Equals(t.Artist,artist,StringComparison.OrdinalIgnoreCase));
   if(existing!=null)return existing;
   return new Track{Id="catalog:"+song.Id,Title=song.Title,Artist=artist,Album=album,Source="catalog",CoverUrl=artworkUrl,Duration=song.Duration,Format="Каталог"};
  }
  async Task OpenArtistAsync(ArtistCard artist,bool push){
   if(artist==null||string.IsNullOrWhiteSpace(artist.Id))return;
   if(push)viewBackStack.Push(new ViewState{View=CurrentView,Playlist=activePlaylist,Artist=currentArtist,Album=currentAlbum});
   IsNowPlayingOpen=false;IsQueueOpen=false;IsPlaylistDialogOpen=false;
   currentArtist=artist;ArtistName=artist.Name;ArtistGenre=artist.Genre;ArtistLink=artist.Link;ArtistImage=artist.Image;ArtistMeta=artist.Meta;
   ArtistAlbums.Clear();ArtistSongs.Clear();CurrentView="artist";
   try{
    var albumsTask=Catalog.GetArtistAlbums(artist.Id);var songsTask=Catalog.GetArtistSongs(artist.Id,25);await Task.WhenAll(albumsTask,songsTask);
    if(currentArtist!=artist)return;
    var albumCards=new List<AlbumCard>();
    foreach(var album in albumsTask.Result.Take(30)){var card=ToAlbumCard(album);albumCards.Add(card);ArtistAlbums.Add(card);_=LoadAlbumCardImageAsync(card);}
    foreach(var song in songsTask.Result)ArtistSongs.Add(CatalogTrack(song,artist.Name,song.Album,song.ArtworkUrl));
    artist.AlbumCount=albumCards.Count;ArtistGenre=string.IsNullOrWhiteSpace(artist.Genre)?ArtistGenre:artist.Genre;
    ArtistMeta=(albumCards.Count+" "+Russian.Plural(albumCards.Count,"альбом","альбома","альбомов")+" · "+ArtistSongs.Count+" "+Russian.Plural(ArtistSongs.Count,"трек","трека","треков"));
    if(albumCards.Count>0){
     if(ArtistImage==null){
      await LoadAlbumCardImageAsync(albumCards[0]);if(albumCards[0].Image!=null)ArtistImage=albumCards[0].Image;
     }
     if(string.IsNullOrWhiteSpace(artist.ImageUrl)){artist.ImageUrl=albumCards[0].ArtworkUrl;_=LoadArtistCardImageAsync(artist);}
    }
   }catch(Exception ex){if(currentArtist==artist)Notify("Не удалось загрузить страницу исполнителя: "+ex.Message);}
  }
  async Task OpenAlbumAsync(AlbumCard album,bool push){
   if(album==null||string.IsNullOrWhiteSpace(album.Id))return;
   if(push)viewBackStack.Push(new ViewState{View=CurrentView,Playlist=activePlaylist,Artist=currentArtist,Album=currentAlbum});
   IsNowPlayingOpen=false;IsQueueOpen=false;IsPlaylistDialogOpen=false;
   currentAlbum=album;AlbumTitle=album.Title;AlbumArtist=album.Artist;AlbumYear=album.Year;AlbumMeta=album.Meta;AlbumArtistCard=new ArtistCard{Id=album.ArtistId,Name=album.Artist,Genre=album.Genre};AlbumTracks.Clear();CurrentView="album";
   AlbumCover=album.Image;
   try{
    if(AlbumCover==null){await LoadAlbumCardImageAsync(album);if(currentAlbum==album)AlbumCover=album.Image;}
    var songs=await Catalog.GetAlbumSongs(album.Id);if(currentAlbum!=album)return;
    foreach(var song in songs)AlbumTracks.Add(CatalogTrack(song,album.Artist,album.Title,album.ArtworkUrl));
    if(AlbumTracks.Count==0)Notify("В этом альбоме не нашлось треков.");
   }catch(Exception ex){if(currentAlbum==album)Notify("Не удалось загрузить альбом: "+ex.Message);}
  }
  async Task GoBackAsync(){
   if(viewBackStack.Count==0){NavigateCore("home");return;}
   var state=viewBackStack.Pop();IsNowPlayingOpen=false;IsQueueOpen=false;IsPlaylistDialogOpen=false;
   if(state.View=="artist"&&state.Artist!=null){await OpenArtistAsync(state.Artist,false);return;}
   if(state.View=="album"&&state.Album!=null){await OpenAlbumAsync(state.Album,false);return;}
   activePlaylist=state.Playlist;
   if(state.View=="library"||state.View=="favorites"||state.View=="playlist"){CurrentView=state.View;RebuildLibrary();}
   else{CurrentView=state.View;if(state.View=="home")UpdateHome();}
  }
  void UpdateHome(){
   HomeTracks.Clear();foreach(var track in tracks.Take(8))HomeTracks.Add(track);
   RecentTracks.Clear();foreach(var id in history.Distinct().Take(8)){var track=tracks.FirstOrDefault(t=>t.Id==id);if(track!=null)RecentTracks.Add(track);}
   On(nameof(HomeStats));On(nameof(IsRecentEmpty));On(nameof(IsHomeTracksEmpty));
  }
  void UpdatePlaylists(){
   UserPlaylists.Clear();
   foreach(var pair in playlists){if(pair.Key==FavoritesName)continue;UserPlaylists.Add(new PlaylistView{Name=pair.Key,Count=pair.Value?.Count??0});}
  }
  void RebuildLibrary(){
   IEnumerable<Track> source=tracks;
   string title="Медиатека";
   if(CurrentView=="favorites"){title=FavoritesName;var ids=new HashSet<string>(playlists[FavoritesName]);source=tracks.Where(t=>ids.Contains(t.Id));}
   else if(CurrentView=="playlist"&&activePlaylist!=null&&playlists.ContainsKey(activePlaylist)){
    title=activePlaylist;var ids=new List<string>(playlists[activePlaylist]);source=ids.Select(id=>tracks.FirstOrDefault(t=>t.Id==id)).Where(t=>t!=null);
   }
   if(!string.IsNullOrWhiteSpace(LibraryFilter)){
    string query=LibraryFilter.Trim().ToLowerInvariant().Replace('ё','е');
    source=source.Where(t=>t.SearchText.Contains(query));
   }
   var list=source.ToList();LibraryTracks.Clear();foreach(var track in list)LibraryTracks.Add(track);
   LibraryTitle=title;LibrarySubtitle=list.Count+" "+RussianPlural(list.Count,"трек","трека","треков");
   if(list.Count==0)LibraryEmptyText=string.IsNullOrWhiteSpace(LibraryFilter)?(CurrentView=="favorites"?"Нажми на сердечко у любого трека — он появится здесь.":CurrentView=="playlist"?"В этом плейлисте пока нет треков.":"Добавь музыку из поиска или файлы с компьютера."):"По фильтру ничего не найдено.";
   On(nameof(IsLibraryFilterEmpty));
   On(nameof(IsLibraryEmpty));On(nameof(HasLibraryItems));
  }

  readonly DispatcherTimer liveSearch=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(350)};
  void UpdateLiveSearch(){
   liveSearch.Stop();
   searchCts?.Cancel();
   IsSearchBusy=false;
   if(string.IsNullOrWhiteSpace(onlineQuery)){
    SearchResults.Clear();AlbumSearchArtists.Clear();AlbumSearchAlbums.Clear();
    SearchStatus="";SearchSummary="";NotifySearchCollections();return;
   }
   liveSearch.Start();
  }
  async Task RunSearchAsync(string raw,bool automatic=false){
   liveSearch.Stop();
   string query=(raw??"").Trim();
   if(query.Length==0){NavigateCore("search");return;}
   if(CurrentView!="search")NavigateCore("search");
   searchCts?.Cancel();searchCts?.Dispose();searchCts=new CancellationTokenSource();var ct=searchCts.Token;int id=++searchId;
   IsSearchBusy=true;SearchStatus="Ищем в "+ServiceLabel(SearchService)+"…";SearchSummary="";SearchResults.Clear();AlbumSearchArtists.Clear();AlbumSearchAlbums.Clear();NotifySearchCollections();
   if(!automatic)AddRecentSearch(query);
   try{
    string service=SearchService;
    if(service=="albums"){await SearchAlbumsInternalAsync(query,ct);if(automatic&&!ct.IsCancellationRequested&&AlbumSearchAlbums.Count>0)AddRecentSearch(query);return;}
    object result=await Task.Run(()=>Catalog.Search(id,service,query,null,ct),ct);
    ct.ThrowIfCancellationRequested();
    string serialized=json.Serialize(result);
    var root=json.DeserializeObject(serialized) as Dictionary<string,object>;
    var rawHits=root!=null&&root.ContainsKey("hits")?root["hits"] as object[]:null;
    var mapped=new List<Track>();
    if(rawHits!=null)foreach(var item in rawHits){
     var hit=item as Dictionary<string,object>;if(hit==null)continue;
     string url=HitValue(hit,"url"),title=HitValue(hit,"title"),artist=HitValue(hit,"artist");
     if(string.IsNullOrWhiteSpace(url))continue;
     var existing=tracks.FirstOrDefault(t=>string.Equals(t.Url,url,StringComparison.OrdinalIgnoreCase));
     Track track;
     if(existing!=null)track=existing;
     else{
      track=new Track{Id=Guid.NewGuid().ToString(),Title=title,Artist=artist,Url=url,Source=service=="yt"?"youtube":"soundcloud"};
      track.IsSet=service=="sets"||YtDlpService.LooksLikePlaylist(url);
      if(track.Source=="youtube"){string ytId=YouTubeId(url);if(ytId!=""){track.CoverUrl="https://i.ytimg.com/vi/"+ytId+"/hqdefault.jpg";_=LoadCoverAsync(track);}}
     }
     mapped.Add(track);
    }
    if(ct.IsCancellationRequested)return;
    if(automatic&&mapped.Count>0)AddRecentSearch(query);
    foreach(var track in mapped)SearchResults.Add(track);
    _=HydrateSearchArtworkAsync(mapped,ct);
    NotifySearchCollections();
    if(mapped.Count==0){SearchStatus="Ничего не найдено";SearchSummary="Попробуй короче запрос или другой источник.";}
    else{SearchStatus=ServiceLabel(service)+" · "+mapped.Count;SearchSummary="Треки можно слушать и добавлять в избранное, не закрывая поиск.";}
   }catch(OperationCanceledException){}
   catch(Exception ex){if(!ct.IsCancellationRequested){SearchStatus="Поиск не удался";SearchSummary="Проверь соединение и попробуй ещё раз. "+ex.Message;}}
   finally{if(!ct.IsCancellationRequested){IsSearchBusy=false;On(nameof(IsSearchRecentVisible));On(nameof(IsSearchEmpty));}}
  }
  void NotifySearchCollections(){On(nameof(IsSearchEmpty));On(nameof(HasSearchResults));On(nameof(HasAlbumResults));On(nameof(HasAlbumArtists));On(nameof(HasAlbumAlbums));On(nameof(IsSearchRecentVisible));}
  async Task SearchAlbumsInternalAsync(string query,CancellationToken ct){
   var artists=await Catalog.SearchArtists(query);ct.ThrowIfCancellationRequested();
   var albums=new List<AlbumInfo>();ArtistCard top=null;
   if(artists.Count>0){
    foreach(var info in artists.Take(8))AlbumSearchArtists.Add(ToArtistCard(info));
    top=AlbumSearchArtists[0];albums=await Catalog.GetArtistAlbums(top.Id);ct.ThrowIfCancellationRequested();
   }
   if(albums.Count==0){
    albums=await Catalog.SearchAlbums(query);ct.ThrowIfCancellationRequested();
    if(AlbumSearchArtists.Count==0){
     foreach(var artist in albums.Where(a=>!string.IsNullOrWhiteSpace(a.ArtistId)).GroupBy(a=>a.ArtistId).Select(g=>g.First()).Take(8)){
      AlbumSearchArtists.Add(new ArtistCard{Id=artist.ArtistId,Name=artist.Artist,Genre=artist.Genre});
     }
    }
   }
   if(ct.IsCancellationRequested)return;
   foreach(var album in albums.Take(40)){var card=ToAlbumCard(album);AlbumSearchAlbums.Add(card);_=LoadAlbumCardImageAsync(card);}
   if(top!=null){
    top.AlbumCount=albums.Count;
    if(albums.Count>0){top.ImageUrl=albums[0].ArtworkUrl;_=LoadArtistCardImageAsync(top);}
   }
   NotifySearchCollections();
   if(AlbumSearchArtists.Count==0&&AlbumSearchAlbums.Count==0){SearchStatus="Ничего не найдено";SearchSummary="Попробуй имя исполнителя короче или проверь написание.";}
   else if(top!=null){SearchStatus=top.Name+" · "+AlbumSearchAlbums.Count+" "+Russian.Plural(AlbumSearchAlbums.Count,"альбом","альбома","альбомов");SearchSummary="Нажми на исполнителя, чтобы открыть его страницу, или выбери альбом для трек-листа.";}
   else{SearchStatus="Альбомы по запросу «"+query+"»";SearchSummary="Найдено альбомов: "+AlbumSearchAlbums.Count+". Можно открыть исполнителя или сразу альбом.";}
  }
  static string HitValue(Dictionary<string,object> hit,string key){object value;return hit.TryGetValue(key,out value)&&value!=null?Convert.ToString(value):"";}
  async Task HydrateSearchArtworkAsync(List<Track> results,CancellationToken ct){
   var targets=results.Where(t=>t.Source=="soundcloud").Take(12).ToList();
   if(targets.Count==0)return;
   using(var gate=new SemaphoreSlim(4)){
    var jobs=targets.Select(async track=>{
     await gate.WaitAsync(ct);
     try{
      var info=await CoverLoader.GetSoundCloudInfoAsync(track.Url,ct);
      if(info==null)return;
      if(!tracks.Contains(track)&&!string.IsNullOrWhiteSpace(info.Author))track.Artist=info.Author;
      if(!string.IsNullOrWhiteSpace(info.Thumbnail)&&string.IsNullOrWhiteSpace(track.CoverPath)){
       track.CoverUrl=info.Thumbnail;await LoadCoverAsync(track);
      }
     }catch(OperationCanceledException){}catch{}
     finally{gate.Release();}
    }).ToList();
    await Task.WhenAll(jobs);
   }
  }
  static string ServiceLabel(string service){return service=="yt"?"YouTube":service=="sets"?"Плейлисты SoundCloud":service=="albums"?"каталоге Apple Music":"SoundCloud";}
  static string YouTubeId(string url){var match=Regex.Match(url??"",@"(?:v=|youtu\.be/|shorts/)([\w-]{11})");return match.Success?match.Groups[1].Value:"";}
  void AddRecentSearch(string query){
   recentSearchList.Remove(query);recentSearchList.Insert(0,query);while(recentSearchList.Count>8)recentSearchList.RemoveAt(recentSearchList.Count-1);
   RecentSearches.Clear();foreach(var item in recentSearchList)RecentSearches.Add(item);ScheduleSave();
  }

  Track EnsureInLibrary(Track track){
   if(track==null)return null;
   Track existing=tracks.FirstOrDefault(t=>t.Id==track.Id);
   if(existing==null&&!string.IsNullOrWhiteSpace(track.Url))existing=tracks.FirstOrDefault(t=>string.Equals(t.Url,track.Url,StringComparison.OrdinalIgnoreCase));
   if(existing!=null){existing.IsFavorite=playlists[FavoritesName].Contains(existing.Id);return existing;}
   track.IsEphemeral=false;if(string.IsNullOrWhiteSpace(track.Id))track.Id=Guid.NewGuid().ToString();
   track.IsFavorite=playlists[FavoritesName].Contains(track.Id);
   tracks.Add(track);ScheduleSave();UpdateHome();
   if(IsLibraryView)RebuildLibrary();
   return track;
  }
  void ToggleFavorite(Track requested){
   if(requested==null)return;
   var track=EnsureInLibrary(requested);
   if(track==null)return;
   bool was=playlists[FavoritesName].Contains(track.Id);
   if(was)playlists[FavoritesName].Remove(track.Id);else playlists[FavoritesName].Add(track.Id);
   track.IsFavorite=!was;
   if(ReferenceEquals(track,CurrentTrack))On(nameof(IsLikedCurrent));
   if(IsLibraryView)RebuildLibrary();
   UpdateHome();UpdatePlaylists();ScheduleSave();
   Notify(!was?"♥ Добавлено в избранное":"Убрано из избранного");
  }
  async Task ToggleFavoriteAsync(Track requested){
   if(requested==null)return;
   if(requested.Source=="catalog"&&!await ResolveCatalogTrackAsync(requested,CancellationToken.None))return;
   ToggleFavorite(requested);
  }
  void OpenPlaylistDialog(Track requested){
   PlaylistTarget=requested==null?null:EnsureInLibrary(requested);
   HasPlaylistTarget=PlaylistTarget!=null;DialogTitle=HasPlaylistTarget?"Добавить в плейлист":"Новый плейлист";NewPlaylistName="";DialogError="";UpdatePlaylists();IsPlaylistDialogOpen=true;
  }
  async Task OpenPlaylistDialogAsync(Track requested){
   if(requested!=null&&requested.Source=="catalog"&&!await ResolveCatalogTrackAsync(requested,CancellationToken.None))return;
   OpenPlaylistDialog(requested);
  }
  async Task<bool> ResolveCatalogTrackAsync(Track track,CancellationToken ct){
   if(track==null)return false;
   if(track.Source!="catalog"||!string.IsNullOrWhiteSpace(track.Url))return true;
   try{
    string query=((track.Artist??"")+" "+(track.Title??"")).Trim();
    var results=await yt.SearchYouTube(query,3,ct);
    var entry=results.Entries.FirstOrDefault(e=>!string.IsNullOrWhiteSpace(e.Url)&&e.Duration>0);
    if(entry==null){Notify("Не удалось найти трек на YouTube: "+track.Title);return false;}
    track.Url=entry.Url;track.Source="youtube";track.IsSet=false;track.IsEphemeral=false;
    if(entry.Duration>0)track.Duration=entry.Duration;
    ScheduleSave();return true;
   }catch(OperationCanceledException){return false;}
   catch(Exception ex){Notify("Не удалось найти трек: "+ex.Message);return false;}
  }
  void AddToPlaylist(PlaylistView playlist){
   if(playlist==null||PlaylistTarget==null)return;
   if(!playlists.ContainsKey(playlist.Name))playlists[playlist.Name]=new List<string>();
   var list=playlists[playlist.Name];if(!list.Contains(PlaylistTarget.Id))list.Add(PlaylistTarget.Id);
   UpdatePlaylists();if(IsLibraryView)RebuildLibrary();ScheduleSave();Notify("Добавлено в «"+playlist.Name+"»");IsPlaylistDialogOpen=false;
  }
  void CreatePlaylist(){
   string name=(NewPlaylistName??"").Trim();
   if(name.Length==0){DialogError="Введи название плейлиста";return;}
   if(name==FavoritesName||playlists.ContainsKey(name)){DialogError="Такой плейлист уже существует";return;}
   playlists[name]=new List<string>();
   if(PlaylistTarget!=null)playlists[name].Add(PlaylistTarget.Id);
   UpdatePlaylists();ScheduleSave();IsPlaylistDialogOpen=false;Notify("Плейлист «"+name+"» создан");NavigatePlaylist(name);
  }

  bool sourceBlocked;
  public bool SourceBlocked {get=>sourceBlocked;private set=>Set(ref sourceBlocked,value);}
  public RelayCommand OtherSourceCommand {get;private set;}
  public RelayCommand CopySourceCommand {get;private set;}
  void OtherSource(){
   if(CurrentTrack==null)return;
   IsNowPlayingOpen=false;SearchService="sc";
   OnlineQuery=(CurrentTrack.Artist+" "+CurrentTrack.Title).Trim();
   _=RunSearchAsync(OnlineQuery);
  }
  void CopySource(string url){
   try{Clipboard.SetText(url);Notify("Ссылка скопирована");}catch{Notify("Буфер обмена недоступен");}
  }
  Track LocalVersion(Track track){
   string key=WaveKeys(track).FirstOrDefault(k=>k.StartsWith("song:"));
   if(key==null)return null;
   return tracks.FirstOrDefault(t=>t.Source=="local"&&WaveKeys(t).Contains(key)&&
    (t.Duration<=0||track.Duration<=0||Math.Abs(t.Duration-track.Duration)<5)&&File.Exists(t.FilePath));
  }
  async Task TogglePlayPauseAsync(){
   if(SourceBlocked){IsNowPlayingOpen=true;return;}
   if(CurrentTrack==null){if(tracks.Count>0)await PlayTrackAsync(tracks[0],true);else NavigateCore("search");return;}
   if(IsDownloading)return;
   if(IsPlaying){player.Pause();IsPlaying=false;}
   else{try{player.Play();IsPlaying=true;}catch{Notify("Не удалось продолжить воспроизведение.");}}
   await Task.CompletedTask;
  }
  void BuildQueue(Track track){
   List<Track> context;
   if(CurrentView=="album"&&AlbumTracks.Count>0)context=AlbumTracks.ToList();
   else if(CurrentView=="artist"&&ArtistSongs.Count>0)context=ArtistSongs.ToList();
   else if(IsLibraryView&&LibraryTracks.Count>0)context=LibraryTracks.ToList();
   else context=tracks.ToList();
   context=context.Where(t=>t.Source!="telegram").ToList();
   if(!context.Contains(track))context.Insert(0,track);
   if(shuffle&&context.Count>1){
    var rest=context.Where(t=>!ReferenceEquals(t,track)).OrderBy(t=>random.Next()).ToList();context=new List<Track>{track};context.AddRange(rest);
   }
   queue.Clear();queue.AddRange(context);queueIndex=queue.IndexOf(track);SyncQueue();
  }
  void SyncQueue(){QueueItems.Clear();foreach(var track in queue)QueueItems.Add(track);}
  async Task PlayTrackAsync(Track requested,bool resetQueue){
   if(requested==null)return;
   if(requested.Source=="telegram"){
    if(Regex.IsMatch(requested.Url??"", @"^https://t\.me/c/\d+/\d+$"))CopySource(requested.Url);
    return;
   }
   if(resetQueue&&(requested.Source=="catalog"||requested.Source=="youtube"))requested=LocalVersion(requested)??requested;
   if(resetQueue&&CurrentTrack!=null&&!ReferenceEquals(requested,CurrentTrack)&&IsPlaying)MarkSkip();
   playCts?.Cancel();playCts?.Dispose();playCts=new CancellationTokenSource();var ct=playCts.Token;int gen=++generation;historyRecorded=false;
   if(requested.Source=="catalog"){
    IsDownloading=true;DownloadStatus="Ищем трек…";DownloadPercent=0;
    bool resolved=await ResolveCatalogTrackAsync(requested,ct);
    if(gen!=generation)return;
    IsDownloading=false;DownloadStatus="";
    if(!resolved){SetCurrentTrack(requested);IsPlaying=false;try{player.Stop();player.Source=null;}catch{}SourceBlocked=true;IsNowPlayingOpen=true;return;}
   }
   Track track=requested.IsEphemeral?requested:EnsureInLibrary(requested);
   if(track==null)return;
   if(resetQueue){if(waveMode){waveMode=false;On(nameof(IsWaveActive));}BuildQueue(track);}
   else{
    queueIndex=queue.IndexOf(track);
    if(queueIndex<0){queue.Clear();queue.Add(track);queueIndex=0;SyncQueue();}
   }
   await PlayResolvedAsync(track,gen,ct);
  }
  async Task PlayResolvedAsync(Track track,int gen,CancellationToken ct){
   SetCurrentTrack(track);IsPlaying=false;try{player.Stop();}catch{}PositionSeconds=0;DurationSeconds=track.Duration;
   if(track.Source=="local"||!string.IsNullOrWhiteSpace(track.FilePath)&&!track.IsOnline){
    if(!File.Exists(track.FilePath)){IsDownloading=false;Notify("Файл не найден: "+track.FilePath);return;}
    StartPlayback(track.FilePath,track);return;
   }
   if(track.IsSet||YtDlpService.LooksLikePlaylist(track.Url)){await PlaySetAsync(track,gen,ct);return;}
   if(waveMode&&waveSeedId==""&&!track.IsEphemeral){
    var path=LocalWavePath(track);
    if(path!=null){StartPlayback(path,track);return;}
   }
   await PlayOnlineAsync(track,gen,ct);
  }
  void SetCurrentTrack(Track track){
   StopAudioTools();SourceBlocked=false;
   if(CurrentTrack!=null)CurrentTrack.IsCurrent=false;
   CurrentTrack=track;if(track!=null)track.IsCurrent=true;
   PositionSeconds=0;DurationSeconds=track?.Duration??0;
   StartLyricsForTrack(track);
  }
  void StartPlayback(string path,Track track){
   try{
    IsDownloading=false;DownloadStatus="";
    originalAudio=path;playingRate=1;activeKaraoke=false;activePitch=pitchWithSpeed;activeBacking=null;
    player.Stop();player.Source=new Uri(Path.GetFullPath(path),UriKind.Absolute);RetireFile(processedAudio);processedAudio=null;player.Volume=Math.Max(0,Math.Min(1,Volume/100));player.SpeedRatio=1;player.Play();IsPlaying=true;PositionSeconds=0;if(Speed!=1)_=ApplySoundAsync();
   }catch(Exception ex){IsPlaying=false;Notify("Не удалось запустить воспроизведение: "+ex.Message);}
  }
  async Task PlayOnlineAsync(Track track,int gen,CancellationToken ct){
   IsDownloading=true;DownloadStatus="Готовим трек…";DownloadPercent=0;
   try{
    string preferred=string.IsNullOrWhiteSpace(track.PlaybackUrl)?track.Url:track.PlaybackUrl;
    string basePath=Path.Combine(AppPaths.Cache,CoverLoader.Hash(preferred));string filePath=basePath+".m4a";MediaInfo info=null;
    bool exists=File.Exists(filePath)&&new FileInfo(filePath).Length>2048;
    if(!exists){
     info=await yt.DownloadAudio(preferred,basePath,p=>{if(gen==generation){DownloadPercent=p;DownloadStatus="Загружаем трек · "+p.ToString("0",CultureInfo.InvariantCulture)+"%";}},ct);
     if(info!=null&&!string.IsNullOrWhiteSpace(info.LocalPath))filePath=info.LocalPath;
    }else if(string.IsNullOrWhiteSpace(track.PlaybackUrl)&&track.Source=="soundcloud"&&track.Duration>0&&track.Duration<=31.2){
     info=await yt.GetInfo(preferred,ct);
    }
    if(gen!=generation||ct.IsCancellationRequested)return;
    if(info!=null)ApplyInfo(track,info);
    if(FullVersionsEnabled&&string.IsNullOrWhiteSpace(track.PlaybackUrl)&&track.Source=="soundcloud"&&track.Duration>0&&track.Duration<=31.2){
     var alternative=await FindFullAlternative(track,ct);
     if(alternative!=null&&gen==generation&&!ct.IsCancellationRequested){
      DownloadStatus="Загружаем полную версию…";
      string altBase=Path.Combine(AppPaths.Cache,CoverLoader.Hash(alternative.Url));string altFile=altBase+".m4a";MediaInfo altInfo=null;
      if(!(File.Exists(altFile)&&new FileInfo(altFile).Length>2048))altInfo=await yt.DownloadAudio(alternative.Url,altBase,p=>{if(gen==generation){DownloadPercent=p;DownloadStatus="Полная версия · "+p.ToString("0",CultureInfo.InvariantCulture)+"%";}},ct);
      if(gen!=generation||ct.IsCancellationRequested)return;
      if(altInfo!=null&&!string.IsNullOrWhiteSpace(altInfo.LocalPath))altFile=altInfo.LocalPath;
      if(altInfo!=null)ApplyInfo(track,altInfo);else if(alternative.Duration>0)track.Duration=alternative.Duration;
      track.PlaybackUrl=alternative.Url;if(gen==generation)DurationSeconds=track.Duration;ScheduleSave();filePath=altFile;Notify("В SoundCloud только фрагмент — включил полную версию.");
     }
    }
    if(gen!=generation||ct.IsCancellationRequested)return;
    IsDownloading=false;StartPlayback(filePath,track);
   }catch(OperationCanceledException){}
   catch(Exception ex){if(gen==generation){IsDownloading=false;IsPlaying=false;DownloadStatus="";
    if(RequiresLogin(ex.Message)&&track.Source=="soundcloud"&&!string.IsNullOrEmpty(track.Url)){
     string original=Path.Combine(AppPaths.Cache,CoverLoader.Hash(track.Url)+".m4a");
     if(File.Exists(original)&&new FileInfo(original).Length>2048){
      StartPlayback(original,track);Notify("Полная версия недоступна. Играет сохранённая версия SoundCloud.");return;
     }
    }
    if(RequiresLogin(ex.Message)&&!waveMode){
     SourceBlocked=true;
     try{player.Source=null;}catch{}
     IsNowPlayingOpen=true;return;
    }
    if(RequiresLogin(ex.Message)&&waveMode){
     var alternatives=await ArtistWaveAsync(waveBasis??CurrentTrack);
     if(disposed||gen!=generation||!waveMode)return;
     var available=Fresh(alternatives,waveBasis,queue);
     if(available.Count>0){
      queue.Clear();queue.AddRange(available);queueIndex=0;waveSeedId="";SyncQueue();
      Notify("Волна продолжится на SoundCloud");
      await PlayTrackAsync(available[0],false);return;
     }
     await StartLocalWaveAsync("YouTube требует входа.");return;
    }Notify(RequiresLogin(ex.Message)?"YouTube требует входа. Выбери другой источник.":"Не удалось воспроизвести: "+ex.Message);if(waveMode&&waveFailures<4){waveFailures++;_=SkipWaveAfterFailureAsync(gen);}else if(!waveMode)waveFailures=0;}}
   finally{if(gen==generation){IsDownloading=false;DownloadStatus="";}}
  }
  void ApplyInfo(Track track,MediaInfo info){
   if(track==null||info==null)return;
   if(info.Duration>0)track.Duration=info.Duration;
   bool weak=string.IsNullOrWhiteSpace(track.Title)||track.Title==track.Url||track.Title.StartsWith("http",StringComparison.OrdinalIgnoreCase);
   if(weak&&!string.IsNullOrWhiteSpace(info.Title))track.Title=info.Title;
   if(!track.CatalogTitle&&string.IsNullOrWhiteSpace(track.Artist)&&!string.IsNullOrWhiteSpace(info.Artist))track.Artist=info.Artist;
   if(!string.IsNullOrWhiteSpace(info.Thumbnail)&&string.IsNullOrWhiteSpace(track.CoverPath)){
    string better=CoverLoader.UpgradeUrl(info.Thumbnail);
    if(string.IsNullOrWhiteSpace(track.CoverUrl)||track.CoverUrl.Contains("ytimg.com")||track.CoverUrl.Contains("sndcdn.com")){track.CoverUrl=better;_=LoadCoverAsync(track);}
   }
   if(ReferenceEquals(track,CurrentTrack))DurationSeconds=track.Duration;
   if(tracks.Contains(track))ScheduleSave();
  }
  async Task<MediaInfo> FindFullAlternative(Track track,CancellationToken ct){
   if(string.IsNullOrWhiteSpace(track.Title))return null;
   string query=(track.Title+" "+(track.Artist??"")).Trim();
   var results=await yt.SearchYouTube(query,6,ct);
   var tokens=Regex.Matches(track.Title.ToLowerInvariant(),@"[\p{L}\p{N}]{3,}").Cast<Match>().Select(m=>m.Value).Distinct().ToList();
   foreach(var entry in results.Entries){
    if(entry.Duration<45||entry.Duration>1800||string.IsNullOrWhiteSpace(entry.Url))continue;
    string candidate=(entry.Title+" "+(entry.Artist??"")).ToLowerInvariant();
    if(tokens.Count==0||tokens.Count(t=>candidate.Contains(t))>=Math.Max(1,(tokens.Count+1)/2))return entry;
   }
   return null;
  }
  async Task PlaySetAsync(Track set,int gen,CancellationToken ct){
   IsDownloading=true;DownloadStatus="Загружаем плейлист…";DownloadPercent=0;
   try{
    var info=await yt.GetPlaylist(set.Url,ct);if(gen!=generation||ct.IsCancellationRequested)return;
    var entries=new List<Track>();
    foreach(var entry in info.Entries.Take(200)){
     if(string.IsNullOrWhiteSpace(entry.Url))continue;
     var existing=tracks.FirstOrDefault(t=>string.Equals(t.Url,entry.Url,StringComparison.OrdinalIgnoreCase));
     if(existing!=null){entries.Add(existing);continue;}
     entries.Add(new Track{Id=Guid.NewGuid().ToString(),Title=string.IsNullOrWhiteSpace(entry.Title)?"Трек":entry.Title,Artist=entry.Artist??"",Url=entry.Url,Source=set.Source,IsEphemeral=true,Duration=entry.Duration,CoverUrl=string.IsNullOrWhiteSpace(entry.Thumbnail)?set.CoverUrl:entry.Thumbnail});
    }
    if(entries.Count==0)throw new InvalidOperationException("в плейлисте не нашлось доступных треков");
    queue.Clear();queue.AddRange(entries);queueIndex=0;SyncQueue();
    await PlayResolvedAsync(entries[0],gen,ct);
   }catch(OperationCanceledException){}
   catch(Exception ex){if(gen==generation){IsDownloading=false;IsPlaying=false;Notify("Не удалось открыть плейлист: "+ex.Message);}}
   finally{if(gen==generation){IsDownloading=false;DownloadStatus="";}}
  }
  async Task PlayQueueTrackAsync(Track track){
   if(track==null)return;
   queueIndex=queue.IndexOf(track);if(queueIndex<0)return;
   await PlayTrackAsync(track,false);
  }
  async Task NextAsync(bool automatic){
   if(queue.Count==0)return;
   if(!automatic)MarkSkip();
   if(waveMode){await NextFreshWaveAsync();return;}
   if(repeatMode==2&&automatic){if(CurrentTrack!=null){player.Position=TimeSpan.Zero;player.Play();IsPlaying=true;}return;}
   int next;
   if(shuffle&&queue.Count>1){do{next=random.Next(queue.Count);}while(next==queueIndex);}
   else{
    next=queueIndex+1;
    if(next>=queue.Count){
     if(automatic&&repeatMode!=1){IsPlaying=false;return;}
     else next=0;
    }
   }
   if(next<0)next=0;queueIndex=next;await PlayTrackAsync(queue[next],false);
  }
  async Task PreviousAsync(){
   if(CurrentTrack!=null&&PositionSeconds>4){SeekTo(0);return;}
   if(queue.Count==0)return;
   MarkSkip();
   int prev=queueIndex-1;if(prev<0)prev=queue.Count-1;queueIndex=prev;await PlayTrackAsync(queue[prev],false);
  }
  void ToggleShuffle(){
   IsShuffle=!IsShuffle;
   if(CurrentTrack!=null&&queue.Count>0){
    if(shuffle){var rest=queue.Where(t=>!ReferenceEquals(t,CurrentTrack)).OrderBy(t=>random.Next()).ToList();queue.Clear();queue.Add(CurrentTrack);queue.AddRange(rest);queueIndex=0;}
    else{queueIndex=queue.IndexOf(CurrentTrack);}
    SyncQueue();
   }
   Notify(IsShuffle?"Перемешивание включено":"Перемешивание выключено");
  }
  void CycleRepeat(){repeatMode=(repeatMode+1)%3;On(nameof(RepeatGlyph));On(nameof(RepeatLabel));On(nameof(IsRepeatActive));Notify(RepeatLabel);}
  void CycleSleep(){
   if(sleepMinutes==0){sleepMinutes=30;sleepRemaining=30;}else if(sleepMinutes==30){sleepMinutes=60;sleepRemaining=60;}else if(sleepMinutes==60){sleepMinutes=120;sleepRemaining=120;}else{sleepMinutes=0;sleepRemaining=0;}
   if(sleepRemaining>0)sleepTimer.Start();else sleepTimer.Stop();On(nameof(SleepLabel));
  }
  void SleepTick(){
   if(sleepRemaining>0)sleepRemaining--;On(nameof(SleepLabel));
   if(sleepRemaining<=0){sleepMinutes=0;sleepTimer.Stop();if(IsPlaying){player.Pause();IsPlaying=false;}Notify("Таймер сна: воспроизведение остановлено");}
  }
  void Tick(){
   DateTime now=DateTime.UtcNow;double delta=(now-lastTickUtc).TotalSeconds;lastTickUtc=now;
   CheckMic();
   if(CurrentTrack==null||player.Source==null)return;
   if(IsPlaying&&!seeking&&!IsDownloading)TrackListening(delta);
   if(!seeking&&!IsDownloading&&!swapPending){try{double p=player.Position.TotalSeconds*playingRate;if(Math.Abs(p-PositionSeconds)>0.001)PositionSeconds=p;}catch{}}
   UpdateLyricsHighlight(PositionSeconds);
   if(statsDirty&&(!IsPlaying||statsFlushSeconds>=5)){
    SaveState();statsDirty=false;statsFlushSeconds=0;if(CurrentView=="stats")RefreshStatsPage();
   }
  }
  public void SetSeeking(bool active,bool commit=true){seeking=active;if(!active&&commit)SeekTo(PositionSeconds);}
  public void SeekTo(double seconds){
   if(CurrentTrack==null||DurationSeconds<=0)return;
   double value=Math.Max(0,Math.Min(DurationSeconds,seconds));
   try{if(swapPending)resumeAt=value;player.Position=TimeSpan.FromSeconds(value/playingRate);}catch{}
   PositionSeconds=value;UpdateLyricsHighlight(value);
  }
  void OnMediaOpened(){
   if(CurrentTrack==null)return;
   if(swapPending){
    swapPending=false;
    player.Position=TimeSpan.FromSeconds(resumeAt/playingRate);
    if(!IsPlaying)player.Pause();
    if(historyRecorded||CurrentTrack.IsEphemeral&&DurationSeconds>0)return;
   }
   double duration=CurrentTrack.Duration;
   try{if(player.NaturalDuration.HasTimeSpan&&player.NaturalDuration.TimeSpan.TotalSeconds>0)duration=player.NaturalDuration.TimeSpan.TotalSeconds*playingRate;}catch{}
   if(duration>0){CurrentTrack.Duration=duration;DurationSeconds=duration;}
   IsPlaying=true;
   RecordPlayStart();
   heardKeys.UnionWith(WaveKeys(CurrentTrack));ScheduleSave();
   if(!historyRecorded&&!CurrentTrack.IsEphemeral){
    historyRecorded=true;history.Remove(CurrentTrack.Id);history.Insert(0,CurrentTrack.Id);while(history.Count>64)history.RemoveAt(history.Count-1);UpdateHome();ScheduleSave();
   }
  }
  void OnMediaEnded(){IsPlaying=false;_=NextAsync(true);}
  async Task PickFilesAsync(){
   var dialog=new OpenFileDialog{Title="Добавить музыку в Starlight",Multiselect=true,Filter="Аудио и видео|*.mp3;*.m4a;*.aac;*.wav;*.wma;*.flac;*.ogg;*.mp4;*.webm;*.mov;*.mkv|Все файлы|*.*"};
   if(dialog.ShowDialog()!=true)return;
   await AddLocalFilesAsync(dialog.FileNames);
  }
  async Task AddLocalFilesAsync(IEnumerable<string> paths){
   int added=0;
   foreach(string path in paths){
    if(!File.Exists(path))continue;string full=Path.GetFullPath(path);
    if(tracks.Any(t=>string.Equals(t.FilePath,full,StringComparison.OrdinalIgnoreCase)))continue;
    string id=Guid.NewGuid().ToString();var track=new Track{Id=id,Title=Path.GetFileNameWithoutExtension(full),Source="local",FilePath=full,Format=Path.GetExtension(full).TrimStart('.').ToUpperInvariant(),IsVideo=Regex.IsMatch(full,@"\.(mp4|webm|mov|mkv)$",RegexOptions.IgnoreCase)};
    try{
     var tags=await Task.Run(()=>ReadLocalTags(full,id));
     if(tags!=null){if(!string.IsNullOrWhiteSpace(tags.Title))track.Title=tags.Title;track.Artist=tags.Artist??"";track.Album=tags.Album??"";track.Duration=tags.Duration;if(!string.IsNullOrWhiteSpace(tags.CoverPath)){track.CoverPath=tags.CoverPath;track.Cover=CoverLoader.DecodeFile(tags.CoverPath,900);}}
    }catch{}
    tracks.Add(track);added++;
   }
   if(added>0){SaveState();UpdateHome();if(IsLibraryView)RebuildLibrary();Notify(added==1?"Файл добавлен в медиатеку":"Добавлено файлов: "+added);}
  }
  class LocalTags{public string Title,Artist,Album,CoverPath;public double Duration;}
  static LocalTags ReadLocalTags(string path,string id){
   try{
    using(var file=TagLib.File.Create(path)){
     var tags=file.Tag;var info=new LocalTags{Title=tags.Title,Artist=tags.FirstPerformer,Album=tags.Album,Duration=file.Properties.Duration.TotalSeconds};
     if(string.IsNullOrWhiteSpace(info.Artist))info.Artist=tags.FirstAlbumArtist;
     if(tags.Pictures!=null&&tags.Pictures.Length>0&&tags.Pictures[0].Data!=null&&tags.Pictures[0].Data.Data!=null){
      Directory.CreateDirectory(AppPaths.Images);string coverPath=Path.Combine(AppPaths.Images,id+".img");File.WriteAllBytes(coverPath,tags.Pictures[0].Data.Data);info.CoverPath=coverPath;
     }
     return info;
    }
   }catch{return null;}
  }
  public void Dispose(){
   if(disposed)return;disposed=true;StopAudioTools();try{player.Close();}catch{}SoundTools.Delete(processedAudio);lyricsRequestId++;lyricsCancel?.Cancel();liveSearch.Stop();searchCts?.Cancel();playCts?.Cancel();playCts?.Dispose();searchCts?.Dispose();timer.Stop();saveTimer.Stop();toastTimer.Stop();sleepTimer.Stop();try{player.Stop();}catch{}DisposeFeatures();SaveState();
  }
 }
}
