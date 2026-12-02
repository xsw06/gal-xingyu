using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
public static class Fixture {
 [STAThread]public static void Main(string[] args){
  if(args[0]=="sleep"){Thread.Sleep(Int32.Parse(args[1]));return;}
  string child=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"真实游戏 子进程.exe");
  if(args[0]=="handoff"){Process.Start(new ProcessStartInfo(child,"sleep 5200"){UseShellExecute=false,CreateNoWindow=true});return;}
  if(args[0]=="siblings"){Process.Start(new ProcessStartInfo(child,"sleep 3000"){UseShellExecute=false,CreateNoWindow=true});Process.Start(new ProcessStartInfo(child,"sleep 5200"){UseShellExecute=false,CreateNoWindow=true});return;}
 }
}
