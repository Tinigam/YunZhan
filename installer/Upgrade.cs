using System;
using System.IO;
using Microsoft.Win32;
using Microsoft.Deployment.WindowsInstaller;
public class Upgrade {
 public static string PreviousRoot(string local){
  if(String.IsNullOrWhiteSpace(local)||!Path.IsPathRooted(local))return null;
  var folder=new DirectoryInfo(local);
  if(folder.Parent==null||!folder.Name.Equals("Local",StringComparison.OrdinalIgnoreCase))return null;
  return folder.Parent.FullName.TrimEnd('\\')+"\\";
 }
 [CustomAction]
 public static ActionResult RestoreInstall(Session s){
  try{
   using(var k=Registry.CurrentUser.OpenSubKey(@"Software\YunZhan\Installer")){
    if(k==null)return ActionResult.Success;
    string root=PreviousRoot(k.GetValue("Path") as string);
    if(root==null || !File.Exists(Path.Combine(root,@"Local\云栈.exe")))return ActionResult.Success;
    s["APPROOT"]=root;
    s["DESKTOPLINK"]=k.GetValue("Desktop")==null?"":"1";
    s["RESUMEINSTALL"]="1";
    s["ConfirmTitle"]="更新云栈";
    s["InstallText"]="更新";
   }
   return ActionResult.Success;
  }catch(Exception ex){s.Log("Install path lookup: "+ex.GetType().Name);return ActionResult.Success;}
 }
 [CustomAction]
 public static ActionResult UpdateProtocols(Session s){
  string exe=Path.Combine(s.GetTargetPath("LOCAL"),"云栈.exe");
  bool remove=s["REMOVE"]=="ALL";
  if(!remove&&!File.Exists(exe))return ActionResult.Success;
  foreach(string scheme in new[]{"yunzhan","baiduyunguanjia"}){
   try{CloudProtocols.Change(scheme,"\""+exe+"\" \"%1\"",remove);}
   catch(Exception e){s.Log("Protocol "+scheme+": "+e.GetType().Name);}
  }
  return ActionResult.Success;
 }
}
