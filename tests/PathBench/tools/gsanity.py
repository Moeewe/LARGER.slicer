import sys, os, re, collections
D=sys.argv[1]; num=re.compile(r'([XYZEF])(-?\d*\.?\d+(?:[eE][-+]?\d+)?)')
tot=collections.Counter(); bad=collections.defaultdict(list)
for f in sorted(os.listdir(D)):
    if not f.endswith('.gcode'): continue
    x=y=z=0.0; f_cur=None; erel=False; maxz=0; nan=False; fz=0; neg=0; zback=0; out=0; moves=0; lastprintz=-1
    for line in open(os.path.join(D,f),errors='ignore'):
        if 'nan' in line.lower() or 'inf' in line.lower().split(';')[0]: nan=True
        s=line.split(';')[0].strip()
        if not s: continue
        w=s.split()[0]
        if w=='M83': erel=True
        if w=='M82': erel=False
        if w not in ('G0','G1'): continue
        m=dict(num.findall(s)); moves+=1
        if 'F' in m:
            f_cur=float(m['F'])
            if f_cur<=0: fz+=1
        x=float(m.get('X',x)); y=float(m.get('Y',y)); z=float(m.get('Z',z))
        e=float(m['E']) if 'E' in m else 0.0
        if erel and e<-1e-9 and w=='G1': neg+=1
        printing = w=='G1' and e>1e-9
        if printing:
            if lastprintz>=0 and z<lastprintz-0.5: zback+=1
            lastprintz=max(lastprintz,z)
            if not (0<=x<=1000 and 0<=y<=1000 and 0<=z<=1000): out+=1
    tot['files']+=1
    for k,v in (('nan',nan),('F0',fz),('negE',neg),('zback',zback),('outside',out)):
        if v: tot[k]+=1; bad[k].append(f"{f}({v})")
    if f_cur is None: tot['noF']+=1; bad['noF'].append(f)
print(dict(tot))
for k,v in bad.items(): print(k, len(v), v[:5])
