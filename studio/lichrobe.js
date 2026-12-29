(()=>{
'use strict';
window.lichRobe=function lichRobe(parent){
const {T,V,P,S,C,A,max,min,pow,exp,sqrt,tau,cl,rr,rand,pair,mat,group,add,ball,tor,grid,pipe,path,lathe,cyl,extrude,fuse}=ChimeKit(471);
const base=group(parent,'Погребальная мантия');
const velvet=mat('Ночное сукно',0x17142f,.073,.86,'cloth'),
 velvetB=mat('Полуночный индиго',0x27214a,.086,.74,'cloth'),
 silk=mat('Парчовый атлас',0x322d60,.19,.57,'cloth'),
 damask=mat('Лазурная парча',0x1c466f,.24,.49,'cloth'),
 seam=mat('Потёртый шёлк',0x556b99,.1,.76,'cloth'),
 braid=mat('Золотая канитель',0xc89952,.87,.321,'steel'),
 antique=mat('Чернёная бронза',0x744b29,.72,.44,'steel'),
 pale=mat('Светлое золото',0xe8c88b,.79,.246,'steel'),
 ice=mat('Чёрный лёд',0x459adb,.51,.187,'skip',.079),
 frost=mat('Застывший свет',0x91e4ff,.36,.15,'skip',.25),
 rune=mat('След стужи',0x6fdcff,.22,.262,'skip',1.06);
const sq=x=>x*x,smooth=x=>(x=cl(x),x*x*(3-2*x)),mix=(a,b,t)=>a+(b-a)*t;
const root=group(base,'Хитон'),motions=[];
function rig(name,a,phase,amplitude){
 let g=group(base,name);
 const anchor=V(.348*S(a),.047,.236*C(a));motions.push({g,a,phase,amplitude,anchor});return g;
}
function filament(g,m,P,Q,r=.002){
 const d=Q.clone().sub(P).normalize(),x=V().crossVectors(d,A(d.x)<.8?V(1):V(0,0,1)).normalize(),y=V().crossVectors(d,x);
 grid(g,m,5,1,(t,u)=>P.clone().lerp(Q,t).addScaledVector(x,r*C(tau*u)).addScaledVector(y,r*S(tau*u)).toArray());
}
function thread(g,m,fn,r=.002,n=23,k=5){
 const points=Array.from({length:n+1},(_,i)=>fn(i/n).toArray());
 pipe(g,m,points,r,k,n);
}
function crystal(g,m,origin,axis,r,spike=.86,facets=6){
 const n=axis.clone().normalize(),x=V().crossVectors(n,A(n.x)<.83?V(1):V(0,0,1)).normalize(),y=V().crossVectors(n,x),
   phase=rr(0,tau),ring=Array.from({length:facets},(_,i)=>{
   const a=phase+i*tau/facets;return x.clone().multiplyScalar(C(a)*r).addScaledVector(y,S(a)*r);
 });
 const uneven=ring.map(()=>rr(-.044,.044)),values=ring.map(()=>rr(.68,1.14));
 const q=(i,j)=>{
   const t=[-.13,.06,spike+uneven[i],1][j],w=[.04,1,.75,.005][j];
   return origin.clone().addScaledVector(axis,t).addScaledVector(ring[i],w*values[i]);
 };
 for(let i=0;i<facets;i++){
  const h=rr(.57,1.12);
  grid(g,m,1,3,(t,u,j,k)=>q((i+k)%facets,j).toArray(),false,(t,u,j)=>[h*(.21+.89*t),h*(.39+.71*t),h*(.51+.7*t)]);
 }
 if(r>.018){
  const i=Math.floor(rr(0,facets));filament(g,frost,q(i,1),q(i,2),.00158);
  filament(g,frost,q(i,2),q(i,3),.00114);
 }
}
// Longitudinal folds converge underneath the girdle. The train turns away from
// the face, with a shallower hem on the front and an ice-blue sheen on the ridges.
function waves(a,t){
 const p=13*a+.36*S(a*4.1-3*t)+.43*S(a*3+4*t)-.87*t;
 return .7*S(p)+.191*S(2*p+.52)+.207*S(6*a-5.8*t)+.103*S(31*a-2.9*t)+.071*S(47*a+6.6*t);
}
function point(a,t,lift=0,drift=0){
 let f=C(a),side=S(a),w=waves(a,t),power=smooth(t*.99),flare=.44*t+.56*t*t;
 let radius=lift+w*(.022+.063*t)+.004*S(a*29+7*t);
 const tuck=1-smooth(t*6.5);radius-=.058*tuck;
 const x=side*(.351+.371*flare+radius-.028*tuck)+.059*t*S(4.4*t+2*a)+.038*power+drift*t,
 z=f*(.249+.237*flare+radius-.045*tuck)-.321*power-.082*t+.047*t*S(3*a+5.4*t)-.036*power*(1-f);
 return V(x,.059-1.646*t,z);
}
function tone(a,t,light=0){
 const h=waves(a,t),v=.754+.327*h+.12*S(4*a+t*8)+light+.07*S(49*a-11*t);
 const k=sq(cl(.06+t+.16*h));
 return [v*(1.08-.42*k),v*(.83+.47*k),v*(.96+.34*k)];
}
// Leave only cloth that remains connected to the waist after the edge cuts.
function cut(g,m,nu,nv,fn,shade,bands,erosion=1){
 const mask=new Uint8Array(nu*nv),pieces=[],side=[],punctures=[],queue=[],lo=[];
 for(let j=0;j<bands;j++){
  const u=(j+rr(.12,.85))/bands;
  pieces.push([u,rr(.08,.47)/bands,rr(.041,.176)]);
  for(let k=0;k<4;k++)punctures.push([rand(),rr(.48,.965),rr(.071,.23)/bands,rr(.007,.039),rr(-.38,.38)]);
 }
 for(let i=0;i<=nu;i++){
  let u=i/nu,end=.025+.016*S(u*24.8)+.013*S(97*u)+rr(-.014,.016);
  for(let [a,w,d] of pieces)end+=max(0,1-A(u-a)/w)*d;
  lo.push(cl(1-end*erosion));
 }
 for(let j=0;j<nv;j++)for(let i=0;i<nu;i++){
  const u=(i+.5)/nu,t=(j+.5)/nv;
  if(t>lo[i])continue;
  let gap=false;
  if(t>.43)for(const [x,y,w,h,ang] of punctures){
   if(A(t-y)<1.15*h&&sq((u-x+ang*(t-y))/w)+sq((t-y)/h)<erosion*rr(.68,1.17)){gap=true;break}
  }
  if(gap)continue;
  let q=j*nu+i;mask[q]=j?1:2;if(!j)queue.push(q);
 }
 function visit(q){if(mask[q]===1){mask[q]=2;queue.push(q)}}
 for(let k=0;k<queue.length;k++){
  const q=queue[k],x=q%nu;if(x)visit(q-1);if(x+1<nu)visit(q+1);visit(q+nu);visit(q-nu);
 }
 const solid=(i,j)=>i>=0&&i<nu&&j>=0&&j<nv&&mask[j*nu+i]===2;
 const v=[],colors=[],indices=[],mapping=new Int32Array((nu+1)*(nv+1));
 for(let j=0;j<=nv;j++)for(let i=0;i<=nu;i++){
   let edge=+solid(i-1,j-1)+solid(i,j-1)+solid(i,j)+solid(i-1,j);
   if(!edge)continue;
   const amp=(edge===4?.084:.41)*smooth(j/nv*2),u=cl((i+rr(-amp,amp))/nu),t=cl((j+rr(-amp,amp))/nv);
   const p=fn(u,t),color=shade(u,t);
   mapping[j*(nu+1)+i]=v.length/3;
   v.push(...p.toArray());colors.push(...color);
   if(edge<4&&t>.39&&rand()<.113){
    const l=rr(.012,.065),q=p.clone().add(V(rr(-.034,.024),-l,-.6*l));
    const a=V(.0022,.0007,.0011);
    grid(g,rand()<.35?seam:velvetB,1,4,(s,r)=>p.clone().lerp(q,s).addScaledVector(a,(r-.5)*(1-.983*s)).add(V(.0032*S(tau*s),0,.002*S(P*s))).toArray(),false);
   }
 }
 for(const q of queue){
   let i=q%nu,j=Math.floor(q/nu),A=j*(nu+1)+i,B=A+nu+1;
   indices.push(mapping[A],mapping[B],mapping[A+1],mapping[B],mapping[B+1],mapping[A+1]);
 }
 const geo=new T.BufferGeometry();
 geo.setAttribute('position',new T.Float32BufferAttribute(v,3));
 geo.setAttribute('color',new T.Float32BufferAttribute(colors,3));geo.setIndex(indices);geo.computeVertexNormals();
 add(g,m,geo);
}
cut(root,velvet,153,85,(u,t)=>{
 const a=tau*u;return point(a,t*(.949+.032*C(5*a)+.016*S(9*a)));
},(u,t)=>tone(tau*u,t,-.2),21,.98);
for(let k=0;k<13;k++){
 const angle=tau*k/13,phase=k*2.918,g=rig('Разорванное полотнище '+(k+1),angle,phase,1);
 const len=.934+.058*S(phase)+.014*C(5*angle),span=.326+.028*C(phase);
 const fn=(u,t)=>{
   const f=2*u-1,h=t*(len-.083*sq(f)+.038*f*S(phase)+.036*S(7*u+phase)),
   a=angle+f*span+.072*h*S(phase+4.5*h)+.06*h*h,
   fold=.043+.009*S(3*u+phase)+.013*S(8*u-6*h+phase)+.012*S(15*u+6*h);
   return point(a,h,fold,.045*S(phase));
 };
 cut(g,k%3?velvetB:damask,24,64,fn,(u,t)=>tone(angle+(2*u-1)*span,t,-.067+.12*S(6*u+phase)),3,.88);
 for(let d of [.045,.955]){
   thread(g,seam,t=>fn(d,t*.78),t=>.00243*(1-.79*t),26,5);
 }
 const saved=[];
 for(let i=0;i<4;i++){
  let a=angle+rr(-.11,.11),dir=V(S(a)*rr(.04,.081),-rr(.043,.194),C(a)*rr(.057,.104)-.07);
  const u=.5+rr(-.195,.19),v=.73+rr(-.077,.132);
  saved.push([u,v,dir]);
  crystal(g,i===1?frost:ice,fn(u,v),dir,rr(.012,.034),rr(.55,.79),5);
 }
 for(let id=0;id<2;id++){
   let [u,v,dir]=saved[id],n=V(S(angle),.06,C(angle));
   const grow=t=>fn(u+.036*S(14*t)*(1-t),mix(v-.18,v,t)).addScaledVector(n,.003);
   thread(g,ice,grow,t=>.00066+.0035*t,17,5);
   for(let j=0;j<4;j++){
    const L=.24+.183*j,q=grow(L),d=j%2?1:-1;
    const target=fn(cl(u+d*.09),mix(v-.18,v,L)-.049).addScaledVector(n,.0043);
    thread(g,ice,t=>q.clone().lerp(target,t).addScaledVector(n,.004*S(P*t)),t=>.00257-.00176*t,5,4);
   }
   for(let j of [-1,1]){
    let shard=dir.clone().multiplyScalar(rr(.25,.58));shard.x+=j*.026;shard.y-=.019;
    crystal(g,j===1?ice:frost,grow(.97),shard,.0104,.52,5);
   }
 }
}
// The upper split skirt sits on top of the free hanging panels.
for(let k=0;k<11;k++){
 const angle=(k+.5)*tau/11,phase=1.94*k,g=rig('Фалды '+(k+1),angle,phase,.78);
 const width=.31,span=.398+.164*sq(S(angle))+.072*S(phase);
 const fn=(u,t)=>{
  const d=2*u-1,h=t*(span-.12*A(d)-.056*d*S(phase)),
        a=angle+d*width+.075*S(phase)*t;
  return point(a,h,.057+.045*t+.019*S(7*u+phase)+.016*S(14*u+4*t));
 };
 cut(g,k%3?silk:velvetB,24,39,fn,(u,t)=>tone(angle+(2*u-1)*width,t,.1*C(13*u+4*t)),3,.497);
 const N=V(S(angle),.06,C(angle));
 const border=(u,t)=>fn(u,t).addScaledVector(N,.0052);
 for(let d of [.46,.49]){
   thread(g,d<.48?braid:antique,u=>border(.09+.82*u,d+.109*S(P*u)),d<.48?.0026:.0033,32,5);
 }
 for(let d of [-1,1]){
   thread(g,braid,t=>border(.5+.301*d*t,.49-.172*t+.053*S(P*t)),t=>.00364-.00248*t,18,5);
   thread(g,antique,t=>border(.5+.267*d*t,.427-.157*t+.037*S(P*t)),.00253,16,5);
   thread(g,braid,t=>border(.5+d*.13*S(P*t),.366-.188*t),.00206,17,5);
 }
 const jewel=border(.5,.497);
 crystal(g,braid,jewel,N.clone().multiplyScalar(.021),.026,.39,6);
 crystal(g,ice,jewel.clone().addScaledVector(N,.013),N.clone().multiplyScalar(.024),.017,.44,6);
 crystal(g,frost,border(.5,.52),N.clone().multiplyScalar(.023).add(V(0,-.061,-.013)),.011,.32,5);
 for(let d of [.044,.956]){
  thread(g,braid,t=>fn(d,.807*t),.00331,23,5);
  thread(g,antique,t=>fn(d<.5?.082:.918,.828*t),.00207,17,5);
 }
}


// Nine narrow orphreys with sewn, angular lettering. The front one is longer,
// thicker and more finely chased, like a ceremonial stole.
for(let k=0;k<9;k++){
 const angle=tau*k/9,lead=k===0,phase=k*2.928;
 const g=rig(lead?'Центральная епитрахиль':'Вышитая полоса '+k,angle,phase,.647);
 const end=lead?.957:.629+.163*sq(S(angle))+.072*S(phase);
 const fn=(u,t,lift=0)=>{
  const d=2*u-1,S0=.61+.33*C(t*2.4)+.14*S(t*6.8+phase),
   a=angle+(lead?.264:.149)*d*S0+.046*S(5*t+phase)*t+.041*t,
   depth=.079+.083*Math.sin(t*P*.79)+.014*C(4*u-2.6*t)+.019*S(8*t+phase)+.01*C(9*u+3*t)+lift,
   h=t*end-.065*pow(t,4)*A(d);
  return point(a,h,depth);
 };
 grid(g,k%2?velvetB:damask,14,54,(t,u)=>fn(u,t).toArray(),false,(t,u)=>tone(angle,t,.125*S(5*u)),true);
 for(let d of [0,1]){
  const edge=(x,t,h)=>fn(d?1-x:x,t,h);
  thread(g,antique,t=>edge(.029,t,.0011),.00594,50,5);
  thread(g,braid,t=>edge(.036,t,.004),.00331,50,6);
  thread(g,pale,t=>edge(.119,t,.0031),.00169,42,5);
  thread(g,braid,t=>edge(.082+.021*S(42*P*t),t,.0037),.0017,78,4);
 }
 thread(g,braid,u=>fn(u,1,.003),.00376,12);
 const count=lead?10:6;
 for(let j=0;j<count;j++){
  const t=.139+j*(.697/(count-1)),h=.034;
  const at=(x,y,n=.005)=>fn(.5+x*.295,t+y*h,n);
  const stroke=(pts,m,r)=>{for(let i=1;i<pts.length;i++){
   let [x,y]=pts[i-1],[u,v]=pts[i];thread(g,m,s=>at(mix(x,u,s),mix(y,v,s),.0064),r,5,5);
  }};
  const pattern=[
   [[-.89,-.58],[0,-.96],[.88,-.58],[0,0],[-.89,-.58]],
   [[-.86,.48],[0,-.85],[.86,.48],[0,.91],[-.86,.48]],
   [[-.89,-.56],[0,-.08],[.89,-.56],[.89,.36],[0,.84],[-.89,.36]],
   [[.88,-.55],[0,-.86],[-.88,-.14],[.88,.18],[0,.86],[-.88,.58]],
   [[-.83,-.75],[-.83,-.13],[0,.48],[.83,-.13],[.83,-.75]]
  ][(j+2*k)%5];
  stroke(pattern,braid,lead?.00392:.00313);
  stroke([[0,-.96],[0,.96]],lead?rune:pale,lead?.00334:.00235);
  if(j%2===0)stroke([[-.72,.22],[.72,-.1]],pale,.0021);
 }
 const n=V(S(angle),.15,C(angle)).normalize();
 for(let [t,L] of [[.078,.044],[.91,lead?.061:.043]]){
  const q=fn(.5,t,.009);
  for(let d of [-1,1]){
    thread(g,braid,s=>fn(.5+d*s*.36,mix(t-.051,t-.008,s),.009),.00472,8,5);
    thread(g,braid,s=>fn(.5+d*(1-s)*.36,mix(t-.008,t+.061,s),.009),.00472,8,5);
  }
  crystal(g,ice,q,n.clone().multiplyScalar(L*.8),L*.54,.47,6);
  crystal(g,frost,q.clone().addScaledVector(n,L*.29),n.clone().multiplyScalar(L*.66),L*.33,.5,5);
 }
 const pendant=fn(.5,.996,.003);
 crystal(g,braid,pendant,V(.004,-.046,-.016),.021,.39,6);
 crystal(g,frost,pendant.clone().add(V(0,-.031,-.009)),V(.007,-.086-.02*C(angle),-.036),.0165,.36,5);
}
grid(root,velvet,92,11,(t,u)=>{
 let q=point(tau*u,.097+.038*S(t*P),-.007);q.x*=t+.0001;q.z*=t+.0001;
 q.y=.011-.111*t;return q.toArray();
},true,(t,u)=>.12+.25*t);
fuse(base);
return function(t=0,cast=0){
 const c=cl(cast);
 root.rotation.y=.014*S(1.34*t)+.039*c;
 root.scale.set(1+.036*c,1-.022*c,1+.055*c);
 for(const {g,a,phase,amplitude,anchor} of motions){
  const swing=amplitude*(.026*S(t*1.65+phase)+.011*S(2.4*t+3*a)),
        radial=amplitude*(.012*S(t*1.95+a)+.078*c);
  g.rotation.set(.012+.048*c+swing*.49-C(a)*radial,swing+.064*c*amplitude,S(a)*radial+.83*swing,'YXZ');
  g.scale.y=1+.0038*C(t*2.35+phase)-.023*c*amplitude;
  g.position.copy(anchor).multiply(g.scale).applyQuaternion(g.quaternion).multiplyScalar(-1).add(anchor);
 }
};
};
})();

