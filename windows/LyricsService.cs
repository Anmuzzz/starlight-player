using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace Starlight {
 public class LyricsData {
  public List<LyricLine> Lines {get;set;}=new List<LyricLine>();
  public bool IsSynced {get;set;}
  public string Source {get;set;}="";
 }
 public static class LyricsService {
  static readonly HttpClient http=new HttpClient(new HttpClientHandler{AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate}){Timeout=TimeSpan.FromSeconds(12)};
  static readonly JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=8000000};
  static readonly Dictionary<string,LyricsData> cache=new Dictionary<string,LyricsData>();
  static readonly Regex LrcTime=new Regex(@"\[(\d{1,3}):(\d{1,2})(?:[.:](\d{1,3}))?\]",RegexOptions.Compiled);
  static readonly Regex Brackets=new Regex(@"\s*[\(\[\{]([^\)\]\}]*)[\)\]\}]",RegexOptions.Compiled);
  static readonly Regex VttTime=new Regex(@"(\d{1,2}):(\d{2})(?::(\d{2}))?[.,](\d{3})\s*-->\s*",RegexOptions.Compiled);
  static LyricsService(){
   ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
   http.DefaultRequestHeaders.UserAgent.ParseAdd("StarlightPlayer/2.0 (Windows desktop music player)");
  }
  static string CleanTitle(string title){
   if(string.IsNullOrWhiteSpace(title))return "";
   string value=Brackets.Replace(title,m=>{
    string inner=(m.Groups[1].Value??"").ToLowerInvariant();
    return Regex.IsMatch(inner,@"official|video|audio|lyrics|lyric|visualizer|visualiser|remaster|hd|4k|mv|clip|премьер|клип|караоке|instrumental|sped up|slowed|nightcore")?"":m.Value;
   });
   return Regex.Replace(value,@"\s+"," ").Trim();
  }
  static string CleanArtist(string artist){
   if(string.IsNullOrWhiteSpace(artist))return "";
   string value=Regex.Replace(artist,@"\s*-\s*Topic\s*$","",RegexOptions.IgnoreCase);
   value=Regex.Replace(value,@"\s*VEVO\s*$","",RegexOptions.IgnoreCase);
   return value.Trim();
  }
  static string Text(Map map,string key){object value;return map!=null&&map.TryGetValue(key,out value)&&value!=null?Convert.ToString(value):"";}
  static double CueTime(Match m){
   int a=int.Parse(m.Groups[1].Value),b=int.Parse(m.Groups[2].Value);
   return (m.Groups[3].Success?a*3600+b*60+int.Parse(m.Groups[3].Value):a*60+b)+int.Parse(m.Groups[4].Value)/1000.0;
  }
  public static List<LyricLine> Parse(string text,out bool synced){
   synced=false;var result=new List<LyricLine>();if(string.IsNullOrWhiteSpace(text))return result;
   string normalized=text.Replace("\r\n","\n").Replace('\r','\n');
   int offset;
   int.TryParse(Regex.Match(normalized,@"(?i)\[offset:\s*([+-]?\d+)\]").Groups[1].Value,out offset);
   var timed=new List<LyricLine>();
   foreach(string rawLine in normalized.Split('\n')){
    string line=rawLine.Trim();if(line.Length==0)continue;if(Regex.IsMatch(line,@"^\[(ar|ti|al|by|offset|re|ve|length|tool):",RegexOptions.IgnoreCase))continue;
    var matches=LrcTime.Matches(line);
    if(matches.Count==0)continue;
    string content=LrcTime.Replace(line,"").Trim();
    foreach(Match m in matches){
     int minutes=int.Parse(m.Groups[1].Value,CultureInfo.InvariantCulture),seconds=int.Parse(m.Groups[2].Value,CultureInfo.InvariantCulture);
     double fraction=0;if(m.Groups[3].Success){string f=m.Groups[3].Value;fraction=double.Parse(f,CultureInfo.InvariantCulture)/Math.Pow(10,f.Length);}
     timed.Add(new LyricLine{Time=Math.Max(0,minutes*60+seconds+fraction-offset/1000.0),Text=Regex.Replace(content,@"<\d+:\d+(?:\.\d+)?>","")});
    }
   }
   if(timed.Count>0){synced=true;return timed.OrderBy(l=>l.Time).ToList();}
   if(normalized.Contains("-->")){
    var cues=new List<LyricLine>();double time=0,endTime=0;string buffer="";bool inCue=false;
    foreach(string rawLine in normalized.Split('\n')){
     string line=rawLine.Trim();
     var m=VttTime.Match(line);
     if(m.Success){if(buffer.Length>0&&inCue){cues.Add(new LyricLine{Time=time,EndTime=endTime,Text=buffer.Trim()});buffer="";}time=CueTime(m);var end=VttTime.Match(line.Substring(m.Index+m.Length).Split(' ')[0]+" --> ");endTime=end.Success?CueTime(end):0;inCue=true;continue;}
     if(string.IsNullOrWhiteSpace(line)){if(buffer.Length>0&&inCue){cues.Add(new LyricLine{Time=time,EndTime=endTime,Text=buffer.Trim()});buffer="";inCue=false;}continue;}
     if(Regex.IsMatch(line,@"^WEBVTT|^NOTE|^\d+$"))continue;
     if(inCue)buffer+=(buffer.Length>0?" ":"")+WebUtility.HtmlDecode(Regex.Replace(line,"<[^>]*>",""));
    }
    if(buffer.Length>0&&inCue)cues.Add(new LyricLine{Time=time,EndTime=endTime,Text=buffer.Trim()});
    if(cues.Count>0){synced=true;return cues.OrderBy(l=>l.Time).ToList();}
   }
   foreach(string rawLine in normalized.Split('\n')){
    string line=rawLine.Trim();if(line.Length==0)continue;result.Add(new LyricLine{Time=-1,Text=line});
   }
   return result;
  }
  static LyricsData FromText(string text,string source,bool allowPlain=true){
   bool synced;var lines=Parse(text,out synced);if(lines.Count==0)return null;if(!synced&&!allowPlain)return null;return new LyricsData{Lines=lines,IsSynced=synced,Source=source};
  }
  public static LyricsData ReadFile(string path){
   var text=File.ReadAllText(path);
   return Regex.IsMatch(path,@"\.html?$",RegexOptions.IgnoreCase)?ParseGenius(text):FromText(text,"Свой файл");
  }
  public static string TimingPath(Track t){
   var key=!string.IsNullOrEmpty(t.Url)?t.Url:!string.IsNullOrEmpty(t.FilePath)?t.FilePath:t.Id;
   return Path.Combine(AppPaths.Root,"Lyrics",CoverLoader.Hash(key)+".lrc");
  }
  static LyricsData TryLocal(Track track){
   if(track==null)return null;
   try{
    if(!string.IsNullOrWhiteSpace(track.LyricsPath)&&File.Exists(track.LyricsPath)){var data=ReadFile(track.LyricsPath);if(data!=null)return data;}
    if(File.Exists(TimingPath(track)))return ReadFile(TimingPath(track));
    if(track.Source=="local"&&!string.IsNullOrWhiteSpace(track.FilePath)&&File.Exists(track.FilePath)){
     foreach(string ext in new[]{".lrc",".vtt",".srt"}){
      string sidecar=Path.ChangeExtension(track.FilePath,ext);if(File.Exists(sidecar)){var data=FromText(File.ReadAllText(sidecar),Path.GetExtension(sidecar).TrimStart('.').ToUpperInvariant()+" рядом с файлом");if(data!=null)return data;}
     }
     try{using(var file=TagLib.File.Create(track.FilePath)){if(!string.IsNullOrWhiteSpace(file.Tag.Lyrics)){var data=FromText(file.Tag.Lyrics,"Встроенный текст");if(data!=null)return data;}}}catch{}
    }
   }catch{}
   return null;
  }
  static async Task<string> GetString(string url,CancellationToken cancel){
   using(var response=await http.GetAsync(url,HttpCompletionOption.ResponseContentRead,cancel)){if(url.StartsWith("https://genius.com/",StringComparison.Ordinal)&&response.StatusCode!=HttpStatusCode.NotFound)response.EnsureSuccessStatusCode();if(!response.IsSuccessStatusCode)return null;return await response.Content.ReadAsStringAsync();}
  }
  static LyricsData FromLrcLibMap(Map map,out double duration){
   duration=0;double.TryParse(Text(map,"duration").Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture,out duration);
   string synced=Text(map,"syncedLyrics"),plain=Text(map,"plainLyrics");
   if(!string.IsNullOrWhiteSpace(synced)){var data=FromText(synced,"LRCLIB",false);if(data!=null)return data;}
   if(!string.IsNullOrWhiteSpace(plain)){var data=FromText(plain,"LRCLIB",true);if(data!=null)return data;}
   return null;
  }
  static string FirstArtist(string artist){
   return Regex.Split(artist??"", @"(?i)\s*(?:,|;|&|\s+(?:feat\.?|ft\.?|and|x|и)\s+)\s*")[0].Trim();
  }
  static LyricsData PickSearch(object[] items,int duration,string title,string artist){
   if(items==null)return null;
   string target=NormalizeGenius(title),by=NormalizeGenius(FirstArtist(artist));
   LyricsData best=null;double score=double.MinValue;
   foreach(var row in items.OfType<Map>()){
    string name=NormalizeGenius(CleanTitle(Text(row,"trackName")));
    if(name!=target&&!name.StartsWith(target+" feat ",StringComparison.Ordinal))continue;
    string author=NormalizeGenius(Text(row,"artistName"));
    if(by.Length>0&&!(" "+author+" ").Contains(" "+by+" "))continue;
    double length;var data=FromLrcLibMap(row,out length);if(data==null)continue;
    double delta=duration>0&&length>0?Math.Abs(duration-length):0;
    if(delta>Math.Max(9,duration*.05))continue;
    double rank=(data.IsSynced?100:0)-delta+(author==NormalizeGenius(artist)?1:0);
    if(rank>score){best=data;score=rank;}
   }
   return best;
  }
  static async Task<object[]> SearchRows(string url,CancellationToken cancel){
   try{
    using(var limit=CancellationTokenSource.CreateLinkedTokenSource(cancel)){
     limit.CancelAfter(5500);
     string body=await GetString(url,limit.Token);
     if(!string.IsNullOrWhiteSpace(body)){
      var raw=new JavaScriptSerializer{MaxJsonLength=8000000}.DeserializeObject(body);
      return raw as object[]??new object[]{raw};
     }
    }
   }catch(OperationCanceledException){cancel.ThrowIfCancellationRequested();}
    catch(HttpRequestException){}catch(ArgumentException){}catch(InvalidOperationException){}
   return new object[0];
  }
  static string NormalizeGenius(string value){
   return Regex.Replace(value.ToLowerInvariant().Replace("$","s").Replace('ё','е'),@"[^\p{L}\p{N}]+"," ").Trim();
  }
  static string GeniusUrl(string body,string title,string artist){
   if(string.IsNullOrEmpty(body))return null;
   var root=json.DeserializeObject(body) as Map;
   if(root==null||!root.ContainsKey("response"))return null;
   var response=root["response"] as Map;
   if(response==null||!response.ContainsKey("hits"))return null;
   string target=NormalizeGenius(title),by=NormalizeGenius(artist);
   if(target.Length==0)return null;
   foreach(var hit in (response["hits"] as object[]??new object[0]).OfType<Map>()){
    if(!hit.ContainsKey("result"))continue;
    var row=hit["result"] as Map;
    if(row==null||NormalizeGenius(Text(row,"title"))!=target)continue;
    string author=NormalizeGenius(Text(row,"artist_names")+" "+(row.ContainsKey("primary_artist")?Text(row["primary_artist"] as Map,"name"):""));
    if(by.Length>0&&!by.Split(' ').Any(w=>w.Length>=2&&(" "+author+" ").Contains(" "+w+" ")))continue;
    Uri u;
    if(Uri.TryCreate(Text(row,"url"),UriKind.Absolute,out u)&&u.Scheme=="https"&&u.Host=="genius.com"&&u.IsDefaultPort&&u.AbsolutePath.EndsWith("-lyrics",StringComparison.OrdinalIgnoreCase))return u.AbsoluteUri;
   }
   return null;
  }
  static LyricsData ParseGenius(string html){
   if(string.IsNullOrEmpty(html))return null;
   var blocks=new List<string>();
   int depth=0,start=0;
   foreach(Match tag in Regex.Matches(html,@"</?div\b[^>]*>",RegexOptions.IgnoreCase)){
    if(depth==0){
     if(!Regex.IsMatch(tag.Value,@"\bdata-lyrics-container\s*=\s*['""]true['""]",RegexOptions.IgnoreCase))continue;
     start=tag.Index+tag.Length;depth=1;continue;
    }
    depth+=tag.Value[1]=='/'?-1:1;
    if(depth!=0)continue;
    string part=html.Substring(start,tag.Index-start);
    part=Regex.Replace(part,@"<(script|style|button|svg)\b[^>]*>.*?</\1>","",RegexOptions.Singleline|RegexOptions.IgnoreCase);
    part=Regex.Replace(part,@"<br\b[^>]*>|</p>","\n",RegexOptions.IgnoreCase);
    blocks.Add(WebUtility.HtmlDecode(Regex.Replace(part,"<[^>]*>","")).Trim());
   }
   return FromText(string.Join("\n",blocks),"Genius",true);
  }
  public static string GeniusToken()=>Environment.GetEnvironmentVariable("GENIUS_ACCESS_TOKEN")??"";
  public class GeniusError:Exception{
   public readonly string Link;
   public GeniusError(string message,string link=null):base(message){Link=link;}
  }
  static async Task<LyricsData> GeniusAsync(string title,string artist,CancellationToken cancel){
   var token=GeniusToken().Trim();
   if(token.Length==0)return null;
   string q=Uri.EscapeDataString((artist+" "+title).Trim());
   string body;
   using(var request=new HttpRequestMessage(HttpMethod.Get,"https://api.genius.com/search?q="+q)){
    request.Headers.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",token);
    using(var response=await http.SendAsync(request,cancel)){
     int code=(int)response.StatusCode;
     if(code==401||code==403)throw new GeniusError("Genius API отклонил доступ. Проверь токен.");
     if(code==429)throw new GeniusError("Лимит Genius API. Попробуй позже.");
     response.EnsureSuccessStatusCode();
     body=await response.Content.ReadAsStringAsync();
    }
   }
   string url=GeniusUrl(body,title,artist);
   if(url==null)return null;
   try{
    string html=await GetString(url,cancel);
    var result=await Task.Run(()=>ParseGenius(html),cancel);
    if(result!=null)return result;
   }catch(HttpRequestException){}catch(OperationCanceledException){cancel.ThrowIfCancellationRequested();}
   throw new GeniusError("Песня найдена. Текст доступен на сайте.",url);
  }
  public static async Task<LyricsData> GetAsync(Track track,CancellationToken cancel,bool geniusOnly=false){
   if(track==null)return null;var local=geniusOnly?null:TryLocal(track);if(local!=null&&(local.IsSynced||!string.IsNullOrEmpty(track.LyricsPath)))return local;
   string title=CleanTitle(track.Title),artist=CleanArtist(track.Artist);if(string.IsNullOrWhiteSpace(title))return null;
   title=Regex.Replace(title,@"\s+[–—]\s+"," - ");
   title=Regex.Replace(title,@"\s*\|\s*(?:official\b|audio\b|video\b|lyrics\b|20\d\d\b).*","",RegexOptions.IgnoreCase).Trim();
   int separator=title.IndexOf(" - ",StringComparison.Ordinal);
   if(separator>0){string left=title.Substring(0,separator).Trim(),right=title.Substring(separator+3).Trim();if(right.Length>0){artist=left;title=CleanTitle(right);}}
   string simpleTitle=Regex.Replace(title,@"\s*[\(\[]\s*(?:feat|ft|with|при уч)\.?\s+[^\)\]]*[\)\]]","",RegexOptions.IgnoreCase);
   simpleTitle=Regex.Replace(simpleTitle,@"\s+(?:feat|ft|with|при уч)\.?\s+.*$","",RegexOptions.IgnoreCase).Trim();
   if(string.IsNullOrWhiteSpace(simpleTitle))simpleTitle=title;
   int duration=(int)Math.Round(track.Duration);string key=simpleTitle.ToLowerInvariant()+"|"+artist.ToLowerInvariant()+"|"+duration;
   if(geniusOnly)return await GeniusAsync(simpleTitle,artist,cancel);
   lock(cache){LyricsData cached;if(cache.TryGetValue(key,out cached))return cached;}
   string song=Uri.EscapeDataString(simpleTitle);
   string lead=FirstArtist(artist);
   var urls=new List<string>{"https://lrclib.net/api/search?track_name="+song+(lead==""?"":"&artist_name="+Uri.EscapeDataString(lead))};
   if(artist!="")urls.Add("https://lrclib.net/api/get?artist_name="+Uri.EscapeDataString(artist)+"&track_name="+song+(duration>0?"&duration="+duration:""));
   if(lead!=""&&lead!=artist)urls.Add("https://lrclib.net/api/search?q="+Uri.EscapeDataString(lead+" "+simpleTitle));
   var pages=await Task.WhenAll(urls.Select(url=>SearchRows(url,cancel)));
   cancel.ThrowIfCancellationRequested();
   var best=PickSearch(pages.SelectMany(p=>p).ToArray(),duration,simpleTitle,artist);
   if(best!=null){if(best.IsSynced)lock(cache)cache[key]=best;return best;}
   if(local!=null)return local;
   LyricsData fallback;
   try{fallback=await GeniusAsync(simpleTitle,artist,cancel);}catch(HttpRequestException){return null;}

   return fallback;
  }
 }
}