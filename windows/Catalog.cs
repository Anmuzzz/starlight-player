using System.Linq;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Starlight;
using Map = System.Collections.Generic.Dictionary<string,object>;

class Catalog {
 static readonly HttpClient http = new HttpClient(new HttpClientHandler {
   AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate,
   UseCookies=false
 }) {Timeout=TimeSpan.FromSeconds(15)};
 static Catalog(){
   ServicePointManager.DefaultConnectionLimit=8;
   ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
   http.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/141.0.0.0 Safari/537.36");
 }
 static string Label(Map row,string property){
   if(!row.ContainsKey(property))return "";
   var field=row[property] as Map;
   if(field==null)return "";
   if(field.ContainsKey("simpleText"))return (string)field["simpleText"];
   var text="";
   if(field.ContainsKey("runs"))foreach(Map run in (object[])field["runs"])text+=run["text"];
   return text;
 }
 static void Collect(object node,List<object> hits,HashSet<string> ids){
   if(hits.Count>=15)return;
   var map=node as Map;
   if(map!=null){
     if(map.ContainsKey("videoRenderer")){
       var r=(Map)map["videoRenderer"];
       if(!r.ContainsKey("videoId"))return;
       string id=(string)r["videoId"];
       if(Regex.IsMatch(id,@"^[\w-]{11}$")&&ids.Add(id))
         hits.Add(new {title=Label(r,"title"),artist=Label(r,"ownerText"),url="https://www.youtube.com/watch?v="+id});
       return;
     }
     foreach(var value in map.Values)Collect(value,hits,ids);
   }else if(node is object[])foreach(var child in (object[])node)Collect(child,hits,ids);
 }
 static string Latin(string term){
   const string alphabet="абвгдеёжзийклмнопрстуфхцчшщъыьэюя";
   string[] letters={"a","b","v","g","d","e","yo","zh","z","i","y","k","l","m","n","o","p","r","s","t","u","f","kh","ts","ch","sh","shch","","y","","e","yu","ya"};
   var result=new System.Text.StringBuilder();
   foreach(char ch in term.ToLowerInvariant()){
     int i=alphabet.IndexOf(ch);
     result.Append(i<0?ch.ToString():letters[i]);
   }
   return result.ToString();
 }
 static async Task<object[]> Metadata(string path){
   var json=await http.GetStringAsync("https://itunes.apple.com/"+path+"&country=us");
   var parser=new JavaScriptSerializer{MaxJsonLength=8000000};
   return (object[])((Map)parser.DeserializeObject(json))["results"];
 }
 static string Value(Map row,string key){
   return row.ContainsKey(key)?Convert.ToString(row[key]):"";
 }
 static async Task<object> Releases(int id,string term){
   var artists=await Metadata("search?entity=musicArtist&limit=5&term="+Uri.EscapeDataString(term));
   var records=new List<object>();
   if(artists.Length==0)return new {id,records};
   var artist=(Map)artists[0];
   var artistId=Value(artist,"artistId");
   var seen=new HashSet<string>();
   foreach(Map row in await Metadata("lookup?id="+artistId+"&entity=album&limit=100")){
     var name=Value(row,"collectionName");
     if(Value(row,"artistId")!=artistId||name==""||Convert.ToInt32(row["trackCount"])<2||
        name.EndsWith(" - Single")||!seen.Add(name))continue;
     records.Add(new {
       title=name,artist=Value(row,"artistName"),albumId=Value(row,"collectionId"),
       date=Value(row,"releaseDate").Split('T')[0],count=row["trackCount"],
       image=Value(row,"artworkUrl100")
     });
   }
   return new {id,records};
 }
 static async Task<object> Songs(int id,string term,Action<object> publish){
   if(!Regex.IsMatch(term,@"^\d{1,15}$"))throw new FormatException();
   var songs=new List<object>();
   var rows=await Metadata("lookup?id="+term+"&entity=song&limit=200");
   var titles=new List<string>();
   var lengths=new List<int>();
   foreach(Map row in rows){
     if(Value(row,"wrapperType")!="track"||Value(row,"collectionId")!=term)continue;
     songs.Add(new {title=Value(row,"trackName"),artist=Value(row,"artistName"),ms=Value(row,"trackTimeMillis")});
     titles.Add(Value(row,"trackName"));
     lengths.Add(Convert.ToInt32(row["trackTimeMillis"]));
   }
   string albumUrl=null;
   if(songs.Count>0){
     if(publish!=null)publish(new {id,songs,pending=true});
     try{albumUrl=await MatchRelease((Map)rows[0],titles,lengths);}
     catch(HttpRequestException){}
     catch(TaskCanceledException){}
     catch(ArgumentException){}
     catch(InvalidOperationException){}
   }
   return new {id,songs,albumUrl};
 }
 static async Task<string> MatchRelease(Map album,List<string> titles,List<int> lengths){
   var artist=Value(album,"artistName");
   var name=Regex.Replace(Value(album,"collectionName")," - EP$","");
   var date=Value(album,"releaseDate").Split('T')[0];
   if(date.Length!=10||titles.Count!=Convert.ToInt32(album["trackCount"]))return null;
   string query=Uri.EscapeDataString(Latin(artist+" "+name));
   var html=await http.GetStringAsync("https://soundcloud.com/search/sets?q="+query);
   int checkedCount=0;
   foreach(Match m in Regex.Matches(html,@"<h2>\s*<a href=""(/[\w-]+/sets/[\w-]+)"">([^<]+)</a>")){
     if(Normalize(WebUtility.HtmlDecode(m.Groups[2].Value))!=Normalize(name))continue;
     if(++checkedCount>3)break;
     var url="https://soundcloud.com"+m.Groups[1].Value;
     string page=await http.GetStringAsync(url);
     var match=Regex.Match(page,@"window\.__sc_hydration\s*=\s*(\[.*?\]);\s*</script>",RegexOptions.Singleline);
     if(!match.Success)continue;
     var parser=new JavaScriptSerializer{MaxJsonLength=8000000,RecursionLimit=160};
     foreach(Map item in (object[])parser.DeserializeObject(match.Groups[1].Value)){
       if(Value(item,"hydratable")!="playlist")continue;
       var data=(Map)item["data"];
       if(Value(data,"is_album")!="True"||!Value(data,"release_date").StartsWith(date)
         ||Value(data,"track_count")!=titles.Count.ToString()||!data.ContainsKey("user")
         ||Normalize(Value((Map)data["user"],"username"))!=Normalize(artist))continue;
       var tracks=data["tracks"] as object[];
       if(tracks==null||tracks.Length!=titles.Count)continue;
       int matched=0;
       bool valid=true;
       for(int i=0;i<tracks.Length;i++){
         var t=(Map)tracks[i];
         var label=Value(t,"title");
         if(label.Length==0)continue;
         if(Math.Abs(Convert.ToDouble(t["duration"])-lengths[i])>4500){valid=false;break;}
         if(Normalize(label)==Normalize(titles[i]))matched++;
       }
       if(valid&&matched>=Math.Min(2,titles.Count))return url;
     }
   }
   return null;
 }
 static string Normalize(string value){
   return Regex.Replace(value.ToLowerInvariant().Replace('ё','е'),@"[^\p{L}\p{N}]","");
 }
 static async Task<List<object>> SetTracks(string slug,string title){
   var matches=new List<object>();
   if(!Regex.IsMatch(slug,@"^/[\w-]+/sets/[\w-]+$"))return matches;
   string html;
   try{html=await http.GetStringAsync("https://soundcloud.com"+slug);}
   catch(HttpRequestException){return matches;}
   catch(TaskCanceledException){return matches;}
   const string pattern=@"<h2[^>]*>\s*<a[^>]*href=""/([\w-]+)/([\w-]+)""[^>]*>([^<]+)</a>";
   foreach(Match m in Regex.Matches(html,pattern,RegexOptions.IgnoreCase)){
     string label=WebUtility.HtmlDecode(m.Groups[3].Value);
     string normalized=Normalize(label);
     if(normalized!=title&&(title.Length<5||!normalized.Contains(title)))continue;
     string author=m.Groups[1].Value;
     matches.Add(new {title=label,artist=author,url="https://soundcloud.com/"+author+"/"+m.Groups[2].Value});
   }
   return matches;
 }
 static async Task<object> Versions(int id,string term){
   var parts=term.Split(new[]{'|'},2);
   if(parts.Length!=2)throw new FormatException();
   string artist=Latin(parts[0]);
   string alt=Regex.Replace(artist,@"(?<=[a-z])i\b","y");
   string title=Normalize(parts[1]);
   var hits=new List<object>();
   var seen=new HashSet<string>();
   foreach(string q in new HashSet<string>{alt,artist}){
     var page=await http.GetStringAsync("https://soundcloud.com/search/sets?q="+Uri.EscapeDataString(q));
     var tasks=new List<Task<List<object>>>();
     foreach(Match m in Regex.Matches(page,@"<h2>\s*<a href=""(/[\w-]+/sets/[\w-]+)""")){
       tasks.Add(SetTracks(m.Groups[1].Value,title));
       if(tasks.Count>=3)break;
     }
     foreach(var group in await Task.WhenAll(tasks))
       foreach(var item in group)if(seen.Add(item.ToString()))hits.Add(item);
     if(hits.Count>0)break;
   }
   if(hits.Count>0)return new {id,hits};
   return await Search(id,"sc",parts[0]+" "+parts[1]);
 }
 static List<string> Spellings(string service,string term){
   var queries=new List<string>{term};
   if(service=="yt"||!Regex.IsMatch(term,@"[а-яё]",RegexOptions.IgnoreCase))return queries;
   string latin=Latin(term);
   queries.Add(latin);
   string corrected=Regex.Replace(latin,@"\bposhlaya mol+i\b","poshlaya molli");
   if(corrected!=latin)queries.Add(corrected);
   string alternate=Regex.Replace(corrected,@"(?<=[a-z])i\b","y");
   if(alternate!=corrected)queries.Add(alternate);
   return queries;
 }

