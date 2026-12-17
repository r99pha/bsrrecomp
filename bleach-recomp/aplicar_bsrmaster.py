#!/usr/bin/env python3
"""Applies the BSRMaster patch (character skins and movesets) to the lifted code.

BSRMaster ships its game changes as an RPCS3 patch (bsrmaster/patch.yml): 13 "calloc" code caves.
On RPCS3 each cave is PPC code in memory the emulator allocates, and the instruction at the cave's
address is replaced by a branch into it. The recomp runs no PPC code, so this step does the same at
the source level, after the hand edits (edicoes-recompilado.json):

  * every cave's words go to guest memory at BASE (bsrmaster_caves.cpp writes them at startup:
    the caves read their own tables PC-relative, as on RPCS3);
  * the reachable instructions of each cave are translated with the lifter's own per-instruction
    translator (same C as the rest of the game) and replace the statement of the patched instruction
    in the function that contains it. Exits: back to the next instruction, a goto to an existing
    label of that function, or a call;
  * a cave at a function's first instruction (it wraps the whole function) becomes the function
    itself; the lifted original is kept as bsr_orig_<addr> and called where the cave calls
    <addr> + 4 right after redoing the replaced "stdu r1,-N(r1)".

Each patched statement is found by the lifter's own translation of the original instruction (and of
the ones before it when that text repeats); anything that does not match exactly stops the build.
Without skins installed by BSRMaster the caves change nothing, as on RPCS3.

usage: aplicar_bsrmaster.py <recompiled dir> <patch.yml> <EBOOT.elf> <ps3recomp tools dir>
"""
import re
import struct
import sys
from pathlib import Path

BASE = 0x0CF00000          # free guest memory: above the game image and fonts, below 0x0D000000
ENTRADA = re.compile(r"\s*- \[\s*(\w+)\s*,\s*(0x[0-9a-fA-F]+)\s*,\s*(0x[0-9a-fA-F]+|\d+)\s*\]")
CABECALHO = re.compile(r"^void func_([0-9A-F]{8})\(ppu_context\* ctx\) \{$")
ROTULO = re.compile(r"^loc_[0-9A-F]{8}:$")


def falha(msg):
    raise SystemExit("BSRMaster: " + msg)


def ler_patch(texto):
    """[{'local', 'itens': [(tipo, valor)], 'comentario'}] in patch order, and the patch version."""
    caves, atual, comentario = [], None, ""
    versao = re.search(r"Patch Version:\s*([\w.]+)", texto)
    for linha in texto.splitlines():
        if linha.strip().startswith("#"):
            comentario = linha.strip().lstrip("# ")
            continue
        m = ENTRADA.match(linha)
        if not m:
            continue
        tipo, end, val = m.group(1), int(m.group(2), 16), int(m.group(3), 0)
        if tipo == "calloc":
            atual = {"local": end, "n": val, "itens": [], "comentario": comentario}
            caves.append(atual)
        elif tipo in ("be32", "jump", "jumpl") and end == 0 and atual and len(atual["itens"]) < atual["n"]:
            atual["itens"].append((tipo, val))
        else:
            falha("unsupported patch entry: " + linha.strip())
    for c in caves:
        if len(c["itens"]) != c["n"]:
            falha("cave 0x%x is incomplete" % c["local"])
    if not caves:
        falha("no caves in the patch")
    return caves, (versao.group(1) if versao else "?")


class Elf:
    def __init__(self, dados):
        self.d = dados
        phoff, = struct.unpack_from(">Q", dados, 0x20)
        n, = struct.unpack_from(">H", dados, 0x38)
        self.segs = []
        for i in range(n):
            t, _f, off, va, _pa, fs = struct.unpack_from(">IIQQQQ", dados, phoff + i * 0x38)
            if t == 1 and fs:
                self.segs.append((va, off, fs))

    def u32(self, a):
        for va, off, fs in self.segs:
            if va <= a < va + fs:
                return struct.unpack_from(">I", self.d, off + a - va)[0]
        falha("address 0x%x is not in the EBOOT" % a)


