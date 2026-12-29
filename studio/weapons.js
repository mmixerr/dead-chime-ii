(()=>{
const {T,V,P,S,C,A,max,min,pow,exp,sqrt,tau,cl,rr,rand,pair,mat,group,add,ball,tor,grid,pipe,path,lathe,cyl,extrude,fuse}=ChimeKit(1317);
function palette(){return {
shine:mat('Светлая режущая фаска',0xe8f5ff,.89,.136,'skip'),silver:mat('Полированная сталь',0xc3d1db,.84,.194,'skip'),
edge:mat('Потёртая кромка',0xa8b5bd,.87,.27),steel:mat('Сталь с воронением',0x36404b,.87,.315),black:mat('Травление',0x151825,.73,.36),
brass:mat('Старая бронза',0x8e552b,.84,.37),gold:mat('Насечка золотом',0xd39b58,.83,.278),pale:mat('Инкрустация',0xe8bd83,.81,.26),
leather:mat('Ременная обмотка',0x321f1e,.04,.62,'leather'),voidm:mat('Углубление',0x06080c,.2,.9,'skip'),
glow:mat('Сердце угля',0xff8a30,.32,.2,'skip',1.8)
}}
function seal(p,x,y,z,s,r,pal,lit=true){
 let {steel,black,brass,gold,pale,glow,edge}=pal;
 let a=group(p,'Роза',x,y,z);a.rotation.y=P/2*s;a.scale.setScalar(r);
 lathe(a,steel,[[-.38,.54],[-.18,.92],[-.09,1],[0,.97],[.12,.8],[.13,0]]);
 for(let [m,r,d,z] of [[edge,1,.022,-.032],[brass,.92,.035,.041],[gold,.84,.023,.085],[black,.77,.038,.12],[brass,.46,.066,.148],[pale,.4,.019,.194]])tor(a,m,0,0,z,r,d);
 for(let i=0;i<12;i++){
 let k=i*tau/12;ball(a,i%2?edge:gold,.945*C(k),.945*S(k),.024,.039,.039,.044,0,0,0,12);
 let b=group(a,'Лепесток');b.rotation.z=k;
 pipe(b,i%2?gold:brass,[[.436,-.096,.154],[.557,-.119,.157],[.684,-.049,.14],[.727,0,.136],[.684,.049,.14],[.557,.119,.157],[.436,.096,.154]],.02,6,14);
 ball(b,black,.61,0,.139,.11,.041,.016,0,0,0,10)}
 ball(a,lit?glow:steel,0,0,.17,.395,.395,.17,0,0,0,32);
 for(let i of pair)pipe(a,lit?brass:gold,[[0,.274,.304],[i*.168,0,.333],[0,-.268,.304]],.026,7,8);
 ball(a,lit?glow:pale,0,0,.338,.046,.169,.029);
 return a
}
window.makeSword=function(){
 const pal=palette(),{shine,silver,edge,steel,black,brass,gold,pale,leather,voidm,glow}=pal;
 const root=group(null,'Солнцерез · 3104 мм');
 const ring=(m,z,r,d)=>tor(root,m,0,0,z,r,d);
 const Y=[.175,.195,.214,.236,.253,.267,.326,.385,.48,1.34,2.035,2.201,2.321,2.667,2.674],W=[.117,.151,.166,.167,.165,.161,.156,.154,.153,.149,.143,.132,.11,.002,.0002],H=[.98,1,1,1,1,1,1,1,.99,.935,.85,.77,.63,.018,.002];
 let cols=[0,.133,.16,.194,.762,.788,.961,1],depth=[.013,.013,.0178,.0195,.016,.015,.0039,.00028];
 for(let s of pair)for(let y of pair){
 for(let f=0;f<cols.length-1;f++){
 let finish=[black,edge,shine,silver,edge,shine,edge][f];
 let o=grid(root,finish,1,W.length-1,(t,u,i,j)=>[s*H[i]*depth[f+j],y*W[i]*cols[f+j],Y[i]],false,(t,u,i,j)=>f===3?.944-.29*j-.155*(i<4):.99,s*y<0);
 if(f===3||f===5){let g=o.geometry,n=g.attributes.normal;for(let i=0;i<n.count;i++){
 let z=g.attributes.position.getZ(i),k=i%2;let d=V(n.getX(i),n.getY(i)+y*(.012*S(z*23)+.045*(k-.5)),n.getZ(i)+.016*S(z*7.1)+.005*S(z*18)).normalize();n.setXYZ(i,d.x,d.y,d.z)}}}
 for(let i=0;i<4;i++){let z=.24+i*.024;pipe(root,i%2?steel:edge,[[s*.017,y*.126,z],[s*.0175,y*.097,z+.019],[s*.018,y*.115,z+.054]],.00155,6)}
 for(let i of [0,1]){
 let m=i===0?brass:edge;pipe(root,m,[[s*.025,y*.154,.2],[s*.024,y*.14,.271+i*.015],[s*.022,y*.092,.319+i*.015],[s*.02,y*.057,.391+i*.019],[s*.02,y*.032,.52+i*.024]],t=>.0036*(1-t**1.5)+.0001,8,36)}
 for(let j=0;j<90;j++){let z=rr(.42,2.26),width=rr(.027,.112);let a=Y.findIndex(yy=>yy>z);let k=(z-Y[a-1])/(Y[a]-Y[a-1]),w=W[a-1]*(1-k)+W[a]*k,h=H[a-1]*(1-k)+H[a]*k;
 let x=(.0195-(width/w-.194)/(.762-.194)*.0035)*h;
 let l=rr(.002,.021);
 pipe(root,j%5?edge:steel,[[s*(x+.00008),y*width,z],[s*(x-.00001),y*(width+.004),z+l*.42],[s*(x-.00026),y*(width+.012),z+l]],t=>.00006+.0002*S(t*P),4,3)}
 }
 for(let s of pair){
 for(let j=0;j<18;j++){
 let z=.465+j*.091,x=s*(.0132-.00175*cl((z-.45)/1.58));
 let sy=(j%3===0?-1:1)*.0106;let glyph=[[[1,0],[-1,.35],[1,.74]],[[1,0],[-1,0],[1,.64],[-1,.64]],[[0,-.06],[1,.24],[-1,.45],[0,.76]],[[1,.56],[1,.1],[-1,.37],[0,.68]],[[0,-.02],[-1,.27],[0,.6],[1,.27],[0,-.02]]][j%5];
 for(let i=1;i<glyph.length;i++)pipe(root,brass,glyph.slice(i-1,i+1).map(([v,u])=>[x,v*sy,z+u*.077]),.0015,6,3);
 if(j%2==0)ball(root,pale,x,0,z+.065,.001,.002,.0035,0,0,0,8)}
 let g=group(root,'Крыло гарды');g.rotation.z=s<0?P:0;
 let guide=[[.102,.067,.041,0,.022],[.116,.061,.041,0,.08],[.128,.045,.036,0,.132],[.12,.032,.029,0,.185],[.127,.028,.024,0,.21],[.16,.024,.021,0,.246],[.226,.012,.013,0,.265],[.273,.0001,.0001,0,.255]];
 grid(g,steel,14,guide.length-1,(t,u,i)=>{let [z,a,b,x,y]=guide[i];return [b*C(tau*u),y,z-a*S(tau*u)]},true,(t,u)=>.85+.22*C(u*4*P));
 for(let d of pair){
 let trace=guide.map(([z,a,b,x,y])=>[b*d,y,z]);
 pipe(g,edge,trace,t=>.004*(1-t)+.00065,6,26);
 pipe(g,gold,guide.map(([z,a,b,x,y])=>[b*.64*d,y,z+a*.74]),t=>.0034*(1-t)+.00045,8,32);
 pipe(g,brass,guide.map(([z,a,b,x,y])=>[b*.63*d,y,z-a*.79]),t=>.0038*(1-t)+.00065,8,32);
 for(let j=0;j<5;j++)ball(g,gold,d*(.04-j*.002),.083+j*.021,.119+.008*S(j*.8),.0032,.004,.004,0,0,0,10)}
 for(let i=0;i<5;i++){let y=.194+i*.006;let b=.0305-i*.00105;let h=tor(g,i%2?brass:gold,0,y,.121+i*.0022,b,.0038,P*.5,0,0,28);h.scale.y=1.12;h.rotation.x=P*.5+.35}
 }
 lathe(root,steel,[[.035,.023,.079],[.045,.032,.095],[.068,.039,.122],[.159,.042,.118],[.203,.031,.13],[.241,.023,.146],[.267,.018,.086],[.311,.014,.038],[.308,0,0]],12);
 for(let d of pair)seal(root,d*.046,0,.116,d,.074,pal);
 lathe(root,leather,[[-.377,.019],[-.346,.022],[-.307,.019],[-.15,.019],[.015,.021],[.055,.024]]);
 for(let i=0;i<28;i++){
 let z=-.352+i*.014,rad=.0195+.0018*C(i/27*tau);
 path(root,i===12||i===13?brass:black,36,t=>[rad*C(tau*t),rad*S(tau*t),z+.006*S(tau*t+.7)],.0024,7,true);
 path(root,leather,36,t=>[rad*C(tau*t),rad*S(tau*t),z+.006*S(tau*t+.7)+.005],.0042,7,true);
 }
 lathe(root,steel,[[-.43,0],[-.418,.018],[-.396,.033],[-.38,.035],[-.354,.024],[-.34,.021]],10);
 for(let [z,r] of [[-.404,.029],[-.379,.034],[-.358,.026],[-.344,.023],[.016,.025],[.026,.028],[.039,.028],[.046,.029]])ring(z===.026?gold:brass,z,r,.004);
 for(let s of pair)seal(root,s*.031,0,-.389,s,.019,pal,false);
 fuse(root);return {root,update(t,mode){root.rotation.z=mode==='action'?t*1.6:0}}
};



window.makeGun=function(){
 const pal=palette(),{shine,silver,edge,steel,black,brass,gold,pale,leather,voidm,glow}=pal;
 const wood=mat('Промасленный орех',0x632816,.06,.41,'leather'),casing=mat('Латунная гильза',0xd2995c,.73,.265),ruby=mat('Эмаль',0x701626,.33,.31,'steel');
 const root=group(null,'Псалом VIII · барабанный дробовик'),frame=group(root,'Ложа'),latch=group(root,'Шарнир',0,.015,.153),gun=group(latch,'Ствол и колодка',0,-.015,-.153),hammer=group(frame,'Курок',0,.078,.016),trigger=group(frame,'Спуск',0,.024,.058);
 // Sections of the hand-carved walnut shoulder stock
 function loft(p,m,rows,slices=96){
 const spl=new T.CatmullRomCurve3(rows.map(([z,y,w,h])=>V(z,y,w))),v=new T.CatmullRomCurve3(rows.map(([z,y,w,h])=>V(z,y,h)));
 const calc=(t,u)=>{let {x:z,y,z:w}=spl.getPoint(t),h=v.getPoint(t).z;let a=tau*u,fn=x=>Math.sign(x)*pow(A(x),.76);return [w*fn(C(a)),y+h*fn(S(a)),z]};
 grid(p,m,56,slices,calc,true,(t,u)=>{let [x,y,z]=calc(t,u);let swirl=1.52*S(25*z+8*y)+2.7*S(37*y+18*z)+.27*S(z*122);
 let pat=.78+.32*S(364*y+swirl*3)+.19*S(y*1356+swirl*12+z*55)+.071*S(y*1998+swirl*21);
 return [pat*1.14,pat,pat*.88]});return calc
 }
 let stock=loft(frame,wood,[[-.223,-.006,.002,.001],[-.219,-.007,.019,.062],[-.197,-.002,.022,.061],[-.177,.002,.021,.054],[-.125,.012,.018,.036],[-.085,.016,.018,.029],[-.038,.016,.016,.022],[.012,.045,.02,.026],[.047,.063,.017,.023]]);
 let grip=loft(frame,wood,[[-.06,-.041,.001,.004],[-.049,-.038,.016,.011],[-.014,-.02,.019,.025],[.01,.003,.017,.021],[.033,.043,.018,.02],[.037,.057,.006,.003]]);
 let fore=loft(gun,wood,[[.198,.039,.001,.002],[.212,.037,.023,.022],[.264,.038,.024,.021],[.355,.039,.024,.02],[.416,.041,.023,.019],[.441,.045,.001,.004]]);
 for(let i=0;i<17;i++){let t=.195+i*.035;
 path(gun,i%5?leather:brass,24,u=>fore(t+.013*C(u*tau),u),i%5?.00128:.00158,7,true)}
 for(let i=0;i<14;i++){path(frame,i%7?black:brass,24,u=>grip(.195+i*.031+.018*S(u*tau),u),.00104,6,true)}
 for(let d of pair){
 let a=d<0?.5:0;
 for(let ys of pair){
 path(frame,gold,48,t=>stock(.19+t*.64,a+ys*(.13-.054*S(t*P))),.00076,6);
 path(frame,brass,34,t=>stock(.178+t*.65,a+ys*(.144-.049*S(t*P))),.00054,6)}
 seal(frame,d*.022,.002,-.161,d,.026,pal,false);
 for(let i=0;i<3;i++){let t=.26+i*.207;path(frame,i==1?leather:brass,35,u=>stock(t+.013*C(u*tau),u),i==1?.0052:.00129,7,true)}
 }
 lathe(frame,steel,[[-.225,0,0,0,-.007],[-.224,.018,.059,0,-.007],[-.221,.023,.066,0,-.007],[-.213,.024,.067,0,-.007],[-.21,.021,.064,0,-.007],[-.21,0,0]],48);
 tor(frame,brass,0,-.007,-.214,.023,.0012).scale.y=2.79;
 let casingShape=[[-.056,.027],[-.029,.064],[.019,.098],[.052,.101],[.064,.09],[.064,.014],[.054,.006],[.035,.029],[-.012,.018],[-.03,.024]];
 extrude(frame,steel,casingShape,.039,.0026);
 extrude(frame,black,[[.015,.043],[.031,.076],[.176,.076],[.215,.041],[.199,.018],[.071,.007],[.035,.012]],.028,.002);
 for(let s of pair){
 for(let j=0;j<2;j++)pipe(frame,j?brass:edge,casingShape.map(([z,y])=>[s*(j?.0221:.0211),y+(j?.002:0),z]),j?.0009:.00145,7,48,true);
 for(let j=0;j<7;j++){let z=-.025+.012*j;ball(frame,pale,s*.022,.036+.006*S(j*.45),z,.00195,.00195,.00195,0,0,0,10)}
 seal(frame,s*.0227,.067,.017,s,.022,pal,false);
 let ornament=[[s*.023,.036,-.042],[s*.023,.038,-.023],[s*.023,.062,-.017],[s*.023,.064,-.026],[s*.023,.055,-.029],[s*.023,.048,-.02]];
 pipe(frame,gold,ornament,.0012,6);
 }
 pipe(frame,brass,[[0,.03,.021],[0,-.025,.045],[0,-.029,.076],[0,-.018,.093],[0,.026,.097]],.0033,10,38);
 for(let s of pair)pipe(frame,steel,[[s*.003,.027,.02],[s*.003,-.024,.045],[s*.003,-.028,.076],[s*.003,-.017,.092],[s*.003,.026,.097]],.00235,6,30);
 pipe(trigger,edge,[[0,.012,0],[0,-.008,.002],[0,-.021,-.004],[0,-.032,-.001],[0,-.041,.009]],t=>.0045-.003*t,10);
 extrude(hammer,steel,[[-.018,-.015],[.014,-.005],[.016,.031],[.007,.029],[-.01,.037],[-.033,.038],[-.036,.033],[-.014,.026]],.009,.0015);
 for(let i=0;i<6;i++)cyl(hammer,edge,-.034+i*.0034,-.032+i*.0034,.0055,10,0,.035);
 let axis=.054;
 const drum=group(gun,'Барабан на восемь патронов',0,axis,.062);
 cyl(drum,black,.003,.124,.045,48,0,0,.045,.002);
 const rounds=[];
 for(let i=0;i<8;i++){
 let a=i*P/4,seg=group(drum,'Камора '+(i+1));seg.rotation.z=a;
 let b=group(seg,'Патрон '+(i+1),0,.035,0);rounds.push(b);
 cyl(b,casing,-.004,.025,.0124,24,0,0,.0122,.001);
 cyl(b,ruby,.025,.085,.0119,20);
 cyl(b,gold,-.006,-.003,.0136,24,0,0,.0134,.0005);
 cyl(b,black,-.0069,-.0058,.0076,28);cyl(b,pale,-.0074,-.0062,.0052,28);
 cyl(seg,steel,0,.126,.0149,32,0,.035,.0149,.0015);
 lathe(seg,steel,[[.004,.014,.014,0,.035],[.007,.016,.016,0,.035],[.025,.016,.016,0,.035],[.036,.0148,.0148,0,.035],[.112,.0148,.0148,0,.035],[.12,.017,.017,0,.035]],24);
 cyl(seg,voidm,.125,.1261,.0113,20,0,.035);
 for(let j=0;j<2;j++){let d=j?1:-1;pipe(seg,gold,[[.008*d,.048,.036],[.0084*d,.048,.056],[.004*d,.0501,.082],[.007*d,.0487,.096]],.0008,6)}
 pipe(seg,edge,[[0,.0502,.039],[0,.0501,.068],[0,.0502,.106]],.00075,5);
 for(let z of [.055,.068,.084])ball(seg,brass,0,.0502,z,.0026,.0014,.0032,0,0,0,10)
 }
 for(let z of [.008,.013,.024,.113,.121])tor(drum,z===.013?gold:brass,0,0,z,.0502,.00165);
 cyl(drum,steel,-.013,.145,.009,20);cyl(drum,pale,-.014,-.012,.0045,24);
 let top=.089;
 const barrel=group(gun,'Ствол с перфорированным кожухом',0,top,0);
 lathe(barrel,black,[[.178,.012],[.183,.018],[.202,.021],[.264,.019],[.289,.016],[.638,.015],[.672,.018],[.69,.019],[.694,.016],[.694,.011],[.665,.011],[.665,0]],56);
 cyl(barrel,voidm,.66,.667,.0107);
 cyl(barrel,steel,.187,.219,.028,12,0,-.008,.024,.003);
 cyl(barrel,steel,.219,.445,.0216,12,0,0,.019,.0015);
 cyl(gun,steel,.182,.467,.0119,32,0,.04,.012,.001);
 for(let z of [.214,.225,.238,.409,.433,.445,.462,.621,.653,.667,.685]){let r=z<.3?.0214:z<.448?.0195:z<.65?.0162:.018;tor(barrel,z===.433||z===.621?edge:brass,0,0,z,r,.00195)}
 for(let j=0;j<10;j++){let a=tau*j/10+.15;let g=group(barrel,'Ребро');g.rotation.z=a;
 lathe(g,j%2?edge:steel,[[.44,.001,.001,0,.016],[.451,.0027,.0023,0,.017],[.603,.0029,.0023,0,.016],[.626,.001,.001,0,.0155]],8);
 if(j%2)for(let z of [.472,.503,.534,.565,.596])ball(g,voidm,0,.0161,z,.0028,.00061,.0089,0,0,0,12)}
 for(let s of pair){pipe(barrel,brass,[[s*.0214,0,.22],[s*.0214,0,.247],[s*.0208,.006,.289],[s*.0203,.001,.373],[s*.0192,0,.43]], .00112,7)}
 extrude(barrel,steel,[[.626,.014],[.667,.018],[.663,.033],[.655,.034],[.647,.025]],.006,.001);
 ball(barrel,glow,0,.034,.66,.0026,.0023,.004);
 extrude(barrel,black,[[.189,-.006],[.186,.026],[.179,.035],[.107,.032],[.074,.035],[.048,.025],[.048,.016],[.068,.016],[.076,.023],[.179,.024],[.184,-.006]],.022,.0013);
 for(let s of pair)pipe(barrel,gold,[[s*.0124,.024,.053],[s*.0123,.031,.083],[s*.012,.029,.151],[s*.0124,.025,.19]],.001,8);
 seal(gun,.028,.03,.191,1,.014,pal,false);seal(gun,-.028,.03,.191,-1,.014,pal,false);
 fuse(root);
 let ease=x=>(x=cl(x),x*x*(3-2*x));
 return {root,update(t,mode){
 let phase=mode==='action'?(t%6.4):0,u=phase/.56,i=min(8,Math.floor(u)),f=u%1;
 let v=phase-4.48,open=ease(v/.5)*(1-ease((v-1.42)/.45));
 drum.rotation.z=-P/4*(i+(i<8?ease((f-.52)/.38):0));
 latch.rotation.x=.83*open;
 hammer.rotation.x=i==8?0:-.7*ease(f/.17)*(1-ease((f-.18)/.11));
 trigger.rotation.x=i==8?0:.22*S(2*P*f);
 for(let [j,b] of rounds.entries())b.position.z=-.077*ease((v-.43)/.28)*(1-ease((v-1.07-j*.021)/.29));
 let recoil=i<8?ease((f-.26)/.062)*(1-ease((f-.34)/.5)):0;
 root.rotation.x=-.14*recoil;root.position.z=-.044*recoil
 }}
};
window.equipKnight=function(hero){
 if(hero.swordGrip){let s=makeSword();hero.swordGrip.add(s.root);hero.sword=s}
 if(hero.gunGrip){let g=makeGun();hero.gunGrip.add(g.root);hero.gun=g}
};
})();


