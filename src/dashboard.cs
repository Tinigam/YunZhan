using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Shapes;
partial class Cloud{
 static string recentKey;
 static void OverviewWire(){
 B("dashCancel").Click+=(s,e)=>Drop();B("overview").Click+=(s,e)=>Go(4);B("dashTasks").Click+=(s,e)=>Go(1);
 B("dashHistory").Click+=(s,e)=>{doneTab=true;Go(1);};
 B("dashPlay").Click+=(s,e)=>{if(token==""||writing)return;if(active>0){if(cancel!=null)cancel.Cancel();}else if(current!=null)Transfer();else if(waiting.Count>0)Next();else SharePanel();};
 var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(450)};
 timer.Tick+=(s,e)=>{if(page==4&&w.IsVisible&&w.WindowState!=WindowState.Minimized&&token!="")OverviewStats();};timer.Start();w.Closed+=(s,e)=>timer.Stop();
 }
 static async void Overview(){
 recentKey=null;OverviewStats();var g=generation;T("bdState").Text=T("qState").Text="读取中…";
 try{var stores=await Drives();if(g!=generation||page!=4)return;
 foreach(bool bd in new[]{true,false}){
 var rec=stores.FirstOrDefault(a=>IsDrive(a,bd)&&!((string)a["mount_path"]).StartsWith("/.yz-login-"));
 var field=T(bd?"bdState":"qState");
 field.Text=rec==null?"连接网盘  ＋":(bool)rec["disabled"]?"已停用":Convert.ToString(rec["status"])=="work"?"已连接  →":"检查授权";
 }
 }catch{if(g==generation)T("bdState").Text=T("qState").Text="检查连接";}
 }
 static void OverviewStats(){
 bool live=active>0&&current!=null;
 T("dashStatus").Text=live?"正在下载":current!=null?"已暂停":waiting.Count>0?"等待下载":"暂无下载任务";
 string speed=live?T("speed").Text:"0 MB/s";var parts=speed.Split(' ');
 T("dashNumber").Text=parts[0];T("dashUnit").Text=parts.Length>1?parts[1]:"";
 T("dashFile").Text=current!=null?current.Name:waiting.Count>0?System.IO.Path.GetFileName(waiting[0].Local):"队列已清空";
 T("dashPct").Text=current==null?"":T("percent").Text;
 T("dashBytes").Text=current!=null?T("bytes").Text+"   ·   "+waiting.Count+" 项等待":finished.Count+" 项已完成";
 var bar=F<Border>("dashTrack");F<Border>("dashFill").Width=bar.ActualWidth*(job==null||job.Total==0?0:Math.Min(1,(double)job.Done/job.Total));
 Show("dashCancel",current!=null);B("dashPlay").Content=live?"Ⅱ  暂停":current!=null?"继续下载":waiting.Count>0?"开始下载":"＋  新建下载";
 DrawOverview();
 var key=finished.Count+"|"+(finished.Count>0?finished[0].Local:"");if(key==recentKey)return;recentKey=key;
 var rows=F<StackPanel>("recentRows");rows.Children.Clear();
 if(finished.Count==0){var blank=Caption("完成的下载将显示在这里。");blank.Margin=new Thickness(0,36,0,0);rows.Children.Add(blank);return;}
 foreach(var f in finished.Take(5)){
 var row=new DockPanel();var icon=FlyText("\uE8A5",17,ColorOf("156B62"));icon.FontFamily=new FontFamily("Segoe MDL2 Assets");icon.Width=32;row.Children.Add(icon);
 var folderIcon=FlyText("\uE838",16,ColorOf("63788C"));folderIcon.FontFamily=new FontFamily("Segoe MDL2 Assets");DockPanel.SetDock(folderIcon,Dock.Right);row.Children.Add(folderIcon);
 var size=FlyText(Size(f.Bytes),13,ColorOf("63788C"));size.Margin=new Thickness(12,0,18,0);DockPanel.SetDock(size,Dock.Right);row.Children.Add(size);
 row.Children.Add(FlyText(System.IO.Path.GetFileName(f.Local),14,ColorOf("172A40")));
 var btn=new Button{Content=row,HorizontalContentAlignment=HorizontalAlignment.Stretch,Height=38,Margin=new Thickness(0),ToolTip="在文件夹中显示  ·  "+f.Local};
 btn.Click+=(s,e)=>{if(File.Exists(f.Local))System.Diagnostics.Process.Start("explorer.exe","/select,\""+f.Local+"\"");else Notice("本地文件已移动或删除。");};
 btn.MouseEnter+=(s,e)=>btn.Background=ColorOf("F3F6F9");btn.MouseLeave+=(s,e)=>btn.Background=Brushes.Transparent;
 rows.Children.Add(btn);rows.Children.Add(new Border{Height=1,Background=ColorOf("E5EAF1")});}
 }
 static void DrawOverview(){
 var p=F<Canvas>("dashPlot");double width=p.ActualWidth-70,height=p.ActualHeight-23;if(width<50||height<40)return;p.Children.Clear();
 var values=samples.ToArray();var max=Math.Max(1024,values.DefaultIfEmpty(0).Max()*1.15);double factor=max>=1048576?1048576:1024;string unit=factor==1024?" KB/s":" MB/s";
 double step=Math.Ceiling(max/factor/4);max=4*step*factor;
 for(int i=0;i<=4;i++){
 var t=FlyText((step*(4-i)).ToString("0")+unit,11,ColorOf("63788C"));Canvas.SetTop(t,i*height/4+2);p.Children.Add(t);
 p.Children.Add(new Line{X1=64,X2=64+width,Y1=10+i*height/4,Y2=10+i*height/4,Stroke=ColorOf("708299"),Opacity=.48,StrokeDashArray=new DoubleCollection{1,5}});}
 var points=new PointCollection();if(values.Length<241)points.Add(new Point(64,height+10));
 for(int i=0;i<values.Length;i++)points.Add(new Point(64+(241-values.Length+i)*width/240,10+height*(1-values[i]/max)));
 if(values.Length==0)points.Add(new Point(width+64,10+height));
 var poly=points.Clone();poly.Add(new Point(width+64,10+height));poly.Add(new Point(64,10+height));
 p.Children.Add(new Polygon{Points=poly,Fill=new LinearGradientBrush(Color.FromArgb(90,88,125,255),Color.FromArgb(0,88,125,255),90)});
 p.Children.Add(new Polyline{Points=points,Stroke=Paint(dark?"#849BFF":"#4465CF"),StrokeLineJoin=PenLineJoin.Round,StrokeThickness=2.4});
 var dot=new Ellipse{Height=9,Width=9,Fill=Paint("#6989FF"),Stroke=Brushes.White,StrokeThickness=1.6};Canvas.SetLeft(dot,width+59.5);Canvas.SetTop(dot,points.Last().Y-4.5);p.Children.Add(dot);
 }
}

