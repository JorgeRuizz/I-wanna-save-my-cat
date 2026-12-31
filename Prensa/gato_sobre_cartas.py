# -*- coding: utf-8 -*-
"""Gato sobre las cartas. Ejecutar python Prensa/gato_sobre_cartas.py
Requiere Pillow y NumPy. Con --mp4 genera también H.264 con FFmpeg (en PATH o pip install imageio-ffmpeg).
GatoVuelo.png contiene el gato de CatSpriteFactory y 250 cuadros de
CatElectricWings. El tablero conserva su resolución y encuadre originales.
"""
import argparse
import math
import random
from pathlib import Path

import numpy as np
from PIL import GifImagePlugin, Image, ImageDraw, ImageFilter

AQUI = Path(__file__).resolve().parent
FONDO = AQUI.parent / 'Assets' / '48-CARDS.png'
ATLAS = AQUI / 'CartasAnimadas' / 'GatoVuelo.png'
NOMBRE = 'GatoSobreLasCartas'
FPS = 50
SEMILLA = 290626
COLS, FILAS = 8, 6
N = COLS * FILAS
PASO_X, PASO_Y = 86, 121
TOTAL_ALAS = 250
TAU = math.pi * 2
NN = Image.Resampling.NEAREST


def centro(i):
    # El gato se posa en la ilustración, encima del título y la frase.
    return 56 + PASO_X * (i % COLS), 86 + PASO_Y * (i // COLS)


def debajo(x, y):
    # Partición por las calles entre cartas, incluso durante el vuelo.
    fila = max(0, min(FILAS-1, (y-55)//PASO_Y))
    col = max(0, min(COLS-1, (x-13)//PASO_X))
    return fila * COLS + col


def distancia(i, j):
    return math.dist(centro(i), centro(j))


def arista(i, j):
    return (min(i, j), max(i, j))


def rutas():
    """Tres permutaciones sin repetir tramos, ni a la vuelta ni entre rondas.

    Limitar la distancia evita que una diagonal enorme obligue a perder de
    vista al gato. Las aristas de cierre se eligen igual que el resto.
    """
    rng = random.Random(SEMILLA)
    for _ in range(500):
        vistos, orden = set(), []
        for vuelta in range(3):
            libres = set(range(N))
            while libres:
                if not orden:
                    elegido = 19
                else:
                    previo = orden[-1]
                    opciones, pesos = [], []
                    for k in sorted(libres):
                        d = distancia(previo, k)
                        if d < 80 or d > 445 or arista(previo, k) in vistos:
                            continue
                        # Alternar saltos cortos con barridos de varias columnas.
                        peso = 1.0 / (1.0 + (d / 245.0)**2)
                        if len(orden) >= 2:
                            ax, ay = centro(orden[-2])
                            bx, by = centro(previo)
                            cx, cy = centro(k)
                            dot = ((bx-ax)*(cx-bx)+(by-ay)*(cy-by))/(d*distancia(orden[-2],previo))
                            if abs(dot) > 0.96:
                                peso *= 0.42
                        if len(libres) < 18:
                            # Favorecer las esquinas antes de que queden aisladas.
                            vecinos = sum(0 < distancia(k, q) <= 445 and arista(k, q) not in vistos for q in libres)
                            peso *= 1.0 / (1 + vecinos)**2
                        opciones.append(k)
                        pesos.append(peso)
                    if not opciones:
                        break
                    elegido = rng.choices(opciones, weights=pesos)[0]
                    vistos.add(arista(previo, elegido))
                orden.append(elegido)
                libres.remove(elegido)
            if libres:
                break
        if len(orden) == 3*N and 80 <= distancia(orden[-1], orden[0]) <= 445 and arista(orden[-1], orden[0]) not in vistos:
            return orden
    raise RuntimeError('No se pudo construir un recorrido completo')


def trayectoria():
    orden = rutas()
    rng = random.Random(SEMILLA+1)
    puntos, visitas = [], []
    for k, a in enumerate(orden):
        b = orden[(k+1) % len(orden)]
        x, y = centro(a)
        u, v = centro(b)
        d = distancia(a, b)
        dx, dy = (u-x)/d, (v-y)/d
        curva = min(73, d*0.25) * rng.uniform(0.46, 1) * rng.choice((-1, 1))
        if y == v == 86 or y == v == 691:
            curva = abs(curva) * dx * (1 if y == 86 else -1)
        if x == u == 56 or x == u == 658:
            curva = -abs(curva) * dy * (1 if x == 56 else -1)
        giro = rng.uniform(-0.48, 0.48)
        # El margen incluye las dos alas completamente extendidas.
        while True:
            camino = []
            for n in range(101):
                t = n / 100
                arco = math.sin(math.pi*t) * (curva + giro*curva*math.cos(math.pi*t))
                camino.append((x + (u-x)*t - dy*arco, y + (v-y)*t + dx*arco))
            if all(51 <= i <= 663 and 80 <= j <= 709 for i,j in camino):
                break
            curva *= -0.74
        longitud = sum(math.dist(i,j) for i,j in zip(camino, camino[1:]))
        vuelo = int(math.ceil(7 + longitud / 16.75))
        posado = 8
        visitas.append((len(puntos),a,vuelo))
        for n in range(posado):
            puntos.append((x,y,1.0))
        for n in range(vuelo):
            t = (n+1)/(vuelo+1)
            # Entrada y salida suaves, con el mismo ritmo al cerrar el GIF.
            s = t*t*(3-2*t)
            arco = math.sin(math.pi*s) * (curva + giro*curva*math.cos(math.pi*s))
            brillo = max(0, 1 - min(t,1-t)*5)
            puntos.append((x + (u-x)*s - dy*arco, y + (v-y)*s + dx*arco, brillo))
    frames = []
    largo = len(puntos)
    def velocidad(i):
        a,b = puntos[(i-1)%largo], puntos[(i+1)%largo]
        return (b[0]-a[0])*0.5, (b[1]-a[1])*0.5
    fases = []
    for i in range(largo):
        vel = sum(math.hypot(*velocidad(j)) for j in range(i-2,i+3))/5
        fases.append(0.68 + 0.55*min(1.0,vel/12.0))
    # Alinear el ciclo completo, sin cortar el aleteo al pasar del final al inicio.
    tasa = round(sum(fases)/TOTAL_ALAS)*TOTAL_ALAS/sum(fases)
    fase = 0.0
    for i,(x,y,brillo) in enumerate(puntos):
        vx,vy = velocidad(i)
        latido = math.cos(TAU*fase/12.5)
        y += -1.25*latido + 0.85*math.sin(TAU*i/largo*round(largo/47))
        frames.append((round(x),round(y),round(fase)%TOTAL_ALAS,round(-vx*0.56),brillo))
        fase += fases[i]*tasa
    return frames, visitas


def alas_y_gato(atlas):
    hoja = Image.open(atlas).convert('RGBA')
    assert hoja.size == (880, 1824)
    cuerpo = hoja.crop((0,0,24,24)).resize((48,48),NN)
    # Contorno exterior para conservar el oro cuando cruza la zona clara.
    silueta = cuerpo.getchannel('A').filter(ImageFilter.MaxFilter(5))
    gato = Image.new('RGBA',cuerpo.size,(14,8,28,0))
    gato.putalpha(silueta)
    gato.alpha_composite(cuerpo)
    cuerpos = {i:gato.rotate(i,resample=NN,center=(27,22)) for i in range(-14,15)}
    alas = []
    for i in range(TOTAL_ALAS):
        u,v = (i%10)*88, (i//10)*72+24
        a = hoja.crop((u,v,u+88,v+72)).resize((110,90),NN)
        alpha = a.getchannel('A')
        aura = Image.new('RGBA',a.size,(23,84,248,0))
        aura.putalpha(alpha.filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.GaussianBlur(1.5)))
        aura.alpha_composite(a)
        alas.append(aura)
    return cuerpos,alas


def marca(dibujo,x,y,brillo):
    # Cuatro esquinas discretas siempre indican UNA carta al pausar en pleno vuelo.
    # Se iluminan al aterrizar, sin escribir nada sobre el texto de las cartas.
    for sx in (-1,1):
        for sy in (-1,1):
            u,v = x+sx*37,y+29+sy*56
            largo = 6+round(6*brillo)
            linea = [(u-sx*largo,v),(u-sx*4,v),(u,v-sy*4),(u,v-sy*largo)]
            dibujo.line(linea,fill=(19,11,41),width=4)
            dibujo.line(linea,fill=(66,182,248) if brillo < 0.5 else (255,201,72),width=2)
            dibujo.rectangle((u-sx*1-1,v-sy*1-1,u-sx*1+1,v-sy*1+1),fill=(208,255,255))
            if brillo > 0.45:
                dibujo.line((u-3,v,u+3,v),fill=(255,251,184),width=1)
                dibujo.line((u,v-3,u,v+3),fill=(255,251,184),width=1)


def cuadro(fondo, sprites, frames, i):
    x,y,pose,angulo,brillo = frames[i]
    cx,cy = centro(debajo(x,y))
    # Estela breve en coordenadas de mundo. También viene de la última carta
    # en los primeros fotogramas, para que no aparezca un corte en la vuelta.
    rastro = []
    for j in range(1,10):
        a,b = frames[i-j][:2]
        if math.hypot(a-x,b-y) < 17:
            continue
        for signo in (-1,1):
            p = TAU*((i-j)%len(frames))*round(len(frames)/17)/len(frames)
            rastro.append((a+signo*(13+round(4*math.cos(p))),b+round(6*math.sin(p*2+signo))+j,j))
    l = max(0,min([x-56,cx-44]+[a-4 for a,b,j in rastro]))
    r = min(fondo.width,max([x+56,cx+44]+[a+5 for a,b,j in rastro]))
    t = max(0,min([y-46,cy-34]+[b-4 for a,b,j in rastro]))
    h = min(fondo.height,max([y+46,cy+93]+[b+5 for a,b,j in rastro]))
    region = fondo.crop((l,t,r,h))
    lapiz = ImageDraw.Draw(region,'RGBA')
    marca(lapiz,cx-l,cy-t,brillo)
    for a,b,j in rastro:
        a,b = a-l,b-t
        op = 22*(10-j)
        lapiz.rectangle((a-1,b-1,a+1,b+1), (34,147,255,op))
        if j%4 == 1:
            lapiz.line((a-2,b,a+2,b), (112,221,255,op))
            lapiz.line((a,b-2,a,b+2), (112,221,255,op))
        lapiz.point((a,b), (204,255,255,min(255,op+55)))
    cuerpos,alas = sprites
    a = alas[pose]
    g = cuerpos[angulo]
    region.paste(a,(x-l-55,y-t-45),a)
    region.paste(g,(x-l-27,y-t-22),g)
    return (l,t,r,h),region


def paleta(fondo):
    # Una paleta compartida impide que el texto parpadee entre fotogramas.
    extras = ['110b22','ffca41','ffed94','ffd94c','fff8c1','fffef0','cca03e','6b3d39',
              '12112b','1a2154','204493','204dbc','1d60e3','2385fc','2580e7','216de2',
              '259cff','46b5ff','71daff','c4fdff','9eefff','dcffff','58d1ff','b4fbff',
              '4758ad','4c84d2','7290ff','6aa1ff','8bc9ff','a6bdfd','10235b']
    tablas = fondo.quantize(colors=255-len(extras),method=Image.Quantize.MEDIANCUT)
    colores = tablas.getpalette()[:3*(255-len(extras))]
    for valor in extras:
        colores.extend(bytes.fromhex(valor))
    # El índice 255 es transparente en las diferencias entre cuadros.
    colores.extend(colores[:3])
    resultado = Image.new('P',(1,1))
    resultado.putpalette(colores)
    return resultado


def indices(rgb,tabla):
    arr = np.array(rgb.quantize(palette=tabla,dither=Image.Dither.NONE))
    arr[arr==255] = 0
    return arr


def imagen_p(pixeles,tabla):
    imagen = Image.fromarray(pixeles,'P')
    imagen.putpalette(tabla.getpalette())
    return imagen


def componer(fondo,atlas,salida,mp4=False):
    tablero = Image.open(fondo).convert('RGB')
    if tablero.size != (714,818):
        raise ValueError('Se necesita el tablero de 8 x 6 cartas a 714 x 818')
    sprites = alas_y_gato(atlas)
    frames,visitas = trayectoria()
    for k in range(3):
        assert sorted(v[1] for v in visitas[k*N:(k+1)*N]) == list(range(N))
    print('144 visitas, %d cuadros, %.2f s'%(len(frames),len(frames)/FPS),flush=True)
    tabla = paleta(tablero)
    base = indices(tablero,tabla)
    anterior = base.copy()
    antiguo = None
    # Flujo incremental. Sólo codificar la zona cambiada permite trabajar con
    # Python de 32 bits y evita guardar miles de capturas completas en memoria.
    with salida.open('wb') as archivo:
        for i in range(len(frames)):
            rect,region = cuadro(tablero,sprites,frames,i)
            l,t,r,b = rect
            ahora = indices(region,tabla)
            if antiguo is None:
                anterior[t:b,l:r] = ahora
                fotograma = imagen_p(anterior,tabla)
                header,_ = GifImagePlugin.getheader(fotograma,info={'loop':0,'optimize':False})
                archivo.writelines(header)
                archivo.writelines(GifImagePlugin.getdata(fotograma,duration=1000//FPS,disposal=1))
            else:
                x,y,w,h = antiguo
                x0,y0,x1,y1 = min(l,x),min(t,y),max(r,w),max(b,h)
                vieja = anterior[y0:y1,x0:x1]
                pix = base[y0:y1,x0:x1].copy()
                pix[t-y0:b-y0,l-x0:r-x0] = ahora
                delta = np.where(vieja==pix,np.uint8(255),pix)
                vieja[:]=pix
                fotograma = imagen_p(delta,tabla)
                archivo.writelines(GifImagePlugin.getdata(fotograma,offset=(x0,y0),
                                     duration=1000//FPS,disposal=1,transparency=255))
            antiguo = rect
            if i%600 == 0:
                print('Cuadro',i,flush=True)
        archivo.write(b';')
    print(salida,'%.2f MiB'%(salida.stat().st_size/2**20))

    if mp4:
        exportar_mp4(salida)


def exportar_mp4(gif):
    """Duplicar píxeles antes de la compresión para conservar las letras pequeñas."""
    import shutil
    import subprocess
    exe = shutil.which('ffmpeg')
    if not exe:
        import imageio_ffmpeg
        exe = imageio_ffmpeg.get_ffmpeg_exe()
    subprocess.run([exe,'-hide_banner','-loglevel','error','-nostdin','-y','-ignore_loop','1',
                    '-i',str(gif),'-an','-vf','scale=iw*2:ih*2:flags=neighbor,setsar=1',
                    '-c:v','libx264','-threads','4','-preset','veryfast','-crf','14',
                    '-pix_fmt','yuv420p','-movflags','+faststart','-r',str(FPS),
                    str(gif.with_suffix('.mp4'))],check=True)


if __name__ == '__main__':
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('--mp4',action='store_true')
    p.add_argument('--fondo',type=Path,default=FONDO)
    p.add_argument('--atlas',type=Path,default=ATLAS)
    p.add_argument('--salida',type=Path,default=AQUI/(NOMBRE+'.gif'))
    args = p.parse_args()
    componer(args.fondo,args.atlas,args.salida,args.mp4)
