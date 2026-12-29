// Markdown reducido para la base de conocimiento. Soporta lo que se usa acá y nada más:
// títulos ## y ###, párrafos, listas, tablas, citas, bloques de código y directivas "::".

export const esc = (s) => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');

export const slug = (s) => s.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '');

/** Separa un archivo en unidades. Cada una empieza con un bloque "---" de metadatos. */
export function separarUnidades(txt, archivo) {
  const t = txt.replace(/^\uFEFF/, '').replace(/\r\n/g, '\n');
  const partes = [...t.matchAll(/^---\n((?:[a-z]+:.*\n)+)---\n/gm)];
  return partes.map((p, i) => {
    const meta = {};
    for (const l of p[1].trim().split('\n')) {
      const k = l.indexOf(':');
      meta[l.slice(0, k)] = l.slice(k + 1).trim();
    }
    const cuerpo = t.slice(p.index + p[0].length, i + 1 < partes.length ? partes[i + 1].index : undefined).trim();
    return { meta, cuerpo, archivo };
  });
}

export const lista = (s) => (s ? s.split(',').map((x) => x.trim()).filter(Boolean) : []);

const INSIGNIAS = {
  C: ['confirmado', 'Confirmado', 'Confirmado leyendo el código o los assets'],
  D: ['declarado', 'Declarado', 'Lo dice la documentación del proyecto; no se volvió a medir'],
  I: ['inferido', 'Inferido', 'Conclusión a partir del código, no escrita en él'],
  R: ['recomendacion', 'Recomendación', 'Sugerencia: no es algo que exista hoy'],
};
export const insignia = (k) => `<span class="ev ev-${INSIGNIAS[k][0]}" title="${INSIGNIAS[k][2]}">${INSIGNIAS[k][1]}</span>`;

