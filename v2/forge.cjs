require('fs').mkdirSync('rigs',{recursive:true});
/* Dead Chime II. Fixed vertex buffers from the very same constructors as Atelier.
   Positions are authored in metres. Convert handedness once here, not on joints in the game. */
const fs=require('fs'),path=require('path'),models=require('./catalog.cjs'),T=THREE;
const root=path.resolve(process.env.DC_OUT||'../GameV2/Assets/StreamingAssets/Atelier');
fs.mkdirSync(root,{recursive:true});
const V=(...a)=>new T.Vector3(...a),cl=x=>Math.min(1,Math.max(0,x)),smooth=x=>cl(x)*cl(x)*(3-2*cl(x));
class Writer{
 constructor(name){this.fd=fs.openSync(name,'w');this.size=0;this.blob=Buffer.alloc(64*1024);this.offset=0}
 put(b){this.size+=b.byteLength;let i=0;while(i<b.byteLength)i+=fs.writeSync(this.fd,b,i,b.byteLength-i)}
 flush(){if(this.offset){this.put(this.blob.subarray(0,this.offset));this.offset=0}}
 bytes(b){this.flush();this.put(Buffer.from(b.buffer,b.byteOffset,b.byteLength))}
 i(i){if(this.offset>=this.blob.length-4)this.flush();this.blob.writeInt32LE(i,this.offset);this.offset+=4}
 s(s){let b=Buffer.from(s,'utf8');this.i(b.length);if(this.offset+b.length>this.blob.length)this.flush();b.copy(this.blob,this.offset);this.offset+=b.length}
 f(f){if(!Number.isFinite(f))throw Error('NaN scalar');if(this.offset>=this.blob.length-4)this.flush();this.blob.writeFloatLE(f,this.offset);this.offset+=4}
 done(){this.flush();fs.closeSync(this.fd)}
}
const h=T.DataUtils.toHalfFloat;
const modes={knight:[['idle',4.8,25],['action',4.8,49]],morok:[['idle',7.9,25],['action',3.95,39]],lich:[['idle',4.8],['action',4.8]],spine:[['idle',7.9],['action',4.2]],gun:[['action',6.4]],sword:[['action',Math.PI/.8]]};
const zombieClips=[['idle',7.9],['action',3.8],['fall',2.4,27]];
const types=['skip','steel','leather','cloth','skin','bone','cuticle'];
function pose(node){
 let {position:p,quaternion:r,scale:s}=node;
 return [-p.x,p.y,p.z,r.x,-r.y,-r.z,r.w,s.x,s.y,s.z]
}
function bake(id){
 const start=Date.now(),item=models[id](),obj=item.root;
 item.update(0,'rest');obj.updateMatrixWorld(true);
 let flat=[],parent=[],rest=[],lookup=new Map(),moving=new Set(),morph=new Set(),original=[];
 obj.traverse(o=>{
  let i=flat.push(o)-1;lookup.set(o,i);parent.push(lookup.get(o.parent)??-1);
  rest.push(pose(o));if(o.isMesh){let a=o.geometry.attributes;original[i]=a.position.array.slice()}
 });
 let clips=modes[id]||zombieClips;
 for(let [mode,d] of clips){
  for(let f of [.003,.13,.177,.23,.33,.47,.603,.725,.777,.816,.86,.92,.962]){
   let t=f*d;item.update(t,mode);
   flat.forEach((o,j)=>{
    if(pose(o).some((n,k)=>Math.abs(n-rest[j][k])>1e-8))moving.add(j);
    if(o.isMesh&&!morph.has(j)&&o.geometry.attributes.position.array.some((x,l)=>Math.abs(x-original[j][l])>.0000001))morph.add(j)
   })
  }
  item.update(0,'rest');
 }
 original.length=0;obj.updateMatrixWorld(true);
 let sets=new Map(),verts=0,tris=0,materials=new Set(),nMorph=0;
 let isWeapon=id==='gun'||id==='sword',isWalker=!modes[id];
 let tex=null;
 flat.forEach((o,i)=>{
  if(!o.isMesh)return;
  if(!o.visible)throw Error(id+' invisible '+i);
  let a=o.geometry.attributes;
  if(!a.position||!a.position.count)return;
  if(!a.normal)throw Error('no normal '+id+i);
  if(o.material.map)tex=o.material;
  const deform=morph.has(i);
  // One renderer per moving joint. Keep every original node and its name for sockets.
  let j=i;
  if(!moving.has(i))j=parent[i];
  if(isWeapon)while(j>0&&!moving.has(j))j=parent[j];
  if(id==='lich')while(j>0&&!moving.has(j)&&!['Голова','Лич | Голова','Корона ледяных колоколен','Звезда зимы','Кираса из лунного серебра','Синий шёлк','Royal vambrace','Ледяное ядро'].includes(flat[j].name))j=parent[j];
  if(j<0)j=0;
  let m=o.material,tag=j+'/'+Number(deform);
  if(!sets.has(tag))sets.set(tag,{j,deform,nv:0,ni:0,elems:[],names:new Set()});
  let b=sets.get(tag),g=o.geometry;
  let at=j===i?new T.Matrix4():flat[j].matrixWorld.clone().invert().multiply(o.matrixWorld);
  const norm=new T.Matrix3().getNormalMatrix(at);
  if(!Number.isFinite(at.determinant())||Math.abs(at.determinant())<1.e-14)throw Error('scale at '+o.name+' '+i+' '+at.determinant());
  let record={idx:i,base:b.nv,first:b.ni,o,a,g,m,at,norm,neg:at.determinant()<0,baseM:deform?nMorph:-1};
  if(deform)nMorph+=a.position.count;
  b.elems.push(record);b.nv+=a.position.count;b.ni+=g.index?.count||a.position.count;materials.add(m);b.names.add(m.name)
 });
 const dest=path.join(root,id+'.dcm'),w=new Writer(dest+'.tmp');w.i(0x44434d34);w.s(id);
 w.i(flat.length);
 flat.forEach((o,j)=>{w.i(parent[j]);w.s(o.name);rest[j].forEach(x=>w.f(x))});
 w.i(tex?tex.map.image.width:0);
 if(tex)for(let q of [tex.map,tex.normalMap,tex.roughnessMap])w.bytes(q.image.data);
 let deformers=[];
 w.i(sets.size);
 for(let b of sets.values()){
  let {j,nv,ni,deform,elems,names}=b;
  let data=Buffer.alloc(nv*52),fp=new Float32Array(data.buffer,data.byteOffset,nv*13),hp=new Uint16Array(data.buffer,data.byteOffset,nv*26);
  let inds=nv>=65535?new Uint32Array(ni):new Uint16Array(ni);
  let lo=V(Infinity,Infinity,Infinity),hi=V(-Infinity,-Infinity,-Infinity);
  for(let rec of elems){
   const {idx,base,first,o,a,g,m,at,norm,neg,baseM}=rec;
   const {position:p,normal:n,color:c,uv}=a,kind=m.map?6:Math.max(0,types.indexOf(m.userData.finish||'skip'));
   if(deform){rec.initial=p.array.slice();rec.initialN=n.array.slice();deformers.push(rec)}
   let v=V(),l=V(),color=m.color,emi=m.emissive.clone().multiplyScalar(m.emissiveIntensity||0);
   let rough=h(m.roughness),metal=h(m.metalness),kindh=h(kind),spec=h(m.map?m.normalScale.x:0);
   let er=h(emi.r),eg=h(emi.g),eb=h(emi.b);
   for(let k=0;k<p.count;k++){
    const off=(base+k)*13,u=off*2;v.fromBufferAttribute(p,k).applyMatrix4(at);v.x*=-1;l.fromBufferAttribute(n,k).applyNormalMatrix(norm);l.x*=-1;
    if(!Number.isFinite(v.x+v.y+v.z+l.x+l.y+l.z))throw Error('bad vertex '+o.name+' '+k);
    if(l.lengthSq()<.5)l.set(0,1,0);
    lo.min(v);hi.max(v);
    fp[off]=v.x;fp[off+1]=v.y;fp[off+2]=v.z;
    fp[off+3]=l.x;fp[off+4]=l.y;fp[off+5]=l.z;
    hp[u+12]=h(color.r*(c?c.getX(k):1));hp[u+13]=h(color.g*(c?c.getY(k):1));hp[u+14]=h(color.b*(c?c.getZ(k):1));hp[u+15]=rough;
    hp[u+16]=h(uv?uv.getX(k):v.x);hp[u+17]=h(uv?uv.getY(k):v.y);
    hp[u+18]=er;hp[u+19]=eg;hp[u+20]=eb;hp[u+21]=metal;
    hp[u+22]=kindh;hp[u+23]=spec;
    fp[off+12]=deform?baseM+k:-1;
   }
   let ii=g.index?.array||null,len=ii?.length||p.count;
   for(let k=0;k<len;k+=3){
    inds[first+k]=(ii?ii[k]:k)+base;
    inds[first+k+1]=(ii?ii[k+(neg?1:2)]:k+(neg?1:2))+base;
    inds[first+k+2]=(ii?ii[k+(neg?2:1)]:k+(neg?2:1))+base;
   }
  }
  w.i(j);w.i(+deform);w.s(flat[j].name+' / '+[...names].join(' · ').slice(0,208));
  for(let q of [...lo.toArray(),...hi.toArray()])w.f(q);
  w.i(nv);w.i(ni);
  w.bytes(data);w.bytes(inds);verts+=nv;tris+=ni/3;
 }
 let targets=[...moving].sort((a,b)=>a-b);
 w.i(targets.length);for(let i of targets)w.i(i);
 w.i(clips.length);
 let shapeCount=1,shapeParams=[];
 for(let [mode,d,morphFrames=0] of clips){
  item.update(0,'rest');let count=Math.ceil(d*60)+1,vals=new Float32Array(count*targets.length*10);
  let init=null;
  for(let frame=0;frame<count;frame++){
   let t=frame*d/(count-1);item.update(t,mode);
   let tail=mode==='idle'?smooth((t-d+1.23)/1.23):0;
   let key=targets.map(j=>pose(flat[j]));if(!init)init=key;
   for(let j=0;j<key.length;j++){
    let p=key[j],r=init[j],idx=(frame*targets.length+j)*10;
    if(tail>0){
     let q=new T.Quaternion(...p.slice(3,7)).normalize().slerp(new T.Quaternion(...r.slice(3,7)).normalize(),tail);
     for(let k of [0,1,2,7,8,9])p[k]+=tail*(r[k]-p[k]);
     p.splice(3,4,...q.toArray());
    }
    for(let k=0;k<10;k++){if(!Number.isFinite(p[k]))throw Error('key nan '+id+' '+frame+' '+k);vals[idx+k]=p[k]}
   }
  }
  w.s(mode);w.f(d);w.i(count);w.i(morphFrames>0?shapeCount:0);w.i(morphFrames);
  w.bytes(vals);if(morphFrames>0){shapeParams.push([mode,d,morphFrames]);shapeCount+=morphFrames}
 }
 w.i(nMorph);w.i(nMorph?shapeCount:0);
 if(nMorph){
  let bank=new Uint16Array(nMorph*6);w.bytes(bank);
  const p=V(),n=V(),r=V(),dN=V();
  for(let [mode,d,nkeys] of shapeParams){
   item.update(0,'rest');let first;
   for(let fi=0;fi<nkeys;fi++){
    let t=d*fi/(nkeys-1);item.update(t,mode);
    let tail=mode==='idle'?smooth((t-d+1.23)/1.23):0;
    for(let rec of deformers){
     let {a,baseM,initial,initialN,at,norm}=rec;
     let pp=a.position.array,nn=a.normal.array;
     for(let k=0,u=baseM*6;k<pp.length;k+=3,u+=6){
      p.fromArray(pp,k).applyMatrix4(at);r.fromArray(initial,k).applyMatrix4(at);p.sub(r);
      n.fromArray(nn,k).applyNormalMatrix(norm);dN.fromArray(initialN,k).applyNormalMatrix(norm);n.sub(dN);
      if(!Number.isFinite(p.x+p.y+p.z+n.x+n.y+n.z))throw Error('nan morph '+id);
      bank[u]=h(-p.x);bank[u+1]=h(p.y);bank[u+2]=h(p.z);bank[u+3]=h(-n.x);bank[u+4]=h(n.y);bank[u+5]=h(n.z)
     }
    }
    if(!fi)first=bank.slice();
    if(tail)for(let k=0;k<bank.length;k++)bank[k]=h((1-tail)*T.DataUtils.fromHalfFloat(bank[k])+tail*T.DataUtils.fromHalfFloat(first[k]));
    w.bytes(bank)
   }
  }
 }
 w.i(0x454e4421);w.done();
 fs.renameSync(dest+'.tmp',dest);
 let report={id,nodes:flat.length,triangles:tris,vertices:verts,meshes:sets.size,materials:materials.size,tracks:targets.length,morphs:nMorph,bytes:w.size,ms:Date.now()-start};
 fs.writeFileSync('rigs/'+id+'-summary.json',JSON.stringify(report));console.log(JSON.stringify(report))
}
let args=process.argv.slice(2);for(let id of args.length?args:Object.keys(models))bake(id);
