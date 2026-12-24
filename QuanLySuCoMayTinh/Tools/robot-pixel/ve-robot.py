# Dựng tấm khung hình của robot pixel: khung gốc trong GIF cộng các động tác vẽ thêm từ chính các phần của robot.
# python ve-robot.py <gif> <png ra>
import sys
import numpy as np
from PIL import Image
RONG,CAO,COT=96,100,11
TOI,TRANG,NHAT,XAM,XANH,DAM,SANG=[tuple(int(h[i:i+2],16) for i in(0,2,4)) for h in('0d2232','ffffff','e3eef5','b7cfde','5a9abf','34739a','9fe3ff')]
MAN=(0x10,0x29,0x3b)
Y,X=np.mgrid[0:CAO,0:RONG]; TAM=47.5
g=Image.open(sys.argv[1]); GOC=[]
for i in range(g.n_frames):
    g.seek(i); a=np.array(g.convert('RGB'))[::6,::6]
    nen=(a==a[0,0]).all(2); bong=(a==(0xc2,0xd5,0xe1)).all(2)&(Y>=92)      # bỏ nền và bóng dưới chân
    GOC.append(np.dstack([a,np.where(nen|bong,0,255)]).astype('uint8'))
la=lambda a,c:(a[...,:3]==c).all(2)&(a[...,3]>0)
trong=lambda:np.zeros((CAO,RONG,4),'uint8')
def doi(a,dx=0,dy=0):
    o=trong(); h,w=CAO,RONG
    o[max(0,dy):h+min(0,dy),max(0,dx):w+min(0,dx)]=a[max(0,-dy):h-max(0,dy),max(0,-dx):w-max(0,dx)]; return o
def de(duoi,*tren):
    o=duoi.copy()
    for t in tren: m=t[...,3]>0; o[m]=t[m]
    return o
def cat(a,m): o=a.copy(); o[~m]=0; return o
dinh=lambda a:int(np.argwhere(a[...,3])[:,0].min())
day=lambda a:int(np.argwhere(la(a,TOI)&(X>=40)&(X<60)&(Y>=70))[:,0].max())
DINH=[dinh(a) for a in GOC]; DAY=[day(a) for a in GOC]
def tach(i):
    a,t=GOC[i],DINH[i]; tay=(X>=72)&(Y>=t+41)
    m=((Y<=t+46)|((Y<=t+48)&(X>=26)&(X<=38)))&~tay
    d=m&(a[...,3]>0); k=d&(Y<t+30)                                        # chỉ giữ khối đầu liền nhau
    while True:
        p=np.pad(k,1); n=d&np.any([p[1+j:CAO+1+j,1+i:RONG+1+i] for j in(-1,0,1) for i in(-1,0,1)],0)
        if (n==k).all(): break
        k=n
    return cat(a,k),cat(a,~k)
def dau(i,dx=0,dy=0): return doi(tach(i)[0],dx,4-DINH[i]+dy)              # đầu, đỉnh ở hàng 4
def than(i):                                                             # thân không tay, đáy ở hàng 86
    a=doi(tach(i)[1],0,86-DAY[i]); vai=(np.hypot(X-28,Y-61)<5.8)|(np.hypot(X-66,Y-61)<5.8)
    a=cat(a,((X>=29)&(X<=66))|vai)
    for y in range(46,51): a[y,41:55]=TOI+(255,)                          # cổ kéo dài lên, che khe khi đầu nhích
    return a

# ── Tay vẽ theo khớp: vai S, khuỷu E, cổ tay W ──
KH=GOC[2]; BAN=KH[49:61,73:84].copy(); CO=KH[84:94,14:24].copy()          # bàn tay và cờ lê lấy từ khung gốc
def lay_ban(b):                                                           # chỉ giữ khối bàn tay
    o=b.copy(); o[11:]=0; return o
BAN=lay_ban(BAN)
def dan(o,s,x,y):
    x,y=round(x),round(y)
    for j in range(s.shape[0]):
        for i in range(s.shape[1]):
            if s[j,i,3] and 0<=y+j<CAO and 0<=x+i<RONG: o[y+j,x+i]=s[j,i]
def doan(p,q):
    d=np.subtract(q,p).astype(float); L=max(1e-6,d@d); t=np.clip(((X-p[0])*d[0]+(Y-p[1])*d[1])/L,0,1)
    return np.hypot(X-p[0]-t*d[0],Y-p[1]-t*d[1]),(X-p[0]-t*d[0])+(Y-p[1]-t*d[1])*.6
