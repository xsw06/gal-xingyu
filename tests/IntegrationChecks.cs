using System;
using System.IO;
using System.Text;
using System.Diagnostics;
public static class IntegrationChecks {
 [STAThread] public static int Main() {
  string home=AppDomain.CurrentDomain.BaseDirectory;
  string dir=Path.Combine(home,"测试路径 [验证] 含空格");Directory.CreateDirectory(dir);
  string probe=Path.Combine(dir,"模拟游戏 启动.exe");File.Copy(Path.Combine(home,"Probe.exe"),probe,true);
  string output=Path.Combine(dir,"启动结果.txt");
  var game=new Game{Exe=probe,WorkingDir=dir,Arguments="\""+output+"\" 中文参数 \"argument with spaces\""};
  var p=Process.Start(Store.LaunchInfo(game));if(p==null||!p.WaitForExit(15000))throw new Exception("Launch timeout");
  var lines=File.ReadAllLines(output,Encoding.UTF8);
  if(lines.Length!=3||!String.Equals(lines[0],dir,StringComparison.OrdinalIgnoreCase)||lines[1]!="中文参数"||lines[2]!="argument with spaces")throw new Exception("Launch argument or working-directory mismatch");
  bool blocked=false;try{Store.LaunchInfo(new Game{Exe=Path.Combine(dir,"不存在.exe")});}catch(FileNotFoundException){blocked=true;}if(!blocked)throw new Exception("Missing executable not detected");
  blocked=false;try{Store.LaunchInfo(new Game{Exe=probe,WorkingDir=Path.Combine(dir,"不存在目录")});}catch(DirectoryNotFoundException){blocked=true;}if(!blocked)throw new Exception("Missing working directory not detected");
  string oldHome=Store.Home;Store.Home=dir;Store.AtomicWrite("保存验证.json","初始内容");Store.AtomicWrite("保存验证.json","更新内容");if(File.ReadAllText(Path.Combine(dir,"保存验证.json"),Encoding.UTF8)!="更新内容"||File.ReadAllText(Path.Combine(dir,"保存验证.json.bak"),Encoding.UTF8)!="初始内容")throw new Exception("Atomic save or backup mismatch");Store.Home=oldHome;
  File.WriteAllText(Path.Combine(home,"integration-checks.txt"),"Real process launch: PASS\r\nUnicode and spaced executable path: PASS\r\nWorking directory: PASS\r\nUnicode and spaced arguments: PASS\r\nMissing executable / directory handling: PASS\r\nAtomic settings save / backup: PASS\r\n",Encoding.UTF8);return 0;
 }
}