/** ctx: { ref(texto), doc(texto), codigo(texto), directiva(nombre, args, lineas) } → HTML */
export function enLinea(s, ctx) {
  const huecos = [];
  const guardar = (html) => `\u0001${huecos.push(html) - 1}\u0001`;
  let t = s
    .replace(/`([^`]+)`/g, (_, c) => guardar(ctx.codigo(c)))
    .replace(/\{\{([^}]+)\}\}/g, (_, c) => guardar(ctx.ref(c.trim())))
    .replace(/\[\[([^\]]+)\]\]/g, (_, c) => guardar(ctx.doc(c.trim())))
    .replace(/\{([CDIR])\}/g, (_, k) => guardar(insignia(k)));
  t = esc(t)
    .replace(/\*\*([^*]+)\*\*/g, '<strong>$1</strong>')
    .replace(/(^|[\s(])\*([^*\s][^*]*)\*/g, '$1<em>$2</em>');
  return t.replace(/\u0001(\d+)\u0001/g, (_, i) => huecos[i]);
}

export function aHtml(txt, ctx) {
  const L = txt.split('\n');
  const toc = [];
  const usados = new Set();
  let out = '', abierta = false, i = 0;
  const li = (s) => enLinea(s, ctx);
  const cerrar = () => { if (abierta) { out += '</div></details>'; abierta = false; } };

  function leerLista(sangria) {
    const ordenada = /^\s*\d+\./.test(L[i]);
    let h = ordenada ? '<ol>' : '<ul>';
    while (i < L.length) {
      const m = L[i].match(/^(\s*)(?:-|\d+\.)\s+(.*)$/);
      if (!m || m[1].length < sangria) break;
      if (m[1].length > sangria) { h = h.replace(/<\/li>$/, '') + leerLista(m[1].length) + '</li>'; continue; }
      let item = m[2];
      i++;
      while (i < L.length && /^\s+\S/.test(L[i]) && !/^\s*(?:-|\d+\.)\s+/.test(L[i])) item += ` ${L[i++].trim()}`;
      h += `<li>${li(item)}</li>`;
    }
    return h + (ordenada ? '</ol>' : '</ul>');
  }

  while (i < L.length) {
    const l = L[i];
    let m;
    if (!l.trim()) { i++; continue; }
    if ((m = l.match(/^(##|###) (.*)$/))) {
      const titulo = m[2].trim();
      let id = slug(titulo);
      while (usados.has(id)) id += '-2';
      usados.add(id);
      toc.push([id, titulo.replace(/`/g, ''), m[1].length]);
      if (m[1] === '##' && ctx.plegable) {
        cerrar();
        out += `<details class="sec" id="${id}" open><summary><h2>${li(titulo)}</h2></summary><div class="sec-c">`;
        abierta = true;
      } else out += `<h${m[1].length} id="${id}">${li(titulo)}</h${m[1].length}>`;
      i++;
    } else if ((m = l.match(/^::(\w+)\s*(.*)$/))) {
      i++;
      const cuerpo = [];
      if (ctx.conCuerpo.includes(m[1])) {
        while (i < L.length && L[i].trim() !== '::fin') cuerpo.push(L[i++]);
        if (i >= L.length) ctx.error(`::${m[1]} sin ::fin`);
        i++;
      }
      out += ctx.directiva(m[1], m[2].trim(), cuerpo);
    } else if (/^```/.test(l)) {
      const leng = l.slice(3).trim();
      const c = [];
      i++;
      while (i < L.length && !/^```/.test(L[i])) c.push(L[i++]);
      i++;
      out += ctx.bloque(c.join('\n'), leng);
    } else if (/^\|/.test(l)) {
      const filas = [];
      while (i < L.length && /^\|/.test(L[i])) {
        // La barra dentro de `código` o de {{a|b}} no separa celdas.
        const prot = L[i].replace(/`[^`]*`|\{\{[^}]*\}\}|\[\[[^\]]*\]\]/g, (x) => x.replace(/\|/g, '\u0002'));
        filas.push(prot.replace(/^\||\|\s*$/g, '').split('|').map((x) => x.trim().replace(/\u0002/g, '|')));
        i++;
      }
      const cab = filas[0], datos = filas.slice(2);
      out += `<div class="tabla"><table><thead><tr>${cab.map((c) => `<th>${li(c)}</th>`).join('')}</tr></thead><tbody>${datos.map((f) => `<tr>${f.map((c) => `<td>${li(c)}</td>`).join('')}</tr>`).join('')}</tbody></table></div>`;
    } else if (/^>/.test(l)) {
      const c = [];
      while (i < L.length && /^>/.test(L[i])) c.push(L[i++].replace(/^>\s?/, ''));
      out += `<blockquote>${c.join('\n').split(/\n\s*\n/).map((p) => `<p>${li(p.replace(/\n/g, ' '))}</p>`).join('')}</blockquote>`;
    } else if (/^\s*(?:-|\d+\.)\s+/.test(l)) {
      out += leerLista(l.match(/^\s*/)[0].length);
    } else {
      const c = [];
      while (i < L.length && L[i].trim() && !/^(##|::|```|\||>|\s*(?:-|\d+\.)\s+)/.test(L[i])) c.push(L[i++].trim());
      if (!c.length) c.push(L[i++]);
      out += `<p>${li(c.join(' '))}</p>`;
    }
  }
  cerrar();
  return { html: out, toc };
}

const CLAVES = new Set('abstract as base bool break byte case catch char checked class const continue decimal default delegate do double else enum event explicit extern false finally fixed float for foreach get goto if implicit in init int interface internal is lock long namespace new null object operator out override params partial private protected public readonly record ref return sbyte sealed set short sizeof static string struct switch this throw true try typeof uint ulong ushort using var virtual void when where while yield'.split(' '));

/** Resalta C# (o JSON, que usa las mismas reglas de cadenas y números). */
export function resaltar(src) {
  const re = /(\/\/[^\n]*|\/\*[\s\S]*?\*\/)|((?:\$@|@\$|\$|@)?"(?:[^"\\\n]|\\.)*"|'(?:[^'\\\n]|\\.)+')|(^[ \t]*#[^\n]*)|\b(\d[\d_]*(?:\.\d+)?[fFdDmMuUlL]*)\b|([\p{L}_][\p{L}\p{N}_]*)/gmu;
  let out = '', p = 0;
  for (const m of src.matchAll(re)) {
    out += esc(src.slice(p, m.index));
    p = m.index + m[0].length;
    const t = esc(m[0]);
    if (m[1]) out += t.split('\n').map((x) => `<i class="c">${x}</i>`).join('\n');
    else if (m[2]) out += `<i class="s">${t}</i>`;
    else if (m[3]) out += `<i class="p">${t}</i>`;
    else if (m[4]) out += `<i class="n">${t}</i>`;
    else if (CLAVES.has(m[5])) out += `<i class="k">${t}</i>`;
    else if (/^\p{Lu}/u.test(m[5])) out += src[p] === '(' ? `<i class="f">${t}</i>` : `<i class="t">${t}</i>`;
    else out += t;
  }
  return out + esc(src.slice(p));
}
