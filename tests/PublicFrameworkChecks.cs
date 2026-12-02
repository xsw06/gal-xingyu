using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Markup;

public static class PublicFrameworkChecks {
 static void Assert(bool ok,string text){if(!ok)throw new Exception(text);Console.WriteLine("PASS: "+text);}
 static IEnumerable<T> All<T>(DependencyObject node) where T:DependencyObject {
  if(node is T)yield return (T)node;
  for(int n=0;n<VisualTreeHelper.GetChildrenCount(node);n++)foreach(var item in All<T>(VisualTreeHelper.GetChild(node,n)))yield return item;
 }
 [STAThread]public static int Main(string[] args){
  var original=Store.Home;GlassWindow window=null;Application app=null;
  string temp=Path.Combine(Path.GetTempPath(),"GalPublicChecks-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(temp);
  try {
   Store.Home=temp;File.WriteAllText(Path.Combine(temp,"games.json"),"[]");
   Store.Load();Wallpapers.Settings=new AppearanceSettings{Mode="custom",CustomFile=Path.GetFullPath(args[0])};Sessions.Refresh();
   app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
   using(var stream=typeof(GlassWindow).Assembly.GetManifestResourceStream("GlassStyles.xaml"))app.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Load(stream));
   window=new GlassWindow(true){ShowInTaskbar=false,ShowActivated=false,Opacity=0};window.Show();window.UpdateLayout();
   Assert(!All<TextBlock>(window).Any(t=>t.Text.Contains("人物图鉴")||t.Text.Contains("心动收藏")),"Public navigation contains only launcher functions");
   Assert(typeof(GlassWindow).Assembly.GetType("ProfileCharacter")==null,"Character-profile module is excluded from public executable");
   Assert(All<TextBlock>(window).Any(t=>t.Text.Contains("添加游戏")),"Empty library explains how to add a game");
   var game=new Game{Id="demo",Title="示例游戏",Exe=System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName,WorkingDir=temp,Description="用于验证框架的原创示例。",Tags="示例"};
   Store.Games.Add(game);Store.SaveGames();
   var reload=typeof(GlassWindow).GetMethod("Reload",BindingFlags.Instance|BindingFlags.NonPublic);reload.Invoke(window,null);window.UpdateLayout();
   Assert(All<LibraryCard>(window).Count()==1,"Added local game appears after refresh");
   var card=All<LibraryCard>(window).Single();int launches=0;window.LaunchTestOverride=g=>launches++;
   card.DispatchClick(1);Assert(launches==0,"Single click selects without launching");
   Assert(!All<Button>(window).Any(b=>(b.Content as string??"").Contains("人物档案")),"Game detail has no character-profile entry");
   card.DispatchClick(2);Assert(launches==1,"Double click dispatches one game launch");window.LaunchTestOverride=null;
   var log=new List<string>();window.CheckImprovements(log);foreach(var line in log)Console.WriteLine("PASS: "+line);
   Assert(!File.Exists(Path.Combine(temp,"character-preferences.json")),"Framework does not create character collection data");
   return 0;
  }catch(Exception e){while(e is TargetInvocationException&&e.InnerException!=null)e=e.InnerException;Console.Error.WriteLine(e);return 1;}
  finally{if(window!=null)window.Close();if(app!=null)app.Shutdown();Store.Home=original;}
 }
}
