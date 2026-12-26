/* One local transform per layer and time sample. Outfit selection stays live.
   Trail and contact art are transparent browser-drawn sprites on a separate sheet. */
const {chromium}=require('playwright'),fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const dir=path.resolve(__dirname,'../Unity/Resources/ConvoyLayers');
const names=['scarf','tail','thigh','shin','knee','shoe','coat','bag','head','arm','cuff','glove','gun'];
(async()=>{
 const b=await chromium.launch(process.env.CHROMIUM?{executablePath:process.env.CHROMIUM,args:['--no-sandbox']}:{});try{
   const p=await b.newPage();
   for(const name of ['kit','patterns','melee','courier'])await p.addScriptTag({path:path.join(__dirname,name+'.js')});
   const meta=JSON.parse(fs.readFileSync(path.join(dir,'Catalog.json')));
   const out=await p.evaluate(({names,meta})=>{
     const C=Courier,M=Melee,keys=new Set(meta.entries.map(e=>e.key));
     const make=(w,h)=>{const el=document.createElement('canvas');el.width=w;el.height=h;return el};
     const atlas=make(2016,1904),c=atlas.getContext('2d',{willReadFrequently:true});
     const drawn=new Set(),data=new ArrayBuffer(8*127*548),buff=new DataView(data);
     let i=0;
     function byte(v){buff.setUint8(i,v);i++}
     function id(v){buff.setInt16(i,v,true);i+=2}
     function float(v){if(!Number.isFinite(v))throw Error('invalid float');buff.setFloat32(i,v,true);i+=4}
     function cell(j,fn){
       if(drawn.has(j))return;
       drawn.add(j);c.save();const x=j%18*112,y=Math.floor(j/18)*112;
       c.translate(x+56,y+56);c.beginPath();c.rect(-56,-56,112,112);c.clip();
       fn();c.restore();
       let cnt=0;
       const d=c.getImageData(x,y,112,112).data;
       for(let k=0;k<112*112;k++)if(d[k*4+3]>1){
         if(k%112===0||k%112===111||k<112||k>=112*111)throw Error('clipped '+j);
         cnt++
       }
       if(!cnt)throw Error('empty '+j)
     }
     for(let dir=0;dir<8;dir++){
       let a=dir*Math.PI/4,mark=[0,0];
       for(let t=0;t<M.cycle;t++){
         let s=C.spawn(a,a);s.clock=t/60;s.strike=M.at(t);
         const q=C.layout(s),{k,n,age}=q.bat,h=M.spec[k].hit,idx=n-h+2;
         let trail=idx>=0&&idx<11?(dir*3+k)*11+idx:-1;
         let hit=age>=0&&age<21?264+k*12+Math.floor(age/2):-1;
         if(!age)mark=q.at(q.long-6);
         if(trail>=0)cell(trail,()=>{c.scale(.304,.304);c.translate(0,42);M.trail(c,q)});
         if(hit>=0)cell(hit,()=>M.impact(c,0,0,age,k,.58,k*.44));
         id(trail);id(hit);float(q.tip[0]);float(q.tip[1]);float(mark[0]);float(mark[1]);
         if(q.bones.length!==22)throw Error('channels');
         for(const b of q.bones){
           const type=names.indexOf(b.kind);
           if(type<0)throw Error(b.kind);
           for(let style=0;style<4;style++){
             const part=b.slot===5?5:style;
             const key=b.kind+'_'+part+'_'+b.i;
             if((b.kind!=='tail'||part===2)&&!keys.has(key))throw Error(key)
           }
           byte(type);byte(b.slot);byte(b.i);byte(0);float(b.pt[0]);float(b.pt[1]);float(b.a);float(b.sx);float(b.sy)
         }
       }
     }
     if(i!==data.byteLength)throw Error(i);
     let raw='';const u=new Uint8Array(data);
     for(let j=0;j<i;j+=16384)raw+=String.fromCharCode(...u.subarray(j,j+16384));
     const icon=make(1440,408),z=icon.getContext('2d');
     z.translate(285,204);z.scale(12,12);Patterns.paint(z,'gun',5,0);
     return {png:atlas.toDataURL(),bin:btoa(raw),count:drawn.size,icon:icon.toDataURL()}
   },{names,meta});
   const save=(f,str)=>fs.writeFileSync(f,Buffer.from(str.split(',').pop(),'base64'));
   save(path.join(dir,'Bat.bytes'),out.bin);save(path.join(dir,'BatFX.png'),out.png);save(path.join(__dirname,'../Bat-Icon.png'),out.icon);
   assert.equal(fs.statSync(path.join(dir,'Bat.bytes')).size,548*1016);
   console.log('Verified 1016 poses, 4 outfits,',out.count,'effect frames.')
 }finally{await b.close()}
})().catch(e=>{console.error(e);process.exitCode=1});
