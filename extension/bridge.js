function shareUri(raw){
 try {
  const u=new URL(raw);
  if(u.protocol!=="https:"||u.port||u.username||u.password||!["pan.baidu.com","pan.quark.cn"].includes(u.hostname))return "";
  let path=u.pathname;
  if(u.hostname==="pan.baidu.com"&&path==="/share/init"&&/^[\w-]{3,160}$/.test(u.searchParams.get("surl")||""))path="/s/1"+u.searchParams.get("surl");
  if(!/^\/s\/[\w-]{3,160}\/?$/.test(path))return "";
  const code=u.searchParams.get("pwd")||u.searchParams.get("passcode");
  const link=u.origin+path+(/^[a-zA-Z0-9]{4,8}$/.test(code||"")?"?pwd="+code:"");
  return "yunzhan://share/?url="+encodeURIComponent(link);
 }catch{return "";}
}
