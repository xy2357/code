const fs = require('node:fs'), vm = require('node:vm');
const src = ['kit','melee','courier'].map(x => fs.readFileSync('Reference/LastConvoy-Art/Authoring/Source/'+x+'.js','utf8')).join('\n');
const {Kit,Courier,Melee}=vm.runInNewContext(src+'\n;({Kit,Courier,Melee})');
const pairs=[];
function sample(s,g){
    const q=Courier.layout(s,[0,0,0,0,0,g]);
    pairs.push(q.tip);
}
for(let g=0;g<5;g++) for(let d=0;d<8;d++) {
    let a=d*Math.PI/4;
    for(let r=0;r<8;r++) for(let i=0;i<24;i++){
        const s=Courier.spawn(a,r*Math.PI/4,1,i/24);
        s.clock=s.p*55/121;s.shot=(i%9)*.027;
        sample(s,g);
    }
    for(let i=0;i<96;i++) {
        const s=Courier.spawn(a);
        s.clock=i/25;s.shot=10;
        sample(s,g);
    }
}
for(let d=0;d<8;d++)for(let i=0;i<127;i++){
    const s=Courier.spawn(d*Math.PI/4);
    s.clock=i/60;s.strike=Melee.at(i);
    sample(s,5);
}
fs.mkdirSync('Logs/Check',{ recursive: true });
fs.writeFileSync('Logs/Check/reference.json',JSON.stringify(pairs));
// FarmPlayCheck reads the exact same samples as little-endian (x,y) doubles.
// Keeping the original JS precision avoids rounding both sides of the comparison.
const binary=Buffer.alloc(pairs.length*16);
pairs.forEach(([x,y],i)=>{
    if(!Number.isFinite(x)||!Number.isFinite(y)) throw new Error('Invalid tip at '+i);
    binary.writeDoubleLE(x,i*16);
    binary.writeDoubleLE(y,i*16+8);
});
fs.writeFileSync('Logs/Check/reference.bin',binary);
console.log(pairs.length+' position references from original Courier.layout');