def khuc(o,p,q,r):
    k,s=doan(p,q); o[k<=r+1]=TOI+(255,); m=k<=r
    o[m]=TRANG+(255,); o[m&(s>r*.45)]=NHAT+(255,); o[m&(s>r*.95)]=XAM+(255,)
def bi(o,c,r):
    k=np.hypot(X-c[0],Y-c[1]); s=X-c[0]+Y-c[1]; o[k<=r+1]=TOI+(255,); o[k<=r]=XANH+(255,); o[(k<=r)&(s>r*.55)]=DAM+(255,); o[(k<=r)&(s<-r*.9)]=(0xa6,0xd4,0xea,255)
def tay(S,E,W,ban,trai=False):
    o=trong(); khuc(o,S,E,1.9); khuc(o,E,W,3); bi(o,E,3)
    len_=W[1]<=E[1]
    if ban=='ban':
        s=BAN[:,::-1] if trai else BAN; s=s if len_ else s[::-1]; dan(o,s,W[0]-(4.5 if trai else 5.5),W[1]-10 if len_ else W[1]-1)
    elif ban=='co': s=CO if not len_ else CO[::-1]; dan(o,s,W[0]-4.5,W[1]-13 if len_ else W[1]+4)
    elif ban=='nam': bi_t=np.hypot(X-W[0],Y-W[1]); o[bi_t<=4.6]=TOI+(255,); o[bi_t<=3.6]=TRANG+(255,); o[(bi_t<=3.6)&(X-W[0]+Y-W[1]>2.4)]=XAM+(255,)
    return o
ST,SP=(28,61),(66,61)
NGHI=dict(ET=(22,69),WT=(18,79),EP=(75,67),WP=(79,60))
def noi(a,b,k): k=k*k*(3-2*k); return tuple(p+(q-p)*k for p,q in zip(a,b))
def tu_the(dich,k): return {n:noi(NGHI[n],dich.get(n,NGHI[n]),k) for n in NGHI}
def kinh_lup(c,tay_):
    o=trong(); k,_=doan(tay_,c); r=np.hypot(X-c[0],Y-c[1])
    o[k<=1.6]=TOI+(255,); o[k<=.7]=DAM+(255,); o[r<=8.4]=TOI+(255,); o[r<=7.4]=XANH+(255,); o[(r<=7.4)&(X+Y<c[0]+c[1]-4)]=(0xa6,0xd4,0xea,255); o[r<=5.6]=TOI+(255,); o[r<=4.9]=0
    for d in(0,1,2): o[round(c[1])-3+d,round(c[0])-1-d]=TRANG+(255,)
    return o
def mat(h,kieu):                                                          # 'nham': mắt thành một nét, 'heo': mắt hé
    if not kieu: return h
    o=h.copy(); m=(la(o,SANG)|la(o,TRANG))&(Y>=26)&(Y<=39)&(X>=29)&(X<=67)
    m&=la(o,SANG)|np.roll(la(o,SANG),1,1)|np.roll(la(o,SANG),-1,1)
    cot=np.array([m[:,x].sum()>=4 for x in range(RONG)]); m&=cot[None,:]
    if not m.any(): return o
    y=np.argwhere(m)[:,0]; giua=(y.min()+y.max()+1)//2; o[m]=MAN+(255,); giu=(Y==giua) if kieu=='nham' else (Y>=giua-1)&(Y<=giua+1)
    o[np.repeat(m.any(0)[None],CAO,0)&giu]=SANG+(255,); return o
def nghieng(a,n):                                                         # nghiêng người: hàng càng cao lệch càng nhiều
    o=trong()
    for y in range(CAO): d=round(max(0,86-y)/86*n); o[y]=np.roll(a[y],d,0); o[y,:d]=0
    return o

# ── Xoay một vòng: vỏ đầu và thân là hình trụ, tai nghe và tay chạy quanh trục ──
la_xanh=lambda a:np.any([la(a,c) for c in(XANH,DAM,(0xa6,0xd4,0xea),(0x1f,0x4f,0x6e),(0x1c,0x41,0x59))],0)
D0=dau(2)
VO=(np.abs((X-TAM)/24.6)**3.4+np.abs((Y-31)/19.6)**3.4)<=1
def mat_vo():
    o=trong(); o[VO]=TRANG+(255,); o[VO&(Y>=44)]=XAM+(255,); sau=o.copy()
    man=(np.abs((X-TAM)/22.6)**4+np.abs((Y-32)/14.6)**4)<=1; o[man]=TOI+(255,)
    ben=(np.abs((X-TAM)/19)**4+np.abs((Y-32)/12)**4)<=1; o[ben]=D0[ben]
    for y in(24,38): sau[y,36:60]=NHAT+(255,)
    sau[29:34,42:54]=XAM+(255,); sau[30:33,43:53]=NHAT+(255,)
    return o,sau
