using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Threading;
using System.Management;
using System.Globalization;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Windows.Forms;
using System.Drawing;

public class PlaySession {
    public string Id {get;set;} public string GameId {get;set;} public string Title {get;set;}
    public string StartedUtc {get;set;} public string EndedUtc {get;set;} public string UpdatedUtc {get;set;}
    public string Status {get;set;} public double TrackedSeconds {get;set;} public bool LaunchSucceeded {get;set;}
    public int MonitorPid {get;set;} public string MonitorStartedUtc {get;set;} public int RootPid {get;set;}
    public string Error {get;set;}
}
public class PlaySummary {
    public double TotalSeconds; public double LastSessionSeconds; public int Count; public string LastStartedUtc;
    public string LastEndedUtc; public bool Running; public bool Starting; public string LastError;
    public string LastSessionId;
}
public static class Sessions {
    public static List<PlaySession> Records=new List<PlaySession>();
    public static Dictionary<string,PlaySummary> Summaries=new Dictionary<string,PlaySummary>();
    public static string Folder {get{return Path.Combine(Store.Home,"play-history");}}
    public static string Iso(DateTime d){return d.ToUniversalTime().ToString("o");}
    public static DateTime Date(string v) {DateTime d;return DateTime.TryParse(v,CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out d)?d.ToUniversalTime():DateTime.MinValue;}
    public static string Key {get{using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(Path.GetFullPath(Store.Home).ToLowerInvariant()))).Replace("-","").Substring(0,20);}}
    public static bool MonitorAlive(PlaySession session) {
        try{using(var p=Process.GetProcessById(session.MonitorPid))return !p.HasExited&&Math.Abs((p.StartTime.ToUniversalTime()-Date(session.MonitorStartedUtc)).TotalMilliseconds)<10;}catch{return false;}
    }
    public static void Write(PlaySession session) {
        Directory.CreateDirectory(Folder);string target=Path.Combine(Folder,session.Id+".json"),tmp=target+".tmp";
        File.WriteAllText(tmp,Store.Json.Serialize(session),new UTF8Encoding(true));
        if(File.Exists(target))File.Replace(tmp,target,null);else File.Move(tmp,target);
    }
    public static PlaySession Read(string id) {
        Guid parsed;if(!Guid.TryParseExact(id,"N",out parsed))throw new ArgumentException("Invalid session identifier");
        return Store.Json.Deserialize<PlaySession>(File.ReadAllText(Path.Combine(Folder,id+".json"),Encoding.UTF8));
    }
    public static void Refresh() {
        var records=new List<PlaySession>();
        if(Directory.Exists(Folder))foreach(var path in Directory.GetFiles(Folder,"*.json"))try {
            var s=Store.Json.Deserialize<PlaySession>(File.ReadAllText(path,Encoding.UTF8));if(s==null||String.IsNullOrEmpty(s.GameId)||String.IsNullOrEmpty(s.Id))continue;
            double age=(DateTime.UtcNow-Date(s.UpdatedUtc)).TotalSeconds;
            if((s.Status=="Running"&&age>10||s.Status=="Starting"&&age>30)&&!MonitorAlive(s)) {
                s.Status="Interrupted";s.EndedUtc=s.UpdatedUtc;s.Error="记录进程已结束，保留最后保存的时长。";
                // The worker owns its record. Reconcile abandoned records only after its identity is gone.
                Write(s);
            }
            records.Add(s);
        }catch{ /* A damaged record never prevents the library from opening. */ }
        Records=records;Summaries=Summarize(records);
    }
    public static Dictionary<string,PlaySummary> Summarize(IEnumerable<PlaySession> records) {
        var result=new Dictionary<string,PlaySummary>();
        foreach(var s in records.OrderBy(x=>Date(x.StartedUtc))) {
            PlaySummary sum;if(!result.TryGetValue(s.GameId,out sum)){sum=new PlaySummary();result[s.GameId]=sum;}
            if(s.LaunchSucceeded){sum.TotalSeconds+=Math.Max(0,s.TrackedSeconds);sum.Count++;sum.LastSessionSeconds=Math.Max(0,s.TrackedSeconds);sum.LastStartedUtc=s.StartedUtc;sum.LastEndedUtc=s.EndedUtc;sum.LastSessionId=s.Id;}
            if(s.Status=="Starting")sum.Starting=true;if(s.Status=="Running")sum.Running=true;
            if(s.Status=="Failed")sum.LastError=s.Error;else if(s.LaunchSucceeded)sum.LastError=null;
        }
        return result;
    }
    public static PlaySummary For(Game game) {
        PlaySummary found;var p=Store.Pref(game);if(!Summaries.TryGetValue(game.Id,out found))found=new PlaySummary();
        return new PlaySummary {TotalSeconds=found.TotalSeconds,LastSessionSeconds=found.LastSessionSeconds,Count=p.LaunchCount+found.Count,LastStartedUtc=Date(p.LastPlayed)>Date(found.LastStartedUtc)?p.LastPlayed:found.LastStartedUtc,LastEndedUtc=found.LastEndedUtc,Running=found.Running,Starting=found.Starting,LastError=found.LastError,LastSessionId=found.LastSessionId};
    }
    public static string Duration(double seconds) {
        long n=(long)Math.Max(0,Math.Floor(seconds));if(n<60)return n+" 秒";if(n<3600)return (n/60)+" 分 "+(n%60)+" 秒";return (n/3600)+" 小时 "+((n%3600)/60)+" 分";
    }
    public static string LocalDate(string value,bool compact=false) {var d=Date(value);return d==DateTime.MinValue?"—":d.ToLocalTime().ToString(compact?"MM-dd HH:mm":"yyyy-MM-dd HH:mm:ss");}
    public static PlaySession Begin(Game game) {
        Store.LaunchInfo(game);Refresh();var current=For(game);if(current.Running||current.Starting)throw new InvalidOperationException("这部游戏已经在运行或启动中，正在继续记录时长。");
        var session=new PlaySession {Id=Guid.NewGuid().ToString("N"),GameId=game.Id,Title=game.Title,StartedUtc=Iso(DateTime.UtcNow),UpdatedUtc=Iso(DateTime.UtcNow),Status="Starting"};Write(session);
        try {
            var info=new ProcessStartInfo {FileName=Application.ExecutablePath,Arguments="--track "+session.Id,WorkingDirectory=Store.Home,UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden};
            using(var worker=Process.Start(info)){if(worker==null)throw new Exception("无法启动时长记录程序。");}
        }catch(Exception ex){session.Status="Failed";session.Error=ex.Message;session.UpdatedUtc=Iso(DateTime.UtcNow);Write(session);throw;}
        Refresh();return session;
    }
}
public class ProcessInfo {
    public int Pid,Parent;public string Path,Name;public DateTime Started;
    public string Identity {get{return Pid+":"+Started.Ticks;}}
}
public static class GameMonitor {
    static bool SameTime(DateTime a,DateTime b){return Math.Abs((a-b).TotalMilliseconds)<10;}
    public static List<ProcessInfo> Snapshot() {
        var list=new List<ProcessInfo>();
        using(var query=new ManagementObjectSearcher("SELECT ProcessId, ParentProcessId, ExecutablePath, Name, CreationDate FROM Win32_Process"))
        using(var results=query.Get())foreach(ManagementObject row in results)using(row) {
            DateTime started=DateTime.MinValue;try{if(row["CreationDate"]!=null)started=ManagementDateTimeConverter.ToDateTime(row["CreationDate"].ToString()).ToUniversalTime();}catch{}
            list.Add(new ProcessInfo{Pid=Convert.ToInt32(row["ProcessId"]),Parent=Convert.ToInt32(row["ParentProcessId"]),Path=row["ExecutablePath"] as string,Name=row["Name"] as string,Started=started});
        }
        return list;
    }
    public static List<ProcessInfo> FallbackSnapshot() {
        var list=new List<ProcessInfo>();foreach(var p in Process.GetProcesses())using(p)try{list.Add(new ProcessInfo{Pid=p.Id,Parent=-1,Path=p.MainModule.FileName,Name=p.ProcessName+".exe",Started=p.StartTime.ToUniversalTime()});}catch{}return list;
    }
    static bool Helper(string name) {string n=(name??"").ToLowerInvariant();return n.Contains("crash")||n.StartsWith("nnnconfig")||n=="configure.exe"||n=="config.exe"||n=="opensavefolder.exe"||n=="resetconfig.exe"||n=="werfault.exe"||n=="conhost.exe"||n=="wermgr.exe"||n=="rundll32.exe"||n=="cmd.exe"||n=="explorer.exe";}
    public static List<ProcessInfo> FindActive(List<ProcessInfo> processes,Dictionary<int,DateTime> known,string folder,DateTime startUtc,int rootId) {
        string boundary=Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
        var byPid=processes.GroupBy(p=>p.Pid).ToDictionary(p=>p.Key,p=>p.First());
        bool changed;
        do {
            changed=false;foreach(var p in processes) {
                if(p.Started<startUtc.AddSeconds(-1)||p.Pid!=rootId&&Helper(p.Name))continue;
                DateTime seen;if(known.TryGetValue(p.Pid,out seen)&&SameTime(seen,p.Started))continue;
                bool inside=!String.IsNullOrEmpty(p.Path)&&p.Path.StartsWith(boundary,StringComparison.OrdinalIgnoreCase);
                DateTime parentStart;bool child=known.TryGetValue(p.Parent,out parentStart)&&p.Started>=parentStart;
                ProcessInfo parent;if(child&&byPid.TryGetValue(p.Parent,out parent)&&!SameTime(parent.Started,parentStart))child=false;
                if(inside||child){known[p.Pid]=p.Started;changed=true;}
            }
        }while(changed);
        return processes.Where(p=>{DateTime created;return known.TryGetValue(p.Pid,out created)&&SameTime(created,p.Started)&&(p.Pid==rootId||!Helper(p.Name));}).ToList();
    }
    public static void Run(string id) {
        var session=Sessions.Read(id);Process root=null;var clock=new Stopwatch();double lastActive=0;DateTime lastSeenUtc=DateTime.UtcNow;
        using(var gate=new Mutex(false,"Local\\GalStarIsland.Game."+Sessions.Key+"."+session.GameId)) {
            bool owned=false;try {
                try{owned=gate.WaitOne(0);}catch(AbandonedMutexException){owned=true;}
                if(!owned){session.Status="Failed";session.Error="此游戏已经在运行，本次没有重复启动。";return;}
                Game game=Store.Games.FirstOrDefault(g=>g.Id==session.GameId);if(game==null)throw new Exception("游戏已不在清单中。");
                using(var self=Process.GetCurrentProcess()){session.MonitorPid=self.Id;session.MonitorStartedUtc=Sessions.Iso(self.StartTime.ToUniversalTime());}
                session.StartedUtc=Sessions.Iso(DateTime.UtcNow);session.UpdatedUtc=session.StartedUtc;Sessions.Write(session);
                root=Process.Start(Store.LaunchInfo(game));if(root==null)throw new Exception("Windows 没有返回可跟踪的新进程；此次无法记录时长。");
                DateTime started=Sessions.Date(session.StartedUtc);DateTime rootStarted=started;try{rootStarted=root.StartTime.ToUniversalTime();}catch{}
                session.RootPid=root.Id;session.Status="Running";session.LaunchSucceeded=true;clock.Start();Sessions.Write(session);
                var known=new Dictionary<int,DateTime>();known[root.Id]=rootStarted;
                int missing=0;bool observed=false;
                while(true) {
                    List<ProcessInfo> processes;try{processes=Snapshot();}catch{processes=FallbackSnapshot();}
                    var active=FindActive(processes,known,game.WorkingDir,started,root.Id);
                    bool rootAlive=false;try{rootAlive=!root.HasExited;}catch{}
                    if(active.Count>0||rootAlive){observed=true;missing=0;lastActive=clock.Elapsed.TotalSeconds;lastSeenUtc=DateTime.UtcNow;}
                    else {
                        missing++;
                        try{if(root.HasExited){double rootSeconds=Math.Max(0,(root.ExitTime.ToUniversalTime()-rootStarted).TotalSeconds);if(rootSeconds>lastActive){lastActive=rootSeconds;lastSeenUtc=root.ExitTime.ToUniversalTime();}}}catch{}
                    }
                    session.TrackedSeconds=lastActive;session.UpdatedUtc=Sessions.Iso(DateTime.UtcNow);Sessions.Write(session);
                    if(missing>=(observed?3:8))break;
                    Thread.Sleep(1000);
                }
                session.Status="Finished";session.EndedUtc=Sessions.Iso(lastSeenUtc);
            }catch(Exception ex) {
                session.Error=ex.Message;session.Status=session.LaunchSucceeded?"Interrupted":"Failed";
                session.EndedUtc=Sessions.Iso(lastSeenUtc);
            }finally {
                session.TrackedSeconds=Math.Max(session.TrackedSeconds,lastActive);session.UpdatedUtc=Sessions.Iso(DateTime.UtcNow);Sessions.Write(session);
                if(root!=null)root.Dispose();if(owned)gate.ReleaseMutex();
            }
        }
    }
}
public class HistoryForm : Form {
    string gameId;DataGridView table;System.Windows.Forms.Timer timer;
    public HistoryForm(Game game=null) {
        gameId=game==null?null:game.Id;Text=game==null?"游玩记录":game.Title+" · 游玩记录";BackColor=Theme.Bg;ForeColor=Theme.Text;Font=Theme.Font(9);ClientSize=new Size(1040,560);MinimumSize=new Size(900,420);StartPosition=FormStartPosition.CenterParent;
        var foot=new Label{Text="  仅记录由此启动器启动的游戏，包含暂停与挂机。关闭启动器后继续计时，旧版游玩时长无法补算。",ForeColor=Theme.Muted,Dock=DockStyle.Bottom,Height=44,TextAlign=ContentAlignment.MiddleLeft};Controls.Add(foot);
        table=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,AllowUserToResizeRows=false,RowHeadersVisible=false,BackgroundColor=Theme.Bg,BorderStyle=BorderStyle.None,SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,EnableHeadersVisualStyles=false};
        table.DefaultCellStyle.BackColor=Theme.Panel;table.DefaultCellStyle.ForeColor=Theme.Text;table.DefaultCellStyle.SelectionBackColor=Color.FromArgb(66,56,100);table.DefaultCellStyle.SelectionForeColor=Theme.Text;table.DefaultCellStyle.Padding=new Padding(6);table.ColumnHeadersDefaultCellStyle.BackColor=Theme.Card;table.ColumnHeadersDefaultCellStyle.ForeColor=Theme.Accent;table.ColumnHeadersHeight=42;table.RowTemplate.Height=38;table.GridColor=Theme.Card;
        table.Columns.Add("game","游戏");table.Columns.Add("start","启动时间");table.Columns.Add("end","结束时间");table.Columns.Add("duration","本次时长");table.Columns.Add("status","状态");table.Columns[0].FillWeight=160;table.Columns[1].FillWeight=125;table.Columns[2].FillWeight=125;table.Columns[3].FillWeight=85;table.Columns[4].FillWeight=75;
        Controls.Add(table);table.BringToFront();Reload();timer=new System.Windows.Forms.Timer{Interval=2000};timer.Tick+=(s,e)=>Reload();timer.Start();
    }
    void Reload(){Sessions.Refresh();table.Rows.Clear();foreach(var r in Sessions.Records.Where(x=>gameId==null||x.GameId==gameId).OrderByDescending(x=>Sessions.Date(x.StartedUtc))){string state=r.Status=="Running"?"正在游玩":r.Status=="Starting"?"正在启动":r.Status=="Finished"?"已结束":r.Status=="Interrupted"?"记录中断":"启动失败";int row=table.Rows.Add(r.Title,Sessions.LocalDate(r.StartedUtc),r.Status=="Running"?"进行中":Sessions.LocalDate(r.EndedUtc),Sessions.Duration(r.TrackedSeconds),state);table.Rows[row].Cells[4].ToolTipText=r.Error??"";}}
    protected override void Dispose(bool disposing){if(disposing&&timer!=null)timer.Dispose();base.Dispose(disposing);}
}
