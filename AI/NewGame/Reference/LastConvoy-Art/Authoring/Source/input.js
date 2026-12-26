let returnOverlay='',last=0,acc=0;
function compare(){
 if(overlay)return;
 camera.legacy=!camera.legacy;sync();render()
}
function still(){
 if(overlay||camera.past)return;
 controls();camera.frozen=!camera.frozen;sync();render()
}
function closeBook(){setOverlay(returnOverlay)}
function openBook(i){
 if(overlay==='book'&&i===page)return closeBook();
 if(overlay!=='book')returnOverlay=overlay==='studio'?studio.prev:overlay;
 camera.past=false;showBook(i);setOverlay('book')
}
$('index').onclick=()=>openBook(0);$('gear').onclick=()=>openBook(1);
$('closeBook').onclick=closeBook;
$('compare').onclick=compare;
$('still').onclick=still;
$('start').onclick=()=>newScene('mission');
$('load').onclick=()=>{if(mode==='lab'){releaseLens();setOverlay('')}else newScene('lab')};
$('mission').onclick=()=>{
 if(mode==='mission'&&!['won','lost'].includes(overlay==='locker'?Locker.previous():overlay==='book'?returnOverlay:overlay==='studio'?studio.prev:overlay)){releaseLens();setOverlay('')}
 else newScene('ready')
};
$('pause').onclick=()=>overlay==='show'?BatShow.toggle():overlay==='locker'?Locker.toggle():overlay==='studio'?holdStudio():toggle();$('replay').onclick=()=>overlay==='pause'?toggle():newScene('mission');
$('reset').onclick=()=>newScene(mode==='ready'?'mission':mode);
$('reload').onclick=()=>{if(!camera.past&&!camera.frozen)reload()};
$('dash').onclick=()=>{if(!camera.past&&!camera.frozen)evade()};
for(let e of document.querySelectorAll('#lab button'))e.onclick=()=>{nLab=+e.textContent;newScene('lab')};
function pos(e){
 let r=screen2.getBoundingClientRect();return {x:(e.clientX-r.left)*camera.w/r.width,y:(e.clientY-r.top)*camera.h/r.height}
}
screen2.onpointerdown=e=>{
 if(e.button!==0||overlay||camera.frozen||camera.past)return;
 if(mode==='ready')newScene('mission');
 screen2.setPointerCapture(e.pointerId);
 if(e.pointerType==='touch'||e.pointerType==='pen'){
   joystick=pos(e);touch={dx:0,dy:0};return
 }
 pointer={...pos(e),down:true};if(batOn())h.queued=t+.32
};
screen2.onpointermove=e=>{
 let p=pos(e);
 if(joystick){touch={dx:(p.x-joystick.x)/26,dy:(p.y-joystick.y)/26};return}
 Object.assign(pointer,p)
};
screen2.onpointerup=screen2.onlostpointercapture=screen2.onpointercancel=()=>{pointer.down=false;joystick=touch=null};
window.addEventListener('keydown',e=>{
 if(e.ctrlKey||e.altKey||e.metaKey)return;
 const key=e.code;
 if(['Space','ArrowDown','ArrowLeft','ArrowRight','ArrowUp','Enter','KeyR','Escape'].includes(key))e.preventDefault();
 if(e.repeat)return;
 if(key==='KeyC'){Locker.open();return}
 if(overlay==='show'){
    if(key==='Space')BatShow.toggle();
    if(key==='ArrowLeft'||key==='ArrowRight')BatShow.step(key==='ArrowLeft'?-1:1);
    if(key==='Enter')BatShow.play();
    if(key==='Escape')setOverlay('');
    return
 }
 if(!overlay||overlay==='studio' ||overlay==='locker'){
   if(/^Digit[1-4]$/.test(key)){Locker.apply(Kit.preset(+key.slice(-1)-1));return}
   if(key==='Digit6'){Locker.choose(5,5);return}
   if(key==='Digit5'){Locker.choose(5,4);return}
   if(key==='KeyE'){Locker.choose(5,(Kit.selection[5]+1)%Kit.guns.length);return}
 }
 if(overlay==='locker'){
   if(key==='Escape'||key==='Enter')Locker.out();
   if(key==='Space')Locker.toggle();
   if(key==='ArrowLeft'||key==='ArrowRight')Locker.step(key==='ArrowLeft'?-1:1);
   return
 }
 if(overlay==='studio'){
   if(key==='Escape'||key==='Enter')stopStudio();
   else if(key==='Space')holdStudio();
   else if(studio.paused&&key==='ArrowRight')stepStudio(1);
   else if(studio.paused&&key==='ArrowLeft')stepStudio(-1);
   else if(key==='KeyQ')reverseLab(true);
   else if(key==='KeyR')reverseLab(false);
   else if(/^(Key[WASD]|Arrow)/.test(key)){goFree();held[key]=true}
   return
 }
 if(key==='KeyV')return compare();
 if(camera.past){if(key==='Escape')compare();return}
 if(key==='KeyF')return still();
 if(overlay==='book'){if(key==='Escape'||key==='Enter')closeBook();return}
 if(camera.frozen){if(key==='Escape'||key==='Space')still();return}
 if(key==='Escape'||key==='KeyP')return toggle();
 if(key==='Enter'){
   if(overlay)return $('replay').click();
   if(mode==='ready')return newScene('mission')
 }
 if(overlay)return;
 if(mode==='ready'&&['KeyW','KeyA','KeyS','KeyD','Space','ArrowDown','ArrowLeft','ArrowRight','ArrowUp'].includes(key))newScene('mission');
 held[key]=true;if(key==='Space')evade();if(key==='KeyR')reload()
});
window.addEventListener('keyup',e=>held[e.code]=false);
window.addEventListener('blur',()=>{controls();studio.drag=null;if(!camera.past&&!camera.frozen&&mode!=='ready'&&!overlay)setOverlay('pause')});
function loop(now){
 let dt=clamp((now-last)/1000,0,.088);last=now;
 if(overlay==='show')BatShow.tick(dt);
 else if(overlay==='locker')Locker.tick(dt);
 else if(overlay==='studio')deskFrame(dt);
 else if(overlay||camera.frozen||camera.past)acc=0;
 else{
   acc+=dt;while(acc>=1/60&&!overlay){tick(1/60);acc-=1/60}
   render();hud()
 }
 requestAnimationFrame(loop)
}
Promise.all([...document.images].map(img=>img.decode())).then(()=>{
 Courier.loadParts($('parts'),/*PART_DATA*/);initAtlas();Locker.init();newScene('ready');render();
 if(location.hash==='#range')startStudio();else if(location.hash==='#locker')Locker.open();else if(location.hash!=='#farm')BatShow.open();document.documentElement.dataset.ready='true';requestAnimationFrame(loop)
}).catch(err=>{console.error(err);$('notice').hidden=false;print('notice','素材加载失败，请重新打开文件')});
