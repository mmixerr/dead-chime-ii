/* The Drowned | three sculpted figures for the flooded nave
   Right-handed, meters. Meshes are batched by material and rigid pivot.
   Each detail is generated in object space and survives direct GLB export. */
(function(){
'use strict';
const T=THREE, V=(x=0,y=0,z=0)=>new T.Vector3(x,y,z), PI=Math.PI, TAU=2*PI,
{asin,acos,atan2,sin,cos,sqrt,exp,abs,max,min,pow,floor}=Math;
const clamp=(a,b=0,c=1)=>max(b,min(c,a)), mix=(a,b,f)=>a+(b-a)*f,
 ease=t=>t<=0?0:t>=1?1:t*t*(3-2*t), s=(a,b,f)=>ease((f-a)/(b-a)), 
 g=(x,w)=>exp(-x*x/(w*w)), ga=(x,y,w,h)=>g(x,w)*g(y,h),
 ring=(x,y,z,rx,rz,a)=>V(x+rx*sin(a),y,z+rz*cos(a)),
 width=(x,p=.4)=>Math.sign(x)*pow(abs(x),p),
 tint=(v,c,d,e)=>{v.c=Array.isArray(c)?c:[c,d??c,e??c];return v;},
 shade=(k,c)=>[c[0]*k,c[1]*k,c[2]*k],
 at=(p,x,y,z)=>p.clone().add(V(x,y,z)),
 axes=(p,a,b,d,e)=>p.clone().addScaledVector(a,d).addScaledVector(b,e);
function smooth(x,y,z,w,t){let a=.5*(z-x),b=.5*(w-y);return y+t*(a+t*(3*(z-y)-2*a-b+t*(a+b-2*(z-y))))}
function point(arr,t){
 let n=arr.length-1, a=clamp(t)*n,i=min(n-1,floor(a)),f=a-i;
 const u=arr[max(i-1,0)],v=arr[i],w=arr[i+1],x=arr[min(i+2,n)];
 return v.map((r,j)=>smooth(u[j],r,w[j],x[j],f))
}
function profile(arr,y){
 if(y<=arr[0][0])return arr[0];
 for(let i=1;i<arr.length;i++)if(y<=arr[i][0]){
  let p=arr[i-1],q=arr[i],a=arr[max(0,i-2)],b=arr[min(arr.length-1,i+1)],h=q[0]-p[0],t=(y-p[0])/h;
  return p.map((v,j)=>{let r=(q[j]-a[j])*h/(q[0]-a[0]),l=(b[j]-v)*h/(b[0]-p[0]);return v+t*(r+t*(3*(q[j]-v)-2*r-l+t*(r+l-2*(q[j]-v))))})
 }return arr[arr.length-1]
}
function noise(x,y=0,z=0){
 const h=(i,j,k)=>{let n=Math.imul(i,374761393)+Math.imul(j,668265263)+Math.imul(k,2246822507);n=Math.imul(n^(n>>>13),1274126177);return (n^(n>>>16))/2147483648};
 let a=floor(x),b=floor(y),c=floor(z),u=ease(x-a),v=ease(y-b),w=ease(z-c);
 const line=(i,j)=>mix(h(a,i,j),h(a+1,i,j),u), plane=j=>mix(line(b,j),line(b+1,j),v);
 return mix(plane(c),plane(c+1),w)
}
window.makeDrowned=function(index=0){
 const monk=index===0, cantor=index===1,warden=index===2,variant=(a,b,c)=>[a,b,c][index];
 let state=44581+index*1108;
 const rand=()=>((state=Math.imul(state,1664525)+1013904223>>>0)/4294967296),rr=(a,b)=>mix(a,b,rand()),sign=()=>rand()<.5?-1:1;
 const batches=new Map;
 function group(parent,name,x=0,y=0,z=0){
  let o=new T.Group();o.name=name;o.position.set(x,y,z);parent?.add(o);return o
 }
 const root=group(null,variant('Drowned • Monk','Drowned • Cantor','Drowned • Warden'));
 function mat(name,color,roughness=.7,metalness=0,extra={}){
  return new T.MeshStandardMaterial({name:'Drowned / '+name,color,roughness,metalness,side:T.DoubleSide,vertexColors:true,...extra})
 }
 const skin=mat('Skin • waterlogged',variant(0x9d8b85,0xb19d94,0x94847d),.49),
 lip=mat('Skin • lips',0x79605c,.48),crease=mat('Skin • sunken creases',0x56443f,.64),
 nail=mat('Horn • nails',0x9a8672,.46),tooth=mat('Bone • stained enamel',0xc8b28e,.45),
 black=mat('Cavity',0x180f11,.95),clot=mat('Skin • wound',0x482729,.37),
 eye=mat('Eyes • milk glass',variant(0xb7bfc1,0xb4ada1,0xa7a392),.19,.02,{emissive:0x171b1e}),
 hair=mat('Hair • soaked',variant(0x251f1e,0x413731,0x4c4946),.52),
 gray=mat('Hair • ash',variant(0x493d34,0x685e55,0x7d786e),.57),
 cloth=mat('Cloth • outer habit',variant(0x38383d,0xa19887,0x3f3d3a),.695),
 lining=mat('Cloth • under robe',variant(0x2a292e,0x797064,0x302d31),.783),
 selv=mat('Cloth • fraying hems',variant(0x756451,0xc3b091,0x776452),.83),
 stole=mat('Cloth • stole',0x393638,.81),
 cord=mat('Rope • knotted hemp',0x8e785b,.774),
 leather=mat('Leather • oak tanned',0x44372e,.54), leatherDark=mat('Leather • outsole',0x29211e,.72),
 brass=mat('Gold • worn embroidery',0xba995f,.59,.38),
 steel=mat('Iron • corroded',0x504f50,.562,.64),
 chain=mat('Iron • shackles',0x736252,.51,.65),rust=mat('Rust',0x7a462a,.79,.18);
 function bucket(parent,m){
  let key=parent.id+'-'+m.id;if(!batches.has(key))batches.set(key,{parent,m,v:[],c:[],uv:[],i:[],seams:[]});return batches.get(key)
 }
 function grid(parent,m,n,k,p,flip=false,closed=false,cut=null){
  let b=bucket(parent,m),start=b.v.length/3, stride=n+1;
  for(let j=0;j<=k;j++){
   let f=j/k;
   for(let i=0;i<=n;i++){
    let u=i/n,v=p(u,f,i,j);
    b.v.push(v.x,v.y,v.z);b.c.push(...(v.c||[1,1,1]));b.uv.push(u,f);
    if(i&&j&&(!cut||!cut((i-.5)/n,(j-.5)/k,i,j))){
     let d=start+i+j*stride,a=d-stride-1;
     if(flip)b.i.push(a,d,a+1,a,d-1,d);else b.i.push(a,a+1,d,a,d,d-1)
    }
   }if(closed)b.seams.push(start+j*stride,start+j*stride+n)
  }
 }
 function lathe(parent,m,n,k,p,flip=false,cut=null){
  grid(parent,m,n,k,(u,v)=>p(TAU*(u-.5),v),flip,true,cut&&((u,v)=>cut(TAU*(u-.5),v)))
 }
 function flush(){
  // glTF COLOR_0 floats are constrained to [0,1]. Move common intensity into each
  // material so the studio and exported asset keep matching pigmentation.
  let gains=new Map;
  batches.forEach(({m,c})=>{
   let scale=gains.get(m)||[1,1,1];
   for(let i=0;i<c.length;i++)scale[i%3]=max(scale[i%3],c[i]);
   gains.set(m,scale)
  });
  gains.forEach((v,m)=>{
   for(let [i,key] of ['r','g','b'].entries()){
    v[i]=min(v[i],1/max(.000001,m.color[key]));m.color[key]*=v[i]
   }
  });
  batches.forEach(b=>{
   let v=gains.get(b.m);for(let i=0;i<b.c.length;i++)b.c[i]=clamp(b.c[i]/v[i%3]);
   let geom=new T.BufferGeometry();
   for(let [key,arr,k] of [['position',b.v,3],['color',b.c,3],['uv',b.uv,2]])geom.setAttribute(key,new T.Float32BufferAttribute(arr,k));
   geom.setIndex(b.i);geom.computeVertexNormals();
   let N=geom.attributes.normal;
   for(let j=0;j<b.seams.length;j+=2){
    let a=b.seams[j],d=b.seams[j+1],v=V().fromBufferAttribute(N,a).add(V().fromBufferAttribute(N,d)).normalize();
    N.setXYZ(a,v.x,v.y,v.z);N.setXYZ(d,v.x,v.y,v.z)
   }
   for(let i=0;i<N.count;i++)if(N.getX(i)**2+N.getY(i)**2+N.getZ(i)**2<.99){
    if(i>0)N.setXYZ(i,N.getX(i-1),N.getY(i-1),N.getZ(i-1));else N.setXYZ(i,0,1,0)
   }
   if(b.parent===drapery){let a=geom.attributes.position;for(let i=0;i<a.count;i++)if(a.getY(i)<.0017)a.setY(i,.0017)}
   let mesh=new T.Mesh(geom,b.m);mesh.name=b.m.name;mesh.castShadow=mesh.receiveShadow=true;b.parent.add(mesh);
  });batches.clear()
 }
 function bead(o,m,p,rx,ry,rz,k=1,n=10,rot=null){
  const q=rot&&new T.Quaternion().setFromEuler(new T.Euler(...rot));
  lathe(o,m,n,max(5,floor(n*.65)),(a,t)=>{
   let b=PI*(t-.5),v=ring(0,ry*sin(b),0,rx*cos(b),rz*cos(b),a);
   if(q)v.applyQuaternion(q);
   return tint(v.add(p),typeof k==='function'?k(a,t):k)
  })
 }
 function sweep(o,m,steps,sides,fn,C=1,X=V(1,0,0),rib=null,loop=false){
  let path=[],A=[],B=[];
  for(let j=0;j<=steps;j++)path.push(fn(j/steps));
  let prev=X.clone();
  for(let j=0;j<=steps;j++){
   let d=path[min(steps,j+1)][0].clone().sub(path[max(0,j-1)][0]).normalize();
   if(loop&&(j===0||j===steps))d.copy(path[1][0]).sub(path[steps-1][0]).normalize();
   if(abs(prev.dot(d))>.985)prev=abs(d.z)<.8?V(0,0,1):V(0,1,0);
   let b=prev.clone().cross(d).normalize(),a=d.clone().cross(b).normalize();A.push(a);B.push(b);prev=a
  }
  grid(o,m,sides,steps,(u,t,i,j)=>{
   let [p,r,z]=path[j],a=TAU*u,h=rib?rib(a,t):1,
    v=axes(p,A[j],B[j],r*sin(a)*h,(z??r)*cos(a)*h);
   return tint(v,typeof C==='function'?C(a,t,v):C)
  },false,true)
 }
 function tube(o,m,path,C=1,n=7,k=2,X,rib){
  sweep(o,m,(path.length-1)*k,n,t=>{let [x,y,z,r,d]=point(path,t);return [V(x,y,z),max(0,r),d===undefined?undefined:max(0,d)]},C,X,rib)
 }
 function line(o,m,pts,r=.001,b=1,n=5,k=1){
  tube(o,m,pts.map((v,i)=>[v.x,v.y,v.z,typeof r==='function'?r(i/(pts.length-1)):r]),b,n,k)
 }
 function stripe(o,m,fn,r=.001,k=12,n=5,C=1,X){
  sweep(o,m,k,n,t=>[fn(t),typeof r==='function'?r(t):r],C,X)
 }
 function ov(o,m,center,N,U,w,h,tubeR,shape=.75,C=1,k=14,n=6){
  const A=U.clone().normalize(),B=N.clone().cross(A).normalize();
  sweep(o,m,k,n,t=>[axes(center,A,B,w*width(sin(t*TAU),shape),h*width(cos(t*TAU),shape)),tubeR],C,N,null,true)
 }
 for(let [finish,list] of Object.entries({
  skin:[skin,lip,crease,clot],cloth:[cloth,lining,selv,cord,stole],bone:[tooth,nail],
  leather:[leather,leatherDark],steel:[steel,chain,rust,brass],skip:[hair,gray,eye,black]
 }))list.forEach(m=>m.userData.finish=finish);
 const hipY=variant(1.09,1.08,1.115);
 const waist=group(root,'Pelvic girdle',0,hipY,0),ornaments=group(waist,'Suspended ornaments'),drapery=group(root,'Skirts'),body=group(root,'Belt • lumbar joint',0,hipY,0), neck=group(body,'Neck',0,.474,0),
   skull=group(neck,'Occipital joint',0,.132,.066),head=group(skull,'Cranium',0,-.091,0);
 const mm=(x,y,z)=>V(.001*x,.001*y,.001*z);
 // Geometry in the following chart is in millimetres, relative to the chin.
 const skullShape=[
  [0,1.2,67,65],[2,15,82,52],[8,27,90,25],[16,39,93,0],[24,48,92,-14],
  [34,54,89,-28],[47,60,91,-41],[65,62,93,-65],[84,65,91,-79],
  [98,70,89,-85],[110,74,90,-92],[121,75,87,-97],[131,74,85,-100],
  [143,75,91,-102],[154,76,92,-103],[168,78,89,-104],
  [184,77,82,-100],[198,73,71,-94],[214,62,55,-80],[226,47,38,-62],
  [235,23,14,-37],[238,1,-11,-13]];
 const taper=variant(.965,.99,1.043),open=variant(10.7,14,9.3),sw=variant(30.2,29.3,32.4);
 function cran(y){
  let [_,w,a,b]=profile(skullShape,y);
  return [w*taper*(1+variant(-.04,-.114,.07)*g(y-52,36)),a+variant(0,-2,-1)*g(y-26,32),b]
 }
 function ma(x){
  let u=x/sw,t=clamp(1-u*u),h=pow(t,.68),cy=49+6*t+variant(1.1,-.8,2.1)*u+.8*sin(x*.32)*t;
  return [cy-open*h*1.1,cy+open*h*.86+1.6*ga(abs(x)-6,u,4,.72)]
 }
 function socket(x,side){
  let ux=(x-32)/15.4,o=clamp(1-ux*ux),f=pow(o,.779),y=126-.71*ux+1.35*side;
  return [y-3.85*f*(1+.16*ux),y+6.01*f*(1-.19*ux),y]
 }
 // Muscular landmarks. Parametric cheek and brow planes share the cranium surface.
 function flesh(x,y,paint=false){
  let X=abs(x),side=Math.sign(x),[lo,hi]=ma(x),e=y-126-1.35*side,
    N=noise(.071*x,.092*y,index),pore=noise(.32*x,.3*y,3),
    plane=ga(X-48,y-104,20,11),sink=ga(X-47,y-77,16,19),
    cavern=ga(X-32,e,19,14),hollow=ga(X-35,e+10,21,6),
    brow=ga(X-28,e-21+X*.078,26,8.5),fore=g(y-170,19)*g(x,60),
    muscle=X-(15+(86-y)*.52+1.1*sin(.2*y))+side*.67,
    fold=g(muscle,2.2)*g(y-66,23),
    pocket=ga(X-34,y-46,5,6),
    browFrown=ga(X-(5+(y-145)*.154),y-149,2.3,13),
    sine=sin(y*1.01+sin(x*.15)+2.4*cos(.09*x)+x*.018),
    under=sin((e+7)*1.44+pow(abs(X-29),1.69)*.08+sin(x*.31)*.63),
    eyelid=g(abs(e)-6.4,2.5)*g(X-32,13),
    lipRidge=g(min(abs(lo-y),abs(hi-y)),2.9)*s(sw+4,sw-6,X),
    bridge=ga(x,y-118,9.25,28),
    nose=ga(x,y-96,10.3,12.3),
    wing=ga(X-12.5,y-91,6.1,5.1),
    nostril=ga(X-9.2,y-87,4,2.8),
    philtrum=ga(x,y-79,3.8,8),
    sag=g(X-62+.12*(y-62),4.6)*g(y-69,26),
    jaw=ga(X-43,y-29-X*.15,14,6),
    crow=g(e-(X-48)*.3+3,10)*g(X-55,9),
    corr=ga(X-9-.42*(y-139),y-152,5,18);
  let z=9.8*plane-10.3*sink-10.1*cavern-4.3*hollow+10.7*brow+4.4*ga(x,y-145,19,11)
   +3.7*ga(X-9,y-126,5,13)+4.2*corr-2.6*browFrown+2.6*jaw+2*sag
   +3.6*g(muscle+4,4.7)*g(y-67,22)-3.4*fold+2.7*g(muscle-3,3.4)*g(y-64,28)
   -4.7*pocket-3.5*ga(x,y-34,22,4)-1.4*ga(x,y-18,3.6,6)
   +2.6*ga(X-13,y-17,14,11)+2.8*lipRidge
   +15.9*bridge+19.5*nose+13.1*wing-4.85*nostril
   +8.2*ga(x,y-87,4.4,6)-1.5*philtrum+1.3*ga(X-4.6,y-78,2.1,7)
   -2.35*ga(X-18,y-90,2.6,7)
   +.66*fore*sine+.62*under*g(e+12,7.8)*g(X-33,19)
   +.53*sin(e*1.4+.22*X+.18*sin(y))*crow+1.4*eyelid
   +.25*sin((X-y*.3)*1.5)*g(y-68,24)*g(X-33,18)
   +N*.97+pore*.41+1.33*g(X-50+(y-77)*.28,3)*g(y-72,18);
  if(!paint)return z;
  let k=.819+.195*N+.15*pore+.069*noise(x*.18,y*.09,32)
     -.34*sink-.52*cavern-.28*hollow-.35*fold-.22*pocket-.37*browFrown
     -.82*nostril-.38*ga(x,y-84,16,3)-.19*lipRidge-.17*ga(x,y-34,22,5)
     -.11*fore*(1-sine)-.18*crow-.13*sag-.1*ga(X-39,y-90,4,17);
  let purple=cavern+.6*hollow+.5*sink+.9*ga(x,y-55,29,18),red=wing+.5*nose+.3*brow;
  return [z,shade(max(.085,k),[1+.046*red,.98-.164*purple-.096*red,1.015-.07*purple-.09*red])]
 }
 function fz(x,y){
  let [r,f,b]=cran(y),c=sqrt(clamp(1-(x/r)**2));
  return mix(b,f,.5+.5*c)+flesh(x,y)*s(.05,.46,c)
 }
 const fa=(x,y,d=0)=>mm(x,y,fz(x,y)+d);
 function faceShell(a,y){
  let [r,f,b]=cran(y),c=cos(a),x=r*sin(a),h=s(.05,.46,c),
    [D,C]=h>0?flesh(x,y,true):[0,[1,1,1]],
    t=noise(x*.067,y*.055,index+3),
    k=(1-.38*g(y-6,9))*(.93+.09*t-.15*g(y-127,27)*g(c,.27));
  return tint(mm(x+.24*sin(.052*y)*g(y-91,99),y,mix(b,f,.5+.5*c)+h*D+.7*(1-h)*t),
   shade(k,C.map(d=>mix(1,d,h))))
 }
 function dermis(){
  // Split top and bottom lips on the mouth seam. Denser rings across the facial planes.
  let edge=asin(sw/cran(49)[0]);
  const angle=u=>{
   let x=(u-.5)*2,w=abs(x);
   return Math.sign(x)*(w<=.36?edge*w/.36:w<=.81?mix(edge,1.39,(w-.36)/.45):mix(1.39,PI,(w-.81)/.19))
  };
  for(let upper of [0,1])grid(head,skin,200,upper?139:44,(u,v)=>{
   let a=angle(u),x=cran(49)[0]*sin(a),h=abs(a)<.89?mix(49,ma(x)[upper],s(.89,edge,abs(a))):49,
     y=upper?mix(h,238,v):mix(0,h,v);
   return faceShell(a,y)
  },false,true);
  // Oral cavity follows the shape of the lips. Teeth taper into the gums.
  let rim=(x,i)=>ma(x)[i];
  grid(head,black,50,12,(u,v)=>{
   let x=sw*(u*2-1),[a,b]=ma(x),y=mix(a-.3,b+.3,v);
   return tint(fa(x,y,.4-13.4*pow(sin(PI*v)*sin(PI*u),.8)),.42+.48*v)
  });
  for(let i=0;i<2;i++){
   let d=i?1:-1;
   grid(head,lip,69,7,(u,v)=>{
    let x=sw*(u*2-1),y=rim(x,i)+d*(v*5.5-.55)*pow(sin(PI*u),.46);
    return tint(fa(x,y,(2.25*sin(PI*v)+.38)*sin(PI*u)+.27*sin(8*x)),(.55+.16*sin(.54*x)+.27*v)*(i?.88:1))
   },!i);
   for(let j=0;j<9;j++){
    let x=(j-4)*5.5+rr(-.7,.7)+(i?.42:0);
    if((j+index*2+i*3)%7===2||rand()<.11)continue;
    let y=rim(x,i),z=fz(x,y),length=rr(4,8.2)*(.5+.5*g(x,23))*(i?1:.8),w=rr(2.1,2.9);
    lathe(head,tooth,10,5,(a,t)=>{
     let v=i?1-t:t,u=v<.8?1-.14*v:mix(.86,.06,(v-.8)/.2);
     return tint(mm(x+w*width(sin(a),.72)*u+.6*v*sin(7*j),
       y+d*(1.9-v*(length+1.9)),z-4.4-.9*v+2.03*cos(a)*u-x*.018*sin(a)*w),
       [.26+.44*v,.21+.48*v,.17+.45*v])
    });
   }
  }
  for(let d of [-1,1]){
   let x=d*9.5,y=87.8;
   bead(head,black,fa(x,y,.95),.0056,.0023,.0033,.54,12,[-.62,0,d*.21]);
   stripe(head,skin,t=>{let a=t*3.34-.18;return fa(d*(10+6*cos(a)),87+4.4*sin(a),1.17)},t=>.0013*sin(t*PI),11,7,.94);
   // Sunken orbits and opaque corneas. Iris has faded to a pale centre.
   const white=(u,v)=>{
    let x=16.6+30.8*u,[lo,hi,cy]=socket(x,d),y=mix(lo,hi,v),bulge=pow(sin(PI*u)*(.65+.35*sin(PI*v)),.87);
    return fa(d*x,y,.01+6.31*bulge)
   };
   grid(head,eye,35,16,(u,v)=>{
    let p=white(u,v),r=Math.hypot((u-.472)*3.1,(v-.63)),glow=g(r,.28),
     k=.048+.53*pow(sin(PI*v)*sin(PI*u),.76)+.42*glow-.145*g(r-.54,.096);
    return tint(p,k)
   },d<0);
   for(let up of [0,1]){
    let dir=up?1:-1;
    grid(head,skin,32,8,(u,v)=>{
     let x=16.6+30.8*u,y=socket(x,d)[up]+dir*(v*(up?7.2:5.9)-.38)*sin(PI*u),
       h=(4.63*cos(v*PI*.51)+1.1*sin(v*PI*1.4))*pow(sin(PI*u),.79);
     return tint(fa(d*x,y,h),shade(.19+.28*v+.26*sin(PI*v),[1,.81,.81]))
    },dir*d<0);
    stripe(head,crease,u=>white(u,up?.995:.005),t=>.00087*sin(t*PI),25,6,.66);
    for(let n=0;n<3;n++)stripe(head,n===0?crease:skin,t=>{
     let x=17+t*34,y=socket(x,d)[up]+dir*(4.1+3.1*n+2.14*sin(t*PI))+sin(t*12+n)*.78;
     return fa(x*d,y,-.51)
    },t=>.00071*sin(PI*t),19,5,n===0?.91:.86)
   }
   for(let i=0;i<25;i++){
    let rx=rr(11,51),dy=rr(-2.2,2),len=rr(4,13);
    stripe(head,hair,t=>{
     let x=rx+len*t,y=143+3.5*sin((x-8)*.07)-x*.05+dy+.92*sin(t*2.7);
     return fa(d*x,y,.065)
    },t=>.00042*sin(PI*t),6,4,rr(.58,1.4))
   }
   // Helix, concha, lobule and tragus.
   function aur(a,t){
    let h=cos(a),x=sin(a)*t*(13.7+2.3*h),y=h*t*22.3;
    return mm(d*(79*taper+x*.77+y*.13+4.8*exp(-((t-.85)**2)/.013)),
       108+y,1.2-x*.84+5.9*exp(-((t-.85)**2)/.013)+.6*noise(y*.2,x*.33))
   }
   lathe(head,skin,31,11,(a,t)=>tint(aur(a,t),shade(.34+.68*s(.35,.76,t),[1,.8,.76])),d<0);
   stripe(head,skin,t=>aur(-.34+t*TAU*.81,.82),t=>.00265*pow(sin(PI*t),.55),26,7,.9);
   stripe(head,skin,t=>aur(-1.5+t*4.44,.55),t=>.00175*pow(sin(PI*t),.46),20,6,.72);
   bead(head,skin,mm(78*taper*d,92,5),.0067,.009,.006,[.89,.72,.69],10);
   bead(head,crease,mm(79*taper*d,105,6.6),.003,.0056,.0027,.53,10);
   bead(head,skin,mm(76*taper*d,106,9),.0042,.0057,.004,.71,10);
  }
  // Old scars, branching capillaries and burst vessels.
  for(let i=0;i<31;i++){
   let d=sign(),a=rr(21,51),b=rr(64,113),dx=rr(-5,12),len=rr(-28,-7);
   if(i%4===0){b=rr(156,187);a=rr(6,42);len=rr(-24,-11)}
   let path=t=>{
    let x=(a+dx*t+noise(t*6,i)*1.9)*d,y=b+t*len+noise(i,t*3)*1.6;
    return fa(x,y,-.076)
   };
   stripe(head,i%3===0?lip:crease,path,t=>(.00013+.00038*sin(t*PI))*(i%4?.73:1.04),13,4,rr(.61,1.08));
   if(i%5===1)stripe(head,skin,t=>at(path(t),.00071*d,.00011,.0002),t=>.00059*sin(t*PI),12,5,1.06);
  }
 }
 // Hair is laid in wet locks. Each lock gets a differently tapered core, wisps and glints.
 function locks(){
  let count=variant(14,40,52);
  function wet(fn,r,wisps=3,h=hair,blur=1){
   let a=rr(0,8),n=r>.0022?6:5,k=r>.0022?19:14,d=rr(.55,.93);
   const p=(u,v)=>{
    let v0=fn(u),w=.001*blur*(.62+u*1.6),f=sin(13*u+a);
    return at(v0,w*(f+.65*sin(25*u+v)),w*.64*sin(u*8+v),w*(.8*cos(10*u+a)+.43*sin(27*u+v)))
   };
   sweep(head,h,k,n,t=>[p(t,a),r*pow(sin(.09+3.05*t),.77),r*.62*pow(sin(.09+3.05*t),.72)],
    (x,t)=>d*(.74+.28*sin(x*3+t*2+a)+.18*t),V(1,0,0),(x,t)=>1+.125*cos(3*x+t*4+a));
   for(let j=0;j<wisps;j++){
    let w=rr(-2.2,2.2)*r,x=rr(-.93,.93)*r,l=rr(.89,1),y=rr(.001,.013),phase=rr(0,9),r0=rr(.00025,.00086);
    stripe(head,rand()<.22?gray:h,t=>{
      let p0=p(t*l,a+phase),F=pow(t,1.7);
      return at(p0,w*(.5+t)+F*sin(phase+12*t)*.0035,-y*F,x+F*cos(phase+t*18)*.0031)
    },t=>r0*pow(sin(.34+2.8*t),.52),11,4,rr(.63,1.41))
   }
  }
  for(let d of [-1,1]){
   for(let j=0;j<count;j++){
    let a0=mix(variant(.67,.89,.73),3.18,(j+rr(.07,.82))/count),r=rr(.0028,.0058),
     start=rr(203,233)-15*g(a0-1.13,.37),end=variant(rr(-34,62),rr(18,96),rr(-69,44)),
     disp=rr(-.16,.22),wave=rr(-4,6),n=rr(0,8),flick=rr(-4,11);
    wet(t=>{
     let y=mix(start,end,t),z=clamp(y,108,235),a=a0+.19*sin(PI*t)+disp*t+.061*sin(t*9+n),
       [w,A,B]=cran(z),f=s(126,40,y),k=-2.2+4.8*s(0,.15,t)+wave*sin(PI*t)+f*(flick-4)+sin(14*t+n)*2;
     let x=(w+k+6*g(a0-1.48,.21)*g(y-109,24))*sin(a),b=(A+B)*.5+((A-B)*.5+k-4*f)*cos(a);
     return mm(d*x,y,b-9*f+f*7*sin(n+5*t))
    },r,monk?1:2,rand()<(warden?.24:.08)?gray:hair);
   }
   for(let j=0;j<(monk?8:4);j++){
    let x=rr(39,70)*d,a=rr(183,218),fall=rr(-7,76),drift=rr(-.009,.013);
    let path=[ [x*.48,a,48],[x*.86,171,89-abs(x)*.29],[x,147,100-abs(x)*.51],
      [x*1.21,122,107-abs(x)*.63],[x*1.16+4*d,92,98-abs(x)*.55],[x*1.21+d*2,fall+22,85-abs(x)*.49],[x*1.26+d*2,fall,83-abs(x)*.48] ];
    wet(t=>{let [a,b,c]=point(path,t);return V(a*.001+drift*t,b*.001,c*.001)},rr(.00063,.0021),2,hair,1.55)
   }
  }
  // Wisps crossing the balding crown. The singer has a tonsure.
  if(!monk)for(let i=0;i<11;i++){
   let x0=rr(-48,3),x1=rr(41,57),d=rr(-.44,.34),p=rr(.0012,.0038);
   wet(t=>{
    let x=mix(x0,x1,t),y=214+18*sin(PI*t)-16*t,z=fz(x,y);
    return mm(x,y+4.7*sin(PI*t+d),z-4+7*sin(PI*t)+7*d)
   },p*.31,1,rand()<.27?hair:gray,.82)
  }
  if(warden){
   for(let i=0;i<119;i++){
    let x=rr(-1,1),b=abs(x),a=Math.sign(x),L=rr(36,75)*(1-.41*b),h=1+b*4,
     y=rr(19,38)+43*b**3,ox=x*53,oz=fz(ox,y)-3.4,drift=rr(-10,10),
     path=[[ox*.96,y+7,oz-4],[ox,y,oz],[ox*1.06,17+b*28,98-38*b*b],
       [ox*1.19,1+26*b,103-49*b*b],[ox*1.13+drift*.55,4+10*b*b-L*.53,99-46*b*b],
       [ox+drift,-L+15*b,86-39*b*b]];
    wet(t=>mm(...point(path,t)),rr(.0016,.0048),2,rand()<.36?gray:hair,1.21)
   }
   for(let d of [-1,1])for(let i=0;i<15;i++){
    let x=rr(.3,20),y=rr(66,78),w=rr(27,44),f=rr(-11,14);
    wet(t=>{
     let p=x+(w-x)*t,q=y-(y-30+f)*t*t;
     return fa(p*d,q,1.2+5.4*sin(PI*t))
    },rr(.00094,.0024),1,rand()<.4?gray:hair,1.17)
   }
  }
 }
 // The folds of the hood run over the skull and gather into a split cowl on the nape.
 const hoodTug=monk?group(head,'Hood hinge',0,.19,0):null;
 function hood(){
  const head=group(hoodTug,'Hood',0,-.19,0);
  function p(a,v,offset=0){
   let k=cos(a),x=sin(a),edge=noise(13*x,13*k),wear=noise(43*x,43*k),
    F=sin(7*a+.6*sin(3*v)+sin(a*3+v))+.6*sin(13*a+v*3)+.46*sin(22*a-v*4),
    B=g(a,1),corner=g(abs(a)-1.04,.55),low=g(abs(a)-2.36,.74),
    t=v,spine=point([
     [96,129,103,112],[104,148,114,66],[110,159,107,12],[112,169,93,-54],
     [102,148,69,-106],[84,116,43,-145],[47,73,30,-164],[2,4,24,-176]],t),
    [rx,ry,cy,cz]=spine,E=(1-t)**3,shred=.7*edge+.3*wear,
    G=(4.8*F+1.8*noise(17*x,12*t,3*k)+offset)*(1-.48*t)*(1-.37*B),
    W=G+5*sin(a*3+.4)*sin(2.7*t)-10*B*E+1.25*edge,
    y=cy+(ry+W)*k+(-44*B-81*low+7*corner-47*g(abs(a)-PI,.72))*E+5*F*low*E;
   x=x*(rx+W-11*B*E+13*low*sin(PI*t))+9*t+2*sin(3*a)*E;
   let z=cz+E*(45*B-13*corner-84*low+8*shred-9*k-79*g(abs(a)-PI,.79)-12*g(abs(a)-1.51,.44))-15*E+4*F*low-25*low*sin(PI*t);
   let k0=.79+.146*F+.12*shred+.25*noise(.061*x,.061*y,.057*z)+.09*noise(x*.16,y*.13)
     +.35*g(v,.044)+.26*wear*g(v,.077);
   return tint(mm(x,y,z),shade(max(.28,k0),[1.13,1.06,.96]))
  }
  lathe(head,cloth,186,55,(a,v)=>p(a,v));
  lathe(head,lining,86,13,(a,v)=>tint(p(a,.004+.53*v,-3),.4),true);
  stripe(head,selv,t=>p((t-.5)*TAU,.002),t=>.00176*(.78+.31*sin(127*t)),166,5,.65);
  let prior=state;
  for(let j=0;j<254;j++){
   let a=rr(-PI,PI),f=p(a,.001),b=rr(.006,.041),phase=rr(0,7),
    len=rr(.0014,.0076),bright=rr(.39,.98),dy=rr(-.007,.001);
   stripe(head,rand()<.54?selv:cloth,t=>{
    let pt=p(a+b*t,.001);
    return at(pt,sin(phase+9*t)*.00115+len*sin(a)*t,dy*t+.0014*sin(phase+10*t),.0014*t+.0017*cos(phase+7*t))
   },t=>.00063*(1-.88*t),5,3,bright)
  }
  for(let i=0;i<4;i++){
   let a=rr(-1.71,1.72),L=rr(.039,.24);
   for(let j=0;j<21;j++){
    let h=rr(0,L),x=a+rr(-.046,.046),f=p(x,h,.001);
    stripe(head,selv,t=>p(x+.017*t,h+.008*sin(t*PI),.64),t=>.00057*sin(t*PI),4,3,rr(.34,.96))
   }
  }
  state=prior;
  for(let j=0;j<93;j++){
   let a=rr(-PI,PI),f=p(a,0),l=rr(.003,.022)*(1.3-.59*cos(a)),dx=rr(-.0038,.0038),b=rr(0,7);
   stripe(head,rand()<.36?selv:cloth,t=>at(f,t*dx+.0014*sin(t*9+b),-l*t,.0013*t+.0013*cos(t*6+b)),t=>.00066*(1-.83*t),5,4,rr(.44,.95))
  }
 }
 function throat(){
  function p(a,t,r=0){
   let y=mix(-.082,.164,t),[_,w,b,cz]=profile([[-.082,.148,.118,.008],[-.016,.087,.08,.008],[.04,.058,.06,.021],[.088,.054,.052,.044],[.133,.057,.055,.05],[.167,.044,.041,.045]],y),
    tendon=g(abs(a)-.17-1.2*t,.116),k=.008*tendon+.006*g(a,.19)*g(y-.048,.014)+.0015*sin(y*377)*g(a,.91)+.0016*noise(a*7,y*68);
   return tint(ring(0,y,cz,w+k+r,b+k+r,a),.68+.21*tendon-.28*g(y-.1,.036)+.11*noise(7*a,48*y))
  }
  lathe(neck,skin,70,37,p);
  for(let d of [-1,1])for(let j=0;j<4;j++)stripe(neck,j===1?lip:skin,t=>p(d*(.14+.27*j+.65*t+.04*sin(t*9+j)),.14+.58*t,.0001),
    t=>.00131*sin(t*PI),15,5,j===1?.71:.78)
 }
 function hyoid(){
  // Submandibular plane: hyoid, anterior digastric and the two taut neck cords
  // anchoring the gaunt chin. The lower end tucks into the neck below the cowl.
  function p(a,v,offset=0){
   let [h,y,z,w,l]=profile([[0,-.08,-.103,.045,.055],[.2,-.054,-.082,.054,.052],
    [.38,-.033,-.048,.053,.045],[.57,-.019,-.017,.049,.039],
    [.73,-.008,.013,.043,.031],[.9,.007,.035,.034,.029],[1,.021,.05,.028,.03]],v),
    f=.004*g(abs(a)-.61-.43*v,.13)+.0023*g(a,.19)+.00126*sin(9*a+2*v)+.00085*sin(16*a+v*1.6)+.00091*noise(7*a,27*v),
    k=.57+.18*noise(7*a,14*v)+.082*sin(9*a+4*v)+.08*sin(17*a+2*v);
   let back=.5-.5*cos(a);return tint(ring(0,y+.045*back,z-.046*back,w+f+offset,l+f+offset,a),k)
  }
  lathe(head,skin,49,32,p);
  for(let d of [-1,1])stripe(head,skin,t=>p(d*(.42+.59*t),.15+.81*t,.00016),t=>.0021*sin(PI*t),20,6,.68)
 }
 dermis();locks();throat();if(monk){hyoid();hood()}
 // Fold fields are independent at each layer. The shorter over-robe gathers at the belt
 // and flows diagonally across the planted knee, exposing the torn underlayer.
 function folds(a,y,k=0){
  let x=a+.046*sin(5*a+2.7*y+k)+.024*sin(7*a-5.8*y+3*k)+.027*sin(3*a+9*y+1.4*k),
   b=sin(9*x+1.8*k+1.13*y),c=sin(15*x+k-2.9*y),d=sin(23*x+5*k-3*y),
   v=.74*b+.36*c+.24*d+.19*cos(33*x+7*y+5*k)+.093*sin(49*x-9*y+3.1*k);
  return v-.51*pow(.5-.5*c,4)-.21*pow(.5-.5*d,4)
 }
 function hem(a,k=0){
  let h=sin(9*a+3*k)+.63*sin(17*a+1.7*k+.5*sin(a*5))+.37*sin(31*a-2*k)+.21*cos(63*a+k);
  return h*.47+noise(sin(a)*18,cos(a)*18,k)*.62+noise(sin(a)*54,cos(a)*54,k)*.52
 }
 function stain(p,a,t,phase,fold=0){
  let grain=noise(34*p.x,16*p.y,27*p.z+phase),
   dirt=noise(18*p.x+phase,13*p.y,13*p.z)+.49*noise(49*p.x,67*p.y,56*p.z),
   streak=noise(70*sin(a),70*cos(a)+phase,p.y*4),
   sand=noise(165*p.x,140*p.y,165*p.z),k=.92+.19*grain+.122*streak+.157*fold+.16*sand+.12*dirt,
   wet=.42*g(t,.167)*(.52+.3*grain+.5*dirt),moss=clamp(.24+.4*dirt-.29*streak),
   worn=(.35+.46*dirt+.42*grain)*g(t,.055);
  return tint(p,shade(max(.16,k-wet+worn),[1+.145*moss+.24*worn,1+.07*moss+.08*worn,1-.085*moss-.13*worn]))
 }
 // Pull loose warp yarns out of the worn hem. Uneven tufts, partial loops and
 // short curling strips break up a clean polygonal edge at close viewing distances.
 function unravel(o,m,surface,lo,hi,holes,gravity,density,span){
  let prior=state;
  for(let i=0;i<density;i++){
   let a=rr(lo,hi),w=rr(.007,.062),height=rr(.005,span),U=rr(-.009,.009),V0=rr(-.007,.007),wave=rr(-1.6,1.9);
   if(holes(a,.008)||holes(a-w,.015)||holes(a+w,.015))continue;
   let P=surface(a,0),dy=gravity.clone();
   if(o===drapery&&P.y<height+.002)height=.68*max(.001,P.y);
   if(i%3===0){
    let h=rr(.006,.026),k=rr(.36,.86),wick=rand()<.31?selv:m;
    grid(o,wick,2,6,(u,v)=>{
     let x=2*u-1,p=surface(a+w*x*(1-.86*v),h*(1-v));
     p.addScaledVector(dy,height*v*(1+.21*x));
     p.x+=v*(U+.0025*sin(v*9+wave)+.003*x*cos(v*5));
     p.z+=v*(V0+.0024*cos(v*8+wave)+.002*x*sin(v*5));
     return tint(p,k+.14*sin(x*4.3+v*5))
    },true)
   }
   let n=1+(i%3);
   for(let j=0;j<n;j++){
    let f=surface(a+rr(-w,w),.003),r=rr(.00037,.00094),l=height*rr(.48,1.17);
    stripe(o,j%2?m:selv,t=>{
     let p=f.clone().addScaledVector(dy,l*t*(i%9?1:1-.73*t*t));
     p.x+=t*(U+.0033*sin(7*t+wave+j*.45));p.z+=t*(V0+.0029*cos(9*t+wave+.31*j));
     return p
    },t=>r*(1-.89*t),4,3,rr(.45,1.07))
   }
  }
  state=prior
 }
 function scraps(o,m,p,opts={}){
  let {n=143,k=44,from=-PI,to=PI,holes=16,fray=36,edge=.001,drop=.04,flip=false,closed=true,tear=true,gravity=V(0,-1,0)}=opts,
   span=to-from,A=u=>mix(from,to,u),tears=[];
  for(let i=0;i<holes;i++){
   let size=rr(.009,.058),l=rr(.048,.22);
   tears.push([rr(from+.016,to-.016),i%4?rr(-.038,.017):rr(.13,.74),size,l*(i%4?1:.56),rr(-.56,.54),rr(.8,2.4)])
  }
  function hole(a,t){
   if(!tear||t>.9)return false;
   for(let [x,y,w,h,f,r] of tears){
    let u=t-y;if(abs(u)>h)continue;
    let v=a-x-u*f;if(abs(v)>w*1.7)continue;
    if(pow(abs(v)/w,r)+pow(abs(u)/h,1.3)+noise(a*47,t*53)*.39<1)return true
   }return false
  }
  grid(o,m,n,k,(u,v)=>p(A(u),v),flip,closed,(u,v)=>hole(A(u),v));
  unravel(o,m,p,from,to,hole,gravity,floor(.74*fray),drop*.89);
  // Discontinuous stitching preserves the actual slits in silhouette.
  function rim(a,b,fn,count,r){
   let pts=[];
   for(let j=0;j<=count;j++){
    let u=mix(a,b,j/count),pt=fn(u);
    if(pt)pts.push(pt);
    if(!pt||j===count){
     if(pts.length>1)line(o,selv,pts,r,rr(.38,.83),4);
     pts=[]
    }
   }
  }
  if(edge)rim(from,to,a=>!hole(a,.015)&&p(a,0),n,edge);
  if(!closed)for(let a of [from,to])rim(0,1,t=>!hole(a,t)&&p(a,t),k,edge*.74);
  let loose=[];
  for(let [x,y,w,h,f,r] of tears){
   for(let d of [-1,1]){
    let start=max(0,y-h);
    rim(start,y+h,t=>{
     let a=x+(t-y)*f+d*w*pow(clamp(1-pow(abs(t-y)/h,1.3)),1/r);
     if(a<from||a>to)return null;
     let pp=p(a,t);if(t===start)loose.push(pp);
     return pp
    },max(3,floor(k*h)),edge*.69)
   }
  }
  for(let j=0;j<fray;j++){
   let a=rr(from,to),f=rand()<.22&&loose.length?loose[floor(rand()*loose.length)]:p(a,.002),
    L=drop*rr(.21,1.6),b=rr(-.23,.23),d=rr(-.31,.31),n=rr(0,8),r=rr(.00037,.00145);
   if(hole(a,.005))continue;
   stripe(o,rand()<.65?selv:m,t=>{
    let x=b*L*t+.0021*(sin(n+t*9)-sin(n)),z=d*L*t+.0018*(cos(n+11*t)-cos(n));
    return at(f,x,0,z).addScaledVector(gravity,L*t*(.83+.14*sin(n+5*t)))
   },t=>r*(1-.83*t),6,4,rr(.42,.91))
  }
 }
 const leftX=variant(-.207,-.129,-.239),rightX=variant(.147,.12,.171),step=variant(.158,.088,.123);
 function skirt(a,y,off=0,layer=0){
  let [_,rx,rz,z]=profile([[0,.294,.209,-.041],[.16,.286,.212,-.024],[.37,.266,.21,.002],
    [.59,.248,.199,.018],[.8,.219,.168,.013],[.916,.191,.15,.003],[1.04,.151,.117,.001],[1.16,.149,.112,0]],y);
  if(cantor){rx*=.901;rz*=.945}
  if(warden){rx*=1.032;rz*=1.029}
  let l=hipY-y,q=s(.06,.97,l),theta=a+layer*(.038-.142*q),
   gather=g(y-hipY,.12),front=g(a+.68,.48),knee=g(y-.586,.224),
   ridge=g(a+.72,.24),water=.009*g(y-.12,.15),
   f=folds(theta+.23*l+layer*.17*sin(2*a+l),l,.83*layer),
   twist=sin(46*l+3*a+sin(7*a)),
   r=off+(.012+.008*q)*f+.007*twist*gather+.003*noise(sin(a)*33,cos(a)*33,y*21),
   R=(.088*knee+.062*g(y-.21,.29))*front*(cantor?.67:1);
  r+=R+.008*ridge*knee+water*noise(7*a,11*y)-.022*g(a-.18,.28)*g(y-.51,.27);
  let p=ring(-.018*q,y,z,rx+r,rz+r,theta);
  p.z+=.021*front*q*sin(y*13)+.014*front*q;
  return p
 }
 function habit(){
  for(let layer=0;layer<3;layer++){
   let rise=variant(.426,.186,.39),base=variant(.109,.059,.148)+layer*variant(.166,.177,.157);
   function p(a,v){
    let q=a+.019*sin(9*a+1.64*layer)+.011*cos(21*a),
     peak=rise*g(q+.757-.119*layer,.27+.12*layer),
     b=(.035+layer*.011)*hem(q,layer)+.027*sin(q*4)+.032*sin(q*3.1+layer),
     h=clamp(base+peak+b,.03,.881),top=hipY+.033-.018*layer,
     y=mix(h,top,v),flow=.019*sin(5*a+7*v)*(1-v)+.032*layer*(1-v),
     f=folds(a+(hipY-y)*.23,hipY-y,.83*layer),taper=g(v-1,.154),
     r=layer*(.019-.015*taper)+.009*g(v,.061)-.003+(.006+.003*layer)*sin(a*16+v*5)*g(v,.22);
    let pos=skirt(a+flow,y,r,layer);
    let rr=stain(pos,a,v,3+layer,f);
    if(layer===0)rr.c=shade(.77,rr.c);
    else if(layer===1)rr.c=shade(.91,rr.c);
    return rr
   }
   scraps(drapery,layer===0?lining:cloth,p,{n:layer===2?191:175,k:layer===0?53:57,
    fray:layer===2?111:74,drop:layer===0?.025:.063,holes:layer===2?41:27,edge:.00127});
  }
  // Individually hanging streamers at the sides, each with a separate root and split.
  for(let j=0;j<8;j++){
   let a0=[-2.84,-1.92,-1.56,-.21,.36,1.19,1.73,2.44][j]+rr(-.116,.116),
    length=rr(.552,.907),w=rr(.1,.233),drift=rr(-.39,.31),arch=rr(-.028,.024);
   function p(a,v){
    let q=a0+a*(1+.45*v)+drift*(1-v)+.049*sin(PI*v*2+j),t=1-v,
     y=hipY-(length+.061*hem(a*1.6,j)+.076*sin(7*a+j))*t,
     r=.002+.031*s(0,.27,t)+.01*sin(4*PI*t+j)+.012*sin(19*a+.55*sin(v*7))+.027*t*t+arch*t,
     pos=skirt(q,max(.032,y),r,1);
    return stain(pos,q,v,j+4,folds(q,y))
   }
   scraps(drapery,j%3?cloth:lining,p,{n:13,k:37,from:-w,to:w,closed:false,holes:3,fray:9,drop:.042,edge:.00092})
  }
 }
 function trunk(a,y,off=0,ruffle=1){
  let [_,rx,rz,z]=profile([[-.064,.165,.123,0],[.008,.146,.119,0],[.065,.149,.116,-.005],
    [.162,.16,.118,-.014],[.27,.177,.132,-.016],[.356,.203,.134,-.023],[.4,.225,.124,-.023],
    [.438,.217,.112,-.017],[.462,.185,.098,-.011],[.494,.084,.071,.007],[.51,.05,.058,.018]],y);
  rx*=variant(1,.927,1.083);rz*=variant(1,.955,1.102);
  let f=folds(a+.41*y+sin(4*a+5*y)*.024,y,1),
   pinch=g(y-.065,.094),crease=sin(y*103-5*a+.81*sin(a*4+10*y)),
   shoulder=g(y-.391,.092)*g(abs(a)-1.44,.45),r=off+ruffle*(.009*f+.011*pinch*crease+.004*sin(y*45+4*a)+.0018*noise(a*26,y*48));
  return ring(0,y,z,rx+r+.011*shoulder,rz+r,a)
 }
 function cassock(){
  lathe(body,cloth,112,63,(a,t)=>{
   let y=mix(-.037,.51,t),pos=trunk(a,y);
   return stain(pos,a,t,6,folds(a,y))
  });
  // Pilgrim mantle: two ragged shoulder layers with distinct drape.
  for(let j=0;j<2;j++){
   function p(a,v){
    let k=cos(a),wing=g(abs(a)-1.52,.62),chest=g(a,.63),back=g(abs(a)-PI,.78),
     low=(warden?.265:.221)-(warden?.031:.089)*chest-.058*back+.052*wing+j*.048+.037*hem(a,j+.5),
     y=mix(low,.488,v)+.021*sin(a*3+1)*v,
     f=folds(a+.12*sin(2*a+v*2),y*1.81,j),
     R=.021+j*.017+.017*f+.009*noise(sin(a)*19,cos(a)*19,y*4)*g(v,.36),
     pos=trunk(a,y,R*(1-.62*v),.47);
    pos.x+=sin(a)*wing*(.129*g(y-.257,.117)+.041*(1-v));
    pos.z+=(.012*chest+.042*wing)*k*(1-v)+.017*j*k*wing;
    if(j&&cantor)pos.y+=.043*(1-v);
    let r=stain(pos,a,v,j+7,f);
    if(cantor&&!j)r.c=shade(.82,r.c);
    return r
   }
   if(!warden||j===0)scraps(body,j?cloth:lining,p,{n:159,k:31,holes:27,fray:66,drop:.049,edge:.00106})
  }
  // The cowl is built from three densely rolled, collapsed fabric loops over the clavicles.
  for(let j=0;j<(warden?2:3);j++){
   function cowl(a,v){
    let front=g(a,.85),back=g(abs(a)-PI,.72),side=g(abs(a)-1.6,.72),q=1-v,
     y=.483-.061*q-.017*j+.016*side-.061*back-front*(warden?.067+.023*q+.013*j:cantor?.091+.022*q+.016*j:.13+.044*q+.033*j)
       +.012*sin(5*a+.85*j)+.007*sin(9*a+v),
     F=sin(9*v+.5*sin(6*a))+.51*sin(19*v+3*a)+.3*sin(27*v-3*a),
     R=.007*F+.006*folds(a,y,j)+.0016*noise(sin(a)*31,cos(a)*31,y*36),
     rx=.093+.021*j+.032*q+.017*side+R,rz=.091+.017*j+.032*q+R,
     pos=ring(0,y,.009,rx,rz,a);
    pos.z+=front*(.035-.011*j);
    return stain(pos,a,v,2*j+.1,F)
   }
   lathe(body,j===1?lining:cloth,116,18,(a,v)=>cowl(a,v));
   stripe(body,j===1?selv:cloth,t=>cowl((t-.5)*TAU,.015),t=>.00234+.00038*sin(98*t),127,6,j===1?.64:.91);
  }
 }
 habit();cassock();
 // Narrow boots with a raised welt, cracked uppers and a pair of wound ankle straps.
 let legs=[];
 function foot(d){
  let x=d<0?leftX:rightX,z=d<0?step:-.054,
   boot=group(root,d<0?'Left boot':'Right boot',x,0,z);
  boot.rotation.y=d*variant(d<0?.29:.48,d<0?.144:.53,d<0?.37:.56);
  let profileBoot=[[0,.052,.203,-.063],[.008,.058,.211,-.066],[.025,.059,.213,-.067],
    [.031,.057,.208,-.063],[.039,.056,.209,-.064],[.063,.055,.202,-.064],[.08,.054,.184,-.061],
    [.093,.052,.127,-.06],[.104,.05,.077,-.055],[.131,.046,.054,-.052],
    [.157,.044,.046,-.05],[.179,.048,.045,-.049],[.183,.047,.044,-.047]];
  function shape(a,y,r=0){
   let [_,w,b,h]=profile(profileBoot,y),k=cos(a),t=sin(a),
    vamp=g(y-.102,.038),R=r+(.0016*sin(a*4+5*y)+.0023*sin(y*271+5*a)+.0017*noise(a*4,63*y))*s(.031,.062,y),
    Z=(b+h)*.5+((b-h)*.5+R)*width(k,.83),arch=g(Z-.037,.05)*s(.037,.013,y),
    X=(w+R)*width(t,.81)*(.796+.22*s(.045,.109,Z))-.008*d*s(.098,.199,Z);
   return V(X,max(0,y+.012*arch+.008*vamp*k*k*sin(a*4)),Z)
  }
  lathe(boot,leatherDark,54,9,(a,t)=>tint(shape(a,.034*t,.00091*sin(t*16)),.71+.28*t));
  lathe(boot,leatherDark,36,3,(a,t)=>{let p=shape(a,0);p.x*=t;p.z=(p.z-.042)*t+.042;return p});
  lathe(boot,leather,56,31,(a,t)=>{
   let y=mix(.029,.181,t),p=shape(a,y);
   return tint(p,.74+.16*noise(36*p.x,39*p.z,62*y)+.17*noise(77*p.z,52*p.x)-.24*g(p.z-.05,.044))
  });
  for(let j=0;j<3;j++)stripe(boot,j===1?leather:leatherDark,t=>shape(TAU*t,[.015,.026,.031][j],.0014),.0025,56,5,.95);
  for(let i=0;i<35;i++)stripe(boot,cord,t=>shape(TAU*(i+.73*t)/35,.0317,.00166),.00086,3,4,.55);
  for(let j=0;j<3;j++){
   let base=.037+j*.019;
   function strap(t,v){
    let a=(t-.5)*3.76;
    return shape(a,base+(.004+.024*j)*cos(a)+.008*v+.024,.0036)
   }
   grid(boot,leatherDark,27,5,strap);
   stripe(boot,leather,t=>strap(t,.5),.0022,24,6,1.3);
   for(let dir of [0,1]){
    let side=a=>strap(dir?.89-a:.11+a,.53);
    let p=side(0);
    bead(boot,chain,p,.0037,.0034,.0032,.84,7)
   }
  }
  for(let j=0;j<3;j++){
   let band=(a,t)=>shape(a,.098+.027*j+.022*t+(.013-.002*j)*sin(a+j*2.7),.003+j*.001);
   lathe(boot,j===2?leather:leatherDark,39,4,band);
   for(let v of [.07,.95])stripe(boot,leather,t=>band(t*TAU,v),.00127,43,5,1.05)
  }
  ov(boot,chain,V(.047*d,.164,.019),V(d,0,.4).normalize(),V(0,1,0),.014,.016,.0024,.49);
  let ankle=V(x,.131,z),knee=V(d*variant(.146,.125,.176),.535,d<0?variant(.16,.11,.14):.034),joint=V(d*.096,hipY-.106,-.003),
   calf=group(root,'Tibia'),thigh=group(root,'Femur');
  legs.push({d,ankle,knee,joint,boot,bootYaw:boot.rotation.y,calf,thigh});
  sweep(thigh,lining,19,23,t=>{
   let p=knee.clone().lerp(joint,t),r=.056+.026*t+.005*sin(14*t);
   return [p,r,r*1.1]
  },(a,t)=>.62+.13*folds(a,t),V(1,0,0),(a,t)=>1+.049*folds(a,t));
  bead(calf,lining,knee,.062,.07,.07,.77,15);
  const shin=(a,t,r=0)=>{
   let [_,w,l]=profile([[0,.036,.034],[.15,.039,.037],[.35,.045,.045],[.58,.052,.06],
    [.77,.048,.052],[.85,.049,.051],[1,.062,.068]],t),
    h=sin(5*a+2*t)+.64*sin(9*a-.75*t)+.38*sin(12*a+t)-.41*sin(17*a+1.23*t),
    b=.00278*h+.0011*noise(a*7,21*t)+.004*g(a-.18*d,.25),
    p=ring(mix(x,knee.x,t),mix(.131,knee.y,t),mix(z,knee.z,t)-.015*sin(PI*t),w+b+r,l+b+r,a);
   return tint(p,.69+.13*h+.11*noise(a*7,31*t))
  };
  lathe(calf,skin,43,32,shin);
  for(let j=0;j<5;j++){
   stripe(calf,j===1?lip:skin,t=>shin(-.8+j*.36+d*.3*t+.09*sin(8*t+j),.067+t*.83,0),
    t=>(j===1?.00065:.00158)*sin(PI*t),23,6,.83)
  }
  function breech(a,t){
   let T=.46+.089*hem(a,d),v=mix(T,1.08,t),p=shin(a,min(1,v),.009+.004*folds(a,t)+.003*sin(47*v+5*a));
   p.y+=max(0,v-1)*.41;
   return stain(p,a,t,9,folds(a,t))
  }
  scraps(calf,lining,breech,{n:53,k:17,fray:20,holes:7,drop:.02,edge:.0009});
  for(let j=0;j<2;j++){
   let band=(a,v)=>shin(a,.108+.096*j+.064*v+.029*sin(a*2+2*j),.003);
   lathe(calf,leather,32,4,band);
   stripe(calf,leatherDark,t=>band(t*TAU,.96),.0012,37,5)
  }
 }
 foot(-1);foot(1);
 function braid(o,fn,r,length,n=3,detail=1){
  let steps=max(8,floor(length*135*detail));
  for(let i=0;i<n;i++){
   let S=V(0,1,0),V1=V(1,0,0),prev;
   sweep(o,cord,steps,6,t=>{
    let p=fn(t),D=fn(min(1,t+.002)).sub(fn(max(0,t-.002))).normalize();
    if(!prev)prev=abs(S.dot(D))>.85?V1:S;
    let B=prev.clone().cross(D).normalize(),A=D.clone().cross(B).normalize();prev=A;
    let a=TAU*(i/n+length*t*16.5);
    return [axes(p,A,B,.51*r*sin(a),.51*r*cos(a)),r*.54]
   },(x,t)=>.79+.18*cos(x*3+t*length*146)+.11*sin(t*length*31+i))
  }
 }
 function monkBelt(){
  const body=waist;
  let wrap=(a,j=0)=>ring(0,.019-.032*sin(a)+.009*cos(2*a)+.0145*j*sin(.5*a+1.76)+.004*sin(3*a+j),
    .002,.179+.0025*j,.148+.0026*j,a);
  // A crushed wool sash beneath the braided cords.
  lathe(body,lining,86,11,(a,v)=>{
   let p=wrap(a);p.y+=.087*(v-.5);
   let k=-.007+.005*sin(14*v+3*a)+.004*sin(8*a+v*5);p.x+=k*sin(a);p.z+=k*cos(a);
   return stain(p,a,v,8)
  });
  for(let j=-1;j<2;j++)braid(body,t=>wrap(t*TAU,j),.0111,1.05,3,1.33);
  let knot=wrap(.61,1);knot.z+=.008;knot.y-=.008;
  function ball(p,r,target=body){
   for(let i=0;i<3;i++){
    let f=i*PI/3;
    braid(target,t=>{let q=TAU*t;return at(p,r*(.83*sin(q)*cos(f)+.38*sin(2*q)),r*(sin(q)*sin(f)+.25*cos(3*q)),r*.82*cos(q))},r*.337,TAU*r,3,1.36)
   }
  }
  ball(knot,.029);
  for(let j=0;j<2;j++){
   let len=j?.54:.409;
   let end=t=>at(knot,.014*sin(t*5+1)+j*.029-.024+.032*t,-len*t,
     .014+.151*s(0,.64,t)+.011*sin(t*6+j)+.026*t);
   braid(ornaments,end,.0106,len,3,1.52);
   if(j===1)ball(end(.53),.021,ornaments);
   ball(end(.975),.021,ornaments);
   for(let k=0;k<14;k++){
    let p=end(1),a=k*2.83,L=rr(.034,.079),w=rr(.009,.021);
    stripe(ornaments,cord,t=>at(p,w*(.3+t)*sin(a)+.002*sin(7*t+a),-L*t,w*t*cos(a)+.002*cos(9*t+a)),t=>.00227*(1-.83*t),9,5,rr(.52,1.08))
   }
  }
 }
 if(monk)monkBelt();
 // Palm, extensor tendons, metacarpals and five articulated digits.
 function hand(o,d,gesture){
  let thumb=-d,reach=gesture===1,prayer=gesture===2;
  const palm=(a,t,r=0)=>{
   let [_,w,b,h]=profile([[-.02,.016,.013,0],[-.008,.022,.017,0],[.006,.025,.018,0],[.027,.031,.0165,-.001],
    [.047,.038,.0164,-.002],[.078,.041,.013,-.003],[.092,.04,.0116,-.004],[.1,.035,.007,-.006],[.105,.013,.003,-.008]],t),
    x=width(sin(a),.84)*w*thumb,
    head=g(t-.091,.012),T=.0016*sin(x*296+.9*t)*cos(a)*g(t-.064,.044),
    flex=.0039*g(x-.021,.011)*g(t-.041,.023),
    z=width(cos(a),.73)*(b+.63*T+head*.0017+r)+.00077*noise(x*72,t*103)-.61*flex+h+.0043*head*(.55-.45*cos(x*PI/.01))*s(0,.61,cos(a)),
    y=-t+g(t-.101,.021)*(x<0?-.33*x:.108*x)+.0015*g(t-.1,.012)*cos(x*PI/.01);
   return tint(V(x*thumb,y,z),.684+.21*noise(73*x,66*t,37*z)+.083*T*525+.081*noise(217*x,105*t,117*z))
  };
  lathe(o,skin,58,43,(a,v)=>palm(a,mix(-.019,.112,v)),true);
  function digit(nodes,r0,kind,X=V(1,0,0)){
   let ph=nodes.length-1,axis=i=>nodes[i].clone().sub(nodes[i-1]).normalize(),nailX=X.clone(),
    path=nodes.map((p,i)=>[p.x,p.y,p.z]);
   const center=t=>V(...point(path,t));
   const rad=t=>{
    let u=t*ph;
    return r0*(1.081-.29*t+.138*g(u-1,.25)+.12*g(u-2,.22)-.081*g(u-.55,.22)+.089*g(u-2.67,.19))*s(1,.931,t)**.43
   };
   sweep(o,skin,27,11,t=>[center(t),rad(t),rad(t)*.95],(a,t)=>{
    let k=.796-.14*g(t-.407,.052)-.137*g(t-.726,.043)-.17*t+.1*cos(a*3+9*t)+.111*noise(sin(a)*4,21*t);
    return shade(k,[1,.945-.09*t,.94-.08*t])
   },X,(a,t)=>1+.046*sin(a*3+t*4)+.04*cos(a*5-t*8));
   let D=axis(ph),B=D.clone().cross(nailX).normalize(),A=B.clone().cross(D).normalize();
   if(kind===4&&B.z<-.4){B.negate();A.negate()}
   let tip=t=>center(.765+.215*t);
   grid(o,nail,8,7,(u,t)=>{
    let a=(2*u-1)*.86,w=.95-.11*t-.13*g(t,.24),r=rad(.79+.16*t);
    let p=axes(tip(t),A,B,sin(a)*.87*r*w,cos(a*.77)*(.00083+.959*r));
    p.addScaledVector(D,.00134*t-.00168*(2*u-1)**2);
    return tint(p,shade(.434+.27*t+.11*cos(15*u),[1,.92,.89]))
   },true);
   for(let j=1;j<ph;j++){
    let E=axis(j),Y=E.clone().cross(X).normalize(),A=Y.clone().cross(E).normalize();
    for(let k=0;k<2;k++){
     let t=j/ph-.034*k;
     stripe(o,crease,u=>{
      let a=(u-.5)*2.24;
      return axes(center(t),A,Y,sin(a)*rad(t)*.968,cos(a)*rad(t)*.937)
     },u=>.00032*sin(PI*u),9,4,.81)
    }
   }
  }
  for(let i=0;i<4;i++){
   let x=[.0289,.0095,-.0095,-.0278][i]*thumb,
    y=-[.088,.093,.088,.079][i],len=[.085,.095,.086,.07][i],
    flex=reach?[.26,.49,.36,.19][i]:prayer?[.55,.687,.791,.867][i]:[.16,.22,.33,.41][i],
    spread=(1.34-i)*thumb*(reach?.237:prayer?.161:.079),curve=reach?[.482,.757,.64,.528][i]:prayer?.723:.376,
    start=V(x,y,-.004-abs(x)*.04),a=flex,
    nodes=[start.clone()];
   for(let j=0;j<3;j++){
    let h=len*[.425,.315,.26][j];
    nodes.push(at(nodes[j],h*sin(spread),-h*cos(a)*cos(spread),-h*sin(a)*cos(spread)));
    a+=curve*(j?.78:1)
   }
   digit(nodes,[.009,.0094,.0089,.008][i],i);
   
   let tendon=t=>{
    let w=mix(.018,.041,t),X=x*(.38+.62*t)+.0023*sin(6*t+i),
     a=asin(clamp(X/w,-.93,.93)),f=.001-t*y,
     p=palm(a,f);p.z+=-.00045+.00034*sin(11*t+i);
    return p
   };
   stripe(o,skin,tendon,t=>.00154*pow(sin(PI*t),.55),22,6,.73);
   if(i!==3)stripe(o,crease,t=>at(tendon(t),-.0045*thumb,.00089*sin(7*t),.00019),
    t=>.00061*sin(PI*t),15,4,.95)
  }
  let x=thumb,z=prayer?-.011:reach?-.016:-.029;
  let a=V(.022*x,-.025,-.009),b=V(.044*x,-.046,z),
    c=V((reach?.063:.054)*x,-.071,z-.02),
    f=V((reach?.068:prayer?.052:.047)*x,-.095,z-.032);
  digit([a,b,c,f],.012,4,V(.72,0,-.63*thumb).normalize());
  tube(o,skin,[[.012*thumb,-.012,-.003,.009],[.018*thumb,-.032,-.01,.018],
   [.031*thumb,-.051,z*.92,.0151],[.044*thumb,-.06,z-.004,.007]],.74,11,4);
  // A forked vein fading into the tendons.
  for(let j=0;j<3;j++)stripe(o,lip,t=>palm((.23*j-.32)*d+.094*sin(9*t+j),.016+.056*t,.00051),
   t=>.00053*sin(t*PI),13,4,.79)
 }
 let arms=[];
 function arm(d){
  let shoulder=group(body,d<0?'Left shoulder':'Right shoulder',d*variant(.211,.199,.239),.39,-.009),
   elbow=group(shoulder,'Elbow',0,-.323,0),wrist=group(elbow,'Wrist',0,-.272,0),
   raised=monk&&d<0||cantor,gesture=cantor?2:raised?1:0;
  let list={shoulder,elbow,wrist,d};arms.push(list);
  // Upper-sleeve head is rounded over the humerus.
  for(let j=0;j<2;j++){
   function upper(a,v){
    let h=.306+.027*hem(a,j)-j*.068+.022*cos(2*a+d),
     y=mix(-h,.052,v),
     [_,r]=profile([[-.462,.103],[-.34,.096],[-.254,.083],[-.151,.075],[-.056,.08],[0,.077],[.045,.044],[.052,.011]],y),
     f=folds(a+.51*y,y*3,j+3),r1=r+.011*f+.004*sin(y*86-4*a)+j*.014*(1-v)+.003*noise(cos(a)*11,y*61),
     pos=ring(.004*d,y,-.004*(1-v),r1,r1*(1.17-.23*v),a);
    return stain(pos,a,v,j+10,f)
   }
   scraps(shoulder,j?cloth:lining,upper,{n:72,k:28,holes:12,fray:28,drop:.03,edge:.00107})
  }
  function armSkin(a,t,r=0){
   let [_,width,depth,slope]=profile([[-.04,.04,.044,.002],[0,.041,.043,0],[.054,.045,.045,0],
    [.096,.042,.04,-.003],[.148,.033,.031,-.003],[.226,.022,.021,0],[.248,.023,.02,0],[.266,.022,.018,0],[.274,.019,.016,0],[.283,.017,.016,0]],t),
    angle=a+d*(.63-2.6*t),q=sin(5*angle+.3)+.63*cos(8*angle+1.6)+.37*sin(13*angle+t*2)+.18*cos(22*a+t*7),
    R=r+.00188*q+.00077*noise(9*sin(a),74*t,4*cos(a)),
    p=ring(0,-t,slope,width+R,depth+R,a);
   return tint(p,.74+.097*q+.162*noise(sin(a)*8,t*72,cos(a)*8)-.26*g(t-.082,.062))
  }
  lathe(elbow,skin,49,32,(a,t)=>armSkin(a,mix(-.031,.277,t)),true);
  for(let j=0;j<9;j++){
   let angle=rr(-2.2,2.2);
   stripe(elbow,j%3?skin:crease,t=>armSkin(angle+.27*d*t+.081*sin(t*9+j),.064+.211*t,.00025),
    t=>(j%3?.00168:.00066)*sin(t*PI),16,5,.79)
  }
  // Weighted bell sleeves drape below the arm. Gravity is transformed into the raised
  // forearm's local frame, leaving an open cuff all the way around the wrist.
  for(let j=0;j<2;j++){
   let m=j?cloth:lining;
   function cuff(a,v){
    let low=(1-cos(a))*.5,under=low**1.16,
     L=variant(.183,.235,.153)-.043*j,
     drop=raised?variant(.218,.369,.17):.083,
     rag=.016*hem(a,.55*j)+.017*sin(5*a+2*j),
     y=mix(-L-rag,.039,v)-(raised?-.016:.086)*under*(1-v),
     f=folds(a-.34*v,v*.52,j+1),r=.066+.023*(1-v)+.009*f+.009*j+.003*sin(v*17-4*a),
     p=ring(.008*sin(3*a+v*1.7),y,-.008*(1-v),r,r*(raised?.87:1),a);
    if(raised){
     let G=under*(drop+rag)*pow(1-v,.841);
     p.z-=G*(cantor?(d<0?.887:.827):.985);
     p.y+=G*(cantor?(d<0?.527:.647):.26);
     p.x+=d*G*(cantor?.059:.06)+.0081*sin(a*17+.9*v)*under
    }else{
     p.x+=d*.017*(1-v);
     p.y-=.024*sin(a*4+v*2)*(1-v)
    }
    return stain(p,a,v,j+3.1,f)
   }
   scraps(elbow,m,cuff,{n:89,k:24,fray:48,holes:16,drop:raised?.065:.038,edge:.0011,gravity:raised?V(0,cantor?.56:.19,-.87):V(0,-1,0)});
   if(j===1&&cantor){
    for(let k=0;k<2;k++)stripe(elbow,k===0?stole:brass,t=>cuff((t-.5)*TAU,.08+.029*k),k===0?.0032:.00146,111,6,.78)
   }
  }
  hand(wrist,d,gesture)
 }
 arm(-1);arm(1);
 // Overlapping iron scales. Every scale has its own hammered crown, worn edge, rivets
 // and scattered rust islands. The lower rows flare over the gathered wool.
 function scaleMail(o,p,cols=8,rows=6,large=false){
  let seed=rr(1,12),color=rr(.57,1.18),tilt=rr(-.006,.006),hook=rr(.011,.026),tip=rr(.006,.012);
  function scale(u,v,offset=0){
   let x=2*u-1,w=x*(1-.097*g(v,.24)-.051*g(v-1,.12)),grain=noise(x*6,7*v,seed),
    chip=.00126*(1-v)*grain,
    y=(1-v)*(hook*pow(abs(x),1.68)+tilt*x+chip+.0026*sin(x*5+seed))+.0021*grain,
    r=offset+.006+tip*(1-v)+.0037*(1-x*x)+.0018*grain+.0019*g(v-.09,.06)-.0007*g(abs(x)-.77,.075);
   return p(w,v,r,y)
  }
  grid(o,steel,cols,rows,(u,v)=>{
   let x=u*2-1,P=scale(u,v),n=noise(6*x,8*v,seed),blot=noise(2.8*x,4*v,seed),
    rust0=clamp(1.58*(blot*.72+.34*n+.27*g(v,.2)+.16*abs(x)-.19)),
    k=color*(.79+.16*n+.14*blot+.33*g(v,.097)+.25*g(abs(x)-.98,.11)-.53*g(v-1,.23)),
    C=[.84+1.68*rust0,.91-.12*rust0,1.023-.61*rust0];
   return tint(P,shade(k,C))
  });
  stripe(o,rand()<.26?rust:chain,t=>scale(t,.013,.00012),.00127,cols,4,.72);
  for(let i=0;i<2;i++){
   let x=i?.792:.208,v=rr(.27,.53),r=large?.00315:.0024;
   if(rand()<(large?.06:.27))continue;
   bead(o,rand()<.46?rust:chain,scale(x,v,.001),r,r,r,.81,6)
  }
  for(let i=0;i<(large?4:2);i++){
   let x=rr(.04,.91),y=rr(.055,.79),r=rr(.0014,.0055);
   if(rand()<.21)continue;
   let a=scale(x,y,.00063),b=scale(x+.045,y+.037,.00098),c=scale(x+.07,y+.069,.0004);
   line(o,rust,[a,b,c],t=>r*(.13+.73*sin(PI*t)),rr(.48,1.15),5,1)
  }
 }
 function collarChain(o,fn,r=.0044,pitch=.031,twist=0){
  let samples=[{t:0,d:0,p:fn(0)}],length=0;
  for(let j=1;j<=190;j++){
   let p=fn(j/190);length+=p.distanceTo(samples[j-1].p);
   samples.push({t:j/190,d:length,p})
  }
  let n=max(1,Math.round(length/pitch));
  const sample=u=>{
   let x=clamp(u)*length,j=1;while(j<190&&samples[j].d<x)j++;
   let a=samples[j-1],b=samples[j];
   return a.p.clone().lerp(b.p,clamp((x-a.d)/(b.d-a.d||1)))
  };
  for(let j=0;j<n;j++){
   let t=(j+.5)/n,P=sample(t),A=sample((j+1)/n).sub(sample(j/n)).normalize(),
    f=abs(A.z)<.87?V(0,0,1):V(0,1,0),B=A.clone().cross(f).normalize(),N=A.clone().cross(B).normalize();
   let a=twist+(j%2?1.2:-.23)+rr(-.16,.16);
   let Y=N.clone().multiplyScalar(cos(a)).addScaledVector(B,sin(a));
   ov(o,j%9===2?steel:chain,P,Y,A,pitch*.68,pitch*.345,r,.68,rr(.71,1.08),16,7)
  }
 }
 function harness(){
  const shell=(a,y,r0=0)=>{
   let [_,rx,rz,z]=profile([[-.336,.29,.269,.048],[-.271,.279,.252,.031],
     [-.18,.25,.226,.018],[-.09,.216,.186,0],[.01,.188,.157,0],[.07,.188,.156,0],
     [.166,.205,.157,-.009],[.264,.216,.172,-.012],[.356,.244,.16,-.015],[.42,.241,.147,-.014],[.454,.161,.117,-.007]],y),
    r=r0+.0045*sin(6*a+y*4)+.0038*cos(9*a-2*y)+.002*noise(a*3,11*y);
   return ring(0,y,z,rx+r,rz+r,a)
  };
  lathe(waist,leatherDark,89,14,(a,v)=>shell(a,mix(-.257+.046*g(a+.484,.38)+.009*hem(a,2),.054,v),-.003));
  lathe(body,leatherDark,89,18,(a,v)=>shell(a,mix(-.036,.431,v),-.004));
  for(let j=0;j<11;j++){
   let y=-.279+.0614*j,count=j<=1?21:j===2?18:j<8?16:18;
   for(let i=0;i<count;i++){
    let a0=(i+(j%2)*.49+.027*j)*TAU/count,theta=PI/count,ph=rr(-.033,.033);
    if(j===0&&cos(a0)>.69&&sin(a0)<-.139&&sin(a0)>-.79)y=-.239;else if(j===0)y=-.279;
    if(j===10&&cos(a0)>.5)continue;
    scaleMail(j<5?waist:body,(x,v,r,b)=>{
     let a=a0+theta*x*1.047+ph*(1-v),h=y+v*.094+b-.028*sin(a+.4)+.013*cos(3*a+1);
     return shell(a,h,r-.005*v)
    },8,6,false)
   }
  }
  for(let {shoulder,d} of arms){
   for(let j=0;j<3;j++)for(let i=0;i<9;i++){
    let a0=(i+(j%2)*.54)*TAU/9;
    if(d*sin(a0)<-.55)continue;
    scaleMail(shoulder,(x,v,r,b)=>{
     let a=a0+.389*x+.064*(1-v)*d,
      y=-.17+.072*j+.113*v+b+.023*d*sin(a),
      w=.113+r+.013*(1-v)-.045*s(.016,.11,y)+.006*sin(4*a);
     return ring(.009*d,y,0,w,w*1.143,a)
    },11,8,true)
   }
   for(let j=0;j<2;j++)stripe(shoulder,j?chain:leather,t=>{
    let a=mix(-.3,PI+.27,t)*d;return ring(0,.049+.027*sin(a*d)+.017*j,.001,.1-.017*j,.122-.019*j,a)
   },j?.003:.008,24,7,.89)
  }
  // Chain draped across the gorget, around the waist and in a heavy loop at the hip.
  collarChain(body,t=>{
   let a=mix(-PI,PI,t),k=cos(a),y=.461-.159*g(a,.89)-.088*g(abs(a)-PI,.94);
   return ring(0,y,.003,.195+.019*g(a,1),.177+.034*g(a,.76),a)
  },.00454,.033,.15);
  collarChain(waist,t=>{
   let a=TAU*t;
   return shell(a,.019-.046*sin(a)+.008*cos(3*a),.031)
  },.0051,.033,.23);
  let upperKnots=[[0,.306,.214],[.009,.206,.198],[.036,.102,.193],[.047,.015,.193]];
  collarChain(body,t=>V(...point(upperKnots,t)),.0052,.035,.16);
  let knots=[[.048,.013,.192],
   [.061,-.092,.228],[.094,-.218,.277],[.126,-.325,.288],[.197,-.425,.292],
   [.265,-.479,.233],[.315,-.481,.127],[.318,-.397,.011],[.288,-.262,-.079],
   [.241,-.102,-.105],[.169,.014,-.127]];
  collarChain(ornaments,t=>V(...point(knots,t)),.0052,.035,.16);
  ov(body,chain,V(0,.286,.215),V(0,0,1),V(1,0,0),.018,.021,.0043,.93);
  ov(waist,chain,V(.043,.014,.194),V(.19,0,1),V(1,0,0),.023,.024,.0044,.94);
  for(let d of [-1,1])stripe(body,leatherDark,t=>shell(d*(1.15-.67*t),-.023+.36*t,.012),t=>.008*pow(sin(PI*t),.34),17,8,.73)
 }
 if(warden)harness();
 // A faded, embroidered stole with stitched double borders. The goldwork is actual thread,
 // so the silhouette and all patterns remain visible after export without procedural shaders.
 function vestment(){
  let wrap=(a,v)=>ring(0,.008-.018*sin(a)+.088*(v-.5)+.004*sin(3*a),
    .005,.176+.005*sin(15*v+3*a),.147+.003*sin(24*v+3*a),a);
  lathe(waist,lining,86,14,(a,t)=>stain(wrap(a,t),a,t,8,folds(a,t)));
  for(let j=0;j<3;j++)stripe(waist,cord,t=>wrap(t*TAU,.314+j*.122),.00634,82,6,.51);
  const tassel=(o,p)=>{
   for(let i=0;i<16;i++){
    let L=rr(.013,.052),a=rr(-.009,.009),b=rr(-.007,.007),f=rr(0,8);
    stripe(o,i%5?stole:brass,t=>at(p,t*a+.0016*sin(8*t+f),-L*t,t*b+.002*cos(9*t+f)),t=>.00135*(1-.67*t),7,4,.78)
   }
  };
  for(let d of [-1,1]){
   let upper=[[d*.099,.426,-.103],[d*.124,.465,-.082],[d*.147,.481,.019],
    [d*.151,.474,.098],[d*.141,.424,.151],[d*.117,.338,.18],[d*.109,.251,.18],
    [d*.082,.161,.166],[d*.08,.046,.16],[d*.086,-.073,.203]];
   let lower=[[d*.076,hipY+.027,.153],[d*.087,.997,.182],[d*.105,.911,.211],
    [d*.101,.804,d<0?.263:.225],[d*.128,.673,d<0?.293:.253],[d*.151,.53,d<0?.313:.258],
    [d*.147,.421,d<0?.3:.25],[d*.156,d<0?.349:.276,d<0?.291:.241]];
   for(let zone=0;zone<2;zone++){
    let owner=zone?drapery:body,path=zone?lower:upper,n=zone?10:8;
    let atStole=(u,t,r=0)=>{
     let p=V(...point(path,t)),a=V(...point(path,min(1,t+.002))).sub(V(...point(path,max(0,t-.002)))).normalize(),
       w=.033+.0027*sin(9*t+d)+.004*sin(t*4),
       A=V(1,0,-.31*d-.14*sin(t*11+d)),B=a.clone().cross(A).normalize();
     A=B.clone().cross(a).normalize();
     let dx=w*u+.003*sin(21*t+.51*d),dz=r+.0028*sin(4*u+7*t)+.002*sin(17*t+d)+.00114*noise(u*3,19*t);
     return axes(p,A,B,dx,dz)
    };
    grid(owner,stole,11,57,(u,t)=>stain(atStole(u*2-1,t),u,t,10,0),true);
    for(let side of [-1,1]){
     for(let j=0;j<2;j++)stripe(owner,j?brass:selv,t=>atStole(side*(.967-j*.164),t,.0012),j?.0012:.0018,61,5,j?.93:.72);
     for(let i=0;i<n*3;i++)stripe(owner,brass,t=>atStole(side*.72,(i+.54*t)/(n*3),.0016),.00056,3,4,.77)
    }
    for(let i=0;i<n;i++){
     if(!zone&&i===0)continue;
     let center=(i+.51)/n,amplitude=rr(.62,.95);
     function stitch(x,y,k=0){return atStole(x,center+y/n,.0019+k)}
     let paths=[[[0,-.25],[0,.24]],[[-.39,-.08],[0,-.11],[.39,-.08]],[[-.17,.23],[0,.18],[.17,.23]]];
     for(let path of paths)line(owner,brass,path.map(a=>stitch(...a)),.00144,amplitude,5,2);
     for(let side of [-1,1]){
      stripe(owner,brass,t=>stitch(side*(.1+.36*sin(t*PI)),.083+.155*cos(PI*t),.00023),t=>.00108*sin(PI*t),8,4,amplitude);
      stripe(owner,brass,t=>stitch(side*(.18+.115*sin(PI*t)),-.226-.078*cos(PI*t)),.00091,7,4,amplitude)
     }
     bead(owner,brass,stitch(0,.39),.0025,.0031,.0024,amplitude,7)
    }
    if(zone){
     for(let t of [.967,.987,1])stripe(owner,brass,u=>atStole(u*2-1,t,.0012),.00148,16,5,.79);
     for(let i=0;i<4;i++)tassel(drapery,atStole((i/3-.5)*1.76,1))
    }
   }
  }
  // Small reliquary below the throat.
  let p=V(.009,.293,.191);
  ov(body,brass,p,V(0,0,1),V(1,0,0),.018,.026,.0029,.91);
  ov(body,brass,p,V(0,0,1),V(1,0,0),.013,.018,.00143,.89);
  line(body,brass,[at(p,0,.022,0),at(p,0,-.035,.001)],.0036,1,7);
  line(body,brass,[at(p,-.016,.005,0),at(p,.016,.005,0)],.0031,1,7);
  for(let d of [-1,1])stripe(body,brass,t=>at(p,d*.127*t,.113*t**1.25,-.038*t*t),.0024,23,6,.91)
 }
 if(cantor)vestment();
 // Scars are recessed into the cheek and forearm, with a thin lifted rim.
 function scars(){
  let d=variant(1,-1,1),p=t=>{
   let x=d*(24+31*t+.57*sin(19*t)),y=111-t*38+sin(11*t)*1.1;
   return fa(x,y,.03)
  };
  stripe(head,clot,p,t=>.00133*pow(sin(PI*t),.55),31,6,.86);
  stripe(head,skin,t=>at(p(t),.0014*d,.0011,.00014),t=>.00063*sin(PI*t),25,6,.82);
  for(let i=0;i<5;i++){
   let f=rr(.11,.87),L=rr(.0028,.006);
   stripe(head,lip,t=>at(p(f),d*L*t,.55*L*t,.00019),t=>.00076*(1-t),5,4,.83)
  }
  for(let {elbow,d} of arms){
   let y=rr(.196,.228),a0=d*rr(.21,1.14);
   stripe(elbow,clot,t=>{
    let a=a0+(t-.5)*1.1,h=y+t*.025,r=.028-.004*t;
    return ring(0,-h,-.001,r,r-.002,a)
   },t=>.00112*sin(PI*t),14,5,.82)
  }
 }
 scars();
 flush();
 // All poses are absolute time functions. Seeking or switching clips never accumulates drift.
 root.scale.setScalar(variant(1.05,1.038,1.089));
 // ---------------------------------------------------------------------------
 // Low sweep. Shoulder and hip paths are time-authored. Two-link solutions keep
 // the wrists and ankles attached as a knee, the palm, elbow and shoulder land.
 // The lower garments follow weighted pelvis, thigh and tibia transforms. Floor
 // compression works in root space, independently of the placement of the model.
 const quaternion=(x=0,y=0,z=0,order='ZXY')=>new T.Quaternion().setFromEuler(new T.Euler(x,y,z,order));
 const I=V(1,1,1),O=V(0,hipY,0);
 function sampleTrack(t,keys){
  if(t<=keys[0][0])return keys[0].slice(1);
  let i=1,n=keys.length-1;while(i<n&&t>keys[i][0])i++;
  let p=keys[i-1],q=keys[i],a=keys[max(0,i-2)],b=keys[min(n,i+1)],h=q[0]-p[0],x=clamp((t-p[0])/h);
  return p.slice(1).map((u,k)=>{
   let j=k+1,v=q[j],d=v-u,
    m=(u-a[j])*d<=0?0:Math.sign(d)*min(2*abs(d),abs((v-a[j])*h/(q[0]-a[0]))),
    r=(b[j]-v)*d<=0?0:Math.sign(d)*min(2*abs(d),abs((b[j]-u)*h/(b[0]-p[0])));
   return u+x*(m+x*(3*d-2*m-r+x*(m+r-2*d)))
  })
 }
 function rotationAxis(down,dorsal){
  let y=down.clone().normalize().negate(),x=y.clone().cross(dorsal).normalize();
  if(x.lengthSq()<.5)x=y.clone().cross(V(.714,.423,.177)).normalize();
  return new T.Quaternion().setFromRotationMatrix(new T.Matrix4().makeBasis(x,y,x.clone().cross(y)))
 }
 function limb(a,target,pole,L,H,level=0){
  let D=target.clone().sub(a),r=clamp(D.length(),abs(L-H)+.001,L+H-.00017),v=D.normalize(),
   u=pole.clone().sub(a);u.addScaledVector(v,-u.dot(v)).normalize();
  let q=(L*L-H*H+r*r)/(2*r),height=sqrt(max(0,L*L-q*q)),
   c=a.clone().addScaledVector(v,r),b=a.clone().addScaledVector(v,q).addScaledVector(u,height);
  if(level&&b.y<level){
   // Roll the pole around the reach axis so a planted knee never goes below the paving.
   let N=V(0,1,0).addScaledVector(v,-v.y),h=N.length();
   if(h>.00001&&height>.00001){
    N.normalize();let K=N.clone().cross(v).normalize(),k=clamp((level-a.y-q*v.y)/(height*h),-1,1);
    let z=sqrt(max(0,1-k*k))*(u.dot(K)<0?-1:1);
    b.copy(a).addScaledVector(v,q).addScaledVector(N,k*height).addScaledVector(K,z*height)
   }
  }
  return [b,c]
 }
 function poseLimb(group,a,b,A,B){
  let q=new T.Quaternion().setFromUnitVectors(b.clone().sub(a).normalize(),B.clone().sub(A).normalize());
  group.quaternion.copy(q);
  group.position.copy(A).sub(a.clone().applyQuaternion(q));group.updateMatrix()
 }
 let landing=false,drapeData=null,contact=[];
 function prepLanding(){
  let list=[];
  drapery.traverse(mesh=>{
   if(!mesh.isMesh)return;
   let p=mesh.geometry.attributes.position,n=mesh.geometry.attributes.normal,weights=new Float32Array(p.count*3);
   for(let i=0;i<p.count;i++){
    let x=p.getX(i),y=p.getY(i);
    weights[3*i]=s(-.181,.181,x);
    weights[3*i+1]=s(.73,1.076,y);
    weights[3*i+2]=s(.706,.379,y)
   }
   list.push({mesh,p,n,weights,base:p.array.slice(),direction:n.array.slice()})
  });
  drapeData=list;
  root.traverse(mesh=>{
   if(!mesh.isMesh||mesh.parent===drapery)return;
   let geometry=mesh.geometry;
   geometry.computeBoundingBox();
   contact.push({mesh,box:geometry.boundingBox,p:geometry.attributes.position,base:null,dirty:false})
  })
 }
 function restLanding(){
  if(!landing)return;landing=false;
  for(let {d,boot,ankle,bootYaw,calf,thigh} of legs){
   boot.position.set(ankle.x,0,ankle.z);boot.rotation.set(0,bootYaw,0);
   for(let o of [calf,thigh]){o.position.set(0,0,0);o.quaternion.identity()}
  }
  waist.position.copy(O);waist.quaternion.identity();body.position.copy(O);
  for(let item of drapeData){
   let {p,n,base,direction,mesh}=item;p.array.set(base);n.array.set(direction);p.needsUpdate=n.needsUpdate=true;mesh.frustumCulled=true
  }
  for(let entry of contact)if(entry.dirty){
   entry.p.array.set(entry.base);entry.p.needsUpdate=true;entry.dirty=false
  }
 }
 function dressFall(hip){
  let P=hip.elements,UL=legs[0].thigh.matrix.elements,UR=legs[1].thigh.matrix.elements,
    LL=legs[0].calf.matrix.elements,LR=legs[1].calf.matrix.elements;
  function pose(a,b,c,d,base,norm,pos,N,w){
   for(let i=0;i<base.length;i+=3){
    let x=base[i],y=base[i+1],z=base[i+2],beta=w[i],upper=w[i+1],lower=w[i+2],
     l=(1-beta)*(1-upper),r=beta*(1-upper),u=l*(1-lower),v=r*(1-lower),h=l*lower,k=r*lower,
     X=norm[i],Y=norm[i+1],Z=norm[i+2];
    let A=u*a[0]+v*b[0]+h*c[0]+k*d[0]+upper*P[0],B=u*a[4]+v*b[4]+h*c[4]+k*d[4]+upper*P[4],
      C=u*a[8]+v*b[8]+h*c[8]+k*d[8]+upper*P[8],
      D=u*a[1]+v*b[1]+h*c[1]+k*d[1]+upper*P[1],E=u*a[5]+v*b[5]+h*c[5]+k*d[5]+upper*P[5],
      F=u*a[9]+v*b[9]+h*c[9]+k*d[9]+upper*P[9],
      G=u*a[2]+v*b[2]+h*c[2]+k*d[2]+upper*P[2],H=u*a[6]+v*b[6]+h*c[6]+k*d[6]+upper*P[6],
      J=u*a[10]+v*b[10]+h*c[10]+k*d[10]+upper*P[10];
    let xx=x*A+y*B+z*C+u*a[12]+v*b[12]+h*c[12]+k*d[12]+upper*P[12],
     yy=x*D+y*E+z*F+u*a[13]+v*b[13]+h*c[13]+k*d[13]+upper*P[13],
     zz=x*G+y*H+z*J+u*a[14]+v*b[14]+h*c[14]+k*d[14]+upper*P[14];
    let nx=X*A+Y*B+Z*C,ny=X*D+Y*E+Z*F,nz=X*G+Y*H+Z*J;
    if(yy<.025){
     let f=.025-yy;
     xx+=f*(.25+.21*beta);zz+=f*(z<0?-.47:.59);
     yy=.002+.023/(1+f*49)+.004*min(1,f*12)*(1+sin(57*x+91*z+27*y));
     ny+=.42
    }
    pos[i]=xx;pos[i+1]=yy;pos[i+2]=zz;
    let L=1/sqrt(nx*nx+ny*ny+nz*nz+.000001);N[i]=nx*L;N[i+1]=ny*L;N[i+2]=nz*L
   }
  }
  for(let {mesh,p,n,base,direction,weights} of drapeData){
   pose(UL,UR,LL,LR,base,direction,p.array,n.array,weights);
   p.needsUpdate=n.needsUpdate=true;mesh.frustumCulled=false
  }
 }
 function groundContact(flat=0){
  root.updateWorldMatrix(true,true);
  let M=new T.Matrix4(),inv=root.matrixWorld.clone().invert();
  for(let e of contact){
   let {mesh,p,box}=e;
   M.multiplyMatrices(inv,mesh.matrixWorld);
   let a=M.elements,x=a[1],y=a[5],z=a[9],d=a[13];
   let low=d+x*(x>=0?box.min.x:box.max.x)+y*(y>=0?box.min.y:box.max.y)+z*(z>=0?box.min.z:box.max.z);
   let loose=mesh.parent===ornaments&&flat>0;
   if(low>.006&&!loose){
    if(e.dirty){p.array.set(e.base);p.needsUpdate=true;e.dirty=false}
    continue
   }
   if(!e.base)e.base=p.array.slice();
   let source=e.base,out=p.array;
   for(let j=0;j<source.length;j+=3){
    let X=source[j],Y=source[j+1],Z=source[j+2];
    if(loose){
     let sag=(warden?.134:.189)*flat*s(-.029,-.485,Y),slide=(warden?.064:.041)*flat*s(.012,-.36,Y);
     X+=-x*sag+a[2]*slide;Y+=-y*sag+a[6]*slide;Z+=-z*sag+a[10]*slide
    }
    let h=x*X+y*Y+z*Z+d,rise=h<.006?.00077+.00523*exp((h-.006)*191.2)-h:0;
    out[j]=X+x*rise;out[j+1]=Y+y*rise;out[j+2]=Z+z*rise
   }
   p.needsUpdate=true;e.dirty=true
  }
 }
 function fall(seconds){
  if(!drapeData)prepLanding();landing=true;
  const t=clamp(seconds,0,2.38),track=keys=>sampleTrack(t,keys),
    mixIn=s(.27,.69,t),flat=s(1.38,1.97,t);
  let [x,y,z,px,py,pz]=track([
   [0,0,hipY,0,0,0,0],[.28,0,hipY,0,0,0,0],
   [.46,.017,hipY-.045,-.022,.032,.077,.054],
   [.72,.061,.877,-.057,.082,.135,.102],
   [1.01,.094,.595,-.086,.092,.17,.138],
   [1.15,.058,.555,-.081,.181,.17,.224],
   [1.38,-.019,.402,-.07,.221,.209,.439],
   [1.55,-.037,.343,-.066,.202,.16,.664],
   [1.79,-.014,.249,-.089,.144,-.061,1.21],
   [1.938,.017,.137,-.111,.083,-.278,1.508],
   [2.041,.039,.172,-.114,.061,-.237,1.434],
   [2.217,.047,.15,-.116,.065,-.261,1.472],
   [2.38,.048,.149,-.116,.067,-.261,1.478]
  ]);
  let P=V(x,y,z),Q=quaternion(px,py,pz),hip=new T.Matrix4().compose(P,Q,I).multiply(new T.Matrix4().makeTranslation(0,-hipY,0));
  waist.position.copy(P);waist.quaternion.copy(Q);body.position.copy(P);
  drapery.scale.set(1,1,1);drapery.rotation.set(0,0,0);
  let thorax=track([
   [0,.16,.015,.013],[.285,.16,.015,.013],[.47,.081,-.164,-.109],
   [.73,.376,-.101,.193],[.98,.439,-.184,.459],
   [1.133,.503,-.274,.625],[1.365,.475,-.379,.948],
   [1.47,.414,-.411,1.14],[1.618,.287,-.533,1.196],
   [1.842,.213,-.853,1.322],[1.947,.19,-.926,1.528],
   [2.065,.194,-.848,1.459],[2.233,.211,-.885,1.496],[2.38,.208,-.887,1.491]
  ]);
  body.quaternion.slerp(quaternion(...thorax),mixIn);
  let headTilt=track([
    [0,.131,-.485,-.171,.016],[.39,.106,-.599,-.21,.016],
    [.57,.161,-.506,-.368,-.126],[.89,.224,-.719,-.285,-.091],
    [1.18,.167,-.53,.042,-.111],[1.414,.108,-.434,.27,-.042],
    [1.57,.097,-.31,.502,.01],[1.792,.074,-.28,.717,.086],
    [1.979,.059,-.119,.857,.237],[2.089,.047,-.207,.796,.153],
    [2.25,.049,-.143,.884,.192],[2.38,.05,-.143,.883,.201]
  ]);
  neck.quaternion.slerp(quaternion(headTilt[0],.07*flat,.07*flat),mixIn);
  skull.quaternion.slerp(quaternion(headTilt[1],headTilt[2],headTilt[3],'YXZ'),mixIn);
  for(let {d,ankle,knee,joint,boot,bootYaw,calf,thigh} of legs){
   let left=d<0,A=joint.clone().applyMatrix4(hip);
   let [ax,ay,az,bx,by,bz]=track([
    [0,...ankle.toArray(),...knee.toArray()],[.279,...ankle.toArray(),...knee.toArray()],
    ...(left?[
     [.44,-.394,.173,.235,-.298,.442,.34],
     [.652,-.595,.147,.289,-.449,.358,.38],
     [.826,-.649,.137,.292,-.391,.321,.413],
     [1.053,-.542,.137,.337,-.408,.232,.49],
     [1.26,-.279,.13,.386,-.393,.156,.482],
     [1.46,.092,.112,.391,-.227,.077,.281],
     [1.61,.378,.111,.366,.028,.074,.354],
     [1.786,.713,.097,.325,.353,.081,.271],
     [1.951,.932,.066,.226,.566,.083,.162],
     [2.154,.941,.063,.21,.558,.077,.158],
     [2.38,.939,.062,.206,.547,.077,.156]
    ]:[
     [.444,.189,.132,-.099,.213,.402,.121],
     [.721,.298,.137,-.175,.28,.266,.155],
     [.935,.431,.129,-.217,.266,.106,.12],
     [1.034,.499,.124,-.24,.218,.071,.094],
     [1.211,.573,.119,-.237,.239,.069,.083],
     [1.442,.683,.088,-.192,.326,.079,.077],
     [1.69,.794,.077,-.154,.439,.132,.066],
     [1.942,.942,.1,-.136,.554,.207,.048],
     [2.147,.985,.061,-.166,.558,.185,.021],
     [2.38,.978,.055,-.168,.554,.177,.019]
    ])
   ]);
   let [B,C]=limb(A,V(ax,ay,az),V(bx,by,bz),joint.distanceTo(knee),knee.distanceTo(ankle),.078);
   poseLimb(thigh,joint,knee,A,B);poseLimb(calf,knee,ankle,B,C);
   let bootRotation=track([
    [0,0,bootYaw,0],[.282,0,bootYaw,0],
    ...(left?[
     [.491,-.241,-.373,-.332],[.772,-.123,-.432,-.387],
     [1.141,-.052,-.311,-.321],[1.423,.128,-.167,.531],
     [1.675,.057,-.043,1.052],[1.974,.198,-.124,1.632],
     [2.13,.16,-.059,1.524],[2.38,.158,-.047,1.552]
    ]:[
     [.71,.025,.62,.18],[1.026,.22,.829,.712],
     [1.413,.152,.964,1.179],[1.75,.181,.831,1.474],
     [1.941,.271,.467,1.688],[2.139,.183,.514,1.54],[2.38,.176,.51,1.57]
    ])
   ]);
   boot.quaternion.copy(quaternion(...bootRotation));boot.position.copy(C).add(V(0,-.131,0).applyQuaternion(boot.quaternion))
  }
  dressFall(hip);
  let chestQ=body.quaternion;
  for(let {shoulder,elbow,wrist,d} of arms){
   let left=d<0,A=shoulder.position.clone().applyQuaternion(chestQ).add(P);
   let [ax,ay,az,bx,by,bz]=track(left?[
    [0,-.459,1.293,.332,-.41,1.112,.142],
    [.398,-.548,1.318,.411,-.407,1.169,.107],
    [.652,-.747,1.153,.402,-.511,.981,.06],
    [.838,-.794,.86,.432,-.546,.821,.157],
    [1.083,-.697,.421,.441,-.589,.688,.073],
    [1.299,-.736,.218,.372,-.574,.408,-.031],
    [1.457,-.811,.079,.24,-.681,.206,-.08],
    [1.625,-.846,.067,.145,-.63,.151,-.084],
    [1.841,-.904,.065,.022,-.634,.092,-.198],
    [1.98,-.944,.057,-.095,-.636,.079,-.198],
    [2.142,-.979,.051,-.091,-.652,.078,-.219],
    [2.38,-.978,.042,-.099,-.652,.077,-.223]
   ]:[
    [0,.437,1.181,.177,.353,1.141,.053],
    [.388,.515,1.14,.229,.378,1.103,.057],
    [.68,.821,1.259,.192,.511,1.075,.082],
    [.941,.829,1.361,.297,.562,1.146,.089],
    [1.133,.627,1.226,.466,.401,1.103,.119],
    [1.358,.137,.904,.633,.304,.868,.281],
    [1.552,-.173,.648,.684,.123,.561,.389],
    [1.761,-.371,.296,.622,-.113,.353,.437],
    [1.924,-.519,.067,.496,-.208,.128,.421],
    [2.061,-.477,.1,.497,-.188,.141,.466],
    [2.231,-.504,.061,.484,-.221,.105,.462],
    [2.38,-.517,.045,.477,-.226,.101,.457]
   ]);
   let [B,C]=limb(A,V(ax,ay,az),V(bx,by,bz),.323,.272,.072);
   let down=B.clone().sub(A).normalize(),fore=C.clone().sub(B).normalize(),
    upperQ=rotationAxis(down,V(0,0,1)),foreQ=rotationAxis(fore,V(.04*d,1,.226)),
    wristAim=V(...track(left?[
     [0,-.21,.05,.97],[.69,-.74,.33,.79],[1.12,-.419,-.761,.454],
     [1.423,-.67,-.26,.621],[1.61,-.763,-.138,.444],
     [1.92,-.944,-.074,.136],[2.38,-.956,-.018,.142]
    ]:[
     [0,.33,-.865,.218],[.654,.84,.42,.243],[.972,.741,.611,.319],
     [1.326,.048,.231,.919],[1.584,-.321,-.583,.751],
     [1.935,-.818,-.1,.574],[2.38,-.825,-.031,.578]
    ])),
    dorsal=V(.336*d*(1-flat),1,-.16*(1-flat)),
    handQ=rotationAxis(wristAim,dorsal),
    m=s(.297,.717,t);
   shoulder.quaternion.slerp(chestQ.clone().invert().multiply(upperQ),m);
   elbow.quaternion.slerp(upperQ.clone().invert().multiply(foreQ),m);
   wrist.quaternion.slerp(foreQ.clone().invert().multiply(handQ),m)
  }
  groundContact(flat)
 }
 function update(t=0,mode='rest'){
  if(mode!=='fall'||t<=.265)restLanding();
  let live=mode!=='rest'&&mode!=='fall',attack=mode==='action',phase=live?t*1.72+index*.93:0,
   breath=live?sin(phase):0,roll=live?sin(phase*.78+.61):0,
   tremor=live?sin(phase*3.1)*(.35+.65*sin(phase*.76)**6):0,
   seconds=attack?((t%3.8)+3.8)%3.8:0,
   pulse=(start,peak,hold,end)=>s(start,peak,seconds)*(1-s(hold,end,seconds)),
   shock=pulse(.27,.445,.495,.93),
   push=pulse(.275,.531,.629,1.26),
   flinch=pulse(.299,.532,.659,1.18),
   buckle=pulse(.55,1.07,1.41,2.95),
   follow=pulse(.63,1.3,1.61,3.2),
   reset=pulse(1.66,2.31,2.48,3.36),
   dip=variant(.048,.107,.081)*buckle+.017*push;
  if(hoodTug)hoodTug.rotation.x=.417*push-.03*buckle;
  waist.position.y=body.position.y=hipY-dip;
  drapery.scale.y=1-dip/hipY;
  drapery.rotation.y=.005*roll+.037*follow;
  body.rotation.set(
   variant(.262,-.035,.166)+.018*breath+variant(-.647,.565,-.412)*push+variant(.278,.367,.192)*buckle-.056*reset,
   variant(-.059,.024,.047)+.021*roll+variant(.111,-.173,-.418)*push+variant(-.114,.149,-.132)*buckle,
   variant(.066,-.028,-.081)+.028*roll+variant(-.126,.196,-.246)*push+variant(.121,-.104,-.158)*buckle,'ZXY');
  neck.rotation.set(variant(.234,.119,.201)+.045*breath+variant(-.154,.248,-.081)*shock+.091*buckle,
   .019*roll,.01*roll+variant(-.077,.12,-.187)*shock);
  skull.rotation.set(
   variant(-.741,-.486,-.66)-.04*roll+.038*tremor+variant(-.123,.266,-.161)*shock+.164*follow-.046*reset,
   variant(-.299,.173,.181)+.069*roll+.027*tremor+variant(.092,-.198,-.289)*shock,
   variant(.087,-.134,-.164)+.032*breath+variant(-.17,.155,-.173)*shock,'YXZ');
  for(let {shoulder,elbow,wrist,d} of arms){
   let left=d<0,swing=live?sin(phase*.91+d*.7):0;
   shoulder.rotation.set(
     variant(left?-.83:-.182,left?-.446:-.477,left?-.202:-.126)
      +.051*swing+variant(left?.453:.566,-.152,.521)*push+variant(left?.194:-.309,-.246,-.324)*follow,
     variant(left?.103:0,0,.063*d)+.031*roll,
     d*(variant(left?.263:.137,.187,.142)+.031*breath+variant(.72,.087,.435)*flinch+variant(.163,.088,.186)*buckle),'ZXY');
   elbow.rotation.set(
    variant(left?-1.257:-.224,left?-1.604:-1.744,left?-.136:-.259)
     +.064*breath+variant(left?.667:.095,.45,.142)*flinch+variant(left?.224:-.576,.371,-.248)*follow,
    variant(left?-.14:0,-d*(left?.22:.088),-.068*d)+.034*swing+variant(.155*d,-.73*d,-.165*d)*push-.15*d*follow,
    .015*roll,'YXZ');
   wrist.rotation.set(
    variant(left?.331:.13,left?.185:.189,.139)+.051*swing+.038*tremor+variant(-.36,.316,-.254)*shock+.127*follow,
    variant(left?-.111:1.04,1.986*d,.968*d)+.061*roll+.28*d*flinch,
    variant(left?.087:-.024,-d*.107,.055*d)+.039*breath+.182*d*push,'XZY')
  }
  if(mode==='fall'&&t>.265)fall(t);
 }
 update(0,'rest');
 return {root,update}
};
})();
