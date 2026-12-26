// Original Canvas ink paths to transparent RGBA. No game screenshots are sampled.
const {chromium}=require('playwright'),fs=require('node:fs'),path=require('node:path');
const dest=path.resolve(__dirname,'../Unity/Resources/ConvoyLayers');
(async()=>{
 const b=await chromium.launch(process.env.CHROMIUM?{executablePath:process.env.CHROMIUM,args:['--no-sandbox']}:{});
 try{
   const p=await b.newPage();
   await p.addScriptTag({content:'const clamp=(v,a,b)=>Math.min(b,Math.max(v,a))'});
   for(const name of ['kit','patterns','volley'])await p.addScriptTag({path:path.join(__dirname,name+'.js')});
   const {atlas,icon,bounds,strip}=await p.evaluate(()=>{
     const canvas=(w,h)=>{let a=document.createElement('canvas');a.width=w;a.height=h;return a};
     let a=canvas(2048,1280),c=a.getContext('2d'),bounds=[];
     function tile(i,fn){
       const u=256*(i%8),v=256*Math.floor(i/8);
       c.save();c.translate(u,v);c.beginPath();c.rect(0,0,256,256);c.clip();fn();c.restore();
       const d=c.getImageData(u,v,256,256).data;
       let l=256,r=0,t=256,b=0,cnt=0;
       for(let j=0;j<65536;j++)if(d[4*j+3]>2){
         let x=j%256,y=j>>8;l=Math.min(l,x);r=Math.max(r,x);t=Math.min(t,y);b=Math.max(b,y);cnt++
       }
       if(!cnt||l<1||r>254||t<1||b>254)bounds.push({i,l,r,t,b,cnt});
     }
     for(let i=0;i<24;i++)tile(i,()=>Volley.boom(c,128,155,i*.029,65,3));
     for(let i=0;i<8;i++)tile(24+i,()=>Volley.muzzle(c,58,128,0,4,i*.026));
     tile(32,()=>Volley.shell(c,{x:128,y:128,u:130,v:128,height:0,foot:187},0,14));
     tile(33,()=>Volley.aim(c,128,128,109,.88));
     tile(34,()=>Volley.ash(c,128,128,0,104,3));
     tile(35,()=>{c.strokeStyle='#fff4b6';c.lineWidth=16;c.lineCap='round';c.beginPath();c.moveTo(27,128);c.lineTo(229,128);c.stroke()});
     const icon=canvas(1248,624),g=icon.getContext('2d');
     g.translate(265,302);g.scale(13,13);Patterns.paint(g,'gun',4,0);g.translate(65*.306,4);Patterns.paint(g,'drum',4,0);
     const strip=canvas(1280,1280),z=strip.getContext('2d');
     for(let j=0;j<16;j++){
       const a=j*Math.PI/8,n=Kit.lengthAt(4,a),d=n*.36;
       z.save();z.translate(j%4*320+160,Math.floor(j/4)*320+160);
       z.scale(2.49,2.49);z.translate(-d*Math.cos(a),-d*Math.sin(a));Patterns.paint(z,'gun',4,j);
       z.translate(n*.306*Math.cos(a),4+n*.306*Math.sin(a));Patterns.paint(z,'drum',4,0);z.restore()
     }
     const pixels=z.getImageData(0,0,1280,1280).data;
     for(let y=0;y<1280;y++)for(let x=0;x<1280;x++){
       if(x%320>=4&&x%320<316&&y%320>=4&&y%320<316)continue;
       if(pixels[(x+1280*y)*4+3])throw Error('direction cell margin at '+x+','+y);
     }
     if(bounds.length)throw Error(JSON.stringify(bounds));
     return {atlas:a.toDataURL(),icon:icon.toDataURL(),strip:strip.toDataURL(),bounds}
   });
   function save(file,data){fs.writeFileSync(file,Buffer.from(data.split(',')[1],'base64'))}
   save(path.join(dest,'SweeperFX.png'),atlas);
   save(path.resolve(__dirname,'../Sweeper-Icon.png'),icon);
   save(path.resolve(__dirname,'../Sweeper-16.png'),strip);
   console.log('Empty or clipped cells',JSON.stringify(bounds))
 }finally{await b.close()}
})().catch(e=>{console.error(e);process.exitCode=1});
