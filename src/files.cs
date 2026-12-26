using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Net.Http;
partial class Cloud {
 static async Task<string> QuarkLogin(){
 await Task.Yield();string result=null;
 var win=new Window{Owner=w,Title="夸克网盘  ·  网页登录",Width=890,Height=680,WindowStartupLocation=WindowStartupLocation.CenterOwner};
 consent=win;win.Background=w.Background;win.Foreground=w.Foreground;win.Resources.MergedDictionaries.Add(w.Resources);
 var panel=new DockPanel();win.Content=panel;
 var head=new DockPanel{Margin=new Thickness(12)};
 DockPanel.SetDock(head,Dock.Top);panel.Children.Add(head);
 var connect=Btn("授权云栈管理文件",true);connect.IsEnabled=false;
 DockPanel.SetDock(connect,Dock.Right);head.Children.Add(connect);
 var hint=Caption("登录后授权读写和删除，凭据保存在本机。",13);
 head.Children.Add(hint);
 var view=new Microsoft.Web.WebView2.Wpf.WebView2();panel.Children.Add(view);
 win.Loaded+=async(s,e)=>{
 try{
 var env=await Microsoft.Web.WebView2.Core.CoreWebView2Environment.CreateAsync(null,Path.Combine(Path.GetDirectoryName(keyfile),"QuarkAuthorization"));
 if(!win.IsVisible)return;
 var opt=env.CreateCoreWebView2ControllerOptions();opt.IsInPrivateModeEnabled=true;
 await view.EnsureCoreWebView2Async(env,opt);if(!win.IsVisible)return;
 var browser=view.CoreWebView2;
 browser.Settings.IsPasswordAutosaveEnabled=false;browser.Settings.IsGeneralAutofillEnabled=false;browser.Settings.AreDevToolsEnabled=false;
 browser.NewWindowRequested+=(a,b)=>b.Handled=true;browser.DownloadStarting+=(a,b)=>b.Cancel=true;
 browser.NavigationStarting+=(a,b)=>{connect.IsEnabled=false;Uri u;if(!Uri.TryCreate(b.Uri,UriKind.Absolute,out u)||u.Scheme!="https"||!(u.Host=="quark.cn"||u.Host.EndsWith(".quark.cn",StringComparison.Ordinal)))b.Cancel=true;};
 browser.NavigationCompleted+=(a,b)=>connect.IsEnabled=b.IsSuccess&&browser.Source.StartsWith("https://pan.quark.cn/",StringComparison.Ordinal);
 connect.Click+=async(a,b)=>{
 try{
 if(!browser.Source.StartsWith("https://pan.quark.cn/",StringComparison.Ordinal))return;
 connect.IsEnabled=false;
 var cookies=await browser.CookieManager.GetCookiesAsync("https://drive-pc.quark.cn/1/clouddrive/");
 if(!win.IsVisible)return;
 if(!cookies.Any(x=>x.Name=="__pus"&&x.Value.Length>0)){hint.Text="尚未识别到登录，请在进入文件列表后再次授权。";connect.IsEnabled=true;return;}
 result=String.Join("; ",cookies.Where(x=>x.Name.StartsWith("__",StringComparison.Ordinal)).Select(x=>x.Name+"="+x.Value));
 win.Close();
 }catch{hint.Text="登录未完成，请重试。";connect.IsEnabled=true;}
 };
 browser.Navigate("https://pan.quark.cn/");
 }catch{hint.Text="无法打开夸克登录页，请检查 WebView2 或使用扫码连接。";}
 };
 FitAuth(win,view);Skin(win);try{win.ShowDialog();}finally{view.Dispose();consent=null;}
 return result;
 }
 static string provider="",mount="",clipPath="",clipOp="",clipMount="";
 static Item[] clip=null;
 static bool writing,loading;
 static readonly string[] ops={"上传","新建文件夹","重命名","移动","复制","剪切","粘贴","删除","属性","排序","视图"};
 static bool Writable(){return provider=="Quark"||provider=="BaiduNetdisk";}
 static bool SafeLeaf(string v){return !String.IsNullOrWhiteSpace(v)&&v!="."&&v!=".."&&v.IndexOfAny(new[]{'/','\\','\0','\r','\n'})<0;}
 static Item[] Chosen(){return F<ListBox>("list").SelectedItems.Cast<Item>().ToArray();}
 static bool Allowed(string op,int count){
 if(token==""||page!=0||loading||writing||connecting||folderBusy)return false;
 if(op=="排序"||op=="视图")return true;
 if(op=="属性")return count==1;
 if(!Writable())return false;
 if(op=="上传"||op=="新建文件夹")return true;
 if(op=="粘贴")return clip!=null&&clipMount==mount&&clipPath!=path&&(clipOp!="复制"||provider=="BaiduNetdisk");
 return count>0&&(op!="重命名"||count==1)&&(op!="复制"||provider=="BaiduNetdisk");
 }
 static void Tools(){
 var bar=F<WrapPanel>("commands");int count=F<ListBox>("list").SelectedItems.Count;
 foreach(Button btn in bar.Children){
 string op=(string)btn.Tag;btn.IsEnabled=Allowed(op,count);
 bool show=op=="排序"||op=="视图"||(op=="属性"&&count==1)||(Writable()&&(op=="上传"||op=="新建文件夹"||(op=="粘贴"?clip!=null:count>0&&(op!="复制"||provider=="BaiduNetdisk")&&op!="剪切")));
 btn.Visibility=show?Visibility.Visible:Visibility.Collapsed;}
 }
 static Window Dialog(string title,int height,out StackPanel p){
 p=new StackPanel{Margin=new Thickness(22)};
 var d=new Window{Title=title,Owner=w,Content=p,Width=490,Height=height,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=ColorOf("FFFFFF"),Foreground=w.Foreground,FontFamily=w.FontFamily,FontSize=14};
 d.Resources.MergedDictionaries.Add(w.Resources);Skin(d);consent=d;d.Closed+=(s,e)=>{if(consent==d)consent=null;};return d;
 }
 static string AskName(string op,string initial){
 StackPanel p;var d=Dialog(op,200,out p);p.Children.Add(Caption("名称",14,true));
 var box=new TextBox{Text=initial,Margin=new Thickness(0,10,0,12),Padding=new Thickness(6),Background=ColorOf("FFFFFF"),Foreground=w.Foreground};p.Children.Add(box);
 var ok=Btn("确定",true);ok.IsDefault=true;ok.HorizontalAlignment=HorizontalAlignment.Right;p.Children.Add(ok);
 ok.Click+=(s,e)=>{if(SafeLeaf(box.Text.Trim()))d.DialogResult=true;else Notice(d,"名称不能为空，也不能包含路径分隔符。");};d.Loaded+=(s,e)=>{box.Focus();box.SelectAll();};
 return d.ShowDialog()==true?box.Text.Trim():null;
 }
 static async Task<List<string>> Names(string location,bool folders){
 dynamic r=await Api("fs/list",new{path=location,page=1,per_page=0,refresh=true});
 var names=new List<string>();foreach(dynamic entry in r["content"]??new object[0])if(!folders||(bool)entry["is_dir"])names.Add((string)entry["name"]);return names;
 }
 static string Destination(string op,string root){
 StackPanel p;var d=Dialog(op+"到",475,out p);
 var label=Caption(root,14,true);label.Height=45;p.Children.Add(label);
 var dirs=new ListBox{Height=290,Background=ColorOf("FFFFFF"),Foreground=w.Foreground,FontSize=16};p.Children.Add(dirs);
 var row=new WrapPanel{Margin=new Thickness(0,12,0,0)};p.Children.Add(row);
 var up=Btn("上一级");var ok=Btn(op+"到此处",true);row.Children.Add(up);row.Children.Add(ok);
 string loc=root;
 Func<string,Task> browse=async target=>{
 dirs.IsEnabled=ok.IsEnabled=up.IsEnabled=false;dirs.ItemsSource=null;label.Text="读取中…";
 try{var names=await Names(target,true);loc=target;label.Text=loc;label.ToolTip=loc;dirs.ItemsSource=names.Where(SafeLeaf).ToList();ok.IsEnabled=dirs.IsEnabled=true;}
 catch{label.Text="读取失败，请关闭后重试。";}up.IsEnabled=loc!=root;};
 d.Loaded+=async(s,e)=>await browse(root);
 up.Click+=async(s,e)=>await browse(loc.Substring(0,loc.LastIndexOf('/')));
 dirs.MouseDoubleClick+=async(s,e)=>{if(dirs.SelectedItem!=null)await browse(loc+"/"+dirs.SelectedItem);};
 ok.Click+=(s,e)=>d.DialogResult=true;
 return d.ShowDialog()==true?loc:null;
 }
 static readonly HttpClient uploader=new HttpClient(new HttpClientHandler{UseProxy=false,AllowAutoRedirect=false}){Timeout=TimeSpan.FromHours(8)};
 static async Task UploadOne(string file,string target){
 using(var stream=File.OpenRead(file))
 using(var req=new HttpRequestMessage(HttpMethod.Put,url+"/api/fs/put")){
 req.Headers.TryAddWithoutValidation("Authorization",token);req.Headers.Add("File-Path",Uri.EscapeDataString(target));req.Headers.Add("Overwrite","false");
 req.Content=new StreamContent(stream);req.Content.Headers.ContentLength=stream.Length;
 req.Content.Headers.ContentType=new System.Net.Http.Headers.MediaTypeHeaderValue("application/octet-stream");
 using(var res=await uploader.SendAsync(req)){
 dynamic r=js.DeserializeObject(await res.Content.ReadAsStringAsync());if(r["code"]!=200)throw new IOException();}
 }}
 static bool Inside(string target,string source){return target==source||target.StartsWith(source+"/",StringComparison.Ordinal);}
 static bool ConfirmRemove(string prompt){return Notice(w,prompt,"确认删除网盘文件",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)==MessageBoxResult.Yes;}
 static bool Pending(string full){return current!=null&&remote!=null&&Inside(remote,full)||waiting.Any(x=>Inside(x.Remote,full));}
 static async void Manage(string op,string[] files=null,string drop=null,Item[] dragged=null,bool copyToClip=false){
 var items=dragged??Chosen();if(!Allowed(op,items.Length))return;
 int g=generation;string source=path,target=drop??path,root=mount;
 if(op=="排序"||op=="视图"){LayoutFiles(op);return;}
 if(op=="属性"){var f=items[0];Notice(w,Join(f.Name)+"\n\n"+(f.folder?"文件夹":f.Size+"  ·  "+f.length+" 字节")+"\n修改时间   "+f.Date,"属性");return;}
 if(op=="剪切"||op=="复制"&&copyToClip){clip=items;clipPath=path;clipMount=mount;clipOp=op=="剪切"?"移动":"复制";Tools();T("note").Text="已选 "+items.Length+" 项，请进入目标文件夹粘贴";return;}
 if(op=="粘贴"){source=clipPath;items=clip;op=clipOp;}
 else if((op=="移动"||op=="复制")&&target==source&&drop==null){target=Destination(op,root);if(target==null)return;}
 string name=null;
 if(op=="新建文件夹"||op=="重命名"){name=AskName(op,op=="重命名"?items[0].Name:"新建文件夹");if(name==null)return;}
 if(op=="上传"){
 if(files==null){var picker=new Microsoft.Win32.OpenFileDialog{Multiselect=true};if(picker.ShowDialog(w)!=true)return;files=picker.FileNames;}
 if(files.Length==0||files.Any(x=>!File.Exists(x))){Notice(w,"请拖入文件，暂不支持上传整个文件夹。");return;}
 if(!Yes("上传 "+files.Length+" 个文件到 "+target+" ？同名文件将跳过。"))return;
 }
 if(g!=generation||token==""||!Inside(target,root)||!Inside(source,root)||items.Any(x=>!SafeLeaf(x.Name)))return;
 if((op=="移动"||op=="复制")&&(source==target||items.Any(x=>Inside(target,source+"/"+x.Name)))){Notice(w,"请选择其他目录，不能放入自身或子目录。");return;}
 if((op=="移动"||op=="重命名"||op=="删除")&&items.Any(x=>Pending(source+"/"+x.Name))){Notice(w,"所选内容还有下载任务，请先完成或取消下载。");return;}
 if(op=="删除"&&!ConfirmRemove("将从网盘删除 "+items.Length+" 项，包含所选文件夹内全部内容。无法保证可恢复。\n"+source+"\n\n"+String.Join("\n",items.Take(6).Select(x=>x.Name))+(items.Length>6?"\n…":"")))return;
 if(op=="移动"&&!Yes("将 "+items.Length+" 项从 "+source+" 移动到 "+target+" ？"))return;
 if(g!=generation||token=="")return;
 writing=true;Tools();string msg="";int done=0;var list=F<ListBox>("list");list.IsEnabled=false;
 try{
 T("note").Text="正在"+op+"…";
 if(op=="删除")await Api("fs/remove",new{dir=source,names=items.Select(x=>x.Name).ToArray()});
 else{
 var existing=new HashSet<string>(await Names(target,false),StringComparer.OrdinalIgnoreCase);
 if(g!=generation)return;
 if(name!=null&&existing.Contains(name)){Notice(w,"该名称已存在。");return;}
 if(op=="上传"){
 int skipped=0;
 foreach(var file in files){if(g!=generation)return;var leaf=Path.GetFileName(file);if(!existing.Add(leaf)){skipped++;continue;}
 T("note").Text="正在上传 "+(done+skipped+1)+" / "+files.Length+"    "+leaf;await UploadOne(file,target+"/"+leaf);done++;}
 msg="已上传 "+done+" 个文件，跳过 "+skipped+" 个同名文件";
 }else if(op=="新建文件夹")await Api("fs/mkdir",new{path=source+"/"+name});
 else if(op=="重命名")await Api("fs/rename",new{path=source+"/"+items[0].Name,name=name,overwrite=false});
 else{
 if(items.Any(x=>existing.Contains(x.Name))){Notice(w,"目标文件夹有同名项目，请先处理冲突。");return;}
 await Api(op=="移动"?"fs/move":"fs/copy",new{src_dir=source,dst_dir=target,names=items.Select(x=>x.Name).ToArray(),overwrite=false});
 }}
 clip=null;if(msg=="")msg=op+"请求已提交，请刷新核对结果。";
 }catch{msg=op+"未能全部确认，请刷新核对后再试。"+(op=="上传"?" 已确认 "+done+" 个文件。":"");}
 finally{writing=false;list.IsEnabled=true;Tools();}
 if(g==generation&&page==0&&!loading){await List(path,true);if(g==generation&&page==0)T("note").Text=msg;}
 }
 static int sortMode;
 static bool compact;
 static void LayoutFiles(string op){
 var list=F<ListBox>("list");
 if(op=="视图"){compact=!compact;list.Resources["rowHeight"]=compact?36.0:50.0;BView("视图").Content=compact?"标准视图":"紧凑视图";return;}
 sortMode=(sortMode+1)%4;
 var fields=new[]{"Name","Date","length","Name"};
 var sorted=list.Items.SortDescriptions;sorted.Clear();
 sorted.Add(new System.ComponentModel.SortDescription("IsFolder",System.ComponentModel.ListSortDirection.Descending));
 sorted.Add(new System.ComponentModel.SortDescription(fields[sortMode],sortMode==0?System.ComponentModel.ListSortDirection.Ascending:System.ComponentModel.ListSortDirection.Descending));
 BView("排序").Content=new[]{"名称 ↑","时间 ↓","大小 ↓","名称 ↓"}[sortMode];
 }
 static Button BView(string op){return F<WrapPanel>("commands").Children.Cast<Button>().First(x=>(string)x.Tag==op);}
 static ListBoxItem Row(object src){return ItemsControl.ContainerFromElement(F<ListBox>("list"),src as DependencyObject) as ListBoxItem;}
 static void Management(){
 var list=F<ListBox>("list");list.Resources["rowHeight"]=50.0;
 var menu=new ContextMenu();menu.SetResourceReference(Control.BackgroundProperty,"cFFFFFF");menu.SetResourceReference(Control.ForegroundProperty,"c172A40");list.ContextMenu=menu;
 foreach(string key in ops){
 string op=key;var btn=Btn(op);btn.Tag=op;btn.Height=30;btn.Padding=new Thickness(10,0,10,0);btn.Click+=(s,e)=>Manage(op);
 F<WrapPanel>("commands").Children.Add(btn);
 var mi=new MenuItem{Header=op};mi.Click+=(s,e)=>Manage(op);menu.Items.Add(mi);
 }
 menu.Opened+=(s,e)=>{menu.Background=w.Background;menu.Foreground=w.Foreground;foreach(MenuItem m in menu.Items)m.IsEnabled=Allowed((string)m.Header,list.SelectedItems.Count);};
 list.PreviewMouseRightButtonDown+=(s,e)=>{var row=Row(e.OriginalSource);if(row==null)list.UnselectAll();else if(!row.IsSelected)list.SelectedItem=row.DataContext;};
 list.PreviewKeyDown+=(s,e)=>{
 string cmd=null;
 if(Keyboard.Modifiers==ModifierKeys.Control){if(e.Key==Key.C)cmd="复制";if(e.Key==Key.X)cmd="剪切";if(e.Key==Key.V)cmd="粘贴";}
 if(Keyboard.Modifiers==ModifierKeys.None){if(e.Key==Key.F2)cmd="重命名";if(e.Key==Key.Delete)cmd="删除";}
 if(cmd!=null){e.Handled=true;Manage(cmd,null,null,null,true);}
 };
 Point start=new Point();Item origin=null;Item[] dragItems=null;
 list.PreviewMouseLeftButtonDown+=(s,e)=>{start=e.GetPosition(list);var row=Row(e.OriginalSource);origin=row==null?null:row.DataContext as Item;};
 list.MouseMove+=(s,e)=>{if(origin==null||e.LeftButton!=MouseButtonState.Pressed||!Writable()||!Chosen().Contains(origin)||(start-e.GetPosition(list)).Length<8)return;
 origin=null;dragItems=Chosen();try{DragDrop.DoDragDrop(list,new DataObject("YunZhan.Items","move"),DragDropEffects.Move);}finally{dragItems=null;}};
 list.AllowDrop=true;
 list.PreviewDragOver+=(s,e)=>{var row=Row(e.OriginalSource);e.Effects=!Writable()||writing?DragDropEffects.None:dragItems!=null&&row!=null&&((Item)row.DataContext).folder?DragDropEffects.Move:e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;e.Handled=true;};
 list.Drop+=(s,e)=>{e.Handled=true;var row=Row(e.OriginalSource);var folder=row==null?null:row.DataContext as Item;
 string dst=folder!=null&&folder.folder?Join(folder.Name):null;
 if(dragItems!=null&&dst!=null)Manage("移动",null,dst,dragItems);
 else if(e.Data.GetDataPresent(DataFormats.FileDrop))Manage("上传",(string[])e.Data.GetData(DataFormats.FileDrop),dst);};

 }
}



