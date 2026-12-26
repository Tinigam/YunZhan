using System;
using System.IO;
using System.Net;
using System.Linq;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Net.Http;using System.Collections.Generic;using System.Web.Script.Serialization;using System.Security.Cryptography;using System.Text;using System.Threading;

partial class Cloud {
 static Window w;
 static Window consent;
 static bool connecting;
 static string CallbackToken(Uri result){
 if(result==null||result.GetLeftPart(UriPartial.Path)!="https://api.oplist.org/"||result.Fragment.Length<2)return null;
 var data=js.Deserialize<Dictionary<string,object>>(Encoding.UTF8.GetString(Convert.FromBase64String(Uri.UnescapeDataString(result.Fragment.Substring(1)))));
 if(!data.ContainsKey("driver_txt")||(string)data["driver_txt"]!="baiduyun_oa"||!data.ContainsKey("refresh_token"))return null;
 return data["refresh_token"] as string;
 }
 static async Task<string> BaiduLogin(){
 const string startUrl="https://api.oplist.org/baiduyun/requests?driver_txt=baiduyun_oa&server_use=true";
 string state=Guid.NewGuid().ToString("N"),result=null;
 bool authorized=false,started=false;
 var win=new Window{Title="百度网盘授权  ·  云栈",Owner=w,Width=820,Height=650,WindowStartupLocation=WindowStartupLocation.CenterOwner};
 consent=win;
 var box=new DockPanel();var note=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(12),Text="正在加载百度官方授权页…",Foreground=w.Foreground};DockPanel.SetDock(note,Dock.Top);box.Children.Add(note);
 var view=new Microsoft.Web.WebView2.Wpf.WebView2();box.Children.Add(view);win.Content=box;
 win.Loaded+=async(s,e)=>{
 try{
 string profile=Path.Combine(Path.GetDirectoryName(keyfile),"Authorization");
 var env=await Microsoft.Web.WebView2.Core.CoreWebView2Environment.CreateAsync(null,profile);
 if(!win.IsVisible)return;
 var opt=env.CreateCoreWebView2ControllerOptions();opt.IsInPrivateModeEnabled=true;
 await view.EnsureCoreWebView2Async(env,opt);if(!win.IsVisible)return;
 var browser=view.CoreWebView2;
 browser.Settings.IsPasswordAutosaveEnabled=false;browser.Settings.IsGeneralAutofillEnabled=false;browser.Settings.AreDevToolsEnabled=false;
 browser.NewWindowRequested+=(a,b)=>b.Handled=true;
 browser.DownloadStarting+=(a,b)=>b.Cancel=true;
 browser.WebResourceResponseReceived+=async(a,b)=>{
 if(started||b.Request.Uri!=startUrl)return;
 started=true;
 try{
 using(var data=await b.Response.GetContentAsync())
 using(var reader=new StreamReader(data)){
 var first=new Uri((string)js.Deserialize<Dictionary<string,object>>(await reader.ReadToEndAsync())["text"]);
 if(first.GetLeftPart(UriPartial.Path)!="https://openapi.baidu.com/oauth/2.0/authorize"||System.Web.HttpUtility.ParseQueryString(first.Query)["redirect_uri"]!="https://api.oplist.org/baiduyun/callback")throw new InvalidOperationException();
 if(win.IsVisible)browser.Navigate(first.AbsoluteUri+"&state="+state);
 }}catch{note.Text="授权服务无法连接，请关闭后重试。";}
 };
 browser.NavigationStarting+=(a,b)=>{
 Uri uri;if(!Uri.TryCreate(b.Uri,UriKind.Absolute,out uri)||uri.Scheme!="https"||!uri.IsDefaultPort){b.Cancel=true;return;}
 if(uri.AbsoluteUri==startUrl&&!started)return;
 if(uri.GetLeftPart(UriPartial.Path)=="https://api.oplist.org/baiduyun/callback"&&started){
 var args=System.Web.HttpUtility.ParseQueryString(uri.Query);
 authorized=args["state"]==state&&!String.IsNullOrWhiteSpace(args["code"]);
 b.Cancel=!authorized;view.Visibility=Visibility.Hidden;note.Text=authorized?"正在验证授权结果…":"已取消或授权校验未通过，请关闭窗口。";return;}
 if(uri.GetLeftPart(UriPartial.Path)=="https://api.oplist.org/"&&authorized){
 b.Cancel=true;try{result=CallbackToken(uri);}catch{result=null;}
 win.Dispatcher.BeginInvoke(new Action(()=>{if(win.IsVisible)win.Close();}));return;}
 if(!uri.Host.EndsWith(".baidu.com",StringComparison.OrdinalIgnoreCase)&&uri.Host!="baidu.com"){b.Cancel=true;return;}
 view.Visibility=Visibility.Visible;note.Text=uri.Host+"    ·    登录并授权";};
 browser.NavigationCompleted+=(a,b)=>{if(!b.IsSuccess&&!authorized)note.Text="连接中断，可关闭后重新尝试。";else if(new Uri(browser.Source).Host.EndsWith(".baidu.com"))view.Visibility=Visibility.Visible;};
 view.Visibility=Visibility.Hidden;browser.Navigate(startUrl);
 }catch{note.Text="无法打开授权页，请关闭后重试或使用手动授权。";}
 };
 await Task.Yield();
 FitAuth(win,view);Skin(win);try{win.ShowDialog();}finally{view.Dispose();consent=null;}
 return result;
 }
 static bool IsDrive(Dictionary<string,object> rec,bool bd){
 string d=(string)rec["driver"];return bd?d=="BaiduNetdisk":d=="QuarkTV"||d=="Quark";}
 static async Task<bool> ScanQuark(Dictionary<string,object> old,string root,int g){
 string stage="/.yz-login-"+Guid.NewGuid().ToString("N");
 var info=new Dictionary<string,object>{{"mount_path",stage},{"driver","QuarkTV"},{"addition",js.Serialize(new{root_folder_id="0",order_by="updated_at",order_direction="desc",link_method="download"})},{"web_proxy",true},{"webdav_policy","native_proxy"},{"enable_sign",true},{"cache_expiration",30},{"disable_index",true}};
 string id=null;bool keep=false;
 Func<Task<bool>> connect=async()=>{
 try{await Api("admin/storage/create",info);}catch(InvalidOperationException){}
 var rows=await Drives();var record=rows.FirstOrDefault(x=>(string)x["mount_path"]==stage);
 if(record==null)return false;
 id=Convert.ToString(record["id"]);
 if(g!=generation)return false;
 var match=System.Text.RegularExpressions.Regex.Match(Convert.ToString(record["status"]),@"data:image/[^;]+;base64,([A-Za-z0-9+/=]+)");
 if(!match.Success)return false;
 var picture=new Image{Width=Math.Min(256,SystemParameters.WorkArea.Height*.48),Height=Math.Min(256,SystemParameters.WorkArea.Height*.48),Margin=new Thickness(0,14,0,14)};
 using(var buf=new MemoryStream(Convert.FromBase64String(match.Groups[1].Value)))picture.Source=System.Windows.Media.Imaging.BitmapFrame.Create(buf,System.Windows.Media.Imaging.BitmapCreateOptions.None,System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
 var dlg=new Window{Owner=w,Title="夸克网盘扫码连接",Width=415,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,ResizeMode=ResizeMode.NoResize,Background=w.Background,Foreground=w.Foreground,FontFamily=w.FontFamily};
 consent=dlg;var stack=new StackPanel{Margin=new Thickness(22)};dlg.Content=stack;
 stack.Children.Add(new TextBlock{Text="请用夸克扫码",FontSize=14,TextWrapping=TextWrapping.Wrap});stack.Children.Add(picture);
 var ok=new Button{Content="已扫码，验证连接",Height=40,Background=ColorOf("166F67"),Foreground=Brushes.White};stack.Children.Add(ok);ok.Click+=(s,e)=>dlg.DialogResult=true;
 Skin(dlg);if(dlg.ShowDialog()!=true||g!=generation)return false;
 await Api("admin/storage/disable?id="+id,new{});await Api("admin/storage/enable?id="+id,new{});
 if(!await TestPath(stage)||g!=generation)return false;
 var connection=(await Drives()).First(x=>Convert.ToString(x["id"])==id);
 if(old==null){
 connection["mount_path"]=root;connection["disable_index"]=false;
 await Api("admin/storage/update",connection);keep=true;
 }else{
 var updated=new Dictionary<string,object>(old);
 updated["driver"]="QuarkTV";updated["addition"]=connection["addition"];updated["disabled"]=false;updated["web_proxy"]=true;
 try{await Api("admin/storage/update",updated);if(await TestPath(root))return true;}catch{}
 await Api("admin/storage/update",old);return false;}
 return await TestPath(root);
 };
 bool result=false;try{result=await connect();}catch{}
 consent=null;
 if(!keep&&id!=null&&token!=""){
 try{var tmp=(await Drives()).FirstOrDefault(x=>Convert.ToString(x["id"])==id&&(string)x["mount_path"]==stage);
 if(tmp!=null)await Api("admin/storage/delete?id="+id,new{});}catch{}
 }return result;
 }





 
 static string dir=AppDomain.CurrentDomain.BaseDirectory, exe=Path.Combine(dir,"openlist.exe"), url="http://127.0.0.1:5244";
 static bool online,busy,smoke;
 static int active;
 static string[] ids={"files","downloads","storage","manage"}, labels={"文件","传输","网盘管理","设置"}, glyph={"\uE8B7","\uE896","\uE753","\uE713"}, routes={"/","","/@manage/storages","/@manage"};
 static T F<T>(string id) where T:class{return w.FindName(id) as T;}
 static Button B(string s){return F<Button>(s);}
 static Brush Paint(string s){return (Brush)new BrushConverter().ConvertFromString(s);}
 static Process Find(){return Process.GetProcessesByName("openlist").FirstOrDefault(p=>{try{return String.Equals(p.MainModule.FileName,exe,StringComparison.OrdinalIgnoreCase);}catch{return false;}});}
 static Process Run(string arg,bool capture){return Process.Start(new ProcessStartInfo(exe,arg){WorkingDirectory=dir,UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=capture});}
 static async Task<bool> Ping(){try{var r=(HttpWebRequest)WebRequest.Create(url+"/api/public/init_status");r.Proxy=null;r.Timeout=1200;return await Task.Run(()=>{using(var a=r.GetResponse())using(var s=new StreamReader(a.GetResponseStream()))return s.ReadToEnd().Contains("initialized");});}catch{return false;}}
 class Item{ public ImageSource ProviderLogo{get;set;} public string Name{get;set;} public string Icon{get;set;} public string Date{get;set;} public string Size{get;set;} public long length{get;set;}public bool folder; public bool IsFolder{get{return folder;}}public string Action{get{return folder?"打开":"下载";}}public string sign,stamp;}
 static string token="",path="/",keyfile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"YunZhan","session.bin");
 static int generation;
 static JavaScriptSerializer js=new JavaScriptSerializer{MaxJsonLength=30000000};
 static HttpClient http=new HttpClient(new HttpClientHandler{UseProxy=false,AllowAutoRedirect=false}){Timeout=TimeSpan.FromSeconds(40)};
 static TextBlock T(string id){return F<TextBlock>(id);}
 static void Show(string id,bool visible){F<UIElement>(id).Visibility=visible?Visibility.Visible:Visibility.Collapsed;}
 static bool Yes(string msg){return Notice(w,msg,"云栈",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes;}
 static async Task<dynamic> Api(string method,object body,CancellationToken ct=default(CancellationToken)){
 var req=new HttpRequestMessage(body==null?HttpMethod.Get:HttpMethod.Post,url+"/api/"+method);
 if(token!="")req.Headers.TryAddWithoutValidation("Authorization",token);
 if(body!=null)req.Content=new StringContent(js.Serialize(body),Encoding.UTF8,"application/json");
 using(var res=await http.SendAsync(req,ct)){
 dynamic r=js.DeserializeObject(await res.Content.ReadAsStringAsync());
 if(r["code"]!=200)throw new InvalidOperationException("请求未完成 ("+r["code"]+")，请检查登录、网盘授权或稍后再试。");
 return r["data"];}
 }
 static string[] colors="156B62,166F67,167E72,172A40,233A50,44586F,607789,62778B,63788C,64778A,708299,8394A9,E1F3EE,E3E9EE,E5EAF1,E8EEEF,F1F6F6,F3F6F9,F4F7F9,F4F8F9,F6F8FB,FFFFFF".Split(','); static Process owned;
 
 static bool dark;
 
 [System.Runtime.InteropServices.DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr hwnd,int key,ref int value,int size);
 static void Theme(){Dismiss();
 dark=appearance==2||appearance==0&&Convert.ToInt32(Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1))==0;
 foreach(string k in colors){
 string c=k;
 if(dark)switch(k){
 case "FFFFFF":c="151516";break;
 case "F1F6F6":case "F6F8FB":c="121213";break;
 case "F3F6F9":case "F4F7F9":case "F4F8F9":c="232325";break;
 case "E3E9EE":case "E5EAF1":case "E8EEEF":c="353538";break;
 case "E1F3EE":case "E2F1EE":c="21473F";break;
 case "156B62":case "167E72":c="6ADDC3";break;
 case "166F67":c="126F63";break;
 case "172A40":case "233A50":case "44586F":c="F5F5F3";break;
 default:c="B2B2B9";break;}
 w.Resources["c"+k]=Paint("#"+c);}
 int mode=dark?1:0;DwmSetWindowAttribute(new System.Windows.Interop.WindowInteropHelper(w).Handle,20,ref mode,4);
 Personalize();w.Resources["cnavAccent"]=dark&&accent==0?Paint("#BEED68"):ColorOf("166F67");w.Resources["cnavText"]=dark&&accent==0?Paint("#14170F"):Brushes.White;if(dark&&accent==0)w.Resources["c156B62"]=Paint("#BEED68");recentKey=null;T("appearance").Text=tones[accent][0]+"   /   "+(dark?"深色":"浅色");Nav();
 }
 static void Nav(){B("overview").Background=page==4?ColorOf("navAccent"):Brushes.Transparent;B("overview").Foreground=page==4?ColorOf("navText"):ColorOf("44586F");for(int i=0;i<4;i++){
 B(ids[i]).Background=i==page?ColorOf("navAccent"):Brushes.Transparent;
 B(ids[i]).Foreground=i==page?ColorOf("navText"):ColorOf("44586F");}}
 static string prefsFile=Path.ChangeExtension(keyfile,"folders");
 static string systemDir,saveDir;static bool ask;
 static void SaveLocation(string location,bool prompt){
 try{
 if(!Directory.Exists(location)){Notice("该目录无法访问，请选择其他文件夹。");return;}
 Directory.CreateDirectory(Path.GetDirectoryName(prefsFile));
 File.WriteAllLines(prefsFile,new[]{location,prompt.ToString()},Encoding.UTF8);
 saveDir=location;ask=prompt;LocationInfo();
 }catch{Notice("无法保存设置，请检查目录权限。");LocationInfo();}
 }
 static void LocationInfo(){
 T("dirPath").Text=saveDir;T("dirPath").ToolTip=saveDir;F<CheckBox>("askDir").IsChecked=ask;
 T("dirInfo").Text=ask?"":"同名文件自动编号";
 }
 static string PickDirectory(string description){
 using(var dlg=new System.Windows.Forms.FolderBrowserDialog{Description=description,SelectedPath=saveDir,ShowNewFolderButton=true}){
 return dlg.ShowDialog()==System.Windows.Forms.DialogResult.OK?dlg.SelectedPath:null;}
 }
 static void SetupLocation(){
 string fallback=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads");
 systemDir=Environment.ExpandEnvironmentVariables((string)Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders","{374DE290-123F-4565-9164-39C4925E467B}",fallback)??fallback);
 saveDir=systemDir;ask=false;
 try{var p=File.ReadAllLines(prefsFile);if(p.Length==2&&Path.IsPathRooted(p[0])){saveDir=p[0];ask=p[1]=="True";}}catch{}
 LocationInfo();
 B("changeDir").Click+=(s,e)=>{var p=PickDirectory("选择默认下载文件夹");if(p!=null)SaveLocation(p,ask);};
 B("openDir").Click+=(s,e)=>{if(Directory.Exists(saveDir))Process.Start("explorer.exe","\""+saveDir+"\"");else Notice("下载目录不可用，请重新选择。");};
 B("resetDir").Click+=(s,e)=>SaveLocation(systemDir,ask);
 F<CheckBox>("askDir").Click+=(s,e)=>SaveLocation(saveDir,F<CheckBox>("askDir").IsChecked==true);
 }
 static async Task Start(){
 EnsureLocalData();online=false;if(Find()==null&&!await Ping())owned=Run("server",false);
 for(int i=0;i<24;i++){if(await Ping()&&Find()!=null){online=true;break;}await Task.Delay(180);}
 if(!online)throw new IOException("本机后端启动失败，请检查 5244 端口。");
 T("status").Text="●  本机已连接";B("power").Content="停止后端";
 T("lifecycle").Text=owned==null?"后台独立运行":"随云栈启停";
 }
 static void Clear(){Dismiss();pendingShare=token==""?pendingShare:null;clip=null;provider="";mount="";loading=false;generation++;if(consent!=null&&consent.IsVisible)consent.Close();seq++;Show("nav",false);Show("body",false);token="";Show("login",true);Show("hello",true);F<ListBox>("list").ItemsSource=null;F<StackPanel>("accounts").Children.Clear();T("mounts").Text="";path="/";T("tip").Text="请完成系统身份验证。";}
 static async void Unlock(){
 if(busy||token!="")return;busy=true;int g=generation;B("hello").IsEnabled=false;Show("hello",false);T("tip").Text=skipHello?"正在连接…":"正在验证…";
 try{
 Show("pinOptions",false);
 if(!await Gate()||g!=generation){if(g==generation){if(T("tip").Text.Contains("正在"))T("tip").Text="验证未完成";Show("pinOptions",true);}return;}
 T("tip").Text="正在连接…";await Start();if(g!=generation)return;await FirstUse();if(g!=generation)return;
 using(var proc=Run("admin token",true)){
 var output=await proc.StandardOutput.ReadToEndAsync();proc.WaitForExit();
 var match=System.Text.RegularExpressions.Regex.Match(output,@"Admin token:\s*(\S+)");
 if(!match.Success||g!=generation){T("tip").Text="无法连接本机网盘，请检查程序文件。";return;}
 token=match.Groups[1].Value;
 }
 dynamic me=await Api("me",null);if(g!=generation)return; owner=me["username"];bool admin=owner=="admin";B("add").IsEnabled=B("storage").IsEnabled=B("power").IsEnabled=admin;
 Show("login",false);Show("nav",true);Show("lock",!skipHello&&!disabledByPolicy);Personalize();Show("body",true);Recover();LoadHistory();ReadQueue();if(g!=generation)return;Go(4);w.Activate();OpenPending();ScheduleUpdates();
 }catch(Exception ex){token="";T("tip").Text="解锁未完成，请检查 Windows Hello 与本机服务。  "+ex.HResult.ToString("X");}finally{busy=false;B("hello").IsEnabled=true;Show("hello",token=="");}
 }
 static ImageSource bdIcon,quarkIcon;
 static ImageSource Brand(bool bd){
 if(bd&&bdIcon!=null)return bdIcon;if(!bd&&quarkIcon!=null)return quarkIcon;
 using(var stream=typeof(Cloud).Assembly.GetManifestResourceStream(bd?"baidu.ico":"quark.png")){
 var frames=System.Windows.Media.Imaging.BitmapDecoder.Create(stream,System.Windows.Media.Imaging.BitmapCreateOptions.PreservePixelFormat,System.Windows.Media.Imaging.BitmapCacheOption.OnLoad).Frames;
 var f=frames.OrderByDescending(i=>i.PixelWidth).First();f.Freeze();if(bd)bdIcon=f;else quarkIcon=f;return f;}
 } static TextBlock Caption(string text,int size=14,bool strong=false){
 var t=new TextBlock{Text=text,FontSize=size,TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center,FontWeight=strong?FontWeights.SemiBold:FontWeights.Normal};
 t.SetResourceReference(TextBlock.ForegroundProperty,strong?"c172A40":"c63788C");return t;}
 static Button Btn(string label,bool primary=false){
 var b=new Button{Content=label,Height=35,Margin=new Thickness(0,2,8,2),FontSize=13};
 b.SetResourceReference(Button.BackgroundProperty,primary?"c166F67":"cF3F6F9");if(primary)b.Foreground=Brushes.White;
 return b;
 }
 static async Task<List<Dictionary<string,object>>> Drives(){
 dynamic all=await Api("admin/storage/list",null);var set=new List<Dictionary<string,object>>();
 foreach(dynamic entry in all["content"]??new object[0])set.Add((Dictionary<string,object>)entry);return set;
 }
 static async void LoadDrives(){
 int stamp=seq;var panel=F<StackPanel>("accounts");panel.Children.Clear();T("mounts").Text="正在读取连接…";
 try{var drives=await Drives();if(stamp!=seq||token=="")return;
 RenderAccounts(drives);
 }catch{T("mounts").Text="读取连接失败，请点「刷新状态」重试。";}
 }
 static void RenderAccounts(List<Dictionary<string,object>> rows){
 int linked=0;F<StackPanel>("accounts").Children.Clear();
 foreach(bool bd in new[]{true,false}){
 string driver=bd?"BaiduNetdisk":"Quark";
 var entry=rows.FirstOrDefault(a=>IsDrive(a,bd)&&!((string)a["mount_path"]).StartsWith("/.yz-login-"));
 if(entry!=null&&Convert.ToString(entry["status"])=="work"&&!(bool)entry["disabled"])linked++;
 AccountCard(bd,entry);
 }
 T("mounts").Text="已连接 "+linked+" / 2";
 }
 static async void Shortcut(bool bd){if(writing)return;
 int g=generation;try{var rows=await Drives();if(g!=generation)return;
 var target=rows.FirstOrDefault(x=>IsDrive(x,bd)&&!((string)x["mount_path"]).StartsWith("/.yz-login-"));
 if(target==null||(bool)target["disabled"]){Go(2);return;}
 path=(string)target["mount_path"];Go(0);}catch{Go(2);}
 }
 static async Task<bool> TestPath(string root){
 try{await Api("fs/list",new{path=root,page=1,per_page=1,refresh=true});return true;}catch{return false;}
 }
 static void AccountCard(bool bd,Dictionary<string,object> old){
 string name=bd?"百度网盘":"夸克网盘",driver=bd?"BaiduNetdisk":"Quark",root=old==null?"/"+name:(string)old["mount_path"];
 bool ok=old!=null&&(string)old["status"]=="work"&&!(bool)old["disabled"];
 var card=new Border{CornerRadius=new CornerRadius(13),Padding=new Thickness(19,16,19,16),Margin=new Thickness(0,0,0,16),BorderThickness=new Thickness(1)};
 card.SetResourceReference(Border.BorderBrushProperty,"cE5EAF1");F<StackPanel>("accounts").Children.Add(card);
 var content=new StackPanel();card.Child=content;
 var head=new DockPanel();content.Children.Add(head);
 var status=Caption(old==null?"尚未连接":ok?"●  已连接":(bool)old["disabled"]?"已停用":"需重新授权",13,true);
 status.SetResourceReference(TextBlock.ForegroundProperty,ok?"c156B62":"c708299");DockPanel.SetDock(status,Dock.Right);head.Children.Add(status);
 var logo=new Image{Width=40,Height=40,Source=Brand(bd),Margin=new Thickness(0,0,14,0)};RenderOptions.SetBitmapScalingMode(logo,BitmapScalingMode.HighQuality); head.Children.Add(logo);var titles=new StackPanel();head.Children.Add(titles);
 titles.Children.Add(Caption(name,17,true));titles.Children.Add(Caption(bd?"百度网页登录  ·  OpenList 授权":(old!=null&&(string)old["driver"]=="Quark"?"网页登录  ·  可管理文件":"扫码只读  ·  网页读写"),12));
 var row=Caption(old==null?"尚未连接":"位置  /  "+root.TrimStart('/')+"     ·     "+(ok?"可浏览和下载":"连接异常"),13);
 row.Margin=new Thickness(0,14,0,12);content.Children.Add(row);
 var actions=new WrapPanel();content.Children.Add(actions);
 var open=Btn("打开文件",true);var test=Btn("测试连接");var edit=Btn(old==null?"连接"+name:"重新授权",old==null);
 if(old!=null){actions.Children.Add(open);actions.Children.Add(test);open.IsEnabled=ok;test.IsEnabled=!(bool)old["disabled"];}
 actions.Children.Add(edit);
 var editor=new StackPanel{Visibility=Visibility.Collapsed,Margin=new Thickness(0,12,0,0)};content.Children.Add(editor);
 editor.Children.Add(Caption(bd?"在授权页选择「百度网盘 · 验证登录」，使用 OpenList 参数并授权。复制刷新令牌后在下方粘贴。":"在夸克官网登录后，仅在允许第三方接入时使用自己的 Cookie。此凭据相当于登录权限，请勿分享。",13));
 var links=new WrapPanel{Margin=new Thickness(0,8,0,9)};editor.Children.Add(links);
 var auth=Btn(bd?"打开百度授权页 ↗":"打开夸克网页版 ↗");var help=Btn("授权说明 ↗");links.Children.Add(auth);links.Children.Add(help);
 auth.Click+=(s,e)=>Process.Start(bd?"https://api.oplist.org/":"https://pan.quark.cn/");help.Click+=(s,e)=>Process.Start("https://doc.oplist.org/guide/drivers/"+(bd?"baidu":"quark"));
 editor.Children.Add(Caption(bd?"刷新令牌（Refresh Token）":"Cookie",13,true));
 var input=new PasswordBox{Padding=new Thickness(10),Margin=new Thickness(0,7,0,10),MaxLength=65536};
 input.SetResourceReference(Control.BackgroundProperty,"cF3F6F9");input.SetResourceReference(Control.ForegroundProperty,"c172A40");input.SetResourceReference(Control.BorderBrushProperty,"cE5EAF1");
 editor.Children.Add(input);
 var buttons=new WrapPanel();editor.Children.Add(buttons);var save=Btn("保存并验证",true);var cancelEdit=Btn("取消");buttons.Children.Add(save);buttons.Children.Add(cancelEdit);
 var notice=Caption("",13);notice.Margin=new Thickness(0,6,0,0);editor.Children.Add(notice);
 var login=Btn(bd?(old==null?"网页登录":"网页登录换绑"):"扫码只读",old==null);
 actions.Children.Insert(0,login);
 edit.Content="手动配置";edit.SetResourceReference(Button.BackgroundProperty,"cF3F6F9");edit.SetResourceReference(Button.ForegroundProperty,"c172A40");
 bool automatic=false; if(!bd){
 var web=Btn("网页登录 · 读写",true);actions.Children.Insert(0,web);
 web.Click+=async(s,e)=>{
 if(connecting||writing)return;
 if(folderBusy||current!=null||waiting.Count>0){row.Text="请先结束下载任务。";return;}
 if(old!=null&&!Yes("使用本次网页登录替换原来的夸克连接？"))return;
 int g=generation;connecting=true;
 try{string value=await QuarkLogin();if(value==null||g!=generation||page!=2)return;
 automatic=true;editor.Visibility=Visibility.Visible;actions.Visibility=Visibility.Collapsed;input.Password=value;save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));}
 catch{row.Text="网页登录未完成。";}
 finally{automatic=false;connecting=false;}
 };
 }
 login.Click+=async(s,e)=>{
 if(connecting||writing)return;
 if(folderBusy||writing||active!=0||current!=null||waiting.Count>0){row.Text="请先完成或取消已有下载再更换授权。";return;}
 if(old!=null&&!Yes("验证通过后替换"+name+"的现有授权，继续吗？"))return;
 int g=generation;connecting=true;login.IsEnabled=edit.IsEnabled=false;
 row.Text=bd?"正在连接百度授权服务…":"正在获取夸克登录二维码…";
 try{
 if(bd){
 string value=await BaiduLogin();if(g!=generation||page!=2)return;
 if(value==null){row.Text="已取消或未收到百度授权，原连接保持不变。";return;}
 automatic=true;editor.Visibility=Visibility.Visible;actions.Visibility=Visibility.Collapsed;
 input.Password=value;save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));automatic=false;
 }else{
 bool linked=await ScanQuark(old,root,g);
 if(g!=generation)return;
 if(linked){if(page==2)LoadDrives();T("note").Text="夸克网盘已通过扫码连接。";}
 else row.Text="扫码未完成。可重试，或使用手动配置。";
 }
 }catch{row.Text="未能完成授权，请检查网络或改用手动配置。";}
 finally{automatic=false;connecting=false;login.IsEnabled=edit.IsEnabled=true;}
 };

 edit.Click+=(s,e)=>{editor.Visibility=Visibility.Visible;actions.Visibility=Visibility.Collapsed;input.Focus();input.BringIntoView();};
 cancelEdit.Click+=(s,e)=>{input.Clear();editor.Visibility=Visibility.Collapsed;actions.Visibility=Visibility.Visible;};
 open.Click+=(s,e)=>{path=root;Go(0);};
 test.Click+=async(s,e)=>{test.IsEnabled=false;row.Text="正在验证目录访问…";bool valid=await TestPath(root);row.Text=(valid?"验证通过   ·   ":"无法读取目录，请检查授权   ·   ")+DateTime.Now.ToString("HH:mm:ss")+"    "+root;open.IsEnabled=valid;test.IsEnabled=true;};
 save.Click+=async(s,e)=>{
 if(folderBusy||writing||active!=0||current!=null||waiting.Count>0){notice.Text="请在当前下载和等待任务结束后更换授权。";return;}
 string value=input.Password.Trim();if(value.Length<10||value.StartsWith("http",StringComparison.OrdinalIgnoreCase)||(!bd&&!value.Contains("="))){notice.Text="请检查凭据格式，不要粘贴网址。";return;}
 if(old!=null&&!automatic&&!Yes("替换"+name+"现有授权并验证连接？"))return;
 int g=generation;save.IsEnabled=cancelEdit.IsEnabled=false;input.Clear();notice.Text="正在保存并测试访问…";
 bool changed=false,failed=false;try{
 try{
 dynamic inf=await Api("admin/driver/info?driver="+driver,null);if(g!=generation)return;
 var cfg=new Dictionary<string,object>();
 if(old!=null&&(string)old["driver"]==driver)cfg=js.Deserialize<Dictionary<string,object>>((string)old["addition"]);
 else foreach(dynamic f in inf["additional"]){string val=Convert.ToString(f["default"]);object v=val;if(f["type"]=="bool")v=val=="true";if(f["type"]=="number")v=String.IsNullOrEmpty(val)?0:Convert.ToInt32(val);cfg[f["name"]]=v;}
 if(bd){cfg.Remove("AccessToken");cfg["refresh_token"]=value;cfg["use_online_api"]=true;cfg["download_api"]="official";}
 else cfg["cookie"]=System.Text.RegularExpressions.Regex.Replace(value,"^Cookie:\\s*","",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
 var data=old==null?new Dictionary<string,object>{{"mount_path",root},{"driver",driver},{"web_proxy",true},{"webdav_policy","native_proxy"},{"enable_sign",true},{"cache_expiration",30}}:new Dictionary<string,object>(old);
 data["driver"]=driver;data["addition"]=js.Serialize(cfg);data["disabled"]=false;
 await Api(old==null?"admin/storage/create":"admin/storage/update",data);changed=true;
 if(!await TestPath(root))throw new IOException();
 if(g==generation&&page==2){LoadDrives();T("note").Text=name+"已连接，目录验证成功。";}
 }catch{
 notice.Text="未能验证连接，请检查网络并重新登录。";failed=true;}
 if(failed&&old!=null&&changed&&token!=""){try{await Api("admin/storage/update",old);notice.Text+=" 已恢复原配置。";}catch{notice.Text+=" 请重新检查原配置。";}}
 }finally{save.IsEnabled=cancelEdit.IsEnabled=true;}
 };
 }


 static string Size(long n){double a=n;int i=0;while(a>=1024&&i<4){i++;a/=1024;}return a.ToString("0.#")+" "+new[]{"B","KB","MB","GB","TB"}[i];}
 static string Join(string name){return path.TrimEnd('/')+"/"+name;}
 static int page,seq;
 static async void Go(int n){
 if(token==""||writing)return;page=n;seq++;Show("dashboard",n==4);Show("section",n!=4);Nav();if(n==4){F<StackPanel>("accounts").Children.Clear();Overview();return;}Show("findBar",n==0);Show("recheck",n==2);Show("options",n==1);
 for(int i=0;i<4;i++){Show(new[]{"browse","tasks","drives","prefs"}[i],i==n);B(ids[i]).Background=Paint(i==n?"#E0F3EE":"Transparent");B(ids[i]).Foreground=Paint(i==n?"#096B5E":"#435970");}
 foreach(string id in new[]{"back","reload","save"})Show(id,n==0);
 T("heading").Text=labels[n];T("note").Text="";
 if(n==0)await List(path,false);if(n==1){if(current==null&&waiting.Count==0&&finished.Count>0)doneTab=true;RefreshQueue();}if(n==1&&current==null&&dest==null)T("mode").Text="按顺序下载";
 Nav();
 if(n==2)LoadDrives();else F<StackPanel>("accounts").Children.Clear(); } static async Task List(string target,bool refresh){
 if(writing)return;int q=++seq;loading=true;provider="";mount="";var box=F<ListBox>("list");box.ItemsSource=null;Tools();T("note").Text="正在读取…";
 try{
 var drives=await Drives();if(q!=seq)return;if(target=="/"&&drives.Count==0){loading=false;path="/";T("path").Text="";B("back").IsEnabled=false;Selection();T("note").Text="尚未添加网盘，请在「网盘管理」连接百度或夸克。";return;}var drive=target=="/"?null:drives.Where(a=>Inside(target,(string)a["mount_path"])).OrderByDescending(a=>((string)a["mount_path"]).Length).FirstOrDefault();if(q!=seq)return;dynamic r=await Api("fs/list",new{path=target,page=1,per_page=0,refresh=refresh});
 if(q!=seq||token=="")return;
 var data=new List<Item>();foreach(dynamic f in r["content"]??new object[0]){
 bool folder=f["is_dir"];long len=Convert.ToInt64(f["size"]);DateTime dt;
 data.Add(new Item{Name=f["name"],folder=folder,length=len,sign=f["sign"],stamp=Convert.ToString(f["modified"]),Icon=folder?"\uE8B7":"\uE8A5",Size=folder?"—":Size(len),Date=DateTime.TryParse((string)f["modified"],out dt)?dt.ToLocalTime().ToString("yyyy-MM-dd HH:mm"):""});}
 if(target=="/")foreach(var entry in data)if(entry.folder&&(entry.Name=="百度网盘"||entry.Name=="夸克网盘")){entry.Icon="";entry.ProviderLogo=Brand(entry.Name=="百度网盘");}loading=false;if(drive!=null){provider=(string)drive["driver"];mount=(string)drive["mount_path"];}path=target;B("back").IsEnabled=path!="/";F<TextBox>("search").Clear();T("path").Text=path=="/"?"":path.Replace("/","  ›  ");T("path").ToolTip=path;F<ListBox>("list").ItemsSource=data;sortMode=(sortMode+3)%4;LayoutFiles("排序");Selection();T("note").Text=data.Count+" 项"+(provider=="QuarkTV"?"   ·   只读，前往网盘管理切换为网页登录可编辑":"");
 }catch(Exception ex){if(q!=seq)return;loading=false;Tools();T("note").Text=target.StartsWith("/夸克网盘")?"读取失败，请检查网络。若授权失效，请在网盘管理中重新登录。":ex is InvalidOperationException?ex.Message:"目录读取失败，请检查连接。";}
 }
 static string dest,tmp,link;static Item current;static CancellationTokenSource cancel;
 public class Entry {public SingleDownload.Snapshot Resume;public string Remote,Local,Stamp;public long Bytes;}
 static readonly List<Entry> waiting=new List<Entry>();
 static readonly List<Entry> finished=new List<Entry>();
 static string queueFile=Path.ChangeExtension(keyfile,"queued");
 static bool loaded,discard,advance,fetch;
 static bool SaveQueue(){
 try{
 Directory.CreateDirectory(Path.GetDirectoryName(queueFile));
 var payload=ProtectedData.Protect(Encoding.UTF8.GetBytes(js.Serialize((current==null?new List<Entry>():new List<Entry>{CurrentEntry()}).Concat(waiting).ToList())),Encoding.UTF8.GetBytes(owner),DataProtectionScope.CurrentUser);
 File.WriteAllBytes(queueFile+".new",payload);if(File.Exists(queueFile))File.Replace(queueFile+".new",queueFile,null);else File.Move(queueFile+".new",queueFile);return true;
 }catch{T("note").Text="队列保存失败";return false;}
 }
 static void ReadQueue(){
 if(loaded)return;loaded=true;
 try{if(File.Exists(queueFile)){
 var list=js.Deserialize<List<Entry>>(Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(queueFile),Encoding.UTF8.GetBytes(owner),DataProtectionScope.CurrentUser)));
 waiting.AddRange(list.Where(x=>x.Remote!=remote&&!File.Exists(x.Local)));
 }}catch{T("note").Text="不能读取本机等待队列。";}
 RefreshQueue();
 }
 static bool doneTab;
 static string historyFile=Path.ChangeExtension(keyfile,"completed");
 static void SaveHistory(){
 try{
 Directory.CreateDirectory(Path.GetDirectoryName(historyFile));
 File.WriteAllBytes(historyFile,ProtectedData.Protect(Encoding.UTF8.GetBytes(js.Serialize(finished.Take(200).ToList())),Encoding.UTF8.GetBytes(owner),DataProtectionScope.CurrentUser));
 }catch{T("note").Text="已保存下载文件，未能写入历史记录。";}
 }
 static void LoadHistory(){
 if(finished.Count!=0||!File.Exists(historyFile))return;
 try{finished.AddRange(js.Deserialize<List<Entry>>(Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(historyFile),Encoding.UTF8.GetBytes(owner),DataProtectionScope.CurrentUser))));}catch{}
 }
 static string FinalPath(string local,string src){
 string name=Path.GetFileName(local),cloud=SafeName(Path.GetFileName(src));
 if(name==cloud)return local;
 var clean=System.Text.RegularExpressions.Regex.Replace(name,@"(?:\.[0-9a-fA-F]{8}\.part)+$","");
 if(clean!=name&&clean==cloud)return Path.Combine(Path.GetDirectoryName(local),cloud);
 if(name.EndsWith(".part",StringComparison.OrdinalIgnoreCase)&&!cloud.EndsWith(".part",StringComparison.OrdinalIgnoreCase))return Path.Combine(Path.GetDirectoryName(local),cloud);
 return local;
 }
 static void Finish(long total){
 if(!File.Exists(tmp)||new FileInfo(tmp).Length!=total)throw new IOException("文件大小不符，请检查下载目录。");
 string target=FinalPath(dest,remote);
 if(File.Exists(target))throw new IOException("保存位置已存在同名文件。请先移走同名文件再继续。");
 File.Move(tmp,target);
 dest=target;
 if(!File.Exists(dest)||new FileInfo(dest).Length!=total)throw new IOException("文件未保存成功，请检查下载目录。");
 T("location").Text="已保存  ·  "+dest;T("location").ToolTip=dest;
 }
 static void Row(Entry entry,string label,bool pending){
 var grid=new DockPanel{Margin=new Thickness(0,5,0,5)};
 var b=Btn(pending?"移出队列":"定位文件");DockPanel.SetDock(b,Dock.Right);grid.Children.Add(b);
 var info=Caption(entry.Resume!=null?"已暂停 "+(100.0*entry.Resume.Bytes/Math.Max(1,entry.Bytes)).ToString("0")+"%":Size(entry.Bytes),13);info.Width=95;DockPanel.SetDock(info,Dock.Right);grid.Children.Add(info);
 if(pending){var run=Btn("立即下载",true);DockPanel.SetDock(run,Dock.Right);grid.Children.Add(run);run.Click+=(s,e)=>RunNow(entry);var first=Btn("置顶");first.IsEnabled=waiting.IndexOf(entry)>0;DockPanel.SetDock(first,Dock.Right);grid.Children.Add(first);first.Click+=(s,e)=>{waiting.Remove(entry);waiting.Insert(0,entry);SaveQueue();RefreshQueue();};}
 var lines=new StackPanel{Margin=new Thickness(0,2,10,2)};grid.Children.Add(lines);
 foreach(string title in new[]{Path.GetFileName(pending?entry.Remote:entry.Local),entry.Local}){
 var text=Caption(title,lines.Children.Count==0?14:12,lines.Children.Count==0);text.TextWrapping=TextWrapping.NoWrap;text.TextTrimming=TextTrimming.CharacterEllipsis;text.ToolTip=title;lines.Children.Add(text);}
 b.Click+=(s,e)=>{if(pending){RemoveTask(entry);}else if(File.Exists(entry.Local))Process.Start("explorer.exe","/select,\""+entry.Local+"\"");else T("note").Text="文件可能已移动或删除。";};
 var box=new Border{Background=Brushes.Transparent,Child=grid,BorderThickness=new Thickness(0,0,0,1),Padding=new Thickness(0,4,0,4)};box.SetResourceReference(Border.BorderBrushProperty,"cE5EAF1");if(pending){BindDrag(box,entry);var grip=Caption("⠿",18);grip.Cursor=System.Windows.Input.Cursors.SizeAll;grip.ToolTip="拖动排序";grip.Width=24;grid.Children.Insert(0,grip);}F<StackPanel>("queueRows").Children.Add(box);
 }
 static void RefreshQueue(){
 var panel=F<StackPanel>("queueRows");panel.Children.Clear();int count=waiting.Count+(current==null?0:1);
 B("tabLive").Content="下载中  "+count;B("tabDone").Content="已完成  "+finished.Count;
 B("tabLive").Background=doneTab?Brushes.Transparent:ColorOf("E1F3EE");
 B("tabDone").Background=!doneTab?Brushes.Transparent:ColorOf("E1F3EE");
 Show("activeBox",!doneTab&&current!=null);
 Show("empty",doneTab?finished.Count==0:count==0);
 T("emptyTitle").Text=doneTab?"暂无已完成记录":"还没有下载任务";
 T("queueCount").Text=doneTab?"":waiting.Count>0?"等待 "+waiting.Count+" 项":"";
 T("queueTitle").Text=doneTab?"本机下载记录":"等待下载";
 foreach(var x in doneTab?finished:waiting)Row(x,"",!doneTab);
 Show("queueBox",panel.Children.Count>0);
 B("cancelTask").IsEnabled=current!=null;
 Show("showQueue",!doneTab&&current==null&&waiting.Count>0);
 }
 static void NewWire(){F<Image>("bdIcon").Source=Brand(true);F<Image>("quarkIcon").Source=Brand(false);
 B("home").Click+=(s,e)=>{path="/";Go(0);};
 F<TextBox>("search").TextChanged+=(s,e)=>{
 string term=F<TextBox>("search").Text.Trim();Show("hintSearch",term.Length==0);
 var list=F<ListBox>("list");if(list.ItemsSource!=null){list.Items.Filter=o=>((Item)o).Name.IndexOf(term,StringComparison.CurrentCultureIgnoreCase)>=0;Selection();}
 };
 B("bdQuick").Click+=(s,e)=>Shortcut(true);B("qQuick").Click+=(s,e)=>Shortcut(false);
 B("recheck").Click+=(s,e)=>LoadDrives();
 B("tabLive").Click+=(s,e)=>{doneTab=false;RefreshQueue();F<ScrollViewer>("taskScroll").ScrollToTop();};
 B("tabDone").Click+=(s,e)=>{doneTab=true;RefreshQueue();F<ScrollViewer>("taskScroll").ScrollToTop();};
 B("choose").Click+=(s,e)=>Go(0);
 }
 static bool selecting;static void Selection(){if(selecting)return;
 var list=F<ListBox>("list");var selected=list.SelectedItems.Cast<Item>().ToArray();
 B("save").Content=selected.Length==0?"下载所选":"下载所选 ("+selected.Length+")";B("save").IsEnabled=selected.Length>0&&!folderBusy;
 Tools();bool all=list.SelectedItems.Count>0&&list.SelectedItems.Count==list.Items.Count;
 B("all").Content=all?"取消全选":"全选";
 if(page==0)T("note").Text=list.Items.Count+" 项    ·    已选 "+list.SelectedItems.Count+" 项    "+(selected.Any(a=>a.folder)?"":Size(selected.Sum(a=>a.length)));
 }
 static string SafeName(string name){return String.Join("_",name.Split(Path.GetInvalidFileNameChars())).TrimEnd(' ','.');}
 static void DownloadSelection(Item[] items){if(folderBusy)return;if(items.Any(x=>x.folder))FolderBatch(items);else Enqueue(items);} static void Enqueue(Item[] items){
 if(token==""||items.Length==0||connecting||writing||loading||folderBusy)return;
 if(items.Length==1&&items[0].folder){var unused=List(Join(items[0].Name),false);return;}
 doneTab=false;var choices=items.Where(f=>!f.folder&&!(current!=null&&Join(f.Name)==remote)&&!waiting.Any(x=>x.Remote==Join(f.Name))).ToArray();
 if(choices.Length==0){Go(1);return;}
 string location=saveDir;
 if(!ask&&!Directory.Exists(location)){Notice("默认目录不可用，请在设置中选择新的下载位置。");Go(3);return;}
 if(ask&&choices.Length==1){
 var dlg=new Microsoft.Win32.SaveFileDialog{FileName=SafeName(choices[0].Name),InitialDirectory=saveDir,OverwritePrompt=false};
 if(dlg.ShowDialog(w)!=true||token=="")return;location=dlg.FileName;
 }else if(ask){location=PickDirectory("选择本批文件的保存目录");if(location==null||token=="")return;} foreach(var f in choices){
 var name=SafeName(f.Name);if(name.Length==0)continue;
 string target=FinalPath(ask&&choices.Length==1?location:Path.Combine(location,name),Join(f.Name)),basePath=target;
 int count=1;
 while(File.Exists(target)||Directory.Exists(target)||(current!=null&&String.Equals(dest,target,StringComparison.OrdinalIgnoreCase))||waiting.Any(q=>String.Equals(q.Local,target,StringComparison.OrdinalIgnoreCase))){
 target=Path.Combine(Path.GetDirectoryName(basePath),Path.GetFileNameWithoutExtension(basePath)+" ("+(count++)+")"+Path.GetExtension(basePath));}
 waiting.Add(new Entry{Remote=Join(f.Name),Local=target,Stamp=f.stamp,Bytes=f.length});
 }
 SaveQueue();Go(1);RefreshQueue();if(current==null)Next();else F<ScrollViewer>("taskScroll").ScrollToBottom();
 }
 static void Next(){
 if(token==""||active!=0||current!=null||waiting.Count==0||closing)return;
 var x=waiting[0];waiting.RemoveAt(0);checkpointFailed=false;
 remote=x.Remote;modified=x.Stamp;dest=FinalPath(x.Local,remote);tmp=Path.Combine(Path.GetDirectoryName(dest),".yunzhan-"+Guid.NewGuid().ToString("N")+".part");
 current=new Item{Name=Path.GetFileName(remote),length=x.Bytes};job=null;seconds=peak=scale=0;samples.Clear();link="";fetch=true;
 if(!ResumeEntry(x)){current=null;job=null;waiting.Insert(0,x);RefreshQueue();return;}SaveQueue();if(job!=null)Record();F<ScrollViewer>("taskScroll").ScrollToTop();Transfer();
 }
 static void Drop(){
 if(current==null)return;
 var old=current;if(!Yes("取消下载并删除本地断点？")||old!=current)return;
 priority=null;discard=true;if(active!=0){cancel.Cancel();return;}
 Abandon();RefreshQueue();Next();
 }
 static bool ValidTemp(string t,string d){return Path.GetDirectoryName(t)==Path.GetDirectoryName(d)&&(t.StartsWith(d+".",StringComparison.OrdinalIgnoreCase)||System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(t),@"^\.yunzhan-[a-f0-9]{32}\.part$"));} static void Abandon(){
 discard=false;try{if(tmp!=null&&ValidTemp(tmp,dest)&&tmp.EndsWith(".part")&&File.Exists(tmp))File.Delete(tmp);
 if(File.Exists(checkpoint))File.Delete(checkpoint);}catch{Notice("任务已取消，未能清除本机断点。");}
 job=null;current=null;SaveQueue();B("folder").IsEnabled=false;T("state").Text="已取消";T("mode").Text="下载已取消";T("rate").Text="网盘中的文件未改变。";B("pause").IsEnabled=false;
 }
 static void Wire(){
 var list=F<ListBox>("list");
 list.SelectionChanged+=(s,e)=>Selection();Selection();
 B("all").Click+=(s,e)=>{bool clear=B("all").Content.ToString()=="取消全选";selecting=true;try{list.UnselectAll();if(!clear)list.SelectAll();}finally{selecting=false;Selection();}};
 B("save").Click+=(s,e)=>DownloadSelection(list.SelectedItems.Cast<Item>().ToArray());
 list.AddHandler(Button.ClickEvent,new RoutedEventHandler((s,e)=>{var b=e.OriginalSource as Button;if(b!=null&&(string)b.Tag=="folderDownload"){e.Handled=true;DownloadSelection(new[]{(Item)b.DataContext});return;}if(b!=null&&(string)b.Tag=="rowAction"){e.Handled=true;Enqueue(new[]{(Item)b.DataContext});}}));
 list.MouseDoubleClick+=(s,e)=>{var src=e.OriginalSource as DependencyObject;while(src!=null&&src!=list){if(src is System.Windows.Controls.Primitives.ButtonBase)return;var row=src as ListBoxItem;if(row!=null){Enqueue(new[]{(Item)row.DataContext});return;}src=VisualTreeHelper.GetParent(src);}};
 B("cancelTask").Click+=(s,e)=>Drop();B("showQueue").Click+=(s,e)=>{if(current==null&&waiting.Count>0)Next();else F<ScrollViewer>("taskScroll").ScrollToBottom();};
 }

 static SingleDownload job;
 static string remote,modified,owner;
 static string checkpoint=Path.ChangeExtension(keyfile,"transfer");
 static bool closing,checkpointFailed;
 static double seconds,peak,smoothed,scale;
 static Queue<double> samples=new Queue<double>();
 static void Record(){
 if(job==null||!File.Exists(tmp))return;
 try{
 var record=job.Save();record.Remote=remote;record.Modified=modified;record.Temp=tmp;record.Local=dest;record.Seconds=seconds;record.Owner=owner;
 Directory.CreateDirectory(Path.GetDirectoryName(checkpoint));
 var encrypted=ProtectedData.Protect(Encoding.UTF8.GetBytes(js.Serialize(record)),null,DataProtectionScope.CurrentUser);
 string pending=checkpoint+".new";File.WriteAllBytes(pending,encrypted);
 if(File.Exists(checkpoint))File.Replace(pending,checkpoint,null);else File.Move(pending,checkpoint);
 checkpointFailed=false;
 }catch{checkpointFailed=true;T("note").Text="断点保存失败，请检查本地磁盘空间。";}
 }
 static void Recover(){
 if(job!=null||current!=null||!File.Exists(checkpoint))return;
 try{
 var s=js.Deserialize<SingleDownload.Snapshot>(Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(checkpoint),null,DataProtectionScope.CurrentUser)));
 if(s.Owner!=owner||File.Exists(s.Local)||!File.Exists(s.Temp)||!ValidTemp(s.Temp,s.Local)||!s.Temp.EndsWith(".part"))return;
 var j=new SingleDownload(s.Length,"",s.Temp);j.Restore(s);job=j;
 current=new Item{Name=Path.GetFileName(s.Remote),length=s.Length};dest=s.Local;tmp=s.Temp;remote=s.Remote;modified=s.Modified;seconds=s.Seconds;
 Details();Progress(s.Bytes,s.Length,0,false);T("state").Text="可续传";T("mode").Text="已暂停";T("rate").Text="";
 B("pause").Content=job!=null&&job.Done==job.Total?"重试保存":"继续";B("pause").IsEnabled=B("folder").IsEnabled=true;
 }catch{T("note").Text="恢复断点失败";}
 }
 static void Details(){
 T("filename").Text=current.Name;T("filename").ToolTip=current.Name;T("source").Text=remote;T("source").ToolTip=remote;
 T("location").Text="保存位置  ·  "+dest;T("location").ToolTip=dest;
 }
 static string Duration(double sec){
 if(sec<0||sec>31536000||Double.IsInfinity(sec))return "—";
 long n=(long)Math.Ceiling(sec);return (n>=3600?(n/3600).ToString("00")+":":"")+(n/60%60).ToString("00")+":"+(n%60).ToString("00");
 }
 static void Chart(){
 var c=F<Canvas>("plot");double width=c.ActualWidth,h=c.ActualHeight;if(width<=0||h<=0)return;
 var pts=new PointCollection();double max=Math.Max(1,samples.DefaultIfEmpty(0).Max()*1.12);
 if(max>scale)scale=max;else if(max<scale*.76)scale=Math.Max(max,scale*.989);max=scale;int i=241-samples.Count;foreach(double v in samples)pts.Add(new Point((i++)*width/240,h-1-(h-2)*v/max));
 F<System.Windows.Shapes.Polyline>("line").Points=pts;
 var area=pts.Clone();if(area.Count>0){area.Add(new Point(width,h));area.Add(new Point(pts[0].X,h));}
 F<System.Windows.Shapes.Polygon>("area").Points=area;
 }
 static void Progress(long pos,long total,double speed,bool running){
 double pct=total==0?0:100.0*pos/total;
 F<Border>("fill").Width=F<Border>("track").ActualWidth*Math.Min(1,pct/100);
 T("bytes").Text=Size(pos)+"  /  "+Size(total);T("percent").Text=pct.ToString("0.0")+"%";
 T("elapsed").Text=Duration(seconds);
 T("speed").Text=running?Size((long)speed)+"/s":"—";
 T("eta").Text=pos==total?"00:00":running&&smoothed>1?Duration((total-pos)/smoothed):"—";
 T("stats").Text="平均 "+(seconds>0?Size((long)(pos/seconds))+"/s":"—")+"     峰值 "+(peak>0?Size((long)peak)+"/s":"—");
 T("connections").Text=running&&job!=null&&job.Live!=0?"传输中":"";
 }
 static string MakeLink(string p,string sign){return url+"/d/"+String.Join("/",p.TrimStart('/').Split('/').Select(Uri.EscapeDataString))+(String.IsNullOrEmpty(sign)?"":"?sign="+Uri.EscapeDataString(sign));}
 static async void Transfer(){
 if(active!=0||current==null||token=="")return;
 bool resume=job!=null;
 if(job==null)job=new SingleDownload(current.length,link,tmp);
 
 active=1;cancel=new CancellationTokenSource();int gen=generation;
 Details();B("pause").IsEnabled=B("folder").IsEnabled=true;B("pause").Content="暂停";
 T("state").Text="连接中";T("mode").Text=resume?"校验断点":"准备下载";T("rate").Text="正在连接…";
 var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(250)};
 long last=job.Done;double before=seconds,prev=0,lastData=0,saveAt=10;var clock=Stopwatch.StartNew();smoothed=0;
 var frame=new Queue<Tuple<double,long>>();frame.Enqueue(Tuple.Create(0.0,last));
 Progress(last,job.Total,0,true);Chart();RefreshQueue();
 timer.Tick+=(s,e)=>{
 if(job==null)return;
 long pos=Interlocked.Read(ref job.Done);double now=clock.Elapsed.TotalSeconds;
 if(pos>last)lastData=now;
 frame.Enqueue(Tuple.Create(now,pos));while(frame.Count>1&&frame.Peek().Item1<now-5.0)frame.Dequeue();
 var origin=frame.Peek();double speed=(pos-origin.Item2)/Math.Max(.25,now-origin.Item1);
 if(now>1)peak=Math.Max(peak,speed);
 smoothed=speed;last=pos;seconds=before+now;
 if(now-prev>=.24){
 prev=now;samples.Enqueue(speed);if(samples.Count>241)samples.Dequeue();Chart();}
 T("state").Text=now-lastData>=5?"等待数据":pos>0?"下载中":"连接中";
 T("mode").Text=job.Phase;T("rate").Text=now-lastData>=5?"等待响应 "+(int)(now-lastData)+" 秒":"";
 Progress(pos,job.Total,speed,true);if(now>=saveAt){saveAt=now+10;Record();}};
 try{
 if((job.Done!=job.Total||!File.Exists(tmp))&&(resume||fetch)){
 dynamic meta=await Api("fs/get",new{path=remote},cancel.Token);
 if(gen!=generation||cancel.IsCancellationRequested)throw new OperationCanceledException();
 if(Convert.ToInt64(meta["size"])!=job.Total||(!String.IsNullOrEmpty(modified)&&modified!=Convert.ToString(meta["modified"])))throw new IOException("源文件已变化，已保留断点，请重新下载。");
 job.Link=MakeLink(remote,(string)meta["sign"]);fetch=false;
 }
 timer.Start();
 using(var client=new HttpClient(new HttpClientHandler{UseProxy=false,AllowAutoRedirect=false})){
 if(job.Done!=job.Total||!File.Exists(tmp))await job.Run(client,cancel.Token);timer.Stop();Finish(job.Total);seconds=before+clock.Elapsed.TotalSeconds;
 Progress(job.Total,job.Total,0,false);T("state").Text="已完成";T("mode").Text="文件已保存";T("rate").Text="";
 finished.Insert(0,new Entry{Remote=remote,Local=dest,Bytes=job.Total});SaveHistory();current=null;job=null;SaveQueue();advance=true;discard=false;
 try{if(File.Exists(checkpoint))File.Delete(checkpoint);}catch{}
 }
 }catch(Exception ex){
 timer.Stop();seconds=before+clock.Elapsed.TotalSeconds;Progress(job.Done,job.Total,0,false);Record();
 bool paused=cancel.IsCancellationRequested;T("state").Text=paused?"已暂停":"已停止";
 T("mode").Text=checkpointFailed?"未能保存断点":File.Exists(tmp)?"已保留 "+Size(job.Done):"未开始传输";
 if(!paused&&(job.LastStatus>=500||job.LastStatus==429||ex is HttpRequestException||ex is TaskCanceledException||ex.Message=="连接提前结束。")){
 
 T("rate").Text=(job.LastStatus>0?"HTTP "+job.LastStatus:"连接中断")+"   ·   已停止，未自动重试。"+(job.LastStatus==429?"请等待平台解除限流。":"请稍后点击继续。");
 }else T("rate").Text=paused?"":ex is IOException?ex.Message:"请检查登录状态或网络后手动继续。";
 }finally{timer.Stop();active=0;B("pause").Content=job!=null&&job.Done==job.Total?"重试保存":"继续";B("pause").IsEnabled=current!=null;cancel.Dispose();if(discard){Abandon();advance=true;}else if(advance&&waiting.Count==0)doneTab=true;RefreshQueue();if(closing){if(checkpointFailed)closing=false;else w.Close();}else if(priority!=null){advance=false;SwitchTask();}else if(advance){advance=false;Next();}}
 }
 static async void Init(object sender,RoutedEventArgs e){
 var icon=new System.Windows.Media.Imaging.IconBitmapDecoder(typeof(Cloud).Assembly.GetManifestResourceStream("icon.ico"),System.Windows.Media.Imaging.BitmapCreateOptions.PreservePixelFormat,System.Windows.Media.Imaging.BitmapCacheOption.OnLoad).Frames.Last();
 w.Icon=icon;if(!smoke){try{TrayInit();tray.Visible=true;}catch{}}F<Image>("mark").Source=F<Image>("logo").Source=icon;
 LoadGate();ReadStyle();SetupLocation();PluginSetup();SetupUpdates(); B("options").Click+=(a,b)=>Go(3);F<Canvas>("plot").SizeChanged+=(a,b)=>Chart();F<Border>("track").SizeChanged+=(a,b)=>{double pct;if(Double.TryParse(T("percent").Text.TrimEnd((char)37),out pct))F<Border>("fill").Width=F<Border>("track").ActualWidth*pct/100;};Theme();Clear();Microsoft.Win32.SystemEvents.UserPreferenceChanged+=(a,b)=>w.Dispatcher.BeginInvoke(new Action(Theme));
 await Task.Yield();
 // PROBE
 Unlock();
 }


 [STAThread] static void Main(string[] args){
 smoke=false;if(!smoke&&Route(args))return;ServicePointManager.SecurityProtocol=(SecurityProtocolType)3072;Directory.SetCurrentDirectory(dir);
 using(var stream=typeof(Cloud).Assembly.GetManifestResourceStream("main.xaml"))w=(Window)XamlReader.Load(stream);
 var app=new Application();
 app.DispatcherUnhandledException+=(s,e)=>{e.Handled=true;if(smoke){Console.WriteLine(e.Exception.GetType().Name+" "+e.Exception.StackTrace);w.Close();}else Notice("操作未完成，请检查本机服务和登录状态。","云栈");};
 OverviewWire();for(int i=0;i<4;i++){int n=i;B(ids[i]).Click+=(s,e)=>Go(n);}
 B("power").Click+=(s,e)=>{if(writing)return;if(active!=0){Notice("请先暂停下载。");return;}if(Yes("停止本机后端并锁定应用？其他客户端也会断开。")){var proc=Find();if(proc!=null){proc.Kill();proc.WaitForExit(3000);}owned=null;online=false;Clear();}};
 B("pinOptions").Click+=(s,e)=>Process.Start("ms-settings:signinoptions");B("hello").Click+=(s,e)=>Unlock();B("lock").Click+=(s,e)=>Clear(); B("back").Click+=async(s,e)=>{if(path!="/")await List(path.Substring(0,Math.Max(1,path.LastIndexOf('/'))),false);};
 B("reload").Click+=async(s,e)=>await List(path,true);
 B("share").Click+=(s,e)=>SharePanel();Management();Wire();
 B("pause").Click+=(s,e)=>{if(active!=0)cancel.Cancel();else Transfer();};B("folder").Click+=(s,e)=>Process.Start("explorer.exe","\""+Path.GetDirectoryName(dest)+"\"");
 B("add").Click+=(s,e)=>Go(2);NewWire();w.Closed+=(s,e)=>{if(owned!=null&&!owned.HasExited)owned.Kill();}; w.Loaded+=Init;Microsoft.Win32.SystemEvents.SessionSwitch+=(s,e)=>{if(e.Reason==Microsoft.Win32.SessionSwitchReason.SessionLock)w.Dispatcher.BeginInvoke(new Action(Clear));};
 w.Closing+=OnClosing;
 if(smoke){w.ShowInTaskbar=false;w.Opacity=0;}app.Run(w);
 }
}
