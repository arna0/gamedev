// Night Circuit | 32 bars, 96 BPM. Run with node Tools/score.mjs from KineticShadow.
// Original score. All sounds below come from oscillators or seeded noise.
import { mkdirSync, writeFileSync } from 'node:fs';
import assert from 'node:assert/strict';
const rate = 32000, step = 60 / 96 / 4, frames = rate * step * 16 * 32;
const left = new Float32Array(frames), right = new Float32Array(frames);
const { PI, sin, exp, tanh, min, max, abs } = Math;
const tau = 2 * PI, hz = n => 440 * 2 ** ((n - 69) / 12);
let seed = 71235;
const noise = () => (seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0) / 2147483648 - 1;
const fade = (t, length, attack, release) => min(1,t/attack,(length-t)/release);

// Wrap releases and delay taps back to the head of the loop.
function mix(at, length, gain, pan, voice) {
  const start = Math.round(at * step * rate);
  for (let i = 0; i < length * rate; i++) {
    const sample = gain * voice(i / rate);
    const j = (start + i + frames) % frames;
    left[j] += sample * (1 - pan);
    right[j] += sample * (1 + pan);
  }
}

function kick(at, gain) {
  mix(at, .43, gain, 0, t => {
    const p = tau * (48*t + 1.82*(1-exp(-51*t)) + .57*(1-exp(-261*t)));
    return fade(t,.43,.0007,.05) * (tanh(1.65*sin(p))*exp(-10*t) + .32*noise()*exp(-201*t));
  });
}
function snare(at, gain) {
  for (const [offset,pan,level] of [[0,0,1],[.047,-.3,.48],[.095,.34,.41]]) {
    let last=0, lp=0;
    mix(at+offset,.36,gain*level,pan,t=>{
      const n=noise();
      lp+=.48*(n-lp);
      const crack=n-last;
      last=n;
      const shell=sin(tau*(184*t+.46*(1-exp(-81*t))))+.36*sin(tau*317*t);
      return fade(t,.36,.0006,.07)*((.57*crack+.84*lp)*exp(-16*t)+
        (offset===0 ? .8*shell*exp(-26*t) : 0));
    });
  }
}
function hat(at,gain,open=false) {
  let last=0;
  mix(at,open ? .31 : .11,gain,noise()*.37,t=>{
    const n=noise(), fizz=n-last;
    last=n;
    return (.7*fizz+.23*sin(tau*6423*t)*sin(tau*1951*t))*exp(-(open?14:55)*t)*min(t*2000,1);
  });
}
function bass(at,n,steps,slide=0) {
  const len=steps*step, f=hz(n);
  mix(at,len,.56,0,t=>{
    const tail=max(0,t-len+.12);
    const p=tau*(f*t+(hz(n+slide)-f)*tail*tail/.24);
    const drive=sin(p)+.33*sin(2*p-.2)+.17*sin(3*p+.4);
    return fade(t,len,.018,.037)*(1-.68*exp(-14*t))*tanh(drive*1.63)*exp(-.55*t);
  });
}

// A struck metal key with a short pitch drop and alternating stereo echoes.
function key(at,n,gain,pan) {
  const f=hz(n);
  for (const [delay,level] of [[0,1],[3,.29],[6,.12],[9,.055]]) {
    mix(at+delay,1.14,gain*level,delay%2 ? -pan-.17 : pan,t=>{
      const p=tau*f*t+.063*sin(tau*5*t);
      return fade(t,1.14,.003,.17)*exp(-4.9*t)*(
        sin(p+.91*exp(-12*t)*sin(p*2.012))+.33*sin(p*2.004)+.17*sin(3.47*p)*exp(-13*t));
    });
  }
}

// Detuned reed stack. Short stabs in the verses open into long chords in the break.
function brass(at,notes,length,gain) {
  const len=length*step;
  for(const n of notes) for(const side of [-1,1]) {
    const f=hz(n)*(1+side*.0037);
    mix(at+side*.026,len,gain/notes.length,side*.46,t=>{
      const p=tau*f*(t-.0016*(1-exp(-34*t)))+.072*sin(29*t);
      const bite=exp(-4*t)*.71+.19;
      return fade(t,len,min(.052,len*.14),len*.49)*tanh(1.5*sin(p)+
        bite*(sin(2*p)+.67*sin(3*p)+.4*sin(5*p)+.21*sin(7*p)));
    });
  }
}
function sweep(at,steps) {
  let lp=0,prev=0;
  mix(at,steps*step,.19,0,t=>{
    const x=t/(steps*step);
    lp+=(noise()-lp)*(.04+.78*x*x);
    prev+=.09*(lp-prev);
    return (lp-prev)*x*min(1,(1-x)*22);
  });
}

