/* Dead Toll — the keeper of ashes.
 * All dimensions inside the armourer's shop are in millimetres. Joint transforms,
 * sockets and final meshes in Three space use metres. Each joint gets one indexed
 * geometry per finish, so fasteners and piping do not add extra draw calls. */
(function(){
'use strict';
window.makeKnight=function makeKnight(){
const T=THREE, {sin,cos,abs,pow,PI,min,max,sqrt,exp}=Math, tau=2*PI;
const v=(x=0,y=0,z=0)=>new T.Vector3(x,y,z), add=(a,b)=>a.clone().add(b),
      mix=(a,b,t)=>a+(b-a)*t, lerp=(a,b,t)=>a.clone().lerp(b,t),
      saturate=x=>min(1,max(0,x)), smooth=x=>(x=saturate(x),x*x*(3-2*x)),
      gauss=x=>exp(-x*x), sq=x=>x*x, spow=(x,p)=>Math.sign(x)*pow(abs(x),p);
let seed=304287;
function rng(){seed=(Math.imul(seed,1664525)+1013904223)>>>0;return seed/4294967296}
function material(name,color,metalness,roughness,finish='steel'){
 const m=new T.MeshStandardMaterial({name,color,metalness,roughness,vertexColors:true,side:T.DoubleSide});
 m.userData.finish=finish;
 return m;
}
const steel=material('Ashen | Blackened steel',0x444955,.81,.38),
      bright=material('Ashen | Planished plate',0x575e6a,.82,.349),
      blue=material('Ashen | Blued iron',0x31343d,.76,.426),
      lip=material('Ashen | Burnished edges',0x929599,.9,.313),
      silver=material('Ashen | Peened rivets',0xb7b4af,.93,.273),
      old=material('Ashen | Old brass',0x9b7856,.81,.437),
      voidM=material('Ashen | Empty visor',0x040406,.03,1,'skip'),
      mail=material('Ashen | Mail wire',0x5e6168,.885,.43,'skip'),
      lining=material('Ashen | Gambeson',0x181a21,.078,.86,'cloth'),
      leather=material('Ashen | Burnt hide',0x312523,.08,.65,'leather'),
      binding=material('Ashen | Oiled cord',0x554038,.17,.57,'leather'),
      soot=material('Ashen | Charcoal linen',0x171a20,.015,.924,'cloth'),
      cowl=material('Ashen | Storm mantle',0x20232b,.021,.904,'cloth'),
      fibre=material('Ashen | Broken warp',0x383c46,.041,.826,'cloth');
function group(parent,name,x=0,y=0,z=0){
 const g=new T.Group(); g.name=name; g.position.set(x*.001,y*.001,z*.001); if(parent)parent.add(g);return g;
}
const root=group(null,'Keeper of ashes'), waist=group(root,'Waist',0,1020),
      body=group(waist,'Cuirass',0,-1020), hips=group(root,'Pelvis'),
      head=group(body,'Armet',0,1750,23), packs=new Map();
function batch(g,m){
 if(!packs.has(g))packs.set(g,new Map());
 const map=packs.get(g);
 if(!map.has(m))map.set(m,{p:[],uv:[],c:[],i:[],seams:[]});
 return map.get(m);
}
const wrap={wrap:true};
function grid(g,m,n,h,fn,o={}){
 const b=batch(g,m),base=b.p.length/3,rows=[];
 let progressY=0;
 for(let j=0;j<=h;j++){
  const row=[],f=j/h;
  for(let i=0;i<=n;i++)row.push(fn(i/n,f,i,j));
  rows.push(row);
 }
 const half=Math.floor(n*.5),H=Math.floor(h*.5),xs=[0],ys=[0];
 for(let i=1;i<=n;i++)xs[i]=xs[i-1]+rows[H][i-1].distanceTo(rows[H][i]);
 for(let j=1;j<=h;j++)ys[j]=ys[j-1]+rows[j-1][half].distanceTo(rows[j][half]);
 for(let j=0;j<=h;j++){
  if(o.wrap)b.seams.push(base+j*(n+1),base+j*(n+1)+n);
  for(let i=0;i<=n;i++){
   const p=rows[j][i],s=i/n,t=j/h,A=base+j*(n+1)+i,C=A+n+1;
   let ao=o.ao? o.ao(s,t,i,j):1;
   b.p.push(p.x*.001,p.y*.001,p.z*.001);
   b.c.push(ao,ao,ao);
   b.uv.push(xs[i]*.001,ys[j]*.001);
   if(i<n&&j<h&&(!o.skip||!o.skip((i+.5)/n,(j+.5)/h,i,j))){
    if(o.flip)b.i.push(A,C,A+1,A+1,C,C+1);
    else b.i.push(A,A+1,C,A+1,C+1,C);
   }
  }
 }
}
function flush(){
 for(const [g,map] of packs)for(const [m,b] of map)hammer(g,m,b);
 for(const [g,map] of packs)for(const [m,b] of map){
  const geom=new T.BufferGeometry();
  // Compact cut panels. A face that has been cut out must not leave unused
  // vertices in the GLB with undefined normals or misleading object bounds.
  if(g===wind||g===hips){
   const remap=new Int32Array(b.p.length/3);remap.fill(-1);
   for(let j=0;j<b.i.length;j++)remap[b.i[j]]=0;
   let dst=0;
   for(let j=0;j<remap.length;j++)if(remap[j]>=0){
    remap[j]=dst;
    for(let i=0;i<3;i++){b.p[3*dst+i]=b.p[3*j+i];b.c[3*dst+i]=b.c[3*j+i]}
    for(let i=0;i<2;i++)b.uv[2*dst+i]=b.uv[2*j+i];
    dst++;
   }
   for(let k=0;k<b.i.length;k++)b.i[k]=remap[b.i[k]];
   let seams=[];
   for(let k=0;k<b.seams.length;k+=2){
    let a=remap[b.seams[k]],d=remap[b.seams[k+1]];
    if(a>=0&&d>=0)seams.push(a,d);
   }
   b.seams=seams;
   b.p.length=b.c.length=dst*3;b.uv.length=dst*2;
  }
  geom.setIndex(b.i);
  const attr=(name,arr,size=3)=>geom.setAttribute(name,new T.Float32BufferAttribute(arr,size));
  attr('position',b.p);attr('uv',b.uv,2);attr('color',b.c);
  geom.computeVertexNormals();
  const normals=geom.attributes.normal;
  for(let i=0;i<b.seams.length;i+=2){
    let A=b.seams[i],B=b.seams[i+1],q=v().fromBufferAttribute(normals,A).add(v().fromBufferAttribute(normals,B)).normalize();
    normals.setXYZ(A,q.x,q.y,q.z);normals.setXYZ(B,q.x,q.y,q.z);
  }
  for(let j=0;j<normals.count;j++){
   const k=j*3,A=normals.array;
   if(sq(A[k])+sq(A[k+1])+sq(A[k+2])<.5){
    const src=j>0?k-3:k+3;
    if(abs(A[src])+abs(A[src+1])+abs(A[src+2])>.01)normals.setXYZ(j,A[src],A[src+1],A[src+2]);
    else normals.setXYZ(j,0,1,0);
   }
  }
  const mesh=new T.Mesh(geom,m);mesh.name=g.name+' / '+m.name.split('| ')[1];
  mesh.castShadow=mesh.receiveShadow=true;g.add(mesh);
 }
 packs.clear();
}
function frame(d){
 const a=v().crossVectors(abs(d.y)<.9?v(0,1,0):v(1),d).normalize();
 return [a,v().crossVectors(d,a).normalize()];
}
// A drawn hem or a wire, sampled with a rotation-minimising frame.
function cord(g,m,path,r=1.5,k=6){
 const ring=path[0].distanceToSquared(path[path.length-1])<.0001,n=path.length-1;
 const prof=[];let d0,x;
 for(let j=0;j<=n;j++){
  const d=path[j<n?j+1:ring?1:n].clone().sub(path[j?j-1:ring?n-1:0]).normalize();
  if(j)x=x.clone().applyQuaternion(new T.Quaternion().setFromUnitVectors(d0,d));
  else x=frame(d)[0];
  const y=v().crossVectors(d,x),w=typeof r==='function'?r(j/n):r;
  prof.push([x.clone().multiplyScalar(w),y.multiplyScalar(w)]);d0=d;
 }
 if(ring)prof[n]=prof[0];
 grid(g,m,k,n,(u,t,i,j)=>path[j].clone().addScaledVector(prof[j][0],cos(tau*u)).addScaledVector(prof[j][1],sin(tau*u)),wrap);
}
function sample(fn,n,a=0,b=1){return Array.from({length:n+1},(_,i)=>fn(mix(a,b,i/n)))}
function path(g,m,arr,r=1.2,k=5,n=0){
 let pts=arr.map(p=>Array.isArray(p)?v(...p):p);
 if(n)pts=new T.CatmullRomCurve3(pts).getPoints(n);
 cord(g,m,pts,r,k);
}
function bolt(g,p,d,r=3,m=silver,flange=0){
 d=d.clone().normalize();const [x,y]=frame(d);
 const shape=flange?[[1.19,-.4],[1.19,.06],[1,.21],[.81,.26],[.71,.56],[.43,.68],[.001,.72]]:
                   [[1,-.38],[1,.25],[.64,.59],[.001,.74]];
 grid(g,m,flange?10:7,shape.length-1,(u,t,i,j)=>p.clone().addScaledVector(d,r*shape[j][1])
     .addScaledVector(x,cos(u*tau)*r*shape[j][0]).addScaledVector(y,sin(u*tau)*r*shape[j][0]),wrap);
}
function front(a){return max(0,cos(a))}
function radial(a,t=0){return v(sin(a),t,cos(a)).normalize()}
function rivets(g,fn,angles,r=2.8,m=silver,lift=0){
 for(const a of angles)bolt(g,fn(a),radial(a,lift),r,m);
}
function around(g,m,fn,r=1.6,start=-PI,end=PI,n=40,k=6){
 cord(g,m,sample(fn,n,start,end),r,k);
}
// [height, lateral radius, sagittal radius, fore-aft offset, medial keel,
//  peak height, ambient occlusion, lateral offset]. Each row is a chased contour.
function loft(g,m,rows,o={}){
 const start=o.start??-PI,end=o.end??PI,N=o.n||40,L=rows.length-1;
 function line(a,j){
  const [y,rx,rz,z=0,keel=0,peak=0,,dx=0]=rows[j],f=front(a);
  const y1=y+peak*pow(f,4);
  const p=v(dx+rx*sin(a),y1,z+rz*cos(a)+keel*pow(max(0,1-abs(sin(a))),3)*(f>0));
  return o.edit?o.edit(p,a,j,j/L):p;
 }
 const low=a=>line(a,0),high=a=>line(a,L),seam=a=>rows.map((r,j)=>line(a,j));
 grid(g,m,N,L,(u,t,i,j)=>line(mix(start,end,u),j),
  {wrap:end-start>6.28,ao:(u,t,i,j)=>(rows[j][6]??1)*(o.shade?o.shade(mix(start,end,u),j,t):1),flip:o.flip});
 const edge=o.edge||lip;
 if(o.low)around(g,edge,low,o.low,start,end,N);
 if(o.high)around(g,edge,high,o.high,start,end,N);
 if(o.sides)for(const a of [start,end])cord(g,edge,seam(a),o.sides);
 if(o.studs)rivets(g,a=>line(a,o.row??1),o.studs,o.radius||2.8,o.boltMat||silver);
 return {low,high,line,seam};
}
function buckle(g,c,w,h,x=v(1),y=v(0,1),rad=2,m=old){
 const z=v().crossVectors(x,y).normalize(),p=(a,b,d=0)=>c.clone().addScaledVector(x,a*w/2).addScaledVector(y,b*h/2).addScaledVector(z,d);
 const pts=[[-1,-.68],[-.91,-.94],[-.75,-1],[.75,-1],[.91,-.94],[1,-.68],[1,.68],[.91,.94],[.75,1],[-.75,1],[-.91,.94],[-1,.68],[-1,-.68]];
 cord(g,m,pts.map(([a,b])=>p(a,b)),rad,7);
 cord(g,m,[p(-.36,-1),p(-.36,1)],rad*.8,6);
 cord(g,m,[p(-.38,0),p(.15,0,rad*1.6),p(1,0,.7)],rad*.72);
}
// Cinches follow their supporting limb, including the side-mounted tongues.
function belt(g,y,rx,rz,z,h,ba,lean=0,slope=0,fit=null){
 const l=loft(g,leather,[[-.5,0],[-.39,1],[.39,1],[.5,0]].map(([f,d])=>[y+f*h,rx+d,rz+d,z]),
    {edit:(p,a)=>{p.y+=lean*sin(a)+slope*cos(a);return fit?fit(p,a):p},low:1.04,high:1.04,edge:binding});
 if(ba!==null){
  const at=(a,plus)=>lerp(l.low(a),l.high(a),.5).addScaledVector(radial(a),plus),
        x=at(ba+.1,4).sub(at(ba-.1,4)).normalize();
  buckle(g,at(ba,4),h*1.42,h*1.05,x,v(0,1),h*.086);
  for(let j=0;j<4;j++){
   let a=ba+(.97+j*.61)*h/rx;
   bolt(g,at(a,1.5),radial(a),h*.083,j?blue:old);
  }
  let a=ba-1.11*h/rx;
  cord(g,binding,[l.low(a),at(a,3.8),l.high(a)],h*.11);
 }
 return l;
}


// Relief made from concentric outlines. Each outline contracts toward the punch,
// keeping the sharp rim separate from the shallow convex centre.
function relief(g,m,shape,punch,d,step=1.6,edge=lip,width=1.1){
 const n=shape.length,fn=(j,k)=>lerp(shape[k%n],punch,[0,.065,.13,.67,1][j]).addScaledVector(d,[-step,step,.35*step,0,0][j]);
 grid(g,m,n,4,(u,t,i,j)=>fn(j,i),{wrap:true,ao:(u,t,i,j)=>[.6,1,.8,1,1][j]});
 if(width)cord(g,edge,sample(u=>fn(1,Math.round(n*u)),n),width,5);
}
function profile(g,m,fn,rows,n=12){
 grid(g,m,n,rows.length-1,(u,t,i,j)=>fn(u,rows[j],t,j),{ao:(u,t,i,j)=>rows[j][4]??1});
}
// The occipital bowl and the black lining sit behind a real gap between bevor and visor.
loft(head,voidM,[[-53,53,57,-3],[-34,63,72],[-5,74,85],[27,87,98],[66,87,98],[95,70,78]],{n:48});
const bowl=loft(head,steel,[
 [-50,61,79,-8,0,16,.47],[-26,75,92,-8,0,13,.64],[6,87,100,-8,0,4,.72],[34,94,105,-9,2,0,.8],
 [61,99,110,-8,3],[81,98,107,-8,4],[101,92,102,-8,4],[119,82,91,-8,4],[134,69,76,-8,5],
 [146,50,59,-9,4],[154,32,39,-10,2],[158,16,19,-10],[159,.1,.1,-10]
],{n:72,edit:(p,a,j,t)=>{
  const flute=.62*sin(12*a+t*3)*sin(PI*t);
  return p.addScaledVector(radial(a),flute);
}});
for(let s of [-1,1]){
 const arch=[v(0,68,-113),v(0,103,-103),v(0,135,-78),v(0,155,-41),v(0,159,-9),
             v(0,151,35),v(0,134,70),v(0,107,93),v(0,89,102)];
 const rib=[v(0,73,-125),v(0,113,-113),v(0,153,-87),v(0,179,-52),v(0,193,-33),v(0,181,-32),
            v(0,168,4),v(0,146,62),v(0,118,99),v(0,89,110)];
 const A=new T.CatmullRomCurve3(arch),B=new T.CatmullRomCurve3(rib);
 function skullRidge(t,u){
  const q=A.getPoint(t),P=lerp(q,B.getPoint(t),u),b=14+6*sin(PI*t);
  P.x=s*(1.55+(b-1.55)*pow(1-u,2));
  P.y-=abs(P.x)*.18;
  return P;
 }
 grid(head,bright,48,8,skullRidge,{flip:s<0,ao:(t,u)=>.68+.26*u});
 if(s===1)cord(head,lip,sample(u=>B.getPoint(u),48),1.85);
 cord(head,blue,sample(u=>skullRidge(u,.06),48),1.75);
 cord(head,lip,sample(u=>skullRidge(u,.12),48),.82);
 for(const t of [.125,.34,.47,.71,.83])bolt(head,skullRidge(t,.32),v(s,.5,-.4*cos(t*PI)),2.35);
 for(let j=0;j<2;j++){
  const path=[];
  for(let k=4;k<=10;k++)path.push(bowl.line(s*(1.0+.78*j+.1*(k-4)),k));
  cord(head,j?blue:bright,path,t=>.5+1.6*sin(PI*t));
 }
}
// Three overlapping neck lames with a pointed tail.
for(let i=0;i<3;i++){
 const y=-52+i*33,rx=91+4*i,rz=112+5*i;
 const a=1.36-.023*i;
 const p=loft(head,i===2?steel:blue,[
  [y,rx+7,rz+10,-5],[y+5,rx+6,rz+9,-5],[y+17,rx-2,rz-2,-5],
  [y+35,rx-9,rz-12,-5,0,0,.65],[y+55,rx-22,rz-25,-5,0,0,.45]
 ],{start:PI-a,end:PI+a,n:28,low:2.1,sides:1.13,edge:i===2?lip:bright,
 edit:(p,b,j,t)=>{const u=(b-PI)/a;p.y+=27*sq(u)+9*abs(u)-10*pow(1-abs(u),4); p.z-=6*pow(1-abs(u),3);p.x*=1-.06*pow(abs(u),3)*t; return p}});
 rivets(head,b=>p.line(b,1),[PI-a+.1,PI+a-.1,PI-.25,PI+.25],2.14);
}
const visorSpan=1.696;
const faceF=a=>max(0,1-abs(a)/visorSpan);
const upperEye=a=>27+22*(1-sq(faceF(a)))+12*abs(sin(a))+9*sq(abs(a)/visorSpan);
const opening=a=>19*pow(saturate(1-pow(abs(a)/1.07,3.8)),.42);
const lowerEye=a=>upperEye(a)-opening(a);
const bevor=loft(head,steel,[
 [-100,69,86,0,24,0,.88],[-94,70,87,0,22],[-79,74,89,0,21],[-56,82,93,-1,18],
 [-28,88,97,-2,18],[-13,92,101,-3,17],[2,96,106,-3,19],[8,97,111,-3,23],
 [12,98,113,-3,25],[14,98,114,-3,26]
],{start:-visorSpan,end:visorSpan,n:72,low:1.68,high:1.55,sides:1.56,edge:bright,
 edit:(p,a,j,t)=>{
  const f=faceF(a), Y=mix(-106+82*pow(1-f,.81),lowerEye(a),[0,.045,.15,.32,.5,.635,.781,.9,.965,1][j]);
  p.y=Y;
  p.z+=(1-t)*(-12*abs(sin(a))**2)+(1-f)*(1-t)*7;
  p.x*=1+.079*(1-t)*(1-f);
  p.addScaledVector(radial(a),gauss((abs(a)-.9)*6)*2.1*sin(PI*t));return p;
 }});
cord(head,bright,bevor.seam(0),1.23);
const visor=loft(head,bright,[
 [0,103,116,-3,30],[0,104,116,-3,30],[0,105,114,-3,27],
 [0,104,110,-3,22],[0,100,106,-3,17],[0,97,103,-4,12],[0,94,100,-5,10]
],{n:80,start:-visorSpan,end:visorSpan,low:2.17,high:1.38,sides:1.51,
 edit:(p,a,j,t)=>{
   const f=faceF(a),s=abs(a)/visorSpan,g=pow(f,7);
   p.y=mix(upperEye(a),101+31*g-20*s+7*sin(PI*s),[0,.037,.14,.35,.61,.858,1][j]);
   p.z+=g*(5*t+19*pow(t,5));
   p.x*=1+.032*sin(PI*t);return p;
 }});
cord(head,lip,visor.seam(0),t=>1.9+1.5*t,7);
// Dark inner bevel around the ocular opening.
for(let k=0;k<2;k++){
 const fn=k?visor.low:bevor.high;
 grid(head,k?blue:steel,64,3,(u,t)=>{
 const a=mix(-1.09,1.09,u),q=fn(a).addScaledVector(radial(a),-46*t);q.y+=(k?4:-4)*t;return q;
 },{ao:(u,t)=>.65-.644*Math.pow(t,.22)});
}
for(let s of [-1,1]){
 for(const a of [.18,.47,.79,1.12,1.37,1.58]){
  bolt(head,visor.line(s*a,2),radial(s*a,.14),2.27);
  bolt(head,bevor.line(s*a,7),radial(s*a),2.26,lip);
 }
 for(const a of [.29,.7,1.23])bolt(head,bevor.line(s*a,1),radial(s*a),2.07,lip);
 for(const a of [.55,.91,1.32])bolt(head,visor.line(s*a,5),radial(s*a,.43),2.48);
 // The forged brow has the outline of a broken wing, echoing the neck plates.
 function eyebrow(a,n,off=0){
  const k=Math.floor(n),f=n-k;
  return lerp(visor.line(a*s,k),visor.line(a*s,min(k+1,6)),f).addScaledVector(radial(s*a,.2),off);
 }
 let contour=[[.015,5.95],[.22,4.82],[.50,4.58],[.72,4.93],[.68,4.51],[.92,4.7],[1.13,5.86],[1.1,5.19],[1.34,5.68],[1.49,4.17],[1.41,3.52],[1.19,3.69],[.92,3.28],[.79,3.64],[.58,3.32],[.31,3.4],[.2,3.07],[.018,2.1]];
 const strip=new T.CatmullRomCurve3(contour.map(([a,j])=>eyebrow(a,j,2.4)),true,'catmullrom',.21);
 const fr=strip.getPoints(52);
 cord(head,steel,fr,1.63,6);
 cord(head,lip,fr.slice(1,25),t=>.31+.46*sin(PI*t));
 path(head,bright,[[.13,3.41],[.38,4.26],[.71,4.06],[1.03,4.52],[1.35,5.02]].map(([a,b])=>eyebrow(a,b,1.25)),t=>1.21+1.64*sin(PI*t),6,20);
 // Hinge plates and the side-blades beneath them.
 function at(x,y,z){return v(s*x,y,z)}
 const cheek=[[98,65,41],[103,75,3],[99,58,-26],[95,25,-42],[92,-12,-30],[86,-35,-16],[77,-45,10],[85,-19,13],[94,0,42],[99,21,28]];
 relief(head,blue,cheek.map(q=>at(...q)),at(111,35,3),v(s),1.48,bright,1.21);
 path(head,steel,[[107,68,6],[110,40,-2],[103,16,-14],[94,-10,-13],[81,-38,3]].map(q=>at(...q)),u=>1+3*sin(PI*u),7,12);
 const hinge=at(106,63,12);
 bolt(head,hinge,v(s),11.41,steel,1);
 bolt(head,hinge.clone().add(v(8*s)),v(s),5.41,lip,1);
 bolt(head,hinge.clone().add(v(12*s)),v(s),2.71,blue);
 for(let [x,y,z] of [[103,31,34],[100,13,-24],[94,-8,-11],[85,-23,10]])bolt(head,at(x,y,z),v(s),2.68);
}
// A lancet at the centre projects above the brow, separate from the crown comb.
for(const s of [-1,1]){
 profile(head,bright,(t,[y,z,w,d])=>v(s*w*t,y-4*t,z-d*t),[
 [27,145,1,0],[44,143,6,9],[77,135,13,16],[101,135,12,18],[118,136,6,11],[132,136,.12,.1]
 ],10);
 path(head,lip,[[s*6,40,134],[s*13,73,118],[s*11,97,118],[s*5,115,125],[0,132,136]],1.25,5,14);
}
path(head,lip,[[0,28,145],[0,44,143],[0,77,135],[0,101,135],[0,132,136]],1.54);



// Underlapping cheeks and the returned top lip of the visor.
const nape=loft(head,blue,[[-70,58,77,-7,0,0,.63],[-58,67,92,-8],[-36,80,98,-6],[-12,87,101,-6],[24,93,104,-4],[58,90,100,-5]],
 {n:50,start:1.04,end:tau-1.04,low:1.5,edge:bright,edit:(p,a,j,t)=>{p.y+=19*sq(sin(a))*(1-t); return p}});
grid(head,blue,72,5,(u,t)=>{
 const a=mix(-visorSpan,visorSpan,u),p=visor.high(a);
 p.addScaledVector(radial(a,.2),-55*t); p.y-=18*t;
 return p;
},{ao:(u,t)=>.73-.53*t});
for(const s of [-1,1]){
 const e=[
  v(88*s,-23,27),v(85*s,-39,-9),v(73*s,-45,-27),v(86*s,-25,-31),
  v(94*s,15,-39),v(91*s,49,-17),v(101*s,61,9),v(94*s,12,23)];
 relief(head,steel,e,v(94*s,-14,5),v(s),1.1,bright,.75);
 cord(head,steel,sample(u=>bowl.line(s*mix(.24,1.96,u),7),24),t=>.51+1.31*sin(PI*t));
 for(let j=0;j<3;j++){
  const a=s*(.76+j*.096),q=bevor.line(a,4);
  bolt(head,q,radial(a),1.69,blue);
 }
}


// Alternating rows of inclined interlocking rings, cut to the visible opening.
// Geometry is kept indexed in the sleeve batch, even in the close-up.
function chain(g,rows,fn,start=-PI,end=PI,n=45,rx=5.32,ry=5.13){
 for(let j=0;j<rows;j++){
  const t=(j+.5)/rows;
  for(let i=0;i<n;i++){
   const a=mix(start,end,(i+.16+.5*(j%2))/n);
   const p=fn(a,t),du=fn(a+.005,t).sub(fn(a-.005,t)).normalize(),dy=fn(a,t+.005).sub(fn(a,t-.005)).normalize(),
     z=v().crossVectors(du,dy).normalize();
   const incline=(j%2?1:-1)*(.51+.12*sin(2.51*j+3.16*i));
   p.y+=.62*sin(6.7*i+2.6*j)+.21*cos(17*i+j);p.addScaledVector(z,.42*cos(2.137*i-j*1.1));
   dy.applyAxisAngle(du,incline);
   grid(g,mail,4,9,(q,u)=>{
    const ax=cos(u*tau),ay=sin(u*tau),out=1.13*cos(q*tau);
    return p.clone().addScaledVector(du,(rx+out)*ax).addScaledVector(dy,(ry+out)*ay)
      .addScaledVector(z,1.13*sin(q*tau)+.39*sin(2*tau*u));
   },{wrap:true,ao:(_,t)=>.56+.42*sin(t*PI)});
  }
 }
}
const neck=group(body,'Coif');
const coif=(a,t)=>{
 const rad=79+16*pow(1-t,2)-15*smooth((t-.615)*3);
 return v(sin(a)*rad,1544+182*t,18*t+(rad+.9)*cos(a));
};
grid(neck,lining,48,8,(u,t)=>coif(u*tau,t).addScaledVector(radial(u*tau),-2.7),wrap);
chain(neck,17,(a,t)=>coif(a,.246+.691*t),-PI,PI,49);
loft(neck,blue,[[1501,156,158],[1532,127,127],[1565,105,107,9],[1587,100,103,10],[1590,104,106,10]],{high:2.6});
loft(body,lining,[[957,157,122],[1100,145,111],[1210,156,119],[1330,180,128],[1455,214,129,-6],[1502,211,118,-4],[1548,130,103,-4],[1574,81,75]],{n:48});
const chest=loft(body,steel,[
 [1176,150,112,0,14,-34,.49],[1214,155,116,-1,18,-41,.73],[1265,167,122,-1,22,-40],
 [1317,186,133,-2,25,-35],[1360,201,142,-1,29,-23],[1394,208,147,-2,31,-13],
 [1422,211,148,-3,31,-5],[1457,207,144,-5,30,-2],[1496,191,133,-9,24,-15],
 [1520,173,116,-9,15,-26],[1540,152,108,-9,12,-32],[1555,100,92,-7,4,-43]
],{n:84,high:3.26,edit:(p,a,j,t)=>{
  const f=front(a),w=smooth((j-7)*.32);
  p.y+=23*sq(sin(a))*w;
  const flute=(gauss((abs(a)-(.13+.64*t))*31)+.75*gauss((abs(a)-(.19+.91*t))*35))*3.6;
  return p.addScaledVector(radial(a),flute*sin(t*PI));
 }});
cord(body,bright,chest.seam(0),t=>2.73-1.6*t,7);
for(let s of [-1,1]){
 // Shallow chased flutes on each side of the breast.
 for(let k=0;k<4;k++){
  let points=[];
  for(let j=1;j<=9-k;j++){
   const f=(j-1)/8;
   let a=s*(.098+k*.15+f*(.93+k*.041));
   points.push(chest.line(a,j));
  }
  path(body,k%2?steel:bright,points,t=>.5+(k%2?1.9:2.8)*pow(sin(PI*t),.7),6,21);
 }
 for(let a of [.13,.36,.91,1.33])bolt(body,chest.line(s*a,9),radial(s*a,.65),3.18);
}
// Plackart, waist defence, and skirt flaring over the thigh hinges.
for(let k=0;k<3;k++){
 const Y=1021+58*k,R=196-16*k,Z=153-10.5*k;
 const skirt=loft(k===0?hips:body,k===1?steel:blue,[
  [Y,R+5,Z+3,0,14,-31],[Y+7,R+3,Z+3,0,14,-33],[Y+23,R-2,Z-3,0,12,-31,.9],
  [Y+59,R-12,Z-10,0,11,-27,.67],[Y+87,R-18,Z-13,0,10,-22,.48]
 ],{n:64,low:2.55,edge:k===0?bright:lip,studs:[-1.57,-1.23,-.83,-.25,.25,.83,1.23,1.57,2.1,-2.1],radius:3.22,
 edit:(p,a,j,t)=>{p.y+=12*pow(abs(sin(a)),5)-10*pow(front(a),19);return p}});
}
const plackart=loft(body,bright,[
 [1124,164,132,0,23,-25],[1130,162,129,0,23,-28],[1149,158,124,0,23,-32],
 [1190,161,124,0,24,-15],[1220,169,126,0,26,10],[1234,172,129,0,29,60],
 [1243,174,132,0,32,89],[1248,175,134,0,34,91]
],{n:80,low:2,high:2.9,edit:(p,a,j,t)=>{
 const x=abs(a),h=1-smooth(x/.89),side=1-front(a);
 if(j>=4){
  p.y=mix(p.y,1240-49*side+gauss(x*5)*76+pow(front(a),5)*29-(j===6?8:0),smooth((j-4)*.5));
  p.z+=h*max(0,p.y-1240)*.087;
 }
 return p;
}});
for(let s of [-1,1]){
 for(let a of [.127,.46,.91,1.22,1.55])bolt(body,plackart.line(s*a,6),radial(s*a),3.02,lip);
 path(body,steel,[plackart.line(.04*s,1),plackart.line(.27*s,3),plackart.line(.621*s,5),plackart.line(1.09*s,6)],t=>.65+1.5*sin(PI*t),6,18);
}
cord(body,lip,plackart.seam(0),1.48);
const underbelt=belt(hips,1094,184,158,0,44,-.07,0,-13);
const mainbelt=belt(hips,1052,197,164,0,32,.39,55,-12,(p,a)=>p.addScaledVector(radial(a),5*pow(front(a),6)-9*smooth((-cos(a)-.36)*2.2)));
for(let i=0;i<5;i++){
 const a=-1.52+.58*i,p=lerp(mainbelt.low(a),mainbelt.high(a),.5).addScaledVector(radial(a),4);
 if(abs(a-.39)<.28)continue;
 bolt(hips,p,radial(a),4.61,old,1);
}
function ribbon(g,m,mid,width,vec,n,edge=binding,thick=1.25){
 const row=u=>{
   const dx=typeof vec==='function'?vec(u):vec;
   return [mid(u),dx.clone().normalize().multiplyScalar(.5*(typeof width==='function'?width(u):width))];
 };
 function strip(u,t){let [p,d]=row(t);return p.addScaledVector(d,2*u-1)}
 grid(g,m,6,n,strip,{ao:(u,t)=>.74+.26*sin(PI*u)});
 if(edge)for(let f of [0,1])cord(g,edge,sample(u=>strip(f,u),n),thick);
 return strip;
}
function strap(g,pts,w,vec,n=24,m=leather,edge=binding,thick=1.34){
 const curve=new T.CatmullRomCurve3(pts.map(q=>Array.isArray(q)?v(...q):q));
 return ribbon(g,m,u=>curve.getPoint(u),w,vec,n,edge,thick);
}
// A diagonal baldric disappears beneath the scarf. Two worn ends drop from the cinch.
const sling=strap(body,[
 [-185,1051,38],[-164,1121,71],[-148,1154,91],[-117,1191,112],[-66,1244,138],[-17,1302,173],
 [26,1351,176],[78,1413,144],[117,1468,116],[151,1523,74],[160,1550,14],[143,1537,-79],[101,1462,-127]
 ],34,u=>v(.77,-.65,.3-.88*u));
buckle(body,sling(.5,.584).add(v(1,1,6)),44,54,v(.77,-.64,-.09),v(.64,.77,-.08),3.19,lip);
for(let i=0;i<8;i++){
 const t=.221+i*.043,p=sling(.5,t).add(v(0,0,1.7));
 bolt(body,p,v(0,0,1),2.88,i===0||i===7?old:blue);
}
for(let s of [-1,1]){
 const z=s===1?182:175;
 const end=strap(hips,[[-27,1068,174],[-20+s*21,1028,z],[-11+s*44,979,z+3],[s*41,925,z-4],[s*48,865,z-2],[s*53,842+s*26,z+7]],
                      t=>24*(1-.79*smooth((t-.92)/.08)),t=>v(1,-s*.07,-.11+.53*sin(t*5+s)));
 for(let j=0;j<3;j++)bolt(hips,end(.5,.58+.131*j).add(v(0,0,1.7)),v(0,0,1),2.12,j===2?old:blue);
 path(hips,old,[end(0,.84),end(.5,.85),end(1,.84)],1.9);
}
loft(hips,lining,[[851,140,110,0,8,-27],[914,184,128,0,11,-29],[966,187,140,0,13,-15],[1032,173,123],[1080,152,111]],{
 n:56,edit:(p,a,j,t)=>{p.y+=44*sq(sin(a))*(1-t); return p.addScaledVector(radial(a),3.6*sin(14*a+t*3))}
});


// Hammering is applied in joint space so that rivets, folded hems and the plate
// below them displace together. The scars have a dark furrow and a raised bright lip.
function hammer(g,m,b){
 const main=(m===steel||m===bright||m===blue);
 if(main){
  const A=v(),B=v(),C=v(),D=v(),normal=v();
  const noise=()=>rng()-.5;
  for(let i=0;i<b.i.length;i+=3){
   A.fromArray(b.p,b.i[i]*3).multiplyScalar(1000);
   B.fromArray(b.p,b.i[i+1]*3).multiplyScalar(1000).sub(A);
   C.fromArray(b.p,b.i[i+2]*3).multiplyScalar(1000).sub(A);
   normal.crossVectors(B,C);
   const area=.5*normal.length();
   if(area<15)continue;
   normal.normalize();
   const scars=area*(g===head?.00475:.00112);
   let count=Math.floor(scars+rng());
   if(!count)continue;
   for(let j=0;j<count;j++){
    const u=rng(),h=rng(),p=A.clone().addScaledVector(B,min(u,h)).addScaledVector(C,1-max(u,h));
    const theta=rng()*tau,len=min(1.86*sqrt(area),2.1+pow(rng(),1.96)*10.5);
    D.set(cos(theta),sin(theta),noise()*1.7);
    D.addScaledVector(normal,-normal.dot(D)).normalize();
    const N=v().crossVectors(normal,D);
    const wide=.49+1.22*rng(),n=1+Math.floor(pow(rng(),3)*2.65);
    for(let k=0;k<n;k++){
     const thickness=wide*(k?.32:.84),dent=.14+.36*rng(),L=k?len*(.38+.473*rng()):len;
     const pp=p.clone().addScaledVector(N,k*(.82+.9*rng())).addScaledVector(D,k*3.2*noise());
     const offsets=[0,noise()*.3,noise()*.38,noise()*.38,noise()*.46],w=[.03,.78,1,.54,.035];
     grid(g,lip,4,3,(u,t,i,j)=>pp.clone().addScaledVector(D,(u-.5)*L)
      .addScaledVector(N,(t-.5)*thickness*w[i]+offsets[i]).addScaledVector(normal,[.01,dent,.04,-.11][j]-.073*sq((u-.5)*L)),
     {ao:(u,t,i,j)=>[.49,.89,.16,.1][j]});
    }
   }
  }
 }
 if(!main&&m!==lip&&m!==silver&&m!==old)return;
 for(let i=0;i<b.p.length;i+=3){
   let x=b.p[i]*1000,y=b.p[i+1]*1000,z=b.p[i+2]*1000;
   let a=sin(.121*x+.045*y)*cos(.147*z-.044*x),f=cos(.204*x-.21*y)*sin(.167*y+.214*z),
    d=sin(.052*y+.083*x+.038*z),z1=sin(.32*z+.42*x)*cos(.18*y-.42*x);
   b.p[i]+=.00048*a+.00029*f+.00062*d;
   b.p[i+1]+=.00041*f+.00034*d+.000085*z1;
   b.p[i+2]+=.000037*z1+.00065*a-.00035*d-.00031*f;
   if(main){
    let c=.78+.15*f+.13*a+.08*z1;
    b.c[i]*=c;b.c[i+1]*=c;b.c[i+2]*=c;
   }
 }
}


// Arm articulation. The pauldrons have their own pivots so the upper arm can
// slide underneath the overlapping lames when the sword is lifted.
const arms={};
for(const s of [-1,1]){
 const tag=s<0?'R':'L';
 const arm=group(body,'Rerebrace.'+tag,225*s,1489,0);
 const elbow=group(arm,'Couter.'+tag,0,-328,0),lower=group(elbow,'Vambrace.'+tag);
 const shoulder=group(body,'Pauldron.'+tag,225*s,1489,0);
 const hand=group(lower,'Gauntlet.'+tag,0,-282,0);
 arms[s]={arm,elbow,lower,hand,shoulder};
 const breast=loft(shoulder,bright,[
 [-35,122,137,0,0,0,.91],[-30,122,137],[ -19,122,136],[-3,122,134],
 [16,120,128],[34,114,121],[52,104,111],[71,88,97],[87,67,78],[99,45,57],[106,27,34],[109,13,16],[110,.1,.1]
 ],{n:72,low:3.26,edit:(p,a,j,t)=>{
  const lat=s*sin(a),cut=pow(max(0,lat),4);
  const scallop=53*cut-26*pow(abs(cos(a)),6)+9*lat;
  p.y+=scallop*pow(1-t,1.53)-12*lat*sin(PI*t);
  p.x+=s*(7-25*t);
  p.z*=1-.15*max(0,-lat);
  return p;
 }});
 around(shoulder,steel,a=>breast.line(a,1),2,-PI,PI,72);
 for(let k=0;k<22;k++){
   let a=tau*k/22;
   bolt(shoulder,breast.line(a,2),radial(a,.2),k%3?3.13:3.7,silver,k%3===0);
 }
 const seam=[];
 for(let j=1;j<=11;j++)seam.push(breast.line(s*(1.55-.08*sin(j*.47)),j));
 cord(shoulder,steel,seam,t=>2.16*sin(t*PI)+.9);
 for(let d of [-1,1]){
  const outline=[];
  for(let j=2;j<=9;j++){
   const a=s*PI*.5+d*(.86+.024*j);
   outline.push(breast.line(a,j));
   if(j===4||j===7)bolt(shoulder,breast.line(a,j),radial(a,j/6),2.69);
  }
  path(shoulder,steel,outline,t=>.5+1.9*sin(PI*t),6,17);
 }
 loft(arm,lining,[[-359,44,47],[-306,53,56],[-255,59,61],[-210,69,69],[-156,75,74],[-76,82,86],[-38,88,87],[2,87,84],[52,72,70],[80,46,43],[85,.1,.1]],
 {n:40,edit:(p,a,j,t)=>p.addScaledVector(radial(a),1.8*cos(9*a+5*t))});
 chain(arm,27,(a,t)=>{
  const arr=[[-279,59],[-250,63],[-210,72],[-143,80],[-70,89],[-32,92]];
  let k=Math.floor(t*5);k=max(0,min(4,k));
  let r=mix(arr[k][1],arr[k+1][1],5*t-k),Y=mix(arr[k][0],arr[k+1][0],5*t-k);
  return v(sin(a)*r,Y,cos(a)*(r+2));
 },s>0?PI-.84:-.84,s>0?tau+.47:PI+.47,34);
 // Four shoulder lames, cut back around the armpit.
 for(let j=0;j<4;j++){
  const y=-142+j*36,r=83+j*7.1,z=r+6;
  const aa=s*PI/2,range=1.44+.025*j;
  const p=loft(arm,j%2?steel:bright,[
   [y,r+6,z+5],[y+5,r+5,z+4],[y+12,r+3,z+2],[y+29,r+1,z,.2,0,0,.81],[y+43,r-7,z-7,0,0,0,.42]
  ],{n:34,start:aa-range,end:aa+range,low:2.33,sides:1.55,edge:lip,
  edit:(p,a,k,t)=>{p.x+=s*(6+1.37*j-sq(t)*2*j);p.y+=10*pow(cos(a-aa),2)+3*t;return p;}});
  around(arm,blue,a=>p.line(a,1),.93,aa-range,aa+range,28,5);
  for(let u of [-.93,-.6,0,.6,.93])bolt(arm,p.line(aa+range*u,2),radial(aa+range*u,.06),2.87);
 }
 const aa=s*PI/2;
 const upper=loft(arm,steel,[
  [-314,62,64],[-292,64,69],[-261,64,69],[-222,70,72],[-184,77,78],[-156,78,79,0,0,0,.65],[-91,81,83,0,0,0,.37]
 ],{start:aa-1.11,end:aa+1.11,n:26,sides:1.79,edge:bright,
 edit:(p,a,k,t)=>{const u=(a-aa)/1.11;p.y+=12*sq(u)*(1-t);p.x+=s*(1+7*pow(max(0,1-abs(u)),3));return p}});
 for(const d of [-1,1]){
  for(let j of [1,3,4]){
   let a=aa+.99*d;bolt(arm,upper.line(a,j),radial(a),2.32);
  }
  cord(arm,bright,upper.seam(aa+.68*d),t=>.94*sin(PI*t)+.47);
 }
 cord(arm,bright,upper.seam(aa),1.65);
 // The elbow fan spans the joint in a separate pivot.
 loft(elbow,lining,[[-69,47,45],[-35,58,56],[1,62,61],[35,54,55],[64,48,44]],{n:36});
 loft(elbow,steel,[[-48,55,54],[-26,59,61],[7,65,66],[30,61,65],[52,60,62]],{n:34,low:1.64,high:1.53});
 const fan=loft(elbow,blue,[
  [-67,66,74],[-58,66,71],[-42,65,68],[-24,70,74],[-8,74,78],[12,76,80],[31,73,78],
  [48,72,78],[57,74,82]
 ],{start:aa-1.69,end:aa+1.91,n:42,low:2.41,high:2.63,sides:1.47,
 edit:(p,a,j,t)=>{
  let lat=cos(a-aa),x=abs(a-aa);
  p.y+=18*(2*t-1)*(pow(max(0,lat),3)-.47*sin(4*x))+.21*p.z*(t-.5);
  p.x+=s*(6+4*lat);
  p.z-=6;return p;
 }});
 for(let j of [2,6])around(elbow,bright,a=>fan.line(a,j),1.72,aa-1.67,aa+1.89,30);
 const at=(x,y,z)=>v(x*s,y,z);
 const shield=[[78,52,-12],[80,59,-42],[67,34,-55],[39,16,-75],[64,-14,-65],[76,-48,-38],[78,-61,-19],[78,-41,18],[63,-27,46],[48,-1,64],[59,22,54],[66,51,38]].map(q=>at(...q));
 const punch=at(108,-7,-24);
 relief(elbow,bright,shield,punch,v(s),2.62,lip,2.1);
 for(let i of [1,3,6,9,11])cord(elbow,steel,[shield[i],punch],t=>1.3+1.6*sin(t*PI),6);
 path(elbow,lip,[shield[1],punch,shield[6]],1.37);
 for(let i of [2,7,10])bolt(elbow,lerp(shield[i],punch,.24),v(s),3.29);
 const elbowBand=belt(lower,-69,64,67,2,23,-s*.34,s*8,-6);
 const bracer=loft(lower,steel,[
  [-274,44,47,0,1],[-256,45,46,0,2],[-231,44,45,0,4],[-202,48,49,0,5],[-162,56,55,0,6],
  [-118,61,62,0,7],[-78,63,64,0,8],[-43,66,67,0,6],[-24,65,67,0,4],[-19,64,65,0,3]
 ],{n:48,low:2.12,high:2.34,edit:(p,a,j,t)=>{
   p.y+=t*t*(11*sin(3*a)+8*cos(4*a))-16*(1-t)*sq(cos(a));
   return p.addScaledVector(radial(a),7*pow(max(0,1-abs(a-aa)),3)*sin(PI*t));
 }});
 for(let a of [-1.57,-.72,0,.72,1.57,2.76])cord(lower,abs(a)===.72?blue:bright,bracer.seam(a),t=>.89+1.36*sin(PI*t));
 for(let d of [-1,1])for(let j of [2,4,6,7]){
  let a=aa+d*.67;bolt(lower,bracer.line(a,j),radial(a),2.54);
 }
 const lappet=loft(lower,bright,[
  [-279,51,54],[-267,50,53],[-248,49,53],[-232,49,53]
 ],{n:42,low:1.47,high:2.01,edit:(p,a,j,t)=>{
   p.y+=5*sin(3*a)+5*cos(4*a)-5*pow(front(a),4);
   return p;},studs:[-1.44,-.57,.57,1.44],radius:2.23});
 const vambraceLip=loft(lower,blue,[
  [-55,65,70],[-48,67,69],[-29,68,72],[-15,70,73]
 ],{n:44,high:1.6,low:2.14,edit:(p,a,j,t)=>{p.y+=9*cos(3*a)+7*cos(2*a);return p;}});
 // Palm plates and overlapping flanges at the knuckles.
 loft(hand,lining,[[-95,4,36,1],[-79,29,48,0],[-65,36,52,-1],[-32,41,49,0],[-12,39,42],[19,36,39],[39,29,30]],{n:36});
 loft(hand,blue,[[-41,42,51],[-24,44,49],[-2,42,46],[12,42,41],[19,37,35],[27,30,31]],{n:36,low:1.55,high:1.23});
 const palm=loft(hand,steel,[
  [-78,42,53],[-69,44,55],[-52,44,57],[-33,45,55],[-15,45,51],[-8,45,51]
 ],{start:aa-1.48,end:aa+1.48,n:32,low:1.93,high:2.2,sides:1.3,edit:(p,a,j,t)=>{
  let u=(a-aa)/1.48;
  p.y+=8*sq(u)+5*t*sq(u)-7*t*pow(max(0,1-abs(u)),3)+5*cos(4*PI*u)*(1-t);
  p.x+=s*(5+4*pow(cos(u*1.52),2));return p;
 }});
 for(let d of [-.73,-.37,0,.37,.73]){
  const seam=[];for(let k=0;k<5;k++)seam.push(palm.line(aa+d*(1-.09*k),k));
  cord(hand,bright,seam,t=>1.02+1.62*sin(PI*t));
 }
 for(let d of [-1.21,-.44,.44,1.21]){
  bolt(hand,palm.line(aa+d,1),radial(aa+d),2.61);
  bolt(hand,palm.line(aa+d,4),radial(aa+d),2.42);
 }
 // Fingers follow concentric arcs around a 42 mm haft. Three independent
 // articulated shells follow each finger over the dark leather glove.
 for(let i=0;i<4;i++){
   const z=37-i*24.4,R=34-i*.68,cy=-77+i*.92;
   const f=1;
   const end=2.78*f-.056*i;
   const finger=(a,q,p,zInc=0)=>v(s*cos(a)*(R+p*cos(q)),cy-sin(a)*(R+p*cos(q)),z+zInc+p*sin(q));
   grid(hand,lining,12,16,(u,t)=>finger(mix(-.51,end+.26,t),tau*u,(11.43-i*.35)*(1-.88*smooth((t-.92)/.08))*(.36+.64*smooth(t/.11))),wrap);
   for(let j=0;j<3;j++){
    const a=mix(-.27,end,j/3),b=mix(-.27,end,(j+1)/3)+.043;
    const fn=(u,t)=>{
     const q=mix(-1.84,1.84,u);
     return finger(mix(a,b,t),q,((14-i*.4)*(1-.086*t)+(1.56-.25*j)*sin(PI*t))*(j?1:.5+.5*smooth(t/.29)));
    };
    grid(hand,j===1?steel:bright,10,5,fn);
    cord(hand,lip,sample(u=>fn(u,.98),9),.94,5);
    for(let d of [.097,.903])bolt(hand,fn(d,.49),v(s*.4,-.33,2*d-1),1.63);
   }
 }
 const thumb=[[ -23,-22,27],[-31,-39,45],[-38,-57,45],[-39,-75,38],[-36,-89,24],[-31,-99,12]].map(q=>at(...q));
 path(hand,leather,thumb,t=>16-4*t,9,16);
 path(hand,steel,thumb.slice(0,4),t=>17.4-1.9*t,9,12);
 path(hand,bright,thumb.slice(3),t=>16.1-2.7*t,9,9);
 for(let j of [1,3,4])bolt(hand,thumb[j].clone().add(v(-s*15,0,5)),v(-s,0,.26),2.38);
}
const swordGrip=group(arms[-1].hand,'swordGrip',0,-79,1);
const gunGrip=group(hips,'gunGrip',245,944,-25);
gunGrip.rotation.set(1.751,0,0);


// Leg axes run from the centre of one joint to the next. The feet are independent,
// preserving a full sole contact when the guard shifts into a deeper stance.
const legs={};
const down=v(0,-1), up=v(0,1);
function aimDown(g,axis,yaw=0){
 g.quaternion.setFromUnitVectors(down,axis.clone().normalize());
 g.rotateY(yaw);
}
for(let s of [-1,1]){
 const tag=s<0?'R':'L';
 const H=v(105*s,958,9*s),K=v(170*s,543,78+49*s),A=v(219*s,106,108*s-7);
 const thigh=group(root,'Cuisses.'+tag,...H.toArray());
 const knee=group(root,'Poleyn.'+tag,...K.toArray());
 const shin=group(root,'Greaves.'+tag,...K.toArray());
 const foot=group(root,'Sabatons.'+tag,A.x,0,A.z);
 aimDown(thigh,K.clone().sub(H),.181*s);aimDown(shin,A.clone().sub(K),.246*s);
 knee.rotation.set(-.018+.031*s,.243*s,.084*s);
 foot.rotation.y=s<0?-.491:.243;
 legs[s]={H,K,A,thigh,knee,shin,foot};
 // Cloth visible behind the thigh tassets; the crease wavelength gets shorter
 // toward the crook of the knee.
 const quilt=loft(thigh,soot,Array.from({length:24},(_,j)=>{
  const t=j/23,r=67+25*t+7*gauss((t-.58)*3);
  return [-441+510*t,r,r+9,-2+5*t,0,0,.62+.24*t];
 }),{n:48,edit:(p,a,j,t)=>{
  let w=2.91*sin(57*t+3.1*cos(2*a)+1.2*sin(3*a))*(1-sq(t))+
        2.71*sin(13*a+5*t)+2.4*sin(8*a-9*t);
  return p.addScaledVector(radial(a),w);
 }});
 for(let k=0;k<4;k++){
   let Y=-325+75*k,r=83+5.7*k,az=.27*s,span=1.98+.07*k;
   const overlap=loft(thigh,k===0?blue:steel,[
    [Y,r+7,r+15,2,6,-18],[Y+7,r+6,r+14,2,5,-18],
    [Y+23,r+4,r+12,1,7,-17],[Y+69,r+3,r+10,.5,9,-14],
    [Y+92,r,r+9,0,9,-9,.73],[Y+114,r-2,r+8,0,8,-9,.49]
   ],{n:40,start:az-span,end:az+span,low:2.08,sides:1.75,edge:k%2?lip:bright,
   edit:(p,a,j,t)=>{
     const x=abs((a-az)/span),side=max(0,s*sin(a)),crest=pow(side,5);
     p.y+=10*sq(x)+9*sin(a*s*5+.41*k)-19*crest*(1-t)-.082*p.x*s;
     return p.addScaledVector(radial(a),3*crest);
   }});
   for(let a of [-1.17,-.55,.18,.72,1.3,1.86]){
    bolt(thigh,overlap.line(a*s,2),radial(a*s),2.93,lip);
   }
   for(let a of [.04,.94*s,1.57*s])cord(thigh,bright,overlap.seam(a),t=>.48+1.14*sin(PI*t));
 }
 const brace=belt(thigh,-192,100,113,1,22,1.072*s,14*s,-8,(p,a)=>p.addScaledVector(radial(a),-9*smooth((-cos(a)-.37)*2.8)+6*pow(front(a),8)+4*max(0,s*sin(a))));
 for(let d of [-1,1]){
   const az=d*s*.78+.76*s;
   const q=loft(thigh,blue,[[-151,110,119,1,5],[-138,110,119,1,5],[-22,116,123,1,6],[-8,114,124,1,5],[29,112,120,2,5]],
    {n:12,start:az-.286,end:az+.286,sides:1.32,low:1.6,
    edit:(p,a,j,t)=>{p.y+=(25*abs(a-az)/.286-15)*(1-t);return p}});
   for(let a of [az-.21,az+.21])bolt(thigh,q.line(a,2),radial(a),3.12);
   cord(thigh,bright,q.seam(az),1.27);
 }
 // Leg harness joining the belt and outer buckle.
 const drop=strap(thigh,[[s*65,74,78],[s*82,13,91],[s*99,-75,69],[s*102,-140,41],[s*95,-202,32],[s*91,-224,36]],22,u=>v(.61-.5*u,0,-s*.81));
 for(let d of [.28,.5,.75,.93])bolt(thigh,drop(.5,d),v(s,.03,.49),2.7,d===.28?old:lip);
 const lowerStrap=belt(thigh,-321,88,98,0,23,1.21*s,-4*s,21,(p,a)=>p.addScaledVector(radial(a),-11*smooth((-cos(a)-.29)*2.4)+7*pow(front(a),8)+4*max(0,s*sin(a))));
 // Poleyn. The central crease folds round a deeply dished point. The inner
 // wing is left short, so it clears the opposite leg.
 loft(knee,lining,[[-98,59,57],[-55,66,63],[-16,73,71],[15,75,71],[60,68,67],[98,63,61]],{n:36});
 const base=loft(knee,blue,[
  [-79,70,72,1,8,-6],[-55,74,76,1,11,-4],[-14,77,80,2,8],[15,78,79,1,9],[64,75,76],[94,72,74]
 ],{n:42,low:1.56,high:1.51});
 for(let k of [-1,1]){
  const y=k*67;
  const collar=loft(knee,k>0?steel:bright,[
   [y-34,81,86,0,11,-18],[y-25,82,86,1,11,-18],[y,80,83,1,13,-13],
   [y+20,81,82,0,11,-9],[y+32,83,87,0,13,-8]
  ],{n:38,start:-1.68,end:1.68,low:2.1,high:1.84,sides:1.26,
  edit:(p,a,j,t)=>{
   p.y+=14*sin(a)*s-14*pow(abs(sin(a)),4)+11*pow(cos(2*a),2);
   return p;
  }});
  for(let a of [-1.28,-.38,.38,1.28])bolt(knee,collar.line(a,k>0?3:1),radial(a),2.87);
 }
 const shell=loft(knee,steel,[
  [-49,75,81,1,11,-42],[-41,77,84,1,13,-38],[-27,81,90,1,15,-26],
  [-3,85,91,2,22,-4],[23,85,90,2,18,-8],[47,82,85,1,15,-4],
  [63,78,83,1,12,-7],[69,78,86,1,15,-10]
 ],{n:46,start:-1.77,end:1.77,low:2.42,high:2.45,sides:1.31,
 edit:(p,a,j,t)=>{p.y+=12*pow(abs(sin(a*2)),4)*t+4*sin(4*a);return p}});
 for(let a of [-1.34,-.51,.51,1.34])bolt(knee,shell.line(a,6),radial(a),3.53,lip);
 cord(knee,lip,shell.seam(0),1.75);
 for(let d of [-1,1]){
  let corners=[shell.line(d*1.14,6),shell.line(d*.72,5),shell.line(d*.31,4),shell.line(0,3),
               shell.line(d*.47,2),shell.line(d*.86,1)];
  path(knee,bright,corners,t=>.84+1.96*sin(PI*t),6,17);
 }
 let at=(x,y,z)=>v(s*x,y,z);
 const fan=[[66,61,44],[83,49,27],[93,67,-5],[85,39,-24],[67,25,-56],[71,-10,-44],[78,-36,-20],[79,-61,18],[72,-31,39],[50,3,68]].map(a=>at(...a)),
    apex=at(108,5,24);
 relief(knee,bright,fan,apex,v(s),2,lip,2.1);
 for(let i of [2,4,7,9])cord(knee,steel,[fan[i],apex],1.78);
 bolt(knee,apex,v(s),4.3,lip,1);
 // Shin armour follows the calf in profile rather than a straight cone.
 const calf=loft(shin,steel,[
  [-446,51,60,-2,7,-21],[-427,49,56,-2,7,-18],[-402,47,54,-3,8,-15],
  [-361,48,54,-3,9,-11],[-317,51,58,-4,10,-7],[-268,56,63,-7,11,-4],
  [-226,64,71,-9,12,-2],[-190,71,77,-10,13,-2],[-159,74,80,-10,14,-4],
  [-126,73,77,-6,9,-4],[-98,69,71,-4,8,-6],[-63,65,66,-2,6,-11],[-28,64,65,-2,6,-8]
 ],{n:48,low:2.26,high:1.72,edit:(p,a,j,t)=>{
  const x=gauss((t-.63)*5);
  p.x+=s*x*3.1;
  p.addScaledVector(radial(a),3.35*gauss((abs(a)-.86)*8)*sin(t*PI));return p;
 }});
 for(let d of [-1,1]){
  const spall=loft(shin,blue,[
    [-174,75,81,-10,14,-6],[-162,75,81,-9,14,-4],[-130,74,78,-6,13,-8],[-102,71,75,-4,11,-11],[-64,69,77,-2,8,-9]
  ],{n:24,start:d*1.5-1.11,end:d*1.5+1.11,sides:1.62,low:1.34,
  edit:(p,a,j,t)=>{p.y+=25*sq((a-d*1.5)/1.11);return p}});
  for(let a of [.81,1.56,2.45])cord(shin,a>1.3?blue:bright,calf.seam(d*a),a<1?1.38:1.18);
  for(let j of [1,3,6,9,10])bolt(shin,calf.line(d*.91,j),radial(d*.91),2.62);
 }
 cord(shin,bright,calf.seam(0),1.96);
 const cap=loft(shin,bright,[
  [-121,75,82,-4,12,-31],[-102,74,81,-3,11,-29],[-92,72,80,-4,12,-18],
  [-61,72,79,0,9,-14],[-29,66,71,0,9,-11]
 ],{n:40,start:-1.92,end:1.92,sides:1.42,low:2.71});
 const lowerbelt=belt(shin,-172,78,83,-10,26,1.58*s,-6*s,5,(p,a)=>p.addScaledVector(radial(a),12*pow(front(a),9)));
 const calfBand=belt(shin,-384,51,58,-2,24,1.69*s,2*s,6,(p,a)=>p.addScaledVector(radial(a),8*pow(front(a),6)));
 const instep=loft(shin,blue,[[-455,57,64,1,11,-32],[-432,55,57,0,12,-25],[-411,52,55,0,9,-17],[-390,51,56,-1,8,-6]],
    {n:40,low:2.23,sides:1.24,high:1.48,start:-2.28,end:2.28});
 for(let a of [-1.64,-.42,.42,1.64])bolt(shin,instep.line(a,1),radial(a),2.51);
 // Shoe lasts are slightly asymmetric. The outer heel, arch and forefoot are
 // laid out separately from the uplifting toe plates.
 const fullSole=(a,r=1)=>{
  const z=73+157*spow(cos(a),.78),arch=1-.18*gauss((z-49)/49);
  return v((67*spow(sin(a),.78)*arch-6*s*smooth(z/200))*r,0,z);
 };
 grid(foot,lining,54,4,(u,t,i,j)=>{
  let p=fullSole(u*tau,[.94,.99,1,1,.958][j]);p.y=[1,3,12,22,25][j]+
  (1-t)*(15*gauss((p.z-52)/43)+6*smooth((p.z-166)/60));
  return p;
 },wrap);
 around(foot,leather,a=>fullSole(a).add(v(0,21)),2.74,-PI,PI,56);
 around(foot,bright,a=>fullSole(a,.969).add(v(0,26)),1.18,-PI,PI,56);
 grid(foot,lining,54,1,(u,t)=>fullSole(u*tau,.94).lerp(v(0,0,69),t).add(v(0,1)),{wrap:true,flip:true});
 const last=loft(foot,leather,[
  [22,62,151,73],[36,63,151,73],[49,63,145,72],[61,60,131,62],
  [76,58,107,39],[96,56,86,17],[122,53,72,3],[149,51,61,-2],[172,48,56,-3],[186,44,52,-3]
 ],{n:56,edit:(p,a,j,t)=>{p.x-=s*4*smooth(p.z/210);return p;}});
 const heel=loft(foot,steel,[
  [25,63,82,0],[36,65,84,1],[55,64,82,1],[68,61,79,1],[90,59,75,1],[99,58,72,1]
 ],{n:36,start:1.16,end:tau-1.16,low:1.93,high:2.1,sides:1.32,
 edit:(p,a,j,t)=>{p.y+=pow(t,2)*(18*pow(abs(sin(a)),4)-14*sq(cos(2*a)));return p}});
 for(const a of [1.32,1.96,2.75,3.54,4.32,4.88])bolt(foot,heel.line(a,3),radial(a),2.83);
 for(let d of [-1,1])path(foot,bright,[heel.line(PI+d*.22,0),heel.line(PI+d*.36,2),heel.line(PI+d*.83,4)],1.52,6,11);
 // Five articulated transverse lames over the instep and toecap.
 for(let j=0;j<5;j++){
  const frontZ=[232,186,149,111,82][j],backZ=[165,131,94,64,31][j];
  const high=[64,77,94,122,142][j],low=[39,62,75,92,115][j];
  const fn=(u,t)=>{
    let a=(u-.5)*PI,bulge=pow(max(0,cos(a)),.8),z=mix(frontZ,backZ,t);
    let r=(j===0?mix(24,62,pow(t,.53)):65-2*j);
    if(j===0)z-=24*sq(sin(a))+6*(1-bulge);
    else z-=(19-1.6*j)*sq(sin(a))-5*pow(bulge,5);
    return v(r*spow(sin(a),.81)-s*5*smooth(z/180),25+bulge*(mix(low,high,t)-22)+4*pow(bulge,13)+5*j*(1-bulge),z);
  };
  grid(foot,j%2?steel:bright,24,9,fn);
  for(let a of [0,1])cord(foot,bright,sample(t=>fn(a,t),8),1.73);
  cord(foot,lip,sample(u=>fn(u,0),24),1.97);
  cord(foot,steel,sample(u=>fn(u,1),24),1.54);
  for(let a of [.147,.853])bolt(foot,fn(a,.26),v((a-.5)*2,.41,.42),2.69);
  cord(foot,bright,sample(t=>fn(.5,t),8),1.23);
 }
 const defence=loft(foot,blue,[
  [79,64,83,4,0,-12],[92,65,84,5,0,-12],[113,64,81,3,7,-4],[135,61,73,1,8,1],[148,59,68,0,7,8]
 ],{start:-2.42,end:2.42,n:36,low:2.32,high:1.55,
 edit:(p,a,j,t)=>{p.y+=12*cos(3*a)+12*sin(a)*s;return p}});
 for(const d of [-1,1]) {
  const shape=[[52,150,22],[63,132,-17],[65,103,-46],[69,81,-36],[69,49,26],[63,66,73],[58,101,72]].map(q=>v(d*q[0],q[1],q[2]));
  relief(foot,steel,shape,v(71*d,103,30),v(d),1.43,bright,1.31);
  for(let i of [1,3,4,6])bolt(foot,lerp(shape[i],v(71*d,103,30),.22),v(d),2.84);
 }
 const footStrap=belt(foot,133,66,82,3,19,1.24*s,8*s,-23);
 const capToe=loft(foot,steel,[
  [24,62,94,137],[29,62,95,137],[41,59,91,138],[48,56,85,137],[55,47,75,136],[61,36,55,135],[64,30,45,131]
 ],{n:28,start:-1.27,end:1.27,low:1.59,high:1.41,edit:(p,a,j,t)=>{p.x-=5*s;return p;}});
}


// The textile is a stack of wound folds and cut panels. Tears are empty polygons,
// with asymmetric filaments grown from the actual boundaries of the weave.
head.scale.set(1.055,1.055,1.055);
head.position.set(0,1.718,.042);
const scarf=group(body,'Wound collar');
const wind=group(body,'Tattered cloak');
function curl(g,p,d,rngScale=1,m=fibre){
 const q=d.clone().normalize(),dx=v(rng()-.5,rng()-.5,rng()-.5),l=rngScale*(9+28*pow(rng(),2));
 const w=(.29+rng()*.94)*min(1.31,rngScale),dy=v().crossVectors(q,dx).normalize();
 grid(g,m,1,6,(u,t)=>p.clone().addScaledVector(q,t*l).addScaledVector(dx,sin(7*t)*l*.13)
   .addScaledVector(dy,(u-.5)*w*2.35*(1-t)).add(v(0,-.074*l*t*t,0)));
}
function cowlLine(a,t,fold=0){
 const f=front(a),left=sin(a),back=max(0,-cos(a)),az=a+.012*sin(22*a+t*8);
 const r=sin(7*a-4*t)*3.76+sin(11*a+5*t)*2.34+2.32*sin(a*22-6*t);
 const R=1-spow(t,.85),E=fold*(1+.37*back);
 const x=sin(az)*(126+93*R+E+r)+12*sin(2*t+.45);
 const z=cos(az)*(132+32*R+E+r+33*back)+5-14*back-15*R*back;
 const y=1514+111*t-(48+44*R)*pow(f,2.4)+31*back+23*left*sin(t*4.9)
         +R*37*sq(left)+11*sin(3*a+4*t)+3.6*sin(9*a+12*t)+r*.45;
 return v(x,y,z);
}
grid(scarf,soot,108,32,(u,t)=>cowlLine(u*tau,t),{wrap:true,ao:(u,t)=>.59+.25*t});
for(let k=0;k<6;k++){
 let low=k*.155-.048+.029*cos(4.17*k),high=low+.315+.036*sin(2.13*k);
 const fn=(u,t)=>{
  const a=u*tau,w=.016*sin(14*a+k*17)+.009*sin(26*a+3*k)+.005*cos(39*a-k),
   f=mix(low,high,t)+w*(1-t)+.061*sin(2*a+k*1.6)+.047*sin(4*a-k*.78);
  const lip=6.7+14.2*pow(max(0,sin(PI*pow(t,.72))),1.6)+3*cos(6*a+8*t-k)+1.62*sin(36*a+t*10)-12*smooth((t-.75)*4);
  const P=cowlLine(a,f,lip);
  P.y+=3*cos(23*a+7*t*k)+5.5*sin(6*a+6*t-k);
  if(k===5)P.addScaledVector(radial(a),-27*pow(t,3));
  return P;
 };
 grid(scarf,k%3?cowl:soot,148,13,fn,{wrap:true,ao:(u,t)=>.52+.42*sin(PI*t)+.18*gauss((t-.08)*13)});
 cord(scarf,soot,sample(u=>fn(u,.05),146),t=>2.08+.91*sin(tau*11*t+k),5);
 cord(scarf,cowl,sample(u=>fn(u,.212),146),t=>1.3+.74*sin(tau*17*t+k),5);
 for(let i=0;i<34;i++){
  const a=rng(),dir=fn(a+.011,.09).sub(fn(a,.07)).normalize();
  dir.addScaledVector(radial(a*tau),.2+.65*rng());dir.y-=.56*rng();
  curl(scarf,fn(a,.077),dir,.45+.64*rng(),i%3?cowl:fibre);
 }
}
// Radius-matched straps and clips pin the cloth to the steel.
for(let s of [-1,1]){
 const Q=strap(scarf,[[s*126,1432,122],[s*133,1486,123],[s*147,1524,117],[s*163,1550,112],
    [s*182,1578,87],[s*195,1596,44],[s*182,1604,-26],[s*160,1581,-103]],26,
     t=>v(.83,-.44*s,.22*s-.72*s*cos(t*PI)));
 buckle(scarf,Q(.5,.253).add(v(1,1,5)),32,42,v(.84,-.36*s,-.32*s).normalize(),v(.43*s,.9,-.08),2.93,lip);
 bolt(scarf,Q(.5,.13).add(v(0,0,1.3)),v(0,0,1),2.73,old);
}
// Mesh cuttings with a non-periodic edge, longitudinal splits and eroded holes.
// All disturbances are seeded so the same cut is present in every export.
function textile(g,m,nu,nv,fn,o={}){
 const rough=o.rough??1, fray=o.fray??1, bands=o.bands??5;
 const tears=[],scar=[],knots=[],holes=[];
 for(let i=0;i<bands;i++){
  let a=(i+.18+.65*rng())/bands;
  tears.push([a,mix(.019,.087,rng()),.055+.29*pow(rng(),1.45)]);
 }
 for(let i=0;i<2*bands+5;i++)scar.push([rng(),.003+.017*rng(),.025+.15*rng()]);
 for(let i=0;i<bands*3+9;i++)knots.push([.33+.67*rng(),.007+.031*rng(),.01+.112*rng(),rng()>.5]);
 for(let i=0;i<bands*4+5;i++){
  let u=rng(),t=mix(.36,.92,pow(rng(),.53));
  let radius=(.005+.032*pow(rng(),2))*(o.holes??1);
  holes.push([u,t,radius,radius*(.42+.69*rng()),rng()-.5]);
 }
 const phase=rng()*tau,corner=[],ends=[],edgeLeft=[],edgeRight=[];
 const trimU=u=>{
  let amount=.017*sin(u*46+phase)+.013*sin(u*84)+.006*sin(u*165+phase)+.042*sin(16*u+phase);
  for(let [a,w,h] of tears)amount-=max(0,1-abs(u-a)/w)*h;
  for(let [a,w,h] of scar)amount-=max(0,1-abs(u-a)/w)*h;
  return amount;
 };
 const cuts=[];
 for(let i=0;i<=nu;i++)ends[i]=max(1,min(nv,Math.round(nv*(.985+rough*trimU(i/nu)))));
 for(let j=0;j<=nv;j++){
  const t=j/nv;
  let left=0,right=0;
  for(let [a,w,h,r] of knots){
    const val=h*pow(max(0,1-abs(t-a)/w),1.2);
    if(r)right+=val;else left+=val;
  }
  const row=[];
  edgeLeft[j]=Math.round(nu*left*rough);edgeRight[j]=nu-Math.round(nu*right*rough);
  for(let i=0;i<=nu;i++){
   let u=i/nu;
   let y=t+.62*(rng()-.5)/nv,
       x=u+.68*(rng()-.5)/nu;
   let l=pow(1-u,7),r=pow(u,7),f=rough*smooth(t*3);
   if(j===ends[i])y+=.53*(rng()-.5)/nv;
   if(i===edgeLeft[j]||i===edgeRight[j])x+=.36*(rng()-.5)/nu;
   let P=fn(x,y);
   const fuzz=.21+rough*(1.49*(l+r)+.88*t*t+.23);
   P.x+=(rng()-.5)*fuzz;P.y+=(rng()-.5)*fuzz;P.z+=(rng()-.5)*fuzz;
   row.push(P);
  }
  corner.push(row);
 }
 const skip=(u,t,i,j)=>{
   if(j>=ends[i]||i<edgeLeft[j]||i>=edgeRight[j])return true;
   if(!o.holes)return false;
   let hole=false;
   for(let [a,b,x,y,z] of holes)if(abs(t-b)<y*1.38 && sq((u-a+z*(t-b))/x)+sq((t-b)/y)<.75+rng()*.62){hole=true;break;}
   if(hole)cuts.push([i,j]);
   return hole;
 };
 // Flood from the shoulder to discard every fragment isolated by crossing cuts.
 const mask=new Uint8Array(nu*nv),queue=[];
 for(let j=0;j<nv;j++)for(let i=0;i<nu;i++){
   let k=nu*j+i;
   if(!skip((i+.5)/nu,(j+.5)/nv,i,j)){mask[k]=j?1:2;if(!j)queue.push(k)}
 }
 function visit(k){if(mask[k]===1){mask[k]=2;queue.push(k)}}
 for(let k=0;k<queue.length;k++){
  const p=queue[k],x=p%nu;
  if(x)visit(p-1);if(x+1<nu)visit(p+1);visit(p+nu);visit(p-nu);
 }
 const solid=(i,j)=>i>=0&&i<nu&&j>=0&&j<nv&&mask[j*nu+i]===2;
 const boundary=[];
 for(let j=1;j<=nv;j++)for(let i=0;i<=nu;i++){
   const lt=+solid(i-1,j-1),rt=+solid(i,j-1),lb=+solid(i-1,j),rb=+solid(i,j);
   const count=lt+rt+lb+rb;
   if(!count||count===4)continue;
   const dr=rt+rb-lt-lb,ds=lb+rb-lt-rt,P=corner[j][i];
   const p=corner[max(0,min(nv,j+Math.sign(ds)))][max(0,min(nu,i+Math.sign(dr)))];
   // A narrow rounded cut on the windward seam, a longer loose point on a split.
   P.lerp(p,(rng()-.24)*(count===1?.59:.31));
   boundary.push([i,j,dr,ds]);
 }
 grid(g,m,nu,nv,(u,t,i,j)=>corner[j][i],{skip:(u,t,i,j)=>!solid(i,j),flip:!!o.flip,
    ao:(u,t)=>max(.19,(o.shade?o.shade(u,t):.88)+.06*sin(122*u-6*t+phase)+.064*(rng()-.5))});
 for(const [i,j,dr,ds] of boundary){
  if(rng()>fray*(.072+.274*j/nv))continue;
  const P=corner[j][i],t=j/nv;
  const ray=P.clone().sub(corner[j-1][i]).normalize().add(v(-.117*dr-.134,-.16,-.01));
  curl(g,P,ray,.36+rng()*(.56+.92*t),rng()>.72?fibre:soot);
 }
}
function pleat(u,t){
 return 2*PI*(3.52*u+.095*sin(u*10.3+t*3)+.136*sin(u*5.2-t*4.5)+.052*sin(11*u+t*3.6));
}
function cloakPoint(u,t,layer=0){
 const a=pleat(u,t),S=sin(a),osc=sin(3*t+u*5.2);
 const lateral=t*(1.06-.18*t);
 const reach=169+271*lateral;
 const peak=(.48+.52*smooth(t*5))*(.86+.14*sin(t*4.5+u*2.35));
 const fold=peak*(34*S+9*sin(2*a+.41)+4.3*sin(3*a+1.5*t)+2.8*sin(42*u-4*t)+1.73*sin(81*u+6*t));
 const side=pow(abs(u),3.1),f=smooth((t-.04)*3.7);
 let x=u*reach+46*t*sin(6*t+u*2.7)+-278*t-66*sin(PI*t)+9*t*sin(a-flipWave(u,t))+.09*fold;
 let y=1563+28*(1-sq(u))-1354*t+61*t*side+54*t*sin(5.1*u+2.1)+173*t*sq(min(0,u))+layer*.38*t;
 let z=-149+48*sq(u)-78*smooth(t*3)-377*t+9*sq(t)+54*t*osc+fold+53*side*sq(t);
 z-=layer*(.11+.77*smooth(t*3));
 return v(x,y,z);
}
function flipWave(u,t){return .4*sin(u*11+6*t)}
seed=2128581483;
textile(wind,soot,190,139,(s,t)=>cloakPoint(2*s-1,t),{rough:1,holes:1.41,fray:1.05,bands:11,
 shade:(s,t)=>.69-.19*sin(pleat(2*s-1,t))});
const clothParts=[
 [-1.03,-.32,.82,63,-.17],[-.58,.22,.973,73,-.11],[-.06,.78,.935,79,.02],
 [.61,1.03,.9,69,.19],[-1.01,.05,.704,135,-.016],[-.25,.78,.79,144,.15],
 [.36,1.03,.82,157,.03],[-.71,.86,.61,195,-.14]
];
for(let i=0;i<clothParts.length;i++){
 const [L,R,length,depth,bias]=clothParts[i],phi=i*2.062;
 const fn=(u,t)=>{
  let w=mix(L,R,u)+t*t*(bias+.11*sin(4*t+phi));
  const drop=length+t*.046*sin(6*u+phi)-.21*t*(i%2?1-u:u);
  let lt=t*drop;
  const P=cloakPoint(w,lt,depth);
  const r=sin(phi+u*6.9+lt*5),fold=(7+10*t)*r+4.3*sin(phi+u*21.2+lt*6.9)+1.94*sin(39*u+lt*9);
  P.z+=fold-53*t*sq(u-.5)*sin(phi+t*4.8);
  P.x+=.24*fold+19*t*sin(t*5+phi);
  P.y+=.36*fold+24*t*cos(9*u+phi);
  return P;
 };
 textile(wind,i%3?cowl:soot,i===7?99:67,i===7?64:90,fn,{
   rough:.93,fray:.83,holes:1.26,bands:5,
   shade:(u,t)=>.828-.19*sin(pleat(mix(L,R,u),t*length))-.159*(1-t)+.046*sin(phi+u*13.1-t*6)});
}
// Loose strips peel back from the shoulders. The larger one bends sharply in
// the gust and the thinner ones curl about it.
for(let j=0;j<7;j++){
 let side=j%3===0?1:-1,phase=j*2.72;
 const start=side*mix(.45,.98,rng());
 const endY=[.53,.61,.794,.87,.61,.443,.6][j];
 const width=[46,102,53,42,88,21,27][j];
 const fn=(u,t)=>{
  let q=cloakPoint(start,t*endY,61+17*j);
  const p=sin(t*8+phase),r=t*(93+36*p);
  q.z-=1.31*r+72*t*t;
  q.x+=side*r+.32*r*p;
  q.y+=t*92*sin(5*t+j)+83*t;
  const w=(u-.5)*width*(.28+sin(PI*t)+.32*(1-t));
  let a=3.6*t+.9*sin(t*9+phase)+phase;
  q.z+=w*sin(a)+7*sin(10*u+8*t+j);
  q.x+=w*cos(a);
  q.y+=w*.42*cos(a)+2.4*sin(19*u+13*t);
  return q;
 };
 textile(wind,j%2?soot:cowl,j===1?22:14,68,fn,{rough:1,holes:.86,fray:.98,bands:2});
}
// Split wool skirt, pulled away from the poleyn by the two moving cuisses.
for(let j=0;j<3;j++){
 const phase=2.06*j,frontFold=j===1;
 const fn=(u,t)=>{
  let a=(u-.5)*2,w=frontFold?77:60,s=j>1?1:-1;
  let x=frontFold?w*a+s*32*t:s*(73+64*t)+w*a;
  let y=1034-(frontFold?378:292)*t+27*sq(a)+14*sin(9*u+phase);
  let z=149+23*frontFold+14*sin(9*u+phase+2*t)+4*sin(26*u+5*t)+t*(frontFold?34:33+56*s)-45*pow(abs(x)/200,1.7);
  return v(x,y,z);
 };
 textile(hips,frontFold?soot:cowl,32,28,fn,{rough:.86,fray:.53,bands:4,holes:.78});
}


// Scabbard loops for the sidearm. The gun socket is measured at the middle of
// the pistol grip. A forward rake clears the greave at the muzzle.
gunGrip.position.set(.289,.948,-.079);
gunGrip.rotation.set(1.746,.012,.072,'ZXY');
strap(hips,[[183,1080,26],[213,1032,14],[238,972,-6],[260,929,-24],[257,883,-26]],34,v(.26,0,-1));
strap(hips,[[177,1080,-75],[222,1032,-74],[254,958,-80],[255,901,-87]],31,v(.28,0,.91));
for(let y of [883,925]){
 const mount=group(hips,'Holster loop',294,y,-19-(889-y)*-.15);
 loft(mount,leather,[[-14,42,59],[-11,43,60],[11,43,60],[14,42,59]],{n:32,low:1.55,high:1.54,edge:binding});
 buckle(mount,v(44,0,9),32,26,v(0,0,-1),up,2.1,old);
 bolt(mount,v(36,0,-29),v(.7,0,-.7),2.35,lip);
}

// The folded hood is bunched under the nape, then lies over the travelling folds.
for(let k=0;k<4;k++){
 const fn=(u,t)=>{
  const a=2*u-1,w=sin(PI*u);
  const x=a*(163+26*t-8*k)+12*sin(2*a+k)+4.8*sin(9*a+2*t);
  const y=1590+21*k-(54+25*t+31*(3-k))*pow(max(0,w),1.32)
        +16*cos(5.3*a+k)-8.7*cos(2*a+5*k)-24*t+9*sin(a*8+t*4);
  const z=-121-pow(max(0,w),.81)*(145-8*k)-17*sin(t*PI)+8*sin(7*a-4*t+k)+9*sin(a*4+k);
  return v(x,y,z);
 };
 textile(scarf,k%2?soot:cowl,67,13,fn,{fray:.82,rough:.69,bands:7,holes:.68,shade:(u,t)=>.53+.47*sin(PI*t)});
}
// Wind catches the torn free ends at both clavicles.
for(let s of [-1,1]){
 for(let j=0;j<4;j++){
  const phi=j*1.67+s,reach=[87,72,41,38][j];
  const P0=v(s*85,1607+7*j,-159);
  const P1=v(s*(138+6*j),1603+18*j,-163);
  const P2=v(s*(166+9*j),1591+16*j,-199);
  const P3=v(s*(176+9*j),1584+11*j,-194-reach*.39);
  const P4=v(s*(181+13*j),1551+21*j,-204-reach*.76);
  if(s<0){P3.x-=11;P4.x-=19;P4.y-=8}
  let centre=new T.CatmullRomCurve3([P0,P1,P2,P3,P4]);
  const fn=(u,t)=>{
   const w=(u-.5)*(39-4*j)*pow(max(.004,1-t),.62),P=centre.getPoint(saturate(t));
   const a=phi+6*t+sin(7*t);
   P.x+=w*cos(a);
   P.y+=w*sin(a)+7*sin(12*t+phi)+3.6*sin(8*u-4*t+phi);
   P.z+=w*cos(a)*.5+7*u+3.1*sin(17*t+phi)*cos(u*5);
   return P;
  };
  textile(scarf,j%2?soot:cowl,9,24,fn,{fray:1.04,rough:.87,bands:2,holes:.58});
 }
 const frontStrip=(u,t)=>{
   const w=(u-.5)*31*(1-.93*t),a=(.09+1.19*t+.12*sin(6*t))*s;
   const P=cowlLine(a,.23+.24*t,19+7*sin(8*t));
   P.x+=s*(16*t*t+4.3*cos(16*t));P.y+=w+5*cos(24*t+u*5)+4*sin(9*t+2*u)-21*sq(t);
   P.z+=19*t+2.7*t*w*sin(3*t)+6*cos(14*t+u*3);return P;
 };
 textile(scarf,soot,11,45,frontStrip,{rough:.79,bands:3,holes:.69,fray:.79});
}
// Overlapping backplate at the waist, and rear skirt lames under the mantle.
const dorsal=loft(body,steel,[
 [1171,167,134,-5],[1187,167,134,-6],[1219,168,138,-4],[1270,184,139,-3],
 [1337,201,146,-3],[1411,211,151,-4],[1453,210,149,-4],[1492,195,144,-5]
],{n:48,start:1.74,end:tau-1.74,low:2.33,high:2.19,sides:1.65,
  edit:(p,a,j,t)=>{const u=(a-PI)/1.4;p.y+=31*sq(u)*t-29*pow(1-abs(u),3)*(1-t);p.z-=12*pow(1-abs(u),3);return p}});
for(const u of [-.97,-.44,0,.44,.97]){
 cord(body,bright,dorsal.seam(PI+u),t=>1.15+1.48*sin(t*PI));
 for(let j of [1,6])bolt(body,dorsal.line(PI+u,j),radial(PI+u),2.72);
}
for(let j=0;j<3;j++){
 const y=861+j*47,r=213-6*j,z=156-j*3;
 const plate=loft(hips,j===2?steel:blue,[
  [y,r,z],[y+7,r,z],[y+29,r-1,z-1],[y+48,r-3,z-3],[y+70,r-8,z-9]
 ],{start:1.81,end:tau-1.81,n:39,low:1.93,sides:1.33,edge:bright,
  edit:(p,a,k,t)=>{p.y+=12*sin(7*a+1.5)-19*sq(sin(a));return p}});
 for(const u of [-1.22,-.92,-.44,.44,.92,1.22])bolt(hips,plate.line(PI+u,1),radial(PI+u),2.86,lip);
}
// The belt carries a shaped leather frog, keeping its loops anchored to the thigh.
const frogSide=[[202,1059,-53],[221,1021,-89],[234,955,-109],[246,866,-111],[224,811,-73],
                [235,842,18],[244,891,23],[231,975,6],[193,1059,1]].map(p=>v(...p));
relief(hips,leather,frogSide,v(255,919,-44),v(1),1.48,binding,1.52);
for(let index of [1,2,3,5,7])bolt(hips,frogSide[index],v(1),3.29,old);
// End of forge
seed=3465827250;
flush();
const cloth=wind.children.map(mesh=>{
 const pos=mesh.geometry.attributes.position,rest=pos.array.slice();
 pos.setUsage(T.DynamicDrawUsage);mesh.frustumCulled=false;
 const normal=mesh.geometry.attributes.normal,restN=normal.array.slice();
 normal.setUsage(T.DynamicDrawUsage);
 const coeff=new Float32Array(rest.length*2);
 for(let i=0;i<rest.length;i+=3){
  let x=rest[i],y=rest[i+1],z=rest[i+2],h=saturate((1.57-y)*.77);
  const a=6.2*h+3.46*x+2.67*z,b=13.9*h+16.7*x-2.7*z;
  const j=2*i;
  coeff[j]=pow(h,1.29);coeff[j+1]=h===1?0:-.9933*pow(h,.29);
  coeff[j+2]=cos(a);coeff[j+3]=sin(a);coeff[j+4]=cos(b);coeff[j+5]=sin(b);
 }
 return {mesh,pos,rest,normal,restN,coeff};
});
const PERIOD=4.8;
// [seconds, pelvic shift x/y/z, yaw, pitch, roll, sword wrist x/y/z,
//  sword yaw/pitch/roll, left wrist x/y/z, gaze, cape deflection]
// The weapon is the master of the two-hand rig. Both wrist constraints share
// one rigid translation when the blade would exceed the available reach.
function doubleGrip(cx,cy,cz,by,bp,br,force){
 const blade=toQ(bp,by,br),axis=v(0,0,1).applyQuaternion(blade);
 const centre=v(cx,cy,cz),wrists=[];
 for(let s of [-1,1]){
  const shoulder=v(225*s,469,0).applyQuaternion(waist.quaternion).addScaledVector(waist.position,1000);
  const local=v(0,0,-s*108).applyQuaternion(blade);
  // Keep wrist roll continuous as the forearm crosses the blade axis.
  let twist=s<0?.82+(-by-.91)*.429-.242*br:.343-.75*br-1.42*smooth((by+1.1)/2.16);
  const Q=blade.clone().multiply(toQ(0,0,twist));
  const offset=local.clone().sub(v(0,-79,1).applyQuaternion(Q));
  if(s<0)swordGrip.quaternion.copy(toQ(0,0,-twist));
  wrists.push({s,Q,shoulder,offset})
 }
 for(let it=0;it<10;it++)for(const p of wrists){
  const u=add(centre,p.offset).sub(p.shoulder),L=u.length();
  if(L>590)centre.addScaledVector(u,(590-L)/L);
 }
 for(let p of wrists)reach(p.s,add(centre,p.offset),p.Q,force)
}
const keys=[
 [0,-9,0,0,-.17,.063,-.045, -21,1120,438,-.91,-.205,.07,0,0,0,.025,0],
 [.34,-9,-18,-9,-.215,.13,-.049, -56,1030,456,-.96,-.077,.21,0,0,0,.065,-.045],
 [.88,-40,-49,-34,-.53,.125,-.117, -252,1240,373,-1.34,-.423,.49,0,0,0,.08,.11],
 [1.36,-68,-72,-58,-.86,.043,-.131, -437,1530,180,-1.91,-.78,.93,0,0,0,.115,.26],
 [1.69,-60,-82,-44,-.89,.025,-.185, -461,1663,165,-2.14,-.94,1.08,0,0,0,.16,.37],
 [1.89,-30,-70,-18,-.585,.064,-.174, -393,1647,336,-1.93,-.922,1.18,0,0,0,.17,.41],
 [2.05,3,-61,18,-.043,.121,-.086, -234,1534,561,-1.092,-.54,1.24,0,0,0,.185,.52],
 [2.19,19,-68,38,.375,.164,.021, 54,1320,662,-.06,-.082,1.31,0,0,0,.24,.55],
 [2.247,35,-83,59,.542,.182,.06,145,1232,656,.295,.052,1.19,0,0,0,.3,.46],
 [2.29,37,-85,63,.576,.187,.076, 162,1214,643,.333,.077,1.15,0,0,0,.34,.4],
 [2.52,68,-101,90,.827,.236,.13, 409,1026,471,1.075,.228,.84,0,0,0,.38,.04],
 [2.88,79,-95,65,.93,.247,.159, 452,974,311,1.59,.281,.477,0,0,0,.37,-.43],
 [3.19,52,-80,42,.795,.195,.114, 378,1013,328,1.40,.22,.33,0,0,0,.25,-.36],
 [3.62,24,-47,27,.347,.161,.08, 219,1118,475,.67,.085,.29,0,0,0,.126,-.17],
 [4.1,2,-23,8,-.028,.116,-.02, 33,1025,497,-.307,.087,.19,0,0,0,.038,.087],
 [4.56,-8,2,0,-.18,.065,-.044, -23,1104,441,-.849,-.182,.091,0,0,0,.016,.028],
 [4.8,-9,0,0,-.17,.063,-.045, -21,1120,438,-.91,-.205,.07,0,0,0,.025,0]
];
function keyframe(t){
 t=(t%PERIOD+PERIOD)%PERIOD;
 let i=0;
 while(i<keys.length-2&&keys[i+1][0]<t)i++;
 const A=keys[i],B=keys[i+1],P=keys[Math.max(0,i-1)],Q=keys[Math.min(i+2,keys.length-1)];
 const dt=B[0]-A[0],x=(t-A[0])/dt;
 return A.map((a,j)=>{
  const b=B[j],left=i?dt*(b-P[j])/(B[0]-P[0]):0,right=i<keys.length-2?dt*(Q[j]-a)/(Q[0]-A[0]):0;
  return mix(a,b,smooth(x))+x*(1-x)*((1-x)*left-x*right);
 });
}
function toQ(x,y,z){return new T.Quaternion().setFromEuler(new T.Euler(x,y,z,'YXZ'))}
// The elbow is the intersection of two spheres. The pole keeps it behind
// the breastplate even through the change of side at the end of the cut.
function twoLink(start,end,a,b,pole){
 let axis=end.clone().sub(start),d=min(a+b-.1,max(abs(a-b)+.1,axis.length()));
 axis.normalize();
 let side=pole.clone().addScaledVector(axis,-pole.dot(axis)).normalize();
 let x=(a*a+d*d-b*b)/(2*d),h=sqrt(max(0,a*a-x*x));
 return start.clone().addScaledVector(axis,x).addScaledVector(side,h);
}
function reach(s,target,Q,attack){
 const {arm,shoulder,elbow,lower,hand}=arms[s];
 const origin=arm.position.clone().multiplyScalar(1000);
 const inv=waist.quaternion.clone().invert();
 let wrist=target.clone().sub(waist.position.clone().multiplyScalar(1000)).applyQuaternion(inv).add(v(0,1020));
 const delta=wrist.clone().sub(origin);
 if(delta.length()>608)wrist=origin.clone().addScaledVector(delta.normalize(),608);
 const pole=v(.91*s,-.69-.16*attack,-.61);
 const node=twoLink(origin,wrist,328,282,pole);
 const hum=node.clone().sub(origin).normalize(),ulna=wrist.clone().sub(node).normalize();
 arm.quaternion.setFromUnitVectors(down,hum);
 const bend=ulna.clone().applyQuaternion(arm.quaternion.clone().invert());
 let q=new T.Quaternion().setFromUnitVectors(down,bend);
 elbow.quaternion.identity().slerp(q,.49);
 lower.quaternion.copy(elbow.quaternion).invert().multiply(q);
 let accent=Math.max(0,-hum.z);
 shoulder.quaternion.identity().slerp(arm.quaternion,.51+.13*accent);
 shoulder.position.z=.016*hum.z;shoulder.position.y=1.493+.046*max(0,1+hum.y);
 if(Q){
  hand.quaternion.copy(waist.quaternion).multiply(arm.quaternion).multiply(q).invert().multiply(Q);
  // Distribute pronation along the vambrace instead of twisting the glove seam.
  const twist=2*Math.atan2(hand.quaternion.y,hand.quaternion.w);
  const a=-1.52*attack-.1;
  const swivel=.74*sin(twist);
  lower.rotateY(swivel);
  hand.quaternion.premultiply(new T.Quaternion().setFromAxisAngle(up,-swivel));
 }else{
  hand.rotation.set(.185+.14*attack,-.136,-.12,'YXZ');
 }
}
function plantLeg(s,attack){
 const {H,K,A,thigh,knee,shin,foot}=legs[s];
 const top=H.clone().applyQuaternion(hips.quaternion).addScaledVector(hips.position,1000);
 const mid=twoLink(top,A,H.distanceTo(K),K.distanceTo(A),v(.255*s,0,1));
 thigh.position.copy(top).multiplyScalar(.001);
 shin.position.copy(mid).multiplyScalar(.001);knee.position.copy(shin.position);
 const legDir=mid.clone().sub(top),tibia=A.clone().sub(mid);
 aimDown(thigh,legDir,.18*s+.38*hips.rotation.y);
 aimDown(shin,tibia,.25*s+.11*hips.rotation.y);
 knee.quaternion.copy(thigh.quaternion).slerp(shin.quaternion,.52);
}
function fabricMotion(t,motion,attack,lag){
 const angle=-(waist.rotation.y+.197)*.69+lag*.47,turnX=sin(angle),turnZ=cos(angle)-1;
 // Transport normals by the cofactor matrix of the wind field. The mesh remains
 // exportable in the current pose, with no shader animation required by the viewer.
 const A=2.35*t,B=4.7*t,sa=sin(A)*motion,ca=cos(A)*motion,
       sb=sin(B)*motion,cb=cos(B)*motion,sc=sin(B+.68)*motion,cc=cos(B+.68)*motion;
 const xo=lag*.243,yo=.027*motion+.061*attack+.33*abs(lag),zo=-.121*attack-.28*abs(lag);
 for(let {pos,rest,normal,restN,coeff} of cloth){
   const arr=pos.array,norm=normal.array;
   if(!motion){arr.set(rest);norm.set(restN)}
   else for(let i=0;i<arr.length;i+=3){
     const x=rest[i],y=rest[i+1],z=rest[i+2],j=2*i,w=coeff[j],dw=coeff[j+1];
     const a0=coeff[j+2],a1=coeff[j+3],b0=coeff[j+4],b1=coeff[j+5];
     const G0=.078*(sa*a0-ca*a1)+.023*(sb*b0-cb*b1),f=.36+.64*w;
     const G=turnZ*x+turnX*z+G0*f+xo,H=.047*(ca*a0+sa*a1)+.019*(sc*b0-cc*b1),
           Y=yo+.81*H,Z=turnZ*z-turnX*x+H+zo;
     arr[i]=x+w*G;arr[i+1]=y+w*Y;arr[i+2]=z+w*Z;
     const Ga=-.078*(ca*a0+sa*a1)*f,Gb=-.023*(cb*b0+sb*b1)*f;
     const Ha=.047*(sa*a0-ca*a1),Hb=-.019*(cc*b0+sc*b1);
     const Gx=3.46*Ga+16.7*Gb,Gy=-4.774*Ga-10.703*Gb,Gz=2.67*Ga-2.7*Gb;
     const Hx=3.46*Ha+16.7*Hb,Hy=-4.774*Ha-10.703*Hb,Hz=2.67*Ha-2.7*Hb;
     const a=1+w*(turnZ+Gx),b=dw*(G+w*.64*G0)+w*Gy,c=w*(turnX+Gz),
           d=.81*w*Hx,e=1+dw*Y+.81*w*Hy,k=.81*w*Hz,
           l=w*(Hx-turnX),m=dw*Z+w*Hy,n=1+w*(Hz+turnZ);
     const nx=restN[i],ny=restN[i+1],nz=restN[i+2];
     const Xn=nx*(e*n-k*m)+ny*(k*l-d*n)+nz*(d*m-e*l),
           Yn=nx*(c*m-b*n)+ny*(a*n-c*l)+nz*(b*l-a*m),
           Zn=nx*(b*k-c*e)+ny*(c*d-a*k)+nz*(a*e-b*d),
           inv=1/sqrt(max(1e-14,Xn*Xn+Yn*Yn+Zn*Zn));
     norm[i]=Xn*inv;norm[i+1]=Yn*inv;norm[i+2]=Zn*inv;
   }
   pos.needsUpdate=normal.needsUpdate=true;
 }
}
let previous='';
function update(t=0,mode='idle'){
 const play=mode==='action',active=mode!=='rest';
 if(mode==='rest'&&previous==='rest')return;
 const [time,x,y,z,yaw,pitch,roll,rx,ry,rz,bladeYaw,bladePitch,bladeRoll,lx,ly,lz,look,lag]=play?keyframe(t):keys[0];
 const mixIdle=play?0:active?1:0,sway=sin(1.57*t)*mixIdle,breathe=sin(2.04*t-.28)*mixIdle,watch=sin(.873*t+.32)*mixIdle;
 const attack=play?smooth(time/1.49)*smooth((4.8-time)/1.52):0;
 const chestY=yaw+sway*.023,chestX=pitch+.011*breathe,chestZ=roll+.009*watch;
 hips.position.set(.001*x,.001*y,.001*z);
 hips.rotation.y=yaw*.269;
 waist.position.set(.001*x+watch*.006,1.020+.001*y+.005*breathe,.001*z+.003*sway);
 waist.rotation.set(chestX,chestY,chestZ,'YXZ');
 head.rotation.set(.095-.012*breathe-.031*watch-.052*attack,look-.84*chestY+.078*watch,.025-.67*chestZ+.02*sway,'YXZ');
 for(const s of [-1,1])plantLeg(s,attack);
 doubleGrip(rx+8*sway,ry+9*breathe,rz+9*watch,bladeYaw+.027*watch,bladePitch+.012*breathe,bladeRoll+.017*sway,attack);
 const clothT=play?(time/PERIOD)*2*PI/2.35:t;
 fabricMotion(clothT,active?1:0,attack,lag);
 previous=mode;
}
update(0,'rest');
return {root,swordGrip,gunGrip,update,duration:PERIOD};
};
})();



