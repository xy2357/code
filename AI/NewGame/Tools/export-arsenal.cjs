// Node.js + @napi-rs/canvas@1.1.1. Run with node Tools/export-arsenal.cjs.
// Uses the Parts conventions: 2 texels per drawing unit, y down, pivots in
// cropped image coordinates. This additional sheet never repacks the source kit.
const fs = require('node:fs'), path = require('node:path'), assert = require('node:assert/strict');
const { createCanvas, Path2D } = require('@napi-rs/canvas');
const out = path.resolve(__dirname, '../Assets/LastConvoy/Resources/ConvoyLayers');
const {PI,cos,sin,abs,max,ceil,floor} = Math;
const ink = '#0b1226', black = '#191e35', steel = '#44718a', rim = '#a9d6dd', frost = '#edffff';
const gold='#ffc313', amber='#ea6710', teal='#12e6ef', cyan='#69fdff', fire='#ff4a24', red='#b62023';
const N=672, ratio=2, width=1024, height=1024, pad=4;
const atlas=createCanvas(width,height), sc=atlas.getContext('2d');
const scratch=createCanvas(N,N), c=scratch.getContext('2d');
const entries=[];
function rgba(col,a){return col+Math.round(255*a).toString(16).padStart(2,'0')}
function pathInk(p,fill,w=0,stroke=ink){
  if(fill){c.fillStyle=fill;c.fill(p)}
  if(w>0){c.strokeStyle=stroke;c.lineWidth=w;c.stroke(p)}
}
function shape(d,...style){pathInk(new Path2D(d),...style)}
function dot(x,y,r,col,w=0,b=ink){let p=new Path2D();p.arc(x,y,r,0,2*PI);pathInk(p,col,w,b)}
function line(color,width,...points){
  const p=new Path2D();p.moveTo(points[0],points[1]);
  for(let i=2;i<points.length;i+=2)p.lineTo(points[i],points[i+1]);
  pathInk(p,null,width,color)
}
function part(name,id,i,draw){
  c.clearRect(0,0,N,N);
  c.save();c.translate(N/2,N/2);c.scale(ratio,ratio);
  c.lineCap='round';c.lineJoin='round';draw();c.restore();
  let l=N,r=0,t=N,b=0;
  const image=c.getImageData(0,0,N,N);
  for(let p=0;p<image.data.length;p+=4){
    if(!image.data[p+3])continue;
    const x=(p>>2)%N,y=floor((p>>2)/N);
    l=Math.min(l,x);r=max(r,x);t=Math.min(t,y);b=max(b,y)
  }
  // Some trails are fully on one side of their rotation pivot.
  l=Math.min(l,N/2-1);r=max(r,N/2+1);t=Math.min(t,N/2-1);b=max(b,N/2+1);
  assert(l>1 && t>1 && r<N-2 && b<N-2,name+' clipped');
  const w=r-l+1,h=b-t+1;
  entries.push({key:name+'_'+id+'_'+i,name,id,i,slot:5,w,h,px:N/2-l,py:N/2-t,img:c.getImageData(l,t,w,h)});
}
// Twin salvage pistols. Dark vented slides, road-marking stripes, squared
// compensators, opposing enamel grips. The wrist is the pivot. A projected
// outline and a frontal muzzle ellipse keep all 16 elevations readable.
function pistol(hand,k){
  const a=k*PI/8, x=cos(a), y=sin(a);
  const f=1-.31*max(y,0)+.13*max(-y,0), s=x<-.0001?-1:1;
  const coat=hand===0?gold:teal, shade=hand===0?amber:'#067e96';
  const highlight=hand===0?'#fff894':frost;
  c.save();c.rotate(a);c.scale(f,s);
  // Bent trigger guard and magazine.
  shape('M -3 -2 L 13 -2 12 5 4 7 -4 4Z',steel,2.3);
  shape('M 4 -1 H 10 L 9 3 4 4Z',ink);
  shape('M -5 -5 L 4 -4 3 3 -1 12 -11 11 -10 6Z',black,2.8);
  shape('M -5 -2 L 2 -2 -2 7 -7 6Z',coat);
  line(rim,1.4,-8,9,-2,10);
  // Main silhouette and rear sight.
  shape('M -7 -12 L -5 -17 1 -17 3 -14 21 -14 22 -17 26 -17 27 -14 31 -13 31 -1 9 0 5 2 -6 1 -9 -7Z',black,3.1);
  shape('M -6 -10 L -4 -14 26 -14 28 -10 20 -7 0 -6Z',steel);
  shape('M -4 -13 L 26 -13 25 -11 0 -10Z',rim);
  // Side shroud and bevel.
  shape('M -7 -11 H 19 L 23 -9 21 -3 -4 -2Z',coat,1.6);
  shape('M -6 -5 L 5 -6 8 -8 8 -6 21 -7 20 -3 -4 -3Z',shade);
  line(highlight,1.6,-5,-10,9,-10);
  for(let j=0;j<3;j++)line(ink,1.7,-3+j*3,-8,-4+j*3,-4.7);
  shape('M 11 -9 H 18 L 15 -6 H 8Z',ink);
  shape('M 19 -13 H 26 L 29 -11 V -3 H 19Z',steel,1.8);
  line(frost,1.35,21,-11,24,-11);
  shape('M 26 -14 L 32 -14 34 -12 34 -2 31 0 26 0Z',black,2.4);
  line(coat,1.7,28,-12,28,-3);
  if(y>.1) {
    const p = new Path2D();p.ellipse(33,-7,1+4*y,6,0,0,2*PI);
    pathInk(p,steel,1.8);c.save();c.translate(33,-7);c.scale(.3+.65*y,1);
    dot(0,0,3.8,ink);dot(-1,-1,1.2,shade);c.restore();
  }else if(y<-.25){
    // Rear plate instead of the muzzle on the north-facing cells.
    shape('M -7 -12 H -2 V -3 H -6Z',black,1.3);
    line(highlight,1.4,-5.5,-10,-5.5,-7);
  }
  c.restore()
}
// The counterpick silhouette and exposed silver edge distinguish a two-handed
// rescue axe even when reduced to 40px courier height.
function axe(){
  shape('M -31 -4 Q -10 -3 16 -4 L 78 -8 96 -8 97 6 34 4 2 5 -25 7 -33 6 -35 2Z','#723335',3.6);
  shape('M -31 -3 L -5 -2 53 -5 87 -6 80 -1 5 2 -26 4 -33 2Z','#d67428');
  line('#ffbe51',2,-27,-1,-3,-1,56,-4);
  // Rubber hand grips and bright bands match the existing rescue coat.
  shape('M -31 -4 L 15 -4 16 5 -30 7Z',black,2);
  for(let i=0;i<5;i++)line(steel,2,-26+i*8,-2,-29+i*8,4);
  shape('M -33 -5 H -27 L -28 7 -34 7 -36 3Z',gold,2.2);
  shape('M 12 -5 L 18 -5 17 5 12 6Z',gold,1.8);
  shape('M 48 -6 L 66 -8 65 5 46 4Z',black,2.2);
  for(let i=0;i<2;i++)line(gold,3.4,54+i*7,-4,50+i*7,2);
  shape('M 64 -8 L 89 -10 90 7 63 6Z',steel,2.5);
  line(rim,2,66,-5,78,-6);
  for(let i=0;i<3;i++)line(ink,1.7,68+i*4,-2,67+i*4,3);
  // Pick, solid head and convex cutting edge.
  shape('M 81 -4 L 81 -14 Q 81 -26 76 -34 Q 95 -27 100 -12 L 108 -8 107 6 Q 108 18 120 26 Q 101 40 67 31 L 73 19 Q 82 12 81 5Z',fire,4);
  shape('M 79 -31 L 92 -21 87 -19Z',rim,1.5);
  shape('M 87 -18 L 92 -19 98 -9 88 -8Z',red);
  shape('M 88 1 L 106 0 110 17 99 14 105 21 80 21Z',red);
  shape('M 79 15 L 86 11 80 25 75 26Z','#ffad24');
  shape('M 72 22 Q 94 28 113 20 L 120 26 Q 101 40 67 31Z','#779cb3',2.2);
  shape('M 69 30 Q 93 33 117 23 L 118 26 Q 98 38 69 30Z',frost);
  shape('M 72 23 L 80 25 75 30 70 30Z',rim);
  shape('M 92 26 L 97 25 94 29 90 30Z',frost);
  shape('M 81 -8 L 98 -10 104 -3 103 5 97 10 81 8Z',gold,2.7);
  shape('M 82 -6 L 97 -8 100 -4 82 -2Z','#fff494');
  dot(93,0,6,black,1.6);dot(93,0,4,fire);
  line(frost,2.1,93,-2.5,93,2.5);line(frost,2.1,90.5,0,95.5,0);
  line('#ffefc1',1.8,104,-6,105,0);
}
function flash(hand){
  const col=hand?teal:'#ff9022';
  shape('M -4 0 L 2 -4 -2 -14 11 -7 21 -13 17 -4 39 0 17 4 21 14 10 6 0 11 2 4Z',col,1.6,ink);
  shape('M 0 0 L 5 -7 9 -4 15 -7 12 -2 30 0 11 2 13 6 6 4 3 6Z',hand?'#a8fdff':'#ffe836');
  shape('M 0 0 L 7 -3 20 0 8 3Z','#fffef3');
  line(col,2.5,25,-7,31,-9);dot(31,8,1.6,col)
}
function flare(){
  shape('M 0 -24 L 5 -7 17 -11 8 -3 26 1 6 4 11 16 1 7 -7 19 -4 4 -23 1 -5 -2 -13 -12 -3 -6Z',gold,1.4,'#ff5e09');
  shape('M 0 -14 L 3 -3 16 0 4 2 2 11 -2 3 -12 2 -4 0 -6 -5 -1 -3Z',frost);
}
function burst(){
  for(let i=0;i<12;i++){
    let a=i*2.4,d=27+i%4*7;
    c.save();c.rotate(a);
    shape('M '+(d*.32)+' 0 L '+(d*.7)+' -4 '+d+' 1 '+(d*.7)+' 3Z',i%2?gold:fire,1.7,ink);
    line(frost,1.8,11,-1,d*.82,-1);
    dot(d+7,2,1.8,i%2?fire:gold);c.restore()
  }
  flare()
}
// The sweep's leading edge is the local +X axis, at the axe's edge radius.
function trail(){
  function sweep(start,end,rad,width,col){
    const pts=[];
    for(let i=0;i<=36;i++){
      const k=i/36,a=start+(end-start)*k,r=rad-width*(1-k)*.45;
      pts.push([r*cos(a),r*sin(a)])
    }
    for(let i=36;i>=0;i--){
      const k=i/36,a=start+(end-start)*k;
      const r=rad-width*(.45+Math.pow(k,2)*.55);
      pts.push([r*cos(a),r*sin(a)])
    }
    const p=new Path2D();p.moveTo(...pts[0]);pts.slice(1).forEach(q=>p.lineTo(...q));p.closePath();pathInk(p,col);
  }
  sweep(-1.94,0,112,36,rgba(fire,.43));sweep(-1.76,0,109,30,'#ff5f12');
  sweep(-1.4,0,106,21,gold);sweep(-1.36,0,103,9,'#fffddb');
  sweep(-1.78,-.24,116,4,'#ffb117');sweep(-1.25,-.5,86,5,'#ffd326');
  sweep(-.75,-.18,74,4,'#fff1a7');
  for(let i=0;i<6;i++){let a=-.3-i*.25,r=119+i%3*4;dot(cos(a)*r,sin(a)*r,2-i*.1,i%2?fire:gold)}
}
for(let i=0;i<16;i++)for(let h=0;h<2;h++)part('pistol',h,i,()=>pistol(h,i));
part('axe',0,0,axe);
part('sweep',0,0,trail);
part('burst',0,0,burst);
part('glint',0,0,flare);
for(let h=0;h<2;h++)part('flash',h,0,()=>flash(h));
part('icon',6,0,()=>{
  c.save();c.translate(-21,-4);c.rotate(-.48);c.scale(1.42,1.42);pistol(1,0);c.restore();
  c.save();c.translate(-7,19);c.rotate(-.48);c.scale(1.42,1.42);pistol(0,0);c.restore()
});
part('icon',7,0,()=>{c.rotate(-.56);c.translate(-41,0);axe()});
const rows=[];let used=0;
entries.sort((a,b)=>b.h-a.h||b.w-a.w);
for(const e of entries){
  let row=rows.find(t=>t.h>=e.h&&t.x+e.w+pad<=width);
  if(!row){row={x:pad,y:used+pad,h:e.h};rows.push(row);used+=e.h+2*pad}
  assert(used<=height,'Atlas overflow');
  e.x=row.x;e.y=row.y;row.x+=e.w+2*pad;
  sc.putImageData(e.img,e.x,e.y);delete e.img
}
assert.equal(entries.length,40);
assert.equal(new Set(entries.map(e=>e.key)).size,entries.length);
fs.writeFileSync(path.join(out,'Arsenal.png'),atlas.toBuffer('image/png'));
fs.writeFileSync(path.join(out,'Arsenal.json'),JSON.stringify({width,height,ratio,entries},null,1)+'\n');
console.log('Arsenal:',entries.length,'parts;',width,'x',height,'used',used);
