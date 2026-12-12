"""Run in Blender with Art/Brassfall.blend open to verify the Unity exports."""
import math
from pathlib import Path
from struct import Struct

import bpy
from mathutils import Vector


def check_models():
    folder = Path(__file__).resolve().parents[1] / 'Game/Assets/Resources/Meshes'
    originals = {o.name: o.data for o in bpy.context.scene.objects if o.type == 'MESH'}
    files = {p.stem: p for p in folder.glob('*.bytes')}
    if not originals or files.keys() != originals.keys():
        raise ValueError(f'Unpaired meshes {files.keys() ^ originals.keys()}')

    vertex = Struct('<6f4B')
    total = 0
    for name, mesh in originals.items():
        mesh.calc_loop_triangles()
        count = len(mesh.loop_triangles)
        data = files[name].read_bytes()
        if not count or len(data) != 3 * count * vertex.size:
            raise ValueError(f'{name} has an empty or mismatched triangle stream')
        points = []
        for i, v in enumerate(vertex.iter_unpack(data)):
            if not all(map(math.isfinite, v[:6])) or abs(math.hypot(*v[3:6]) - 1) > .002:
                raise ValueError(f'{name} has an invalid position or normal at vertex {i}')
            points.append(Vector(v[:3]))
            if len(points) == 3:
                a, b, c = points
                if not (b - a).cross(c - a).length_squared:
                    raise ValueError(f'{name} has a collapsed triangle at index {i // 3}')
                points.clear()
        total += count
    print(f'Checked {len(files)} models and {total:,} triangles')


if __name__ == '__main__':
    check_models()
