import UnityPy,sys,json,math,os,collections,gc
from UnityPy.enums import ClassIDType as C
WANT={'GroundCollider','BorderCollider','LadderCollider','TriggerZoneFightZone','TriggerZoneGoMessageDirection','TriggerZoneBTU','FightZone','PlatformCutters','PlatformCutter','RacingGameMechanic','HuntingGameMechanic','DestructionGameMechanic','LevelSceneStandard','CameraBoundary','CameraBoundaries','BTUCameraBounds','BTUCamera','TriggerZoneCameraBoundary','TriggerZoneInGameDialog','TriggerZoneBTUCameraConfig','TriggerZoneCameraConstraints','WaveSpawner','WaveSpawnerBefore','WaveSpawnerGenerator1','FightWave','PlayerManager','DangerousObject','DecoratorObject','SlopeLine','TriggerZone','TriggerZonePlayer','DeleteObjectZone','WallCollider','MapLooper','ObjectSpawner','TriggerZoneActivate','SpawnableActor','BaseActor','GameSettings','PlayGround','MultiProjectile','StrikableObject','StrikableDecorator','Loot','AutoTriggerObject','Main','PlatformCutArea','PlatformCutAreas','MapClipBlocks','DropShieldReaction','ActorSpawner','HudBosses'}
def qmul(a,b):
    ax,ay,az,aw=a;bx,by,bz,bw=b
    return (aw*bx+ax*bw+ay*bz-az*by, aw*by-ax*bz+ay*bw+az*bx, aw*bz+ax*by-ay*bx+az*bw, aw*bw-ax*bx-ay*by-az*bz)
def qrot(q,v):
    x,y,z,w=q
    ux,uy,uz=x,y,z
    cx,cy,cz=uy*v[2]-uz*v[1],uz*v[0]-ux*v[2],ux*v[1]-uy*v[0]
    c2=(uy*cz-uz*cy,uz*cx-ux*cz,ux*cy-uy*cx)
    return tuple(v[i]+2*(w*(cx,cy,cz)[i]+c2[i]) for i in range(3))
