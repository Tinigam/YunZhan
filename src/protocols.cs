using System;
using System.IO;
using Microsoft.Win32;

public static class CloudProtocols {
 public static bool IsCloud(string title,string value){
  const string suffix="\\云栈.exe\" \"%1\"";
  return title=="URL:云栈分享" && value!=null && value.Length>suffix.Length+3 &&
    value[0]=='"' && value[2]==':' && value[3]=='\\' &&
    value.IndexOf('"',1)==value.Length-6 &&
    value.EndsWith(suffix,StringComparison.OrdinalIgnoreCase);
 }
 public static bool Change(string scheme,string target,bool remove){
  if(scheme!="yunzhan" && scheme!="baiduyunguanjia")return false;
  using(var choice=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\Shell\Associations\UrlAssociations\"+scheme+@"\UserChoice"))
   if(choice!=null)return false;
  using(var classes=Registry.CurrentUser.OpenSubKey(@"Software\Classes",true))
   return ChangeIn(classes,scheme,target,remove);
 }
 public static bool ChangeIn(RegistryKey classes,string scheme,string target,bool remove){
  using(var root=classes.OpenSubKey(scheme,true)){
   if(root==null || root.GetValue("URL Protocol") as string!="")return false;
   using(var shell=root.OpenSubKey("shell",true))
   using(var open=shell==null?null:shell.OpenSubKey("open",true)){
    if(open==null || shell.ValueCount!=0 || open.ValueCount!=0 || shell.SubKeyCount!=1 || open.SubKeyCount!=1)return false;
    using(var cmd=open.OpenSubKey("command",true)){
     if(cmd==null || cmd.SubKeyCount!=0 || cmd.ValueCount!=1)return false;
     string old=cmd.GetValue("") as string;
     if(!IsCloud(root.GetValue("") as string,old))return false;
     if(!remove){
      if(old!=target)cmd.SetValue("",target);
      return true;
     }
     if(!String.Equals(old,target,StringComparison.OrdinalIgnoreCase)||root.ValueCount!=2||root.SubKeyCount!=1)return false;
    }
    open.DeleteSubKey("command");
   }
   root.DeleteSubKey(@"shell\open");root.DeleteSubKey("shell");
   root.DeleteValue("URL Protocol");root.DeleteValue("");
  }
  classes.DeleteSubKey(scheme);return true;
 }
}
