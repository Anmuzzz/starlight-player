using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace Starlight {
 public partial class MainViewModel {
  void RefreshAccountsView(){
   AccountViews.Clear();string active=accountsIndex!=null?accountsIndex.ActiveId:"";
   if(accountsIndex!=null)foreach(var info in accountsIndex.Accounts)AccountViews.Add(AccountStore.BuildView(info,active));
   On(nameof(CurrentAccountName));On(nameof(AccountStorageText));
  }
  async Task SwitchAccountAsync(AccountView view){
   if(view==null||view.IsActive)return;
   FlushStatsNow();SaveState();searchCts?.Cancel();playCts?.Cancel();try{player.Stop();player.Source=null;}catch{}IsPlaying=false;IsDownloading=false;SetCurrentTrack(null);queue.Clear();QueueItems.Clear();queueIndex=-1;waveMode=false;On(nameof(IsWaveActive));SearchResults.Clear();AlbumSearchArtists.Clear();AlbumSearchAlbums.Clear();ArtistAlbums.Clear();ArtistSongs.Clear();AlbumTracks.Clear();viewBackStack.Clear();On(nameof(HasSearchResults));On(nameof(HasAlbumResults));
   var info=accountsIndex.Accounts.FirstOrDefault(a=>a.Id==view.Id);if(info==null)return;
   accountsIndex.ActiveId=info.Id;currentAccount=info;AccountStore.SaveIndex(accountsIndex);statePath=AppPaths.AccountStateFile(info.Id);Directory.CreateDirectory(AppPaths.AccountDir(info.Id));
   LoadState();ApplyVolume();UpdateHome();UpdatePlaylists();StartLibraryCovers();RefreshStatsPage();RefreshAccountsView();CurrentView="account";IsNowPlayingOpen=false;IsQueueOpen=false;IsPlaylistDialogOpen=false;Notify("Аккаунт: "+info.Name);await Task.CompletedTask;
  }
  async Task CreateAccountAsync(){
   string name=(NewAccountName??"").Trim();if(name.Length==0){Notify("Введи название аккаунта");return;}
   if(accountsIndex.Accounts.Any(a=>string.Equals(a.Name,name,StringComparison.OrdinalIgnoreCase))){Notify("Аккаунт с таким именем уже есть");return;}
   string id=Guid.NewGuid().ToString("N").Substring(0,10);var info=new AccountInfo{Id=id,Name=name,CreatedAt=DateTime.Now.ToString("yyyy-MM-dd HH:mm")};
   accountsIndex.Accounts.Add(info);AccountStore.SaveIndex(accountsIndex);Directory.CreateDirectory(AppPaths.AccountDir(id));File.WriteAllText(AppPaths.AccountStateFile(id),json.Serialize(new AppState()),new System.Text.UTF8Encoding(false));NewAccountName="";RefreshAccountsView();
   var view=AccountViews.FirstOrDefault(a=>a.Id==id);if(view!=null)await SwitchAccountAsync(view);
  }
  void DeleteAccount(AccountView view){
   if(view==null)return;if(view.IsActive){Notify("Нельзя удалить активный аккаунт");return;}if(accountsIndex.Accounts.Count<=1){Notify("Последний аккаунт удалить нельзя");return;}
   var info=accountsIndex.Accounts.FirstOrDefault(a=>a.Id==view.Id);if(info==null)return;accountsIndex.Accounts.Remove(info);AccountStore.SaveIndex(accountsIndex);
   try{string dir=AppPaths.AccountDir(info.Id);if(Directory.Exists(dir)&&(Path.GetFullPath(dir).StartsWith(Path.GetFullPath(AppPaths.Accounts),StringComparison.OrdinalIgnoreCase)))Directory.Delete(dir,true);}catch{}
   RefreshAccountsView();Notify("Аккаунт «"+info.Name+"» удалён");
  }
  void ExportLibrary(){
   FlushStatsNow();SaveState();var dialog=new SaveFileDialog{Title="Экспорт медиатеки Starlight",Filter="Архив Starlight (*.starlight)|*.starlight",FileName="Starlight-"+SafeName(currentAccount.Name)+"-"+DateTime.Now.ToString("yyyyMMdd-HHmm")+".starlight"};
   if(dialog.ShowDialog()!=true)return;
   try{
    if(File.Exists(dialog.FileName))File.Delete(dialog.FileName);
    using(var zip=ZipFile.Open(dialog.FileName,ZipArchiveMode.Create)){
     var stateEntry=zip.CreateEntry("state.json",CompressionLevel.Optimal);using(var writer=new StreamWriter(stateEntry.Open(),new System.Text.UTF8Encoding(false)))writer.Write(File.ReadAllText(statePath));
     foreach(var track in tracks){
      if(!string.IsNullOrWhiteSpace(track.FilePath)&&File.Exists(track.FilePath))zip.CreateEntryFromFile(track.FilePath,"media/"+CoverLoader.Hash(track.Id),CompressionLevel.Optimal);
      if(!string.IsNullOrWhiteSpace(track.CoverPath)&&File.Exists(track.CoverPath))zip.CreateEntryFromFile(track.CoverPath,"covers/"+CoverLoader.Hash(track.Id),CompressionLevel.Optimal);
     }
    }
    Notify("Медиатека экспортирована");ImportStatus="Архив переноса сохранён. Его можно импортировать в другом аккаунте или на другом компьютере.";
   }catch(Exception ex){Notify("Не удалось экспортировать: "+ex.Message);}
  }
  static string SafeName(string name){foreach(char c in Path.GetInvalidFileNameChars())name=(name??"").Replace(c,'_');return string.IsNullOrWhiteSpace(name)?"account":name;}
  async Task ImportLibraryAsync(){
   var dialog=new OpenFileDialog{Title="Импорт медиатеки Starlight",Filter="Архив Starlight (*.starlight)|*.starlight|Все файлы|*.*"};if(dialog.ShowDialog()!=true)return;
   await ImportArchiveAsync(dialog.FileName);
  }
  async Task<string> ImportArchiveAsync(string path){
   try{
    using(var zip=ZipFile.OpenRead(path)){
     var stateEntry=zip.GetEntry("state.json");if(stateEntry==null)throw new InvalidOperationException("в архиве нет state.json");
     AppState incoming;using(var reader=new StreamReader(stateEntry.Open(),System.Text.Encoding.UTF8))incoming=json.Deserialize<AppState>(reader.ReadToEnd());if(incoming==null)throw new InvalidOperationException("пустой архив");
     var idMap=new Dictionary<string,string>();var transferred=new Dictionary<string,Track>();
     foreach(var imported in incoming.Tracks??new List<Track>()){
      if(imported==null||string.IsNullOrWhiteSpace(imported.Id))continue;
      var existing=tracks.FirstOrDefault(t=>t.Id==imported.Id);
      if(existing==null&&!string.IsNullOrWhiteSpace(imported.Url))existing=tracks.FirstOrDefault(t=>string.Equals(t.Url,imported.Url,StringComparison.OrdinalIgnoreCase));
      if(existing==null&&imported.Source=="local"&&!string.IsNullOrWhiteSpace(imported.Title))existing=tracks.FirstOrDefault(t=>t.Source=="local"&&string.Equals(t.Title,imported.Title,StringComparison.OrdinalIgnoreCase)&&string.Equals(t.Artist,imported.Artist,StringComparison.OrdinalIgnoreCase));
      if(existing==null){
       var track=imported;track.IsCurrent=false;track.IsFavorite=false;
       if(track.Source=="local"){var entry=zip.GetEntry("media/"+CoverLoader.Hash(imported.Id));if(entry!=null){string ext=Path.GetExtension(imported.FilePath);if(string.IsNullOrWhiteSpace(ext))ext=".bin";Directory.CreateDirectory(AppPaths.Transfers);string target=Path.Combine(AppPaths.Transfers,CoverLoader.Hash(imported.Id)+ext);using(var source=entry.Open())using(var file=File.Create(target))source.CopyTo(file);track.FilePath=target;}}
       var cover=zip.GetEntry("covers/"+CoverLoader.Hash(imported.Id));if(cover!=null){string ext=Path.GetExtension(imported.CoverPath);if(string.IsNullOrWhiteSpace(ext))ext=".img";Directory.CreateDirectory(AppPaths.Transfers);string target=Path.Combine(AppPaths.Transfers,CoverLoader.Hash(imported.Id)+".cover"+ext);using(var source=cover.Open())using(var file=File.Create(target))source.CopyTo(file);track.CoverPath=target;}
       if(string.IsNullOrWhiteSpace(track.CoverUrl)&&string.IsNullOrWhiteSpace(track.CoverPath)&&track.Source=="youtube"){string ytId=YouTubeId(track.Url);if(ytId!="")track.CoverUrl="https://i.ytimg.com/vi/"+ytId+"/hqdefault.jpg";}
       tracks.Add(track);existing=track;transferred[imported.Id]=track;existing.Cover=CoverLoader.DecodeFile(existing.CoverPath,900);if(existing.Cover==null&&!string.IsNullOrWhiteSpace(existing.CoverUrl))_=LoadCoverAsync(existing);
      }
      idMap[imported.Id]=existing.Id;
     }
     if(incoming.Playlists!=null)foreach(var pair in incoming.Playlists){if(!playlists.ContainsKey(pair.Key))playlists[pair.Key]=new List<string>();var target=playlists[pair.Key];if(pair.Value!=null)foreach(string oldId in pair.Value){string newId;if(idMap.TryGetValue(oldId,out newId)&&!target.Contains(newId))target.Add(newId);}}
     if(incoming.HeardKeys!=null)heardKeys.UnionWith(incoming.HeardKeys);
     if(incoming.History!=null)foreach(string oldId in incoming.History){string newId;if(idMap.TryGetValue(oldId,out newId)&&!history.Contains(newId))history.Add(newId);}
     if(incoming.RecentSearches!=null)foreach(string query in incoming.RecentSearches)if(!string.IsNullOrWhiteSpace(query)&&!recentSearchList.Contains(query))recentSearchList.Add(query);
     if(incoming.Stats!=null&&incoming.Stats.Tracks!=null)foreach(var pair in incoming.Stats.Tracks){string newId;if(!idMap.TryGetValue(pair.Key,out newId))newId=pair.Key;TrackStat target;if(!stats.Tracks.TryGetValue(newId,out target)){target=new TrackStat();stats.Tracks[newId]=target;}var source=pair.Value;target.Seconds+=source.Seconds;target.Plays+=source.Plays;target.Skips+=source.Skips;if(string.IsNullOrWhiteSpace(target.LastPlayed)||string.CompareOrdinal(source.LastPlayed,target.LastPlayed)>0)target.LastPlayed=source.LastPlayed;foreach(var day in source.Days??new Dictionary<string,double>()){double current;target.Days.TryGetValue(day.Key,out current);target.Days[day.Key]=current+day.Value;}foreach(var day in source.PlayDays??new Dictionary<string,int>()){int current;target.PlayDays.TryGetValue(day.Key,out current);target.PlayDays[day.Key]=current+day.Value;}foreach(var day in source.SkipDays??new Dictionary<string,int>()){int current;target.SkipDays.TryGetValue(day.Key,out current);target.SkipDays[day.Key]=current+day.Value;}}
     if(incoming.Stats!=null&&incoming.Stats.Days!=null)foreach(var day in incoming.Stats.Days){double current;stats.Days.TryGetValue(day.Key,out current);stats.Days[day.Key]=current+day.Value;}
     if(!playlists.ContainsKey(FavoritesName))playlists[FavoritesName]=new List<string>();
     foreach(var track in tracks)track.IsFavorite=playlists[FavoritesName].Contains(track.Id);
     foreach(var name in playlists.Keys.ToList())playlists[name]=playlists[name].Where(id=>tracks.Any(t=>t.Id==id)).Distinct().ToList();
     RecentSearches.Clear();foreach(var query in recentSearchList)RecentSearches.Add(query);
     SaveState();UpdateHome();UpdatePlaylists();RefreshStatsPage();RefreshAccountsView();StartLibraryCovers();if(IsLibraryView)RebuildLibrary();Notify("Медиатека импортирована");ImportStatus="Импорт завершён. Добавлено треков: "+transferred.Count+".";
     return ImportStatus;
    }
   }catch(Exception ex){ImportStatus="Не удалось импортировать архив: "+ex.Message;Notify(ImportStatus);return ImportStatus;}
  }
 }
}
