/* Optional bake. Requires Playwright + Chromium, no remote requests. */
const {chromium}=require('playwright'),fs=require('fs'),path=require('path'),assert=require('node:assert/strict');
const dst=path.join(__dirname,'../Unity');
(async()=>{
 fs.mkdirSync(dst,{recursive:true});
 const browser=await chromium.launch(process.env.CHROMIUM?{executablePath:process.env.CHROMIUM,args:['--no-sandbox']}:{}); 
 try{
 const p=await browser.newPage();
 await p.addScriptTag({content:fs.readFileSync(path.join(__dirname,'motion.js'),'utf8')});
 for(let id=0;id<5;id++){
 const out=await p.evaluate(id=>{
   let clips=[],cols=16,row=0,size=id===4?256:id===2?160:128,pivot=id===4?21:id===2?30:20;
   function add(name,count,duration,loop=false,contact=-1,flip=false){
     clips.push({name:name+(flip?'Left':''),row,count,duration,loop,contact,flip});row+=Math.ceil(count/cols)
   }
   for(const left of (id===4?[false,true]:[false])){
     add('idle',16,1,true,-1,left);add('walk',32,Motion.cycle[id],true,-1,left);
     if(id===0){
       add('shoot',9,.15);add('reload',32,.92);add('dash',9,.15);add('shootRun',32,Motion.cycle[id],true)
     }else{
       add('attack',id>=3?48:24,Motion.lengths[id],false,Motion.wind[id],left);
       add('fall',16,id===4?.55:.37,false,-1,left)
     }
     add('hit',12,.2,false,-1,left)
   }
   let can=document.createElement('canvas');can.width=cols*size;can.height=row*size;
   let g=can.getContext('2d'),tmp=document.createElement('canvas');tmp.width=size+32;tmp.height=size+32;
   let test=tmp.getContext('2d',{willReadFrequently:true}),edge=[],frames=0,minEdge=200;
   for(let clip of clips){
    const nm=clip.name.replace('Left','');
    for(let i=0;i<clip.count;i++){
      const u=i/(clip.loop?clip.count:clip.count-1),pose=Motion.fromClip(id,nm,u);pose.flip=clip.flip;
      test.clearRect(0,0,tmp.width,tmp.height);
      Motion.draw(test,id,pose,size/2+16,size-pivot+16,2);
      const pix=test.getImageData(0,0,tmp.width,tmp.height).data;let px=0;
      for(let j=3;j<pix.length;j+=4)if(pix[j]>8){
        px++;let x=(j>>2)%tmp.width-16,y=Math.floor((j>>2)/tmp.width)-16;
        minEdge=Math.min(minEdge,x,y,size-1-x,size-1-y)
      }
      if(px<50||minEdge<0)edge.push([clip.name,i,px,minEdge]);
      let xx=(i%cols)*size,yy=(clip.row+Math.floor(i/cols))*size;
      g.drawImage(tmp,16,16,size,size,xx,yy,size,size);frames++;
    }
   }
   return {data:can.toDataURL(),meta:{size,columns:cols,pivot,ppu:64,clips},edge,frames,minEdge}
 },id);
 let name=['Runner','Trucker','Scarecrow','Hound','Foreman'][id];console.log(name,out.frames,'frames, minimum margin',out.minEdge);
 assert.equal(out.edge.length,0,JSON.stringify(out.edge.slice(0,3)));
 fs.writeFileSync(path.join(dst,name+'.png'),Buffer.from(out.data.split(',')[1],'base64'));
 fs.writeFileSync(path.join(dst,name+'.json'),JSON.stringify(out.meta,null,2));
 }
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1})
