// Rewindable 60 Hz sequence. Samples the combat rig with the player's clothing.
const BatShow=(()=>{
 const T=Track,C=Courier,M=Melee,navy='#0c162b',slate='#22354a',yellow='#ffca0c',white='#fff5d3',orange='#ec4422';
 const panel=$('gunView').getContext('2d'),poses=[],heroSize=2.47;
 const half=204,frames=half*2,start=19,hits=M.offset.map((n,k)=>start+n+M.spec[k].hit);
 let still=false,slow=false,n=0,acc=0,bg=null,near=false;
 const sat=q=>min(1,max(0,q)),ease=q=>sat(q)**2*(3-2*sat(q));
 function interpolate(i,keys){
   let j=0;while(j+2<keys.length&&i>keys[j+1][0])j++;
   const [a,x]=keys[j],[b,y]=keys[j+1];return x+(y-x)*sat((i-a)/(b-a))
 }
 function pos(n){
   const j=(n+frames)%frames,i=j%half,dir=j>=half?-1:1;
   let x=interpolate(i,[[0,197],[16,308],[20,322],[26,322],[30,350],[60,350],[64,395],[102,395],[109,453],[146,453],[151,468],[193,1047],[196,1083],[204,1083]]);
   return [dir<0?1280-x:x,472+10*sin(j*PI/half)]
 }
 function init(){
   if(poses.length)return;
   let s=C.spawn(PI,PI,1,.48);
   for(let i=-22;i<frames;i++){
     const j=(i+frames)%frames,u=j%half,dir=j>=half?-1:1;
     const [x,y]=pos(i),[px,py]=pos(i-1),a=(u>=185?-dir:dir)>0?0:PI;
     const stroke=M.at(u-start,false);
     if(stroke)stroke.a=a;
     if(!stroke||!M.spec.some((v,k)=>u>hits[k]&&u<=hits[k]+v.freeze)){
       const attack=stroke&&u>=start+3&&u<hits[2]+32;
       C.advance(s,attack?0:(x-px)*C.U/heroSize,attack?0:(y-py)*C.U/heroSize,a,1/60)
     }
     s.strike=stroke;
     if(i>=0)poses.push({s:structuredClone(s),x,y})
   }
 }
 function cone(c,x,y,s){
   c.save();c.translate(x,y);c.scale(s,s);c.lineJoin='round';
   T.ring(8,4,38,'#22193257',0,9);
   T.shape([[-31,-7],[20,-9],[33,3],[31,10],[-21,11],[-32,4]],'#524253',4);
   T.shape([[-30,-6],[20,-9],[29,1],[-22,4]],'#ff8035',3);
   T.shape([[-20,-3],[-6,-65],[5,-65],[20,-4],[10,0],[-10,0]],'#b5331b',4);
   T.shape([[-18,-5],[-6,-61],[-1,-60],[4,-4]],orange);
   T.shape([[-12,-35],[10,-36],[14,-22],[-15,-20]],'#d7d7c0',2.5);
   T.shape([[-11,-34],[-2,-34],[1,-22],[-14,-21]],white);
   T.line([-7,-42],[-4,-56],3,'#ffb22f');c.restore()
 }
 function backdrop(c){
   if(bg){c.drawImage(bg,-16,-16);return}
   bg=document.createElement('canvas');bg.width=1312;bg.height=752;
   let b=bg.getContext('2d');T.set(b);b.save();b.translate(16,16);
   b.save();b.translate(-16,-16);T.road(0,-11,1312,752,5.08);b.restore();
   b.save();b.transform(1,-.05,0,1,0,0);
   T.box(-20,-36,1350,203,'#687b52');
   let seed=1025;const rng=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296);
   for(let j=0;j<100;j++){
     const x=rng()*1370-25,y=rng()*156;
     T.shape([[x,y],[x+28,y-42],[x+24,y-19],[x+58,y-48],[x+34,y+6]],j%2?'#425142':'#a19b4a')
   }
   for(let x=-75;x<1350;x+=286){
     T.shape([[x-5,145],[x+296,145],[x+322,183],[x+23,182]],'#26273859');
     T.shape([[x,146],[x+15,115],[x+20,62],[x+264,62],[x+269,115],[x+284,146],[x+284,162],[x,162]],'#687584',4);
     T.shape([[x+3,144],[x+16,112],[x+268,112],[x+280,143]],'#d4d1b4');
     T.box(x+20,65,243,51,'#94a1a6');T.box(x+20,65,243,8,'#faf0cf');
     T.box(x+3,146,278,6,'#394354');
     T.shape([[x+22,79],[x+261,79],[x+264,108],[x+19,108]],'#f49137',3);
     for(let j=0;j<5;j++){
       const q=x+24+j*48;T.shape([[q,106],[q+18,81],[q+39,81],[q+21,106]],'#353343')
     }
     for(let j=0;j<27;j++){
       let a=x+22+rng()*224,d=83+rng()*51;
       T.box(a,d,2+rng()*12,1+rng()*4,j%5?'#5960716b':'#eedfa578')
     }
     for(let w of [46,209])T.box(x+w,152,28,12,navy)
   }
   for(let x of [27,1197,1291])cone(b,x,212,.93);
   b.restore();
   b.save();b.transform(1,-.095,.02,.65,524,520);b.globalAlpha=.45;
   T.shape([[-93,-72],[-59,-100],[0,-84],[58,-100],[95,-68],[77,36],[0,91],[-77,36]],null,11,'#fff6d9');
   T.label('07',0,38,115,'#fffbe1','center',1000);b.restore();
   for(let i=0;i<50;i++){
     const x=rng()*1360,y=180+rng()*459;
     if(x>175&&x<1119&&y<610)continue;
     T.shape([[x,y],[x+7,y-8],[x+13,y-5],[x+9,y+1]],i%3?'#808384':'#927645',1.5,'#555553')
   }
   cone(b,45,697,1.59);cone(b,1196,660,1.24);cone(b,1301,639,1.32);
   b.restore();T.set(c);c.drawImage(bg,-16,-16)
 }
 function master(c,name,id,index,x,y,a,kx,ky=kx){
   c.save();c.translate(x,y);c.rotate(a);c.scale(kx,ky);
   Patterns.paint(c,name,id,index);c.restore()
 }
 function bigHero(c,s,q,x,y,z){
   c.save();c.translate(x,y);c.scale(z,z);M.trail(c,q);
   for(const b of q.bones){
     const kind=b.kind,id=q.outfit[b.slot];
     if(!C.piece(kind+'_'+id+'_'+b.i))continue;
     master(c,kind,id,b.i,...b.pt,b.a,b.sx,b.sy);
     
   }
   c.restore()
 }
 function baseball(c,x,y,r){
   c.save();c.translate(x,y);c.scale(r/22,r/22);c.rotate(.3);
   T.ring(0,0,22,white);T.ring(0,0,22,navy,3);
   for(let s of [-1,1]){
     c.save();c.scale(s,1);
     c.beginPath();c.moveTo(12,-17);c.bezierCurveTo(2,-9,2,9,12,17);
     c.strokeStyle='#db392a';c.lineWidth=1.8;c.stroke();
     for(let i=-2;i<=2;i++){
       const py=i*6,px=5+py*py*.022;
       T.line([px-2.4,py-1.1],[px+2.4,py+1.3],1.9,'#db392a')
     }
     c.restore()
   }
   c.restore()
 }
 function badge(c,j){
   c.save();c.translate(22,20);c.lineJoin='round';
   T.shape([[3,7],[439,7],[418,97],[3,97]],'#0e152858');
   T.shape([[0,0],[436,0],[415,89],[0,89]],navy,4);
   T.shape([[0,0],[159,0],[137,89],[0,89]],yellow);
   T.shape([[158,0],[167,0],[145,89],[136,89]],orange);
   baseball(c,48,32,19);
   master(c,'gun',5,0,40,66,-.39,1.1);
   c.save();c.transform(1,0,-.11,1,0,0);
   T.label('九局下半',184,49,40,white,'left',1000);T.label('棒球棍',181,77,18,yellow);
   T.label('BOTTOM  9TH',396,77,16,'#bdcbd1','right',900);
   for(let i=0;i<3;i++){
     let p=369+i*14;T.shape([[p,18],[p+9,18],[p+2,46],[p-7,46]],i===2?orange:yellow)
   }
   c.restore();c.restore();
   let a=M.at(j-start,false),k=a?.k??(j<start?0:2);
   c.save();c.translate(953,21);
   T.shape([[18,0],[303,0],[303,79],[-1,79]],navy,3);
   T.shape([[18,0],[305,0],[305,6],[16,6]],k===2?orange:yellow);
   for(let i=0;i<3;i++){
     const x=49+i*39,done=j>=hits[i],active=k===i;
     T.shape([[x,21],[x+18,39],[x,57],[x-18,39]],done?i===2?orange:yellow:'#2a3950',2.4,active?white:done?yellow:'#54617a');
     T.label(String(i+1),x,46,18,done&&i!==2?navy:white,'center',900)
   }
   T.label(j<start?'迎击':j>start+M.cycle?'换位':M.names[k],218,52,k===2?32:33,k===2?'#ffbf47':white,'center',1000);
   c.restore()
 }
 function prize(c,x,y,t,dir){
   if(t<5||t>52)return;
   const f=1-(1-sat((t-5)/9))**3+.17*sin(PI*sat((t-5)/10));
   c.save();c.translate(x,y-20*sat(t/27));c.rotate(-.108*dir);c.scale(f,f);
   c.globalAlpha=sat((52-t)/9);
   T.shape([[-191,-2],[-69,-40],[-124,-64],[47,-37],[162,-63],[132,-17],[213,4],[146,16],[168,57],[35,38],[-77,63],[-70,35],[-204,52],[-140,15]],orange,6);
   T.shape([[-160,5],[-57,-23],[-72,-42],[27,-22],[131,-42],[101,-8],[179,4],[111,17],[131,39],[16,24],[-36,43],[-47,18],[-155,35],[-109,13]],yellow);
   c.transform(1,0,-.19,1,0,0);
   c.font='1000 53px Arial';c.strokeStyle=navy;c.lineWidth=12;c.textAlign='center';c.lineJoin='round';
   c.strokeText('HOME RUN!',0,22);T.label('HOME RUN!',0,20,53,white,'center',1000);
   c.restore()
 }
 function groundInk(c){
   c.save();c.globalAlpha=.51;
   for(let sign of [1,-1]){
     T.line([636,599],[636+sign*560,372],5,'#fff3db');
     T.line([638,615],[640+sign*238,703],4,'#faf2cc')
   }
   T.shape([[584,568],[685,568],[702,592],[635,627],[567,592]],white,4,'#826953');
   T.shape([[585,574],[679,574],[692,591],[635,618],[579,591]],null,2,'#c6af8f');
   c.restore()
 }
 function dust(c,x,y,t,k,dir){
   if(t<0||t>24)return;
   for(let j=0;j<6;j++){
     let p=sat((t+j*.8)/26),r=(1-p)*(6+j*1.3);
     const u=x-dir*(j*12+64*p),v=y+3*sin(j)-12*p-17*p*(j%2);
     c.save();c.globalAlpha=.78*(1-p);
     T.ring(u,v,r*1.3,'#fff1cf',0,r*.8);
     T.line([u+7*dir,v+3],[u+dir*(26+9*j),v+3],r*.24,'#efe3d1');
     c.restore()
   }
 }
 function foe(c,i,dir,index,flavor){
   const flip=dir>0;
   const id=index===0?(flavor?1:2):index===1?(flavor?2:1):3;
   const k=index!==0?2:i<hits[1]?0:i<hits[2]?1:2,dt=i-hits[k],f=max(0,dt-M.spec[k].freeze);
   const y0=flavor?465:479;
   let x0=index===0?
     interpolate(i,[[0,781],[30,637],[33,637],[48,712],[64,683],[67,683],[83,795],[109,751]]):
     index===1?interpolate(i,[[0,1196],[43,1058],[84,890],[109,750]]):interpolate(i,[[0,1570],[71,1196],[109,684]]);
   if(i<0)x0+=-i*(index===0?14:8);
   let v=y0+[3,-112,103][index],x=x0;
   const heavy=k===2&&dt>=0;
   const p=sat(f/(heavy?41:25)),land=1-(1-p)**1.7;
   const flying=heavy?(4*p*(1-p)*(index===2?125:index===1?184:232)):0;
   if(heavy){
     x+=land*[675,468,568][index];
     v+=land*[32,-57,59][index]
   }else if(dt>=0&&index===0)v-=sin(PI*sat(f/22))*(k===0?18:27);
   x=flip?x:1280-x;
   const size=[6.12,5.49,5.75][index];
   const walk=((2.8+index*.24-x0/(id===3?151:234))%1+1)%1;
   let pose=heavy?Motion.fromClip(id,'fall',sat(f/35)):
     dt>=0&&f<22&&index===0?Motion.fromClip(id,'hit',sat((f+3)/25)):
     Motion.fromClip(id,'walk',walk);
   pose.flip=flip;
   c.save();
   if(heavy)c.globalAlpha=sat((48-f)/9);
   T.ring(x,v,75*(1-flying/410),'#2b1c2e4c',0,16*(1-flying/410));
   if(heavy&&f>0&&f<32){
     for(let j=0;j<6;j++){
       let a=x-dir*(60+8*j),b=v-flying-75+19*j;
       T.line([a,b],[a-dir*(36+(2+j%4)*19),b-15*(p-.5)],j%2?2.3:4,j%2?'#171a3299':'#ffefba')
     }
   }
   c.translate(x,v-flying);
   if(heavy)c.rotate((1.62+index*.26)*dir*sin(p*PI));
   else if(dt>=0&&index===0)c.rotate(dir*.24*sin(p*PI));
   Motion.draw(c,id,pose,0,0,size);c.restore()
 }
 function detail(c,i,look){
   T.box(0,0,1280,720,'#ffe59a');T.shape([[0,0],[744,0],[574,720],[0,720]],yellow);
   for(let k=0;k<20;k++)for(let j=0;j<26-k;j++){
     T.ring(12+j*13,599-k*12,3.9-.16*k,'#c6552254');T.ring(1273-j*13,144+k*12,3.9-.16*k,'#c6552254')
   }
   const s=C.spawn(0,0);s.clock=i/60;s.strike=M.at(i);const q=C.layout(s,look);
   T.ring(293,542,119,'#44212161',0,22);
   bigHero(c,s,q,293,542,3.01);
   c.save();c.translate(848,338);
   baseball(c,203,-129,78);master(c,'gun',5,0,-110,35,-.312,5.05);
   T.label('九局下半',-37,157,53,navy,'left',1000);
   T.label('枫木球棒   /   三段连击',-34,205,25,navy);
   c.restore();
   T.tag('06     /     BOTTOM  9TH',29,25,264,50,navy,white,19);
   T.tag('0'+(q.bat.k+1)+'    '+M.names[q.bat.k],244,588,170,43,navy,white,21)
 }
 function draw(c,i,zoom=false,outfit=Kit.selection){
   init();i=((Math.floor(i)%frames)+frames)%frames;T.set(c);
   c.save();c.imageSmoothingEnabled=true;c.imageSmoothingQuality='high';
   const look=[...outfit.slice(0,5),5];
   if(zoom){detail(c,i,look);c.restore();return}
   const {s,x,y}=poses[i],q=C.layout(s,look),dir=i>=half?-1:1,f=i%half;
   let kick=0;
   hits.forEach((v,j)=>{const dt=f-v;if(dt>=0&&dt<15)kick=(j===2?13:6)*(1-dt/15)**2});
   c.save();c.translate(kick*sin(i*2.4),kick*cos(i*2.12));backdrop(c);groundInk(c);
   if(f>=hits[2]&&f<hits[2]+3){T.box(-16,-16,1312,752,'#fff7c04f')}
   if(f>=hits[2]&&f<hits[2]+16){
     c.save();c.globalAlpha=1-(f-hits[2])/16;
     for(let l=0;l<66;l++){
       const a=l*2.4,u=cos(a),v=sin(a),r=310+100*sin(l*7);
       T.shape([[640+u*1100,410+v*800],[640+r*u,410+v*r*.7],[640+u*1100+8*v,410+v*800-13*u]],l%3?'#fff9bf':'#38253b')
     }
     c.restore()
   }
   if(f>=half-44){
     foe(c,f-half,-dir,1,i<half);foe(c,f-half,-dir,0,i<half)
   }
   foe(c,f,dir,1,i>=half);foe(c,f,dir,0,i>=half);
   T.ring(x+6,y+4,90,'#1a132b38',0,22);T.ring(x,y,64,'#1c172c66',0,16);
   for(const j of [0,1,2])dust(c,x-34*dir,y,f-hits[j]+3,j,dir);
   if(s.run>.7)dust(c,x-36*dir,y,f%17,1,dir);
   bigHero(c,s,q,x,y,heroSize);foe(c,f,dir,2,i>=half);
   for(let k=0;k<3;k++){
     const t=f-hits[k],xx=[603,656,713][k];
     if(t<0||t>23)continue;
     M.impact(c,dir>0?xx:1280-xx,y-[97,104,124][k],t,k,2.74,k*.44);
     if(k===2)for(let [u,v] of [[723,-211],[666,36]])M.impact(c,dir>0?u:1280-u,y+v,t-2,k,1.41,.55)
   }
   prize(c,dir>0?733:547,205,f-hits[2],dir);
   c.restore();badge(c,f);c.restore()
 }
 function renderFrame(){draw(panel,n,near)}
 function ui(){
   pressed($('gunSlow'),slow);pressed($('gunNear'),near);
   print('gunSlow',slow?'¼ 倍速':'慢放');print('gunNear',near?'返回试打':'武器特写');
   print('gunHold',still?'播放':'暂停');print('pause',still?'▶':'Ⅱ')
 }
 function open(){
   print('gunPlay',mode==='mission'&&h.hp>0&&overlay!=='won'?'带回农场　→':'去农场实战　→');
   camera.frozen=camera.past=camera.legacy=false;still=near=false;n=0;acc=0;
   setOverlay('show');ui();renderFrame()
 }
 function play(){
   Locker.choose(5,5);
   if(mode==='mission'&&h.hp>0&&!(task===3&&sd(h,rendezvous)<45*45)){setOverlay('');hud()}
   else newScene('mission');
   render()
 }
 function tick(dt){
   if(still)return;
   acc+=dt*60*(slow?.25:1);if(acc<1)return;
   while(acc>=1){
     n=(n+1)%(near?M.cycle:frames);acc--;
     for(let k=0;k<3;k++){
       let t=(near?n+start:n%half)-hits[k];if(t===-6)M.cue(k,'whoosh');if(t===0&&!near)M.cue(k,'hit')
     }
   }
   renderFrame()
 }
 function toggle(){still=!still;ui()}
 function step(m){const end=near?M.cycle:frames;still=true;acc=0;n=(n+m+end)%end;ui();renderFrame()}
 $('show').onclick=open;$('gunHold').onclick=toggle;$('gunPlay').onclick=play;
 $('gunBack').onclick=()=>step(-1);$('gunNext').onclick=()=>step(1);
 $('gunSlow').onclick=()=>{slow=!slow;ui()};
 $('gunNear').onclick=()=>{near=!near;n=0;acc=0;ui();renderFrame()};
 $('gunRestart').onclick=()=>{n=0;acc=0;still=false;ui();renderFrame()};
 return {open,play,toggle,step,draw,tick,paused:()=>still,hits,frames}
})();
