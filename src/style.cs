using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Forms=System.Windows.Forms;
partial class Cloud{
 static int accent,appearance,closeMode;
 static bool forceQuit,askingClose;
 static Forms.NotifyIcon tray;
 static System.Drawing.Icon trayPicture;
 static readonly string[][] tones={
 new[]{"松绿","116F63","096B5E","E1F3EE","21473F","84EBD1"},
 new[]{"海蓝","2662BA","205BA9","E6F0FF","203D5D","97C8FF"},
 new[]{"靛紫","6950B9","6346A3","F0EBFF","3D315D","CCB9FF"},
 new[]{"玫红","AE3865","A72C58","FCE8F0","542D40","FFAACC"},
 new[]{"琥珀","A04D11","964508","FFF0DE","513821","FFBE82"},
 new[]{"石墨","485A70","3C506B","E8EEF5","344357","C3D8F4"}};
 static string styleFile{get{return Path.ChangeExtension(keyfile,"ui");}}
 static void ReadStyle(){
 try{var a=File.ReadAllLines(styleFile).Select(Int32.Parse).ToArray();if(a.Length==3&&a[0]>=0&&a[0]<tones.Length&&a[1]>=0&&a[1]<=2&&a[2]>=0&&a[2]<=2){accent=a[0];appearance=a[1];closeMode=a[2];}}catch{}
 }
 static void WriteStyle(){
 if(smoke)return;try{Directory.CreateDirectory(Path.GetDirectoryName(styleFile));File.WriteAllLines(styleFile,new[]{accent.ToString(),appearance.ToString(),closeMode.ToString()});}catch{Notice("本次更改已生效，但没有保存到本机。");}
 }
 static Brush ColorOf(string id){return (Brush)w.Resources["c"+id];}
 static void Personalize(){
 var t=tones[accent];w.Resources["c166F67"]=Paint("#"+t[1]);
 w.Resources["c156B62"]=w.Resources["c167E72"]=Paint("#"+t[dark?5:2]);
 w.Resources["cE1F3EE"]=Paint("#"+t[dark?4:3]);
 var p=F<StackPanel>("personal");p.Children.Clear();
 p.Children.Add(Caption("显示模式",14,true));
 Options(p,new[]{"跟随系统","浅色","深色"},appearance,n=>{appearance=n;WriteStyle();Theme();});
 p.Children.Add(Caption("主题色",14,true));
 var line=new WrapPanel{Margin=new Thickness(0,8,0,16)};p.Children.Add(line);
 for(int i=0;i<tones.Length;i++){
 int n=i;var button=Btn(tones[n][0]);var content=new StackPanel{Orientation=Orientation.Horizontal};
 var dot=new Border{Width=20,Height=20,Background=Paint("#"+tones[n][1]),CornerRadius=new CornerRadius(10),Margin=new Thickness(0,0,7,0)};
 if(n==accent)dot.Child=new TextBlock{Text="✓",Foreground=Brushes.White,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
 content.Children.Add(dot);content.Children.Add(new TextBlock{Text=tones[n][0],VerticalAlignment=VerticalAlignment.Center});button.Content=content;
 button.SetResourceReference(Button.BackgroundProperty,n==accent?"cE1F3EE":"cFFFFFF");
 button.SetResourceReference(Button.ForegroundProperty,n==accent?"c156B62":"c172A40");
 button.Click+=(s,e)=>{accent=n;WriteStyle();Theme();};line.Children.Add(button);}
 p.Children.Add(Caption("关闭主窗口时",14,true));
 Options(p,new[]{"每次询问","最小化到托盘","退出云栈"},closeMode,n=>{closeMode=n;WriteStyle();Personalize();});
 GateSettings(p);
 var exit=Btn("退出云栈");exit.HorizontalAlignment=HorizontalAlignment.Left;exit.Margin=new Thickness(0,10,0,0);exit.SetResourceReference(Button.BackgroundProperty,"cFFFFFF");exit.Click+=(a,b)=>{forceQuit=true;try{w.Close();}finally{forceQuit=false;}};p.Children.Add(exit);foreach(Window win in Application.Current.Windows){if(!win.IsVisible)continue;int mode=dark?1:0;var handle=new System.Windows.Interop.WindowInteropHelper(win).Handle;if(handle!=IntPtr.Zero)DwmSetWindowAttribute(handle,20,ref mode,4);}
 B("tabLive").Background=!doneTab?ColorOf("E1F3EE"):Brushes.Transparent;B("tabDone").Background=doneTab?ColorOf("E1F3EE"):Brushes.Transparent;
 }
 static void Options(Panel panel,string[] labels,int value,Action<int> change){
 var line=new WrapPanel{Margin=new Thickness(0,7,0,14)};panel.Children.Add(line);
 for(int i=0;i<labels.Length;i++){int n=i;var b=Btn(labels[i],i==value);if(i!=value)b.SetResourceReference(Button.BackgroundProperty,"cFFFFFF");b.Click+=(s,e)=>change(n);line.Children.Add(b);}
 }
 static int AskExit(){
 int result=0;var p=new StackPanel{Margin=new Thickness(24)};
 var d=new Window{Title="关闭云栈",Owner=w,WindowStartupLocation=WindowStartupLocation.CenterOwner,Width=445,ResizeMode=ResizeMode.NoResize,Content=p};
 p.Children.Add(Caption("关闭后是否继续在后台运行？",18,true));
 var detail=Caption("最小化后继续下载。",14);detail.Margin=new Thickness(0,10,0,17);p.Children.Add(detail);
 var remember=new CheckBox{Content="记住选择",VerticalContentAlignment=VerticalAlignment.Center};
 remember.SetResourceReference(Control.ForegroundProperty,"c63788C");p.Children.Add(remember);
 var row=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,22,0,0)};p.Children.Add(row);
 var quit=Btn("退出云栈");var hide=Btn("最小化到托盘",true);hide.Margin=new Thickness(0,2,0,2);hide.IsDefault=true;
 row.Children.Add(quit);row.Children.Add(hide);quit.Click+=(s,e)=>{result=2;d.DialogResult=true;};hide.Click+=(s,e)=>{result=1;d.DialogResult=true;};
 Skin(d);consent=d;try{d.ShowDialog();}finally{consent=null;}
 if(result!=0&&remember.IsChecked==true){closeMode=result;WriteStyle();Personalize();}return result;
 }
 static void Restore(){
 if(!w.IsVisible)w.Show();if(w.WindowState==WindowState.Minimized)w.WindowState=WindowState.Normal;w.Activate();
 if(consent!=null&&consent.IsVisible)consent.Activate();else if(!smoke&&token==""&&!busy)Unlock();
 }
 static void TrayInit(){
 tray=new Forms.NotifyIcon();using(var stream=typeof(Cloud).Assembly.GetManifestResourceStream("icon.ico"))trayPicture=new System.Drawing.Icon(stream,32,32);
 tray.Icon=trayPicture;tray.Text="云栈";
 tray.MouseClick+=(s,e)=>{if(e.Button==Forms.MouseButtons.Left)w.Dispatcher.BeginInvoke(new Action(()=>{Dismiss();Restore();}));else if(e.Button==Forms.MouseButtons.Right){var anchor=Forms.Cursor.Position;w.Dispatcher.BeginInvoke(new Action(()=>TrayAt(anchor)));}};
 w.Closed+=(s,e)=>{Dismiss();tray.Visible=false;tray.Dispose();trayPicture.Dispose();}; }
 static void OnClosing(object sender,System.ComponentModel.CancelEventArgs e){
 if(e.Cancel||smoke||closing&&active==0)return;
 if(askingClose){e.Cancel=true;return;}
 int mode=forceQuit?2:closeMode;
 if(mode==0){askingClose=true;try{mode=AskExit();}finally{askingClose=false;}}
 if(mode==0){e.Cancel=true;return;}
 if(mode==1){
 e.Cancel=true;
 try{if(tray==null)TrayInit();tray.Visible=true;w.Dispatcher.BeginInvoke(new Action(()=>{if(w.IsVisible)w.Hide();}));}catch{Notice("托盘图标不可用，请重试或选择退出。");}
 return;
 }
 if(writing){e.Cancel=true;Notice("文件操作仍在进行，请等待完成后退出。");return;}
 if(active>0){e.Cancel=true;if(!closing&&Yes("暂停下载并保存断点后退出？")){closing=true;cancel.Cancel();}}
 }
}
partial class Cloud{
 static void EnsureLocalData(){
 string dataDir=Path.Combine(dir,"data");Directory.CreateDirectory(dataDir);
 string config=Path.Combine(dataDir,"config.json");
 if(!File.Exists(config))File.WriteAllText(config,"{\"scheme\":{\"address\":\"127.0.0.1\",\"http_port\":5244,\"https_port\":-1},\"log\":{\"enable\":false}}",new System.Text.UTF8Encoding(false));
 }
 static async System.Threading.Tasks.Task FirstUse(){
 dynamic info=await Api("public/init_status",null);if((bool)info["initialized"])return;
 var random=new byte[24];using(var rng=System.Security.Cryptography.RandomNumberGenerator.Create())rng.GetBytes(random);
 string pass=Convert.ToBase64String(random)+"A2!";
 await Api("public/init/setup",new{username="admin",password=pass,confirm_password=pass,admin_password=pass,admin_username="admin"});
 }
}


