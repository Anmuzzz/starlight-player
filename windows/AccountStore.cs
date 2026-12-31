using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace Starlight {
 public static class AccountStore {
  static readonly JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=32000000};
  public static AccountsIndex LoadIndex(){
   AppPaths.Ensure();
   if(File.Exists(AppPaths.AccountsIndex)){
    try{var index=json.Deserialize<AccountsIndex>(File.ReadAllText(AppPaths.AccountsIndex));if(index!=null&&index.Accounts!=null&&index.Accounts.Count>0){if(string.IsNullOrWhiteSpace(index.ActiveId)||!index.Accounts.Any(a=>a.Id==index.ActiveId))index.ActiveId=index.Accounts[0].Id;return index;}}catch{}
   }
   var first=new AccountsIndex{ActiveId="main"};first.Accounts.Add(new AccountInfo{Id="main",Name="Мой профиль",CreatedAt=DateTime.Now.ToString("yyyy-MM-dd HH:mm")});
   Directory.CreateDirectory(AppPaths.AccountDir("main"));
   if(File.Exists(AppPaths.StateFile))File.Copy(AppPaths.StateFile,AppPaths.AccountStateFile("main"),true);
   SaveIndex(first);return first;
  }
  public static void SaveIndex(AccountsIndex index){
   AppPaths.Ensure();string temp=AppPaths.AccountsIndex+".tmp";File.WriteAllText(temp,json.Serialize(index),new System.Text.UTF8Encoding(false));
   if(File.Exists(AppPaths.AccountsIndex))File.Replace(temp,AppPaths.AccountsIndex,null);else File.Move(temp,AppPaths.AccountsIndex);
  }
  public static AppState ReadState(string id){
   string file=AppPaths.AccountStateFile(id);if(!File.Exists(file))return null;
   try{return json.Deserialize<AppState>(File.ReadAllText(file));}catch{return null;}
  }
  public static AccountView BuildView(AccountInfo info,string activeId){
   var view=new AccountView{Id=info.Id,Name=info.Name,IsActive=info.Id==activeId};
   var state=ReadState(info.Id);
   if(state!=null){int tracks=state.Tracks?.Count??0;int favs=0;if(state.Playlists!=null&&state.Playlists.ContainsKey("♥ Любимые"))favs=state.Playlists["♥ Любимые"].Count;double seconds=state.Stats?.Days?.Values.Sum()??0;view.Summary=tracks+" "+Russian.Plural(tracks,"трек","трека","треков")+" · "+favs+" в избранном"+(seconds>=60?" · "+TimeText.LongSpan(seconds):"");}
   else view.Summary="Новый аккаунт";
   return view;
  }
 }
}
