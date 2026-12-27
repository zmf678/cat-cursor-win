"""Mux the deterministic desktop demo. Requires imageio-ffmpeg and a film frame directory."""
from pathlib import Path
import sys, subprocess, wave, struct, imageio_ffmpeg
from array import array
d=Path(sys.argv[1])
target=Path(sys.argv[2])
assets=Path(__file__).resolve().parents[1]/'assets/Songbao'
fps=30
rate=24000
clips=(d/'voices.tsv').read_text(encoding='utf-8-sig').splitlines()
frames=len(list(d.glob('????.png')))
samples=array('h',[0])*(rate*frames//fps)
print('Frames:',frames,'voices:',clips)
assert frames==330 and len(clips)>=2
active=[]
for item in clips:
    n,key=item.split('\t')
    start=int(n)*rate//fps
    with wave.open(str(assets/(key+'.wav')),'rb') as w:
        assert w.getframerate()==rate
        signal=array('h',w.readframes(w.getnframes()))
    assert start+len(signal)<len(samples)
    assert not any(samples[start:start+len(signal)])
    samples[start:start+len(signal)]=signal
    active.append([start/rate,(start+len(signal))/rate])
print('Windows:',active)
with wave.open(str(d/'demo.wav'),'wb') as w:
    w.setparams((1,2,rate,0,'NONE','NONE'))
    w.writeframes(samples.tobytes())
ff=imageio_ffmpeg.get_ffmpeg_exe()
subprocess.run([ff,'-y','-loglevel','error','-framerate',str(fps),'-i',str(d/'%04d.png'),'-i',str(d/'demo.wav'),'-c:v','libx264','-preset','fast','-crf','16','-pix_fmt','yuv420p','-c:a','aac','-ar','48000','-b:a','160k','-movflags','+faststart',str(target)],check=True)
subprocess.run([ff,'-v','error','-xerror','-i',str(target),'-f','null','-'],check=True)
decoded=subprocess.check_output([ff,'-v','error','-i',str(target),'-map','0:a:0','-ac','1','-ar',str(rate),'-f','s16le','-'])
a=array('h',decoded)
assert abs(len(a)-len(samples))<2000
for begin,end in active:
    signal=a[int(begin*rate):int(end*rate)]
    assert max(signal)>2800 and min(signal)<-2200
print('Audio and video decoded OK')
