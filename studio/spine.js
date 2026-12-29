/* Мёртвый звон | Хищник гнезда. Coordinates in metres, +Z rostral.
 * Geometry is authored in the standing pose, then baked relative to each joint.
 * No global state, files, timers or dependencies beyond Three r160. */
(() => {
'use strict';
window.makeSpine = function makeSpine() {
  const T=THREE, {sin,cos,abs,pow,sqrt,min,max,exp,PI}=Math, TAU=2*PI;
  const V=(x=0,y=0,z=0)=>new T.Vector3(x,y,z), vec=a=>a.isVector3?a.clone():V(...a);
  const X=[1,0,0], Y=[0,1,0], Z=[0,0,1], O=[0,0,0];
  const sat=x=>max(0,min(1,x)), mix=(a,b,t)=>a+(b-a)*t, sq=x=>x*x;
  const sm=(a,b,t)=>{t=sat((t-a)/(b-a));return t*t*(3-2*t)};
  const bell=(a,w,x)=>exp(-sq((x-a)/w)), sp=(x,p)=>Math.sign(x)*pow(abs(x),p);
  let seed=12775;
  function rnd(){seed=(Math.imul(seed,1664525)+1013904223)>>>0;return seed/4294967296}
  const colors=new Map();
  function rgb(c) {
    if(c.isColor)return c.clone();
    if(!colors.has(c))colors.set(c,new T.Color(c));
    return colors.get(c).clone();
  }
  function dye(a,b,f){return rgb(a).lerp(rgb(b),sat(f))}
  function ramp(keys,t){
    let u=sat(t)*(keys.length-1),k=min(keys.length-2,Math.floor(u));
    return dye(keys[k],keys[k+1],u-k);
  }
  // Seamless, mip-mapped cuticle. Wax, pits, growth striae and scuffs share
  // a height field, keeping roughness and albedo registered at grazing angles.
  function cuticle(){
    const n=512, size=n*n, H=new Float32Array(size), albedo=new Uint8Array(size*4),
      normal=new Uint8Array(size*4), rough=new Uint8Array(size*4);
    function field(nx,ny){
      let a=Float32Array.from({length:nx*ny},()=>rnd()-.5);
      return (x,y)=>{
        x=x*nx/n+nx*8;y=y*ny/n+ny*8;
        let i=Math.floor(x),j=Math.floor(y),u=sm(0,1,x-i),v=sm(0,1,y-j),
          i0=i%nx,i1=(i+1)%nx,j0=j%ny*nx,j1=(j+1)%ny*nx;
        return mix(mix(a[j0+i0],a[j0+i1],u),mix(a[j1+i0],a[j1+i1],u),v);
      };
    }
    const a=field(7,8),b=field(24,22),c=field(62,70),d=field(141,162),e=field(236,19),f=field(27,229);
    const dust=field(78,116),chips=field(227,164),veins=field(17,21);
    for(let j=0,k=0;j<n;j++)for(let i=0;i<n;i++,k++){
      let m=a(i,j), l=b(i,j), w=c(i,j),q=d(i,j);
      let t=e(i+17*m+2.9*l,j),s=f(i,j+27*m+10*l);
      let dirt=chips(i,j),z=dust(i,j),craze=veins(i+13*l,j+5*m),etch=bell(.051,.037,craze+.061*z);
      let pit=sm(.324,.518,q+.22*z+.19*dirt);
      let scar=sm(.218,.451,dirt+.24*z+.08*t)*sm(-.073,.203,craze+.39*l+.19*w);
      let pits=sm(.26,.481,q+w*.26),scr=sm(.27,.49,t+.1*l)*sm(-.27,.1,w);
      let vein=bell(.15,.024,l+.092*w+.21*m)*sm(-.22,.19,m);
      H[k]=.93*m+.54*l+.18*w+.053*q+.051*(rnd()-.5)-.18*pits+.134*t+.054*s-.153*scr-.11*vein-.133*scar-.136*pit-.119*etch-.054*z;
      let v=sat(.772+m*.47+l*.35+.246*w+.14*q-.51*pits-.25*vein+.47*scr+.14*t-.21*etch+.53*scar-.25*pit+.139*z)*255;
      albedo.set([sat(v/255+.29*scar-.05*z)*255,v,sat(v/255+.23*l-.29*scar+.1*m)*255,255],4*k);
      let r=sat(.741-.364*m+.254*l-.258*w+.238*q+.28*pits-.17*scr+.081*z-.25*scar+.05*etch)*255;
      rough.set([r,r,r,255],4*k);
    }
    for(let j=0,k=0;j<n;j++)for(let i=0;i<n;i++,k++){
      let dx=H[j*n+(i+n-1)%n]-H[j*n+(i+1)%n],dy=H[(j+n-1)%n*n+i]-H[(j+1)%n*n+i];
      let f=127/sqrt(1+dx*dx+dy*dy);
      normal.set([128+f*dx,128+f*dy,128+f,255],4*k);
    }
    function tex(a){
      let o=new T.DataTexture(a,n,n);
      o.wrapS=o.wrapT=T.RepeatWrapping;o.generateMipmaps=true;
      o.magFilter=T.LinearFilter;o.minFilter=T.LinearMipmapLinearFilter;o.anisotropy=4;o.needsUpdate=true;
      return o;
    }
    return {map:tex(albedo),normalMap:tex(normal),roughnessMap:tex(rough)};
  }
  const grain=cuticle();
  function mat(name,r,m,g=1){
    const o=new T.MeshStandardMaterial({name,vertexColors:true,metalness:m,roughness:r,
      ...(g?grain:{}),normalScale:new T.Vector2(g,g)});
    o.userData.finish='skip';return o;
  }
  const armor=mat('Malachite | cuticle',.472,.579,.96),horn=mat('Serrated keratin',.477,.322,.94),
    flex=mat('Intersegmental membrane',.60,.16,1.3), flesh=mat('Palps',.405,.08,.78);
  const freeGrain=()=>{
    armor.removeEventListener('dispose',freeGrain);
    for(let map of Object.values(grain))map.dispose();
  };
  armor.addEventListener('dispose',freeGrain);
  armor.onBeforeCompile=s=>{
    s.fragmentShader=s.fragmentShader.replace('#include <normal_fragment_maps>',
      '#include <normal_fragment_maps>\n'+
      'float edgeV=pow(1.-clamp(abs(dot(normal,normalize(vViewPosition))),0.,1.),1.48);\n'+
      'float chitin=clamp(12.*(diffuseColor.g-diffuseColor.r),0.,1.);\n'+
      'vec3 shiftV=mix(diffuseColor.brg*vec3(.44,.67,1.44),diffuseColor.grb*vec3(.51,.68,2.1),smoothstep(.41,.84,edgeV));\n'+
      'diffuseColor.rgb=mix(diffuseColor.rgb,shiftV,chitin*smoothstep(.04,.72,edgeV)*.93);\n');
  };
  function light(name,tint,intensity,roughness=.23){
    let m=mat(name,roughness,.19,0);m.emissive.setHex(tint);m.emissiveIntensity=intensity;return m;
  }
  const iris=light('Ommatidia',0xff3301,1.31),fire=light('Eye core',0xff9a18,3.21),
    glow=light('Interstitial light',0x10dbbb,.78),gem=light('Fluorite',0x062b52,.44,.28);
  gem.flatShading=true;gem.metalness=.46;
  // Facets are evaluated in head coordinates to stay registered when the
  // head moves. Fade their edges on minification to prevent shimmering.
  function facets(shader){
    const pre='varying vec2 eyeField;\n';
    shader.vertexShader=pre+shader.vertexShader.replace('#include <begin_vertex>',
      '#include <begin_vertex>\n'+
      'vec3 dir=normalize(vec3(.576,.09,.813)),v=normalize(cross(dir,vec3(.785,.58,-.554)));\n'+
      'vec3 eyeP=position-vec3(.413,1.748,2.104);eyeField=vec2(dot(eyeP,cross(v,dir)),dot(eyeP,v));');
    shader.fragmentShader=pre+shader.fragmentShader.replace('#include <emissivemap_fragment>',
      '#include <emissivemap_fragment>\n'+
      'vec2 hxy=eyeField*63.,intervals=vec2(1.,1.73205);\n'+
      'vec2 df=mod(hxy,intervals)-.5*intervals,dg=mod(hxy-.5*intervals,intervals)-.5*intervals;\n'+
      'vec2 loc=dot(df,df)<dot(dg,dg)?df:dg; vec2 edgeP=abs(loc);\n'+
      'float hem=max(edgeP.x,dot(edgeP,vec2(.5,.866025)));\n'+
      'float vis=1.-smoothstep(.31,1.15,max(fwidth(hxy.x),fwidth(hxy.y)));\n'+
      'float irisF=mix(1.,1.13-.68*smoothstep(.327,.51,hem),vis);\n'+
      'diffuseColor.rgb*=irisF; totalEmissiveRadiance*=irisF;\n'+
      'normal=normalize(normal+vec3(loc*vis*.31,0.));');
  }
  iris.onBeforeCompile=fire.onBeforeCompile=facets;
  function part(parent,name,origin=O){
    let g=new T.Group();g.name=name;g._origin=vec(origin);
    g.position.copy(g._origin);
    if(parent){g.position.sub(parent._origin);parent.add(g)}
    return g;
  }
  const root=part(null,'Хищник'),body=part(root,'Mesothorax',[0,1.38,0]),
    neck=part(body,'Prothorax',[0,1.45,.32]),head=part(neck,'Head',[0,1.5,1.39]),
    rear=part(body,'Abdomen',[0,1.41,-.43]);
  const groups=new Map();
  function batch(g,m){
    if(!groups.has(g))groups.set(g,new Map());
    let h=groups.get(g);
    if(!h.has(m))h.set(m,{p:[],c:[],uv:[],i:[],seams:[]});
    return h.get(m);
  }
  // The parametric surfaces run from base to tip. Join the normals across
  // the UV seam while retaining two copies of its texture coordinates.
  function grid(g,m,n,k,sample,closed=true,flip=false,repeat=1,len=1){
    let b=batch(g,m),base=b.p.length/3, o=g._origin;
    for(let i=0;i<=n;i++){
      let r=base+i*(k+1);
      for(let j=0;j<=k;j++){
        let [v,c]=sample(i/n,j/k,i,j);
        b.p.push(v.x-o.x,v.y-o.y,v.z-o.z);b.c.push(c.r,c.g,c.b);
        b.uv.push(repeat*j/k,len*i/n);
        if(i<n&&j<k){
          let a=r+j,d=a+k+1;
          if(flip)b.i.push(a,d,a+1,d,d+1,a+1);
          else b.i.push(a,a+1,d,d,a+1,d+1);
        }
      }
      if(closed)b.seams.push([r,r+k]);
    }
  }
  function bake(){
    for(let [g,ms] of groups)for(let [m,b] of ms){
      let z=new T.BufferGeometry();
      z.setAttribute('position',new T.Float32BufferAttribute(b.p,3));
      z.setAttribute('color',new T.Float32BufferAttribute(b.c,3));
      z.setAttribute('uv',new T.Float32BufferAttribute(b.uv,2));
      z.setIndex(b.i);z.computeVertexNormals();
      let a=z.attributes.normal,v=V(),u=V();
      for(let [i,j] of b.seams){
        v.fromBufferAttribute(a,i).add(u.fromBufferAttribute(a,j)).normalize();
        a.setXYZ(i,v.x,v.y,v.z);a.setXYZ(j,v.x,v.y,v.z);
      }
      let mesh=new T.Mesh(z,m);mesh.name=g.name+' / '+m.name;mesh.castShadow=mesh.receiveShadow=true;g.add(mesh);
      b.p=b.c=b.uv=b.i=b.seams=null;
    }
    groups.clear();
  }
  function spline(rows,t){
    const q=sat(t)*(rows.length-1),i=min(rows.length-2,Math.floor(q)),u=q-i;
    const a=rows[max(0,i-1)],b=rows[i],c=rows[i+1],d=rows[min(rows.length-1,i+2)];
    return b.map((x,j)=>x+.5*u*((c[j]-a[j])+u*((2*a[j]-5*x+4*c[j]-d[j])+u*(3*(x-c[j])+d[j]-a[j]))));
  }
  function samplePath(rows,axis,t){
    let c=spline(rows,t),p=vec(c),d=vec(spline(rows,t+.0004)).sub(vec(spline(rows,t-.0004))).normalize(),
      a=vec(axis),b=V().crossVectors(d,a).normalize();
    a.crossVectors(b,d).normalize();
    let w=max(.00001,c[3]),h=max(.00001,c[4]??w),tw=c[5]||0;
    if(tw){a.applyAxisAngle(d,tw);b.crossVectors(d,a)}
    return {p,d,a,b,w,h};
  }
  const verdigris=[0x101025,0x114456,0x197555,0x328577,0x274068,0x151526],
    cobalt=[0x0c0b21,0x27274c,0x185465,0x1d626b,0x231e44,0x0a0a15],
    midnight=[0x100c19,0x231c2c,0x352939,0x262032,0x120e18],
    enamel=[0x150e20,0x262844,0x283952,0x594a50,0xab8063,0xe1bb89],
    black=[0x100c1e,0x1b1933,0x242642,0x3c3341,0x65504a,0xb18a66],
    muscle=[0x17091a,0x53182a,0x642738,0x4c1932,0x1a0c1a];
  // Loft along a centreline. The last three columns specify the two radii
  // and twist. Profiles may carry primary keels and secondary growth lines.
  function tube(g,m,rows,axis,pal,opt={}){
    let {n=20,k=16,flute=0,freq=6,ring=0,depth=.065,shape=1,edge=0,
      ridge=0,shear=0,paint,warp,offset=0,phase=0,transport=false}=opt;
    let length=0,width=0;
    for(let i=0;i<rows.length;i++){
      width=max(width,rows[i][3],rows[i][4]||0);
      if(i)length+=vec(rows[i]).distanceTo(vec(rows[i-1]));
    }
    const frames=Array.from({length:n+1},(_,i)=>samplePath(rows,axis,i/n));
    if(transport)for(let i=1;i<=n;i++){
      let prev=frames[i-1],f=frames[i],q=new T.Quaternion().setFromUnitVectors(prev.d,f.d);
      f.a.copy(prev.a).applyQuaternion(q);f.b.crossVectors(f.d,f.a);
    }
    grid(g,m,n,k,(t,u,i)=>{
      let {p,d,a,b,w,h}=frames[i],z=TAU*u+offset, x=cos(z),y=sin(z),
        s=sp(x,shape),r=sp(y,shape),v=sin(PI*t);
      const q=cos(freq*z+shear*t+phase+sin(7*t+phase)*.31),
        wave=ring?pow(.5+.5*cos(t*ring*TAU+1.7*x),3):0,
        keel=ridge*pow(abs(x),14);
      let f=1+flute*(q+.33*sin(z*freq*2+4*t))*(.5+.5*v)-wave*depth+keel;
      if(warp)f*=warp(t,z,x,y);
      let pos=p.clone().addScaledVector(a,w*s*f).addScaledVector(b,h*r*f);
      let c=ramp(pal,t).multiplyScalar((1+.86*keel+flute*(q-.15)*3.2)*(1-.57*wave)*(.94+.085*x));
      if(edge)c.lerp(rgb(edge),pow(abs(x),20)*.69);
      if(paint)c=paint(c,t,z,x,y,pos);
      return [pos,c];
    },true,false,max(1,Math.round(TAU*width/.67)),max(.2,length/.58));
    return (t,z=0)=>{
      let {p,a,b,w,h}=samplePath(rows,axis,t);
      return p.addScaledVector(a,w*sp(cos(z),shape)).addScaledVector(b,h*sp(sin(z),shape));
    };
  }
  function oval(g,m,p,r,pal,ax=Y,up=X,opt={}){
    let a=vec(ax).normalize(), u=vec(up), v=a.clone().cross(u).normalize();
    u.crossVectors(v,a).normalize();
    const {n=14,k=20,paint,warp}=opt;
    grid(g,m,n,k,(t,h)=>{
      let z=h*TAU, x=cos(z),y=sin(z),s=cos(PI*(t-.5)),d=sin(PI*(t-.5)),
        f=warp?warp(t,z,x,y):1;
      let b=vec(p).addScaledVector(u,r[0]*x*s*f).addScaledVector(v,r[2]*y*s*f).addScaledVector(a,r[1]*d);
      let c=ramp(pal,t);if(paint)c=paint(c,t,z,x,y,b);
      return [b,c];
    },true,false,max(1,Math.round(TAU*r[0]/.6)),max(.22,r[1]*4));
  }
  function line(g,m,pts,r,pal,axis=X,k=8,n=0){
    let rows=pts.map((v,i)=>[...vec(v).toArray(),Array.isArray(r)?r[i]:r*(i&&i<pts.length-1?1:.01)]);
    return tube(g,m,rows,axis,pal,{k,n:n||max(7,rows.length*2)});
  }
  function thorn(g,start,ctrl,tip,r,axis=X,pal=black,m=horn,detail=1){
    let p=vec(start),q=vec(ctrl),d=vec(tip),base=p.clone().lerp(q,-.22);
    return tube(g,m,[[...base.toArray(),r*.32,r*.3],[...p.toArray(),r,r*.83],
        [...q.toArray(),r*.57,r*.39],[...q.clone().lerp(d,.58).toArray(),r*.216,r*.138],
        [...d.toArray(),.00001,.00001]],axis,pal,
      {n:detail===2?28:detail?14:7,k:detail===2?24:detail?12:7,flute:.066,freq:4,shape:1.09,ridge:.12,transport:true,
        edge:detail===2?0x705048:0});
  }

  // A convex shield with an inset underside, chisel bevels, cut margins
  // and a central carina. Outward normal and camber are independent.
  function shield(g,rows,out,pal=verdigris,opt={}){
    const {n=36,k=40,cam=.32,crest=.18,furrows=3,lip=0xb18457,
      material=armor,fade=1,angle=0,paint,scallop=0}=opt;
    const axis=t=>{
      let p=vec(spline(rows,t)),d=vec(spline(rows,t+.0005)).sub(vec(spline(rows,t-.0005))).normalize(),
        normal=vec(out),a=normal.clone().cross(d).normalize(),b=d.clone().cross(a);
      let c=spline(rows,t),w=max(c[3],.00002),h=max(c[4],.00002);
      if(c[5]){a.applyAxisAngle(d,c[5]);b.crossVectors(d,a)}
      return {p,d,a,b,w,h};
    };
    const frames=Array.from({length:n+1},(_,i)=>axis(i/n));
    const evalPoint=(f,t,x,y,extra=0,positionOnly=false)=>{
      let {a,b,d,w,h,p}=f, u=abs(x),v=sin(t*PI),front=y>-.00001;
      let s=TAU*(u*furrows+.21*t+.1*sin(6*t+angle)*u+.06*sin(12*t+u*5));
      let ch=pow(.5+.5*cos(s),6),core=pow(1-u,7),fold=bell(.17,.043,u),
        rim=sm(.69,.975,u),bevel=bell(.895,.031,u),cut=pow(.5+.5*cos(31*t+angle),4)*scallop;
      let lift=front ? pow(max(0,y),.8)*(1+.052*cos(s)+.05*ch+crest*core-.1*fold+.093*bevel)
                      : -.29*pow(-y,.74);
      let pos=p.clone().addScaledVector(a,w*x*(1+rim*cut)).addScaledVector(b,h*lift+extra-w*cam*x*x)
        .addScaledVector(d,w*(.14*sq(u)+rim*cut*1.6));
      if(positionOnly)return pos;
      let c=ramp(pal,t);
      c.lerp(rgb(0x282056),.57*rim).multiplyScalar((front?1:.36)*(.96+.28*ch+.37*core-.35*fold-.34*bevel+.13*cos(s)));
      if(lip)c.lerp(rgb(lip),fade*(.37+.29*v)*sm(.949,1,u));
      if(paint)c=paint(c,t,x,y,pos);
      return [pos,c];
    };
    let len=0,w=0;
    for(let i=0;i<rows.length;i++){
      if(i)len+=vec(rows[i]).distanceTo(vec(rows[i-1]));
      w=max(w,rows[i][3]);
    }
    grid(g,material,n,k,(t,u,i)=>evalPoint(frames[i],t,sin(TAU*u),-cos(TAU*u)),true,false,
         max(1,Math.round(w*5.2)),max(.23,len/.62));
    return (t,x=0,e=0)=>evalPoint(axis(t),t,x,sqrt(max(0,1-x*x)),e,true);
  }
  function trace(g,m,fn,t0,t1,r,pal,axis,k=7,count=10){
    let pts=Array.from({length:count},(_,i)=>fn(mix(t0,t1,i/(count-1))));
    line(g,m,pts,r,pal,axis,k,count*2);
  }
  const twin=(parent,name)=>part(parent,name,O);
  const flank=twin(body,'Thoracic arc'),hood=twin(neck,'Gorget'),
    face=twin(head,'Mask'),shell=twin(rear,'Pleura'),walker=twin(root,'Tarsi');
  // Soft body and the arched ventral sternites.
  const belly=[
    [0,1.42,.34,.02,.02],[0,1.46,-.08,.76,.62],[0,1.47,-.76,1.08,.856],
    [0,1.39,-1.47,1.032,.81],[0,1.30,-2.14,.72,.56],[0,1.21,-2.56,.29,.26],[0,1.19,-2.67,.002,.001]];
  tube(rear,flex,belly,X,midnight,{n:90,k:56,ring:19,flute:.025,freq:12,depth:.04});
  for(let i=0;i<7;i++){
    let t=.31+i*.09, rows=[];
    for(let [v,s] of [[-.084,.48],[-.045,.989],[.001,1.057],[.048,1.08],[.059,1.052],[.066,.968],[.082,.40]]){
      const [x,y,z,w,h]=spline(belly,t+v);rows.push([x,y-.025,z,w*s,h*s]);
    }
    tube(rear,armor,rows,X,[0x15101e,0x0b1528,0x243650,0x284147,0x151123],{n:20,k:48,
      flute:.026,freq:10,paint:(c,t,z,x,y,p)=>{p.z-=.115*abs(x);return dye(c,0x926349,.41*bell(.63,.05,t))}});
  }
  tube(body,flex,[[0,1.52,1.16,.02,.02],[0,1.47,.65,.92,.78],[0,1.4,.02,1.03,.82],
    [0,1.4,-.54,.87,.7],[0,1.44,-1.08,.01,.01]],X,midnight,{n:42,k:48,ring:10,depth:.03,flute:.022});
  tube(neck,flex,[[0,1.46,.06,.02,.02],[0,1.52,.46,.91,.86],[0,1.52,.96,.93,.8],
    [0,1.53,1.34,.72,.61],[0,1.52,1.65,.51,.45],[0,1.5,1.8,.01,.01]],X,midnight,
    {n:52,k:40,ring:13,flute:.036,depth:.05,shape:.87});
  for(let i=0;i<4;i++){
    let z=.88-i*.38,y=.65+.06*abs(i-2);
    shield(body,[[0,y+.34,z+.38,.035,.01],[0,y+.10,z+.17,.52,.11],
      [0,y+.03,z-.03,.55,.13],[0,y-.025,z-.28,.01,.01]],[0,-1,0],cobalt,{n:22,k:32,cam:.42});
  }

  // Elytra meet along a narrow dorsal suture. Each valve is a single
  // continuous double-walled shell, carried by a longitudinal hinge.
  const wing=part(shell,'Elytron',[.062,2.29,-.23]);
  const back=[
    [.006,1.61,.39,.2,.26],[.008,1.57,-.06,.903,.82],
    [.014,1.51,-.72,1.18,1.014],[.017,1.43,-1.38,1.158,.972],
    [.015,1.34,-2.03,.922,.765],[.024,1.26,-2.56,.46,.436],
    [.065,1.29,-2.85,.004,.004]];
  function vault(t,u,off=0,shaded=false){
    let [x,y,z,a,b]=spline(back,t),phi=u*(1.79+.1*sin(PI*t)),v=sin(PI*t),
      c=cos(phi),s=sin(phi),lane=u*6+.212*sin(PI*t*1.8)*u+.13*t;
    let bead=pow(.5+.5*cos(TAU*lane),13),gutter=pow(.5+.5*cos(TAU*lane+1.25),9),
      ridge=bell(.055,.042,u),rim=sm(.932,.995,u),rib=bell(.77,.053,u),warp=1+.1*sin(9*t+2*u);
    let bump=(.038*bead-.031*gutter+.022*cos(lane*TAU)+.063*ridge+.044*rim+.047*rib)*v*warp;
    let d=off+bump+.004*v*sin(110*t+phi*2)*bead;
    let p=V(x+(a+d)*s,y+(b+d)*c,z-.147*v*sin(u*PI)-.12*v*rim);
    if(!shaded)return p;
    let q=ramp([0x12122a,0x0c5b61,0x138057,0x246970,0x253064,0x111121],t);
    q.lerp(rgb(0x332767),.45*sq(s)+.24*gutter).multiplyScalar((.95+.19*bead-.58*gutter+.13*cos(lane*TAU))*(.81+.21*c));
    q.lerp(rgb(0xad8056),.54*(sm(.978,1,u)+sm(.026,.002,u))+.12*ridge);
    return [p,q];
  }
  grid(wing,armor,96,108,(t,u)=>vault(t,u,0,true),false,false,3,5);
  grid(wing,armor,32,28,(t,u)=>[vault(t,u,-.065*sin(t*PI)),rgb(0x182439)],false,true,3,5);
  for(let u of [0,1]){
    grid(wing,armor,96,4,(t,s)=>[vault(t,u,-s*.065*sin(t*PI)),ramp([0x96704f,0x26263b,0x101324],s)],false,!u,1,5);
  }

  for(let i=0;i<3;i++){
    let u=[.155,.486,.819][i];
    let track=t=>(u-.022*t)/(1+.035*sin(PI*t*1.8));
    trace(wing,armor,t=>vault(t,track(t),.012),.21+i*.032,.94-i*.052,.019+i*.003,
      [0x142036,0x204655,0x518372,0x23425a,0x191227],X,9,24);
    for(let j=0;j<20;j++){
      let t=.29+j*.0265+.008*rnd(),u1=track(t)+.046,
        p=vault(t,u1,-.005),r=(.009+.011*rnd())*sin(t*PI);
      oval(wing,armor,p,[r,r*.75,r*1.38],[0x0c1123,0x163148,0x537867],
           [sin(u1*1.82),cos(u1*1.82),0],Z,{n:5,k:7});
    }
  }
  // Trailing abdominal lappets and recessed spiracles.
  for(let i=0;i<5;i++){
    let u=.294+i*.11;
    let pts=[[0,.001,.005],[.032,.207,.094],[.09,.244,.126],[.151,.155,.091],[.238,.001,.001]].map(([j,w,h],k)=>{
      let [x,y,z,a,b]=spline(back,u+j),l=sin(PI*(u+j));
      return [x+a-.10+[0,.02,.09,.19,.28][k]*l,y+.025-.13*k-.026*i,z,w*l,h*l,-.21];
    });
    let edge=shield(shell,pts,[1,-.2,0],cobalt,{n:29,k:28,cam:.42,lip:0x916343});
    let p=edge(.5,-.35,-.021);
    oval(shell,flex,p,[.092,.041,.061],[0x140b19,0x0e0a13,0x0b0913],[1,-.2,0],[0,-.55,-.84]);
    oval(shell,glow,p.clone().add(V(.026,-.008,0)),[.067,.023,.019],[0x093953,0x4af5d6,0x154554],
      [1,-.2,0],[0,-.55,-.84],{n:7,k:10});
    let s0=vault(u+.025,.85,-.055),s1=vault(u+.113,.90,.10),
      s2=s1.clone().add(V(.17-.02*i,.05,-.36));
    thorn(wing,s0,s1,s2,.135-.014*i,Y,cobalt,armor,2);
  }

  // Flaring pronotum, spined lateral collar and bifurcated crest.
  const mantle=shield(neck,[[0,1.83,1.65,.08,.04],[0,1.95,1.45,.64,.19],
    [0,2.03,1.08,1.04,.35],[0,2.08,.54,1.235,.47],
    [0,2.13,.14,1.115,.49],[0,2.32,-.38,.55,.286],[0,2.52,-.91,.001,.001]],
    Y,verdigris,{n:76,k:104,cam:.54,crest:.21,scallop:.022});
  for(let i=0;i<3;i++){
    let set=.26+i*.227;
    trace(hood,armor,t=>mantle(t,-(set+.065*sin(PI*(t-.15))),-.024),.19+.03*i,.94-i*.075,.051-i*.005,
      [0x121227,0x2c545f,0x477f64,0x4e8a76,0x192442],X,10,20);
    for(let j=0;j<10;j++){
      let t=.34+j*.042+(.5-rnd())*.02,
        p=mantle(t,-(set+.11+.07*sin(PI*(t-.2))),-.004),r=.012+.015*rnd();
      oval(hood,armor,p,[r,r*.8,r*1.55],[0x142039,0x275557,0x718567],Y,X,{n:6,k:8});
    }
  }
  let crest=shield(hood,[[.064,2.18,1.34,.012,.014],[.215,2.292,.99,.203,.15],
    [.355,2.43,.505,.282,.242],[.43,2.553,.095,.267,.218],
    [.49,2.72,-.34,.165,.20],[.59,2.943,-.77,.081,.109],[.69,3.2,-1.07,.0001,.001]],
    [.24,1,.18],[0x13182c,0x196650,0x1e7864,0x183757,0x27223e,0x764d40,0xd7ac73],
    {n:52,k:44,crest:.26,cam:.37,lip:0x9c7658});
  trace(hood,horn,t=>crest(t,-.12,-.005),.16,.97,.019,[0x131726,0x175c5d,0x45535d,0xc8905b],X,8,21);
  const outer=shield(hood,[[.32,1.88,1.51,.01,.01],[.69,2.01,1.28,.302,.179],
    [.908,2.104,.87,.465,.26],[1.042,2.175,.464,.42,.315],
    [1.209,2.26,.02,.286,.22],[1.419,2.453,-.5,.113,.11],[1.577,2.656,-.816,.002,.001]],
    [.75,.8,.08],[0x1d1630,0x1d3d5d,0x1b7062,0x206b59,0x203754,0x2f2649,0xc9986a],
    {n:55,k:60,cam:.53,scallop:.053,crest:.23});
  for(let i=0;i<4;i++){
    let t=.33+i*.123,p=outer(t,-.685,-.079);
    let q=p.clone().add(V(.14,.08,-.123)),d=q.clone().add(V(.158,.135,-.265));
    thorn(hood,p,q,d,.093,X,black,horn,1);
  }
  for(let i=0;i<3;i++){
    let y=1.44+.093*i,z=1.40-.465*i,x=.72+i*.065;
    shield(hood,[[x-.26,y+.08,z,.02,.02],[x+.038,y+.10,z-.17,.276,.15],
      [x+.268,y+.18,z-.34,.38,.22],[x+.43,y+.192,z-.611,.293,.156],
      [x+.602,y+.264,z-.9,.15,.10],[x+.735,y+.383,z-1.228,.001,.001]],
      [1,.35,0],i===1?verdigris:cobalt,{n:34,k:40,cam:.38,scallop:.04});
  }

  // Head capsule. The ocellar ridge continues into a hooked clypeus.
  tube(head,armor,[[0,1.56,1.184,.015,.022],[0,1.60,1.36,.54,.442],
    [0,1.59,1.66,.758,.588],[0,1.527,1.946,.664,.532],
    [0,1.49,2.067,.45,.313],[0,1.417,2.203,.288,.185],[0,1.41,2.251,.001,.001]],
    X,[0x151228,0x1b4255,0x1a3245,0x171629,0x090911],
    {n:56,k:64,shape:.87,flute:.028,freq:8,paint:(c,t,z,x,y)=>c.multiplyScalar(.56+.36*y)});
  const mask=shield(head,[[0,1.88,1.26,.003,.008],[0,2.015,1.51,.476,.161],
    [0,2.064,1.743,.428,.21],[0,1.965,2.001,.303,.213],
    [0,1.713,2.198,.237,.166],[0,1.498,2.316,.188,.114],[0,1.315,2.414,.082,.084],
    [0,1.203,2.431,.0001,.001]],[0,.66,.85],
    [0x102039,0x25445c,0x15836d,0x266b59,0x183154,0x28213c,0x94684c],
    {n:64,k:72,crest:.334,cam:.45,lip:0xaf824e,scallop:.022});
  trace(head,armor,t=>mask(t,0,-.013),.045,.965,.019,[0x17223b,0x285868,0x51906f,0x997d54,0x271323],X,10,26);
  for(let i=0;i<2;i++){
    let u=.332+.32*i;
    trace(face,horn,t=>mask(t,u+.08*sin(PI*t),-.007),.168,.877,.014-i*.004,
      [0x1e1b31,0x3e5e5e,0x998360,0x493432],X,7,18);
    for(let j=0;j<8;j++){
      let t=.212+j*.065,p=mask(t,u+.17,-.003),r=.012+rnd()*.012;
      oval(face,armor,p,[r,r*.73,r*1.6],[0x142039,0x315557,0x789565],[0,.7,.7],X,{n:6,k:8});
    }
  }
  const cheek=shield(face,[[.25,1.368,2.328,.001,.001],[.386,1.447,2.207,.128,.10],
    [.585,1.517,2.049,.182,.145],[.686,1.59,1.882,.192,.177],
    [.785,1.68,1.667,.127,.10],[.99,1.785,1.445,.001,.001]],[.78,-.18,.79],
    [0x6e4937,0x293449,0x13555b,0x1c6960,0x233555,0x232033],
    {n:37,k:36,crest:.34,cam:.34,scallop:.04});
  for(let i=0;i<3;i++){
    let t=.26+i*.172,p=cheek(t,-.69,-.015);
    thorn(face,p,p.clone().add(V(.09,-.09,-.07)),p.clone().add(V(.17,-.123,-.24)),.054,Y,black);
  }
  const orbit=shield(face,[[.094,1.671,2.268,.001,.001],[.243,1.83,2.168,.13,.099],
    [.431,1.956,2.011,.172,.158],[.65,2.082,1.834,.18,.146],
    [.836,2.221,1.583,.129,.125],[1.029,2.45,1.231,.001,.001]],
    [.33,.68,.86],[0x846747,0x135865,0x1a7760,0x174c60,0x282344,0x9a6a47],
    {n:43,k:44,crest:.28,cam:.42,lip:0xca975d});
  trace(face,horn,t=>orbit(t,-.29,-.008),.15,.975,.024,[0x8d6948,0x646251,0x3e4756,0xc1894f],Y,9,16);
  // Large compound eyes, secondary ocelli, and scleral rim.
  const sight=[.576,.09,.813], slope=[.785,.58,-.554];
  const eye=[.413,1.748,2.104];
  const eyeSurf=(t,z,x,y)=>1+.092*x+.066*cos(3*z-.7);
  oval(face,flex,eye,[.327,.124,.168],[0x261126,0x110814,0x06040a],sight,slope,{n:19,k:34,warp:eyeSurf});
  oval(face,horn,vec(eye).addScaledVector(vec(sight),.049),[.269,.093,.132],
    [0x111225,0x483035,0x9f4b24,0x43131d],sight,slope,{n:18,k:36,warp:eyeSurf});
  oval(face,iris,vec(eye).addScaledVector(vec(sight),.084),[.242,.086,.096],
    [0x54101e,0xfd5817,0xffd362],sight,slope,{n:22,k:44,warp:eyeSurf});
  oval(face,fire,vec(eye).addScaledVector(vec(sight),.104),[.156,.074,.036],
    [0xff4c05,0xffed91],sight,slope,{n:16,k:30,warp:eyeSurf});
  for(let i=0;i<2;i++){
    let p=V(.65+.082*i,1.814+.042*i,1.932-.119*i),r=.067-i*.028;
    oval(face,horn,p,[r*1.22,r*.91,r],[0x0b0913,0x0f1026,0x713421],sight,slope);
    oval(face,iris,p.addScaledVector(vec(sight),r*.536),[r*.83,r*.65,r*.65],[0xa0280c,0xffab0d,0xffd783],sight,slope);
  }
  // Oral cavity, serrated maxillae and alternating upper and lower teeth.
  oval(head,flesh,[0,1.252,2.025],[.428,.235,.215],
    [0x240d20,0x421025,0x260d19,0x110610],[0,-.4,1],X,{n:20,k:36});
  for(let i=0;i<6;i++){
    let x=.038+i*.061,y=1.355+.036*i,z=2.307-i*.021;
    thorn(face,[x,y,z],[x+.009,y-.078,z+.036],[x-.014,y-.147-rnd()*.036,z+.028],.035,X,
      [0x3c0e18,0x964741,0xd18c60,0xf3dba7]);
    thorn(face,[x-.02,1.022+i*.016,z-.103],[x-.026,1.075+i*.021,z-.034],
      [x-.04,1.129+i*.023,z-.033],.027,X,enamel);
  }
  shield(head,[[0,1.138,1.798,.005,.005],[0,1.039,1.921,.222,.098],
    [0,1.022,2.112,.371,.126],[0,1.005,2.213,.343,.117],[0,.946,2.288,.195,.057],
    [0,.83,2.33,.001,.001]],[0,-1,.27],cobalt,{n:28,k:42,cam:.46});
  tube(face,flesh,[[.015,1.147,2.025,.007],[.205,1.14,2.147,.134],
    [.337,1.251,2.163,.111],[.368,1.376,2.107,.023]],Z,muscle,{n:24,k:20,ring:7,depth:.094});
  shield(face,[[.17,1.566,2.253,.003,.001],[.193,1.522,2.248,.092,.057],
    [.263,1.429,2.272,.119,.079],[.26,1.341,2.318,.086,.061],[.211,1.239,2.373,.002,.001]],
    [.43,.11,1],[0x191729,0x344354,0x394857,0x483a42,0xba834c],{n:24,k:31,cam:.49});
  const jaw=part(face,'Mandible',[.45,1.31,1.939]);
  oval(jaw,flex,[.432,1.314,1.99],[.263,.29,.282],midnight,X,Y,{n:19,k:26});
  tube(jaw,horn,[[.316,1.377,1.735,.004,.002],[.454,1.353,1.93,.208,.212],
    [.552,1.295,2.158,.196,.236],[.6,1.205,2.356,.181,.201],
    [.61,1.044,2.593,.151,.163],[.527,.855,2.758,.105,.109],
    [.368,.74,2.827,.076,.094],[.19,.713,2.842,.042,.053],[.035,.788,2.782,.001,.001]],
    [.68,.65,-.31],[0x0b0b16,0x1e2b3d,0x312c40,0x302a3a,0x5c4645,0xbe8957,0xecc68e],
    {n:65,k:48,transport:true,shape:1.22,flute:.051,freq:6,ridge:.25,edge:0x735440,shear:.56});
  shield(jaw,[[.42,1.41,1.782,.001,.002],[.565,1.382,1.987,.194,.132],
    [.691,1.304,2.225,.223,.181],[.745,1.148,2.448,.159,.147],[.701,.975,2.66,.084,.085],
    [.584,.825,2.809,.001,.001]],[.88,.18,.42],cobalt,{n:39,k:44,cam:.51,crest:.31,scallop:.06});
  for(let i=0;i<6;i++){
    let t=i/5, x=.554-.135*sq(t),y=1.214-t*.436,z=2.371+.441*t;
    let len=.219-.036*t+.039*(i%2);
    thorn(jaw,[x,y,z],[x-len*.45,y+.005+.022*t,z+.008],[x-len,y+.029+.061*t,z-.075],.056-t*.028,Y,enamel);
  }
  for(let i=0;i<3;i++){
    let x=.663+.03*i,y=1.336-i*.103,z=2.148+i*.138;
    thorn(jaw,[x,y,z],[x+.143,y-.005,z+.043],[x+.223,y+.01,z+.135],.072-i*.01,Y,black);
  }
  const palp=part(face,'Palp',[.315,1.093,1.92]);
  tube(palp,flex,[[.29,1.196,1.917,.02],[.325,1.118,2.125,.134],[.386,1.003,2.228,.092],
    [.357,.895,2.393,.081],[.275,.898,2.558,.054],[.176,.99,2.602,.001]],
    X,[0x140b19,0x542132,0x282038,0x845341,0xf9bd79],{n:44,k:18,ring:13,flute:.054});
  const whisker=part(face,'Maxillary whisker',[.524,1.306,1.864]);
  tube(whisker,armor,[[.475,1.364,1.846,.03,.06],[.628,1.247,1.943,.119,.132],
    [.807,1.098,2.013,.105,.091],[.875,.957,2.148,.063,.071],[.867,.85,2.225,.025,.033]],
    X,cobalt,{n:33,k:18,flute:.062,ring:5});
  const whiskerTip=part(whisker,'Tactile flagellum',[.863,.89,2.195]);
  tube(whiskerTip,horn,[[.856,.947,2.161,.013],[.877,.871,2.19,.062],
    [.859,.71,2.286,.046],[.787,.608,2.456,.037],[.681,.621,2.592,.024],[.634,.721,2.622,.0001]],
    X,[0x19112b,0x493042,0x261c30,0x935942,0xf4cb81],{n:42,k:15,ring:11,flute:.031,depth:.17});
  const antenna=part(face,'Scape',[.617,1.867,1.786]);
  tube(antenna,armor,[[.487,1.767,1.733,.01],[.618,1.886,1.813,.095],[.777,1.945,1.943,.084],
    [.963,2.047,2.061,.052],[1.048,2.149,2.052,.049],[1.081,2.191,2.031,.003]],
    Y,cobalt,{n:37,k:19,flute:.05,ring:5});
  const feel=part(antenna,'Antenna',[1.04,2.147,2.049]);
  const filament=tube(feel,horn,[[1.022,2.109,2.073,.005],[1.063,2.171,2.045,.054],
    [1.124,2.334,1.965,.047],[1.224,2.53,1.773,.031],[1.328,2.657,1.476,.023],
    [1.462,2.678,1.13,.016],[1.59,2.631,.885,.0001]],
    X,[0x251225,0x382641,0x543a43,0x232039,0xa87953,0x362236],{n:91,k:17,ring:24,depth:.22});
  for(let i=0;i<13;i++){
    let t=.266+.048*i,p=filament(t),r=.019-.0009*i;
    thorn(feel,p,p.clone().add(V(.025,.034,.002)),p.clone().add(V(.045,.064+.04*sin(t*PI),-.025)),
      r,Z,black,horn,0);
  }

  // Raptorial forelegs. The folded femur has a row of opposing spines.
  const arm=part(hood,'Coxa',[.719,1.312,.947]);
  const elbow=part(arm,'Femur',[1.406,.852,1.247]);
  const blade=part(elbow,'Sickle',[2.024,2.073,1.704]);
  oval(arm,flex,[.82,1.27,1.006],[.382,.475,.394],midnight,[.8,-.4,.22],Z,
       {n:26,k:29,warp:(t,z)=>1+.045*cos(52*t+2*cos(z*4))});
  tube(arm,armor,[[.556,1.35,.848,.023,.023],[.763,1.303,.93,.307,.33],
    [1.01,1.168,1.072,.348,.362],[1.274,.957,1.164,.242,.263],
    [1.425,.817,1.251,.163,.194],[1.495,.753,1.294,.012,.012]],
    Z,cobalt,{n:43,k:39,shape:.87,flute:.053,freq:8,ring:4,depth:.038});
  shield(arm,[[.591,1.145,.995,.005,.01],[.778,1.055,1.098,.213,.194],
    [1.057,.922,1.196,.294,.206],[1.223,.763,1.238,.197,.166],
    [1.388,.573,1.273,.106,.08],[1.482,.454,1.32,.001,.001]],
    [0,-1,.86],verdigris,{cam:.53,scallop:.047,n:35,k:43});
  oval(elbow,flex,[1.403,.879,1.227],[.259,.301,.271],midnight,[.4,1,.05],Z,
    {n:26,k:33,warp:(t,z)=>1+.066*cos(47*t+1.4*cos(z*5))});
  tube(elbow,armor,[[1.325,.731,1.216,.025,.02],[1.473,.938,1.279,.246,.21],
    [1.588,1.167,1.371,.296,.318],[1.754,1.519,1.483,.283,.345],
    [1.86,1.776,1.588,.264,.296],[1.985,2.011,1.684,.181,.199],
    [2.089,2.197,1.709,.002,.001]],Z,cobalt,
    {n:54,k:47,shape:.91,flute:.034,freq:10,shear:1.55});
  const gauntlet=shield(elbow,[[1.282,.583,1.11,.001,.001],[1.45,.836,1.145,.152,.117],
    [1.595,1.141,1.213,.282,.223],[1.747,1.493,1.32,.342,.254],
    [1.871,1.814,1.444,.26,.262],[1.929,2.054,1.4,.166,.14],
    [1.978,2.304,1.278,.009,.009]],[1,.09,-.98],
    [0x563444,0x1d2543,0x13535f,0x1c715f,0x3c725f,0x29284b,0x917156],
    {n:55,k:52,cam:.37,scallop:.054,crest:.39});
  for(let i=0;i<5;i++){
    let t=.29+i*.121,p=gauntlet(t,.76,-.044);
    thorn(elbow,p,p.clone().add(V(.14,.14,-.066)),
      p.clone().add(V(.24+.039*(i%2),.247,-.17)),.082,X,black);
  }
  for(let i=0;i<4;i++){
    let x=1.293+i*.15,y=1.04+.224*i,z=1.285+.111*i;
    let p=V(x,y,z),q=p.clone().add(V(-.105,.18,.01)),d=q.clone().add(V(-.052,.168,-.065));
    thorn(elbow,p,q,d,.098-.01*i,Z,black,horn,2);
  }
  oval(blade,flex,[2.057,2.067,1.68],[.327,.276,.281],midnight,Z,X,{n:24,k:32,
    warp:(t,z)=>1+.031*cos(39*t+cos(4*z))});
  // A strongly flattened, continuous falx, with the hard edge on the inside.
  const falx=[
    [1.838,2.049,1.629,.018,.02],[2.013,2.083,1.75,.237,.268],
    [2.244,1.923,1.864,.26,.36],[2.394,1.622,1.998,.176,.356],
    [2.425,1.242,2.155,.123,.305],[2.307,.867,2.317,.094,.244],
    [2.095,.568,2.466,.065,.185],[1.814,.349,2.621,.037,.119],
    [1.487,.233,2.747,.021,.065],[1.125,.246,2.823,.0001,.001]];
  tube(blade,horn,falx,Z,[0x141229,0x20304e,0x193354,0x1c233a,0x31273e,0x604745,0x8e6650,0xe3b775],
    {n:100,k:72,shape:1.49,flute:.029,freq:8,ridge:.22,paint:(c,t,z,x,y,p)=>{
      let edge=sm(.61,.967,y),fluted=bell(.55,.049,y),stripe=bell(-.42,.109,y);
      c.lerp(rgb(0x0b121e),.7*fluted).lerp(rgb(0x307d7a),.56*stripe*(1-t));
      c.lerp(rgb(0xe4c38f),edge*(.5+.43*t));
      return c;
    }});
  function bladePoint(t,u,scale=1){
    let {p,a,b,w,h}=samplePath(falx,Z,t);
    return p.addScaledVector(a,w*scale*sp(cos(u),1.49)).addScaledVector(b,h*scale*sp(sin(u),1.49));
  }
  const cap=shield(blade,[[1.875,2.092,1.795,.01,.006],[2.075,2.116,1.877,.269,.163],
    [2.274,1.929,1.989,.363,.217],[2.432,1.578,2.099,.321,.159],
    [2.487,1.255,2.23,.222,.096],[2.398,.853,2.406,.117,.063],[2.188,.57,2.531,.001,.001]],
    [.24,.103,1],[0x18172d,0x1d3f5b,0x127763,0x245d67,0x253361,0x28213a,0x8d6652],
    {n:68,k:60,cam:.36,crest:.21,scallop:.026,lip:0xaf8b5a});
  shield(blade,[[1.886,2.177,1.657,.01,.01],[2.115,2.137,1.629,.224,.15],
    [2.331,1.949,1.705,.315,.142],[2.481,1.624,1.916,.295,.15],
    [2.508,1.191,2.087,.213,.088],[2.391,.852,2.265,.124,.068],[2.114,.554,2.415,.002,.001]],
    [.22,-.06,-1],cobalt,{n:57,k:44,cam:.32,lip:0x9c6a4e});
  for(let u of [-.61,.12,.58]){
    trace(blade,armor,t=>cap(t,u+.085*sin(PI*t),-.007),.19,.957,.013,
      [0x161a31,0x347065,0x428471,0x273652,0x987b58],X,9,23);
  }
  // Opposed denticles and fine saw teeth run along the inner bevel.
  for(let i=0;i<10;i++){
    let t=.292+i*.049,{d,b}=samplePath(falx,Z,t),p=bladePoint(t,PI/2,.845),
      len=(.77-t)*(.367+.184*(i%3===0))+.032;
    let q=p.clone().addScaledVector(b,len*.69).addScaledVector(d,-.019),
        end=p.clone().addScaledVector(b,len).addScaledVector(d,-.88*len);
    thorn(blade,p,q,end,.069*(1-t)+.014,Z,[0x342638,0x58423e,0xb99466,0xe2c194],horn,1);
  }
  for(let i=0;i<24;i++){
    let t=.493+i*.0162,{b,d}=samplePath(falx,Z,t),p=bladePoint(t,PI/2,.936),
      q=p.clone().addScaledVector(b,.024);
    thorn(blade,p,q,q.clone().addScaledVector(d,-.034),.013,Z,enamel,horn,0);
  }
  const spur=shield(blade,[[2.05,1.896,1.745,.022,.021],[2.142,2.123,1.754,.249,.17],
    [2.267,2.332,1.704,.236,.153],[2.443,2.558,1.54,.145,.113],
    [2.687,2.764,1.389,.061,.064],[2.9,2.84,1.243,.001,.001]],
    [.64,.18,.83],[0x141626,0x136059,0x1d4764,0x282244,0x544043,0xba8d62],
    {n:42,k:42,crest:.32,cam:.38,lip:0x997353});
  for(let [i,t] of [.282,.394,.508,.613].entries()){
    let p=bladePoint(t,-PI/2,.823),len=.44-.075*i,
        q=p.clone().add(V(.135,.121,-.061)),r=q.clone().add(V(len*.35,len*.75,-len*.44));
    thorn(blade,p,q,r,.152-.023*i,Z,cobalt,armor,2);
  }

  // Two pairs of load-bearing legs. Upper and lower segments have separate
  // anchors so the pretarsal claws can stay fixed during a thoracic lunge.
  const legData=[];
  function walkingLeg(index,H,K,A){
    let h=vec(H),k=vec(K),a=vec(A),u=k.clone().sub(h),v=a.clone().sub(k),
      back=index===1, s=back?-1:1, tag=back?'Hind':'Middle';
    let femur=part(walker,tag+' femur',H),shin=part(walker,tag+' tibia',K),foot=part(walker,tag+' tarsus',A);
    let at=(p,d,t,x,y,z)=>p.clone().addScaledVector(d,t).add(V(x,y,z));
    let fem=(t,x=0,y=0,z=0)=>at(h,u,t,x,y,z),tib=(t,x=0,y=0,z=0)=>at(k,v,t,x,y,z);
    let row=(p,r,b=r,theta=0)=>[...p.toArray(),r,b,theta];
    legData.push({h,k,a,u,v,upper:femur.name,lower:shin.name,end:foot.name});
    oval(flank,flex,H,[.327,.446,.357],midnight,[1,-.28,.2*s],Z,{n:28,k:33,
        warp:(t,z)=>1+.068*cos(51*t+1.6*cos(3*z))});
    // Coxal shield and inner trochanter.
    shield(flank,[row(fem(-.235,.01,-.21,.06),.01,.01),row(fem(.016,.047,.021,.122),.293,.186),
      row(fem(.103,.134,.093,.092),.228,.201),row(fem(.14,.226,.173,.077),.127,.106),
      row(fem(.15,.295,.221,-.08),.003,.003)],[1,.45,.6],cobalt,{n:34,k:31,cam:.4});
    tube(femur,flex,[row(h,.206,.209),row(fem(.198,0,-.116,0),.278,.293),
      row(fem(.374,.041,-.083,0),.212,.249),row(fem(.52),.096,.152)],Z,
      [0x130d1c,0x382137,0x5d4144,0x111425],{n:48,k:26,ring:10,depth:.087,flute:.036,shape:.87});
    let femPlate=[row(fem(.092,0,-.052),.026),row(fem(.221,.029,-.111,.012),.238,.268,.18),
      row(fem(.451,.036,-.1,.015),.321,.36,.15),row(fem(.687,.032,-.046,0),.286,.335,.04),
      row(fem(.871,0,.018,0),.219,.235),row(fem(.991),.169,.192),row(fem(1.071),.004)];
    tube(femur,armor,femPlate,Z,[0x151325,0x283154,0x195761,0x1d425e,0x2d2850,0x0c0a19],
      {n:54,k:47,shape:.88,flute:.04,freq:8,shear:-.814});
    const saddle=shield(femur,[row(fem(.132,.082,.054),.007),row(fem(.376,.04,.133),.208,.152),
      row(fem(.624,.029,.175),.291,.182),row(fem(.827,.015,.231),.22,.171),
      row(fem(.951,-.033,.315),.122,.086),row(fem(1.051,-.052,.508,-.067),.001)],
      [-.23,1,.32],verdigris,{n:43,k:44,crest:.37,cam:.48,scallop:.038});
    for(let i=0;i<4;i++){
      let p=saddle(.251+i*.127,-.48,-.039),l=.21+i*.046;
      thorn(femur,p,p.clone().add(V(.055,.107,-.048)),
        p.clone().add(V(.183,l,-.162)),.089-i*.005,Z,cobalt,armor,1);
    }
    for(let s1 of [-1,1]){
      const lateral=shield(femur,[row(fem(.154,.044,-.061,.107*s1),.01),
        row(fem(.38,.081,-.157,.217*s1),.189,.113),row(fem(.6,.063,-.118,.25*s1),.228,.13),
        row(fem(.84,.018,-.012,.204*s1),.131,.103),row(fem(1.02,.049,.12,.166*s1),.001)],
        [.43,-.36,s1],s1===1?verdigris:cobalt,{n:28,k:35,cam:.41,scallop:.033});
      trace(femur,armor,t=>lateral(t,.19,-.009),.11,.87,.018,[0x13182a,0x406761,0x837050,0x242138],Y,8,11);
    }
    for(let i=0;i<4;i++){
      let p=fem(.358+i*.136,.114,-.303,-.033),l=.223-.02*i;
      thorn(femur,p,p.clone().add(V(.04,-.11,.009)),
        p.clone().add(V(.186,-l,.041)),.079-.009*i,Z,black);
    }
    // Knee articulation. Transverse fluting over the membrane folds.
    oval(shin,flex,K,[.264,.238,.238],midnight,Z,X,{n:25,k:31,
       warp:(t,z)=>1+.079*cos(51*t+1.7*cos(2*z))});
    const tibia=[row(tib(-.038,-.012,-.01),.02),row(tib(.083,.012,.014),.207,.235,.09),
      row(tib(.247,.043,0,.031*s),.232,.244,.22),
      row(tib(.47,.055,-.02,.089*s),.174,.193,.34),row(tib(.728,.045,0,.062*s),.115,.137,.42),
      row(tib(.903,.009,.01,.014*s),.106,.102,.38),row(tib(.993),.081,.087),row(tib(1.041),.004)];
    tube(shin,armor,tibia,X,[0x191025,0x164254,0x21395e,0x192136,0x1d182d,0x674946,0x2c1b2b],
      {n:62,k:44,shape:1.13,flute:.048,freq:7,shear:1.125});
    const keel=shield(shin,[row(tib(-.26,.299,.033,-.027),.001),row(tib(-.14,.167,.059,-.014),.074,.095),
      row(tib(.018,.04,.016),.198,.214),row(tib(.184,.144,0,.034*s),.241,.198),
      row(tib(.382,.183,-.021,.061*s),.204,.151),row(tib(.591,.16,-.024,.072*s),.138,.102),
      row(tib(.81,.106,-.01,.042*s),.067,.057),row(tib(.94,.104,.019,.017*s),.002)],
      [1,.23,.09*s],[0xb38a5a,0x2b2c47,0x13555e,0x1d7257,0x1a4657,0x1a2243,0x543d3f],
      {n:62,k:47,crest:.25,cam:.52,scallop:.047});
    for(let i=0;i<6;i++){
      let t=.42+i*.087,p=keel(t,.04,-.038),
        q=p.clone().add(V(.098,.064,-.018)),len=.243-.017*i;
      thorn(shin,p,q,p.clone().add(V(len*.96,len,-.1)),.084-i*.008,Z,i<2?cobalt:black,horn,1);
    }
    for(let i=0;i<2;i++){
      let d=i===0?-1:1;
      shield(shin,[row(tib(-.097,-.049,0,d*.089),.001),
        row(tib(.113,.012,.024,d*.191),.17,.145),
        row(tib(.276,.05,0,d*.198+.063*s),.135,.121),
        row(tib(.528,.081,-.038,d*.117+.082*s),.089,.061),
        row(tib(.727,.093,-.035,d*.072+.077*s),.001)],
        [.31,.03,d],i===0?cobalt:verdigris,{n:39,k:39,cam:.47,crest:.29});
      for(let j=0;j<7;j++){
        let t=.341+.084*j,p=tib(t,.013,-.009,d*(.213-.015*j)+.061*s);
        thorn(shin,p,p.clone().add(V(.011,-.044,d*.068)),p.clone().add(V(-.011,-.127,d*.127)),
          .047-.0041*j,X,black,horn,0);
      }
    }
    // Articulating kneecap and the folds embracing the tibial head.
    const patella=shield(shin,[row(tib(-.175,.121,-.036,.025),.006),
      row(tib(-.081,.109,.007,.148),.116,.091),
      row(tib(.022,.137,.018,.174),.173,.132),
      row(tib(.143,.148,.004,.191),.131,.082),
      row(tib(.275,.119,-.007,.201+s*.068),.053,.052),
      row(tib(.373,.102,-.007,.226+s*.062),.002)],
      [.78,.22,.87],cobalt,{n:34,k:37,cam:.46,crest:.39,scallop:.056});
    for(let i=0;i<4;i++){
      let t=.22+.107*i;
      trace(shin,armor,u=>patella(t+.128*u+.049*sin(PI*u),mix(-.843,.71,u),-.002),0,1,.009,
        [0x182439,0x275564,0x456655,0x33303c],Y,7,9);
    }
    speckle(shin,keel,.282,.794,-.454,21,.0155);
    speckle(shin,keel,.285,.87,.61,20,.013);
    speckle(femur,saddle,.153,.723,-.384,18,.018);
    let kneespur=tib(.077,.058,.081,-.137);
    thorn(shin,kneespur,kneespur.clone().add(V(.106,.109,-.187)),
        kneespur.clone().add(V(.323,.255,-.434)),.143,Y,cobalt,armor,2);
    // Tarsomeres and a split hooked pretarsus.
    const facing=V(.65,0,back?-.525:.76).normalize(),side=V(facing.z,0,-facing.x);
    function atFoot(f,y,x=0){return V(a.x,y,a.z).addScaledVector(facing,f).addScaledVector(side,x)}
    oval(foot,flex,a,[.124,.179,.133],midnight,[.15,1,.1],Z,{n:16,k:22,
      warp:(t,z)=>1+.061*cos(38*t+cos(3*z))});
    tube(foot,armor,[row(atFoot(-.031,.446),.01),row(atFoot(-.018,.33),.112,.111),
      row(atFoot(.03,.213),.103,.106),row(atFoot(.173,.15),.138,.109),
      row(atFoot(.254,.107),.109,.08),row(atFoot(.298,.095),.005)],
      side,cobalt,{n:32,k:28,flute:.06,freq:5,ring:4});
    // Overlapping shields at the ankle replace the exposed membrane cap.
    shield(foot,[row(atFoot(-.039,.592),.001),row(atFoot(.019,.483),.083,.062),
      row(atFoot(.069,.396),.123,.102),row(atFoot(.108,.303),.141,.089),
      row(atFoot(.144,.237),.113,.072),row(atFoot(.216,.19),.002)],
      facing.clone().add(V(0,.27,0)),cobalt,{n:34,k:37,cam:.53,scallop:.062,crest:.23});
    for(let di of [-1,1]){
      shield(foot,[row(atFoot(-.089,.405,di*.043),.001),row(atFoot(-.027,.362,di*.079),.071,.048),
        row(atFoot(.009,.294,di*.095),.072,.053),row(atFoot(.051,.224,di*.092),.067,.041),
        row(atFoot(.106,.164,di*.127),.001)],side.clone().multiplyScalar(di).addScaledVector(facing,.17),
        cobalt,{n:23,k:23,cam:.47,crest:.16});
      for(let j=0;j<7;j++){
        let p=atFoot(.105+.018*j,.156+.02*rnd(),di*(.077+.017*j));
        bristle(foot,p,side.clone().multiplyScalar(di*(.028+.045*rnd())).addScaledVector(facing,.028).add(V(0,-.038,0)),.0045);
      }
    }
    for(let i=-1;i<=1;i++){
      let q=i!==0?.91:1.19;
      shield(foot,[row(atFoot(.065,.204,i*.024),.002),
        row(atFoot(.127,.219,i*.058),.047,.048),row(atFoot(.194,.219,i*.09),.058,.044),
        row(atFoot(.268*q,.207,i*.134),.056,.027),row(atFoot(.348*q,.151,i*.17),.003)],
        Y,[0x151227,0x283156,0x315052,0x28203d,0x805a46],{n:20,k:22,cam:.52,crest:.18});
      tube(foot,horn,[row(atFoot(.084,.172,i*.039),.01),
        row(atFoot(.181,.157,i*.065),.067,.086),row(atFoot(.272*q,.158,i*.133),.073,.066),
        row(atFoot(.368*q,.112,i*.18),.053,.052),
        row(atFoot(.424*q,.052,i*.205),.033,.027),
        row(atFoot(.441*q,.0005,i*.222),.0001)],side,black,{n:27,k:19,flute:.05,freq:5,ridge:.08});
    }
    thorn(foot,atFoot(.001,.237),atFoot(-.134,.157),atFoot(-.195,.017),.078,side,enamel,horn,2);
    for(let d of [-1,1]){
      let p=atFoot(.023,.264,d*.058);
      thorn(foot,p,atFoot(.045,.334,d*.123),atFoot(.094,.438,d*.171),.056,side,cobalt,armor,1);
    }
  }
  walkingLeg(0,[.852,1.117,-.083],[2.262,1.867,-.184],[2.745,.314,.509]);
  walkingLeg(1,[.774,1.13,-.751],[2.014,1.759,-1.876],[2.275,.305,-2.36]);

  // Mineral inclusions. Offset prism tips, irregular facet widths, and
  // dark vitreous roots distinguish these outgrowths from the organic keels.
  function prism(g,p,dir,r,scale=1){
    const d=vec(dir),l=d.length();d.normalize();
    let a=V().crossVectors(d,abs(d.z)<.87?V(0,0,1):V(1,0,0)).normalize(),
        b=d.clone().cross(a).normalize(),k=5+(rnd()>.52?1:0),phase=rnd()*TAU;
    let profile=Array.from({length:k},(_,i)=>{
      let z=i/k*TAU+phase+(rnd()-.5)*.24;
      return [cos(z),sin(z),.79+.31*rnd(),.64+.181*rnd(),.59+rnd()*.54];
    });
    let col=[0x050c21,0x151848,0x134775,0x22bdb5,0xa1ffe6];
    grid(g,gem,4,k,(t,u,i,j)=>{
      let [x,y,w,z,bri]=profile[j%k],v=[-.25,.054,.24,z,1][i],rad=[.42,1,.958,.762,.001][i]*r*w,
        point=vec(p).addScaledVector(d,l*v).addScaledVector(a,x*rad+r*.16*v).addScaledVector(b,y*rad);
      return [point,rgb(col[i]).multiplyScalar(bri*scale)];
    },true,false,1,1);
    let s0=vec(p).addScaledVector(a,r*.78*cos(phase)).addScaledVector(b,r*.78*sin(phase));
    let s1=s0.clone().addScaledVector(d,l*.701);
    line(g,glow,[s0.clone().lerp(s1,.12),s0.clone().lerp(s1,.73),s1,
      vec(p).addScaledVector(d,l*.96).addScaledVector(a,r*.13)],r*.066,
      [0x10486e,0x35fde2,0xaeffe4],abs(d.x)<.72?X:Z,5,7);
  }
  function druse(g,p,dir,r,extra=3){
    let d=vec(dir),up=d.clone().normalize(),a=V().crossVectors(up,V(0,0,1)).normalize(),b=up.clone().cross(a);
    oval(g,armor,p,[r*1.68,r*.59,r*1.54],[0x0f0b1c,0x223653,0x1d615e,0x121334],up,a,
      {n:12,k:16,warp:(t,z)=>1+.15*sin(7*z+4*t)});
    prism(g,p,d,r);
    for(let i=0;i<extra;i++){
      let f=i/extra*TAU+.164*rnd(),q=a.clone().multiplyScalar(cos(f)).addScaledVector(b,sin(f));
      let q0=vec(p).addScaledVector(q,r*.924),q1=d.clone().multiplyScalar(.27+.5*rnd()).addScaledVector(q,r*(.58+rnd()));
      prism(g,q0,q1,r*(.395+.33*rnd()),.47+.39*rnd());
    }
  }
  const ridge=part(shell,'Subelytral vault',[0,1.61,-1.41]);
  for(let i=0;i<7;i++){
    let t=.309+i*.085,[,y,z,w,h]=spline(belly,t),dz=.309-.012*i,point=V(.096*w,y+h-.012,z);
    let base=shield(ridge,[[.064*w,y+h-.073,z+dz*.73,.003,.001],
      [.126*w,y+h-.037,z+.073,.184*w,.056],[.169*w,y+h-.016,z-.031,.207*w,.058],
      [.115*w,y+h-.068,z-dz*.721,.125*w,.039],[.079*w,y+h-.117,z-dz*1.13,.003,.002]],
      [.28,1,-.28],cobalt,{n:22,k:23,cam:.46,lip:0x295a61});
    let p=base(.47,.043,-.021),r=.067*min(1,w)+.009;
    druse(ridge,p,[.06*w,.208*w,-.227*w],r,3);
    for(let j=0;j<3;j++){
      let a=.275+j*.141,b=a+.123;
      let vent=x=>{
        let q=mix(a,b,x);
        return V(w*sin(q)+.004,y+h*cos(q)+.013,z-.057*sin(q));
      };
      trace(ridge,armor,x=>vent(x).add(V(0,-.029,0)),-.04,1.04,.037,[0x0c1024,0x283857,0x1a2539],Z,8,7);
      trace(ridge,glow,vent,.05,.956,.014,[0x052a4a,0x38efd4,0x0c244e],Z,7,5);
    }
  }
  // Localised clusters, primarily sheltered between dorsal spurs.
  druse(hood,crest(.576,.52,-.092),[.11,.224,-.241],.084,4);
  druse(hood,outer(.47,-.61,-.051),[.132,.136,-.182],.059,4);
  druse(hood,mantle(.625,-.592,-.068),[.086,.16,-.21],.069,4);
  for(let i=0;i<3;i++){
    let t=.367+i*.167,u=.733+.06*i;
    druse(wing,vault(t,u,-.048),[.131-.024*i,.045,-.141],.046-.006*i,2);
  }

  // Fine structures: mineralised pores, short sensory setae and growth
  // ridges. They follow the surface parameterisation of the underlying shell.
  function bristle(g,p,v,r,pal=black){
    let d=v.clone().normalize(),a=V().crossVectors(d,abs(d.z)<.86?V(0,0,1):V(1,0,0)).normalize(),
        b=d.clone().cross(a),k=5,arc=rnd()*.27-.135;
    grid(g,horn,4,k,(t,u)=>{
      let z=u*TAU,w=r*(1.008-t);
      let q=p.clone().addScaledVector(v,t*1.12-.12).addScaledVector(a,cos(z)*w+arc*sin(t*PI)*v.length())
        .addScaledVector(b,sin(z)*w);
      return [q,ramp(pal,t)];
    },true,false,1,.21);
  }
  function pore(g,p,d,r,stretched=1.3,stain=[0x090d1c,0x122031,0x53675e,0x1b1825]){
    let v=d.clone().normalize(),up=abs(v.z)>.94?Y:Z;
    oval(g,armor,p,[r*stretched,r*.56,r],stain,v,up,{n:6,k:8});
  }
  function speckle(g,at,t1,t2,x,qty,r,opposite=false){
    for(let i=0;i<qty;i++){
      let t=mix(t1,t2,(i+rnd()*.917)/qty),s=sat(abs(x)+(rnd()-.55)*.096)*Math.sign(x),
        w=r*(.33+.573*rnd())*(.53+.47*sin(PI*t));
      let p=at(t,s,-w*.277),n=at(t,s,w).sub(p).normalize();
      pore(g,p,n,w,1.42);
      if(i%4===0){
        let dir=at(t+(opposite?-.086:.086),s).sub(p).normalize().multiplyScalar(w*2.39);
        bristle(g,p,dir.addScaledVector(n,w*1.27),w*.221);
      }
    }
  }
  // Wrist saddle. The keel flares over the exposed joint and divides
  // into two trailing tongues before reaching the sclerotised cutting edge.
  const wrist=shield(blade,[[1.791,1.816,1.64,.001,.001],
    [1.874,2.025,1.768,.199,.159],[1.975,2.195,1.798,.235,.169],
    [2.089,2.351,1.771,.173,.129],[2.217,2.504,1.646,.091,.073],
    [2.304,2.617,1.477,.002,.001]],[-.7,.43,.85],cobalt,
    {n:37,k:40,cam:.47,crest:.28,scallop:.047,lip:0xb88857});
  speckle(blade,wrist,.18,.77,-.327,13,.022);
  for(let i=0;i<4;i++){
    let t=.22+i*.147;
    let v=cap(t,-.074,.023),w=cap(t+.135,-.335,-.013),u=cap(t+.07,-.231,.012);
    line(blade,armor,[v,u,w],[.002,.016,.001],[0x185769,0x568367,0x214350],X,7,9);
  }
  // Tapered ridges fold around the root of each lateral spur.
  for(let [i,t] of [.282,.394,.508,.613].entries()){
    let p=bladePoint(t,-PI/2,.845),r=.193-.026*i;
    let q=p.clone().add(V(.153,.125,-.055)),s=q.clone().add(V(.071,.117,-.055));
    let base=bladePoint(t+.108,-1.318,.916),lead=bladePoint(t+.067,-1.218,1.023);
    let rv=(v,w,h)=>[...v.toArray(),r*w,r*h];
    shield(blade,[rv(base,.02,.02),rv(lead,.58,.36),rv(p,.953,.84),rv(q,.595,.434),rv(s,.01,.01)],
      [.51,-.25,1],[0x192338,0x283658,0x1e4859,0x282639,0x815b44],
      {n:26,k:29,cam:.57,crest:.17,scallop:.086});
  }
  for(let x of [-.73,-.325,.42,.765])speckle(blade,cap,.144,.86,x,22,x<0?.0165:.019);
  speckle(blade,spur,.19,.72,.47,17,.017);
  for(let i=0;i<4;i++){
    let u=[-.76,-.28,.26,.704][i];
    trace(blade,armor,t=>cap(t,u+.082*sin(9*t+i),.002),.21,.69+.05*i,.0062,
      [0x34546c,0x6a9370,0x5a6f65,0x284456],Z,7,20);
  }
  // Robust opposing flexor, with nested half-moon scales at the elbow.
  const elbowShield=shield(elbow,[[1.245,.677,1.341,.001,.001],[1.399,.818,1.389,.198,.127],
    [1.531,1.108,1.527,.264,.17],[1.718,1.436,1.658,.262,.184],
    [1.835,1.701,1.756,.211,.152],[1.901,1.908,1.768,.113,.079],
    [1.963,2.095,1.822,.002,.001]],[-.42,-.19,1],[0x543b46,0x272944,0x1c4d5e,0x14615f,0x182548,0x2a233e],
    {n:54,k:53,cam:.44,crest:.187,scallop:.026,lip:0x9a6f47});
  for(let x of [-.69,.67])speckle(elbow,elbowShield,.232,.83,x,19,.017);
  for(let i=0;i<4;i++){
    let t=.24+i*.137;
    let fn=a=>elbowShield(t+.049*sin(PI*a)+.117*a,mix(-.67,.88,a),-.002);
    trace(elbow,armor,fn,0,1,.0095,[0x192739,0x314358,0x556653,0x193442],Y,7,10);
  }
  for(let i=0;i<3;i++){
    let t=i*.13;
    shield(elbow,[[1.236+t*.46,.997+t*.49,1.142,.001,.001],
      [1.305+t*.54,.841+t*.69,1.241,.154,.081],
      [1.363+t*.61,.741+t*.73,1.318,.17,.118],
      [1.47+t*.48,.627+t*.741,1.321,.128,.077],[1.597+t*.5,.47+t*.72,1.241,.001,.001]],
      [.86,-.47,.38],i===0?cobalt:midnight,{n:23,k:28,cam:.52,scallop:.043});
  }
  // Short setae sit just beyond the line of counter-teeth.
  for(let i=0;i<35;i++){
    let t=(i+.45*rnd())/35,u=.88+.07*rnd();
    let p=elbowShield(.242+.517*t,u,-.008),q=elbowShield(.269+.52*t,u,.039);
    bristle(elbow,p,q.sub(p).multiplyScalar(.56+rnd()*.713),.0037+rnd()*.003);
  }
  speckle(elbow,gauntlet,.195,.815,.43,25,.016);
  // Longitudinal pores on the cheeks, the medial groove and under the brow.
  speckle(face,cheek,.211,.774,.602,17,.014);
  speckle(face,cheek,.2,.834,.335,18,.012);
  speckle(face,orbit,.134,.793,-.63,19,.014);
  speckle(face,mask,.318,.772,.518,17,.011);
  for(let i=0;i<31;i++){
    let t=.223+.539*(i+.48*rnd())/31;
    let p=cheek(t,-.81,-.011),q=p.clone().add(V(.041+.097*rnd(),-.067*rnd(),-.043-.082*rnd()));
    bristle(face,p,q.sub(p),.0029+.003*rnd());
  }
  // Mandibular stridulatory file with a bevel continuous to the tusk tip.
  const ramus=shield(jaw,[[.349,1.363,2.076,.002,.002],[.454,1.307,2.297,.14,.098],
    [.529,1.19,2.497,.164,.105],[.556,1.012,2.672,.133,.079],
    [.491,.877,2.812,.078,.051],[.346,.756,2.88,.003,.001]],
    [-.321,.32,1],[0x151020,0x1e3849,0x2e414a,0x563e42,0xba8d61],
    {n:42,k:36,cam:.48,crest:.29,material:horn,lip:0xae8053});
  for(let i=0;i<11;i++){
    let t=.261+i*.039;
    let f=a=>ramus(t+.058*a+.018*sin(PI*a),mix(-.84,.42,a),-.001);
    trace(jaw,horn,f,0,1,.0065,[0x261d2a,0x604c40,0x2f2c34],Y,6,6);
  }
  for(let i=0;i<23;i++){
    let t=.284+(i+rnd()*.28)*.023,p=ramus(t,-.741,-.007),q=ramus(t+.043,-.817,.037+.036*rnd());
    bristle(jaw,p,q.sub(p),.0038+.002*rnd());
  }
  speckle(hood,mantle,.28,.795,-.435,22,.019);
  speckle(hood,crest,.27,.754,-.261,21,.019);
  speckle(hood,crest,.17,.684,.656,24,.015);
  speckle(hood,outer,.159,.765,-.34,25,.021);
  speckle(hood,outer,.159,.694,.664,26,.017);
  for(let i=0;i<3;i++){
    let t=.279+.123*i;
    trace(hood,armor,x=>outer(t+.24*x,-.908+.537*x+.092*sin(PI*x),-.003),
          0,1,.015,[0x19142f,0x276d6b,0x7d865d,0x213341],Y,7,11);
  }
  // Broken columns of sensilla on the valves, denser near the spiracles.
  for(let i=0;i<5;i++){
    for(let j=0;j<26;j++){
      let t=.259+(j+rnd()*.515)*.024,u=(.557+i-.111*t+.063*rnd())/(6+.212*sin(PI*t*1.8));
      let p=vault(t,u,-.008),q=vault(t,u,.03),d=q.sub(p).normalize();
      pore(wing,p,d,.015+.009*rnd(),1.42,[0x101122,0x1b2b47,0x596960,0x0f1426]);
    }
  }

  bake();

  // Approximate contact shading from the assembled sculpture. A summed
  // voxel volume gives bounded work per vertex at three occlusion radii.
  // Store the result in linear vertex colour; no extra per-frame render pass.
  function shadeCrevices(){
    const unit=28,N=208,H=118,F=N*H,field=new Uint32Array(F*N),
      p=V(),n=V(),offset=V(N*.5,12,N*.5);
    function cells(x,y,z,r){
      const x0=max(0,(x-r)|0),x1=min(N-1,(x+r)|0),y0=max(0,(y-r)|0)*N,
        y1=min(H-1,(y+r)|0)*N,z0=max(0,(z-r)|0)*F,z1=min(N-1,(z+r)|0)*F;
      return field[x1+y1+z1]-field[x0+y1+z1]-field[x1+y0+z1]+field[x0+y0+z1]
            -field[x1+y1+z0]+field[x0+y1+z0]+field[x1+y0+z0]-field[x0+y0+z0];
    }
    const parts=[];
    root.updateMatrixWorld(true);
    root.traverse(o=>{
      if(!o.isMesh||o.material.emissiveIntensity>1||o.material===gem||o.material===glow)return;
      const {position,normal,color}=o.geometry.attributes;
      let m=o.matrixWorld;
      for(let i=0;i<position.count;i++){
        p.fromBufferAttribute(position,i).applyMatrix4(m).multiplyScalar(unit).add(offset);
        let x=Math.floor(p.x),l=Math.floor(p.y)*N+Math.floor(p.z)*F;
        field[x+l]=field[N-1-x+l]=1;
      }
      parts.push({position,normal,color,m});
    });
    for(let z=0;z<N;z++)for(let y=0;y<H;y++){
      let i=z*F+y*N,total=0;
      for(let x=0;x<N;x++,i++){
        total+=field[i];
        field[i]=total+(y?field[i-N]:0)+(z?field[i-F]:0)-(z&&y?field[i-F-N]:0);
      }
    }
    for(let {position,normal,color,m} of parts)for(let i=0;i<position.count;i++){
      p.fromBufferAttribute(position,i).applyMatrix4(m).multiplyScalar(unit).add(offset);
      n.fromBufferAttribute(normal,i).transformDirection(m);
      let x=p.x-.5,y=p.y-.5,z=p.z-.5;
      let small=cells(x+n.x*3.1,y+n.y*3.1,z+n.z*3.1,2);
      let mid=cells(x+n.x*5.9,y+n.y*5.9,z+n.z*5.9,4);
      let broad=cells(x+n.x*10.2,y+n.y*10.2,z+n.z*10.2,7);
      let a=.39*sm(2,27,small)+.291*sm(9,115,mid)+.209*sm(30,395,broad);
      color.setXYZ(i,color.getX(i)*(1-a*.93),color.getY(i)*(1-a),color.getZ(i)*(1-a*.88));
    }
  }
  ridge.position.y-=.248;
  shadeCrevices();
  function mirror(group){
    const paired=group.clone(true);paired.scale.x=-1;paired.name=group.name+' L';
    group.parent.add(paired);return paired;
  }
  mirror(flank);
  const bind=(s,m,f,b,w)=>{
    let held=g=>o=>g.getObjectByName(o.name),M=held(m),F=held(f);
    let legs=legData.map(({h,k,a,u,v,upper,lower,end})=>{
      const U=w.getObjectByName(upper),L=w.getObjectByName(lower),A=w.getObjectByName(end);
      // Solve the hinge in the original knee plane, keeping both segment
      // lengths and the distal foot pivot invariant under body motion.
      const len1=u.length(),len2=v.length(),du=u.clone().normalize(),dv=v.clone().normalize();
      const p=V(),d=V(),pole=V(),q=V();
      return ()=>{
        p.copy(h);p.x*=s;
        p.sub(body._origin).applyQuaternion(body.quaternion).add(body.position);p.x*=s;
        d.subVectors(A.position,p);let reach=max(.00001,d.length());d.multiplyScalar(1/reach);
        let x=(len1*len1-len2*len2+reach*reach)/(2*reach),y=sqrt(max(0,len1*len1-x*x));
        pole.subVectors(k,h);pole.addScaledVector(d,-pole.dot(d)).normalize();
        q.copy(p).addScaledVector(d,x).addScaledVector(pole,y);
        U.position.copy(p);L.position.copy(q);
        U.quaternion.setFromUnitVectors(du,d.subVectors(q,p).normalize());
        L.quaternion.setFromUnitVectors(dv,d.subVectors(A.position,q).normalize());
      };
    });
    return {s,legs,arm:M(arm),elbow:M(elbow),blade:M(blade),jaw:F(jaw),palp:F(palp),
      whisker:F(whisker),tip:F(whiskerTip),antenna:F(antenna),feel:F(feel),wing:held(b)(wing),ridge:held(b)(ridge)};
  };
  const limbs=[bind(1,hood,face,shell,walker),
    bind(-1,mirror(hood),mirror(face),mirror(shell),mirror(walker))];
  const cycle=4.2;
  function update(t=0,mode='idle'){
    const act=mode==='action',live=act||mode==='idle'?1:0;
    const time=act?((t%cycle)+cycle)%cycle:t;
    const beat=act?TAU*time/cycle:1.885*time,
      breath=live*(sin(beat*2)*.32+sin(beat)*.79),
      drift=live*sin(beat*(act?1:.62)),turn=live*sin(beat*(act?2:1.31)+.75);
    const pulse=(a,b,c,d,delay=0)=>act?sm(a,b,time-delay)*(1-sm(c,d,time-delay)):0;
    let crouch=pulse(.03,.38,.42,.81),show=pulse(.35,1.02,1.27,1.7),
      lung=pulse(1.266,1.59,1.922,2.587),open=pulse(.24,1.06,1.785,2.84),
      snap=pulse(2.545,2.819,2.91,3.54),settle=pulse(2.158,2.431,2.512,2.992);
    body.position.set(.025*turn,1.38+.046*breath-.079*crouch+.147*show-.042*lung+.053*settle,
      .027*drift-.134*crouch-.12*show+.279*lung+.11*snap);
    body.rotation.set(-.008*breath+.027*crouch-.042*show+.018*lung,.014*turn,.006*drift);
    neck.rotation.set(-.017*breath+.013*crouch-.045*show+.016*lung,.013*turn,.009*turn);
    head.rotation.set(.027*breath+.055*crouch-.112*show+.079*lung+.112*snap,
      .064*turn-.058*show+.071*lung,.038*drift+.04*show);
    head.position.z=head._origin.z-neck._origin.z+.022*breath+.084*lung+.153*snap-.065*settle;
    rear.rotation.x=.025*breath-.034*show+.052*lung;
    iris.emissiveIntensity=1.42+.14*breath+.84*open+.49*snap;
    glow.emissiveIntensity=.78+.12*turn+1.23*open;
    for(let r of limbs){
      let s=r.s,shift=s*.095,phase=beat+s*.91,air=live*sin(phase),twitch=live*sin(phase*3+.4),
        fan=pulse(.316,1.015,1.244,1.649,shift),cut=pulse(1.263,1.558,1.857,2.748,shift),
        release=pulse(1.917,2.384,2.424,3.228,shift),
        gap=.75*show+.44*lung+.71*settle+.175*pulse(3.276,3.465,3.518,3.866);
      r.ridge.position.y=ridge._origin.y-shell._origin.y-.248+.29*open;
      r.wing.rotation.set(.011*breath+.354*open,-.006*air-.398*open,.014*air+.368*open,'YXZ');
      r.jaw.rotation.set(.024*air-.119*gap,.047*live+.027*twitch+.466*gap-.025*snap,.069*gap);
      r.palp.rotation.set(.106*twitch-.158*gap,.104*air+.287*gap,.087*twitch);
      r.whisker.rotation.set(.074*twitch-.23*gap,.071*air+.266*gap,.193*gap+.113*air);
      r.tip.rotation.set(.198*air+.055*live*sin(phase*6)-.31*gap,.224*twitch,.088*drift);
      r.antenna.rotation.set(.08*air-.173*crouch+.222*show-.11*lung,.074*twitch+.23*open,.065*turn);
      r.feel.rotation.set(.179*live*sin(phase*2)-.08*twitch-.407*lung,
        .158*air-.145*show-.116*lung,.159*twitch+.24*open);
      r.arm.rotation.set(-.022*breath-.091*crouch-.257*fan+.077*cut-.079*release,
        .026*air+.086*crouch+.111*fan-.296*cut+.143*release,.016*air-.026*crouch+.302*fan+.052*cut+.076*release,'YXZ');
      r.elbow.rotation.set(.014*air-.083*crouch+.168*fan+.309*cut-.044*release,
        -.075*fan-.146*cut,-.021*turn-.07*crouch-.101*fan-.068*cut,'YXZ');
      r.blade.rotation.set(.031*air+.08*crouch-.469*fan-1.262*cut-.188*release,
        .017*drift+.099*fan-.065*cut+.029*release,.029*air+.068*fan+.166*cut-.113*release,'YXZ');
      for(let solve of r.legs)solve();
    }
  }
  root.scale.z=.967794;
  update(0,'rest');
  return {root,update};
};
})();
