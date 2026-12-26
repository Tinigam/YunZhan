((expected,folder,names,manual,retry)=>{
 const bd=location.hostname==='pan.baidu.com';
 if(location.origin+location.pathname.replace(/\/`$/,'')!==expected)return 'wait';
 const here=bd?new URLSearchParams(location.hash.replace(/^#list\//,'')).get('path'):location.hash.match(/^#\/list\/share\/([a-z0-9]{8,64})`$/i)?.[1];
 if((here||'/')!==(folder||'/'))return 'folder';
 const rows=[...document.querySelectorAll(bd?'dd.JS-list-view-item':'tr.ant-table-row')];
 if(!rows.length)return 'wait';
 if(manual||(!names.length&&rows.length!==1))return 'choose';
 const picked=rows.filter(r=>bd?r.querySelector('[role=checkbox]')?.getAttribute('aria-checked')==='true':r.querySelector('input[type=checkbox]')?.checked);
 const label=r=>{const e=r.querySelector(bd?'a.filename':'.filename-text');return e?.title||e?.textContent?.trim()};
 if(names.length&&(picked.length!==names.length||!names.every(n=>picked.filter(r=>label(r)===n).length===1)))return 'mismatch';
 if(!names.length){
  if(/\d+\s*(个文件|项)/.test(rows[0].innerText))return 'choose';
  if(!picked.length){if(retry)return "manual";const box=rows[0].querySelector(bd?'[role=checkbox]':'input[type=checkbox]');if(!box||box.disabled)return 'manual';box.click();return 'select';}
 }
 const buttons=[...document.querySelectorAll(bd?'button,[role=button]':'.share-btns .share-download')];
 const b=buttons.find(el=>!el.closest('dd,tr,[role=dialog],dialog')&&el.getBoundingClientRect().width>0&&!el.disabled&&el.getAttribute('aria-disabled')!=='true'&&(el.innerText||el.title||'').replace(/\s/g,'')==='下载');
 if(!b)return 'manual';
 b.click();return 'sent';
})


