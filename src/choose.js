((names,folder,verify)=>{
 const bd=location.hostname==="pan.baidu.com";
 if(!bd&&location.hostname!=="pan.quark.cn")return "wrong";
 const here=()=>bd?new URLSearchParams(location.hash.replace(/^#list\//,"")).get("path"):location.hash.match(/^#\/list\/share\/([a-z0-9]{8,64})$/i)?.[1];
 if((here()||"/")!==(folder||"/"))return "folder";
 const all=()=>Array.from(document.querySelectorAll(bd?"dd.JS-list-view-item":"tr.ant-table-row")).map(r=>{
  const label=r.querySelector(bd?"a.filename":".filename-text"),box=r.querySelector(bd?"[role=checkbox]":"input[type=checkbox]");
  return {name:label?.title||label?.textContent?.trim(),box,on:bd?box?.getAttribute("aria-checked")==="true":!!box?.checked};
 });
 const list=all(),wanted=new Set(names);
 if(!list.length||list.some(r=>!r.box||r.box.disabled||!r.name)||names.some(n=>list.filter(r=>r.name===n).length!==1))return "missing";
 if(!verify)for(const r of list){
  if(r.on!==wanted.has(r.name))r.box.click();
 }
 
 const after=all().filter(r=>r.on);
 return after.length===names.length&&after.every(r=>wanted.has(r.name))?"ok":"check";
})

