/* Vector masters for the part-sheet generator and enlarged weapon inspection. No character animation
   frames are rendered or sampled when building the clothing atlas. */
const Patterns=(()=>{
 const {cos,sin,min,max,abs,PI,hypot,atan2,sqrt,exp,floor}=Math,T=2*PI,U=.40;
 const dark='#0b1226',navy='#152538',indigo='#24243a',teal='#165268',steel='#347b88',
   sky='#70bbc1',gold='#ffcc0a',sun='#fff59e',amber='#ed8808',cream='#fff3ca',red='#fc5527';
 const clamp=(v,a=-1,b=1)=>min(b,max(a,v)),mix=(x,y,a)=>x+(y-x)*a,sat=v=>clamp(v,0,1),
  smooth=(x,a=0,b=1)=>{let u=sat((x-a)/(b-a));return u*u*(3-2*u)},frac=u=>u-floor(u),
  delta=(a,b)=>atan2(sin(b-a),cos(b-a)),unit=a=>[cos(a),sin(a)],normal=v=>[-v[1],v[0]],
  add=(p,q,k=1)=>[p[0]+q[0]*k,p[1]+q[1]*k], lerp=(p,q,k)=>[mix(p[0],q[0],k),mix(p[1],q[1],k)],
  off=(p,x,y)=>[p[0]+x,p[1]+y],dot=(p,q)=>p[0]*q[0]+p[1]*q[1];
 // Original inked paths. Each pass has its own contour, shadow and key light.
 let c;
 const paths=new Map();
 function push(p,rot=0,sx=1,sy=sx){c.save();c.translate(...p);if(rot)c.rotate(rot);if(sx!==1||sy!==1)c.scale(sx,sy)}
 const pop=()=>c.restore();
 function finish(path,col,w,edge){
   if(col){c.fillStyle=col;c.fill(path)}
   if(w){c.strokeStyle=edge;c.lineWidth=w;c.stroke(path)}
 }
 function D(path,col,w=0,edge=dark){
   let d=paths.get(path);if(!d){d=new Path2D(path);paths.set(path,d)}
   finish(d,col,w,edge);return d
 }
 function P(col,ps,w=0,edge=dark){
   const d=new Path2D();for(let p of ps)d.lineTo(...p);d.closePath();finish(d,col,w,edge)
 }
 function L(col,w,...ps){
   c.beginPath();for(let p of ps)c.lineTo(...p);c.strokeStyle=col;c.lineWidth=w;c.stroke()
 }
 function O(p,a,b,col,w=0,edge=dark,rot=0){
   let d=new Path2D();d.ellipse(...p,a,b,rot,0,T);finish(d,col,w,edge)
 }
 function R(x,y,w,h,r,col,e=0,edge=dark){
   const d=new Path2D();d.roundRect(x,y,w,h,r);finish(d,col,e,edge)
 }
 function section(a,b,r,k,col,light,width=3){
   let len=hypot(a[0]-b[0],a[1]-b[1]);
   push(a,atan2(b[1]-a[1],b[0]-a[0]));
   const d=new Path2D();d.moveTo(0,-r);d.lineTo(len,-k);d.arc(len,0,k,-PI/2,PI/2);
   d.lineTo(0,r);d.arc(0,0,r,PI/2,PI*1.5);d.closePath();finish(d,col,width,dark);
   P(light,[[0,-r*.76],[len*.84,-k*.71],[len*.53,-k*.24],[len*.26,-r*.45],[-.65*r,-.18*r]]);
   pop()
 }
 function flecks(p,n,color=dark){
   for(let j=0;j<n;j++)for(let i=0;i<n-j;i++)O(off(p,i*3.4+j*1.7,3.05*j),1-.12*j,1-.12*j,color)
 }
 function hood(q,style){
   const {head,roll,eye:[x,y],s}=q,back=1-smooth(y,-.75,-.30),side=abs(x);
   push(head,roll);
   const outline=D('M-30 -1 Q-28 -15 -16 -21 Q-5 -27 6 -25 Q24 -22 29 -6 L31 2 26 13 16 20 0 23 -17 20 -26 14 -31 6 Z',[gold,'#425065','#7c4533','#eff9f1'][style],4.2);
   c.save();c.clip(outline);
   D('M-32 -3 L-21 5 -15 1 -15 6 -5 0 -7 5 5 2 19 -2 18 6 31 -4 29 16 14 24 -23 26 -32 13Z',[amber,'#28334a','#592f2a','#85b4c4'][style]);
   D('M-26 7 L-20 10 -17 8 -18 13 -10 16 -11 12 5 19 25 11 30 24 -27 26Z',['#ce5b10',navy,'#402735','#46677f'][style]);
   D('M-25 -7 Q-17 -25 4 -22 L12 -19 8 -18 20 -12 6 -15 9 -13 -7 -16 -4 -17 -15 -15 -13 -17Z',[sun,'#99a0a0','#cf8641','#ffffff'][style]);
   if(side>.13&&style===0){
     push([-21*x,-4-3*y],-.67*x,side,.95);
     flecks([-4,-3],4,'#ae6211');pop()
   }
   if(back>.01&&style===0){
     c.save();c.globalAlpha*=back;
     const seam=-22*x;
     let d=new Path2D();d.moveTo(seam*.38-2,-24);d.quadraticCurveTo(seam-4,-4,seam,19);
     finish(d,null,1.6,'#dd7a0d');
     L('#ffed88',1.15,[seam*.38,-23],[seam-1,-10],[seam+1,-3]);
     push([seam,8.5],-.21*x,.63+.37*back,1);
     D('M-11 -6 L-5 -10 8 -8 11 -3 7 5 -3 8 -10 3 Z','#283347',2);
     D('M-6 3 L-3 -6 0 -6 -3 3Z M0 3 L3 -6 6 -6 3 3Z',gold);
     pop();c.restore()
   }
   // Curve the visor round the hood's edge. The slits compress and disappear
   // separately, so side and rear views meet without changing a sprite index.
   const vis=smooth(y,-.81,-.03);
   if(vis>.001){
     const mid=x*(12+12*(1-vis)),width=22.5-4.1*side;
     push([mid,7+1.6*y],0,vis*width/22,1);
     c.transform(1,-.50*x,0,1,0,0);
     D('M-23 -3 Q-22 -10 -15 -11 L12 -11 Q21 -10 23 -4 L20 6 13 12 0 14 -14 11 -21 6Z',dark,2.6);
     D('M-21 -3 Q-15 -12 13 -9 L17 -6 8 -7 -1 -5 3 -7 -10 -7Z','#26485e');
     D('M-10 10 L4 10 15 6 9 11 2 13Z','#1d3041');
     for(let i of [-1,1]){
       const alpha=1-smooth(-y,.22-.10*i*x,.8-.12*i*x);
       if(alpha<.01)continue;
       let h=(s.blink?1.25:10.5)*alpha,v=i*6-.5*x;
       push([v,.65],0,1,1);
       c.transform(1,.49*x*vis,0,1,0,0);
       P(style===3?'#72ffef':cream,[[-1.1,-h*.5],[4,-h*.5],[1.1,h*.5],[-4,h*.5]]);pop()
     }
     pop()
   }
   c.restore();finish(outline,null,3.8,dark);pop()
 }
 function shoe(k,id){
   const [x,y]=unit(k.toe),a=k.pitch,side=abs(x),front=max(0,y),back=max(0,-y);
   push(off(k.ank,x*2,0),a*x*.85);
   const sg=x<0?-1:1;
   // Wide sole during a contact, toe cap on the forward step, heel on the back.
   c.scale(sg,1);
   const nose=9+6.5*side,heel=-8.5-1.1*side,toe=front*2.4-back*3;
   const leather=['#754a40','#302338','#9c5121','#2d465d'][id];
   P(leather,[[heel,-3],[-4,-9],[4,-8],[6,-5],[nose-3,-4+toe],[nose,0+toe],[nose-1,5+toe],[2,6],[heel+1,5],[heel-1,2]],2.8);
   P(dark,[[heel,.8],[3,2],[nose,1+toe],[nose,6+toe],[1,7],[heel,6],[heel-1,4]],1.6);
   if(back<.78){
     P(['#c38858','#e35021','#eba959','#b6f3ef'][id],[[-6,-4],[3,-6],[4.5,-2+toe],[nose-5,-3+toe],[nose-1,.1+toe],[1,0+toe],[-6,-1]]);
     L('#3c3038',1.25,[-1,-4],[3,-4]);
     L('#ffd088',1.3,[nose-5,-2+toe],[nose-3,-1+toe])
   }else{
     R(-7,-5,14,6,1.2,'#5d3b3d',1.4);L('#ca8452',1.9,[-5,-3],[4,-3])
   }
   L(['#75524d',gold,'#dfad81','#58d7fb'][id],1.2,[-6,3],[-3,4],[-.5,2.9],[2,4],[5,3.4]);pop()
 }
 function satchel(q){
   const {pack,s,f,flap}=q;
   push(pack,.22*f[0]+.07*flap+.11*s.turn,.77+.23*abs(f[1]),1);
   R(-14,-14,28,27,5,'#144258',3.3);
   R(-11,-18,22,9,2,navy,2.7);
   R(-10,-21,12,11,3,'#d8321e',2.4);
   R(-8,-19,7,6,2,'#ff8310');R(-7,-18,2.7,3,1,'#fff095');
   R(-12,-9,24,15,2,'#397687',2.9);
   R(-9,-7,18,3,1,'#62acaf');R(-6.8,-5,13.6,8.8,1.6,navy,1.8);
   P(gold,[[-5,1.5],[-2.8,-3.3],[-.3,-3.3],[-2.6,1.5]]);
   P(gold,[[.3,1.5],[2.6,-3.3],[5.1,-3.3],[2.8,1.5]]);
   L('#153044',2.6,[-8,9],[7,9]);pop()
 }
 // An oversized rescue-orange launcher, designed for the convoy's 40px silhouette.
 // The cartridge wheel is a separate animated decal carried on the receiver.
 // "Bottom of the Ninth". Lacquer, pale maple and the double road stripe.
 // Pivot = center of the two gloves. The tip extends 92 drawing units.
 function bat(){
    D('M-16 -4 L11 -4 Q24 -4 36 -7 L50 -10 Q57 -11.5 71 -11.5 L85 -11.5 Q92 -11 92 -5 L92 5 Q92 11 85 11.5 L63 11.5 Q54 11.5 44 9 L27 5.8 Q18 4 9 4 L-16 4Z','#cf7838',3.1);
    D('M10 -2 L21 -3 52 -9 L78 -10 83 -4 76 5 61 6 Q53 6 28 2 L10 1Z','#f3b55c');
    D('M13 -2 Q30 -3 49 -8 L63 -9 55 -6 Q29 -2 13 -1Z','#fff3b0');
    D('M27 2 Q47 3 59 -1 Q49 5 27 2 M32 -.5 Q46 -1 54 -5 Q45 1 32 -.5 M41 6 L58 6 58 8Z','#9f512a');
    D('M54 -10 L84 -11 Q91 -11 91 -4 L91 5 Q90 10 84 10 L51 9.4 Q55 0 54 -10Z','#e63123',1.7);
    D('M53 5 L76 6 90 4 Q90 10 84 10 L52 9Z','#9b2226');
    D('M55 -9 L85 -10 89 -7 66 -5 56 -6Z','#ff7d32');
    D('M82 -10 L88 -9 Q92 0 88 9 L82 10 Q86 0 82 -10Z','#691e29');
    D('M81 -10 Q85 0 81 10 L77 10 Q81 0 77 -10Z','#ffdd83');
    D('M53 -10 L59 -10 54 10 48 9Z','#fff4dc',1.5);
    D('M45 -8 L49 -9 44 8 40 7Z',navy);
    D('M64 -7 L67 -3 73 -4 70 1 73 6 67 5 63 8 63 3 58 0 63 -2Z','#fff7d2',1.5);
    L('#fffab7',1.45,[61,-8.5],[72,-8.5]);L('#f2bb65',1,[86,3],[87,-2]);
    L('#892f26',1.3,[73,8],[76,5]);L('#ffcc7d',1.2,[36,1],[40,-1]);
    // Cross-wrapped black handle and the blue end cap.
    R(-15,-4.5,27,9,2,'#244960',1.95);
    for(let i=-14;i<9;i+=5)L(dark,1.8,[i,-3],[i+3.7,3]);
    L('#6ab2bc',1.25,[-12,-2.7],[5,-2.7]);
    R(10,-4.8,5,9.6,1.1,'#ffcc0c',1.7);R(-20,-7,6.5,14,2.2,'#e53d28',2.45);
    L('#ffb544',1.8,[-18,-4.2],[-17,.5]);
 }
 function launcher(q){
    const {dir:[x,y],long:n,at}=q,sg=x<0?-1:1,sgn=x<0?-1:1;
    const blaze='#fc5917',bench='#b32b17',lighter='#ffae33',cool='#51617b',al='#acc2c5',
      rail='#24364b',tape='#ffd425',white='#fff7cf';
    const p=(k,m=0,z=0)=>at(k*n,m,z);
    function tube(left,right,r,base,shine,edge=2.9,z=0){
      const a=p(left,0,z),b=p(right,0,z);
      section(a,b,r,r,base,shine,edge);
      const lightX=offset=>-sg*r*offset;
      L(shine,min(2,r*.37),p(left,lightX(.61),z),p(right,lightX(.61),z))
    }
    function band(l,r,edge,col,z=0){
      const lo=(x>0?-edge:edge);
      P(col,[p(l,lo,z),p(r,lo,z),p(r,-lo,z),p(l,-lo,z)],1.45)
    }
    // Butt plate, angled shoulder stock, stock brace and grip.
    const frame=p(.17),aft=at(-11,0,-1);
    section(aft,frame,5.8,6.5,rail,al,2.5);
    section(at(-12,0,-6),at(-13,0,6),3.5,3.5,navy,cool,2.4);
    section(at(7,0,2),at(4.5,0,12),4.7,4.1,'#6e3925','#ce7730',2.5);
    // Top carry handle with angled yellow bands.
    const arch=[p(.05,0,-6),p(.13,0,-15),p(.43,0,-15),p(.5,0,-6)];
    if(y>-.7){
      L(dark,6,...arch);L('#6b8187',2.1,...arch);L(tape,2.6,p(.22,0,-15),p(.36,0,-15))
    }
    tube(.49,.905,9.7,'#354361',cool,3.2);
    tube(.49,.745,10.2,blaze,lighter,2.4);
    L('#ffdc82',1.7,p(.49,-sg*7.3),p(.70,-sg*7.3));
    // Two lane stripes recall the chevrons along Route 07.
    for(const k of [.53,.632]){
      const bias=.063;
      P(dark,[p(k,-sg*7.7),p(k+bias,-sg*7.7),p(k+.003,sg*1.7),p(k-bias,sg*1.7)]);
      P('#bf3015',[p(k-.062,sg*3),p(k+.006,sg*3),p(k+.04,sg*8),p(k-.025,sg*8)])
    }
    band(.745,.86,9.2,al);
    L('#f6ffec',2.3,p(.78,-sg*7.5),p(.78,sg*.6));
    P('#47516a',[p(.755,sg*4),p(.857,sg*4),p(.857,sg*9),p(.755,sg*9)]);
    tube(.864,.923,11.65,'#293449','#687c89',3.05);
    L('#ffe375',1.65,p(.84,-sg*8.8),p(.912,-sg*8.8));
    band(.484,.792,10.4,blaze);
    const cut=(a,b,d,e,col)=>P(col,[p(a,sg*d),p(b,sg*d),p(b,sg*e),p(a,sg*e)]);
    cut(.493,.785,-8.7,-5.8,'#ffbf39');cut(.493,.785,5.5,9,'#ad251a');
    for(let l of [.586,.696]){
      P(dark,[p(l,-sg*8.8),p(l+.067,-sg*8.8),p(l-.013,sg*2.6),p(l-.076,sg*2.6)])
    }
    L(white,1.3,p(.742,-sg*6.5),p(.765,-sg*6.5));
    if(y>-.26){
      push(p(.975),atan2(y,x));
      const w=3.85+max(0,y)*4.7;
      O([0,0],w+1.55,11.5,al,2.6);
      O([.38,0],w-.28,8.65,dark,1.3);
      O([-.28,0],w*.6,5,'#6e312a');
      O([.63,0],w*.48,4.55,dark);pop()
    }else L('#ffbb31',3.3,p(.933,-6),p(.933,6));
    // Thick receiver, recoil plate, flared well and drum.
    tube(.046,.45,9.1,'#963022','#fa5c24',2.8);
    L(lighter,2,p(.045,-sg*6.7),p(.41,-sg*6.7));
    O(p(.086,0,-2.5),2.5,2.5,al,1.45);
    L(dark,3,p(.428,-sg*8.2),p(.428,sg*5));
    const centre=p(.306,0,4);
    push(centre,.065*x);
    D('M-15 -6 L-8 -13 7 -13 15 -7 16 4 10 14 4 16 -8 14 -15 6Z','#2a3249',3.4);
    D('M-14 0 L-8 8 6 10 12 5 16 -2 15 7 7 15 -5 16 -14 8Z','#121c31',2);
    O([0,0],13.9,13.9,blaze,2.5);O([0,0],11.95,11.95,'#233249',1.2);
    L('#ffbf46',1.5,[-11,-7],[-7,-11],[-2,-12]);
    pop()
 }
 function wheel(){
   for(let i=0;i<6;i++){
     push([0,0],i*T/6);
     O([0,-8.1],3.5,3.45,i===0?'#ff6923':'#ffd441',1.6);
     O([0,-8.6],1.62,1.15,i===0?'#ffdb63':'#fff8c5');
     O([.25,-7.68],.99,1.06,'#73372b');
     pop()
   }
   O([0,0],4.15,4.15,'#748899',1.6);
   D('M-2 1 L-1 -2 2 -1 2 1 0 2Z','#fbe8c0',.8)
 }

 function rifle(q,id){
   if(id===4)return launcher(q);
   const {dir:[x,y],long:n,at,tug,hold}=q;
   // Separate upper plane, receiver side, magazine and barrel cap. The direction
   // vector is never flipped. An oblique view exposes both the top and side.
   const block=(lo,hi,w,h,top,col,edge=2.8)=>{
     let a=at(lo,-w,-h/2),b=at(hi,-w,-h/2),e=at(hi,w,-h/2),d=at(lo,w,-h/2);
     const down=p=>off(p,0,h);
     const [u,v]=x>=0?[d,e]:[a,b];
     P(col,[u,v,down(v),down(u)],edge);
     const [i,j]=y>=0?[b,e]:[a,d];
     P(col,[i,j,down(j),down(i)],edge);
     P(top,[a,b,e,d],edge)
   };
   const point=(r,z=0,y=0)=>at(r*n,z,y);
   const mark=(a,b,w,col,z=-4)=>L(col,w,point(a,-1,z),point(b,-1,z));
   const barrel=(offset,r,start=.48)=>{
      const p=point(start,offset),end=point(1,offset);
      section(p,end,r,r,'#506071','#adbbc1',2.7);
      section(point(.88,offset),end,r+.72,r+.7,navy,'#738694',2.5);
      if(y>0)O(end,r*.74,r*.86,dark)
   };
   if(id===0){
     if(y<.72){push(point(.5,0,7),x*.13);R(-5,-3,10,14,1,gold,2.5);
       L(dark,1.6,[-3,6.4],[3,6.4]);L(dark,1.65,[-3,9],[3,9]);pop()}
     block(-6,n*.84,5.7,9,'#397581','#1b425b',3.2);
     block(1,n*.75,5.95,6.5,gold,'#ee9e11',2.6);
     L(sun,1.5,point(.11,-4,-3.25),point(.66,-4,-3.25));
     for(let r of [.54,.65])P(dark,[point(r,-4,-3.25),point(r+.075,-4,-3.25),point(r,.6,-3.25),point(r-.075,.6,-3.25)]);
     mark(.14,.34,4.9,dark,-3.3);mark(.14,.29,1.6,sky,-3.3);
     block(n*.80,n,4.05,6,'#7b98a0','#40566b',2.65);
   }else if(id===1){
     // Emergency breaching shotgun, two full barrels and a ribbed red pump.
     block(-11,7,4.1,8,'#603538','#8f3c28');
     barrel(-4.2,3.75,.23);barrel(4.2,3.75,.23);
     block(-3,n*.46,7.35,11,'#fc4224','#922332',3.3);
     block(n*.46,n*.73,7.7,7.8,'#f66a20','#b12b19',2.8);
     for(let r of [.51,.59,.67])L('#81202b',2.1,point(r,-6,-4),point(r,5,-4));
     block(n*.12,n*.28,6.3,12.6,'#fff4c1','#cd8f41',2.2);
     block(n*.79,n*.84,7.8,6.7,'#8996a2','#354961',2.1);
     if(y>.06)for(let i of [-4.2,4.2])O(point(1,i),3.1,3.4,dark,1,'#9f927d')
   }else if(id===2){
     // Long wooden stock, gold action, sight rail and telescopic sight.
     block(-13,11,5.8,9,'#df8232','#823320');
     barrel(0,2.55,.28);
     block(n*.14,n*.54,4,7,'#d98536','#7f3725');
     block(n*.15,n*.31,4.85,8.6,'#ffcf63','#df9131',2.35);
     block(n*.53,n*.58,4.5,7,'#e0cab0','#53382e',2);
     L(dark,3.5,point(.22,0,-3),point(.22,0,-9));
     section(point(.11,0,-10),point(.43,0,-10),3.3,3.3,'#252638','#586975',2.5);
     section(point(.37,0,-10),point(.44,0,-10),4.4,4.25,'#8bc6c0','#ddf9ed',2.3);
     L(dark,2.3,point(.88,0,-1.5),point(.88,0,-5));
     mark(.59,.84,1.05,'#ffe8b7',-1.2)
   }else{
     // Roadside relay coil. The tube and the two prongs remain visible from above.
     block(-9,n*.56,7.8,12,'#eef2eb','#58758c',3.5);
     block(n*.25,n*.92,6.4,10,'#1085b9','#20547c',2.8);
     mark(.25,.94,7.9,'#29fffd',-4);mark(.31,.95,3.2,'#eaffff',-5);
     for(let i of [-1,1]){
       section(point(.52,i*7),point(.99,i*7),3.55,2.3,'#304966','#83a4bc',2.3);
       L('#a1ffff',1.5,point(.79,7*i,-1.5),point(.96,7*i,-1))
     }
     for(let p of [.4,.56,.71])block(n*p,n*(p+.061),8.2,11.7,'#d2eee8','#497086',2);
     O(point(.21,0,-6),8.4,7.6,navy,2.6);O(point(.21,0,-6),5.8,5.2,'#00cfde');
     O(point(.21,0,-6),2.8,2.7,'#eaffff');
     O(point(.95,0,-1),4,3.4,'#adffff',1.5,'#00dedf')
   }
   if(id===0&&y>0)O(at(n,0,.1),abs(y)*3.6+1.2,3.75,dark,1.6,navy);
 }
 function star(p,r,fill=gold,w=1.6){
   let pts=[];for(let i=0;i<10;i++){let a=(i*.2-.5)*PI;
     pts.push(off(p,cos(a)*r*(i%2?.51:1),sin(a)*r*(i%2?.51:1)))}
   P(fill,pts,w)
 }
 function head(id,a){
   const x=cos(a),y=sin(a),sg=x<0?-1:1,front=smooth(y,-.77,.01),bk=smooth(-y,.02,.77);
   const q={eye:[x,y],head:[0,0],roll:0,s:{blink:false}};
   if(id===3){
     for(let i of [-1,1]){
       push([i*18-x*6,-16+i*x*2],.14*i+.14*x,i*(1+.14*i*x),1);
       D('M-12 4 L-7 -9 5 -21 10 -22 14 -4 10 6Z','#f5fcf6',3.7);
       D('M-7 -2 L7 -17 9 -6 7 1Z','#365173',1.5);
       D('M-1 -4 L5 -11 3 -4Z','#00ecfb');pop()
     }
   }
   hood(q,id);
   if(id===1){
     // A flared brim, helmet shield, brass crest and high-visibility tape.
     push([0,-8-2.8*bk]);
     D('M-32 1 L-29 -10 Q-24 -25 -8 -26 Q17 -31 28 -14 L32 -1 35 3 -1 6 -34 4Z','#e63524',3.4);
     D('M-29 -4 Q-22 -23 -10 -24 L-14 -19 -3 -21 -13 -14 -16 -16 -22 -5Z','#ff9750');
     D('M3 -26 Q24 -23 29 -9 L30 -2 8 -2 16 -7 11 -8Z','#ae1926');
     push([x*10,-1],x*.29);
     D('M-8 -3 Q-7 -25 -4 -27 L3 -28 Q9 -19 8 -3Z','#ff6241',2.2);
     L('#ffa05a',1.8,[-4,-8],[-3,-20],[-1,-25]);pop();
     D('M-30 -8 Q-3 -3 30 -8 L32 -2 Q0 6 -32 -2Z','#ffe15e',1.6);
     D('M-38 4 L-29 -1 -5 0 30 -2 38 2 35 7 0 6 -32 9Z','#d02718',3);
     D('M-30 4 L-13 2 12 3 2 5 -29 7Z','#ff7a31');
     if(front>.08){
       push([x*20,-5.6-y*1.7],-.13*x,.93*front,1);
       D('M-11 -6 L-6 -8 0 -12 6 -8 11 -6 10 3 0 9 -10 4Z','#ffcb45',2.5);
       D('M-7 -5 L0 -8 7 -5 6 2 0 6 -6 2Z',navy);
       D('M-4 -4 L4 -4 0 3 -3 3 0 -2 -4 -2Z',cream);pop()
     }
     if(bk>.3){push([-21*x,3],0,bk,1);R(-13,-5,26,9,2,navy,1.5);
       for(let i of [-1,1])P(sun,[[6*i-4,2],[6*i-2,-3],[6*i+2,-3],[6*i,2]]);pop()}
     pop();
   }
   if(id===2){
     // Dust-coloured Stetson with an upturned brim and a notched crown.
     push([0,-10+1.5*y]);
     D('M-44 -4 Q-31 -11 -13 -6 L22 -7 42 -4 43 4 Q14 13 -11 12 L-42 7Z','#6b3023',3.2);
     D('M-31 1 L-24 -24 -18 -28 -3 -23 14 -28 21 -26 29 -1 13 4Z','#d38139',3.6);
     D('M-24 -9 L-19 -24 -6 -20 -9 -18 10 -22 3 -16 -6 -17 -5 -13Z','#ffd47a');
     D('M-29 -10 Q-10 -5 27 -10 L30 1 Q5 6 -30 2Z','#49262e',2.4);
     for(let j of [-1,1])O([j*15,-4],1.6,1.6,'#ffda71');
     D('M-46 -4 Q-25 6 -2 2 L19 1 46 -7 42 3 35 8 Q-9 15 -36 8 L-43 5Z','#ee9b45',3.3);
     D('M-40 1 L-16 6 13 5 -13 8 -32 6Z','#ffe69a');
     if(front>.05){push([x*19,-3.5],.23*x,front,1);star([0,0],10,'#ffe39b',2.1);pop()}
     push([-sg*24,-7],sg*.2,sg,1);
     D('M3 0 Q-15 -3 -17 -19 L-8 -17 -3 -13 -7 -13 1 -9Z','#50bdd5',2);L(cream,1.3,[3,1],[-10,-12]);pop();
     pop();
     if(front>.2){push([14*x,16],-.32*x,.72+.28*front,1);
       D('M-16 -2 L-5 -4 13 -5 17 0 5 7 -7 5Z','#cb3923',2);P('#ff8861',[[-12,0],[-5,-2],[7,-2],[0,1]]);pop()}
   }
   if(id===3){
     for(let i of [-1,1]){
       push([24*i-4*x,8],i*.14,i*(1-.4*x*i),1);
       D('M-4 -8 L5 -4 10 4 5 4 8 11 -1 9 -5 14 -10 11Z','#bedaea',2.5);
       D('M1 -4 L5 1 1 0 3 6 -5 3Z','#f8ffff');pop()
     }
     if(front>.05){
       push([x*10,-9],0,front,1);
       c.transform(1,-.38*x,0,1,0,0);
       D('M-23 -5 L-12 -5 0 2 12 -5 22 -5 19 0 0 7 -18 0Z','#425874',1.7);
       D('M-17 -4 L0 1 17 -4 0 4Z','#35f3ee');
       for(let i of [-1,1]){
         const u=i*6.1+3*x;
         P('#8cffff',[[u-1,11],[u+3.3,11],[u+1.2,17.8],[u-3.1,17.8]],1.05);
       }
       c.translate(1.5*x,8);D('M-10 16 L-4 11 6 11 11 16 5 24 -6 24Z','#486383',2.2);
       R(-6,15,12,4,2,dark);L('#61f5ff',1.4,[-4,17],[4,17]);pop()
     }
     if(bk>.1){
       push([-23*x,3],0,bk,1);D('M-13 -5 L-4 -10 7 -9 13 -3 10 6 -2 9 -11 4Z','#304668',2.1);
       D('M-7 4 L-3 -6 0 -6 -3 4Z M0 4 L3 -6 7 -6 3 4Z','#5fffff');pop()
     }
   }
 }
 const suit=[
  ['#185064','#3e8290','#2e6070','#ffcb12','#e18b29'],
  ['#c83126','#ff6640','#562236','#ffe444','#fff1b2'],
  ['#9e4b27','#de9543','#64342c','#e33421','#ffda8a'],
  ['#e7f3ef','#ffffff','#567491','#1bbdc9','#abfff8']
 ];
 const pants=[['#153d55','#367480','#245069'],['#322d40','#64505b','#fd722e'],['#324664','#517091','#af5c31'],['#273854','#47627c','#9cd8e0']];
 function cloth(id){
   const [base,light,shadow,trim,highlight]=suit[id];
   D('M-17 1 L-13 -9 -5 -11 13 -8 17 1 14 22 5 25 -13 23Z',base,3);
   D('M-12 -3 L-1 -8 12 -2 -8 7 -12 15Z',light);
   D('M-16 6 L-5 14 8 11 15 6 14 24 -13 23Z',shadow);
   if(id===1){
     D('M-16 4 L15 4 15 10 -16 10Z',trim,1.5);
     L(cream,1.5,[-14,7],[13,7]);L(dark,3,[2,0],[3,16]);
     R(-17,18,33,7,1,gold,2.2)
   }else if(id===2){
     D('M-11 -8 L-2 15 6 -9Z',navy,2);
     D('M-17 -4 L-6 -10 2 14 -10 6 -8 3Z',light,1.9);
     L('#3d2834',3.9,[-13,0],[12,16])
   }else if(id===3){
     D('M-15 2 L-7 -4 10 -4 17 2 11 15 -8 14Z','#354665',2.6);
     L('#51f1ec',2.1,[-9,3],[0,9],[9,3]);
     D('M-15 9 L-6 12 9 12 15 9 16 22 -16 22Z',base,2.4)
   }else L(dark,3,[-11,-3],[0,7],[11,-3]);
   R(-16,13,32,6.8,1.8,navy,2.2);
   R(-14,12,10.4,9.8,1.6,highlight,2.1);R(-12,14,6,2,1,'#ffdd91');
   if(id===3)D('M-20 -12 L-8 -14 10 -13 20 -8 17 1 12 0 8 5 3 3 -1 8 -7 4 -10 6 -16 2 -20 4Z','#f7fff5',2.8);
   else D('M-18 -10 L-6 -15 9 -14 18 -8 17 -1 8 2 2 6 -12 2 -18 -3Z',trim,3)
 }
 function bag(id){
   if(!id)return satchel({pack:[0,0],f:[0,1],flap:0,s:{turn:0}});
   if(id===1){
     R(-16,-16,32,32,3,'#521c2d',3.2);
     L(navy,5,[-16,-9],[-18,-23],[0,-26],[11,-15]);
     for(let x of [-8,8]){
       R(x-2,-25,6,6,1,red,2);R(x-7,-22,14,38,6,'#e9851b',3.1);
       R(x-5,-19,9,31,4,gold);L(sun,2.4,[x-3,-15],[x-3,-2]);R(x-7,-4,14,9,1,'#4b5761',1.8);
       R(x-4,-2,8,3,1,cream)
     }R(-7,-3,14,8,1,navy,1.8);R(-4,-1,8,3,1,red)
   }else if(id===2){
     R(-15,-13,30,30,4,'#77412e',3);R(-17,-7,34,12,3,'#b96933',2.7);
     R(-5,-3,10,10,2,'#e99828',2);R(-3,-1,6,3,1,'#ffda78');
     R(-20,-20,40,14,6,'#479da2',3);L('#8ce1d1',2.7,[-15,-16],[12,-16]);
     for(let x of [-11,8])R(x,-21,5,16,1,'#8c4721',2.1);
     O([-17,-13],4.5,5.5,'#367780',2);O([-17,-13],2,3,'#173943')
   }else{
     L(dark,3.4,[12,-11],[15,-31]);O([15,-31],2.6,2.6,'#44ebfe',1.5);
     D('M-18 -12 L-9 -21 11 -21 18 -15 17 12 11 17 -9 17 -18 11Z','#304064',3.4);
     for(let x of [-13,8]){
       R(x,-16,6,28,2,'#b4d9e5',1.8);R(x+1,-11,4,17,2,'#18eceb')
     }
     O([0,-1],10,12,'#3baabb',2.5);O([0,-1],6,8,navy,1.5);
     D('M1 -9 L-5 0 0 0 -2 7 5 -3 1 -3Z','#81fffe')
   }
 }
 function limb(kind,id){
   const [mat,hi,sh,trim,light]=suit[id],p=pants[id];
   const ext=(x,r1,r2,col,v,w=2.6)=>section([0,0],[x,0],r1,r2,col,v,w);
   if(kind==='arm'){
     ext(16,id===1?9:7.7,6.8,mat,hi);
     R(6,-6.4,4.8,12.7,1,trim,1.2);
     if(id===3){D('M-5 -7 L2 -10 5 -6 4 4 2 8 -5 5Z',sh,2);L('#77fffe',1.8,[-1,-5],[0,3])}
   }else if(kind==='cuff'){
     ext(14,6.7,5.6,sh,id===3?'#badae8':hi);
     R(7,-5.6,3.4,11.2,1,id===1?gold:mat,1.3)
   }else if(kind==='glove'){
     R(-6.2,-5.6,13,11.6,3,id===3?sh:navy,2.8);R(-4.5,-3.8,8.5,3,1.1,id===2?hi:light);
     L('#456981',1.4,[-3,2],[4,2]);O([-4,-4],3.1,2.7,sh,1.7)
   }else if(kind==='thigh'){
     ext(19,8.2,7.35,p[0],p[1]);
     if(id===2||id===1)R(6,-7,4,14,1,id===1?'#f8c83d':p[2],1.5)
   }else if(kind==='shin'){
     ext(18,6.7,6.4,p[0],p[1]);R(10,-6,4.2,12,1,p[2],1.4)
   }else if(kind==='knee'){
     R(-5.6,-5,11,10,3,p[2],2.5);L(id===3?cream:p[1],1.6,[-2.8,-2],[1.7,-2])
   }
 }
 function ribbon(id,j){
   let [col,lit,shade]=[[gold,sun,amber],['#fd4827','#ffbd54','#aa2727'],['#2198ac','#abf6ed','#226682'],['#ebfffa','#fff','#3cd9e3']][id];
   if(j)[col,lit]=[shade,col];
   D('M-1 -4 Q15 -5 29 -8 Q41 -10 56 -4 L49 -1 54 4 Q40 0 32 2 L16 5 0 4Z',col,2.7);
   D('M3 -2 L31 -7 43 -6 26 -4Z',lit);
   if(id===0)for(let i=0;i<4;i++)O([30+i*3,-3],.9,.9,'#8d5322');
   if(id===1)L(cream,1.8,[25,-1],[44,-2]);
   if(id===2)star([33,-3],3.3,cream,.9);
   if(id===3)P('#1688a4',[[29,-.8],[32,-6],[36,-6],[33,-1]])
 }
 // Names and pivots are also consumed by the Unity SpriteRenderer preview.
 function paint(ctx,name,id,i){
   c=ctx;c.lineCap='round';c.lineJoin='round';
   if(name==='head')return head(id,i*PI/8);
   if(name==='drum')return wheel();
   if(name==='gun'){
     if(id===5)return bat();
     const a=i*PI/8,v=unit(a),w=normal(v),cfg=Kit.guns[id];
     const n=Kit.lengthAt(id,a);
     const at=(d,l=0,z=0)=>off(add(add([0,0],v,d),w,l),0,z);
     rifle({long:n,at,dir:v},id);return
   }
   if(name==='coat')return cloth(id);
   if(name==='bag')return bag(id);
   if(name==='scarf')return ribbon(id,i);
   if(name==='shoe')return shoe({toe:i*PI/4,pitch:0,ank:[0,0]},id);
   if(name==='tail'){
     D('M-9 -4 L8 -5 11 20 7 18 4 29 -9 23Z','#8c4528',2.75);
     D('M-6 1 L2 2 -2 17 -4 12 -7 19Z','#d4883e');
     L('#4a2626',1.5,[6,8],[4,18]);return
   }
   limb(name,id)
 }
 return {paint}
})();
