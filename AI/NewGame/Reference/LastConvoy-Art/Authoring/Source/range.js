/* Deterministic movement clips. Pressed directions and live targets drive the
   same rig as the farm. Recorded poses also support exact backward stepping. */
const Drill=(()=>{
 const {PI,sin,cos,atan2,hypot,max,min,abs,round,ceil,floor}=Math,T=2*PI,A=PI/4;
 const C=Courier,sat=x=>min(1,max(0,x)),arrows=['→','↘','↓','↙','←','↖','↑','↗'],
  names=['右','右下','下','左下','左','左上','上','右上'],dur=[432,360,360,240],
  targets=['横跑换靶','急转身','绕靶攻击','八向总览','自由操作'];
 const index=a=>(round(a/A)%8+8)%8;
 function program(k,n){
   if(k===0)return [0,-floor(n/54)*A];
   if(k===1){
     const m=n<150?0:n<212?4:n<272?0:n<332?4:0;
     const a=n<42?0:n<96?4:n<150?8:n<212?12:16;
     return [m*A,a*A]
   }
   if(k===2){
     let a=-PI/2+T*n/360;
     return [a+PI/2,a]
   }
   return [0,0]
 }
 function descriptor(k,n){
   return k===0?'持续向右跑，依次瞄准八个方向':k===1?(n<150?'保持跑向，回身攻击':n<272?'急停换脚，同时反向攻击':'保持瞄准，反向蹬地'):k===2?'面向圆心，沿圆周移动':k===4?'点方向盘或拖动准星':'面朝八方，保持向右跑'
 }
 function init(m,a){
   return {s:C.spawn(a,m,Number(m!==null),.327),x:0,y:0,m,a,n:-1,shells:[],dust:[],last:null}
 }
 function advance(f,m,a,n,shots=true){
   const d=m===null?0:121/60,v=C.unit(m),s=f.s,dx=v[0]*d,dy=v[1]*d,prev=s.p;
   f.a=a;f.m=m;f.n=n;f.x+=dx;f.y+=dy;
   C.advance(s,dx,dy,a);
   if((s.p<prev||prev<.5&&s.p>=.5)&&s.run>.7&&s.brake<.8){
     let leg=C.layout(s).legs.find(l=>l.i===(s.p<prev?0:1));
     f.dust.push({x:f.x+leg.pt[0]*C.U,y:f.y+leg.pt[1]*C.U,t:n,dx:-v[0],dy:-v[1]})
   }
   f.dust=f.dust.filter(z=>n-z.t<15);
   s.strike=Kit.selection[5]===5&&shots?Melee.at(n):null;
   if(shots&&Kit.selection[5]!==5&&C.settled(s)&&s.shot>=(Kit.selection[5]===4?.78:.163)){
     C.fire(s);
     const q=C.layout(s);
     const tip=C.muzzle(q,f.x,f.y);
     f.last={tip,t:n,a:s.a};
     const p=q.at(q.long*.29);
     f.shells.push({x:f.x+p[0]*C.U,y:f.y+p[1]*C.U,t:n,ang:s.a,dx:-sin(s.a)*.83-.5*cos(s.a),dy:cos(s.a)*.7-.38*sin(s.a)});
   }
   f.shells=f.shells.filter(z=>n-z.t<29);
   return f
 }
 function copy(f){return {...f,s:{...f.s,lock:f.s.lock.map(p=>p&&[...p])},dust:[...f.dust],shells:[...f.shells]}}
 const takes=[];
 function tape(k){
   const key=k+"-"+Kit.selection[5];if(!takes[key]){
     const f=init(...program(k,0)),arr=[];
     for(let n=0;n<dur[k];n++)arr.push(copy(advance(f,...program(k,n),n)));
     takes[key]=arr
   }
   return takes[key]
 }
 return {tape,program,advance,copy,init,descriptor,targets,index,names,dur,arrows,A}
})();

