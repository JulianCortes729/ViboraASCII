// Diagramas como SVG, dibujados al generar. No calculan nada sobre el juego: reciben datos
// ya verificados (relaciones escaneadas, pasos con referencias resueltas).

import { esc } from './markdown.mjs';

const recortar = (s, n) => (s.length > n ? `${s.slice(0, n - 1)}…` : s);

/** Punto donde la recta que sale del centro de r hacia (x, y) corta su borde. */
function borde(r, x, y, margen = 4) {
  const cx = r.x + r.w / 2, cy = r.y + r.h / 2, dx = x - cx, dy = y - cy;
  if (!dx && !dy) return [cx, cy];
  const k = Math.min(dx ? (r.w / 2 + margen) / Math.abs(dx) : Infinity, dy ? (r.h / 2 + margen) / Math.abs(dy) : Infinity);
  return [cx + dx * k, cy + dy * k];
}

const FLECHA = '<defs><marker id="fl" viewBox="0 0 8 8" refX="7" refY="4" markerWidth="8" markerHeight="8" orient="auto-start-reverse"><path d="M0 0L8 4L0 8z" class="punta"/></marker></defs>';

const envolver = (svg, w, h, titulo, clase = '', origen = '0 0') => `<figure class="diag ${clase}"><div class="diag-v" tabindex="0" role="group" aria-label="${esc(titulo)}"><svg viewBox="${origen} ${w} ${h}" width="${w}" height="${h}" style="min-width:${Math.round(w * 0.84)}px" role="img" aria-label="${esc(titulo)}">${FLECHA}${svg}</svg></div><figcaption>${esc(titulo)}</figcaption></figure>`;

/** nodos: {id, col, fila, texto, sub, url, clase}; aristas: {de, a, texto, url, clase, curva} */
export function grafo(titulo, nodos, aristas) {
  const anchoEt = (t) => Math.max(...t.split('\\n').map((x) => x.length)) * 7 + 12;
  const de = new Map(nodos.map((n) => [n.id, n]));
  const H = 50, SY = 118, M = 16, W = Math.max(172, Math.max(...nodos.map((n) => n.texto.length)) * 7.4 + 18);
  // La separación entre columnas deja lugar a la etiqueta más larga entre vecinos de una misma fila.
  const libre = aristas.filter((x) => x.texto && de.get(x.de).fila === de.get(x.a).fila).map((x) => anchoEt(x.texto) / Math.abs(de.get(x.de).col - de.get(x.a).col) + 44);
  const SX = W + Math.max(64, ...libre);
  const minC = Math.min(...nodos.map((n) => n.col)), minF = Math.min(...nodos.map((n) => n.fila));
  const r = new Map(nodos.map((n) => [n.id, { x: M + (n.col - minC) * SX, y: M + (n.fila - minF) * SY, w: W, h: H }]));
  let x0 = 0, y0 = 0, ancho = Math.max(...[...r.values()].map((x) => x.x + x.w)) + M;
  let alto = Math.max(...[...r.values()].map((x) => x.y + x.h)) + M;
  const incluir = (xa, ya, xb, yb) => { x0 = Math.min(x0, xa - 8); y0 = Math.min(y0, ya - 8); ancho = Math.max(ancho, xb + 8); alto = Math.max(alto, yb + 8); };
  // ¿La flecha recta pasaría por arriba de otro nodo?
  const tapa = (x, pc, qc) => nodos.some((n) => { if (n.id === x.de || n.id === x.a) return false; const b = r.get(n.id); for (let t = 0.05; t < 1; t += 0.05) { const X = pc[0] + (qc[0] - pc[0]) * t, Y = pc[1] + (qc[1] - pc[1]) * t; if (X > b.x && X < b.x + b.w && Y > b.y && Y < b.y + b.h) return true; } return false; });
  let s = '', rot = '';
  for (const a of aristas) {
    const p = r.get(a.de), q = r.get(a.a);
    const pc = [p.x + p.w / 2, p.y + p.h / 2], qc = [q.x + q.w / 2, q.y + q.h / 2];
    // Dos flechas entre los mismos nodos, en sentidos opuestos: se separan en curva.
    const ida = aristas.some((b) => b.de === a.a && b.a === a.de);
    const d = Math.hypot(qc[0] - pc[0], qc[1] - pc[1]) || 1;
    const vertical = Math.abs(qc[0] - pc[0]) < 1;
    const c = tapa(a, pc, qc) ? Math.sign(a.curva || 1) * (vertical ? W + 48 : H + 90) : a.curva ?? (ida ? (vertical && a.texto ? anchoEt(a.texto) + 14 : 34) : 0);
    const mx = (pc[0] + qc[0]) / 2 - ((qc[1] - pc[1]) / d) * c, my = (pc[1] + qc[1]) / 2 + ((qc[0] - pc[0]) / d) * c;
    const [x1, y1] = borde(p, mx, my), [x2, y2] = borde(q, mx, my);
    s += `<path class="ar ${a.clase ?? ''}" data-de="${a.de}" data-a="${a.a}" d="M${x1.toFixed(1)} ${y1.toFixed(1)}Q${mx.toFixed(1)} ${my.toFixed(1)} ${x2.toFixed(1)} ${y2.toFixed(1)}" marker-end="url(#fl)"/>`;
    incluir((x1 + 2 * mx + x2) / 4, (y1 + 2 * my + y2) / 4, (x1 + 2 * mx + x2) / 4, (y1 + 2 * my + y2) / 4);
    if (a.texto) {
      const lx = (x1 + 2 * mx + x2) / 4 , ly = (y1 + 2 * my + y2) / 4;
      const lin = a.texto.split('\\n');
      const w = anchoEt(a.texto), h = lin.length * 14 + 4;
      incluir(lx - w / 2, ly - h / 2, lx + w / 2, ly + h / 2);
      const g = `<g class="rot"><rect x="${(lx - w / 2).toFixed(1)}" y="${(ly - h / 2).toFixed(1)}" width="${w.toFixed(1)}" height="${h}" rx="3"/>${lin.map((t, i) => `<text x="${lx.toFixed(1)}" y="${(ly - h / 2 + 13 + i * 14).toFixed(1)}">${esc(t)}</text>`).join('')}</g>`;
      rot += a.url ? `<a href="${a.url}">${g}</a>` : g;
    }
  }
  s += rot;
  for (const n of nodos) {
    const b = r.get(n.id);
    const g = `<g class="nodo ${n.clase ?? ''}" data-id="${n.id}"><rect x="${b.x}" y="${b.y}" width="${b.w}" height="${b.h}" rx="6"/><text x="${b.x + b.w / 2}" y="${b.y + (n.sub ? 21 : 30)}">${esc(n.texto)}</text>${n.sub ? `<text class="sub" x="${b.x + b.w / 2}" y="${b.y + 38}">${esc(recortar(n.sub, Math.floor(W / 6.6)))}</text>` : ''}</g>`;
    s += n.url ? `<a href="${n.url}">${g}</a>` : g;
  }
  const n1 = (v) => Math.round(v);
  return envolver(s, n1(ancho - x0), n1(alto - y0), titulo, 'grafo', `${n1(x0)} ${n1(y0)}`);
}

