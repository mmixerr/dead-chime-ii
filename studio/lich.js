(()=>{
window.makeLich=function(){
const {T,V,P,S,C,A,max,min,pow,exp,sqrt,tau,cl,rr,rand,pair,mat,group,add,ball,tor,grid,pipe,path,lathe,cyl,extrude,fuse}=ChimeKit(369);
const root=group(null,'Измор · Хранитель вечной зимы'),floating=group(root,'Вознесение',0,1.98,0),body=group(floating,'Архиерей'),coat=group(body,'Синий шёлк'),chest=group(body,'Кираса из лунного серебра');
const robeUpdate=window.lichRobe?.(floating),mask=group(body,'Череп',0,1.285,.124),jaw=window.lichFace?.(mask);
const indigo=mat('Сумеречный бархат',0x1d2254,.14,.67,'cloth'),black=mat('Оксидированное серебро',0x14203f,.71,.3),blue=mat('Синяя эмаль',0x21477b,.65,.235),gold=mat('Сусальное золото',0xd3a65c,.84,.285),bronze=mat('Коричневая патина',0x895031,.72,.44),silver=mat('Серебро',0xb1ccdc,.84,.27),frost=mat('Лёд',0x75d9f9,.35,.199,'skip',.32),gem=mat('Сапфир',0x1674b7,.45,.16,'skip',.23),hot=mat('Зимнее солнце',0x5deaff,.11,.21,'skip',2.52),white=mat('Всполох',0xc2ffff,.06,.113,'skip',3.31),dark=mat('Кобальтовый кварц',0x0f3e7d,.47,.25,'skip',.12);
function ice(p,m,b,t,r,roll=0,n=6){
 let start=V(...b),dir=V(...t).sub(start),a=dir.length();
 let q=lathe(p,m,[[0,.01*r],[a*.09,.8*r],[a*.23,r],[a*.741,r*.71],[a,.0001]],n,roll,(v,f,u,i)=>{if(i===3)v[2]+=.073*a*S(f+roll);return v},(u,k,i,j)=>[.16+.75*u,.26+.72*u,.52+.48*u].map(x=>x*(.79+.18*S(173*j+roll))));
 q.position.copy(start);q.quaternion.setFromUnitVectors(V(0,0,1),dir.normalize());let g=q.geometry;q.geometry=g.toNonIndexed();g.dispose();q.geometry.computeVertexNormals();return q}
const ell=(a,r,h,y,z=0)=>[r*S(a),y,h*C(a)+z];
function rim(p,m,y,r,d,h=.7,z=0){let a=tor(p,m,0,y,z,r,d,P/2,0,0,68);a.scale.y=h;return a}
function flat(p,m,pts,depth=.015){
 let shape=new T.Shape();pts.forEach(([x,y,z],i)=>{if(i==0)shape.moveTo(x,y);else shape.lineTo(x,y)});shape.closePath();
 let g=new T.ExtrudeGeometry(shape,{depth,bevelEnabled:true,bevelSize:.004,bevelThickness:.004,bevelSegments:2});g.translate(0,0,pts[0][2]);return add(p,m,g)}
function emblem(p,x,y,z,r){
 const e=group(p,'Звезда зимы',x,y,z);e.scale.setScalar(r);
 ball(e,black,0,0,0,1,1,.42);tor(e,gold,0,0,.2,.91,.072);
 tor(e,silver,0,0,.335,.724,.025);tor(e,bronze,0,0,.37,.599,.085);
 for(let i=0;i<8;i++){let u=tau*i/8;
 let fn=(a,b,c)=>[a*C(u)+b*S(u),b*C(u)-a*S(u),c];
 let len=i%2?.94:i%4?1.18:1.55;
 let m=i%2?bronze:gold;
 let pts=[fn(-.14,.66,.29),fn(0,len,.29),fn(.14,.66,.29),fn(0,.37,.29)];
 flat(e,m,pts,.09);pipe(e,silver,[pts[3],fn(0,.74,.54),pts[1]],.017,6,9);
 let a=fn(.3,.72,.32);ball(e,gold,...a,.061,.061,.061,0,0,0,10)}
 ice(e,gem,[0,-.8,.46],[0,.8,.46],.412,P/4);
 ice(e,hot,[0,-.53,.783],[0,.53,.783],.14,0);
 fuse(e);return e}
const base=[[0,.322,.24],[.085,.325,.207],[.25,.285,.192],[.45,.36,.25],[.64,.456,.275],[.79,.511,.24],[.904,.394,.19],[.94,.17,.148],[1.23,.152,.147]];
grid(coat,indigo,99,base.length-1,(t,u,i)=>{let [y,r,w]=base[i],a=tau*u,b=.012*S(a*19+t*3);return ell(a,r+b,w+b,y)},true,(t,u)=>.64+.18*S(u*19*tau+t*3)+.19*t);
for(let s of pair){
 for(let j=0;j<6;j++){
 let z0=.245+j*.014,y0=.105+j*.109,mag=.31+.027*j;
 function curve(t,u){
 let x=.029+mag*pow(t,.82),z=z0*sqrt(max(.001,1-t*t))+.021*S(P*t)+.014*S(P*u)-.015*t;
 return [s*x,y0+.212*pow(t,1.47)+u*(.038+.094*S(P*pow(t,.73)))+.032*S(P*t),z]}
 grid(chest,j%2?blue:black,13,35,(t,u)=>curve(t,u),false,(t,u)=>.55+.38*S(P*u)+.1*S(P*t),s>0);
 for(let [m,u,d] of [[silver,0,.0095],[gold,1,.007],[bronze,.91,.004]])path(chest,m,26,t=>curve(t,u),d,7);
 path(chest,black,32,t=>curve(t,.36),t=>.022*S(P*t)+.002,7);
 for(let i=1;i<6;i++)ball(chest,gold,...curve(i/7,.63),.0105,.0105,.0105,0,0,0,10);
 }
 for(let k=0;k<4;k++){
 let x=.05*k;
 pipe(chest,k%2?bronze:gold,[[s*.012,.633-k*.024,.35],[s*.14,.595-.038*k,.319],[s*.28,.613-.031*k,.276],[s*.44,.755-.023*k,.233],[s*.548,.866,.167]],.006,7,28)
 }
 // Folded standing collar framing the jaw and ears.
 function cv(t,u){
 let a=.39+u*2.83,w=.185+t*(.185+.16*S(u*P)),y=.69+.21*u+t*(.22+.29*S(u*P)+.15*u+.105*S(6*u*P)*u*(1-u)*2);
 return [s*S(a)*w,y,C(a)*w-.047-.065*t+.034*S(19*u+t)*t]}
 grid(coat,blue,56,22,cv,false,(t,u)=>.44+.48*t+.16*S(19*u+t),s<0);
 for(let j of [.03,.89,.97,1])path(coat,j===1?gold:j===.97?bronze:silver,54,u=>cv(j,u),j===1?.013:.006,7);
 for(let i=0;i<13;i++)path(coat,i%2?gold:black,18,t=>cv(t,i/13),.006,6);
}
for(let j=0;j<6;j++){
 let r=.158-.008*j,y=.92+j*.049;
 rim(chest,j%2?black:gold,y,r,.017,.89,.045);
}
pipe(chest,gold,[[0,-.047,.25],[0,.225,.3],[0,.515,.341],[0,.72,.355],[0,.878,.22]],.045,8,22);
for(let j=0;j<5;j++)ice(chest,j%2?gem:hot,[0,.104+j*.076,.34],[0,.17+j*.076,.383],.023);
emblem(body,0,.638,.382,.142);
for(let i=0;i<3;i++){
 let r=.396-.029*i,w=.295-.018*i,y=-.062+.079*i;
 grid(chest,black,72,5,(t,u)=>ell(tau*u,r-.021*t,w-.019*t,y+.094*t+.03*(1-C(u*tau))),true);
 for(let k of [0,1])path(chest,k?gold:bronze,60,t=>ell(tau*t,r-.021*k,w-.019*k,y+.094*k+.03*(1-C(t*tau))),.01,7,true);
 for(let j=0;j<24;j++)ball(chest,j%4?gold:frost,...ell(j*tau/24,r-.01,w-.009,y+.045+.03*(1-C(j*tau/24))),.012,.013,.012,0,0,0,10)
}
emblem(body,0,.039,.313,.098);
for(let s of pair)for(let k=0;k<3;k++){
 const cord=t=>[s*(.035+.357*t),.013+.09*t-S(P*t)*(.12+.07*k),.32-.28*t*t+.052*S(P*t)];
 for(let i=0;i<=18;i++){let t=i/18,q=tor(chest,(i+k)%3?gold:silver,...cord(t),.0165,.0029,i%2?.82:-.46,-.23,-.33,12);q.scale.x=1.28}
}
const arms=[];
for(let s of pair){
 const arm=group(body,s===1?'Левая рука':'Правая рука',s*.49,.81,.005);
 const hand=window.lichArm?.(arm,s),pad=group(body,'Оплечье прелата',s*.482,.84,-.015);
 arms.push({s,arm,hand,pad});
 for(let j=0;j<3;j++){
 let y=-.168+j*.103,x=.167-.072*j;
 function shell(t,u){
 let a=tau*u,r=(.215+j*.038)*pow(max(.0002,1-t*t),.56);
 return [s*(x+.085*t+r*S(a)),y+.222*t+.102*S(a)+.045*C(3*a)*(1-t),r*1.1*C(a)]}
 grid(pad,j%2?blue:black,72,19,shell,true,(t,u)=>.69+.21*S(P*t)+.099*C(6*tau*u),s<0);
 for(let [v,m,d] of [[0,gold,.013],[.12,silver,.006],[.2,bronze,.004]])path(pad,m,54,u=>shell(v,u),d,8,true);
 for(let i=0;i<18;i++)ball(pad,gold,...shell(.27,i/18),.011,.011,.011,0,0,0,9);
 }
 for(let i=0;i<9;i++){
 let a=i/8*3.54-.25,x=.265*S(a),z=.237*C(a),k=S(i/8*P);
 let start=[s*(.025+x*.53),.091,z*.65],tip=[s*(.103+x*1.87),.287+k*(i%2?.232:.16)+rr(-.04,.046),z*1.45-.18];
 ice(pad,bronze,start,tip.map((f,j)=>f*.64+start[j]*.36),.086,.1);
 ice(pad,i%3?gem:frost,start,tip,.066,i*.9);
 ice(pad,frost,[s*(.027+x*.61),.138,z*.85],tip.map((v,j)=>v+(j===2?.013:0)),.019,i*.7)
 }
 for(let j of pair)pipe(pad,gold,[[0,.017,.264],[s*.114,.149,.246],[s*.244,.22,j*.088],[s*.352,.262,-.079]],r=>.018-.016*r,9,21);
 emblem(pad,.112*s,.054,.299,.085);
 fuse(pad);
}
fuse(chest);fuse(coat);

// A broken gold astrolabe, ice sundial and two moving spell orbits.
const halo=group(body,'Солнечное затмение',0,1.3,-.48);
for(let [r,d,m] of [[.701,.019,bronze],[.679,.007,gold],[.648,.0045,frost],[.578,.008,bronze],[.563,.004,gold]])tor(halo,m,0,0,0,r,d,0,0,0,104);
for(let i=0;i<48;i++){
 let a=tau*i/48,star=i%6===0;
 let at=(r,shift=0,z=.008)=>[r*S(a+shift),r*C(a+shift),z];
 pipe(halo,i%2?gold:bronze,[at(.585),at(.647,.027),at(.717),at(star?.96:i%2?.742:.787)],t=>.002+(1-t)*.007,6,9);
 if(!(i%3)){
  ice(halo,gold,at(.59),at(star?.997:.837),star?.043:.032);
  ice(halo,gem,at(.625,0,.026),at(star?.95:.801,0,.03),star?.029:.02);
  ball(halo,hot,...at(.703,0,.049),.011,.016,.012,0,0,0,10)
 }else pipe(halo,i%2?gold:frost,[at(.614,-.015),at(.638,.002),at(.615,.018)],.003,5,4)
}
fuse(halo);
for(let a of arms){
 let s=a.s,orb=group(a.arm,'Сердце зимы',s*.83,.04,.68),shell=group(orb,'Ледяное ядро');
 a.orb=orb;a.core=shell;
 add(shell,hot,new T.IcosahedronGeometry(.10,2));
 for(let k=0;k<6;k++){
 let r=.128+k*.007;
 let ring=tor(shell,k%2?hot:gem,0,0,0,r,.0055,k*.879,k*.41,k*1.766,36);
 ring.scale.x=1.08;
 }
 for(let k=0;k<32;k++){
 let t=2*(k+.5)/32-1,f=sqrt(1-t*t),a=k*2.3999;
 let q=[C(a)*f,t,S(a)*f],r=rr(.128,.194);
 ice(shell,k%3?frost:white,q.map(c=>c*.069),q.map(c=>c*r),rr(.009,.027),a,4)
 }
 fuse(shell);
 let belt=group(orb,'Орбита инея');a.belt=belt;
 for(let k=0;k<26;k++){let a=tau*k/26,r=.2+.04*C(a*4);
 ice(belt,k%2?hot:gem,[r*C(a),.045*S(2*a),r*S(a)],[r*C(a+.154),.038*S(a*2)+.012,r*S(a+.154)],k%4?.005:.015,a,5)}
 fuse(belt);
 const point=new T.PointLight(0x24cdff,.43,1.5,1.65);orb.add(point);a.point=point;
}
const shards=group(floating,'Ледяная буря'),sat=[];
for(let j=0;j<3;j++){
 let q=group(shards,'Вихрь кристаллов '+j);sat.push(q);
 for(let i=0;i<43;i++){
 let a=i*tau/43+j*2.12,r=rr(.79,1.265)+.052*j,h=-1.52+.374*j+rr(-.26,.28)+.151*S(2*a),l=i%5?rr(.01,.038):rr(.057,.215);
 let b=[r*S(a),h,r*C(a)];
 ice(q,i%5?i%2?frost:hot:gem,b,[b[0]+l*S(a)*.56,h+l,b[2]+l*C(a)*.56],.285*l,a,5);
 }
 fuse(q)
}
function update(time,mode){
 const active=mode!=='rest',attack=mode==='action',t=active?(time%4.8+4.8)%4.8:0,f=t*tau/4.8;
 const ramp=(a,b)=>{let r=cl((t-a)/(b-a));return r*r*(3-2*r)};
 const charge=attack?ramp(.22,1.78)*(1-ramp(1.86,2.44)):0;
 const blast=attack?ramp(1.76,2.205)*(1-ramp(2.42,3.54)):0;
 const strength=charge+.71*blast,sw=active?S(f):0,breath=active?S(2*f):0;
 floating.position.y=1.98+.054*sw+.21*charge-.055*blast;
 floating.rotation.y=.095*sw-.332*charge+.23*blast;
 body.rotation.set(.021*breath-.144*charge+.175*blast,.069*sw+.04*charge,-.052*sw+.13*charge-.054*blast,'YXZ');
 mask.rotation.set(.034+.047*breath-.14*charge-.083*blast,-.12*sw+.298*charge-.27*blast,.032*sw-.083*charge);
 halo.rotation.z=.137*sw+.77*charge-.23*blast;
 const phase=.72*sw+.21*(1-C(f));jaw?.(phase,strength);robeUpdate?.(phase,strength);
 for(let a of arms){let {arm,s,hand,pad,orb,core,belt,point}=a;
 let move=.048*sw*s+.035*breath,lead=s===-1?1:.66;
 arm.rotation.set(-.031*breath-.115*charge-.266*blast,-s*(.035*breath+.64*lead*blast-.108*charge),s*(move+lead*.584*charge-.11*blast),'YZX');
 pad.rotation.set(-.061*charge,0,s*(move*.53+.244*charge-.06*blast));
 if(typeof hand==='function')hand(phase,cl(strength));
 orb.position.set(s*.83,.046+.032*sw+.097*charge+.081*blast,.68+.045*charge+blast*(s<0?.784:.201));
 orb.scale.setScalar((s<0?1:.74)+.056*breath+.457*charge+.287*blast);
 core.rotation.set(f,2*f*s,f*s);belt.rotation.set(-.24+.19*sw,-s*f*2,.41*s);
 point.intensity=.42+.123*breath+.724*charge+.44*blast;
 }
 sat.forEach((g,i)=>{g.rotation.y=f*(i%2?1:-1)+.33*strength;g.position.y=.083*sw+.32*charge*(i+1);g.scale.setScalar(1+.224*blast)});
}
update(0,'rest');return {root,update}
}
})();

