const studio={clip:0,n:0,prev:'',paused:false,slow:false,auto:true,part:0,drag:null,
  free:null,history:[],wanted:0,running:null};
function stopStudio(){studio.drag=null;setOverlay(studio.prev);render()}
function startStudio(){
 if(overlay==='studio')return stopStudio();
 studio.prev=overlay==='locker'?(Locker.previous()==='studio'?studio.prev:Locker.previous()):overlay==='book'?returnOverlay:overlay;
 setOverlay('studio');studioControls();refreshStudio()
}
function studioControls(){
 [...$('clips').children].forEach((b,i)=>pressed(b,i===studio.clip));
 pressed($('slow'),studio.slow);print('slow',studio.slow?'¼ 倍速':'慢放');
 pressed($('hold'),studio.paused);print('hold',studio.paused?'播放':'暂停');
 print('exitStudio',mode==='ready'?'进入农场　→':'返回战场　→');
 print('pause',studio.paused?'▶':'Ⅱ');
 print('status',studio.clip===4?'WASD 移动　·　按住鼠标或方向键瞄准　·　Q 回身　·　R 反向跑　·　空格暂停':
   '点选片段可循环　·　WASD 移动　·　按住鼠标瞄准　·　Q 回身　·　空格暂停　·　暂停后 ← → 逐帧')
}
function currentDrill(){
 return studio.clip===4?studio.free:Drill.tape(studio.clip)[studio.n]
}
function refreshStudio(){
 const ctx=$('labView').getContext('2d'),k=studio.clip;
 ctx.setTransform(1.5,0,0,1.5,0,0);
 Track.set(ctx);Track.view(currentDrill(),k,studio.n,studio.paused,studio.slow,k===4?-1:studio.n/(Drill.dur[k]-1))
}
function selectDrill(k,repeat=true){
 if(k===4){goFree();return}
 studio.clip=k;studio.n=0;studio.part=0;studio.auto=!repeat;studio.drag=null;
 studio.paused=false;studio.history=[];controls();studioControls();refreshStudio()
}
function goFree(){
 if(studio.clip!==4){
   const frame=Drill.copy(currentDrill());
   frame.shells=[];frame.dust=[];frame.n=0;
   studio.running=null;studio.wanted=frame.a;
   studio.free=frame;studio.clip=4;studio.history=[];studio.n=0;
   studio.auto=false;studio.part=0
 }
 if(studio.paused)studio.paused=false;
 studioControls()
}
function reverseLab(turn){
 const frame=currentDrill(),m=frame.m??0;
 goFree();
 if(turn){
   studio.wanted=frame.a+PI;
   if(studio.free.m!==null)studio.running=studio.free.m
 }else studio.running=m+PI;
}
function liveTick(){
 const u=studio;
 const x=+!!held.KeyD-+!!held.KeyA,y=+!!held.KeyS-+!!held.KeyW;
 const ax=+!!held.ArrowRight-+!!held.ArrowLeft,ay=+!!held.ArrowDown-+!!held.ArrowUp;
 if(x||y)u.running=null;
 if(ax||ay)u.wanted=atan2(ay,ax);
 const m=(x||y)?atan2(y,x):u.running;
 if(u.history.length>=360)u.history.shift();u.history.push(Drill.copy(u.free));
 Drill.advance(u.free,m,u.wanted,++u.n)
}
function deskFrame(dt){
 const st=studio;if(st.paused)return;
 st.part+=dt*60*(st.slow?.25:1);
 let dirty=false;
 while(st.part>=1){
   st.part--;dirty=true;
   if(st.clip===4)liveTick();
   else if(++st.n>=Drill.dur[st.clip]){
     st.n=0;if(st.auto){st.clip=(st.clip+1)%4;studioControls()}
   }
   if(st.clip!==3&&currentDrill().s.shot===0)beep(195,.065,.038,'triangle',42)
 }
 if(dirty)refreshStudio()
}
function holdStudio(){studio.paused=!studio.paused;studio.part=0;studioControls();refreshStudio()}
function stepStudio(dir=1){
 const st=studio;st.paused=true;st.part=0;
 if(st.clip===4){
  if(dir>0)liveTick();
  else if(st.history.length){st.free=st.history.pop();st.n=st.free.n;st.running=st.free.m;st.wanted=st.free.a}
 }else st.n=(st.n+dir+Drill.dur[st.clip])%Drill.dur[st.clip];
 studioControls();refreshStudio()
}
function labInput(e,begin){
 const canvas=$('labView'),r=canvas.getBoundingClientRect(),x=(e.clientX-r.left)*1280/r.width,y=(e.clientY-r.top)*720/r.height;
 let s=studio,k=s.clip,d=s.drag;
 if(begin){
   if(x<0||x>1280||y<0)return;
   canvas.setPointerCapture(e.pointerId);
   if(y>=610&&k<4)d='time';
   else if(k===3){
      if(y>554)return;
      const id=[5,6,7,0,4,3,2,1][Math.floor(x/321)+4*Math.floor(y/278)];
      goFree();s.running=0;s.wanted=id*Drill.A;return
   }else if(x>853&&y>=519&&y<578)return reverseLab(x>=1065);
   else if(x>853&&y>305&&y<=519)d=x>=1065?'target':'walk';
   else if(x<842&&y<610)d='aim';
   else if(x>852&&y<270)d='small';
   else return;
   s.drag=d
 }
 if(!d)return;
 if(d==='time'){
   s.n=round(clamp((x-23)/1234,0,1)*(Drill.dur[k]-1));
   s.paused=true;s.part=0;studioControls();refreshStudio();return
 }
 const old=currentDrill();
 if(k!==4||s.paused){goFree();if(d!=='walk')s.running=old.m}
 if(d==='walk'||d==='target'){
   const dx=x-(d==='walk'?959:1172),dy=y-428;
   let angle=Drill.A*round(atan2(dy,dx)/Drill.A);
   if(d==='walk')s.running=hypot(dx,dy)<19?null:angle;
   else if(hypot(dx,dy)>=18)s.wanted=angle
 }else{
   let dx=x-(d==='small'?1066:421),dy=y-(d==='small'?136:307.93);
   if(hypot(dx,dy)>8)s.wanted=atan2(dy,dx)
 }
}
$('labView').onpointerdown=e=>{if(e.button===0)labInput(e,true)};
$('labView').onpointermove=e=>{if(studio.drag)labInput(e,false)};
$('labView').onpointerup=$('labView').onlostpointercapture=$('labView').onpointercancel=()=>studio.drag=null;
$('action').onclick=startStudio;$('exitStudio').onclick=()=>{if(mode==='ready')newScene('mission');else if(['lost','won'].includes(studio.prev))stopStudio();else setOverlay('')};
$('hold').onclick=holdStudio;$('next').onclick=()=>stepStudio(1);$('prev').onclick=()=>stepStudio(-1);
$('slow').onclick=()=>{studio.slow=!studio.slow;studioControls();refreshStudio()};
[...$('clips').children].forEach((b,i)=>b.onclick=()=>selectDrill(i));
