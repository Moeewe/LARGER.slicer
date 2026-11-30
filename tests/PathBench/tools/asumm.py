import sys, json, re, collections
inf=["none","ribs","wave","truss","meander","honey","grid","chamber","solid"]
agg=collections.defaultdict(collections.Counter); bad=[]
for l in open(sys.argv[1]):
    f, j = l.rstrip('\n').split('\t',1)
    try: d=json.loads(j)
    except Exception: agg['ERR']['n']+=1; bad.append((f,j[:200])); continue
    k=dict(re.findall(r'_([a-z]+)(\d+(?:\.\d+)?)',f))
    g=('spiral' if k['sp']=='1' else inf[int(k['i'])]) + ('+bt' if k['bt']!='0' else '') + ('+tp' if k['tp']!='0' else '')
    c=agg[g]; c['n']+=1
    c['cross']+= d['crossings']>0; c['crossings']+=d['crossings']
    c['double']+= d['double_mm']>10; c['double_mm']+=d['double_mm']
    c['close']+= d['too_close_mm']>200
    c['hole']+= d.get('hole_mm2',0)>0
    c['unfilled']+= d.get('unfilled_mm2',0)>0
print(f"{'group':14} {'n':>4} {'cross':>6} {'#x':>6} {'dbl>10':>7} {'dbl_mm':>8} {'close>200':>9} {'hole':>5} {'unfill':>6}")
for g,c in sorted(agg.items()):
    print(f"{g:14} {c['n']:4} {c['cross']:6} {c['crossings']:6} {c['double']:7} {c['double_mm']:8} {c['close']:9} {c['hole']:5} {c['unfilled']:6}")
for b in bad[:5]: print(b)
