using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace Starlight {
 public class TelegramAudio {
  public string FilePath {get;set;}=""; public string Title {get;set;}=""; public string Artist {get;set;}=""; public string FileName {get;set;}=""; public double Duration {get;set;}
 }
 public sealed class TelegramBotService : IDisposable {
  static readonly string TokenFile=Path.Combine(AppPaths.Root,"telegram-token.dat");
  static readonly string OffsetFile=Path.Combine(AppPaths.Root,"telegram-offset.txt");
  readonly HttpClient http=new HttpClient();
  readonly JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=16000000};
  CancellationTokenSource cts;Task loop;string token,api,username="";
  long offset;
  public bool IsRunning{get{return loop!=null&&!loop.IsCompleted;}}
  public string Username{get{return username;}}
  public Func<TelegramAudio,Task<string>> AudioReceived;
  public Func<string,long,Task<string>> ImportRequested;
  public Func<long,Task<string>> WaveRequested;
  public Func<long,Task<string>> StatsRequested;
  public TelegramBotService(){http.Timeout=Timeout.InfiniteTimeSpan;}
  static string ReadToken(){
   try{
    if(!File.Exists(TokenFile))return "";
    byte[] data=Convert.FromBase64String(File.ReadAllText(TokenFile));
    return Encoding.UTF8.GetString(ProtectedData.Unprotect(data,null,DataProtectionScope.CurrentUser));
   }catch{return "";}
  }
  static void WriteToken(string value){
   if(string.IsNullOrWhiteSpace(value)){if(File.Exists(TokenFile))File.Delete(TokenFile);return;}
   byte[] data=ProtectedData.Protect(Encoding.UTF8.GetBytes(value),null,DataProtectionScope.CurrentUser);
   File.WriteAllText(TokenFile,Convert.ToBase64String(data));
  }
  void LoadOffset(){try{if(File.Exists(OffsetFile))long.TryParse(File.ReadAllText(OffsetFile),out offset);}catch{}}
  void SaveOffset(){try{File.WriteAllText(OffsetFile,offset.ToString());}catch{}}
  Map GetMap(Map parent,string key){object value;return parent!=null&&parent.TryGetValue(key,out value)?value as Map:null;}
  object GetValue(Map parent,string key){object value;return parent!=null&&parent.TryGetValue(key,out value)?value:null;}
  async Task<string> Get(string method,CancellationToken cancel){
   using(var response=await http.GetAsync(api+method,HttpCompletionOption.ResponseContentRead,cancel))return await response.Content.ReadAsStringAsync();
  }
  async Task<string> Post(string method,Dictionary<string,string> fields,CancellationToken cancel){
   using(var content=new FormUrlEncodedContent(fields))
   using(var response=await http.PostAsync(api+method,content,cancel))return await response.Content.ReadAsStringAsync();
  }
  public async Task<string> Start(string suppliedToken){
   if(string.IsNullOrWhiteSpace(suppliedToken))throw new InvalidOperationException("Вставь токен бота от @BotFather.");
   Stop();
   string candidate=suppliedToken.Trim();string candidateApi="https://api.telegram.org/bot"+candidate+"/";
   using(var response=await http.GetAsync(candidateApi+"getMe"))
   using(var request=response)
   {
    string body=await request.Content.ReadAsStringAsync();var map=json.DeserializeObject(body) as Map;
    bool ok=map!=null&&GetValue(map,"ok") is bool&&(bool)GetValue(map,"ok");
    if(!ok){string description=map!=null?Convert.ToString(GetValue(map,"description")):"";throw new InvalidOperationException("Telegram: "+(string.IsNullOrWhiteSpace(description)?"неверный токен":description));}
    var result=GetMap(map,"result");username=result!=null?Convert.ToString(GetValue(result,"username")):"";token=candidate;api=candidateApi;WriteToken(token);LoadOffset();
   }
   cts=new CancellationTokenSource();var ct=cts.Token;loop=Task.Run(()=>Poll(ct));
   return username;
  }
  public void Stop(){try{cts?.Cancel();}catch{}cts=null;loop=null;}
  public void Forget(){Stop();try{WriteToken("");if(File.Exists(OffsetFile))File.Delete(OffsetFile);}catch{}}
  async Task Poll(CancellationToken cancel){
   while(!cancel.IsCancellationRequested){
    try{
     string url=api+"getUpdates?timeout=20&offset="+offset+"&allowed_updates="+Uri.EscapeDataString("[\"message\",\"channel_post\"]");
     string body=await Get(url,cancel);var map=json.DeserializeObject(body) as Map;
     bool ok=map!=null&&GetValue(map,"ok") is bool&&(bool)GetValue(map,"ok");if(!ok){await Task.Delay(3000,cancel);continue;}
     var updates=GetValue(map,"result") as object[];if(updates==null)continue;
     foreach(var rawUpdate in updates){
      var update=rawUpdate as Map;if(update==null)continue;long updateId;long.TryParse(Convert.ToString(GetValue(update,"update_id")),out updateId);if(updateId>=offset)offset=updateId+1;
      await HandleUpdate(update,cancel);SaveOffset();
     }
    }catch(OperationCanceledException){break;}
    catch(Exception){try{await Task.Delay(3500,cancel);}catch{break;}}
   }
  }
  async Task HandleUpdate(Map update,CancellationToken cancel){
   var message=GetMap(update,"message")??GetMap(update,"channel_post");if(message==null)return;
   var chat=GetMap(message,"chat");if(chat==null)return;long chatId;long.TryParse(Convert.ToString(GetValue(chat,"id")),out chatId);
   if(chatId==0)return;
   string text=Convert.ToString(GetValue(message,"text"));if(string.IsNullOrWhiteSpace(text))text=Convert.ToString(GetValue(message,"caption"));text=(text??"").Trim();
   var audio=GetMap(message,"audio");var document=GetMap(message,"document");
   if(audio==null&&document!=null){
    string mime=Convert.ToString(GetValue(document,"mime_type"))??"",name=Convert.ToString(GetValue(document,"file_name"))??"";
    if(mime.StartsWith("audio/",StringComparison.OrdinalIgnoreCase)||name.EndsWith(".mp3",StringComparison.OrdinalIgnoreCase)||name.EndsWith(".m4a",StringComparison.OrdinalIgnoreCase)||name.EndsWith(".flac",StringComparison.OrdinalIgnoreCase)||name.EndsWith(".ogg",StringComparison.OrdinalIgnoreCase)||name.EndsWith(".wav",StringComparison.OrdinalIgnoreCase))audio=document;
   }
   if(audio!=null){await HandleAudioMessage(audio,text,chatId,cancel);return;}
   if(string.IsNullOrWhiteSpace(text))return;
   string command=text.ToLowerInvariant();
   if(command.StartsWith("/start")||command.StartsWith("/help")){await Reply(chatId,"Starlight: пришли аудиофайл, ссылку на плейлист/трек или список строк «Исполнитель - Название». /wave — включить волну, /stats — статистика.",cancel);return;}
   if(command.StartsWith("/wave")){string answer=WaveRequested!=null?await WaveRequested(chatId):"Волна недоступна.";await Reply(chatId,answer,cancel);return;}
   if(command.StartsWith("/stats")){string answer=StatsRequested!=null?await StatsRequested(chatId):"Статистика недоступна.";await Reply(chatId,answer,cancel);return;}
   if(text.IndexOf("http://",StringComparison.OrdinalIgnoreCase)>=0||text.IndexOf("https://",StringComparison.OrdinalIgnoreCase)>=0||text.Contains("\n")||text.Contains(" - ")){
    if(ImportRequested!=null){string answer=await ImportRequested(text,chatId);await Reply(chatId,string.IsNullOrWhiteSpace(answer)?"Импорт запущен.":answer,cancel);}
    else await Reply(chatId,"Импорт сейчас недоступен.",cancel);
    return;
   }
   await Reply(chatId,"Не понял команду. Пришли аудио, ссылку или список треков. /help — подсказка.",cancel);
  }
  async Task HandleAudioMessage(Map audio,string caption,long chatId,CancellationToken cancel){
   string fileId=Convert.ToString(GetValue(audio,"file_id"))??"";if(fileId.Length==0)return;
   long size;long.TryParse(Convert.ToString(GetValue(audio,"file_size")),out size);
   if(size>20L*1024*1024){await Reply(chatId,"Файл больше 20 МБ — Telegram Bot API не отдаёт такие файлы. Пришли ссылку на трек.",cancel);return;}
   try{
    string fileBody=await Get(api+"getFile?file_id="+Uri.EscapeDataString(fileId),cancel);var fileMap=json.DeserializeObject(fileBody) as Map;
    var fileResult=GetMap(fileMap,"result");string filePath=fileResult!=null?Convert.ToString(GetValue(fileResult,"file_path")):"";if(string.IsNullOrWhiteSpace(filePath))throw new InvalidOperationException("Telegram не выдал file_path.");
    Directory.CreateDirectory(Path.Combine(AppPaths.Imports,"Telegram"));string ext=Path.GetExtension(filePath);if(string.IsNullOrWhiteSpace(ext))ext=".mp3";
    string localPath=Path.Combine(AppPaths.Imports,"Telegram",CoverLoader.Hash(fileId)+ext);
    using(var response=await http.GetAsync("https://api.telegram.org/file/bot"+token+"/"+filePath,cancel)){
     response.EnsureSuccessStatusCode();using(var stream=await response.Content.ReadAsStreamAsync())using(var file=File.Create(localPath))await stream.CopyToAsync(file);
    }
    var item=new TelegramAudio{FilePath=localPath,Title=Convert.ToString(GetValue(audio,"title"))??"",Artist=Convert.ToString(GetValue(audio,"performer"))??"",FileName=Convert.ToString(GetValue(audio,"file_name"))??"",Duration=0};double duration;if(double.TryParse(Convert.ToString(GetValue(audio,"duration")),out duration))item.Duration=duration;
    if(string.IsNullOrWhiteSpace(item.Title))item.Title=string.IsNullOrWhiteSpace(caption)?Path.GetFileNameWithoutExtension(string.IsNullOrWhiteSpace(item.FileName)?localPath:item.FileName):caption;
    string answer=AudioReceived!=null?await AudioReceived(item):"Аудио получено.";
    await Reply(chatId,string.IsNullOrWhiteSpace(answer)?"Добавлено в медиатеку.":answer,cancel);
   }catch(OperationCanceledException){throw;}
   catch(Exception ex){await Reply(chatId,"Не удалось скачать аудио: "+ex.Message,cancel);}
  }
  public async Task<bool> Reply(long chatId,string text,CancellationToken cancel){
   try{var fields=new Dictionary<string,string>{{"chat_id",chatId.ToString()},{"text",text},{"disable_web_page_preview","true"}};string body=await Post("sendMessage",fields,cancel);var map=json.DeserializeObject(body) as Map;return map!=null&&GetValue(map,"ok") is bool&&(bool)GetValue(map,"ok");}catch{return false;}
  }
  public async Task<bool> Reply(long chatId,string text){return await Reply(chatId,text,CancellationToken.None);}
  public static bool HasSavedToken(){return !string.IsNullOrWhiteSpace(ReadToken());}
  public static string SavedToken(){return ReadToken();}
  public void Dispose(){Stop();try{http.Dispose();}catch{}}
 }
}