/** participantes: [{id, texto, url, externo}]; pasos: [{de, a, texto, indirecto, n} | {grupo}] */
export function secuencia(titulo, participantes, pasos) {
  const ANCHO = 7.6; // de una letra monoespaciada de 13 px, con margen
  const orden = new Map(participantes.map((p, i) => [p.id, i]));
  // Entre vecinos la etiqueta tiene que entrar en una sola columna.
  const pide = pasos.filter((p) => p.texto).map((p) => { const n = Math.abs(orden.get(p.de) - orden.get(p.a)) || 1; return (`${p.n}. ${p.texto}`.length * ANCHO + 18) / n; });
  const COL = Math.min(235, Math.max(150, ...pide, ...participantes.map((p) => p.texto.length * 8 + 26))), M = COL / 2 + 6, CAB = 44, PASO = 38;
  const x = new Map(participantes.map((p, i) => [p.id, M + i * COL]));
  const propio = Math.max(0, ...pasos.filter((p) => p.texto && p.de === p.a).map((p) => x.get(p.de) + 40 + `${p.n}. ${p.texto}`.length * ANCHO));
  const ancho = Math.round(Math.max(M * 2 + (participantes.length - 1) * COL, propio));
  let y = CAB + 34, s = '';
  for (const p of pasos) {
    if (p.grupo !== undefined) {
      s += `<line class="corte" x1="8" x2="${ancho - 8}" y1="${y - 6}" y2="${y - 6}"/><text class="grupo" x="12" y="${y + 9}">${esc(p.grupo)}</text>`;
      y += 32;
      continue;
    }
    const a = x.get(p.de), b = x.get(p.a);
    const cl = p.indirecto ? 'msj ind' : 'msj';
    const et = `${p.n}. ${p.texto}`;
    if (a === b) {
      s += `<g class="${cl}" data-paso="${p.n}"><path d="M${a} ${y}h26v14h-22" marker-end="url(#fl)"/><text x="${a + 32}" y="${y + 11}">${esc(et)}</text></g>`;
      y += PASO + 6;
    } else {
      const dir = b > a ? 1 : -1, max = Math.floor((Math.abs(b - a) - 8) / ANCHO);
      s += `<g class="${cl}" data-paso="${p.n}"><path d="M${a} ${y}H${b - dir * 3}" marker-end="url(#fl)"/><text class="med" x="${(a + b) / 2}" y="${y - 6}">${esc(recortar(et, Math.max(max, 20)))}</text></g>`;
      y += PASO;
    }
  }
  const alto = y + 6;
  let cab = '';
  for (const p of participantes) {
    const cx = x.get(p.id), w = COL - 14;
    const g = `<g class="part ${p.externo ? 'ext' : ''}"><rect x="${cx - w / 2}" y="8" width="${w}" height="30" rx="5"/><text x="${cx}" y="28">${esc(recortar(p.texto, Math.floor(w / 7.6)))}</text></g>`;
    cab += `<line class="vida" x1="${cx}" x2="${cx}" y1="38" y2="${alto}"/>${p.url ? `<a href="${p.url}">${g}</a>` : g}`;
  }
  return envolver(cab + s, ancho, alto, titulo, 'secuencia');
}

