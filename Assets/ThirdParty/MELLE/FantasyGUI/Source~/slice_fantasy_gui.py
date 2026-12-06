"""Cuts MELLE's "Fantasy GUI" sheets (CC0, https://opengameart.org/content/fantasy-gui-0) into single sprites.

Run from the repo root:  python -I Assets/ThirdParty/MELLE/FantasyGUI/Source~/slice_fantasy_gui.py
Writes PNGs to Assets/ThirdParty/MELLE/FantasyGUI/. Rectangles are the alpha islands of the sheets (shadow included),
found once with a flood fill; big pieces are halved so a 9-sliced rim stays a sensible size at 1920x1080.
"""
import os
import sys

from PIL import Image, ImageEnhance

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.dirname(HERE)

# name: (sheet, (left, top, right, bottom), scale)
PIECES = {
    "panel": ("GUI 2.png", (18, 25, 1334, 1019), 0.5),
    "button_green": ("GUI 1.png", (8, 18, 364, 130), 0.5),
    "button_green_hi": ("GUI 1.png", (378, 18, 734, 130), 0.5),
    "button_purple": ("GUI 1.png", (8, 158, 364, 270), 0.5),
    "button_purple_hi": ("GUI 1.png", (378, 158, 734, 270), 0.5),
    "button_red": ("GUI 1.png", (8, 298, 364, 410), 0.5),
    "button_red_hi": ("GUI 1.png", (378, 298, 734, 410), 0.5),
    "button_gold": ("GUI 1.png", (8, 438, 364, 550), 0.5),
    "button_gold_hi": ("GUI 1.png", (378, 438, 734, 550), 0.5),
    "title_bar": ("GUI 1.png", (972, 32, 1441, 107), 0.5),
    "ribbon": ("GUI 1.png", (918, 151, 1504, 276), 0.5),
    "parchment": ("GUI 1.png", (952, 433, 1475, 835), 0.5),
    "slider_track": ("GUI 1.png", (388, 583, 845, 625), 0.5),
    "slider_handle": ("GUI 1.png", (869, 574, 892, 627), 0.75),
    "check_empty": ("GUI 1.png", (756, 178, 824, 248), 0.75),
    "check_on": ("GUI 1.png", (841, 178, 909, 248), 0.75),
    "star": ("GUI 1.png", (1002, 282, 1116, 393), 0.75),
    "orb_empty": ("GUI 1.png", (768, 10, 893, 139), 0.75),
    "orb_heart": ("GUI 1.png", (768, 288, 893, 417), 0.75),
    "orb_mana": ("GUI 1.png", (768, 430, 902, 559), 0.75),
}


def main():
    sheets = {}
    for name, (sheet, box, scale) in PIECES.items():
        if sheet not in sheets:
            sheets[sheet] = Image.open(os.path.join(HERE, sheet)).convert("RGBA")
        piece = sheets[sheet].crop(box)
        if scale != 1:
            piece = piece.resize((round(piece.width * scale), round(piece.height * scale)), Image.LANCZOS)
        piece.save(os.path.join(OUT, name + ".png"))

    # No grey button in the pack: the disabled face is the purple one, desaturated and darkened.
    purple = Image.open(os.path.join(OUT, "button_purple.png"))
    alpha = purple.getchannel("A")
    grey = ImageEnhance.Brightness(ImageEnhance.Color(purple.convert("RGB")).enhance(0.0)).enhance(0.75).convert("RGBA")
    grey.putalpha(alpha)
    grey.save(os.path.join(OUT, "button_grey.png"))
    print(f"{len(PIECES) + 1} sprites written to {OUT}")


if __name__ == "__main__":
    sys.exit(main())
