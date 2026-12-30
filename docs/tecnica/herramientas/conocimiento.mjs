// Partes 2 y 3: las explicaciones (conocimiento/) y las notas (notas/). Este archivo solo
// las lee. Resuelve cada referencia contra el código escaneado y anota cuáles usó, para
// saber después qué explicación hay que volver a mirar.

import { readFileSync, readdirSync, existsSync } from 'node:fs';
import { join } from 'node:path';
import { separarUnidades, aHtml, enLinea, lista, esc, resaltar, slug } from './markdown.mjs';
import { grafo, secuencia } from './diagramas.mjs';
import { hash } from './csharp.mjs';

const TIPOS = ['seccion', 'sistema', 'patron', 'flujo', 'nota'];
export const rutaDe = (u) => ({ seccion: `#/${u.id}`, sistema: `#/sistemas/${u.id}`, patron: `#/patrones/${u.id}`, flujo: `#/flujos/${u.id}`, nota: `#/notas/${u.id}` })[u.tipo];
export const rutaTipo = (t) => `#/codigo/${t}`;
export const rutaArchivo = (r) => `#/mapa/${encodeURI(r)}`;

export function cargarUnidades(dirDoc) {
  const salida = [], errores = [];
  const vistos = new Map();
  for (const carpeta of ['conocimiento', 'notas']) {
    const recorrer = (rel) => {
      const d = join(dirDoc, rel);
      if (!existsSync(d)) return;
      for (const e of readdirSync(d, { withFileTypes: true }).sort((a, b) => (a.name < b.name ? -1 : 1))) {
        const r = `${rel}/${e.name}`;
        if (e.isDirectory()) { recorrer(r); continue; }
        if (!e.name.endsWith('.md')) continue;
        const us = separarUnidades(readFileSync(join(dirDoc, r), 'utf8'), r);
        if (!us.length) errores.push(`${r}: no tiene ninguna unidad (falta el bloque --- con id, tipo y titulo)`);
        for (const u of us) {
          const { id, tipo, titulo } = u.meta;
          if (!id || !titulo || !TIPOS.includes(tipo)) { errores.push(`${r}: unidad sin id, titulo o con tipo desconocido (${id ?? '?'}: ${tipo ?? '?'})`); continue; }
          if (vistos.has(id)) { errores.push(`${r}: id repetido "${id}" (ya está en ${vistos.get(id)})`); continue; }
          vistos.set(id, r);
          salida.push({ id, tipo, titulo, orden: Number(u.meta.orden ?? 99), meta: u.meta, cuerpo: u.cuerpo, archivo: r, huella: hash(JSON.stringify(u.meta) + u.cuerpo) });
        }
      }
    };
    recorrer(carpeta);
  }
  salida.sort((a, b) => a.orden - b.orden || (a.titulo < b.titulo ? -1 : 1));
  return { unidades: salida, errores };
}

/** Busca "Tipo", "Tipo.Miembro" o "Externo.Interno.Miembro" en lo escaneado. */
export function resolver(esc_, texto) {
  if (esc_.tipos[texto]) return { tipo: esc_.tipos[texto] };
  const p = texto.lastIndexOf('.');
  if (p > 0) {
    const tipo = esc_.tipos[texto.slice(0, p)];
    const n = texto.slice(p + 1);
    // "Tipo.Tipo" es el constructor.
    const ms = tipo?.miembros.filter((m) => m.nombre === n);
    if (ms?.length) return { tipo, miembro: ms[0], todos: ms };
  }
  return null;
}
export const hashMiembro = (r) => (r.todos.length === 1 ? r.todos[0].hash : hash(r.todos.map((m) => m.hash).join()));

/** Código de un tramo, con la sangría común recortada. */
export function tramo(src, desde, hasta) {
  const L = src.split('\n').slice(desde - 1, hasta);
  const s = Math.min(...L.filter((x) => x.trim()).map((x) => x.match(/^ */)[0].length));
  return L.map((x) => x.slice(s)).join('\n');
}

export function fragmento(ruta, desde, hasta, src, { titulo = '', abierto = true } = {}) {
  const cod = tramo(src, desde, hasta);
  const n = hasta - desde + 1;
  const nums = Array.from({ length: n }, (_, i) => desde + i).join('\n');
  const largo = n > 26;
  return `<div class="frag${largo ? ' largo' : ''}"><div class="frag-c"><span class="frag-t">${titulo ? `<b>${esc(titulo)}</b> ` : ''}<a href="${rutaArchivo(ruta)}">${esc(ruta)}</a><span class="ln">:${desde}-${hasta}</span></span><button type="button" class="copiar" data-copia="codigo">Copiar</button></div><div class="frag-v"><pre class="nums" aria-hidden="true">${nums}</pre><pre class="cod"><code>${resaltar(cod)}</code></pre></div>${largo ? `<button type="button" class="expandir" aria-expanded="false">Ver las ${n} líneas</button>` : ''}</div>`;
}

