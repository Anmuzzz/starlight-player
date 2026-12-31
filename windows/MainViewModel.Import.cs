using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Starlight {
 public partial class MainViewModel {
  static readonly Regex UrlPattern=new Regex(@"https?://[^\s<>""]+",RegexOptions.IgnoreCase|RegexOptions.Compiled);
  public RelayCommand ChannelImportCommand {get;private set;}
  string channelLink="";
  public string ChannelLink {get=>channelLink;set=>Set(ref channelLink,value??"");}
  public class ChannelFeed{
   public string channel{get;set;}
   public List<ChannelItem> items{get;set;}
  }
  public class ChannelItem{
   public long post{get;set;}
   public string name{get;set;}
   public string artist{get;set;}
   public string title{get;set;}
   public string filename{get;set;}
   public int duration{get;set;}
  }
  string ApplyChannelFeed(ChannelFeed feed){
   if(feed==null||!Regex.IsMatch(feed.channel??"",@"^-100[1-9]\d{1,15}$")||feed.items==null||feed.items.Count==0)return "В канале пока нет аудиопостов.";
   string suffix=" · "+feed.channel.Substring(4);
   string label=(feed.items[0]?.name??"Канал").Trim();
   string name=playlists.Keys.FirstOrDefault(k=>k.StartsWith("TG · ")&&k.EndsWith(suffix))??"TG · "+label.Substring(0,Math.Min(44,label.Length))+suffix;
   var ids=new List<string>();
   int matched=0;
   foreach(var row in feed.items.Take(1000)){
    if(row==null||row.post<=0||string.IsNullOrWhiteSpace(row.title))continue;
    string url="https://t.me/c/"+feed.channel.Substring(4)+"/"+row.post;
    var track=tracks.FirstOrDefault(t=>t.Url==url);
    var local=tracks.FirstOrDefault(t=>t.Source=="local"&&File.Exists(t.FilePath)&&
      ((row.duration<=0||t.Duration<=0||Math.Abs(t.Duration-row.duration)<3)&&
      ((!string.IsNullOrWhiteSpace(row.artist)&&string.Equals(t.Artist,row.artist,StringComparison.OrdinalIgnoreCase)&&string.Equals(t.Title,row.title,StringComparison.OrdinalIgnoreCase))||
       (!string.IsNullOrWhiteSpace(row.filename)&&string.Equals(Path.GetFileName(t.FilePath),row.filename,StringComparison.OrdinalIgnoreCase)))));
    if(local!=null){track=local;matched++;}
    else{
     if(track==null){track=new Track{Id=Guid.NewGuid().ToString(),Url=url,Source="telegram"};tracks.Add(track);}
     track.Title=row.title;track.Artist=row.artist??"";track.Duration=Math.Max(0,row.duration);
    }
    if(!ids.Contains(track.Id))ids.Add(track.Id);
   }
   if(ids.Count==0)return "Нет подходящих записей.";
   if(playlists.ContainsKey(name))ids.AddRange(playlists[name].Where(id=>!ids.Contains(id)).ToList());
   playlists[name]=ids;UpdatePlaylists();UpdateHome();ScheduleSave();NavigatePlaylist(name);
   return "Telegram · "+ids.Count+" записей. Локальных совпадений: "+matched;
  }
  async Task ImportChannelAsync(){
   if(IsImportBusy)return;
   Uri link;
   if(!Uri.TryCreate(ChannelLink.Trim(),UriKind.Absolute,out link)||link.Scheme!="https"||link.UserInfo!=""||link.Query!=""||link.AbsolutePath!="/api/telegram/import"||!Regex.IsMatch(link.Fragment,@"^#[\w-]{43}$")){
    Notify("Вставь одноразовую ссылку из личного сообщения бота.");return;
   }
   var profile=statePath;
   IsImportBusy=true;ImportStatus="Получаем публикации канала…";
   try{
    using(var client=new System.Net.Http.HttpClient(new System.Net.Http.HttpClientHandler{AllowAutoRedirect=false})){
     client.Timeout=TimeSpan.FromSeconds(20);client.MaxResponseContentBufferSize=4000000;
     using(var req=new System.Net.Http.HttpRequestMessage(System.Net.Http.HttpMethod.Post,link.GetLeftPart(UriPartial.Path))){
      req.Headers.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",link.Fragment.Substring(1));
      using(var response=await client.SendAsync(req)){
       if(disposed||profile!=statePath)return;
       if(response.StatusCode==System.Net.HttpStatusCode.Forbidden){ImportStatus="Ссылка истекла или уже использована. Запроси /link ещё раз.";Notify(ImportStatus);return;}
       response.EnsureSuccessStatusCode();
       var body=await response.Content.ReadAsStringAsync();
       if(disposed||profile!=statePath)return;
       ChannelLink="";ImportStatus=ApplyChannelFeed(json.Deserialize<ChannelFeed>(body));Notify(ImportStatus);
      }
     }
    }
   }catch(Exception){ImportStatus="Не удалось получить канал. Проверь адрес сервера и запроси новую ссылку.";Notify(ImportStatus);}
   finally{IsImportBusy=false;}
  }
  async Task ImportPlaylistAsync(){
   if(IsImportBusy){Notify("Импорт уже идёт");return;}
   string status=await ImportPlaylistInternalAsync(ImportPlaylistUrl);ImportStatus=status;if(!string.IsNullOrWhiteSpace(status))Notify(status);
  }
  async Task ImportTextAsync(){
   if(IsImportBusy){Notify("Импорт уже идёт");return;}
   string status=await ImportTextInternalAsync(ImportListText);ImportStatus=status;if(!string.IsNullOrWhiteSpace(status))Notify(status);
  }
  async Task<string> ImportPlaylistInternalAsync(string rawUrl){
   string url=(rawUrl??"").Trim();if(url.Length==0)return "Вставь ссылку на плейлист или трек.";
   if(!Uri.TryCreate(url,UriKind.Absolute,out Uri uri)||(uri.Scheme!="http"&&uri.Scheme!="https"))return "Нужна полная http(s)-ссылка.";
   IsImportBusy=true;ImportStatus="Загружаем плейлист…";Notify("Импортируем плейлист…");
   try{
    MediaInfo info=await yt.GetPlaylist(url,CancellationToken.None);if(info.Entries.Count==0)info=await yt.GetInfo(url,CancellationToken.None);
    var entries=info.Entries.Count>0?info.Entries:new List<MediaInfo>{info};
    var added=new List<string>();int fresh=0;
    foreach(var entry in entries.Take(200)){
     string entryUrl=entry.Url;if(string.IsNullOrWhiteSpace(entryUrl)&&string.IsNullOrWhiteSpace(entry.Title))continue;
     if(string.IsNullOrWhiteSpace(entryUrl)){string ytId=YouTubeId(entry.WebpageUrl);if(ytId!="")entryUrl="https://www.youtube.com/watch?v="+ytId;}
     string source=SourceFromUrl(entryUrl,false);if(source=="local")source=SourceFromUrl(url,false);
     var existing=tracks.FirstOrDefault(t=>string.Equals(t.Url,entryUrl,StringComparison.OrdinalIgnoreCase));
     if(existing!=null){added.Add(existing.Id);continue;}
     string title=string.IsNullOrWhiteSpace(entry.Title)?"Трек":entry.Title;var track=new Track{Id=Guid.NewGuid().ToString(),Title=title,Artist=entry.Artist??"",Url=entryUrl,Source=source,Duration=entry.Duration};
     if(source=="youtube"){string ytId=YouTubeId(entryUrl);if(ytId!="")track.CoverUrl="https://i.ytimg.com/vi/"+ytId+"/hqdefault.jpg";}
     if(string.IsNullOrWhiteSpace(track.CoverUrl)&&!string.IsNullOrWhiteSpace(entry.Thumbnail))track.CoverUrl=entry.Thumbnail;
     tracks.Add(track);added.Add(track.Id);fresh++;_=LoadCoverAsync(track);
    }
    if(added.Count==0)return "В плейлисте не нашлось треков.";
    if(added.Count>1){
     string listName=string.IsNullOrWhiteSpace(info.Title)?"Импортированный плейлист":"Импорт: "+info.Title.Trim();if(listName.Length>70)listName=listName.Substring(0,70);if(!playlists.ContainsKey(listName))playlists[listName]=new List<string>();var list=playlists[listName];foreach(string id in added)if(!list.Contains(id))list.Add(id);UpdatePlaylists();
    }
    SaveState();UpdateHome();if(IsLibraryView)RebuildLibrary();RefreshStatsPage();
    string message="Импортировано треков: "+(fresh)+" (всего в списке: "+added.Count+")";ImportStatus=message;return message;
   }catch(OperationCanceledException){return "Импорт отменён.";}
   catch(Exception ex){ImportStatus="Не удалось импортировать: "+ex.Message;return ImportStatus;}
   finally{IsImportBusy=false;}
  }
  async Task<string> ImportTextInternalAsync(string text){
   var lines=(text??"").Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries).Select(l=>l.Trim()).Where(l=>l.Length>0&&!l.StartsWith("#")).Take(80).ToList();
   if(lines.Count==0)return "Добавь строки вида «Исполнитель - Название».";
   IsImportBusy=true;ImportStatus="Импортируем список…";Notify("Импортируем список треков…");
   try{
    var added=new List<string>();int fresh=0,index=0;
    foreach(string line in lines){
     index++;ImportStatus="Ищем трек "+index+" из "+lines.Count+"…";
     var searchLines=line.Split(new[]{" - "},2,StringSplitOptions.None);string artist=searchLines.Length>1?searchLines[0].Trim():"",title=searchLines.Length>1?searchLines[1].Trim():line;
     try{
      var found=await yt.SearchYouTube(line,2,CancellationToken.None);var entry=found.Entries.FirstOrDefault(e=>!string.IsNullOrWhiteSpace(e.Url)&&e.Duration>0);if(entry==null)continue;
      string url=entry.Url;if(!url.StartsWith("http",StringComparison.OrdinalIgnoreCase)){string id=YouTubeId(url);if(id=="")continue;url="https://www.youtube.com/watch?v="+id;}
      var existing=tracks.FirstOrDefault(t=>string.Equals(t.Url,url,StringComparison.OrdinalIgnoreCase));if(existing!=null){added.Add(existing.Id);continue;}
      string ytId=YouTubeId(url);var track=new Track{Id=Guid.NewGuid().ToString(),Title=string.IsNullOrWhiteSpace(title)?"Трек":title,Artist=string.IsNullOrWhiteSpace(artist)?(entry.Artist??""):artist,Url=url,Source="youtube",Duration=entry.Duration,CoverUrl=ytId!=""?"https://i.ytimg.com/vi/"+ytId+"/hqdefault.jpg":""};
      tracks.Add(track);added.Add(track.Id);fresh++;_=LoadCoverAsync(track);
     }catch{}
    }
    if(added.Count==0)return "Не удалось найти ни один трек из списка.";
    if(added.Count>1){string name="Импорт списка";if(!playlists.ContainsKey(name))playlists[name]=new List<string>();var list=playlists[name];foreach(string id in added)if(!list.Contains(id))list.Add(id);UpdatePlaylists();}
    SaveState();UpdateHome();if(IsLibraryView)RebuildLibrary();RefreshStatsPage();ImportStatus="Добавлено треков: "+fresh;return ImportStatus;
   }catch(OperationCanceledException){return "Импорт отменён.";}
   catch(Exception ex){ImportStatus="Не удалось импортировать список: "+ex.Message;return ImportStatus;}
   finally{IsImportBusy=false;}
  }
  async Task<string> ImportFromBotAsync(string text){
   var match=UrlPattern.Match(text??"");if(match.Success)return await ImportPlaylistInternalAsync(match.Value);
   return await ImportTextInternalAsync(text);
  }
  async Task RestoreTelegramAsync(){
   if(!TelegramBotService.HasSavedToken())return;
   try{string name=await telegramBot.Start(TelegramBotService.SavedToken());IsTelegramConnected=true;TelegramStatus="Бот @"+name+" на связи. Пришли аудио или ссылку — импортирую.";}
   catch(Exception ex){IsTelegramConnected=false;TelegramStatus="Сохранённый токен не сработал: "+ex.Message;}
  }
  async Task ConnectTelegramAsync(){
   string tokenText=string.IsNullOrWhiteSpace(TelegramToken)?TelegramBotService.SavedToken():TelegramToken.Trim();if(string.IsNullOrWhiteSpace(tokenText)){TelegramStatus="Вставь токен бота от @BotFather.";Notify("Нужен токен Telegram-бота");return;}
   TelegramStatus="Подключаем бота…";
   try{string name=await telegramBot.Start(tokenText);IsTelegramConnected=true;TelegramStatus="Бот @"+name+" на связи. Пришли аудио, ссылку на плейлист или список треков.";Notify("Telegram-бот подключён: @"+name);}
   catch(Exception ex){IsTelegramConnected=false;TelegramStatus=ex.Message;Notify("Не удалось подключить бота: "+ex.Message);}
  }
  void DisconnectTelegram(){telegramBot?.Forget();IsTelegramConnected=false;TelegramStatus="Бот отключён, токен удалён.";Notify("Telegram-бот отключён");}
  async Task<string> AddTelegramAudioAsync(TelegramAudio audio){
   try{
    if(audio==null||string.IsNullOrWhiteSpace(audio.FilePath)||!File.Exists(audio.FilePath))return "Файл не найден.";
    if(tracks.Any(t=>string.Equals(t.FilePath,audio.FilePath,StringComparison.OrdinalIgnoreCase)))return "Этот аудиофайл уже есть в медиатеке.";
    string id=Guid.NewGuid().ToString();string title=string.IsNullOrWhiteSpace(audio.Title)?Path.GetFileNameWithoutExtension(string.IsNullOrWhiteSpace(audio.FileName)?audio.FilePath:audio.FileName):audio.Title;
    var track=new Track{Id=id,Title=title,Artist=audio.Artist??"",Source="local",FilePath=audio.FilePath,Format=Path.GetExtension(audio.FilePath).TrimStart('.').ToUpperInvariant(),Duration=audio.Duration};
    try{var tags=await Task.Run(()=>ReadLocalTags(audio.FilePath,id));if(tags!=null){if(!string.IsNullOrWhiteSpace(tags.Title))track.Title=tags.Title;track.Artist=tags.Artist??track.Artist;track.Album=tags.Album??"";track.Duration=tags.Duration>0?tags.Duration:track.Duration;if(!string.IsNullOrWhiteSpace(tags.CoverPath)){track.CoverPath=tags.CoverPath;track.Cover=CoverLoader.DecodeFile(tags.CoverPath,900);}}}catch{}
    tracks.Add(track);SaveState();UpdateHome();if(IsLibraryView)RebuildLibrary();RefreshStatsPage();Notify("Telegram: добавлено «"+track.Title+"»");return "Добавлено в медиатеку: "+track.Title;
   }catch(Exception ex){return "Не удалось добавить аудио: "+ex.Message;}
  }
 }
}
