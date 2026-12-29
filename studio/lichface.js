/* The Winter Precentor. Local cranial coordinates in metres, +Z forward. */
(function(){
'use strict';
window.lichFace=function(parent){
 const K=window.ChimeKit(177),{T,V,P,S,C,A,max,min,pow,exp,sqrt,tau,cl,rr,rand,pair,mat,group,add,ball,tor,grid,pipe,path,fuse}=K;
 const skull=group(parent,'Лич | Голова'),jawPivot=group(skull,'Мёртвая челюсть',0,-.093,-.012),
  jaw=group(jawPivot,'Нижняя дуга',0,.093,.012), crown=group(skull,'Корона ледяных колоколен');
 const bone=mat('Инеистая кость',0xcfc1a6,.073,.555,'bone'),ivory=mat('Гребень кости',0xd8caae,.076,.471,'bone'),
  patina=mat('Патина на кости',0x584b3e,.113,.649,'bone'),dark=mat('Глубокие впадины',0x050918,.015,.936,'skip'),
  enamel=mat('Потрескавшаяся эмаль',0xe8d8ae,.07,.421,'bone'),
  iron=mat('Северная сталь',0x122048,.734,.291,'steel'),blue=mat('Воронёная корона',0x223972,.687,.308,'steel'),
  bronze=mat('Старинные накладки',0x906036,.821,.383,'steel'),gold=mat('Позолоченный срез',0xe6b75f,.843,.274,'steel'),
  ice=mat('Глубинный лёд',0x397db9,.337,.177,'skip'),frost=mat('Иней на сколах',0x8ddbf4,.297,.205,'skip',.247),
  flame=mat('Глазницы | хлад',0x03bffb,.08,.214,'skip',2.24),core=mat('Глаза | пламя',0x6cf8ff,.038,.16,'skip',4.34),
  rune=mat('Гравировка инеем',0x0bbaef,.224,.247,'skip',1.329);
 function seq(list,t){
   const f=cl(t)*(list.length-1),i=min(list.length-2,Math.floor(f)),u=f-i,
    a=list[max(0,i-1)],b=list[i],c=list[i+1],d=list[min(i+2,list.length-1)];
   return b.map((q,j)=>q+.5*u*((c[j]-a[j])+u*(2*a[j]-5*q+4*c[j]-d[j]+u*(3*(q-c[j])+d[j]-a[j]))));
 }
 function loft(p,m,points,opt={}){
  const pts=points.map(a=>[...a.slice(0,4),a[4]??a[3]]),n=opt.n||16,l=(opt.l||5)*(points.length-1),phase=rr(0,tau);
  let u0=-1,x,y,w,h,center;
  function f(t,a,d=0){
   if(t!==u0){
    u0=t;const q=seq(pts,t);center=V(...q);w=max(.00009,q[3]);h=max(.00009,q[4]);
    const dir=V(...seq(pts,t+.00031)).sub(V(...seq(pts,t-.00031))).normalize();
    const ref=opt.ref?V(...opt.ref):V(0,0,1);
    x=ref.clone().cross(dir);if(x.lengthSq()<.001)x=V(0,1,0).cross(dir);
    x.normalize();y=dir.clone().cross(x).normalize();
   }
   const noise=.036*S(a*7+t*16+phase)+.025*C(a*4+S(t*9)+phase);
   const r=(1+(opt.rough??1)*noise)*(opt.shape?opt.shape(t,a):1);
   return center.clone().addScaledVector(x,(w*r+d)*C(a)).addScaledVector(y,(h*r+d)*S(a)).toArray();
  }
  grid(p,m,n,l,(t,u)=>f(t,tau*u),true,(t,u)=>{const a=tau*u;
    const k=opt.shade?opt.shade(t,a):.76+.168*S(P*t)+.079*S(11*a+phase+t*12)+.063*C(23*t+5*a);
    return k;
  });return f;
 }
 const mark=(p,m,pts,r=.001,k=6)=>pipe(p,m,pts,t=>r*(.035+pow(max(0,S(P*t)),.693)),k,max(6,pts.length*2));
 const eyeIce=mat('Отсвет в глубине глазниц',0x0582b4,.09,.561,'skip');
 const boneRows=[[-.174,.014,.017,.127],[-.168,.085,.076,.127],[-.149,.119,.099,.111],[-.126,.133,.122,.091],
  [-.099,.14,.164,.044],[-.073,.172,.192,.013],[-.052,.199,.199,.002],[-.022,.195,.213,-.014],[.014,.197,.219,-.024],
  [.047,.205,.226,-.025],[.091,.211,.222,-.023],[.133,.203,.208,-.024],[.181,.175,.184,-.027],
  [.213,.116,.134,-.026],[.231,.053,.063,-.018],[.236,.0002,.0002,-.017]];
 const smooth=x=>(x=cl(x),x*x*(3-2*x));
 function shape(t,a){
   const [y,rx,rz,z0]=seq(boneRows,t),x=rx*S(a),A0=A(x),front=smooth((C(a)-.094)/.51);
   const dy=y-(.004+.329*(A0-.1)),u=(A0-.104)/.075,v=dy/.056;
   const socket=pow(pow(A(u),2.52)+pow(A(v),2.52),1/2.52);
   const sn=(A0-.014)/(.006+.021*cl((-.016-y)/.085)),ny=(y+.068)/.051;
   const nose=pow(pow(A(sn),2.19)+pow(A(ny),2.62),.44);
   const eye=smooth((1.13-socket)/.414),pit=smooth((1.063-nose)/.37);
   const brow=exp(-pow((socket-1.153)*6.81,2));
   const muzzle=exp(-pow((A0-.063)/.033,2)-pow((y+.119)/.045,2));
   const cheek=exp(-pow((A0-.145)/.038,2)-pow((y+.063)/.033,2));
   const temple=exp(-pow((A0-.175)/.041,2)-pow((y-.022)/.061,2));
   const toothline=exp(-pow((y+.148)/.021,2));
   const q=S(115*x+S(y*45)*1.24)*S(y*89+2*S(x*68)),g=S(421*x+36*y)*C(y*415+9*x);
   const z=z0+rz*C(a)+front*(-.084*eye-.082*pit+.018*brow+.012*muzzle+.042*cheek-.021*temple+
    .0042*toothline*C(231*x)+.0023*q+.00098*g);
   const shadow=1-front*(.99*eye+.986*pit+.32*temple);
   const l=max(.011,shadow)*(.817+.114*q+.125*g+.094*S(30*a+sinus(t))+.11*brow-.12*toothline);
   return [[x*(1+.004*q),y,z],[l*(1-.79*eye-.7*pit),l*(1-.61*eye-.56*pit),l*(1-.14*eye)]];
 }
 function sinus(t){return 9*t+.931*S(11*t)}
 grid(skull,bone,192,128,(t,u)=>shape(t,u*tau)[0],true,(t,u)=>shape(t,u*tau)[1]);
 // Inner oral vault and the moving mandibular horseshoe.
 loft(skull,dark,[[0,-.239,.096,.008],[0,-.222,.088,.084,.063],[0,-.183,.077,.131,.096],
   [0,-.142,.066,.148,.109],[0,-.099,.043,.081,.055]],{ref:[0,0,1],n:32});
 const jawPath=[[-.158,-.074,-.021,.009,.012],[-.164,-.112,-.007,.027,.039],[-.156,-.17,.003,.031,.047],
  [-.141,-.219,.034,.033,.044],[-.117,-.239,.097,.027,.033],[-.076,-.251,.15,.027,.035],[-.039,-.255,.177,.034,.031],
  [0,-.259,.184,.038,.032],[.039,-.255,.177,.034,.031],[.076,-.251,.15,.027,.035],[.117,-.239,.097,.027,.033],
  [.141,-.219,.034,.033,.044],[.156,-.17,.003,.031,.047],[.164,-.112,-.007,.027,.039],[.158,-.074,-.021,.009,.012]];
 const lower=loft(jaw,bone,jawPath,{ref:[0,1,0],n:25,l:6,rough:1.75,shape:(t,a)=>1+.079*C(3*a+S(t*19))});
 for(const s of pair){
  // Brow and supraorbital foramen are sharply bevelled, swept back into the temple.
  const ridge=loft(skull,ivory,[[.001*s,.032,.18,.011],[.034*s,.04,.192,.032,.027],[.076*s,.058,.191,.033,.031],
   [.118*s,.071,.168,.034,.033],[.161*s,.081,.128,.03,.032],[.185*s,.078,.084,.024,.026],[.192*s,.064,.021,.006]],
    {ref:[0,1,0],rough:1.67,n:23,shape:(t,a)=>1+.156*C(3*a+t)});
  const rim=loft(skull,bone,[[.036*s,-.031,.186,.005],[.066*s,-.056,.186,.019,.016],
   [.114*s,-.056,.17,.023,.018],[.156*s,-.036,.143,.021,.022],[.177*s,-.011,.108,.014,.016],
   [.182*s,.035,.086,.014,.016],[.179*s,.068,.071,.005]],{rough:1.83,n:22});
  const cheek=loft(skull,ivory,[[.081*s,-.113,.145,.005],[.105*s,-.086,.153,.025,.027],
   [.144*s,-.069,.143,.036,.031],[.181*s,-.056,.119,.028,.027],[.204*s,-.053,.066,.018,.023],
   [.21*s,-.052,.009,.016,.018],[.196*s,-.038,-.045,.014,.016],[.178*s,-.021,-.08,.009]],{ref:[0,1,0],n:22,rough:1.58});
  loft(skull,bone,[[.023*s,-.019,.194,.006],[.028*s,-.042,.206,.009,.012],
   [.04*s,-.086,.211,.009,.012],[.051*s,-.111,.198,.016,.019],[.054*s,-.147,.193,.011,.015],
   [.053*s,-.162,.19,.004]],{n:19,rough:1.49});
  loft(skull,dark,[[.007*s,-.107,.203,.002],[.019*s,-.088,.207,.016,.009],
   [.015*s,-.057,.203,.012,.008],[.011*s,-.029,.2,.003]],{n:16});
  // Oblique, deep black eye cups, cold cores and pointed trailing fire.
  grid(skull,eyeIce,52,16,(t,u)=>{
    const a=tau*u,r=.002+t*1.075,x=.103+.075*r*C(a),
     y=.004+.317*(x-.103)+.056*r*S(a),
     z=.191-.087*pow(x/.182,2.25)-.052*(1-r*r);
    return [s*x,y,z];
  },true,(t,u)=>{const a=.012+.424*pow(1-t,1.69);return [a,a,a*1.17]});
  const eye=loft(skull,flame,[[.05*s,-.01,.172,.0004],[.078*s,-.007,.171,.012,.01],
   [.106*s,.002,.16,.017,.014],[.136*s,.017,.139,.011,.009],[.158*s,.036,.112,.0004]],{ref:[0,1,0],n:15});
  loft(skull,core,[[.071*s,-.009,.183,.0005],[.099*s,-.002,.176,.008,.006],
   [.125*s,.009,.16,.006,.005],[.147*s,.024,.132,.0003]],{ref:[0,1,0],n:14});
  for(let j=0;j<3;j++){
    const x=(.109+.009*j)*s;
    mark(skull,flame,[[x,.006+.005*j,.149-.008*j],[x+s*.004,.012+.004*j,.148-.008*j],
     [x+s*.01,.017+.006*j,.142-.009*j],[x+s*.013,.019+.009*j,.138-.01*j]],.0026-j*.00045);
  }
  // Individually tapered molars, canines and incisors, stained at the roots.
  for(const low of [false,true])for(let i=0;i<9;i++){
   const alpha=(i+.48)*.169,dx=low?.107:.115,dz=low?.121:.13,
    x=s*dx*S(alpha),z=.074+dz*C(alpha),d=low?1:-1,
    y=(low?-.23:-.15)+.018*pow(i/9,1.3),w=(i<2?.0105:i===2?.0118:.01)*rr(.94,1.11),
    n=(low?.032:.041)*(i===2?1.27:i>5?.716:1)*rr(.867,1.09);
   if((s===1&&i===5&&low)||(s<0&&i===6&&!low))continue;
   loft(low?jaw:skull,enamel,[[x,y-d*.014,z-.007,.003],[x,y,z,w*.948,.013],[x,y+n*.441*d,z+.004,w,.011],
    [x+s*.001,y+n*.818*d,z+.004,w*(i===2?.488:.86),.008],
    [x+s*.002,y+n*d,z+.002,w*(i===2?.035:.617),.002],[x+s*.002,y+(n+.001)*d,z,.00027]],
    {ref:[s*S(alpha),0,C(alpha)],n:15,l:3,rough:.748,shape:(t,a)=>1-.123*C(4*a),
      shade:(t,a)=>.248+.694*smooth((t-.127)*1.67)+.062*S(7*a+4*t)});
  }
  loft(jaw,ivory,[[.018*s,-.272,.197,.006],[.05*s,-.265,.19,.015,.017],
   [.094*s,-.247,.157,.017,.019],[.128*s,-.226,.099,.016,.018],[.151*s,-.174,.057,.018,.019],
   [.156*s,-.119,.07,.012,.017],[.167*s,-.086,.087,.003]],{ref:[0,1,0],n:16,rough:1.816});
  for(let i=0;i<7;i++){
   const a=rr(.027,.844),w=rr(.2,2.88),b=i%2?ridge:cheek,pts=[];
   for(let j=0;j<7;j++)pts.push(b(a+.144*j/6,w+.121*S(j+2*i),-.00016));
   mark(skull,patina,pts,.0009);
  }
  for(let j=0;j<8;j++){
   const t=rr(.267,.735),a=rr(.15,1.43),p=[];
   for(let i=0;i<8;i++)p.push(shape(t+i*.012,s*(a+.031*S(i*1.721)+.012*i))[0]);
   mark(skull,patina,p,rr(.00077,.00141));
  }
 }
 // The crown is composed of interlaced gold ogives and split crystal prisms.
 function polar(a,y,r){return [S(a)*r,y,C(a)*r-.021]}
 function band(rows,m){
  grid(crown,m,91,rows.length-1,(t,u,i)=>polar(tau*u,rows[i][0]+.023*C(7*u*tau),rows[i][1]),
   true,(t,u)=>.706+.263*S(13*tau*u+2*t)+.123*C(31*tau*u));
 }
 band([[.098,.193],[.107,.229],[.14,.236],[.195,.221],[.219,.192],[.218,.158],[.114,.161],[.098,.193]],iron);
 for(const [y,r,d,m] of [[.102,.229,.005,gold],[.12,.236,.0034,bronze],[.184,.225,.005,gold],[.205,.211,.004,bronze]]){
   path(crown,m,78,t=>polar(tau*t,y+.023*C(7*t*tau),r),d,7,true);
 }
 function shard(a,y,r,len,w,lean,index){
  const h=rr(-.024,.024);
  const pts=[[0,.27],[.107,.82],[.299,1],[.653,.624],[.811,.438],[1,.009]];
  const ring=(t,u,i)=>{const [s,q]=pts[i],f=tau*u+.19*S(a*7)+.096*s,rad=r+lean*pow(s,1.52)+C(f)*q*w*.688,ang=a+h*s+S(f)*q*w/r;
   return polar(ang,y+len*s+w*.24*S(f*2.99),rad);};
  const ob=grid(crown,index%4===0?frost:ice,7,5,ring,true,(t,u,i,j)=>{let l=.187+.858*t+.239*S(17*j+index)+.13*C(i*7+j);
    return [l*.91,l*(.89+.38*t),l*(1+.38*t)];});
  const g=ob.geometry.toNonIndexed();g.computeVertexNormals();ob.geometry.dispose();ob.geometry=g;
  if(index%2===1){
   function jewel(t,k){
    const i=min(4,Math.floor(t*5)),b=t*5-i,side=k<0?6:1;
    const q=d=>V(...ring(d/5,0,d)).lerp(V(...ring(d/5,side/7,d)),A(k));
    return q(i).lerp(q(i+1),b).addScaledVector(V(S(a),0,C(a)),.00093).toArray();
   }
   for(const side of pair){
    const q=[[.381,.002],[.517,.56],[.606,.203],[.664,.345],[.794,.004]].map(([u,k])=>jewel(u,side*k));
    mark(crown,gold,q,.00186);
    mark(crown,frost,[[.399,.004],[.496,.273],[.603,.028]].map(([u,k])=>jewel(u,k*side)),.00145);
   }
   mark(crown,rune,[jewel(.427,0),jewel(.561,0),jewel(.682,0),jewel(.885,0)],.00169);
  }
  for(let j=0;j<2;j++){
   const q=[0,1,2,3,4,5].map(i=>ring(i/5,(j?6:1)/7,i));
   mark(crown,j?frost:rune,q,j?.00145:.0011);
  }
 }
 for(let j=0;j<14;j++){
  const a=j*tau/14,tall=j%2===0,h=j===0?.432:tall?rr(.23,.331):rr(.122,.196),w=tall?.057:.043;
  shard(a,.16,.141,h+.035,w,rr(.062,.127),j+1);
  if(tall)shard(a+.129,.181,.116,h*.755,.032,.076,j+2);
  const p=(b,y,r)=>polar(a+b,y,r);
  const f=loft(crown,tall?iron:blue,[ [...p(0,.107,.223),.007],[...p(0,.145,.228),.042,.018],
    [...p(0,.184,.213),.047,.023],[...p(0,.22,.202),.031,.018],
    [...p(0,.198+h*.502,.208),.00019]],{ref:[S(a),0,C(a)],rough:.289,n:12,l:3,shape:(t,b)=>1+.16*C(4*b)});
  for(const s of pair){
   if(tall){
    const curl=[p(s*.051,.221,.229),p(s*.125,.22,.231),p(s*.187,.207,.232),p(s*.182,.187,.241),p(s*.143,.194,.245),p(s*.167,.201,.244)];
    mark(crown,gold,curl,.00317);
   }
   const arc=[p(0,.107,.24),p(s*.109,.136,.25),p(s*.153,.17,.244),p(s*.115,.207,.235),p(s*.046,.237,.222),p(0,.198+h*.502,.208)];
   pipe(crown,bronze,arc,t=>.0066*(1-.699*t),7,18);
   mark(crown,gold,arc.map((q,i)=>[q[0]+S(a)*.003,q[1],q[2]+C(a)*.003]),.0037,7);
   mark(crown,gold,[p(0,.137,.252),p(s*.065,.16,.253),p(s*.052,.188,.25),p(0,.222,.237)],.0037);
  }
  const q=p(0,.174,.25);
  loft(crown,tall?rune:frost,[[q[0],.144,q[2],.0004],[q[0],.174,q[2],.009,.008],[q[0],.201,q[2]-.002,.00027]],
    {ref:[S(a),0,C(a)],n:6,l:1,rough:0});
 }
 for(const side of pair){
  for(let j=0;j<6;j++){
   const start=.262+j*.028,angle=.249+.103*j,points=[];
   for(let i=0;i<8;i++){
    const t=i/7;
    points.push(shape(start+.078*t,side*(angle+.119*t+.024*S(t*24+j)))[0]);
   }
   mark(skull,patina,points,.00097);
  }
 }
 fuse(skull);
 const move=function(t=0,cast=0){
  const h=cl(cast);jawPivot.rotation.x=h*(.195+.037*S(t*24));
  flame.emissiveIntensity=2.24+h*.83;core.emissiveIntensity=4.34+h*1.81;
 };
 move(0,0);return move;
};
})();