def vien(o):
    m=o[...,3]>0; p=np.pad(m,1); trongm=p[:-2,1:-1]&p[2:,1:-1]&p[1:-1,:-2]&p[1:-1,2:]; o[m&~trongm]=TOI+(255,); return o
def tru(truoc,sau,th):
    o=trong()
    for y in range(CAO):
        x=np.argwhere(truoc[y,:,3])[:,0]
        if not len(x): continue
        r=max(abs(x.min()-TAM),abs(x.max()-TAM))
        for i in range(int(np.ceil(TAM-r)),int(TAM+r)+1):
            f=np.arcsin(np.clip((i-TAM)/(r+.5),-1,1))-th; tx=round(TAM+(r-1.2)*np.sin(f)); src=truoc if np.cos(f)>=0 else sau
            if 0<=tx<RONG and src[y,tx,3]: o[y,i]=src[y,tx]
            else: o[y,i]=TRANG+(255,)
    return vien(o)
def xoay(k,n):
    th=2*np.pi*k/n; c,s=np.cos(th),np.sin(th); vt,vs=mat_vo()
    T=than(2+k*2); T1=cat(T,(X>=29)&(X<=66)&(Y>=52)&(Y<=86)); vai=(np.hypot(X-28,Y-61)<5.8)|(np.hypot(X-66,Y-61)<5.8)
    for y in range(52,68):                                                # vá chỗ vai che thân
        r=min(18.5,13+(y-52)*.9)
        for x in range(RONG):
            if abs(x-TAM)<=r and (vai[y,x] or not T1[y,x,3]): T1[y,x]=TRANG+(255,)
            elif abs(x-TAM)>r: T1[y,x]=0
    T1[:,:36]=T1[:,:59:-1]                                                # nửa trái bị tay che, lấy đối xứng nửa phải
    m=(Y>=54)&(Y<=72)&la(T1,TOI)&~((X>=36)&(X<=59)&(Y>=57))&np.roll(T1[...,3]>0,1,1)&np.roll(T1[...,3]>0,-1,1); T1[m]=TRANG+(255,)
    S1=T1.copy(); mh=(X>=36)&(X<=59)&(Y>=57)&(Y<=73)&(S1[...,3]>0); S1[mh]=TRANG+(255,); S1[(Y>=60)&(Y<=69)&(X>=41)&(X<=54)&mh]=NHAT+(255,)
    lua=cat(T,Y>86); than_=de(tru(T1,S1,th),lua); co=trong(); co[46:53,41:55]=TOI+(255,)
    lop=[(0,co),(0,than_),(.1,tru(vt,vs,th))]
    q=lambda p,b:(TAM+(p[0]-TAM)*c,p[1])
    for ben,(S,E,W,ban) in enumerate((((28,61),(17,66),(10,73),'co'),((67,61),(78,66),(85,60),'ban'))):
        z=(-s if ben else s); o=tay(q(S,0),q(E,0),q(W,0),ban,not ben); bi(o,q(S,0),4.7); lop.append((z if abs(z)>.05 else -.05,o))
        x=TAM+(27.5 if ben else -27.5)*c; w=4+3.5*abs(s); o=trong(); m=(np.abs((X-x)/(w+1))**4+np.abs((Y-33)/10.6)**4)<=1; t=(np.abs((X-x)/w)**4+np.abs((Y-33)/9.6)**4)<=1
        o[m]=TOI+(255,); o[t]=XANH+(255,); o[t&(X-x>w*.45)]=DAM+(255,); o[t&(X-x<-w*.45)&(Y<30)]=(0xa6,0xd4,0xea,255); lop.append((.2+z if z>=-.05 else z,o))
    e=np.hypot((X-TAM)/max(3.4,31*abs(c)),(Y-26)/22.4); ei=np.hypot((X-TAM)/max(.01,31*abs(c)-5),(Y-26)/17); o=trong()
    b=(e<=1)&~((ei<1)&(31*abs(c)>6))&(Y<27); o[b]=XANH+(255,); o[b&(X-TAM>10*abs(c))]=DAM+(255,); lop.append((.15,vien(o)))
    r=np.sin(th+np.arcsin(-15.5/25)); 
    if np.cos(th+np.arcsin(-15.5/25))>.1: o=cat(D0,(X>=28)&(X<=36)&(Y>=46)); lop.append((2,doi(o,round(25*r+15.5),0)))
    return de(trong(),*[o for _,o in sorted(lop,key=lambda l:l[0])])