const chords=[[53,60,65,68],[49,56,60,65],[51,58,63,67],[48,55,61,64]];
const roots=[29,25,27,24];
const groove=[[0,3,7,10,14],[0,6,9,11,15],[0,2,7,10,13],[0,3,6,10,14]];
const call=[[0,72],[1.08,68],[3.08,65],[6,67],[9.08,65],[14,60]];
const answer=[[2,65],[5.08,68],[7.08,72],[10,73],[11.08,72],[14,68]];
const turn=[[0,67],[3.08,64],[7.08,60],[10,61],[13.08,64]];
for(let bar=0;bar<32;bar++){
  const a=bar*16, i=bar%4, section=bar>>3;
  const bridge=bar>=16 && bar<20, drop=bar%8===7, lift=section===3 || (bar>=8 && bar<12);
  const end=drop?12:16;
  const beats=bridge ? [0,10] : groove[(bar+(section===1?2:0))%4].filter(x=>x<end);
  beats.forEach((x,k)=>{
    const len=(beats[k+1]??end)-x;
    kick(a+x,k===0?1:.82);
    const pickup=k===beats.length-1 && i%2 && !drop;
    bass(a+x,roots[i]+(pickup?12:k===2 && i===0?7:0),min(len-.07,bridge?7.7:4.8),pickup?-7:0);
  });
  if(!bridge) snare(a+4.065,.55);
  snare(a+12.055,.59);
  if(i%2 && !bridge) snare(a+9.14,.135);
  if(drop){
    sweep(a+9,7);
    if(bar!==15) [13.5,14,15.08,15.55].forEach((x,j)=>snare(a+x,.105+.048*j));
  }
  for(let x=0;x<end;x+=2){
    if(bridge && x%4===0)continue;
    hat(a+x,.111+noise()*.019,x===6 || (lift && x===14));
    if(!bridge && (lift || x%6===0))hat(a+x+1.105,.055+noise()*.01);
  }
  if(!bridge && i===2)for(const x of [11,11.33,11.66])hat(a+x,.075);
  brass(a,chords[i],bridge?16:lift?5.5:3.4,bridge ? .164 : .195);
  if(!bridge)brass(a+(i%2?9:7),chords[i],2.05,.155);
  if(lift)brass(a+10,chords[i].map(n=>n+12),1.8,.085);
  const riff=i===0?call:i===1?answer:i===2?[[0,70],[3.08,67],[6,63],[10,65],[13.08,67]]:turn;
  for(const [x,n] of riff){
    if(x>=end || (bridge && x>4) || (bar>=4 && bar<8 && x<5))continue;
    key(a+x,n+(bridge?-12:0),bridge ? .122 : .168,.16*noise());
    if(lift && x<4)key(a+x+.02,n+12,.052,-.38);
  }
  if(i===3 && !drop)sweep(a+13,3);
}

// Warm up the DC blocker before frame zero. Saturate transients before peak normalization.
let peak=0,power=0;
for(const ch of [left,right]){
  let dc=0;
  for(let i=-rate;i<frames;i++){
    const v=ch[(i+frames)%frames];
    dc+=.0026*(v-dc);
    if(i<0)continue;
    ch[i]=tanh((v-dc)*1.19);
    peak=max(peak,abs(ch[i]));
    power+=ch[i]**2;
  }
}
const gain=.89/peak;
const out=Buffer.alloc(44+4*frames);
out.write('RIFF');out.writeUInt32LE(out.length-8,4);out.write('WAVEfmt ',8);
out.writeUInt32LE(16,16);out.writeUInt16LE(1,20);out.writeUInt16LE(2,22);
out.writeUInt32LE(rate,24);out.writeUInt32LE(4*rate,28);out.writeUInt16LE(4,32);
out.writeUInt16LE(16,34);out.write('data',36);out.writeUInt32LE(4*frames,40);
for(const [c,ch] of [left,right].entries()){
  // Taper 2 ms of snare noise on either side of the splice.
  for(let i=0;i<64;i++){
    const edge=.5-.5*Math.cos(PI*i/64);
    ch[i]*=edge;
    ch[frames-1-i]*=edge;
  }
  assert(abs(ch[0]-ch[frames-1])*gain<.03,'Loop discontinuity');
  for(let j=0;j<frames;j++)out.writeInt16LE(Math.round(ch[j]*32767*gain),44+j*4+c*2);
}
assert(Number.isFinite(gain) && frames===80*rate);
mkdirSync('Assets/_Project/Resources',{recursive:true});
// Raw WAV bytes keep the WebGL build independent of AAC codec support.
writeFileSync('Assets/_Project/Resources/NightCircuit.bytes',out);
mkdirSync('Builds',{recursive:true});
writeFileSync('Builds/NightCircuit.wav',out);
console.log('Night Circuit',frames/rate,'seconds, peak',20*Math.log10(peak*gain),'dBFS, RMS',10*Math.log10(power*gain**2/(2*frames)),'dBFS');
