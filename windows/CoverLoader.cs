using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using System.Web.Script.Serialization;

namespace Starlight {
 public class OEmbedInfo { public string Author="";public string Thumbnail=""; }
 public static class CoverLoader {
  static readonly HttpClient http=new HttpClient(new HttpClientHandler{AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate}){Timeout=TimeSpan.FromSeconds(20)};
  static readonly Regex SoundCloudSize=new Regex(@"-(?:large|t300x300|t500x500|badges|crop|mini)\.(jpg|jpeg|png)$",RegexOptions.IgnoreCase|RegexOptions.Compiled);
  static readonly Regex YouTubeSize=new Regex(@"/(?:hqdefault|mqdefault|sddefault|default)\.(jpg|jpeg|png)$",RegexOptions.IgnoreCase|RegexOptions.Compiled);
  static readonly Regex AppleSize=new Regex(@"/\d+x\d+bb\.(jpg|jpeg|png)$",RegexOptions.IgnoreCase|RegexOptions.Compiled);
 static CoverLoader(){
   ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
   http.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/141.0.0.0 Safari/537.36");
  }
  public static string Hash(string text){
   using(var sha=SHA1.Create())return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text??""))).Replace("-","").ToLowerInvariant();
  }
  public static string UpgradeUrl(string raw){
   if(string.IsNullOrWhiteSpace(raw))return "";
   string url=raw;
   if(url.Contains("sndcdn.com/"))url=SoundCloudSize.Replace(url,"-t500x500.$1");
   if(url.Contains("ytimg.com/"))url=YouTubeSize.Replace(url,"/maxresdefault.$1");
   if(url.Contains("mzstatic.com/"))url=AppleSize.Replace(url,"/1000x1000bb.$1");
   return url;
  }
  static IEnumerable<string> Candidates(string raw){
   string upgraded=UpgradeUrl(raw);
   if(!string.IsNullOrEmpty(upgraded))yield return upgraded;
   if(!string.Equals(upgraded,raw,StringComparison.OrdinalIgnoreCase)&&!string.IsNullOrEmpty(raw))yield return raw;
   if(!string.IsNullOrEmpty(raw)&&raw.Contains("ytimg.com/")&&!raw.Contains("hqdefault")){
    string fallback=YouTubeSize.Replace(raw,"/hqdefault.$1");
    if(!string.Equals(fallback,upgraded,StringComparison.OrdinalIgnoreCase))yield return fallback;
   }
  }
  public static async Task<byte[]> GetBytesAsync(string raw,CancellationToken cancel){
   if(string.IsNullOrWhiteSpace(raw))return null;
   Directory.CreateDirectory(AppPaths.Covers);
   string cachePath=Path.Combine(AppPaths.Covers,Hash(UpgradeUrl(raw))+".img");
   if(File.Exists(cachePath)){
    try{var cached=File.ReadAllBytes(cachePath);if(cached.Length>512)return cached;}catch{}
   }
   foreach(string candidate in Candidates(raw)){
    try{
     using(var response=await http.GetAsync(candidate,HttpCompletionOption.ResponseHeadersRead,cancel)){
      if(!response.IsSuccessStatusCode)continue;
      byte[] data=await response.Content.ReadAsByteArrayAsync();
      if(data==null||data.Length<512)continue;
      try{File.WriteAllBytes(cachePath,data);}catch{}
      return data;
     }
    }catch(OperationCanceledException){throw;}
    catch{/* try the next quality */}
   }
   return null;
  }
  public static BitmapSource Decode(byte[] data,int decodeWidth){
   if(data==null||data.Length==0)return null;
   using(var stream=new MemoryStream(data)){
    var image=new BitmapImage();
    image.BeginInit();
    image.CacheOption=BitmapCacheOption.OnLoad;
    image.CreateOptions=BitmapCreateOptions.IgnoreColorProfile;
    if(decodeWidth>0)image.DecodePixelWidth=decodeWidth;
    image.StreamSource=stream;
    image.EndInit();
    image.Freeze();
    return image;
   }
  }
  public static BitmapSource DecodeFile(string path,int decodeWidth){
   if(string.IsNullOrWhiteSpace(path)||!File.Exists(path))return null;
   try{return Decode(File.ReadAllBytes(path),decodeWidth);}catch{return null;}
  }
  public static async Task<OEmbedInfo> GetSoundCloudInfoAsync(string trackUrl,CancellationToken cancel){
   try{
    string endpoint="https://soundcloud.com/oembed?format=json&url="+Uri.EscapeDataString(trackUrl);
    using(var response=await http.GetAsync(endpoint,HttpCompletionOption.ResponseHeadersRead,cancel)){
     if(!response.IsSuccessStatusCode)return null;
     string body=await response.Content.ReadAsStringAsync();
     var parser=new JavaScriptSerializer{MaxJsonLength=2000000};
     var map=parser.DeserializeObject(body) as Dictionary<string,object>;
     if(map==null)return null;
     object author,thumbnail;map.TryGetValue("author_name",out author);map.TryGetValue("thumbnail_url",out thumbnail);
     return new OEmbedInfo{Author=author==null?"":Convert.ToString(author),Thumbnail=thumbnail==null?"":Convert.ToString(thumbnail)};
    }
   }catch(OperationCanceledException){throw;}
   catch{return null;}
  }
 }
}
