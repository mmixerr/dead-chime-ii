(()=>{
const T=THREE,V=(x=0,y=0,z=0)=>new T.Vector3(x,y,z),{PI:P,sin:S,cos:C,abs:A,max,min,pow,exp,sqrt}=Math,tau=P*2,cl=(a,b=0,c=1)=>max(b,min(c,a));
window.ChimeKit=function(seed=141){
 const rand=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296),rr=(x,y)=>x+(y-x)*rand(),pair=[-1,1];
 function mat(name,color,metalness=.7,roughness=.38,finish='steel',glow=0){
 let m=new T.MeshStandardMaterial({color,metalness,roughness,vertexColors:true,side:T.DoubleSide,emissive:glow?color:0,emissiveIntensity:glow});m.name=name;m.userData.finish=finish;return m}
 function group(p,name,x=0,y=0,z=0){let a=new T.Group();a.name=name;a.position.set(x,y,z);p?.add(a);return a}
 function add(p,m,g,x=0,y=0,z=0,rx=0,ry=0,rz=0){
 let o=new T.Mesh(g,m);if(!g.attributes.color){g.setAttribute('color',new T.BufferAttribute(new Float32Array(g.attributes.position.count*3).fill(1),3))}
 o.name=m.name;o.position.set(x,y,z);o.rotation.set(rx,ry,rz,'ZYX');p.add(o);return o}
 function ball(p,m,x,y,z,a,b=a,c=a,rx=0,ry=0,rz=0,n=20){let o=add(p,m,new T.SphereGeometry(1,n,max(6,n/2)),x,y,z,rx,ry,rz);o.scale.set(a,b,c);return o}
 function tor(p,m,x,y,z,r,d,rx=0,ry=0,rz=0,n=48){return add(p,m,new T.TorusGeometry(r,d,8,n),x,y,z,rx,ry,rz)}
 // clockwise grids when viewed along the path
 function grid(p,m,n,l,fn,loop=true,shade=null,reverse=false){
 let v=[],tri=[],col=[],row=loop?n:n+1;
 for(let i=0;i<=l;i++)for(let j=0;j<row;j++){
 let t=i/l,u=j/n,q=fn(t,u,i,j);v.push(...q);let h=shade?shade(t,u,i,j):1;col.push(...(typeof h=='number'?[h,h,h]:h));
 if(i>0&&j<n){let k=i*row+j,b=i*row+((j+1)%row),a=k-row,d=b-row;
 if(reverse)tri.push(a,k,d,k,b,d);else tri.push(a,d,k,k,d,b)}}
 let g=new T.BufferGeometry();g.setAttribute('position',new T.Float32BufferAttribute(v,3));g.setAttribute('color',new T.Float32BufferAttribute(col,3));g.setIndex(tri);g.computeVertexNormals();return add(p,m,g)}
 function pipe(p,m,points,r=.002,n=9,L=0,closed=false){
 let c=new T.CatmullRomCurve3(points.map(q=>V(...q)),closed),l=L||max(5,(points.length-1)*4),fr=c.computeFrenetFrames(l,closed),pts=c.getSpacedPoints(l);
 return grid(p,m,n,l,(t,u,i)=>{let a=tau*u,rad=typeof r=='function'?r(t):r;return pts[i].clone().addScaledVector(fr.normals[i],rad*C(a)).addScaledVector(fr.binormals[i],rad*S(a)).toArray()})}
 function path(p,m,l,fn,r=.002,n=7,closed=false){let a=Array.from({length:l+(closed?0:1)},(_,i)=>fn(i/l));return pipe(p,m,a,r,n,l*(closed?2:1),closed)}
 function lathe(p,m,rows,n=48,phase=0,shape=null,shade=null){
 return grid(p,m,n,rows.length-1,(t,u,i)=>{let [z,r,h=r,x=0,y=0]=rows[i],a=tau*u+phase,b=[x+r*C(a),y+h*S(a),z];return shape?shape(b,a,t,i):b},true,shade)}
 function cyl(p,m,z1,z2,r,n=48,x=0,y=0,r2=r,d=0){
 let a=[[z1,0],[z1,r-d],[z1+d,r],[z2-d,r2],[z2,r2-d],[z2,0]].map(([z,w])=>[z,w,w,x,y]);return lathe(p,m,a,n,P/n)}
 function extrude(p,m,points,thick,bevel=.001,x=0){let shape=new T.Shape();points.forEach(([z,y],i)=>{if(i==0)shape.moveTo(-z,y);else shape.lineTo(-z,y)});shape.closePath();let g=new T.ExtrudeGeometry(shape,{depth:thick,bevelEnabled:bevel>0,bevelThickness:bevel,bevelSize:bevel,bevelSegments:3,steps:1});g.translate(0,0,-thick/2);return add(p,m,g,x,0,0,0,P/2)}
 function fuse(p){for(let child of [...p.children])if(!child.isMesh)fuse(child);
 let by=new Map();for(let c of p.children){if(!c.isMesh)continue;let a=by.get(c.material)||[];a.push(c);by.set(c.material,a)}
 for(let [m,s] of by){if(s.length<2)continue;let nv=0,ni=0;
 for(let a of s){let g=a.geometry;nv+=g.attributes.position.count;ni+=g.index?.count||g.attributes.position.count}
 let pos=new Float32Array(nv*3),norm=new Float32Array(nv*3),col=new Float32Array(nv*3),idx=new (nv>=65535?Uint32Array:Uint16Array)(ni);
 let v=0,i=0;for(let a of s){a.updateMatrix();let g=a.geometry;g.applyMatrix4(a.matrix);pos.set(g.attributes.position.array,v*3);norm.set(g.attributes.normal.array,v*3);col.set(g.attributes.color.array,v*3);
 if(g.index){for(let b of g.index.array)idx[i++]=b+v}else{for(let k=0;k<g.attributes.position.count;k++)idx[i++]=v+k}
 v+=g.attributes.position.count;p.remove(a);g.dispose()}
 let g=new T.BufferGeometry();for(let [n,b] of Object.entries({position:pos,normal:norm,color:col}))g.setAttribute(n,new T.BufferAttribute(b,3));g.setIndex(new T.BufferAttribute(idx,1));add(p,m,g)}return p}
 return {T,V,P,S,C,A,max,min,pow,exp,sqrt,tau,cl,rr,rand,pair,mat,group,add,ball,tor,grid,pipe,path,lathe,cyl,extrude,fuse};
};
})();
