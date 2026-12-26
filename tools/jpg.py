"""Turns the pictures of one check into JPEG, to keep the repository small. python tools/jpg.py <prefix>"""
import sys, glob, os
from PIL import Image
for f in glob.glob(sys.argv[1] + '_*.png'): Image.open(f).convert('RGB').save(f[:-4] + '.jpg', quality=90); os.remove(f)
