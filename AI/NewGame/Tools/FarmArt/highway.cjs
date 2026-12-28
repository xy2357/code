// Rebuild with node Tools/FarmArt/highway.cjs using @napi-rs/canvas 1.1.1.
// All drawing coordinates are logical pixels. Sprites use 2x artwork and
// centred 64 PPU import, the same convention as farm props. Facing north,
// wheels behind pickup, brakes on top. The bed ring sits at (52,107).
// The machine gun turns at the centre of its own frame and fires along +X.
const {createCanvas,Path2D}=require('@napi-rs/canvas');
const {readFileSync,writeFileSync,existsSync,mkdirSync}=require('node:fs');
const {resolve}=require('node:path');
const {randomUUID}=require('node:crypto');
const root=resolve(__dirname,'../../Assets/LastConvoy/Resources');
const dir=resolve(root,'Highway');
const k='#0b1325', black='#10192a', iron='#36364b', lead='#606980', rim='#adc1c3',
  white='#fff5d9', petrol='#0c303f', sea='#14505b', teal='#197288', aqua='#65b6ac',
  glint='#b7e1ca', gold='#ffc517', yellow='#ffe376', hot='#fe5f0b', amber='#d67c09',
  red='#fc3024', rust='#b34522', brick='#74242a';
let c;
function draw(p,f,w=0,s=k){
  if(f){c.fillStyle=f;c.fill(p)}
  if(w){c.strokeStyle=s;c.lineWidth=w;c.stroke(p)}
}
function shape(f,d,w,s){draw(new Path2D(d),f,w,s)}
function line(s,w,d){shape(null,d,w,s)}
function box(f,x,y,W,H,w,s){const p=new Path2D();p.rect(x,y,W,H);draw(p,f,w,s)}
function ellipse(f,x,y,rx,ry,w,s){const p=new Path2D();p.ellipse(x,y,rx,ry,0,0,Math.PI*2);draw(p,f,w,s)}
function clip(d,fn){c.save();c.clip(new Path2D(d));fn();c.restore()}
function at(x,y,fn,angle=0,sx=1,sy=1){
  c.save();c.translate(x,y);c.rotate(angle);c.scale(sx,sy);fn();c.restore()
}
function pair(fn){fn(false);at(104,0,()=>fn(true),0,-1)}
function bolt(x,y,r=1.25){ellipse(k,x,y,r,r);ellipse(white,x-.25,y-.25,r*.47,r*.47)}
function glow(x,y,size,color){
  const g=c.createRadialGradient(x,y,0,x,y,size);
  g.addColorStop(0,color+'dd');g.addColorStop(.36,color+'65');g.addColorStop(1,color+'00');
  ellipse(g,x,y,size,size)
}
function wheels(frame){
  // Match tread phase to travel distance. The inboard blocks are tucked
  // under the fenders and only the knobbly outside edges are exposed.
  shape('#10132a4a','M20 18 L86 18 Q99 25 100 57 L95 107 L100 150 Q94 164 80 167 L27 167 Q5 163 5 143 L7 50Z');
  shape('#0b1128ab','M11 27 L90 23 L94 148 L83 161 L21 162 L8 150Z');
  pair((right)=>{
    for(const y of [40,134]) at(12,y,()=>{
      const tyre='M-7 -15 L-4 -20 L7 -20 L10 -16 L10 16 L6 20 L-4 20 L-8 15Z';
      shape('#232437',tyre,2.8);
      clip(tyre,()=>{
        box(black,-7,-19,5,40);box('#161926',3,-19,7,40);
        for(let j=-30+frame*3;j<29;j+=6) at(0,j,()=>{
          shape(right?'#454658':'#636070','M-7 1L-6 -3L-2 -2L5 -4L6 -1L-1 2Z',1.1);
          shape('#252437','M-7 1L-5 0L-4 -2L-1 0L5 -1L5 1L-2 3Z');
          line(right?'#7d6a67':'#b39678',.95,'M-6 -2.5L-2 -1');
          line(k,1.15,'M-2 -1.5L-2 1.5')
        })
      });
      shape(null,tyre,2.2);
      line('#857365',1.2,'M-5 -16L-3 -18L4 -18')
    });
  });
}
function pickup(){
  // Underbody, side bumpers and two bevelled exhaust outlets.
  shape(petrol,'M16 16 L87 15 L91 79 L89 141 L82 159 L21 159 L14 141 L13 68Z',3);
  pair((right)=>{
    shape(iron,'M16 68 L10 71 L9 106 L14 112 L21 107 L20 67Z',2.2);
    line(right?lead:rim,1.6,'M12 73L12 105M13 107L16 108');
    for(let y=78;y<105;y+=5)line(k,1.4,'M10 '+y+'l5 -2');
    shape('#252538','M20 145 L31 146 L30 166 Q26 169 20 166Z',2.3);
    box(lead,21,162,8,4,1.3);
    line(white,1.25,'M22 162L28 162');ellipse(k,25,166,4,1.55);
    shape(iron,'M15 39L12 25L14 12L31 11L32 37Z',2.5);
    shape(right?sea:teal,'M13 21L16 12L27 11L27 38L12 39Z',1.4)
  });
  // Hood, armoured nose bar, fog lamps and hand-painted yellow stripes.
  shape(lead,'M14 16L16 7L88 7L90 16L85 20L17 20Z',2.65);
  line(white,2,'M18 8L84 8');
  shape(black,'M30 16L31 5L73 5L74 15Z',2);
  line(rim,1.7,'M31 14L32 6L72 6L73 13');
  for(let j=36;j<70;j+=4)box(iron,j,7.7,1.9,6);
  shape(teal,'M20 11Q51 9 84 11L88 44L82 54L21 53L16 45Z',2.6);
  shape(sea,'M23 35L58 17L68 12L82 13L86 41L82 48L20 47Z');
  shape(petrol,'M21 42L60 34L57 38L86 34L84 48L22 51Z');
  pair((right)=>{
    shape(gold,'M40 10L50 10L49 44L38 44Z',1.45);
    line(yellow,1.25,'M41 12L40 27');
    shape(amber,'M39 39L49 35L49 43L39 43Z');
    line(right?petrol:glint,1.25,'M31 13L28 38L32 42');
    shape(right?sea:teal,'M17 12L27 13L23 41L14 47L13 44Z',1.55);
    line(right?aqua:glint,2.1,'M17 16L15 39M20 17L19 24');
    shape(white,'M10 38L12 19L15 15L16 37L18 43L18 52L13 57L10 55Z',2);
    shape(right?lead:rim,'M12 38L17 42L17 52L12 54Z');
    shape(black,'M17 9L32 9L30 16L16 17Z',1.8);
    shape('#ffe592','M18 10L30 10L29 14L17 15Z');
    box(white,19,10,8,3);box(hot,16,13,2.3,3);
    shape(petrol,'M30 25L36 24L34 35L28 36Z',1.2);
    for(let j=27;j<35;j+=3)line(aqua,1,'M30 '+j+'l4 -.6');
    bolt(22,33,1.2)
  });
  line(white,1.3,'M23 11L37 11M50 11L62 11');
  line(black,.85,'M62 16L60 21M63 17L62 21M26 26L22 30');
  line(aqua,.9,'M65 20L68 15M76 27L80 20');
  // Cab body, mirrors and window frame.
  shape(teal,'M16 51L20 44L84 44L88 51L87 91L80 99L23 99L17 91Z',2.5);
  pair((right)=>{
    shape(petrol,'M18 51L23 59L24 88L16 95Z',1.5);
    shape(k,'M18 51L11 55L9 63L16 64L20 58Z',1.8);
    shape(lead,'M4 54L11 52L14 55L13 66L5 66L3 63Z',2.6);
    shape(right?iron:rim,'M4 55L10 53L10 61L6 64L4 62Z');
    line(white,1.5,'M5 60L5 55L10 54');
    line(aqua,1.25,'M18 68L18 84');
    box(black,14.8,82.5,3.1,7,1.1);
    line(rim,1,'M15 84L15 87')
  });
  const windshield='M22 43L82 43L78 70L26 70Z';
  shape('#0b1d30',windshield,3.25);
  clip(windshield,()=>{
    shape('#174057','M26 47L83 45L71 68L24 71Z');
    shape('#112437','M37 43L72 43L45 72L24 72Z');
    shape(black,'M57 64L59 55L64 52L72 52L75 63L76 71L60 71Z',1.7);
    line('#49757a',1.4,'M61 63L63 55L70 54');
    line('#486480',2,'M24 47L78 47');
    // Courier at the wheel. A small yellow hood and gloves silhouetted
    // against the navy cab preserve the infantry proportions.
    ellipse(null,38.5,54,9,6.2,2.6,k);
    ellipse(null,38.5,54,8.5,5.3,.9,rim);
    for(const [x,s] of [[27,1],[50,-1]]) at(x,52,()=>{
      shape(sea,'M0 5L1 1L6 2L7 10L8 16L-2 16Z',1.75);
      shape(gold,'M-1 7L6 7L6 10L-1 11Z',1);
      shape(iron,'M0 4L1 0L5 -1L7 2L5 6L0 5Z',1.5);
      line(rim,1,'M2 1L4 1')
    },0,s,1);
    shape('#d6760e','M29 62Q28 54 34 51Q41 47 47 54L49 61L46 68L31 68Z',2.15);
    shape(gold,'M30 60Q33 47 42 52L46 54L46 60L44 62L33 64Z');
    line(yellow,1.7,'M32 57L35 53L40 52');
    line(amber,1.15,'M37 53L39 59L43 62');
    line(k,.9,'M43 55L45 58M42 57L43 58');
    shape(gold,'M36 64L32 67L27 64L29 70L37 70L41 65Z',1);
    shape('#cdf3ed40','M54 41L61 41L43 72L38 72ZM76 41L67 71L61 71L72 41Z');
    line('#a4d3d9a9',1.2,'M75 48L68 67M59 43L53 55');
  });
  shape(null,windshield,2.4);
  line(aqua,1.45,'M24 42L78 42');
  line(white,1.4,'M21 44L24 56');
  // Stepped roof, marker lights and beacon.
  shape(petrol,'M22 66L82 66L85 94L79 99L25 99L20 93Z',2.6);
  shape(teal,'M22 66L82 66L82 88L79 92L24 92L22 89Z',1.7);
  shape(sea,'M26 88L53 68L81 68L81 91L25 91Z');
  line(glint,1.8,'M24 87L24 68L78 68');
  pair((right)=>{
    shape(gold,'M40 67L50 67L50 92L40 92Z',1.3);
    line(yellow,1.2,'M42 68L48 68');
    line(right?sea:petrol,1.7,'M30 73L30 88M35 75L35 89');
    line(aqua,1,'M29 75L29 85M34 75L34 81');
    for(let j=0;j<2;j++)at(28+10*j,67,()=>{
      shape(hot,'M-3 1L-2 -2L2 -2L3 1L3 3L-3 3Z',1.4);
      line(yellow,1.3,'M-1 -1L1 -1')
    });
    line(right?lead:rim,1.8,'M20 74L20 90L26 95');
    bolt(26,88);
  });
  ellipse(k,71,82,9.5,5.8,1.5);
  ellipse(iron,71,81,8.5,4.4,1);
  shape(hot,'M64 80L65 74Q66 70 71 70Q77 70 77 76L78 80Q72 85 64 80Z',1.75);
  ellipse(gold,71,74,5.1,3);
  line(yellow,2,'M67 79L68 74L70 73');
  line(white,1,'M67 75L70 73');
  glow(71,75,11,'#ff9600');
  // Reinforced rear deck, bed liner, taped supply case and two jerry cans.
  shape(teal,'M16 95L88 95L89 147L82 157L22 157L15 146Z',2.6);
  box(petrol,22,98,60,42,1.75);
  for(let j=24;j<83;j+=5)line('#46606c',1.35,'M'+j+' 99v39');
  line(k,3,'M23 99L81 99M23 137L80 137');
  pair((right)=>{
    shape(right?sea:teal,'M14 97L23 92L22 144L17 148L13 145Z',1.7);
    line(glint,1.9,'M17 113L17 98L22 95');
    shape(right?lead:white,'M18 115L13 119L12 140L16 145L21 142L18 139L18 124L21 119Z',2);
    shape('#69626b','M13 135L18 131L18 139L19 142L16 143L14 139Z');
    bolt(20,103);bolt(20,110);
    shape(iron,'M20 111L18 103L24 92L27 92L29 100L25 115Z',1.8);
    line(white,1.5,'M21 108L21 103L25 94');
    line(rim,1,'M24 110L27 98')
  });
  shape('#912d1e','M25 123L31 117L50 117L54 122L54 137L25 137Z',2);
  shape('#ec5908','M26 123L30 119L49 119L52 123L52 132L26 132Z',1.3);
  line(gold,1.65,'M29 122L49 122M29 126L29 130');
  for(const x of [31,44]){
    box('#e8b069',x,118,4.7,19,1.3);
    box(black,x,128,5,4);
    box(white,x+.9,129,3,1.15)
  }
  for(const x of [57,69]){
    box(iron,x,117,10,19,1.6);
    box(rust,x+1,120,8,15,1.3);
    line('#fdad59',1.2,'M'+(x+2)+' 122v10');
    line(k,1,'M'+(x+2)+' 123l5 8m0 -8l-5 8');
    box(lead,x+1,117,4,3,.85)
  }
  // Tailgate, chrome bumper, paired red lenses and the Route 07 shield.
  shape(teal,'M16 139L88 139L86 156L81 161L22 161L15 156Z',2.5);
  box(sea,27,141,50,16,1.8);
  box(petrol,28,149,48,7);
  pair((right)=>{
    box(gold,39,140,10,16,1.4);
    box(amber,40,151,8,4);
    shape(iron,'M14 141L25 141L25 155L21 158L14 155Z',1.9);
    box(brick,16,143,7,11,1);
    box(red,16,143.5,7,6);
    box('#ff9171',17,144,5,1.75);
    box(white,16.5,150.3,6,2.3);
    line(glint,1.2,'M29 144L37 144M29 146L32 146');
    bolt(32,151);
  });
  shape(iron,'M12 155L92 155L91 163L85 166L67 165L63 162L40 162L37 165L18 165L12 162Z',2.5);
  line(rim,2.3,'M15 157L39 157M65 157L89 157');
  pair(()=>{
    box(lead,26,155,8,10,1.7);
    line(white,1.1,'M27 162L27 156L32 156');
    bolt(30,161);
    line(black,1.65,'M17 161L22 161')
  });
  shape(white,'M40 142L45 139L51 141L59 139L65 142L63 153L52 159L41 154Z',2.1);
  shape(red,'M42 142L45 140L51 142L59 140L63 142L62 144L42 144Z');
  line(black,1.9,'M46 147L46 153L51 153L51 147ZM55 147L60 147L56 154');
  box(k,47,160,10,8,1.8);
  ellipse(null,52,168,4.8,4.7,5.6);
  ellipse(null,52,168,4.8,4.7,2.7,gold);
  line('white',.9,'M48 169L48 166L50 165');
  // Tiny hand-inked paint chips, rivets and print hatch on the shaded side.
  for(const [x,y] of [[19,30],[25,76],[68,35],[79,87],[59,17],[17,110],[47,85],[35,45],[42,32]]) {
    at(x,y,()=>{
      line('#101829ac',.75,'M0 0l1 -1M2 0l.5 -.6M-1 2l.75 -1');
      line('#fff0bdb8',.8,'M0 1l1 -.9')
    })
  }
  for(let x=71;x<81;x+=2.4)for(let y=31;y<40;y+=2.3)
    if(x+y>109)ellipse('#0a0e2394',x,y,.49,.5);
}
function brakeLights(){
  pair(()=>{
    glow(19,148,16,'#fb2c13');box('#ff1a09',15,142,9,12,1.3,red);
    box('#ffcf47',16,144,7,8);box('#fffce0',16,145,7,4);
    line('#ff6652',1.2,'M12 147L26 147')
  })
}
function turret(){
  at(64,23,()=>{
    // Muzzle at (61,0). Vented air jacket and belt-fed receiver.
    shape('#09122677','M-17 -8L12 -8L16 -3L47 -3L59 -1L60 8L8 9L4 16L-16 14Z');
    box(iron,9,-3.6,48,7.2,2.4);box(rim,14,-2.55,43,1.85);
    box(black,17,.5,40,1.65);
    shape(lead,'M14 -5L19 -6L42 -6L45 -4L45 4L42 6L18 6L14 4Z',2);
    box('#292c41',17,.5,26,4.3);
    line(white,1.4,'M20 -4.5L41 -4.5');
    for(let x=22;x<43;x+=4.7){
      shape(black,'M'+x+' -2.8l2.8 0 -1.1 5 -2.8 0Z',.65);
    }
    box(iron,14,-6,5.5,12,1.8);box(yellow,15.4,-4.3,2.5,8.5);
    shape(lead,'M51 -3L53 -5L60 -5L60 5L53 5L51 3Z',2);
    box(black,52,1.6,8,2.45); line(white,1.25,'M54 -3.5L59 -3.5');
    line(k,1.35,'M55 -1L55 2M58 -1L58 2');
    // Spent links curling over the alloy magazine.
    box(iron,-12,5,19,13,2.3);
    box('#ba7624',-11,7,16.8,9,1);
    for(let j=0;j<5;j++)at(-9+j*3.2,13,()=>{
      shape(gold,'M-1 -5L1 -5L1 2L0 3L-1 2Z',.85);
      line(yellow,.7,'M-.5 -4L-.5 -1');
    });
    shape(petrol,'M-21 -6L-16 -11L6 -11L10 -8L14 -8L14 8L9 8L5 11L-16 11L-21 6Z',2.35);
    shape(teal,'M-19 -6L-15 -9L5 -9L9 -6L8 0L-15 0Z');
    shape(sea,'M-19 -5L-14 -2L8 -2L8 6L-14 6L-19 3Z');
    line(glint,1.4,'M-18 -6L-15 -9L4 -9');
    box(iron,-18,-6,7,12,1.6);line(lead,1.15,'M-16 -4V3M-13 -4V3');
    shape(gold,'M-7 -8L-2 -8L-3 8L-8 8Z',1.4);
    line(yellow,1.25,'M-6 -6L-4 -6');
    box(iron,7,-6.6,5.1,13.2,1.55);
    line(rim,1.25,'M8 -4.5H11');
    bolt(2,-4.4,1.34);bolt(2,3.7,1.29);
    box(black,-2,-12,11,4.5,1.2);box('#60efdf',4,-11.1,3.25,2)
  })
}

