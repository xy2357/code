// Last Convoy. Draw right-facing ammunition and transient effects in local 128px cells.
// Run with the same @napi-rs/canvas dependency used by export-arsenal.cjs.
const { createCanvas, Path2D } = require('@napi-rs/canvas');
const fs = require('node:fs');
const path = require('node:path');
const atlas=createCanvas(512,384), c=atlas.getContext('2d');
const ink='#10152a', red='#d6381f', amber='#ff9522', gold='#ffcf13', white='#fff8d2';
const cell=n=>{c.resetTransform();c.translate(n%4*128,Math.floor(n/4)*128);c.lineJoin='round';c.lineCap='round'};
function shape(fill,d,w=0,stroke=ink) {
  const p=new Path2D(d);
  c.fillStyle=fill;c.fill(p);
  if(w) { c.strokeStyle=stroke;c.lineWidth=w;c.stroke(p); }
}
function line(col,d,w) {c.strokeStyle=col;c.lineWidth=w;c.stroke(new Path2D(d))}
// Pistol. Stubby brass jacket, bone-white glint, rolled copper band and a dark silhouette.
cell(0);
shape(amber,'M12 30 L74 30 Q101 30 116 56 L116 72 Q102 98 74 98 L12 98 Z',11);
shape(red,'M18 76 L94 76 L107 69 Q97 90 75 92 H18Z');
shape(gold,'M20 36 H76 Q95 36 108 56 L92 64 H20Z');
shape(white,'M42 38 H73 Q89 38 96 49 L83 55 H42Z');
shape('#ff5622','M13 30 H31 V98 H13 Z',8);
line(white,'M17 42 V57',5);
// Rifle. Longer, sharply pointed projectile, red tracer marking and crosshatched core.
cell(1);
shape(gold,'M9 35 H70 Q94 39 120 64 Q94 89 70 93 H9Z',10);
shape(amber,'M14 64 H107 L80 81 L68 87 H14Z');
shape(red,'M14 76 L87 76 L67 88 H14Z');
shape(white,'M33 40 H70 L93 51 L76 57 H33Z');
shape('#ff5427','M77 37 L95 45 L118 64 L96 81 L77 89 L85 64Z',6);
line(white,'M88 47 L107 60',5);line(ink,'M22 37 V91',8);
// Buckshot. A lacquer-red rim with a high-value central spot against the asphalt.
cell(2);
shape(red,'M17 38 L46 15 Q83 6 107 38 L116 68 L99 100 L66 114 L34 106 L13 80Z',14);
shape(gold,'M23 65 L25 42 L49 23 L75 22 L96 37 L102 60 L89 80 L58 93 L33 83Z');
shape(white,'M32 49 L55 29 L81 33 L71 51 L40 60Z');
// Very short, detached speed flecks. The silhouette never spans the flight path.
cell(3);
shape(amber,'M5 67 L115 28 L120 92Z');
shape(white,'M30 66 L120 45 L120 70Z');
shape(gold,'M48 100 L110 95 L102 106Z');
// Spent brass and a red plastic hull.
for(let i=0;i<2;i++){
  cell(4+i);
  shape(i?red:amber,'M16 31 L113 31 L113 97 L16 97Z',11);
  shape(i?'#8b211d':'#d5641f','M17 73 H108 V90 H17Z');
  shape(i?'#ff6c3c':gold,'M17 37 H108 V57 H17Z');
  line(white,'M37 44 H85',7);
  shape(gold,'M11 28 H30 V100 H11Z',8);
  shape('#372336','M104 34 Q121 30 119 64 Q120 98 104 94 Q96 62 104 34Z',6);
}
// Flash. The barrel sits at x=14.
cell(6);
shape('#ff7628','M12 64 L9 19 L45 43 L73 10 L64 45 L120 38 L89 64 L119 91 L59 81 L68 119 L39 83 L9 107Z',6);
shape(gold,'M13 63 L18 36 L48 55 L63 28 L57 54 L105 47 L72 65 L95 82 L51 74 L61 100 L38 74 L17 93Z');
shape(white,'M8 65 L27 54 L41 60 L53 50 L53 60 L84 58 L54 69 L61 76 L32 69 L16 78Z');
// Localized impact pop with angular broken rays.
cell(7);
shape('#ff6427','M12 40 L48 46 L30 6 L62 34 L84 7 L78 43 L120 28 L91 62 L117 93 L80 79 L72 121 L52 85 L9 98 L37 66Z',5);
shape(gold,'M25 47 L54 53 L42 24 L61 46 L75 25 L70 53 L103 40 L81 63 L101 82 L75 71 L70 104 L54 77 L26 88 L48 65Z');
shape(white,'M32 61 L57 61 L57 38 L67 57 L92 52 L73 67 L72 85 L57 69Z');
// A puff, two inked splinters and a detached ground shadow.
cell(8);
shape('#e1d5b8','M10 84 Q3 57 33 51 Q25 26 52 24 Q76 5 92 40 Q124 32 116 69 Q130 96 91 100 Q70 119 47 98 Q15 110 10 84Z',6,'#605768');
shape('#fff6ce','M16 77 Q20 55 42 56 Q30 29 58 31 Q81 17 89 45 Q115 37 110 62 Q97 52 83 63 Q57 40 45 69 Q30 58 16 77Z');
cell(9);
shape(gold,'M7 69 L86 33 L120 49 L96 83Z',9);
shape(white,'M27 66 L86 41 L110 51Z');
cell(10);
shape(ink,'M14 66 L73 27 L117 67 L94 102 L63 78Z');
shape('#d46735','M31 64 L72 37 L102 63Z');
cell(11);
c.fillStyle=ink; c.beginPath();c.ellipse(64,64,54,37,0,0,2*Math.PI);c.fill();
const fn=path.join(__dirname,'../Assets/LastConvoy/Resources/ConvoyLayers/Cartridges.png');
fs.writeFileSync(fn,atlas.toBuffer('image/png'));
console.log('Cartridges.png, 12 cells');
