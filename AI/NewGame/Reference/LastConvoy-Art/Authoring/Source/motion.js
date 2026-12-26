/* Original, joint-driven 2D cel animation. Every pose is drawn from paths, independent
   of the concept sheet. Local origin is the ground halfway between the feet. */
const Motion=(()=>{
 const {PI,sin,cos,abs,floor,max,min,sqrt,hypot,atan2}=Math, T=2*PI;
 const black='#0b1123',snow='#fff2cc',yellow='#ffcb0c',orange='#ff8423',red='#ff4325',
       steel='#386575',teal='#0c4559',navy='#162738',denim='#24506a',shade='#10192d',mid='#754b37';
 const mix=(a,b,t)=>a+(b-a)*t, sat=x=>max(0,min(1,x)),fract=x=>x-floor(x);
 function ease(t,a=0,b=1){let k=sat((t-a)/(b-a));return k*k*(3-2*k)}
 function keys(u,arr){
   let j=0;while(j<arr.length-2&&arr[j+1][0]<u)j++;
   let a=arr[j],b=arr[j+1],q=ease(u,a[0],b[0]);
   return a.slice(1).map((v,i)=>mix(v,b[i+1],q))
 }
 const scale=[.397,.33,.345,.255,.84],stride=[55,25,22,33,52],cycle=stride.map((v,i)=>v/[121,22.5,22.5,61,42][i]);
 let c;
 const paths=new Map();
 function put(x,y,a=0,s=1,t=s){c.save();c.translate(x,y);if(a)c.rotate(a);if(s!==1||t!==1)c.scale(s,t)}
 function pop(){c.restore()}
 function fill(p,f,w,outline){
   if(f){c.fillStyle=f;c.fill(p)}
   if(w){c.strokeStyle=outline;c.lineWidth=w;c.stroke(p)}
 }
 function D(s,f,w=0,outline=black){
   let path=paths.get(s);if(!path){path=new Path2D(s);paths.set(s,path)}
   fill(path,f,w,outline)
 }
 function P(f,ps,w=0,outline=black){
   let path=new Path2D();for(let i=0;i<ps.length;i+=2)path.lineTo(ps[i],ps[i+1]);path.closePath();
   fill(path,f,w,outline)
 }
 function O(x,y,a,b,f,w=0,edge=black,rot=0){
   let path=new Path2D();path.ellipse(x,y,a,b,rot,0,T);fill(path,f,w,edge)
 }
 function R(x,y,w,h,r,f,b=0,edge=black){
   let p=new Path2D();p.roundRect(x,y,w,h,r);fill(p,f,b,edge)
 }
 function line(col,w,...ps){
   c.beginPath();for(let i=0;i<ps.length;i+=2)c.lineTo(ps[i],ps[i+1]);c.lineWidth=w;c.strokeStyle=col;c.stroke()
 }
 function dotshade(x,y,rows,colors=black){
   for(let j=0;j<rows;j++)for(let i=0;i<rows-j;i++)O(x+i*3+j*1.4,y+j*2.7,1-j*.12,1-j*.12,colors)
 }
 // A two-link chain with a chosen elbow or knee bend, plus a small reach allowance.
 function joint(x,y,X,Y,a,b,side){
   const dx=X-x,dy=Y-y,d=max(.01,hypot(dx,dy)),l=max(0,min(d,(a*a-b*b+d*d)/(2*d))),r=sqrt(max(0,a*a-l*l))*side;
   return [x+(dx*l+dy*r)/d,y+(dy*l-dx*r)/d]
 }
 function segment(x,y,X,Y,r,s,col,light,edge=3,strap=null){
   let len=hypot(X-x,Y-y);
   put(x,y,atan2(Y-y,X-x));
   let p=new Path2D();p.moveTo(0,-r);p.lineTo(len,-s);p.arc(len,0,s,-PI/2,PI/2);p.lineTo(0,r);p.arc(0,0,r,PI/2,1.5*PI);
   p.closePath();fill(p,col,edge,black);
   if(light)P(light,[-r*.65,-.1*r,0,-r*.78,len*.88,-s*.72,len*.38,-.12*s,len*.52,-s*.42,0,-r*.33]);
   if(strap){let v=len*.67;P(strap,[v-2,-s,v+2,-s,v+1,s,v-3,s],1)}
   pop()
 }

 // Uniform Hermite spans with shape-preserving slopes. Tangents continue across
 // intermediate poses, stop at an extremum and wrap around the cycle boundary.
 function curve(t,pts,loop=false){
   if(loop)t=fract(t);
   let end=pts.length-1,j=0;
   while(j<end-1&&t>pts[j+1][0])j++;
   const a=pts[j],b=pts[j+1],dt=b[0]-a[0],k=sat((t-a[0])/dt),l=1-k;
   function tangent(i,ch){
     if(!loop&&(i===0||i===end))return 0;
     let p=pts[i],q=pts[i?i-1:end-1],r=pts[i===end?1:i+1];
     let d=(p[ch]-q[ch])/(p[0]-q[0]+(i===0?1:0)),e=(r[ch]-p[ch])/(r[0]-p[0]+(i===end?1:0));
     return d*e>0?2*d*e/(d+e):0
   }
   return a.slice(1).map((v,n)=>v*l*l*(1+2*k)+b[n+1]*k*k*(1+2*l)+dt*k*l*(l*tangent(j,n+1)-k*tangent(j+1,n+1)))
 }
 const wave=(p,pts)=>curve(p,pts,true),step=(p,pts)=>curve(p,pts)[0];
 // Contact, compression, drive, toe-off, recovery and reach. The root advances
 // at constant velocity during stance. The two limp durations are unequal.
 const support=[
   [[0,.32],[.5,.32]],[[0,.70],[.61,.48]],[[0,.54],[.49,.58]],[],[[0,.62],[.5,.64]]
 ];
 function gait(id,p,near){
   const [offset,duty]=support[id][near?0:1],u=fract(p-offset),speed=stride[id]/scale[id];
   const R=speed*duty/2;
   if(u<duty){
     const q=u/duty;
     return [R-u*speed,0,-.18*(1-ease(q,0,.17))+(id===0?.76:.44)*ease(q,.73,1)]
   }
   let f=(u-duty)/(1-duty),height=id===0?12:id===1?(near?5:16):id===4?11:15;
   let [x,y,a]=curve(f,[[0,-R,0,id===0?.76:.44],[.14,-R-(id===0?16:7),-.51*height,1.04],[.32,-R*(id===0?1.42:.9),-height,1.2],[.56,-3,-height*.89,.54],[.76,R*.9,-height*.47,-.14],[.88,R+3,-height*.23,-.36],[1,R,0,-.18]]);
   return [x,y,a]
 }
 function boot(x,y,a,near,hero,heavy){
   let z=heavy?1.17:1;
   const corner=a>0?14:-8;
   // Roll about heel or toe instead of rotating the sole through the floor.
   const offset=corner*z*(1-cos(a))+5*z*sin(a);
   put(x+offset,y-z*(6*cos(a)+corner*sin(a)),a,z);
   D('M-7 -9 L4 -9 6 -4 Q14 -4 16 1 L14 5 -8 5 -10 1Z',!near?'#28243b':hero?'#593f3f':'#8f5241',2.8);
   D('M-9 1 L-2 2 5 1 16 1 14 6 -8 6Z',black,1);
   D('M-6 -5 L3 -7 6 -4 -6 -2Z',near?'#b58360':'#59443a');
   D('M8 -2 L12 -1 13 0 7 0Z',near?'#e1b17b':'#83634b');
   line('#786257',1.2,-5,3,-3,4,0,3,2,4,4,3,6,4);pop()
 }
 function footAt(id,s,near){
   const dir=near?1:-1;
   let [u,v,a]=gait(id,s.p,near),stand=near?(id===4?-16:-12):(id===4?15:10);
   const run=s.run,drive=s.along,depth=s.depth,sep=dir*(1-abs(drive))*7;
   let x=mix(stand,drive*u-sep,run);
   let y=(near?0:-3)+run*(v+u*depth*.83);
   a*=run*(drive<-.3?-.58:1);
   if(s.dash){x=mix(x,near?-32:19,s.dash);y-=s.dash*(near?12:4);a+=s.dash*(near?.75:-.35)}
   if(s.brace){x-=dir*(id===4?5:4)*s.brace}
   if(s.down){x+=dir*11*s.down;y-=near?0:s.down*8;a+=s.down*(near?-.6:1)}
   return [x,y,a]
 }
 function leg(id,s,H,K,near){
   let hero=id===0,heavy=id===4,hay=id===2,dir=near?1:-1,co=heavy?10:6.9;
   let [x,y,a]=footAt(id,s,near);
   const z=heavy?1.17:1,rx=(a>0?14:-8)*z*(1-cos(a))+5*z*sin(a),dy=z*(6*cos(a)+(a>0?14:-8)*sin(a));
   let hx=H-dir*5+dir*s.run*cos(T*s.p)*3.3,hy=K-(near?0:2),ankle=y-dy;
   let [kx,ky]=joint(hx,hy,x+rx,ankle,heavy?18:18.5,18,1);
   // Keep the knee leading through the passing pose, even with foreshortening.
   if(ky>-co-2){kx+=.42*(ky+co+2);ky=-co-2}
   let bias=s.run*(1-abs(s.along));
   kx=mix(kx,hx-dir*7,bias*.8);ky+=s.depth*bias*3;
   let col=near?(hero?teal:heavy?'#533948':hay?'#775137':denim):shade;
   segment(hx,hy,kx,ky,co+1,co,col,near?(heavy?'#966354':hay?'#e6a847':steel):'#2e4053');
   segment(kx,ky,x+rx,ankle,co,co-1,col,near?(hero?'#2c8392':heavy?'#a46845':'#42687a'):navy,3.1,hero?(near?snow:'#9daeae'):null);
   if(near&&!hero)P(hay?'#fbcd78':'#b8a25e',[kx-4,ky-2,kx+1,ky-5,kx+2,ky-2,kx+6,ky-4,kx+4,ky+2,kx-1,ky+3],1.4);
   if(hero&&near)O(kx+2,ky-1,4.1,3.3,'#23667d',1.7);
   boot(x,y,a,near,hero,heavy)
 }
 // Two streamers propagate the neck's vertical movement at different rates.
 function ribbons(x,y,s){
   const drive=max(s.run,s.dash),drag=s.lag||0,f=T*s.t;
   for(let j=0;j<2;j++){
     let a=[],b=[],len=(j?43:53)*(.69+.31*drive);
     for(let i=0;i<=19;i++){
       let u=i/19,r=u*len,trail=sin(T*(s.p*2-u*.64)-.9)*s.run;
       let osc=f-u*4+j*.81;
       let X=x-r+u*1.25*cos(osc)+drag*u*u*12;
       let Y=y+u*(j?6:-8)-u*(j?8:18)*drive+u*u*22*(1-drive)+u*(7.3*sin(osc)+3.3*trail)-u*drag*9-9*s.dash*u;
       let w=(j?3.8:4.6)*(.7+.38*u);
       a.push([X,Y-w]);b.unshift([X,Y+w])
     }
     const [ex,ey]=a.at(-1),[fx,fy]=b[0];
     P(j?'#f7a708':yellow,[...a.flat(),ex-4,ey-3,ex+2,ey+4,fx-4,fy+1,...b.flat()],2.6);
     P(j?yellow:'#fff28d',[...a.slice(3,18).flat(),a[17][0]+2,a[17][1]+2,...a.slice(3,16).reverse().map(([x,y])=>[x,y+1.5]).flat()]);
     for(let k=9;k<14;k++)O(a[k][0],a[k][1]+3,1,1,'#b46010')
   }
 }

 function visor(x,y,angle,blink){
   put(x,y,angle);
   D('M-25 -5 Q-23 -22 -5 -24 Q10 -28 25 -12 L30 -5 24 11 11 21 -9 22 -25 12 -29 3Z',yellow,4.2);
   D('M-26 4 L-19 8 -13 3 -13 7 1 -1 -5 16 8 20 -7 20 -24 11Z','#ed8a04');
   D('M-19 -12 Q-7 -26 9 -20 L19 -14 7 -17 -4 -16 -2 -18Z','#fff693');
   D('M-9 12 L13 -7 Q19 -12 23 -7 L27 -4 21 9 9 18 -6 18Z',black,2.2);
   D('M-4 10 L15 -6 21 -6 14 -4Z','#285068');
   for(let i of [0,1]){
     let x=3+i*10;P(snow,[x+3,blink?9:0,x+8,blink?9:-.4,x+4,11,x,11])
   }
   put(-18,-4,-.68);dotshade(0,0,4,'#a05c13');pop();
   pop()
 }
 function rifle(x,y,angle,re,mag){
   put(x,y,angle);
   D('M3 -6 L32 -7 37 -4 36 6 10 6 7 12 -1 10 1 2 -4 0 -4 -5Z',teal,3);
   if(mag<1){put(20,4+mag*13,-.05+mag*.24);
   D('M-4 0 L6 0 5 14 -6 14Z',yellow,2.6);
   for(let i of [4,7,10])line(black,1.25,-3,i,3,i);
   pop()}
   R(32-re*2,-5,11,9,2,'#637486',2.6);O(42-re*2,-.6,2.1,4,black);
   R(0,-8,30,11,2,yellow,2.8);
   P('#fff4a2',[2,-6,26,-6,12,-4,1,-5]);
   R(3,-4,10,4,1,black);line(steel,1.3,5,-3,10,-3);
   for(let i of [18,23])P(black,[i,-5,i+2.8,-5,i,0,i-3,0]);
   R(1,5,9,8,3,navy,2.6);pop()
 }
 function hand(x,y,a){
   put(x,y,a);
   R(-6,-5,12,11,3,'#22334b',2.7);
   line(steel,1.8,-3,-2,2,-2);line(black,1.2,-1,1,5,1);
   O(-3,-5,3.5,2.8,'#385269',1.5);pop()
 }

 const runOrbit=[[0,-3,-32,.24],[.21,-6,-25,.39],[.38,-6,-28,.35],[.63,-3,-35,.26],[.77,-1,-36,.19],[.94,-2,-34,.21],[1,-3,-32,.24]];
 // The curve repeats twice per stride. Impact arrives at the pelvis before the
 // sternum, hood, pack and scarf. Recoil is measured in the weapon's own axes.
 function dimensions(s){
   let {p,t,run,aim,kick,reload,dash}=s;
   let body=wave(2*p,runOrbit),chest=wave(2*p-.083,runOrbit),neck=wave(2*p-.173,runOrbit);
   const turn=cos(T*p+.3)*run,dir=s.along,fall=s.down||0,
    breath=sin(t*T)*(1-run),bob=sin((t-.14)*T)*(1-run),brake=s.brake||0,lean=s.lean||0;
   let [pack,tilt,mag,tug]=curve(reload,[[0,0,0,0,0],[.12,.28,.15,0,0],[.25,.86,-.51,0,0],[.39,1,-.63,1,.72],[.5,1,-.61,1,1],[.64,.94,-.54,.96,.86],[.71,.83,-.63,0,0],[.79,.72,-.72,0,.05],[.92,.16,.08,0,0],[1,0,0,0,0]]);
   let recoil=s.rebound||0,shock=s.hit||0;
   let tr=mix(.13,chest[2]*dir,run)+.35*dash-.11*turn-.11*kick+.17*pack-.28*shock-.18*brake+lean*.11;
   let X=mix(-3,body[0],run)-dash*4+brake*4-5*fall;
   let Y=mix(-31+2*breath,body[1],run)+dash*10+7*brake+pack*4+fall*16;
   let shoulder=X+21*sin(tr)+.85+turn*2-2*kick-3*shock;
   let sY=Y-20*cos(tr)+.64*(chest[1]-body[1])*run+2*pack;
   let a=mix(aim*(1-sat(pack*4))+tilt-kick*.24+recoil*.075+turn*.045+run*.039*cos(T*(2*p-.1))+shock*.18+.045*bob,.43,dash);
   let reach=6+3.2*turn+3*pack-6*kick+recoil*1.8;
   let gx=shoulder+reach*cos(a)+1.4+max(0,-sin(a)-.47)*14;
   let gy=sY+7+3*pack+reach*sin(a)-max(0,-sin(a)-.5)*16-1.85*run*sin(2*T*p-.25);
   let hx=X+4+31*sin(tr*.88)+turn*.85-1.4*shock;
   let hy=Y-42+(neck[1]-body[1])*.68*run+2*pack+5*dash+3*brake+1.2*bob;
   const head=aim*.24-.06*kick+.22*pack+.24*dash+.1*breath+.073*turn-.13*shock+.064*sin(T*(2*p-.3))*run;
   return {X,Y,shoulder,sY,a,gx,gy,mag,pack,tug,tr,hx,hy,head,turn}
 }
 function barrel(s){
   let {gx,gy,a}=dimensions(s);
   return [(gx+(42-s.kick*2)*cos(a))*scale[0],(gy+(42-s.kick*2)*sin(a))*scale[0]]
 }
 function hero(s){
   const {X,Y,shoulder:x,sY:y,a,gx,gy,mag,pack,tug,tr,hx,hy,head,turn}=dimensions(s);
   const {run,p,t,kick}=s,load=mag>.98,blink=fract(s.t)>.962&&!run;
   leg(0,s,X,Y,false);
   ribbons(x-10,y-9,s);
   let bounce=sin(T*(p*2-.46))*run;
   put(x-18-2*turn,y+2+bounce*3,.1+tr+bounce*.125+kick*.16);
   R(-12,-10,21,23,4,teal,3.3);R(-12,-5,13,15,2,steel,2.5);R(-9,-2,5,5,1,black);
   R(-11,-21,12,12,4,'#fc6113',2.7);R(-9,-19,5,8,2,'#ffe950');line(black,3,-12,-10,2,-10);pop();
   leg(0,s,X,Y,true);
   put(x,y,tr);
   D('M-15 -5 L6 -9 14 4 9 22 -14 22 -17 11Z',teal,3);
   D('M-14 -2 L1 -7 7 4 -6 15 -13 10Z','#286577');
   R(-16,12,28,7,1,shade,2);R(-16,10,9,11,1,'#da8321',2.6);R(-13,12,4,3,1,yellow);
   D('M-21 -10 L-2 -19 12 -13 15 -3 -7 1 -14 -1Z',yellow,2.7);pop();
   // Support hand leaves the foregrip and follows the magazine to the belt.
   const farX=gx+(22-11*tug)*cos(a)-(6+11*tug)*sin(a),farY=gy+(22-11*tug)*sin(a)+(6+11*tug)*cos(a);
   const back=a<-.85;
   const [ux,uy]=joint(x+5,y,farX,farY,14,13,-1);
   segment(x+5,y,ux,uy,6,5,teal,steel,2.7);
   segment(ux,uy,farX,farY,5.5,4.8,teal,steel,2.7);
   if(!back)visor(hx,hy,head,blink);
   rifle(gx,gy,a,kick,load?1:mag);
   if(load){put(farX,farY,a-.1);R(-5,-6,10,15,1,yellow,2.2);line(black,1.5,-3,6,3,6);pop()}
   hand(farX,farY,a+tug*.55);
   let handx=gx+4*cos(a)-7*sin(a),handy=gy+4*sin(a)+7*cos(a);
   let ax=x-10-turn*3,ay=y+2-turn*2;
   let [ex,ey]=joint(ax,ay,handx,handy,13,13,-1);
   segment(ax,ay,ex,ey,7,6,teal,'#408390',2.8,yellow);
   segment(ex,ey,handx,handy,6,5,denim,steel,2.7,snow);hand(handx,handy,a);
   if(back)visor(hx,hy,head,blink)
 }

 function infected(x,y,angle,id,jaw,hatPhase){
   const hay=id===2,big=id===4,skin=hay?'#bd7a4e':big?'#95a574':'#b2ba61';
   put(x,y,angle,big?.87:1);
   D('M-22 -13 Q-1 -32 19 -15 L24 -7 24 2 17 14 -4 18 -21 6 -27 -7Z',skin,3.5);
   D('M-24 -9 L-10 -6 -14 -1 -7 2 -12 5 -5 11 -16 11 -23 3Z',hay?'#713429':'#525844');
   D('M-19 -11 L-13 -2 -19 -4 -11 3 -1 7 2 -3Z',black);
   D('M-10 -5 L10 2 26 -7 20 6 5 7 -6 4Z',black);
   D('M-17 -9 L5 0 3 3 -5 1Z M11 1 L24 -5 20 1 12 4Z',red);
   line('#ffaf66',1.6,-10,-5,2,1);
   put(2,8+jaw*3,jaw*.31-.05);
   D('M-9 -4 L19 -3 17 10 11 17 -3 14 -12 1Z',skin,3);
   P(black,[-10,-5,19,-4,17,7,12,12,1,11,-7,5]);
   P(snow,[-4,9,-3,4,2,9,5,4,9,10,14,5,14,10,11,13,2,12]);
   pop();
   D('M-8 4 Q6 6 24 3 L20 12 9 10 5 13 -2 10Z',black,1.6);
   D('M-5 5 L2 6 1 11Z M4 6 L10 6 8 13Z M12 6 L18 5 14 12Z M18 5 L23 4 19 10Z',snow);
   if(hay){
     put(-2,-12,hatPhase);
     put(-13,-8,hatPhase*1.9);put(13,8);D('M-12 -7 Q-26 -31 -39 -27 L-34 -23 -41 -23 -30 -16 -35 -15 -20 -12 -19 -8Z','#23506a',3);pop();pop();
     D('M-24 0 L-13 -22 -6 -26 10 -24 24 -3Z','#f0b857',3.4);
     D('M-20 -5 L-11 -20 -11 -7 7 -9 14 -18 21 -1Z','#ad6530');
     D('M-22 -7 L4 -7 20 -10 24 -3 -21 1Z','#8c2c20',2.3);
     D('M-47 1 L-34 -3 -39 -8 -22 -4 6 -5 31 -9 28 -5 44 -8 36 -2 45 0 32 5 36 9 17 6 -8 7 -30 11 -26 6 -44 9 -38 4Z','#e9b14c',3.5);
     D('M-38 1 L-19 -1 -23 2 5 -2 25 -3 17 0 33 0 -7 4 -17 2 -27 5Z','#ffea94');
     dotshade(-8,-20,3,'#af6329');pop()
   }else if(big){
     D('M-24 -8 Q-23 -35 2 -33 Q21 -32 24 -11 L35 -5 23 -2 -22 -4 -29 -8Z','#dfc2a6',4);
     D('M-14 -11 Q-11 -34 6 -30 L2 -21 7 -23 8 -13 23 -11 4 -7Z','#fff3d3');
     line('#956e53',2,-16,-12,15,-12,25,-9);
     line(black,2,-5,-26,-4,-18);dotshade(11,-21,3,'#775742')
   }else{
     D('M-24 -6 Q-25 -27 -4 -30 Q18 -32 23 -11 L16 -7 -9 -5 -17 0 -34 5 -43 0Z','#944148',3.5);
     D('M-17 -20 Q0 -37 17 -20 L22 -10 8 -8 -6 -7Z','#ffe7c7',2.8);
     R(-2,-15,19,8,3,black);line('#a45849',3,-2,-9,17,-9);
     O(-12,-26,4,2.5,'#863a38',1.5);dotshade(-19,-17,3,'#562839');
     D('M-8 -8 L-14 -2 -2 -5 -4 -1 8 -7Z',black)
   }
   pop()
 }
 function claw(x,y,a,hay,near,bend){
   put(x,y,a,hay?.92:1);
   let flesh=hay?(near?'#edbe8c':'#995438'):(near?'#bfc764':'#708040');
   D('M-7 -5 L5 -10 13 -7 9 3 -4 8 -9 4Z',flesh,2.4);
   for(let i=0;i<3;i++){
     put(i===1?9:6,i*5-6,(i-1)*.23+bend);
     D('M-2 -3 L7 -4 12 0 10 8 7 2 3 1 -1 3Z',flesh,2.1);
     pop()
   }
   D('M-5 5 L-1 12 5 13 3 7 0 3Z',flesh,1.9);pop()
 }

 // The trucker drags one leg. The scarecrow leads with the hat, then
 // whips the near arm over its head. Contact remains at the combat event.
 const limp=[[0,0,1,.24],[.13,3,6,.45],[.29,5,4,.5],[.48,0,-1,.22],[.60,-3,-3,.06],[.72,-4,1,.15],[.84,-2,2,.27],[.95,-1,-1,.19],[1,0,1,.24]];
 const scuttle=[[0,0,1,.37],[.1,2,5,.49],[.27,0,-2,.29],[.39,-2,-4,.19],[.52,-1,2,.32],[.61,-2,4,.4],[.82,1,-4,.24],[1,0,1,.37]];
 function attackTime(id,s){
   if(s.rest>=0)return wind[id]+s.rest*recover[id];
   if(s.rush>=0)return wind[id]+s.rush*.275;
   return s.prep*wind[id]
 }
 const snag=[[0,0,0,0,0,0],[.08,-2,4,-.17,-.06,0],[.185,-8,6,-.47,-.4,.7],[.241,-9,7,-.49,-.38,.94],[.30,0,3,.08,-.22,1],[.34,8,1,.35,.14,1],[.374,10,3,.4,.35,.75],[.42,8,5,.25,.31,.44],[.51,1,1,-.08,-.06,.1],[.58,0,0,0,0,0]];
 const rake=[[0,0,0,0,0,0],[.11,-4,4,-.1,-.17,0],[.205,-7,1,-.5,-.39,.5],[.25,-8,-1,-.56,-.55,.9],[.30,2,1,.06,-.41,1],[.34,8,4,.31,.18,1],[.386,8,9,.47,.47,.68],[.46,5,7,.31,.41,.21],[.535,-1,1,-.08,-.08,0],[.58,0,0,0,0,0]];
 const swipe=[[0,0,0,0],[.106,-13,-5,-.25],[.22,-36,-27,-1.35],[.268,-33,-39,-1.51],[.31,-2,-35,-.57],[.346,15,-13,.17],[.39,4,6,.84],[.438,-14,14,1.17],[.51,-10,7,.67],[.58,0,0,0]];
 function walker(id,s){
   let hay=id===2,m=s.run,p=s.p,ph=T*p,rhythm=hay?scuttle:limp;
   let [sway,sink,slope]=wave(p,rhythm),[,,lag]=wave(p-.11,rhythm);
   let a=attackTime(id,s),active=s.prep>0||s.rest>=0;
   let [kick,drop,lean,crane,snarl]=curve(a,hay?rake:snag);
   let b=sin(T*s.t),idle=(1-m)*(active?0:1),down=s.down||0;
   let rest=hay?.25:.28,angle=mix(rest,slope,m)+lean+b*.062*idle-s.hit*.29-down*1.16;
   let X=-4+sway*m+kick-12*down-2*s.hit,Y=-32+sink*m+2*idle*b+drop+down*16+s.hit*1.7;
   let ls=X+23*sin(angle),hy=Y-22*cos(angle);
   let head=crane+m*(lag-.3)*1.42+.068*idle*sin(T*s.t-1)-.29*s.hit-.98*down;
   let faceX=ls+6+sin(angle)*9-3.5*s.hit,top=hy-19+5*(1-cos(angle))+1.9*m*sin(ph*2-1.6)+1.5*idle*sin(T*s.t-.67);
   function arm(near){
     let sign=near?1:-1,fling=(hay?-1:1)*m*cos(ph-.37)*sign,roll=m*sin(ph-.96)*sign;
     let ax=ls-sign*(10+m*3*cos(ph)),ay=hy+3+2*sign+roll*2;
     let wx=ls+(near?17:28)-fling*(hay?14:11)+sign*3*idle*sin(T*s.t-.68);
     let wy=hy+6+9*sign+roll*(hay?6:9)+m*fling*3+idle*3*cos(T*s.t-.7);
     let bend=fling*.32+roll*.26+idle*b*.14;
     if(active){
       let d=hay&&near?curve(a,swipe):curve(a,[[0,0,0,0],[.105,-6,-4,-.18],[.214,near?-19:-12,near?-21:-10,-.78],[.26,-16,-19,-.63],[.34,near?16:13,-8,.06],[.39,near?15:10,2,.38],[.48,0,8,.68],[.58,0,0,0]]);
       wx+=d[0];wy+=d[1];bend+=d[2]
     }
     wx-=s.hit*12+down*22;wy-=s.hit*11;wy+=down*(near?13:2);
     let [ex,ey]=joint(ax,ay,wx,wy,17,17,near?-1:1);
     if(near&&hay&&active){ex-=snarl*3;ey+=snarl*3}
     let flesh=hay?'#995b3e':near?'#a5af58':'#73844d';
     segment(ax,ay,ex,ey,8,6,hay?'#ab4330':flesh,hay?'#ed6a3c':'#dfd688',3);
     segment(ex,ey,wx,wy,5.8,4.3,flesh,hay?'#efb57e':'#cad277',2.8,hay?mid:null);
     claw(wx,wy,.1+sign*.14+bend,hay,near,.21*snarl-.18*roll)
   }
   leg(id,s,X,Y,false);arm(false);
   if(hay){
    put(ls,hy,(lag-.25)*.75*m-.17*snarl+idle*.15*b+down*.66);
    D('M-4 -11 L-24 -13 -18 -9 -37 -6 -28 1 -41 8 -25 6 -31 19 -14 13 -19 23 3 14Z','#923429',3.5);
    D('M-15 0 L-30 -3 -22 5 -32 5 -23 8 -20 14 -17 9 -3 11Z','#d64b2d');
    pop()
   }
   leg(id,s,X,Y,true);
   put(ls,hy,angle);
   D('M-18 -6 Q-2 -15 15 0 L14 20 -5 25 -16 16Z',hay?'#b2392b':denim,3.5);
   if(hay){
     D('M-17 -1 L12 4 -4 12 10 16 -17 14Z','#76232b');
     line('#e58f55',3,-12,-7,8,18);line(mid,5,-14,15,12,6)
   }else{
     R(-8,5,16,12,2,steel,2.5);line(black,4,-5,-9,-4,9);
     O(-3,1,2.6,2.6,yellow,1.5)
   }
   pop();
   infected(faceX,top,.07+head,id,snarl+.38*b+.22*m*sin(ph-.45),.105*m*sin(ph*2-.55)+.11*idle*sin(T*s.t-.55)+.28*crane);
   arm(true)
 }

 function sign(x,y,a,flip){
   put(x,y,a);
   D('M-23 -6 L-14 -19 6 -25 18 -14 19 12 10 22 -12 23 -25 9Z','#72272b',3.5);
   for(let j=-1;j<=1;j++)line(black,2,-24,j*6-1,-15,j*6+2);
   D('M-9 -22 L9 -22 22 -9 22 9 9 22 -9 22 -22 9 -22 -9Z','#cb281e',3.7);
   D('M-8 -19 L8 -19 19 -8 19 8 8 19 -8 19 -19 8 -19 -8Z','#d53120',2,snow);
   D('M-18 6 L16 -10 18 -7 18 7 7 18 -7 18Z','#ac231f');
   for(let q of [-1,1])O(0,q*15,1.5,1.5,snow,1);
   if(flip)c.scale(-1,1);
   // Condensed hand-lettering, readable even on a mirrored attacker.
   put(-15,-6);D('M6 0 L1 0 0 2 0 6 4 8 4 10 0 10 0 13 6 13 7 11 7 6 3 4 3 3 7 3 7 0Z M8 0 H15 V3 H13 V13 H10 V3 H8Z M16 0 H23 V13 H16Z M24 0 H31 V8 H27 V13 H24Z',snow);
   R(18.6,2.7,1.9,7.9,.7,'#ab2420');R(26.8,2.5,1.7,3,.4,'#ab2420');
   pop();pop()
 }

 // Absolute seconds for the plate, pelvis, sternum and counterbalancing hand.
 // The fist is accelerating through the last interval. The ground arrests it.
 const crushBody=[
   [0, -3,-33, .115, .06, 0],[.13,-6,-24,.25,.20,.15],
   [.28,-10,-26,.02,.05,.22],[.52,-8,-34,-.19,-.17,.67],
   [.705,-6,-37,-.24,-.29,.83],[.825,-5,-37,-.26,-.24,1],
   [.914,2,-32,.06,-.14,.96],[1.02,8,-19,.56,.30,.78],
   [1.08,8,-16,.65,.54,.43],[1.16,7,-19,.50,.46,.13],
   [1.29,5,-20,.49,.4,.10],[1.435,0,-24,.34,.25,.08],
   [1.61,-5,-35,.068,.02,0],[1.7,-3,-33,.115,.06,0]
 ];
 const crushFist=[
   [0,-15,-35,.15],[.17,-30,-25,-.05],[.31,-45,-45,-.42],
   [.475,-45,-75,-.7],[.656,-32,-101,-.55],[.815,-19,-109,-.34],
   [.876,-5,-109,-.22],[.938,25,-90,-.15],[.982,45,-59,-.025],
   [1.02,43,-22,.095],[1.09,41,-22,.14],[1.25,41,-22,.12],
   [1.37,27,-23,.03],[1.49,1,-29,-.13],[1.62,-20,-39,.21],[1.70,-15,-35,.15]
 ];
 const counter=[[0,39,-38],[.17,42,-25],[.43,33,-55],[.78,38,-69],[.915,46,-51],[1.034,-11,-54],[1.15,2,-49],[1.39,39,-26],[1.61,35,-40],[1.70,39,-38]];
 function boss(s){
   let m=s.run,p=s.p,t=s.t;
   let a=attackTime(4,s),active=a>0,idle=active?0:1-m,breath=sin(T*t);
   let [X,Y,roll,head,jaw]=curve(a,crushBody);
   let [fx,fy,turn]=curve(a,crushFist),[armX,armY]=curve(a,counter);
   let [stepX,stepY,rock]=wave(p,[[0,0,1,.025],[.103,-3,8,.23],[.25,0,3,.14],[.425,5,-3,.065],[.52,4,1,.068],[.606,2,6,.16],[.76,-3,2,.01],[.945,-1,-3,-.12],[1,0,1,.025]]);
   let drive=cos(T*(p-.1))*m,trace=sin(T*(p*2-.19))*m;
   let down=s.down||0;
   X+=stepX*m-6*down;Y+=stepY*m+idle*2.2*breath+down*10;
   roll+=rock*m+idle*breath*.045-.09*s.hit-down*.78;
   head+=m*(.14*sin(T*(2*p-.14))-.14*drive)+.09*idle*sin(T*t-.52)-.13*s.hit-down*.84;
   fx+=-drive*18-stepX*m+idle*2.5*cos(T*t)-8*s.hit-13*down;
   fy+=trace*3-4*abs(drive)+idle*3.5*sin(T*t-.83)-6*s.hit+7*down;
   turn+=-.24*drive+idle*.094*sin(T*t-1.3)-.55*down;
   armX+=drive*14+stepX*m-17*down;
   armY+=stepY*m+drive*6+idle*2.7*sin(T*t+.4)-9*down;
   let shoulder=X+23*sin(roll),sY=Y-23*cos(roll);
   leg(4,s,X,Y,false);
   let [bx,by]=joint(shoulder+14,sY,armX,armY,18,16,-1);
   segment(shoulder+14,sY,bx,by,13,10,'#44534d','#87905d',3.4);
   segment(bx,by,armX,armY,10,9,'#536950','#8c9967',3.2);
   put(armX,armY,-drive*.35-.35*jaw);
   R(-8,-9,19,20,6,'#89995e',3.6);line(black,2,-3,0,9,0);line(black,2,-3,5,8,5);line(black,2,-1,-5,10,-5);pop();
   leg(4,s,X,Y,true);
   put(shoulder,sY,roll);
   D('M-28 -6 L-15 -18 16 -15 25 -9 23 11 12 26 -16 26 -26 13Z','#f06113',4);
   D('M-13 -17 L10 22 19 -12Z',shade,2);
   D('M-22 -5 L-5 21 -14 22 -24 5Z','#ff9c26');
   D('M-23 4 L1 11 4 17 -22 11Z M14 10 L23 6 22 12 11 15Z',snow);
   D('M-14 -14 L-10 -16 -1 0 -5 1Z',snow);dotshade(-15,11,3,'#af3618');
   R(-17,19,31,8,2,'#492d26',2.5);R(1,19,9,7,1,yellow,1.6);pop();
   infected(shoulder+10+sin(roll)*12,sY-16+trace*2+2*jaw,head,4,jaw+.23*breath*idle,0);
   let ax=shoulder-15+drive*4+ease(a,.86,1.02)*(1-ease(a,1.3,1.55))*16,ay=sY-4;
   const [jx,jy]=joint(ax,ay,fx,fy,26,24,-1);
   // Use a directed elbow path through the overhead arc to prevent an IK pole flip.
   let [ex,ey]=active?curve(a,[[0,-32,-38],[.16,-39,-38],[.33,-44,-44],[.59,-40,-81],[.82,-28,-83],[.952,17,-64],[1.02,26,-37],[1.27,21,-40],[1.51,-15,-42],[1.7,-32,-38]]):[jx,jy];
   if(active){
     const weight=ease(a,0,.135)*(1-ease(a,1.48,1.7));ex=mix(jx,ex,weight);ey=mix(jy,ey,weight)
   }
   ex=max(-54,min(ex,54));
   segment(ax,ay,ex,ey,16,14,'#71865c','#adbd84',3.5);
   segment(ex,ey,fx,fy,13,16,'#748d69','#a8b77e',3.6,'#543638');
   sign(fx,fy,turn,s.flip)
 }

 function paw(x,y,X,Y,fore,near,k){
   const coat=near?'#394966':'#182137',bone=near?'#e2b98c':'#976855';
   const ox=X+4*sin(k),oy=Y-6-6*abs(sin(k));
   if(fore){
     let [elx,ely]=joint(x,y,ox,oy,19,22,-1);
     segment(x,y,elx,ely,9.3,5.5,coat,near?'#61738b':'#38455f',3.5);
     segment(elx,ely,ox,oy,5.3,4,bone,near?'#ffe7bd':'#b2856d',3.2)
   }else{
     const ax=ox-8-sin(k)*3,ay=oy-10;
     const [kx,ky]=joint(x,y,ax,ay,21,15,1);
     segment(x,y,kx,min(ky,-10),10.5,7,coat,near?'#60768d':'#364563',3.5);
     segment(kx,min(ky,-10),ax,ay,6,4,coat,bone,3.5);
     segment(ax,ay,ox,oy,4.3,3.8,bone,near?'#efcea0':'#b9826d',3)
   }
   put(ox,oy,k);
   D('M-5 -5 Q3 -4 10 0 L12 5 1 5 -5 3Z',bone,3.4);line(black,2,5,1,7,4);pop()
 }
 // Double suspension gallop. The front paws take weight, the spine flexes,
 // hind feet pass underneath and drive both shoulders into the next flight.
 const bound=[[0,-36,-48,34,-40,.08],[.13,-33,-46,30,-31,.13],[.28,-23,-41,25,-39,-.06],[.38,-20,-38,22,-52,-.22],[.51,-24,-32,24,-50,-.23],[.63,-31,-41,33,-50,-.14],[.78,-38,-53,36,-52,-.08],[.87,-40,-54,38,-48,.05],[1,-36,-48,34,-40,.08]];
 const spring=[
  [0,-27,-43,26,-46,0,0,0],[.12,-32,-40,22,-35,.17,.35,-4],
  [.32,-34,-42,18,-24,.26,.67,-7],[.49,-37,-34,13,-25,.17,.9,-11],
  [.558,-37,-31,15,-26,.10,.99,-10],[.63,-29,-42,31,-48,-.19,1,4],
  [.70,-37,-50,36,-52,-.18,1,7],[.775,-40,-44,39,-44,-.03,.75,8],
  [.867,-38,-47,38,-32,.08,.07,7],[.905,-34,-43,36,-35,.05,.04,6],
  [.982,-27,-48,28,-22,.24,.02,2],[1.067,-22,-36,26,-28,.17,.1,-3],
  [1.19,-29,-36,23,-38,.04,.31,-4],[1.42,-28,-45,25,-47,-.09,.1,1],[1.685,-27,-43,26,-46,0,0,0]];
 function dog(s){
   const m=s.run,p=s.p,shiver=s.hit||0,down=s.down||0,clock=attackTime(3,s);
   const active=clock>0,tl=s.t*T,b=sin(tl),idle=active?0:1-m;
   const [h0,y0,s0,y1,ang,open,extension]=curve(clock,spring),gallop=wave(p,bound);
   const hip=mix(h0,gallop[0],m)-shiver*3,backY=mix(y0,gallop[1],m)+idle*b*1.2+down*24;
   const shoulder=mix(s0,gallop[2],m)-shiver*7,foreY=mix(y1,gallop[3],m)+idle*b*2+down*29;
   const tilt=mix(ang,gallop[4],m)+idle*.055*sin(tl-.52)-.23*shiver+.37*down;
   const fly=s.rush>=0?sin(PI*s.rush):0;
   function limb(front,near){
     const side=near?1:-1,sign=front?1:-1,offset=near?0:.105;
     const root=front?shoulder:hip,rootY=front?foreY:backY;
     const q=fract(p-(front?0:.48)+offset),d=.22,u=(q-d)/(1-d),range=stride[3]*d/(scale[3]*2);
     let [x,y,a]=q<d?[range*(1-2*q/d),0,0]:front?
       curve(u,[[0,-range,0,0],[.14,-30,-12,.93],[.31,-25,-22,1.31],[.5,0,-27,.68],[.67,30,-26,-.35],[.826,43,-14,-.6],[1,range,0,0]]):
       curve(u,[[0,-range,0,0],[.16,-42,-20,.68],[.265,-46,-28,.82],[.44,-18,-25,1.21],[.67,15,-16,.42],[.84,33,-11,-.21],[1,range,0,0]]);
     x=mix(sign*5+side*7,x,m);y*=m;a*=m;
     if(active){
       let [swing,raise,rot]=front?
          curve(clock,[[0,0,0,0],[.29,7,-2,0],[.5,5,0,0],[.63,14,-5,-.13],[.72,32,-20,-.32],[.82,29,-12,-.23],[.905,14,0,0],[1.08,13,0,0],[1.25,1,-6,.34],[1.42,0,0,0],[1.685,0,0,0]]):
          curve(clock,[[0,0,0,0],[.36,7,-4,0],[.55,11,0,0],[.63,-7,0,.48],[.705,-30,-18,.7],[.84,-34,-22,.93],[.905,-19,-11,.55],[1.078,6,0,0],[1.18,8,-3,.21],[1.39,0,0,0],[1.685,0,0,0]]);
       x+=swing;y+=raise;a+=rot
     }
     paw(root,rootY,(front?26:-28)+x+down*7*sign,y-(near?0:4),front,near,a)
   }
   limb(false,false);limb(true,false);
   let tail=.16+.42*m*sin(T*p-.8)+idle*.29*cos(tl-.5)+.27*open-.72*down;
   put(hip-4,backY+1,tail);
   D('M5 -5 Q-16 -23 -31 -8 L-45 8 -26 -1 -32 6 -14 0 -3 12Z','#2d364e',4);
   D('M-19 -8 L-27 -7 -36 0 -28 -4Z',red);pop();
   // Build the bowed torso from the moving pelvis and ribcage.
   let bend=m*(.5+.5*cos(T*(p-.38)))*12+open*3;
   let midX=(hip+shoulder)/2,midY=(backY+foreY)/2-bend;
   let torso=new Path2D();
   torso.moveTo(hip,backY-16);torso.quadraticCurveTo(midX,midY-25-bend,shoulder,foreY-21);
   torso.bezierCurveTo(shoulder+25,foreY-15,shoulder+24,foreY+24,shoulder-6,foreY+20);
   torso.quadraticCurveTo(midX,midY+13,hip-2,backY+15);
   torso.bezierCurveTo(hip-21,backY+10,hip-19,backY-17,hip,backY-16);
   fill(torso,'#293952',4.2,black);
   P('#4f6581',[hip-7,backY-9,midX,midY-18,shoulder,foreY-19,midX+3,midY-11,midX+6,midY-15]);
   for(let i=0;i<3;i++){
     const a=.19+.336*i;
     put(mix(hip,shoulder,a),mix(backY,foreY,a)-14-4*a*(1-a)*bend,.09*sin(tl+i)+.17*i+.31*tilt);
     D('M-12 0 Q-12 -17 -21 -24 Q3 -24 12 1Z','#ed3621',3.9);
     D('M-14 -21 Q2 -19 7 -7 L-5 -15Z',orange);pop()
   }
   limb(false,true);limb(true,true);
   let x=shoulder+22+extension*(1-m)+fly*4+4*m*cos(T*p+.6),y=foreY-10+3*m*cos(T*p-.4)+idle*1.9*sin(tl-.42);
   y=min(y,-30-12*open+down*15);put(x,y,tilt);
   D('M-22 -8 L-38 -34 -15 -27 -4 -12 14 -19 25 -7 38 -2 31 8 16 11 5 25 -15 22 -30 8Z','#354761',4.5);
   D('M-22 -15 L-29 -26 -17 -20 -8 -10Z','#c0806a');
   put(4,10,.10+open*.61+.15*sin(tl-.5)*idle+.11*m*sin(T*p-.5));
   D('M-8 1 L22 0 32 3 30 13 9 16 -7 12Z','#e2b783',4);
   D('M-6 0 L29 1 27 8 5 12Z',black);
   D('M5 10 L8 3 14 10 18 2 21 9 28 2 26 12Z',snow);pop();
   D('M1 -1 L15 -5 36 -4 37 2 31 8 11 9 4 17 -9 16Z','#efcda4',3.6);
   D('M7 6 L34 5 30 13 28 10 23 16 19 9 14 15Z',black,1.3);
   D('M8 7 L18 7 14 16Z M18 6 L27 6 23 14Z M27 6 L33 6 30 12Z',snow);
   D('M27 -4 L40 -5 36 3 30 1Z M-23 -20 L17 -9 14 0 1 -1Z',black);
   D('M-15 -15 L14 -7 8 -2 -1 -4Z',red);
   line('#ffdb71',2,3,-6,10,-6);pop()
 }

 const lengths=[.92,.58,.58,1.685,1.70], wind=[0,.34,.34,.63,1.02],recover=[0,.24,.24,.78,.68];
 function blank(){
   return {p:0,t:0,run:0,along:1,depth:0,aim:0,kick:0,rebound:0,reload:0,dash:0,prep:0,rest:-1,rush:-1,flip:false,hit:0,brace:0,down:0,brake:0,lag:0,lean:0}
 }
 function recoil(s,u){
   s.kick=step(u,[[0,0],[.12,1],[.34,.5],[.72,0],[1,0]]);
   s.rebound=step(u,[[0,0],[.32,0],[.57,1],[.9,0],[1,0]]);
 }
 function fromClip(id,name,u){
   const s=blank();s.t=u;
   if(name==='walk'||name==='shootRun'){s.run=1;s.p=u}
   if(name==='shoot'||name==='shootRun')recoil(s,name==='shoot'?u:fract(u*3));
   if(name==='reload')s.reload=u;
   if(name==='dash'){s.dash=step(u,[[0,0],[.16,.76],[.42,1],[.76,.8],[1,0]]);s.lag=s.dash}
   if(name==='hit'){s.hit=step(u,[[0,0],[.18,1],[.47,.66],[.83,-.12],[1,0]]);s.brake=max(0,s.hit)*.47}
   if(name==='fall'){
     s.hit=step(u,[[0,0],[.16,1],[.54,.17],[1,0]]);
     s.down=step(u,[[0,0],[.18,.045],[.64,1],[.78,.86],[1,1]]);
     s.brace=sin(u*PI);
   }
   if(name==='attack'){
     let a=u*lengths[id];
     if(a<wind[id])s.prep=a/wind[id];
     else if(id===3&&a<.905)s.rush=sat((a-.63)/.275);
     else s.rest=sat(1-(lengths[id]-a)/recover[id]);
     s.brace=id===3?0:s.rest>=0?1-ease(s.rest,.55,1):ease(s.prep,0,.42)
   }
   return s
 }
 const lift=s=>s.rush>=0?15*4*s.rush*(1-s.rush):0;
 function draw(ctx,id,s,x,y,zoom=1){
   c=ctx;const z=scale[id]*zoom;
   put(x,y-zoom*lift(s),0,s.flip?-z:z,z);
   c.lineCap='round';c.lineJoin='round';
   if(id===0)hero(s);else if(id===4)boss(s);else if(id===3)dog(s);else walker(id,s);
   pop()
 }
 const idOf=z=>z.kind===3?4:z.kind===2?3:z.skin===2?2:1;
 // Animation state is isolated from movement, firing, cooldowns and hit detection.
 function advanceHero(h,dt,dx,dy,landed){
   const d=hypot(dx,dy),running=d>.055&&h.dash<=0;
   const dirX=running?dx/d:h.ux||0,dirY=running?dy/d:h.uy||0;
   let a=h.body||(h.body={run:0,lag:0,brake:0,lean:0,ux:dirX,uy:dirY,fabric:0,moving:false});
   let dot=a.ux*dirX+a.uy*dirY;
   if((a.moving&&!running)||landed)a.brake=landed?1:.76;
   if(running&&!a.moving)a.lean=1;
   if(running&&dot<.1&&a.run>.3){a.brake=.72;a.lean=-.6}
   a.ux=mix(a.ux,dirX,1-Math.exp(-dt*25));a.uy=mix(a.uy,dirY,1-Math.exp(-dt*25));
   a.run=running?min(1,a.run+dt*11):max(0,a.run-dt*6.9);
   a.lag=mix(a.lag,a.run,1-Math.exp(-dt*7));a.lean*=Math.exp(-dt*9);a.brake*=Math.exp(-dt*11);
   a.fabric=fract(a.fabric+dt*(.94+1.1*a.run));a.moving=running
 }
 function pilotPose(h,t,preview){
    let s=blank();s.flip=cos(h.a)<0;
    s.aim=atan2(sin(h.a),abs(cos(h.a)));
    let body=h.body;
    s.t=body?body.fabric:t*.93;s.p=fract(h.step);s.run=body?body.run:h.running||0;
    recoil(s,preview?fract(t*3.5):sat(1-h.heat/.15));
    s.reload=h.reload>0?1-sat(h.reload/.92):0;
    s.dash=h.dash>0?step(1-h.dash/.15,[[0,0],[.16,.76],[.42,1],[.76,.8],[1,0]]):0;
    s.along=(body?body.ux:h.ux||0)*(s.flip?-1:1);s.depth=body?body.uy:h.uy||0;
    s.brake=body?body.brake:0;s.lag=body?s.run-body.lag:0;s.lean=body?body.lean:0;
    s.hit=sat(h.hit/.22);
    return s
 }
 function pilotTip(s,x,y){
    let [u,v]=barrel(s);return [x+(s.flip?-u:u),y+v]
 }
 // A moving enemy still has a planted foot at the beginning of its wind-up.
 // Retain that exact gait phase for the first few frames, then settle into its stance.
 function advanceEnemy(z,dt,distance){
   const id=idOf(z);
   z.legacyPhase??=z.phase;
   if(z.walking){
     z.phase+=distance/stride[id];
     z.legacyPhase+=distance/[47,22,25,42,48][id]
   }
   const blend=z.blend??0;
   z.blend=z.walking?min(1,blend+dt*10):max(0,blend-dt*(z.state==='prep'?12:8));
 }
 const cache=new Map();
 function monsterPose(z,t,id){
   const state=z.state,isMove=state==='move',steps=id===3?28:32;
   let s=blank(),n=0;
   let blend=z.blend??(z.walking?1:0);
   if(isMove){
     if(blend>0){n=floor(fract(z.phase)*steps);s.t=s.p=n/steps}
     else{n=floor(fract(t*.82+z.off)*24);s.t=n/24}
   }else{
     const u=state==='prep'?1-z.timer/z.wind:state==='rush'?1-z.timer/.275:1-z.timer/recover[id];
     const dt=state==='prep'?wind[id]*sat(u):state==='rush'?wind[id]+.275*sat(u):lengths[id]-recover[id]*(1-sat(u));
     const last=Math.round(lengths[id]*60);
     n=Math.round(dt/lengths[id]*last);
     s=fromClip(id,'attack',n/last);
     s.p=fract(z.phase)
   }
   s.flip=cos(z.a)<0;s.run=blend;
   const a=atan2(sin(z.a),abs(cos(z.a))),sector=id===3||!blend?0:Math.round(a/(PI/4));
   s.along=cos(sector*PI/4);s.depth=sin(sector*PI/4);
   if(z.hit>0)s.hit=sat(z.hit/.087);
   const code=blend===1?'go':blend?'blend':'still';
   let key=(s.hit||code==='blend')?null:[id,state,code,n,sector,s.flip?1:0].join('.');
   return [s,key]
 }
 function enemy(ctx,z,t){
   let id=idOf(z),[s,key]=monsterPose(z,t,id);
   let cell=key?cache.get(key):null;
   if(!cell){
     const w=id===4?158:72,h=id===4?156:70;
     cell=key?document.createElement('canvas'):scratch[id];
     if(cell.width!==w*2||cell.height!==h*2){cell.width=w*2;cell.height=h*2}
     const b=cell.getContext('2d');if(!key)b.clearRect(0,0,w*2,h*2);
     draw(b,id,s,w,h*2-42,2);
     if(s.hit){
       b.save();b.globalCompositeOperation='source-atop';b.fillStyle='rgba(255,225,155,'+s.hit*.55+')';b.fillRect(0,0,w*2,h*2);b.restore()
     }
     if(key){if(cache.size>=1420)cache.delete(cache.keys().next().value);cache.set(key,cell)}
   }
   ctx.drawImage(cell,z.x-cell.width/4,z.y-cell.height/2+21,cell.width/2,cell.height/2)
 }
 const scratch=Array.from({length:5},()=>document.createElement('canvas'));
 return {draw,blank,fromClip,enemy,idOf,pilotPose,pilotTip,scale,stride,cycle,wind,recover,lengths,lift,cache,advanceHero,advanceEnemy,footAt}
})();