 sealed class ScHit {
   public string title,artist,url;
   internal int position;
   internal bool alternate;
   public override string ToString(){return url;}
 }
 static string Words(string s){
   return Regex.Replace(Latin(s),@"[^\p{L}\p{N}]+"," ").Trim();
 }
 static int Relevance(ScHit h,string query){
   string title=Words(h.title), artist=Words(h.artist).Replace(" ","");
   string q=query.Replace(" ",""), name=title.Replace(" ","");
   int score=-(h.position*2)-(h.alternate?8:0);
   if(q.Length==0)return score;
   var tokens=query.Split(' ');
   int matched=tokens.Count(t=>name.Contains(t)||artist.Contains(t));
   score+=60*matched/tokens.Length;
   if(name==q)score+=42;
   else if(name.Contains(q))score+=16;
   for(int i=1;i<=tokens.Length;i++){
     string prefix=string.Concat(tokens.Take(i));
     if(prefix.Length<3)continue;
     if(artist==prefix||artist.StartsWith(prefix,StringComparison.Ordinal)&&Regex.IsMatch(artist.Substring(prefix.Length),@"^(?:\d{1,3}|music|official|records)$")){
       score+=36;
       if(i<tokens.Length&&name==string.Concat(tokens.Skip(i)))score+=40;
       break;
     }
   }
   string labels=title+" "+Words(h.artist);
   if(!Regex.IsMatch(query,@"\b(re ?up(load)?|repost|perezaliv|archive|arkhiv|leak|sliv)\b")&&
      Regex.IsMatch(labels,@"\b(re ?up(load)?s?|repost|perezaliv|archive|arkhiv|leak|sliv)\b"))score-=100;
   foreach(string pattern in new[]{@"\b(remix|remiks|bootleg|mashup|edit)\b",@"\b(slowed|reverb|sped ?up|speed ?up|nightcore|bass boosted)\b",@"\b(cover|kaver|karaoke|instrumental|snippet|snipet|demo)\b"})
     if(Regex.IsMatch(title,pattern)&&!Regex.IsMatch(query,pattern))score-=65;
   return score;
 }
 static List<object> RankSoundCloud(IEnumerable<ScHit> items,string term){
   string query=Words(term);
   return items.OrderByDescending(h=>Relevance(h,query)).ThenBy(h=>h.position)
     .ThenBy(h=>h.url,StringComparer.Ordinal).GroupBy(h=>h.url,StringComparer.OrdinalIgnoreCase)
     .Select(g=>(object)g.First()).ToList();
 }
 public static async Task<object> Search(int id,string service,string term,
     Action<object> publish=null,CancellationToken cancel=default(CancellationToken)){
   if(service=="versions")return await Versions(id,term);
   if(service=="releases")return await Releases(id,term);
   if(service=="songs")return await Songs(id,term,publish);

   var jobs=new Dictionary<Task<List<object>>,string>();
   foreach(string query in Spellings(service,term)){
     jobs.Add(Find(service,query,cancel),query);
   }
   var hits=new List<object>();
   var seen=new HashSet<string>();
   var variants=new List<string>();
   int successes=0;
   while(jobs.Count>0){
     var done=await Task.WhenAny(jobs.Keys);
     string spelling=jobs[done];
     jobs.Remove(done);
     int before=hits.Count;
     try{
       foreach(var item in await done){
         if(service=="sc"){((ScHit)item).alternate=spelling!=term;hits.Add(item);}
         else if(seen.Add(item.ToString()))hits.Add(item);
       }
       successes++;
     }catch(HttpRequestException){continue;}
      catch(TaskCanceledException){cancel.ThrowIfCancellationRequested();continue;}
     if(hits.Count==before)continue;
     if(spelling!=term)variants.Add(spelling);
     if(jobs.Count>0&&publish!=null){
       publish(new {id,hits=hits.ToArray(),variants=variants.ToArray(),pending=true});
     }
   }
   if(successes==0)throw new HttpRequestException("Search failed");
   if(service=="sc")hits=RankSoundCloud(hits.Cast<ScHit>(),term);
   return new {id,hits,variants};
 }
  static async Task<List<object>> Find(string service,string term,CancellationToken cancel){
   bool sc=service!="yt";
   string address=sc?"https://soundcloud.com/search/"+(service=="sets"?"sets":"sounds")+"?q=":"https://www.youtube.com/results?search_query=";
   string html;
   using(var response=await http.GetAsync(address+Uri.EscapeDataString(term),cancel)){
     response.EnsureSuccessStatusCode();
     html=await response.Content.ReadAsStringAsync();
   }
   var hits=new List<object>();
   if(sc){
     const string pattern=@"<h2>\s*<a href=""/([\w-]+)/(sets/)?([\w-]+)""[^>]*>([^<]+)</a>";
     foreach(Match m in Regex.Matches(html,pattern,RegexOptions.IgnoreCase)){
       bool isSet=m.Groups[2].Success;
       if(isSet!=(service=="sets"))continue;
       string author=m.Groups[1].Value;
       string url="https://soundcloud.com/"+author+"/"+m.Groups[2].Value+m.Groups[3].Value;
       if(service=="sc")hits.Add(new ScHit{title=WebUtility.HtmlDecode(m.Groups[4].Value),artist=author,url=url,position=hits.Count});
       else hits.Add(new {title=WebUtility.HtmlDecode(m.Groups[4].Value),artist=author,url});
     }
   }else{
     const string marker="ytInitialData = ";
     int start=html.IndexOf(marker,StringComparison.Ordinal);
     if(start<0)throw new FormatException();
     start+=marker.Length;
     int end=html.IndexOf(";</script>",start,StringComparison.Ordinal);
     if(end<0)throw new FormatException();
     var parser=new JavaScriptSerializer{MaxJsonLength=12000000,RecursionLimit=200};
     var root=parser.DeserializeObject(html.Substring(start,end-start)) as Map;
     if(root==null||!root.ContainsKey("contents"))throw new FormatException();
     Collect(root["contents"],hits,new HashSet<string>());
   }
   return hits;
  }
  static int IntValue(Map row,string key){
   int value;int.TryParse(Value(row,key),out value);return value;
  }
  static AlbumInfo ToAlbum(Map row){
   return new AlbumInfo{Id=Value(row,"collectionId"),Title=Value(row,"collectionName"),Artist=Value(row,"artistName"),ArtistId=Value(row,"artistId"),Genre=Value(row,"primaryGenreName"),ReleaseDate=Value(row,"releaseDate"),ArtworkUrl=Value(row,"artworkUrl100"),TrackCount=IntValue(row,"trackCount")};
  }
  static SongInfo ToSong(Map row){
   return new SongInfo{Id=Value(row,"trackId"),Title=Value(row,"trackName"),Artist=Value(row,"artistName"),Album=Value(row,"collectionName"),AlbumId=Value(row,"collectionId"),ArtworkUrl=Value(row,"artworkUrl100"),Genre=Value(row,"primaryGenreName"),TrackNumber=IntValue(row,"trackNumber"),DiscNumber=IntValue(row,"discNumber"),TrackCount=IntValue(row,"trackCount"),Duration=IntValue(row,"trackTimeMillis")/1000.0};
  }
  public static async Task<List<ArtistInfo>> SearchArtists(string term){
   var results=new List<ArtistInfo>();
   foreach(Map row in await Metadata("search?entity=musicArtist&limit=8&term="+Uri.EscapeDataString(term))){
    string id=Value(row,"artistId"),name=Value(row,"artistName");
    if(id.Length==0||name.Length==0||results.Exists(a=>a.Id==id))continue;
    results.Add(new ArtistInfo{Id=id,Name=name,Genre=Value(row,"primaryGenreName"),Link=Value(row,"artistLinkUrl")});
   }
   return results;
  }
  public static async Task<List<AlbumInfo>> SearchAlbums(string term){
   var results=new List<AlbumInfo>();
   foreach(Map row in await Metadata("search?entity=album&limit=30&term="+Uri.EscapeDataString(term))){
    if(Value(row,"wrapperType")!="collection"||Value(row,"collectionId").Length==0)continue;
    var album=ToAlbum(row);if(album.Title.Length==0||results.Exists(a=>a.Id==album.Id))continue;
    results.Add(album);
   }
   return results;
  }
  public static async Task<List<AlbumInfo>> GetArtistAlbums(string artistId){
   var results=new List<AlbumInfo>();
   if(string.IsNullOrWhiteSpace(artistId))return results;
   foreach(Map row in await Metadata("lookup?id="+Uri.EscapeDataString(artistId)+"&entity=album&limit=100")){
    if(Value(row,"wrapperType")!="collection"||Value(row,"artistId")!=artistId)continue;
    string title=Value(row,"collectionName");
    if(title.Length==0||title.EndsWith(" - Single",StringComparison.OrdinalIgnoreCase)||IntValue(row,"trackCount")<2)continue;
    var album=ToAlbum(row);if(results.Exists(a=>a.Id==album.Id))continue;
    results.Add(album);
   }
   results.Sort((a,b)=>string.CompareOrdinal(b.ReleaseDate,a.ReleaseDate));
   return results;
  }
  public static async Task<List<SongInfo>> GetAlbumSongs(string albumId){
   var results=new List<SongInfo>();
   if(string.IsNullOrWhiteSpace(albumId))return results;
   foreach(Map row in await Metadata("lookup?id="+Uri.EscapeDataString(albumId)+"&entity=song&limit=200")){
    if(Value(row,"wrapperType")!="track"||Value(row,"collectionId")!=albumId)continue;
    var song=ToSong(row);if(song.Title.Length==0)continue;
    results.Add(song);
   }
   results.Sort((a,b)=>{int disc=a.DiscNumber.CompareTo(b.DiscNumber);return disc!=0?disc:a.TrackNumber.CompareTo(b.TrackNumber);});
   return results;
  }
  public static async Task<List<SongInfo>> GetArtistSongs(string artistId,int limit=25){
   var results=new List<SongInfo>();
   if(string.IsNullOrWhiteSpace(artistId))return results;
   foreach(Map row in await Metadata("lookup?id="+Uri.EscapeDataString(artistId)+"&entity=song&limit=30")){
    if(Value(row,"wrapperType")!="track"||Value(row,"artistId")!=artistId)continue;
    var song=ToSong(row);if(song.Title.Length==0)continue;
    results.Add(song);
    if(results.Count>=limit)break;
   }
   return results;
  }
}
