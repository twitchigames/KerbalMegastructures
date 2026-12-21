#!/usr/bin/env python3
"""Lists every game call in our DLL that a mod known to work on KSP 1.12 does not also make.

    pip install dnfile
    python3 tools/check_api.py ContractConfigurator.dll

Leftovers should only be standard .NET and Unity members, plus the bare types OrbitPhysicsManager and ScaledSpace.
"""
import sys,dnfile
P={1:'void',2:'bool',3:'char',4:'sbyte',5:'byte',6:'short',7:'ushort',8:'int',9:'uint',10:'long',11:'ulong',12:'float',13:'double',14:'string',0x18:'IntPtr',0x1c:'object'}
def load(path):
    pe=dnfile.dnPE(path); md=pe.net.mdtables
    T={0:md.TypeDef,1:md.TypeRef,2:md.TypeSpec}
    def tname(row,kind):
        if row is None: return '?'
        if kind==2: return dec(bytes(row.Signature.value if hasattr(row.Signature,'value') else row.Signature),[0])
        ns=str(row.TypeNamespace) ; n=str(row.TypeName)
        if kind==1:
            rs=row.ResolutionScope
            if rs and rs.table and rs.table.name=='TypeRef': return tname(rs.row,1)+'/'+n
        return (ns+'.' if ns else '')+n
    def comp(b,p):
        x=b[p[0]]
        if x<0x80: p[0]+=1; return x
        if x<0xC0: v=((x&0x3f)<<8)|b[p[0]+1]; p[0]+=2; return v
        v=((x&0x1f)<<24)|(b[p[0]+1]<<16)|(b[p[0]+2]<<8)|b[p[0]+3]; p[0]+=4; return v
    def dec(b,p):
        e=b[p[0]]; p[0]+=1
        if e in P: return P[e]
        if e in(0x11,0x12):
            c=comp(b,p); k=c&3; return ('vt ' if e==0x11 else '')+tname(T[k].rows[(c>>2)-1],k)
        if e==0x10: return 'ref '+dec(b,p)
        if e==0x0f: return dec(b,p)+'*'
        if e==0x1d: return dec(b,p)+'[]'
        if e==0x13: return '!%d'%comp(b,p)
        if e==0x1e: return '!!%d'%comp(b,p)
        if e==0x15:
            t=dec(b,p); n=comp(b,p); return t+'<'+','.join(dec(b,p) for _ in range(n))+'>'
        if e==0x14:
            t=dec(b,p); r=comp(b,p)
            for _ in range(2):
                for _ in range(comp(b,p)): comp(b,p)
            return t+'[,%d]'%r
        if e in(0x1f,0x20): comp(b,p); return dec(b,p)
        if e==0x45: return dec(b,p)
        return 'x%x'%e
    def sig(b):
        p=[1]
        if b[0]&0xf==6: return ': '+dec(b,p)
        g='`%d'%comp(b,p) if b[0]&0x10 else ''
        n=comp(b,p); r=dec(b,p); a=[dec(b,p) for _ in range(n)]
        return g+'('+', '.join(a)+') -> '+r+('' if b[0]&0x20 else ' static')
    out=set(); types=set()
    def scope(row):
        while True:
            rs=row.ResolutionScope
            if rs.table.name=='TypeRef': row=rs.row
            else: return str(getattr(rs.row,'Name','?'))
    for r in md.TypeRef.rows: types.add((scope(r),tname(r,1)))
    for r in md.MemberRef.rows:
        c=r.Class; k={'TypeDef':0,'TypeRef':1,'TypeSpec':2}.get(c.table.name)
        if k is None: continue
        s=r.Signature; s=bytes(s.value if hasattr(s,'value') else s)
        t=tname(c.row,k)
        out.add((scope(c.row) if k==1 else '-',t+' . '+str(r.Name)+' '+sig(s)))
    return out,types
if __name__=='__main__':
    known,kt=load(sys.argv[1]); mine,mt=load(sys.argv[2] if len(sys.argv)>2 else 'obj/Megastructures.dll')
    odd=sorted(x for x in mine-known if x[0].startswith(('Assembly-CSharp','UnityEngine')))
    print(len(mine),'references,',len(odd),'not seen in the known mod:')
    for a,b in odd: print(' ',a,'|',b)