def ler_funcoes(pasta):
    """{start: (file, header line index)} of every lifted func_X, plus each file's lines."""
    arquivos, funcs = {}, {}
    for f in sorted(pasta.glob("ppu_recomp_*.cpp")):
        linhas = f.read_text(encoding="utf-8").split("\n")
        arquivos[f] = linhas
        for i, l in enumerate(linhas):
            m = CABECALHO.match(l)
            if m:
                funcs[int(m.group(1), 16)] = (f, i)
    return arquivos, funcs


def corpo(linhas, i):
    """(first, last) line index of the body of the function whose header is line i."""
    j = i + 1
    while linhas[j] != "}":
        j += 1
    return i + 1, j


class Tradutor:
    def __init__(self, tools):
        sys.path.insert(0, str(tools))
        from ppu_disasm import decode
        from ppu_lifter import LiftedFunction, PPULifter
        self.decode, self.LF, self.lifter = decode, LiftedFunction, PPULifter()

    def linha(self, palavra, end, inicio, fim):
        f = self.LF(name="bsr", start_addr=inicio, end_addr=fim)
        c = self.lifter._translate(self.decode(palavra, end), f)
        if not c or (c.startswith("/*") and c != "/* nop */;") or "unimpl" in c.lower() or "TODO" in c:
            falha("cannot translate 0x%08x at 0x%x: %r" % (palavra, end, c))
        return c


def bc_alvo(w, end):
    """(target, always, link) of a bc word, or None."""
    if w >> 26 != 16:
        return None
    bd = w & 0xFFFC
    if bd & 0x8000:
        bd -= 0x10000
    return (end + bd if not w & 2 else bd & 0xFFFFFFFF), (w >> 21) & 0x14 == 0x14, bool(w & 1)


def alcance(cave, base):
    """Indices of the cave items reachable from its start (the rest are its tables), and the branch
    targets inside it."""
    itens, vistos, alvos, fila = cave["itens"], set(), set(), [0]
    while fila:
        i = fila.pop()
        if i in vistos or not 0 <= i < len(itens):
            if not 0 <= i < len(itens):
                falha("cave 0x%x runs past its end" % cave["local"])
            continue
        vistos.add(i)
        tipo, v = itens[i]
        if tipo == "jump":
            continue
        if tipo == "jumpl":
            fila.append(i + 1)
            continue
        end = base + 4 * i
        if v == 0x4E800020:                              # blr
            continue
        if v >> 26 == 18:                                 # b / bl inside a cave: not produced by BSRMaster
            falha("unexpected I-form branch in cave 0x%x" % cave["local"])
        b = bc_alvo(v, end)
        if b:
            alvo, sempre, link = b
            if link:
                if alvo != end + 4:                       # only the get-PC idiom (bcl 20,31,$+4)
                    falha("unexpected bcl in cave 0x%x" % cave["local"])
                fila.append(i + 1)
                continue
            k = (alvo - base) // 4
            if alvo % 4 or not 0 <= k < len(itens):
                falha("branch out of cave 0x%x" % cave["local"])
            alvos.add(k)
            fila.append(k)
            if not sempre:
                fila.append(i + 1)
            continue
        if v >> 26 == 19:                                 # other bclr/bcctr forms
            falha("unexpected branch 0x%08x in cave 0x%x" % (v, cave["local"]))
        fila.append(i + 1)
    return vistos, alvos


