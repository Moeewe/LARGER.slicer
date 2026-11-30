"""Icon of the LARGER DXR Viewer: a printed wall seen at an angle, layers blue (bottom) to red (top),
as the viewer draws them. Writes viewer.png (1024), viewer.ico (Windows) and viewer.iconset (Mac)."""
import math, os, subprocess, sys
from PIL import Image, ImageDraw
S = 1024
stops = [(0.16,0.42,0.86),(0.10,0.66,0.64),(0.96,0.66,0.16),(0.86,0.24,0.22)]
def col(t):
    x = min(max(t,0),1)*(len(stops)-1); i = min(int(x), len(stops)-2); f = x-i
    return tuple(int(255*(stops[i][k]*(1-f)+stops[i+1][k]*f)) for k in range(3))
img = Image.new('RGBA', (S,S), (0,0,0,0))
d = ImageDraw.Draw(img)
m = 72
d.rounded_rectangle([m,m,S-m,S-m], radius=190, fill=(249,249,247,255), outline=(210,210,205,255), width=6)
# an S-shaped wall, iso projection
yaw, pitch = -0.65, 0.95
def P(x,y,z):
    u = x*math.cos(yaw)-y*math.sin(yaw); v = z*math.cos(pitch)+(x*math.sin(yaw)+y*math.cos(yaw))*math.sin(pitch)
    return (S/2+u*2.3, S/2+60-v*2.3)
layers = 14
for L in range(layers):
    z = L*10 - 60
    pts = [P(x, 55*math.sin(x/38.0), z) for x in range(-130,131,4)]
    d.line(pts, fill=col(L/(layers-1)), width=16, joint='curve')
img.save('viewer.png')
img.save('viewer.ico', sizes=[(16,16),(24,24),(32,32),(48,48),(64,64),(128,128),(256,256)])
os.makedirs('viewer.iconset', exist_ok=True)
for s in [16,32,128,256,512]:
    img.resize((s,s), Image.LANCZOS).save(f'viewer.iconset/icon_{s}x{s}.png')
    img.resize((2*s,2*s), Image.LANCZOS).save(f'viewer.iconset/icon_{s}x{s}@2x.png')
subprocess.run(['iconutil','-c','icns','viewer.iconset','-o','viewer.icns'], check=True)
print('ok')
