// Draw with: node Tools/FarmArt/draw.cjs   (tested with @napi-rs/canvas 1.1.1).
// Coordinates are Route 07 logical px. Sprites are 2x; the small grounding shadows
// belong to each silhouette. The walkable footprints live in the map generator.
const { createCanvas, Path2D } = require('@napi-rs/canvas');
const { readFileSync, writeFileSync, mkdirSync, existsSync } = require('fs');
const { join, resolve } = require('path');
const { randomUUID } = require('crypto');
const { tmpdir } = require('os');
const root = resolve(__dirname, '../../Assets/LastConvoy');
const out = join(root, 'Resources/FarmProps');
const proof = createCanvas(1040,544), page = proof.getContext('2d');
page.fillStyle='#91835c'; page.fillRect(0,0,1040,544);
let c, seed, w, h;
function rand(n=1) {
  seed = (Math.imul(1664525,seed) + 1013904223) >>> 0;
  return n * seed / 4294967296;
}
function pick(arr) { return arr[Math.floor(rand(arr.length))]; }
const k='#0e1422', dusk='#1a1e2f', white='#fff0ce', tan='#d6b18b', rust='#b34828',
      yellow='#ffb926', steel='#527678', pine='#11353c', teal='#245752';
function stamp(x,y,fn,a=0,sx=1,sy=sx) {
  c.save(); c.translate(x,y); c.rotate(a); c.scale(sx,sy); fn(); c.restore();
}
function draw(path,color,edge=0,ink=k){
  if(color){ c.fillStyle=color; c.fill(path) }
  if(edge){ c.strokeStyle=ink; c.lineWidth=edge; c.stroke(path) }
}
function shape(f,d,l=0,s=k){ draw(new Path2D(d),f,l,s) }
function stroke(s,l,d){ shape(null,d,l,s) }
function poly(f,q,l=0,s=k){ shape(f,'M'+q.join(' ')+'Z',l,s) }
function line(s,l,...q){ stroke(s,l,'M'+q.join(' ')) }
function box(f,x,y,W,H,l=0,s=k) {
  const p=new Path2D(); p.rect(x,y,W,H); draw(p,f,l,s)
}
function oval(f,x,y,rx,ry,l=0,s=k) {
  const p=new Path2D(); p.ellipse(x,y,rx,ry,0,0,Math.PI*2); draw(p,f,l,s)
}
function clip(d,fn) {
  c.save(); c.clip(new Path2D(d)); fn(); c.restore()
}
function shadow(x,y,rx,ry){
  oval('#15162a50',x,y,rx,ry);
  oval('#11162a90',x-2,y,rx*.88,ry*.8);
}
function chip(x,y,a,b,f) {
  poly(f,[x,y,x+a*.48,y-.7*b,x+a,y-b,x+a*.93,y,x+a*.3,y+.5*b])
}
function scuff(x,y,W,H,n,pal=[rust,k,tan,white],a=4,b=1.5){
  for(let i=0;i<n;i++)
    chip(x+rand(W),y+rand(H),.7+rand(a),.5+rand(b),pick(pal))
}
function hatch(x,y,W,H,step=3.5,col='#15183290'){
  for(let i=x;i<x+W;i+=step) line(col,1,i,y,i-3,y+H+rand(3));
}
function beam(x,y,X,Y,col=tan,size=6,edge=2,lit=white){
  line(k,size+edge*2,x,y,X,Y); line(col,size,x,y,X,Y);
  line(lit,size*.26,x-1,y-size*.25,X-1,Y-size*.25)
}
function nails(x,y,rx=1.4){
  oval(k,x,y,rx,rx); oval(white,x-.4,y-.5,rx*.45,rx*.45)
}
function tuft(x,y,r=1){
  stamp(x,y,()=>{
    for(let i=0;i<9;i++){
      let a=-11+rand(22), b=a*.45, H=6+rand(13);
      shape(i<5?pine:pick(['#b4a728','#78862a','#d7b332']),
        'M'+(b-2)+' 0 Q'+a+' '+(-H*.88)+' '+(a*1.6)+' '+(-H)+' Q'+a+' '+(-H*.65)+' '+(b+3)+' 0Z');
    }
  },0,r)
}
function grass(x,y,count,step=11){
  for(let i=0;i<count;i++) tuft(x+step*i, y+rand(2),.39+rand(.5))
}
function boards(x,y,W,H,pal,pitch,shade,side){
  for(let i=0;i<W;i+=pitch){
    const xx=i+x,ww=Math.min(W-i,pitch);
    box(pick(pal),xx,y,ww,H,1.6,shade);
    line(side,1.1,xx+2,y+rand(H*.4),xx+2,y+H*.86);
    for(let j=0;j<6;j++){
      const u=xx+rand(ww),v=y+rand(H);
      chip(u,v,rand(2),Math.min(rand(11),v-y),pick([shade,side,'#14102470']));
    }
  }
}
function barnDoor(x,y,W,H){
  stamp(x,y,()=>{
    box(k,-5,-5,W+10,H+10,1);
    boards(0,0,W,H,['#c74931','#953120','#b43927'],W/5,'#4c1b24','#ec754a');
    poly('#1c122e73',[1,0,W,0,W,12,W-4,9,0,17]);
    const thick=Math.max(3, W*.092);
    for(const q of [[3,3,W-3,H-3],[3,H-3,W-3,3],[0,0,0,H],[W,0,W,H],[0,0,W,0],[0,H,W,H]])
      beam(...q,tan,thick,1.5);
    for(const a of [0,W]) for(const b of [0,H]) nails(a,b);
    scuff(0,-2,W,4,9,[rust,white,k]);
    scuff(0,H-3,W,4,6,[rust,white,k]);
  })
}
function barn(){
  shadow(160,189,151,21);
  box('#582126',20,95,280,104,5);
  const wall='M22 115L160 50 298 115V191L21 194Z';
  clip(wall,()=>{
    boards(21,48,280,146,['#ab3927','#ce4931','#c0412b','#b43b2d','#d05336'],14,'#501722','#ef8359');
    hatch(19,174,288,22);
    scuff(22,94,278,100,97,['#621923','#ee9665','#feab70','#862329']);
    poly('#341428ac',[20,113,161,52,300,112,300,136,237,102,190,94,140,72,64,119,20,136]);
    for(let i=0;i<19;i++) hatch(35+i*14,70+Math.abs(i-9)*6,10,7);
    for(let x=27;x<301;x+=14) nails(x,184,1);
  });
  for(const x of [23,296]) beam(x,115,x,194,'#9c4b36',7,2,tan);
  const roof='M5 119 L46 40 L161 4 L271 40 L315 119 L161 54 Z';
  shape('#aa9180',roof,5);
  clip(roof,()=>{
    poly('#cdc0ab',[3,125,40,38,159,2,161,53]);
    poly('#746b6e',[159,0,277,38,320,122,161,53]);
    for(let i=0;i<2;i++)stamp(160,4,()=>{
      for(let n=0;n<7;n++){
        let u=n*18.7;
        let v=u*.325;
        poly(pick(i?['#ffffff24','#11203344','#c895852f']:['#ffffff35','#431a2135','#e5ac843f']),
          [u,v,u+17,v+5,(u+17)*1.34,65+v*1.4,u*1.34,58+v*1.4]);
        line(k,1.7,u,v,u*1.37,62+v*1.52); line(i?'#d2b8a0':white,1.4,u+2,v,u*1.37+2,62+v*1.52);
      }
      line('#412128',1.6,0,24,156,80); line(tan,2,0,26,156,82);
      scuff(0,5,155,113,200,[rust,tan,'#543640',white,rust],5,1.5);
      for(let n=0;n<19;n++) {
        let u=rand(135);line('#913a2480',2,u,u*.34,u+rand(6),u*.34+rand(15))
      }
    },0,i?1:-1,1);
  });
  stroke(k,4,roof);
  line(k,11.5,8,118,160,54,312,118);
  line(tan,7,8,118,160,54,312,118);
  line('#f7dfb8',1.4,160,51,310,115);
  line(white,1.5,10,114,159,50);
  for(let x=15;x<303;x+=7){
    if(rand()>.4)chip(x,53+Math.abs(160-x)*.425,rand(7),1.5,pick([rust,white,k]));
  }
  barnDoor(142,74,36,26);
  box('#0b0e20',114,125,92,75,4);
  for(let i=0;i<11;i++) box('rgba(197,136,96,'+(.01+i*.012)+')',115,146+5*i,90,54-5*i);
  hatch(113,170,89,21,3,'#090c1955');
  poly('#8f6559',[115,198,130,189,145,191,149,188,166,193,178,191,203,199]);
  beam(92,116,228,116,tan,7);
  scuff(94,114,125,4,22);
  barnDoor(51,129,61,66); barnDoor(208,129,61,66);
  for(const x of [87,231])stamp(x,103,()=>{
    stroke(k,3,'M0 0V-8 Q0 -16 4 -13 Q7 -11 5 -7');
    oval(yellow,0,2,10,4,2); shape('#546072','M-12 1 Q-7 -14 5 -8 Q10 -6 12 1Z',2.8);
    line(white,1.5,-7,-2,-4,-6,-2,-6); oval(white,0,3,4,1);
  });
  grass(22,200,3); grass(274,200,3);
}
function silo(){
  shadow(55,159,54,21);
  const body='M10 53 H100 V152 C100 181 10 181 10 152 Z';
  shape('#a6998e',body,5);
  clip(body,()=>{
    for(let [x,W,col] of [[10,9,'#434051'],[19,5,'#766c6e'],[25,19,'#d2bc9d'],[29,6,'#ffebbf'],[49,10,'#e0c7ac'],[70,20,'#726978'],[89,11,'#413e50']])
      box(col,x,45,W,137);
    for(let x=13;x<106;x+=6){
      line('#27213455',1,x,66,x,174); line('#ffdcb938',.8,x+1,76,x+1,168)
    }
    for(let y=52;y<165;y+=18){
      const rib='M8 '+y+' q46 27 95 0';
      stroke(k,3.3,rib); stamp(0,-2,()=>stroke(tan,1.5,rib));
      for(const x of [22,54,75,89]){
        let a=y+13-.0059*(53-x)**2;
        chip(x,a+2,2,rand(9)+2,rust); nails(x,a,1.4)
      }
    }
    poly('#03092565',[5,46,98,43,101,68,80,83,44,86,18,81,10,74]);
    scuff(12,52,88,109,95,[rust,'#695057',white],3);
    hatch(77,144,26,22,2);
    hatch(9,137,22,21,3);
  });
  stroke(k,4,body);
  const roof='M4 48 L51 10 H61 L106 48 Q103 64 56 66 Q11 65 4 48Z';
  shape('#827781',roof,4);
  clip(roof,()=>{
    poly('#d9c7ab',[10,47,55,10,66,71,13,71]);
    poly('#564e60',[55,10,108,47,100,67]);
    for(let i=0;i<=8;i++){
      let x=7+i*12;
      line(k,1.6,55,9,x,69-.006*(x-55)**2); line(white,1,56,10,x+2,69-.006*(x-55)**2)
    }
    scuff(8,13,96,57,52,[white,rust,k],3,1.2)
  });
  oval('#d2af8e',55,12,12,5,2.5); oval('#ddd1b9',55,8,8,4,2.3);
  grass(14,171,2); grass(84,172,2)
}

