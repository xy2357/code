const fs=require('fs'),path=require('path'),root=path.resolve(__dirname,'..');
function src(name){return fs.readFileSync(path.join(__dirname,name),'utf8')}
const art=path.resolve(root,'Unity/Resources/ConvoyLayers');
const page=src('page.html').replace('/*STYLE*/',()=>src('style.css'))
 .replace('/*SCRIPT*/',()=>['atlas.js','kit.js','patterns.js','melee.js','courier.js','motion.js','volley.js','battle.js','draw.js','range.js','studio.js','closet.js','demo.js','input.js'].map(src).join('\n'))
 .replace('/*PART_DATA*/',()=>fs.readFileSync(path.join(art,'Catalog.json'),'utf8'))
 .replace('{{Parts}}',()=>'data:image/png;base64,'+fs.readFileSync(path.join(art,'Parts.png')).toString('base64'))
 .replaceAll(/\{\{(\w+)\}\}/g,(_,id)=>'data:image/png;base64,'+fs.readFileSync(path.join(root,'Art',id+'.png')).toString('base64'));
fs.writeFileSync(path.join(root,'Bat.html'),page);
