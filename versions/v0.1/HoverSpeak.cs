using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Windows.Media.SpeechSynthesis;
using Windows.Media.Playback;
using Windows.Media.Core;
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
   var voices=VoiceChoice.Find(); Console.WriteLine("English voices: "+string.Join(", ",voices.Select(v=>v.Label))); if(voices.Count==0) throw new Exception("No English voice");
   Console.WriteLine("PASS");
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

 sealed class VoiceChoice {
  public string Label, Name, Lang;
  public VoiceInformation Modern;
  public static List<VoiceChoice> Find(){
   var list=new List<VoiceChoice>();
   try {foreach(var v in SpeechSynthesizer.AllVoices.Where(v=>v.Language.StartsWith("en-",StringComparison.OrdinalIgnoreCase)))list.Add(new VoiceChoice{Label=v.DisplayName+" ("+v.Language+")",Lang=v.Language,Modern=v});}catch{}
   try {
    using(var root=Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Speech\Voices\Tokens")) {
     if(root!=null)foreach(var key in root.GetSubKeyNames())using(var token=root.OpenSubKey(key))using(var attr=token.OpenSubKey("Attributes")) {
      if(attr==null)continue; string lang=(string)attr.GetValue("Language",""); string name=(string)token.GetValue("",key);
      int lcid;
      if(!int.TryParse(lang.Split(';')[0],System.Globalization.NumberStyles.HexNumber,null,out lcid))continue;
      string culture;try{culture=System.Globalization.CultureInfo.GetCultureInfo(lcid).Name;}catch{continue;}
      if(culture.StartsWith("en-",StringComparison.OrdinalIgnoreCase)) list.Add(new VoiceChoice{Label=name+" ("+culture+")",Name=name,Lang=culture});
     }
    }
   }catch{}
   return list;
  }
 }
 sealed class MainForm : Form {
  [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hwnd,int id,uint modifiers,uint key);
  [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd,int id);
  [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
  readonly NotifyIcon tray;
  readonly System.Windows.Forms.Timer timer;
  readonly CheckBox enabled=new CheckBox();
  readonly ComboBox voice=new ComboBox();
  readonly TrackBar delay=new TrackBar(),rate=new TrackBar();
  readonly Label delayText=new Label(),rateText=new Label(),status=new Label(),last=new Label();
  SpeechSynthesizer speaker; System.Speech.Synthesis.SpeechSynthesizer desktopSpeaker;
  readonly List<VoiceChoice> englishVoices=VoiceChoice.Find();
  MediaPlayer player; SpeechSynthesisStream speechStream; int speechSerial;
  readonly string config=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"HoverSpeak","settings.txt");
  WordReader reader;
  Point anchor;
  DateTime stationary=DateTime.UtcNow;
  bool attempted,busy,exiting;
  string previousWord="", lastWord="";
  DateTime lastSpoken=DateTime.MinValue;
  ToolStripMenuItem toggleItem;
  bool shortcutsOk;
  public MainForm() {
   Text="HoverSpeak · 悬停英语发音"; ClientSize=new Size(440,394); MinimumSize=new Size(456,433);
   Font=new Font("Microsoft YaHei UI",10); BackColor=Color.FromArgb(248,249,252); StartPosition=FormStartPosition.CenterScreen;
   var heading=new Label {Text="HoverSpeak",Font=new Font("Segoe UI",23,FontStyle.Bold),AutoSize=true,Location=new Point(22,15),ForeColor=Color.FromArgb(25,42,66)};
   var desc=new Label {Text="鼠标停在英文单词上，即可自动朗读。",AutoSize=true,Location=new Point(24,65)};
   enabled.Text="开启悬停发音"; enabled.AutoSize=true; enabled.Location=new Point(24,100); enabled.Checked=true;
   AddLabel("英语语音",24,137); voice.Location=new Point(132,133); voice.Size=new Size(282,30); voice.DropDownStyle=ComboBoxStyle.DropDownList;
   foreach(var v in englishVoices) voice.Items.Add(v.Label);
   if(voice.Items.Count>0){int i=Enumerable.Range(0,voice.Items.Count).FirstOrDefault(k=>englishVoices[k].Lang=="en-GB");voice.SelectedIndex=i;}
   AddLabel("悬停时间",24,181); delay.Location=new Point(128,176);delay.Size=new Size(230,40); delay.Minimum=3;delay.Maximum=15;delay.Value=6;delay.TickFrequency=2;delayText.Location=new Point(360,184);delayText.AutoSize=true;
   AddLabel("发音速度",24,226);rate.Location=new Point(128,220);rate.Size=new Size(230,40);rate.Minimum=-4;rate.Maximum=4;rate.Value=0;rateText.Location=new Point(360,228);rateText.AutoSize=true;
   last.Location=new Point(24,267);last.Size=new Size(390,26);last.Text="最近发音：—";last.ForeColor=Color.FromArgb(29,77,120);
   status.Location=new Point(24,294);status.Size=new Size(392,48);status.ForeColor=Color.FromArgb(80,83,92);status.Font=new Font(Font.FontFamily,9);
   var test=new Button{Text="试读",Location=new Point(24,349),Size=new Size(92,32)};
   var repeat=new Button{Text="重读上词",Location=new Point(124,349),Size=new Size(106,32)};
   var hide=new Button{Text="隐藏到托盘",Location=new Point(290,349),Size=new Size(124,32)};
   Controls.AddRange(new Control[]{heading,desc,enabled,voice,delay,delayText,rate,rateText,last,status,test,repeat,hide});
   LoadSettings();
   try { reader=new WordReader(); status.Text="本地 OCR 已就绪。Ctrl+Alt+空格主动发音；Ctrl+Alt+P 暂停/恢复。"; } catch(Exception ex){status.Text=ex.Message;enabled.Checked=false;}
   if(voice.Items.Count==0){status.Text="未安装英文桌面语音。请在 Windows 语音设置中添加英语语音。";enabled.Checked=false;}
   var menu=new ContextMenuStrip();
   menu.Items.Add("打开设置",null,(s,e)=>ShowSettings());
   toggleItem=new ToolStripMenuItem("暂停悬停",null,(s,e)=>enabled.Checked=!enabled.Checked);
   menu.Items.Add(toggleItem);
   menu.Items.Add("重读上词",null,(s,e)=>Repeat());
   menu.Items.Add("退出",null,(s,e)=>{exiting=true;Close();});
   tray=new NotifyIcon{Icon=SystemIcons.Information,Text="HoverSpeak 英语发音",Visible=true,ContextMenuStrip=menu};tray.DoubleClick+=(s,e)=>ShowSettings();
   enabled.CheckedChanged+=(s,e)=>{ ResetHover(); if(!enabled.Checked) StopSpeech(); RefreshSettings(); SaveSettings(); };
   voice.SelectedIndexChanged+=(s,e)=> {RefreshSettings();SaveSettings();};
   delay.ValueChanged+=(s,e)=>{RefreshSettings();SaveSettings();};
   rate.ValueChanged+=(s,e)=>{RefreshSettings();SaveSettings();};
   test.Click+=(s,e)=>Speak("Hello. I am learning English.",false);
   repeat.Click+=(s,e)=>Repeat();
   hide.Click+=(s,e)=>Hide();
   FormClosing+=(s,e)=>{if(!exiting && e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();}};
   FormClosed+=(s,e)=>{timer.Stop(); tray.Visible=false;tray.Dispose();StopSpeech();if(player!=null)player.Dispose();if(speaker!=null)speaker.Dispose();if(desktopSpeaker!=null)desktopSpeaker.Dispose();UnregisterHotKey(Handle,1);UnregisterHotKey(Handle,2);};
   shortcutsOk=RegisterHotKey(Handle,1,0x4003,0x20); shortcutsOk=RegisterHotKey(Handle,2,0x4003,0x50)&&shortcutsOk;
   if(!shortcutsOk && reader!=null && voice.Items.Count>0)status.Text="OCR 已就绪，但全局快捷键可能被其他程序占用。";
   timer=new System.Windows.Forms.Timer{Interval=75};
   timer.Tick+=async(s,e)=>await TickHover(); ResetHover(); RefreshSettings(); timer.Start();
  }
  void AddLabel(string text,int x,int y){Controls.Add(new Label{Text=text,AutoSize=true,Location=new Point(x,y)});}
  void ShowSettings(){Show();WindowState=FormWindowState.Normal;Activate();}
  void Repeat(){if(!string.IsNullOrEmpty(lastWord))Speak(lastWord,false);}
  void RefreshSettings(){
   delayText.Text=(delay.Value*100)+" ms";rateText.Text=rate.Value.ToString("+0;-0;0");
   if(toggleItem!=null)toggleItem.Text=enabled.Checked?"暂停悬停":"恢复悬停";
  }
  void LoadSettings(){try {var lines=File.ReadAllLines(config);foreach(var line in lines){int sep=line.IndexOf('=');if(sep<0)continue;string key=line.Substring(0,sep),val=line.Substring(sep+1);int n;switch(key){case "enabled":enabled.Checked=val=="1";break;case "voice":if(voice.Items.Contains(val))voice.SelectedItem=val;break;case "delay":if(int.TryParse(val,out n))delay.Value=Math.Max(delay.Minimum,Math.Min(delay.Maximum,n));break;case "rate":if(int.TryParse(val,out n))rate.Value=Math.Max(rate.Minimum,Math.Min(rate.Maximum,n));break;}}} catch{}}
  void SaveSettings(){try{Directory.CreateDirectory(Path.GetDirectoryName(config));File.WriteAllLines(config,new[]{"enabled="+(enabled.Checked?"1":"0"),"voice="+(voice.SelectedItem??""),"delay="+delay.Value,"rate="+rate.Value});}catch{}}
  void ResetHover(){anchor=Cursor.Position;stationary=DateTime.UtcNow;attempted=false;}
  bool OverOwnWindow(Point p){return Visible&&Bounds.Contains(p);}
  bool MousePressed(){return (GetAsyncKeyState(1)&0x8000)!=0 || (GetAsyncKeyState(2)&0x8000)!=0 || (GetAsyncKeyState(4)&0x8000)!=0;}
  bool Moved(Point a,Point b){return Math.Abs(a.X-b.X)>5||Math.Abs(a.Y-b.Y)>5;}
  async Task TickHover(){
   var p=Cursor.Position;
   if(!enabled.Checked||reader==null||voice.SelectedItem==null||OverOwnWindow(p)||MousePressed()){ResetHover();return;}
   if(Moved(p,anchor)){ResetHover();return;}
   if(busy||attempted||DateTime.UtcNow-stationary<TimeSpan.FromMilliseconds(delay.Value*100))return;
   attempted=true;await Read(p,false);
  }
  async Task Read(Point p,bool manual){
   if(busy||reader==null||voice.SelectedItem==null||OverOwnWindow(p))return;
   busy=true;
   try {
    string w=await reader.ReadAt(p);
    if(w==null || (!manual&&(!enabled.Checked||Moved(Cursor.Position,p))))return;
    if(!manual && string.Equals(w,previousWord,StringComparison.OrdinalIgnoreCase) && DateTime.UtcNow-lastSpoken<TimeSpan.FromSeconds(3))return;
    previousWord=w;lastSpoken=DateTime.UtcNow;lastWord=w;last.Text="最近发音："+w;Speak(w,true);
   } catch(Exception ex){status.Text="识别失败："+ex.Message;} finally{busy=false;}
  }
  void StopSpeech(){
   speechSerial++; if(desktopSpeaker!=null){try{desktopSpeaker.SpeakAsyncCancelAll();}catch{}}
   if(player!=null){try{player.Pause();player.Source=null;}catch{}}
   if(speechStream!=null){speechStream.Dispose();speechStream=null;}
  }
  async void Speak(string text,bool word){
   if(voice.SelectedIndex<0)return;
   try {
    StopSpeech(); int serial=speechSerial;
        var selected=englishVoices[voice.SelectedIndex];
    if(selected.Modern==null){
     if(desktopSpeaker==null)desktopSpeaker=new System.Speech.Synthesis.SpeechSynthesizer();
     desktopSpeaker.SelectVoice(selected.Name); desktopSpeaker.Rate=rate.Value; desktopSpeaker.SpeakAsync(text);return;
    }
    if(speaker==null)speaker=new SpeechSynthesizer();
    speaker.Voice=selected.Modern;
    speaker.Options.SpeakingRate=1.0+0.1*rate.Value;
    var stream=await speaker.SynthesizeTextToStreamAsync(text);
    if(serial!=speechSerial||exiting){stream.Dispose();return;}
    if(player==null)player=new MediaPlayer();
    speechStream=stream;player.Source=MediaSource.CreateFromStream(stream,stream.ContentType);player.Play();
   }catch(Exception ex){status.Text="发音失败："+ex.Message;}
  }
  protected override void WndProc(ref Message m){
   if(m.Msg==0x312){
    if(m.WParam.ToInt32()==1){var p=Cursor.Position;var ignored=Read(p,true);}
    else if(m.WParam.ToInt32()==2){enabled.Checked=!enabled.Checked;}
   }
   base.WndProc(ref m);
  }
 }
}




