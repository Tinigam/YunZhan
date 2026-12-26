using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Interop;
using System.Windows.Threading;
using IO=System.IO;
using Forms=System.Windows.Forms;
partial class Cloud{
 static Window fly;
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr h);
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int width,int height,uint flags);
 static TextBlock FlyText(string value,double size,Brush ink,bool bold=false){
 return new TextBlock{Text=value,FontSize=size,Foreground=ink,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};
 }
 static void Dismiss(){
 if(fly!=null){var d=fly;fly=null;d.Close();}
 }
 static void TrayPanel(){TrayAt(Forms.Cursor.Position);} static void TrayAt(System.Drawing.Point pt){
 if(fly!=null){Dismiss();return;}
 if(consent!=null&&consent.IsVisible){Restore();return;}
 bool locked=token=="",night=dark;
 var fg=night?Paint("#F5F5F3"):ColorOf("172A40");var muted=night?Paint("#ADAEB5"):ColorOf("63788C");var hair=night?Paint("#333337"):ColorOf("E3E9EE");
 var tint=accent==0?(night?Paint("#C0EF69"):ColorOf("166F67")):ColorOf("156B62");
 var hover=night?Paint("#262629"):ColorOf("F3F6F9");
 var tree=new StackPanel{Margin=new Thickness(15,10,15,9)};
 var window=new Window{Width=326,SizeToContent=SizeToContent.Height,AllowsTransparency=true,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,Topmost=true,Background=Brushes.Transparent,FontFamily=w.FontFamily,FontSize=14,UseLayoutRounding=true,WindowStartupLocation=WindowStartupLocation.Manual};
 fly=window;window.Opacity=0;
 var bounds=Forms.Screen.FromPoint(pt).WorkingArea;
 var host=new Border{Background=night?Paint("#151516"):Brushes.White,BorderBrush=night?Paint("#474749"):ColorOf("E3E9EE"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(15),Child=tree};
 window.Content=host;window.Resources.MergedDictionaries.Add(w.Resources);
 var tick=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(400)};
 window.Closed+=(s,e)=>{tick.Stop();if(fly==window)fly=null;};
 window.Deactivated+=(s,e)=>{if(fly==window)Dismiss();};
 window.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape)Dismiss();};
 Action line=()=>tree.Children.Add(new Border{Height=1,Background=hair,Margin=new Thickness(0,5,0,5)});
 Func<string,string,Action,Button> item=(icon,title,action)=>{
 var b=new Button{Height=32,Margin=new Thickness(0),HorizontalContentAlignment=HorizontalAlignment.Left,Background=Brushes.Transparent};
 var row=new StackPanel{Orientation=Orientation.Horizontal};var glyph=FlyText(icon,15,fg);glyph.FontFamily=new FontFamily("Segoe MDL2 Assets");glyph.Width=30;row.Children.Add(glyph);row.Children.Add(FlyText(title,14,fg));b.Content=row;
 b.MouseEnter+=(s,e)=>b.Background=hover;b.MouseLeave+=(s,e)=>b.Background=Brushes.Transparent;
 b.Click+=(s,e)=>{Dismiss();action();};tree.Children.Add(b);return b;};
 var brand=new DockPanel{Height=30};tree.Children.Add(brand);
 var badge=FlyText(locked?"●  已锁定":online?"●  已连接":"●  未连接",12,locked||!online?muted:tint);DockPanel.SetDock(badge,Dock.Right);brand.Children.Add(badge);
 brand.Children.Add(new Image{Source=w.Icon,Width=22,Height=22,Margin=new Thickness(0,0,8,0)});brand.Children.Add(FlyText("云栈",18,fg,true));line();
 if(!locked){
 var top=new DockPanel{Height=44};tree.Children.Add(top);
 var play=new Button{Height=32,Width=40,Background=Brushes.Transparent,FontFamily=new FontFamily("Segoe MDL2 Assets"),Foreground=tint,FontSize=15,Margin=new Thickness(0)};
 var circle=new Border{BorderBrush=tint,BorderThickness=new Thickness(1.4),Width=34,Height=34,CornerRadius=new CornerRadius(17),Child=play,Margin=new Thickness(5,0,1,0)};play.Width=30;play.Height=30;var face=new FrameworkElementFactory(typeof(ContentPresenter));face.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);face.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);play.Template=new ControlTemplate(typeof(Button)){VisualTree=face};play.FontSize=13;play.Content=null;DockPanel.SetDock(circle,Dock.Right);top.Children.Add(circle);
 var headline=FlyText("",28,fg,true);top.Children.Add(headline);
 var graph=new Canvas{Height=43,ClipToBounds=true};tree.Children.Add(graph);
 var area=new Polygon{Fill=new LinearGradientBrush(Color.FromArgb(85,85,110,245),Color.FromArgb(0,85,110,245),90)};
 var stroke=new Polyline{Stroke=Paint("#7489FA"),StrokeThickness=1.7,StrokeLineJoin=PenLineJoin.Round};graph.Children.Add(area);graph.Children.Add(stroke);
 var summary=new DockPanel{Height=27};tree.Children.Add(summary);
 var pct=FlyText("",12,muted);DockPanel.SetDock(pct,Dock.Right);summary.Children.Add(pct);
 var file=FlyText("",13,fg);file.Margin=new Thickness(0,0,10,0);summary.Children.Add(file);
 var fill=new Border{Background=tint,CornerRadius=new CornerRadius(2),HorizontalAlignment=HorizontalAlignment.Left};
 var track=new Border{Height=4,Background=hair,CornerRadius=new CornerRadius(2),Child=fill,Margin=new Thickness(0,1,0,9)};tree.Children.Add(track);
 bool history=current==null&&waiting.Count==0&&finished.Count>0;
 var tabs=new Grid();tabs.ColumnDefinitions.Add(new ColumnDefinition());tabs.ColumnDefinitions.Add(new ColumnDefinition());tree.Children.Add(tabs);
 var live=new Button{Height=31,Margin=new Thickness(0),Background=Brushes.Transparent};var done=new Button{Height=31,Margin=new Thickness(0),Background=Brushes.Transparent};
 tabs.Children.Add(live);Grid.SetColumn(done,1);tabs.Children.Add(done);
 var underline=new Border{Background=tint,Height=2,Width=78,VerticalAlignment=VerticalAlignment.Bottom};tabs.Children.Add(underline);
 var rows=new StackPanel{Margin=new Thickness(0,5,0,7)};tree.Children.Add(rows);
 string signature=null;
 Action refresh=()=>{
 if(token==""){Dismiss();return;}
 int count=waiting.Count+(current==null?0:1);bool running=active>0;
 string speedLabel=running?T("speed").Text:current!=null?"已暂停":count>0?"等待下载":"暂无下载任务";
 headline.Inlines.Clear();headline.FontSize=running?31:22;
 int space=speedLabel.IndexOf(' ');if(running&&space>0){headline.Inlines.Add(new System.Windows.Documents.Run(speedLabel.Substring(0,space)));headline.Inlines.Add(new System.Windows.Documents.Run(speedLabel.Substring(space)){FontSize=16,Foreground=muted,FontWeight=FontWeights.Normal});}else headline.Text=speedLabel;
 var symbol=FlyText(running?"\uE769":"\uE768",13,tint);symbol.FontFamily=new FontFamily("Segoe MDL2 Assets");play.Content=symbol;play.ToolTip=running?"暂停下载":"继续下载";circle.Visibility=count==0?Visibility.Collapsed:Visibility.Visible;
 file.Text=current!=null?current.Name:count==0?"队列已清空":"等待开始";pct.Text=current!=null?T("percent").Text:"";
 track.Visibility=current!=null?Visibility.Visible:Visibility.Hidden;
 double progress=job!=null&&job.Total>0?(double)job.Done/job.Total:0;
 fill.Width=track.ActualWidth*Math.Max(0,Math.Min(1,progress));
 double width=graph.ActualWidth;var pts=new PointCollection();var data=current==null?new double[0]:samples.ToArray();double hi=Math.Max(1,data.DefaultIfEmpty(0).Max());
 if(data.Length<241)pts.Add(new Point(0,40));for(int j=0;j<data.Length;j++)pts.Add(new Point(width*(241-data.Length+j)/240,40-36*data[j]/hi));if(data.Length==0)pts.Add(new Point(width,40));
 stroke.Points=pts;var polygon=pts.Clone();polygon.Add(new Point(width,43));polygon.Add(new Point(0,43));area.Points=polygon;
 live.Content="进行中   "+count;done.Content="已完成   "+finished.Count;Grid.SetColumn(underline,history?1:0);live.Foreground=history?muted:fg;done.Foreground=history?fg:muted;
 string key=history+"|"+count+"|"+finished.Count+"|"+(current==null?"":current.Name)+"|"+String.Join("|",waiting.Take(3).Select(x=>x.Remote));
 if(key==signature)return;signature=key;rows.Children.Clear();
 var entries=(history?finished:waiting).Take(3).ToList();
 if(entries.Count==0){var blank=FlyText(history?"暂无完成记录":current==null?"暂无排队任务":"当前任务之后没有排队文件",12,muted);blank.Height=36;rows.Children.Add(blank);}
 foreach(var entry in entries){
 var row=new DockPanel{Height=30};var size=FlyText(Size(entry.Bytes),12,muted);DockPanel.SetDock(size,Dock.Right);row.Children.Add(size);
 var glyph=FlyText(history?"\uE73E":"\uE823",13,history?tint:muted);glyph.FontFamily=new FontFamily("Segoe MDL2 Assets");glyph.Width=24;row.Children.Add(glyph);
 var title=FlyText(IO.Path.GetFileName(entry.Local??entry.Remote),13,fg);title.Margin=new Thickness(0,0,10,0);row.Children.Add(title);
 var btn=new Button{Height=31,Margin=new Thickness(0),Content=row,HorizontalContentAlignment=HorizontalAlignment.Stretch,Background=Brushes.Transparent,ToolTip=title.Text};
 btn.MouseEnter+=(s,e)=>btn.Background=hover;btn.MouseLeave+=(s,e)=>btn.Background=Brushes.Transparent;
 btn.Click+=(s,e)=>{Dismiss();Restore();doneTab=history;Go(1);};rows.Children.Add(btn);rows.Children.Add(new Border{Height=1,Background=hair,Margin=new Thickness(9,0,9,0)});}
 };
 live.Click+=(s,e)=>{history=false;refresh();};done.Click+=(s,e)=>{history=true;refresh();};
 play.Click+=(s,e)=>{if(token==""||writing)return;if(active>0){if(cancel!=null)cancel.Cancel();}else if(current!=null)Transfer();else Next();refresh();};
 tick.Tick+=(s,e)=>refresh();graph.SizeChanged+=(s,e)=>refresh();window.Loaded+=(s,e)=>refresh();refresh();tick.Start();
 var share=Btn("＋  通过链接下载",true);share.Margin=new Thickness(0,4,0,7);share.FontWeight=FontWeights.SemiBold;share.Background=tint;share.Foreground=night?Paint("#101115"):Brushes.White;
 share.Click+=(s,e)=>{Dismiss();Restore();SharePanel();};tree.Children.Add(share);
 }
 item("\uE753",locked?"解锁云栈":"打开云栈",Restore);
 if(!locked){
 item("\uE838","打开下载目录",()=>{if(IO.Directory.Exists(saveDir))System.Diagnostics.Process.Start("explorer.exe","\""+saveDir+"\"");else{Restore();Go(3);}});
 item("\uE713","设置",()=>{Restore();Go(3);});}
 line();
 item("\uE7E8","退出云栈",()=>{if(active>0||writing)Restore();forceQuit=true;try{w.Close();}finally{forceQuit=false;}});
 window.SourceInitialized+=(s,e)=>{var h=new WindowInteropHelper(window).Handle;SetWindowPos(h,IntPtr.Zero,Math.Max(bounds.Left,pt.X-326),Math.Max(bounds.Top,pt.Y-510),0,0,21);};
 Action place=()=>{var src=PresentationSource.FromVisual(window);if(src==null)return;var m=src.CompositionTarget.TransformToDevice;
 int width=(int)Math.Ceiling(window.ActualWidth*m.M11),height=(int)Math.Ceiling(window.ActualHeight*m.M22);
 int x=Math.Max(bounds.Left+5,Math.Min(pt.X-width-10,bounds.Right-width-5));
 int y=Math.Min(pt.Y-height-10,bounds.Bottom-height-5);
 SetWindowPos(new WindowInteropHelper(window).Handle,IntPtr.Zero,x,Math.Max(bounds.Top+4,y),0,0,21);};
 window.SizeChanged+=(s,e)=>{place();window.Dispatcher.BeginInvoke(new Action(()=>{if(window.IsVisible)place();}),DispatcherPriority.Loaded);};window.ContentRendered+=(s,e)=>place();
 window.Loaded+=(s,e)=>{var m=PresentationSource.FromVisual(window).CompositionTarget.TransformToDevice;
 double max=(bounds.Height-14)/m.M22;if(window.ActualHeight>max){host.Child=null;host.Child=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,MaxHeight=max-2,Content=tree};}
 window.UpdateLayout();place();window.Dispatcher.BeginInvoke(new Action(()=>{if(window.IsVisible){place();window.Opacity=1;}}),DispatcherPriority.Loaded);};
 window.Show();SetForegroundWindow(new WindowInteropHelper(window).Handle);window.Activate();
 }
}


