"""Match the local Wiki's NPC originals to the Mandarin short replies in N0021."""
from pathlib import Path
import json, sys, wave, hashlib, math
import numpy as np
import soundfile as sf
from scipy.signal import resample_poly

wiki=Path(sys.argv[1])
cache=wiki/'wiki-v2/integrations/huiji/parity/npc-archive-1226/cache'
index=json.loads((cache/'voice-index.json').read_text(encoding='utf8'))
lines=json.loads((cache/'allbooks.json').read_text(encoding='utf8'))['N0021']['lines']
matched={}
for row in lines:
    if str(row[6]).startswith('3025601'):
        matched.setdefault(row[6],row[5])
out=Path(__file__).resolve().parents[1]/'assets/Songbao'
out.mkdir(exist_ok=True,parents=True)
files=list((wiki/'NPC资源普查-1.5.300-20261226'/'语音').rglob('3025601*.ogg'))
assert len(matched)==5 and len(files)==15
manifest=['event\tvariant\tfile\togg\tsha256_ogg\tseconds\tsha256_wav']
for event in sorted(matched):
    print(event,matched[event])
    assert index[event][0]=='应答短音'
    for variant,(_,offset,length) in enumerate(index[event][1],1):
        [src]=[p for p in files if p.name.startswith(event+'_') and p.stat().st_size==length]
        key=hashlib.sha256(src.read_bytes()).hexdigest()
        same=list((wiki/'NPC档案-全量版'/'音频').glob('*-'+str(offset)+'.ogg'))
        if same: assert any(x.read_bytes()==src.read_bytes() for x in same)
        x,rate=sf.read(src,always_2d=True)
        x=x.mean(axis=1)
        t=24000
        d=math.gcd(t,rate)
        y=resample_poly(x,t//d,rate//d)
        active=np.where(abs(y)>.008)[0]
        y=y[max(0,active[0]-int(t*.054)):active[-1]+int(t*.105)]
        rms=np.mean(y*y)**.5
        y*=min(.87/max(abs(y)),.128/max(.0001,rms),2.2)
        ramp=np.linspace(0.,1.,120)
        y[:120]*=ramp
        y[-120:]*=ramp[::-1]
        name='Songbao'+event[-1]+str(variant)+'.wav'
        with wave.open(str(out/name),'wb') as w:
            w.setparams((1,2,t,0,'NONE','NONE'))
            w.writeframes(np.round(y*32767).astype('<i2').tobytes())
        print(' ',name,src.name,len(x)/rate,round(len(y)/t,3),bool(same))
        manifest.append('\t'.join([event,str(variant),name,src.name,key,'%.3f'%(len(y)/t),hashlib.sha256((out/name).read_bytes()).hexdigest()]))
assert len(manifest)==16
(out/'credits.tsv').write_text('\n'.join(manifest)+'\n',encoding='utf-8')
