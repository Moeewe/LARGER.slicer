import sys
def res(p):
    r={}
    for l in open(p):
        if l.startswith('case'): continue
        x=l.rstrip('\n').split('\t'); r[x[0]]=x
    return r
a,b=res(sys.argv[1]),res(sys.argv[2])
def num(x,i):
    try: return float(x[i])
    except: return None
tot={'travel':[0,0],'close':[0,0],'double':[0,0],'unsup':[0,0],'nopath':[0,0]}
worse=[]; better=[]
for c in sorted(a):
    if c not in b: continue
    x,y=a[c],b[c]
    if x[2]=='-' or y[2]=='-':
        tot['nopath'][0]+= x[2]=='-'; tot['nopath'][1]+= y[2]=='-'
        if (x[2]=='-')!=(y[2]=='-'): worse.append((c,'path appeared/vanished',x[2],y[2]))
        continue
    for k,i in (('travel',5),('close',7),('double',8),('unsup',9)):
        tot[k][0]+=num(x,i); tot[k][1]+=num(y,i)
    dt=num(y,5)-num(x,5); dc=num(y,7)-num(x,7); dd=num(y,8)-num(x,8); du=num(y,9)-num(x,9)
    if dt>2 or dd>10 or dc>100 or du>20: worse.append((c,f'travel {x[5]}>{y[5]} close {x[7]}>{y[7]} double {x[8]}>{y[8]} unsup {x[9]}>{y[9]}'))
    if dt<-2 or dc<-100 or dd<-10: better.append(c)
print('totals before > after:'); [print(f'  {k:7} {v[0]:10.0f} > {v[1]:10.0f}') for k,v in tot.items()]
print(len(better),'cases better;',len(worse),'cases worse:')
for w in worse: print(' ',*w)
