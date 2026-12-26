const ink='#10152a',cream='#fff6d3',lemon='#ffcd13',coral='#fc4328';
function poly(points,fill,stroke,w=1){
 g.beginPath();for(const [x,y] of points)g.lineTo(x,y);g.closePath();
 if(fill){g.fillStyle=fill;g.fill()}
 if(stroke){g.strokeStyle=stroke;g.lineWidth=w;g.stroke()}
}
function oct(x,y,r,c,s,w){
 const d=r*(Math.SQRT2-1);
 poly([[x-r,y-d],[x-d,y-r],[x+d,y-r],[x+r,y-d],[x+r,y+d],[x+d,y+r],[x-d,y+r],[x-r,y+d]],c,s,w)
}
function burst(x,y,r,offset=0){
 const pts=[];
 for(let i=0;i<18;i++){
  let a=i*tau/18+offset,q=i%2?.31:i%6===0?1.17:.75;
  pts.push([x+r*cos(a)*q,y+r*sin(a)*q])
 }
 poly(pts,lemon,ink,1.3);poly(pts.map(([u,v])=>[x+(u-x)*.67,y+(v-y)*.67]),'#fffddd')
}
function blast(x,y,u,v){
 const a=atan2(v-y,u-x),nx=-sin(a),ny=cos(a);
 line(ink,5,x,y,u,v);
 for(let n of [-1,1]){
  let ox=n*nx,oy=n*ny;
  line(camera.legacy?lemon:Kit.guns[Kit.selection[5]].color,1.55,x+ox,y+oy,u+ox,v+oy);
  line(cream,.55,x+ox,y+oy,u+ox,v+oy)
 }
 burst(x,y,11,a);burst(u,v,16,.65);
 for(let i=0;i<3;i++){
   let d=a+.64-i*.62;
   line(cream,1.7,u+cos(d)*16,v+sin(d)*16,u+cos(d)*(22+i*2),v+sin(d)*(22+i*2))
 }
}
function arc(p){
 g.lineJoin='round';
 for(const [w,c] of [[8,'#15305cbe'],[5.6,'#02d8fa'],[2.1,'#f8ffff']]){
   g.lineWidth=w;g.strokeStyle=c;g.beginPath();for(const [x,y] of p)g.lineTo(x,y);g.stroke()
 }
 const [x,y]=p.at(-1);
 poly([[x-11,y+3],[x-3,y-2],[x+1,y-13],[x+3,y-3],[x+12,y-4],[x+4,y+1],[x-2,y+14],[x-3,y+2]],'#fafffe','#04ccff',1.25);
 g.lineJoin='miter'
}
function sprite(id,x,y,flip=false){
 const k=tiles[id];x=round(x);y=round(y);
 if(flip){g.save();g.translate(x,y);g.scale(-1,1);g.drawImage(k,-round(k.width/2),-k.height);g.restore()}
 else g.drawImage(k,x-round(k.width/2),y-k.height)
}
function ground(z){
 let k=clamp(1-z.timer/z.wind,0,1);
 if(z.kind===3){
   const {tx:x,ty:y}=z;
   oct(x,y,65,'#b00c25aa',ink,6);
   oct(x,y,65*k,'#ff3d29bb','#ffdbba',2);
   g.save();g.translate(x,y);g.rotate(-.12);g.font='italic 1000 30px Arial';
   g.textAlign='center';g.strokeStyle='#651a1a';g.lineWidth=5;
   g.strokeText('STOP',0,4);g.fillStyle=cream;g.fillText('STOP',0,4);g.restore()
 }else if(z.kind===2){
   let u=z.x+z.dx*140,v=z.y+z.dy*140;
   line('#940b20a6',12,z.x,z.y,u,v);line('#ff3621',3,z.x,z.y,u,v);
   line('#ffcf50',2,z.x,z.y,z.x+z.dx*140*k,z.y+z.dy*140*k)
 }else ellipse('#f33c18',z.x,z.y,13,6,2)
}
function loot(o){
 const {x,y,type}=o,c=['#43ffae','#16f4ff','#ffce00'][type],tall=type===2?67:51;
 ellipse('#20233cbb',x,y,16,6);ellipse(c,x,y,16,5,1.5);
 if(type){
  let grad=g.createLinearGradient(x,y-tall,x,y);grad.addColorStop(0,c+'00');grad.addColorStop(.8,c+'af');grad.addColorStop(1,cream);
  rect(grad,x-9,y-tall,18,tall-1);rect(grad,x-1,y-tall-8,2,tall);
  for(let i=0;i<3;i++){const a=(t*.7+.23*i)%1;rect(c,x-13+i*11,y-15-a*39,2,4)}
 }
 const pair=mode==='mission'&&type===2,top=round(y-30-1.7*sin(t*3+x));
 if(pair)g.drawImage(icons[4],round(x-31),top);
 g.drawImage(icons[type],round(x-15+(pair?16:0)),top);
 if(mode==='mission'&&type)text(pair?'截停拳套  +  中继芯片':drops[type][0],clamp(x,80,W-80),y-37,c,12)
}
function shadow(x,y,r){
 ellipse('#1b203443',x+4,y+1,r*1.24,r*.42);ellipse('#0c102ba8',x,y,r*.93,r*.27)
}
function drawTruck(){
 shadow(truck.x-1,truck.y+28,50);
 sprite(5,truck.x,truck.y+39)
}
function actorDraw(z){
 const isBoss=z.kind===3,isDog=z.kind===2,id=isBoss?4:isDog?3:z.skin===2?2:1;
 const y=z.y-(z.state==='rush'?sin((1-z.timer/.275)*PI)*13:0);
 Motion.enemy(g,z,t);
 if(z.hit>0)burst(z.x,y-(isBoss?34:14),11,z.phase);
 if(isBoss&&mode!=='lab'){
  const x=z.x,h=y-94-(z.state==='prep'?28:0);
  rect(ink,x-43,h-1,86,8);rect('#f33e25',x-41,h+1,82*max(0,z.hp/z.full),4);
  for(let i=-2;i<=2;i++)rect(ink,x+i*14,h+1,1,4);
  text('封路工头',x,h-6,cream,13)
 }
}
function playerDraw(){
 const {x,y}=h;
 ellipse(ink,x,y,19,7,3);
 g.strokeStyle=lemon;g.lineWidth=2;g.beginPath();g.ellipse(x,y,19,7,0,0,tau*clamp(1-h.cd/1.4,0,1));g.stroke();
 if(h.inv>0)ellipse(cream,x,y,23,9,1.5);
 if(h.dash>0)for(let k of [-1,1])line(lemon,2,x-h.vy*k*4,y+h.vx*k*4,x-h.vx*39-h.vy*k*4,y-h.vy*39+h.vx*k*4);
 Courier.draw(g,h.runner,x,y,Courier.U,Courier.layout(h.runner,camera.legacy?Kit.preset(0):Kit.selection));
 const top=y-(batOn()?68:h.reload>0?72:59)-sin(4*t);
 poly([[x-8,top-7],[x+8,top-7],[x,top+1]],lemon,ink,2);
 if(h.reload>0){rect(ink,x-16,y-65,32,6);rect(lemon,x-15,y-64,30*clamp(1-h.reload/reloadTime(),0,1),4)}
}
function stopMark(x,y,f){
 const r=82;
 g.save();g.translate(x,y);g.globalAlpha=min(1,f*2.9);
 for(let i=0;i<16;i++){
  const a=i*tau/16,dx=cos(a),dy=sin(a),q=91+(i%3===0?31:13)*(1-.4*f);
  poly([[dx*76-dy*6,dy*76+dx*6],[dx*q,dy*q],[dx*76+dy*6,dy*76-dx*6]],i%2?cream:lemon,ink,2)
 }
 oct(0,0,r,'#ffb51bc9',ink,7);oct(0,0,r,null,cream,3);
 oct(0,0,r-8,'#17152a65',ink,3);
 g.save();g.translate(0,36);g.rotate(-.12);g.font='italic 1000 34px Arial';
 g.textAlign='center';g.strokeStyle=ink;g.lineWidth=7;
 g.strokeText('STOP',0,8);g.fillStyle=cream;g.fillText('STOP',0,8);g.restore();
 g.restore()
}
function sweepGround(){
 const swing=h.swing;
 if(!swing||swing.n>Melee.spec[swing.k].hit)return;
 const {k,a}=swing,m=Melee.spec[k],half=m.half*PI/180;
 const u=swing.n/m.hit;g.save();g.translate(h.x,h.y);
 g.beginPath();g.moveTo(0,0);g.arc(0,0,m.range,a-half,a+half);g.closePath();
 g.fillStyle=k===2?'#ff6f1944':'#ffcd1730';g.fill();
 g.setLineDash([6,4]);g.strokeStyle='#ffefd39e';g.lineWidth=1.5;g.stroke();
 g.setLineDash([]);g.beginPath();g.arc(0,0,m.range,a-half,a-half+u*half*2);
 g.strokeStyle=k===2?'#ff7821':'#ffce1a';g.lineWidth=2.8;g.stroke();
 g.restore()
}
function render(){
 g.clearRect(0,0,W,H);g.imageSmoothingEnabled=true;
 if(task===3){
   ellipse('#76f9b94c',rendezvous.x,rendezvous.y,45,45);ellipse('#71ffcb',rendezvous.x,rendezvous.y,45,45,2);
   text('返回皮卡',rendezvous.x+8,rendezvous.y-50+3*sin(4*t),'#91ffcc',15)
 }
 for(const e of fx){
   if(e.type==='blast')Volley.ash(g,e.x,e.y,e.life-e.time,blastRadius,e.seed);
   if(e.type==='grenade')Volley.aim(g,e.u,e.v,blastRadius,1-e.time/e.life)
 }
 if(batOn())sweepGround();
 for(const z of foes){shadow(z.x,z.y,z.kind===3?38:z.kind===2?14:13);if(z.state==='prep')ground(z)}
 shadow(h.x,h.y,17);
 for(let e of fx){
  let f=e.time/e.life;
  if(e.type==='death'||e.type==='dust'){
    if(e.type==='death'){
     const u=1-f,pose=Motion.fromClip(e.who,'fall',u),travel=(1-f*f*f)*(e.kind===3?6:e.blast==='home'?121:e.blast?57:13);
     pose.flip=e.flip;
     g.globalAlpha=min(1,f*2.5);g.save();g.translate(e.x+travel*e.dx,e.y+travel*e.dy-(e.blast==='home'?52:e.blast?29:4)*sin(PI*u));
     if(e.blast==='home')g.rotate(e.dx*1.75*sin(PI*u));
     Motion.draw(g,e.who,pose,0,0);g.restore()
    }
    g.globalAlpha=f;ellipse('#282031',e.x,e.y,16-7*f,5);
    for(let i=0;i<6;i++)rect(i%2?ink:cream,e.x+(i-3)*(8-6*f),e.y-4-i%3*7*(1-f),4*f+2,5*f+1);
    g.globalAlpha=1
  }else if(e.type==='stop'){
    stopMark(e.x,e.y,f)
  }else if(e.type==='ring'){
    g.globalAlpha=f;oct(e.x,e.y,82-38*f,null,'#ffbc63',5);g.globalAlpha=1
  }
 }
 for(let item of items)loot(item);
 let sorted=foes.slice().sort((a,b)=>a.y-b.y),parked=false;
 for(let z of sorted){
   if(!parked&&z.y>truck.y+13){drawTruck();parked=true}
   actorDraw(z)
 }
 if(!parked)drawTruck();
 // Preserve attack outlines on top of crowded groups.
 for(const z of foes)if(z.state==='prep'){
   if(z.kind===3){
     oct(z.tx,z.ty,65,null,coral,4);
     oct(z.tx,z.ty,61,null,cream,2);
   }else if(z.kind===2){
     const xx=z.x+z.dx*140,yy=z.y+z.dy*140;
     line('#5b1724b5',5,z.x,z.y,xx,yy);line('#ff5232',2,z.x,z.y,xx,yy)
   }
 }
 if(foes.length>32)ellipse('#0d102394',h.x,h.y-19,25,27);
 if(mode==='ready'&&!launcherOn()&&!batOn()){
   const points=[[720,308],[661,217],[570,257],[489,207]];
   for(let j=1;j<points.length;j++)arc(path(...points[j-1],...points[j]));
   blast(...muzzle(),...points[0])
 }else for(let e of fx){
   g.globalAlpha=min(1,e.time/e.life*1.8);
   if(e.type==='shot'){
     if(h.runner.shot<=.052)blast(...muzzle(),e.u,e.v);
     else blast(e.x,e.y,e.u,e.v)
   }
   if(e.type==='arc')arc(e.pts);
   if(e.type==='spark')rect(e.col,e.x,e.y,2.7,2.7);
   g.globalAlpha=1
 }
 for(const e of fx)if(e.type==='blast')Volley.boom(g,e.x,e.y,e.life-e.time,blastRadius,e.seed);
 playerDraw();
 if(mode==='ready'&&launcherOn()){
   const a=h.runner.shot,[x,y]=muzzle();
   if(a<.47){
     Volley.aim(g,720,323,blastRadius,a/.47);
     Volley.muzzle(g,x,y,h.a,1,a);Volley.shell(g,{x,y,u:720,v:323},a/.47)
   }else Volley.boom(g,720,323,a-.47,blastRadius)
 }
 for(const e of fx){
   const age=e.life-e.time;
   if(e.type==='batHit')Melee.impact(g,e.x,e.y,age*60,e.k,.55,e.a);
   else if(e.type==='grenade'){
     Volley.muzzle(g,e.x,e.y,e.angle,1,age);Volley.shell(g,e,age/e.life)
   }else if(e.type==='count'){
     g.globalAlpha=min(1,age*7,e.time*5);
     text('× '+e.n,clamp(e.x+37,22,W-23),max(28,e.y-69-39*age),lemon,21);g.globalAlpha=1
   }
 }
 if(flash>0)rect('rgba(253,40,12,'+flash*.54+')',0,0,W,H);
 if(joystick&&touch){
  ellipse('#16282270',joystick.x,joystick.y,27,27);ellipse(cream,joystick.x,joystick.y,27,27,1.5);
  let d=max(1,hypot(touch.dx,touch.dy));ellipse(lemon,joystick.x+touch.dx/d*22,joystick.y+touch.dy/d*22,9,9)
 }
 if(manual){
   let {x,y}=pointer;ellipse(ink,x,y,7,7,3);ellipse(cream,x,y,7,7,1);rect(lemon,x-1,y-1,3,3)
 }
}
