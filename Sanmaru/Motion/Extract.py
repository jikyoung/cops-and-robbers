import numpy as np,struct,json
buf=open('Motion/MeshyActions.glb','rb').read()
size=struct.unpack_from('<I',buf,12)[0]
g=json.loads(buf[20:20+size])
data=memoryview(buf)[28+size:]
nodes=g['nodes']
def get(k):
 a=g['accessors'][k]; v=g['bufferViews'][a['bufferView']]
 n={'SCALAR':1,'VEC3':3,'VEC4':4,'MAT4':16}[a['type']]
 return np.frombuffer(data,dtype='<f4',count=a['count']*n,offset=v.get('byteOffset',0)+a.get('byteOffset',0)).reshape(-1,n)

# Y-up, right hand to Unity by reflecting X after evaluating the GLB armature.
def qmul(a,b):
 v=a[...,0:3];u=b[...,0:3];s=a[...,3:4];t=b[...,3:4]
 return np.concatenate((v*t+u*s+np.cross(v,u),s*t-(v*u).sum(-1,keepdims=True)),axis=-1)
def rot(q,v):
 return v+2*np.cross(q[...,:3],np.cross(q[...,:3],v)+q[...,3:]*v)
names=[n['name'] for n in nodes[:65]]
parent={k:j for j,n in enumerate(nodes) for k in n.get('children',[])}
def bake(ai):
 a=g['animations'][ai];m=len(get(a['samplers'][0]['input']))
 pos=np.zeros((m,65,3));qq=np.zeros((m,65,4));tim=np.arange(m)/30
 for c in a['channels']:
  j,path=c['target']['node'],c['target']['path'];sam=a['samplers'][c['sampler']];t=get(sam['input']).ravel();vv=get(sam['output'])
  if path=='scale':continue
  arr=pos if path=='translation' else qq
  arr[:,j]=np.column_stack([np.interp(tim,t,col) for col in vv.T])
 root=np.array(nodes[66]['rotation'])
 pos[:,64]=rot(root,pos[:,64]);qq[:,64]=qmul(root,qq[:,64])
 pos*=np.array([-1,1,1]);qq*=np.array([1,-1,-1,1])
 qq/=np.linalg.norm(qq,axis=2,keepdims=True)
 world=pos.copy();q=qq.copy()
 for j in range(63,-1,-1):
  p=parent[j];world[:,j]=world[:,p]+rot(q[:,p],pos[:,j])
  q[:,j]=qmul(q[:,p],qq[:,j])
 return world*1.82,pos,qq,q

from pathlib import Path
assert [a['name'] for a in g['animations']]==['slide_light','diagonal_wall_run']
assert len(names)==65
for a in g['animations']:
 for sam in a['samplers']:
  if sam.get('interpolation','LINEAR')!='LINEAR':
   assert sam['interpolation']=='STEP' and np.ptp(get(sam['output']),axis=0).max()<1e-4
dest=Path('UnitySan/Assets/Resources')
dest.mkdir(exist_ok=True)
with (dest/'ChaseMotion.bytes').open('wb') as stream:
 stream.write(struct.pack('<ii',3301,65))
 for n in names:
  x=n.encode('ascii');stream.write(bytes([len(x)])+x)
 for ai in [0,1]:
  world,local,q,absolute=bake(ai)
  assert np.isfinite(q).all()
  stream.write(struct.pack('<i',len(q)))
  for pos,angular in zip(local[:,64],q):
   stream.write(pos.astype('<f4').tobytes())
   stream.write(angular.astype('<f4').tobytes())
  print(g['animations'][ai]['name'],len(q),len(names),'joints')
