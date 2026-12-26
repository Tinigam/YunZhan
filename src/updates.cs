using System;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Web.Script.Serialization;
using System.Text.RegularExpressions;
using System.Collections.Generic;

partial class Cloud {
 const string CloudVersion="1.2.0";
 const string Releases="https://github.com/Tinigam/YunZhan/releases/";
 const string LatestApi="https://api.github.com/repos/Tinigam/YunZhan/releases/latest";
 static readonly string UpdateDir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"YunZhan","Updates");
 static readonly string optOut=Path.Combine(UpdateDir,"disabled");
 static readonly string checkedFile=Path.Combine(UpdateDir,"checked");
 static Button updateButton;
 static CheckBox autoUpdate;
 static DispatcherTimer updateClock;
 static bool updateBusy;
 internal class Package {
  public string name,url,hash,version;
  public long size;
 }
 internal static Package ReadRelease(string json){
  var data=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(json);
  string tag=(string)data["tag_name"];
  if((bool)data["draft"]||(bool)data["prerelease"]||!Regex.IsMatch(tag,@"\Av[0-9]+\.[0-9]+\.[0-9]+\z"))throw new InvalidDataException();
  string v=tag.Substring(1);
  if(new Version(v)<=new Version(CloudVersion))return null;
  string file="YunZhan-"+v+"-x64.msi",url=Releases+"download/"+tag+"/"+file;
  foreach(Dictionary<string,object> a in (System.Collections.IEnumerable)data["assets"]){
   if((string)a["name"]!=file||(string)a["browser_download_url"]!=url||(string)a["state"]!="uploaded")continue;
   string digest=a["digest"] as string;
   long size=Convert.ToInt64(a["size"]);
   if(size<1||size>300*1024*1024||digest==null||!Regex.IsMatch(digest,@"\Asha256:[0-9a-f]{64}\z"))throw new InvalidDataException();
   return new Package{name=file,url=url,version=v,hash=digest.Substring(7),size=size};
  }
  throw new InvalidDataException();
 }
 static void SetupUpdates(){
  var p=F<WrapPanel>("updateOptions");
  updateButton=Btn("检查更新",true);
  updateButton.Click+=async(s,e)=>await CheckUpdate(true);
  autoUpdate=new CheckBox{Content="自动检查",IsChecked=!File.Exists(optOut),VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(10,0,14,0)};
  autoUpdate.SetResourceReference(CheckBox.ForegroundProperty,"c172A40");
  autoUpdate.Click+=(s,e)=>{
   try{Directory.CreateDirectory(UpdateDir);if(autoUpdate.IsChecked==true)File.Delete(optOut);else File.WriteAllText(optOut,"1");}
   catch{autoUpdate.IsChecked=!File.Exists(optOut);Notice("设置未保存。");}
  };
  p.Children.Add(Caption("云栈 "+CloudVersion,14,true));p.Children.Add(autoUpdate);p.Children.Add(updateButton);
 }
 static void ScheduleUpdates(){
  if(smoke||updateClock!=null)return;
  updateClock=new DispatcherTimer{Interval=TimeSpan.FromSeconds(6)};
  updateClock.Tick+=async(s,e)=>{
   updateClock.Interval=TimeSpan.FromMinutes(15);
   if(autoUpdate.IsChecked!=true||token==""||!w.IsActive||active!=0||writing||connecting||folderBusy)return;
   var elapsed=DateTime.UtcNow-File.GetLastWriteTimeUtc(checkedFile);
   if(elapsed.TotalHours>=24||elapsed.TotalSeconds<0)await CheckUpdate(false);
  };
  updateClock.Start();
 }
 static bool UpdatePrompt(string msg,string label){
  var d=new Window{Title="云栈更新",Owner=w,Width=406,WindowStartupLocation=WindowStartupLocation.CenterOwner,ResizeMode=ResizeMode.NoResize};
  var p=new StackPanel{Margin=new Thickness(22)};d.Content=p;
  p.Children.Add(Caption(msg,15,true));
  var row=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,20,0,0)};
  var later=Btn("稍后");later.IsCancel=true;var yes=Btn(label,true);yes.Click+=(s,e)=>d.DialogResult=true;
  row.Children.Add(later);row.Children.Add(yes);p.Children.Add(row);Skin(d);
  var old=consent;consent=d;try{return d.ShowDialog()==true&&token!="";}finally{consent=old;}
 }
 internal static bool MatchesPackage(string path,Package pkg){
  using(var file=File.OpenRead(path))using(var sha=SHA256.Create()){
   return file.Length==pkg.size&&BitConverter.ToString(sha.ComputeHash(file)).Replace("-","").ToLowerInvariant()==pkg.hash;
  }
 }
 static async Task<string> FetchPackage(HttpClient client,Package pkg){
  Directory.CreateDirectory(UpdateDir);
  string target=Path.Combine(UpdateDir,pkg.name);
  if(File.Exists(target)&&await Task.Run(()=>MatchesPackage(target,pkg)))return target;
  string part=target+"."+Guid.NewGuid().ToString("N")+".part";
  try{
   using(var limit=new System.Threading.CancellationTokenSource(TimeSpan.FromMinutes(20)))
   using(var res=await client.GetAsync(pkg.url,HttpCompletionOption.ResponseHeadersRead,limit.Token)){
    res.EnsureSuccessStatusCode();
    if(res.RequestMessage.RequestUri.Scheme!="https")throw new InvalidDataException();
    using(var input=await res.Content.ReadAsStreamAsync())
    using(limit.Token.Register(()=>input.Dispose()))
    using(var output=new FileStream(part,FileMode.CreateNew,FileAccess.Write,FileShare.None,81920,true)){
     var chunk=new byte[81920];long done=0;int n;
     while((n=await input.ReadAsync(chunk,0,chunk.Length,limit.Token))!=0){
      done+=n;if(done>pkg.size)throw new InvalidDataException();
      await output.WriteAsync(chunk,0,n,limit.Token);
      updateButton.Content="下载中 "+(done*100/pkg.size)+"%";
     }
    }
   }
   if(!await Task.Run(()=>MatchesPackage(part,pkg)))throw new InvalidDataException();
   if(File.Exists(target))File.Replace(part,target,null);else File.Move(part,target);
   return target;
  }finally{if(File.Exists(part))File.Delete(part);}
 }
 static async Task CheckUpdate(bool manual){
  if(updateBusy||token=="")return;
  updateBusy=true;updateButton.IsEnabled=false;updateButton.Content="正在检查";
  bool requested=false;
  try{
   using(var client=new HttpClient(new HttpClientHandler{UseCookies=false})){
    client.Timeout=TimeSpan.FromSeconds(25);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("YunZhan/"+CloudVersion);
    var pkg=ReadRelease(await client.GetStringAsync(LatestApi));
    try{Directory.CreateDirectory(UpdateDir);File.WriteAllText(checkedFile,CloudVersion);}catch{}
    if(token==""||(!manual&&(!w.IsActive||autoUpdate.IsChecked!=true)))return;
    if(pkg==null){if(manual)Notice("已是最新版本。","云栈 "+CloudVersion);return;}
    if(!UpdatePrompt("发现新版本 "+pkg.version+"   ·   "+(pkg.size/1048576d).ToString("0.0")+" MB\n\n当前版本 "+CloudVersion+"，从 GitHub 下载。","下载更新"))return;
    requested=true;updateButton.Content="下载中";
    var msi=await FetchPackage(client,pkg);
    if(token==""||!w.IsVisible)return;
    if(active!=0||writing||connecting||folderBusy){Notice("更新已下载。请在任务暂停或完成后再次点「检查更新」。");return;}
    if(!UpdatePrompt("云栈 "+pkg.version+" 已通过 SHA-256 校验。\n\n退出云栈并运行安装包？","退出并更新"))return;
    if(active!=0||writing||connecting||folderBusy||closing||token=="")return;
    if(!MatchesPackage(msi,pkg))throw new InvalidDataException();
    Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"msiexec.exe"),"/i \""+msi+"\""){UseShellExecute=false});
    forceQuit=true;try{w.Close();}finally{forceQuit=false;}
   }
  }catch{
   if((manual||requested)&&token!=""&&w.IsVisible&&UpdatePrompt(requested?"更新未完成，请从发布页手动下载。":"检查失败，请检查网络或查看发布页。","查看发布页")){
    try{Process.Start(Releases+"latest");}catch{}
   }
  }finally{updateBusy=false;updateButton.Content="检查更新";updateButton.IsEnabled=true;}
 }
}
