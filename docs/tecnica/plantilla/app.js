'use strict';
(() => {
  const D = JSON.parse(document.getElementById('datos').textContent);
  const { meta, paginas, nav, busqueda, datos } = D;
  const $ = (s, r = document) => r.querySelector(s), $$ = (s, r = document) => [...r.querySelectorAll(s)];
  const esc = (s) => String(s ?? '').replace(/[&<>"]/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' })[c]);
  const main = $('#contenido'), lateral = $('#lateral'), indice = $('#indice'), cuerpo = $('.cuerpo');
  const guardar = (k, v) => { try { localStorage.setItem(k, v); } catch { /* sin almacenamiento, no se recuerda */ } };
  const leer = (k) => { try { return localStorage.getItem(k); } catch { return null; } };
  const tipoUrl = (t) => `#/codigo/${t}`, archUrl = (r) => `#/mapa/${encodeURI(r)}`;
  const aTipo = (t) => `<a class="cod-l" href="${tipoUrl(t)}"><code>${esc(t)}</code></a>`;
  const sis = new Map(datos.sistemas.map((s) => [s.id, s]));
  const archivo = new Map(datos.archivos.map((a) => [a[0], { ruta: a[0], tipo: a[1], lineas: a[2], tipos: a[3], desc: a[4], asm: a[5] }]));
  const sinEnlaces = (h) => (h ?? '').replace(/<\/?a\b[^>]*>/g, '');

  // ---------- tema ----------
  const sistemaOscuro = matchMedia('(prefers-color-scheme: dark)');
  const aplicarTema = () => { document.documentElement.dataset.tema = leer('vibora-doc-tema') ?? (sistemaOscuro.matches ? 'oscuro' : 'claro'); };
  aplicarTema();
  sistemaOscuro.addEventListener('change', aplicarTema);
  $('#b-tema').addEventListener('click', () => {
    guardar('vibora-doc-tema', document.documentElement.dataset.tema === 'oscuro' ? 'claro' : 'oscuro');
    const t = leer('vibora-doc-tema');
    if (t) aplicarTema(); else document.documentElement.dataset.tema = document.documentElement.dataset.tema === 'oscuro' ? 'claro' : 'oscuro';
  });

  // ---------- cabecera e índice lateral ----------
  $('#marca-t').textContent = meta.juego;
  const est = $('#estado-doc');
  est.textContent = meta.pendientes ? `${meta.pendientes} para revisar` : `Generada el ${meta.fecha}`;
  est.classList.toggle('ojo', meta.pendientes > 0);
  est.title = `Versión ${meta.version}, revisión ${meta.revision}${meta.commit ? `, commit ${meta.commit}` : ''}`;

  const li = ([t, u]) => `<li><a href="${u}">${esc(t)}</a></li>`;
  const CLASES = [['patron', 'Implementados'], ['principio', 'Principios'], ['convencion', 'Convenciones'], ['mejora', 'Oportunidades de mejora']];
  lateral.innerHTML = `<ul>${nav.secciones.map(([t, u, id]) => {
    let hijos = '';
    if (id === 'sistemas') hijos = `<ul>${nav.sistemas.map(li).join('')}</ul>`;
    if (id === 'flujos') hijos = `<ul>${nav.flujos.map(li).join('')}</ul>`;
    if (id === 'notas') hijos = `<ul>${nav.notas.map(li).join('')}</ul>`;
    if (id === 'patrones') hijos = `<ul>${CLASES.map(([c, n]) => `<li class="sub-t">${n}</li>${nav.patrones.filter((p) => p[2] === c).map(li).join('')}`).join('')}</ul>`;
    return hijos ? `<li><details data-g="${id}"><summary><a href="${u}">${esc(t)}</a></summary>${hijos}</details></li>` : `<li><a href="${u}">${esc(t)}</a></li>`;
  }).join('')}</ul>`;
  const bMenu = $('#b-menu'), velo = $('#velo');
  const menu = (abrir) => { lateral.classList.toggle('abierto', abrir); velo.hidden = !abrir; bMenu.setAttribute('aria-expanded', abrir); };
  bMenu.addEventListener('click', () => menu(!lateral.classList.contains('abierto')));
  velo.addEventListener('click', () => menu(false));

  // ---------- navegación ----------
  const ANCHAS = new Set(['mapa', 'arquitectura', 'codigo', 'impacto', 'flujos', 'datos']);
  const orden = [...nav.secciones, ...nav.sistemas, ...nav.flujos, ...nav.patrones].map((x) => x[1].slice(2));
  let actual = null;

  function ir() {
    const h = decodeURI(location.hash.replace(/^#\/?/, '')) || 'inicio';
    const [ruta, ancla] = h.split('~');
    let clave = ruta, resto = null;
    if (ruta.startsWith('mapa/')) { clave = 'mapa'; resto = ruta.slice(5); }
    if (ruta.startsWith('impacto/')) { clave = 'impacto'; resto = ruta.slice(8); }
    menu(false);
    // Elegir otro archivo o clase dentro de un explorador no recarga la página entera.
    if (clave === actual && montado?.elegir && !ancla) { montado.elegir(resto); marcar(clave); return; }
    if (clave !== actual) pintar(clave);
    actual = clave;
    if (resto !== null && montado?.elegir) montado.elegir(resto);
    marcar(clave);
    if (ancla) {
      const el = document.getElementById(ancla);
      if (el) {
        for (let d = el.closest('details'); d; d = d.parentElement?.closest('details')) d.open = true;
        el.scrollIntoView();
        const luz = el.matches('details') ? $('summary', el) : el;
        luz.classList.remove('destello');
        void luz.offsetWidth;
        luz.classList.add('destello');
      }
    } else scrollTo(0, 0);
  }

  function pintar(clave) {
    const p = paginas[clave];
    montado = null;
    if (!p) {
      main.innerHTML = '<div class="pag"><h1>Esa página no existe</h1><p>Puede que el elemento se haya renombrado. Probá con el buscador o volvé a la <a href="#/inicio">visión general</a>.</p></div>';
      indice.innerHTML = '';
      return;
    }
    document.title = `${p.t} · ${meta.juego}`;
    cuerpo.classList.toggle('ancha', ANCHAS.has(clave.split('/')[0]) && p.k !== 'tipo');
    const migas = p.m.length ? `<p class="migas">${p.m.map(([t, u]) => `<a href="${u}">${esc(t)}</a>`).join(' / ')} / ${esc(p.t)}</p>` : '';
    const i = orden.indexOf(clave);
    const enlace = (k, antes) => (k && paginas[k] ? `<a href="#/${k}">${antes ? '← ' : ''}${esc(paginas[k].t)}${antes ? '' : ' →'}</a>` : '<span></span>');
    main.innerHTML = `<article class="pag">${migas}<h1>${esc(p.t)}</h1>${p.h}${i >= 0 ? `<nav class="pie" aria-label="Página anterior y siguiente">${enlace(orden[i - 1], true)}${enlace(orden[i + 1], false)}</nav>` : ''}${p.f ? `<p class="fuente">Se edita en docs/tecnica/${esc(p.f)}</p>` : ''}</article>`;
    indice.innerHTML = p.i.length > 1 ? `<b>En esta página</b>${p.i.map(([id, t, n]) => `<a class="n${n}" href="#/${encodeURI(clave)}~${id}">${esc(t)}</a>`).join('')}` : '';
    for (const m of $$('[data-montar]', main)) montado = MONTAR[m.dataset.montar]?.(m) ?? montado;
    $('#anuncio').textContent = p.t;
    main.focus({ preventScroll: true });
    espiar();
  }

  function marcar(clave) {
    const activo = $$('a', lateral).find((a) => a.getAttribute('href') === `#/${clave}`)?.closest('details');
    for (const d of $$('details[open]', lateral)) if (d !== activo) d.open = false;
    for (const a of $$('a', lateral)) {
      if (a.getAttribute('href') === `#/${clave}` || (clave.startsWith('codigo/') && a.getAttribute('href') === '#/codigo')) {
        a.setAttribute('aria-current', 'page');
        const d = a.closest('details');
        if (d) d.open = true;
        const r = a.getBoundingClientRect(), l = lateral.getBoundingClientRect();
        if (r.top < l.top || r.bottom > l.bottom) lateral.scrollTop += r.top - l.top - l.height / 2;
      } else a.removeAttribute('aria-current');
    }
  }

  let observador;
  function espiar() {
    observador?.disconnect();
    const en = $$('a', indice);
    if (!en.length) return;
    const de = new Map(en.map((a) => [a.getAttribute('href').split('~')[1], a]));
    observador = new IntersectionObserver((es) => {
      for (const e of es) if (e.isIntersecting) { for (const a of en) a.classList.remove('act'); de.get(e.target.id)?.classList.add('act'); }
    }, { rootMargin: '-60px 0px -70% 0px' });
    for (const id of de.keys()) { const el = document.getElementById(id); if (el) observador.observe(el); }
  }

  // ---------- acciones generales ----------
  async function copiar(texto, boton) {
    let ok = false;
    try { await navigator.clipboard.writeText(texto); ok = true; } catch {
      const t = document.createElement('textarea');
      t.value = texto;
      document.body.append(t);
      t.select();
      ok = document.execCommand('copy');
      t.remove();
    }
    const antes = boton.dataset.t ??= boton.textContent;
    boton.textContent = ok ? 'Copiado' : 'No se pudo copiar';
    setTimeout(() => { boton.textContent = antes; }, 1500);
  }
  document.addEventListener('click', (ev) => {
    const c = ev.target.closest('.copiar');
    if (c) { copiar(c.dataset.texto ?? $('.cod', c.closest('.frag')).textContent, c); return; }
    const x = ev.target.closest('.expandir');
    if (x) {
      const f = x.closest('.frag'), a = f.classList.toggle('abierto');
      x.dataset.t ??= x.textContent;
      x.textContent = a ? 'Achicar' : x.dataset.t;
      x.setAttribute('aria-expanded', a);
      if (!a) f.scrollIntoView({ block: 'nearest' });
      return;
    }
    // Un enlace dentro de <summary> navega sin plegar el grupo.
    const s = ev.target.closest('summary a');
    if (s) { ev.preventDefault(); location.hash = s.getAttribute('href'); }
    // Volver a tocar el enlace de la página actual tiene que llevar igual al lugar.
    const a = ev.target.closest('a[href^="#/"]');
    if (a && a.getAttribute('href') === location.hash) ir();
  });
  // Pasos de un diagrama de secuencia: el dibujo y la lista se iluminan juntos.
  document.addEventListener('mouseover', (ev) => {
    const p = ev.target.closest('[data-paso]');
    for (const e of $$('.flujo .act')) e.classList.remove('act');
    if (p) for (const e of $$(`[data-paso="${p.dataset.paso}"]`, p.closest('.flujo'))) e.classList.add('act');
  });
  document.addEventListener('click', (ev) => {
    const p = ev.target.closest('svg [data-paso]');
    if (p) $(`.pasos [data-paso="${p.dataset.paso}"]`, p.closest('.flujo'))?.scrollIntoView({ block: 'center' });
  });

  // ---------- relaciones ----------
  const entran = new Map(), salen = new Map();
  for (const r of datos.rel) {
    (entran.get(r[1]) ?? entran.set(r[1], []).get(r[1])).push(r);
    (salen.get(r[0]) ?? salen.set(r[0], []).get(r[0])).push(r);
  }
  const sisDe = (t) => sis.get(datos.tipos[t]?.s);

  // ---------- exploradores ----------
  let montado = null;
  const MONTAR = {
    arquitectura(raiz) {
      const fig = $('.mapa-sis', raiz), panel = $('.panel', raiz);
      const vecinos = (id, sale) => datos.entre.filter((e) => (sale ? e.de : e.a) === id).sort((x, y) => y.pares.length - x.pares.length);
      const lista = (es, campo) => (es.length ? `<ul>${es.map((e) => `<li><button type="button" class="lk" data-ir="${e[campo]}">${esc(sis.get(e[campo]).t)}</button><span class="pares">${e.pares.slice(0, 3).map((p) => `${esc(p[0])} → ${esc(p[1])}`).join(', ')}${e.pares.length > 3 ? ` y ${e.pares.length - 3} más` : ''}</span></li>`).join('')}</ul>` : '<p class="gris">Ninguno</p>');
      function elegir(id) {
        const s = sis.get(id);
        for (const n of $$('.sis', fig)) { n.classList.remove('yo', 'rel'); if (n.dataset.id === id) n.classList.add('yo'); }
        fig.classList.toggle('sel', Boolean(s));
        for (const a of $$('.ar', fig)) {
          a.classList.toggle('sale', a.dataset.de === id);
          a.classList.toggle('entra', a.dataset.a === id);
          if (s && (a.dataset.de === id || a.dataset.a === id)) $(`.sis[data-id="${a.dataset.de === id ? a.dataset.a : a.dataset.de}"]`, fig)?.classList.add('rel');
          if (s && (a.dataset.de === id || a.dataset.a === id)) a.parentNode.insertBefore(a, $('.sis', fig));
        }
        panel.innerHTML = s ? `<h3>${esc(s.t)}</h3><p>${s.r}</p>
          <p><b>Recibe.</b> ${s.recibe}</p><p><b>Entrega.</b> ${s.entrega}</p>
          <p><a class="boton" href="#/sistemas/${id}">Abrir la explicación</a> <a class="boton" href="#/impacto/${id}">Ver impacto</a> <button type="button" class="lk" data-ir="">Ver todos</button></p>
          <div class="tres"><div><h4 class="c-sale">Usa</h4>${lista(vecinos(id, true), 'a')}</div><div><h4 class="c-entra">Lo usan</h4>${lista(vecinos(id, false), 'de')}</div>
          <div><h4>Archivos</h4><ul>${s.arch.map((a) => `<li><a href="${archUrl(a)}">${esc(a.split('/').pop())}</a></li>`).join('')}</ul></div></div>`
          : '<p class="gris">Tocá un sistema del diagrama para ver su responsabilidad, qué recibe, qué entrega y con quién se relaciona.</p>';
      }
      raiz.addEventListener('click', (ev) => {
        const n = ev.target.closest('.sis'), b = ev.target.closest('[data-ir]');
        if (n) elegir(n.dataset.id); else if (b) elegir(b.dataset.ir);
      });
      raiz.addEventListener('keydown', (ev) => { const n = ev.target.closest('.sis'); if (n && (ev.key === 'Enter' || ev.key === ' ')) { ev.preventDefault(); elegir(n.dataset.id); } });
      elegir('');
    },

    mapa(raiz) {
      const TIPOS = ['script', 'configuración', 'recurso', 'escena', 'test', 'documentación'];
      raiz.innerHTML = `<div class="filtros"><input type="search" placeholder="Filtrar por nombre" aria-label="Filtrar archivos por nombre"><select aria-label="Tipo de archivo"><option value="">Todos los tipos</option>${TIPOS.map((t) => `<option>${t}</option>`).join('')}</select><span class="gris" role="status"></span></div><div class="explorador"><div class="arbol"></div><div class="detalle panel"></div></div>`;
      const q = $('input', raiz), sel = $('select', raiz), arbol = $('.arbol', raiz), det = $('.detalle', raiz), cuenta = $('.filtros .gris', raiz);
      const visibles = datos.archivos.map((a) => archivo.get(a[0])).filter((a) => !(a.ruta.startsWith('ProjectSettings/') && !a.desc));
      const ocultos = datos.archivos.length - visibles.length;
      let elegido = null;
      function dibujar() {
        const f = q.value.trim().toLowerCase(), t = sel.value;
        const ver = visibles.filter((a) => (!t || a.tipo === t) && (!f || a.ruta.toLowerCase().includes(f) || a.tipos.some((x) => x.toLowerCase().includes(f))));
        const raizA = {};
        for (const a of ver) { let n = raizA; const p = a.ruta.split('/'); p.forEach((x, i) => { n = n[x] ??= i === p.length - 1 ? a : {}; }); }
        const esArchivo = (n) => typeof n.ruta === 'string';
        const pinta = (n, pre) => `<ul>${Object.entries(n).sort((a, b) => esArchivo(a[1]) - esArchivo(b[1]) || (a[0] < b[0] ? -1 : 1)).map(([k, v]) => (esArchivo(v)
          ? `<li><button type="button" class="t-${v.tipo}" data-r="${esc(v.ruta)}"${v.ruta === elegido ? ' aria-current="true"' : ''}>${esc(k)}</button></li>`
          : `<li><details${f || t || /^(Assets|Assets\/Scripts|Assets\/Scripts\/Core)$/.test(pre + k) || elegido?.startsWith(`${pre}${k}/`) ? ' open' : ''}><summary data-c="${esc(pre + k)}">${esc(k)}/</summary>${pinta(v, `${pre}${k}/`)}</details></li>`)).join('')}</ul>`;
        arbol.innerHTML = ver.length ? pinta(raizA, '') : '<p class="gris">Ningún archivo coincide.</p>';
        cuenta.textContent = `${ver.length} archivos`;
      }
      function detalleCarpeta(c) {
        const dentro = visibles.filter((a) => a.ruta.startsWith(`${c}/`));
        const n = {};
        for (const a of dentro) n[a.tipo] = (n[a.tipo] ?? 0) + 1;
        det.innerHTML = `<h3>${esc(c.split('/').pop())}/</h3><p class="gris"><code>${esc(c)}</code></p><p>${esc(datos.carpetas[c] ?? 'Sin descripción.')}</p><p>${Object.entries(n).map(([k, v]) => `${v} de tipo ${k}`).join(', ')}.</p>${c === 'ProjectSettings' ? `<p class="gris">Hay ${ocultos} archivos más con ajustes que el juego no necesita conocer.</p>` : ''}`;
      }
      function elegir(r) {
        const a = archivo.get(r);
        elegido = a ? r : null;
        if (!a) { det.innerHTML = `<p class="gris">Elegí un archivo o una carpeta.</p><p class="gris">En el árbol: <span class="c-sale">configuración</span>, <span class="c-entra">recursos y escenas</span>, y en gris los tests y documentos. No se listan archivos generados, <code>.meta</code> ni la carpeta de terceros <code>Assets/TextMesh Pro</code>.</p>`; dibujar(); return; }
        const rel = new Map();
        const sumar = (t, como) => { const x = datos.tipos[t]?.a; if (x && x !== r) (rel.get(x) ?? rel.set(x, new Set()).get(x)).add(como); };
        for (const t of a.tipos) { for (const x of salen.get(t) ?? []) sumar(x[1], 'usa'); for (const x of entran.get(t) ?? []) sumar(x[0], 'lo usa'); }
        const test = datos.tests.find((t) => t[0] === r);
        const usan = [...rel].filter(([, s]) => s.has('lo usa')).map(([x]) => x), usa = [...rel].filter(([, s]) => s.has('usa')).map(([x]) => x);
        const col = (t, l) => `<div><h4>${t}</h4>${l.length ? `<ul>${l.sort().map((x) => `<li><a href="${archUrl(x)}">${esc(x.split('/').pop())}</a></li>`).join('')}</ul>` : '<p class="gris">Ninguno</p>'}</div>`;
        const ss = [...new Set(a.tipos.map((t) => datos.tipos[t]?.s).filter(Boolean))];
        const desc = a.desc || (a.tipos.length ? datos.tipos[a.tipos[0]].r : '');
        det.innerHTML = `<h3>${esc(r.split('/').pop())}</h3><p class="ruta"><code>${esc(r)}</code> <button type="button" class="copiar" data-texto="${esc(r)}">Copiar ruta</button></p>
          <p class="ficha"><span>${esc(a.tipo)}</span>${a.lineas ? `<span>${a.lineas} líneas</span>` : ''}${a.asm ? `<span>${esc(a.asm)}</span>` : ''}</p>
          <p>${desc ? esc(desc).replace(/`([^`]+)`/g, '<code>$1</code>') : '<span class="gris">Sin descripción escrita.</span>'}</p>
          ${ss.length ? `<p><b>Sistema:</b> ${ss.map((s) => `<a href="#/sistemas/${s}">${esc(sis.get(s).t)}</a>`).join(', ')}</p>` : ''}
          ${a.tipos.length ? `<p><b>Define:</b> ${a.tipos.map(aTipo).join(' ')}</p><div class="tres">${col('Usa', usa)}${col('Lo usan', usan)}${col('Tests', datos.tests.filter((t) => a.tipos.some((x) => t[2].includes(x))).map((t) => t[0]))}</div>` : ''}
          ${test ? `<p><b>${test[1]} casos.</b> Menciona ${test[2].map(aTipo).join(' ')}</p>` : ''}`;
        det.scrollTop = 0;
        dibujar();
        $('[aria-current]', arbol)?.scrollIntoView({ block: 'nearest' });
      }
      q.addEventListener('input', dibujar);
      sel.addEventListener('change', dibujar);
      arbol.addEventListener('click', (ev) => {
        const b = ev.target.closest('[data-r]'), c = ev.target.closest('[data-c]');
        if (b) location.hash = archUrl(b.dataset.r); else if (c) detalleCarpeta(c.dataset.c);
      });
      elegir(null);
      return { elegir };
    },

    codigo(raiz) {
      const asm = [...new Set(Object.values(datos.tipos).map((t) => t.as))].sort(), cl = [...new Set(Object.values(datos.tipos).map((t) => t.c))].sort();
      raiz.innerHTML = `<div class="filtros"><input type="search" placeholder="Filtrar clases" aria-label="Filtrar clases por nombre"><select aria-label="Asamblea"><option value="">Todas las asambleas</option>${asm.map((x) => `<option>${esc(x)}</option>`).join('')}</select><select aria-label="Clase de tipo"><option value="">Todos los tipos</option>${cl.map((x) => `<option>${x}</option>`).join('')}</select><span class="gris" role="status"></span></div><div class="lista"></div>`;
      const [a, c] = $$('select', raiz), q = $('input', raiz), lista = $('.lista', raiz);
      const dibujar = () => {
        const f = q.value.trim().toLowerCase();
        const ver = Object.entries(datos.tipos).filter(([n, t]) => (!f || n.toLowerCase().includes(f)) && (!a.value || t.as === a.value) && (!c.value || t.c === c.value));
        $('.filtros .gris', raiz).textContent = `${ver.length} tipos`;
        const grupos = [...datos.sistemas.map((s) => [s.id, s.t]), [null, 'Sin sistema asignado']];
        lista.innerHTML = grupos.map(([id, t]) => { const x = ver.filter(([, v]) => v.s === id); return x.length ? `<h3>${id ? `<a href="#/sistemas/${id}">${esc(t)}</a>` : esc(t)}</h3><ul class="clases">${x.map(([n, v]) => `<li>${aTipo(n)} <small>${v.c}, ${v.a.split('/').pop()}:${v.l}</small></li>`).join('')}</ul>` : ''; }).join('') || '<p class="gris">Ninguna clase coincide.</p>';
      };
      for (const e of [q, a, c]) e.addEventListener('input', dibujar);
      dibujar();
    },

    impacto(raiz) {
      const nombres = Object.keys(datos.tipos).sort();
      raiz.innerHTML = `<div class="filtros"><label>Sistema <select id="i-s"><option value="">Elegir…</option>${datos.sistemas.map((s) => `<option value="${s.id}">${esc(s.t)}</option>`).join('')}</select></label><label>o clase <select id="i-c"><option value="">Elegir…</option>${nombres.map((n) => `<option>${n}</option>`).join('')}</select></label></div><div class="res" aria-live="polite"></div>`;
      const s = $('#i-s', raiz), c = $('#i-c', raiz), res = $('.res', raiz);
      const cambiar = (v) => { location.hash = `#/impacto${v ? `/${v}` : ''}`; };
      s.addEventListener('change', () => cambiar(s.value));
      c.addEventListener('change', () => cambiar(c.value));
      const usos = (r) => { const u = [...new Map(r[3].map((x) => [x[0], x])).values()]; return u.length ? `<span class="pares">${u.slice(0, 4).map(([m, l]) => `${esc(m)}:${l}`).join(', ')}${u.length > 4 ? ` y ${u.length - 4} más` : ''}</span>` : ''; };

      function elegir(id) {
        s.value = sis.has(id) ? id : '';
        c.value = datos.tipos[id] ? id : '';
        if (!sis.has(id) && !datos.tipos[id]) { res.innerHTML = '<p class="gris">Todavía no elegiste nada.</p>'; return; }
        const base = new Set(sis.has(id) ? Object.keys(datos.tipos).filter((t) => datos.tipos[t].s === id) : nombres.filter((n) => n === id || n.startsWith(`${id}.`)));
        // Quien usa la clase a través de una interfaz no la nombra: se agrega aparte.
        const directos = new Map();
        const agregar = (r, via) => { if (base.has(r[0])) return; const x = directos.get(r[0]) ?? directos.set(r[0], { usos: [], via: new Set(), impl: false }).get(r[0]); x.usos.push(...r[3]); if (via) x.via.add(via); if (r[2].includes('implementa')) x.impl = true; };
        for (const t of base) {
          for (const r of entran.get(t) ?? []) agregar(r);
          for (const r of salen.get(t) ?? []) if (r[2].includes('implementa') && !base.has(r[1])) for (const u of entran.get(r[1]) ?? []) if (u[0] !== t) agregar(u, r[1]);
        }
        const vistos = new Set([...base, ...directos.keys()]), indirectos = [];
        let cola = [...directos.keys()];
        while (cola.length) {
          const sig = [];
          for (const t of cola) for (const r of entran.get(t) ?? []) if (!vistos.has(r[0])) { vistos.add(r[0]); indirectos.push(r[0]); sig.push(r[0]); }
          cola = sig;
        }
        const propios = new Set([...base].map((t) => datos.tipos[t].s));
        const sisDir = new Set([...directos.keys()].map((t) => datos.tipos[t].s).filter((x) => x && !propios.has(x)));
        const sisInd = new Set(indirectos.map((t) => datos.tipos[t].s).filter((x) => x && !sisDir.has(x) && !propios.has(x)));
        const tests = datos.tests.filter((t) => t[2].some((x) => base.has(x)));
        const docs = datos.docs.filter((d) => d[3].some((x) => base.has(x)));
        const escena = datos.escena.filter(([t]) => base.has(t));
        const titulo = sis.has(id) ? `el sistema «${sis.get(id).t}»` : id;
        const ls = (x) => [...x].map((y) => `<a href="#/sistemas/${y}">${esc(sis.get(y).t)}</a>`).join(', ') || '<span class="gris">ninguno</span>';
        res.innerHTML = `<h2>Si cambia ${esc(titulo)}</h2>
          <ul class="cifras"><li><b>${directos.size}</b>clases directas</li><li><b>${indirectos.length}</b>indirectas</li><li><b>${tests.length}</b>archivos de tests</li><li><b>${docs.length}</b>páginas de esta documentación</li></ul>
          <p><b>Sistemas afectados directamente:</b> ${ls(sisDir)}</p><p><b>Indirectamente:</b> ${ls(sisInd)}</p>
          ${escena.length ? `<div class="aviso"><b>Está en la escena.</b> ${escena.map(([t, o]) => `${aTipo(t)} en el objeto <code>${esc(o)}</code>`).join(', ')}. Renombrar un campo del Inspector pierde su valor.</div>` : ''}
          <h3>Quién la usa directamente</h3>${directos.size ? `<ul class="nivel">${[...directos].sort((x, y) => (x[0] < y[0] ? -1 : 1)).map(([t, x]) => `<li>${aTipo(t)}${x.impl ? ' <span class="aviso-t">la implementa</span>' : ''}${x.via.size ? ` <span class="gris">por ${[...x.via].map(aTipo).join(', ')}</span>` : ''}${usos([0, 0, 0, x.usos])}</li>`).join('')}</ul>` : '<p class="gris">Nadie la nombra en el código de producción.</p>'}
          ${indirectos.length ? `<details><summary>Ver las ${indirectos.length} indirectas</summary><p>${indirectos.sort().map(aTipo).join(' ')}</p></details>` : ''}
          <h3>Qué probar</h3>${tests.length ? `<ul class="nivel">${tests.map((t) => `<li><a href="${archUrl(t[0])}">${esc(t[0].split('/').pop().replace('.cs', ''))}</a> <span class="gris">${t[1]} casos</span></li>`).join('')}</ul>` : '<p class="aviso">Ningún test la nombra. Hay que comprobarla jugando.</p>'}
          <h3>Flujos y explicaciones que la mencionan</h3><p>${docs.map((d) => `<a href="${d[1]}">${esc(d[0])}</a>`).join(' · ') || '<span class="gris">ninguna</span>'}</p>`;
      }
      elegir(null);
      return { elegir };
    },
  };

  // ---------- búsqueda ----------
  const norm = (s) => s.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase();
  const PESO = { Sistema: 9, Sección: 9, Patrón: 7, Flujo: 7, clase: 6, interfaz: 6, struct: 5, enum: 5, Nota: 3, Apartado: 4, método: 3, propiedad: 2, evento: 3, archivo: 2, campo: 0, constante: 1, valor: 1 };
  const idx = busqueda.map(([t, k, u, extra, texto]) => ({ t, k, u, extra, texto, nt: norm(t), nc: norm(t.split('.').pop()), nx: norm(extra), nb: norm(texto) }));
  function buscar(q) {
    const ps = norm(q).split(/\s+/).filter(Boolean);
    if (!ps.length) return [];
    const r = [];
    for (const e of idx) {
      let s = 0;
      for (const p of ps) {
        const v = e.nt === p || e.nc === p ? 60 : e.nt.split(/[^a-z0-9_]+/).includes(p) ? 46 : e.nt.startsWith(p) || e.nc.startsWith(p) ? 40 : e.nt.includes(p) ? 26 : e.nx.includes(p) ? 20 : e.nb.includes(p) ? 6 : 0;
        if (!v) { s = 0; break; }
        s += v;
      }
      if (s) r.push([s + (PESO[e.k] ?? 0) - e.t.length / 40, e]);
    }
    return r.sort((a, b) => b[0] - a[0]).slice(0, 40).map((x) => x[1]);
  }
  const dlg = $('#buscador'), qi = $('#q'), caja = $('#resultados');
  let pos = 0;
  const resaltar = (t, q) => { let h = esc(t); for (const p of q.split(/\s+/).filter((x) => x.length > 1)) { const i = norm(h).indexOf(norm(p)); if (i >= 0 && norm(h).length === h.length && !/[&;]/.test(h)) { h = `${h.slice(0, i)}\u0001${h.slice(i, i + p.length)}\u0002${h.slice(i + p.length)}`; break; } } return h.replace('\u0001', '<mark>').replace('\u0002', '</mark>'); };
  const recorte = (e, q) => { const p = norm(q).split(/\s+/)[0], i = e.nb.indexOf(p); return i < 0 ? e.texto.slice(0, 110) : (i > 40 ? '…' : '') + e.texto.slice(Math.max(0, i - 40), i + 80); };
  function mostrar() {
    const q = qi.value.trim(), r = buscar(q);
    pos = 0;
    caja.innerHTML = !q ? '<p class="gris">Escribí el nombre de una clase, un método, un archivo, un patrón o un tema: «colisión», «guardar», «Step».</p>'
      : r.length ? r.map((e, i) => `<a role="option" href="${e.u}" aria-selected="${i === 0}"><span>${resaltar(e.t, q)}</span><small>${esc(e.k)}</small>${e.texto || e.extra ? `<small class="d">${esc(e.k === 'archivo' || e.k === 'Apartado' ? e.extra : recorte(e, q))}</small>` : ''}</a>`).join('') : `<p>Sin resultados para «${esc(q)}».</p>`;
    caja.scrollTop = 0;
  }
  const abrir = () => { if (!dlg.open) dlg.showModal(); qi.select(); mostrar(); };
  $('#b-buscar').addEventListener('click', abrir);
  qi.addEventListener('input', mostrar);
  dlg.addEventListener('click', (ev) => { if (ev.target === dlg || ev.target.closest('a')) dlg.close(); });
  dlg.addEventListener('keydown', (ev) => {
    const as = $$('a', caja);
    if (ev.key === 'Enter' && as[pos]) { ev.preventDefault(); location.hash = as[pos].getAttribute('href'); dlg.close(); }
    if (ev.key !== 'ArrowDown' && ev.key !== 'ArrowUp') return;
    ev.preventDefault();
    if (!as.length) return;
    as[pos].setAttribute('aria-selected', 'false');
    pos = (pos + (ev.key === 'ArrowDown' ? 1 : -1) + as.length) % as.length;
    as[pos].setAttribute('aria-selected', 'true');
    as[pos].scrollIntoView({ block: 'nearest' });
  });
  document.addEventListener('keydown', (ev) => {
    if (ev.target.matches?.('input,select,textarea')) return;
    if (ev.key === '/' || (ev.key.toLowerCase() === 'k' && (ev.ctrlKey || ev.metaKey))) { ev.preventDefault(); abrir(); }
    if (ev.key === 'Escape') menu(false);
  });

  addEventListener('hashchange', ir);
  ir();
})();