function shutter(x,y){
  stamp(x,y,()=>{
    box('#322634',-24,-2,49,42,1.8);
    for (let u of [-24,15]){
      box('#156062',u,0,10,34,1.8);
      for(let v=4;v<34;v+=4){
        line(k,1.5,u+2,v,u+8,v); line('#90b9a2',1,u+1,v-1,u+7,v-1);
      }
    }
    box('#091523',-12,0,25,34,4,white);
    poly('#2a4a59',[-11,2,-2,2,-1,8,-4,15,-11,11]);
    box('#234250',4,2,8,10);
    stroke(tan,2.2,'M0 0 V34 M-10 15 H10');
    stroke('#adcdd4',1,'M-11 12 L-4 4 M3 11 L9 5 M10 18 L6 20 9 27');
    box(tan,-17,34,34,5,1.6);
    line(white,1.4,-15,33,14,33)
  })
}
function shed(){
  shadow(129,149,125,17);
  box('#584338',14,62,230,94,4);
  for(let y=64;y<=145;y+=7){
    box(pick(['#c79865','#d4b787','#d3ac7c','#cba779']),15,y,228,8,1.3,'#513838');
    line('#f4d6a1',1.5,17,y+1,241,y+1);
    scuff(18,y+2,218,4,14,['#78473b','#ffe7bb','#bc8d62'],7,1)
  }
  poly('#2c173468',[15,68,242,59,242,93,15,102]);
  hatch(17,135,226,12,4);
  beam(17,64,17,147,white,6);beam(241,64,241,147,white,6);
  box('#48313a',83,92,88,57,4);
  boards(86,96,83,52,['#87512f','#bb7148','#9d4b31'],12,'#432632','#efa269');
  box('#172330',109,105,37,41,4);
  box('#724843',115,109,27,38,2);
  box('#acc6af',119,112,18,12,2);
  line('#f1cfa2',1.7,118,119,137,119); line(tan,2,128,112,128,123);
  nails(136,132,1.8);
  shutter(52,99); shutter(203,99);
  for(let x of [58,212])stamp(x,116,()=>{
    beam(-18,0,16,0,'#ad7b56',5,1.5); nails(-15,0); nails(15,0);
  },x>150?.28:-.26);
  box('#216264',188,8,23,47,3);
  box('#286468',185,5,28,9,3);
  box('#77958a',190,15,6,13);
  line('#e0ca9e',2,188,7,209,7);
  const roof='M5 74L24 21L231 21L252 74Z';
  shape('#29606a',roof,5);
  clip(roof,()=>{
    for(let y=21;y<74;y+=10){
      for(let p=1+rand(20);p<270;p+=17){
        let s=(p-129)*.03;
        poly(pick(['#376e72','#305b64','#32616d','#28485b','#325962','#487374']),
          [p,y,p+17,y,p+17+s,y+11,p+s,y+11],1,'#18283a');
        line('#9fb39d',1.1,p+s+1,y+9,p+s+8+rand(7),y+9)
      }
    }
    scuff(20,25,212,49,87,['#f3cf95',rust,'#83b293','#161b2b'],4,.65)
  });
  beam(24,21,231,21,steel,5,1.8,'#a1d9c3');
  beam(6,75,252,75,'#ceae81',6);
  scuff(7,75,241,2,43,[rust,'#473934',white]);
  // Pitched porch overhang, louvered attic and chipped steps.
  for(let x of [85,172]){
    beam(x,78,x,152,'#dcb582',8,2);
    line('#503631',1,x+2,105,x+2,139);
    box('#41716b',x-6,141,12,12,2);
    line('#9fbe97',1.5,x-4,144,x,144)
  }
  poly('#233d4b',[71,91,82,69,129,33,175,69,185,91],4);
  poly('#b4603f',[78,91,129,49,180,91],2.5);
  for(let y=58;y<90;y+=6){
    line('#703332',1.4,129-(y-49)*1.17,y,129+(y-49)*1.17,y)
  }
  oval(dusk,129,75,10,10,2.5,tan);
  for(let y of [71,75,79]) line(steel,1.4,122,y,136,y);
  for(const x of [73,185]) beam(x,91,129,47,'#e1b58a',5);
  beam(75,93,183,93,'#dfbd90',6);
  line(white,1,74,91,128,46);
  scuff(80,92,93,2,12);
  for(let i=0;i<3;i++){
    box(pick(['#99694e','#b48262']),95-3*i,147+5*i,66+6*i,5,1.5);
    line('#e4c699',1,97-3*i,148+5*i,156+i*3,148+5*i)
  }
  grass(18,156,6); grass(186,155,5)
}
function gasPump(x,y,paint){
  stamp(x,y,()=>{
    // Rubber hose and nozzle.
    stroke(k,5,'M-14 22 Q-28 15 -25 37 C-26 56 -37 60 -30 70 Q-22 78 -13 66');
    stroke('#ad7857',1.7,'M-23 23 C-29 26 -19 48 -29 56 Q-35 69 -25 70');
    line(k,4,-24,21,-23,35);line(tan,1,-24,23,-23,33);
    box('#5e645d',-19,68,40,7,3);
    poly(paint,[-16,2,9,-2,17,3,17,68,-16,69],3.5);
    poly('#10212d70',[9,1,17,4,17,68,9,68]);
    line('#f6dfb2',1.7,-13,63,-14,5,7,2);
    box('#192738',-10,9,19,12,2); box(white,-9,11,17,7);
    for(const u of [-7,-2,3])line(k,2,u,13,u,16);
    box('#efe5c2',-6,26,11,10,2.3);
    line('#6f4a41',1,-3,29,2,29);
    scuff(-12,38,17,25,10,[rust,'#fff8bf','#512d2c']);
    stroke(k,3,'M-4 0V-9');
    oval('#ffce69',-2,-10,9,10,3);
    oval('#ee6732',0,-9,5,7);
    line(white,2,-7,-10,-4,-15,0,-16)
  },0,.86,.82)
}
function pump(){
  shadow(113,132,108,17);
  poly('#665659',[6,133,25,107,193,107,217,133,213,144,11,144],4);
  poly('#c5a890',[7,134,25,107,193,107,216,134],2);
  line(white,2,11,135,204,135);
  scuff(21,118,171,14,27,['#85644d',white,'#543634']);
  for(let x of [32,111,185]) line(k,1.6,x,133,x-1,144);
  for(let x of [26,192]){
    beam(x,41,x,118,'#9b6644',10,2.6,'#ffc88a');
    line(k,1.2,x+3,66,x+3,117);
    beam(x,x<110?86:82,x+(x<110?23:-23),54,'#7e4735',6);
    box('#604740',x-7,109,14,11,2.4);
  }
  gasPump(80,71,'#437e75');gasPump(153,71,'#bb452b');
  c.save(); c.scale(1,.77);
  const roof='M5 55 L25 9 L190 9 L216 55 L209 65 L142 64 L137 60 L131 65 L38 65 L35 61 L27 64 L10 64Z';
  shape('#aa4525',roof,5);
  clip(roof,()=>{
    for(let i=0;i<9;i++) {
      let x=24+i*18.5,p=3+i*23.8;
      poly(i%2?'#e6c49b':'#d75b37',[x,9,x+18.6,9,p+24,56,p,56],1.8);
      poly(i%2?'#9d715a':'#aa351e',[p,56,p+24,56,p+21,68,p+2,68],1.5);
      line(white,1.6,x+2,11,p+3,53);
    }
    scuff(10,11,195,48,122,[rust,white,'#632929',tan],6,1.7);
    hatch(6,56,207,7,5,'#2d172672');
  });
  stroke(k,4,roof);
  beam(25,9,190,9,'#b04731',4);
  c.restore();
  // Lettering as paths to avoid a system-font dependency.
  stamp(108,24,()=>{
    shape('#243644','M-44 -13 L-5 -20 L41 -15 L45 16 L-42 18 Z',3);
    line(tan,1.8,-39,-10,-3,-16,37,-12);
    stroke('#ffd48a',4,'M-18 -5 H-29 V10 H-17 V3 H-21 M-8 10 L-3 -6 H1 L7 10 M-6 6 H5 M28 -6 H16 V1 H27 V10 H15');
    nails(-37,8); nails(38,6);
    scuff(-30,8,61,6,5,[rust,tan])
  },-.055,.84);
  grass(13,144,2,8); grass(192,144,2)
}
function windmill(){
  shadow(73,211,57,16);
  for(let flip of [-1,1])stamp(72,0,()=>{
    beam(6,70,19,197,steel,4,2,tan);
    beam(6,70,31,214,'#92563e',7,2.3,'#e3a669');
    line('#492336',1.1,8,110,27,211);
    box('#776b66',23,209,16,9,2);
  },0,flip,1);
  for(let i=0;i<3;i++){
    const a=10+6*i,b=17+i*7,y=88+i*39;
    for(let x of [-1,1])beam(72+a*x,y,72-b*x,y+40,steel,4,1.8,tan);
    beam(72-b,y+40,72+b,y+40,'#995538',4,1.8,tan);
    nails(72,y+16,2);
  }
  box('#825442',38,116,67,8,3);
  line('#e5ae7e',2,39,114,104,114);
  for(let x of [44,56,92,100]) nails(x,119);
  stamp(72,71,()=>{
    oval(null,0,0,45,45,5); oval(null,0,0,45,45,2,'#9d8265');
    for(let i=0;i<14;i++) stamp(0,0,()=>{
      line(k,5,0,-6,0,-44);line(tan,1.5,0,-7,0,-44);
      const p='M-3 -22L-15 -62L7 -65L3 -23Z';
      shape(pick(['#ccb498','#d2bea5','#b5a99e','#ac9690']),p,3);
      clip(p,()=>{
        poly('#77717a',[-4,-30,-9,-65,-16,-63,-6,-24]);
        poly('#a73d28',[-20,-65,10,-68,10,-54,-19,-51]);
        line(white,1.6,5,-64,2,-30);
        line(white,1,-14,-61,8,-64);
        scuff(-10,-61,14,33,8,[rust,white,'#533532'],3,.8)
      });
    },Math.PI*2*i/14+.06);
    oval('#95442a',0,0,14,14,3.4); oval('#db6c38',-2,-3,11,9);
    oval('#5f453a',0,0,6,6,2); oval(tan,-2,-2,3,3);
  });
  grass(31,219,2); grass(96,219,2)
}

