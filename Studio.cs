using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Net;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using Microsoft.Win32;
using Windows.Media.Control;
using System.Drawing.Imaging;
using System.Text;
using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

[assembly: System.Reflection.AssemblyTitle("G19 Studio")]
class PanelApp : Form {

 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern SafeFileHandle CreateFile(string name,uint access,int share,IntPtr sa,int mode,int flags,IntPtr template);
 [DllImport("winusb.dll",SetLastError=true)] static extern bool WinUsb_Initialize(SafeFileHandle f,out IntPtr h);
 [DllImport("winusb.dll",SetLastError=true)] static extern bool WinUsb_SetPipePolicy(IntPtr h,byte pipe,int policy,int length,ref uint value);
 [DllImport("winusb.dll",SetLastError=true)] static extern bool WinUsb_WritePipe(IntPtr h,byte pipe,byte[] data,int size,out int count,IntPtr ov);
 [DllImport("winusb.dll")] static extern bool WinUsb_Free(IntPtr h);
 static void Check(bool ok){if(!ok)throw new Win32Exception(Marshal.GetLastWin32Error());}
 [DllImport("winusb.dll",SetLastError=true)]static extern bool WinUsb_ReadPipe(IntPtr h,byte pipe,byte[] data,int size,out int count,IntPtr ov);
 [DllImport("kernel32.dll")]static extern bool GetSystemTimes(out long idle,out long kernel,out long user);
 [DllImport("kernel32.dll")]static extern bool GlobalMemoryStatusEx([In,Out]uint[] info);
 delegate IntPtr Alloc(int n);
 static Alloc alloc=Marshal.AllocHGlobal;
 const string amd="atiadlxx.dll";
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)] [DllImport(amd)]static extern int ADL2_Main_Control_Create(Alloc a,int connected,out IntPtr ctx);
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)] [DllImport(amd)]static extern int ADL2_New_QueryPMLogData_Get(IntPtr ctx,int index,[In,Out]int[] data);
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)] [DllImport(amd)]static extern int ADL2_Main_Control_Destroy(IntPtr ctx);
 IntPtr ctx;
 int[] pm=new int[1025];
 long prevIdle,prevTotal;
 string[] values=new string[9];
 string[] names={"CPU","GPU","Memory","GPU edge","Hotspot","CPU temp","Time","Weather","Track"};
 string sensor(int i,string unit){return pm[1+i*2]!=0?pm[2+i*2]+unit:"--";}
 void Stats(){
 long a,b,c;GetSystemTimes(out a,out b,out c);
 values[0]=(100-100*(a-prevIdle)/Math.Max(1,b+c-prevTotal))+"%";prevIdle=a;prevTotal=b+c;
 uint[] mem=new uint[16];mem[0]=64;GlobalMemoryStatusEx(mem);values[2]=mem[1]+"%";
 try{if(ctx==IntPtr.Zero)ADL2_Main_Control_Create(alloc,1,out ctx);
 pm[0]=4100;if(ctx==IntPtr.Zero||ADL2_New_QueryPMLogData_Get(ctx,0,pm)!=0)Array.Clear(pm,0,pm.Length);}
 catch{Array.Clear(pm,0,pm.Length);}
 values[1]=sensor(19,"%");values[3]=sensor(8,"°C");values[4]=sensor(27,"°C");values[5]=sensor(32,"°C");
 values[6]=DateTime.Now.ToString("HH:mm");values[7]=temp;values[8]=title;
 }
 string title="Play something",artist="Spotify or another media app",temp="--",place="Choose a city",conditions="Weather is off",wind="";
 Bitmap cover;
 bool fetching;
 static async Task<T> WaitFor<T>(Windows.Foundation.IAsyncOperation<T> op){for(int i=0;i<200 && op.Status==Windows.Foundation.AsyncStatus.Started;i++)await Task.Delay(25);return op.GetResults();}
 async Task Media(){
 if(fetching)return;fetching=true;
 try{
 var mgr=await WaitFor(GlobalSystemMediaTransportControlsSessionManager.RequestAsync());
 var s=mgr.GetSessions().FirstOrDefault(x=>x.SourceAppUserModelId.IndexOf("spotify",StringComparison.OrdinalIgnoreCase)>=0)??mgr.GetCurrentSession();
 var m=s==null?null:await WaitFor(s.TryGetMediaPropertiesAsync());
 string t=m==null?"Play something":m.Title,ar=m==null?"Spotify or another media app":m.Artist;
 if(title==t&&artist==ar&&cover!=null)return;
 title=t;artist=ar;if(cover!=null)cover.Dispose();cover=null;
 if(m!=null&&m.Thumbnail!=null)using(var stream=await WaitFor(m.Thumbnail.OpenReadAsync()))using(var reader=new Windows.Storage.Streams.DataReader(stream)){if(stream.Size>16000000)return;var bytes=new byte[await WaitFor(reader.LoadAsync((uint)stream.Size))];reader.ReadBytes(bytes);using(var input=new MemoryStream(bytes))using(var img=Image.FromStream(input))cover=new Bitmap(img,146,146);}
 }catch(Exception e){Console.WriteLine(e.Message);}finally{fetching=false;}
 }
 static dynamic Json(string url){
 using(var web=new WebClient()){web.Encoding=Encoding.UTF8;return new JavaScriptSerializer().DeserializeObject(web.DownloadString(url));}}
 string city="";
 async Task Forecast(string query){
 if(query=="")return;
 try{
 var result=await Task.Run(()=>Weather(query));
 if(city!=query)return;place=result[0];temp=result[1];conditions=result[2];wind=result[3];
 }catch(Exception e){if(city==query){place=query;temp="--";conditions="Check city or connection";wind="";}Console.WriteLine(e.Message);}
 }
 static string[] Weather(string q){
 dynamic geo=Json("https://geocoding-api.open-meteo.com/v1/search?count=1&name="+Uri.EscapeDataString(q))["results"][0];
 string url=String.Format(System.Globalization.CultureInfo.InvariantCulture,"https://api.open-meteo.com/v1/forecast?latitude={0}&longitude={1}&current=temperature_2m,weather_code,wind_speed_10m,relative_humidity_2m",geo["latitude"],geo["longitude"]);
 dynamic w=Json(url)["current"];int n=w["weather_code"];
 return new string[]{geo["name"]+", "+geo["country_code"],w["temperature_2m"]+"°C",n==0?"Clear":n<3?"Partly cloudy":n==3?"Overcast":n<50?"Fog":n<60?"Drizzle":n<70?"Rain":n<80?"Snow":n<85?"Showers":n<90?"Snow showers":"Thunderstorms",w["wind_speed_10m"]+" km/h wind     "+w["relative_humidity_2m"]+"% RH"};
 }

 volatile bool done;
 volatile byte[] pending;
 volatile string connection="Connecting...";
 int sent;
 static unsafe byte[] Pack(Bitmap b){
 var data=new byte[154112];new byte[]{16,15,0,88,2,0,0,0,0,0,0,63,1,239,0,15}.CopyTo(data,0);
 var bits=b.LockBits(new Rectangle(0,0,320,240),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
 try{for(int y=0;y<240;y++){byte* p=(byte*)bits.Scan0+y*bits.Stride;
 for(int x=0;x<320;x++,p+=4){int i=512+480*x+2*y;
 data[i]=(byte)((p[1]&252)<<3|p[0]>>3);data[i+1]=(byte)((p[2]&248)|p[1]>>5);}}}
 finally{b.UnlockBits(bits);}return data;}
 void Usb(){
 while(!done)try{
 using(var f=CreateFile(Device.Display(),0xc0000000,3,IntPtr.Zero,3,0x40000000,IntPtr.Zero)){
 Check(!f.IsInvalid); IntPtr h;Check(WinUsb_Initialize(f,out h));
 try{uint timeout=1200;Check(WinUsb_SetPipePolicy(h,2,3,4,ref timeout));
 timeout=30;Check(WinUsb_SetPipePolicy(h,129,3,4,ref timeout));
 byte[] keys=new byte[2],last=null;int prev=0;
 while(!done){
 var packet=pending;int count;
 if(packet!=null&&packet!=last){Check(WinUsb_WritePipe(h,2,packet,packet.Length,out count,IntPtr.Zero));if(count!=packet.Length)throw new IOException("Short write");if(last==null)restoreLight=true;last=packet;sent++;connection="Connected   /   WinUSB";}
 if(WinUsb_ReadPipe(h,129,keys,2,out count,IntPtr.Zero)){
 if(count!=2)continue;int k=keys[0];int pressed=k&~prev;prev=k;
 if(pressed!=0)BeginInvoke(new Action(()=>Navigate(pressed)));
 }else{int err=Marshal.GetLastWin32Error();if(err!=121&&err!=1460)throw new Win32Exception(err);}
 }}finally{WinUsb_Free(h);}}
 }catch(Exception e){connection="Retrying   /   "+e.Message;System.Threading.Thread.Sleep(2000);}
 }
 string[] modes={"Dashboard","Performance","Now playing","Clock","Weather","Gallery"};
 ComboBox mode=new ComboBox(),theme=new ComboBox(),layout=new ComboBox();
 ComboBox[] slots=new ComboBox[4];
 PictureBox lcd=new PictureBox();
 NotifyIcon tray=new NotifyIcon();
 Label state,files;
 CheckBox fill,hour,rotate,start;
 NumericUpDown interval;
 TextBox town;
 string[] list=new string[0];
 int index;
 Image photo;int frames,frame;byte[] delays;
 DateTime slide,due,cycle,metrics,forecast;
 Color accent;
 Color bg=Color.FromArgb(12,18,29),card=Color.FromArgb(27,38,55),muted=Color.FromArgb(163,186,211);
 void LoadSlide(){
 if(photo!=null)photo.Dispose();photo=null;frames=frame=0;delays=null;
 if(list.Length==0)return;
 try{using(var src=File.OpenRead(list[index])){var ms=new MemoryStream();src.CopyTo(ms);ms.Position=0;photo=Image.FromStream(ms);}
 if(photo.FrameDimensionsList.Contains(FrameDimension.Time.Guid)){frames=photo.GetFrameCount(FrameDimension.Time);try{delays=photo.GetPropertyItem(0x5100).Value;}catch{}}
 files.Text=(index+1)+" / "+list.Length+"   "+Path.GetFileName(list[index]);}
 catch(Exception err){Console.WriteLine(err);files.Text="Cannot open "+Path.GetFileName(list[index]);}
 slide=DateTime.Now.AddSeconds((double)interval.Value);due=DateTime.MinValue;
 }
 [DllImport("hid.dll",SetLastError=true)] static extern bool HidD_GetFeature(SafeFileHandle f,[In,Out]byte[] data,int len);
 [DllImport("hid.dll",SetLastError=true)] static extern bool HidD_SetFeature(SafeFileHandle f,byte[] data,int len);
 static Color Light(Color? c){
 using(var f=CreateFile(Device.Lighting(),0xc0000000,3,IntPtr.Zero,3,0,IntPtr.Zero)){
 Check(!f.IsInvalid);
 byte[] data=new byte[4];data[0]=7;
 if(c.HasValue){data[1]=c.Value.R;data[2]=c.Value.G;data[3]=c.Value.B;Check(HidD_SetFeature(f,data,data.Length));}
 Check(HidD_GetFeature(f,data,data.Length));return Color.FromArgb(data[1],data[2],data[3]);}}
 bool menuOpen;
 int cursor,previous;
 Label keyLabel,lightLabel;
 Button swatch;
 TrackBar brightness;
 Color baseColor;
 static readonly System.Threading.EventWaitHandle reopen=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,@"Local\G19StudioShow");
 volatile bool restoreLight;
 DateTime retryLight;
 bool customLight;
 Color Scaled(){int v=brightness.Value;return Color.FromArgb(baseColor.R*v/100,baseColor.G*v/100,baseColor.B*v/100);}
 void ApplyLight(){
 try{
 Color target=Scaled();Color actual=Light(target);
 if(actual.ToArgb()!=target.ToArgb())throw new Exception("Colour readback mismatch");
 swatch.BackColor=actual;lightLabel.Text=String.Format("#{0:X2}{1:X2}{2:X2}    {3}%",actual.R,actual.G,actual.B,brightness.Value);
 customLight=true;restoreLight=false;if(ready)Save();
 }catch(Exception ex){lightLabel.Text=ex.Message;restoreLight=customLight;retryLight=DateTime.Now.AddSeconds(3);}
 }
 void Lighting(Settings cfg){
 TextAt("KEYBOARD LIGHTING",25,471,201);
 swatch=Put(new Button{FlatStyle=FlatStyle.Flat},25,501,51,33);
 swatch.FlatAppearance.BorderSize=0;
 brightness=Put(new TrackBar{Minimum=0,Maximum=100,TickStyle=TickStyle.None,Value=Math.Max(0,Math.Min(100,cfg.Brightness))},242,501,206,39);
 lightLabel=TextAt("",459,505,268);
 keyLabel=TextAt("LCD buttons ready",25,552,330);
 Action choose=delegate{using(var dialog=new ColorDialog{Color=baseColor,FullOpen=true,AnyColor=true}){
 if(dialog.ShowDialog(this)==DialogResult.OK){baseColor=dialog.Color;if(brightness.Value==0)brightness.Value=100;ApplyLight();}}};
 swatch.Click+=delegate{choose();};ButtonAt("Pick colour",85,500,135,choose);
 TextAt("BRIGHTNESS",249,471,152);
 brightness.Scroll+=delegate{ApplyLight();};
 customLight=cfg.CustomLight;
 baseColor=customLight?Color.FromArgb(cfg.Rgb):Color.White;
 if(customLight)ApplyLight();
 else try{baseColor=Light(null);swatch.BackColor=baseColor;lightLabel.Text=String.Format("#{0:X2}{1:X2}{2:X2}",baseColor.R,baseColor.G,baseColor.B);}
 catch(Exception ex){lightLabel.Text=ex.Message;}
 }
 void Navigate(int k){
 string[] labels={"Settings","Back","Menu","OK","Right","Left","Down","Up"};
 int bit=Array.IndexOf(new int[]{1,2,4,8,16,32,64,128},k);
 keyLabel.Text="LCD button    /    "+(bit<0?"0x"+k.ToString("X2"):labels[bit]);
 due=DateTime.MinValue;cycle=DateTime.Now.AddSeconds((double)interval.Value);
 if(k==1){menuOpen=false;Reveal();swatch.Focus();return;}
 if(k==4){menuOpen=!menuOpen;cursor=mode.SelectedIndex;return;}
 if(k==2){if(menuOpen)menuOpen=false;else mode.SelectedIndex=previous;return;}
 if(menuOpen){
 if(k==8){menuOpen=false;mode.SelectedIndex=cursor;}
 else if(bit>=4)cursor=(cursor+((k==32||k==128)?5:1))%6;
 return;}
 if(k==16||k==32)Switch(k==16?1:-1);
 else if(k==64||k==128){brightness.Value=Math.Max(0,Math.Min(100,brightness.Value+(k==128?10:-10)));ApplyLight();}
 else if(k==8){if(mode.SelectedIndex==5)Next();else{cursor=mode.SelectedIndex;menuOpen=true;}}
 }
 int activePage; void Switch(int n){mode.SelectedIndex=(mode.SelectedIndex+n+modes.Length)%modes.Length;}
 void Next(){if(list.Length>0){index=(index+1)%list.Length;LoadSlide();}}
 void Print(Graphics g,string t,int x,int y,int w,int size,Color col){
 using(var font=new Font("Segoe UI",size,FontStyle.Bold,GraphicsUnit.Pixel))
 using(var brush=new SolidBrush(col))
 using(var fmt=new StringFormat{Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap})
 g.DrawString(t??"",font,brush,new RectangleF(x,y,w,size*1.7f),fmt);}
 void Box(Graphics g,int x,int y,int w,int h,Color color){using(var brush=new SolidBrush(color))g.FillRectangle(brush,x,y,w,h);}
 Bitmap Draw(int m){
 var b=new Bitmap(320,240);var now=DateTime.Now;
 using(var g=Graphics.FromImage(b)){
 g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;g.Clear(bg);
 if(menuOpen){Print(g,"SELECT SCREEN",14,6,280,17,accent);for(int row=0;row<6;row++){int y=36+row*33;if(row==cursor)Box(g,10,y,300,31,accent);Print(g,modes[row],20,y+2,280,18,row==cursor?bg:Color.White);}return b;}
 Print(g,modes[m].ToUpperInvariant(),12,9,215,16,accent);Print(g,now.ToString("HH:mm"),251,9,68,16,muted);
 Box(g,14,39,292,2,card);
 if(m==0){
 for(int i=0;i<4;i++){
 int j=slots[i].SelectedIndex;bool grid=layout.SelectedIndex==0;
 int x=grid?12+i%2*151:12,y=grid?50+i/2*92:48+i*46;
 Box(g,x,y,grid?145:296,grid?85:41,card);
 Print(g,names[j],x+7,y+(grid?5:10),100,15,muted);
 Print(g,values[j],x+(grid?6:108),y+(grid?26:3),grid?135:181,grid&&values[j].Length<7?34:22,Color.White);}
 }else if(m==1){
 for(int i=0;i<3;i++){int y=51+i*43;Print(g,names[i],12,y,100,17,Color.White);Print(g,values[i],245,y,75,17,accent);
 Box(g,15,y+27,290,6,card);int v;if(int.TryParse(values[i].TrimEnd('%'),out v))Box(g,15,y+27,Math.Min(290,v*29/10),6,accent);}
 for(int i=0;i<3;i++){Print(g,names[i+3],12+i*101,185,99,14,muted);Print(g,values[i+3],12+i*101,204,99,19,Color.White);}
 }else if(m==2){
 if(cover!=null)g.DrawImageUnscaled(cover,87,44);else Print(g,"♪",129,52,93,79,accent);
 Print(g,title,10,188,305,19,Color.White);Print(g,artist,11,215,300,14,muted);
 }else if(m==3){
 Print(g,now.ToString(hour.Checked?"HH:mm":"hh:mm"),14,52,288,78,Color.White);
 Print(g,now.ToString(hour.Checked?"dddd, d MMMM":"tt   /   dddd, d MMM"),18,158,295,21,accent);
 Box(g,21,209,278,5,card);Box(g,21,209,278*(now.Second+1)/60,5,accent);
 }else if(m==4){
 Print(g,place,12,46,300,21,Color.White);Print(g,temp,9,70,307,53,accent);Print(g,conditions,13,141,300,20,Color.White);Print(g,wind,13,174,300,16,muted);Print(g,"Open-Meteo",13,211,250,13,muted);
 }else if(photo==null)Print(g,"Choose images in Studio",12,98,300,21,Color.White);
 else{
 g.Clear(Color.Black);g.InterpolationMode=InterpolationMode.HighQualityBicubic;
 if(frames>1)photo.SelectActiveFrame(FrameDimension.Time,frame);
 double rw=320.0/photo.Width,rh=240.0/photo.Height,s=fill.Checked?Math.Max(rw,rh):Math.Min(rw,rh);
 int w=Math.Max(1,(int)(photo.Width*s)),h=Math.Max(1,(int)(photo.Height*s));g.DrawImage(photo,(320-w)/2,(240-h)/2,w,h);
 }}
 return b;}
 string config=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"G19Studio","settings.json");
 public class Settings{
 public bool CustomLight;public int Rgb,Brightness=100;public int Mode,Theme,Layout;public int[] Slots={0,1,2,3};public bool Crop,Rotate,Clock24=true;public string City="";public string[] Photos={};public int Seconds=10;}
 bool ready;
 void Save(){
 if(!ready)return;
 try{Directory.CreateDirectory(Path.GetDirectoryName(config));
 File.WriteAllText(config,new JavaScriptSerializer().Serialize(new Settings{CustomLight=customLight,Rgb=baseColor.ToArgb(),Brightness=brightness.Value,Mode=mode.SelectedIndex,Theme=theme.SelectedIndex,Layout=layout.SelectedIndex,Slots=slots.Select(x=>x.SelectedIndex).ToArray(),Crop=fill.Checked,Rotate=rotate.Checked,Clock24=hour.Checked,City=city,Photos=list,Seconds=(int)interval.Value}));}
 catch(Exception e){state.Text=e.Message;}}
 void Tick(){
 if(reopen.WaitOne(0))Reveal();
 if(restoreLight&&customLight&&DateTime.Now>=retryLight)ApplyLight();
 var now=DateTime.Now;
 if(now>=forecast){forecast=now.AddMinutes(20);var weatherTask=Forecast(city);}
 if(now>=metrics){Stats();metrics=now.AddSeconds(1);state.Text=connection;if(mode.SelectedIndex==2||slots.Any(x=>x.SelectedIndex==8)){var mediaTask=Media();}}
 if(!menuOpen&&rotate.Checked&&now>=cycle)Switch(1);
 int m=mode.SelectedIndex;
 if(!menuOpen&&m==5&&list.Length>1&&now>=slide)Next();
 if(now<due)return;
 accent=new[]{Color.Turquoise,Color.FromArgb(255,177,95),Color.FromArgb(189,162,255)}[theme.SelectedIndex];
 var b=Draw(m);var old=lcd.Image;lcd.Image=b;if(old!=null)old.Dispose();pending=Pack(b);
 int ms=!menuOpen&&m==5?60000:1000;
 if(!menuOpen&&m==5&&frames>1){ms=delays!=null&&delays.Length>=4*frame+4?Math.Max(40,BitConverter.ToInt32(delays,frame*4)*10):100;frame=(frame+1)%frames;}
 due=now.AddMilliseconds(ms);
 }
 T Put<T>(T c,int x,int y,int w,int h) where T:Control{c.SetBounds(x,y,w,h);Controls.Add(c);return c;}
 Label TextAt(string s,int x,int y,int w){return Put(new Label{Text=s,ForeColor=muted,AutoEllipsis=true},x,y,w,25);}
 void ButtonAt(string s,int x,int y,int w,Action fn){
 var b=Put(new Button{Text=s,FlatStyle=FlatStyle.Flat,BackColor=card,Cursor=Cursors.Hand},x,y,w,34);b.FlatAppearance.BorderSize=0;b.Click+=delegate{fn();};}
 void Choice(ComboBox box,int x,int y,int w,string[] options,int selected){
 Put(box,x,y,w,32);box.DropDownStyle=ComboBoxStyle.DropDownList;box.FlatStyle=FlatStyle.Flat;box.BackColor=card;box.ForeColor=Color.White;
 box.Items.AddRange(options);box.SelectedIndex=Math.Max(0,Math.Min(options.Length-1,selected));
 box.SelectedIndexChanged+=delegate{due=DateTime.MinValue;cycle=DateTime.Now.AddSeconds((double)interval.Value);if(box==mode){menuOpen=false;previous=activePage;activePage=mode.SelectedIndex;if(activePage==5)LoadSlide();}Save();};}
 CheckBox Toggle(string caption,int x,int y,bool val){
 var c=Put(new CheckBox{Text=caption,Checked=val},x,y,175,27);c.CheckedChanged+=delegate{due=DateTime.MinValue;Save();};return c;}
 void Reveal(){Show();WindowState=FormWindowState.Normal;Activate();}
 void Pictures(string[] p){if(p.Length==0)return;list=p;index=0;if(mode.SelectedIndex==5)LoadSlide();else mode.SelectedIndex=5;Save();}
 const string run=@"Software\Microsoft\Windows\CurrentVersion\Run";
 bool quit;
 Timer timer=new Timer{Interval=32};
 PanelApp(bool hidden,bool test){
 Settings cfg=new Settings();try{cfg=new JavaScriptSerializer().Deserialize<Settings>(File.ReadAllText(config))??cfg;}catch{}
 Text="G19 Studio  |  Weathered Orchid";BackColor=bg;ForeColor=Color.White;Font=new Font("Segoe UI",10);ClientSize=new Size(750,593);MaximizeBox=false;FormBorderStyle=FormBorderStyle.FixedSingle;StartPosition=FormStartPosition.CenterScreen;
 Put(new Label{Text="G19   /   STUDIO",Font=new Font("Segoe UI",15,FontStyle.Bold),ForeColor=Color.Turquoise},24,19,255,35);
 state=TextAt(connection,395,26,330);
 Put(lcd,25,74,320,240);
 ButtonAt("<",25,330,44,()=>Switch(-1));Choice(mode,79,334,212,modes,cfg.Mode);ButtonAt(">",301,330,44,()=>Switch(1));
 TextAt("DASHBOARD",395,73,145);Choice(layout,555,69,166,new[]{"Grid","List"},cfg.Layout);
 for(int i=0;i<4;i++){slots[i]=new ComboBox();Choice(slots[i],395+i%2*167,109+i/2*36,159,names,cfg.Slots[i]);}
 TextAt("COLOUR",395,191,149);Choice(theme,555,187,166,new[]{"Lagoon","Amber","Lilac"},cfg.Theme);
 TextAt("WEATHER    /    Open-Meteo",395,234,330);
 city=cfg.City;town=Put(new TextBox{Text=city,BackColor=card,ForeColor=Color.White,BorderStyle=BorderStyle.FixedSingle},395,263,214,28);
 ButtonAt("Set city",618,258,103,()=>{city=town.Text.Trim();place=city==""?"Choose a city":"Loading...";temp="--";conditions=city==""?"Weather is off":"";wind="";forecast=DateTime.MinValue;mode.SelectedIndex=4;Save();});
 ButtonAt("Choose images",395,316,175,delegate{using(var d=new OpenFileDialog{Multiselect=true,Filter="Pictures|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff"})if(d.ShowDialog()==DialogResult.OK)Pictures(d.FileNames);});
 ButtonAt("Next photo",580,316,141,()=>{mode.SelectedIndex=5;Next();});files=TextAt("Drop images here for a slideshow",395,360,325);
 interval=Put(new NumericUpDown{Minimum=2,Maximum=3600,Value=Math.Max(2,Math.Min(3600,cfg.Seconds)),BackColor=card,ForeColor=Color.White},25,392,77,29);TextAt("seconds per slide or screen",113,394,235);
 interval.ValueChanged+=delegate{slide=cycle=DateTime.Now.AddSeconds((double)interval.Value);Save();};
 rotate=Toggle("Rotate screens",25,429,cfg.Rotate);hour=Toggle("24-hour clock",198,429,cfg.Clock24);fill=Toggle("Crop to fill",395,391,cfg.Crop);
 start=Toggle("Start at sign-in",395,429,Registry.GetValue(@"HKEY_CURRENT_USER\"+run,"G19Studio",null)!=null);
 start.CheckedChanged+=delegate{try{using(var key=Registry.CurrentUser.CreateSubKey(run)){if(start.Checked)key.SetValue("G19Studio","\""+Application.ExecutablePath+"\" --tray");else key.DeleteValue("G19Studio",false);}}catch(Exception e){MessageBox.Show(e.Message);}};
 ButtonAt("Hide to tray",580,421,141,RevealTray);
 Lighting(cfg);activePage=mode.SelectedIndex;TextAt("Close to tray   /   Exit from the tray menu",395,552,346);
 AllowDrop=true;DragEnter+=delegate(object o,DragEventArgs e){if(e.Data.GetDataPresent(DataFormats.FileDrop))e.Effect=DragDropEffects.Copy;};
 DragDrop+=delegate(object o,DragEventArgs e){Pictures((string[])e.Data.GetData(DataFormats.FileDrop));};
 tray.Icon=SystemIcons.Application;tray.Text="G19 Studio";tray.DoubleClick+=delegate{Reveal();};
 var menu=new ContextMenuStrip();menu.Items.Add("Open Studio",null,delegate{Reveal();});
 foreach(string name in modes){string local=name;menu.Items.Add(name,null,delegate{mode.SelectedItem=local;});}
 menu.Items.Add("Exit",null,delegate{quit=true;Close();});tray.ContextMenuStrip=menu;tray.Visible=!test;
 FormClosing+=delegate(object o,FormClosingEventArgs e){if(!quit&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();return;}done=true;timer.Stop();tray.Dispose();Save();if(ctx!=IntPtr.Zero)ADL2_Main_Control_Destroy(ctx);};
 list=cfg.Photos;cycle=DateTime.Now.AddSeconds(cfg.Seconds);if(list.Length>0)LoadSlide();ready=!test;
 if(hidden){Opacity=0;ShowInTaskbar=false;}
 Shown+=async delegate{
 if(hidden){Hide();ShowInTaskbar=true;Opacity=1;}
 var usbWorker=Task.Run((Action)Usb);
 if(test){try{city="";Stats();if(File.Exists("work/test.gif")){Pictures(new[]{"work/test.gif"});Console.WriteLine("GIF frames "+frames);Tick();await Task.Delay(200);due=DateTime.MinValue;Tick();await Task.Delay(200);}await Media();await Task.Delay(1050);Stats();Console.WriteLine(String.Join(" | ",values));
 for(int i=5;i>=0;i--){mode.SelectedIndex=i;Tick();await Task.Delay(300);Console.WriteLine(modes[i]+" "+connection+" "+sent);}
 Environment.ExitCode=sent>=6?0:1;}catch(Exception e){Console.WriteLine(e);Environment.ExitCode=2;}quit=true;Close();}
 else{timer.Tick+=delegate{try{Tick();}catch(Exception ex){state.Text=ex.Message;due=DateTime.Now.AddSeconds(2);}};timer.Start();}
 };
 }
 void RevealTray(){Hide();}
 [STAThread]static void Main(string[] args){
 ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;Application.EnableVisualStyles();if(args.Contains("--weather-test")){try{Console.WriteLine(String.Join(" / ",Weather("London")));}catch(Exception e){Console.WriteLine(e.Message);Environment.ExitCode=1;}return;}
 bool first;using(var mutex=new System.Threading.Mutex(true,"Local\\G19StudioApp",out first)){
 if(!first){if(!args.Contains("--tray"))reopen.Set();return;}
 Application.Run(new PanelApp(args.Contains("--tray"),args.Contains("--test")));}}
}






