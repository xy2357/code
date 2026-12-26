let mode='ready',overlay='',t=0,serial=0,seed=1217,frame=0,nLab=150,h,kills,foes,fx,items,task,boss,spawnCd,noticeEnd=0,storm=0,flash=0,ammoEls=[];
let held={},pointer={x:0,y:0,down:false},touch=null,joystick=null,manual=false,move=[0,0];
function rng(){seed=(Math.imul(seed,1664525)+1013904223)>>>0;return seed/4294967296}
const rand=(a,b)=>a+rng()*(b-a),clamp=(v,a,b)=>max(a,min(b,v)),sd=(a,b)=>(a.x-b.x)**2+(a.y-b.y)**2;
function print(id,s){let el=$(id);s=String(s);if(s!==el.textContent)el.textContent=s}
function pressed(btn,y){btn.setAttribute('aria-pressed',String(!!y))}
function notice(txt,time=1.7){noticeEnd=t+time;print('notice',txt)}
let audio,sound=false;
function beep(freq,len=.07,vol=.03,shape='sine',end=freq){
 if(!sound||!audio)return;
 let at=audio.currentTime,n=audio.createOscillator(),a=audio.createGain();n.type=shape;n.frequency.value=freq;n.frequency.exponentialRampToValueAtTime(end,at+len);a.gain.value=vol;a.gain.exponentialRampToValueAtTime(.0001,at+len);
 n.connect(a);a.connect(audio.destination);n.start();n.stop(at+len)
}
$('sound').onclick=()=>{
 try{audio=audio||new AudioContext();audio.resume();sound=!sound;pressed($('sound'),sound);$('sound').title=sound?'关闭声音':'开启声音';
 $('speaker').setAttribute('d',sound?'M17 9q3 3 0 6m2-10q7 7 0 14':'m17 9 6 6m-6 0 6-6');beep(500,.16,.04,'sine',740)}catch{print('sound','—')}
};
for(let i=0;i<16;i++){let j=document.createElement('i');$('mag').append(j);ammoEls.push(j)}
function controls(){held={};pointer.down=false;touch=joystick=null;manual=false;move=[0,0]}
const camera={past:false,frozen:false,legacy:false,w:W,h:H,x:0,y:0};
const truck={x:134,y:369},rendezvous={x:221,y:418};
function releaseLens(){camera.past=camera.frozen=false}
function groundLimit(o,isFoe=false){
 const edge=isFoe?0:6;
 o.x=clamp(o.x,33+edge,1244-edge);
 let low=185+max(0,175-o.x)*.53+max(0,o.x-1010)*.47;
 if(isFoe&&o.x>552&&o.x<680)low=172;
 const high=664-max(0,200-o.x)*.63-max(0,o.x-1035)*.51;
 o.y=clamp(o.y,low+edge,high-edge);
 // The rotated rectangle footprint is approximated by an ellipse along the truck's axis.
 let dx=o.x-truck.x,dy=o.y-truck.y,u=(dx*.74+dy*.673)/80,v=(-dx*.673+dy*.74)/47;
 let L=hypot(u,v);
 if(L<1){
    if(L<.001){u=1;L=1}
    u=u/L*80;v=v/L*47;o.x=truck.x+.74*u-.673*v;o.y=truck.y+.673*u+.74*v
 }
}
function actor(kind,x,y,skin,level=1){
 let b=kind===3,runner=kind===2,hp=b?805:runner?39:32;
 return {x,y,id:serial++,kind,skin:skin??(rng()*4|0),hp,full:hp,phase:rand(0,8),a:PI,dir:PI,act:0,pace:rand(.87,1.15),r:b?18:runner?10:8,scale:b?1.37:runner?1.06:rand(.96,1.1),off:rand(0,tau),cool:rand(.45,1.58),timer:0,hit:0,stun:0,state:'move',wind:0,slide:0,vx:0,vy:0,level}
}
function spawn(kind=0,lab=false){
 let x,y,a=rng();
 if(lab){
  do{x=rand(79,1205);y=rand(190,660)}while((x-h.x)**2+(y-h.y)**2<6000||x<213&&y<450)
 }else if(a<.42){x=rand(566,615);y=166}
 else if(a<.66){x=rand(1214,1240);y=rand(332,469)}
 else if(a<.91){x=rand(522,750);y=668}
 else{x=45;y=rand(318,465)}
 if(!lab&&sd(h,{x,y})<9800){x=h.x<615?1198:90;y=495}
 if(!kind)kind=rng()<(lab?.112:.19)?2:1;
 let z=actor(kind,x,y);groundLimit(z,true);z.a=atan2(h.y-y,h.x-x);
 foes.push(z);return z
}
const batOn=()=>!camera.legacy&&Kit.selection[5]===5;
const batLabel=()=>h.swing?h.swing.k:t<h.comboUntil?h.combo||0:0;
function cancelSwing(){
 h.swing=null;h.runner.strike=null;h.freezeM=0;h.combo=0;h.comboUntil=0;h.queued=0
}
function strikeTest(x,y,a,k){
 const m=Melee.spec[k],d=hypot(x,y);
 return d<=m.range&&(d<.001||x*cos(a)+y*sin(a)>=d*cos(m.half*PI/180)-.000001)
}
function bash(swing){
 const {k,a}=swing,m=Melee.spec[k],hits=[];
 for(let z of foes){
   if(z.hp<=0)continue;
   let x=z.x-h.x,y=z.y-h.y;
   if(strikeTest(x,y,a,k))hits.push(z)
 }
 if(!hits.length){swing.miss=true;return}
 h.freezeM=m.freeze;
 // A brief guard rewards a clean contact in a crowd. Whiffs have no protection.
 h.inv=max(h.inv,k===2?.25:.14);Melee.cue(k,'hit');
 for(const z of hits){
   const x=z.x-h.x,y=z.y-h.y,dir=atan2(y,x),dx=cos(dir),dy=sin(dir);
   const e=atan2(y+sin(a)*22,x+cos(a)*22),big=z.kind===3;
   tag(z,m.power,cos(e),sin(e),k===2?'home':false);
   if(!big&&z.hp>0){
     z.state='rest';z.timer=.26;z.vx=dx*m.knock*9;z.vy=dy*m.knock*9;z.cool=max(.31,z.cool)
   }
   emit('batHit',z.x-dx*5,z.y-(big?27:14),{k,a:dir,life:.36})
 }
 if(k===2&&hits.length>1)emit('count',h.x+cos(a)*44,h.y+sin(a)*44,{life:.72,n:hits.length});
 if(h.chain){
   let visited=hits.slice(),src=hits[0];
   for(let j=0;j<3;j++){
     const z=nearest(src,visited,94);if(!z)break;
     const a=atan2(z.y-src.y,z.x-src.x);
     emit('arc',z.x,z.y,{pts:path(src.x,src.y-14,z.x,z.y-14),life:.15});
     visited.push(z);tag(z,18,cos(a),sin(a));src=z
   }
 }
}
function swingTick(){
 if(h.dash>0){cancelSwing();return}
 if(h.swing){
   let m=Melee.spec[h.swing.k];
   if(++h.swing.n>=m.length-(h.swing.miss?m.freeze:0)){
     h.combo=(h.swing.k+1)%3;h.comboUntil=t+.70;
     h.runner.strike=h.swing=null
   }
 }
 const target=nearest(h);
 manual=pointer.down||h.queued>t;
 if(!h.swing){
   if(manual)h.a=atan2(pointer.y-h.y,pointer.x-h.x);
   else if(target)h.a=atan2(target.y-h.y,target.x-h.x);
   const k=batLabel(),m=Melee.spec[k];
   if(h.heat<=0&&(manual||(target&&sd(h,target)<=(m.range+3)**2))&&abs(Courier.delta(h.runner.a,h.a))<.35){
     h.queued=0;h.swing={a:h.a,k,n:0};h.runner.strike=h.swing
   }
 }
 const q=h.swing;if(!q)return;
 const m=Melee.spec[q.k];h.a=q.a;
 if(q.n===m.hit-6)Melee.cue(q.k,'whoosh');
 if(q.n>=m.hit-4&&q.n<m.hit){
   const free=target?max(0,Math.sqrt(sd(target,h))-30):m.step;
   const size=min(free,[.13,.24,.38,.25][q.n-m.hit+4]*m.step);
   h.x+=cos(q.a)*size;h.y+=sin(q.a)*size;limit(h)
 }
}
const launcherOn=()=>!camera.legacy&&Kit.selection[5]===4;
const rounds=()=>launcherOn()?6:16;
const reloadTime=()=>launcherOn()?1.45:.92;
const blastRadius=79;
function switchMag(){
 if(!h)return;
 if(h.batting!==batOn()){
   cancelSwing();h.batting=batOn();h.reload=0;h.runner.reload=0;h.runner.shot=5;h.heat=.09
 }
 if(h.heavy===launcherOn())return;
 h.reserve[+h.heavy]=h.ammo;h.heavy=launcherOn();h.ammo=h.reserve[+h.heavy];h.reload=0;
 h.heat=max(.13,h.heat);h.runner.reload=0;h.runner.shot=5;
}
function newScene(v){
 releaseLens();controls();mode=v;overlay='';t=0;frame=0;serial=0;seed=232;task=0;kills=0;boss=null;fx=[];items=[];foes=[];spawnCd=.25;flash=storm=noticeEnd=0;
 h={x:v==='ready'?534:551,y:v==='ready'?413:421,a:-.68,hp:100,r:9,step:0,heat:0,reload:0,ammo:rounds(),heavy:launcherOn(),batting:batOn(),combo:0,comboUntil:0,freezeM:0,queued:0,reserve:[16,6],chain:v!=='mission',cd:0,inv:0,dash:0,vx:0,vy:0,hit:0,last:0};
 if(v==='ready'){
  [[288,257],[392,309],[489,222],[570,272],[600,202],[661,232],[720,323],[805,278],[912,242],[997,245],[1058,325],[1141,365],[1043,429],[952,514],[816,543],[1047,568],[188,562],[349,541],[440,605],[733,597]].forEach(([x,y],i)=>foes.push(actor(i===9||i===14||i===16?2:1,x,y,i%4)));
  boss=actor(3,888,423);foes.push(boss);for(let f of foes)f.a=atan2(h.y-f.y,h.x-f.x);
  items=[{x:388,y:429,type:1},{x:428,y:444,type:2}];
 }else if(v==='lab'){
   h.x=638;h.y=411;for(let i=0;i<nLab;i++)spawn(i%73===0?3:0,true);
 }else{
  [[346,251],[576,193],[709,245],[806,329],[961,370],[901,542],[1156,485],[1063,245],[335,548],[610,601],[724,525],[789,631]].forEach(([x,y],i)=>foes.push(actor(i===4?2:1,x,y,i%4)));
 }
 h.runner=Courier.spawn(h.a,0);
 h.glove=v==='lab';sync();hud()
}
function sync(){
 document.querySelector('main').classList.toggle('batting',batOn());
 $('cannon').hidden=overlay!=='show';
 switchMag();
 $('locker').hidden=overlay!=='locker';
 const catalog=overlay==='book'||overlay==='studio',paused=['pause','won','lost'].includes(overlay),active=!camera.past&&!camera.frozen;
 $('book').hidden=!catalog;$('veil').hidden=!paused;$('studio').hidden=overlay!=='studio';
 $('start').hidden=mode!=='ready'||!!overlay||!active;
 $('lab').hidden=mode!=='lab'||!!overlay||camera.past;
 $('hud').hidden=!!overlay||!active;
 $('compare').disabled=!!overlay;$('still').disabled=!!overlay||camera.past;
 $('pause').disabled=camera.past||camera.frozen||overlay==='won'||overlay==='lost';
 pressed($('compare'),camera.legacy);print('compare',camera.legacy?'返回搭配':'原装对照');
 pressed($('still'),camera.frozen);print('still',camera.frozen?'继续':'定格');
 for(let id of ['show','mission','load','action','index','gear','closet'])pressed($(id),id===(overlay==='show'?'show':overlay==='locker'?'closet':overlay==='studio'?'action':catalog?(page?'gear':'index'):(mode==='lab'?'load':'mission')));
 for(let b of document.querySelectorAll('#lab button'))pressed(b,+b.textContent===nLab);
 print('status',overlay==='show'?'空格 暂停　·　← → 逐帧　·　回车 进入农场实战　·　C 分层换装':overlay==='locker'?'1–4 换套装　·　5 清道夫　·　6 球棒　·　E 换武器　·　空格暂停　·　← → 逐帧　·　C 返回':overlay==='studio'?'WASD 移动　·　按住鼠标或方向键瞄准　·　Q 回身　·　空格暂停　·　暂停后 ← → 逐帧':camera.legacy?'黄线信使原装　/　V 返回搭配':camera.frozen?'已定格　/　F 继续':batOn()?'六号武器　/　三段连击':'全景 1280 × 720　/　八向跑射');
 print('pause',overlay==='pause'||overlay==='show'&&BatShow.paused()?'▶':'Ⅱ');
 if(overlay==='pause'){print('title','已暂停');print('detail',mode==='lab'?'同屏测试 · 任务进度独立':'农场围猎 · 本局进度已保留');print('replay','继续');$('reset').hidden=false}
 if(overlay==='won'||overlay==='lost'){
  print('title',overlay==='won'?'信号恢复，撤离成功':'救援中断');print('detail','击杀 '+kills+'　·　用时 '+t.toFixed(1)+' 秒　·　'+(overlay==='won'?'中继芯片已装车':'本次任务可重试'));print('replay','再来一次');$('reset').hidden=true
 }
}
function setOverlay(o){controls();overlay=o;sync()}
function toggle(){if(overlay==='studio')return stopStudio();if(overlay==='book')return closeBook();if(['won','lost'].includes(overlay))return;setOverlay(overlay==='pause'?'':'pause')}
function hud(){
 const eq=$('equip');
 const current=batOn()?6:launcherOn()?5:h.glove?4:h.chain?1:3;
 if(eq.current!==current){let p=eq.getContext('2d');p.clearRect(0,0,72,72);if(current===6){p.save();p.translate(36,36);p.rotate(-.67);Courier.icon(p,'gun_5_0',0,0,84,50);p.restore()}else if(current===5){
   p.save();p.translate(36,36);p.rotate(-.43);Courier.icon(p,'gun_4_0',0,0,70,63);p.restore()
 }else drawTile(p,1,current,0,0,72,72);eq.current=current}
 print('hp',mode==='lab'?'无敌':max(0,h.hp)+' / 100');
 $('hpbar').firstElementChild.style.width=max(0,h.hp)+'%';
 print('ammo',batOn()?(h.swing?Melee.names[h.swing.k]:'就绪'):h.reload>0?'换弹':h.ammo+' / '+rounds());
 for(let i=0;i<16;i++){
   ammoEls[i].hidden=i>=(batOn()?3:rounds());
   ammoEls[i].classList.toggle('on',batOn()?i<=batLabel():i<(h.reload>0?rounds()*(1-h.reload/reloadTime()):h.ammo))
 }
 print('chip',batOn()?'九局下半　·　'+(h.chain?'连锁放电':'三段连击'):launcherOn()?'清道夫　·　'+(h.chain?'连锁放电':'高爆榴弹'):h.glove?'截停拳套　·　闪避触发':h.chain?'连锁放电　·　跃迁 3 次':Kit.names[5][camera.legacy?0:Kit.selection[5]]+'　·　待插入模块');
 $('notice').hidden=noticeEnd<t||!noticeEnd||!!overlay;
 if(mode==='lab'){
  print('taskHead','无限补充　/　击杀 '+kills);print('goal','同屏感染者');print('count',foes.length);
 }else{
  print('taskHead',mode==='ready'?'密苏里州　/　07 号公路':'农场围猎　/　击杀 '+kills);
  print('goal',['消灭感染者','击败封路工头','拾取中继芯片','返回左侧皮卡'][task]);
  print('count',task===0?kills+' / 40':task===1?Math.ceil(100*boss.hp/boss.full)+'%':task===2?'0 / 1':'撤离')
 }
}
function emit(type,x,y,v={}){
 let life=v.life||.22;fx.push({type,x,y,time:life,life,...v})
}
function sparks(x,y,col,num=5){
 for(let i=0;i<num;i++)emit('spark',x,y,{vx:rand(-65,65),vy:rand(-108,12),life:rand(.1,.36),col});
}
function reload(){
 if(batOn())return;
 if(mode==='ready'||overlay||h.reload>0||h.ammo===rounds())return;
 h.reload=reloadTime();beep(170,.074,.036,'square',70)
}
function hurt(n){
 if(h.inv>0||h.dash>0||mode==='lab')return;
 h.hp=max(0,h.hp-n);h.inv=.66;h.hit=.22;flash=.23;
 beep(130,.18,.06,'triangle',38);
 if(!h.hp)setOverlay('lost')
}
function tag(z,damage,dx,dy,blast=false){
 if(z.hp<=0)return;
 z.hp-=damage;z.hit=.087;z.vx+=dx*(z.kind===3?7:45);z.vy+=dy*(z.kind===3?7:45);
 if(z.hp>0)return;
 kills++;
 emit('death',z.x,z.y,{life:blast?.59:z.kind===3?.55:.37,blast,kind:z.kind,who:Motion.idOf(z),dx,dy,flip:cos(z.a)<0});sparks(z.x,z.y-14,'#ea8c46',5);
 if(mode==='mission'){
  if(z===boss){task=2;items.push({x:z.x,y:z.y,type:2,available:t+.65});notice('工头掉落中继芯片和截停拳套');beep(460,.35,.05,'sine',885)}
  if(kills===4)items.push({x:z.x,y:z.y,type:1});
  if(kills%18===0&&task!==2)items.push({x:z.x,y:z.y,type:0});
  if(kills===40&&!boss){
   boss=actor(3,592,177);boss.cool=1.4;foes.push(boss);task=1;
   notice('工头封路　·　躲开红色警戒圈',2.1);beep(150,.65,.075,'sawtooth',53)
  }
 }
}
function nearest(src,except,r=2000){
 let best=r*r,res=null;
 for(let z of foes){
   if(z.hp<=0||z===src||(except&&except.includes(z)))continue;
   let q=sd(src,z);if(q<best){best=q;res=z}
 }
 return res
}
function path(x,y,u,v){
 const pts=[[x,y]],r=hypot(u-x,v-y)||1,dx=(v-y)/r,dy=(x-u)/r;
 for(let [k,n] of [[.29,2],[.38,-5],[.44,5],[.7,-2],[.78,2]])pts.push([x+(u-x)*k+dx*n,y+(v-y)*k+dy*n]);
 pts.push([u,v]);return pts
}
function muzzle(){
 return Courier.muzzle(Courier.layout(h.runner,camera.legacy?Kit.preset(0):Kit.selection),h.x,h.y)
}
function launch(target){
 if(!manual&&!target)return;
 Courier.fire(h.runner);
 const [x,y]=muzzle(),u=clamp(manual?pointer.x+camera.x:target.x,1,W-1),
   v=clamp(manual?pointer.y+camera.y:target.y,1,H-1);
 const d=hypot(u-x,v-y),life=clamp(.24+d*.00085,.27,.69);
 emit('grenade',x,y,{u,v,life,foot:h.y-y,angle:h.a,charge:h.chain,seed:frame});
 h.heat=.68;h.ammo--;Volley.report();
 if(!h.ammo)reload()
}
function detonate(e){
 const x=e.u,y=e.v;
 emit('blast',x,y,{life:1.8,seed:e.seed});
 Volley.report(true);
 let hits=0,visited=[];
 for(const z of [...foes]){
   if(z.hp<=0)continue;
   let dx=z.x-x,dy=z.y-y,d=hypot(dx,dy);
   if(d>blastRadius)continue;
   if(d<.5){dx=cos(e.angle);dy=sin(e.angle);d=1}
   hits++;visited.push(z);
   tag(z,Math.round(132-76*d/blastRadius),dx/d,dy/d,true);
   if(z.hp>0){const power=z.kind===3?24:185;z.vx+=dx/d*power;z.vy+=dy/d*power}
 }
 if(hits>1)emit('count',x,y,{n:hits,life:.72});
 if(e.charge&&hits){
   let o={x,y},u=x,v=y-12;
   for(let i=0;i<3;i++){
     const z=nearest(o,visited,122);if(!z)break;
     const ey=z.y-(z.kind===3?30:14),a=atan2(z.y-o.y,z.x-o.x);
     emit('arc',u,v,{pts:path(u,v,z.x,ey),life:.2});
     tag(z,20,cos(a),sin(a));visited.push(z);o=z;u=z.x;v=ey
   }
 }
}
function shoot(target){
 if(!h.ammo)return reload();
 if(launcherOn())return launch(target);
 let mx=cos(h.a),my=sin(h.a),len=1580;
 if(manual){
  target=null;
  for(let z of foes){
    if(z.hp<=0)continue;
    let dx=z.x-h.x,dy=z.y-(z.kind===3?30:14)-h.y+17,proj=dx*mx+dy*my;
    if(proj>0&&proj<len&&abs(dx*my-dy*mx)<z.r+6){target=z;len=proj}
  }
 }
 if(!manual&&!target)return;
 Courier.fire(h.runner);
 let [x,y]=muzzle(),u=target?target.x:h.x+mx*len,v=target?target.y-(target.kind===3?30:14):h.y-17+my*len;
 emit('shot',x,y,{u,v,life:.094});h.heat=.14;h.ammo--;beep(150,.085,.038,'triangle',37);
 if(target){
  let hit=[target];tag(target,23,mx,my);sparks(u,v,'#ffdb6d',4);
  if(h.chain)for(let j=0;j<3;j++){
   let q=nearest(target,hit,103);if(!q)break;
   hit.push(q);let ey=q.y-(q.kind===3?30:14);
   emit('arc',u,v,{pts:path(u,v,q.x,ey),life:.17});sparks(q.x,ey,'#98faff',2);
   tag(q,18,mx,my);u=q.x;v=ey;target=q
  }
 }
 if(!h.ammo)reload()
}
function direction(){
 let x=(+!!(held.KeyD||held.ArrowRight))-(+!!(held.KeyA||held.ArrowLeft)),y=(+!!(held.KeyS||held.ArrowDown))-(+!!(held.KeyW||held.ArrowUp));
 if(touch){x=touch.dx;y=touch.dy}
 let L=hypot(x,y);return L>.14?[x/L,y/L]:[0,0]
}
function evade(){
 if(mode==='ready'||overlay||h.cd>0)return;
 if(batOn())cancelSwing();
 let [x,y]=direction();if(!x&&!y){x=cos(h.a);y=sin(h.a)}
 h.dash=.15;h.inv=.3;h.cd=1.4;h.vx=x;h.vy=y;beep(480,.12,.025,'triangle',90)
}
function limit(o){groundLimit(o)}
// The player inherits the foreman's road sign. Both telegraphs match their hit areas.
function inOctagon(x,y,r){return max(abs(x),abs(y))<=r&&abs(x)+abs(y)<=r*Math.SQRT2}
function stopPunch(){
 emit('stop',h.x,h.y,{life:.48});
 beep(105,.17,.055,'triangle',31);
 for(const z of foes){
   const x=z.x-h.x,y=z.y-h.y,d=hypot(x,y)||1;
   if(inOctagon(x,y,82))tag(z,52,x/d,y/d)
 }
}
function pilot(dt){
 const landed=h.dash>0&&h.dash<=dt;
 h.cd-=dt;h.inv-=dt;h.heat-=dt;h.hit-=dt;h.dash-=dt;
 if(h.reload>0){h.reload-=dt;if(h.reload<=0){h.ammo=rounds();beep(810,.085,.026,'square',430)}}
 let [x,y]=direction();move=[x,y];
 if(batOn())swingTick();
 let speed=batOn()&&h.swing?(h.swing.n<=Melee.spec[h.swing.k].hit+4?49:87):121;
 if(h.dash>0){x=h.vx;y=h.vy;speed=417;if(frame%2===0)emit('dust',h.x,h.y,{life:.3})}
 const px=h.x,py=h.y;h.x+=x*speed*dt;h.y+=y*speed*dt;limit(h);
 if(landed&&h.glove)stopPunch();
 const dist=hypot(h.x-px,h.y-py);
 if(dist>.05&&h.dash<=0){h.ux=(h.x-px)/dist;h.uy=(h.y-py)/dist;h.step+=dist/Motion.stride[0];h.running=min(1,(h.running||0)+dt*16)}
 else h.running=max(0,(h.running||0)-dt*15);
 Motion.advanceHero(h,dt,h.x-px,h.y-py,landed);
 let target=nearest(h);
 if(!batOn()){
 manual=pointer.down;
 if(manual)h.a=atan2(pointer.y+camera.y-h.y+17,pointer.x+camera.x-h.x);
 else if(target&&h.heat<.079)h.a=atan2(target.y-(target.kind===3?30:14)-h.y+17,target.x-h.x);
 }
 const dash=h.dash>0?sin(PI*clamp(1-h.dash/.15,0,1)):0;
 Courier.advance(h.runner,h.x-px,h.y-py,h.a,dt,{
   land:landed,dash,hit:clamp(h.hit/.22,0,1),reload:h.reload>0?clamp(1-h.reload/reloadTime(),0,1):0
 });
 if(batOn()){
   if(h.swing&&h.swing.n===Melee.spec[h.swing.k].hit)bash(h.swing)
 }else if(h.heat<=0&&h.reload<=0&&h.dash<=0&&Courier.settled(h.runner))shoot(target);
 for(let k=items.length-1;k>=0;k--){
  let o=items[k],d=sd(h,o);
  if(o.available>t)continue;
  if(d<(o.type===1?135:65)**2&&d>24**2){let q=dt*210/Math.sqrt(d);o.x+=q*(h.x-o.x);o.y+=q*(h.y-o.y)}
  if(d>25**2)continue;
  if(o.type===0){h.hp=min(100,h.hp+22);notice('恢复 22 点生命',1.15)}
  if(o.type===1){h.chain=true;notice('已插入连锁放电　·　命中后跃迁 3 次',1.95)}
  if(o.type===2){task=3;h.glove=true;notice('拾取芯片和截停拳套　·　闪避触发重击',2.6)}
  beep(630,.21,.036,'sine',1180);items.splice(k,1)
 }
 if(task===3&&sd(h,rendezvous)<45*45){setOverlay('won');beep(450,.62,.043,'triangle',900)}
}
const grid=new Int32Array(48*30),links=new Int32Array(900);
function creatures(dt){
 grid.fill(-1);
 for(let i=0;i<foes.length;i++){
   let z=foes[i];if(z.hp<=0)continue;
   let dx=h.x-z.x,dy=h.y-z.y,d=Math.sqrt(dx*dx+dy*dy)||1;
   let attack=z.kind===2,jumbo=z.kind===3,lab=mode==='lab';
   z.hit-=dt;z.cool-=dt;z.timer-=dt;let ox=z.x,oy=z.y;
   let nx=dx/d,ny=dy/d,vx=0,vy=0;
   if(z.state==='move'){
     z.a=atan2(dy,dx);
     let v=(jumbo?42:attack?61:22.5)*z.pace;
     if(d>z.r+8){
       let side=sin(z.off+t*1.5)*.21;
       vx=(nx-ny*side)*v;vy=(ny+nx*side)*v
     }
     if(z.cool<=0&&d<(jumbo?74:attack?132:23)){
       z.state='prep';z.wind=jumbo?1.02:attack?.63:.34;z.timer=z.wind;
       z.dx=nx;z.dy=ny;
       if(jumbo){z.tx=z.x+nx*27;z.ty=z.y+ny*27;beep(105,.31,.034,'triangle',63)}
     }
   }else if(z.state==='prep'){
     if(z.timer<=0){
       z.cool=jumbo?2.16:attack?2.4:1.15;
       if(attack){z.state='rush';z.timer=.275}
       else{
         z.state='rest';z.timer=jumbo?.68:.24;
         if(jumbo){
           if(inOctagon(h.x-z.tx,h.y-z.ty,65))hurt(27);
           emit('ring',z.tx,z.ty,{life:.33});sparks(z.tx,z.ty,'#ff993f',12);beep(86,.21,.081,'sawtooth',25)
         }else if(d<26)hurt(8)
       }
     }
   }else if(z.state==='rush'){
     vx=z.dx*514;vy=z.dy*514;
     if(d<21)hurt(14);
     if(z.timer<=0){z.state='rest';z.timer=.78}
   }else if(z.timer<=0)z.state='move';
   z.x+=dt*(vx+z.vx);z.y+=dt*(vy+z.vy);z.vx*=.84;z.vy*=.84;
   if(d<z.r+10&&h.dash<=0){z.x-=nx*(z.r+10-d)*.36;z.y-=ny*(z.r+10-d)*.36}
   groundLimit(z,true);
   let travel=hypot(z.x-ox,z.y-oy);
   z.walking=z.state==='move'&&travel>.035;
   Motion.advanceEnemy(z,dt,travel);
   let cell=(z.y/28|0)*48+(z.x/28|0);
   for(let k=cell-48;k<=cell+48;k+=48)for(let q=k-1;q<=k+1;q++){
    let p=grid[q],checks=0;
    while(p>=0&&checks++<7){
     let m=foes[p],a=m.x-z.x,b=m.y-z.y,e=a*a+b*b,r=m.r+z.r+(lab?0:1.6);
     if(e<r*r&&e>.00001){
      let sep=(r/Math.sqrt(e)-1)*.27;
      if(z.state==='move'){z.x-=a*sep;z.y-=b*sep}
      if(m.state==='move'){m.x+=a*sep;m.y+=b*sep}
     }
     p=links[p]
    }
   }
   links[i]=grid[cell];grid[cell]=i
 }
}
function tick(dt){
 if(h.freezeM>0&&h.swing&&batOn()){h.freezeM--;h.swing.n++;return}
 t+=dt;frame++;
 if(mode==='ready'){
    Courier.advance(h.runner,0,0,h.a,dt);if(batOn())h.runner.strike=Melee.at(frame);else if(h.runner.shot>(launcherOn()?1.43:.27))Courier.fire(h.runner);
    return
  }
 flash-=dt;spawnCd-=dt;
 pilot(dt);if(overlay)return;
 creatures(dt);if(overlay)return;

 if(mode==='mission'&&spawnCd<=0&&foes.length<38){
   let group=task===0?3:task===1?2:1;
   spawnCd=task===0?.78:task===1?1.04:1.48;
   for(let i=0;i<group;i++)spawn()
 }
 for(let k=fx.length-1;k>=0;k--){
   let e=fx[k];e.time-=dt;
   if(e.type==='spark'){e.x+=e.vx*dt;e.y+=e.vy*dt;e.vy+=380*dt}
   if(e.time<=0){fx.splice(k,1);if(e.type==='grenade')detonate(e)}
 }
 foes=foes.filter(v=>v.hp>0);
 if(mode==='lab')while(foes.length<nLab)spawn(0,true);
}
function rect(c,x,y,w,h){g.fillStyle=c;g.fillRect(round(x),round(y),round(w),round(h))}
function ellipse(c,x,y,a,b,stroke=0){
 g.beginPath();g.ellipse(x,y,a,b,0,0,tau);
 if(stroke){g.lineWidth=stroke;g.strokeStyle=c;g.stroke()}else{g.fillStyle=c;g.fill()}
}
function line(c,w,x,y,u,v){
 g.strokeStyle=c;g.lineWidth=w;g.beginPath();g.moveTo(x,y);g.lineTo(u,v);g.stroke()
}
function text(msg,x,y,c='#ffedcb',size=10){
 g.fillStyle='#201716';g.textAlign='center';g.font='bold '+size+'px system-ui,"Noto Sans CJK SC",sans-serif';g.lineWidth=2.6;g.strokeStyle='#292022';g.strokeText(msg,round(x),round(y));g.fillStyle=c;g.fillText(msg,round(x),round(y))
}