export function renderizar(unidades, e, autos) {
  const porId = new Map(unidades.map((u) => [u.id, u]));
  const errores = [], avisos = [];
  const citados = new Set(); // miembros con código embebido en su página de clase

  for (const u of unidades) {
    u.refs = {};
    u.menciona = new Set();
    u.pasos = [];
    const fallo = (msg) => { errores.push(`${u.archivo} · ${u.id}: ${msg}`); (u.rotas ??= []).push(msg); };

    const refSimbolo = (t, { vigilar = true } = {}) => {
      const r = resolver(e, t);
      if (!r) { fallo(`"${t}" no existe en el código`); u.refs[`${t.includes('.') ? 'M' : 'E'}:${t}`] = null; return null; }
      u.menciona.add(r.tipo.nombre);
      if (r.miembro) {
        if (vigilar) u.refs[`M:${t}`] = hashMiembro(r);
        if (r.miembro.clase !== 'valor') citados.add(t);
      } else u.refs[`E:${t}`] = '1';
      return r;
    };
    const roto = (t) => `<span class="rota" title="Esta referencia ya no existe en el código">${esc(t)} · referencia rota</span>`;

    const ctx = {
      plegable: u.tipo !== 'nota',
      conCuerpo: ['grafo', 'secuencia'],
      error: fallo,
      ref(c) {
        const [t, texto] = c.split('|').map((x) => x.trim());
        if (t.startsWith('archivo:')) {
          const [ruta, ancla] = t.slice(8).split('#');
          const a = e.archivos[ruta];
          if (!a) { fallo(`el archivo "${ruta}" no existe`); u.refs[`A:${ruta}`] = null; return roto(ruta); }
          let l = '';
          if (ancla) {
            const txt = e.textos[ruta] ?? '';
            const p = txt.indexOf(ancla);
            if (p < 0) { fallo(`"${ancla}" no aparece en ${ruta}`); u.refs[`X:${ruta}#${ancla}`] = null; return roto(`${ruta}#${ancla}`); }
            l = txt.slice(0, p).split('\n').length;
            u.refs[`X:${ruta}#${ancla}`] = hash(txt.slice(txt.lastIndexOf('\n', p) + 1, (txt.indexOf('\n', p) + 1 || txt.length + 1) - 1));
          } else u.refs[`X:${ruta}`] = '1';
          return `<a class="${texto ? 'ref-t' : 'ref'}" href="${rutaArchivo(ruta)}" title="${esc(ruta)}${l ? `:${l}` : ''}">${esc(texto ?? ruta.split('/').pop())}${l && !texto ? `<span class="ln">:${l}</span>` : ''}</a>`;
        }
        const r = refSimbolo(t);
        if (!r) return roto(t);
        const l = (r.miembro ?? r.tipo).linea;
        return `<a class="${texto ? 'ref-t' : 'ref'}" href="${rutaTipo(r.tipo.nombre)}${r.miembro ? `~m-${slug(r.miembro.nombre)}` : ''}" title="${esc(r.tipo.archivo)}:${l}">${texto ? esc(texto) : esc(t).replaceAll('.', '.<wbr>')}${texto ? '' : `<span class="ln">:${l}</span>`}</a>`;
      },
      doc(c) {
        const [t, texto] = c.split('|').map((x) => x.trim());
        const [id, ancla] = t.split('#');
        const d = porId.get(id);
        if (!d) { fallo(`el enlace [[${t}]] no lleva a ninguna explicación`); return roto(t); }
        (u.enlaces ??= []).push([id, ancla]);
        return `<a href="${rutaDe(d)}${ancla ? `~${ancla}` : ''}">${esc(texto ?? d.titulo)}</a>`;
      },
      codigo(c) {
        const r = resolver(e, c);
        if (!r) return `<code>${esc(c)}</code>`;
        u.menciona.add(r.tipo.nombre);
        return `<a class="cod-l" href="${rutaTipo(r.tipo.nombre)}${r.miembro ? `~m-${slug(r.miembro.nombre)}` : ''}"><code>${esc(c)}</code></a>`;
      },
      bloque: (c, leng) => `<div class="frag"><div class="frag-c"><span class="frag-t">${esc(leng || 'texto')}</span><button type="button" class="copiar" data-copia="codigo">Copiar</button></div><div class="frag-v"><pre class="cod"><code>${/^(csharp|json|js)$/.test(leng) ? resaltar(c) : esc(c)}</code></pre></div></div>`,
      directiva(nombre, args, cuerpo) {
        if (nombre === 'codigo') {
          const m = args.match(/^(\S+)(?:\s+desde="([^"]+)")?(?:\s+hasta="([^"]+)")?$/);
          const r = m && refSimbolo(m[1]);
          if (!r) { if (!m) fallo(`::codigo mal escrito: ${args}`); return `<p>${roto(m?.[1] ?? args)}</p>`; }
          const x = r.miembro ?? r.tipo, src = e.fuentes[r.tipo.archivo];
          let { desde, hasta } = x;
          const L = src.split('\n');
          if (m[2]) {
            const i = L.findIndex((l, k) => k >= x.desde - 1 && k < x.hasta && l.includes(m[2]));
            if (i < 0) { fallo(`::codigo ${m[1]}: no se encuentra desde="${m[2]}"`); return `<p>${roto(m[1])}</p>`; }
            desde = i + 1;
          }
          if (m[3]) {
            const i = L.findIndex((l, k) => k >= desde - 1 && k < x.hasta && l.includes(m[3]));
            if (i < 0) { fallo(`::codigo ${m[1]}: no se encuentra hasta="${m[3]}"`); return `<p>${roto(m[1])}</p>`; }
            hasta = i + 1;
          }
          return fragmento(r.tipo.archivo, desde, hasta, src, { titulo: m[1] });
        }
        if (nombre === 'auto') {
          const [n, ...resto] = args.split(/\s+/);
          if (!autos[n]) { fallo(`::auto ${n} no existe`); return ''; }
          return `<div class="auto"><span class="auto-e" title="Sale del código en cada actualización; no se edita a mano">Generado del código</span>${autos[n](resto.join(' '))}</div>`;
        }
        if (nombre === 'grafo') return directivaGrafo(args, cuerpo, ctx, refSimbolo, fallo);
        if (nombre === 'secuencia') return directivaSecuencia(args, cuerpo, ctx, refSimbolo, fallo, u, e);
        fallo(`directiva desconocida ::${nombre}`);
        return '';
      },
    };

    // Lo que el sistema declara como propio se vigila entero, no solo lo citado en el texto.
    u.clases = lista(u.meta.clases);
    for (const c of u.clases) {
      const t = e.tipos[c];
      if (!t) { fallo(`la clase "${c}" no existe`); u.refs[`T:${c}`] = null; } else { u.refs[`T:${c}`] = t.hash; u.menciona.add(c); }
    }
    u.recursos = lista(u.meta.recursos);
    for (const r of u.recursos) {
      if (!e.archivos[r]) { fallo(`el archivo "${r}" no existe`); u.refs[`A:${r}`] = null; } else u.refs[`A:${r}`] = e.archivos[r].hash;
    }
    const { html, toc } = aHtml(u.cuerpo, ctx);
    u.html = html;
    u.toc = toc;
    for (const k of ['resumen', 'recibe', 'entrega', 'problema']) if (u.meta[k]) u[k] = enLinea(u.meta[k], ctx);
    u.texto = html.replace(/<svg[\s\S]*?<\/svg>|<pre[\s\S]*?<\/pre>/g, ' ').replace(/<wbr>|<span class="ln">[^<]*<\/span>/g, '').replace(/<\/?(?:code|b|i|em|strong|a|span)\b[^>]*>/g, '').replace(/<[^>]+>/g, ' ').replace(/&[a-z]+;/g, ' ').replace(/\s+/g, ' ');
  }

  // Enlaces con ancla: se comprueban cuando ya se conocen todos los títulos.
  for (const u of unidades) for (const [id, ancla] of u.enlaces ?? []) {
    if (ancla && !porId.get(id).toc.some((t) => t[0] === ancla)) errores.push(`${u.archivo} · ${u.id}: [[${id}#${ancla}]] apunta a un título que no existe`);
  }

  // Cobertura: cada tipo de producción tiene que estar en exactamente un sistema.
  const sistemaDe = {};
  for (const u of unidades.filter((x) => x.tipo === 'sistema')) for (const c of u.clases) {
    if (sistemaDe[c]) errores.push(`${u.archivo} · ${u.id}: "${c}" ya pertenece a "${sistemaDe[c]}"`);
    sistemaDe[c] = u.id;
  }
  for (const t of Object.keys(e.tipos)) if (!sistemaDe[t] && t.includes('.')) sistemaDe[t] = sistemaDe[t.split('.')[0]];
  const sinSistema = Object.keys(e.tipos).filter((t) => !sistemaDe[t]);
  for (const t of sinSistema) avisos.push(`"${t}" (${e.tipos[t].archivo}) no pertenece a ningún sistema: falta explicarla`);

  return { errores, avisos, sistemaDe, sinSistema, citados };
}