function frond(x,y,r,a,col){
  stamp(x,y,()=>{
    shape(col,'M0 0Q-5 -6 -2 -11L-1 -10L3 -14 Q6 -4 0 0Z')
  },a,r)
}
function leaves(x,y,r,pal){
  const [base,mid,lit,hi]=pal;
  stamp(x,y,()=>{
    // Chunky ink silhouette around smaller broken pools of light.
    let p='M19 2';
    for(let i=1;i<=15;i++){
      const a=i*2*Math.PI/15,t=a-.21,r=17+rand(6),z=24+rand(4);
      p+=' Q'+Math.cos(t)*z+' '+Math.sin(t)*z+' '+Math.cos(a)*r+' '+Math.sin(a)*r
    }
    shape(k,p+'Z',4.2);
    for(let i=0;i<43;i++){
      const a=rand(6.28),r=rand(16);
      frond(Math.cos(a)*r,Math.sin(a)*r,rand(.42)+.53,a+1+rand(1.6),i>31?mid:base);
    }
    for(let i=0;i<5;i++){
      let l=-13+rand(18),t=-11+rand(16);
      for(let j=0;j<8;j++)frond(l+rand(5),t+rand(3),rand(.57)+.38,-1.4+rand(2.6),!j?hi:j<=4?lit:mid);
    }
    hatch(1,11,12,4,2,'#030c2399')
  },0,r)
}
const cool=['#102a34','#155158','#467349','#8c9b31'],
      summer=['#12444a','#698433','#b8a21c','#f5d64b'];
