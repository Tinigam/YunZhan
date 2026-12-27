importScripts("bridge.js");
chrome.runtime.onInstalled.addListener(()=>{
 chrome.contextMenus.removeAll(()=>chrome.contextMenus.create({
 id:"share",title:"通过云栈下载",contexts:["link"],
 targetUrlPatterns:["https://pan.baidu.com/s/*","https://pan.baidu.com/share/init*","https://pan.quark.cn/s/*"]}));
});
chrome.contextMenus.onClicked.addListener((info,tab)=>{
 const link=shareUri(info.linkUrl);
 if(info.menuItemId==="share"&&link)chrome.tabs.update(tab.id,{url:link},()=>{if(chrome.runtime.lastError)chrome.tabs.create({url:link});});
});

