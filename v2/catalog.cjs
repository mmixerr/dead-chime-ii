require('fs').mkdirSync('rigs',{recursive:true});
const fs=require('fs');global.THREE=require('../sculpts/package/build/three.min.js');global.window=global;
for(let f of ['shape','weapons','knight','drowned','morok','lichface','licharm','lichrobe','lich','spine'])require('../studio/'+f+'.js');
const models={knight:()=>makeKnight(),sword:()=>makeSword(),gun:()=>makeGun(),morok:()=>makeMorok(),lich:()=>makeLich(),spine:()=>makeSpine(),monk:()=>makeDrowned(0),cantor:()=>makeDrowned(1),guard:()=>makeDrowned(2)};
module.exports=models;
if(require.main===module) for(let [key,build] of Object.entries(models)){
let it=build();it.update(0,'rest');let a=it.root; a.updateMatrixWorld(true);
let flat=[],f=[],group=[],n=0,c=0;let vec=v=>[-v.x,v.y,v.z].map(x=>x.toFixed(3)).join(', ');
a.traverse(o=>{let i=flat.push(o)-1,q=new THREE.Vector3();o.getWorldPosition(q);let row=i+' <'+flat.indexOf(o.parent)+'> '+o.name+'  ('+vec(q)+')'+(o.isMesh?'  ['+o.material.name+'; '+o.geometry.attributes.position.count+']':'');f.push(row);if(!o.isMesh)group.push(row);if(o.isMesh){n++;c+=(o.geometry.index?.count||o.geometry.attributes.position.count)/3}});
fs.writeFileSync('rigs/'+key+'.txt',f.join('\n'));fs.writeFileSync('rigs/'+key+'-groups.txt',group.join('\n'));console.log(key,f.length,n,c);
}
