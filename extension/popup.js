const take=document.querySelector("#take");
chrome.storage.local.get("takeover",v=>take.checked=v.takeover!==false);
take.onchange=()=>chrome.storage.local.set({takeover:take.checked});

