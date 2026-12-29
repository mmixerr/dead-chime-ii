from pathlib import Path
import subprocess as sp,sys,time,os
D=Path(__file__).resolve().parent
def run(name,args='',w=1920,h=1080,timeout=82,full=False,exe=None):
    target=(D.parent/'V2Player' if not exe else Path(exe)).resolve()
    base=D/'qa'/name
    base.parent.mkdir(parents=True,exist_ok=True)
    log=Path(str(base)+'.log')
    if log.exists():log.unlink()
    cmd=[str(target/'DeadChime.exe'),'-batchmode','-force-d3d11','-screen-fullscreen','0','-screen-width',str(w),'-screen-height',str(h),'-logFile',str(log),'-probe',str(base)]+args.split()+['-scale','100']
    start=time.monotonic()
    p=sp.Popen(cmd,cwd=target,creationflags=sp.CREATE_NO_WINDOW,stdout=sp.DEVNULL,stderr=sp.DEVNULL)
    try:
        while p.poll() is None:
            time.sleep(.15)
            if time.monotonic()-start>=timeout:
                p.kill();p.wait();print('TIMEOUT');break
            if log.exists() and log.stat().st_size>120000:
                part=log.read_text(encoding="utf-8",errors="replace")[:123000]
                if part.count("Exception:")>2:
                    p.kill();p.wait();break
    except BaseException:
        p.kill();p.wait();raise
    lines=log.read_text(encoding="utf-8",errors="replace").splitlines() if log.exists() else []
    markers=('CHIME','PROBE','TIMING','CHECK','RESULT','PERF','Exception','Invalid','System.', 'Error','error','PASS','RIG ','ASSESS','ASSERT','WATCH','AUDIT','TRACE','SNAP','SURVEY')
    errs=('exception:','shader error','failed to','not supported','invalid pass','undeclared identifier','compilation failed','out of bounds','material doesn','graphics device lost','not valid','wrong vertex','unityexception','error:','out of range','not set','has no','cannot','warning:')
    warnings=list(dict.fromkeys(l for l in lines if any(err in l.lower() for err in errs)))
    info=[l for l in lines if l.startswith(markers)]
    fatal=p.returncode or not 'PROBE OK' in lines or any('exception:' in l.lower() or 'shader error' in l.lower() for l in warnings)
    print(f'{name} {w}x{h} {time.monotonic()-start:.2f}s {"FAILED" if fatal else "OK"}',flush=True)
    if full or fatal:print('\n'.join(info[:32])[:3700],flush=True)
    else:print('\n'.join(l for l in info if l.startswith(('RESULT','PERF','AUDIT','WATCH','ASSERT','ASSESS','CHECK','PASS','TRACE','SURVEY')))[:1560],flush=True)
    if warnings:print('Warnings:',('\n'.join(warnings))[:900],flush=True)
    if fatal:raise RuntimeError('Test '+str(name)+' failed, code '+str(p.returncode))
    return info
if __name__=='__main__':
    args=sys.argv[1:];w,h=(map(int,args.pop(1).split('x')) if len(args)>1 and args[1][0].isdigit() else (1920,1080))
    run(args[0],' '.join(args[1:]),w,h,full=True,timeout=300)

