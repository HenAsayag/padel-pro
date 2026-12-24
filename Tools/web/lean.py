"""Lean copies of the four real players for browser and phone: far fewer and wider hair strips with fewer rings. Everything else is thinned out by Unity (ProjectSetup.Thin).
usage: lean.py <source models dir> <output dir> [stats]"""
import json,struct,sys
from pathlib import Path
import numpy as np
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
CT={5120:'i1',5121:'u1',5122:'<i2',5123:'<u2',5125:'<u4',5126:'<f4'};NC={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4,'MAT4':16}
# share of strips kept, width factor, rings kept per strip
RULE={(1,'Hair'):(.16,2.3,5),(2,'Hair'):(.12,2.7,7),(3,'Hair'):(.15,2.2,14),(4,'Hair'):(.16,2.3,5),(0,'Sides'):(.16,2.2,3),(0,'Beard'):(.16,2.0,3),(0,'Brows'):(.35,1.7,3),(0,'LashHair'):(.5,1.4,3),(0,'Baby'):(.3,1.6,3)}
def run(k,src,dst,stats):
    b=open(src,'rb').read();n=struct.unpack('<I',b[12:16])[0];g=json.loads(b[20:20+n]);B=b[28+n:];A=g['accessors'];V=g['bufferViews'];rep={}
    def get(i):
        a=A[i];c=NC[a['type']]
        if 'sparse' in a:
            z=a['sparse'];x,y=z['indices'],z['values'];f=lambda q,ct,n_:np.frombuffer(B,CT[ct],n_,V[q['bufferView']].get('byteOffset',0)+q.get('byteOffset',0));o=np.zeros((a['count'],c),CT[a['componentType']]);assert 'bufferView' not in a
            o[f(x,x['componentType'],z['count'])]=f(y,a['componentType'],z['count']*c).reshape(-1,c);return o
        v=V[a['bufferView']];assert 'byteStride' not in v and 'sparse' not in a;return np.frombuffer(B,CT[a['componentType']],a['count']*c,v.get('byteOffset',0)+a.get('byteOffset',0)).reshape(-1,c).copy()
    for m in g['meshes']:
        rule=RULE.get((k,m['name']))or RULE.get((0,m['name']))
        if not rule:continue
        keep,wd,rings=rule
        for p in m['primitives']:
            I=get(p['indices']).ravel().astype(np.int64);T=I.reshape(-1,3);N=A[p['attributes']['POSITION']]['count'];e=np.r_[T[:,[0,1]],T[:,[1,2]]]
            nc,lab=connected_components(coo_matrix((np.ones(len(e)),(e[:,0],e[:,1])),(N,N)),False);size=np.bincount(lab)
            if 2*nc!=N-len(T):print('  ',m['name'],'is not made of strips: strips',nc,'points',N,'triangles',len(T));continue
            P=get(p['attributes']['POSITION']);uv=get(p['attributes']['TEXCOORD_0'])
            if stats:print('  ',m['name'],'strips',nc,'rings per strip',np.percentile(size/2,[0,25,50,75,100]),'triangles',len(T));continue
            Nn=np.cross(P[T[:,1]]-P[T[:,0]],P[T[:,2]]-P[T[:,0]]);first=np.zeros(nc,int);first[lab[T[::-1,0]]]=np.arange(len(T))[::-1]
            order=np.lexsort((np.round(uv[:,1],5),lab));start=np.r_[0,np.cumsum(size)];rng=np.random.default_rng(2);use=np.zeros(N,bool);tri=[];ww=[]
            # long strips are more visible than short ones: they are kept a little more often
            reach=np.array([np.linalg.norm(P[order[start[s+1]-1]]-P[order[start[s]]]) for s in range(nc)]);score=rng.random(nc)**(1/np.clip(reach/np.median(reach),.4,2.5));pick=np.argsort(-score)[:int(nc*keep)]
            for s in pick:
                q=order[start[s]:start[s+1]].reshape(-1,2);h=len(q)
                if abs(uv[q[:,0],1]-uv[q[:,1],1]).max()>2e-3:continue
                w=q.copy();w[uv[q[:,0],0]>uv[q[:,1],0]]=w[uv[q[:,0],0]>uv[q[:,1],0]][:,::-1];r=np.unique(np.round(np.linspace(0,h-1,min(rings,h))).astype(int));w=w[r]
                mid=(P[w[:,0]]+P[w[:,1]])/2;d=(P[w[:,0]]-P[w[:,1]]);ww.append(np.linalg.norm(d,axis=1).max());P[w[:,0]]=mid+d/2*wd;P[w[:,1]]=mid-d/2*wd;use[w.ravel()]=True
                t=[]
                for a in range(len(w)-1):t+=[(w[a,0],w[a,1],w[a+1,1]),(w[a,0],w[a+1,1],w[a+1,0])]
                nn=np.cross(P[t[0][1]]-P[t[0][0]],P[t[0][2]]-P[t[0][0]])
                if nn@Nn[first[s]]<0:t=[(x,z,y) for x,y,z in t]
                tri+=t
            new=np.cumsum(use)-1;T2=new[np.array(tri)]
            for name,i in list(p['attributes'].items())+[(None,j) for t in p.get('targets',[]) for j in t.values()]:
                a=A[i]
                if 'bufferView' not in a and 'sparse' not in a:a['count']=int(use.sum());continue
                d=(P if name=='POSITION' else get(i))[use];rep[i]=d.astype(CT[a['componentType']]);a['count']=len(d)
                if 'min' in a:a['min'],a['max']=d.min(0).tolist(),d.max(0).tolist()
            a=A[p['indices']];rep[p['indices']]=T2.ravel().astype(CT[a['componentType']]);a['count']=T2.size;print('  ',m['name'],'strips',nc,'->',len(pick),'triangles',len(T),'->',len(T2),'width mm %.1f'%(np.median(ww)*wd*1000))
    if stats:return
    for i in rep:
        if 'sparse' in A[i]:del A[i]['sparse'];V.append(dict(buffer=0,byteOffset=0,byteLength=0));A[i]['bufferView']=len(V)-1
    by={}
    for i in rep:v=A[i]['bufferView'];assert v not in by and not A[i].get('byteOffset',0);by[v]=i
    assert all(a.get('bufferView') not in by or by[a['bufferView']]==i for i,a in enumerate(A))
    out=bytearray()
    for q,v in enumerate(V):
        d=rep[by[q]].tobytes() if q in by else B[v.get('byteOffset',0):v.get('byteOffset',0)+v['byteLength']];out+=b'\0'*(-len(out)%4);v['byteOffset']=len(out);v['byteLength']=len(d);out+=d
    out+=b'\0'*(-len(out)%4);g['buffers'][0]['byteLength']=len(out);j=json.dumps(g,separators=(',',':'),ensure_ascii=False).encode();j+=b' '*(-len(j)%4)
    open(dst,'wb').write(struct.pack('<4sII',b'glTF',2,28+len(j)+len(out))+struct.pack('<I4s',len(j),b'JSON')+j+struct.pack('<I4s',len(out),b'BIN\0')+out)
for k in range(1,5):print(k);run(k,Path(sys.argv[1])/f'player{k}.glb',Path(sys.argv[2])/f'player{k}.glb',len(sys.argv)>3)