def run(bundle,outdir):
    env=UnityPy.load(bundle)
    b=list(env.files.values())[0]
    names=[k for k in b.files if not k.endswith('.sharedAssets') and not k.endswith('.resS')]
    byname={k.lower():v for k,v in b.files.items()}
    conts={}
    scripts={}
    def script(sf,p):
        fid,pid=p['m_FileID'],p['m_PathID']
        f=sf
        if fid:
            nm=sf.externals[fid-1].name.lower() if hasattr(sf.externals[fid-1],'name') else sf.externals[fid-1].path.split('/')[-1].lower()
            f=byname.get(nm)
            if f is None: return '?ext:'+nm
        k=(id(f),pid)
        if k not in scripts:
            o=f.objects.get(pid)
            scripts[k]=o.read_typetree()['m_ClassName'] if o else '?'
        return scripts[k]
    for nm in names:
        sf=b.files[nm]
        if not hasattr(sf,'objects'): continue
        gos={};trs={};mbs=collections.defaultdict(list);cols={}
        nscr=collections.Counter()
        for pid,o in sf.objects.items():
            t=o.type.name
            if t=='GameObject':
                d=o.read_typetree(); gos[pid]=(d['m_Name'],bool(d['m_IsActive']),d['m_Layer'],[c['component']['m_PathID'] for c in d['m_Component']])
            elif t in('Transform','RectTransform'):
                trs[pid]=(o.read_typetree(),t)
            elif t in('PolygonCollider2D','EdgeCollider2D','BoxCollider2D','CircleCollider2D'):
                d=o.read_typetree(); cols[pid]=(t,d)
        gtr={d['m_GameObject']['m_PathID']:pid for pid,(d,t) in trs.items()}
        wc={}
        def world(tp):
            # (pos, rot, scale) ; rect transforms: anchored in non-canvas -> use localPosition computed
            if tp in wc: return wc[tp]
            d,t=trs[tp]
            lp=d['m_LocalPosition'];lr=d['m_LocalRotation'];ls=d['m_LocalScale']
            p=[lp['x'],lp['y'],lp['z']]
            q=(lr['x'],lr['y'],lr['z'],lr['w']);s=(ls['x'],ls['y'],ls['z'])
            par=d['m_Father']['m_PathID']
            if t=='RectTransform':
                ap=d['m_AnchoredPosition']; 
                pr=trs.get(par)
                if pr and pr[1]=='RectTransform':
                    psz=rsize(par); pv=pr[0]['m_Pivot']; amin=d['m_AnchorMin'];amax=d['m_AnchorMax'];pi=d['m_Pivot']
                    ax=(amin['x']+(amax['x']-amin['x'])*pi['x']-pv['x'])*psz[0]; ay=(amin['y']+(amax['y']-amin['y'])*pi['y']-pv['y'])*psz[1]
                    p=[ax+ap['x'],ay+ap['y'],p[2]]
                else: p=[ap['x'],ap['y'],p[2]]
            if par and par in trs:
                P,Q,S=world(par)
                v=qrot(Q,(p[0]*S[0],p[1]*S[1],p[2]*S[2]))
                r=((P[0]+v[0],P[1]+v[1],P[2]+v[2]),qmul(Q,q),(S[0]*s[0],S[1]*s[1],S[2]*s[2]))
            else: r=(tuple(p),q,s)
            wc[tp]=r; return r
        def rsize(tp):
            d,t=trs[tp]; sd=d['m_SizeDelta']; par=d['m_Father']['m_PathID']
            if par in trs and trs[par][1]=='RectTransform':
                ps=rsize(par); return (ps[0]*(d['m_AnchorMax']['x']-d['m_AnchorMin']['x'])+sd['x'],ps[1]*(d['m_AnchorMax']['y']-d['m_AnchorMin']['y'])+sd['y'])
            return (sd['x'],sd['y'])
        def active(g):
            while True:
                if not gos[g][1]: return False
                par=trs[gtr[g]][0]['m_Father']['m_PathID']
                if not par or par not in trs: return True
                g=trs[par][0]['m_GameObject']['m_PathID']
        def path(g):
            r=[]
            while True:
                r.append(gos[g][0]); par=trs[gtr[g]][0]['m_Father']['m_PathID']
                if not par or par not in trs: return '/'.join(reversed(r))
                g=trs[par][0]['m_GameObject']['m_PathID']
        def tp(g,x,y):
            P,Q,S=world(gtr[g]); v=qrot(Q,(x*S[0],y*S[1],0)); return (round(P[0]+v[0],1),round(P[1]+v[1],1))
        out={'scene':nm,'objs':[]}
        for pid,o in sf.objects.items():
            if o.type.name!='MonoBehaviour': continue
            try: d=o.read_typetree()
            except Exception as e: nscr['ERR']+=1; continue
            cl=script(sf,d['m_Script']); nscr[cl]+=1
            if cl not in WANT: continue
            g=d['m_GameObject']['m_PathID']
            if g not in gos: continue
            P,Q,S=world(gtr[g])
            e={'c':cl,'id':pid,'go':g,'path':path(g),'act':active(g),'en':d['m_Enabled'],'pos':[round(P[0],1),round(P[1],1)],'scale':[round(x,3) for x in S[:2]]}
            for k in('m_GameObject','m_Enabled','m_Script','m_Name'): d.pop(k,None)
            if len(json.dumps(d))<6000: e['d']=d
            t=trs[gtr[g]]
            if t[1]=='RectTransform':
                w,h=rsize(gtr[g]); pv=t[0]['m_Pivot']
                e['rect']=[tp(g,-pv['x']*w,-pv['y']*h),tp(g,(1-pv['x'])*w,(1-pv['y'])*h)]
            for cp in gos[g][3]:
                if cp in cols:
                    ct,cd=cols[cp]; off=cd['m_Offset']
                    if ct=='PolygonCollider2D':
                        e.setdefault('poly',[]).extend([[tp(g,p['x']+off['x'],p['y']+off['y']) for p in pa] for pa in cd['m_Points']['m_Paths']])
                    elif ct=='EdgeCollider2D':
                        e['edge']=[(round(p['x']+off['x']+P[0],1),round(p['y']+off['y']+P[1],1)) for p in cd['m_Points']]; e['edgeEn']=cd['m_Enabled']
                    elif ct=='BoxCollider2D':
                        sz=cd['m_Size']; e['box']=[tp(g,off['x']-sz['x']/2,off['y']-sz['y']/2),tp(g,off['x']+sz['x']/2,off['y']+sz['y']/2)]
            out['objs'].append(e)
        out['scripts']=dict(nscr)
        lv=[e for e in out['objs'] if e['c']=='LevelSceneStandard']
        fn=os.path.join(outdir,os.path.basename(os.path.dirname(bundle))+'_'+nm.split('-')[-1]+'.json')
        json.dump(out,open(fn,'w')); print(fn,len(out['objs']),nscr.most_common(6))
        gc.collect()
    print([k for k in env.container.keys()])
run(sys.argv[1],sys.argv[2])
sys.stdout.flush(); os._exit(0)
