using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.IO;
using System.Threading.Tasks;
using Windows.Security.Credentials.UI;
partial class Cloud{
 static bool skipHello,folderBusy,disabledByPolicy;
 static Entry priority,draggedTask;
 static string authPath{get{return Path.ChangeExtension(keyfile,"unlock");}}
 static void LoadGate(){
 try{if(File.Exists(authPath))skipHello=System.Text.Encoding.UTF8.GetString(System.Security.Cryptography.ProtectedData.Unprotect(File.ReadAllBytes(authPath),null,System.Security.Cryptography.DataProtectionScope.CurrentUser))=="skip";}catch{skipHello=false;}
 }
 static async Task<bool> Gate(){
 if(skipHello)return true;
 var state=await Hello.Status();
 disabledByPolicy=state==UserConsentVerifierAvailability.DisabledByPolicy;if(disabledByPolicy)return true;
 if(state!=UserConsentVerifierAvailability.Available){T("tip").Text=state==UserConsentVerifierAvailability.DeviceBusy?"设备忙，请重试。":"请在 Windows 登录选项中设置 PIN。";return false;}
 return await Hello.Verify(new System.Windows.Interop.WindowInteropHelper(w).Handle);
 }
 static void GateSettings(StackPanel p){
 var check=new CheckBox{Content="启动时验证身份",IsChecked=!skipHello&&!disabledByPolicy,IsEnabled=!disabledByPolicy,VerticalContentAlignment=VerticalAlignment.Center,Margin=new Thickness(0,3,0,12)};
 check.SetResourceReference(Control.ForegroundProperty,"c172A40");p.Children.Add(check);
 check.Click+=async(s,e)=>{
 int gen=generation;bool disable=check.IsChecked!=true;check.IsEnabled=false;
 try{
 if(disable&&!Yes("关闭后，当前 Windows 用户可直接访问网盘。继续？"))return;
 if(!disable&&await Hello.Status()!=UserConsentVerifierAvailability.Available){Notice("请先在 Windows 中启用 PIN 或 Windows Hello。");return;}
 if(gen!=generation||token=="")return;
 if(disable){Directory.CreateDirectory(Path.GetDirectoryName(authPath));File.WriteAllBytes(authPath,System.Security.Cryptography.ProtectedData.Protect(System.Text.Encoding.UTF8.GetBytes("skip"),null,System.Security.Cryptography.DataProtectionScope.CurrentUser));}
 else if(File.Exists(authPath))File.Delete(authPath);
 skipHello=disable;Show("lock",!skipHello);
 }catch{Notice("无法保存登录设置。");}
 finally{check.IsChecked=!skipHello;check.IsEnabled=true;}
 };
 }
 static void FitAuth(Window win,Microsoft.Web.WebView2.Wpf.WebView2 view){
 win.Width=Math.Min(SystemParameters.WorkArea.Width-16,1190);win.Height=Math.Min(SystemParameters.WorkArea.Height-20,865);
 win.MinWidth=Math.Min(win.Width,480);win.MinHeight=Math.Min(win.Height,400);
 win.ResizeMode=ResizeMode.CanResize;win.WindowStartupLocation=WindowStartupLocation.CenterOwner;
 Action fit=()=>{if(view.ActualWidth>0&&view.ActualHeight>0)view.ZoomFactor=Math.Max(.32,Math.Min(1,Math.Min(view.ActualWidth/1250,view.ActualHeight/820)));};
 view.SizeChanged+=(s,e)=>fit();view.CoreWebView2InitializationCompleted+=(s,e)=>{if(e.IsSuccess)fit();};
 win.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.F11){win.WindowState=win.WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;e.Handled=true;}};
 }
 static string FreeTarget(string dirName,string leaf,HashSet<string> reserved){
 if(!SafeLeaf(leaf))throw new IOException("文件名无效。");
 string name=SafeName(leaf);
 if(!SafeLeaf(name))throw new IOException("文件名无效。");
 if(System.Text.RegularExpressions.Regex.IsMatch(name,@"^(CON|NUL|PRN|AUX|COM[1-9]|LPT[1-9])(\.|$)",System.Text.RegularExpressions.RegexOptions.IgnoreCase))name="_"+name;
 string result=Path.Combine(dirName,name);
 for(int i=1;File.Exists(result)||Directory.Exists(result)||!reserved.Add(result);i++)
 result=Path.Combine(dirName,Path.GetFileNameWithoutExtension(name)+" ("+i+")"+Path.GetExtension(name));
 return result;
 }
 static async Task CollectFolder(string parent,string local,Item item,int gen,HashSet<string> reserved,List<Entry> collected,List<string> dirs){
 if(gen!=generation||token=="")throw new OperationCanceledException();
 if(!SafeLeaf(item.Name))throw new IOException();
 string source=parent.TrimEnd('/')+"/"+item.Name;
 if(!item.folder&&Pending(source))return;
 string target=FreeTarget(local,item.Name,reserved);
 if(!item.folder){collected.Add(new Entry{Remote=source,Local=target,Bytes=item.length,Stamp=item.stamp});return;}
 dirs.Add(target);
 T("note").Text="正在读取 "+item.Name+"   ·   "+collected.Count+" 个文件";
 dynamic response=await Api("fs/list",new{path=source,page=1,per_page=0,refresh=false});
 if(gen!=generation)throw new OperationCanceledException();
 foreach(dynamic child in response["content"]??new object[0]){
 var next=new Item{Name=child["name"],folder=child["is_dir"],length=Convert.ToInt64(child["size"]),stamp=Convert.ToString(child["modified"])};
 await CollectFolder(source,target,next,gen,reserved,collected,dirs);
 }
 }
 static async void FolderBatch(Item[] items){
 if(folderBusy||token==""||loading||writing||connecting)return;
 string parent=path;int gen=generation;
 string local=ask?PickDirectory("选择下载目录"):saveDir;
 if(local==null||token==""||gen!=generation)return;
 if(!Directory.Exists(local)){Notice("请选择下载目录。");return;}
 folderBusy=true;B("save").IsEnabled=false;
 try{
 var reserved=new HashSet<string>(waiting.Select(x=>x.Local),StringComparer.OrdinalIgnoreCase);
 if(current!=null)reserved.Add(dest);
 var batch=new List<Entry>();var dirs=new List<string>();
 foreach(var item in items)await CollectFolder(parent,local,item,gen,reserved,batch,dirs);
 if(gen!=generation||token=="")return;
 foreach(var directory in dirs){if(Directory.Exists(directory)||File.Exists(directory))throw new IOException();Directory.CreateDirectory(directory);}
 if(batch.Count==0){T("note").Text="没有新文件";return;}
 waiting.AddRange(batch);SaveQueue();doneTab=false;Go(1);if(current==null)Next();
 }catch{if(gen==generation)Notice("无法读取目录或创建文件夹。");}
 finally{folderBusy=false;Selection();}
 }
 static Entry CurrentEntry(){
 var entry=new Entry{Local=dest,Remote=remote,Stamp=modified,Bytes=current.length};
 if(job!=null&&File.Exists(tmp)){
 var r=job.Save();r.Remote=remote;r.Modified=modified;r.Temp=tmp;r.Local=dest;r.Seconds=seconds;r.Owner=owner;entry.Resume=r;}
 return entry;
 }
 static void RunNow(Entry entry){
 if(token==""||closing||discard||!waiting.Contains(entry))return;
 priority=entry;
 if(active!=0){cancel.Cancel();return;}
 SwitchTask();
 }
 static void SwitchTask(){
 var entry=priority;priority=null;
 if(entry==null||!waiting.Contains(entry)||token==""||active!=0||closing)return;
 if(checkpointFailed&&current!=null){Notice("断点未保存，未切换任务。");return;}
 var previous=waiting.ToList();var parked=current==null?null:CurrentEntry();
 waiting.Remove(entry);if(parked!=null)waiting.Insert(0,parked);waiting.Insert(0,entry);
 var old=current;current=null;
 if(!SaveQueue()){current=old;waiting.Clear();waiting.AddRange(previous);Notice("队列保存失败。");return;}
 job=null;advance=false;discard=false;
 try{if(File.Exists(checkpoint))File.Delete(checkpoint);}catch{}
 Next();
 }
 static bool ResumeEntry(Entry entry){
 var r=entry.Resume;
 if(r==null)return true;
 try{
 if(r.Owner!=owner||r.Local!=entry.Local||r.Remote!=entry.Remote||r.Length!=entry.Bytes||File.Exists(r.Local)||!ValidTemp(r.Temp,r.Local)||!r.Temp.EndsWith(".part"))throw new IOException();
 var restored=new SingleDownload(r.Length,"",r.Temp);restored.Restore(r);
 job=restored;tmp=r.Temp;seconds=r.Seconds;return true;
 }catch{Notice("断点无法恢复，请检查文件。");return false;}
 }
 static void RemoveTask(Entry entry){
 if(!waiting.Contains(entry))return;
 if(entry.Resume!=null&&!Yes("移除任务并删除本地断点？"))return;
 if(!waiting.Remove(entry))return;
 if(priority==entry)priority=null;
 if(entry.Resume!=null){try{string file=entry.Resume.Temp;if(ValidTemp(file,entry.Local)&&file.EndsWith(".part"))File.Delete(file);}catch{Notice("本地断点未删除。");}}
 SaveQueue();RefreshQueue();
 }
 static void Reorder(Entry entry,Entry target,bool after){
 if(entry==target||!waiting.Contains(target)||!waiting.Remove(entry))return;
 waiting.Insert(waiting.IndexOf(target)+(after?1:0),entry);SaveQueue();RefreshQueue();
 }
 static void BindDrag(Border box,Entry entry){
 box.AllowDrop=true;Point start=new Point();bool ready=false;
 box.PreviewMouseLeftButtonDown+=(s,e)=>{ready=true;start=e.GetPosition(box);};
 box.MouseMove+=(s,e)=>{if(!ready||e.LeftButton!=MouseButtonState.Pressed||(start-e.GetPosition(box)).Length<7)return;ready=false;
 draggedTask=entry;try{DragDrop.DoDragDrop(box,new DataObject("YunZhan.Queue","move"),DragDropEffects.Move);}finally{draggedTask=null;}};
 Action reset=()=>{box.BorderThickness=new Thickness(0,0,0,1);box.SetResourceReference(Border.BorderBrushProperty,"cE5EAF1");};
 box.DragOver+=(s,e)=>{if(draggedTask==null)return;bool after=e.GetPosition(box).Y>box.ActualHeight/2;box.BorderThickness=after?new Thickness(0,0,0,2):new Thickness(0,2,0,0);box.BorderBrush=ColorOf("156B62");e.Effects=DragDropEffects.Move;e.Handled=true;
 var area=F<ScrollViewer>("taskScroll");double y=e.GetPosition(area).Y;if(y<34)area.LineUp();else if(y>area.ActualHeight-34)area.LineDown();};
 box.DragLeave+=(s,e)=>reset();
 box.Drop+=(s,e)=>{reset();if(draggedTask!=null)Reorder(draggedTask,entry,e.GetPosition(box).Y>box.ActualHeight/2);e.Handled=true;};
 }
}