const Track=(()=>{
 const {cos,sin,PI,min,max,atan2,hypot,floor,abs,round}=Math;
 const T=2*PI,ink='#10182b',lime='#bff071',aqua='#61dfde',paper='#fff2ca',gold='#ffcc0c',
  chalk='#fffae6',red='#f24c27',fog='#748192',coal='#24324a';
 const C=Courier,N=Drill,unit=a=>[cos(a),sin(a)],at=(p,v,k)=>[p[0]+v[0]*k,p[1]+v[1]*k];
 let ctx;
 function box(x,y,w,h,col){ctx.fillStyle=col;ctx.fillRect(x,y,w,h)}
 function label(s,x,y,z,col=ink,align='left',weight=800,font='Arial'){
   ctx.textBaseline='alphabetic';ctx.textAlign=align;
   ctx.font=weight+' '+z+'px '+font+',"PingFang SC","Microsoft YaHei","Noto Sans CJK SC",sans-serif';
   ctx.fillStyle=col;ctx.fillText(s,x,y)
 }
 function line(a,b,w,col){ctx.beginPath();ctx.moveTo(...a);ctx.lineTo(...b);ctx.lineWidth=w;ctx.strokeStyle=col;ctx.stroke()}
 function ring(x,y,r,col,w=0,ry=r){
   ctx.beginPath();ctx.ellipse(x,y,r,ry,0,0,T);
   if(w){ctx.lineWidth=w;ctx.strokeStyle=col;ctx.stroke()}else{ctx.fillStyle=col;ctx.fill()}
 }
 function shape(pts,col,width=0,edge=ink){
   ctx.beginPath();for(let p of pts)ctx.lineTo(...p);ctx.closePath();
   if(col){ctx.fillStyle=col;ctx.fill()}if(width){ctx.lineWidth=width;ctx.strokeStyle=edge;ctx.stroke()}
 }
 function clipped(x,y,w,h){ctx.save();ctx.beginPath();ctx.rect(x,y,w,h);ctx.clip();ctx.translate(x,y)}
 function arrow(x,y,a,r,col,width=4){
   const d=unit(a),base=[x,y],end=at(base,d,r),l=[-d[1],d[0]],v=at(end,d,-width*3);
   line(base,at(end,d,-width),width,col);
   shape([at(v,l,width*1.5),end,at(v,l,-width*1.5)],col)
 }
 function tag(text,x,y,w,h,fill,fg,font=18){
   shape([[x+7,y],[x+w,y],[x+w-7,y+h],[x,y+h]],fill);
   label(text,x+w/2,y+h*.68,font,fg,'center')
 }
 // The road is a tiled ink illustration. Scroll it by the exact game distance.
 let tile=null;
 function makeRoad(){
   if(tile)return tile;
   const keep=ctx;
   tile=document.createElement('canvas');tile.width=1320;tile.height=900;
   ctx=tile.getContext('2d');let seed=3876;
   function random(){return ((seed=(Math.imul(seed,1664525)+1013904223)>>>0)/4294967296)}
   box(0,0,1320,900,'#bfc5bc');
   for(let i=0;i<90;i++){
     let x=random()*1320,y=random()*900,m=22+random()*144;
     shape([[x,y],[x+m,y-3],[x+m*.78,y+3],[x-m*.5,y+3]],i%2?'#fff5cd1f':'#6c737d10')
   }
   for(let j=0;j<3;j++){
     const x=[130,693,979][j],y=[320,586,136][j];
     for(let i=0;i<4;i++)line([x,y+i*13],[x+215,y-34+i*13],i===2?2:6,'#1d31400c')
   }
   for(let j of [0,1]){
     box(0,242+j*29,1320,21,'#f8bf42');box(0,242+j*29,1320,3,'#ffe087');
     box(0,261+j*29,1320,2,'#b48f4c');
   }
   for(let x=0;x<1320;x+=440){
     box(x,619,199,13,'#ebe5c7');
     for(let i=0;i<12;i++)box(x+random()*210,620+random()*10,13,3,'#bfc5bc')
   }
   for(let i=0;i<230;i++){
     const x=random()*1320,y=242+random()*48;
     box(x,y,random()*13,random()*5,'#afb29daf')
   }
   for(let j=0;j<16;j++){
     let x=64+random()*1040,y=82+random()*740;
     for(let i=0;i<8;i++){
       let next=[x+random()*21,y+(random()-.5)*28];
       line([x,y],next,1+(7-i)*.23,'#58646868');
       if(i===3)line([x,y],[x+3,y-12],1.5,'#5d68655e');
       [x,y]=next
     }
   }
   for(let i=0;i<4600;i++){
     let x=random()*1320,y=random()*900;
     box(x,y,random()*6+.4,random()*2+.4,i%2?'#fff9d945':'#20364324')
   }
   for(let j=0;j<18;j++){
     const x=20+random()*1160,y=16+random()*811;
     for(let i=0;i<11;i++)for(let k=0;k<5;k++)ring(x+8*i+4*k,y+7*k,2.15-.34*k,'#1d2f3716')
   }
   ctx=keep;return tile
 }
 function road(x,y,w,h,sc){
   let t=makeRoad(),sh=-.095;box(0,0,w,h,"#bfc5bc");
   const ratio=sc/4.45;
   ctx.save();ctx.transform(ratio,ratio*sh,0,ratio,0,0);
   const startX=-((x*sc/ratio)%1320+1320)%1320,startY=-(((y-sh*x)*sc/ratio+42)%900+900)%900;
   for(let a=startX;a<=w/ratio;a+=1320)for(let b=startY;b<=(h-sh*w)/ratio;b+=900)
      ctx.drawImage(t,a,b,1321.5,901.5);
   ctx.restore()
 }
 function flash(at,a,r,c=gold){
   let pts=[];
   for(let i=0;i<14;i++){
     let ang=a+i*PI/7,rad=i%2?r*.24:i===0?r*1.38:i===2||i===12?r*.89:r*.68;
     pts.push([at[0]+cos(ang)*rad,at[1]+sin(ang)*rad])
   }
   shape(pts,c,max(1,r*.068));
   shape(pts.map(p=>[at[0]*.36+p[0]*.64,at[1]*.36+p[1]*.64]),chalk)
 }
 function target(x,y,angle,k,hit=9){
   ctx.save();ctx.translate(x,y);ctx.scale(k,k);
   const bounce=sin(min(1,hit/.17)*PI);
   ctx.rotate(.075-.14*bounce);ctx.scale(1-.12*bounce,1-.12*bounce);
   ring(0,4,24,'#2b304641');ring(0,0,22,paper);ring(0,0,22,ink,3);
   ring(0,0,15.7,red,5.5);ring(0,0,7.2,red);ring(0,0,3,paper);
   for(let j=0;j<4;j++){
     let d=unit(j*PI*.5);
     line(at([0,0],d,26),at([0,0],d,34),3,ink)
   }
   if(hit<.14){
     ctx.rotate(angle);
     for(let i=0;i<4;i++){
       const a=-.96+i*.64;
       const L=19+hit*210;
       const v=unit(a);
       line(at([0,0],v,L),at([0,0],v,L+17*(1-hit/.14)),3.4,ink);
       line(at([0,0],v,L),at([0,0],v,L+14*(1-hit/.14)),1.7,chalk)
     }
   }
   ctx.restore()
 }
 function heroGround(frame,x,y,z){
   const s=frame.s;
   ring(x+4*z,y+z,16.4*z,'#29304326',0,5.8*z);
   ring(x,y+.8*z,12.8*z,'#19203863',0,3.2*z);
   for(let puff of frame.dust){
     let age=(frame.n-puff.t)/15,xx=x+z*(puff.x-frame.x),yy=y+z*(puff.y-frame.y);
     for(let j=0;j<3;j++){
       const r=z*(1-age)*(j===0?.85:1.5);
       ring(xx+z*(j-1+7*puff.dx)*age,yy+z*(j*1.6-3+5*puff.dy)*age,r,'#fffae099',0,r*.62)
     }
   }
 }
 function casings(frame,x,y,z){
   for(let mark of frame.shells){
     const age=(frame.n-mark.t)/60,u=age/.48;
     ctx.save();ctx.translate(x+z*(mark.x-frame.x+age*mark.dx*61),
       y+z*(mark.y-frame.y-83*age+255*age*age+mark.dy*age*23));
     ctx.rotate(mark.ang+age*22);
     const w=max(.87,z*1.1);
     ctx.globalAlpha*=min(1,(1-u)*5);
     box(-w,-w*.52,2*w,w,ink);box(-w*.77,-w*.27,1.4*w,w*.56,gold);ctx.restore()
   }
 }
 function lob(frame,q,pt,goal,tip,sc){
   const t=frame.s.shot;
   if(t>=.78||!frame.last)return;
   const {tip:b,a}=frame.last;
   const [x,y]=[pt[0]+(b[0]-frame.x)*sc,pt[1]+(b[1]-frame.y)*sc];
   const rad=hypot(goal[0]-pt[0],goal[1]-pt[1]+sc*17.5);
   const [u,v]=abs(C.delta(a,frame.a))<.24?goal:at([pt[0],pt[1]-sc*17.5],unit(a),rad);
   Volley.muzzle(ctx,x,y,a,sc,t);
   if(t<.34)Volley.shell(ctx,{x,y,u,v,height:rad*.215},t/.34,sc*.86);
   else Volley.boom(ctx,u,v,t-.34,sc*18)
 }
 function training(frame,w,h,sc=4.45,live=false){
   const s=frame.s,a=frame.a,pt=[w*.50,h*.63],d=unit(a),k=min(w/820,h/600),n=frame.n;
   const position=[pt[0],pt[1]-sc*17.5],rad=1/hypot(d[0]/(w*.381),d[1]/(h*.335));
   const goal=at(at(position,d,rad),[-d[1],d[0]],C.sight(s,a)*sc);
   const q=C.layout(s),tip=C.muzzle(q,...pt,sc*C.U);
   const time=s.shot,hit=abs(C.delta(a,frame.last?.a??a))>.32?1:time;
   road(frame.x,frame.y,w,h,sc);
   if(frame.m!==null){
     const v=unit(frame.m);
     for(let j=-1;j<=1;j+=2){
       let b=at(pt,v,-13*sc);
       b[0]+=v[1]*7*sc*j;b[1]-=v[0]*7*sc*j;
       line(b,at(b,v,-sc*13),sc*.47,'#fbebc587');
       line(at(b,v,-sc*14),at(b,v,-sc*17),sc*.47,'#fbebc587')
     }
   }
   heroGround(frame,...pt,sc);
   if(q.bat){
     const p=[pt[0]+cos(a)*47*sc,pt[1]-17*sc+sin(a)*33*sc];
     if(q.bat.active)target(...p,a,k,q.bat.age>=0?q.bat.age/60:1);
     C.draw(ctx,s,...pt,C.U*sc,q);
     Melee.impact(ctx,...p,q.bat.age,q.bat.k,.48*sc,a);return
   }
   target(...goal,a,k,q.gunId===4?(hit<.34?1:hit-.34):hit);
   let aligned=hit<.11,up=q.dir[1]<-.29;
   const fire=()=>{
     if(q.gunId===4)return lob(frame,q,pt,goal,tip,sc);
     if(aligned){
       const remaining=1-hit/.11;
       ctx.save();ctx.globalAlpha*=min(1,remaining*1.6);
       let p=at(tip,[goal[0]-tip[0],goal[1]-tip[1]],max(0,1.15-1.63*remaining));
       line(p,goal,5.3*k,ink);line(p,goal,3*k,gold);line(p,goal,1.4*k,chalk);
       if(time<.065)flash(tip,s.a,(.38+remaining*.62)*sc*8.1,Kit.guns[q.gunId].color);
       if(time<.09)flash(goal,s.a+2,k*(1-hit/.09)*23,red);
       ctx.restore()
     }
   };
   if(up)fire();C.draw(ctx,s,...pt,C.U*sc,q);if(!up)fire();
   if(q.gunId!==4)casings(frame,...pt,sc)
 }
 function farm(frame,w,h){
   const {s,a}=frame;
   const ix=min(1064,max(216,frame.x+246)),iy=min(598,max(200,frame.y+430));
   const img=$('yard');
   ctx.drawImage(img,(ix-w*.5)*img.naturalWidth/1280,(iy-h*.57)*img.naturalHeight/720,w*img.naturalWidth/1280,h*img.naturalHeight/720,0,0,w,h);
   const x=w*.5,y=h*.57,p=[x,y-18],d=unit(a),r=1/hypot(d[0]/(w*.362),d[1]/(h*.318));
   const dest=at(at(p,d,r),[-d[1],d[0]],C.sight(s,a)),q=C.layout(s),tip=C.muzzle(q,x,y);
   heroGround(frame,x,y,1);ring(x,y,19,ink,4,7);ring(x,y,19,gold,2,7);
   if(q.bat){
     const p=[x+cos(a)*47,y-17+sin(a)*33];
     target(...p,a,.44,q.bat.age>=0?q.bat.age/60:1);C.draw(ctx,s,x,y,C.U,q);
     Melee.impact(ctx,...p,q.bat.age,q.bat.k,.48,a);return
   }
   target(...dest,a,.44,q.gunId===4?(s.shot<.34?1:s.shot-.34):s.shot);
   if(q.gunId===4)lob(frame,q,[x,y],dest,tip,1);
   else
   if(s.shot<.078&&abs(C.delta(a,s.a))<.34){
     line(tip,dest,3.8,ink);line(tip,dest,2,gold);line(tip,dest,.87,chalk);flash(tip,s.a,8,Kit.guns[q.gunId].color);flash(dest,a,10)
   }
   C.draw(ctx,s,x,y,undefined,q);if(q.gunId!==4)casings(frame,x,y,1);
   shape([[x-6,y-57],[x+6,y-57],[x,y-50]],gold,1.9)
 }
 function compass(x,y,a,color,title,stop){
   const current=a===null?-1:N.index(a);
   label(title+'   '+(current<0?'停步':N.names[current]),x,y-91,19,color,'center');
   ring(x,y,66,'#18263c');ring(x,y,62,'#425067',1.5);
   for(let i=0;i<8;i++){
     const p=at([x,y],unit(i*N.A),62),hit=current===i;
     ring(...p,16.9,hit?color:'#33415a');
     arrow(...at(p,unit(i*N.A),-8),i*N.A,16,hit?ink:chalk,2.5)
   }
   if(current>=0)arrow(x,y,a,41,color,4.8);
   ring(x,y,11,ink);ring(x,y,8,color);
   if(stop)box(x-4,y-4,8,8,ink);else ring(x,y,3.9,ink)
 }
 function panelButton(x,y,w,title,key,col){
   box(x,y,w,39,coal);box(x,y,3,39,col);box(x+13,y+8,25,23,ink);
   label(key,x+25.5,y+26,16,col,'center',800,'monospace');label(title,x+w*.6,y+26,17,paper,'center')
 }
 function grid(w,h,n,tagged=true,trackDir=0){
   const cw=w/4,ch=h/2;
   box(0,0,w,h,ink);
   for(let k=0;k<8;k++){
     const row=k>>2,col=k%4;
     const id=[5,6,7,0,4,3,2,1][k];
     const a=id*N.A,d=unit(a);
     const x=col*cw,y=row*ch,u=trackDir===null?0:121*n/60;
     const r=trackDir===null?0:1;
     const s=C.spawn(a,trackDir||0,r,(u/55+.388)%1);s.clock=n/60;s.shot=(n+id*2)%(Kit.selection[5]===4?47:16)/60;
     if(Kit.selection[5]===5)s.strike=Melee.at(n);
     const sc=Kit.selection[5]===5?min(cw/126,ch/106):min(cw/80,ch/93),pt=[cw*.5,ch*.672],q=C.layout(s),tip=C.muzzle(q,...pt,sc*C.U);
     clipped(x,y,cw-4,ch-4);
     box(0,0,cw,ch,(k+row)%2?'#ffda76':'#ffefc7');
     for(let v=0;v<8;v++)for(let i=0;i<9-v;i++)ring(cw-12-7*i,8+v*7,1.65-v*.14,'#a35f253c');
     ctx.save();ctx.globalAlpha=.27;
     line([0,pt[1]+3],[cw,pt[1]+3],1.5,'#765335');
     for(let k=-4;k<=4;k++){
       let u0=(u*sc)%52,b=cw/2+52*k-u0;
       line([b,pt[1]+3],[b,pt[1]+9],1.8,ink)
     }
     ctx.restore();
     ring(...pt,13.5*sc,'#291c3238',0,sc*4.1);
     const shot=()=>{
       if(q.bat)return;
       if(q.gunId===4)return Volley.muzzle(ctx,...tip,a,sc,s.shot);
       if(s.shot<.083){
         ctx.save();ctx.globalAlpha*=1-s.shot*7;
         const end=at(tip,d,sc*36);
         line(tip,end,3.5,ink);line(tip,end,1.8,chalk);
         flash(tip,a,(11-s.shot*70)*sc);
         ctx.restore()
       }
     };
     if(d[1]<-.3)shot();
     C.draw(ctx,s,...pt,sc*C.U,q);
     if(d[1]>=-.3)shot();
     const badge=min(cw/310,ch/278);
     if(tagged){
       ctx.save();ctx.translate(cw/2,ch-31*badge);ctx.scale(badge,badge);
       tag(' ', -57,-20,114,36,ink,gold);
       arrow(-31-10*d[0],-2-10*d[1],a,20,gold,3.2);
       label(N.names[id],12,5,19,paper,'center');ctx.restore()
     }
     ctx.restore()
   }
 }
 function set(c){ctx=c}
 function view(frame,k,n,paused,slow,progress){
   box(0,0,1280,720,ink);
   if(k===3){
     grid(1284,556,n,true);
     arrow(28,586,0,39,gold,4.4);
     label('持续向右跑，分别朝八个方向攻击',86,593,20,paper);
     label('点选任意一格进入自由操作',1254,593,18,aqua,'right')
   }else{
     clipped(0,0,842,612);training(frame,842,612);
     tag('0'+(k+1)+'    '+N.targets[k],20,19,168,44,ink,paper,22);
     const mode=frame.m===null?'停步':N.names[N.index(frame.m)];
     const aim=N.names[N.index(frame.a)];
     const subtitle=N.descriptor(k,n);
     tag(subtitle,21,556,subtitle.length*18+46,37,ink,paper,17);
     if(k===1){
       const turning=Math.abs(C.delta(frame.s.a,frame.a))>.09;
       const text=turning?'转身中':frame.m!==null&&cos(frame.m-frame.a)<-.78?'后退攻击':'向前攻击';
       tag(text,686,556,134,37,turning?red:gold,turning?paper:ink,17)
     }
     ctx.restore();
     clipped(852,0,428,270);farm(frame,428,270);tag('实战大小   /   1×',12,12,147,32,ink,paper,16);ctx.restore();
     box(852,280,428,332,'#192338');
     line([1065,304],[1065,519],1.2,'#324156');
     compass(959,401+27,frame.m,gold,'移动',true);compass(1172,428,frame.a,aqua,'瞄准',false);
     panelButton(876,530,178,'反向跑','R',gold);panelButton(1076,530,179,'回身攻击','Q',aqua);
     label('点击方向盘试跑，点移动盘中心停步',1066,598,15,'#b7c6d5','center',600)
   }
   if(paused||slow)tag(paused?'暂停  /  '+String(n).padStart(3,'0')+' F':'¼  慢放',k===3?1106:674,19,149,41,ink,gold,17);
   box(23,630,1234,4,'#37445c');
   if(progress>=0){box(23,630,progress*1234,4,gold);ring(23+progress*1234,632,6,gold)}
 }
 return {set,view,training,grid,farm,box,label,tag,arrow,line,ring,shape,clipped,road}
})();
