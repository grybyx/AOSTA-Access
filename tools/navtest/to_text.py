# Converts the extracted level JSON files into the simple text the offline navigation test reads.
import json,glob,sys,os
src,out=sys.argv[1],sys.argv[2]
w=open(out,'w')
def pts(p): return ' '.join('%g,%g'%(a[0],a[1]) for a in p)
for f in sorted(glob.glob(os.path.join(src,'*Level*.json'))):
    j=json.load(open(f)); O=[e for e in j['objs'] if e['act']]
    w.write('LEVEL %s\n'%os.path.basename(f)[:-5])
    for m in O:
        if m['c']=='Main' and 'Asterix' in m['path'].split('/')[-1]: w.write('START %g %g\n'%tuple(m['pos'])); break
    G=[e for e in O if e['c']=='GroundCollider']; gi={}; slices=None; n=0
    for g in G:
        nm=g['path'].split('/')[-1]
        if nm.startswith('Slice'):
            if slices is not None: gi[g['path']]=slices; continue
            slices=n
        gi[g['path']]=n
        P=[p for q in g['poly'] for p in q]
        w.write('G %d %s %g\n'%(n,nm.replace(' ','_'),sum(p[1] for p in P)/len(P)+g['d']['heightOffset']))
        for q in g['poly']: w.write('S %d %s\n'%(n,pts(q)))
        n+=1
    dec={e['path']:e for e in O if e['c']=='DecoratorObject'}
    # several obstacles share one path: match by nearest position
    decs=[e for e in O if e['c']=='DecoratorObject']
    for b in O:
        if b['c']!='BorderCollider' or not b.get('edge'): continue
        if b['d']['simpleBorder'] and 'BoatMast' not in b['path']:
            cx=sum(p[0] for p in b['edge'])/len(b['edge']); cy=sum(p[1] for p in b['edge'])/len(b['edge'])
            c=min(decs,key=lambda e:abs(e['pos'][0]-cx)+abs(e['pos'][1]-cy)) if decs else None
            p=c['pos'] if c else (cx,cy)
            w.write('O %d %g %g %s\n'%(b['d']['sideMode'],p[0],p[1],pts(b['edge'])))
        else:
            g=[k for k in gi if b['path'].startswith(k+'/')]
            w.write('B %d %d %s\n'%(gi[g[0]] if g else -1,b['d']['sideMode'],pts(b['edge'])))
    for l in O:
        if l['c']=='LadderCollider': w.write('L %g %g %g %g\n'%(*l['box'][0],*l['box'][1]))
    for l in O:
        if l['c']=='SlopeLine' and l.get('edge') and l.get('poly'):
            g=[k for k in gi if l['path'].startswith(k+'/')]
            if g: w.write('C %d %s | %s\n'%(gi[g[0]],pts(l['poly'][0]),pts(l['edge'])))
    fz={e['path']:e for e in O if e['c']=='FightZone'}
    for z in O:
        if z['c']=='TriggerZoneFightZone':
            par=fz.get('/'.join(z['path'].split('/')[:-1]))
            w.write('Z %s %d %g %g %g %g %d\n'%(z['path'].split('/')[-2].replace(' ','_'),z['d']['triggerMode'],*z['rect'][0],*z['rect'][1],par['d']['triggerMissionCompleted'] if par else 0))
w.close()
