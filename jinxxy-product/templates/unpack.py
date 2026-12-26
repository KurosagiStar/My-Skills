import sys,tarfile,os
src,dst=sys.argv[1:3]
d={}
t=tarfile.open(src)
for m in t:
    if m.isfile():
        g,n=m.name.replace('./','').split('/')[-2:]; d.setdefault(g,{})[n]=t.extractfile(m).read()
for g,f in d.items():
    p=f['pathname'].decode().split('\n')[0]
    assert '..' not in p and p.startswith('Assets')
    o=os.path.join(dst,p)
    if 'asset' in f:
        os.makedirs(os.path.dirname(o),exist_ok=True); open(o,'wb').write(f['asset'])
    else: os.makedirs(o,exist_ok=True)
    if 'asset.meta' in f: open(o+'.meta','wb').write(f['asset.meta'])
    print(p)
