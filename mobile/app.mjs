import {validateEnvelope, unlockEnvelope, generateCode, generateCertificationCode, splitRequest} from './crypto.mjs';
const $ = id => document.getElementById(id);
const storageName = 'dtce-mobile-encrypted-key-v1';
let envelope = null, signingKey = null, deadline = 0, generation = 0, busy = false;
const expected = await fetch('./public-key.json', {cache:'no-cache'}).then(r => {if(!r.ok) throw new Error('Public key unavailable'); return r.json();}).catch(() => null);
const unavailable = !globalThis.isSecureContext || !globalThis.crypto?.subtle || !expected;
// Every workspace, grouped, with a sub check box each (owner, 19 December 2026); same list as Windows (src/ProgramAccess.cs Workspaces) and the iPhone app.
// [level, name, access]; access 0 = a group heading (the rows under it). Rows with the same access check together.
const workspaces = [
  [0,'Schedule Formatters',0],
  [1,'Beam Schedule Formatter',65],[1,'Slab Schedule Formatter',65],[1,'Column Schedule Formatter',65],[1,'Foundation Formatter',65],
  [0,'Bill of Quantities',0],
  [1,'Bill of Quantities / Estimators',2],[1,'Bar Bending Schedule',4096],
  [0,'Design Sheets',0],
  [1,'Design Loads',0],
  [2,'Live Loads',18560],[2,'Dead Loads',18560],[2,'Wind Load (NSCP 2015)',18560],[2,'Earthquake Load & RSA Curve Builder',18560],[2,'Load Combinations (NSCP 2015)',18560],
  [1,'Foundations',0],
  [2,'Strap Foundation',1024],[2,'Pile Capacity',1024],[2,'Pile Cap Design',1024],
  [1,'Trusses',0],
  [2,'Truss Connections',32],[2,'Truss Support on RC',512],
  [1,'Beam Design (with deflection)',256],[1,'Purlin Design',16],[1,'Splice, Development & Hooks',4],[1,'Staircase Design',8192],
  [0,'STAAD and Structural Report',0],
  [1,'STAAD (Beam Offsets, Floor Diaphragm)',256],[1,'Structural Report (RCDC / SFA)',256]];
