using System;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32;

static class Device {
    const string Prefix = @"USB\VID_046D&PID_C229&MI_00\";
    const string RegistryRoot = @"SYSTEM\CurrentControlSet\Enum\";
    public const string InterfaceId = "{8194B31E-C943-42DF-9C21-9C3BBEC199A1}";
    [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]
    static extern int CM_Get_Device_ID_ListW(string filter, [Out] char[] buffer,int length,int flags);
    [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]
    static extern int CM_Get_Device_Interface_ListW(ref Guid guid,string id,[Out] char[] buffer,int length,int flags);
    static string Single(char[] data,string prefix){
        var matches = new string(data).Split('\0').Where(x=>x.StartsWith(prefix,StringComparison.OrdinalIgnoreCase)).ToArray();
        if(matches.Length!=1)throw new Exception(matches.Length==0?"G19 interface unavailable. Connect the powered keyboard and run Setup.":"Connect only one G19.");
        return matches[0];
    }
    public static string Instance(){
        var data=new char[65536];
        if(CM_Get_Device_ID_ListW("USB",data,data.Length,0x101)!=0)throw new Exception("USB enumeration failed.");
        return Single(data,Prefix);
    }
    public static string Key(string id){return RegistryRoot+id;}
    public static string Service(string id){return (string)Registry.GetValue(@"HKEY_LOCAL_MACHINE\"+Key(id),"Service","");}
    static string Find(string id,string cls,string prefix){
        var data=new char[65536];var g=new Guid(cls);
        if(CM_Get_Device_Interface_ListW(ref g,id,data,data.Length,0)!=0)throw new Exception("Interface enumeration failed.");
        return Single(data,prefix);
    }
    public static string Display(){
        string id=Instance();
        if(!String.Equals(Service(id),"WINUSB",StringComparison.OrdinalIgnoreCase))throw new Exception("Run G19 Studio Setup to install WinUSB.");
        string prefix=@"\\?\USB#VID_046D&PID_C229&MI_00#";
        try{return Find(id,InterfaceId,prefix);}
        catch{return Find(id,"{DEE824EF-729B-4A0E-9C14-B7117D33A817}",prefix);}
    }
    public static string Lighting(){
        Instance();
        return Find(null,"{4D1E55B2-F16F-11CF-88CB-001111000030}",@"\\?\HID#VID_046D&PID_C229&MI_01&Col02#");
    }
}
