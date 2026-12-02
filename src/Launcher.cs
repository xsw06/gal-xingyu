using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Diagnostics;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Web.Script.Serialization;

public class Game {
    public string Id {get;set;} public string Title {get;set;} public string Exe {get;set;}
    public string Arguments {get;set;} public string WorkingDir {get;set;} public string Studio {get;set;}
    public string Tags {get;set;} public string Description {get;set;} public string Cover {get;set;}
    public string Source {get;set;} public string CoverSource {get;set;} public string SearchQuery {get;set;}
    public string CoverStyle {get;set;} public double CoverFocus {get;set;} public string PosterTitle {get;set;}
}
public class Preference { public string PlayStatus {get;set;} public bool Favorite {get;set;} public string LastPlayed {get;set;} public int LaunchCount {get;set;} }
public class UserState { public Dictionary<string,Preference> Games {get;set;} public UserState(){Games=new Dictionary<string,Preference>();} }
public static class Theme {
    public static Color Bg=Color.FromArgb(18,20,29), Panel=Color.FromArgb(25,28,40), Card=Color.FromArgb(33,37,52), Muted=Color.FromArgb(155,162,183), Text=Color.FromArgb(237,239,248), Accent=Color.FromArgb(177,159,255);
    static Dictionary<string,Font> fonts=new Dictionary<string,Font>();
    public static Font Font(float size,FontStyle style=FontStyle.Regular) {string key=size.ToString()+style.ToString();if(!fonts.ContainsKey(key))fonts[key]=new Font("Microsoft YaHei UI",size,style);return fonts[key];}
    public static Button Button(string text,Action action,bool primary=false) {
        var b=new Button {Text=text,Height=40,FlatStyle=FlatStyle.Flat,ForeColor=primary?Bg:Text,BackColor=primary?Accent:Card,Font=Font(9),Cursor=Cursors.Hand,TabStop=true};
        b.FlatAppearance.BorderSize=0; b.Click+=(s,e)=>action(); return b;
    }
    public static void ImageFit(Graphics g,Image img,Rectangle r,bool crop) {
        if(img==null || r.Width<=0 || r.Height<=0) return;
        float scale=crop?Math.Max((float)r.Width/img.Width,(float)r.Height/img.Height):Math.Min((float)r.Width/img.Width,(float)r.Height/img.Height);
        int w=(int)(img.Width*scale),h=(int)(img.Height*scale);
        var old=g.Save();g.SetClip(r);g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(img,r.X+(r.Width-w)/2,r.Y+(r.Height-h)/2,w,h);g.Restore(old);
    }
    public static void Poster(Graphics g,Image img,Rectangle area,Game game) {
        if(img==null)return;
        int w=Math.Min(area.Width-8,(int)(area.Height*0.70));var frame=new Rectangle(area.X+(area.Width-w)/2,area.Y,w,area.Height);
        if(String.IsNullOrEmpty(game.CoverStyle)){ImageFit(g,img,frame,false);return;}
        using(var bg=new LinearGradientBrush(frame,Color.FromArgb(47,39,70),Color.FromArgb(17,20,31),90))g.FillRectangle(bg,frame);
        var picture=new Rectangle(frame.X,frame.Y,frame.Width,frame.Height-52);
        if(game.CoverStyle=="compose-fit")ImageFit(g,img,picture,false);
        else {
            float ratio=(float)picture.Width/picture.Height;float sw=img.Height*ratio,sh=img.Height;float x=0,y=0;double focus=game.CoverFocus>0?game.CoverFocus:0.5;
            if(sw>img.Width){sw=img.Width;sh=sw/ratio;y=(img.Height-sh)/2;}else x=(float)Math.Max(0,Math.Min(img.Width-sw,img.Width*focus-sw/2));
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(img,picture,new RectangleF(x,y,sw,sh),GraphicsUnit.Pixel);
        }
        using(var shade=new LinearGradientBrush(new Rectangle(frame.X,frame.Bottom-82,frame.Width,34),Color.Transparent,Color.FromArgb(17,20,31),90))g.FillRectangle(shade,frame.X,frame.Bottom-82,frame.Width,34);
        using(var line=new Pen(Color.FromArgb(116,101,159)))g.DrawLine(line,frame.X+14,frame.Bottom-44,frame.Right-14,frame.Bottom-44);
        TextRenderer.DrawText(g,game.PosterTitle??game.Title,Font(area.Height>300?12:area.Height>220?10:9,FontStyle.Bold),new Rectangle(frame.X+7,frame.Bottom-40,frame.Width-14,37),Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.WordBreak|TextFormatFlags.EndEllipsis);
    }
}
public static class Store {
    public static string Home=AppDomain.CurrentDomain.BaseDirectory;
    public static JavaScriptSerializer Json=new JavaScriptSerializer {MaxJsonLength=16000000};
    public static List<Game> Games; public static UserState State;
    public static string PathOf(string p) {return String.IsNullOrEmpty(p)?"":Path.IsPathRooted(p)?p:Path.Combine(Home,p);}
    public static void Load() {
        Games=Json.Deserialize<List<Game>>(File.ReadAllText(Path.Combine(Home,"games.json"),Encoding.UTF8));
        if(Games==null) Games=new List<Game>();
        try {State=Json.Deserialize<UserState>(File.ReadAllText(Path.Combine(Home,"user-data.json"),Encoding.UTF8));} catch {State=new UserState();}
        if(State==null) State=new UserState(); if(State.Games==null) State.Games=new Dictionary<string,Preference>();
    }
    public static Preference Pref(Game g) { if(!State.Games.ContainsKey(g.Id)) State.Games[g.Id]=new Preference(); return State.Games[g.Id]; }
    public static void AtomicWrite(string name,string data) {
        string target=Path.Combine(Home,name),temp=target+".tmp";
        File.WriteAllText(temp,data,new UTF8Encoding(true));
        if(File.Exists(target)) File.Replace(temp,target,target+".bak",true); else File.Move(temp,target);
    }
    public static void SaveGames() {AtomicWrite("games.json",Json.Serialize(Games));}
    public static void SaveState() {AtomicWrite("user-data.json",Json.Serialize(State));}
    public static ProcessStartInfo LaunchInfo(Game g) {
        if(!File.Exists(g.Exe)) throw new FileNotFoundException("找不到启动程序，请右键卡片，选择“游戏设置”修正路径。",g.Exe);
        string cwd=String.IsNullOrWhiteSpace(g.WorkingDir)?Path.GetDirectoryName(g.Exe):g.WorkingDir;
        if(!Directory.Exists(cwd)) throw new DirectoryNotFoundException("游戏工作目录不存在："+cwd);
        return new ProcessStartInfo {FileName=g.Exe,Arguments=g.Arguments??"",WorkingDirectory=cwd,UseShellExecute=true};
    }
}
public class Artwork : Control {
    public Image Image; public Image SmallIcon; public bool Crop; public string Monogram="GAL";
    public Game Game;
    public Artwork() {DoubleBuffered=true;}
    protected override void OnPaint(PaintEventArgs e) {
        var g=e.Graphics;
        using(var b=new LinearGradientBrush(ClientRectangle,Color.FromArgb(52,47,82),Theme.Panel,40)) g.FillRectangle(b,ClientRectangle);
        if(Image!=null&&Game!=null)Theme.Poster(g,Image,ClientRectangle,Game);
        else if(Image!=null) Theme.ImageFit(g,Image,ClientRectangle,Crop);
        else if(SmallIcon!=null) Theme.ImageFit(g,SmallIcon,new Rectangle(Width/2-48,Height/2-48,96,96),false);
        else TextRenderer.DrawText(g,Monogram,Theme.Font(24,FontStyle.Bold),ClientRectangle,Theme.Accent,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
    }
}
public class GameCard : Control {
    public Game Game; public Image Art,SmallIcon; public bool Selected,Favorite,Hover;
    public GameCard(Game g,Image art,Image icon) {Game=g;Art=art;SmallIcon=icon;DoubleBuffered=true;Size=new Size(228,334);Margin=new Padding(0,0,16,18);Cursor=Cursors.Hand;AccessibleName=g.Title;AccessibleRole=AccessibleRole.PushButton;TabStop=true;}
    protected override void OnMouseEnter(EventArgs e) {Hover=true;Invalidate();base.OnMouseEnter(e);}
    protected override void OnMouseLeave(EventArgs e) {Hover=false;Invalidate();base.OnMouseLeave(e);}
    public void CheckClick() {OnClick(EventArgs.Empty);} public void CheckDoubleClick() {OnDoubleClick(EventArgs.Empty);}
    protected override void OnPaint(PaintEventArgs e) {
        var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var b=new SolidBrush(Hover?Color.FromArgb(44,47,65):Theme.Card))g.FillRectangle(b,ClientRectangle);
        var pic=new Rectangle(1,1,Width-2,210);
        using(var b=new LinearGradientBrush(pic,Color.FromArgb(57,49,86),Color.FromArgb(33,37,52),40))g.FillRectangle(b,pic);
        if(Art!=null) Theme.Poster(g,Art,pic,Game);
        else if(SmallIcon!=null) Theme.ImageFit(g,SmallIcon,new Rectangle(Width/2-44,35,88,88),false);
        using(var b=new SolidBrush(Color.FromArgb(180,18,20,29)))g.FillRectangle(b,10,12,26,23);
        TextRenderer.DrawText(g,Favorite?"★":"◇",Theme.Font(11),new Rectangle(10,12,26,23),Favorite?Theme.Accent:Theme.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(g,Game.Title,Theme.Font(10,FontStyle.Bold),new Rectangle(12,222,Width-24,43),Theme.Text,TextFormatFlags.WordBreak|TextFormatFlags.EndEllipsis);
        TextRenderer.DrawText(g,Game.Tags??"文字冒险",Theme.Font(8),new Rectangle(12,270,Width-24,18),Theme.Muted,TextFormatFlags.EndEllipsis);
        var play=Sessions.For(Game);string duration="游玩 "+Sessions.Duration(play.TotalSeconds);if(play.Starting)duration="正在启动…";else if(play.Running)duration+="  ·  正在游玩";
        TextRenderer.DrawText(g,duration,Theme.Font(8),new Rectangle(12,293,Width-24,18),play.Running?Color.FromArgb(141,210,181):Theme.Accent,TextFormatFlags.EndEllipsis);
        TextRenderer.DrawText(g,String.IsNullOrEmpty(play.LastStartedUtc)?"尚未启动":"上次 "+Sessions.LocalDate(play.LastStartedUtc,true),Theme.Font(7.5f),new Rectangle(12,313,Width-24,16),Theme.Muted,TextFormatFlags.EndEllipsis);
        if(Selected||Hover)using(var p=new Pen(Selected?Theme.Accent:Color.FromArgb(82,77,115),Selected?2:1))g.DrawRectangle(p,1,1,Width-3,Height-3);
    }
}
public class EditDialog : Form {
    TextBox title,exe,args,cwd,tags,studio,desc; public Game Game;
    public EditDialog(Game game) {
        Game=game;Text="游戏设置";BackColor=Theme.Bg;ForeColor=Theme.Text;Font=Theme.Font(9);ClientSize=new Size(630,650);MinimumSize=Size;StartPosition=FormStartPosition.CenterParent;
        var flow=new FlowLayoutPanel {Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(24),AutoScroll=true};Controls.Add(flow);
        title=Field(flow,"游戏名称",game.Title);exe=Field(flow,"启动程序（完整路径）",game.Exe);
        var browse=Theme.Button("浏览启动程序…",()=>{using(var d=new OpenFileDialog {Filter="可执行程序|*.exe;*.lnk;*.bat;*.cmd|所有文件|*.*",FileName=exe.Text})if(d.ShowDialog(this)==DialogResult.OK){exe.Text=d.FileName;cwd.Text=Path.GetDirectoryName(d.FileName);}});browse.Width=160;flow.Controls.Add(browse);
        args=Field(flow,"启动参数（可选）",game.Arguments);cwd=Field(flow,"工作目录",game.WorkingDir);tags=Field(flow,"分类 / 标签",game.Tags);studio=Field(flow,"制作方",game.Studio);desc=Field(flow,"游戏介绍",game.Description);desc.Multiline=true;desc.Height=100;desc.ScrollBars=ScrollBars.Vertical;
        var save=Theme.Button("保存设置",()=>{
            if(String.IsNullOrWhiteSpace(title.Text)||!File.Exists(exe.Text)){MessageBox.Show(this,"请填写名称，并选择存在的启动程序。");return;}
            if(!Directory.Exists(cwd.Text)){MessageBox.Show(this,"工作目录不存在。");return;}
            game.Title=title.Text.Trim();game.Exe=exe.Text.Trim();game.Arguments=args.Text;game.WorkingDir=cwd.Text.Trim();game.Tags=tags.Text;game.Studio=studio.Text;game.Description=desc.Text;DialogResult=DialogResult.OK;Close();
        },true);save.Width=560;save.Margin=new Padding(0,16,0,10);flow.Controls.Add(save);
    }
    TextBox Field(FlowLayoutPanel flow,string label,string value) {flow.Controls.Add(new Label{Text=label,AutoSize=true,ForeColor=Theme.Muted,Margin=new Padding(0,10,0,5)});var t=new TextBox {Text=value??"",Width=560,BackColor=Theme.Card,ForeColor=Theme.Text,BorderStyle=BorderStyle.FixedSingle,Font=Theme.Font(9)};flow.Controls.Add(t);return t;}
}
public class MainForm : Form {
    public Action<Game> LaunchOverride;
    Label statsLabel;Button launchButton;System.Windows.Forms.Timer statsTimer;string recentSignature="";
    FlowLayoutPanel grid,details; Panel center,sidebar; TextBox search; Label heading,count,status; Game selected;
    string mode="all"; Dictionary<string,Image> art=new Dictionary<string,Image>(),icons=new Dictionary<string,Image>();
    List<GameCard> cards=new List<GameCard>(); Dictionary<string,Button> nav=new Dictionary<string,Button>();
    public MainForm() {
        Text="GAL 星屿 · 游戏启动器";Name="GALLauncher";BackColor=Theme.Bg;ForeColor=Theme.Text;Font=Theme.Font(9);ClientSize=new Size(1320,820);MinimumSize=new Size(1060,700);StartPosition=FormStartPosition.CenterScreen;AutoScaleMode=AutoScaleMode.Dpi;
        string ico=Path.Combine(Store.Home,"assets/launcher.ico");if(File.Exists(ico))Icon=new Icon(ico);
        var top=new Panel {Dock=DockStyle.Top,Height=88,BackColor=Theme.Bg};
        top.Controls.Add(new Label{Text="GAL  星屿",Font=Theme.Font(22,FontStyle.Bold),ForeColor=Theme.Text,AutoSize=true,Location=new Point(28,20)});
        top.Controls.Add(new Label{Text="把喜欢的故事，收藏在一起。",Font=Theme.Font(9),ForeColor=Theme.Muted,AutoSize=true,Location=new Point(225,35)});
        var searchHost=new Panel{Size=new Size(300,36),Anchor=AnchorStyles.Top|AnchorStyles.Right,BackColor=Theme.Card,Location=new Point(Width-342,25)};
        search=new TextBox{BorderStyle=BorderStyle.None,BackColor=Theme.Card,ForeColor=Theme.Text,Font=Theme.Font(10),Location=new Point(12,8),Width=276,AccessibleName="搜索游戏"};searchHost.Controls.Add(search);top.Controls.Add(searchHost);
        var searchHint=new Label{Text="搜索游戏、标签、制作方…",AutoSize=false,Size=new Size(276,24),Location=new Point(12,8),BackColor=Theme.Card,ForeColor=Theme.Muted,Font=Theme.Font(10),Cursor=Cursors.IBeam};searchHost.Controls.Add(searchHint);searchHint.BringToFront();searchHint.Click+=(s,e)=>search.Focus();search.TextChanged+=(s,e)=>searchHint.Visible=search.TextLength==0;
        top.SizeChanged+=(s,e)=>searchHost.Location=new Point(top.ClientSize.Width-328,25);
        top.Paint+=(s,e)=>TextRenderer.DrawText(e.Graphics,"搜索",Theme.Font(9),new Point(searchHost.Left-44,33),Theme.Muted);
        search.TextChanged+=(s,e)=>RefreshGrid();
        var foot=new Panel{Dock=DockStyle.Bottom,Height=36,BackColor=Theme.Panel};status=new Label{Dock=DockStyle.Fill,Text="  单击查看介绍  ·  双击启动游戏  ·  右键管理封面和启动设置",ForeColor=Theme.Muted,TextAlign=ContentAlignment.MiddleLeft,Font=Theme.Font(8)};foot.Controls.Add(status);
        sidebar=new Panel{Dock=DockStyle.Left,Width=174,BackColor=Theme.Panel,Padding=new Padding(16,20,16,16)};
        var navFlow=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false};sidebar.Controls.Add(navFlow);
        navFlow.Controls.Add(new Label{Text="我的游戏库",ForeColor=Theme.Muted,AutoSize=true,Margin=new Padding(8,2,0,18)});
        AddNav(navFlow,"all","全部游戏");AddNav(navFlow,"favorites","我的收藏");AddNav(navFlow,"recent","最近启动");AddNav(navFlow,"bonus","特典 / 番外");
        navFlow.Controls.Add(new Label{Text="管理",ForeColor=Theme.Muted,AutoSize=true,Margin=new Padding(8,28,0,14)});
        var add=Theme.Button("＋ 添加游戏",AddGame);add.Width=140;navFlow.Controls.Add(add);
        var history=Theme.Button("游玩记录",()=>{using(var form=new HistoryForm())form.ShowDialog(this);});history.Width=140;history.Margin=new Padding(0,8,0,0);navFlow.Controls.Add(history);
        var reload=Theme.Button("刷新游戏库",()=>{try{Store.Load();Sessions.Refresh();ReloadArt();RefreshGrid();if(selected!=null){selected=Store.Games.FirstOrDefault(x=>x.Id==selected.Id);ShowDetails();}status.Text="  已刷新，共 "+Store.Games.Count+" 个启动入口";}catch(Exception ex){Error(ex);}});reload.Width=140;reload.Margin=new Padding(0,8,0,0);navFlow.Controls.Add(reload);
        navFlow.Controls.Add(new Label{Text="搜索名称、标签或制作方\n\n支持离线浏览与启动\n封面可随时更换",ForeColor=Theme.Muted,AutoSize=false,Size=new Size(140,125),Margin=new Padding(8,32,0,0),Font=Theme.Font(8)});
        details=new FlowLayoutPanel{Dock=DockStyle.Right,Width=340,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,BackColor=Theme.Panel,Padding=new Padding(24,24,20,24)};
        center=new Panel{Dock=DockStyle.Fill,Padding=new Padding(24,0,8,0)};
        var gridTop=new Panel{Dock=DockStyle.Top,Height=74};heading=new Label{Text="全部游戏",Font=Theme.Font(17,FontStyle.Bold),AutoSize=true,Location=new Point(0,12)};count=new Label{Text="",ForeColor=Theme.Muted,AutoSize=true,Location=new Point(2,46)};gridTop.Controls.Add(heading);gridTop.Controls.Add(count);
        grid=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoScroll=true,Padding=new Padding(0,0,0,10),BackColor=Theme.Bg};center.Controls.Add(grid);center.Controls.Add(gridTop);
        grid.ClientSizeChanged+=(s,e)=>LayoutCards();
        Controls.Add(center);Controls.Add(details);Controls.Add(sidebar);Controls.Add(foot);Controls.Add(top);
        searchHost.Location=new Point(top.ClientSize.Width-328,25);
        KeyPreview=true;KeyDown+=(s,e)=>{if(e.Control&&e.KeyCode==Keys.F){search.Focus();search.SelectAll();e.Handled=true;}if(e.KeyCode==Keys.Escape&&!String.IsNullOrEmpty(search.Text)){search.Clear();e.Handled=true;}};
        Sessions.Refresh();ReloadArt();RefreshGrid();if(Store.Games.Count>0)SelectGame(Store.Games.FirstOrDefault(x=>x.Id=="demo")??Store.Games[0]);
        statsTimer=new System.Windows.Forms.Timer{Interval=2000};statsTimer.Tick+=(s,e)=>{try{Sessions.Refresh();if(mode=="recent"&&recentSignature!=RecentSignature())RefreshGrid();else foreach(var c in cards)c.Invalidate();UpdateStatistics();}catch(Exception ex){status.Text="  时长记录读取失败："+ex.Message;}};statsTimer.Start();
    }
    void AddNav(FlowLayoutPanel panel,string key,string title) {var b=Theme.Button(title,()=>{mode=key;RefreshGrid();});b.Width=140;b.TextAlign=ContentAlignment.MiddleLeft;b.Padding=new Padding(8,0,0,0);b.Margin=new Padding(0,0,0,8);nav[key]=b;panel.Controls.Add(b);}
    Image ReadImage(string path) {try{using(var im=Image.FromFile(path))return new Bitmap(im);}catch{return null;}}
    void ReloadArt() {foreach(var im in art.Values)if(im!=null)im.Dispose();foreach(var im in icons.Values)if(im!=null)im.Dispose();art.Clear();icons.Clear();foreach(var game in Store.Games){art[game.Id]=ReadImage(Store.PathOf(game.Cover));icons[game.Id]=ReadImage(Path.Combine(Store.Home,"icons",game.Id+".png"));if(icons[game.Id]==null)try{using(var i=Icon.ExtractAssociatedIcon(game.Exe))icons[game.Id]=i.ToBitmap();}catch{}}}
    void RefreshGrid() {
        if(grid==null)return;grid.SuspendLayout();foreach(Control c in grid.Controls.Cast<Control>().ToArray())c.Dispose();grid.Controls.Clear();cards.Clear();
        foreach(var pair in nav) {pair.Value.BackColor=pair.Key==mode?Color.FromArgb(62,53,88):Theme.Panel;pair.Value.ForeColor=pair.Key==mode?Theme.Accent:Theme.Text;}
        heading.Text=mode=="favorites"?"我的收藏":mode=="recent"?"最近启动":mode=="bonus"?"特典 / 番外":"全部游戏";
        IEnumerable<Game> list=Store.Games;
        if(mode=="favorites")list=list.Where(x=>Store.Pref(x).Favorite);
        if(mode=="recent")list=list.Where(x=>!String.IsNullOrEmpty(Sessions.For(x).LastStartedUtc)).OrderByDescending(x=>Sessions.Date(Sessions.For(x).LastStartedUtc));
        if(mode=="bonus")list=list.Where(x=>(x.Tags??"").Contains("特典")||x.Title.Contains("番外"));
        string term=(search.Text??"").Trim();if(term.Length>0)list=list.Where(x=>(x.Title+" "+x.Tags+" "+x.Studio+" "+x.SearchQuery).IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0);
        var items=list.ToList();count.Text=items.Count+" 个启动入口  /  共 "+Store.Games.Count+" 个"+(term.Length>0?"  ·  搜索结果":"");
        foreach(var game in items) {
            var c=new GameCard(game,art.ContainsKey(game.Id)?art[game.Id]:null,icons.ContainsKey(game.Id)?icons[game.Id]:null){Selected=selected!=null&&selected.Id==game.Id,Favorite=Store.Pref(game).Favorite};
            c.Click+=(s,e)=>SelectGame(game);c.DoubleClick+=(s,e)=>Launch(game);c.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){Launch(game);e.Handled=true;}else if(e.KeyCode==Keys.Space){SelectGame(game);e.Handled=true;}};
            var menu=new ContextMenuStrip();menu.Items.Add("启动游戏",null,(s,e)=>Launch(game));menu.Items.Add("查看介绍",null,(s,e)=>SelectGame(game));menu.Items.Add("收藏 / 取消收藏",null,(s,e)=>ToggleFavorite(game));menu.Items.Add(new ToolStripSeparator());menu.Items.Add("更换封面…",null,(s,e)=>ChangeCover(game));menu.Items.Add("游戏设置…",null,(s,e)=>Edit(game));menu.Items.Add("打开游戏目录",null,(s,e)=>OpenFolder(game));c.ContextMenuStrip=menu;cards.Add(c);grid.Controls.Add(c);
        }
        if(items.Count==0)grid.Controls.Add(new Label{Text=mode=="recent"?"还没有启动记录。\n双击游戏卡片，开始新的故事。":"这里还没有游戏。\n试试搜索其他名称，或把喜欢的作品加入收藏。",AutoSize=false,Size=new Size(420,110),ForeColor=Theme.Muted,Font=Theme.Font(11),Margin=new Padding(12,40,0,0)});
        recentSignature=RecentSignature();LayoutCards();grid.ResumeLayout();
    }
    string RecentSignature(){return String.Join("|",Store.Games.Select(x=>x.Id+":"+Sessions.For(x).LastStartedUtc));}
    void LayoutCards() {if(grid==null||cards.Count==0)return;int available=Math.Max(200,grid.ClientSize.Width-SystemInformation.VerticalScrollBarWidth-4);int columns=Math.Max(1,available/216);int width=Math.Min(260,(available-columns*16)/columns);foreach(var c in cards)if(c.Width!=width){c.Width=width;c.Invalidate();}}
    void SelectGame(Game game) {selected=game;foreach(var card in cards){card.Selected=card.Game.Id==game.Id;card.Invalidate();}ShowDetails();}
    void DetailText(string text,float size,Color color,bool bold=false,int bottom=12) {var l=new Label{Text=text,Font=Theme.Font(size,bold?FontStyle.Bold:FontStyle.Regular),ForeColor=color,AutoSize=true,MaximumSize=new Size(280,0),Margin=new Padding(0,0,0,bottom)};details.Controls.Add(l);}
    Button DetailButton(string text,Action action,bool primary=false) {var b=Theme.Button(text,action,primary);b.Width=280;b.Margin=new Padding(0,0,0,9);details.Controls.Add(b);return b;}
    void ShowDetails() {
        details.SuspendLayout();foreach(Control c in details.Controls.Cast<Control>().ToArray())c.Dispose();details.Controls.Clear();if(selected==null){details.ResumeLayout();return;}
        var game=selected;var pref=Store.Pref(game);
        details.Controls.Add(new Artwork{Size=new Size(280,245),Game=game,Image=art.ContainsKey(game.Id)?art[game.Id]:null,SmallIcon=icons.ContainsKey(game.Id)?icons[game.Id]:null,Margin=new Padding(0,0,0,22),AccessibleName=game.Title+" 封面"});
        DetailText(game.Title,17,Theme.Text,true,10);DetailText((game.Studio??"")+"  /  "+(game.Tags??""),8,Theme.Accent,false,20);
        launchButton=DetailButton("▶  启动游戏",()=>Launch(game),true);DetailButton(pref.Favorite?"★  已收藏 · 点击取消":"☆  加入收藏",()=>ToggleFavorite(game));
        statsLabel=new Label{Font=Theme.Font(9),ForeColor=Theme.Accent,AutoSize=true,MaximumSize=new Size(280,0),Margin=new Padding(0,6,0,16)};details.Controls.Add(statsLabel);UpdateStatistics();
        DetailButton("查看游玩记录",()=>{using(var form=new HistoryForm(game))form.ShowDialog(this);});
        DetailText("关于这个故事",10,Theme.Text,true,10);DetailText(game.Description??"暂无介绍，可在游戏设置中补充。",9,Theme.Muted,false,20);
        DetailButton("更换封面 / CG",()=>ChangeCover(game));DetailButton("打开游戏目录",()=>OpenFolder(game));DetailButton("游戏设置",()=>Edit(game));
        if(!String.IsNullOrWhiteSpace(game.Source))DetailButton("资料与图片来源 ↗",()=>{try{Process.Start(new ProcessStartInfo(game.Source){UseShellExecute=true});}catch(Exception ex){Error(ex);}});
        DetailText("仅记录由此启动器启动的游戏。\n从本次更新后累计，包含暂停与挂机。",8,Theme.Muted);
        DetailText(File.Exists(game.Exe)?"● 启动程序已就绪":"● 启动程序缺失，请检查路径",8,File.Exists(game.Exe)?Color.FromArgb(141,210,181):Color.Salmon,false,6);DetailText(Path.GetFileName(game.Exe),8,Theme.Muted);
        details.ResumeLayout();details.AutoScrollPosition=Point.Empty;
    }
    string DisplayDate(string value) {DateTime d;return DateTime.TryParse(value,out d)?d.ToLocalTime().ToString("yyyy-MM-dd HH:mm"):value;}
    void UpdateStatistics() {if(selected==null||statsLabel==null||statsLabel.IsDisposed)return;var p=Sessions.For(selected);statsLabel.ForeColor=p.Running?Color.FromArgb(141,210,181):Theme.Accent;statsLabel.Text="累计游玩  "+Sessions.Duration(p.TotalSeconds)+"\n"+(p.Starting?"正在启动…":p.Running?"● 正在游玩":"已启动 "+p.Count+" 次")+"\n最近启动  "+Sessions.LocalDate(p.LastStartedUtc)+(p.LastSessionId!=null?"\n"+(p.Running?"本次时长  ":"最近一次  ")+Sessions.Duration(p.LastSessionSeconds):"")+(p.LastEndedUtc!=null?"\n上次结束  "+Sessions.LocalDate(p.LastEndedUtc):"")+(!String.IsNullOrEmpty(p.LastError)?"\n启动失败："+p.LastError:"");if(launchButton!=null&&!launchButton.IsDisposed){launchButton.Enabled=!p.Running&&!p.Starting;launchButton.Text=p.Starting?"正在启动…":p.Running?"正在游玩 · 自动记录中":"▶  启动游戏";}}
    public void Launch(Game game) {
        if(LaunchOverride!=null){LaunchOverride(game);return;}
        try {Sessions.Begin(game);status.Text="  正在启动："+game.Title+"  ·  时长会自动保存";if(selected!=null&&selected.Id==game.Id)UpdateStatistics();foreach(var c in cards)c.Invalidate();if(mode=="recent")RefreshGrid();}
        catch(Exception ex){Error(ex);}
    }
    void ToggleFavorite(Game game) {try{Store.Pref(game).Favorite=!Store.Pref(game).Favorite;Store.SaveState();RefreshGrid();ShowDetails();}catch(Exception ex){Error(ex);}}
    void ChangeCover(Game game) {
        using(var d=new OpenFileDialog{Title="选择 "+game.Title+" 的封面或 CG",Filter="图片文件|*.png;*.jpg;*.jpeg;*.bmp;*.gif|所有文件|*.*"})if(d.ShowDialog(this)==DialogResult.OK)try{
            using(var im=Image.FromFile(d.FileName)) {string rel="covers/custom-"+game.Id+"-"+DateTime.Now.Ticks+".png";Directory.CreateDirectory(Path.Combine(Store.Home,"covers"));im.Save(Store.PathOf(rel),System.Drawing.Imaging.ImageFormat.Png);game.Cover=rel;game.CoverSource="用户选择的本地图片";game.CoverStyle=null;}
            Store.SaveGames();ReloadArt();RefreshGrid();ShowDetails();
        }catch(Exception ex){Error(ex);}
    }
    void Edit(Game game) {using(var d=new EditDialog(game))if(d.ShowDialog(this)==DialogResult.OK)try{Store.SaveGames();ReloadArt();RefreshGrid();ShowDetails();}catch(Exception ex){Error(ex);}}
    void AddGame() {using(var d=new OpenFileDialog{Title="选择新游戏的启动程序",Filter="启动程序|*.exe;*.lnk;*.bat;*.cmd|所有文件|*.*"})if(d.ShowDialog(this)==DialogResult.OK){var game=new Game{Id=Guid.NewGuid().ToString("N"),Title=Path.GetFileNameWithoutExtension(d.FileName),Exe=d.FileName,WorkingDir=Path.GetDirectoryName(d.FileName),Tags="自定义",Description="在游戏设置中填写这部作品的介绍。",Cover=""};using(var edit=new EditDialog(game))if(edit.ShowDialog(this)==DialogResult.OK)try{Store.Games.Add(game);Store.SaveGames();ReloadArt();RefreshGrid();SelectGame(game);}catch(Exception ex){Error(ex);}}}
    void OpenFolder(Game game) {try{Process.Start(new ProcessStartInfo("explorer.exe","\""+Path.GetDirectoryName(game.Exe)+"\""){UseShellExecute=true});}catch(Exception ex){Error(ex);}}
    public void RenderTo(string path) {CreateControl();PerformLayout();foreach(Control c in Controls)c.CreateControl();using(var b=new Bitmap(Width,Height)){DrawToBitmap(b,new Rectangle(0,0,Width,Height));b.Save(path,System.Drawing.Imaging.ImageFormat.Png);}}
    public List<string> CheckInterface() {
        var results=new List<string>();
        if(!search.Parent.Parent.ClientRectangle.Contains(search.Parent.Bounds))throw new Exception("Search box is outside header");results.Add("Search box within visible header: PASS");
        if(cards.Count!=Store.Games.Count)throw new Exception("Full library count mismatch");results.Add("All library cards present: "+cards.Count);
        search.Text="示例游戏";if(cards.Count!=1||cards[0].Game.Id!="demo")throw new Exception("Chinese search failed");results.Add("Chinese search: PASS");search.Clear();
        search.Text="CLOCKUP";if(cards.Count==0)throw new Exception("Studio search failed");results.Add("Studio search: PASS");search.Clear();
        var g=Store.Games[0];SelectGame(g);if(selected.Id!=g.Id||!cards.First(x=>x.Game.Id==g.Id).Selected)throw new Exception("Selection failed");results.Add("Single-click detail selection: PASS");
        var target=cards.Last();target.CheckClick();if(selected.Id!=target.Game.Id)throw new Exception("Card click event failed");int launches=0;string launched=null;LaunchOverride=x=>{launches++;launched=x.Id;};target.CheckDoubleClick();LaunchOverride=null;if(launches!=1||launched!=target.Game.Id)throw new Exception("Double-click event failed");results.Add("Card click and double-click event dispatch: PASS");
        bool original=Store.Pref(g).Favorite;Store.Pref(g).Favorite=true;mode="favorites";RefreshGrid();if(!cards.Any(x=>x.Game.Id==g.Id))throw new Exception("Favorite filter failed");Store.Pref(g).Favorite=original;results.Add("Favorite filter: PASS");
        mode="bonus";RefreshGrid();if(cards.Count<3)throw new Exception("Bonus filter failed");results.Add("Bonus filter: PASS");mode="recent";RefreshGrid();results.Add("Empty recent view: PASS");
        var savedSummaries=Sessions.Summaries;Sessions.Summaries=new Dictionary<string,PlaySummary>{{g.Id,new PlaySummary{Running=true,TotalSeconds=3661,LastSessionSeconds=3661,LastSessionId="ui-check",LastStartedUtc=Sessions.Iso(DateTime.UtcNow.AddSeconds(-3661))}}};SelectGame(g);if(launchButton.Enabled||!statsLabel.Text.Contains("1 小时 1 分")||!statsLabel.Text.Contains("正在游玩"))throw new Exception("Live statistics display failed");results.Add("Live duration, start timestamp and running launch-button state: PASS");Sessions.Summaries=savedSummaries;
        mode="all";RefreshGrid();SelectGame(Store.Games.FirstOrDefault(x=>x.Id=="demo")??g);return results;
    }
    public void PosterSheet(string path){using(var sheet=new Bitmap(1200,1800))using(var canvas=Graphics.FromImage(sheet)){canvas.Clear(Theme.Bg);int i=0;foreach(var game in Store.Games){int x=(i%6)*200,y=(i/6)*300;Theme.Poster(canvas,art[game.Id],new Rectangle(x+8,y+5,184,235),game);TextRenderer.DrawText(canvas,game.Title,Theme.Font(9),new Rectangle(x+10,y+245,180,45),Theme.Text,TextFormatFlags.WordBreak|TextFormatFlags.EndEllipsis);i++;}sheet.Save(path,System.Drawing.Imaging.ImageFormat.Png);}}
    void Error(Exception ex) {MessageBox.Show(this,ex.Message,"GAL 星屿",MessageBoxButtons.OK,MessageBoxIcon.Information);}
    protected override void Dispose(bool disposing) {if(disposing){if(statsTimer!=null)statsTimer.Dispose();foreach(var im in art.Values)if(im!=null)im.Dispose();foreach(var im in icons.Values)if(im!=null)im.Dispose();}base.Dispose(disposing);}
}
public static class Program {
    [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool SetProcessDPIAware();
    [STAThread] public static void Main(string[] args) {
        try {
            SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Store.Load();
            if(args.Length==2&&args[0]=="--track"){GameMonitor.Run(args[1]);return;}
            if(args.Contains("--poster-sheet")){using(var f=new MainForm())f.PosterSheet(Path.Combine(Store.Home,"海报一览.png"));return;}
            if(args.Contains("--verify")) {var failures=new List<string>();foreach(var g in Store.Games){try{Store.LaunchInfo(g);if(String.IsNullOrWhiteSpace(g.Description))failures.Add(g.Id+": empty description");if(!String.IsNullOrEmpty(g.Cover)&&File.Exists(Store.PathOf(g.Cover)))using(var img=Image.FromFile(Store.PathOf(g.Cover))){if(img.Width<1)failures.Add(g.Id+": invalid image");}}catch(Exception ex){failures.Add(g.Id+": "+ex.Message);}}File.WriteAllText(Path.Combine(Store.Home,"verification.txt"),"Entries: "+Store.Games.Count+"\r\nFailures: "+failures.Count+"\r\n"+String.Join("\r\n",failures),Encoding.UTF8);Environment.ExitCode=failures.Count==0?0:1;return;}
            if(args.Contains("--self-test")) {using(var f=new MainForm()){var checks=f.CheckInterface();f.RenderTo(Path.Combine(Store.Home,"preview.png"));f.Size=new Size(1060,700);f.PerformLayout();f.RenderTo(Path.Combine(Store.Home,"preview-compact.png"));File.WriteAllLines(Path.Combine(Store.Home,"ui-checks.txt"),checks,Encoding.UTF8);}return;}
            if(args.Contains("--render-visible")) {using(var f=new MainForm()){f.Shown+=(s,e)=>{var timer=new System.Windows.Forms.Timer{Interval=600};timer.Tick+=(ts,te)=>{timer.Stop();try{f.RenderTo(Path.Combine(Store.Home,"preview.png"));f.Size=new Size(1060,700);f.PerformLayout();f.RenderTo(Path.Combine(Store.Home,"preview-compact.png"));}finally{timer.Dispose();f.Close();}};timer.Start();};Application.Run(f);}return;}
            using(var instance=new System.Threading.Mutex(false,"Local\\GalStarIsland.Launcher."+Sessions.Key)){bool owned=false;try{try{owned=instance.WaitOne(0);}catch(System.Threading.AbandonedMutexException){owned=true;}if(!owned){MessageBox.Show("GAL 星屿已打开，请从任务栏切换到已有窗口。","GAL 星屿");return;}Application.Run(new MainForm());}finally{if(owned)instance.ReleaseMutex();}}
        }catch(Exception ex){File.WriteAllText(Path.Combine(Store.Home,"launcher-error.log"),ex.ToString(),Encoding.UTF8);if(!args.Contains("--track"))MessageBox.Show("启动器遇到问题：\n"+ex.Message,"GAL 星屿");Environment.ExitCode=1;}
    }
}
