/* 黄线信使 • Pure 2D. Angles in screen space (east = 0, clockwise).
   One game pixel is 2.5 drawing units. Motion is integrated at 60 Hz.
   The time-dependent rig and the artwork are independent of the arena. */
const Courier=(()=>{
 const {cos,sin,min,max,abs,PI,hypot,atan2,sqrt,exp,floor}=Math,T=2*PI,U=.40;
 const dark='#0b1226',navy='#152538',indigo='#24243a',teal='#165268',steel='#347b88',
   sky='#70bbc1',gold='#ffcc0a',sun='#fff59e',amber='#ed8808',cream='#fff3ca',red='#fc5527';
 const clamp=(v,a=-1,b=1)=>min(b,max(a,v)),mix=(x,y,a)=>x+(y-x)*a,sat=v=>clamp(v,0,1),
  smooth=(x,a=0,b=1)=>{let u=sat((x-a)/(b-a));return u*u*(3-2*u)},frac=u=>u-floor(u),
  delta=(a,b)=>atan2(sin(b-a),cos(b-a)),unit=a=>[cos(a),sin(a)],normal=v=>[-v[1],v[0]],
  add=(p,q,k=1)=>[p[0]+q[0]*k,p[1]+q[1]*k], lerp=(p,q,k)=>[mix(p[0],q[0],k),mix(p[1],q[1],k)],
  off=(p,x,y)=>[p[0]+x,p[1]+y],dot=(p,q)=>p[0]*q[0]+p[1]*q[1];
 function track(x,keys){
   let i=0;while(i<keys.length-2&&x>keys[i+1][0])i++;
   let a=keys[i],b=keys[i+1];return mix(a[1],b[1],smooth(x,a[0],b[0]))
 }
 function stance(a,m,r){
   const rel=delta(a,m);
   // Blend to a side-step at right angles, not a second 180 degree spin.
   const alpha=mix(.55,-.70,smooth(abs(rel),1.52,2.05));
   return a+sin(rel)*alpha*r
 }
 const stride=55,load=.335;
 function spawn(a=0,m=a,run=0,p=0){
   return {a,eyes:a,chest:a,hips:stance(a,m,run),goal:a,turnSign:1,turn:0,brace:0,
    mx:cos(m),my:sin(m),tailX:cos(m)*run,tailY:sin(m)*run,lagX:cos(m)*run,lagY:sin(m)*run,
    clock:0,p:frac(p),run,shot:5,brake:0,launch:0,dash:0,hit:0,reload:0,
    lock:[null,null],moving:run>0,blink:0,slideX:0,slideY:0}
 }
 // Change the sight line on the shortest arc. Eyes lead, shoulders follow and the
 // belt turns last. Repeated exact reversals keep their last angular direction.
 function advance(s,dx,dy,goal,dt=1/60,opts={}){
   let step=hypot(dx,dy),moved=step>dt*4.5&&!opts.dash,ux=moved?dx/step:s.mx,uy=moved?dy/step:s.my;
   const response=k=>1-exp(-dt*k),goalJump=delta(s.goal,goal);
   if(abs(goalJump)>1.28){
     s.brace=1;
     if(abs(goalJump)<PI-.003)s.turnSign=Math.sign(goalJump)
   }
   s.goal=goal;
   let diff=delta(s.a,goal);
   if(abs(diff)>PI-.003)diff=abs(diff)*s.turnSign;
   else if(abs(diff)>.25)s.turnSign=Math.sign(diff);
   const da=abs(diff)<.03?diff:clamp(diff*response(29),-dt*24,dt*24);
   s.a+=da;s.turn=mix(s.turn,clamp(da/(dt*22)),response(28));
   s.eyes+=delta(s.eyes,s.a+clamp(delta(s.a,goal),-.42,.42)*.90)*response(62);
   s.chest+=delta(s.chest,s.a)*response(31);
   // Reversing the velocity also reverses travel through stance. Keep the
   // planted foot and re-time the swinging foot rather than swapping legs.
   const change=s.mx*ux+s.my*uy;
   const redirect=moved&&s.moving&&change<.88&&s.run>.38;
   const prior=redirect?[0,1].map(i=>legPose(s,i,[0,-32])):null;
   if(redirect&&change<-.62){
     s.p=frac(load-s.p);
     for(let i=0;i<2;i++)if(frac(s.p+i*.5)>load)s.lock[i]=null
   }
   if(moved&&s.moving&&change<-.14){
     s.brake=1;s.slideX=s.mx;s.slideY=s.my;
   }
   if(s.moving&&!moved||opts.land){
     s.brake=opts.land?1:.81;s.slideX=s.mx;s.slideY=s.my
   }
   if(!s.moving&&moved)s.launch=1;
   s.moving=moved;
   let oldP=s.p;
   if(moved)s.p=frac(s.p+step/stride);
   s.mx=ux;s.my=uy;
   s.run=moved?min(1,s.run+dt*10.5):max(0,s.run-dt*7.9);
   s.lagX=mix(s.lagX,ux*s.run,response(15));s.lagY=mix(s.lagY,uy*s.run,response(15));
   s.tailX=mix(s.tailX,s.lagX,response(9));s.tailY=mix(s.tailY,s.lagY,response(9));
   s.clock+=dt;s.shot+=dt;
   s.brake*=exp(-10*dt);s.launch*=exp(-10*dt);s.brace*=exp(-9*dt);
   s.hips+=clamp(delta(s.hips,stance(s.chest,atan2(uy,ux),s.run))*response(14),-dt*16,dt*16);
   s.dash=opts.dash||0;s.hit=opts.hit||0;s.reload=opts.reload||0;
   for(let i=0;i<2;i++){
     let u=frac(s.p+i*.5),was=frac(oldP+i*.5),f=s.lock[i];
     if(!moved||s.run<.99){s.lock[i]=null;continue}
     if(f){f[0]-=dx/U;f[1]-=dy/U}
     if(u<load){
       if(!f||u<was)s.lock[i]=stepPoint(s,i,u).pt
     }else if(u>load+.12)s.lock[i]=null
   }
   if(prior){
     // Retain the old swing position as a decaying local offset. A planted
     // foot always wins over this correction, so it cannot drag on the road.
     s.bridge=null;
     const offsets=prior.map((l,i)=>{
       const now=legPose(s,i,[0,-32]);
       return {x:l.pt[0]-now.pt[0],y:l.pt[1]-now.pt[1],
              lift:l.height-now.height,pitch:l.pitch-now.pitch}
     });
     s.bridge={start:s.clock,offsets}
   }else if(s.bridge&&s.clock-s.bridge.start>.108)s.bridge=null;
   return s
 }
 function fire(s){s.shot=0;s.fires=(s.fires||0)+1}
 function settled(s){return abs(delta(s.a,s.goal))<.105}
 // The root travels one stride each loop. During support, the world contact
 // stays planted, including while the hips pivot. The heel rolls up at release.
 function stepPoint(s,i,u){
   const side=i?1:-1,v=[s.mx,s.my],l=normal(unit(s.hips)),R=stride/U*load*.5;
   const sep=9.5+2.5*abs(s.my),stagger=3*dot(l,v);
   let x,height=0,pitch=0;
   if(u<load){
     let q=u/load;x=R*(1-2*q);
     pitch=-.17*(1-smooth(q,0,.17))+.79*smooth(q,.72,1)
   }else{
     let f=(u-load)/(1-load);
     // Cubic swing, letting the push continue beyond the back of the body.
     const v0=1-f;
     x=-R*v0**3+3*v0*v0*f*(-R-59)+3*v0*f*f*(R+35)+R*f**3;
     height=sin(PI*f)*(14.3+5.5*cos(PI*f));
     pitch=track(f,[[0,.79],[.2,1.22],[.4,.99],[.75,-.29],[.9,-.36],[1,-.17]])
   }
   const pt=[v[0]*(x+stagger*side)+l[0]*sep*side,(v[1]*(x+stagger*side)+l[1]*sep*side)*.66];
   return {pt,height,pitch}
 }
 function legPose(s,i,H){
   let side=i?1:-1,hip=unit(s.hips),l=normal(hip),u=frac(s.p+.5*i),{pt,height,pitch}=stepPoint(s,i,u);
   const v=[s.mx,s.my],flow=dot(v,hip),d=s.run,rest=[l[0]*side*11+hip[0]*side*-8,(l[1]*side*11-hip[1]*side*8)*.66];
   let toe=s.hips+.10*side+clamp((hip[0]*s.my-hip[1]*s.mx)*.44,-.4,.4)*d;
   if(s.lock[i])pt=lerp(s.lock[i],pt,smooth(u,load,load+.12));
   pt=lerp(rest,pt,d);
   height*=d;pitch*=d*clamp(flow*1.35,-.56,1);
   if(s.dash){
     pt=lerp(pt,[side*28*v[0]+side*6*l[0],side*18*v[1]+side*4*l[1]],s.dash);
     height+=s.dash*(i?5:12)
   }
   if(s.bridge&&u>=load){
     const factor=(1-smooth(s.clock-s.bridge.start,-.023,.103))*smooth(1-u,.0,.1);
     let b=s.bridge.offsets[i];pt=off(pt,b.x*factor,b.y*factor);
     height=max(.01,height+b.lift*factor);pitch+=b.pitch*factor
   }
   const toeDir=unit(toe),ank=off(pt,-toeDir[0]*3,-height-6-abs(sin(pitch))*8);
   const pivot=add(H,[l[0],l[1]*.66],side*6.5);
   const len=hypot(pivot[0]-ank[0],pivot[1]-ank[1]),curl=sqrt(max(9,19.8**2-len**2*.25));
   const lift=max(0,height*.45),forward=(curl*.96+1.9);
   let k=off(lerp(pivot,ank,.47),toeDir[0]*forward+l[0]*side*1.7,forward*toeDir[1]*.6-lift);
   if(hip[1]<0)k[1]-=1.5;
   k[1]=min(k[1],ank[1]-4);
   const shin=hypot(k[0]-ank[0],k[1]-ank[1]);
   if(shin>22)k=lerp(ank,k,(22+(shin-22)*.23)/shin);
   return {side,i,ank,pt,hip:pivot,k,toe,pitch,height,depth:pt[1]+l[1]*4*side}
 }
 function offset(a){
   const x=cos(a),y=sin(a);
   return 4.4+smooth(-y,.08,.92)*(14-32*smooth(-x,-.015,.85))+smooth(y,.08,1)*3.4
 }
 // Perpendicular offset of the shoulder-fired sight line. The target stays
 // steady through each stride and the hands absorb the few pixels of recoil.
 function sight(s,a){
   const x=cos(a),y=sin(a);
   return U*(offset(a)-y*9*s.lagX+x*(4.7*s.lagY-4.5+(2.8+7*max(0,-x))*abs(x)*(1-smooth(-y,.04,.90))+2.75*y-7.2*smooth(y,.08,1)+1.9*smooth(-y,.04,.90)))
 }
 function basePose(s){
   const p=s.p,r=s.run,t=s.clock,step=p*T,flap=cos(step+.16)*r;
   const wave=(lag)=>-cos(2*step-.99-lag)*r;
   const push=wave(0),bob=wave(.6),breath=sin(t*4.9)*(1-r),press=s.brake+.47*s.brace;
   const shock=s.hit,loadMag=track(s.reload,[[0,0],[.28,1],[.68,1],[1,0]]);
   const kick=track(s.shot,[[0,.06],[.023,1],[.066,.32],[.117,0]]),
     rebound=track(s.shot,[[0,0],[.06,0],[.092,1],[.16,0]]);
   const f=unit(s.chest-.119*flap),side=normal(f),eye=unit(s.eyes+.053*flap),gun=unit(s.a),perp=normal(gun);
   const pushX=(2.2+.9*push)*r*s.mx+s.brake*.4*s.slideX+3.8*s.launch*s.mx;
   const hx=-2.5*f[0]+pushX+sin(step)*r*2.4*side[0]+s.brake*s.slideX*6;
   const hy=-32-5.3*push+1.4*breath+press*9+10*s.dash+4*loadMag+1.9*f[1]+s.brake*s.slideY*5;
   const H=[hx,hy],runLean=9.8*r+11*s.dash;
   const B=off(H,f[0]*(4-3*kick-6*shock)+s.lagX*runLean*.72+side[0]*2.1*flap,
      -19.5+2*(push-bob)+2.4*f[1]+s.lagY*runLean*.42+2*loadMag-1.7*kick);
   const head=off(B,eye[0]*(1-2*kick-2*shock)+s.lagX*(3+5*s.dash)-s.turn*eye[1]*3,
      -23.9+(bob-wave(1.22))*2.1+1.35*breath+1.9*eye[1]+2.7*loadMag+s.dash*3);
   const yaw=atan2(f[1],f[0]),roll=.083*flap+.051*s.mx*r-.081*eye[0]*kick+.08*s.turn+.23*loadMag*eye[0]-.19*shock;
   const back=smooth(-gun[1],.04,.90),front=smooth(gun[1],.08,1);
   // Weapon axis in screen space. Lift a rear-facing rifle beside the hood.
   const cross=offset(s.a);
   let base=add(off(B,0,3.6+(2.8+7*max(0,-gun[0]))*abs(gun[0])*(1-back)+1.2*breath+1.35*flap+6*loadMag-7.2*front+1.9*back),perp,cross);
   base=add(base,gun,10.1+2*flap-6*front-6.0*kick+1.35*rebound-4.5*s.dash);
   const angle=s.a-.032*gun[0]*flap-.084*gun[0]*kick+.032*gun[0]*rebound+
         (-.53*loadMag+.54*s.dash+.22*shock)*gun[0];
   const dir=unit(angle),across=normal(dir);
   const long=43.5-16.8*front+11.5*back;
   const at=(dist,lateral=0,y=0)=>off(add(add(base,dir,dist),across,lateral),0,y);
   const tip=at(long,0,-.7);
   const pack=off(B,-f[0]*19.4+side[0]*2*flap,-f[1]*12+5.2+3*wave(1.62)+1.6*kick);
   const grip=at(4.5,3.7,4.6),hold=at(long*.598,-2.8,5);
   const tug=track(s.reload,[[0,0],[.20,0],[.46,1],[.57,1],[.8,0],[1,0]]);
   const support=lerp(hold,off(H,6*side[0],-2),tug);
   return {s,B,H,head,eye,roll,yaw,gun,kick,back,front,f,side,base,dir,at,tip,long,grip,hold:support,tug,pack,flap,
     legs:[legPose(s,0,H),legPose(s,1,H)].sort((a,b)=>a.depth-b.depth)}
 }
 const {selection}=Kit;
 const nearDir=(a,n=16)=>(Math.round(a/T*n)%n+n)%n;
 const angle=v=>atan2(v[1],v[0]);
 const length=v=>hypot(v[0],v[1]);
 const rot=(x,a)=>[x[0]*cos(a)-x[1]*sin(a),x[1]*cos(a)+x[0]*sin(a)];
 const sheet={img:null,byName:new Map(),ratio:2};
 function loadParts(img,atlas){
   sheet.img=img;sheet.ratio=atlas.ratio;
   for(const part of atlas.entries)sheet.byName.set(part.key,part)
 }
 function piece(key){return sheet.byName.get(key)}
 function blit(ctx,e,x,y,a=0,sx=1,sy=1){
   ctx.save();ctx.translate(x,y);if(a)ctx.rotate(a);ctx.scale(sx/sheet.ratio,sy/sheet.ratio);
   ctx.drawImage(sheet.img,e.x,e.y,e.w,e.h,-e.px,-e.py,e.w,e.h);ctx.restore()
 }
 function icon(ctx,key,x,y,w,h){
   const e=piece(key);
   if(!e)return;
   const scale=min(w/e.w,h/e.h);
   ctx.drawImage(sheet.img,e.x,e.y,e.w,e.h,x-e.w*scale*.5,y-e.h*scale*.5,e.w*scale,e.h*scale);
   if(key==='gun_4_0'){
     const z=scale*sheet.ratio;
     blit(ctx,piece('drum_4_0'),x+(e.px-e.w*.5)*scale+65*.306*z,y+(e.py-e.h*.5)*scale+4*z,0,z,z)
   }
 }
 // A grip has two sockets. The supporting hand reaches along the barrel, while
 // the firing hand follows the receiver. All other bones are outfit-independent.
 function layout(s,outfit=selection){
   const id=outfit[5],q=basePose(id===5?{...s,shot:5,reload:0}:s),weapon=Kit.guns[id];
   if(id===5){
     q.s=s;q.gunId=id;q.outfit=outfit.slice();
     Melee.shape(q);
     q.bones=plan(q);return q
   }
   if(id===4){
     const jolt=track(s.shot,[[0,.12],[.049,1],[.123,.52],[.23,-.1],[.37,0]]);
     const lift=.116+.138*jolt;
     q.base=off(q.base,-2.4*jolt*q.dir[0],2.6-2.4*jolt);
     q.dir=unit(angle(q.dir)-q.dir[0]*lift);
   }
   const dir=q.dir,across=normal(dir),a=angle(dir),idx=nearDir(a),local=idx*T/16;
   const n=Kit.lengthAt(id,local),barrelScale=n/weapon.len;
   q.outfit=outfit.slice();q.gunId=id;q.receiver=q.base;
   q.base=add(q.base,dir,weapon.slide-weapon.kick*q.kick);
   q.long=n;q.snap=idx;q.twist=delta(local,a);
   q.at=(d,w=0,z=0)=>off(add(add(q.base,dir,d),across,w),0,z);
   q.tip=q.at(n,0,-.7);
   if(id===4){
     q.wheel=add(q.at(n*.306),rot([0,4],q.twist));
     q.wheelAngle=q.twist+(max(0,(s.fires||1)-1)+smooth(s.shot,.057,.266)+smooth(s.reload,.18,.72)*6)*PI/3
   }
   q.grip=q.at(weapon.grip,3.7,4.6);
   q.hold=lerp(q.at(weapon.hold*barrelScale,-2.8,5),off(q.H,6*q.side[0],-2),q.tug);
   q.shoulders=[-1,1].map(i=>off(q.B,q.side[0]*i*13-q.f[0]*3,q.side[1]*i*7+1.8-i*q.flap*2.2));
   q.bones=plan(q);
   return q
 }
 function plan(q){
   const {s,B,H,f,flap,side,gun:[gx,gy],pack}=q,near=f[0]>0?1:-1,out=[];
   function bone(kind,slot,i,pt,a=0,sx=1,sy=1,arm=0){
     out.push({kind,slot,i,pt,a,sx,sy,arm})
   }
   function rod(kind,slot,a,b,nominal,side=0){
     const span=add(b,a,-1),dist=length(span);
     bone(kind,slot,0,a,angle(span),clamp(dist/nominal,.49,1.34),1,side)
   }
   function leg(k){
      const {hip,k:mid,ank,toe,pitch}=k;
      rod('thigh',2,hip,mid,19);rod('shin',2,mid,ank,18);
      bone('knee',2,0,off(mid,cos(toe)*2.5,1),cos(toe)*.16);
      bone('shoe',2,nearDir(toe,8),ank,pitch*cos(toe)*.85)
   }
   function coat(){
     const a=atan2(B[0]-H[0],H[1]-B[1]);
     bone('coat',1,0,B,a,f[0]<0?-1:1,clamp((H[1]-B[1])/19.5,.85,1.2))
   }
   function head(){bone('head',0,nearDir(angle(q.eye)),q.head,q.roll)}
   function packer(){bone('bag',3,0,pack,.22*f[0]+.07*flap+.11*s.turn,.77+.23*abs(f[1]),1)}
   function arm(i){
     const shoulder=q.shoulders[(i+1)/2],hand=i===1?q.grip:q.hold;
     const d=length(add(hand,shoulder,-1)),bend=sqrt(max(1,16.8**2-d*d*.25));
     const elbow=off(lerp(shoulder,hand,.48),clamp(-f[0]*.55+i*side[0]*.74)*bend+i*side[0]*2,
                bend*(.83+.34*side[1]*i)+2.1*s.reload);
     rod('arm',1,shoulder,elbow,16,i);rod('cuff',1,elbow,hand,14,i)
   }
   function weapon(){
     bone('gun',5,q.snap,q.base,q.twist,q.bat?q.long/92:1,q.bat&&q.dir[0]<0?-1:1);
     bone('glove',1,0,q.hold,.21*gx,-1,1,-1);bone('glove',1,0,q.grip,-.24*gx,1,1,1)
   }
   for(let j=1;j>=0;j--){
     const z=j?1:-1,origin=off(B,-f[0]*11+side[0]*z*6,-9-f[1]*6);
     const flutter=T*s.clock*1.83+z*.82;
     const vec=[-s.tailX*52-f[0]*8+z*(2+abs(s.tailY)*35)+sin(flutter)*3,
       29-38*s.run-s.tailY*18+z*8-7*s.dash+sin(flutter)*6+s.brake*10];
     bone('scarf',4,j,origin,angle(vec),clamp(length(vec)/55,.23,1.26),z);
   }
   // Split coat skirt lives behind the swinging legs. Empty slots simply skip it.
   for(let j of [-1,1])bone('tail',1,0,off(H,j*6,-8),.77*s.lagX-.26*j+.15*sin(T*s.p)*j,j,1-.24*s.run);
   leg(q.legs[0]);leg(q.legs[1]);
   if(q.bat){
     if(q.behind){arm(-near);arm(near);weapon();coat();packer();head()}
     else if(q.raised){
       packer();arm(-near);coat();arm(near);weapon();head()
     }else{
       packer();arm(-near);coat();head();arm(near);weapon()
     }
   }else if(gy<-.29){arm(-near);arm(near);weapon();coat();packer();head()}
   else{
     packer();if(gy<=.88)arm(-near);
     coat();head();if(gy>.88)arm(-near);arm(near);weapon()
   }
   return out
 }
 // Every mode (fitting room, firing range and mission) samples the same atlas.
 function draw(ctx,s,x,y,scale=U,pose=null,only=-1,renderSlot=null){
   const q=pose||layout(s);
   ctx.save();ctx.translate(x,y);ctx.scale(scale,scale);
   if(q.bat&&only<0)Melee.trail(ctx,q);
   for(let b of q.bones){
     if(only>=0&&b.slot!==only)continue;
     const e=piece(b.kind+'_'+q.outfit[b.slot]+'_'+b.i);
     if(!e)continue;
     if(renderSlot)renderSlot(ctx,b,e);
     else blit(ctx,e,b.pt[0],b.pt[1],b.a,b.sx,b.sy);
     if(b.kind==='gun'&&q.wheel)blit(ctx,piece('drum_4_0'),...q.wheel,q.wheelAngle)
   }
   ctx.restore();return q
 }
 function muzzle(q,x,y,k=U){return off([x,y],q.tip[0]*k,q.tip[1]*k)}
 return {spawn,advance,layout,loadParts,sheet,draw,piece,blit,icon,fire,settled,sight,muzzle,unit,delta,U,stride}
})();