function directivaGrafo(titulo, cuerpo, ctx, refSimbolo, fallo) {
  const nodos = [], aristas = [];
  const url = (ref) => {
    if (!ref) return undefined;
    const r = refSimbolo(ref);
    return r ? `${rutaTipo(r.tipo.nombre)}${r.miembro ? `~m-${slug(r.miembro.nombre)}` : ''}` : undefined;
  };
  for (const l of cuerpo) {
    if (!l.trim()) continue;
    const p = l.split('|').map((x) => x.trim());
    let m;
    if ((m = p[0].match(/^nodo (\S+)$/))) nodos.push({ id: m[1], col: Number(p[1]), fila: Number(p[2]), texto: p[3], sub: p[4], url: url(p[5]), clase: p[6] });
    else if ((m = p[0].match(/^(\S+) -> (\S+)$/))) aristas.push({ de: m[1], a: m[2], texto: p[1], url: url(p[2]), curva: p[3] ? Number(p[3]) : undefined });
    else fallo(`::grafo: línea que no se entiende: ${l}`);
  }
  for (const a of aristas) for (const x of [a.de, a.a]) if (!nodos.some((n) => n.id === x)) { fallo(`::grafo: no hay nodo "${x}"`); return ''; }
  return grafo(titulo, nodos, aristas);
}

