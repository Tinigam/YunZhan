using System;
using System.Net.Http;
using System.Net;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;
class SingleDownload {
  public long Done,Total;
 public int Live;
 public volatile string Phase="准备连接";
 
 
 public class Snapshot{
 public long[] Next,End;public string Version,Remote,Local,Temp,Modified,Owner;public long Bytes,Length;public double Seconds;
 }
 public Snapshot Save(){
 lock(gate){return new Snapshot{Next=next.Take(Count).ToArray(),End=end.Take(Count).ToArray(),Version=version,Bytes=Done,Length=Total};}
 }
 public void Restore(Snapshot s){
 if(s.Next.Length<1||s.Next.Length>32||s.Next.Length!=s.End.Length||s.Length!=Total)throw new IOException();
 long remaining=0,prev=0;
 for(int i=0;i<s.Next.Length;i++){if(s.Next[i]<prev||s.Next[i]>s.End[i]||s.End[i]>Total)throw new IOException();remaining+=s.End[i]-s.Next[i];prev=s.End[i];}
 if(Total-remaining!=s.Bytes||s.Bytes<0||!File.Exists(FileName)||new FileInfo(FileName).Length<s.Bytes||new FileInfo(FileName).Length>Total)throw new IOException();
 created=true;next=s.Next;end=s.End;Count=next.Length;version=s.Version;Done=s.Bytes;
 }
 public int Count; public int LastStatus;
 public string Link,FileName;
 long[] next,end;
 object gate=new object();
 public SingleDownload(long length,string link,string name){
 Total=length;Link=link;FileName=name;
 Count=1;next=new long[]{0};end=new long[]{length};
 }
 string version;
 bool created;
 public async Task Run(HttpClient client,CancellationToken ct){
 using(var file=new FileStream(FileName,created?FileMode.Open:FileMode.CreateNew,FileAccess.Write,FileShare.None,65536,true)){
 created=true;LastStatus=0;Phase=Done==0?"正在下载":"断点续传";
 byte[] buffer=new byte[65536];
 for(int i=0;i<Count;i++){
 ct.ThrowIfCancellationRequested();
 long from=next[i],to=end[i];
 if(from==to&&Total!=0)continue;
 using(var req=new HttpRequestMessage(HttpMethod.Get,Link)){
 bool range=from>0||to<Total;
 if(range)req.Headers.Range=new System.Net.Http.Headers.RangeHeaderValue(from,to-1);
 Interlocked.Exchange(ref Live,1);
 try{
 using(var res=await client.SendAsync(req,HttpCompletionOption.ResponseHeadersRead,ct).ConfigureAwait(false)){
 int status=(int)res.StatusCode;
 if(status==206){
 var r=res.Content.Headers.ContentRange;
 if(r==null||r.From!=from||r.To!=to-1||r.Length!=Total)throw new IOException("续传位置不一致，已保留本机断点。");
 }else if(status==200&&range)throw new IOException("服务不支持此断点，未覆盖本机文件。");
 else if(status!=200){LastStatus=status;throw new IOException("服务返回 "+status+"，已停止。");}
 if(res.Content.Headers.ContentLength.HasValue&&res.Content.Headers.ContentLength.Value!=to-from)throw new IOException("文件大小变化，已停止。");
 string tag=res.Headers.ETag==null?null:res.Headers.ETag.ToString();
 if(version!=null&&tag!=version)throw new IOException("文件版本变化，已停止。");
 version=tag;
 using(var input=await res.Content.ReadAsStreamAsync().ConfigureAwait(false))
 using(ct.Register(()=>input.Dispose())){
 file.Position=from;
 while(next[i]<to){
 int n=await input.ReadAsync(buffer,0,(int)Math.Min(to-next[i],buffer.Length),ct).ConfigureAwait(false);
 if(n==0)throw new IOException("连接提前结束。");
 await file.WriteAsync(buffer,0,n).ConfigureAwait(false);
 lock(gate){next[i]+=n;Interlocked.Add(ref Done,n);}
 }
 }
 }}finally{Interlocked.Exchange(ref Live,0);}
 }}
 if(Done!=Total||file.Length!=Total)throw new IOException("大小校验失败。");
 }}
}