const allApps = workspaces.reduce((n,w)=>n|w[2],0);
const maskOf = i => { if(workspaces[i][2]) return workspaces[i][2]; let m=0; for(let j=i+1;j<workspaces.length&&workspaces[j][0]>workspaces[i][0];j++) m|=workspaces[j][2]; return m; };
const expand = v => { v&=allApps; if(v&65) v|=65; if(v&18560) v|=18560; return v; };
let selectedApps = 0;
const appBoxes = workspaces.map((w,i)=>{const label=document.createElement('label');label.className='check level'+w[0]+(w[2]?'':' group');const box=document.createElement('input');box.type='checkbox';box.className='app';box.dataset.index=i;const span=document.createElement('span');span.textContent=w[1];label.append(box,span);$('apps').append(label);return box;});
function showApps(){appBoxes.forEach((box,i)=>{const m=maskOf(i);box.checked=(selectedApps&m)===m;box.indeterminate=!box.checked&&(selectedApps&m)!==0;});}
function setApps(v){selectedApps=expand(v);showApps();}
appBoxes.forEach((box,i)=>box.addEventListener('change',()=>{const m=maskOf(i);setApps((selectedApps&m)===m?selectedApps&~m:selectedApps|m);clearOutput();}));
function status(message, error=false) { $('status').textContent=message; $('status').className=error?'error':''; }
function clearOutput() { generation++; $('output').value=''; $('expiry').textContent='Ready after unlocking and selecting apps.'; $('copy').disabled=$('share').disabled=true; }
function lock() { signingKey=null; deadline=0; generation++; $('password').value=''; $('generate').disabled=$('lock').disabled=true; $('unlock').disabled=unavailable; $('state').textContent='Locked'; $('state').className='badge'; document.body.classList.remove('unlocked'); clearOutput(); }
function touch() { if(signingKey) deadline=Date.now()+300000; }
function saveEncrypted() { try {if($('remember').checked && envelope) localStorage.setItem(storageName, JSON.stringify(envelope)); else localStorage.removeItem(storageName);} catch {status('Storage unavailable. Keep your encrypted key file in Files.');} }
try { const saved=localStorage.getItem(storageName); if(saved){envelope=validateEnvelope(JSON.parse(saved)); $('remember').checked=true; $('file-name').textContent='Saved encrypted key ready';} } catch {status('Choose your encrypted mobile key again.');}
$('key-id').textContent=expected?'Desktop key ID: '+expected.keyId:'Public key configuration unavailable';
if(unavailable){ $('unlock').disabled=true; status('Open this app over HTTPS in Safari or Chrome. Key configuration and Web Crypto are required.',true); }
$('key-file').addEventListener('change',async event=>{const file=event.target.files[0]; if(!file)return;lock();envelope=null; try {if(file.size>40000)throw new Error('Key file is too large.'); envelope=validateEnvelope(JSON.parse(await file.text())); $('file-name').textContent=file.name; saveEncrypted(); status('Key file loaded. Enter its export password.'); $('password').focus();}catch(error){status(error.message,true);}finally{event.target.value='';}});
$('remember').addEventListener('change',saveEncrypted);
$('unlock').addEventListener('click',async()=>{if(busy)return;if(!envelope){status('Choose your exported mobile key first.',true);return;}const password=$('password').value; $('password').value='';if(!password){status('Enter your export password.',true);return;}busy=true;$('unlock').disabled=true;const attempt=++generation;status('Unlocking on this deviceâ€¦');try{const key=await unlockEnvelope(envelope,password,expected);if(attempt!==generation || document.hidden)return;signingKey=key;touch();$('generate').disabled=$('lock').disabled=false;$('state').textContent='Unlocked';$('state').className='badge ready';document.body.classList.add('unlocked');status('Key unlocked. Paste the user request and select apps.');}catch(error){status(error.message,true);}finally{busy=false;if(!signingKey)$('unlock').disabled=unavailable;}});
$('lock').addEventListener('click',()=>{lock();status('Key locked.');});
$('forget').addEventListener('click',()=>{lock();envelope=null;try{localStorage.removeItem(storageName);}catch{}$('file-name').textContent='No key selected';$('remember').checked=false;status('Saved key removed from this browser.');});
const certification = () => $('mode').value === 'certification';
function setMode() {
  clearOutput();
  $('certification-settings').hidden=!certification();
  $('normal-settings').hidden=certification();
  $('generate').textContent=certification()?'Generate certification code':'Generate 8-hour access';
  $('duration-help').textContent=certification()?'30 days starts at generation. Requires updated User v1.4.27 or newer, matching the version above.':'8 hours starts at generation. Keep your phone date and time set automatically.';
}
$('mode').addEventListener('change',setMode);
$('version').addEventListener('input',clearOutput);
setMode();
$('request').addEventListener('input',()=>{clearOutput();const asked=splitRequest($('request').value).apps;if(asked)setApps(asked);});
$('generate').addEventListener('click',async()=>{if(busy)return;clearOutput();if(!signingKey||Date.now()>=deadline){lock();status('Unlock your key to continue.',true);return;}touch();const attempt=generation;const apps=selectedApps;busy=true;$('generate').disabled=true;try{const result=certification()?await generateCertificationCode(signingKey,$('version').value.trim()):await generateCode(signingKey,$('request').value,apps);if(attempt!==generation||!signingKey)return;$('output').value=result.code;$('expiry').textContent='Expires '+new Date(result.expiry*1000).toLocaleString()+'. Project Information included.';$('copy').disabled=$('share').disabled=false;status(certification()?'Certification code ready for User v'+result.version+'. Put it in Notes for certification.':'Code generated. Send it to the user for this request.');}catch(error){status(error.message,true);}finally{busy=false;$('generate').disabled=!signingKey;}});
$('copy').addEventListener('click',async()=>{try{await navigator.clipboard.writeText($('output').value);status('Access code copied.');}catch{$('output').focus();$('output').select();status('Press and hold the selected code, then choose Copy.');}});
$('share').addEventListener('click',async()=>{const code=$('output').value;if(!code)return;if(!navigator.share){$('copy').click();return;}try{await navigator.share({title:'DTCE Tool Kit access',text:code});}catch(error){if(error.name!=='AbortError')status('Use Copy code to send the access code.',true);}});
for(const event of ['pointerdown','keydown'])document.addEventListener(event,touch,{passive:true});
document.addEventListener('visibilitychange',()=>{if(document.hidden){lock();status('Locked while the app is in the background.');}});
setInterval(()=>{if(signingKey&&Date.now()>=deadline){lock();status('Locked after inactivity.');}},1000);
if('serviceWorker' in navigator && globalThis.isSecureContext)navigator.serviceWorker.register('./sw.js').catch(()=>{});