/** ¿El cuerpo del miembro de origen nombra al miembro de destino? */
function comprobarPaso(e, de, a) {
  const cuerpo = de.todos.map((m) => e.tapados[de.tipo.archivo].slice(m.ini, m.fin)).join('\n');
  const n = a.miembro.nombre;
  if (n === 'this[]') return /\[/.test(cuerpo);
  if (a.miembro.clase === 'constructor') return new RegExp(`\\bnew\\s+${a.tipo.corto}\\b`).test(cuerpo);
  return new RegExp(`(?<![\\p{L}\\p{N}_])${n}(?![\\p{L}\\p{N}_])`, 'u').test(cuerpo);
}

function directivaSecuencia(titulo, cuerpo, ctx, refSimbolo, fallo, u, e) {
  const part = [], pasos = [];
  let n = 0;
  const extremo = (t) => {
    if (t.startsWith('*')) return { id: t, texto: t.slice(1).replace(/_/g, ' '), externo: true };
    const r = refSimbolo(t);
    if (!r) return null;
    if (!r.miembro) { fallo(`::secuencia: "${t}" tiene que nombrar un miembro`); return null; }
    return { id: r.tipo.nombre, texto: r.tipo.nombre, url: rutaTipo(r.tipo.nombre), r };
  };
  const sumar = (x) => { if (!part.some((p) => p.id === x.id)) part.push(x); };
  let lis = '';
  for (const l of cuerpo) {
    if (!l.trim()) continue;
    let m;
    if ((m = l.match(/^--\s*(.*)$/))) { pasos.push({ grupo: m[1] }); lis += `<li class="grupo">${enLinea(m[1], ctx)}</li>`; continue; }
    if (!(m = l.match(/^(\S+) (->|~>) (\S+)\s*:\s*(.*)$/))) { fallo(`::secuencia: línea que no se entiende: ${l}`); continue; }
    const de = extremo(m[1]), a = extremo(m[3]);
    n++;
    if (!de || !a) { lis += `<li value="${n}" class="rota">${esc(m[1])} → ${esc(m[3])}: referencia rota</li>`; continue; }
    sumar(de);
    sumar(a);
    const indirecto = m[2] === '~>';
    if (de.r && a.r && !indirecto && !comprobarPaso(e, de.r, a.r)) fallo(`paso ${n}: ${m[1]} no nombra a ${a.r.miembro.nombre}`);
    const met = a.r ? a.r.miembro.nombre + (/método|constructor/.test(a.r.miembro.clase) ? '()' : '') : (de.r ? de.r.miembro.nombre : '');
    pasos.push({ de: de.id, a: a.id, texto: a.r?.miembro.clase === 'constructor' ? `new ${met}` : (a.r ? met : m[3].slice(1).replace(/_/g, ' ')), indirecto, n });
    lis += `<li value="${n}" data-paso="${n}"><span class="de-a">${de.r ? ctx.ref(m[1]) : esc(de.texto)} ${indirecto ? '⇢' : '→'} ${a.r ? ctx.ref(m[3]) : esc(a.texto)}</span><span>${enLinea(m[4], ctx)}</span></li>`;
  }
  u.pasos.push(...pasos.filter((p) => p.n));
  return `<div class="flujo">${secuencia(titulo, part, pasos)}<ol class="pasos">${lis}</ol></div>`;
}
