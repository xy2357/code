// 60 Hz melee choreography. Screen Y runs down. All distances before projection
// are in the character artist's coordinate system. No baked whole-body frames.
const Melee=(()=>{
 const {sin,cos,PI,hypot,atan2,max,min,abs,floor}=Math,d=PI/180;
 const sat=u=>min(1,max(0,u)),ease=u=>sat(u)**2*(3-2*sat(u)),blend=(x,y,u)=>x+(y-x)*u;
 const add=(a,b,k=1)=>[a[0]+b[0]*k,a[1]+b[1]*k],off=(a,x,y)=>[a[0]+x,a[1]+y];
 const uv=(a,r=1)=>[r*cos(a),r*sin(a)],unit=p=>atan2(p[1],p[0]);
 const names=['横扫','反手','全垒打'],spec=[
   {length:34,hit:11,freeze:3,range:59,half:65,power:26,step:8,knock:9},
   {length:35,hit:11,freeze:3,range:59,half:72,power:32,step:10,knock:15},
   {length:58,hit:21,freeze:6,range:68,half:91,power:89,step:18,knock:88}
 ];
 const cycle=spec.reduce((n,v)=>n+v.length,0),offset=[0,34,69];
 // time, sweep, loft, weight transfer, compression, hand reach, shoulder twist,
 // hand elevation, front foot lift. Values after contact exclude the impact hold.
 const rest=[0,-64,31,0,0,22,-.06,4,0];
 const keys=[
  [rest,[4,-123,24,-.59,4,9,-.63,4,5],[7,-151,14,-.9,9,3,-.89,8,8],
   [9,-97,15,-.23,6,13,-.54,4,2],[10,-53,9,.44,4,20,-.2,1,0],
   [11,1,-3,.96,2,24,.4,-2,0],[12,42,0,1.13,3,25,.66,-4,0],
   [15,118,10,.86,8,12,1.08,-3,0],[19,138,15,.51,7,7,.89,0,0],
   [24,85,28,.14,2,19,.25,2,0],[27,21,35,.01,1,23,.08,3,0],[31,...rest.slice(1)]],
  [rest,[4,7,31,-.32,3,23,.53,3,1],[7,116,22,-.69,10,8,1.19,-3,6],
   [9,93,18,-.23,10,12,.73,-2,3],[10,52,9,.46,8,21,.32,-1,0],
   [11,0,4,1.06,3,24,-.27,0,0],[12,-40,6,1.2,0,25,-.56,3,0],
   [15,-109,12,.96,-4,16,-1.03,9,0],[19,-142,18,.61,-3,10,-1.1,11,0],
   [25,-96,32,.08,1,19,-.21,7,0],[32,...rest.slice(1)]],
  [rest,[5,-97,36,-.35,1,18,-.3,12,3],[11,-145,17,-.84,9,4,-.96,8,10],
   [16,-162,2,-1.12,13,1,-1.14,4,13],[18,-143,-4,-.68,13,5,-1.03,-1,7],
   [19,-108,-5,-.12,11,13,-.78,-4,1],[20,-60,-5,.65,8,21,-.29,-4,0],
   [21,1,7,1.31,0,26,.33,0,0],[22,48,17,1.51,-4,26,.86,5,0],
   [25,129,36,1.27,-7,12,1.32,13,0],[29,164,42,1,-5,3,1.7,15,0],
   [34,191,39,.65,0,1,1.37,11,0],[42,250,26,-.04,6,16,.18,4,0],[52,296,...rest.slice(2)]]
 ];
 function sample(kind,n){
   const k=keys[kind];let i=0;
   while(i<k.length-2&&n>k[i+1][0])i++;
   let a=k[i],b=k[i+1],prev=k[max(0,i-1)],next=k[min(k.length-1,i+2)];
   const len=b[0]-a[0],t=sat((n-a[0])/len),u=t*(1-t);
   const out=[n];
   for(let j=1;j<a.length;j++){
     const slope=(b[j]-a[j])/len;
     // Monotonic tangents stop the wrists reversing at a depth key.
     function tangent(x,y){if(x*y<=0)return 0;return 2*x*y/(x+y)}
     const m1=tangent(slope,(a[j]-prev[j])/max(.1,a[0]-prev[0]));
     const m2=tangent(slope,(next[j]-b[j])/max(.1,next[0]-b[0]));
     out[j]=blend(a[j],b[j],ease(t))+len*u*((1-t)*m1-t*m2)
   }
   return out
 }
 function at(n,loop=true){
   if(loop)n=(n%cycle+cycle)%cycle;
   if(n<0||n>=cycle)return null;
   const k=n<34?0:n<69?1:2;return {k,n:n-offset[k]}
 }
 function time(m){
   const v=spec[m.k];return m.n-min(m.miss?0:v.freeze,max(0,m.n-v.hit))
 }
 function setup(a){
   const mirror=cos(a)<-.0001?-1:1;
   return {a,mirror,ca:cos(a),sa:sin(a)}
 }
 function hand(q,n){
   const {a,mirror:m,ca,sa}=q.bat,
     [_,yaw,lift,weight,sink,reach,twist,raise,heel]=sample(q.bat.k,n);
   const strike=a+yaw*d*m,loft=lift*d;
   let shaft=[cos(strike)*cos(loft),sin(strike)*cos(loft)*.63-sin(loft)*.83];
   // Keep a visible cross-section when an overhead path points at the camera.
   if(hypot(...shaft)<.42){
     const ratio=min(1.8,.42/max(.01,hypot(...shaft)));
     shaft[0]*=ratio;shaft[1]*=ratio;
     if(hypot(...shaft)<.19)shaft[1]-=.18
   }
   const handAngle=a+m*twist*.70;
   const side=(sa>.54?1:sa<-.54?-1:0);
   const base=off(q.anchor,ca*weight*13.4+cos(handAngle)*reach+sa*2.7*m+side*1.4,
     sa*weight*7.5+sin(handAngle)*reach*.57+sink+7.9-raise);
   return {base,tip:add(base,shaft,92),shaft,weight,sink,twist,heel,raise,reach,strike,yaw}
 }
 function shape(q){
   const s=q.s,clip=s.strike||null,kind=clip?.k??0;
   const a=clip?.a??s.a,n=clip?time(clip):0;
   q.bat={...setup(a),k:kind,n,active:!!clip,age:clip?clip.n-spec[kind].hit:-50};
   const {ca,sa,mirror:m}=q.bat;
   q.anchor=[q.B[0],q.B[1]];
   const p=hand(q,n),{base,tip,weight:w,sink,twist,heel,shaft}=p;
   const load=sat(-w),finish=sat(w),r=1-s.run;
   const fwd=[ca,sa*.65],swivel=m*twist;
   q.H=off(q.H,ca*w*7.2,sink*.79+sa*w*4.8);
   q.B=off(q.B,ca*w*13.4,sink+sa*w*7.5);
   q.head=off(q.head,ca*w*11.8+sa*swivel*2.1,sink*.92+sa*w*6.9+abs(twist)*1.6);
   q.roll+=m*(-.12*load+.115*finish+.069*twist);
   q.f=uv(s.chest+swivel*.66);q.side=[-q.f[1],q.f[0]];
   q.eye=uv(s.eyes+swivel*.18);q.gun=uv(a);
   q.pack=off(q.B,-q.f[0]*17.8,-q.f[1]*12+5+1.6*s.run*sin(s.p*2*PI));
   q.shoulders=[-1,1].map(i=>off(q.B,q.side[0]*i*12.5-q.f[0]*2,q.side[1]*i*7+3.5+twist*i*1.8));
   q.flap+=twist*.51;
   // One foot plants, rear heel pivots. Moving legs retain the ordinary stride.
   for(const l of q.legs){
     const lead=l.side===-m,side=lead?1:-1;
     const lift=r*(lead?heel:finish*5);
     const step=r*(lead?6.2+finish*3.5-load*2:-7-finish*1.7);
     const shift=step+(m<0?r*side*16:0);
     const pt=off(l.ank,ca*shift,sa*.66*shift-lift-l.side*ca*4.3*r);
     const hip=off(l.hip,ca*w*7.2,sink*.79+sa*w*4.8);
     const flex=(lead?1:-1)*(3.8+sink*.26)*r;
     let kn=off(l.k,(pt[0]-l.ank[0]+hip[0]-l.hip[0])*.52+ca*flex,
                (pt[1]-l.ank[1]+hip[1]-l.hip[1])*.54+sa*flex*.67-2*load);
     l.ank=pt;l.hip=hip;l.k=kn;l.toe+=swivel*.25*r;
     l.pitch+=lead?-.23*load*r:.61*finish*r;l.depth=pt[1]+lift
   }
   q.legs.sort((a,b)=>a.depth-b.depth);
   q.base=q.receiver=base;q.tip=tip;q.twist=unit(shaft);q.dir=uv(q.twist);
   q.long=hypot(...shaft)*92;q.snap=0;
   q.at=(k,x=0,z=0)=>off(add(base,q.dir,k),-q.dir[1]*x,q.dir[0]*x+z);
   q.grip=q.at(-5.5);q.hold=q.at(5.5);
   q.behind=sa<-.5&&sin(p.strike)<.16;
   q.raised=!q.behind&&shaft[1]<-.08&&shaft[0]*ca<.39&&abs(sa)<.74;
   q.bat.point=p
 }
 function path(c,pts,fill,edge,w){
   c.beginPath();for(const p of pts)c.lineTo(...p);c.closePath();
   if(fill){c.fillStyle=fill;c.fill()}
   if(edge){c.strokeStyle=edge;c.lineWidth=w;c.stroke()}
 }
 function trail(c,q){
   const {active,k,n}=q.bat;if(!active)return;
   const h=spec[k].hit,dt=n-h,big=k===2;
   if(dt< -3||dt>9)return;
   c.save();c.lineJoin='round';c.lineCap='round';
   c.globalAlpha*=min(1,sat((dt+3)*.77),sat((9-dt)*.25));
   const t1=min(n,h+4),t0=max(h-3.3,n-(big?6.5:4.55));
   const ribbon=(lo,hi,from,to,col,edge,width=0)=>{
     let A=[],B=[];
     for(let i=0;i<=23;i++){
       const p=i/23,t=blend(t0,t1,blend(from,to,p)),m=hand(q,t);
       const r=blend(hi,lo,p**.83);
       A.push(add(m.base,m.shaft,r));B.push(add(m.base,m.shaft,hi))
     }
     path(c,A.concat(B.reverse()),col,edge,width)
   };
   ribbon(31,97,0,1,big?'#ff4120':'#ffa613','#241531',1.9);
   ribbon(43,92,.04,1,big?'#ff9e07':'#ffcf18');
   ribbon(63,88,.11,1,'#fff7be');ribbon(42,56,.35,1,'#fffddd');
   ribbon(92,96,.12,.68,'#fff6ac');
   ribbon(101,104,.16,.76,'#fffdea');
   ribbon(108,110,.32,.55,'#1a2333');
   if(big){ribbon(111,115,.21,.84,'#ff581f');ribbon(117,119,.5,.75,'#fff8c8')}
   c.restore()
 }
 function impact(c,x,y,age,k=0,r=1,a=0){
   if(age<0||age>23)return;
   const big=k===2,ink='#101328',sun='#ffcd08',paper='#fffbd7';
   c.save();c.translate(x,y);c.scale(r,r);c.rotate(a);c.lineJoin='round';
   const grow=1-(1-sat((age+1)/5))**3,spread=(big?1.37:1);
   if(age<13){
     const f=sat((13-age)/10),s=(16+14*grow)*f*spread;
     c.save();c.rotate(.07*k+.012*age);
     const points=[];
     for(let i=0;i<22;i++){
       let t=i*PI/11,l=s*(i%2?.32:i%6===0?1.26:.78+.25*sin(i*4));
       points.push([l*cos(t),l*sin(t)*.94])
     }
     path(c,points,big?'#ff4221':sun,ink,2.15*f);
     c.scale(.79,.78);path(c,points,big?sun:paper);
     c.scale(.68,.73);path(c,points,'#fffef3');
     c.restore()
   }
   const out=1-(1-sat(age/25))**2;
   for(let i=0;i<16;i++){
     let b=i*2.4+k*.43,l=(18+(38+23*sin(i*9))*out)*spread,w=sat((21-age-i%4)/12);
     if(w<=0)continue;
     c.save();c.rotate(b);c.translate(l,0);c.scale(w*spread,w*spread);
     if(i%3)path(c,[[0,0],[7,-1.8],[15+i%4*2,.4],[8,1.7]],i%2?paper:sun,ink,.86);
     else path(c,[[0,0],[1,-3],[6,-1],[3,2]],i%2?'#ff5022':ink,ink,.7);
     c.restore()
   }
   c.restore()
 }
 function cue(k,phase){
   if(!sound||!audio)return;
   const hit=phase==='hit',duration=hit?(k===2?.42:.24):.158;
   let at=audio.currentTime,b=audio.createBuffer(1,Math.ceil(duration*audio.sampleRate),audio.sampleRate),f=b.getChannelData(0);
   for(let i=0;i<f.length;i++){
     const u=i/f.length,env=hit?Math.exp(-u*10):sin(u*PI)**2;
     f[i]=(Math.random()*2-1)*env*(hit?.52:.16)
   }
   let s=audio.createBufferSource(),filter=audio.createBiquadFilter();
   filter.type=hit?'lowpass':'bandpass';filter.frequency.value=hit?5400:550;
   filter.frequency.exponentialRampToValueAtTime(hit?180:2400,at+duration*.85);
   s.buffer=b;s.connect(filter);filter.connect(audio.destination);s.start();
   if(hit){beep(k===2?154:205,duration,.28,'sine',k===2?28:49);beep(730+120*k,.14,.064,'triangle',414)}
 }
 return {shape,spec,names,at,time,cycle,offset,impact,trail,cue}
})();
