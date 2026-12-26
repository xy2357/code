/* Serialize just one set of pose samples for Unity. The motion stream deliberately
   contains no equipment choice and no grip-dependent transforms. */
const fs=require('node:fs'),path=require('node:path'),vm=require('node:vm'),assert=require('node:assert/strict');
const root=path.join(__dirname,'../Unity/Resources/ConvoyLayers');
const code=['kit','courier'].map(f=>fs.readFileSync(path.join(__dirname,f+'.js'),'utf8')).join('\n');
const {Kit,Courier:C}=vm.runInNewContext(code+'\n;({Kit,Courier})');
const atlas=JSON.parse(fs.readFileSync(path.join(root,'Catalog.json'),'utf8'));
const keys=new Set(atlas.entries.map(e=>e.key));
const names=['scarf','tail','thigh','shin','knee','shoe','coat','bag','head','arm','cuff','glove','gun'];
const samples=Buffer.alloc(2000000),N=22;
let offset=0,count=0;
function one(n){samples.writeUInt8(n,offset);offset++}
function float(n){assert(Number.isFinite(n));samples.writeFloatLE(n,offset);offset+=4}
function pose(s){
  const q=C.layout(s,Kit.preset(0));
  assert.equal(q.bones.length,N);
  for(let x of [...q.receiver,...q.dir,q.kick,q.tug,...q.H,...q.f,...q.shoulders[0],...q.shoulders[1],s.reload,q.gun[0]])float(x);
  for(let b of q.bones){
    let k=names.indexOf(b.kind);assert(k>=0);
    one(k);one(b.slot);one(b.i);one(b.arm+1);
    // Arm, hand and gun positions are solved at runtime from these sockets.
    if(k>=9)continue;
    for(let x of [...b.pt,b.a,b.sx,b.sy])float(x)
  }
  const stamp=q.bones.filter(b=>names.indexOf(b.kind)<9);
  for(let i=0;i<4;i++){
    const mix=C.layout(s,Kit.preset(i));
    assert.deepEqual(mix.bones.filter(b=>names.indexOf(b.kind)<9),stamp);
    for(let b of mix.bones){
       assert(Number.isFinite(b.pt[0]+b.pt[1]+b.a+b.sx+b.sy));
       if(b.kind==='tail'&&i!==2)continue;
       const key=b.kind+'_'+i+'_'+b.i;
       assert(keys.has(key),key)
    }
    assert(Math.abs(Math.hypot(mix.tip[0]-mix.base[0],mix.tip[1]+.7-mix.base[1])-mix.long)<1e-5);
  }
  const grenade=C.layout(s,[0,0,0,0,0,4]);
  assert.deepEqual(grenade.bones.filter(b=>names.indexOf(b.kind)<9),stamp);
  assert(keys.has('gun_4_'+grenade.snap)&&keys.has('drum_4_0'));
  assert([...grenade.wheel,grenade.wheelAngle,...grenade.tip,...grenade.grip,...grenade.hold].every(Number.isFinite));
  count++
}
const A=Math.PI/4;
for(let move=0;move<8;move++)for(let aim=0;aim<8;aim++)for(let i=0;i<24;i++){
  let s=C.spawn(aim*A,move*A,1,i/24);
  s.clock=s.p*C.stride/121;s.shot=(i%8)*C.stride/121/24;pose(s)
}
for(let both=0;both<2;both++)for(let j=0;j<8;j++){
 const s=C.spawn(j*A,j*A,1,.327);
 for(let i=0;i<48;i++){
   const a=j*A+(i>=14?Math.PI:0),m=both?a:j*A;
   C.advance(s,Math.cos(m)*121/60,Math.sin(m)*121/60,a);
   if(s.shot>=.163&&C.settled(s))C.fire(s);
   pose(s)
 }
}
assert.equal(count,2304);assert.equal(offset/count,452);
fs.writeFileSync(path.join(root,'Skeleton.bytes'),samples.subarray(0,offset));
console.log(count,'shared pose records,',offset,'bytes. All four sets and the Sweeper match on non-weapon anchors.');