function paint(W,H,art) {
  const w=W*2,h=H*2,canvas=createCanvas(w,h);
  c=canvas.getContext('2d'); c.scale(2,2); c.lineCap='round';c.lineJoin='round';
  art();
  const img=c.getImageData(0,0,w,h),pixels=img.data;
  let seed=711;
  for(let y=0;y<h;y++) for(let x=0;x<w;x++){
    const i=(x+y*w)*4;
    if(!pixels[i+3])continue;
    if(art.name!=='bay' && (!x || x===w-1 || !y || y===h-1)) throw new Error('Art touches edge: '+art.name+' at '+x+','+y);
    seed=(Math.imul(seed,1664525)+1013904223)>>>0;
    const shade=pixels[i+1]<100 && (x+y)%6<2 && (x-y)%6===0?-18:0;
    const delta=seed/4294967296*18-9+shade;
    pixels[i]+=delta; pixels[i+1]+=delta; pixels[i+2]+=delta
  }
  c.putImageData(img,0,0);
  return canvas
}
function meta(path,template){
  if(!existsSync(path)){
    const src=readFileSync(template,'utf8');
    writeFileSync(path,src.replace(/guid: [\da-f]+/,'guid: '+randomUUID().replaceAll('-','')))
  }
}
mkdirSync(dir,{recursive:true});
meta(dir+'.meta',resolve(root,'FarmProps.meta'));
for(const [id,w,h,fn] of [
  ['pickup',104,180,pickup],['treads0',104,180,()=>wheels(0)],['treads1',104,180,()=>wheels(1)],
  ['brakes',104,180,brakeLights],['turret',128,46,turret],['turntable',48,48,turntable],
  ...require('./garage.cjs')({at,pair,clip,shape,line,box,ellipse,bolt,glow,wheels,
    k,black,iron,lead,rim,white,petrol,sea,teal,aqua,glint,gold,yellow,hot,amber,red,rust,brick})
]) {
  const path=resolve(dir,id+'.png'),bytes=paint(w,h,fn).toBuffer('image/png');
  meta(path+'.meta',resolve(root,'FarmProps/tractor.png.meta'));
  if(!existsSync(path) || !readFileSync(path).equals(bytes))writeFileSync(path,bytes)
}


function turntable(){
  at(-28,-83,()=>{
  // Gun turntable. Stays bolted to the bed while the upper assembly traverses.
  ellipse('#09122098',53.5,110,20.5,19);
  ellipse(lead,52,107,18.5,17.5,2.25);
  ellipse(black,52,107,15,14.5,1.4);
  ellipse('#1e3c4b',52,107,13,12.7,1.2);
  for(let i=0;i<12;i++) {
    const a=Math.PI*i/6;
    bolt(52+Math.cos(a)*16.7,107+Math.sin(a)*16.1,1.14)
  }
  line(white,1.3,'M37 99Q43 88 56 90');
  })
}
