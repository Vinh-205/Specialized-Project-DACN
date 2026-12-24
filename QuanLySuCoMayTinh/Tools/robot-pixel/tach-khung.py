# Tách GIF robot pixel (ô 6 px, 96x100) thành một tấm PNG nền trong suốt: python tach-khung.py <gif> <png ra>
import sys
import numpy as np
from PIL import Image
g=Image.open(sys.argv[1]); N=[];D=[]
for i in range(g.n_frames):
    g.seek(i); f=np.array(g.convert('RGB')); n=f[::6,::6]; assert (np.repeat(np.repeat(n,6,0),6,1)==f).all(); N.append(n); D.append(g.info['duration'])
nen=N[0][0,0]; bong=np.array([0xc2,0xd5,0xe1]); kin=collections.Counter(); O=[]
for n in N:
    m=(n==nen).all(2); b=(n==bong).all(2); b[:92]=False   # bóng dưới chân, trang đã có vầng sáng riêng
    O.append(np.dstack([n,np.where(m|b,0,255)]).astype('uint8'))
print('hàng bóng',sorted({int(y) for n in N for y in np.argwhere((n==bong).all(2))[:,0]}))
C=11; W=Image.new('RGBA',(96*C,100*((len(O)+C-1)//C)))
for i,o in enumerate(O): W.paste(Image.fromarray(o),(i%C*96,i//C*100))
w=np.array(W); w[w[...,3]==0]=0; mau,ch=np.unique(w.reshape(-1,4),axis=0,return_inverse=True); assert mau[0].sum()==0 and len(mau)<=32
P=Image.fromarray(ch.reshape(w.shape[:2]).astype('uint8'),'P'); P.putpalette(mau[:,:3].tobytes()); P.save(sys.argv[2],optimize=True,transparency=0)
q=np.array(Image.open(sys.argv[2]).convert('RGBA')); w=np.array(W); w[w[...,3]==0]=0; q[q[...,3]==0]=0; print('khớp màu',(q==w).all(),len(N),'khung',[(i,d) for i,d in enumerate(D) if d!=80])
