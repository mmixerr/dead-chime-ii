/* Reliquary vambrace and articulated skeletal hand. Measurements in metres. */
(function(){
'use strict';
window.lichArm=function(parent,side){
 const K=window.ChimeKit(1717);
 const {T,V,P,S,C,A,max,min,pow,exp,tau,cl,rr,rand,pair,mat,group,add,ball,grid,pipe,path,fuse}=K;
 const arm=group(parent,side<0?'Ice hierophant • left arm':'Ice hierophant • right arm');
 arm.scale.x=side;
 const blue=mat('Lich • midnight enamel',0x16385f,.63,.291,'steel'),
    lapis=mat('Lich • lapis plates',0x235382,.58,.308,'steel'),
    iron=mat('Lich • blue-black edging',0x101f34,.72,.367,'steel'),
    gold=mat('Lich • raised frostwork',0xd09c4f,.79,.314,'steel'),
    old=mat('Lich • aged gilt',0x895323,.745,.487,'steel'),
    bone=mat('Lich • frozen ivory',0xc2bca4,.035,.552,'bone'),
    aged=mat('Lich • stained joints',0x82755f,.08,.56,'bone'),
    nail=mat('Lich • translucent horn',0x8db0b8,.25,.349,'bone'),
    ligament=mat('Lich • sinew',0x514439,.11,.633,'leather'),
    cloth=mat('Lich • torn cobalt silk',0x182b48,.073,.696,'cloth'),
    shade=mat('Lich • under robe',0x101728,.061,.783,'cloth'),
    thread=mat('Lich • abraded braid',0x806341,.31,.663,'cloth'),
    ice=mat('Lich • cleaved glacier ice',0x6abedb,.22,.168,'skip'),
    lightIce=mat('Lich • ice fractures',0xc1f2fe,.17,.21,'skip');
 const mix=(a,b,t)=>a+(b-a)*t,g=(x,w)=>exp(-x*x/(w*w)),
   at=(a,x,y,z)=>a.clone().add(V(x,y,z)), 
   sum=(p,a,x,b,y)=>p.clone().addScaledVector(a,x).addScaledVector(b,y),
   interp=(a,b,t)=>a.clone().lerp(b,t),U=V(0,1,0),tip=(a,b)=>a.clone().sub(b).normalize();
 function basis(v){
   let z=v.clone().normalize(),x=(A(z.y)>.93?V(0,0,1):U).clone().cross(z).normalize(),y=z.clone().cross(x);
   return {x,y,z,ring:(a,r,s=r)=>x.clone().multiplyScalar(C(a)*r).addScaledVector(y,S(a)*s)}
 }
 function frame(o,name,a,b){
   let v=b.clone().sub(a),{x,y,z}=basis(v),p=group(o,name,...a.toArray());
   p.quaternion.setFromRotationMatrix(new T.Matrix4().makeBasis(x,y,z));return p
 }
 function line(o,m,pts,r=.002,n=6,L=0,loop=false){
   return pipe(o,m,pts.map(p=>p.toArray()),r,n,L||max(5,pts.length*2),loop)
 }
 function strip(o,m,fn,w=.002,k=16,n=6,loop=false){
   return path(o,m,k,t=>fn(t).toArray(),w,n,loop)
 }
 function gem(o,A,B,w,h=w*.78,low=.64,n=6){
   let q=basis(B.clone().sub(A)),phase=rr(0,tau),c=rr(.77,1);
   const p=(j,i)=>{
    let a=phase+tau*j/n,r=[.27,.91,1,.76,0][i],t=[0,.128,low,low+.087,1][i];
    return interp(A,B,t).add(q.ring(a,r*w,r*h))
   };
   let pos=[],colors=[];
   const tri=(a,b,d,f)=>{
    for(let v of [a,b,d]){pos.push(...v.toArray());colors.push(f*.78,f*.933,min(1,f*1.16))}
   };
   for(let j=0;j<n;j++)for(let i=0;i<4;i++){
    let a=p(j,i),b=p(j+1,i),d=p(j,i+1),e=p(j+1,i+1),f=(.565+.355*pow(S(j*2.7),2))*(.48+i*.16)*c;
    tri(a,b,d,f);if(i<3)tri(b,e,d,f*1.034)
   }
   let G=new T.BufferGeometry();
   G.setAttribute('position',new T.Float32BufferAttribute(pos,3));
   G.setAttribute('color',new T.Float32BufferAttribute(colors,3));G.computeVertexNormals();add(o,ice,G);
   for(let j=0;j<n;j+=3)line(o,lightIce,[p(j,1),p(j,2),p(j,3),B],t=>min(.0013,w*.055)*pow(S(P*t),.59),4,5)
 }
 function os(o,a,b,r,h=.97,irregular=1){
   let f=basis(b.clone().sub(a)),phase=rr(0,8),curve=rr(-.16,.22),D=b.distanceTo(a),
    p=(t,w,bias=0)=>{
     let u=.639+.44*g(t-.092,.109)+.493*g(t-.904,.124)+.059*S(t*8+phase),
       v=1+.088*S(3*w+phase+t)+.06*C(5*w-t*4)+.034*S(9*w+t*7+phase)*irregular,
       e=pow(cl(min(t,1-t)*15+.18),.53),k=r*u*v*e+bias,s=.084*r*S(2*w+phase)*(g(t-.09,.13)-g(t-.91,.13));
     return interp(a,b,t).addScaledVector(f.x,r*curve*S(P*t)).addScaledVector(f.z,s).add(f.ring(w,k,k*h))
    };
   grid(o,bone,14,15,(t,u)=>p(t,tau*u).toArray(),true,(t,u)=>{
    let e=.79-.254*g(t-.11,.113)-.21*g(t-.886,.123)+.099*S(6.283*u*5+phase+4*t)+.079*S(48*u+t*11)+.04*C(56*t+6*u);
    return [e,e*.967,e*.925]
   });
   for(let w of [phase,phase+2.42]){
    strip(o,aged,t=>p(.099+.811*t,w+.311*S(3*t+w),.000045),t=>min(.0017,r*.069)*S(P*t),9,4)
   }
   for(let t of [.078,.924]){
    let pos=interp(a,b,t);
    ball(o,bone,...pos.toArray(),r*.874,r*h*.891,min(D*.157,r*.91),0,0,0,8)
   }
 }
 function collar(o,m,fn,d=.003,n=40){
   strip(o,m,t=>fn(tau*t),d,n,7,true)
 }
 const elbow=V(.4,-.49,.07),wrist=V(.72,-.34,.51),orb=V(.83,.04,.68),
   upper=frame(arm,'Humerus • funeral sleeves',V(),elbow),
   bracer=frame(arm,'Royal vambrace',elbow,wrist),lengthUpper=elbow.length(),B=wrist.distanceTo(elbow);
 const ring=(z,r,a,h=r)=>V(C(a)*r,S(a)*h,z);
 // Bony elbow, paired forearm bones, and weighted scraps of torn silk.
 os(upper,V(0,0,.041),V(.003,-.012,lengthUpper-.003),.061,.905);
 for(let d of pair){
  os(bracer,V(d*.035,0,.015),V(d*.025,-.002,B+.012),d>0?.031:.034,.92);
  ball(bracer,aged,.044*d,-.013,.018,.042,.063,.052,0,.14*d,.25*d,14);
  ball(bracer,bone,.043*d,-.009,.01,.044,.058,.048,0,.17*d,.24*d,14);
  line(bracer,ligament,[V(.057*d,-.018,.027),V(.045*d,-.027,.1),V(.029*d,-.016,B)],.0046,6,12)
 }
 for(let layer=0;layer<3;layer++){
  let N=96,phase=rr(0,8);
  const clothAt=(t,a,r0=0)=>{
   let bottom=pow(.5-.5*S(a),1.6),f=1-t,
    torn=.035*S(9*a+phase)+.019*S(17*a+2)+.014*C(28*a)+.019*S(41*a+phase),
    z=mix(.032,lengthUpper-.041-.092*layer+torn,t),
    folds=S(9*a+1.6*z+phase)+.59*S(16*a+2.1*z)+.27*S(23*a+phase-4*z)+.13*S(41*a+7*z),
    r=.095+.013*layer+.023*S(P*t)+.017*folds+.013*f+.005*S(z*32-4*a)+.003*S(a*31-t*4)+r0,
    p=ring(z,r,a);
   p.y-=bottom*pow(t,1.67)*(.178+.082*layer+torn);
   p.z+=bottom*pow(t,1.52)*(.097+.041*layer+torn*.51);
   return p
  };
  grid(upper,layer===0?shade:cloth,N,27,(t,u)=>clothAt(t,tau*u).toArray(),true,(t,u)=>{
    let k=.78+.12*S(9*tau*u+phase)+.048*S(29*tau*u-2*t)+.044*S(18*t+19*u)-.174*g(t-.97,.087);
    return k
  });
  collar(upper,layer===2?thread:shade,a=>clothAt(.991,a,.0007),.00169,96);
  if(layer===2){
   for(let k of [.816,.848,.882])collar(upper,k===.848?gold:old,a=>clothAt(k,a,.0016),k===.848?.00171:.00215,94);
   for(let j=0;j<12;j++){
    let a=tau*(j+.5)/12;
    for(let d of pair)strip(upper,thread,t=>clothAt(.513+.293*t,a+d*.111*S(P*t),.0018),
     t=>.00181*S(P*t),13,5);
    strip(upper,old,t=>clothAt(.554+.198*t,a,.0014),t=>.00186*S(P*t),9,4)
   }
  }
  for(let j=0;j<46;j++){
   let a=rr(0,tau),w=rr(.016,.117),p=clothAt(.996,a),L=rr(.023,.144),b=rr(-.027,.031);
   function loose(t,x){
    let h=clothAt(.98,a+x*w*(1-.91*t),.001);
    return at(h,t*(b+.0035*S(11*t+j)),-t*L*(.84+.08*x),t*L*(.86+.15*x))
   }
   if(j%3===0)grid(upper,j%2?cloth:shade,3,7,(t,u)=>loose(t,2*u-1).toArray(),false,(t,u)=>.69+.175*S(12*u+4*t));
   strip(upper,j%4?thread:cloth,t=>loose(t,.27),t=>.00121*(1-.974*t),6,4)
  }
 }
 // The shaft of the forearm is fluted and narrows toward the carpus.
 function R(t){
  return .127-.056*t+.023*g(t-.097,.138)+.012*g(t-.945,.102)+.0065*S(t*P)
 }
 function surface(t,a,k=0){
  let r=R(t)+k+.0048*C(a*8+t*.5);
  return ring(.043+t*(B-.094),r,a,r*.918)
 }
 grid(bracer,blue,72,37,(t,u)=>surface(t,tau*u).toArray(),true,(t,u)=>.76+.174*C(tau*u*8+t*.5)+.055*S(t*52+12*u));
 for(let d of [0,1]){
  let s=d?-1:1;
  grid(bracer,iron,52,5,(t,u)=>{
   let p=surface(d,tau*u,-R(d)*t*.73);p.z-=s*.013*S(P*t);
   return p.toArray()
  },true,null,!d);
  for(let [dist,r,m] of [[.003,.009,old],[.029,.0056,gold],[.063,.0034,old],[.096,.0047,gold],[.119,.0024,old]]){
   collar(bracer,m,a=>surface(d+s*dist,a,.005),r,45)
  }
  grid(bracer,old,56,7,(t,u)=>surface(d+s*(.034+.058*t),tau*u,.004+.0016*S(t*P)).toArray(),true,(t,u)=>.66+.23*C(26*tau*u)*S(t*P),d===1);
  for(let j=0;j<20;j++){
   let a=tau*j/20,p=surface(d+s*.061,a,.008);
   ball(bracer,gold,...p.toArray(),.0047,.0047,.0056,0,0,0,7)
  }
 }
 // Eight convex tongues of enamel under a chased gold tracery.
 for(let lane=0;lane<8;lane++){
  let a0=tau*lane/8,k=lane%2,
   field=(t,u,r=0)=>{
    let a=a0+u*(.318+.021*S(t*P))*(.67+.33*pow(S(P*t),.55))-.049*t,
     v=mix(.129-.077*(1-A(u)),.878+.052*(1-A(u)),t);
    return surface(v,a,.006+.0063*(1-u*u)*S(P*t)+r)
   };
  grid(bracer,k?blue:lapis,12,22,(t,u)=>field(t,2*u-1).toArray(),false,(t,u)=>.713+.242*S(P*u)-.122*g(t-.026,.086));
  for(let d of pair){
   strip(bracer,old,t=>field(t,d,.00072),.00381,18,6);
   strip(bracer,gold,t=>field(t,d*.881,.0015),.00158,18,5);
   strip(bracer,gold,t=>field(.14+.69*t,d*.629*pow(S(t*P),.89),.0029),t=>.00257*(.54+.46*S(P*t)),18,6);
   for(let j=0;j<3;j++){
    let q=.207+j*.184;
    strip(bracer,gold,t=>field(q+.162*t,d*.479*(1-t)*S(.25+t*3.13),.0027),t=>.00197*S(P*t),9,5);
    strip(bracer,old,t=>field(q+.05+.107*t,d*(.86-.199*S(P*t)),.0025),t=>.00214*S(P*t),8,5)
   }
  }
  strip(bracer,gold,t=>field(.139+.699*t,0,.0027),.00224,16,6);
  let p=field(.313,0,.005),N=V(C(a0),S(a0),0);
  collar(bracer,gold,a=>field(.313+.092*C(a),.432*S(a),.004),.00328,16);
  gem(bracer,p,p.clone().addScaledVector(N,.033),.0154,.019,.48,5);
  for(let v of [.645,.789]){
   let p=field(v,0,.005);
   ball(bracer,gold,...p.toArray(),.0061,.0061,.0061,0,0,0,7)
  }
  // Individually set splinters grow back over the elbow, stopping clear of the hand.
  let p0=surface(.114,a0,-.013),p1=surface(.028,a0,.029+rr(.009,.042));
  p1.z-=rr(.087,.169);
  gem(bracer,p0,p1,rr(.024,.043),rr(.018,.031),rr(.43,.64),6);
  if(!k)for(let d of pair){
   let a=a0+d*.132,p=surface(.151,a,-.016),q=surface(.081,a+d*.119,.046);
   q.z-=rr(.024,.081);gem(bracer,p,q,.017,.015,.52,5)
  }
 }
 // The carpal bones sit over a pair of exposed tendons.
 const forward=V(.593,0,.805).normalize(),rightward=V(.805,0,-.593).normalize(),palm=V(.81,-.29,.62);
 const place=(p,r,f,h)=>sum(p,rightward,r,forward,f).addScaledVector(U,h);
 const radial=(a)=>forward.clone().multiplyScalar(C(a)).addScaledVector(rightward,S(a));
 function join(o,p,r,l=1){
  ball(o,aged,...p.toArray(),r*.891,r*.768,r*.922,.23,.17,.13,9);
  for(let d of pair){
   let q=at(p,d*r*.254,d*r*.109,d*r*.178);
   ball(o,bone,...q.toArray(),r*.774*l,r*.843,r*.798,.28*d,-.61*d,.18,10)
  }
 }
 for(let i=0;i<7;i++){
  let p=place(wrist,((i%4)-1.5)*.021,.001+floorDiv(i,4)*.03,-.001+.011*floorDiv(i,4));
  join(arm,p,.0216,.86)
 }
 function floorDiv(i,k){return Math.floor(i/k)}
 const digits=[];
 // Four rays fan around the forward side of the orb. The opposed thumb
 // cups the outer rim, leaving a clear aperture above the palm.
 const spread=[-1.42,-.8,-.211,.436,1.779];
 for(let i=0;i<5;i++){
  let thumb=i===4,little=i===0,a=spread[i],dir=radial(a),tangent=U.clone().cross(dir).normalize(),
   s=thumb?.031:(i-1.5)*.0185,
   origin=place(wrist,s,.024,.01-.002*i),
   knuckle=thumb?place(palm,.088,-.05,-.005):place(palm,(i-1.44)*.043,.093-.016*A(i-1.6),.022-.014*A(i-1.5)),
   tendon=interp(origin,knuckle,.53).addScaledVector(U,-.009),
   r=thumb?.024:little?.0188:.022;
  os(arm,origin,knuckle,r,1.06);
  join(arm,knuckle,r*1.034);
  line(arm,ligament,[at(origin,0,-.012,0),at(tendon,0,-.008,0),at(knuckle,0,-.014,0)],t=>.00333*(.357+.643*S(P*t)),6,11);
  if(i<4)line(arm,aged,[at(origin,0,.013,0),at(tendon,0,.022,0),at(knuckle,0,.014,0)],t=>.00211*(.42+.58*S(P*t)),5,9);
  let p=group(arm,['Little finger','Ring finger','Middle finger','Index finger','Opposed thumb'][i],...knuckle.toArray());
  let center=orb.clone().sub(knuckle),a0=V(),
   a1=center.clone().addScaledVector(dir,thumb?.16:little?.164:.177).addScaledVector(U,thumb?-.24:-.219),
   a2=center.clone().addScaledVector(dir,thumb?.211:.222).addScaledVector(U,little?-.153:-.132),
   a3=center.clone().addScaledVector(dir,little?.225:.237).addScaledVector(U,thumb?-.083:little?-.091:-.057),
   hook=center.clone().addScaledVector(dir,thumb?.213:little?.218:.221).addScaledVector(U,[-.019,.025,.045,.014,-.006][i]);
  a1.addScaledVector(tangent,.012*S(1.7*i));
  a2.addScaledVector(tangent,.018*S(2*i+1));
  a3.addScaledVector(tangent,.011*S(1.1*i));
  let pts=[a0,a1,a2,a3];
  for(let k=0;k<3;k++){
   let R=r*(1-.143*k);
   os(p,pts[k],pts[k+1],R,.9);join(p,pts[k+1],R*.856);
   if(k===0&&(i===1||thumb)||k===1&&i===3){
    let A=pts[k],B=pts[k+1],Q=basis(B.clone().sub(A));
    function signet(v,a,t=0){return interp(A,B,v).add(Q.ring(a,R*.812+t))}
    grid(p,old,22,6,(t,u)=>signet(.319+.229*t,tau*u,.0008*S(P*t)).toArray());
    for(let v of [.31,.551])collar(p,gold,a=>signet(v,a),.00226,17);
    let r0=interp(A,B,.421).addScaledVector(dir,R*.657),r1=r0.clone().addScaledVector(dir,.022);
    gem(p,r0,r1,.0092,.0089,.41,5)
   }
  }
  let claw=t=>interp(a3,hook,t).addScaledVector(dir,.012*S(P*t));
  const cap=tip(hook,a3),normal=tangent.clone().cross(cap).normalize();
  grid(p,nail,12,13,(t,u)=>{
   let a=tau*u,k=r*.658*pow(1-t,.754)*(.83+.17*C(a*3));
   return sum(claw(t),tangent,S(a)*k,normal,C(a)*k*1.27).toArray()
  },true,(t,u)=>.43+.377*t+.131*S(tau*3*u));
  strip(p,lightIce,t=>claw(t).addScaledVector(normal,r*.72*pow(1-t,.82)),t=>.00141*S(P*t),9,4);
  digits.push({p,tangent,i})
 }
 // Short, gilt lamellae overlap the bare wrist on its dorsal side.
 for(let j=-2;j<=2;j++){
  const a=-P/2+j*.573;
  function scale(t,u){
   let r=.066-.037*t+.008*S(P*t)+.002*C(u*P),z=B-.052+.077*t-.016*t*A(u);
   return ring(z,r,a+u*(.29-.025*t),r*.931)
  }
  grid(bracer,j%2?iron:blue,8,9,(t,u)=>scale(t,2*u-1).toArray(),false,(t,u)=>.744+.21*S(P*u));
  for(let d of pair)strip(bracer,gold,t=>scale(t,d),.00197,11,5);
  strip(bracer,old,t=>scale(.982,2*t-1),.00218,10,5);
  strip(bracer,gold,t=>scale(.09+.809*t,0),t=>.00257*S(P*t),10,5)
 }
 // The parent supplies the spell and the global arm motion.
 fuse(arm);
 arm.traverse(node=>{if(node.isMesh){node.castShadow=true;node.receiveShadow=true}});
 function update(t=0,cast=0){
  let h=cl(cast);
  for(let {p,tangent,i} of digits){
   let flex=.153*(1-h)+.013*S(2.16*t+.71*i)*(1-.67*h);
   p.quaternion.setFromAxisAngle(tangent,flex)
  }
 }
 update(0,0);return update
};
})();
