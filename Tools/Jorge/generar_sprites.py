# Genera los sprites pixel-art que no venian en los packs (corazones, portal,
# bandera de checkpoint, teclas y paneles de UI) para el Nivel 1 (Superficie).
# Uso: python Tools/Jorge/generar_sprites.py   (desde la raiz del proyecto)
import math
import os
from PIL import Image

RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SALIDA = os.path.join(RAIZ, "Assets", "Sprites", "Jorge", "Generados")
os.makedirs(SALIDA, exist_ok=True)


def hexa(c, a=255):
    c = c.lstrip("#")
    return (int(c[0:2], 16), int(c[2:4], 16), int(c[4:6], 16), a)


# ---------------------------------------------------------------- corazones
CORAZON = [
    "..XXX...XXX..",
    ".XRRRX.XRRRX.",
    "XRRWRRXRRRRRX",
    "XRWRRRRRRRRRX",
    "XRRRRRRRRRRRX",
    "XRRRRRRRRRRRX",
    ".XRRRRRRRRRX.",
    "..XRRRRRRRX..",
    "...XRRRRRX...",
    "....XRRRX....",
    ".....XRX.....",
    "......X......",
]
BORDE = hexa("#2b0f16")
ROJO = hexa("#e43b44")
ROJO_OSCURO = hexa("#a22633")
BRILLO = hexa("#ffd6d6")
VACIO = hexa("#4a3a45")
VACIO_OSCURO = hexa("#3a2c36")


def corazon(modo):
    im = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    ox, oy = 1, 2
    for y, fila in enumerate(CORAZON):
        for x, ch in enumerate(fila):
            if ch == ".":
                continue
            lleno = modo == "lleno" or (modo == "medio" and x <= 6)
            if ch == "X":
                col = BORDE
            elif ch == "W":
                col = BRILLO if lleno else VACIO
            else:
                if lleno:
                    col = ROJO_OSCURO if y >= 7 or x in (1, 11) else ROJO
                else:
                    col = VACIO_OSCURO if y >= 7 else VACIO
            im.putpixel((ox + x, oy + y), col)
    return im


for modo in ("lleno", "medio", "vacio"):
    corazon(modo).save(os.path.join(SALIDA, f"corazon_{modo}.png"))

# ---------------------------------------------------------------- portal
PALETA_PORTAL = [hexa(c) for c in ("#1d0b33", "#3b1a6b", "#6a2bb0", "#9b4dff", "#4fd2ff", "#c8f4ff", "#ffffff")]
FW, FH, NF = 48, 64, 8
hoja = Image.new("RGBA", (FW * NF, FH), (0, 0, 0, 0))
for f in range(NF):
    t = f / NF * 2 * math.pi
    for y in range(FH):
        for x in range(FW):
            dx = (x + 0.5 - FW / 2) / (FW / 2 - 2)
            dy = (y + 0.5 - FH / 2) / (FH / 2 - 2)
            d = math.sqrt(dx * dx + dy * dy)
            if d > 1.0:
                continue
            ang = math.atan2(dy, dx)
            remolino = math.sin(ang * 3 + d * 9 - t * 2)
            if d > 0.78:  # anillo exterior
                v = 0.55 + 0.45 * remolino
                idx = 3 + int(v * 3.99)
                alfa = 255
            else:  # interior
                v = 0.5 + 0.5 * remolino * (1 - d)
                idx = int(v * 3.2)
                alfa = 235
            if d > 0.97:
                idx = 1
            col = PALETA_PORTAL[max(0, min(idx, len(PALETA_PORTAL) - 1))]
            hoja.putpixel((f * FW + x, y), (col[0], col[1], col[2], alfa))
    # chispas
    for k in range(6):
        a = t * 1.5 + k * math.pi / 3
        r = 0.45 + 0.25 * math.sin(t + k)
        px = int(FW / 2 + math.cos(a) * r * (FW / 2 - 4))
        py = int(FH / 2 + math.sin(a) * r * (FH / 2 - 4))
        hoja.putpixel((f * FW + px, py), PALETA_PORTAL[6])
hoja.save(os.path.join(SALIDA, "portal.png"))

# ---------------------------------------------------------------- bandera checkpoint
# 4 cuadros de 16x32: 0-1 apagada (ondeando), 2-3 encendida (ondeando)
bandera = Image.new("RGBA", (64, 32), (0, 0, 0, 0))
MADERA = hexa("#6b4226")
MADERA_C = hexa("#8f5a34")
for f in range(4):
    ox = f * 16
    activa = f >= 2
    tela = hexa("#f7c548") if activa else hexa("#8b8b9a")
    tela_o = hexa("#d1801f") if activa else hexa("#5d5d6b")
    for y in range(3, 32):
        bandera.putpixel((ox + 3, y), MADERA)
        bandera.putpixel((ox + 4, y), MADERA_C)
    bandera.putpixel((ox + 3, 2), hexa("#f7e26b"))
    bandera.putpixel((ox + 4, 2), hexa("#f7e26b"))
    onda = f % 2
    for y in range(4, 12):
        largo = 10 - abs(y - 8) // 2
        for x in range(5, 5 + largo):
            dy = 1 if (onda and x % 4 < 2) or (not onda and x % 4 >= 2) else 0
            yy = y + dy
            if yy < 32:
                bandera.putpixel((ox + x, yy), tela_o if y in (4, 11) or x == 4 + largo else tela)
    for x in range(1, 7):  # base
        bandera.putpixel((ox + x, 31), hexa("#3d2a1c"))
bandera.save(os.path.join(SALIDA, "bandera.png"))

# ---------------------------------------------------------------- UI: pixel, panel y tecla
Image.new("RGBA", (4, 4), (255, 255, 255, 255)).save(os.path.join(SALIDA, "pixel.png"))


def caja(tam, fondo, borde, borde2=None, radio=2):
    im = Image.new("RGBA", (tam, tam), (0, 0, 0, 0))
    for y in range(tam):
        for x in range(tam):
            # esquinas redondeadas
            cx = min(x, tam - 1 - x)
            cy = min(y, tam - 1 - y)
            if cx + cy < radio:
                continue
            if cx == 0 or cy == 0 or cx + cy == radio:
                im.putpixel((x, y), borde)
            elif borde2 and (cx == 1 or cy == 1):
                im.putpixel((x, y), borde2)
            else:
                im.putpixel((x, y), fondo)
    return im


caja(16, hexa("#1a1423", 215), hexa("#f4e4c1"), hexa("#6b5a7a")).save(os.path.join(SALIDA, "panel.png"))
tecla = caja(16, hexa("#e8e0d0"), hexa("#2a2230"))
for x in range(2, 14):  # sombra inferior de la tecla
    tecla.putpixel((x, 13), hexa("#a89f92"))
    tecla.putpixel((x, 14), hexa("#7d756b"))
tecla.save(os.path.join(SALIDA, "tecla.png"))
caja(16, hexa("#2a1f2e", 230), hexa("#120c16"), hexa("#5a4a3a"), radio=1).save(os.path.join(SALIDA, "barra_marco.png"))

print("Sprites generados en", SALIDA)
