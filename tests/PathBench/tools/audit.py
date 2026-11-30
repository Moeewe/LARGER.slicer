import sys, os, subprocess, concurrent.futures as cf
D = sys.argv[1]; out = os.path.join(D, 'audit.txt')
done = set()
if os.path.exists(out):
    for l in open(out): done.add(l.split('\t')[0])
files = sorted(f for f in os.listdir(D) if f.endswith('.gcode') and f not in done)
def bl(f):
    return ('5','2') if '_b5_' in f else ('8','3') if '_b8_' in f else ('3','1')
def run(f):
    b, l = bl(f)
    try:
        r = subprocess.run(['python3','-I',os.environ.get('GCODE_AUDIT', 'gcode_audit.py'),os.path.join(D,f),b,l],capture_output=True,text=True,timeout=900)
        line = (r.stdout.strip().splitlines() or [r.stderr.strip().replace('\n',' ')[-300:]])[-1]
    except Exception as e: line = 'ERR ' + str(e)
    return f, line
with open(out,'a') as fo, cf.ThreadPoolExecutor(6) as ex:
    for f, line in ex.map(run, files):
        fo.write(f + '\t' + line + '\n'); fo.flush()
print(len(files), 'audited')
