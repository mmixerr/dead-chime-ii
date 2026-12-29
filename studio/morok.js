/* Морок — звонарь пустого хора.  Model space in metres, forward +Z.
 * All surfaces, carvings, chains and folds are made here. No runtime asset fetches. */
(function(){
'use strict';
window.makeMorok=function(){
const T=THREE, {sin,cos,abs,min,max,sqrt,pow,PI,exp}=Math, TAU=2*PI;
const v=(x=0,y=0,z=0)=>new T.Vector3(x,y,z), vec=a=>a.isVector3?a:v(...a);
const sat=x=>min(1,max(0,x)), lerp=(a,b,t)=>a+(b-a)*t, smooth=x=>(x=sat(x),x*x*(3-2*x));
const L=(a,b,t)=>vec(a).clone().lerp(vec(b),t), shift=(a,x,y,z)=>vec(a).clone().add(v(x,y,z)), 
      coord=(a,n,d=n)=>[a.x,a.y,a.z,n,d], mul=(a,s)=>vec(a).clone().multiplyScalar(s);
let seed=149727, random=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296);
function mat(name,color,roughness,metalness=0,finish='skin',emissive=0,gain=1,double=false){
 const m=new T.MeshStandardMaterial({name,color,roughness,metalness,vertexColors:true,
   emissive,emissiveIntensity:gain,side:double?T.DoubleSide:T.FrontSide}); m.userData.finish=finish; return m;
}
const skin=mat('Morok • Cobalt hide',0x2a4b99,.429,.117),
      deep=mat('Morok • Indigo folds',0x1e326b,.44,.12),
      light=mat('Morok • Raised sinews',0x4267b1,.411,.109),
      veins=mat('Morok • Blue veins',0x273b71,.39,.09),
      blood=mat('Morok • Healed cuts',0x763344,.47,.06,'leather'),
      scute=mat('Morok • Shoulder scutes',0x22376a,.31,.29,'bone'),
      black=mat('Morok • Obsidian talons',0x101324,.235,.36,'bone'),
      rib=mat('Morok • Wing bones',0x263e85,.37,.18),
      web=mat('Morok • Nocturne membrane',0x243679,.477,.12,'leather',0,1,true),
      horn=mat('Morok • Smoked ivory',0xae9b89,.406,.156,'bone'),
      tooth=mat('Morok • Fangs',0xe7d5ac,.333,.061,'bone'),
      gums=mat('Morok • Dark gums',0x5e1627,.314,.03,'skin'),
      tongue=mat('Morok • Rasp',0x722438,.339,.017,'skin'),
      throat=mat('Morok • Cavity',0x210612,.53,0,'skip',0,1,true),
      shadow=mat('Morok • Eye socket',0x090814,.63,0,'skip',0,1,true),
      fire=mat('Morok • Furnace',0xffac20,.3,.2,'skip',0xff4c03,3.8,true),
      glow=mat('Morok • Flare',0xffdf7c,.23,.1,'skip',0xffac32,5,true),
      darkGold=mat('Morok • Blackened brass',0x805137,.43,.75,'steel'),
      gold=mat('Morok • Chased bronze',0xd99449,.32,.80,'steel'),
      edge=mat('Morok • Gilt edges',0xf2bc70,.26,.83,'steel'),
      bellMetal=mat('Morok • Fire in the bell',0xe6812d,.36,.78,'steel',0xff5500,.53,true),
      cloth=mat('Morok • Funeral linen',0x232945,.71,.04,'cloth',0,1,true),
      cloth2=mat('Morok • Torn lining',0x151a30,.68,.09,'cloth',0,1,true),
      cord=mat('Morok • Bound leather',0x342634,.51,.12,'leather');
let S=1, P, serial=0;
const origins=new Map(), buckets=new Map(), pieces=[];
function joint(parent,name,a){
 const child=new T.Group(); child.name='Morok | '+name;
 const at=v(S*a[0],a[1],a[2]); origins.set(child,at);
 if(parent){ child.position.copy(at).sub(origins.get(parent));parent.add(child); }
 pieces.push(child);return child;
}
const root=joint(null,'Звонарь пустого хора',[0,0,0]);P=root;
function color(p,f=1,r=1,g=1,b=1){p.R=f*r;p.G=f*g;p.B=f*b;return p;}
function batch(m){
 const key=P.uuid+m.uuid;
 if(!buckets.has(key))buckets.set(key,{P,m,pos:[],idx:[],col:[],uv:[],join:[]});
 return buckets.get(key);
}
// Patches keep their own UV islands. Join the normals across each periodic seam.
function patch(m,n,k,fn,opts={}){
 const b=batch(m), at=origins.get(P), off=b.pos.length/3, forward=(S===1)!==!!opts.flip;
 const su=opts.su||1,sv=opts.sv||1;
 for(let i=0;i<=n;i++){
  const u=i/n;
  for(let j=0;j<=k;j++){
   const w=j/k, p=fn(u,w), z=off+i*(k+1)+j;
   b.pos.push(p.x*S-at.x,p.y-at.y,p.z-at.z);
   b.col.push(p.R??1,p.G??1,p.B??1); b.uv.push(u*su,w*sv);
   if(opts.loop&&j===k)b.join.push(z-k,z);
   if(opts.closed&&i===n)b.join.push(z-n*(k+1),z);
   if(i<n&&j<k&&(!opts.hole||!opts.hole((i+.5)/n,(j+.5)/k))){
    const a=z+1,d=z+k+1,c=d+1;
    if(forward)b.idx.push(z,a,d,d,a,c); else b.idx.push(z,d,a,d,c,a);
   }
  }
 }
}
function bake(){
 seal();
 for(const b of buckets.values()){
  const geom=new T.BufferGeometry();
  for(const [key,data,size] of [['position',b.pos,3],['uv',b.uv,2],['color',b.col,3]])geom.setAttribute(key,new T.Float32BufferAttribute(data,size));
  geom.setIndex(b.idx);geom.computeVertexNormals();
  const attr=geom.attributes.normal, a=v(),c=v();
  for(let i=0;i<b.join.length;i+=2){
    let j=b.join[i],k=b.join[i+1]; a.fromBufferAttribute(attr,j).add(c.fromBufferAttribute(attr,k)).normalize();
    attr.setXYZ(j,a.x,a.y,a.z);attr.setXYZ(k,a.x,a.y,a.z);
  }
  // Cut-outs leave interior samples not referenced by any triangle. Keep
  // only the stitched border in the render/export buffers.
  if(b.m===web||b.m===cloth||b.m===cloth2){
   const count=attr.count,map=new Int32Array(count).fill(-1),idx=geom.index.array;
   for(const i of idx)map[i]=0;
   let n=0;for(let i=0;i<count;i++)if(map[i]===0)map[i]=n++;
   if(n<count){
    for(let i=0;i<idx.length;i++)idx[i]=map[idx[i]];
    for(const [key,a] of Object.entries(geom.attributes)){
     const k=a.itemSize,packed=new Float32Array(k*n);
     for(let i=0;i<count;i++)if(map[i]>=0){
      const offset=map[i]*k;for(let j=0;j<k;j++)packed[offset+j]=a.array[i*k+j];
     }
     geom.setAttribute(key,new T.BufferAttribute(packed,k));
    }
   }
  }
  const mesh=new T.Mesh(geom,b.m);
  mesh.name=b.m.name+' '+(++serial);
  mesh.castShadow=mesh.receiveShadow=true;b.P.add(mesh); b.pos=b.col=b.idx=b.join=b.uv=null;
 }
 buckets.clear();
}
// Smooth signed-distance union of swept elliptical muscle sections. A dual grid
// fits one surface vertex to the zero crossings of each occupied cell. Incisions,
// striations and vessels are impressed into that same skin before reconstruction.
const fields=new Map();
function flesh(pts,f,m,steps){
 if(!fields.has(P))fields.set(P,{forms:[],marks:[]});
 const field=fields.get(P),section=[];
 for(let i=0;i<=steps;i++){
  const t=i/steps,p=cubic(pts,t),c=v(...p),x=f(t,0).sub(c).normalize(),y=f(t,PI/2).sub(c).normalize();
  const r=max(.001,p[3]),s=max(.001,p[4]);
  c.x*=S;x.x*=S;y.x*=S;
  section.push({c,x,y,r,s});
 }
 field.forms.push({section,hue:m===deep?.68:1});
 f.flesh=field;
}
function imprint(f,points,r,m){
 const mark=points.map(a=>[a[0]*S,a[1],a[2],a[3]]);
 f.flesh.marks.push([mark,m]);
 if(m===veins&&r>=.009){
  const n=points.length;
  for(let j=0;j<2;j++){
   const off=Math.floor(n*(.19+j*.23)),sgn=j?1:-1, k=min(6,n-off-1);
   const p=points[off],q=points[off+k],d=vec(q).sub(vec(p)).normalize();
   let dir=v(0,0,1).cross(d).normalize().multiplyScalar(sgn);
   if(dir.lengthSq()<.5)dir=v(0,1,0).cross(d).normalize().multiplyScalar(sgn);
   const sec=[];
   for(let l=0;l<=k;l++){
    const t=l/k,h=vec(points[off+l]).addScaledVector(dir,t*(.045+.023*j)+.007*sin(t*16));
    sec.push([S*h.x,h.y,h.z,r*(1-t)*.77]);
   }
   f.flesh.marks.push([sec,m]);
  }
 }
}
function reconstruct(part,field){
 P=part;const at=origins.get(P),b=batch(skin),isHead=part===head||part===mandible,
  hand=part.name.includes('Clutch'),leg=part===root,torax=part===trunk;
 const h=isHead?.0078:hand?.0096:leg?.0186:torax?.0164:.0149;
 const box=new T.Box3();
 for(const form of field.forms)for(const e of form.section){
  const r=max(e.r,e.s)+.073;
  box.expandByPoint(shift(e.c,-r,-r,-r));box.expandByPoint(shift(e.c,r,r,r));
 }
 const X=box.min.x,Y=box.min.y,Z=box.min.z;
 const nx=Math.ceil((box.max.x-X)/h)+2,ny=Math.ceil((box.max.y-Y)/h)+2,nz=Math.ceil((box.max.z-Z)/h)+2;
 const A=nx,B=nx*ny,C=B*nz, vox=new Float32Array(C).fill(10),scratch=new Float32Array(C).fill(10);
 const shade=new Float32Array(C),wound=new Float32Array(C),ids=new Int32Array(C);
 let blend=isHead?.017:hand?.015:leg?.039:.043;
 const axial=isHead?6.6:2.4;
 for(const {section,hue} of field.forms){
  let x0=nx,y0=ny,z0=nz,x1=0,y1=0,z1=0;
  let maxrad=0;for(let q of section)maxrad=max(q.r,q.s,maxrad);
  const k=min(blend,max(.007,maxrad*.294));
  for(let n=0;n<section.length-1;n++){
   const p=section[n],q=section[n+1],a=p.c,c=q.c;
   const dx=c.x-a.x,dy=c.y-a.y,dz=c.z-a.z,inv=1/max(.0000001,dx*dx+dy*dy+dz*dz);
   const margin=max(p.r,p.s,q.r,q.s)+k+h*1.12;
   const l=max(0,Math.floor((min(a.x,c.x)-margin-X)/h)),u=min(nx,1+Math.ceil((max(a.x,c.x)+margin-X)/h)),
    m=max(0,Math.floor((min(a.y,c.y)-margin-Y)/h)),w=min(ny,1+Math.ceil((max(a.y,c.y)+margin-Y)/h)),
    g=max(0,Math.floor((min(a.z,c.z)-margin-Z)/h)),d=min(nz,1+Math.ceil((max(a.z,c.z)+margin-Z)/h));
   x0=min(l,x0);x1=max(u,x1);y0=min(m,y0);y1=max(w,y1);z0=min(g,z0);z1=max(d,z1);
   const ax=p.x,ay=p.y,minX=min(a.x,c.x)-X,maxX=max(a.x,c.x)-X,
    area=(margin+h)*(margin+h),rCap=(margin+h*1.05)**2;
   for(let z=g;z<d;z++){
    const zz=Z+z*h-a.z,gz=max(min(0,dz)-zz,0,zz-max(0,dz));
    for(let y=m;y<w;y++){
     const yy=Y+y*h-a.y,pd=yy*dy+zz*dz,gy=max(min(0,dy)-yy,0,yy-max(0,dy));
     const rr2=area-gz*gz-gy*gy;if(rr2<=0)continue;
     const span=sqrt(rr2),start=max(l,Math.floor((minX-span)/h)),end=min(u,Math.ceil((maxX+span)/h)+1);
     let I=z*B+y*A+start;
     for(let x=start;x<end;x++,I++){
      const xx=X+x*h-a.x,s=(xx*dx+pd)*inv,t=s<0?0:s>1?1:s,
       ox=xx-t*dx,oy=yy-t*dy,oz=zz-t*dz,rr=ox*ox+oy*oy+oz*oz;
      if(rr>rCap)continue;
      const rx=p.r+t*(q.r-p.r),ry=p.s+t*(q.s-p.s),ra=min(rx,ry),rb=max(rx,ry);
      if(rr>(rb+k+2*h)*(rb+k+2*h))continue;
      let ex=ox*(ax.x+t*(q.x.x-ax.x))+oy*(ax.y+t*(q.x.y-ax.y))+oz*(ax.z+t*(q.x.z-ax.z)),
          ey=ox*(ay.x+t*(q.y.x-ay.x))+oy*(ay.y+t*(q.y.y-ay.y))+oz*(ay.z+t*(q.y.z-ay.z));
      const l2=max(0,rr-ex*ex-ey*ey);
      const D=(sqrt(ex*ex/(rx*rx)+ey*ey/(ry*ry)+axial*l2/(ra*ra)) - 1)*ra;
      if(D<scratch[I])scratch[I]=D;
     }
    }
   }
  }
  for(let z=z0;z<z1;z++)for(let y=y0;y<y1;y++){
   let I=z*B+y*A+x0;
   for(let x=x0;x<x1;x++,I++){
    const da=vox[I],db=scratch[I];if(db===10)continue;scratch[I]=10;
    const d=min(1,max(0,.5+.5*(da-db)/k));
    vox[I]=da+(db-da)*d-k*d*(1-d);
    shade[I]=shade[I]*(1-d)+hue*d-.611*d*(1-d);
   }
  }
 }
 if(part===head){
   // Cut the tilted orbital fossae back through the frontal sweep.
   for(let z=0;z<nz;z++){
    const dz=Z+z*h-1.479;if(abs(dz)>.31)continue;
    for(let y=0;y<ny;y++){
     const dy=Y+y*h-3.754;if(abs(dy)>.246)continue;
     let I=z*B+y*A;
     for(let x=0;x<nx;x++,I++){
      const dx=abs(X+x*h)-.206;
      const a=(.724*dx+.39*dy-.567*dz)/.227,
       b=(-.347*dx+.92*dy+.174*dz)/.071,c=(.603*dx+.063*dy+.795*dz)/.122;
      const cut=(1-sqrt(a*a+b*b+c*c))*.081;
      let d=sat(.5+.5*(cut-vox[I])/.019);
      vox[I]=lerp(vox[I],cut,d)+.019*d*(1-d);shade[I]=lerp(shade[I],.25,d);
     }
    }
   }
  }
// Project a second set of branching, subdermal vessels onto the fused skin.
// This preserves uninterrupted courses across muscle boundaries and deep folds.
 function frontMark(points,r,m=veins,jitter=.013,scale=1){
  const n=7*(points.length-1),path=[],phase=points[0][0]*31+points[0][1]*17;
  for(let i=0;i<=n;i++){
   const t=i/n,a=cubic(points,t),xx=scale*(a[0]+jitter*(sin(t*12+phase)+.44*sin(t*34+phase)+.22*sin(t*74+phase))),
    yy=a[1]+jitter*(.66*sin(t*16+phase)+.32*sin(t*41+phase));
   const u=(xx-X)/h,v=(yy-Y)/h,x=Math.floor(u),y=Math.floor(v);
   if(x<0||x+1>=nx||y<0||y+1>=ny)continue;
   let high=10;
   for(let z=nz-1;z>=0;z--){
    const I=z*B+y*A+x;
    const value=lerp(lerp(vox[I],vox[I+1],u-x),lerp(vox[I+A],vox[I+A+1],u-x),v-y);
    if(value<=0){
     const zz=Z+h*(z-value/(high-value));
     path.push([xx,yy,zz,r*(.077+.923*pow(sin(PI*t),.59))*(1+.133*sin(t*14+phase))]);break;
    }
    high=value;
   }
  }
  if(path.length>1)field.marks.push([path,m]);
 }
 for(const s of [-1,1]){
  const near=s<0,dx=near?.053:-.044,dy=near?-.047:.019;
  for(const [member,side] of arms)if(member===part&&side===s){
   const lines=[
    [[.73,3.546],[.89,3.489],[1.041,3.41],[1.163,3.313],[1.229,3.194],[1.396,3.117],[1.575,3.036],[1.685+dx,2.973+dy]],
    [[.905,3.495],[1.036,3.541],[1.165,3.493],[1.287,3.374]],
    [[1.155,3.309],[1.263,3.29],[1.375,3.177],[1.547,3.102],[1.63,3.048]],
    [[1.335,3.13],[1.39,3.011],[1.51,2.965],[1.647,2.948]],
    [[.863,3.382],[.97,3.327],[1.124,3.303],[1.251,3.262]]];
   lines.forEach((a,i)=>frontMark(a,i===0?.0165:.0095,i===4?light:veins,.013,s));
   for(let i=0;i<5;i++)frontMark([[.817,3.642-i*.038],[.969,3.631-i*.046],[1.139,3.561-i*.047],[1.266,3.403-i*.046]],.0102,i%2?light:skin,.004,s);
  }
  for(const [member,side] of forearms)if(member===part&&side===s){
   const lines=[[[1.649,2.96],[1.705,2.859],[1.846,2.723],[1.919,2.594],[2.015,2.393],[2.064,2.237]],
    [[1.827,2.744],[1.813,2.68],[1.871,2.57],[1.919,2.494],[1.957,2.36]],
    [[1.906,2.608],[1.978,2.631],[2.067,2.558],[2.086,2.436]],
    [[1.805,2.947],[1.962,2.861],[2.015,2.729],[2.071,2.589],[2.117,2.348]],
    [[1.762,2.878],[1.826,2.817],[1.928,2.797],[1.992,2.738]]];
   lines.forEach((a,i)=>frontMark(a.map(p=>[p[0]+dx,p[1]+dy]),i===0?.017:i===3?.015:.0117,i===3?light:veins,.013,s));
  }
  if(leg){
   const x=near?.11:-.07,y=near?.05:-.075;
   for(let i=0;i<4;i++)frontMark([[.479,1.982],[.653,1.85+i*.033],[.801+x*.15,1.745+i*.037],
    [1.01+x*.33,1.625+i*.024+y],[1.139+x*.48,1.425+y]],.0125,i%2?light:deep,.0045,s);
   frontMark([[.414,1.919],[.636,1.862],[.75,1.783],[.812,1.679],[.946+x*.5,1.592+y],[1.027+x*.5,1.395+y]],.018,veins,.017,s);
   frontMark([[.733,1.798],[.835,1.795],[.928,1.726],[.986+x*.42,1.555+y]],.012,veins,.013,s);
   frontMark([[1.066+x*.5,1.481+y],[1.148+x*.5,1.334+y],[1.201+x*.68,1.139],[1.293+x*.8,.945],
    [1.402+x,.769],[1.494+x,.526]],.017,light,.008,s);
   frontMark([[1.201+x*.63,1.31+y],[1.292+x*.69,1.188],[1.341+x*.8,.969],[1.38+x,.781],[1.48+x,.577]],.0135,veins,.013,s);
  }
  if(part===head){
   for(let j=0;j<4;j++)frontMark([[.153,3.659],[.224+j*.013,3.615-j*.016],[.327,3.593-j*.027],[.407,3.644-j*.033]],.0083,j%2?veins:light,.003,s);
   frontMark([[.122,3.643],[.163,3.621],[.187,3.579],[.23,3.548],[.265,3.507]],.0095,veins,.004,s);
   if(s===-1)frontMark([[.323,3.696],[.318,3.623],[.29,3.549],[.293,3.487]],.0067,blood,.003,s);
  }
 }
 // Relief follows the original muscle splines while tapering where a muscle dives below the skin.
 for(const [path,m] of field.marks){
  const scar=m===blood, dark=m===veins||m===deep;
  for(let j=0;j<path.length-1;j++){
   const p=path[j],q=path[j+1],dx=q[0]-p[0],dy=q[1]-p[1],dz=q[2]-p[2],
    inv=1/max(.0000001,dx*dx+dy*dy+dz*dz),delta=max(p[3],q[3])*2.4+1.4*h;
   const l=max(0,Math.floor((min(p[0],q[0])-delta-X)/h)),u=min(nx,1+Math.ceil((max(p[0],q[0])+delta-X)/h)),
    m0=max(0,Math.floor((min(p[1],q[1])-delta-Y)/h)),w=min(ny,1+Math.ceil((max(p[1],q[1])+delta-Y)/h)),
    g=max(0,Math.floor((min(p[2],q[2])-delta-Z)/h)),d=min(nz,1+Math.ceil((max(p[2],q[2])+delta-Z)/h));
   for(let z=g;z<d;z++)for(let y=m0;y<w;y++){
    let I=z*B+y*A+l;
    for(let x=l;x<u;x++,I++){
     if(abs(vox[I])>h*1.8)continue;
     let xx=X+h*x-p[0],yy=Y+h*y-p[1],zz=Z+h*z-p[2];
     const t=sat((xx*dx+yy*dy+zz*dz)*inv),r=lerp(p[3],q[3],t);
     xx-=t*dx;yy-=t*dy;zz-=t*dz;
     const dist=sqrt(xx*xx+yy*yy+zz*zz), radius=max(1.118*h,r*(scar?1.22:1.811));
     const f=smooth(1-dist/(radius+h*.64)),amp=f*r;
     if(amp<.0002)continue;
     const sign=scar?-1:1,disp=sign*amp*(scar?.77:dark?1.138:.795);
     if(abs(disp)>abs(scratch[I])||scratch[I]===10)scratch[I]=disp;
     if(scar)wound[I]=max(wound[I],f*1.27);
     else if(dark&&wound[I]<=0)wound[I]=min(wound[I],-f);
    }
   }
  }
 }
 for(let i=0;i<C;i++)if(scratch[i]!==10)vox[i]-=scratch[i];
 const corners=[0,1,A,A+1,B,B+1,B+A,B+A+1],edges=[];
 for(let i=0;i<8;i++)for(let k=1;k<=4;k*=2)if(!(i&k))edges.push(i,i+k);
 function face(I,a,d,inside){
   const ia=ids[I]-1,ib=ids[I-a]-1,ic=ids[I-a-d]-1,id=ids[I-d]-1;
   if(min(ia,ib,ic,id)<0)return;
   if(inside)b.idx.push(ia,ib,ic,ia,ic,id);else b.idx.push(ia,ic,ib,ia,id,ic);
 }
 for(let z=0;z<nz-1;z++)for(let y=0;y<ny-1;y++){
  let I=z*B+y*A;
  for(let x=0;x<nx-1;x++,I++){
   const base=vox[I];if(base>h*2.7||base<-h*2.7)continue;
   let mask=0;for(let j=0;j<8;j++)if(vox[I+corners[j]]<0)mask|=1<<j;
   if(mask===0||mask===255)continue;
   let ax=0,ay=0,az=0,w=0,tone=0,bite=0;
   for(let j=0;j<24;j+=2){
    const c=edges[j],d=edges[j+1],i=I+corners[c],k=I+corners[d];
    if((vox[i]<0)===(vox[k]<0))continue;
    const t=vox[i]/(vox[i]-vox[k]);
    ax+=lerp(c&1,d&1,t);ay+=lerp(c&2,d&2,t)*.5;az+=lerp(c&4,d&4,t)*.25;
    tone+=lerp(shade[i],shade[k],t);bite+=lerp(wound[i],wound[k],t);w++;
   }
   const px=X+h*(x+ax/w),py=Y+h*(y+ay/w),pz=Z+h*(z+az/w);
   let jitter=(sin(px*97+pz*141+sin(py*117))*sin(py*99+px*71)+.5*sin(px*247+py*329)*sin(pz*297));
   const a=sin(px*8.15+py*5.42+sin(pz*17))*sin(pz*8.8-px*13.4+sin(py*12)),q=sin(px*31+py*47)*sin(pz*61+px*17);
   const ripple=(.041*jitter+.064*q+.053*a)*h;
   const u=px+ripple,t=py+ripple,d=pz+ripple;
   ids[I]=b.pos.length/3+1;
   b.pos.push(u-at.x,(leg&&t<.042?max(.001,t):t)-at.y,d-at.z);b.uv.push(u-.574*d,t+.656*d);
   const lum=(tone/w)*(.88+.163*jitter+.094*q+.137*a),woundmark=max(0,bite/w),veinmark=max(0,-bite/w);
   const dot=sin(px*311+py*243)*sin(pz*307-py*261)>.941?.46:1;
   let red=dot*lum*(.94+.28*a-.79*veinmark)+woundmark*5.74,
    grn=dot*lum*(1+.264*a+.1*q-.59*veinmark-.61*woundmark),
    blu=dot*lum*(.975-.124*a-.37*veinmark-.68*woundmark);
   if(isHead&&py<3.632&&py>2.91&&pz>1.11){
    const path=part===head?topArch:botArch;
    let dist=10;
    for(let i=0;i<path.length-1;i++){
     const a=path[i],c=path[i+1],x=abs(px)-a[0],y=py-a[1],z=pz-a[2],dx=c[0]-a[0],dy=c[1]-a[1],dz=c[2]-a[2],
      f=sat((x*dx+y*dy+z*dz)/(dx*dx+dy*dy+dz*dz));
     dist=min(dist,(x-dx*f)**2+(y-dy*f)**2+(z-dz*f)**2);
    }
    const fade=smooth((.094-sqrt(dist)+.005*q)/.062);
    red=lerp(red,2.98*lum,fade);grn=lerp(grn,.163*lum,fade);blu=lerp(blu,.118*lum,fade);
   }
   b.col.push(max(0,red),max(0,grn),max(0,blu));
   const inside=base<0;
   if(inside!==(vox[I+1]<0))face(I,A,B,inside);
   if(inside!==(vox[I+A]<0))face(I,B,1,inside);
   if(inside!==(vox[I+B]<0))face(I,1,A,inside);
  }
 }
}
function seal(){
 for(const [part,field] of fields)reconstruct(part,field);
 fields.clear();
}
// Hermite cross sections with non-overshooting tips.
function cat(a,b,c,d,t){
 const m=.5*(c-a),n=.5*(d-b);return b+t*(m+t*(3*(c-b)-2*m-n+t*(2*(b-c)+m+n)));
}
function cubic(list,t){
 const end=list.length-1, f=sat(t)*end, i=min(end-1,Math.floor(f)), u=f-i, a=list[max(0,i-1)], b=list[i],c=list[i+1],d=list[min(end,i+2)];
 const o=[];for(let j=0;j<b.length;j++)o[j]=cat(a[j],b[j],c[j],d[j],u);return o;
}
function curve(pts,t){return v(...cubic(pts,t));}
function wave(t,a,k){return .51*sin(7*a+4*t+k)+.29*sin(13*a-6*t+1.6*k)+.2*sin(19*a+sin(11*t)+k);}
// Parallel-transported anatomical loft. Two radii, muscle fibres, twist, groove depth and colour per ring.
function tube(points,m=skin,N=4,K=14,o={}){
 const pts=points.map(a=>[a[0],a[1],a[2],a[3],a[4]??a[3]]), steps=(pts.length-1)*N,
       phase=random()*TAU, direction=vec(pts[pts.length-1]).sub(vec(pts[0])).normalize();
 let prevX, cache=-1,c,x,y,rx,ry;
 const axes=[], ref=o.ref?vec(o.ref):abs(direction.z)>.84?v(0,1,0):v(0,0,1);
 let length=0,rad=0;
 for(let i=0;i<=steps;i++){
  const u=i/steps,tan=curve(pts,u+.0003).sub(curve(pts,u-.0003)).normalize();
  let ax=prevX?prevX.clone().addScaledVector(tan,-tan.dot(prevX)):v().crossVectors(ref,tan);
  if(ax.lengthSq()<.00001)ax.crossVectors(abs(tan.y)<.8?v(0,1,0):v(1,0,0),tan);
  prevX=ax.normalize();axes.push(prevX);
  if(i)length+=curve(pts,u).distanceTo(curve(pts,(i-1)/steps));
  rad+=cubic(pts,u)[3]/(steps+1);
 }
 function f(t,a,h=0){
  if(t!==cache){
   cache=t; const r=cubic(pts,t);c=v(...r);rx=max(.00008,r[3]);ry=max(.00008,r[4]);
   const i=min(steps-1,Math.floor(sat(t)*steps)),tan=curve(pts,t+.0003).sub(curve(pts,t-.0003)).normalize();
   x=L(axes[i],axes[i+1],t*steps-i).normalize();y=v().crossVectors(tan,x).normalize();x.crossVectors(y,tan);
  }
  const b=a+(o.roll||0)+t*(o.twist||0), cs=cos(b),sn=sin(b), w=wave(t,a,phase);
  let profile=1+(o.ripple??.025)*w, lum=1+.1*w;
  if(o.muscle){
   const strand=cos(5*a+phase+t*2.7+.3*sin(7*t)), band=cos(3*a-t*1.35+sin(t*3));
   profile+=.025*strand+.032*band-.015*pow(.5-.5*strand,4);
   lum*=.73+.26*pow(max(0,sin(t*PI)),.5)+.08*strand+.06*band+.08*sn;
  }
  if(o.flute){
   const ridge=pow(.5+.5*cos(o.flute*a+sin(4*t)),.61);
   const bark=sin(93*t+1.2*cos(a*3+phase))*.5+sin(42*t-a)*.5;
   profile+=.07*ridge+.017*bark;lum*=.58+.52*ridge+.14*bark;
  }
  if(o.shape)profile*=o.shape(t,a);
  if(o.tint)lum*=o.tint(t,a);
  if(o.fade)lum*=o.fade;
  const p=c.clone().addScaledVector(x,cs*(rx*profile+h)).addScaledVector(y,sn*(ry*profile+h));
  return o.paint?o.paint(p,t,a,lum):color(p,lum);
 }
 if(o.muscle&&(m===skin||m===deep)){flesh(pts,f,m,(points.length-1)*2);return f;}
 patch(m,steps,K,(t,u)=>f(t,u*TAU),{loop:true,su:max(.15,length),sv:max(.14,TAU*rad)});
 return f;
}
const muscle=(a,opt={},N=6,K=24)=>tube(a,opt.m||skin,N,K,{muscle:true,ripple:.044,...opt});
function wire(a,m,r,N=3,K=7,o={}){
 const path=a.map((p,i)=>coord(vec(p),typeof r==='function'?r(i/(a.length-1)):r));
 return tube(path,m,N,K,{ripple:.01,...o});
}
function detail(f,start,end,angle,r=.012,m=light,amp=.11,h=0,n=13){
 const pts=[], phase=random()*TAU;
 for(let i=0;i<=n;i++){
  const t=i/n, a=typeof angle==='function'?angle(t):angle;
  const p=f(lerp(start,end,t),a+amp*(sin(t*7+phase)+.35*sin(t*16+phase)+.22*sin(32*t+phase)),h-r*.57);
  pts.push(coord(p,r*(.04+pow(sin(t*PI),.64))*(1+.11*sin(t*10+phase))));
 }
 if(f.flesh){imprint(f,pts,r,m);return;}
 tube(pts,m,2,r>.014?9:6,{ripple:.03,tint:t=>.62+.32*sin(t*PI)});
}
function lineband(f,t,m,r,ext=0,count=20){
 const a=[];for(let i=0;i<=count;i++)a.push(f(t,i*TAU/count,ext));
 wire(a,m,r,1,7);
}
function hoop(C,A,B,X,Y,R,m,n=24,k=7){
 const c=vec(C),a=vec(A).clone().normalize(),b=vec(B).clone().normalize(), normal=v().crossVectors(a,b).normalize();
 patch(m,n,k,(u,w)=>{
  const co=cos(u*TAU),si=sin(u*TAU),cs=cos(w*TAU),sn=sin(w*TAU);
  return color(c.clone().addScaledVector(a,co*(X+cs*R)).addScaledVector(b,si*(Y+cs*R)).addScaledVector(normal,sn*R),.9+.08*cs);
 },{loop:true,closed:true,flip:true,su:X*TAU,sv:R*TAU});
}
function chain(a,step=.063,r=.008,m=gold,axis=[0,0,1],offset=0){
 const pts=a.map(p=>vec(p)), path=new T.CatmullRomCurve3(pts), count=max(1,Math.round(path.getLength()/step));
 for(let i=0;i<=count;i++){
   const t=i/count, p=path.getPointAt(t), dir=path.getTangentAt(t);
   const norm=v().crossVectors(dir,vec(axis)).normalize().applyAxisAngle(dir,i%2?1.12+offset:-.34+offset);
   hoop(p,dir,norm,step*.63,step*.31,r,i%6===1?edge:m,14,6);
 }
}
function ivory(pts,m=horn,o={}){
 return tube(pts,m,o.N||6,o.K||22,{flute:o.flute||8,ripple:.045,tint:(t,a)=>.23+.82*smooth(t*1.72)+.12*sin(16*t+cos(a*3)),...o});
}
function thorn(p,d,r,m=scute,opts={}){
 const b=vec(p),u=vec(d),q=b.clone().add(u);
 return ivory([coord(b.clone().addScaledVector(u,-.19),r*.35),coord(b,r,r*.75),
  coord(L(b,q,.47).add(v(0,-r*.32,r*.19)),r*.53,r*.45),coord(q,.0004)],m,{K:12,N:4,flute:5,...opts});
}
function scar(f,A,B,a,b,w=.009){
 const fn=t=>lerp(a,b,t)+.04*sin(20*t)+.014*sin(t*44);
 detail(f,A,B,fn,w,blood,0,0,16);
 for(const side of [-1,1])detail(f,A+.01,B-.01,t=>fn(t)+side*.049,w*.49,light,0,.001,14);
}
function claw(a,r=1){
 const f=tube(a,black,7,18,{flute:7,ripple:.02,shape:(t,a)=>1+.04*cos(3*a),
  paint:(p,t,a,l)=>color(p,l*(.52+.78*t),1+1.38*t,1+.48*t,1-.31*t)});
 lineband(f,.21,scute,.009*r,0,18);return f;
}
const arms=[],wrists=[],wings=[],forearms=[],mantles=[];

// Pelvis and powerfully bent digitigrade legs.
const pelvis=muscle([[0,1.42,-.19,.08],[0,1.62,-.17,.38,.31],[0,1.87,-.17,.52,.36],
 [0,2.1,-.15,.48,.32],[0,2.38,-.1,.37,.295],[0,2.5,-.05,.14]],{m:deep});
for(S of [1,-1]){
 const side=S===1?'L':'R';
 // A broader, advanced foot bears the weight on the right. The other heel is raised.
 const near=S<0, dz=near?.2:-.38, dx=near?.11:-.07, dy=near?.05:-.075;
 const H=[.35,1.9,-.17], K=[1.101+dx*.5,1.385+dy,.38+dz], A=[1.51+dx,.51,-.08+dz],
  F=[1.69+dx,.165,.33+dz];
 const hip=muscle([[.06,1.93,-.35,.04],[.29,1.905,-.34,.31,.265],[.485,1.775,-.32,.292,.28],
  [.615,1.61,-.12,.19,.15],[.69,1.56,-.03,.04]],{m:deep});
 const thigh=muscle([[.2,1.97,-.24,.15],[.45,1.84,-.09,.366,.329],[.73,1.645+dy*.39,.105+dz*.46,.325,.31],
  [.968+dx*.38,1.47+dy,.32+dz*.89,.26,.27],[...K,.218,.2],[K[0]+.13,K[1]-.12,K[2]-.08,.106]],{twist:.65,ref:[0,0,1]});
 const quad=muscle([[.285,1.975,.01,.03],[.52,1.94,.127+dz*.14,.16,.135],
  [.75,1.779+dy*.4,.26+dz*.55,.21,.17],[K[0]-.12,K[1]+.155,K[2]+.129,.151,.117],
  [K[0]-.025,K[1]+.025,K[2]+.174,.09,.055],[K[0]+.05,K[1]-.04,K[2]+.14,.005]],{ref:[0,0,1]});
 detail(quad,.086,.92,1.64,.015,light,.12);
 detail(quad,.3,.92,1.97,.008,veins,.22);
 const ham=muscle([[.29,1.88,-.39,.06],[.565,1.72,-.28,.197,.16],[.864,1.5+dy*.5,-.079+dz*.47,.205],
  [K[0]-.017,K[1]+.028,K[2]-.16,.13],[K[0]+.11,K[1]-.059,K[2]-.142,.027]],{ref:[0,0,-1]});
 const ext=muscle([[.37,2.02,-.26,.06],[.662,1.88+dy*.3,-.08+dz*.35,.217,.15],
  [K[0]-.165,K[1]+.28,K[2]-.144,.217,.156],[K[0]+.05,K[1]+.126,K[2]-.032,.162,.148],
  [K[0]+.144,K[1]-.076,K[2]-.012,.011]],{ref:[0,0,1]});
 detail(ext,.08,.96,.89,.013,light);
 const vastus=muscle([[.43,1.65,.083,.05],[.656,1.525+dy*.7,.209+dz*.69,.144,.146],
  [K[0]-.218,K[1]+.016,K[2]+.079,.163,.134],[K[0]-.087,K[1]-.063,K[2]+.083,.062],
  [K[0]+.015,K[1]-.093,K[2]+.08,.011]]);
 detail(vastus,.23,.78,1.94,.009,veins,.09);
 const calf=muscle([[K[0]-.102,K[1]+.098,K[2]-.05,.057],[...K,.218,.205],
  [K[0]+.143,K[1]-.217,K[2]-.105,.217,.22],[lerp(K[0],A[0],.57),.884,.056+dz,.178,.174],
  [A[0]-.076,.654,A[2]+.023,.117,.127],[...A,.124,.119],
  [A[0]+.061,.406,A[2]+.091,.092],[A[0]+.11,.358,A[2]+.179,.035]],{twist:-.22,ref:[0,0,1]});
 const tibia=muscle([[K[0]-.113,K[1]+.125,K[2]+.105,.027],[K[0]-.025,K[1]+.025,K[2]+.146,.163,.124],
  [K[0]+.114,K[1]-.156,K[2]+.061,.13,.119],[A[0]-.201,.908,.219+dz,.131,.101],
  [A[0]-.069,.625,A[2]+.137,.073,.054],[A[0]+.008,.5,A[2]+.074,.022]],{ref:[0,0,1]});
 detail(tibia,.18,.99,1.45,.017,light,.053);detail(tibia,.23,.9,1.79,.011,veins,.15);
 detail(tibia,.32,.78,a=>1.92+a*.52,.008,deep,.16);
 const backCalf=muscle([[K[0]-.004,K[1]-.061,K[2]-.146,.044],[K[0]+.129,K[1]-.214,K[2]-.264,.11,.142],
  [A[0]-.194,.927,-.097+dz,.168,.135],[A[0]-.079,.65,A[2]-.107,.051,.041],[A[0]+.015,.509,A[2]-.092,.025]],{ref:[0,0,-1]});
 const outside=muscle([[K[0]+.056,K[1]+.017,K[2]+.064,.022],[K[0]+.214,K[1]-.179,K[2]-.054,.123,.154],
  [A[0]-.072,.969,.094+dz,.11,.148],[A[0]+.008,.686,A[2]+.047,.062,.059],
  [A[0]+.087,.499,A[2]+.014,.016]],{ref:[0,0,1]});
 detail(outside,.14,.95,.94,.014,light,.07);
 detail(outside,.33,.79,.43,.009,deep,.16);
 if(near)scar(outside,.27,.54,.08,1.62);
 for(let j=0;j<3;j++){
  const p=outside(.26+j*.088,-.1);
  thorn(p,[.195-j*.023,.074-j*.024,-.168],.066-.009*j);
 }
 // Hooked dewclaw at the hock, elongated metatarsus and tendons.
 const instep=muscle([[A[0]-.076,.614,A[2]-.035,.039],[...A,.133,.125],
  [A[0]+.064,.397,A[2]+.081,.131,.124],[F[0]-.03,.232,F[2]-.098,.172,.158],
  [...F,.231,.156],[F[0]+.038,.141,F[2]+.131,.176,.107],[F[0]+.068,.122,F[2]+.183,.035]],{ref:[0,1,0]});
 ivory([[A[0]+.015,.539,A[2]-.04,.08],[A[0]+.039,.504,A[2]-.138,.072],
  [A[0]+.071,.462,A[2]-.25,.038],[A[0]+.084,.385,A[2]-.335,.00045]],black,{N:4,K:13});
 for(let j=-1;j<=1;j++){
  const s=j*.286, x=F[0]+s, z=F[2]+.29-.058*abs(j);
  const toe=muscle([[F[0]-.045,.24,F[2]-.143,.051],[F[0]+j*.11,.166,F[2]-.021,.118,.123],
   [F[0]+j*.19,.137,F[2]+.127,.106,.114],[x-j*.048,.105,z-.061,.084,.093],
   [x,.119,z,.085,.092],[x+j*.041,.128,z+.059,.063,.071],[x+j*.057,.113,z+.084,.012]],{ref:[0,1,0]},4,16);
  detail(toe,.08,.82,1.5,.014,light,.05);detail(toe,.16,.66,1.08,.008,deep,.07);
  lineband(toe,.763,deep,.009,.001,14);
  const d=.233-.04*abs(j);
  claw([[x,.133,z+.004,.043,.045],[x+j*.042,.151,z+.062,.074,.076],[x+j*.083,.138,z+.124,.056,.055],
   [x+j*.15,.094,z+d*.85,.033,.039],[x+j*.201,.004,z+d+.048,.0006]],.69);
  const tendon=muscle([[A[0]-.012+j*.036,.561,A[2]+.128,.01],[A[0]+.045+j*.072,.405,A[2]+.207,.034,.028],
   [F[0]-.028+j*.11,.301,F[2]-.052,.044,.036],[F[0]+j*.166,.229,F[2]+.1,.025,.02],[F[0]+j*.218,.189,z-.023,.004]],{ref:[0,1,0]},4,11);
 }
 const heel=muscle([[F[0]-.08,.262,F[2]-.068,.06],[F[0]-.159,.154,F[2]-.083,.098,.092],
  [F[0]-.236,.107,F[2]-.155,.067,.079],[F[0]-.28,.095,F[2]-.211,.037]],{},4,13);
 claw([[F[0]-.209,.116,F[2]-.155,.02],[F[0]-.269,.124,F[2]-.217,.059],
  [F[0]-.312,.087,F[2]-.285,.037],[F[0]-.337,.014,F[2]-.335,.0005]],.57);
}
S=1;
// Thorax, slanted rib cage and abdominal wall.
const trunk=joint(root,'Breathing • thorax',[0,2.065,-.14]); P=trunk;
const torso=muscle([[0,1.77,-.19,.25,.188],[0,2.022,-.157,.454,.318],[0,2.27,-.133,.409,.297],
 [0,2.453,-.086,.468,.321],[0,2.682,-.051,.586,.369],[0,2.927,-.008,.739,.425],
 [0,3.184,.054,.865,.499],[0,3.441,.062,.916,.506],[0,3.651,.055,.683,.46],
 [0,3.86,.079,.428,.369],[0,3.995,.081,.157,.21],[0,4,.07,.009,.021]],{m:deep,ripple:.021},7,44);
const sternum=muscle([[0,2.28,.19,.01],[0,2.53,.266,.042,.032],[0,2.8,.363,.067,.048],[0,3.11,.55,.069,.059],
 [0,3.41,.627,.076,.077],[0,3.589,.633,.032,.017]],{m:deep});
const neck=muscle([[0,3.28,-.189,.23,.14],[0,3.554,.045,.528,.423],[0,3.739,.393,.478,.389],
 [0,3.65,.73,.407,.323],[0,3.521,.951,.326,.304],[0,3.511,1.08,.189,.189]],{ref:[0,1,0],twist:.18},7,34);
for(S of [1,-1]){
 // Oblique, three serratus slips, rib shadows and segmented abdominals.
 const oblique=muscle([[.263,1.975,.057,.058],[.335,2.196,.06,.122,.103],[.401,2.434,.063,.129,.125],
  [.511,2.65,.035,.149,.153],[.68,2.899,-.01,.176,.2],[.772,3.127,-.016,.138],[.725,3.322,.039,.037]],{});
 detail(oblique,.05,.79,2.13,.013,light,.08);
 for(let j=0;j<4;j++){
  const y=2.273+.206*j,z=.159+.063*j+(j>1?.023:0),x=.133+.011*j;
  const ab=muscle([[.024,y-.115,z-.019,.015],[x*.63,y-.038,z+.017,.111,.094],
   [x,y+.022,z+.023,.138,.119],[x+.109,y+.106,z-.023,.116,.106],
   [x+.177,y+.148,z-.112,.015]],{ref:[0,0,1],twist:-.33},4,16);
  detail(ab,.08,.93,1.31,.008,light,.06);
  const p=[.163+j*.018,y-.117,z-.043];
  const seg=muscle([[...p,.009],[.289+j*.026,y-.023,z-.022,.106,.106],
   [.396+j*.054,y+.074,z-.074,.128,.145],[.442+j*.084,y+.178,z-.171,.116,.121],
   [.482+j*.099,y+.265,z-.238,.014]],{ref:[0,0,1]},5,17);
  detail(seg,.05,.95,1.79,.011,light,.065);
  detail(seg,.33,.87,2.22,.007,veins,.09);
 }
 const pec=muscle([[.022,3.044,.518,.026,.057],[.121,3.16,.543,.209,.16],
  [.338,3.276,.504,.278,.211],[.575,3.391,.422,.242,.199],[.79,3.484,.329,.15,.142],
  [1.035,3.441,.24,.065,.044]],{twist:.24,ref:[0,0,1]},7,32);
 for(let i=0;i<5;i++)detail(pec,.064+i*.028,.853+random()*.1,t=>.84+i*.29+.23*t,.008+random()*.005,i%2?skin:light,.06);
 detail(pec,.13,.935,t=>2.03-.52*t+.16*sin(4*t),.013,veins,.13);
 if(S===-1)scar(pec,.38,.638,2.88,.84,.013);
 const collar=muscle([[.048,3.4,.616,.026],[.231,3.515,.541,.103,.119],[.471,3.588,.422,.118,.117],
  [.739,3.651,.303,.102,.136],[1.04,3.583,.178,.021]]);
 detail(collar,.09,.89,1.38,.018,light,.08);
 const trap=muscle([[.037,3.94,.051,.051],[.224,3.8,.13,.232,.321],[.421,3.699,.046,.262,.315],
  [.68,3.597,-.036,.223,.275],[.962,3.493,.03,.095,.133]],{ref:[0,0,1],twist:-.3});
 detail(trap,.13,.91,.32,.023,light);detail(trap,.08,.88,.77,.017,skin);
 const scm=muscle([[.689,3.634,.157,.025],[.552,3.743,.311,.117,.14],[.421,3.765,.56,.15,.144],
  [.332,3.64,.793,.125,.146],[.229,3.5,.974,.039,.087]],{ref:[0,1,0]});
 detail(scm,.12,.87,.61,.019,light,.19);
 const under=muscle([[.087,3.266,.573,.04],[.191,3.369,.624,.086,.079],[.243,3.461,.787,.124,.102],
  [.265,3.515,.97,.071]],{ref:[0,1,0]});
 detail(under,.1,.76,4.12,.013,veins);
 const back=muscle([[.108,2.146,-.346,.034],[.295,2.477,-.293,.145,.143],[.471,2.774,-.241,.203,.203],
  [.591,3.024,-.214,.247,.26],[.678,3.319,-.241,.257,.197],[.757,3.541,-.171,.177,.157],
  [.829,3.667,-.09,.04]],{ref:[0,0,-1]});
 detail(back,.13,.92,1.31,.017,light); detail(back,.24,.83,1.85,.013,veins);
 const rhomboid=muscle([[.045,2.955,-.358,.048],[.213,3.128,-.382,.171,.124],
  [.414,3.357,-.37,.235,.169],[.605,3.484,-.298,.162,.171],[.805,3.473,-.193,.028]],{ref:[0,0,-1]});
 detail(rhomboid,.11,.89,1.48,.016,light);
 const spine=muscle([[.046,2.065,-.399,.025],[.097,2.338,-.416,.09,.057],[.153,2.69,-.411,.143,.105],
  [.121,3.106,-.414,.132,.107],[.158,3.529,-.409,.141,.129],[.255,3.785,-.329,.144,.119],
  [.267,3.905,-.053,.052]],{ref:[0,0,-1]});
 detail(spine,.05,.89,1.65,.016,light); detail(spine,.23,.91,1.17,.013,skin);
 for(let i=0;i<5;i++){
  const p=trap(.17+i*.139,-.04-.134*i);
  thorn(p,[.09+.015*i,.123-.016*i,-.153],.078-i*.005,scute);
 }
}
S=1;
for(let j=0;j<=11;j++){
 let t=j/11,p=torso(.396+.549*t,Math.PI*1.5);
 thorn(p,[0,.062+.145*t,-.105-.11*t],.073+.024*t,scute,{N:4,K:15});
}
for(let j=0;j<5;j++){
 const p=neck(.295+.109*j,Math.PI*.5);
 thorn(p,[0,.196-.014*j,-.209+.018*j],.094-.004*j,scute);
}
// Layered scales. The central keel is higher than the thin, chipped perimeter.
function scale(p,d,n,r,m=scute){
 const a=vec(p),dir=vec(d),up=vec(n).clone().normalize();
 const fn=tube([coord(shift(a,-.045*dir.x,-.045*dir.y,-.045*dir.z),r*.17,r*.11),
  coord(a.clone().addScaledVector(dir,.23).addScaledVector(up,r*.084),r*.84,r*.37),
  coord(a.clone().addScaledVector(dir,.55).addScaledVector(up,r*.17),r,r*.33),
  coord(a.clone().addScaledVector(dir,.82).addScaledVector(up,r*.27),r*.54,r*.19),
  coord(a.clone().addScaledVector(dir,1).addScaledVector(up,r*.42),.0004,.0005)],m,3,13,
 {ref:n,ripple:.073,shape:(t,a)=>1+.44*pow(max(0,sin(a)),18),
  tint:(t,a)=>.53+.47*t+.32*pow(max(0,sin(a)),14)});
 return fn;
}
for(S of [1,-1]){
 const name=S>0?'L':'R', dx=S>0?-.044:.053, db=S>0?-.114:.101,dy=S>0?.019:-.047;
 const E=[1.747+dx,2.904+dy,.187+db], W=[2.033+dx,2.281+dy,.962+db];
 P=joint(trunk,'Shoulder '+name,[.863,3.464,.122]);arms.push([P,S]);
 const arm=muscle([[.65,3.431,.135,.119],[.955,3.404,.141,.327,.313],[1.158,3.308,.155,.266,.253],
  [1.357,3.158,.183,.243,.23],[1.568,3.029,.184+db*.53,.22,.186],[...E,.163,.161],[E[0]+.051,E[1]-.14,E[2]+.051,.077]],{ref:[0,0,1]});
 const delt=muscle([[.584,3.604,.099,.063,.098],[.798,3.552,.16,.245,.254],[.992,3.498,.159,.323,.34],
  [1.158,3.393,.156,.286,.274],[1.331,3.28,.151,.126,.118],[1.397,3.192,.134,.015]],{twist:.31,ref:[0,0,1]},7,32);
 const front=muscle([[.592,3.512,.343,.066],[.76,3.48,.384,.167,.158],[.959,3.403,.352,.211,.174],
   [1.153,3.307,.275,.14,.132],[1.301,3.202,.22,.025]],{ref:[0,0,1]});
 for(let i=0;i<4;i++)detail(front,.11,.941,.95+i*.31,.009,i%2?skin:light,.083);
 detail(front,.132,.87,t=>1.9-.83*t,.015,veins,.18);
 detail(delt,.102,.893,t=>1.12-.63*t,.016,light,.12);
 if(S===-1)scar(delt,.238,.816,1.34,.19,.014);
 const rear=muscle([[.589,3.521,-.075,.089],[.829,3.507,-.108,.177,.153],
  [1.038,3.385,-.107,.203,.157],[1.301,3.26,-.063,.149,.124],
  [1.411,3.15,-.056,.032]],{ref:[0,0,-1]});
 detail(rear,.07,.87,1.4,.015,light);
 const bicep=muscle([[.871,3.316,.28,.044],[1.088,3.224,.29,.145,.143],
  [1.277,3.123,.281,.181,.159],[1.442,3.058,.282+db*.3,.16,.157],
  [1.604,2.994,.288+db*.71,.091,.083],[E[0]-.028,E[1]-.008,E[2]+.092,.036]],{ref:[0,0,1],twist:.36});
 detail(bicep,.07,.93,1.244,.016,light,.12);
 detail(bicep,.179,.86,t=>2.37-t*.88,.013,veins,.23);
 detail(bicep,.481,.8,t=>1.836+.47*t,.008,veins,.11);
 if(S===1)scar(bicep,.285,.667,2.73,.456,.013);
 const brach=muscle([[1.011,3.179,.122,.025],[1.225,3.032,.137,.103,.119],
  [1.448,2.936,.165+db*.5,.124,.134],[E[0]-.078,E[1]-.082,E[2]+.029,.07,.082],
  [E[0]+.004,E[1]-.07,E[2]-.03,.021]],{ref:[0,0,1]});
 detail(brach,.133,.924,1.387,.011,light,.08);
 const tricep=muscle([[.887,3.44,-.066,.054],[1.202,3.244,-.022,.19,.158],
  [1.382,3.155,-.028,.208,.175],[1.522,3.108,.003+db*.43,.161,.163],[E[0]-.013,E[1]+.027,E[2]-.095,.103,.11],
  [E[0]+.039,E[1]-.064,E[2]-.051,.027]],{ref:[0,0,-1]});
 detail(tricep,.14,.89,1.324,.018,light);
 const outer=muscle([[1.065,3.497,.104,.051],[1.299,3.336,.125,.112,.129],
  [1.522,3.145,.128+db*.54,.117,.127],[E[0]-.073,E[1]+.091,E[2]+.017,.082,.071],[E[0]+.036,E[1]+.044,E[2]+.027,.023]]);
 detail(outer,.098,.934,1.052,.012,light,.13);
 // Deltoid plates follow the outside of the muscle.
 for(let i=0;i<5;i++){
  for(let j=0;j<5-i*.43;j++){
   const t=.168+i*.082+random()*.03,angle=-.7+j*.248+i*.028+random()*.108;
   const src=delt(t,angle,.004),toward=delt(t+.158,angle+.048), up=delt(t,angle,.1).sub(src).normalize();
   scale(src,toward.sub(src),up,.051+random()*.019-i*.003);
  }
 }
 for(let j=0;j<4;j++)thorn(delt(.18+j*.12,-.57),[.087+j*.03,.163-j*.017,-.142],.072-j*.006);
 // The long pronated forearm swings about the elbow.
 P=joint(P,'Forearm '+name,E);forearms.push([P,S]);
 const fore=muscle([[E[0]-.074,E[1]+.068,E[2]-.099,.067],[...E,.211,.214],
  [E[0]+.119,E[1]-.111,E[2]+.178,.269,.229],[E[0]+.217,E[1]-.32,E[2]+.374,.225,.202],
  [W[0]-.024,W[1]+.131,W[2]-.172,.141,.149],[...W,.151,.143],[W[0]+.043,W[1]-.113,W[2]+.109,.066]],{ref:[0,0,1],twist:.4},6,28);
 const flexor=muscle([[E[0]-.218,E[1]+.057,E[2]+.003,.022],[E[0]-.079,E[1]-.094,E[2]+.145,.147,.122],
  [E[0]+.014,E[1]-.26,E[2]+.303,.165,.135],[W[0]-.145,W[1]+.181,W[2]-.236,.097,.097],
  [W[0]-.097,W[1]-.022,W[2]+.021,.052],[W[0]-.057,W[1]-.109,W[2]+.093,.012]],{ref:[0,0,1]});
 detail(flexor,.154,.889,1.83,.012,light,.087);
 const extensor=muscle([[E[0]-.113,E[1]+.11,E[2]+.037,.028],[E[0]+.019,E[1]+.036,E[2]+.172,.159,.137],
  [E[0]+.144,E[1]-.057,E[2]+.347,.191,.157],[W[0]-.051,W[1]+.326,W[2]-.222,.124,.119],
  [W[0]-.046,W[1]+.114,W[2]-.013,.084,.093],[W[0]-.036,W[1]-.076,W[2]+.146,.035,.038]],{ref:[0,0,1],twist:-.28});
 for(let i=0;i<4;i++)detail(extensor,.17,.89+i*.018,1.12+i*.284,.007+i*.002, i===1?veins:light,.076);
 detail(extensor,.142,.801,t=>1.65+.54*t,.012,veins,.2);
 if(S===-1){scar(extensor,.246,.519,2.67,.43,.015);scar(extensor,.385,.593,2.5,.62,.011);}
 const ulna=muscle([[E[0]-.026,E[1]+.111,E[2]-.122,.052],[E[0]+.135,E[1]+.052,E[2]-.023,.155,.126],
  [E[0]+.241,E[1]-.107,E[2]+.212,.177,.176],[W[0]+.111,W[1]+.32,W[2]-.368,.128,.133],
  [W[0]+.11,W[1]+.06,W[2]-.091,.073,.065],[W[0]+.133,W[1]-.114,W[2]+.05,.021]],{ref:[0,0,1]});
 detail(ulna,.088,.897,.945,.014,light,.095);
 detail(ulna,.282,.916,.458,.011,veins,.177);
 const flexor2=muscle([[E[0]-.026,E[1]-.011,E[2]-.134,.046],[E[0]+.103,E[1]-.207,E[2]-.029,.135,.131],
  [E[0]+.187,E[1]-.386,E[2]+.193,.148,.156],[W[0]+.032,W[1]+.061,W[2]-.27,.081,.099],
  [W[0]+.021,W[1]-.131,W[2]+.044,.022]],{ref:[0,0,-1]});
 detail(flexor2,.203,.845,1.44,.013,light);
 for(let i=0;i<5;i++)for(let j=0;j<3;j++){
  const t=.237+.073*i+j*.008,a=-.334+j*.37+random()*.17,p=ulna(t,a,.009),
   up=ulna(t,a,.1).sub(p).normalize(),end=ulna(t-.173,a-.079).addScaledVector(up,.025);
  scale(p,end.sub(p),up,.067-i*.003,scute);
 }
 thorn([E[0]+.079,E[1]+.066,E[2]-.081],[.177,.208,-.259],.128,scute,{N:6,K:18});
 thorn([E[0]+.213,E[1]+.019,E[2]+.021],[.205,.141,-.219],.102,scute);
 // Separate palm, long knotted digits, hooked opposable thumb and crescent talons.
 P=joint(P,'Clutch '+name,W);wrists.push([P,S]);
 const B=(x,y,z,rx,ry)=>[W[0]+x,W[1]+y,W[2]+z,rx,ry??rx];
 const palm=muscle([B(-.014,.099,-.125,.111,.091),B(0,.01,0,.151,.145),
  B(.043,-.119,.126,.202,.151),B(.102,-.207,.221,.275,.121),B(.125,-.271,.257,.257,.107),
  B(.137,-.325,.281,.106,.039)],{ref:[0,1,1],twist:-.22},6,28);
 const thumb=muscle([B(0,.008,.021,.047),B(-.102,-.112,.161,.131,.121),B(-.178,-.18,.272,.098,.103),
  B(-.264,-.161,.337,.078,.073),B(-.337,-.169,.405,.091,.089),B(-.392,-.222,.457,.069,.077),
  B(-.416,-.279,.483,.077,.081),B(-.411,-.311,.502,.041)],{ref:[0,1,0]},5,18);
 detail(thumb,.087,.861,1.76,.013,light,.061);detail(thumb,.191,.814,.976,.009,veins,.08);
 lineband(thumb,.779,deep,.008);lineband(thumb,.867,scute,.011);
 claw([B(-.39,-.248,.464,.033),B(-.425,-.297,.505,.081,.071),
  B(-.454,-.367,.548,.067,.056),B(-.461,-.48,.585,.031,.026),B(-.42,-.646,.618,.00023)]);
 for(let j=0;j<4;j++){
  const x=(j-1.5)*.136, f=j-1.5, len=[.425,.521,.481,.387][j],spread=[-.113,-.028,.065,.123][j];
  const Z=.274-f*.043, Y=-.267-.004*j+.012*abs(f), X=.132+x;
  const F=(t,s,z,r=1,h=1)=>B(X+s*.086+spread*t,Y-t*len,Z+z,.071*r,.072*h);
  const finger=muscle([B(.114+x*.46,-.166,.177,.051,.041),F(-.036,-.02,.014,1.17,1.21),
   F(.094,.118,.053,1.2,1.22),F(.268,.349,.115,.84,.88),F(.434,.503,.171,.98,1.01),
   F(.569,.521,.174,.854,.887),F(.745,.416,.181,.696,.69),F(.875,.122,.21,.949,.951),
   F(1,-.101,.258,.841,.853),F(1.081,-.228,.302,.35,.34)],{ref:[0,0,1],twist:.18},4,16);
  detail(finger,.078,.861,1.33,.012,light,.055);
  detail(finger,.134,.847,.881,.008,veins,.096);
  for(const t of [.404,.488,.797,.869])lineband(finger,t,t===.869?scute:deep,t===.869?.01:.006,.001,14);
  const nail=claw([F(.884,.091,.228,.521,.591),F(1,-.1,.288,.93,.95),F(1.129,-.581,.366,.788,.739),
   F(1.344,-1.421,.452,.373,.338),F(1.527,-2.761,.556,.003,.003)],.9);
  // Long extensor cords run across the back of the hand to each first joint.
  const path=muscle([B(-.049+x*.57,.182,-.104,.011,.014),B(x*.533,.059,.049,.026,.027),
   B(.036+x*.68,-.042,.206-f*.03,.042,.043),B(.075+x*.845,-.123,.29-f*.036,.039,.037),
   B(X-.021,-.207,Z+.106,.036,.034),B(X+.02,-.312,Z+.092,.013,.018)],{ref:[0,0,1]},4,11);
  detail(path,.112,.954,1.26,.008,light,.087);
 }
}
S=1;P=trunk;

// Predator head. The upper and lower arcades share a hinge at each cheek.
// Every canine and incisor has a root under the gum line and an in-curving tip.
const head=joint(trunk,'The unmasked cantor',[0,3.664,.838]);
const mandible=joint(head,'Jaw • hinge',[0,3.302,1.128]);
const softPalate=joint(head,'Tongue chamber',[0,3.302,1.128]);P=head;
const skull=muscle([[0,3.775,.607,.186,.205],[0,3.71,.872,.406,.399],[0,3.668,1.103,.435,.387],
 [0,3.689,1.271,.381,.334],[0,3.683,1.39,.317,.257],[0,3.642,1.503,.219,.138],
 [0,3.61,1.586,.13,.088],[0,3.613,1.633,.019,.016]],{ref:[0,1,0],ripple:.029},7,38);
const amberEye=mat('Morok • Amber iris',0xff8a0d,.26,.13,'skip',0xff4904,1.017,true),
 eyeSpark=mat('Morok • Molten pupil',0xffbf22,.273,.13,'skip',0xff8104,2.04,true),
 ash=mat('Morok • Horn patina',0x59402c,.452,.22,'bone'),
 enamel=mat('Morok • Worn bone',0xb7a58f,.39,.106,'bone');
const topArch=[[0,3.499,1.623],[.084,3.516,1.611],[.154,3.535,1.562],[.222,3.512,1.475],
 [.266,3.455,1.365],[.306,3.401,1.248],[.313,3.331,1.134]];
const botArch=[[0,3.026,1.535],[.083,3.036,1.51],[.151,3.074,1.463],[.21,3.135,1.379],
 [.26,3.209,1.294],[.296,3.282,1.182],[.313,3.331,1.134]];
function fang(A,t,len,r,low,behind=0){
 const a=curve(A,t),q=(low?1:-1),f=1-2*t;
 const inward=v(-sin(t*1.704),0,-cos(t*1.552)).normalize(),
  side=curve(A,t+.01).sub(curve(A,t-.01)).normalize();
 a.addScaledVector(inward,behind-.003);
 const mk=(i,h,b,d)=>coord(a.clone().addScaledVector(inward,h*r).addScaledVector(side,b*r).add(v(0,i*len*q,0)),r*d,r*d*.78);
 const toothpath=[mk(-.231,.04,.021,.63),mk(.035,-.061,0,1),mk(.286,-.26,.084,.886),mk(.667,.002,.237,.484),mk(1,.695+.39*t,.71+.22*f,.007)];
 tube(toothpath,tooth,len>.124?6:3,len>.12?15:10,{ref:[0,0,1],shape:(t,a)=>1+.059*cos(3*a),ripple:.028,
  paint:(p,u,a,k)=>color(p,k*(.118+.919*smooth(u*1.63)+.079*sin(7*a+u)),1,.545+.455*u,.482+.518*u)});
}
for(S of [1,-1]){
 P=head;
 // Deep concave mouth lining behind the rows of teeth.
 P=softPalate;
 function lining(u,w){
  const up=curve(topArch,u),down=curve(botArch,u),a=L(down,up,w);
  const moist=pow(.5+.5*cos(w*TAU*5+u*5+.42*sin(w*17)),.72);
  const press=.056+.277*sin(w*PI)-.015*moist;
  a.z-=press*pow(1-u*.812,1.74);a.x*=.986-.164*sin(w*PI);
  const rim=pow(abs(w-.5)*2,2);
  return color(a,.59+.324*moist+.27*sin(23*u+3*w)*sin(13*w),2.9+3.33*rim,.47+rim,.58+rim);
 }
 patch(throat,48,34,(u,w)=>lining(u,w));
 P=head;
 for(const low of [false,true]){
  const arch=low?botArch:topArch;
  P=low?mandible:head;
  const gumline=[],lip=[];
  for(let n=0;n<=16;n++){
   const t=n/16,r=.032+.008*sin(PI*t),a=curve(arch,t);if(n===0)a.x-=.004;
   gumline.push(coord(shift(a,-.009*t,low?-.012:.012,-.007),r,r*.76));
   lip.push(coord(shift(a,.027*sin(t*PI*.9),low?-.037:.046,.011-.029*t),.035+.013*sin(PI*t),.032+.01*sin(PI*t)));
  }
  const folded=[];
  for(let n=0;n<=36;n++){
    const t=n/36,a=curve(arch,t);if(n===0)a.x-=.004;
    const r=.016+.002*sin(62*t)+.006*t,k=sin(t*1.87),f=cos(t*1.69);
    const p=shift(a,.012*k,low?-.007:.011,.016*f);
    folded.push(coord(p,r*.91,r));

  }
  tube(folded,gums,2,12,{ref:[0,1,0],ripple:.107});

  const gum=tube(gumline,gums,2,14,{ref:[0,1,0],ripple:.12,shape:(t,a)=>1+.093*sin(88*t)});
  const muzzle=tube(lip,deep,3,18,{ref:[0,1,0],ripple:.069,muscle:true,shape:(t,a)=>1+.065*sin(58*t)});
  detail(muzzle,.006,.88,low?.74:5.76,.006,light,.12);
  for(const [t,length,r] of (low?[
   [.038,.104,.021],[.115,.083,.018],[.19,.114,.023],[.268,.161,.027],[.354,.094,.02],[.423,.116,.0215],
   [.489,.073,.018],[.55,.088,.022],[.613,.062,.015],[.679,.081,.017],[.734,.057,.015],[.786,.044,.014],[.839,.038,.013]
  ]:[
   [.038,.103,.022],[.113,.13,.021],[.19,.097,.022],[.27,.138,.025],[.369,.221,.038],[.464,.154,.026],
   [.546,.107,.023],[.614,.095,.023],[.679,.101,.017],[.749,.072,.022],[.808,.056,.016],[.865,.043,.013],[.915,.031,.011]
  ]))fang(arch,t,length*(.971+.064*random()),r,low);
  for(let j=0;j<10;j++)fang(arch,.078+.072*j,(.061+.027*random())*(1-j*.041),.013+random()*.0045,low,.039);
 }
 P=mandible;
 // Mandibular ramus, projecting chin and folded submandibular skin.
 const jaw=muscle([[.302,3.429,1.044,.047,.08],[.314,3.296,1.122,.096,.134],
  [.268,3.143,1.253,.097,.097],[.204,3.057,1.358,.082,.114],[.117,2.994,1.469,.079,.081],
  [.008,2.976,1.507,.076,.067],[-.021,2.979,1.485,.031,.029]],{ref:[0,1,0],ripple:.048},6,20);
 detail(jaw,.167,.838,5.51,.013,light,.07);
 const jawEdge=muscle([[.361,3.331,1.099,.02],[.326,3.222,1.183,.066,.059],
  [.275,3.121,1.298,.062,.059],[.173,3.015,1.444,.059,.044],[.054,2.964,1.536,.033,.031],
  [.006,2.939,1.539,.01]],{ref:[0,1,0],m:scute});
 detail(jawEdge,.11,.866,5.461,.009,light,.1);
 for(let i=0;i<4;i++){
  const a=[.266-i*.059,3.126-i*.051,1.245+i*.078];
  thorn(a,[.085-i*.014,-.119-i*.013,-.089+i*.023],.064-.008*i,scute,{N:4,K:13});
 }
 const lipTendon=muscle([[.317,3.322,1.118,.019],[.282,3.235,1.242,.032,.033],
  [.231,3.153,1.359,.029,.037],[.141,3.067,1.452,.022,.026],[.061,3.031,1.509,.01]],{m:gums,ref:[0,1,0]},4,13);
 P=head;
 // Cheekbone, whisker pads and a stretched snarl fold.
 const cheek=muscle([[.124,3.511,1.524,.027],[.222,3.558,1.464,.073,.099],[.294,3.563,1.368,.095,.093],
  [.373,3.594,1.24,.099,.094],[.397,3.68,1.101,.108,.107],[.327,3.808,.921,.066,.069]],{ref:[0,1,0]});
 detail(cheek,.15,.818,1.96,.012,light,.071);
 detail(cheek,.12,.87,2.65,.009,veins,.077);
 const hook=ivory([[.225,3.632,1.473,.008],[.314,3.653,1.397,.031,.023],
  [.407,3.681,1.293,.036,.027],[.489,3.738,1.182,.024,.021],
  [.536,3.802,1.072,.00043]],scute,{ref:[0,1,0],flute:7,N:6,K:14});
 for(let i=0;i<3;i++){
  const a=cheek(.518+i*.088,2.01,-.013);
  thorn(a,[.132,.058+i*.007,-.103],.038,scute);
 }
 const jowl=muscle([[.212,3.536,1.463,.027],[.302,3.473,1.353,.059,.051],[.337,3.418,1.253,.067,.077],
  [.366,3.399,1.122,.085,.112],[.359,3.496,1.014,.109,.127],[.312,3.665,.961,.087,.071]],{ref:[0,1,0]});
 detail(jowl,.081,.928,2.443,.011,light,.087);
 for(let j=0;j<3;j++){
  const a=[.266+.047*j,3.432+.022*j,1.342-.08*j];
  ivory([coord(vec(a),.018),[a[0]+.046,a[1]+.049,a[2]-.023,.057,.046],
   [a[0]+.087,a[1]+.067,a[2]-.092,.042,.034],
   [a[0]+.166,a[1]-.047,a[2]-.212,.00045]],scute,{K:12,N:4,flute:5});
 }
 const masseter=muscle([[.278,3.266,1.113,.033],[.37,3.317,1.049,.087,.087],
  [.421,3.47,1.009,.095,.122],[.414,3.64,.946,.119,.16],[.361,3.792,.871,.033]],{ref:[0,0,1]});
 detail(masseter,.085,.824,.712,.012,light,.086);
 detail(masseter,.21,.811,.211,.009,veins,.108);
 // Deep-set swept eyes. The dark orbital rim continues into the folded cheek.
 const orbit=wire([[.056,3.678,1.513],[.111,3.697,1.491],[.194,3.744,1.45],[.287,3.811,1.376],
  [.357,3.867,1.304]],shadow,t=>.014+.061*pow(sin(PI*t),.81),6,19,{ref:[0,1,0]});
 const eye=wire([[.091,3.706,1.525],[.128,3.711,1.524],[.191,3.742,1.501],[.267,3.792,1.433],
  [.337,3.838,1.368 ]],amberEye,t=>.0006+.027*pow(sin(PI*t),.78),6,14,{ref:[0,1,0]});
 const iris=wire([[.125,3.714,1.541],[.168,3.733,1.542],[.199,3.748,1.531],[.244,3.775,1.483],
  [.301,3.816,1.416 ]],eyeSpark,t=>.0002+.014*pow(sin(t*PI),.69),5,12,{ref:[0,1,0]});
 wire([[.19,3.718,1.541],[.195,3.735,1.55],[.198,3.753,1.544],[.199,3.774,1.534]],
  shadow,t=>.00021+.008*sin(t*PI),5,8,{ref:[0,0,1]});
 const lowerLid=muscle([[.083,3.668,1.509,.009],[.136,3.661,1.493,.028,.029],
  [.211,3.679,1.455,.043,.042],[.29,3.723,1.393,.047,.058],[.366,3.818,1.276,.053,.041],
  [.393,3.848,1.144,.012,.018]],{ref:[0,1,0],m:deep});
 detail(lowerLid,.118,.911,1.12,.007,light,.04);
 const ridge=muscle([[.042,3.702,1.523,.026],[.119,3.775,1.492,.077,.081],[.209,3.845,1.431,.107,.095],
  [.329,3.903,1.304,.113,.139],[.393,3.95,1.136,.09,.111],[.414,4.031,.935,.017,.023]],{ref:[0,1,0],m:scute,ripple:.062});
 detail(ridge,.112,.933,2.2,.013,light,.128);
 // Antique ivory crown. Weathered ridges echo the split chancel arch of the bell.
 const crown=ivory([[.078,3.728,1.575,.007,.01],[.153,3.801,1.538,.042,.039],
  [.291,3.888,1.412,.079,.058],[.407,3.947,1.241,.106,.096],[.511,3.992,1.046,.101,.092],
  [.598,4.051,.863,.069,.061],[.65,4.16,.71,.043,.036],[.663,4.279,.631,.00045]],horn,{ref:[0,1,0],K:36,N:9,flute:9,twist:.61,ripple:.097,
   shape:(t,a)=>1+.148*cos(3*a+1.1*t)+.028*sin(58*t+1.4*cos(6*a)),
   tint:(t,a)=>.176+.841*smooth(t*1.93)+.174*sin(38*t+cos(6*a))+.096*cos(137*t+6*a)});
 for(let j=0;j<11;j++){
  const a=.057+TAU*j/11,begin=.129+.128*random(),end=.689+.211*random();
  detail(crown,begin,end,t=>a+.124*sin(4*t),.0041+random()*.002,j%3?ash:enamel,.063,.0016,26);
 }
 for(let j=0;j<7;j++){
  const t=.198+j*.089,ps=[];
  for(let i=0;i<9;i++){
   const a=1.317+i*.172,x=t+.009*sin(i*1.37)+.012*random();
   ps.push(coord(crown(x,a,-.0002),.00031+.0028*sin(PI*i/8)));
  }
  tube(ps,ash,2,5,{ripple:.137});
 }
 for(let j=0;j<3;j++){
  const t=.307+.118*j,p=crown(t,1.37),q=crown(t+.129,1.41,.03);
  ivory([coord(crown(t-.079,1.48,-.027),.028),coord(p,.044,.039),coord(q,.031,.026),
   coord(shift(q,.036,.091,-.084),.0004)],horn,{ref:[0,1,0],K:14,N:4,flute:5});
 }
 const tines=ivory([[.051,3.798,1.53,.022,.018],[.107,3.898,1.466,.06,.062],
  [.172,3.993,1.334,.083,.079],[.209,4.087,1.17,.064,.06],
  [.238,4.199,1.072,.03,.029],[.217,4.284,1.024,.00039]],horn,{ref:[0,1,0],K:18,N:6,flute:7});
 ivory([[.229,3.887,1.345,.019],[.285,3.966,1.238,.057,.05],
  [.339,4.038,1.087,.053,.042],[.401,4.123,.915,.00051]],scute,{ref:[0,1,0],K:14,N:5,flute:6});
 // Bat pinnae with a dark folded bowl, rear spine and a lower lobe.
 const ear=[[.324,3.59,.938,.058,.068],[.449,3.684,.924,.157,.107],[.559,3.765,.801,.126,.081],
  [.686,3.868,.639,.069,.062],[.814,4.001,.478,.0004,.0004]];
 const pinna=tube(ear,deep,6,20,{ref:[0,0,1],shape:(t,a)=>1-.69*pow(max(0,sin(a)),3),ripple:.057,
  tint:(t,a)=>1-.72*pow(max(0,sin(a)),4)});
 for(const a of [.39,2.753])detail(pinna,.05,.937,a,.017,light,.091);
 const lobe=muscle([[.346,3.593,1.041,.039],[.445,3.53,.924,.066,.073],[.522,3.525,.817,.05,.061],
  [.614,3.565,.724,.015]],{ref:[0,1,0],m:scute});
 thorn([.441,3.493,.941],[.213,.009,-.214],.058,scute);
 // Contracted muzzle, raised nasal folds and slit nostrils.
 const snout=muscle([[.028,3.515,1.614,.011],[.099,3.566,1.583,.059,.055],[.161,3.619,1.521,.062,.067],
  [.204,3.621,1.443,.074,.068],[.275,3.594,1.362,.037]],{ref:[0,1,0]});
 detail(snout,.084,.872,1.937,.009,light,.074);
 const noseRim=muscle([[.021,3.569,1.647,.016,.018],[.048,3.602,1.64,.037,.036],
  [.104,3.65,1.593,.041,.045],[.132,3.64,1.564,.031,.036],[.142,3.607,1.556,.009]],{ref:[0,1,0],m:scute},5,14);
 wire([[.033,3.572,1.666],[.056,3.604,1.666],[.094,3.63,1.642],
  [.118,3.633,1.609]],shadow,t=>.001+.015*sin(PI*t),4,11,{ref:[0,0,1]});
 const fold=muscle([[.062,3.625,1.629,.009],[.102,3.664,1.579,.022,.019],
  [.132,3.661,1.543,.026,.031],[.176,3.624,1.514,.011]],{ref:[0,1,0]},4,12);
}
S=1;P=head;
const septum=muscle([[0,3.528,1.606,.013,.024],[0,3.579,1.631,.058,.049],
 [0,3.659,1.59,.082,.067],[0,3.768,1.53,.105,.091],[0,3.889,1.432,.127,.106],
 [0,4.016,1.222,.116,.101],[0,4.076,1.046,.085,.097],[0,4.058,.901,.049,.079],
 [0,4.156,.681,.0005]],{ref:[0,0,1],m:scute,ripple:.084},6,26);
for(const s of [-1,0,1]){
 const arch=[];
 for(let j=0;j<=12;j++){
  const t=j/12,p=septum(.145+.435*t,.5*PI+s*(.378+t*.208),.0047);
  arch.push(coord(p,.00031+(.009-.0013*abs(s))*sin(PI*t)));
 }
 const groove=arch.map((a,i)=>[a[0],a[1]-.005,a[2]-.009,.0003+.0162*sin(i*PI/12)]);
 tube(groove,shadow,2,11,{ripple:.11});tube(arch,fire,2,10,{ripple:.13});
}
P=mandible;
const chin=muscle([[0,3.25,1.071,.211,.072],[0,3.155,1.187,.263,.083],[0,3.049,1.348,.214,.079],
 [0,2.979,1.455,.151,.078],[0,2.936,1.511,.079,.057],[0,2.899,1.527,.018,.019]],{ref:[0,1,0],m:deep});
thorn([0,2.965,1.537],[0,-.116,.061],.065,scute);
const rasp=muscle([[0,3.181,1.162,.094,.061],[0,3.159,1.267,.159,.059],[.016,3.145,1.341,.154,.056],
 [.017,3.105,1.404,.119,.047],[.028,3.103,1.462,.069,.028],[.034,3.121,1.49,.008,.003]],{ref:[0,1,0],m:tongue,
  shape:(t,a)=>1-.16*pow(max(0,sin(a)),33),ripple:.053});
detail(rasp,.093,.891,PI*.5,.006,gums,.021);
for(let s of [-1,1])detail(rasp,.109,.887,PI*.5+s*.212,.006,tongue,.131,-.001);
P=trunk;
// Wings. The six bays span independently curved fingers. Their borders really
// recede and split, leaving open fenestrae edged with parched amber keratin.
const webVein=mat('Morok • Membrane capillaries',0x223775,.43,.12,'leather');
for(S of [-1,1]){
 const rootWing=joint(trunk,'Wing '+(S>0?'L':'R'),[.601,3.511,-.277]);P=rootWing;wings.push([P,S]);
 const wrist=[1.734,5.146,-.598];
 const rays=[
 [wrist,[2.332,5.142,-.638],[3.141,4.984,-.75],[3.97,4.709,-.719],[4.647,4.333,-.5],[5.129,3.872,-.322],[5.414,3.311,-.123]],
 [wrist,[2.402,5.023,-.458],[3.514,4.636,-.5],[4.373,3.954,-.419],[4.984,3.103,-.183],[5.201,2.079,.054],[4.96,1.027,.447]],
 [wrist,[2.273,4.952,-.481],[2.991,4.548,-.53],[3.555,4.064,-.467],[3.92,3.479,-.392],[4.103,2.772,-.234],[4.118,2.016,.005]],
 [wrist,[2.148,4.862,-.582],[2.55,4.521,-.593],[2.937,4.055,-.575],[3.125,3.659,-.512],[3.256,3.165,-.47],[3.327,2.621,-.322]],
 [wrist,[1.963,4.849,-.658],[2.173,4.549,-.799],[2.373,4.225,-.838],[2.514,3.868,-.798],[2.598,3.437,-.701],[2.568,2.919,-.582]],
 [wrist,[1.793,4.824,-.797],[1.84,4.491,-1.052],[1.891,4.205,-1.171],[1.881,3.823,-1.149],[1.77,3.492,-1.018],[1.574,3.078,-.907]],
 [wrist,[1.633,4.842,-.889],[1.436,4.493,-1.088],[1.169,4.236,-1.009],[.899,3.952,-.788],[.644,3.602,-.47],[.446,3.057,-.302]]
 ];
 for(let j=0;j<6;j++){
  const a=rays[j],c=rays[j+1],phase=random()*TAU,second=random()*TAU,full=j<2,
   bow=[.163,.226,.194,.202,.191,.237][j],dent=[.11,.121,.133,.125,.11,.138][j];
  const tears=[];
  for(let n=0;n<(full?5:3);n++){
   const w=.155+n*(full?.166:.32)+random()*.048,u=.695+random()*.234;
   tears.push([u,w,.023+random()*.036,.023+random()*.043,random()*.069-.034]);
  }
  if(j===1||j===3||j===5)tears.push([.574,.472,.083,.061,-.026]);
  const cuts=[];
  for(let n=0;n<6;n++)cuts.push([.076+.164*n+random()*.038,.018+random()*.044,.023+.086*random()]);
  function pinch(u,w){
   let closest=10,point=null;
   for(const t of tears){
    const x=(u-t[0])/t[2],y=(w-t[1]+x*t[4])/t[3],dist=sqrt(x*x+y*y);
    if(dist<closest){closest=dist;point=t;}
   }
   return [closest,point];
  }
  function sail(u,w,h=0){
   const [hole,point]=pinch(u,w);
   if(hole<1.38&&hole>.01){
    const scale=lerp(1,1/(hole+.0001),.68*smooth((1.38-hole)/.53));
    u=lerp(point[0],u,scale);w=lerp(point[1],w,scale);
   }
   const across=pow(max(0,sin(w*PI)),.68);
   let cut=0;
   for(const a of cuts)cut+=a[2]*pow(max(0,1-abs(w-a[0])/a[1]),.6);
   const distress=(.014*sin(w*56+phase)+.008*sin(w*126+phase)+.011*sin(w*33+second)+cut);
   const t=sat(u-pow(u,2.067)*across*(bow+distress));
   const b=curve(a,t),d=curve(c,t),p=L(b,d,w);
   const longitudinal=sin(w*PI*8+phase+t*2+sin(t*3)*.35),fine=sin(w*68+second+t*5+.68*sin(t*4+.3*w)),
     flow=sin(w*119-2*t+sin(t*21+w*4)*.43+phase),tension=sin(w*PI*3.14+sin(t*3+phase)+phase);
   const amount=.45+.46*sin(t*PI);
   const flap=sin(t*4.33+second)*.087;
   p.z+=h+across*t*(flap-.146-dent*amount+.045*tension+.018*longitudinal+.008*fine+.0033*flow);
   p.y+=t*across*(.022*sin(w*15+phase+t*3)+.006*fine+.018*sin(PI*t));
   p.x+=t*across*(.021*sin(w*PI*3+t*4+phase)+.007*longitudinal);
   const weather=max(smooth((u-.868+.052*sin(w*18+phase))/.114),smooth((1.43-hole)/.59)),
    edgeDist=min(w,1-w),shadow=.43+.53*smooth(edgeDist*11),
    lit=shadow*(.49+.43*sin(t*PI)+.121*tension+.127*longitudinal+.102*fine+.074*flow+.052*sin(173*t+13*w)),
    hot=weather*weather*(.42+.32*sin(w*34+phase)+.202*sin(w*119+3*t));
   return color(p,max(.127,lit),1+.47*weather+hot*4.4,1-.34*weather+hot*.61,1-.635*weather);
  }
  const holes=(u,w)=>pinch(u,w)[0]<.863;
  patch(web,full?96:76,full?45:39,(u,w)=>sail(.009+.991*u,w),{hole:(u,w)=>holes(.009+.991*u,w),su:full?4.8:3.1,sv:1.04});
  for(let i=0;i<7;i++){
   const origin=.03+.131*i+.04*random(),amp=(random()-.5)*.216,end=.77+.19*random();
   function tributary(t){
    const w=origin+amp*pow(t,1.4)+.036*sin(5*t+phase+i)+.009*sin(t*24+i)+.003*sin(t*63+i);
    return max(.022,min(.978,w));
   }
   const route=[];
   for(let n=0;n<=22;n++){
    const t=.071+(end-.071)*n/22,w=tributary(t);if(holes(t,w))break;
    route.push(coord(sail(t,w,.001),(.012-i%2*.004)*(1-.89*t)));
   }
   if(route.length>2)tube(route,i%2?webVein:rib,1,6,{ripple:.06,tint:t=>.47+.21*t});
   for(let k=0;k<2;k++){
    const path=[],begin=.248+.175*k+random()*.127,curl=(i%2?.13:-.11)*(.47+random()*.61);
    for(let n=0;n<=8;n++){
     const dt=n/8,t=begin+.214*dt,w=tributary(t)+curl*dt+.011*sin(9*dt);
     if(w<.025||w>.975||holes(t,w))break;
     path.push(coord(sail(t,w,.0001),.0056*(1-.944*dt)));
    }
    if(path.length>1)tube(path,webVein,1,5,{ripple:.07,tint:t=>.46+.47*t});
   }
  }
  // Wisps of connecting tissue left hanging at torn flight edges.
  for(let n=0;n<5;n++){
   const w=.061+n*.202+random()*.083,p=sail(.988,w),d=sail(.839,w).sub(p);
   const q=p.clone().addScaledVector(d,-.143);
   tube([coord(sail(.93,w),.013),coord(p,.011),coord(q,.007),
    coord(shift(q,.022*sin(phase),-.082-.071*random(),.034),.00045)],rib,3,7,{tint:t=>.48+.38*t});
  }
 }
 for(let j=0;j<6;j++){
  const a=rays[j], r=[.114,.105,.093,.083,.075,.069][j], profile=[1.18,.859,.664,.61,.504,.286,.018],
   path=a.map((p,i)=>coord(vec(p),r*profile[i],r*profile[i]*.86));
  const beam=tube(path,rib,9,16,{muscle:true,ripple:.062,ref:[0,0,1],shape:(t,a)=>1+.081*cos(4*a+1.4*t)+.052*sin(37*t+2*a),
    paint:(p,t,a,l)=>color(p,l*(.99+.106*sin(52*t+2*a)),1+.86*t*t,1-.14*t,1-.28*t)});
  for(const angle of [1.061,1.739,3.953,5.294])detail(beam,.056,.93,t=>angle+.193*t,r*.121,angle===1.739?skin:rib,.077,0,26);
  for(const t of [.331,.507,.668]){
   const center=curve(a,t),direction=curve(a,t+.027).sub(curve(a,t-.024)).normalize(),
    across=v(0,0,1).cross(direction).normalize();
   const blade=mul(across,j<2?.13:.079).addScaledVector(direction,.142);
   const b=beam(t,.227,-.015);
   thorn(b,blade,r*(.83-t*.52),scute,{N:4,K:12});
   const knuckle=tube([coord(curve(a,t-.044),r*.42),coord(curve(a,t-.014),r*(1.12-.756*t)),
    coord(curve(a,t+.007),r*(1.224-.906*t)),coord(curve(a,t+.048),r*.31)],scute,3,12,{ripple:.14});
  }
  const point=curve(a,1),dir=point.clone().sub(curve(a,.932)).normalize();
  const tip=ivory([coord(curve(a,.896),r*.171),coord(curve(a,.934),r*.211),coord(point,r*.078),
   coord(point.clone().addScaledVector(dir,.134).add(v(-.067,-.019,.044)),.0003)],black,{flute:6,N:4,K:10});
 }
 const base=tube([[.357,3.291,-.309,.119,.14],[.614,3.583,-.443,.232,.264],
  [.907,3.894,-.726,.194,.199],[1.222,4.101,-.936,.143,.169],
  [1.436,4.313,-1.055,.133,.137],[1.589,4.719,-.88,.107,.116],
  [1.674,4.991,-.687,.091,.11],[...wrist,.081,.099],[1.85,5.13,-.568,.032,.035]],rib,6,24,
  {ref:[0,0,1],ripple:.069,muscle:true});
 for(const angle of [.15,.59,1.05,1.61,2.288,3.31,4.13,4.727,5.106])detail(base,.089,.924,angle,.018,angle<3?skin:rib,.096,0,26);
 for(let i=0;i<4;i++)for(let j=0;j<5;j++){
   const t=.148+.046*i,a=3.33+j*.475+.044*i,p=base(t,a,-.018),
    d=base(t+.161,a+.145).sub(p),up=base(t,a,.072).sub(p).normalize();
   scale(p,d,up,.072-i*.004,scute);
  }
  const brace=tube(rays[6].map((p,i)=>[...p,[.145,.128,.139,.174,.206,.219,.141][i]]),rib,6,22,{ripple:.071,muscle:true,ref:[0,0,1]});
 for(const a of [1.14,1.77,2.415,4.581,5.033])detail(brace,.096,.93,a,.016,skin,.086,0,22);
 for(let i=0;i<7;i++){
  const t=.176+i*.082;
  thorn(base(t,.11),[-.043,.161-.006*i,-.107],.071-.004*i,scute);
 }
 const wristWrap=tube([[1.564,4.797,-.871,.052],[1.653,4.987,-.772,.108,.122],
  [1.716,5.099,-.679,.141,.129],[1.794,5.144,-.613,.135,.147],[1.941,5.127,-.603,.087,.089],
  [2.089,5.086,-.631,.042,.037]],rib,6,19,{ref:[0,0,1],muscle:true,ripple:.1});
 for(let j=0;j<4;j++)detail(wristWrap,.166,.899,3.54+j*.457,.014,scute,.112);
 for(let i=0;i<4;i++)for(let j=0;j<3;j++){
   const k=.439+.083*i,a=3.882+j*.482+.056*i, p=wristWrap(k,a,-.009),
    d=wristWrap(k-.198,a-.112).sub(p),up=wristWrap(k,a,.084).sub(p).normalize();
   scale(p,d,up,.049-.004*i,scute);
 }
 const wristPad=tube([[1.622,5.071,-.629,.082],[1.714,5.118,-.609,.139,.167],
  [1.856,5.127,-.604,.149,.143],[2.015,5.104,-.608,.122,.114],[2.316,5.051,-.649,.037]],scute,5,19,{ref:[0,0,1],ripple:.093,flute:7});
 for(let j=0;j<3;j++){
  const a=.63+j*.737;
  for(let i=0;i<3;i++){
   let t=.61-i*.088,p=wristPad(t,a,-.013),d=wristPad(t+.186,a+.066).sub(p),up=wristPad(t,a,.072).sub(p).normalize();
   scale(p,d,up,.049);
  }
 }
 claw([[1.847,5.139,-.651,.055],[1.712,5.151,-.535,.099],[1.57,5.118,-.457,.076],
  [1.469,5.019,-.419,.049],[1.454,4.922,-.394,.027],[1.488,4.827,-.377,.00046]],1);
}
S=1;P=trunk;
// The bell is suspended, not part of the torso. It has a real tapered cavity,
// independent clapper, cast raised lettering, worn bevels and a pointed bronze yoke.
const archive=mat('Morok • Engraved bronze',0x563a30,.43,.69,'steel'),
 coal=mat('Morok • Censer ember',0xff7c0d,.29,.72,'steel',0xff5905,1.98,true);
const support=joint(trunk,'Bell • lower chains',[0,2.785,.843]);
for(S of [-1,1]){
 P=trunk;
 chain([[.012,3.555,-.578],[.335,3.607,-.598],[.621,3.779,-.346],[.716,3.805,.091],
  [.718,3.712,.444],[.651,3.497,.633],[.504,3.255,.741],[.327,3.023,.759],
  [.16,2.868,.799],[0,2.806,.842]],.061,.0083,gold,[0,0,1],.12);
 P=support;
 chain([[.69,3.742,.359],[.741,3.574,.548],[.692,3.387,.664],
  [.57,3.151,.702],[.452,2.983,.738],[.341,2.812,.762],[.23,2.569,.898]],.069,.0091,darkGold,[0,0,1],-.18);
}
S=1;
const bell=joint(trunk,'Bell • bronze yoke',[0,2.785,.843]);P=bell;
const bx=0,by=2.785,bz=.843,bt=(x,y,z=0)=>v(x,y,bz+z);
function rail(points,r,m=gold,n=3,k=8){
 const p=points.map(a=>[a[0],a[1],bz+(a[2]||0)]);
 return wire(p,m,r,n,k,{ripple:.011});
}
function molding(points,r=.017){
 rail(points,r,darkGold,4,10);
 rail(points.map(a=>[a[0],a[1],(a[2]||0)+.76*r]),r*.413,edge,4,6);
 rail(points.map(a=>[a[0],a[1],(a[2]||0)-.76*r]),r*.393,gold,3,6);
}
function castStone(center,r,m=gold,extra=1){
 const p=vec(center),c=coord(p,r);
 tube([coord(shift(p,0,-r*extra,0),r*.041),coord(shift(p,0,-r*.54*extra,0),r*.835),
  c,coord(shift(p,0,r*.54*extra,0),r*.835),coord(shift(p,0,r*extra,0),r*.041)],m,2,10,{ripple:.041,ref:[0,0,1]});
}
for(S of [-1,1]){
 molding([[.227,2.183,-.021],[.231,2.213,-.018],[.226,2.301,-.016],[.224,2.457,-.013],[.219,2.573,-.007],[.184,2.648,-.002],
  [.116,2.712],[.044,2.752],[0,2.797]],.019);
 molding([[.217,2.482],[.195,2.587],[.154,2.636],[.103,2.65],[.05,2.637],[.011,2.599]],.011);
 rail([[.22,2.481,-.011],[.222,2.537],[.199,2.621],[.161,2.666],[.101,2.711],[.055,2.738],[0,2.784]],.0048,edge);
 rail([[0,2.716],[.016,2.702],[.041,2.705],[.055,2.681],[.028,2.671],[0,2.684]],.0057,edge);
 rail([[.003,2.645],[.015,2.676],[.009,2.7],[.003,2.729]],.0058,edge);
 hoop([.224,2.558,bz],[1,0,0],[0,1,0],.042,.044,.0074,darkGold,18);
 for(const y of [2.478,2.497,2.537]){
  hoop([.222,y,bz-.009],[1,0,0],[0,0,1],.026,.027,.0064,edge,12);
 }
 tube([[.226,2.477,bz-.009,.024],[.221,2.493,bz-.009,.03],[.22,2.526,bz-.009,.031],[.216,2.538,bz-.006,.023]],gold,2,8,{flute:6});
 castStone(bt(.219,2.517,.025),.0123,edge,1.17);
 castStone(bt(.228,2.208,-.015),.025,gold,1.47);
 for(const y of [2.192,2.225])hoop(bt(.229,y,-.015),[1,0,0],[0,0,1],.023,.024,.0047,edge,14);
 for(let i=0;i<5;i++){
  const t=i*.25;
  castStone(bt(.22-.172*t,2.584+.18*t-.029*t*t,.022),.0057,edge);
 }
}
S=1;
hoop(bt(0,2.808),[1,0,0],[0,1,0],.031,.041,.009,edge,19,7);
hoop(bt(0,2.834),[0,0,1],[0,1,0],.027,.034,.007,gold,18);
rail([[0,2.745],[0,2.687],[0,2.601]],.0079,edge);
tube([[0,2.551,bz,.04],[0,2.574,bz,.045],[0,2.593,bz,.029],[0,2.614,bz,.023],[0,2.621,bz,.011]],gold,3,24,{flute:8});
for(let j=0;j<3;j++)hoop(bt(0,2.565+.016*j),[1,0,0],[0,0,1],.044-.006*j,.044-.006*j,.0046,edge,25);
const casement=[
 [.011,2.576],[.055,2.567],[.092,2.554],[.124,2.532],[.139,2.51],[.145,2.49],
 [.15,2.469],[.151,2.445],[.158,2.401],[.169,2.345],[.184,2.279],[.198,2.236],
 [.213,2.206],[.23,2.179],[.257,2.159],[.262,2.147],[.263,2.136],[.255,2.13],[.241,2.13]];
function lathe(profile,m,n,inner){
 patch(m,(profile.length-1)*3,n,(u,w)=>{
  let [r,y]=cubic(profile,u),a=w*TAU;
  const grime=sin(21*a+y*138+sin(87*y))*sin(43*a-y*53),worn=cos(a*11+23*y)*sin(11*a-36*y);
  r*=1+.0028*grime+.002*worn;
  const bright=.856+.162*grime+.12*worn+(inner?.14:0);
  return color(bt(r*sin(a),y,r*cos(a)),bright,1-.136*worn,1+.145*grime,1+.38*worn);
 },{flip:true,loop:true,su:.52,sv:1.04});
}
lathe(casement,darkGold,84,false);
lathe([[.241,2.13],[.237,2.144],[.208,2.175],[.174,2.232],[.144,2.354],[.132,2.44],[.094,2.511],[.001,2.517]],bellMetal,64,true);
function brassR(y){
 for(let j=1;j<casement.length;j++){
  const a=casement[j-1],b=casement[j];if(y>=b[1])return lerp(a[0],b[0],sat((y-a[1])/(b[1]-a[1])));
 }
 return .25;
}
function onBell(a,y,off=0){const r=brassR(y)+off;return bt(r*sin(a),y,r*cos(a));}
function relief(points,m,r,off=.003){
 const a=points.map(q=>onBell(q[0],q[1],off));
 wire(a,m,r,3,6,{ripple:.012});
}
for(const [y,r,m] of [[2.558,.005,edge],[2.507,.006,gold],[2.497,.0035,edge],
 [2.451,.0067,edge],[2.443,.004,darkGold],[2.435,.0043,gold],[2.274,.0038,edge],
 [2.262,.007,gold],[2.243,.0044,edge],[2.23,.0042,darkGold],[2.201,.0043,edge],
 [2.163,.0064,gold],[2.152,.0042,edge],[2.133,.0048,edge]]){
 const k=brassR(y);hoop(bt(0,y),[1,0,0],[0,0,1],k,k,r,m,64,7);
}
for(let j=0;j<7;j++){
 const a=j*TAU/7,h=PI/7;
 for(const s of [-1,1]){
  const curve=[[a+s*h,2.269],[a+s*h*.934,2.329],[a+s*h*.739,2.382],
   [a+s*h*.416,2.411],[a,2.44]];
  relief(curve,archive,.0081,.002);
  relief(curve,edge,.0033,.009);
  relief([[a,2.299],[a+s*.052,2.322],[a+s*.031,2.343],[a+s*.067,2.365],[a,2.405]],gold,.0049,.005);
  relief([[a,2.35],[a+s*.074,2.371],[a+s*.149,2.371],[a+s*.184,2.351],[a+s*.149,2.337],[a+s*.096,2.342],[a,2.35]],edge,.0043,.0075);
  relief([[a+s*h,2.409],[a+s*h*.837,2.423],[a+s*h*.72,2.404],[a+s*h*.784,2.397]],gold,.0036);
 }
 relief([[a,2.298],[a,2.352],[a,2.405]],edge,.0048,.0077);
 castStone(onBell(a,2.351,.012),.0093,j%2?edge:coal);
 castStone(onBell(a+h,2.389,.009),.0072,gold);
}
for(let j=0;j<23;j++){
 const a=j*TAU/23;
 relief([[a-.103,2.186],[a-.047,2.202],[a,2.193],[a+.036,2.185],[a+.107,2.207]],gold,.0034,.004);
 relief([[a-.067,2.476],[a,2.459],[a+.081,2.485]],gold,.0031);
 if(j%2===0)castStone(onBell(a,2.178,.004),.0059,edge);
}
hoop(bt(0,2.153),[1,0,0],[0,0,1],.226,.226,.0074,coal,52);
const clapper=joint(bell,'Bell • clapper',[0,2.492,bz]);P=clapper;
rail([[0,2.498],[0,2.351],[0,2.14]],.0174,archive);
lathe([[.007,2.209],[.026,2.194],[.042,2.18],[.05,2.151],[.045,2.128],[.03,2.107],[.005,2.096],[.0002,2.095]],gold,28);
hoop(bt(0,2.151),[1,0,0],[0,0,1],.05,.05,.0024,edge,26,6);
bell.rotation.x=-.296;P=root;
// Funeral vestment. Separate ragged gores, each with a curved waistband,
// folds that open toward the hem and frayed exposed warp.
P=root;
const hemMaterial=mat('Morok • Sooted embroidery',0x604637,.59,.22,'cloth');
function gore(corners,m,options={}){
 const left=corners[0],right=corners[1],phase=random()*TAU,pleat=options.folds||3.2;
 const norm=options.normal?vec(options.normal):v(0,0,1);
 const holes=[],cuts=[],wid=options.wide||1;
 for(let i=0;i<5;i++){
  const t=.083+.183*i+random()*.034;
  if(random()>.29)holes.push([.63+random()*.251,t,.017+.029*random(),.012+.033*random()]);
  cuts.push([.071+.205*i+random()*.061,.023+.056*random(),.142*random()+.036]);
 }
 const fn=(t,w)=>{
  let pull=0;
  for(const [a,b,c] of cuts)pull+=c*pow(sat(1-abs(w-a)/b),.62);
  const a=pow(w,.72),d=abs(2*w-1), lift=(.282*d*d+.047*sin(12*w+phase)+.029*sin(32*w+phase)+.027*sin(98*w+phase)+pull);
  const u=t*(1-lift*t*t),l=curve(left,u),r=curve(right,u),p=L(l,r,w);
  const roll=sin(pleat*TAU*w+phase+1.6*t+.58*sin(5*t)),thread=sin(79*w+2*sin(7*t+phase)),
   curl=sin(w*9+phase+t*2.7),high=pow(max(0,cos(18*w+phase+t*4)),5);
  p.addScaledVector(norm,wid*(.033*roll+.027*curl+.028*high+.007*thread)*(.41+.72*t));
  p.y+=.023*sin(9*w+3*t)+.006*sin(56*w+7*t);
  p.x+=t*t*(.078*sin(4*t+phase)+.012*thread);
  const stain=smooth((t-.815+.056*sin(37*w+phase))/.224);
  const shade=.789+.197*roll+.125*thread+.197*high-.261*stain+.063*sin(w*119+41*t);
  return color(p,shade,1+stain*1.73,1+stain*.44,1-.34*stain);
 };
 const gap=(u,w)=>holes.some(([a,b,c,d])=>((u-a)/c)**2+((w-b+.46*(u-a))/d)**2<1);
 patch(m,31,24,(t,w)=>fn(t,w),{hole:gap,su:1.41,sv:.66*wid});
 if(options.trim){
  for(const w of [.048,.093,.927,.969]){
   const path=[];for(let i=0;i<=25;i++)path.push(fn(.018+.944*i/25,w).addScaledVector(norm,.003));
   wire(path,hemMaterial,t=>.0045*(1-.79*t),1,5);
  }
  for(let n=0;n<11;n++){
   const w=.051+random()*.898,p=fn(.994,w),q=shift(p,.033,-.048-random()*.108,-.011);
   tube([coord(fn(.937,w),.005),coord(p,.004),coord(q,.0003)],n%3===0?hemMaterial:m,2,5);
  }
 }
}
for(S of [-1,1]){
 const near=S<0;
 P=joint(root,'Tabard '+(near?'R':'L'),[.404,2.117,-.131]);mantles.push([P,S,.45]);
 gore([[[.193,2.164,.214],[.284,1.928,.374],[.311,1.586,.367],[.302,1.202,.258],[.219,.742,.143]],
  [[.54,2.117,.031],[.617,1.927,.283],[.62,1.636,.39],[.519,1.224,.322],[.659,.888,.038]]],cloth2,{trim:true,wide:.84});
 gore([[[.363,2.23,-.301],[.54,2.072,-.164],[.749,1.956,-.124],[.996,1.831,-.187],[1.365,1.59,-.399]],
  [[.258,2.139,-.461],[.484,1.94,-.585],[.59,1.554,-.618],[.872,1.085,-.492],[1.029,.727,-.409]]],cloth2,
  {normal:[1,0,-.071],wide:1.03,trim:true});
 gore([[[.375,2.219,-.303],[.658,2.026,-.074],[.883,1.957,.079],[1.119,1.853,.154],[1.45,1.697,.047]],
  [[.375,2.25,-.371],[.599,2.031,-.418],[.849,1.864,-.412],[.982,1.547,-.29],[1.282,1.126,-.063]]],cloth,
  {normal:[.53,.81,.21],wide:1.08,folds:2.55,trim:true});
 gore([[[.314,2.149,-.402],[.416,1.906,-.554],[.478,1.471,-.642],[.599,1.101,-.567],[.782,.667,-.697]],
  [[-.036,2.14,-.452],[-.086,1.844,-.598],[-.151,1.494,-.616],[-.165,1.062,-.628],[-.211,.395,-.459]]],cloth,
  {normal:[0,0,-1],wide:1.47,trim:true});
 gore([[[.39,2.193,-.037],[.743,2.072,-.072],[.991,1.974,-.127],[1.361,1.896,-.211],[1.703,1.59,-.366]],
  [[.373,2.197,-.167],[.605,2.02,-.349],[.931,1.792,-.356],[1.221,1.589,-.284],[1.423,1.21,-.371]]],cloth2,
  {normal:[.247,.49,.5],wide:1.24,folds:2.14});
}
S=1;P=joint(root,'Front pall',[0,2.123,-.101]);mantles.push([P,S,.25]);
gore([[[-.511,2.203,.082],[-.496,1.975,.361],[-.473,1.59,.407],[-.36,1.19,.322],[-.172,.701,.297]],
 [[.361,2.124,.124],[.42,1.893,.398],[.32,1.468,.445],[.311,1.084,.229],[.436,.647,.103]]],cloth2,{wide:1.38,folds:4.71,trim:true});
gore([[[-.369,2.208,.182],[-.321,1.934,.391],[-.32,1.545,.447],[-.266,1.048,.387],[-.109,.364,.194]],
 [[.463,2.114,.118],[.366,1.912,.357],[.254,1.519,.418],[.26,1.019,.328],[.43,.523,.122]]],cloth,{wide:1.304,folds:3.71,trim:true});
P=root;
function belt(t,k,zoff=0){
 const a=t*TAU,pleat=sin(7*a+.84*k),r=.527+.093*k+.018*pleat+.013*sin(23*a)+zoff+.082*max(0,-cos(a))+.047*k*abs(sin(a));
 return v(r*sin(a),2.182-.143*k+.082*sin(a+.237*k)+.017*pleat-.047*cos(a*3),
   -.138+(r*.868+.017*sin(13*a)+.049*max(0,-cos(a)))*cos(a));
}
for(let j=0;j<3;j++){
 patch(j===1?cord:cloth2,91,9,(u,w)=>{
  const k=.362*j+.407*w,crease=.022*sin(w*PI)+.019*sin(w*PI*3+.68*sin(u*TAU*5));
  return color(belt(u,k,crease+.015*j),.718+.284*sin(PI*w)+.085*sin(u*TAU*21));
 },{closed:true,flip:true,su:3.1,sv:.13});
 const a=[];for(let i=0;i<=80;i++)a.push(belt(i/80,.362*j+.397,.024+.015*j));
 wire(a,j===1?hemMaterial:cord,.011,1,7);
}
for(S of [-1,1]){
 hoop([.482,2.062,.236],[.697,0,-.717],[0,1,0],.094,.088,.015,darkGold,23);
 hoop([.481,2.051,.249],[.697,0,-.717],[0,1,0],.076,.071,.007,edge,22);
 chain([[.475,2.116,.239],[.672,2.041,-.052],[.642,2.024,-.396],[.356,1.968,-.684],
  [.003,1.894,-.803]],.071,.009,darkGold,[1,0,0]);
}
S=1;
chain([[-.485,2.118,.269],[-.268,1.998,.419],[-.046,1.873,.502],[.144,1.823,.516],
 [.308,1.847,.498],[.421,1.96,.367],[.499,2.082,.258]],.064,.0087,gold);
chain([[-.488,2.047,.291],[-.365,1.813,.519],[-.194,1.646,.51],[.016,1.595,.54],
 [.236,1.69,.506],[.401,1.87,.436],[.493,2.055,.248]],.067,.0089,darkGold);
chain([[-.468,2.007,.344],[-.397,1.809,.517],[-.295,1.618,.535],[-.11,1.366,.528],[.086,1.32,.527],
 [.259,1.503,.507],[.424,1.797,.444],[.495,2.053,.248]],.063,.0083,gold);
P=trunk;
P=root;
patch(cloth2,98,19,(u,t)=>{
 const a=TAU*u,g=sin(21*a+1.6*t+.6*sin(14*a)),fold=.035*g+.012*sin(47*a-2*t)+.014*sin(13*a+5*t);
 const y=2.166-.449*t+.056*sin(a*3)*t+.051*sin(13*a)*t*t;
 const r=.531+.344*t+fold*t,x=r*sin(a),
  z=-.131+(.413+t*.173+fold*t+.143*t*max(0,-cos(a)))*cos(a);
 return color(v(x,y,z),.712+.137*g+.12*sin(7*a+4*t));
},{closed:true,su:3.74,sv:.58});
P=trunk;
// The rear half of the surcoat fits over both haunches, with a folded
// leather selvage and bronze keeper chain that follows its curved profile.
P=root;
function drape(a,t,h=0){
 const s=sin(a),c=max(0,cos(a)),fold=sin(14*a+.58*t+sin(7*a+.5*t));
 const y=2.203-t*.691+.067*s+.032*sin(7*a+t)-.021*t*sin(34*a);
 const x=.593+.705*smooth(t*1.62)+.124*t, r=.527+.224*smooth(t*2.93)+.131*t;
 return v(s*(x+h+.039*fold),y,-.143-pow(c,.533)*(r+h+.039*fold+.009*sin(47*a))+.077*t*abs(s));
}
patch(cloth,87,22,(u,w)=>{
 const a=PI*(u-.5),t=w*(1-.261*abs(sin(a))-.132*sin(19*a+.24)-.056*sin(73*a));
 const p=drape(a,t);
 return color(p,.597+.329*sin(14*a+t)+.127*sin(28*a+.47*t));
},{su:2.86,sv:.916});
for(let j=0;j<3;j++){
 const path=[];for(let i=0;i<=42;i++)path.push(drape((i/42-.5)*PI,.089+j*.082,.026));
 wire(path,j===0?cord:cloth2,t=>(.006+.017*pow(sin(PI*t),.41))*(j===0?.91:1),2,9,{ripple:.117});
 const st=[];for(let i=0;i<=42;i++)st.push(drape((i/42-.5)*PI,.069+j*.081,.046));
 wire(st,j===1?hemMaterial:cord,t=>.0066*pow(sin(PI*t),.47),2,6);
}
const backChain=[];
for(let i=0;i<=23;i++){
 const a=(i/23-.5)*PI;backChain.push(drape(a,.172+.28*cos(a),.054));
}
chain(backChain,.072,.0087,darkGold,[0,0,-1]);
P=trunk;
// end model
bake();
// Flexible secondary motion. Keep immutable bind arrays so switching between
// animation, the turntable and GLB export never accumulates pose drift.
function flex(part,pivot,weight){
 const buffers=[];
 for(const mesh of part.children){
  if(!mesh.isMesh)continue;
  const g=mesh.geometry,p=g.attributes.position,n=g.attributes.normal,uv=g.attributes.uv,
   bind=p.array.slice(),normal=n.array.slice(),alpha=new Float32Array(p.count);
  for(let i=0;i<p.count;i++)alpha[i]=weight(bind[3*i],bind[3*i+1],bind[3*i+2],uv.getX(i),uv.getY(i));
  p.setUsage(T.DynamicDrawUsage);n.setUsage(T.DynamicDrawUsage);
  buffers.push({p,n,bind,normal,alpha});
 }
 let rest=true;const m=new T.Matrix4(),rotation=new T.Euler();
 return function(x,y,z){
  const neutral=x===0&&y===0&&z===0;
  if(neutral&&rest)return;
  rest=neutral;
  const e=m.makeRotationFromEuler(rotation.set(x,y,z,'YXZ')).elements;
  const m00=e[0]-1,m10=e[1],m20=e[2],m01=e[4],m11=e[5]-1,m21=e[6],m02=e[8],m12=e[9],m22=e[10]-1;
  for(const {p,n,bind,normal,alpha} of buffers){
   const dst=p.array,dn=n.array;
   if(neutral){dst.set(bind);dn.set(normal);}
   else for(let j=0,i=0;j<alpha.length;j++,i+=3){
    const a=alpha[j];if(a<=0)continue;
    const px=bind[i]-pivot[0],py=bind[i+1]-pivot[1],pz=bind[i+2]-pivot[2];
    dst[i]=bind[i]+a*(m00*px+m01*py+m02*pz);
    dst[i+1]=bind[i+1]+a*(m10*px+m11*py+m12*pz);
    dst[i+2]=bind[i+2]+a*(m20*px+m21*py+m22*pz);
    const nx=normal[i],ny=normal[i+1],nz=normal[i+2];
    dn[i]=nx+a*(m00*nx+m01*ny+m02*nz);
    dn[i+1]=ny+a*(m10*nx+m11*ny+m12*nz);
    dn[i+2]=nz+a*(m20*nx+m21*ny+m22*nz);
   }
   p.needsUpdate=true;n.needsUpdate=true;
  }
 };
}
const liningFlex=flex(softPalate,[0,0,0],(x,y,z,u,w)=>1-smooth(w)),
  secondary=flex(support,[0,0,0],(x,y)=>1-smooth((y+.141)/.557));
for(const a of wings){
 const s=a[1];a.push(flex(a[0],[s*1.126,1.576,-.316],x=>smooth((abs(x)-.97)/2.17)));
}
for(const a of wrists){
 const s=a[1];a.push(flex(a[0],[s*.105,-.317,.299],(x,y,z)=>smooth((-y-.174)/.51)*max(smooth((s*x+.471)/.23),smooth((z-.524)/.124))));
}
function update(t=0,mode='rest'){
 const active=mode==='action',live=active||mode==='idle', strength=live?1:0;
 const a=TAU*t/3.95,breath=strength*sin(a),inhale=strength*cos(a),
  swell=active?.5-.5*cos(a):0,throwHead=swell*swell,grip=active?sin(a):0,
  hiss=active?sin(a*9)*throwHead:0,turn=active?sin(a*2):0,
  flap=active?sin(a*2-.48):0,beat=active?sin(a*2-1.11):0;
 trunk.rotation.set(-.018*breath+.101*throwHead-.057*grip,.021*strength*sin(active?a*2:a*.5)+.078*turn,-.013*breath+.044*grip);
 trunk.scale.set(1+.011*breath+.021*swell,1+.012*breath+.022*grip,1+.021*breath+.029*grip);
 head.rotation.set(.022*inhale-.255*throwHead-.037*grip+.023*hiss,
   -.056*strength*sin(active?a:a*.5)-.11*turn,.023*strength*sin(active?a*3:a*1.5)-.046*grip+.023*hiss);
 const jaw=live?-.104+.059*breath-.059*grip+.31*throwHead+.031*hiss:0;
 mandible.rotation.x=jaw;liningFlex(jaw,0,0);
 for(const [part,s] of arms){
  part.rotation.set(-.015*breath-.225*throwHead+.092*grip,
    -s*(.026*inhale+.347*throwHead+.052*grip)+.044*turn,s*(.017*breath+.208*swell+.11*grip));
 }
 for(const [part,s] of forearms){
  part.rotation.set(-.019*inhale-.152*swell-.145*grip,s*(.025*breath-.126*throwHead),s*(.014*breath-.07*swell+.048*grip));
 }
 for(const [part,s,clench] of wrists){
  part.rotation.set(-.041*breath+.12*grip+.091*swell,s*(.041*inhale+.24*grip),s*(.038*breath-.123*swell));
  clench(.083*inhale+.412*swell-.26*grip,s*.07*swell,s*.112*swell);
 }
 for(const [part,s,bend] of wings){
  part.rotation.set(.012*inhale+.091*flap,s*(.037*breath+.105*swell+.372*flap),
     s*(.023*inhale+.071*swell+.136*flap));
  bend(.036*beat,s*(.049*inhale+.324*beat),s*(.016*breath+.053*beat));
 }
 const bx=.036*inhale-.12*grip-.12*swell-.053*turn,br=.029*breath+.132*turn;
 bell.rotation.set(-.296+bx,0,br);
 secondary(bx,0,br);
 clapper.rotation.set(.142*strength+.082*breath+.313*flap+.11*turn,0,-.071*inhale+.337*beat);
 for(const [part,s,k] of mantles){
   part.rotation.set(k*(.033*breath+.092*beat),s*k*(.033*inhale+.122*flap),s*k*(.027*breath+.073*beat));
 }
 coal.emissiveIntensity=1.98+.235*breath+1.53*throwHead;
 fire.emissiveIntensity=3.8+.27*breath+1.32*throwHead;
}
update(0,'rest');
return {root,update};};})();