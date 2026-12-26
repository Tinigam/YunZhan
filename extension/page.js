(()=>{
 const baidu=location.hostname==="pan.baidu.com";
 const toolbar=baidu?".share-list-toolbar__pill button[title='下载']":".share-btns .share-download";
 const rows=baidu?"dd.JS-list-view-item":"tr.ant-table-row";
 let takeover=false,style=null;
 function selected(row){
  return baidu?row.querySelector('[role=checkbox]')?.getAttribute("aria-checked")==="true":!!row.querySelector("input[type=checkbox]:checked");
 }
 function filename(row){
  const el=row.querySelector(baidu?"a.filename":".filename-text");
  return el?.title||el?.textContent?.trim();
 }
 function packet(row){
  const link=shareUri(location.href);if(!link)return "";
  const found=row?[row]:Array.from(document.querySelectorAll(rows)).filter(selected);
  const names=found.map(filename).filter(Boolean);
  const hash=location.hash;
  const folder=baidu?new URLSearchParams(hash.replace(/^#list\//,"")).get("path"):hash.match(/^#\/list\/share\/([a-z0-9]{8,64})$/i)?.[1];
  let uri=link;
  if(folder&&folder!=="/")uri+="&folder="+encodeURIComponent(folder);
  if(names.length&&names.length===found.length)uri+="&names="+encodeURIComponent(JSON.stringify(names));
  if(uri.length>7200||names.length!==found.length||names.length>100)return link+"&manual=1";
  return uri;
 }
 const decorated=new Map();
 function refresh(){
  const zone=!!(takeover&&shareUri(location.href));
  const targets=zone?(baidu?Array.from(document.querySelectorAll("button,[role=button]")).filter(b=>!b.closest("dd,dialog,[role=dialog]")&&(b.title==="下载"||b.textContent.trim()==="下载"||decorated.has(b))):Array.from(document.querySelectorAll(toolbar))):[];
  for(const [b,v] of decorated)if(!targets.includes(b)||!v.node.isConnected){
   if(v.node.nodeValue===v.text)v.node.nodeValue=v.old;
   b.title=v.title;b.removeAttribute("data-yz");b.removeAttribute("data-yz-count");decorated.delete(b);
  }
  if(!targets.length)return;
  const n=Array.from(document.querySelectorAll(rows)).filter(selected).length;
  for(const b of targets){
   if(!decorated.has(b)){
    const walk=document.createTreeWalker(b,NodeFilter.SHOW_TEXT);let node;
    while((node=walk.nextNode())&&node.nodeValue.trim()!=="下载"){}
    if(!node)continue;
    const v={node,old:node.nodeValue,title:b.title,text:"云栈下载"};
    const before=b.getBoundingClientRect(),p=b.parentElement;
    node.nodeValue=v.text;b.setAttribute("data-yz","");
    if(b.scrollWidth>b.clientWidth+1||p.scrollWidth>p.clientWidth+1||b.getBoundingClientRect().height>before.height+2||b.getBoundingClientRect().width>before.width+30){v.text="云栈";node.nodeValue=v.text;}
    decorated.set(b,v);
   }
   const tip=n?"用云栈下载已选 "+n+" 项":"用云栈打开分享，选择要下载的文件";
   if(b.title!==tip)b.title=tip;
  }
  if(!style?.isConnected){
   style=document.createElement("style");
   style.textContent="[data-yz]{white-space:nowrap!important;cursor:pointer}[data-yz]:focus-visible{outline:2px solid #178577;outline-offset:2px}";
   document.head.append(style);
  }
 }
 chrome.storage.local.get("takeover",v=>{takeover=v.takeover!==false;refresh()});
 chrome.storage.onChanged.addListener(ch=>{if(ch.takeover){takeover=!!ch.takeover.newValue;refresh()}});
 window.addEventListener("click",e=>{
  if(!takeover||!e.isTrusted||e.button!==0||e.ctrlKey||e.metaKey||e.shiftKey||e.altKey||!shareUri(location.href))return;
  const el=e.target.closest?.("[data-yz],button,a,[role=button],.share-download,[class*=download],[class*=Download]");
  if(!el||el.closest("dialog,[role=dialog]")||el.disabled||el.getAttribute("aria-disabled")==="true")return;
  const label=(el.innerText||el.title||el.getAttribute("aria-label")||"").replace(/\s/g,"");
  if(!el.closest("[data-yz]")&&!/^(?:下载|立即下载|下载文件|下载到本地)(?:[（(][\d.]+(?:[KMGT]B|项|个)?[）)])?$/i.test(label))return;
  const uri=packet(el.closest(rows));if(!uri)return;
  e.preventDefault();e.stopImmediatePropagation();location.href=uri;
 },true);
 document.addEventListener("DOMContentLoaded",refresh);
 window.addEventListener("hashchange",refresh);
 setInterval(refresh,700);
})();

