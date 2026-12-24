using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Windows.Media.SpeechSynthesis;
using System.Media;
using System.Windows.Automation;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Security.Cryptography;

namespace HoverSpeak {
 static class Program {
  [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr value);
  [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
  [STAThread] static void Main(string[] args) {
   try { if (!SetProcessDpiAwarenessContext(new IntPtr(-4))) SetProcessDPIAware(); } catch { SetProcessDPIAware(); }
   if (args.Contains("--selftest")) { SelfTest().GetAwaiter().GetResult(); return; }
   bool created;
   using (var mutex = new Mutex(true, "Local\\HoverSpeak-v1", out created)) {
    if (!created) { MessageBox.Show("程序已在运行，请检查右下角托盘。","HoverSpeak"); return; }
    Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
    Application.Run(new MainForm());
   }
  }
  static async Task SelfTest() {
   var reader = new WordReader();
   using(var img = new Bitmap(640,160)) {
    using(var g = Graphics.FromImage(img)) using(var f = new Font("Arial",28)) {g.Clear(Color.White); g.DrawString("apple     outside     inside",f,Brushes.Black,10,45);}
    var a = await reader.ReadImage(img,new Point(60,70));
    var b = await reader.ReadImage(img,new Point(200,70));
    var c = await reader.ReadImage(img,new Point(600,140));
    Console.WriteLine("OCR: "+reader.Language+"; results: "+a+" / "+b+" / "+(c??"<none>"));
    if(a!="apple" || b!="outside" || c!=null) throw new Exception("OCR coordinate test failed");
   }
   var voices=VoiceChoice.Find(); Console.WriteLine("English candidates: "+string.Join(", ",voices.Select(v=>v.Label))); foreach(var v in voices){try{var bytes=await VoiceChoice.MakeWave(v,"Hello",0);Console.WriteLine("Synthesis OK: "+v.Label+" "+bytes.Length+" bytes");}catch(Exception ex){Console.WriteLine("Synthesis unavailable: "+v.Label+" / "+ex.Message);}} Console.WriteLine("Audio endpoints: "+AudioOutput.Count());
   if(SelectionReader.Normalize("  She is going\n outside.  ")!="She is going outside." || SelectionReader.Normalize("123")!=null || SelectionReader.Normalize(new string('a',2500)).Length!=2000 || !SelectionReader.IsDrag(new Point(1,1),new Point(20,1)) || SelectionReader.IsDrag(new Point(1,1),new Point(3,3)))throw new Exception("Selection test failed");Console.WriteLine("PASS: OCR, selection normalization and gesture threshold; synthesis availability listed above.");
  }
 }
 sealed class WordReader {
  readonly OcrEngine engine;
  public string Language { get; private set; }
  public WordReader() {
   var lang=OcrEngine.AvailableRecognizerLanguages.FirstOrDefault(x=>x.LanguageTag=="en-US")??OcrEngine.AvailableRecognizerLanguages.FirstOrDefault(x=>x.LanguageTag.StartsWith("en-",StringComparison.OrdinalIgnoreCase));
   if(lang==null) throw new InvalidOperationException("Windows 未安装英文 OCR。请在语言设置中添加英语和基本键入功能。");
   engine=OcrEngine.TryCreateFromLanguage(lang);
   if(engine==null) throw new InvalidOperationException("无法启动 Windows OCR。");
   Language=lang.LanguageTag;
  }
  public async Task<string> ReadAt(Point p) {
   var area=Screen.FromPoint(p).Bounds;
   var rect=Rectangle.Intersect(area,new Rectangle(p.X-290,p.Y-75,580,150));
   if(rect.Width<=0 || rect.Height<=0) return null;
   using(var screenshot=new Bitmap(rect.Width,rect.Height,PixelFormat.Format32bppArgb)) {
    using(var g=Graphics.FromImage(screenshot)) g.CopyFromScreen(rect.Location,Point.Empty,rect.Size,CopyPixelOperation.SourceCopy);
    return await ReadImage(screenshot,new Point(p.X-rect.X,p.Y-rect.Y));
   }
  }
  public async Task<string> ReadImage(Bitmap input,Point cursor) {
   int scale=2;
   using(var scaled=new Bitmap(input.Width*scale,input.Height*scale,PixelFormat.Format32bppArgb)) {
    using(var g=Graphics.FromImage(scaled)) {g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic; g.DrawImage(input,0,0,scaled.Width,scaled.Height);}
    var data=scaled.LockBits(new Rectangle(0,0,scaled.Width,scaled.Height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
    byte[] bytes=new byte[scaled.Width*scaled.Height*4];
    try {for(int y=0;y<scaled.Height;y++) Marshal.Copy(IntPtr.Add(data.Scan0,y*data.Stride),bytes,y*scaled.Width*4,scaled.Width*4);} finally {scaled.UnlockBits(data);}
    using(var sb=new SoftwareBitmap(BitmapPixelFormat.Bgra8,scaled.Width,scaled.Height,BitmapAlphaMode.Ignore)) {
     sb.CopyFromBuffer(CryptographicBuffer.CreateFromByteArray(bytes));
     var result=await engine.RecognizeAsync(sb);
     string best=null; double bestDistance=double.MaxValue;
     double x=cursor.X*scale,ypos=cursor.Y*scale;
     foreach(var line in result.Lines) foreach(var word in line.Words) {
      var r=word.BoundingRect;
      if(x<r.X-3 || x>r.Right+3 || ypos<r.Y-6 || ypos>r.Bottom+6) continue;
      var w=word.Text.Trim().Replace('’','\'');
      w=Regex.Replace(w,"^[^A-Za-z]+|[^A-Za-z]+$","");
      if(!Regex.IsMatch(w,@"^[A-Za-z]+(?:['-][A-Za-z]+)*$") || w.Length>48) continue;
      double d=Math.Abs(x-(r.X+r.Width/2))+Math.Abs(ypos-(r.Y+r.Height/2));
      if(d<bestDistance) {best=w;bestDistance=d;}
     }
     return best;
    }
   }
  }
 }


 sealed class AudioOutput {
  [DllImport("winmm.dll")] static extern uint waveOutGetNumDevs();
  public static uint Count(){try{return waveOutGetNumDevs();}catch{return 0;}}
 }
 sealed class VoiceChoice {
  public string Label, Name, Lang, Id;
  public VoiceInformation Modern;
  public bool? Usable;
  public string Error;
  public static List<VoiceChoice> Find(){
   var list=new List<VoiceChoice>();
   try {foreach(var v in SpeechSynthesizer.AllVoices.Where(v=>v.Language.StartsWith("en-",StringComparison.OrdinalIgnoreCase)))list.Add(new VoiceChoice{Label=v.DisplayName+" ("+v.Language+", WinRT)",Lang=v.Language,Modern=v,Id="winrt:"+v.Id});}catch{}
   try {
    using(var root=Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Speech\Voices\Tokens")) {
     if(root!=null)foreach(var key in root.GetSubKeyNames())using(var token=root.OpenSubKey(key))using(var attr=token.OpenSubKey("Attributes")) {
      if(attr==null)continue; string lang=(string)attr.GetValue("Language",""); string name=(string)attr.GetValue("Name",token.GetValue("",key));
      int lcid;
      if(!int.TryParse(lang.Split(';')[0],System.Globalization.NumberStyles.HexNumber,null,out lcid))continue;
      string culture;try{culture=System.Globalization.CultureInfo.GetCultureInfo(lcid).Name;}catch{continue;}
      if(culture.StartsWith("en-",StringComparison.OrdinalIgnoreCase)) list.Add(new VoiceChoice{Label=name+" ("+culture+", SAPI)",Name=name,Lang=culture,Id="sapi:"+key});
     }
    }
   }catch{}
   return list;
  }
  static byte[] Validate(byte[] wave){
   if(wave==null || wave.Length<=44 || wave[0]!=82 || wave[1]!=73 || wave[2]!=70 || wave[3]!=70 || wave[8]!=87 || wave[9]!=65 || wave[10]!=86 || wave[11]!=69)throw new InvalidDataException("TTS did not return a valid WAV stream.");
   return wave;
  }
  public static async Task<byte[]> MakeWave(VoiceChoice choice,string text,int rate){
   if(choice.Modern!=null){
    using(var synth=new SpeechSynthesizer()){
     synth.Voice=choice.Modern;synth.Options.SpeakingRate=1.0+0.1*rate;
     using(var audio=await synth.SynthesizeTextToStreamAsync(text))
     using(var input=audio.AsStreamForRead())
     using(var output=new MemoryStream()){
      await input.CopyToAsync(output);return Validate(output.ToArray());
     }
    }
   }
   return await Task.Run(()=>{
    using(var synth=new System.Speech.Synthesis.SpeechSynthesizer())
    using(var output=new MemoryStream()){
     synth.SetOutputToWaveStream(output);
     var actual=synth.GetInstalledVoices().FirstOrDefault(v=>v.Enabled && (string.Equals(v.VoiceInfo.Name,choice.Name,StringComparison.OrdinalIgnoreCase)||string.Equals(v.VoiceInfo.Id,choice.Id.Substring(5),StringComparison.OrdinalIgnoreCase)));
     if(actual==null)throw new InvalidOperationException("The registered SAPI voice is not exposed to the speech engine.");
     synth.SelectVoice(actual.VoiceInfo.Name);synth.Rate=rate;synth.Speak(text);synth.SetOutputToNull();
     return Validate(output.ToArray());
    }
   });
  }
  public override string ToString(){return Label+(Usable==true?" [可合成]":Usable==false?" [失败]":" [待检测]");}
 }
 sealed class SelectionReader {
  public const int Limit=2000;
  static int active;
  public static string Normalize(string value){
   if(string.IsNullOrWhiteSpace(value))return null;
   value=Regex.Replace(value,@"\s+"," ").Trim();
   if(!Regex.IsMatch(value,@"[A-Za-z]"))return null;
   return value.Length>Limit?value.Substring(0,Limit):value;
  }
  public static bool IsDrag(Point a,Point b){return Math.Abs(a.X-b.X)>=12 || Math.Abs(a.Y-b.Y)>=12;}
  static bool Near(System.Windows.Rect[] rectangles,Point p){
   foreach(var r0 in rectangles){var r=r0;r.Inflate(35,25);if(r.Contains(new System.Windows.Point(p.X,p.Y)))return true;}
   return false;
  }
  public static async Task<string> ReadAsync(Point start,Point end,bool manual){
   if(Interlocked.CompareExchange(ref active,1,0)!=0)return null;
   var t=Task.Run(()=>{
    try{return ReadCore(start,end,manual);}catch{return null;}
    finally{Interlocked.Exchange(ref active,0);}
   });
   return await Task.WhenAny(t,Task.Delay(1200))==t?await t:null;
  }
  static string ReadCore(Point start,Point end,bool manual){
   AutomationElement focused=null,under=null;
   try{focused=AutomationElement.FocusedElement;if(focused!=null&&focused.Current.IsPassword)return null;}catch{}
   if(!manual)try{under=AutomationElement.FromPoint(new System.Windows.Point(end.X,end.Y));if(under!=null&&under.Current.IsPassword)return null;}catch{}
   foreach(var first in new[]{focused,under}){
    var node=first;
    for(int i=0;node!=null&&i<9;i++){
     try{
      if(node.Current.IsPassword)return null;
      object raw;
      if(node.TryGetCurrentPattern(TextPattern.Pattern,out raw)){
       var pattern=(TextPattern)raw;
       var chunks=new List<string>();
       int count=0;
       foreach(var range in pattern.GetSelection()){
        if(!manual){
         var rects=range.GetBoundingRectangles();
         // Only accept a range related to the drag; ignore stale unrelated selections.
         if(rects.Length==0||(!Near(rects,start)&&!Near(rects,end)))continue;
        }
        string value=Normalize(range.GetText(Limit+1));
        if(value!=null){chunks.Add(value);count+=value.Length;if(count>=Limit)break;}
       }
       string result=Normalize(string.Join(" ",chunks));
       if(result!=null)return result;
      }
     }catch{}
     try{node=TreeWalker.ControlViewWalker.GetParent(node);}catch{break;}
    }
   }
   return null;
  }
 }
 sealed class SelectionMonitor : IDisposable {
  delegate IntPtr MouseProc(int code,IntPtr message,IntPtr data);
  [StructLayout(LayoutKind.Sequential)] struct MouseData{ public Point pt; public uint mouseData,flags,time; public IntPtr extra; }
  [DllImport("user32.dll",SetLastError=true)] static extern IntPtr SetWindowsHookEx(int kind,MouseProc proc,IntPtr module,uint thread);
  [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr hook);
  [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hook,int code,IntPtr msg,IntPtr data);
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern IntPtr GetModuleHandle(string name);
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  readonly MouseProc callback;
  readonly Action<Point,Point,IntPtr> released;
  IntPtr hook;Point begin;bool down;
  public SelectionMonitor(Action<Point,Point,IntPtr> released){this.released=released;callback=OnMouse;}
  public bool Start(){if(hook!=IntPtr.Zero)return true;hook=SetWindowsHookEx(14,callback,GetModuleHandle(null),0);return hook!=IntPtr.Zero;}
  public void Dispose(){if(hook!=IntPtr.Zero){UnhookWindowsHookEx(hook);hook=IntPtr.Zero;}down=false;}
  IntPtr OnMouse(int code,IntPtr message,IntPtr data){
   try{
    if(code>=0){int m=message.ToInt32();if(m==0x201||m==0x202){
     var p=((MouseData)Marshal.PtrToStructure(data,typeof(MouseData))).pt;
     if(m==0x201){begin=p;down=true;}
     else{bool drag=down&&SelectionReader.IsDrag(begin,p);down=false;if(drag)released(begin,p,GetForegroundWindow());}
    }}
   }catch{}
   return CallNextHookEx(hook,code,message,data);
  }
 }
 sealed class MainForm : Form {
  [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hwnd,int id,uint modifiers,uint key);
  [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd,int id);
  [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
  readonly NotifyIcon tray;
  readonly System.Windows.Forms.Timer timer;
  readonly CheckBox enabled=new CheckBox(),selectionEnabled=new CheckBox();
  SelectionMonitor selectionMonitor; ToolStripMenuItem selectionItem; bool readingSelection,selectionPending; int selectionRequest; DateTime hoverBlockedUntil=DateTime.MinValue;
  readonly ComboBox voice=new ComboBox();
  readonly TrackBar delay=new TrackBar(),rate=new TrackBar();
  readonly Label delayText=new Label(),rateText=new Label(),status=new Label(),last=new Label(),diagnostic=new Label(),audioStatus=new Label(),ocrStatus=new Label();
  readonly Button scan=new Button(),test=new Button();
  List<VoiceChoice> englishVoices=new List<VoiceChoice>();
  SoundPlayer player; MemoryStream playbackStream;
  int speechSerial; bool scanning,changingVoice;
  readonly string config=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"HoverSpeak","settings-v03.txt");
  string preferredVoice="";
  WordReader reader;
  Point anchor;
  DateTime stationary=DateTime.UtcNow;
  bool attempted,busy,exiting;
  string previousWord="",lastWord="";
  DateTime lastSpoken=DateTime.MinValue;
  ToolStripMenuItem toggleItem;
  bool shortcutsOk;
  public MainForm() {
   Text="HoverSpeak v0.3 · 英语朗读"; ClientSize=new Size(568,578); FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
   Font=new Font("Microsoft YaHei UI",10); BackColor=Color.FromArgb(248,249,252); StartPosition=FormStartPosition.CenterScreen;
   var heading=new Label {Text="HoverSpeak",Font=new Font("Segoe UI",23,FontStyle.Bold),AutoSize=true,Location=new Point(22,13),ForeColor=Color.FromArgb(25,42,66)};
   var desc=new Label {Text="悬停朗读单词，框选朗读句子。",AutoSize=true,Location=new Point(24,59)};
   enabled.Text="开启悬停发音";enabled.AutoSize=true;enabled.Location=new Point(24,90);enabled.Checked=true;
   selectionEnabled.Text="开启框选朗读（松开鼠标后）";selectionEnabled.AutoSize=true;selectionEnabled.Location=new Point(218,90);selectionEnabled.Checked=false;
   AddLabel("英语语音",24,129);voice.Location=new Point(126,124);voice.Size=new Size(418,30);voice.DropDownStyle=ComboBoxStyle.DropDownList;
   scan.Text="重新检测";scan.Location=new Point(24,164);scan.Size=new Size(104,33);
   var install=ButtonAt("安装英语语音",137,164,142,()=>OpenLink("ms-settings:speech"));
   var language=ButtonAt("语言设置",288,164,120,()=>OpenLink("ms-settings:regionlanguage"));
   var help=new LinkLabel{Text="微软安装指南",Location=new Point(420,173),AutoSize=true};
   help.LinkClicked+=(s,e)=>OpenLink("https://support.microsoft.com/en-au/accessibility/windows/narrator/appendix-a-supported-languages-and-voices");
   diagnostic.Location=new Point(24,207);diagnostic.Size=new Size(520,44);diagnostic.ForeColor=Color.FromArgb(29,77,120);diagnostic.Font=new Font(Font.FontFamily,9);
   audioStatus.Location=new Point(24,251);audioStatus.Size=new Size(520,22);audioStatus.Font=new Font(Font.FontFamily,9);
   var sound=ButtonAt("声音输出设置",24,278,143,()=>OpenLink("ms-settings:sound"));
   var copy=ButtonAt("复制诊断",438,278,106,()=>CopyDiagnostic());
   var mixer=ButtonAt("音量混合器",176,278,134,()=>OpenLink("ms-settings:apps-volume"));
   test.Text="播放试读";test.Location=new Point(319,278);test.Size=new Size(110,33);
   AddLabel("悬停时间",24,331);delay.Location=new Point(126,323);delay.Size=new Size(320,40);delay.Minimum=3;delay.Maximum=15;delay.Value=6;delay.TickFrequency=2;delayText.Location=new Point(452,331);delayText.AutoSize=true;
   AddLabel("发音速度",24,374);rate.Location=new Point(126,365);rate.Size=new Size(320,40);rate.Minimum=-4;rate.Maximum=4;rate.Value=0;rateText.Location=new Point(452,374);rateText.AutoSize=true;
   last.Location=new Point(24,408);last.Size=new Size(520,24);last.Text="最近识别：—";last.ForeColor=Color.FromArgb(29,77,120);
   ocrStatus.Location=new Point(24,433);ocrStatus.Size=new Size(520,20);ocrStatus.Font=new Font(Font.FontFamily,9);
   status.Location=new Point(24,458);status.Size=new Size(520,42);status.ForeColor=Color.FromArgb(80,83,92);status.Font=new Font(Font.FontFamily,9);
   var repeat=ButtonAt("重读上次",24,510,108,()=>Repeat());
   var paste=ButtonAt("朗读剪贴板",142,510,145,()=>ReadClipboard());
   var hint=new Label{Text="Ctrl+Alt+R 朗读选中文字；选择后不支持自动取词时，可复制再朗读。",Location=new Point(24,550),Size=new Size(520,22),Font=new Font(Font.FontFamily,9),ForeColor=Color.FromArgb(80,83,92)};
   var hide=ButtonAt("隐藏到托盘",412,510,132,()=>Hide());
   Controls.AddRange(new Control[]{heading,desc,enabled,selectionEnabled,voice,scan,install,language,help,diagnostic,audioStatus,sound,mixer,test,copy,delay,delayText,rate,rateText,last,ocrStatus,status,repeat,paste,hide,hint});
   LoadSettings();
   selectionMonitor=new SelectionMonitor((a,b,hwnd)=>{if(selectionEnabled.Checked)try{BeginInvoke(new Action(()=>StartSelection(a,b,hwnd,false)));}catch{}});
   try{reader=new WordReader();ocrStatus.Text="OCR 已就绪："+reader.Language+" · 本地识别";}catch(Exception ex){ocrStatus.Text=ex.Message;}
   var menu=new ContextMenuStrip();
   menu.Items.Add("打开设置",null,(s,e)=>ShowSettings());
   toggleItem=new ToolStripMenuItem("暂停悬停",null,(s,e)=>enabled.Checked=!enabled.Checked);
   menu.Items.Add(toggleItem);
   selectionItem=new ToolStripMenuItem("框选自动朗读",null,(s,e)=>selectionEnabled.Checked=!selectionEnabled.Checked); menu.Items.Add(selectionItem);
   menu.Items.Add("朗读剪贴板",null,(s,e)=>ReadClipboard());
   menu.Items.Add("重新检测语音",null,async(s,e)=>{ShowSettings();await ScanVoices();});
   menu.Items.Add("重读上次",null,(s,e)=>Repeat());
   menu.Items.Add("退出",null,(s,e)=>{exiting=true;Close();});
   tray=new NotifyIcon{Icon=SystemIcons.Information,Text="HoverSpeak 英语发音",Visible=true,ContextMenuStrip=menu};tray.DoubleClick+=(s,e)=>ShowSettings();
   enabled.CheckedChanged+=(s,e)=>{ResetHover();if(!enabled.Checked&&!readingSelection)StopSpeech();RefreshSettings();SaveSettings();};
   selectionEnabled.CheckedChanged+=(s,e)=>{selectionRequest++;selectionPending=false;UpdateSelectionHook();RefreshSettings();SaveSettings();};
   voice.SelectedIndexChanged+=(s,e)=>{if(!changingVoice){var v=SelectedVoice();if(v!=null)preferredVoice=v.Id;RefreshDiagnostic();SaveSettings();}};
   delay.ValueChanged+=(s,e)=>{RefreshSettings();SaveSettings();};
   rate.ValueChanged+=(s,e)=>{RefreshSettings();SaveSettings();};
   test.Click+=(s,e)=>Speak("Hello. I am learning English.",false);
   scan.Click+=async(s,e)=>await ScanVoices();
   FormClosing+=(s,e)=>{if(!exiting && e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();}};
   FormClosed+=(s,e)=>{timer.Stop();selectionMonitor.Dispose();tray.Visible=false;tray.Dispose();StopSpeech();UnregisterHotKey(Handle,1);UnregisterHotKey(Handle,2);UnregisterHotKey(Handle,3);};
   shortcutsOk=RegisterHotKey(Handle,1,0x4003,0x20);shortcutsOk=RegisterHotKey(Handle,2,0x4003,0x50)&&shortcutsOk;
   shortcutsOk=RegisterHotKey(Handle,3,0x4003,0x52)&&shortcutsOk;
   status.Text=shortcutsOk?"Ctrl+Alt+空格 读单词；Ctrl+Alt+P 暂停悬停；Ctrl+Alt+R 读选中文字。":"快捷键可能被其他软件占用，悬停功能仍可用。";
   timer=new System.Windows.Forms.Timer{Interval=75};
   timer.Tick+=async(s,e)=>await TickHover();ResetHover();RefreshSettings();timer.Start();UpdateSelectionHook();
   Shown+=async(s,e)=>await ScanVoices();
  }
  Button ButtonAt(string text,int x,int y,int w,Action action){var b=new Button{Text=text,Location=new Point(x,y),Size=new Size(w,33)};b.Click+=(s,e)=>action();return b;}
  void AddLabel(string text,int x,int y){Controls.Add(new Label{Text=text,AutoSize=true,Location=new Point(x,y)});}
  void OpenLink(string url){try{Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}catch(Exception ex){MessageBox.Show("无法打开："+url+"\n"+ex.Message,"HoverSpeak");}}
  void CopyDiagnostic(){
   try{
    var lines=new List<string>{"HoverSpeak v0.3","OCR: "+(reader==null?"Unavailable":reader.Language),"WaveOut devices: "+AudioOutput.Count(),"English candidates: "+englishVoices.Count};
    foreach(var v in englishVoices)lines.Add(v.Label+" | "+(v.Usable==true?"PASS":v.Usable==false?"FAIL: "+v.Error:"Untested"));
    Clipboard.SetText(string.Join(Environment.NewLine,lines));status.Text="诊断结果已复制，可以粘贴到对话中。";
   }catch(Exception ex){status.Text="复制失败："+ex.Message;}
  }
  void ShowSettings(){Show();WindowState=FormWindowState.Normal;Activate();RefreshDiagnostic();}
  VoiceChoice SelectedVoice(){int i=voice.SelectedIndex;return i>=0&&i<englishVoices.Count?englishVoices[i]:null;}
  void Repeat(){if(!string.IsNullOrEmpty(lastWord))Speak(lastWord,false,true);}
  void RefreshSettings(){delayText.Text=(delay.Value*100)+" ms";rateText.Text=rate.Value.ToString("+0;-0;0");if(toggleItem!=null)toggleItem.Text=enabled.Checked?"暂停悬停":"恢复悬停";if(selectionItem!=null)selectionItem.Checked=selectionEnabled.Checked;}
  void RefreshDiagnostic(){
   var n=AudioOutput.Count();
   audioStatus.Text=n==0?"音频输出：未检测到传统 WaveOut 输出设备，请检查声音设置。":"音频输出：检测到 "+n+" 个 WaveOut 设备（不代表音量未静音）。";
   var selected=SelectedVoice();
   if(scanning){diagnostic.Text="正在检测英语语音并在内存中测试合成，请稍候…";return;}
   int pass=englishVoices.Count(v=>v.Usable==true);
   if(englishVoices.Count==0)diagnostic.Text="没有检测到应用可用的英语语音。点击“安装英语语音”，下载后重新检测；必要时重启本程序。";
   else if(pass==0)diagnostic.Text="检测到 "+englishVoices.Count+" 个英语语音，但合成测试均未通过。请检查语音包或音频设备。";
   else diagnostic.Text="检测到 "+englishVoices.Count+" 个英语语音，"+pass+" 个通过合成测试。当前："+(selected==null?"未选择":selected.Usable==true?"可合成":"测试失败")+"。";
   if(selected!=null && selected.Usable==false && !string.IsNullOrEmpty(selected.Error))status.Text="当前语音错误："+selected.Error;
   test.Enabled=selected!=null&&!scanning;
  }
  void FillVoiceCombo(string selectId){
   changingVoice=true;voice.BeginUpdate();
   try{
    voice.Items.Clear();foreach(var v in englishVoices)voice.Items.Add(v);
    int i=englishVoices.FindIndex(v=>v.Id==selectId);
    if(i<0||englishVoices[i].Usable==false){
     int valid=englishVoices.FindIndex(v=>v.Usable==true&&v.Lang=="en-GB");
     if(valid<0)valid=englishVoices.FindIndex(v=>v.Usable==true);
     if(valid>=0)i=valid;
    }
    if(i<0)i=englishVoices.FindIndex(v=>v.Lang=="en-GB");
    if(i<0&&englishVoices.Count>0)i=0;
    voice.SelectedIndex=i;
   }finally{voice.EndUpdate();changingVoice=false;}
  }
  async Task ScanVoices(){
   if(scanning)return;scanning=true;scan.Enabled=false;test.Enabled=false;StopSpeech();RefreshDiagnostic();
   string old=SelectedVoice()!=null?SelectedVoice().Id:preferredVoice;
   try{
    englishVoices=VoiceChoice.Find();FillVoiceCombo(old);
    foreach(var choice in englishVoices){
     try{await VoiceChoice.MakeWave(choice,"Hello",0);choice.Usable=true;choice.Error=null;}
     catch(Exception ex){choice.Usable=false;choice.Error=ex.GetType().Name+" (0x"+ex.HResult.ToString("X8")+") "+ex.Message;}
    }
    FillVoiceCombo(old);
    var selected=SelectedVoice();if(selected!=null)preferredVoice=selected.Id;
    if(englishVoices.Count>0 && englishVoices.All(v=>v.Usable==false))status.Text="语音合成失败。请选择语音查看错误，或打开声音设置、安装英语语音后重试。";
    else if(englishVoices.Count==0)status.Text="请添加英语（英国或美国）的文本转语音包。";
    else status.Text="合成检测完成。点击“播放试读”，确认是否能从扬声器听到声音。";
    SaveSettings();
   }catch(Exception ex){status.Text="检测失败："+ex.Message;}
   finally{scanning=false;scan.Enabled=true;RefreshDiagnostic();ResetHover();}
  }
  void LoadSettings(){try{var lines=File.ReadAllLines(File.Exists(config)?config:Path.Combine(Path.GetDirectoryName(config),"settings-v02.txt"));foreach(var line in lines){int sep=line.IndexOf('=');if(sep<0)continue;string key=line.Substring(0,sep),val=line.Substring(sep+1);int n;switch(key){case "enabled":enabled.Checked=val=="1";break;case "selection":selectionEnabled.Checked=val=="1";break;case "voice":preferredVoice=val;break;case "delay":if(int.TryParse(val,out n))delay.Value=Math.Max(delay.Minimum,Math.Min(delay.Maximum,n));break;case "rate":if(int.TryParse(val,out n))rate.Value=Math.Max(rate.Minimum,Math.Min(rate.Maximum,n));break;}}}catch{}}
  void SaveSettings(){try{Directory.CreateDirectory(Path.GetDirectoryName(config));File.WriteAllLines(config,new[]{"enabled="+(enabled.Checked?"1":"0"),"selection="+(selectionEnabled.Checked?"1":"0"),"voice="+preferredVoice,"delay="+delay.Value,"rate="+rate.Value});}catch{}}
  void ResetHover(){anchor=Cursor.Position;stationary=DateTime.UtcNow;attempted=false;}
  bool OverOwnWindow(Point p){return Visible&&Bounds.Contains(p);}
  bool MousePressed(){return (GetAsyncKeyState(1)&0x8000)!=0||(GetAsyncKeyState(2)&0x8000)!=0||(GetAsyncKeyState(4)&0x8000)!=0;}
  bool Moved(Point a,Point b){return Math.Abs(a.X-b.X)>5||Math.Abs(a.Y-b.Y)>5;}
  async Task TickHover(){
   var p=Cursor.Position;
   if(!enabled.Checked||reader==null||scanning||readingSelection||selectionPending||DateTime.UtcNow<hoverBlockedUntil||OverOwnWindow(p)||MousePressed()){ResetHover();return;}
   if(Moved(p,anchor)){ResetHover();return;}
   if(busy||attempted||DateTime.UtcNow-stationary<TimeSpan.FromMilliseconds(delay.Value*100))return;
   attempted=true;await Read(p,false);
  }
  async Task Read(Point p,bool manual){
   if(busy||reader==null||scanning||OverOwnWindow(p)||(!manual&&(selectionPending||readingSelection)))return;
   busy=true;
   try{
    string w=await reader.ReadAt(p);
    if(w==null||(!manual&&(!enabled.Checked||selectionPending||readingSelection||Moved(Cursor.Position,p))))return;
    if(!manual&&string.Equals(w,previousWord,StringComparison.OrdinalIgnoreCase)&&DateTime.UtcNow-lastSpoken<TimeSpan.FromSeconds(3))return;
    previousWord=w;lastSpoken=DateTime.UtcNow;lastWord=w;last.Text="最近识别："+w;Speak(w,true);
   }catch(Exception ex){status.Text="识别失败："+ex.Message;}finally{busy=false;}
  }
  void StopSpeech(){
   speechSerial++; readingSelection=false;
   if(player!=null){try{player.Stop();player.Dispose();}catch{}player=null;}
   if(playbackStream!=null){playbackStream.Dispose();playbackStream=null;}
  }
  async void Speak(string text,bool word,bool selection=false){
   if(scanning)return;
   var selected=SelectedVoice();
   if(selected==null){status.Text="已识别文字，但没有英语语音。请安装语音包。";return;}
   StopSpeech();readingSelection=selection;int serial=speechSerial;
   try{
    status.Text="正在合成："+Preview(text);
    byte[] wave=await VoiceChoice.MakeWave(selected,text,rate.Value);
    if(serial!=speechSerial||exiting)return;
    playbackStream=new MemoryStream(wave,false);
    player=new SoundPlayer(playbackStream);player.Load();player.Play();
    status.Text="语音合成成功，已提交播放："+Preview(text)+"。如听不到，请检查输出设备和音量混合器。";
    if(selection){await Task.Delay(WaveDuration(wave,text));if(serial==speechSerial){readingSelection=false;hoverBlockedUntil=DateTime.UtcNow.AddMilliseconds(650);ResetHover();}}
   }catch(Exception ex){if(serial==speechSerial){readingSelection=false;status.Text="播放/合成失败："+ex.Message+"。请检测语音或检查声音设置。";}}
  }
  static string Preview(string text){return text.Length>62?text.Substring(0,62)+"…":text;}
  static int WaveDuration(byte[] wave,string text){
   try{int bytesPerSecond=0,data=0;for(int i=12;i+8<=wave.Length;){int size=BitConverter.ToInt32(wave,i+4);if(size<0||size>wave.Length-i-8)break;string tag=System.Text.Encoding.ASCII.GetString(wave,i,4);if(tag=="fmt "&&size>=16)bytesPerSecond=BitConverter.ToInt32(wave,i+16);if(tag=="data")data=size;if(bytesPerSecond>0&&data>0)return (int)Math.Min(600000,1000.0*data/bytesPerSecond+300);i+=8+size+(size&1);}}catch{}
   return Math.Max(1200,Math.Min(600000,text.Length*100));
  }
  void UpdateSelectionHook(){
   if(selectionEnabled.Checked){if(!selectionMonitor.Start())status.Text="鼠标框选监听未能开启。请使用 Ctrl+Alt+R 手动朗读选中文字。";}
   else selectionMonitor.Dispose();
  }
  async void StartSelection(Point a,Point b,IntPtr hwnd,bool manual){
   if(scanning||(!manual&&!selectionEnabled.Checked)||hwnd==Handle||(!manual&&(OverOwnWindow(a)||OverOwnWindow(b))))return;
   int serial=++selectionRequest;selectionPending=true;hoverBlockedUntil=DateTime.UtcNow.AddMilliseconds(1600);
   try{
    await Task.Delay(manual?50:140);if(serial!=selectionRequest||exiting||SelectionMonitor.GetForegroundWindow()!=hwnd)return;
    string text=await SelectionReader.ReadAsync(a,b,manual);
    if(serial!=selectionRequest||exiting||SelectionMonitor.GetForegroundWindow()!=hwnd)return;
    if(text!=null){lastWord=text;last.Text="最近选中："+Preview(text);Speak(text,false,true);}
    else if(manual)status.Text="没有取得可朗读的选中文字；请 Ctrl+C 复制后点击“朗读剪贴板”。";
   }catch(Exception ex){if(serial==selectionRequest)status.Text="框选取词失败："+ex.Message;}
   finally{if(serial==selectionRequest){selectionPending=false;hoverBlockedUntil=DateTime.UtcNow.AddMilliseconds(500);ResetHover();}}
  }
  void ReadClipboard(){
   try{var text=Clipboard.ContainsText()?SelectionReader.Normalize(Clipboard.GetText()):null;if(text==null){status.Text="剪贴板没有英文文本，请先选中文字并 Ctrl+C。";return;}lastWord=text;last.Text="最近复制："+Preview(text);Speak(text,false,true);}
   catch(Exception ex){status.Text="读取剪贴板失败："+ex.Message;}
  }
  protected override void WndProc(ref Message m){
   if(m.Msg==0x312){
    if(m.WParam.ToInt32()==1){var p=Cursor.Position;var ignored=Read(p,true);}
    else if(m.WParam.ToInt32()==2)enabled.Checked=!enabled.Checked;
    else if(m.WParam.ToInt32()==3){var p=Cursor.Position;StartSelection(p,p,SelectionMonitor.GetForegroundWindow(),true);}
   }
   base.WndProc(ref m);
  }
 }
}

