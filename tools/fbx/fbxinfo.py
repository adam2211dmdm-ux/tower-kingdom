import struct, sys, os, json

def read_props(b, off, n):
    props=[]
    for _ in range(n):
        t=chr(b[off]); off+=1
        if t=='Y': v=struct.unpack_from('<h',b,off)[0]; off+=2
        elif t=='C': v=b[off]; off+=1
        elif t=='I': v=struct.unpack_from('<i',b,off)[0]; off+=4
        elif t=='F': v=struct.unpack_from('<f',b,off)[0]; off+=4
        elif t=='D': v=struct.unpack_from('<d',b,off)[0]; off+=8
        elif t=='L': v=struct.unpack_from('<q',b,off)[0]; off+=8
        elif t in 'fdlib':
            ln,enc,clen=struct.unpack_from('<III',b,off); off+=12
            raw=b[off:off+clen]
            off+=clen
            if enc==1:
                import zlib; raw=zlib.decompress(raw)
            v=('arr',raw,t)
        elif t in 'SR':
            ln=struct.unpack_from('<I',b,off)[0]; off+=4
            v=('str', b[off:off+ln]); off+=ln
        else:
            raise ValueError('prop type %r at %d'%(t,off-1))
        props.append(v)
    return props, off

def parse(b, off, end, depth, out):
    while off < end:
        if depth==0 and off+4<=len(b) and b[off:off+4]==b'\x00\x00\x00\x00':
            # footer sentinel (u32 zero) possibly; stop
            pass
        if len(b)-off < 13: break
        hdr=struct.unpack_from('<III', b, off)
        endoff, nprops, plen = hdr
        nlen=b[off+12]
        if endoff==0 and nprops==0 and plen==0 and nlen==0: break
        name=b[off+13:off+13+nlen].decode('latin1')
        poff=off+13+nlen
        try: props, poff = read_props(b, poff, nprops)
        except Exception: return
        out.append((name, depth, props))
        child_end=endoff
        if child_end>poff: parse(b, poff, child_end, depth+1, out)
        if endoff<=off: break
        off=endoff

def info(path):
    b=open(path,'rb').read()
    ver=struct.unpack_from('<I',b,23)[0]
    out=[]
    parse(b, 27, len(b), 0, out)
    verts=0; tris=0; mats=0; geoms=0; tex=set()
    for name,d,props in out:
        if name=='Vertices' and props and isinstance(props[0],tuple) and props[0][0]=='arr':
            verts+=len(props[0][1])//(8 if props[0][2]=='d' else 4)//3
        if name=='PolygonVertexIndex' and props and isinstance(props[0],tuple) and props[0][0]=='arr':
            arr=props[0]; raw=arr[1]; fmt=arr[2]
            code={'i':'i','l':'q'}.get(fmt,'i')
            n=len(raw)//(8 if code=='q' else 4)
            data=struct.unpack_from('<%d%s'%(n,code), raw, 0)
            tris+=sum(1 for v in data if v<0)
        if name=='Geometry': geoms+=1
        if name=='Material': mats+=1
        if name in ('RelativeFilename','FileName'):
            for p in props:
                if isinstance(p,tuple) and p[0]=='str':
                    s=p[1].decode('latin1','ignore')
                    if s.lower().endswith(('.png','.jpg','.jpeg','.tga','.tif','.bmp')): tex.add(os.path.basename(s))
    return dict(file=os.path.basename(path), version=ver, verts=verts, tris=tris, geoms=geoms, materials=mats, textures=sorted(tex))

if __name__=='__main__':
    for p in sys.argv[1:]:
        try: print(json.dumps(info(p)))
        except Exception as e: print(json.dumps(dict(file=os.path.basename(p), error=str(e))))