def main():
    if len(sys.argv) != 5:
        raise SystemExit(__doc__)
    pasta, patch, elf_p, tools = (Path(x) for x in sys.argv[1:])
    caves, versao = ler_patch(patch.read_text(encoding="utf-8"))
    elf = Elf(elf_p.read_bytes())
    tr = Tradutor(tools)
    arquivos, funcs = ler_funcoes(pasta)
    inicios = sorted(funcs)

    # layout of the caves in guest memory
    imagem, base = [], BASE
    for c in caves:
        c["base"] = base
        for tipo, v in c["itens"]:
            if tipo == "be32":
                imagem.append(v)
            else:                                         # ba / bla to the game address (documentation)
                imagem.append(0x48000002 | (v & 0x03FFFFFC) | (1 if tipo == "jumpl" else 0))
        base += 4 * len(c["itens"])
        while base % 16:
            imagem.append(0)
            base += 4

    trocas = {}                                           # file -> [(first, last, new lines)]
    novas = {}                                            # file -> [(after line, new function lines)]
    for c in caves:
        S, cb, itens = c["local"], c["base"], c["itens"]
        k = inicios[max(0, __import__("bisect").bisect_right(inicios, S) - 1)]
        arq, h = funcs[k]
        linhas = arquivos[arq]
        ini, fim = corpo(linhas, h)
        prox = inicios[inicios.index(k) + 1] if k != inicios[-1] else 0xFFFFFFFF
        entrada = S == k
        rotulos = {l.strip() for l in linhas[ini:fim] if ROTULO.match(l.strip())}

        alc, alvos = alcance(c, cb)
        out = []
        for i in sorted(alc):
            end = cb + 4 * i
            if i in alvos:
                out.append("loc_%08X:" % end)
            tipo, v = itens[i]
            if tipo == "jump":
                if v == S + 4 and not entrada:
                    out.append("    { bsr_rastro(0x%08X, 0x%08X, ctx); goto bsr_volta_%08X; }" % (S, v, S))
                elif k <= v < prox and "loc_%08X:" % v in rotulos:
                    out.append("    { bsr_rastro(0x%08X, 0x%08X, ctx); goto loc_%08X; }" % (S, v, v))
                else:
                    falha("cave 0x%x jumps to 0x%x, which has no label in func_%08X" % (S, v, k))
            elif tipo == "jumpl":
                if entrada and v == S + 4:
                    # the cave redid the replaced "stdu r1,-N(r1)" and calls the rest of the function:
                    # undo it and call the original whole (its own stdu writes the same back chain)
                    orig = elf.u32(S)
                    if orig >> 16 != 0xF821 or orig & 3 != 1 or i == 0 or itens[i - 1] != ("be32", orig):
                        falha("cave 0x%x: call of 0x%x without the original prologue" % (S, v))
                    n = 0x10000 - (orig & 0xFFFC)
                    out.append("    ctx->gpr[1] += 0x%X;  /* the original's own stdu redoes it */" % n)
                    out.append("    ctx->lr = 0x%08X; bsr_orig_%08X(ctx); DRAIN_TRAMPOLINE(ctx);" % (end + 4, S))
                elif v in funcs:
                    out.append("    ctx->lr = 0x%08X; func_%08X(ctx); DRAIN_TRAMPOLINE(ctx);" % (end + 4, v))
                else:
                    falha("cave 0x%x calls 0x%x, which is not a lifted function" % (S, v))
            else:
                out.append("    " + tr.linha(v, end, cb, cb + 4 * len(itens)))
        titulo = "/* BSRMaster: %s */" % c["comentario"].replace("*/", "* /")

        if entrada:
            if linhas[ini - 1] != "void func_%08X(ppu_context* ctx) {" % S:
                falha("func_%08X not found" % S)
            trocas.setdefault(arq, []).append(
                (ini - 1, ini - 1, ["static void bsr_orig_%08X(ppu_context* ctx) {" % S]))
            novas.setdefault(arq, []).append(
                (fim, [titulo, "void func_%08X(ppu_context* ctx) {" % S,
                       "    bsr_rastro(0x%08X, 0, ctx);" % S]
                 + ["    " + l if not ROTULO.match(l) else l for l in out] + ["}"]))
            continue

        # the statement of the patched instruction in func_k
        esperado = [tr.linha(elf.u32(S - 4 * d), S - 4 * d, k, prox) for d in range(8) if S - 4 * d >= k]
        cods = [(j, linhas[j].strip()) for j in range(ini, fim) if not ROTULO.match(linhas[j].strip())]
        cands = [n for n, (_j, t) in enumerate(cods) if t == esperado[0]]
        d = 1
        while len(cands) > 1 and d < len(esperado):
            cands = [n for n in cands if n - d >= 0 and cods[n - d][1] == esperado[d]]
            d += 1
        if len(cands) != 1:
            falha("patched instruction 0x%x not found exactly once in func_%08X (%d)" % (S, k, len(cands)))
        j = cods[cands[0]][0]
        ind = re.match(r"\s*", linhas[j]).group(0)
        bloco = [ind + "{ " + titulo, ind + "    bsr_rastro(0x%08X, 0, ctx);" % S]
        bloco += [l if ROTULO.match(l) else ind + l for l in out]
        bloco += [ind + "}", "bsr_volta_%08X: ;" % S]
        trocas.setdefault(arq, []).append((j, j, bloco))

    for arq, linhas in arquivos.items():
        if arq not in trocas and arq not in novas:
            continue
        mud = sorted(trocas.get(arq, []) + [(a, a - 1, n) for a, n in novas.get(arq, [])],
                     key=lambda t: t[0], reverse=True)
        inc = linhas.index('#include "ppu_recomp.h"')
        linhas[inc + 1:inc + 1] = ['extern "C" void bsr_rastro(uint32_t, uint32_t, ppu_context*);  /* BSRMaster trace */']
        mud = [(a + 1, b + 1, n) for a, b, n in mud]
        for a, b, n in mud:
            if b < a:                                     # insertion after line a
                linhas[a + 1:a + 1] = n
            else:
                linhas[a:b + 1] = n
        arq.write_text("\n".join(linhas), encoding="utf-8", newline="\n")

    pal = ",\n".join("    " + ", ".join("0x%08Xu" % w for w in imagem[i:i + 8])
                     for i in range(0, len(imagem), 8))
    (pasta / "bsrmaster_caves.cpp").write_text(
        "/* Generated by aplicar_bsrmaster.py: the BSRMaster patch %s caves in guest memory. */\n"
        "#include \"ppu_recomp.h\"\n#include <stdio.h>\n#include <stdlib.h>\n\n"
        "static const uint32_t bsr_imagem[%d] = {\n%s\n};\n\n"
        "/* BSRMASTER_TRACE=1: each cave run (\"in\") and exit (\"->\" address) goes to the log, with the\n"
        "   registers the caves use (the first 20000 lines). */\n"
        "extern \"C\" void bsr_rastro(uint32_t cave, uint32_t destino, ppu_context* ctx)\n{\n"
        "    static int ligado = -1; static unsigned n = 0;\n"
        "    if (ligado < 0) { const char* e = getenv(\"BSRMASTER_TRACE\"); ligado = e && *e && *e != '0'; }\n"
        "    if (!ligado || n >= 20000u) return;\n"
        "    ++n;\n"
        "    fprintf(stderr, \"[bsrmaster] cave %%08X %%s %%08X r3=%%llX r4=%%llX r9=%%llX r10=%%llX r11=%%llX r12=%%llX r28=%%llX r29=%%llX r31=%%llX\\n\",\n"
        "            cave, destino ? \"->\" : \"in\", destino, (unsigned long long)ctx->gpr[3], (unsigned long long)ctx->gpr[4],\n"
        "            (unsigned long long)ctx->gpr[9], (unsigned long long)ctx->gpr[10], (unsigned long long)ctx->gpr[11],\n"
        "            (unsigned long long)ctx->gpr[12], (unsigned long long)ctx->gpr[28], (unsigned long long)ctx->gpr[29],\n"
        "            (unsigned long long)ctx->gpr[31]);\n}\n\n"
        "extern \"C\" void bsr_instalar_caves(void)\n{\n"
        "    for (uint32_t i = 0; i < %du; ++i) vm_write32(0x%08Xu + 4u * i, bsr_imagem[i]);\n"
        "    fprintf(stderr, \"[bsrmaster] patch %s: %d caves at 0x%08X\\n\");\n}\n"
        % (versao, len(imagem), pal, len(imagem), BASE, versao, len(caves), BASE), encoding="utf-8",
        newline="\n")
    print("BSRMaster patch %s: %d caves applied (%d words at 0x%08X)" % (versao, len(caves), len(imagem), BASE))


if __name__ == "__main__":
    main()
