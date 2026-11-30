import sys, collections, re
rows=[l.rstrip('\n').split('\t') for l in open(sys.argv[1])][1:]
inf=["none","ribs","wave","truss","meander","honey","grid","chamber","solid"]
def key(n):
    d=dict(re.findall(r'_([a-z]+)(\d+(?:\.\d+)?)',n)); d['shape']=n.split('_')[0]; return d
agg=collections.defaultdict(lambda: collections.Counter())
tot=collections.Counter()
for r in rows:
    if r[2]=='-': continue
    n=r[0]; k=key(n); f=float
    flags={'travel':int(r[5])>0,'cross':int(r[6])>0,'double>10mm':f(r[8])>10,'close>200mm':f(r[7])>200,'broken':int(r[11])>0}
    g=('spiral' if k['sp']=='1' else inf[int(k['i'])]) + ('+bt' if k['bt']!='0' else '') + ('+tp' if k['tp']!='0' else '')
    agg[g]['n']+=1
    for a,b in flags.items():
        if b: agg[g][a]+=1
    agg[g]['crossings']+=int(r[6])
print(f"{'group':18} {'n':>4} {'travel':>7} {'cross':>6} {'#cross':>7} {'dbl':>5} {'close':>6} {'broken':>6}")
for g,c in sorted(agg.items()):
    print(f"{g:18} {c['n']:4} {c['travel']:7} {c['cross']:6} {c['crossings']:7} {c['double>10mm']:5} {c['close>200mm']:6} {c['broken']:6}")
