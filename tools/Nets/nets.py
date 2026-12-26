"""Makes src/shaders/nets.hlsl, the networks of the Anime filter, from the shaders that ArtCNN and Anime4K publish for mpv.

    python nets.py <folder of ArtCNN> <folder of Anime4K>

Both are under the MIT license, see LICENSE. The originals are compute shaders, or need fourteen textures at once, and neither works on a website.
Here each layer is a pixel shader that writes up to four textures. The numbers are the same. Afterwards run tools/Glsl.
"""
import re, sys, pathlib

art, anime4k = map(pathlib.Path, sys.argv[1:3])
out = []

def short(numbers):
    return ', '.join(f'{float(n):.6g}' for n in numbers.split(','))

def shader(name, body, sheets):
    out.append(f'Sheets{sheets} {name}(V v)\n{{\n' + '\n'.join('    ' + line for line in body) + '\n}\n')

SHEETS_A = ['A', 'A1', 'A2', 'A3']
SHEETS_B = ['B', 'B1', 'B2', 'B3']

def artcnn(file, prefix):
    parts = (art / 'GLSL' / file).read_text(encoding='utf-8').split('//!DESC')[1:]
    for n, part in enumerate(parts[:7]):
        bias = re.findall(r'V4 result(\d) = V4\(([^)]*)\)', part)
        weights = re.findall(r'result(\d) \+= (M4|V4)\(([^)]*)\) \* inp_(\d)_(\d)_(\d);', part)
        inputs = 1 + max(int(w[3]) for w in weights)
        assert len(weights) == 9 * inputs * len(bias) and inputs == (1 if n == 0 else 4) and len(bias) == (1 if n == 6 else 4), (file, n)
        body = [f'float4 {", ".join(f"r{r} = float4({short(b)})" for r, b in bias)};', 'float4 t;']
        for i in range(inputs):
            for y in range(3):
                for x in range(3):
                    at = f'v, {x - 1}, {y - 1}'
                    body.append(f't = At({SHEETS_A[i]}, {at});')
                    for r, kind, numbers, wi, wx, wy in weights:
                        if (int(wi), int(wx), int(wy)) != (i, x, y): continue
                        body.append(f'r{r} += t.w * float4({short(numbers)});' if kind == 'V4' else f'r{r} += mul(t, float4x4({short(numbers)}));')
        names = [f'r{r}' for r, _ in bias]
        if 1 <= n + 1 <= 5: assert 'max(result0, V4(0.0))' in part or n == 0, (file, n)
        if 1 <= n <= 4: names = [f'max({r}, 0)' for r in names]
        # The last but one is added to the first where the last one reads both. Here it is added at once.
        if n == 5: names = [f'{r} + At({b}, v, 0, 0)' for r, b in zip(names, SHEETS_B)]
        body += [f'Sheets{len(names)} o;'] + [f'o.S{i} = {r};' for i, r in enumerate(names)] + ['return o;']
        shader(f'{prefix}{n}', body, len(names))

def restore(file, prefix):
    parts = (anime4k / 'glsl' / 'Restore' / file).read_text(encoding='utf-8').split('//!DESC')[1:]
    last = parts[-1]
    # The last layer reads every one before it at the same place. Each of these adds its share on the way instead, in a third texture.
    shares = {int(n): numbers for numbers, n in re.findall(r'mat4\(([^)]*)\) \* g_(\d+);', last)}
    bias = re.search(r'result \+= vec4\(([^)]*)\)', last)[1]
    assert len(shares) == 28 and len(parts) == 17 and 'result + MAIN_tex' in last
    order = lambda g: re.search(rf'#define g_{g} \(max\((-?)\((\w+)_tex', last).groups()
    def share(layer):
        lines = []
        for k in range(4):
            g = (layer - 1) * 4 + k
            assert order(g) == ('-' if k > 1 else '', f'conv2d_{layer}_tf' + ('1' if k % 2 else '')), g
            lines.append(f'sum += mul(max({"-" if k > 1 else ""}At({SHEETS_A[k % 2]}, v, 0, 0), 0), float4x4({short(shares[g])}));')
        return lines
    for n in range(8):
        body = ['float4 r0 = 0, r1 = 0, t;']
        both = [re.findall(r'mat4\(([^)]*)\) \* go_(\d)\(([-\d.]+), ([-\d.]+)\);', p) for p in parts[n * 2:n * 2 + 2]]
        for w in both: assert len(w) == (9 if n == 0 else 36), (n, len(w))
        for i in range(1 if n == 0 else 4):
            for x in range(-1, 2):
                for y in range(-1, 2):
                    body.append(f't = At({SHEETS_A[i % 2]}, v, {x}, {y});' if n == 0 else f't = max({"-" if i > 1 else ""}At({SHEETS_A[i % 2]}, v, {x}, {y}), 0);')
                    for r, w in enumerate(both):
                        body += [f'r{r} += mul(t, float4x4({short(numbers)}));' for numbers, wi, wx, wy in w if (int(wi), float(wx), float(wy)) == (i, x, y)]
        biases = [short(re.search(r'result \+= vec4\(([^)]*)\)', p)[1]) for p in parts[n * 2:n * 2 + 2]]
        body.append('float4 sum = 0;' if n < 2 else 'float4 sum = At(A2, v, 0, 0);')
        if n > 1: body += share(n - 1)
        body += ['Sheets3 o;', f'o.S0 = r0 + float4({biases[0]});', f'o.S1 = r1 + float4({biases[1]});', 'o.S2 = sum;', 'return o;']
        shader(f'{prefix}{n}', body, 3)
    body = ['float4 sum = At(A2, v, 0, 0);'] + share(7) + ['Sheets2 o;', f'o.S0.rgb = saturate(At(B, v, 0, 0).rgb + (sum + float4({short(bias)})).rgb);', 'o.S0.a = Ink(o.S0.rgb);', 'o.S1 = At(B1, v, 0, 0);', 'return o;']
    shader(f'{prefix}8', body, 2)

artcnn('ArtCNN_C4F16_DS.glsl', 'Crisp')
artcnn('ArtCNN_C4F16_DN.glsl', 'Gentle')
restore('Anime4K_Restore_CNN_Soft_VL.glsl', 'Mend')
to = pathlib.Path(__file__).parents[2] / 'src' / 'shaders' / 'nets.hlsl'
to.write_text('// Made by tools/Nets, so change nothing here. The numbers are those of ArtCNN (C4F16 DS and DN), copyright (c) 2024 Joao Chrisostomo,\n'
    '// and of Anime4K (Restore CNN Soft VL), copyright (c) 2019-2021 bloc97. Both are under the MIT license, see LICENSE.\n\n#include "anime.hlsli"\n\n' + '\n'.join(out), encoding='utf-8', newline='\n')
print(len(out), 'shaders,', to.stat().st_size // 1024, 'KB')
