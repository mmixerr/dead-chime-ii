from run import run,D
import re,sys
def methods():
    return [method for x in sorted((D.parent/'GameV2'/'Assets'/'Code').glob('*.cs')) for method in re.findall(r'public void Verify(\w+)\(\)',x.read_text(encoding="utf-8-sig"))]
if __name__=='__main__':
    group=sys.argv[1]
    sel=methods() if len(sys.argv)<3 else sys.argv[2:]
    print('Methods:',','.join(sel),flush=True)
    for check in sel:
        n=int(check[-1]) if check[-1].isdigit() else 1
        method=check.rstrip('123')
        if method not in methods():
            print('not ready',check,flush=True)
            continue
        try:
            run(group+check,f'-audit {method} -level {n}',960,540,timeout=67)
        except Exception as e:
            print('AUDIT EXCEPTION',str(e),flush=True)

