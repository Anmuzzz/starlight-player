using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media.Imaging;

namespace Starlight {
 public class ArtistInfo {
  public string Id {get;set;}=""; public string Name {get;set;}=""; public string Genre {get;set;}=""; public string Link {get;set;}="";
  public string ImageUrl {get;set;}=""; public int AlbumCount {get;set;}
  public System.Collections.Generic.List<AlbumInfo> Albums {get;set;}=new System.Collections.Generic.List<AlbumInfo>();
 }
 public class AlbumInfo {
  public string Id {get;set;}=""; public string Title {get;set;}=""; public string Artist {get;set;}=""; public string ArtistId {get;set;}="";
  public string Genre {get;set;}=""; public string ReleaseDate {get;set;}=""; public string ArtworkUrl {get;set;}=""; public int TrackCount {get;set;}
 }
 public class SongInfo {
  public string Id {get;set;}=""; public string Title {get;set;}=""; public string Artist {get;set;}=""; public string Album {get;set;}="";
  public string AlbumId {get;set;}=""; public string ArtworkUrl {get;set;}=""; public string Genre {get;set;}="";
  public int TrackNumber {get;set;} public int DiscNumber {get;set;} public int TrackCount {get;set;} public double Duration {get;set;}
 }
 public class ArtistCard : INotifyPropertyChanged {
  string id="",name="",genre="",link="",imageUrl="";int albumCount;BitmapSource image;
  public string Id {get{return id;}set{id=value??"";On();}}
  public string Name {get{return name;}set{name=value??"";On();On(nameof(Initial));}}
  public string Genre {get{return genre;}set{genre=value??"";On();On(nameof(Meta));}}
  public string Link {get{return link;}set{link=value??"";On();}}
  public string ImageUrl {get{return imageUrl;}set{imageUrl=value??"";On();}}
  public int AlbumCount {get{return albumCount;}set{albumCount=value;On();On(nameof(Meta));}}
  public string Initial {get{return string.IsNullOrWhiteSpace(Name)?"A":Name.Trim().Substring(0,1).ToUpperInvariant();}}
  public string Meta {get{return AlbumCount>0?AlbumCount+" "+Russian.Plural(AlbumCount,"альбом","альбома","альбомов")+(string.IsNullOrWhiteSpace(Genre)?"":" · "+Genre):Genre;}}
  [System.Web.Script.Serialization.ScriptIgnore] public BitmapSource Image {get{return image;}set{image=value;On();}}
  public event PropertyChangedEventHandler PropertyChanged;
  void On([CallerMemberName]string name=null){PropertyChanged?.Invoke(this,new PropertyChangedEventArgs(name));}
 }
 public class AlbumCard : INotifyPropertyChanged {
  string id="",title="",artist="",artistId="",genre="",releaseDate="",artworkUrl="";int trackCount;BitmapSource image;
  public string Id {get{return id;}set{id=value??"";On();}}
  public string Title {get{return title;}set{title=value??"";On();}}
  public string Artist {get{return artist;}set{artist=value??"";On();}}
  public string ArtistId {get{return artistId;}set{artistId=value??"";On();}}
  public string Genre {get{return genre;}set{genre=value??"";On();}}
  public string ReleaseDate {get{return releaseDate;}set{releaseDate=value??"";On();On(nameof(Year));On(nameof(Meta));}}
  public string ArtworkUrl {get{return artworkUrl;}set{artworkUrl=value??"";On();}}
  public int TrackCount {get{return trackCount;}set{trackCount=value;On();On(nameof(Meta));}}
  public string Year {get{return ReleaseDate.Length>=4?ReleaseDate.Substring(0,4):"";}}
  public string Meta {get{return (Year.Length>0?Year+" · ":"")+TrackCount+" "+Russian.Plural(TrackCount,"трек","трека","треков");}}
  [System.Web.Script.Serialization.ScriptIgnore] public BitmapSource Image {get{return image;}set{image=value;On();}}
  public event PropertyChangedEventHandler PropertyChanged;
  void On([CallerMemberName]string name=null){PropertyChanged?.Invoke(this,new PropertyChangedEventArgs(name));}
 }
 public static class Russian {
  public static string Plural(int n,string one,string few,string many){int m100=n%100,m10=n%10;if(m100>=11&&m100<=14)return many;if(m10==1)return one;if(m10>=2&&m10<=4)return few;return many;}
 }
}
