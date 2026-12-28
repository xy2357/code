// Assemble the V2 SVG's stage and reusable vector controls. Text, rails,
// values, actors and interaction are rendered by Unity, never baked in.
// node Tools/FarmArt/tactics.cjs with @napi-rs/canvas 1.1.1
const fs=require('node:fs'),path=require('node:path')
const {createCanvas,loadImage}=require('@napi-rs/canvas')
const src=path.resolve(__dirname,'../../Review/Loadout'),dir=path.resolve(__dirname,'../../Assets/LastConvoy/Resources/Tactics')
fs.mkdirSync(dir,{recursive:true})
for(const n of ['Equipment.png','Skills.png'])fs.copyFileSync(path.join(src,'Art',n),path.join(dir,n))
const svg=fs.readFileSync(path.join(src,'Loadout-v2.svg'),'utf8')
function fragment(a,b){
 const start=svg.indexOf(a),end=svg.indexOf(b,start)
 if(start<0||end<0)throw Error('V2 SVG group missing '+a)
 return svg.slice(start,end)
}
const defs=fragment('<linearGradient id="base"','</defs>')
const stage=fragment('<g id="Workbench"','<g transform="translate(730 313)')+'</g></g></g>'
async function render(name,w,h,body){
 const doc='<svg width="'+w+'" height="'+h+'" xmlns="http://www.w3.org/2000/svg"><defs>'+defs+'</defs>'+body+'</svg>'
 const c=createCanvas(w,h)
 c.getContext('2d').drawImage(await loadImage(Buffer.from(doc)),0,0)
 fs.writeFileSync(path.join(dir,name+'.png'),c.toBuffer('image/png'))
}
const logo=fragment('<g transform="translate(51 30)','</g>')+'</g>'
const base='<rect width="1920" height="1080" fill="url(#base)"/><rect width="1920" height="119" fill="#0e172a"/><rect y="119" width="1920" height="2" fill="#24334a"/><rect y="935" width="1920" height="145" fill="#0d1629"/><rect y="935" width="1920" height="2" fill="#2b3950"/>'+logo+stage
const glyphs=[
 '<rect x="-62" y="-62" width="124" height="124" rx="7" />',
 '<path d="M-58 -30L-5 -61Q0 -64 5 -61L58 -30V30L5 61Q0 64 -5 61L-58 30Z"/>',
 '<rect x="-45" y="-45" width="90" height="90" rx="9" transform="rotate(45)"/>',
 '<circle r="59" fill="#142137" stroke-dasharray="10 8"/><path d="M0 -17V17M-17 0H17" stroke-width="4"/>'
]
let sheet=''
function draw(i,body,props=''){
 sheet+='<g transform="translate('+(i%4*144+72)+' '+(Math.floor(i/4)*144+72)+')" '+props+'>'+body+'</g>'
}
for(let i=0;i<12;i++)draw(i,glyphs[i%4],'fill="'+['url(#seat)','#46403a','#452638'][i>>2]+'" stroke="'+[(i%4===3?'#687c95':'#40516d'),'#ffcf28','#ef805f'][i>>2]+'" stroke-width="3"')
draw(12,'<rect x="-67" y="-70" width="134" height="140" rx="8" fill="#1f2c44"/>')
draw(13,'<rect x="-67" y="-70" width="134" height="140" rx="8" stroke="#ffcf28" stroke-width="3" fill="#363844"/><path d="M32 -70H60Q67 -70 67 -63V-35Z" fill="#ffcf28"/><path d="M49 -58l4 4 7 -9" stroke="#10182b" fill="none" stroke-width="3"/>')
draw(14,'<path fill="white" d="M-4 -64H44L12 -16H48L-28 64L-12 12H-48Z"/>')
draw(15,'<circle r="60" stroke="white" fill="none" stroke-width="7"/>')
for(let i=0;i<2;i++)draw(16+i,'<rect x="-40" y="-60" width="80" height="120" rx="40" fill="none" stroke="white" stroke-width="8"/><path d="M-40 -9H40M0 -7V-60" stroke="white" stroke-width="7"/><path d="M-38 -10Q-38 -58 0 -59V-10Z" transform="scale('+(i?-1:1)+' 1)" fill="white"/>')
draw(18,'<rect x="-42" y="-7" width="84" height="64" rx="10" fill="white"/><path d="M-24 -6V-32a24 24 0 0 1 48 0V-6" stroke="white" stroke-width="12" fill="none"/>')
draw(19,'<path d="M-50 -50H-7V-7H-50ZM7 -50H50V-7H7ZM-50 7H-7V50H-50ZM7 7H50V50H7Z" fill="white"/>')
// Effects use their own low-contrast ground silhouettes so that the high
// camera leaves enemy telegraphs and actual projectile paths visible.
draw(20,'<circle r="61" fill="none" stroke="#ffffff" stroke-width="1.9" stroke-dasharray="13 3"/>')
draw(21,'<path d="M-54 5Q-61 -12 -40 -20Q-45 -37 -16 -38Q2 -58 16 -40Q36 -48 41 -27Q60 -25 56 -7Q70 0 54 19Q59 36 34 34Q24 55 0 43Q-20 55 -34 34Q-62 41 -51 22Q-68 17 -54 5Z" fill="#77ba2b" stroke="#223a23" stroke-width="2"/><path fill="#bde742" d="M-44 17Q-34 36 -11 25Q-3 48 18 34Q34 30 38 13Q61 8 44 -10Q45 4 29 5Q20 34 4 17Q-11 13 -22 21Q-37 27 -44 17M-22 -28Q-5 -43 16 -27L-6 -30Z"/>')
draw(22,'<circle r="47" fill="#cfec54" stroke="#465632" stroke-width="10"/><circle r="12" cx="-15" cy="-15" fill="#fff5bc"/>')
draw(23,'<ellipse rx="61" ry="24" fill="#11162b"/>')
Promise.all([render('Bench',1920,1080,base),render('Controls',576,864,sheet)]).catch(e=>{console.error(e);process.exitCode=1})