/** El mapa de sistemas: bandas por capa, nodos por sistema y flechas de las relaciones reales. */
export function mapaDeSistemas(bandas, aristas) {
  const W = 158, H = 52, GX = 22, GY = 20, IZQ = 128, POR_FILA = 6, SEP = 54;
  const r = new Map();
  const ancho = IZQ + POR_FILA * (W + GX) + 8;
  let y = 8, fondo = '';
  for (const b of bandas) {
    const filas = Math.ceil(b.nodos.length / POR_FILA);
    const h = filas * (H + GY) + GY;
    fondo += `<g class="banda"><rect x="4" y="${y}" width="${ancho - 8}" height="${h}" rx="8"/><text x="16" y="${y + 26}">${esc(b.nombre)}</text>${(b.nota ?? '').split('\n').map((t, i) => `<text class="sub" x="16" y="${y + 46 + i * 17}">${esc(t)}</text>`).join('')}</g>`;
    b.nodos.forEach((n, i) => {
      const f = Math.floor(i / POR_FILA), enFila = Math.min(POR_FILA, b.nodos.length - f * POR_FILA);
      const sangria = ((POR_FILA - enFila) * (W + GX)) / 2;
      r.set(n.id, { x: IZQ + sangria + (i % POR_FILA) * (W + GX), y: y + GY + f * (H + GY), w: W, h: H });
    });
    y += h + SEP;
  }
  const alto = y - SEP + 8;
  let s = fondo;
  for (const a of aristas) {
    const p = r.get(a.de), q = r.get(a.a);
    if (!p || !q) continue;
    const pc = [p.x + W / 2, p.y + H / 2], qc = [q.x + W / 2, q.y + H / 2];
    const mismaFila = p.y === q.y;
    const mx = (pc[0] + qc[0]) / 2 + (mismaFila ? 0 : (qc[0] - pc[0]) * 0.12), my = (pc[1] + qc[1]) / 2 - (mismaFila ? 46 : 0);
    const [x1, y1] = borde(p, mx, my, 2), [x2, y2] = borde(q, mx, my, 4);
    s += `<path class="ar" data-de="${a.de}" data-a="${a.a}" d="M${x1.toFixed(1)} ${y1.toFixed(1)}Q${mx.toFixed(1)} ${my.toFixed(1)} ${x2.toFixed(1)} ${y2.toFixed(1)}" marker-end="url(#fl)"/>`;
  }
  for (const b of bandas) for (const n of b.nodos) {
    const q = r.get(n.id);
    const pal = n.texto.split(' ');
    const lin = n.texto.length <= 17 ? [n.texto] : pal.reduce((ac, w) => { const u = ac[ac.length - 1]; if (`${u} ${w}`.trim().length > 17 && ac.length < 2) ac.push(w); else ac[ac.length - 1] = `${u} ${w}`.trim(); return ac; }, ['']);
    s += `<g class="nodo sis" data-id="${n.id}" tabindex="0" role="button" aria-label="${esc(n.texto)}"><rect x="${q.x}" y="${q.y}" width="${W}" height="${H}" rx="6"/>${lin.map((t, i) => `<text x="${q.x + W / 2}" y="${q.y + (lin.length === 1 ? 31 : 22 + i * 18)}">${esc(t)}</text>`).join('')}</g>`;
  }
  return envolver(s, ancho, alto, 'Mapa de sistemas: las flechas salen de quien usa hacia lo usado', 'mapa-sis');
}
