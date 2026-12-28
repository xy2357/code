// node Tools/FarmArt/altar.cjs    @napi-rs/canvas 1.1.1, as for draw.cjs
// All three states share the centre pivot and a contact centre at (48,84).
const {createCanvas, Path2D} = require('@napi-rs/canvas');
const {readFileSync, writeFileSync, existsSync} = require('node:fs');
const {resolve} = require('node:path');
const {randomUUID} = require('node:crypto');
const dir = resolve(__dirname, '../../Assets/LastConvoy/Resources/FarmProps');
const k='#0e1422', dark='#232531', milk='#fff4cd', tan='#cfa16f', rust='#ab4227',
      gold='#ffbc24', wood='#9c5731', teal='#3d636b', rim='#aac8b7';

function render(state) {
  const live=state==='altarActive', cleared=state==='altarCleared';
  const canvas=createCanvas(192,200), c=canvas.getContext('2d');
  c.scale(2,2); c.lineJoin='round'; c.lineCap='round';
  const light=live?'#ff3b17':'#ffb20a', ember=live?'#ff1506':'#ef7107';
  const draw=(p,f,l=0,s=k)=>{
    if(f){c.fillStyle=f;c.fill(p)}
    if(l){c.lineWidth=l;c.strokeStyle=s;c.stroke(p)}
  };
  const shape=(f,d,l,s)=>draw(new Path2D(d),f,l,s);
  const line=(s,l,d)=>shape(null,d,l,s);
  const oval=(f,x,y,w,h,l,s)=>{
    const p=new Path2D(); p.ellipse(x,y,w,h,0,0,2*Math.PI); draw(p,f,l,s);
  };
  const mirror=(fn)=>{
    fn(false); c.save();c.translate(96,0);c.scale(-1,1);fn(true);c.restore();
  };
  const bolt=(x,y)=>{
    oval(k,x,y,1.55,1.48); oval(milk,x-.25,y-.38,.7,.55);
  };
  const glow=(x,y,r,color)=>{
    const g=c.createRadialGradient(x,y,1,x,y,r);
    g.addColorStop(0,color+'d4');g.addColorStop(.36,color+'77');g.addColorStop(1,color+'00');
    oval(g,x,y,r,r);
  };

  // Weathered crate, railway ties and heavy iron mounting plates.
  oval('#15162a52',49,85,45,13);
  oval('#111629b0',48,84,39,11);
  shape(dark,'M10 78L21 67L73 66L86 77L84 87L71 92L23 92L10 85Z',2.9);
  shape(teal,'M12 77L24 69H74L85 77L73 85H24Z',1.9);
  mirror(right=>{
    shape(wood,'M15 78L8 27L12 29L15 20L21 28L22 25L24 30L29 80L23 85L15 82Z',2.4);
    shape('#482534','M18 80L13 34L18 29L18 38L22 35L27 80L23 84Z');
    line(tan,1.15,'M11 32L14 52M16 59L17 69M19 36L20 47');
    line(k,1.1,'M14 34L16 46M19 52L21 61M23 55L23 64');
    shape(teal,'M10 38L24 35L25 43L11 45Z',1.55);
    line(rim,1.3,'M12 39L20 37');
    bolt(15,41);
    shape('#4f3534','M17 63L25 23L32 29L28 74Z',2.45);
    shape(rust,'M10 46L27 41L26 47L15 51L9 53L4 63L6 52Z',1.65);
    line('#fd7740',1.1,'M6 54L13 47L19 45');
    shape('#2a3545','M13 72L16 67L25 67L29 74V85L26 89L15 85Z',2.1);
    line(rim,1.5,'M15 72L22 73M16 75L17 82');
    bolt(20,78);
    // Insulated leads from the frame to the ignition coil.
    line(k,4.2,'M30 44C7 48 14 81 34 79');
    line(right?rust:teal,1.55,'M30 44C7 48 14 81 34 79');
    line(k,3.5,'M31 40C18 46 30 65 16 70');
    if(right){
      line(gold,1.5,'M30 42C24 47 29 59 21 66');
      shape(rust,'M14 53L17 57L13 66L10 63Z',1.7);
    } else {
      line(milk,1,'M27 46Q22 48 22 57');
    }
  });

  // The generator has a bevelled lid and a painted chevron bumper.
  shape('#253342','M25 42L32 28L63 27L71 40L69 83L63 91H30L24 83Z',2.7);
  shape(rust,'M24 43L31 33L63 32L72 42L68 47H27Z',2);
  line('#ff8f44',1.4,'M27 43L32 36L41 36');
  shape('#651f21','M27 46H68L67 72L62 76H31L27 72Z',2);
  mirror(right=>{
    shape(right?'#883128':'#d45c31','M27 43L34 44L33 69L28 74L24 69Z',1.6);
    line('#ffb74c',1.2,'M28 47L27 57M26 64L26 67');
    for(let y=52;y<=62;y+=4) line(k,1.6,'M27 '+y+'h4');
    bolt(30,48);
  });
  shape('#172536','M23 73L71 73V86L67 91L29 91L23 86Z',2.4);
  shape('#46606b','M24 74L71 74L69 78L25 78Z',1.5);
  line(rim,1.4,'M26 74H42M56 74H69');
  const bumper='M26 78L69 78L67 86L61 88L31 88L26 85Z';
  shape(gold,bumper,1.5);
  c.save();c.clip(new Path2D(bumper));
  for(let x=19;x<76;x+=12)line(k,5.2,'M'+x+' 89l8 -13');
  line('#ffef86',.9,'M31 79L39 79M46 79L54 79M57 79L61 79');
  c.restore();
  bolt(29,82);bolt(66,82);
  line(k,1.35,'M35 86L34 84L36 85M59 82L57 84');
  // Octagonal cast-steel iris, core y=58.
  shape(teal,'M32 51L41 43L55 43L64 51V65L55 74H41L32 66Z',2.4);
  line(rim,1.35,'M33 61V52L42 44M57 46L62 51');
  oval(k,48,58,13,13);
  if(cleared){
    // The iris has shuttered. Keep the check visible on a dark steel plate.
    oval('#637989',48,58,11.4,11.4);
    oval('#132331',48,58,9.9,9.9);
    line('#344659',1.1,'M39 55H57M39 59H57M40 63H55');
    line('#afc8ce',1.1,'M38 55Q40 49 45 48');
  } else {
    oval(ember,48,58,10.15,10.1);
    oval('#301b22',48,58,8.4,8.4);
    line('#fff0b6',1.2,'M39 57Q40 51 45 50');
    if(live)glow(48,58,30,'#ff2304');
    else glow(48,58,15,'#f57c0f');
    shape(light,'M48 46L57 58L48 70L39 58Z',1.1,'#5c2216');
    shape(milk,'M48 49L54 58L48 67L42 58Z');
    shape(live?'#ff3004':'#aa3e0f','M48 53L50 58L48 63L46 58Z');
  }
  for(const x of [35,61]) for(const y of [52,64]) bolt(x,y);

  // Longhorn skull strapped to the broken posts. The horns flare out
  // beyond the shoulders to read as bone even at the 1x gameplay scale.
  mirror(right=>{
    shape(tan,'M38 15C24 19 12 17 5 4C4 20 12 29 35 27L40 24Z',2.6);
    shape(milk,'M8 11Q17 21 34 17L33 21Q12 24 8 11Z');
    shape('#7b4735','M10 20Q19 26 34 22L33 26Q18 28 10 20Z');
    line('#562b26',1,'M17 18L14 22M22 18L21 24M26 18L26 23');
    line(k,2.1,'M29 16L29 27');
    line(rust,1.55,'M27 17L27 26');
  });
  shape('#af7352','M32 16L40 9L56 9L64 16L63 27L58 32L55 43L49 46L40 43L38 34L33 30Z',2.8);
  shape(milk,'M33 16L42 10L55 10L61 15L59 22L56 31L53 32L53 40L50 43L43 42L41 31L36 28Z');
  shape('#d3af7e','M38 18L43 13L54 12L57 15L54 19L51 16L48 29L45 17L42 20Z');
  mirror(()=>{
    shape(k,'M34 21L39 21L45 26L43 31L37 28Z',.9);
    if(!cleared)shape(light,'M36 23L43 26L42 28L38 27Z');
    if(live){
      glow(40,25,13,'#ff2701');
      line(milk,1.35,'M37 24L43 26');
    }
    shape(k,'M46 34L47 40L44 39Z',.85);
    line('#754132',.95,'M39 31L42 33L43 37');
  });
  line(k,1,'M49 10L46 14L49 16L48 21M53 12L51 15');
  line('#fffefa',1.15,'M36 17L43 11M47 28L47 31');
  if(live){
    line('#ff6f2f',1.45,'M21 33L16 34L12 32M77 33L83 34L87 31M25 60L25 68M71 54L71 62');
    for(const [x,y] of [[8,41],[17,9],[78,12],[86,49],[74,66],[18,58],[68,9],[26,36]]) {
      shape('#ffde67','M'+x+' '+y+'l1 -3 1 -2 1 3Z',.9,'#fc3312');
    }
  }
  for(const rock of ['M5 87L9 82L13 84L16 89L8 90Z','M72 90L77 85L82 86L85 91L77 92Z']){
    shape('#786057',rock,1.4);
  }
  line(tan,1,'M8 85L10 84L12 85M76 88L79 86L82 88');
  if(cleared) {
    c.save();
    c.globalCompositeOperation='source-atop';
    c.fillStyle='#152f5140';c.fillRect(0,0,96,100);
    c.fillStyle='#10253646';c.fillRect(0,44,96,56);
    c.restore();
    shape('#43ffae','M35 57L40 52L46 58L56 47L62 52L46 69Z',2.1);
    line('#dbfff0',1.25,'M38 57L40 55L46 61L56 50');
  }
  // Match the restrained print texture of the farm props. Fixed grain
  // keeps unchanged portions identical when the altar changes state.
  const img=c.getImageData(0,0,192,200), p=img.data;
  let seed=707;
  for(let y=0;y<200;y++)for(let x=0;x<192;x++) {
    seed=(Math.imul(1664525,seed)+1013904223)>>>0;
    const i=4*(192*y+x);
    if(!p[i+3]) continue;
    if(x===0||x===191||y===0||y===199) throw new Error('Altar texture grazes the canvas edge');
    const shade=p[i+1]<90&&(x+y)%6<2&&(x-y)%6===0?-18:0;
    const delta=seed/4294967296*19-9+shade;
    p[i]+=delta;p[i+1]+=delta;p[i+2]+=delta;
  }
  c.putImageData(img,0,0);
  return canvas.toBuffer('image/png');
}

for(const state of ['altar','altarActive','altarCleared']){
  const png=resolve(dir,state+'.png');
  if(!existsSync(png+'.meta')){
    const template=readFileSync(resolve(dir,'tractor.png.meta'),'utf8');
    writeFileSync(png+'.meta',template.replace(/guid: [\da-f]+/,'guid: '+randomUUID().replaceAll('-','')));
  }
  const bytes=render(state);
  if(!existsSync(png)||!readFileSync(png).equals(bytes)) writeFileSync(png,bytes);
}
