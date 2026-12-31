using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace Starlight {
 public class MediaInfo {
  public string Title {get;set;}=""; public string Artist {get;set;}=""; public string Uploader {get;set;}="";
  public double Duration {get;set;} public string Thumbnail {get;set;}=""; public string WebpageUrl {get;set;}="";
  public string Url {get;set;}=""; public string Id {get;set;}=""; public bool IsPlaylist {get;set;}
  public List<MediaInfo> Entries {get;set;}=new List<MediaInfo>(); public string LocalPath {get;set;}="";
  public string DurationString => Duration>0?TimeText.Clock(Duration):"";
 }
 public class YtDlpService {
  readonly string exe;
 static readonly Regex Percent=new Regex(@"(\d+(?:[\.,]\d+)?)%",RegexOptions.Compiled);
  public YtDlpService(string libDirectory){
   string fromPath=null;
   try{
    foreach(string dir in (Environment.GetEnvironmentVariable("PATH")??"").Split(';')){
     if(string.IsNullOrWhiteSpace(dir))continue;
     string candidate=Path.Combine(dir.Trim(),"yt-dlp.exe");
     if(File.Exists(candidate)&&new FileInfo(candidate).Length<5000000){fromPath=candidate;break;}
    }
   }catch{}
   string bootstrap=Path.Combine(libDirectory,"yt-dlp-bootstrap.exe");
   string standalone=Path.Combine(libDirectory,"yt-dlp.exe");
   exe=fromPath??(File.Exists(bootstrap)?bootstrap:(File.Exists(standalone)?standalone:"yt-dlp.exe"));
  }
  static string Value(Map row,string key){return row!=null&&row.ContainsKey(key)&&row[key]!=null?Convert.ToString(row[key],CultureInfo.InvariantCulture):"";}
  static double Number(Map row,string key){
   if(row==null||!row.ContainsKey(key)||row[key]==null)return 0;
   double n;return double.TryParse(Convert.ToString(row[key],CultureInfo.InvariantCulture),NumberStyles.Float,CultureInfo.InvariantCulture,out n)?n:0;
  }
  MediaInfo ReadInfo(Map row,bool entry=false){
   var info=new MediaInfo();
   info.Title=Value(row,"title"); info.Artist=Value(row,"artist");
   info.Uploader=Value(row,"uploader"); if(string.IsNullOrWhiteSpace(info.Uploader))info.Uploader=Value(row,"channel");
   if(string.IsNullOrWhiteSpace(info.Artist))info.Artist=info.Uploader;
   info.Duration=Number(row,"duration"); info.Thumbnail=Value(row,"thumbnail");
   info.WebpageUrl=Value(row,"webpage_url"); info.Url=Value(row,"url"); info.Id=Value(row,"id");
   if(row.ContainsKey("entries")&&row["entries"] is object[]){
    info.IsPlaylist=true;
    foreach(var item in (object[])row["entries"]){
     var child=item as Map; if(child!=null)info.Entries.Add(ReadInfo(child,true));
    }
   }
   if(entry){
    if(string.IsNullOrWhiteSpace(info.Url)&&!string.IsNullOrWhiteSpace(info.Id))info.Url=info.WebpageUrl;
    if(string.IsNullOrWhiteSpace(info.WebpageUrl))info.WebpageUrl=info.Url;
   }
   if(string.IsNullOrWhiteSpace(info.WebpageUrl))info.WebpageUrl=info.Url;
   return info;
  }
  MediaInfo ParseJson(string json){
   if(string.IsNullOrWhiteSpace(json))throw new InvalidOperationException("yt-dlp returned no data.");
   var parser=new JavaScriptSerializer{MaxJsonLength=16000000,RecursionLimit=100};
   var map=parser.DeserializeObject(json) as Map;if(map==null)throw new InvalidOperationException("yt-dlp returned an unexpected response.");
   var info=ReadInfo(map);
   if(info.IsPlaylist&&string.IsNullOrWhiteSpace(info.Thumbnail)&&info.Entries.Count>0)info.Thumbnail=info.Entries[0].Thumbnail;
   return info;
  }
  static string Quote(string value){
   if(value==null)value="";
   var sb=new StringBuilder("\"");int slashes=0;
   foreach(char c in value){
    if(c=='\\'){slashes++;continue;}
    if(c=='"'){sb.Append('\\',slashes*2+1);sb.Append('"');slashes=0;continue;}
    sb.Append('\\',slashes);slashes=0;sb.Append(c);
   }
   sb.Append('\\',slashes*2);sb.Append('"');return sb.ToString();
  }
  async Task<Tuple<int,string,string>> Run(string arguments,Action<string> onLine,CancellationToken cancel,int timeoutSeconds=60){
   var start=new ProcessStartInfo{FileName=exe,Arguments=arguments,UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};
   string tempRoot=Path.Combine(AppPaths.Cache,"yt-dlp-temp");
   Directory.CreateDirectory(tempRoot);
   start.EnvironmentVariables["TEMP"]=tempRoot;start.EnvironmentVariables["TMP"]=tempRoot;
   using(var process=new Process{StartInfo=start}){
    var stdout=new StringBuilder();var stderr=new StringBuilder();
    process.OutputDataReceived+=(s,e)=>{if(e.Data==null)return;stdout.AppendLine(e.Data);if(onLine!=null)onLine(e.Data);};
    process.ErrorDataReceived+=(s,e)=>{if(e.Data==null)return;stderr.AppendLine(e.Data);};
    try{process.Start();}catch(Exception ex){throw new InvalidOperationException("Не удалось запустить yt-dlp.exe. " + ex.Message);}
    process.BeginOutputReadLine();process.BeginErrorReadLine();
    using(var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(timeoutSeconds))){
     using(var linked=CancellationTokenSource.CreateLinkedTokenSource(cancel,timeout.Token)){
      using(linked.Token.Register(()=>{try{if(!process.HasExited)process.Kill();}catch{}})){
       await Task.Run(()=>process.WaitForExit());
       process.WaitForExit();
      }
     }
     if(timeout.IsCancellationRequested&&!cancel.IsCancellationRequested)throw new TimeoutException("yt-dlp не ответил за "+timeoutSeconds+" с.");
    }
    cancel.ThrowIfCancellationRequested();
    return Tuple.Create(process.ExitCode,stdout.ToString(),stderr.ToString());
   }
  }
  static string LastError(string stderr){
   var lines=(stderr??"").Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries).Select(x=>x.Trim()).Where(x=>x.Length>0).ToList();
   return lines.Count>0?lines[lines.Count-1]:"неизвестная ошибка";
  }
  public async Task<MediaInfo> GetInfo(string url,CancellationToken cancel){
   var r=await Run("--no-warnings --no-playlist --skip-download --dump-single-json "+Quote(url),null,cancel,40);
   if(r.Item1!=0)throw new InvalidOperationException("yt-dlp: "+LastError(r.Item3));
   return ParseJson(r.Item2);
  }
  public async Task<MediaInfo> GetPlaylist(string url,CancellationToken cancel){
   var r=await Run("--no-warnings --flat-playlist --skip-download --dump-single-json "+Quote(url),null,cancel,60);
   if(r.Item1!=0)throw new InvalidOperationException("yt-dlp: "+LastError(r.Item3));
   return ParseJson(r.Item2);
  }
  public async Task<MediaInfo> SearchYouTube(string query,int limit,CancellationToken cancel){
   var r=await Run("--no-warnings --flat-playlist --skip-download --dump-single-json "+Quote("ytsearch"+limit+":"+query),null,cancel,40);
   if(r.Item1!=0)throw new InvalidOperationException("yt-dlp: "+LastError(r.Item3));
   return ParseJson(r.Item2);
  }
  public async Task<MediaInfo> DownloadAudio(string url,string basePath,Action<double> progress,CancellationToken cancel){
   string temp=Path.Combine(Path.GetDirectoryName(basePath),"dl-"+Guid.NewGuid().ToString("N"));
   Directory.CreateDirectory(temp);
   try{
    string template=Path.Combine(temp,"media.%(ext)s");
    string args="--no-warnings --no-playlist --newline --no-color --hls-prefer-native --write-info-json -f "+Quote("bestaudio[ext=m4a]/best[ext=m4a]")+" -o "+Quote(template)+" "+Quote(url);
    Action<string> onLine=line=>{
     if(progress==null)return;
     var m=Percent.Match(line);double value;
     if(m.Success&&double.TryParse(m.Groups[1].Value.Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture,out value))progress(Math.Max(0,Math.Min(100,value)));
    };
    var r=await Run(args,onLine,cancel,100);
    if(r.Item1!=0)throw new InvalidOperationException("yt-dlp: "+LastError(r.Item3));
    string mediaFile=Directory.GetFiles(temp,"media.*").FirstOrDefault(f=>!f.EndsWith(".json",StringComparison.OrdinalIgnoreCase)&&!f.EndsWith(".part",StringComparison.OrdinalIgnoreCase));
    if(mediaFile==null)throw new InvalidOperationException("yt-dlp не сохранил аудиофайл.");
    string ext=Path.GetExtension(mediaFile).TrimStart('.').ToLowerInvariant();
    if(ext!="m4a")throw new InvalidOperationException("Этот трек доступен только в неподдерживаемом формате ("+ext+").");
    string infoFile=Path.Combine(temp,"media.info.json");
    var info=new MediaInfo();
    if(File.Exists(infoFile))info=ParseJson(File.ReadAllText(infoFile,Encoding.UTF8));
    string destination=Path.ChangeExtension(basePath,"m4a");
    if(File.Exists(destination))File.Delete(destination);
    File.Move(mediaFile,destination);
    info.LocalPath=destination;
    return info;
   }finally{
    try{if(Directory.Exists(temp))Directory.Delete(temp,true);}catch{}
   }
  }
  public static bool LooksLikePlaylist(string raw){
   Uri uri;if(!Uri.TryCreate(raw,UriKind.Absolute,out uri))return false;
   string host=uri.Host.ToLowerInvariant(),path=uri.AbsolutePath;
   if(host=="soundcloud.com"||host.EndsWith(".soundcloud.com"))return Regex.IsMatch(path,@"/sets/[^/]+",RegexOptions.IgnoreCase);
   if(host.EndsWith("youtube.com"))return path=="/playlist"||(uri.Query.IndexOf("list=",StringComparison.OrdinalIgnoreCase)>=0&&uri.Query.IndexOf("v=",StringComparison.OrdinalIgnoreCase)<0);
   return false;
  }
 }
}
