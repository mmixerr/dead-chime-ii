// Build the original high-resolution models once and share identical data with each Unity project.
const fs=require('node:fs'),path=require('node:path'),cp=require('node:child_process'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'..'),expected=require('./models.json');
const projects=['GameV2','GameXR'].filter(n=>fs.existsSync(path.join(root,n,'ProjectSettings','ProjectVersion.txt')));
if(!projects.length)throw Error('Missing Unity project');
const target=n=>path.join(root,n,'Assets','StreamingAssets','Atelier');
const out=target(projects[0]);
fs.mkdirSync(out,{recursive:true});
const env={...process.env,DC_OUT:out};
const result=cp.spawnSync(process.execPath,['--max-old-space-size=4096','forge.cjs'],{env,cwd:path.join(root,'v2'),stdio:'inherit'});
if(result.status!==0)throw Error('Geometry export failed');
let differences=0;
for(const [file,expectedHash] of Object.entries(expected)){
 const src=path.join(out,file);
 const data=fs.readFileSync(src);
 const hash=crypto.createHash('sha256').update(data).digest('hex');
 if(hash!==expectedHash){console.warn('Different export',file,hash);differences++;}
 if(data.readInt32LE(0)!==0x44434d34)throw Error('Bad DCM header '+file);
 for(const project of projects.slice(1)){
   const dir=target(project);
   fs.mkdirSync(dir,{recursive:true});
   fs.copyFileSync(src,path.join(dir,file));
 }
}
console.log('Nine models exported for '+projects.join(', ')+'. Hash differences: '+differences);
if(differences&&process.argv.includes('--verify'))process.exitCode=2;
