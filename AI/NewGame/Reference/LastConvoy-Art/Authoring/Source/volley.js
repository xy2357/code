// The same timed projectile and impact are drawn in the large preview and in combat.
const Volley=(()=>{
 const {PI,cos,sin,min,max,pow,atan2,hypot}=Math, tau=2*PI;
 const ink='#0e142a',gold='#ffca05',paper='#fffdd7',flame='#ff5811',red='#c62224';
 const sat=a=>min(1,max(0,a)),out=u=>1-(1-sat(u))**3;
 const hash=i=>{let a=sin(i*432.753+12.4)*3567.341;return a-Math.floor(a)};
 function pen(c,col,edge,w){
   if(col){c.fillStyle=col;c.fill()}
   if(edge&&w){c.strokeStyle=edge;c.lineWidth=w;c.stroke()}
 }
 function oval(c,x,y,w,h,col,edge,l){
   c.beginPath();c.ellipse(x,y,w,h,0,0,tau);pen(c,col,edge,l)
 }
 function path(c,pts,col,edge,w){
   c.beginPath();for(const p of pts)c.lineTo(...p);c.closePath();pen(c,col,edge,w)
 }
 function line(c,x,y,u,v,w,col){
   c.strokeStyle=col;c.lineWidth=w;c.beginPath();c.moveTo(x,y);c.lineTo(u,v);c.stroke()
 }
 function star(c,num,r,k,col,edge,w,seed,dy=1){
   const pts=[];
   for(let j=0;j<num*2;j++){
     const b=PI*(j+.23*hash(j+seed))/num,t=r*(j%2?k:.58+.55*hash(j*3+seed));
     pts.push([t*cos(b),t*dy*sin(b)])
   }
   path(c,pts,col,edge,w)
 }
 function aim(c,x,y,r,p,aspect=1){
   c.save();c.translate(x,y);c.scale(r/100,aspect*r/100);c.rotate(.28*p);
   const a=100-14*sat(1-p);
   oval(c,0,0,a,a,'#ff941027','#93381887',2.6);
   c.setLineDash([9,6]);oval(c,0,0,a-1,a-1,0,'#fff1a4',1.65);c.setLineDash([]);
   for(let i=0;i<4;i++){
     c.rotate(PI/2);
     path(c,[[a+6,-8],[a-10,0],[a+6,8]],gold,ink,2.7);
     line(c,3,0,9,0,2.5,paper)
   }
   c.restore()
 }
 function muzzle(c,x,y,a,k,t){
   if(t<0||t>.26)return;
   c.save();c.translate(x,y);c.rotate(a);c.scale(k,k);c.lineJoin='round';
   if(t<.106){
     const r=(1+.22*sin(t*67))*sat((.106-t)*16);
     c.save();c.scale(r,r);
     path(c,[[-2,-3],[5,-5],[2,-15],[13,-7],[21,-10],[18,-4],[34,-1],[17,3],[20,9],[10,6],[5,13],[5,4],[-2,3]],flame,ink,1.6);
     path(c,[[0,0],[7,-3],[5,-10],[13,-4],[24,-1],[12,3],[10,7],[6,3]],gold);
     path(c,[[0,0],[11,-3],[21,0],[9,2]],paper);
     c.restore()
   }
   for(let i=0;i<7;i++){
     const b=(i-3)*.31-.1, l=out(t/.38)*(20+hash(i)*24),u=cos(b)*l,v=sin(b)*l;
     c.globalAlpha=sat(1-t*4.9);
     line(c,u,v,u+cos(b)*5,v+sin(b)*5,1.25,i%2?gold:paper)
   }
   if(t>.036){
     const u=(t-.036)/.225;c.globalAlpha=.84*(1-u);
     for(let i=0;i<4;i++){
       const a=4.7+4*u,r=(5+u*8)*(i%2?1:.67);
       oval(c,5+i*4+u*12,(i%2?-a:a)*(.68+.57*u),r*.66,r*.57,i%2?'#fff2d1':'#c1b8b1',ink,.75)
     }
   }
   c.restore()
 }
 function shell(c,e,p,k=1){
   if(p<0||p>=1)return;
   const {x,y,u,v}=e,dx=u-x,dy=v-y,r=e.height??min(115*k,20*k+.26*hypot(dx,dy));
   const pos=t=>[x+dx*t,y+dy*t-4*r*t*(1-t)],at=pos(p);
   c.save();c.lineJoin='round';c.lineCap='round';
   oval(c,at[0],y+dy*p+(e.foot??17*k)*(1-p),k*(3+2*p),k*(1.35+p),'#15182d88');
   for(let i=0;i<16;i++){
     let b=p-.027*i;if(b<.014)break;
     const [ax,ay]=pos(b),[bx,by]=pos(max(0,b-.029)),z=1-i/16;
     c.globalAlpha=z*.96;
     if(i<9){
       line(c,ax,ay,bx,by,k*(1.3+3.4*z),flame);
       line(c,ax,ay,bx,by,k*2.6*z,i<5?paper:gold)
     }else if(i%2)oval(c,bx,by,k*1.75,k*1.75,paper)
   }
   c.globalAlpha=1;c.translate(...at);c.rotate(atan2(dy-4*r*(1-2*p),dx));c.scale(k,k);
   path(c,[[-6,-2.7],[-2,-4.2],[2,-4.2],[5,-2],[5,2],[2,4.2],[-2,4.2],[-6,2.7]],flame,ink,1.65);
   path(c,[[1,-3.7],[3,-3.4],[5,-1],[5,1],[3,3.4],[1,3.7]],gold);
   line(c,-4,-2.7,-4,2.7,1.7,ink);line(c,-2,-1.6,2,-1.6,1.35,paper);
   c.restore()
 }
 function ash(c,x,y,age,r,seed=0){
   if(age<0||age>1.84)return;
   c.save();c.translate(x,y);c.scale(r/100,r/100);c.globalAlpha=.56*sat(2-age);
   oval(c,0,0,61,20,'#211728a0');
   star(c,18,69,.44,'#171424bf',null,0,seed,.39);
   for(let j=0;j<18;j++){
     let a=j*2.4,r=56+hash(seed+j)*43;
     oval(c,cos(a)*r,sin(a)*r*.39,1.5+j%3,1+j%2,j%3?ink:'#a82919')
   }
   c.restore()
 }
 function boom(c,x,y,t,r,seed=0){
   if(t<0||t>=.8)return;
   const age=t/.8,q=out(t/.36),heat=sat((.4-t)*4.7),smoke=sat((.71-t)*2.6);
   c.save();c.translate(x,y);c.scale(r/100,r/100);c.lineJoin='round';c.lineCap='round';
   if(t<.36){
     c.save();c.globalAlpha=sat((.36-t)*4);
     let w=28+84*out(t/.38);
     oval(c,0,1,w,w*.52,'#ff99202b','#ff9124',6);
     oval(c,0,1,w+1,w*.52+1,0,paper,3);
     c.restore()
   }
   // Ejecta silhouette behind the rising cloud.
   for(let j=0;j<13;j++){
     const h=hash(j+seed+1),a=3.37+j*.224+hash(j+32)*.13,
       L=(86+51*h)*q,tail=(.23+.76*out((t-.13)/.36))*L,d=(6+h*5)*(1-age);
     c.save();c.rotate(a);c.globalAlpha=sat((.47-t)*3.7);
     path(c,[[tail,-d],[L,0],[tail,d]],j%3?ink:'#ff7119');
     if(t<.29)path(c,[[tail,-d*.55],[L*.94,0],[tail,d*.6]],gold);
     c.restore()
   }
   // Each smoke lobe has its own drift, shadow, rim light and screen-tone flecks.
   if(t>.025)for(let j=0;j<10;j++){
     let h=hash(j+seed*5),a=PI*(1.02+j*.109),m=out((t-.024)/.53),
      px=cos(a)*(38+56*h)*m+8*age,py=sin(a)*(34+51*h)*m-(22+54*h)*age-6,
      s=(13+16*hash(j+33))*(.44+.69*m)*smoke*(j%2?.92:1.02);
     if(s<.45)continue;
     c.save();c.translate(px,py);c.scale(s/20,s/20);
     c.rotate(.52*sin(3*a)+.38*age);
     c.globalAlpha=.93*sat((.65-t)*3.7);
     c.beginPath();c.moveTo(-15,10);c.bezierCurveTo(-26,1,-20,-14,-12,-15);c.bezierCurveTo(-4,-28,13,-21,14,-14);
     c.bezierCurveTo(25,-11,26,8,14,11);c.bezierCurveTo(12,20,-8,25,-15,10);c.closePath();
     pen(c,'#21203a',ink,2.9);
     oval(c,-1,-4,16.7,13.3,t<.18?'#b04333':'#48485b');
     path(c,[[-18,-7],[-11,-16],[-4,-18],[6,-15],[-5,-13],[-14,-6]],t<.24?'#ff9b49':'#777181');
     for(let a=0;a<3;a++)for(let b=0;b<3-a;b++)oval(c,5+b*4+a*2,1+a*4,1.42-a*.21,1.42-a*.21,'#21203a');
     if(heat>.16)oval(c,2,8,14*heat,11*heat,t<.18?flame:'#ac312a');
     if(t<.54){
       const L=clamp((.54-t)*4.1,0,1);
       path(c,[[-12*L,10],[-5*L,8],[1,1-7*L],[3*L,7],[10*L,6],[4*L,13],[-4*L,15]],flame);
       oval(c,-2,11,4*L,2*L,gold)
     }
     c.restore()
   }
   if(heat>0){
     c.save();c.translate(0,-15-29*q);c.scale((.45+.62*out(t/.17))*heat,(.43+.85*q)*heat);
     star(c,15,95,.46,red,ink,3.7,seed+22,.81);
     star(c,15,90,.44,flame,null,0,seed+22,.79);
     // Unequal scallops keep the burst legible at the farm's native resolution.
     for(let i=0;i<9;i++){
       let a=tau*i/9,rad=22+6*hash(i+seed);
       oval(c,cos(a)*42,sin(a)*28,rad,rad,i%3?'#ff8512':flame)
     }
     star(c,13,76,.41,gold,null,0,seed+8,.87);
     oval(c,0,0,37,34,gold);
     for(let i=0;i<7;i++){let a=tau*i/7;oval(c,cos(a)*33,sin(a)*23,17,17,gold)}
     c.translate(0,3+4*q);
     let f=1.29-1.02*sat(t/.29);
     star(c,10,53*f,.32,paper,null,0,seed+5,1.09);
     oval(c,0,0,24*f,23*f,paper);c.restore()
   }
   if(t>.19&&t<.59){
     for(let j=0;j<8;j++){
       const f=sat((t-.19)/.4),a=j*2.4,l=(9+12*hash(j))*(1-f);
       c.save();c.translate(cos(a)*(28+53*f),-26+sin(a)*24-42*f);
       c.rotate(.54*cos(a));star(c,6,l,.31,gold,flame,2,seed+j,1.43);c.restore()
     }
   }
   for(let i=0;i<26;i++){
     const h=hash(seed*23+i),a=i*2.399+seed*.207,v=.38+.4*hash(i+37);
     if(t>v)continue;
     const f=t/v,w=(2.8+3.8*h)*(1-f),u=cos(a)*(68+87*h)*out(f),b=sin(a)*(53+57*h)*out(f)-4*(58+47*h)*f*(1-f);
     c.save();c.translate(u,b);c.rotate(12*f+a);
     if(i%3===0){
       path(c,[[-w,0],[0,-w],[w*.53,-w],[w,w*.41],[0,w]],ink);
       line(c,0,-w*.81,w*.45,-w*.81,1,flame)
     }else{
       path(c,[[-w*2.1,0],[0,-w*.57],[w*1.1,0],[0,w*.57]],gold,flame,w*.48);
       oval(c,0,0,w*.64,w*.36,paper)
     }
     c.restore()
   }
   c.restore()
 }
 function report(explosion=false){
   if(!sound||!audio)return;
   const len=explosion?.63:.19,clk=audio.currentTime;
   beep(explosion?123:185,len,explosion?.27:.18,'sine',explosion?26:52);
   const buf=audio.createBuffer(1,Math.ceil(audio.sampleRate*len),audio.sampleRate);
   const data=buf.getChannelData(0);
   for(let i=0;i<data.length;i++)data[i]=(Math.random()*2-1)*Math.exp(-5*i/data.length);
   const n=audio.createBufferSource(),b=audio.createBiquadFilter(),a=audio.createGain();
   n.buffer=buf;b.type='lowpass';b.frequency.value=explosion?2850:1300;b.frequency.exponentialRampToValueAtTime(94,clk+len);
   a.gain.value=.45;n.connect(b);b.connect(a);a.connect(audio.destination);n.start(clk)
 }
 return {shell,boom,ash,aim,muzzle,report}
})();