function tree(){
  shadow(57,123,53,15);
  leaves(32,72,.93,cool); leaves(70,71,1.04,cool);
  const bark='M34 129 L45 119 L54 96 L46 77 L23 63 L25 53 L44 64 L42 41 L51 39 L56 69 L63 76 L75 58 L74 38 L88 48 L84 68 L69 91 L62 112 L65 122 L76 132 L56 126 L47 132 L48 125Z';
  shape('#7c4332',bark,4);
  clip(bark,()=>{
    poly('#ab6540',[34,128,50,112,53,96,44,77,56,91,70,71,59,95,55,116]);
    poly('#dfa06f',[48,118,56,93,52,115]);
    poly('#23182a',[63,129,56,113,67,87,61,119,77,136]);
    for(let i=0;i<24;i++){
      let x=48+rand(20),y=65+rand(55);
      line(pick([k,'#371f2a','#e69857']),rand(1.8)+.5,x,y,x-2,y+rand(9)+3)
    }
  });
  line(k,1.7,54,127,56,116,62,97,61,104);
  grass(23,132,2); grass(64,132,3);
  leaves(29,46,.96,cool); leaves(85,54,1.02,cool);
  leaves(52,50,1.08,summer); leaves(75,31,.94,summer);
  leaves(44,27,.9,summer); leaves(25,41,.67,summer);
}
function bush(){
  shadow(34,36,31,6);
  leaves(15,25,.5,cool); leaves(47,22,.61,cool);
  leaves(33,20,.68,summer); leaves(54,29,.37,summer);
  grass(15,39,4);
  for(let [x,y] of [[14,29],[20,33],[22,26],[38,34],[46,30]]){
    oval(white,x,y,2.3,1.4); oval(white,x,y,1.4,2.5); oval(yellow,x,y,1,1);
  }
}
function corn(){
  shadow(36,62,35,10);
  for(const [x,y,s] of [[37,58,1],[18,60,.87],[53,60,.89],[29,65,.82],[46,65,.72]]){
    stamp(x,y,()=>{
      line(k,6,0,0,1,-48); line('#e39921',2.4,0,-1,1,-49);
      for(let i=0;i<3;i++)stamp(1,-49,()=>{
        line(k,4,0,0,0,-6);line(yellow,2.1,0,0,0,-6);
      },(i-1)*.6);
      for(let i=0;i<6;i++)stamp(0,-1-i*6,()=>{
        const p='M-2 0 Q2 -19 10 -19 Q16 -18 18 -5 Q11 -18 9 -10 Q6 -2 2 7Z';
        shape(pick(['#8f9822','#b6a01b','#5b8435']),p,2.6);
        shape(i>=3?'#f5ce29':'#c5c331','M0 -2 Q4 -25 14 -15 Q7 -18 0 -2');
      },0,i%2?1:-1,1);
      stamp(1,-25,()=>{
        oval('#f7b21c',0,0,3.6,8,1.9);line(white,1.2,-1,-5,-1,-1);
        for(let y of [1,4])line('#b35211',1,-1,y,1,y)
      },.49)
    },0,s)
  }
  grass(16,68,4)
}
function fence(){
  shadow(64,40,63,7);
  for(let y of [15,29]){
    poly('#3c6566',[8,y,121,y+1,122,y+9,6,y+8],3);
    line('#c9d6a8',1.8,9,y+1,117,y+1);line('#264354',1.8,17,y+6,114,y+7);
    scuff(12,y+2,101,4,11,[rust,white,k],4,1);
  }
  for(let x of [10,117]) stamp(x,0,()=>{
    poly('#4b7671',[-6,7,6,7,6,43,-6,42],3);
    box('#254657',1,8,4.1,34);
    line('#94c4a4',1.5,-4,11,-4,39);
    poly(white,[-7,6,-2,3,6,5,1,9],2);
    for(let y of [19,33]){chip(-1,y+4,2.4,5,rust);nails(-1,y)}
    scuff(-4,11,5,28,7,[rust,'#edc393',k],1.5,2)
  });
  tuft(19,45,.62);tuft(106,44,.55)
}
function hay(){
  shadow(45,50,42,14);
  const bale='M26 6 Q6 9 6 32 Q7 57 30 58L58 60Q82 60 82 33Q81 13 64 9Z';
  shape('#df8c18',bale,4);
  clip(bale,()=>{
    poly('#b86413',[1,30,82,30,85,67,0,65]);
    shape('#ffbe29','M4 37 Q6 -2 27 3 L79 2 L51 28 Q10 24 4 37');
    for(let i=0;i<95;i++){
      const x=7+rand(52),y=8+rand(46);
      line(pick(['#8a381b','#ffdc61','#e7991b','#572821']),rand(1.2)+.4,x,y,x+rand(9),y+rand(1.6))
    }
    for(let x of [13,29]){
      stroke('#6e3218',3,'M'+x+' 60 q-18 -41 17 -55');
      stroke(white,1.8,'M'+x+' 35 q-1 -22 19 -31')
    }
  });
  oval('#da871a',57,34,25,26,3.3);
  oval('#ffbe2b',57,33,22,23);
  stamp(57,34,()=>{
    let p='M0 0';
    for(let i=0;i<190;i++){
      const a=i*.11,r=i*.11+rand(1.5);p+=' L'+Math.cos(a)*r+' '+Math.sin(a)*r;
    }
    stroke('#653015',2.1,p);
    stamp(-1,-1,()=>stroke('#ffdc63',.95,p));
    oval('#4f2b1b',0,0,3.9,4.3);
    stroke(white,1.8,'M-19 -7 Q-14 -20 1 -20 M-13 -5 Q-8 -15 2 -14')
  });
  scuff(20,9,46,40,14,[white,'#96360d'],4,.5);
  for(const x of [22,35,47])line(yellow,1.6,x,9,x+4,4)
}
function rock(){
  shadow(29,28,27,10);
  poly('#766c69',[5,27,10,12,22,5,35,6,40,11,48,13,53,27,39,33,20,34,12,32],3);
  poly('#bfa488',[6,26,11,13,23,6,34,7,39,12,26,17,18,16]);
  poly('#4a4452',[19,18,26,17,40,11,39,25,31,32,22,33]);
  poly('#292939',[32,33,41,24,47,15,52,27]);
  line('#efd1a7',1.7,10,18,13,13,22,7,28,8);
  line(k,1.4,30,18,25,21,28,26,28,23,33,20);
  line('#977158',1.4,15,15,19,12,24,12,25,10);
  hatch(15,24,10,6,2.5);
  scuff(14,9,24,15,7,[tan,k,'#473840'],1.6,.6);
  tuft(10,34,.43)
}
function wreck(){
  shadow(67,60,64,16);
  stamp(65,39,()=>{
    for(let x of [-39,37]){
      for(let y of [19,-18]){
        box('#151322',x-9,y-5,19,12,3); line(steel,1,x-8,y+4,x+7,y+4);
      }
    }
    const body='M-60 11L-59 -17L-47 -21L-26 -20L-14 -25L12 -25L23 -20L57 -18L61 -12L59 8L52 11L59 19L41 19L39 16L-53 18Z';
    shape('#984735',body,3.8);
    clip(body,()=>{
      box('#c17345',-59,-20,114,24);
      poly('#733130',[-61,10,34,6,59,9,55,24,-61,20]);
      for(let x of [-48,19,44])box('#78302a',x,-18,5,20);
      line('#f9ab61',1.8,-53,-17,41,-17,55,-14);
      scuff(-56,-16,109,32,90,['#873627','#e9b878','#432c37','#9a3a1c'],4,1.6)
    });
    poly('#1c2433',[-40,-13,-20,-25,15,-25,34,-11,32,9,12,14,-26,14,-42,9],3);
    poly('#416171',[-38,-12,-28,-18,-28,7,-38,5]);
    poly('#3b5365',[17,-22,31,-10,30,7,21,5]);
    poly('#bc5836',[-24,-24,15,-24,16,6,-26,6],2.4);
    poly('#592b2b',[-22,-20,7,-20,11,-3,0,-10,-9,-8,-15,-14]);
    line('#eca968',2,-23,1,-22,-22,13,-22);
    scuff(-24,-22,37,27,21,[tan,rust,'#421f27'],3,2);
    stroke('#c4dad0',1.1,'M19 -15 L25 -9 21 -8 29 -5 M28 -10 L24 -4 28 3');
    line(tan,1.2,-22,11,14,11); line(k,1.6,-7,9,-7,17);
    box(k,38,-12,15,18,2);box(steel,41,-9,7,8,1.4);
    for(let x of [39,43,47]) line('#d2ae8c',1.3,x,-5,x+1,-5);
    box('#94796b',57,-13,6,19,2); box(tan,58,-11,2,4);
    line(k,6,44,13,57,18); line(tan,2,44,13,57,18);
    line(k,5,-60,-13,-60,10); line(tan,2,-60,-11,-60,6);
    box('#fd5e32',-57,4,4,7,1.5);
    hatch(-31,13,17,3,2)
  },.112);
  grass(96,70,2)
}
function crate(){
  shadow(23,31,22,7);
  poly('#803319',[3,13,7,4,38,4,43,13,42,33,4,33],3.6);
  poly('#ffbd1b',[4,13,8,5,37,5,42,13],1.5);
  box('#ee7c0e',5,15,36,14);
  line(white,1.6,6,11,9,6,34,6);
  for(let x of [10,35]){
    line(k,5,x,31,x,14,x<22?12:33,5); line(steel,1.8,x,30,x,17);
    nails(x,21,1.2)
  }
  box('#ffca14',3,13,40,5,2.4);
  line(white,1.4,5,14,40,14);
  box('#41262a',18,15,10,12,2);
  box(white,20,16,6,6);
  line('#ffca14',2,6,29,15,29);line('#ffca14',2,31,29,40,29);
  line('#fff6ae',1.4,5,19,5,24);
  for(let i=0;i<2;i++)box('#fff290',19+5*i,6,3,5);
}


