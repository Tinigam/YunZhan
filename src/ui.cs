using System;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using Microsoft.Web.WebView2.Core;
partial class Cloud{
 static void Skin(Window d){
 if(!d.Resources.MergedDictionaries.Contains(w.Resources))d.Resources.MergedDictionaries.Add(w.Resources);
 d.SetResourceReference(Window.BackgroundProperty,"cFFFFFF");d.SetResourceReference(Window.ForegroundProperty,"c172A40");d.FontFamily=w.FontFamily;d.FontSize=14;d.Icon=w.Icon;d.ShowInTaskbar=false;d.UseLayoutRounding=true;
 d.SourceInitialized+=(s,e)=>{int mode=dark?1:0;DwmSetWindowAttribute(new System.Windows.Interop.WindowInteropHelper(d).Handle,20,ref mode,4);};
 if(d.ResizeMode==ResizeMode.NoResize)d.SizeToContent=SizeToContent.Height;
 d.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape&&d.ResizeMode==ResizeMode.NoResize){e.Handled=true;d.Close();}};
 }
 static MessageBoxResult Notice(string msg,string title="云栈"){return Notice(w,msg,title);}
 static MessageBoxResult Notice(Window ownerWin,string msg,string title="云栈",MessageBoxButton mode=MessageBoxButton.OK,MessageBoxImage icon=MessageBoxImage.None,MessageBoxResult def=MessageBoxResult.None){
 var d=new Window{Title=title,Width=440,Owner=ownerWin,WindowStartupLocation=WindowStartupLocation.CenterOwner,ResizeMode=ResizeMode.NoResize};
 var p=new StackPanel{Margin=new Thickness(22)};d.Content=p;
 var body=Caption(msg,14,true);body.LineHeight=24;p.Children.Add(new ScrollViewer{Content=body,MaxHeight=300,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
 var row=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,20,0,0)};p.Children.Add(row);
 bool question=mode==MessageBoxButton.YesNo;
 if(question){var no=Btn("取消");no.IsCancel=true;no.MinWidth=78;row.Children.Add(no);}
 var ok=Btn(icon==MessageBoxImage.Warning?"确认删除":"确定",true);ok.Margin=new Thickness(0,2,0,2);ok.MinWidth=84;ok.IsDefault=!question;ok.Click+=(s,e)=>d.DialogResult=true;
 if(icon==MessageBoxImage.Warning)ok.Background=Paint("#B33838");row.Children.Add(ok);
 Skin(d);var prev=consent;consent=d;
 try{return d.ShowDialog()==true?(question?MessageBoxResult.Yes:MessageBoxResult.OK):MessageBoxResult.No;}
 finally{consent=prev;if(token==""&&prev!=null&&prev.IsVisible)prev.Close();}
 }
 static void PluginSetup(){ var legal=F<WrapPanel>("legalOptions"); legal.Children.Clear();
 foreach(var item in new[]{"用户协议与隐私说明.txt","LICENSE.txt","Local/OpenList-LICENSE.txt","Local/WebView2-LICENSE.txt","Local/WebView2-NOTICE.txt"}){
 string path=Path.GetFullPath(Path.Combine(dir,"..",item));
 var link=Btn(item=="LICENSE.txt"?"GPL 3.0":Path.GetFileNameWithoutExtension(item).Replace("-LICENSE"," 许可").Replace("-NOTICE"," 声明"));
 link.Click+=(s,e)=>{try{System.Diagnostics.Process.Start("notepad.exe","\""+path+"\"");}catch{Notice("无法打开文档，请检查安装目录。");}};
 legal.Children.Add(link);
 }
 var p=F<StackPanel>("pluginOptions");p.Children.Clear();
 var row=new WrapPanel();p.Children.Add(row);
 var edge=Btn("安装 Edge 扩展",true);var ext=Btn("本地扩展目录");var help=Btn("安装说明");
 row.Children.Add(edge);row.Children.Add(ext);row.Children.Add(help);
 const string storeUrl="https://microsoftedge.microsoft.com/addons/detail/deaifjgmpgalheeooabeolfolikahmfc";
 edge.Click+=(s,e)=>{
  try{System.Diagnostics.Process.Start("microsoft-edge:"+storeUrl);}
  catch{try{System.Diagnostics.Process.Start(storeUrl);}catch{Notice("请用 Edge 打开 "+storeUrl);}}
 };
 string folder=Path.GetFullPath(Path.Combine(dir,"..","云栈扩展"));
 ext.Click+=(s,e)=>System.Diagnostics.Process.Start("explorer.exe","\""+folder+"\"");
 help.Click+=(s,e)=>Notice(w,"Edge  ·  点击「安装 Edge 扩展」，在商店确认添加。无需开发者模式。若已手动加载旧版，请先在 edge://extensions 移除旧版。\n\nChrome  ·  在 chrome://extensions 开启开发者模式，加载本地扩展目录。\n\n勾选「允许浏览器打开云栈」，刷新分享页即可使用。","浏览器扩展");
 foreach(string scheme in new[]{"yunzhan","baiduyunguanjia"}){
 var check=new CheckBox{Content=scheme=="yunzhan"?"允许浏览器打开云栈":"接收百度客户端唤起（实验功能）",IsChecked=Ours(scheme),Margin=new Thickness(0,12,0,0),VerticalContentAlignment=VerticalAlignment.Center};
 check.SetResourceReference(Control.ForegroundProperty,"c172A40");
 check.Click+=(s,e)=>{if(!RegisterScheme(scheme,check.IsChecked==true)){check.IsChecked=Ours(scheme);string handler="";
 try{using(var k=Microsoft.Win32.Registry.ClassesRoot.OpenSubKey(scheme+@"\shell\open\command")){
 string raw=k==null?null:k.GetValue("") as string;
 if(!String.IsNullOrWhiteSpace(raw)){raw=raw.Trim();handler=Path.GetFileName(raw.StartsWith("\"")?raw.Split('"')[1]:raw.Split(' ')[0]);}
 }}catch{}
 Notice(String.IsNullOrEmpty(handler)?"无法修改 "+scheme+" 协议，请检查系统默认应用设置。":scheme+" 当前由 "+handler+" 打开，已保留原设置。");}};p.Children.Add(check);}
 }
 static string Packet(string raw){
 try{
 if(String.IsNullOrEmpty(raw)||raw.Length>8192)return null;
 if(raw.StartsWith("baiduyunguanjia://",StringComparison.OrdinalIgnoreCase))return NormalizeShare(Uri.UnescapeDataString(raw))??"manual";
 if(!raw.StartsWith("yunzhan://share/?url=",StringComparison.OrdinalIgnoreCase))return null;
 var q=System.Web.HttpUtility.ParseQueryString(raw.Substring(raw.IndexOf('?')+1));var link=NormalizeShare(q["url"]);if(link==null)return null;
 var folder=q["folder"]??"";if(folder.Length>1024||folder.Any(Char.IsControl)||folder.Contains("\\")||folder.Contains("..")||folder!=""&&!(link.Contains("baidu.com")?folder.StartsWith("/"):Regex.IsMatch(folder,"^[a-zA-Z0-9]{8,64}$")))return link+"&manual=1";
 var names=q["names"]==null?new string[0]:new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<string[]>(q["names"]);
 if(names==null||names.Length>100||names.Any(n=>!SafeLeaf(n)||n.Length>255||n.Any(Char.IsControl))||names.Distinct().Count()!=names.Length)return link+"&manual=1";
 return link+(folder==""?"":"&folder="+Uri.EscapeDataString(folder))+(names.Length==0?"":"&names="+Uri.EscapeDataString(js.Serialize(names)))+(q["manual"]=="1"?"&manual=1":"");
 }catch{return null;}
 }
 static string SubPath(string link,string folder){
 if(String.IsNullOrEmpty(folder))return link;
 return link+(link.Contains("baidu.com")?"#list/path="+Uri.EscapeDataString(folder)+"&vmode=list":"#/list/share/"+folder);
 }
 static async Task<string> ApplyChoice(CoreWebView2 browser,string link,string folder,string[] names){
 var uri=new Uri(browser.Source);var expected=new Uri(link);
 if(uri.Host!=expected.Host||uri.AbsolutePath.TrimEnd('/')!=expected.AbsolutePath.TrimEnd('/'))return "请先进入原分享。";
 string script;using(var stream=typeof(Cloud).Assembly.GetManifestResourceStream("choose.js"))using(var reader=new StreamReader(stream))script=reader.ReadToEnd();
 string call=script+"("+js.Serialize(names)+","+js.Serialize(folder)+",";
 var first=await browser.ExecuteScriptAsync(call+"false)");
 if(first=="\"folder\"")return "请进入原文件夹，再点「同步勾选」。";
 if(first=="\"missing\"")return "文件名未完整匹配，请切换列表视图或手动勾选。";
 await Task.Delay(260);
 return await browser.ExecuteScriptAsync(call+"true)")=="\"ok\""?"已勾选 "+names.Length+" 项，请核对后点击网页下载。":"请核对网页勾选项，确认后再下载。";
 }
}
