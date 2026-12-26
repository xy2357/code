const Locker=(()=>{
 const C=Courier,K=Kit,D=Drill,T=Track,ink='#10182b',paper='#fff2ce',lemon='#ffce16';
 const g=$('hanger').getContext('2d');
 let prev='',clip=0,n=0,carry=0,paused=false,slow=false,style=0,ready=false;
 const durations=[432,360,360,122,240];
 const buttons=[...$('takes').children],options=[],labels=[],suits=[];
 const title=look=>look.every(x=>x===look[0])?K.titles[look[0]]:'自由混搭';
 const active=[0,1,2,3,4,5],slotNames=K.slots;
 function getFrame(k,t){
   if(k<3)return D.tape(k)[t%D.dur[k]];
   const a=k===3?.10:Math.floor(t/60)*PI*.5,s=C.spawn(a,0,0);
   s.clock=t/60;if(K.selection[5]===5&&k===3)s.strike=Melee.at(t);s.reload=k===3?clamp((t-16)/63,0,1):0;
   return {s,m:null,n:t,x:0,y:0,a}
 }
 function nameTag(c,text,x,y,w,h,size,fill=ink,fg=paper){
   T.set(c);T.tag(text,x,y,w,h,fill,fg,size)
 }
 let paperTile=null;
 function stage(c){
   if(!paperTile){
     paperTile=document.createElement('canvas');paperTile.width=1488;paperTile.height=1088;
     const p=paperTile.getContext('2d');p.scale(2,2);T.set(p);
     T.box(0,0,744,544,'#ffd465');
     T.ring(372,273,194,'#ffeaac');T.ring(372,273,179,'#fff0be');
     T.ring(372,273,187,'#bd6a2d55',1.35);
     for(let i=0;i<48;i++){
       let a=i*PI/24,r=i%3===0?209:196;
       T.line([372+cos(a)*182,273+sin(a)*182],[372+cos(a)*r,273+sin(a)*r],i%3===0?2.7:1.3,'#ad64255a')
     }
     for(let j=0;j<4;j++){
       const h=j%2===0?1:-1,v=j<2?1:-1;
       for(let a=0;a<24;a++)for(let b=0;b<25-a;b++){
         const x=(h===1?0:744)+h*(a*9+b%2*4),y=(v===1?0:544)+v*b*9;
         T.ring(x,y,2.98-(a+b)*.11,'#b9642644')
       }
     }
     T.shape([[0,390],[744,345],[744,544],[0,544]],'#e9ae45');
     for(let i of [0,16])T.line([0,454+i],[744,392+i],10.6,'#ffdd78');
     for(let i=0;i<7;i++)T.line([i*129-21,522-i*9],[i*129+28,519-i*9],6,'#fbc763');
     T.set(c)
   }
   c.drawImage(paperTile,0,0,744,544)
 }
 function panel(c,x,y,s,q,slot){
   const width=131,height=123;
   T.box(x-width/2+3,y-height/2+4,width,height,'#8f4d2b');
   T.box(x-width/2,y-height/2,width,height,ink);
   T.box(x-width/2+2.6,y-height/2+2.6,width-5.2,height-5.2,paper);
   T.shape([[x+38,y-59],[x+63,y-59],[x+63,y-34]],'#ffca3b');
   T.box(x-width/2+1,y+31,width-2,30,ink);
   T.label(slotNames[slot],x,y+52,16,paper,'center');
   constellation(c,x,y-14,114,78,q,slot)
 }
 // Compute bounds from the same parts and the same pose as the assembled hero.
 // Only the view transform is changed for the six isolated previews.
 function constellation(c,x,y,w,h,q,slot){
   let loX=1e5,loY=1e5,hiX=-1e5,hiY=-1e5,count=0;
   for(const b of q.bones){
     if(b.slot!==slot)continue;
     const piece=C.piece(b.kind+'_'+q.outfit[slot]+'_'+b.i);
     if(!piece)continue;
     count++;
     for(let X of [-piece.px,piece.w-piece.px])for(let Y of [-piece.py,piece.h-piece.py]){
       const u=X/2*b.sx,v=Y/2*b.sy,px=b.pt[0]+u*cos(b.a)-v*sin(b.a),py=b.pt[1]+u*sin(b.a)+v*cos(b.a);
       loX=min(px,loX);loY=min(py,loY);hiX=max(px,hiX);hiY=max(py,hiY)
     }
   }
   if(!count){T.label('隐藏',x,y+6,17,'#746445','center');return}
   const z=min(w/(hiX-loX),h/(hiY-loY),[1.43,1.66,1.38,2.1,1.44,1.74][slot]);
   C.draw(c,q.s,x-(hiX+loX)*z*.5,y-(hiY+loY)*z*.5,z,q,slot)
 }
 function bones(c,q,x,y,z){
   c.save();c.translate(x,y);c.scale(z,z);
   const joints=[],bone=(a,b,col)=>{
     T.line(a,b,2.25,ink);T.line(a,b,1.1,col);joints.push([a,col],[b,col])
   };
   for(let b of q.bones){
     const len={arm:16,cuff:14,thigh:19,shin:18}[b.kind];
     if(len)bone(b.pt,[b.pt[0]+len*b.sx*cos(b.a),b.pt[1]+len*b.sx*sin(b.a)],'#6cf3ff')
   }
   bone(q.H,q.B,lemon);bone(q.B,q.head,lemon);bone(q.base,q.tip,'#ff6628');
   for(let [p,color] of joints){T.ring(...p,2.05,ink);T.ring(...p,1.24,color)}
   c.restore()
 }
 function tracer(c,q,x,y,z){
   if(q.gunId===5)return;const time=q.s.shot;
   if(q.gunId===4){Volley.muzzle(c,...C.muzzle(q,x,y,z),atan2(q.dir[1],q.dir[0]),z/C.U,time);return}
   if(time>.081)return;
   const [u,v]=C.muzzle(q,x,y,z),[dx,dy]=q.dir;
   const id=q.gunId,col=K.guns[id].color;
   c.save();c.globalAlpha*=min(1,(.085-time)*20);
   const start=[u,v],end=[u+dx*157,v+dy*157];
   T.line(start,end,4.2,ink);T.line(start,end,2.3,col);
   const points=[];
   for(let i=0;i<14;i++){
     let a=atan2(dy,dx)+i*PI/7,R=(i%2?.24:i===0?1.5:.83)*z*[11,16,11.5,13][id]*(1-time*5);
     points.push([u+cos(a)*R,v+sin(a)*R])
   }
   T.shape(points,col,1.95,ink);T.shape(points.map(([x0,y0])=>[u*.41+x0*.59,v*.41+y0*.59]),'#fffefa');
   c.restore()
 }
 function figure(c,q,x,y,z,guide=false,shot=true){
   const s=q.s;
   T.ring(x+8,y+3,z*34,'#64271b37',0,9*z);T.ring(x,y,z*25,'#4725335c',0,z*5.9);
   if(shot&&q.gun[1]<-.29)tracer(c,q,x,y,z);
   C.draw(c,s,x,y,z,q);
   if(shot&&q.gun[1]>=-.29)tracer(c,q,x,y,z);
   if(guide)bones(c,q,x,y,z)
 }
 function show(c,frame,outfit,view=0,display=true){
   c.save();c.imageSmoothingEnabled=true;c.imageSmoothingQuality='high';T.set(c);
   const s=frame.s,q=C.layout(s,outfit);
   const z=q.bat?(view===0?1.78:2.13):view===0?2.36:2.89,x=372,y=view===0?406:439;
   stage(c);T.set(c);
   const run=frame.m!==null,d=frame.m||0;
   if(run){
     for(let j=0;j<4;j++){
       const u=(frame.n*4+j*46)%167;
       const px=x-(45+u)*cos(d),py=y+9*j-31-(45+u)*sin(d)*.66;
       T.line([px,py],[px-cos(d)*(18+j*8),py-sin(d)*(18+j*8)*.66],1.8,'#ffeca4')
     }
   }
   if(!view)for(let i=0;i<6;i++){
     const j=i<3?1:-1,yy=[141,287,433][i%3],x0=372-290*j,x1=372-157*j;
     T.line([x0,yy],[x1,yy],1.8,'#704b25');
     T.line([x1,yy],[x1+23*j,yy+(1-i%3)*29],1.8,'#704b25');
     T.ring(x1+23*j,yy+(1-i%3)*29,4.2,ink);T.ring(x1+23*j,yy+(1-i%3)*29,2.4,lemon)
   }
   c.save();c.beginPath();c.rect(0,60,744,456);c.clip();
   figure(c,q,x,y,z,view===2);c.restore();
   if(!view)for(let i=0;i<6;i++)panel(c,i<3?85:659,[141,287,433][i%3],s,q,i);
   nameTag(c,title(outfit),19,17,173,42,23);
   T.label('0'+(outfit[5]+1)+'   /   '+K.names[5][outfit[5]],207,45,17,ink);
   if(display){
     const index=frame.n%1000;
     nameTag(c,(String(index).padStart(3,'0'))+'   F',552,12,158,44,18,ink,paper)
   }
   const small=C.layout(s,outfit);
   T.box(256,463,232,67,'#17213a');
   T.label('实战大小',275,491,16,paper);T.label('1 ×',275,516,18,lemon);
   T.line([360,473],[360,520],1.4,'#42516a');
   T.ring(419,519,16,'#080b19',0,4);
   C.draw(c,s,419,518,C.U,small);
   c.restore();return q
 }
 function renderCloset(){
   if(!ready)return;
   g.setTransform(2,0,0,2,0,0);
   show(g,getFrame(clip,n),K.selection,style,false)
 }
 function choose(slot,value){
   const look=K.selection.slice();look[slot]=value;apply(look)
 }
 function apply(look){
   if(!look||look.length!==6||!look.every((v,i)=>Number.isInteger(v)&&v>=0&&v<K.names[i].length))return;
   K.selection.splice(0,6,...look);camera.legacy=false;
   buttons[0].textContent=look[5]===5?'跑打':'跑射';buttons[3].textContent=look[5]===5?'三连击':'换弹';
   durations[3]=look[5]===5?Melee.cycle:122;
   if(!ready)return;
   switchMag();
   for(let i=0;i<6;i++){
     labels[i].textContent=K.names[i][look[i]];
     options[i].forEach((b,j)=>pressed(b,j===look[i]))
   }
   suits.forEach((b,i)=>pressed(b,look.every(v=>v===i)));
   try{localStorage.setItem('convoy.layer.bat.01',JSON.stringify(look))}catch{}
   if(overlay==='locker')renderCloset();
   else if(overlay==='studio')refreshStudio();
   else if(!overlay){sync();render()}
 }
 function status(){
   buttons.forEach((b,i)=>pressed(b,i===clip));
   ['split','large','links'].forEach((v,i)=>pressed($(v),i===style));
   pressed($('rackHold'),paused);print('rackHold',paused?'播放':'暂停');
   pressed($('rackSlow'),slow);print('rackSlow',slow?'¼ 倍速':'慢放');
   print('pause',paused?'▶':'Ⅱ');
   print('wear',mode==='ready'?'去农场　→':'返回战斗　→')
 }
 function open(){
   if(overlay==='locker')return out();
   prev=overlay==='book'?returnOverlay:overlay;
   camera.legacy=false;setOverlay('locker');status();renderCloset()
 }
 function out(){
   setOverlay(prev);render();
   if(prev==='studio'){studioControls();refreshStudio()}
 }
 function tick(dt){
   if(paused)return;
   carry+=dt*(slow?15:60);
   if(carry<1)return;
   n=(n+Math.floor(carry))%durations[clip];carry%=1;renderCloset()
 }
 function toggle(){paused=!paused;carry=0;status();renderCloset()}
 function step(i){paused=true;n=(n+i+durations[clip])%durations[clip];carry=0;status();renderCloset()}
 function addButton(el,name,fn){
   const button=document.createElement('button');button.type='button';button.title=name;
   button.setAttribute('aria-label',name);button.onclick=fn;
   const cv=document.createElement('canvas');cv.width=168;cv.height=164;
   button.append(cv);el.append(button);
   return [button,cv.getContext('2d')]
 }
 function init(){
   for(let i=0;i<4;i++){
     const [b,c]=addButton($('kits'),K.titles[i],()=>apply(K.preset(i)));
     c.imageSmoothingQuality='high';C.icon(c,'head_'+i+'_0',84,82,147,137);
     b.insertAdjacentHTML('beforeend','<span>0'+(i+1)+'</span>'+K.titles[i]);suits.push(b)
   }
   for(let i=0;i<6;i++){
     const row=document.createElement('div');row.className='rackLine';
     row.innerHTML='<div><b>'+K.slots[i]+'</b><strong></strong></div><div class="choices"></div>';
     $('rackRows').append(row);options[i]=[];labels[i]=row.querySelector('strong');
     K.names[i].forEach((name,j)=>{
       const [b,c]=addButton(row.lastElementChild,name,()=>choose(i,j));options[i].push(b);
       c.imageSmoothingQuality='high';
       if(j===4&&i!==5){T.set(c);T.ring(84,82,31,'#92a1ae',6);T.line([60,106],[108,58],7,'#92a1ae')}
       else if(i===2){
         const s=C.spawn(.25,.12,1,.394),q=C.layout(s,K.preset(j));
         c.save();c.scale(2,2);constellation(c,42,39,67,64,q,i);c.restore()
       }else if(i===4){
         c.save();c.translate(81,80);c.rotate(-.44);
         C.icon(c,'scarf_'+j+'_1',-9,11,119,54);C.icon(c,'scarf_'+j+'_0',8,-12,132,65);c.restore()
       }else{
         c.save();c.translate(84,82);if(i===5)c.rotate(-.52);
         C.icon(c,['head','coat','','bag','','gun'][i]+'_'+j+'_0',0,0,i===5?152:134,123);c.restore()
       }
     })
   }
   $('shuffle').onclick=()=>apply(K.names.map((list,i)=>{const a=Math.floor(Math.random()*(list.length-1));return a>=K.selection[i]?a+1:a}));
   $('closet').onclick=open;
   buttons.forEach((b,i)=>b.onclick=()=>{clip=i;n=0;carry=0;status();renderCloset()});
   $('rackSlow').onclick=()=>{slow=!slow;status()};
   $('rackHold').onclick=toggle;$('rackBack').onclick=()=>step(-1);$('rackNext').onclick=()=>step(1);
   $('wear').onclick=()=>{if(prev==='studio')prev=studio.prev;if(mode==='ready'||['lost','won'].includes(prev))newScene('mission');else{prev='';out()}};
   $('toRange').onclick=()=>{if(prev==='studio')out();else startStudio()};
   ['split','large','links'].forEach((id,i)=>$(id).onclick=()=>{style=i;status();renderCloset()});
   ready=true;
   let look=K.selection.slice();try{let stored=JSON.parse(localStorage.getItem('convoy.layer.bat.01'));if(Array.isArray(stored)&&stored.length===6&&stored.every((v,i)=>K.names[i][v]))look=stored}catch{}
   // Initialization precedes creation of the farm's actors.
   const current=overlay;overlay='locker';apply(look);overlay=current
 }
 return {init,tick,show,figure,constellation,apply,choose,open,out,toggle,step,previous:()=>prev,frame:()=>n,getFrame}
})();
