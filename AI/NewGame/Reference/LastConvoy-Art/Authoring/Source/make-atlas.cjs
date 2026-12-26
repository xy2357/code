const fs=require('fs'),path=require('path'),assert=require('node:assert/strict'),{chromium}=require('playwright');
const dst=path.join(__dirname,'../Unity/Resources/ConvoyLayers');
(async()=>{
 fs.mkdirSync(dst,{recursive:true});
 const b=await chromium.launch(process.env.CHROMIUM?{executablePath:process.env.CHROMIUM,args:['--no-sandbox']}:{});
 try{
  const p=await b.newPage();
  for(let name of ['kit','patterns'])await p.addScriptTag({path:path.resolve(__dirname,name+'.js')});
  const out=await p.evaluate(()=>{
    const entries=[],pad=4,k=2,N=448,W=2048;
    const d=document.createElement('canvas');d.width=d.height=N;
    const ctx=d.getContext('2d',{willReadFrequently:true});
    function add(name,id,i,slot){
      ctx.clearRect(0,0,N,N);ctx.save();ctx.translate(N/2,N/2);ctx.scale(k,k);
      Patterns.paint(ctx,name,id,i);ctx.restore();
      let left=N,right=0,top=N,bottom=0;
      const pix=ctx.getImageData(0,0,N,N).data;
      for(let idx=3;idx<pix.length;idx+=4){
       if(!pix[idx])continue;let px=idx>>2,x=px%N,y=px/N|0;
       left=Math.min(x,left);right=Math.max(x,right);top=Math.min(y,top);bottom=Math.max(y,bottom)
      }
      const w=right-left+1,h=bottom-top+1;
      if(Math.min(w,h,left,top,N-bottom,N-right)<2)throw Error([name,id,i,w,h]);
      entries.push({key:name+'_'+id+'_'+i,name,id,i,slot,w,h,px:N/2-left,py:N/2-top,img:ctx.getImageData(left,top,w,h)})
    }
    for(let j=0;j<4;j++)for(const [slot,name,angles] of [[0,'head',16],[1,'coat',1],[1,'arm',1],[1,'cuff',1],[1,'glove',1],[2,'thigh',1],[2,'shin',1],[2,'knee',1],[2,'shoe',8],[3,'bag',1],[4,'scarf',2],[5,'gun',16]])for(let a=0;a<angles;a++)add(name,j,a,slot);
    add('tail',2,0,1);
    for(let a=0;a<16;a++)add('gun',4,a,5);add('drum',4,0,5);add('gun',5,0,5);
    entries.sort((a,b)=>b.h-a.h||b.w-a.w);
    const rows=[];let H=0;
    for(const e of entries){
      let row=rows.find(row=>row.x+e.w+pad<=W&&row.h>=e.h);
      if(!row){row={x:pad,y:H+pad,h:e.h};rows.push(row);H+=e.h+2*pad}
      e.x=row.x;e.y=row.y;row.x+=e.w+2*pad
    }
    H=Math.ceil(H/16)*16;
    const atlas=document.createElement('canvas');atlas.width=W;atlas.height=H;
    const c=atlas.getContext('2d');
    for(let e of entries){c.putImageData(e.img,e.x,e.y);delete e.img}
    return {png:atlas.toDataURL(),meta:{width:W,height:H,ratio:k,entries,guns:Kit.guns}}
  });
  const meta=out.meta;assert.equal(new Set(meta.entries.map(e=>e.key)).size,meta.entries.length);
  fs.writeFileSync(path.join(dst,'Parts.png'),Buffer.from(out.png.split(',')[1],'base64'));
  fs.writeFileSync(path.join(dst,'Catalog.json'),JSON.stringify(meta));
  console.log('Atlas',meta.width,meta.height,meta.entries.length,'pieces',Array.from({length:6},(_,i)=>meta.entries.filter(v=>v.slot===i).length));
 }finally{await b.close()}
})().catch(e=>{console.error(e);process.exitCode=1});