function sign(){
  shadow(33,89,28,8);
  const enamel='M-30 -14 L-17 -25 Q-7 -18 0 -25 Q8 -19 17 -25 L30 -14 Q19 -5 26 6 Q29 20 13 23 Q6 24 0 29 Q-6 24 -14 23 Q-28 20 -26 5 Q-21 -6 -30 -14 Z';
  stamp(34,31,()=>{
    beam(0,0,0,59,'#8a837a',7,2.5,'#efe0b5');
    for(let i=0;i<5;i++) nails(0,32+5*i,1);
    shape('#f4d2a6',enamel,4);
    clip(enamel,()=>{
      box('#c93b22',-32,-25,65,16);
      line(k,2,-30,-9,30,-9); line(white,1,-27,-7,27,-7);
      poly('#ffebc1',[-20,-7,14,-7,6,20,-20,20]);
      for(let i=0;i<10;i++)chip(-20+rand(38),-14,2,2,'#dc8a51');
      scuff(-27,-13,55,36,19,[rust,'#b2653f',white],2,1);
    });
    stroke('#f8ddb2',1.6,enamel);
    stamp(0,0,()=>stroke(k,1.3,enamel),0,.92);
    stroke(k,4.6,'M-7 -3 Q-14 -3 -14 6 Q-14 15 -8 15 Q-2 15 -2 5 Q-2 -3 -7 -3 Z M3 -3 H15 L6 15');
    line(white,1.9,-5,-16,6,-16);
    nails(-19,-14,1.5); nails(19,-14,1.5); nails(0,21,1);
    for(let x of [-25,17])scuff(x,0,6,15,5,[rust,'#5c3b31'],2,2)
  },.082);
  grass(13,92,2); grass(36,93,2)
}
function tire(x,y,r){
  stamp(x,y,()=>{
    oval(k,0,0,23,24,2);
    for(let i=0;i<16;i++)stamp(0,0,()=>{
      box('#353045',-3,-24,7,6,1.4);
      if(i>9||i<3)line('#8e8279',1.7,-3,-24,2,-24);
      line('#1b2035',1.6,-1,-22,2,-19);
    },Math.PI*i/8);
    oval('#323346',0,0,17,17,2);
    stroke('#6b6165',1.5,'M-15 1Q-14 -14 -2 -15');
    oval('#a3794d',0,0,12,12,2);
    oval('#ffb03a',-1,-1,10,10,1.5);
    oval('#853829',0,0,5,5,1.5);
    for(let i=0;i<6;i++)stamp(0,0,()=>nails(0,-7.5,1.1),Math.PI*i/3);
    oval('#c7864c',-1,-1,2,2)
  },0,r/25)
}
function tractor(){
  shadow(65,80,60,19);
  tire(23,48,20); tire(104,64,15);
  poly('#352937',[9,43,106,46,118,70,102,83,24,78,7,68],4);
  poly('#65433d',[8,40,27,19,53,23,57,37,113,44,115,59,88,65,11,57],3);
  stroke(k,6,'M41 28 L61 31 L58 52 M41 28 L36 47');
  box('#344153',33,35,19,19,3);
  line('#a4613b',3,37,38,41,48,52,49);
  // Offset rear fender cap and open, cracked cab.
  poly('#233446',[21,14,59,14,67,43,20,43],3);
  poly('#436677',[24,17,48,18,43,38,30,29,24,32]);
  poly('#89a29a',[24,17,42,19,26,27]);
  poly('#577887',[52,17,59,17,65,37,53,34]);
  stroke(k,3,'M48 17 L51 41 M22 18 L27 44');
  stroke('#a3ccba',1.2,'M42 21 L32 28 L36 29 L34 34 M33 28 L30 25');
  poly('#a32d20',[15,11,21,5,57,4,65,11,65,17,16,16],3.2);
  poly('#f16a37',[18,11,22,6,56,5,62,11]);
  line('#ffe9ac',1.6,19,11,61,10);
  oval(yellow,57,12,2,2,1.4);
  // Soot-coloured exhaust stack, chipped orange engine hood, double stripes.
  beam(76,39,76,14,'#423e46',5,2,'#97826f');
  box('#433540',71,9,10,8,2.5);
  line('#ac8871',1.2,72,11,77,11);
  box('#46576a',88,24,6,20,2);
  oval('#70504a',91,24,6,3,1.8);
  poly('#af3224',[52,43,62,33,107,36,114,43,113,67,49,66],3);
  poly('#e45329',[53,43,63,34,105,37,112,44]);
  line('#ffba74',2.1,55,42,98,44);
  line('#e98822',3,57,51,93,52);line(tan,1.3,56,48,94,49);
  scuff(58,36,42,8,19,['#a13626','#f59357','#743132'],3,1.2);
  for(let x=62;x<87;x+=5)line(k,2,x,56,x-2,62);
  poly('#2a2230',[100,43,115,42,117,67,100,69],2.4);
  for(let y=47;y<67;y+=4)line('#947062',1.5,102,y,114,y-1);
  oval('#fac684',99,47,5,5,2.3);oval(white,99,46,2,2);
  oval('#fac684',116,46,3,4,2);
  poly('#915133',[102,68,123,65,124,71,104,75],2.8);
  line(tan,1.4,103,69,123,66);
  beam(59,68,59,80,'#765949',4,1.4);
  line(k,5,51,81,68,81);line('#917867',1.3,50,80,68,80);
  tire(32,70,25);tire(92,80,15.5);
  shape('#ab2f23','M5 66 Q9 33 40 38 Q55 39 60 59L54 64 Q44 40 24 48 Q13 50 10 66Z',3);
  stroke('#ed6c39',2.2,'M8 56 Q17 37 36 40');
  line('#ffdea8',1.6,19,43,29,40);
}
function steelDrum(x,y,paint){
  stamp(x,y,()=>{
    const p='M-15 -32H15V-5C15 3 -15 3 -15 -5Z';
    shape(paint,p,3.2);
    clip(p,()=>{
      shape('#f1c58b','M-16 -23 Q0 -16 16 -23 V-12 Q0 -5 -16 -12Z');
      box('#20122e80',3,-31,12,32);box('#fae2b566',-12,-30,5,29);
      for(const y of [-23,-12])stamp(0,y,()=>{
        stroke(k,2.6,'M-17 0Q0 8 17 0');stroke(tan,1,'M-17 -1Q0 7 17 -1')
      });
      scuff(-14,-28,26,26,24,['#673633','#e7894e','#d48765',k],2,1.4)
    });
    oval('#c65525',0,-32,15,5.3,2.7);
    oval('#512832',0,-32,11,3.7);
    stroke('#ffb158',1.4,'M-11 -35 Q-1 -39 10 -35');
    oval(tan,-7,-31,2.1,1.5,1)
  })
}
function drums(){
  shadow(33,43,31,10);
  steelDrum(19,42,'#993925');
  steelDrum(46,50,'#ba4126');
  tuft(14,48,.48)
}
function grassPatch(){
  shadow(18,14,16,3.5);
  stamp(15,15,()=>{
    for(let i=0;i<12;i++){
      let u=rand(13)-6,x=u+rand(18)-10,y=-3-rand(10);
      shape(pick(['#354434','#898b32','#ab7428','#f4bf43','#cdc143']),
        'M'+u+' 0 Q'+((x+u)/2)+' '+(y*.83)+' '+x+' '+y+' Q'+(x+2)+' '+(y*.84)+' '+(u+2)+' 0',.55,'#543f23')
    }
  });
  poly('#806552',[22,15,25,11,28,10,32,13,31,15],1.4);
  line('#ead7a1',1.2,25,12,28,11,30,12);
  oval('#cea260',4,14,2,1.2,.9);
}

