using System;
using System.Linq;
using System.Text;
using System.IO;
using System.IO.Pipes;
using System.Windows;
using System.Windows.Controls;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32;
using Microsoft.Web.WebView2.Core;
partial class Cloud{
 static string NormalizeShare(string raw){
 if(String.IsNullOrWhiteSpace(raw)||raw.Length>4096)return null;
 var m=Regex.Match(raw,@"(?<![a-zA-Z0-9./@])https://pan\.(baidu\.com|quark\.cn)/(?:s/([a-zA-Z0-9_-]{3,160})|share/init\?surl=([a-zA-Z0-9_-]{3,160}))(?=$|[^a-zA-Z0-9_/-]|/(?:[?#]|$))",RegexOptions.IgnoreCase);
 if(!m.Success)return null;
 string domain=m.Groups[1].Value.ToLowerInvariant(),id=m.Groups[2].Value;
 if(id==""){if(domain!="baidu.com")return null;id="1"+m.Groups[3].Value;}
 var code=Regex.Match(raw.Substring(m.Index+m.Length),@"(?:[?&](?:pwd|passcode)=|(?:提取码|访问码|密码|提取碼)\s*[:：]?\s*)([a-zA-Z0-9]{4,8})(?![a-zA-Z0-9])",RegexOptions.IgnoreCase);
 return "https://pan."+domain+"/s/"+id+(code.Success?"?pwd="+code.Groups[1].Value:"");
 }
 static string Incoming(string raw){return Packet(raw);} static string pendingShare;
 static bool shareOpen;
 static Mutex shareMutex;
 static string channel="YunZhanShare_"+System.Security.Principal.WindowsIdentity.GetCurrent().User.Value;
 static bool Route(string[] args){
 string msg=args.Length==1?Incoming(args[0]):null;
 bool first;shareMutex=new Mutex(true,"Local\\"+channel,out first);
 if(!first){
 try{using(var client=new NamedPipeClientStream(".",channel,PipeDirection.Out,System.IO.Pipes.PipeOptions.None,System.Security.Principal.TokenImpersonationLevel.Identification)){
 client.Connect(2000);var bytes=Encoding.UTF8.GetBytes(msg==null?"activate":args[0]);client.Write(bytes,0,bytes.Length);client.WaitForPipeDrain();}return true;}
 catch{return true;}
 }
 pendingShare=msg;
 Task.Factory.StartNew(()=>{while(true){
 try{
 var sid=System.Security.Principal.WindowsIdentity.GetCurrent().User;
 var acl=new PipeSecurity();acl.SetAccessRuleProtection(true,false);acl.AddAccessRule(new PipeAccessRule(sid,PipeAccessRights.FullControl,System.Security.AccessControl.AccessControlType.Allow));
 using(var pipe=new NamedPipeServerStream(channel,PipeDirection.In,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous,16384,16384,acl)){
 pipe.WaitForConnection();var bytes=new byte[16384];var read=pipe.ReadAsync(bytes,0,bytes.Length);if(!read.Wait(2500))continue;
 string received=Encoding.UTF8.GetString(bytes,0,read.Result).Trim();
 if(w==null)continue;
 w.Dispatcher.BeginInvoke(new Action(()=>{Restore();
 if(received!="activate"){pendingShare=Incoming(received);OpenPending();}
 }));
 }
 }catch{Thread.Sleep(300);}
 }},TaskCreationOptions.LongRunning);
 return false;
 }
 static void OpenPending(){
 if(token==""||pendingShare==null||shareOpen||consent!=null&&consent.IsVisible||writing){if(token!=""&&pendingShare!=null)T("note").Text="收到链接，请点「通过链接下载」。";return;}
 SharePanel();
 }
 static string command{get{return "\""+System.Reflection.Assembly.GetExecutingAssembly().Location+"\" \"%1\"";}}
 static bool Ours(string scheme){
 using(var k=Registry.CurrentUser.OpenSubKey(@"Software\Classes\"+scheme+@"\shell\open\command"))return k!=null&&(string)k.GetValue("")==command;
 }
 static bool RegisterScheme(string scheme,bool enable){
 try{
 string key=@"Software\Classes\"+scheme;
 if(enable){
 using(var existing=Registry.ClassesRoot.OpenSubKey(scheme))if(existing!=null)return Ours(scheme);
 using(var choice=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\Shell\Associations\UrlAssociations\"+scheme+@"\UserChoice"))if(choice!=null)return false;
 using(var k=Registry.CurrentUser.CreateSubKey(key)){k.SetValue("","URL:云栈分享");k.SetValue("URL Protocol","");using(var sub=k.CreateSubKey(@"shell\open\command"))sub.SetValue("",command);}
 return Ours(scheme);
 }
 if(!Ours(scheme))return false;
 using(var k=Registry.CurrentUser.OpenSubKey(key,true)){
 k.DeleteSubKey(@"shell\open\command");k.DeleteSubKey(@"shell\open");k.DeleteSubKey("shell");k.DeleteValue("URL Protocol");k.DeleteValue("");
 if(k.ValueCount!=0||k.SubKeyCount!=0)return true;}
 Registry.CurrentUser.DeleteSubKey(key);return true;
 }catch{return false;}
 }
 static void SharePanel(){
 if(token==""||writing||shareOpen)return;
 shareOpen=true;int g=generation;string seed=pendingShare;pendingShare=null;
 try{
 string raw=seed??"";var parts=raw.Split('&');string initial=seed=="manual"?"":parts[0];
 var fields=System.Web.HttpUtility.ParseQueryString(String.Join("&",parts.Skip(1)));
 bool clipboardFilled=false;
 if(seed==null&&!smoke){try{if(Clipboard.ContainsText()){string parsed=NormalizeShare(Clipboard.GetText());if(parsed!=null){initial=parsed;clipboardFilled=true;}}}catch{}}
 string folder=fields["folder"]??"";string[] names=fields["names"]==null?new string[0]:js.Deserialize<string[]>(fields["names"]);
 StackPanel p;var d=Dialog("通过链接下载",310,out p);
 p.Children.Add(Caption("下载链接",17,true));
 var input=new TextBox{Text=initial,TextWrapping=TextWrapping.Wrap,AcceptsReturn=true,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Height=62,Padding=new Thickness(10,8,10,6),MaxLength=4096,BorderThickness=new Thickness(0)};
 input.SetResourceReference(Control.BackgroundProperty,"cF3F6F9");input.SetResourceReference(Control.ForegroundProperty,"c172A40");
 var frame=new Border{CornerRadius=new CornerRadius(9),Padding=new Thickness(5),Child=input,Margin=new Thickness(0,12,0,0)};frame.SetResourceReference(Border.BackgroundProperty,"cF3F6F9");p.Children.Add(frame);
 var info=Caption("",13);info.Margin=new Thickness(0,10,0,10);p.Children.Add(info);
 var checks=new StackPanel();var scroll=new ScrollViewer{Content=checks,MaxHeight=170,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};p.Children.Add(scroll);
 var row=new StackPanel{HorizontalAlignment=HorizontalAlignment.Right,Orientation=Orientation.Horizontal,Margin=new Thickness(0,10,0,0)};p.Children.Add(row);
 var cancel=Btn("取消");cancel.IsCancel=true;row.Children.Add(cancel);
 var open=Btn("下载",true);open.Margin=new Thickness(0,2,0,2);row.Children.Add(open);
 string link=null;Func<string[]> chosen=()=>checks.Children.Cast<CheckBox>().Where(c=>c.IsChecked==true).Select(c=>(string)c.Tag).ToArray();
 Action parse=()=>{
 link=NormalizeShare(input.Text);bool same=link!=null&&link==initial;
 scroll.Visibility=same&&names.Length>0?Visibility.Visible:Visibility.Collapsed;
 int n=same?chosen().Length:0;open.IsEnabled=link!=null&&(!same||names.Length==0||n>0);
 info.Text=link==null?(input.Text.Length==0?"粘贴百度或夸克分享文字，可包含提取码。":"未识别到有效分享链接。"):(link.Contains("baidu.com")?"百度网盘":"夸克网盘")+(link.Contains("?pwd=")?"  ·  已识别提取码":"")+(same&&names.Length>0?"  ·  已选 "+n+" / "+names.Length+" 项":same&&fields["manual"]=="1"?"  ·  请在分享页重新选择文件":"");};
 foreach(string name in names){var cb=new CheckBox{Tag=name,Content=new TextBlock{Text=name,TextTrimming=TextTrimming.CharacterEllipsis,MaxWidth=362},ToolTip=name,IsChecked=true,VerticalContentAlignment=VerticalAlignment.Center,Margin=new Thickness(0,5,0,5)};cb.SetResourceReference(Control.ForegroundProperty,"c172A40");cb.Click+=(s,e)=>parse();checks.Children.Add(cb);}
 input.TextChanged+=(s,e)=>{clipboardFilled=false;parse();};parse();if(clipboardFilled)info.Text+="  ·  已从剪贴板填入";
 open.Click+=(s,e)=>d.DialogResult=true;d.Loaded+=(s,e)=>{input.Focus();if(clipboardFilled)input.SelectAll();};
 if(d.ShowDialog()==true&&g==generation&&link!=null)ShareView(link,link==initial?folder:"",link==initial?chosen():new string[0],link==initial&&fields["manual"]=="1");
 }finally{shareOpen=false;}
 }

 static void ShareView(string link,string folder,string[] names,bool manual){
 bool bd=link.StartsWith("https://pan.baidu.com/"),browse=false;int g=generation;
 var d=new Window{Owner=w,Title=(bd?"百度网盘":"夸克网盘")+"  ·  通过链接下载",Width=1060,Height=740,MinWidth=720,MinHeight=500,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=w.Background,Foreground=w.Foreground,FontFamily=w.FontFamily};
 consent=d;d.Resources.MergedDictionaries.Add(w.Resources);
 var panel=new DockPanel();d.Content=panel;var bar=new DockPanel{Margin=new Thickness(14)};
 DockPanel.SetDock(bar,Dock.Top);panel.Children.Add(bar);
 var saved=Btn("已转存，前往网盘");DockPanel.SetDock(saved,Dock.Right);bar.Children.Add(saved);
 var pauseWeb=Btn("暂停");var cancelWeb=Btn("取消下载");
 foreach(var b in new[]{cancelWeb,pauseWeb}){DockPanel.SetDock(b,Dock.Right);bar.Children.Add(b);b.Visibility=Visibility.Collapsed;}
 string hintCode=link.Contains("?pwd=")?"  提取码 "+link.Split('=').Last():"";var status=Caption("正在准备下载…"+hintCode,13);
 var apply=Btn("同步勾选");DockPanel.SetDock(apply,Dock.Right);if(names.Length>0)bar.Children.Add(apply);apply.IsEnabled=false;

 bar.Children.Add(status);
 var view=new Microsoft.Web.WebView2.Wpf.WebView2();panel.Children.Add(view);
 CoreWebView2DownloadOperation currentWeb=null;
 saved.Click+=(s,e)=>{browse=true;d.Close();};
 pauseWeb.Click+=(s,e)=>{if(currentWeb==null)return;if(currentWeb.CanResume)currentWeb.Resume();else currentWeb.Pause();};
 cancelWeb.Click+=(s,e)=>{if(currentWeb!=null)currentWeb.Cancel();};
 d.Closing+=(s,e)=>{if(currentWeb!=null){if(g==generation&&Notice(d,"关闭会中断当前网页下载，继续吗？","云栈",MessageBoxButton.YesNo)!=MessageBoxResult.Yes){e.Cancel=true;browse=false;return;}currentWeb.Cancel();}};
 d.Loaded+=async(s,e)=>{
 try{
 var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(Path.GetDirectoryName(keyfile),"ShareViewer"));
 if(!d.IsVisible)return;
 var opt=env.CreateCoreWebView2ControllerOptions();opt.IsInPrivateModeEnabled=true;
 await view.EnsureCoreWebView2Async(env,opt);if(!d.IsVisible)return;
 var browser=view.CoreWebView2;browser.Settings.IsPasswordAutosaveEnabled=false;browser.Settings.IsGeneralAutofillEnabled=false;
 Func<string,bool> trusted=raw=>{Uri u;string host=bd?"baidu.com":"quark.cn";return Uri.TryCreate(raw,UriKind.Absolute,out u)&&u.Scheme=="https"&&u.IsDefaultPort&&(u.Host==host||u.Host.EndsWith("."+host,StringComparison.Ordinal));};
 browser.NavigationStarting+=(a,b)=>{if(!trusted(b.Uri)){b.Cancel=true;status.Text="外部跳转已阻止。若要求使用客户端，请转存后查看网盘。";}};
 browser.NewWindowRequested+=(a,b)=>{b.Handled=true;if(trusted(b.Uri))browser.Navigate(b.Uri);else status.Text="外部窗口已阻止，请使用转存。";};
 browser.DownloadStarting+=(a,b)=>{
 b.Handled=true;b.Cancel=true;
 if(currentWeb!=null||g!=generation)return;
 try{
 string name=SafeName(Path.GetFileName(b.ResultFilePath));
 if(String.IsNullOrWhiteSpace(name))name="下载文件";
 var picker=new SaveFileDialog{Title="确认保存网页文件",FileName=name,InitialDirectory=Directory.Exists(saveDir)?saveDir:systemDir,OverwritePrompt=false};
 if(picker.ShowDialog(d)!=true||g!=generation){status.Text="已取消保存。";return;}
 if(File.Exists(picker.FileName)){status.Text="文件已存在，请重新下载并选择其他名称。";return;}
 b.ResultFilePath=picker.FileName;
 var op=b.DownloadOperation;currentWeb=op;
 Action update=()=>{
 if(currentWeb!=op||!d.IsVisible)return;
 bool done=op.State==CoreWebView2DownloadState.Completed;
 bool stopped=op.State==CoreWebView2DownloadState.Interrupted&&!op.CanResume;
 status.Text=done?"已保存到 "+picker.FileName:stopped?"网页下载已停止":name+"   "+Size((long)op.BytesReceived)+(op.TotalBytesToReceive>0?" / "+Size((long)op.TotalBytesToReceive):"");
 pauseWeb.Content=op.CanResume?"继续":"暂停";
 if(done||stopped)currentWeb=null;
 saved.IsEnabled=currentWeb==null;pauseWeb.Visibility=cancelWeb.Visibility=currentWeb==null?Visibility.Collapsed:Visibility.Visible;
 };
 op.BytesReceivedChanged+=(x,y)=>update();op.StateChanged+=(x,y)=>update();b.Cancel=false;update();
 }catch{status.Text="无法保存，请重试或转存到网盘。";b.Cancel=true;currentWeb=null;}
 };
  int navRound=0;
 bool applying=false,attempted=false;
 Func<bool,Task> request=async auto=>{
 if(applying||!d.IsVisible||currentWeb!=null||g!=generation)return;
 applying=true;apply.IsEnabled=false;
 try{
 if(names.Length>0){
 string result=await ApplyChoice(browser,link,folder,names);
 if(!result.StartsWith("已勾选")){status.Text=result;return;}
 }
 if(!auto){status.Text="已同步选择，请核对网页中的文件。";return;}
 string code;
 using(var stream=typeof(Cloud).Assembly.GetManifestResourceStream("start.js"))using(var reader=new StreamReader(stream))code=reader.ReadToEnd();
 if(!d.IsVisible||g!=generation)return;
 string call=code+"("+js.Serialize(new Uri(link).GetLeftPart(UriPartial.Path))+","+js.Serialize(folder)+","+js.Serialize(names)+","+(manual?"true":"false")+")";
 status.Text="正在请求下载…";
 string outcome=await browser.ExecuteScriptAsync(call);
 if(outcome=="\"select\""&&d.IsVisible){await Task.Delay(350);if(!d.IsVisible||g!=generation)return;outcome=await browser.ExecuteScriptAsync(call.TrimEnd(')')+",true)");}
 if(!d.IsVisible||currentWeb!=null||status.Text!="正在请求下载…")return;
 switch(outcome){
 case "\"sent\"":status.Text="下载请求已发送，请按网盘提示完成验证或保存。";break;
 case "\"choose\"":status.Text="请选择需要的文件，再点击网页中的下载。";break;
 case "\"folder\"":status.Text="请进入原文件夹并核对下载项。";break;
 default:status.Text="请核对勾选项后点击网页中的下载。";break;
 }
 }catch{if(d.IsVisible)status.Text="请在网页上确认文件并下载。";}
 finally{applying=false;apply.IsEnabled=true;}
 };
 apply.Click+=async(a,b)=>await request(false);
 browser.NavigationCompleted+=async(a,b)=>{
 if(!b.IsSuccess||!d.IsVisible||attempted)return;apply.IsEnabled=true;
 int round=++navRound;
 try{
 for(int i=0;i<35&&d.IsVisible;i++){
 await Task.Delay(350);if(!d.IsVisible||g!=generation||round!=navRound||applying||attempted||currentWeb!=null)return;
 if(await browser.ExecuteScriptAsync("!!document.querySelector('tr.ant-table-row,dd.JS-list-view-item')")!="true")continue;
 if(round!=navRound||attempted)return;
 attempted=true;await request(true);return;
 }
 if(round==navRound&&d.IsVisible&&!attempted)status.Text="请完成登录或提取验证后选择文件下载。"+hintCode;
 }catch{}
 };
 browser.Navigate(SubPath(link,folder));


 }catch{status.Text="未能加载官方分享页，请检查 WebView2 和网络连接。";}
 };
 Skin(d);try{d.ShowDialog();}finally{view.Dispose();consent=null;}
 if(browse&&g==generation)AfterShare(bd,g);
 }
 static async void AfterShare(bool bd,int g){
 try{
 var rows=await Drives();if(g!=generation)return;
 var disk=rows.FirstOrDefault(x=>IsDrive(x,bd)&&!(bool)x["disabled"]&&!((string)x["mount_path"]).StartsWith("/.yz-login-"));
 if(disk==null){Go(2);return;}
 path=(string)disk["mount_path"];Go(0);await List(path,true);
 }catch{if(g==generation)Go(2);}
 }
}



