using System;
using System.Windows.Forms;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using Microsoft.Win32;
[assembly: AssemblyTitle("G19 Studio Setup")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: System.Runtime.InteropServices.DefaultDllImportSearchPaths(System.Runtime.InteropServices.DllImportSearchPath.System32)]
class Installer {
    static string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","G19 Studio");
    static string app=Path.Combine(dir,"G19Studio.exe");
    const string run=@"Software\Microsoft\Windows\CurrentVersion\Run";
    static string Link(Environment.SpecialFolder folder){
        return Path.Combine(Environment.GetFolderPath(folder),"G19 Studio.lnk");
    }
    static void Shortcut(string name){
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic link=shell.CreateShortcut(name);
        link.TargetPath=app;
        link.WorkingDirectory=dir;
        link.Description="Open G19 Studio";
        link.Save();
    }
    static void Extract(string folder){
        Directory.CreateDirectory(folder);
        foreach(string file in new[]{"G19Studio.exe","Guide.txt"}){
            using(var src=Assembly.GetExecutingAssembly().GetManifestResourceStream(file))
            using(var dest=File.Create(Path.Combine(folder,file)))src.CopyTo(dest);
        }
    }
    static bool Ready(){
        try{Device.Display();return true;}catch{return false;}
    }
    static bool Ask(string question){
        return MessageBox.Show(question,"G19 Studio Setup",MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes;
    }
    [STAThread]static int Main(string[] args){
        Application.EnableVisualStyles();
        bool check=args.Length==1&&args[0]=="--check";
        try{
            if(check){
                Driver.Bind(false);
                Console.WriteLine("WinUSB model found. Current service: "+Device.Service(Device.Instance()));
                Console.WriteLine("LCD present: "+Ready()+"   RGB interface: "+(Device.Lighting()!=null));
                using(var resource=Assembly.GetExecutingAssembly().GetManifestResourceStream("G19Studio.exe"))
                    Console.WriteLine("Studio payload bytes: "+resource.Length);
                return 0;
            }
            if(args.Length==1&&args[0]=="--bind"){
                if(Ready())return 0;
                if(!Ask("Assign Microsoft WinUSB to the connected G19 LCD (046D:C229 interface 00)? This replaces its current display driver only."))return 1223;
                return Driver.Bind(true);
            }
            if(args.Length!=0)return 1;
            if(!Ask("Install G19 Studio 1.0 for this user?\n\nConnect one powered Logitech G19. Setup adds Start menu and desktop shortcuts and starts Studio in the tray at sign-in. You can turn this off in Studio.\n\nOnly LCD driver setup needs administrator approval. Memory Integrity stays unchanged."))return 0;
            if(Process.GetProcessesByName("G19Studio").Length!=0)throw new Exception("Exit G19 Studio from its tray menu, then run Setup again.");
            Device.Instance();
            bool reboot=false;
            if(!Ready()){
                Driver.Bind(false);
                using(var child=Process.Start(new ProcessStartInfo(Application.ExecutablePath,"--bind"){UseShellExecute=true,Verb="runas"})){
                    child.WaitForExit();
                    reboot=child.ExitCode==3010;
                    if(!reboot&&child.ExitCode!=0)return 1;
                }
                for(int i=0;i<20&&!reboot&&!Ready();i++)System.Threading.Thread.Sleep(250);
                if(!reboot&&!Ready())throw new Exception("LCD unavailable. Reconnect the keyboard and run Setup again.");
            }
            Extract(dir);
            Shortcut(Link(Environment.SpecialFolder.DesktopDirectory));
            Shortcut(Link(Environment.SpecialFolder.Programs));
            using(var k=Registry.CurrentUser.CreateSubKey(run))k.SetValue("G19Studio","\""+app+"\" --tray");
            if(reboot)MessageBox.Show("Installed. Restart Windows to complete LCD setup.");
            else Process.Start(new ProcessStartInfo(app){WorkingDirectory=dir});
            return 0;
        }catch(Exception e){
            if(check)Console.Error.WriteLine(e.Message);
            else MessageBox.Show(e.Message,"G19 Studio Setup",MessageBoxButtons.OK,MessageBoxIcon.Error);
            return 1;
        }
    }
}

