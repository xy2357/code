// Run with node Tools/export-reload.cjs and @napi-rs/canvas, as for Arsenal.
// Fixed 64 px cells, two texels per drawing unit. The insertion end is up.
const { createCanvas, Path2D } = require('@napi-rs/canvas');
const fs = require('node:fs'), path = require('node:path'), assert = require('node:assert/strict');
const ink='#0b1226', dark='#1c2941', steel='#467088', rim='#a9d6dd', frost='#edffff';
const gold='#ffc313', amber='#ea6710', teal='#12e6ef', red='#ff4321', white='#fff9c4';
const cell=64, atlas=createCanvas(cell*4,cell*2), c=atlas.getContext('2d');
function part(index){
  c.resetTransform();
  c.translate((index%4+.5)*cell,(Math.floor(index/4)+.5)*cell);
  c.scale(2,2);
  c.lineJoin='round'; c.lineCap='round';
}
function shape(fill,d,width=0){
  const p=new Path2D(d);
  c.fillStyle=fill; c.fill(p);
  if(width){c.lineWidth=width; c.strokeStyle=ink; c.stroke(p)}
}
function line(color,width,d){
  c.strokeStyle=color; c.lineWidth=width; c.stroke(new Path2D(d));
}

// Nailer. Square feed lips, yellow steel case and twin traction grooves.
part(0);
shape(amber,'M-4 -9 H4 V-6 H6 V7 L4 9 H-5 L-6 7 V-6 H-4Z',2.4);
shape(steel,'M-3 -8 H3 V-5 H-3Z');
shape(gold,'M-5 -5 H3 V6 L1 8 H-4 L-5 7Z');
line(ink,1.8,'M-5 -5 H5 M-3 3 H3 M-3 6 H3');
line(white,1.7,'M-3 0 V-3 H1');

// Two red shells. Keep the brass rims separate at gameplay scale.
part(1);
for(const x of [-4.15,4.15]){
  c.save(); c.translate(x,0);
  shape('#b62023','M-3.4 -7 L-2 -9 H2 L3.4 -7 V6 H-3.4Z',2.2);
  shape(red,'M-2.65 -6 L-1.6 -8 H.8 V4 H-2.65Z');
  line('#ffb787',1.45,'M-1.45 -6 V0');
  shape(gold,'M-3.5 3 H3.5 V8.8 H-3.5Z',1.85);
  line(white,1.4,'M-1.95 5 H.25');
  line(amber,1.25,'M-2.1 7.2 H2.1');
  c.restore();
}

// Rifle. Curved steel box, amber identification band and flared base.
part(2);
shape(dark,'M-6 -9 H3 Q2 -2 6 4 L7 6 L-1 9 Q-6 2 -6 -9Z',2.4);
shape(steel,'M-5 -8 H.3 Q0 -1 3.4 5 L-.8 7 Q-5 1 -5 -8');
line(rim,1.55,'M-3.4 -7 Q-3.3 -1 -1.3 3.1');
shape(amber,'M-5.7 -4.8 H3 L3.6 -.9 L-5 .1Z',1.4);
line(gold,1.6,'M-4 -3.1 H.9');
line(ink,1.8,'M-1.6 6.6 L5.7 3.8');

// Coil. Twin contact pins, ceramic shoulders and a bright charge glyph.
part(3);
shape('#127aaf','M-3 -9 H3 V-7 L6 -5 V6 L3 9 H-3 L-6 6 V-5 L-3 -7Z',2.4);
shape(teal,'M-4.8 -4 H3 V5 H-4.8Z');
shape(dark,'M-5 -5 L-3 -7 H3 L5 -5 V-4 H-5Z M-5 5 H5 L3 8 H-3Z');
line(rim,1.45,'M-2.5 -6 H.2 M-2.5 6.5 H-.2');
shape(frost,'M0 -3.6 H3 L.9 -.6 H3 L-2.5 4.2 L-1 1.3 H-3.1Z');
line(frost,1.2,'M-3.75 -2.6 V-.45');

// Twin pistols. Distinct enamel inserts match the right and left grips.
for(const hand of [0,1]){
  part(4+hand);
  shape(steel,'M-2.9 -5.8 L-1.6 -7 H2.6 V4.8 H3.6 V7 H-3.6 V4.8 H-2.9Z',2.15);
  shape(hand?'#067e96':amber,'M-2.1 -4 H2 V5 H-2.1Z');
  shape(hand?teal:gold,'M-2.1 -4 H1.1 V2.3 L-2.1 3.6Z');
  line(ink,1.5,'M-2.4 -4.5 H2.4 M-3 4.5 H3');
  line(hand?frost:white,1.25,'M-1.1 -2.5 V.5');
  line(rim,1.35,'M-2.1 6 H1.75');
}

// Sweeper. Broad rounded nose, safety band and a short brass cup.
part(6);
shape(amber,'M-6.5 9 V-2 Q-6 -8 -2.4 -10 H2.4 Q6 -8 6.5 -2 V9Z',2.45);
shape(red,'M-5.35 0 V-2 Q-5 -7 -2 -9 H2 Q4 -7 4 -1 V0Z');
shape(gold,'M-5.4 1 H2.7 V8 H-5.4Z');
line(ink,2.2,'M-6 0 H6 M-6 6 H6');
line('#ffe497',1.9,'M-3.6 -3 Q-3.5 -6 -1.6 -7.1');
line(white,1.8,'M-3.3 2.4 V4');
line(gold,2,'M-6 8.7 H6');
line(ink,2,'M-6.5 10 H6.5');

// The cell center anchors the click. All three ticks travel up and right.
part(7);
for(const [ray,color] of [['M1 -5 L1.4 -11',gold],['M4 -4 L10 -10',white],['M6 -1 L12 -.8',gold]]){
  line(ink,4.4,ray);
  line(color,2.5,ray);
}

// Verify the silhouettes fit their cells with transparent sampling gutters.
const sizes=[];
for(let i=0;i<8;i++){
  const pixels=c.getImageData(i%4*cell,Math.floor(i/4)*cell,cell,cell).data;
  let left=cell, top=cell, right=-1, bottom=-1;
  for(let p=0;p<cell*cell;p++){
    if(!pixels[4*p+3]) continue;
    const x=p%cell,y=Math.floor(p/cell);
    left=Math.min(left,x); right=Math.max(right,x);
    top=Math.min(top,y); bottom=Math.max(bottom,y);
  }
  assert(right>=left && left>=3 && top>=3 && right<cell-3 && bottom<cell-3,'Clipped or empty cell '+i);
  if(i!==7){
    assert(Math.abs(left+right+1-cell)<=2 && Math.abs(top+bottom+1-cell)<=2,'Off-center cell '+i);
    assert(Math.abs(bottom-top+1-[40,40,40,40,32,32,44][i])<=2,'Unexpected height '+i);
  }
  sizes.push((right-left+1)+'x'+(bottom-top+1));
}
const output=path.resolve(__dirname,'../Assets/LastConvoy/Resources/ConvoyLayers/ReloadKit.png');
fs.writeFileSync(output,atlas.toBuffer('image/png'));
console.log('ReloadKit.png 256x128',sizes.join(', '));
