import json, sys
def load(p):
    d={}
    try:
        for l in open(p):
            f,j=l.rstrip('\n').split('\t',1)
            try: d[f[:-6]]=json.loads(j)
            except: pass
    except FileNotFoundError: pass
    return d
def res(p):
    r={}
    for l in open(p):
        if l.startswith('case'): continue
        x=l.split('\t'); r[x[0]]=x
    return r
A,B=sys.argv[1],sys.argv[2]
oa,na=load(A+'/audit.txt'),load(B+'/audit.txt'); orr,nr=res(A+'/results.tsv'),res(B+'/results.tsv')
print(f"{'case':50} {'cross':>9} {'double':>11} {'close':>13} {'travel':>9} {'unsup':>9}")
for c in sorted(nr):
    o=oa.get(c,{}); n=na.get(c,{}); ro=orr.get(c); rn=nr[c]
    g=lambda d,k: d.get(k,'?')
    print(f"{c:50} {g(o,'crossings'):>4}>{g(n,'crossings'):<4} {g(o,'double_mm'):>5}>{g(n,'double_mm'):<5} {g(o,'too_close_mm'):>6}>{g(n,'too_close_mm'):<6} {ro[5] if ro else '?':>4}>{rn[5]:<4} {ro[9] if ro else '?':>4}>{rn[9]:<4}")
