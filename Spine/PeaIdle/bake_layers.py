"""Re-render edited SVG layers in place without changing the Spine pivots."""
import base64
from copy import deepcopy
from io import BytesIO
import json
from pathlib import Path
from xml.etree import ElementTree as ET

from PIL import Image
import resvg_py

HERE = Path(__file__).resolve().parent
ET.register_namespace("", "http://www.w3.org/2000/svg")
ET.register_namespace("xlink", "http://www.w3.org/1999/xlink")


def render(root):
    svg = ET.tostring(root, encoding="unicode")
    data = resvg_py.svg_to_bytes(svg_string=svg, skip_system_fonts=True)
    return Image.open(BytesIO(data)).convert("RGBA")


def isolate(root, name):
    """Keep the selected layer's ancestor transforms and shared definitions."""
    part = ET.Element(root.tag, root.attrib)
    part.append(root.find("{*}defs"))

    def visit(source, dest):
        for child in source:
            if child.tag.endswith("}defs"):
                continue
            if child.get("id") == name:
                dest.append(deepcopy(child))
                return True
            branch = ET.Element(child.tag, child.attrib)
            if visit(child, branch):
                dest.append(branch)
                return True
        return False

    if not visit(root, part):
        raise ValueError(f"Missing SVG layer {name}")
    layer = part.find(f".//*[@id='{name}']")
    if name == "spark" or layer.get("data-variant"):
        layer.set("opacity", "1")
    return render(part)


def refresh_preview(regions):
    """Update only the data in the standalone player, leaving its code intact."""
    preview = HERE / "PeaLook.html"
    if not preview.is_file():
        return
    html = preview.read_text(encoding="utf-8")
    start = html.index("\nconst source=") + 1
    end = html.index("\n(async()=>{", start)
    source = (HERE / "PeaIdle.json").read_text(encoding="utf-8")
    if "</script" in source.lower():
        raise ValueError("Unexpected script boundary in Spine data")
    assets = {
        name: base64.b64encode((HERE / "images" / f"{name}.png").read_bytes()).decode("ascii")
        for name in sorted(regions)
    }
    data = json.dumps(assets, separators=(",", ":"))
    preview.write_text(html[:start] + f"const source={source}, assets={data};" + html[end:], encoding="utf-8")


def bake():
    root = ET.parse(HERE / "PeaIdle.svg").getroot()
    skeleton = json.loads((HERE / "PeaIdle.json").read_text(encoding="utf-8"))
    expected = {
        attachment.get("path", key): (attachment["width"], attachment["height"])
        for layer in skeleton["skins"][0]["attachments"].values()
        for key, attachment in layer.items()
    }
    images = {}
    for group in root.findall(".//*[@data-region]"):
        name = group.get("id")
        region = group.get("data-region")
        if not name or not region.replace("-", "").isalnum() or region in images:
            raise ValueError(f"Invalid or duplicate region {region}")
        box = tuple(map(int, group.get("data-crop").split()))
        if (box[2] - box[0], box[3] - box[1]) != expected.get(region):
            raise ValueError(f"Unexpected Spine region or size for {name}")
        layer = isolate(root, name)
        bounds = layer.getbbox()
        if not bounds or any(a < b for a, b in zip(bounds[:2], box[:2])) or any(
            a > b for a, b in zip(bounds[2:], box[2:])
        ):
            raise ValueError(f"{name} no longer fits its Spine region {box}")
        images[region] = layer.crop(box)

    if expected.keys() != images.keys():
        raise ValueError(f"Missing SVG regions: {sorted(expected.keys() - images.keys())}")
    (HERE / "images").mkdir(exist_ok=True)
    for region, image in images.items():
        image.save(HERE / "images" / f"{region}.png", optimize=True)
    render(root).save(HERE / "PeaIdle.png", optimize=True)
    refresh_preview(images)
    print(f"Baked {len(images)} regions and PeaIdle.png")


if __name__ == "__main__":
    bake()