// A little print grain over flat colours. Hard surfaces stay legible at 1x.
function print(){
  const image=c.getImageData(0,0,2*w,2*h);
  const p=image.data;
  let edge=0;
  for(let y=0;y<h*2;y++)for(let x=0;x<w*2;x++){
    const i=4*(x+y*2*w);
    if(!p[i+3])continue;
    if(x===0||y===0||x===w*2-1||y===h*2-1) edge++;
    const shade=p[i+1]<90 && (x+y)%6 < 2 && (x-y)%6===0?-18:0;
    const delta=rand(19)-9+shade;
    p[i]+=delta; p[i+1]+=delta; p[i+2]+=delta;
  }
  c.putImageData(image,0,0);
  if(edge)console.warn('  touched texture border:',edge,'pixels')
}
const ids=()=>randomUUID().replaceAll('-','');
const template=readFileSync(join(root,'World/Route07.png.meta'),'utf8');
function save(file,canvas){
  const filename=join(out,file+'.png');
  const meta=filename+'.meta';
  if(!existsSync(meta))writeFileSync(meta,template.replace(/guid: [\da-f]+/,'guid: '+ids())
    .replace('spritePixelsToUnits: 32','spritePixelsToUnits: 64'));
  const png=canvas.toBuffer('image/png');
  // Revisions to one asset should not trigger a reimport of its siblings.
  if(!existsSync(filename)||!readFileSync(filename).equals(png))writeFileSync(filename,png);
}
mkdirSync(out,{recursive:true});
if(!existsSync(out+'.meta'))writeFileSync(out+'.meta',
  readFileSync(join(root,'Resources/ConvoyLayers.meta'),'utf8').replace(/guid: [\da-f]+/,'guid: '+ids()));
for (const [fn,width,height,x,y,id] of [
  [barn,320,212,12,14,147],[silo,110,182,335,41,55],[shed,258,168,458,61,28],
  [pump,222,151,771,85,15],[windmill,144,230,26,274,65],[tree,114,141,196,320,77],
  [bush,68,43,259,446,12],[corn,72,74,342,286,81],[rock,57,39,722,433,53],
  [hay,88,65,373,420,82],[fence,128,48,488,386,72],[wreck,132,78,651,291,41],
  [crate,46,39,821,371,22],[tractor,129,101,877,281,52],[sign,70,98,521,270,119],
  [drums,65,54,860,445,318],[grassPatch,36,18,644,428,50]
]){
  w=width; h=height; seed=id;
  const canvas=createCanvas(w*2,h*2);
  c=canvas.getContext('2d'); c.scale(2,2); c.lineJoin='round'; c.lineCap='round';
  console.log(fn.name,w,h); fn(); print();
  save(fn===grassPatch?'grass':fn.name,canvas);
  page.drawImage(canvas,x,y,w,h);
}
const sheet=join(tmpdir(),'Route07Props.png');
writeFileSync(sheet,proof.toBuffer('image/png'));
console.log(sheet);

