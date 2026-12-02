using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections;
using System.Collections.Generic;
using System.Management;
using Microsoft.Win32;

public class AppearanceSettings {
 public string Mode {get;set;} public string Monitor {get;set;} public string CustomFile {get;set;} public string EngineConfig {get;set;}
 public bool SidebarCollapsed {get;set;} public bool DetailsCollapsed {get;set;} public bool AutoMinimize {get;set;} public bool RestoreAfterExit {get;set;} public string LibrarySort {get;set;}
 public bool Motion {get;set;} public double Tint {get;set;} public double Blur {get;set;} public double Dim {get;set;}
 public bool LibraryOnly {get;set;}
 public AppearanceSettings(){AutoMinimize=true;RestoreAfterExit=true;LibrarySort="default";Mode="custom";CustomFile="assets/background.png";Monitor="Monitor0";Motion=true;Tint=.64;Blur=20;Dim=.22;}
}
public class WallpaperChoice {
 public string Key,Title,File,Preview,Kind;
 public bool IsVideo {get{return Kind=="video";}}
}
public static class Wallpapers {
 public static AppearanceSettings Settings=new AppearanceSettings();
 public static List<WallpaperChoice> Choices=new List<WallpaperChoice>();
 public static List<WallpaperChoice> Library=new List<WallpaperChoice>();
 public static void Load(){try{Settings=Store.Json.Deserialize<AppearanceSettings>(System.IO.File.ReadAllText(Path.Combine(Store.Home,"appearance.json"),Encoding.UTF8));}catch{Settings=new AppearanceSettings();}if(Settings==null)Settings=new AppearanceSettings();Settings.Tint=Math.Max(.30,Math.Min(.88,Settings.Tint));Settings.Blur=Math.Max(0,Math.Min(32,Settings.Blur));Settings.Dim=Math.Max(0,Math.Min(.65,Settings.Dim));Refresh();}
 public static void Save(){Store.AtomicWrite("appearance.json",Store.Json.Serialize(Settings));}
 static Dictionary<string,object> Object(object obj){return obj as Dictionary<string,object>;}
 static object Get(object obj,string key){var d=Object(obj);object v;return d!=null&&d.TryGetValue(key,out v)?v:null;}
 static string Str(object obj,string key){var value=Get(obj,key);return value==null?"":value.ToString();}
 public static string FindConfig(){
  if(!String.IsNullOrEmpty(Settings.EngineConfig)&&System.IO.File.Exists(Settings.EngineConfig))return Settings.EngineConfig;
  var roots=new List<string>();
  try{using(var key=Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam")){string path=key==null?null:key.GetValue("SteamPath") as string;if(path!=null){roots.Add(Path.Combine(path,"steamapps","common","wallpaper_engine"));string vdf=Path.Combine(path,"steamapps","libraryfolders.vdf");if(System.IO.File.Exists(vdf))foreach(System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(System.IO.File.ReadAllText(vdf),"\"path\"\\s+\"([^\"]+)\""))roots.Add(Path.Combine(m.Groups[1].Value.Replace("\\\\","\\"),"steamapps","common","wallpaper_engine"));}}}catch{}
  foreach(string root in roots.Distinct(StringComparer.OrdinalIgnoreCase)){string path=Path.Combine(root,"config.json");if(System.IO.File.Exists(path)){Settings.EngineConfig=path;return path;}}
  if(System.Diagnostics.Process.GetProcessesByName("wallpaper32").Length>0||System.Diagnostics.Process.GetProcessesByName("wallpaper64").Length>0){
   try{using(var query=new ManagementObjectSearcher("SELECT ExecutablePath FROM Win32_Process WHERE Name='wallpaper32.exe' OR Name='wallpaper64.exe'"))using(var result=query.Get())foreach(ManagementObject p in result)using(p){string file=p["ExecutablePath"] as string;if(!String.IsNullOrEmpty(file)){string path=Path.Combine(Path.GetDirectoryName(file),"config.json");if(System.IO.File.Exists(path)){Settings.EngineConfig=path;return path;}}}}catch{}
  }
  return null;
 }
 public static WallpaperChoice FromFile(string file,string key=null){
  var c=new WallpaperChoice{Key=key??"custom",File=file,Title=Path.GetFileNameWithoutExtension(file),Kind="image",Preview=file};
  string folder=Path.GetDirectoryName(file),project=Path.Combine(folder,"project.json");
  try{if(System.IO.File.Exists(project)){var doc=Store.Json.DeserializeObject(System.IO.File.ReadAllText(project,Encoding.UTF8));string title=Str(doc,"title"),preview=Str(doc,"preview");if(title.Length>0)c.Title=title;if(preview.Length>0&&System.IO.File.Exists(Path.Combine(folder,preview)))c.Preview=Path.Combine(folder,preview);if(Path.GetFileName(file).Equals("project.json",StringComparison.OrdinalIgnoreCase))c.File=Path.Combine(folder,Str(doc,"file"));}}catch{}
  string ext=Path.GetExtension(c.File).ToLowerInvariant();if(new[]{".mp4",".wmv",".avi",".mov",".m4v"}.Contains(ext))c.Kind="video";else if(ext==".pkg"||ext==".html"||ext==".json")c.Kind="preview";
  if(c.IsVideo&&c.Preview==c.File)c.Preview="";if(c.Kind=="preview"&&c.Preview==c.File)c.Preview="";return c;
 }
 public static void Refresh(){
  var choices=new List<WallpaperChoice>();string config=Settings.LibraryOnly?null:FindConfig();
  try{if(config!=null){var root=Object(Store.Json.DeserializeObject(System.IO.File.ReadAllText(config,Encoding.UTF8)));if(root!=null)foreach(var user in root.Values){var general=Get(user,"general");var selected=Object(Get(Get(general,"wallpaperconfig"),"selectedwallpapers"));if(selected==null)continue;foreach(var pair in selected.OrderBy(x=>x.Key)){string file=Str(pair.Value,"file");if(file.Length>0&&System.IO.File.Exists(file))choices.Add(FromFile(file,pair.Key));}if(choices.Count>0)break;}}}catch{}
  Choices=choices;
  try{Library=(Store.Json.Deserialize<List<WallpaperChoice>>(System.IO.File.ReadAllText(Path.Combine(Store.Home,"wallpaper-library.json"),Encoding.UTF8))??new List<WallpaperChoice>()).Where(c=>!String.IsNullOrEmpty(c.Key)&&System.IO.File.Exists(c.File)).ToList();}catch{Library=new List<WallpaperChoice>();}
 }
 public static WallpaperChoice Current(){
  if(Settings.Mode=="library"){var selected=Library.FirstOrDefault(c=>c.Key==Settings.Monitor);if(selected!=null)return selected;if(!String.IsNullOrEmpty(Settings.CustomFile)&&System.IO.File.Exists(Store.PathOf(Settings.CustomFile)))return FromFile(Store.PathOf(Settings.CustomFile),"library");}
  if(Settings.Mode=="custom"&&!String.IsNullOrEmpty(Settings.CustomFile)&&System.IO.File.Exists(Store.PathOf(Settings.CustomFile)))return FromFile(Store.PathOf(Settings.CustomFile));
  var current=Choices.FirstOrDefault(x=>x.Key==Settings.Monitor)??Choices.FirstOrDefault();if(current!=null)return current;
  try{using(var key=Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop")){string path=key==null?null:key.GetValue("WallPaper") as string;if(path!=null&&System.IO.File.Exists(path))return FromFile(path,"desktop");}}catch{}
  string fallback=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),@"Microsoft\Windows\Themes\TranscodedWallpaper");return System.IO.File.Exists(fallback)?new WallpaperChoice{Key="desktop",File=fallback,Preview=fallback,Title="当前桌面壁纸",Kind="image"}:null;
 }
}
