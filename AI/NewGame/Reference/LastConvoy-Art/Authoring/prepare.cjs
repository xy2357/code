/* Seed the relative paths used by the original exporters, outside the Unity project.
   Refuse to replace work in progress. */
const fs=require('node:fs'),path=require('node:path');
const input=path.join(__dirname,'../Assets/LastConvoy');
const paths=['World/Route07.png','World/RoadCrew.png','World/RoadDrops.png','Resources/ConvoyLayers/Catalog.json','Resources/ConvoyLayers/Parts.png'].map(p=>[
    path.join(input,p),path.join(__dirname,p.replace('World/','Art/').replace('Resources/','Unity/Resources/'))
]);
for(const [a,b] of paths) {
 if(!fs.existsSync(a))throw new Error('Missing source '+a);
 if(fs.existsSync(b)&&!fs.readFileSync(a).equals(fs.readFileSync(b)))throw new Error('Already edited, refusing to overwrite '+b);
}
for(const [a,b] of paths){
 fs.mkdirSync(path.dirname(b),{recursive:true});
 if(!fs.existsSync(b))fs.copyFileSync(a,b,fs.constants.COPYFILE_EXCL);
}
console.log('Authoring inputs ready. Run node Source/build.cjs inside Authoring.');
