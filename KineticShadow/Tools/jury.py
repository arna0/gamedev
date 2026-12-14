from reportlab.pdfgen import canvas
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.lib.colors import HexColor as ink
from pathlib import Path
from math import radians, sin, cos, sqrt

base = Path(__file__).resolve().parents[1]
for name, file in [('Body','segoeui'),('Bold','segoeuib'),('Heavy','seguibl')]:
    pdfmetrics.registerFont(TTFont(name, 'C:/Windows/Fonts/'+file+'.ttf'))
c=canvas.Canvas(str(base/'Jury.pdf'),pagesize=(595,842),pageCompression=1)
c.setTitle("Kinetic Shadow | The Furnace crossing")
c.setAuthor("Kinetic Shadow")
dark='#12101B'
lavender='#D5B4FF'
white='#F9F7FF'
grey='#4A4355'
violet='#621BA0'
def text(x,top,s,size=11,color=dark,font="Body",right=555):
    assert x+pdfmetrics.stringWidth(s,font,size)<right+1, s
    c.setFillColor(ink(color))
    c.setFont(font,size)
    c.drawString(x,842-top,s)
def bar(x,y,w,h,color):
    c.setFillColor(ink(color))
    c.rect(x,842-y-h,w,h,stroke=0,fill=1)
def para(y,s,limit=510,size=11):
    words=s.split()
    line=''
    for word in words:
        test=(line+' '+word).strip()
        if pdfmetrics.stringWidth(test,'Body',size)>limit:
            text(40,y,line,size,grey)
            y+=15
            line=word
        else: line=test
    text(40,y,line,size,grey)
    return y
bar(0,0,595,842,'#FAF9FD')
bar(0,0,595,137,dark)
text(40,30,'NIS GameJam    /    Physics as the basis of play',11,lavender,'Bold')
text(38,79,'Kinetic Shadow',43,white,'Heavy')
text(40,108,'Mara has 640 metres to restore five relays before the hospital loses power.',12,white)
c.saveState()
p=c.beginPath()
p.rect(0,842-281,595,144)
c.clipPath(p,stroke=0,fill=0)
c.drawImage(str(base/'Media'/'Furnace-run.jpg'),0,842-392,595,595*540/960)
c.restoreState()
bar(0,281,595,3,'#AE64F1')
text(40,319,'Can the same jump clear both roofs?',22,dark,'Heavy')
para(343,'At 16.5 m/s, a 22° launch clears the first roof. The Furnace bends the same trajectory down sooner. Even if the gap stayed at 16 m, Mara would miss. Change the angle and try again.')
columns=[40,177,278,355,445]
for x,s in zip(columns,['Crossing','Gravity','Angle','Range','Result']):
    text(x,390,s,10,violet,'Bold')
for i,(label,g,a,gap) in enumerate([('Floodline',9.81,22,16),('Furnace',12.26,22,18),('Furnace',12.26,38,18)]):
    vx,vy=16.5*cos(radians(a)),16.5*sin(radians(a))-.01*g
    distance=vx*(vy+sqrt(vy*vy+2*g*.005))/g
    y=416+i*27
    bar(40,y-19,515,.65,'#D5CFDF')
    for n,(x,s) in enumerate(zip(columns,[label,f'{g:.2f} m/s²',f'{a}°',f'{distance:.2f} m',('Clears ' if distance>=gap else 'Misses ')+str(gap)+' m'])):
        text(x,y,s,11,('#156345' if distance>=gap else '#A92047') if n==4 else dark,'Bold' if n in [0,4] else 'Body')
text(40,494,'Predicted range from 5 mm above landing height, using a 0.02 s physics step.',9,grey)
text(40,531,'Build speed before the field',17,dark,'Bold')
para(553,'Hold D to run. Use Left and Right to aim, then Space to launch. The field redirects ½mv² plus unused energy saved from a roll. A slow approach can leave every angle short. Chapter 1 and Practice show the full arc. Later chapters and Full Run reveal only its first quarter.')
text(40,620,'Read the momentum in the close-up',17,dark,'Bold')
para(642,'Compare the two momentum readings. Press F only if Mara’s forward momentum exceeds the opposing value. A weak counter knocks her back. Use S to duck, Space to jump, or G to bank an incoming bolt as a dash when the reserve is empty.')
bar(40,700,515,1,'#D5CFDF')
text(40,727,'Try it in the Windows build',14,violet,'Bold')
para(747,'Start with Practice in Furnace District, then try Reflex Training. In Full Run the first field opens at 55 m and the Furnace link at 218 m. T toggles telemetry. R retries the run-up.')
bar(0,792,595,50,dark)
text(40,822,'Unity 2D     /     Keyboard and mouse     /     KineticShadow.exe',10,lavender,'Bold')
c.showPage()
c.save()