RA=list(GOC); MUC={}
def them(ten,ds): MUC[ten]=[len(RA),len(ds)]; RA.extend(ds)
def dong(k,nguon,dich,h,bt='co',bp='ban',truoc=False,lup=None):
    p=tu_the(dich,k); t=than(nguon); a=tay(ST,p['ET'],p['WT'],bt,True); b=tay(SP,p['EP'],p['WP'],bp); vai=cat(t,(np.hypot(X-28,Y-61)<5.8)|(np.hypot(X-66,Y-61)<5.8))
    return de(a,b,t,h) if not truoc else de(t,h,a,b,vai)
# nhìn theo chuột: thân riêng cho 80 khung đầu, đầu quay từ trái sang phải
them('than',[tach(i)[1] for i in range(80)])
def lech(i):
    a=dau(i); m=la(a,SANG)&(Y>=26)&(Y<=36); x=np.argwhere(m)[:,1]; return (x.mean()-47)
L={}
for i in range(2,80):
    a=dau(i); m=la(a,SANG)&(Y>=26)&(Y<=36)
    if m.sum()>=40: L.setdefault(round(lech(i)),i)
print('độ lệch mặt có sẵn',sorted(L.items()))
QUAY=[L[min(L,key=lambda v:abs(v-w))] for w in np.linspace(min(L),max(L),9)]
them('quay',[dau(i) for i in QUAY]); them('chop',[mat(dau(i),'nham') for i in QUAY])
PH=max(L); 
them('xoay',[xoay(k,16) for k in range(16)])
def soi(k,q):
    dx,dy=[(0,0),(1,-2),(0,-4),(-2,-1),(0,2)][q]; p=dict(EP=(75,66),WP=(78+dx/2,73+dy)); im=dong(k,2+q*4,p,mat(dau(L[PH],round(2*k),round(2*k)),'heo' if k>.5 else ''),bp='nam' if k>.4 else 'ban')
    im=nghieng(im,3*k)
    if k>.6: w=tu_the(p,k)['WP']; im=de(im,kinh_lup((86+dx,63+dy),(w[0]+1,w[1])),); im=de(im,nghieng(cat(tay(SP,p['EP'],w,'nam'),np.hypot(X-w[0],Y-w[1])<4.7),3*k))
    return im
them('soi_vao',[soi(k,0) for k in(.3,.55,.8)]); them('soi',[soi(1,q) for q in range(5)])
def mung(k,j,h): d=(-1,0,1,0)[j%4]; return dong(k,2+j*3,dict(ET=(16,57),WT=(9+d,46),EP=(79,57),WP=(87-d,46)),h)
them('mung_vao',[mung(k,0,dau(102)) for k in(.35,.7)]); them('mung',[mung(1,j,dau(102+j*4)) for j in range(4)])
def che(k): return dong(k,2,dict(ET=(20,59),WT=(38,40),EP=(75,59),WP=(56,40)),mat(dau(2,0,round(k)),'nham' if k>.6 else ''),bt='ban' if k>.3 else 'co',truoc=k>.3)
them('che',[che(k) for k in(.3,.55,.8,1)])
print('MUC',MUC,len(RA)); print('DINH',''.join(map(str,DINH[:80]))); 
W=Image.new('RGBA',(RONG*COT,CAO*-(-len(RA)//COT)))
for i,o in enumerate(RA): W.paste(Image.fromarray(o),(i%COT*RONG,i//COT*CAO))
w=np.array(W); w[w[...,3]==0]=0; mau,ch=np.unique(w.reshape(-1,4),axis=0,return_inverse=True); assert mau[0].sum()==0 and len(mau)<=64
P=Image.fromarray(ch.reshape(w.shape[:2]).astype('uint8')); P.putpalette(mau[:,:3].tobytes()); P.save(sys.argv[2],optimize=True,transparency=0)
