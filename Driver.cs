using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using System.IO;
using System.Security.Principal;
class Driver {
 const string guid=Device.InterfaceId;
 const string s="setupapi.dll";
 [DllImport(s,SetLastError=true)] static extern IntPtr SetupDiCreateDeviceInfoList(IntPtr cls,IntPtr hwnd);
 [DllImport(s,CharSet=CharSet.Unicode,SetLastError=true)] static extern bool SetupDiOpenDeviceInfo(IntPtr h,string id,IntPtr w,int flags,IntPtr d);
 [DllImport(s,CharSet=CharSet.Unicode,SetLastError=true)] static extern bool SetupDiGetDeviceInstallParams(IntPtr h,IntPtr d,IntPtr p);
 [DllImport(s,CharSet=CharSet.Unicode,SetLastError=true)] static extern bool SetupDiSetDeviceInstallParams(IntPtr h,IntPtr d,IntPtr p);
 [DllImport(s,SetLastError=true)] static extern bool SetupDiBuildDriverInfoList(IntPtr h,IntPtr d,int type);
 [DllImport(s,CharSet=CharSet.Unicode,SetLastError=true)] static extern bool SetupDiEnumDriverInfo(IntPtr h,IntPtr d,int type,int i,IntPtr r);
 [DllImport("newdev.dll",SetLastError=true)] static extern bool DiInstallDevice(IntPtr w,IntPtr h,IntPtr d,IntPtr r,int flags,out bool reboot);
 [DllImport(s,CharSet=CharSet.Unicode,SetLastError=true)] static extern bool SetupDiGetDriverInfoDetail(IntPtr h,IntPtr d,IntPtr r,IntPtr details,int size,out int required);
 static void Check(bool ok,string step){if(!ok)throw new Exception(step+" "+new Win32Exception(Marshal.GetLastWin32Error()).Message);}
 static IntPtr Mem(int size){var p=Marshal.AllocHGlobal(size); Marshal.Copy(new byte[size],0,p,size); Marshal.WriteInt32(p,size);return p;}
 public static int Bind(bool install){
 try{
 string id=Device.Instance();string key=Device.Key(id);
 
 var z=IntPtr.Zero;var h=SetupDiCreateDeviceInfoList(z,z);var d=Mem(32);var p=Mem(584);var r=Mem(1568);
 Check(SetupDiGetDeviceInstallParams(h,z,p),"Read settings");
 Marshal.WriteInt32(p,4,Marshal.ReadInt32(p,4)|0x10000);
 Marshal.WriteInt32(p,8,Marshal.ReadInt32(p,8)|0x800);string inf=Environment.GetFolderPath(Environment.SpecialFolder.Windows)+@"\INF\"+"winusb.inf";

 Marshal.Copy((inf+"\0").ToCharArray(),0,p+60,inf.Length+1);
 Check(SetupDiSetDeviceInstallParams(h,z,p),"Select INF");
 Check(SetupDiBuildDriverInfoList(h,z,1),"List drivers");
 Check(SetupDiOpenDeviceInfo(h,id,z,2,d),"Open LCD");for(int i=0;SetupDiEnumDriverInfo(h,d,1,i,r);i++){
 string name=Marshal.PtrToStringUni(r+16);Console.WriteLine(name);
 var detail=Marshal.AllocHGlobal(16384);Marshal.WriteInt32(detail,1584);int needed;
 Check(SetupDiGetDriverInfoDetail(h,d,r,detail,16384,out needed),"Check driver model");
 string section=Marshal.PtrToStringUni(detail+32);
 Marshal.FreeHGlobal(detail);
 if(!String.Equals(section,"WINUSB",StringComparison.OrdinalIgnoreCase))continue;
 if(!install)return 0;
 if(!new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator))throw new Exception("Administrator rights required");
 using(var k=Registry.LocalMachine.CreateSubKey(key+@"\Device Parameters")){
 if(k==null)throw new Exception("Cannot access LCD device parameters");
 var prior=k.GetValue("DeviceInterfaceGUIDs");
 if(prior!=null&&(!(prior is string[])||String.Join(",",(string[])prior)!=guid))throw new Exception("Existing interface GUIDs found. Stopping.");
 k.SetValue("DeviceInterfaceGUIDs",new[]{guid},RegistryValueKind.MultiString);
 bool reboot;
 if(!DiInstallDevice(z,h,d,r,0,out reboot)){
 int err=Marshal.GetLastWin32Error();
 if(install&&prior==null)k.DeleteValue("DeviceInterfaceGUIDs",false);
 throw new Win32Exception(err);}

 return reboot?3010:0;}
 }
 throw new Win32Exception(Marshal.GetLastWin32Error(),"Error "+Marshal.GetLastWin32Error()+" No matching driver in "+inf);
 }catch(Exception e){throw new Exception("LCD setup failed. "+e.Message);}}
}


