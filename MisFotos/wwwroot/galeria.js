// Mis Fotos: cuadrícula justificada, barra de años, visor, selección y subida de fotos.
// Se piden todas las fotos en una lista ligera, se calcula dónde va cada una y solo se dibuja lo que se ve.
window.galeria = (() => {
    const strMeses = ["enero", "febrero", "marzo", "abril", "mayo", "junio", "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre"];
    const strDias = ["dom", "lun", "mar", "mié", "jue", "vie", "sáb"];
    const iAltoFila = 200, iHueco = 4, iAltoDia = 48, iHuecoDias = 24;
    const iconos = {
        lugar: "M12 2C8.13 2 5 5.13 5 9c0 5.25 7 13 7 13s7-7.75 7-13c0-3.87-3.13-7-7-7zm0 9.5a2.5 2.5 0 1 1 0-5 2.5 2.5 0 0 1 0 5z",
        marca: "M12 2a10 10 0 1 0 0 20 10 10 0 0 0 0-20zm-2 15-5-5 1.41-1.41L10 14.17l7.59-7.59L19 8l-9 9z",
        play: "M10 16.5l6-4.5-6-4.5v9zM12 2a10 10 0 1 0 0 20 10 10 0 0 0 0-20zm0 18a8 8 0 1 1 0-16 8 8 0 0 1 0 16z",
        movimiento: "M12 8a4 4 0 1 0 0 8 4 4 0 0 0 0-8zm0-3a7 7 0 1 0 0 14 7 7 0 0 0 0-14zm0 12.5a5.5 5.5 0 1 1 0-11 5.5 5.5 0 0 1 0 11z",
        estrella: "M12 17.27 18.18 21l-1.64-7.03L22 9.24l-7.19-.61L12 2 9.19 8.63 2 9.24l5.46 4.73L5.82 21z",
        estrellaVacia: "M22 9.24l-7.19-.62L12 2 9.19 8.63 2 9.24l5.46 4.73L5.82 21 12 17.27 18.18 21l-1.63-7.03L22 9.24zM12 15.4l-3.76 2.27 1-4.28-3.32-2.88 4.38-.38L12 6.1l1.71 4.04 4.38.38-3.32 2.88 1 4.28L12 15.4z",
        cerrar: "M19 6.41 17.59 5 12 10.59 6.41 5 5 6.41 10.59 12 5 17.59 6.41 19 12 13.41 17.59 19 19 17.59 13.41 12z",
        atras: "M20 11H7.83l5.59-5.59L12 4l-8 8 8 8 1.41-1.41L7.83 13H20v-2z",
        izquierda: "M15.41 7.41 14 6l-6 6 6 6 1.41-1.41L10.83 12z", derecha: "M10 6 8.59 7.41 13.17 12l-4.58 4.59L10 18l6-6z",
        info: "M11 7h2v2h-2zm0 4h2v6h-2zm1-9a10 10 0 1 0 0 20 10 10 0 0 0 0-20zm0 18a8 8 0 1 1 0-16 8 8 0 0 1 0 16z",
        papelera: "M16 9v10H8V9h8m-1.5-6h-5l-1 1H5v2h14V4h-3.5l-1-1zM18 7H6v12a2 2 0 0 0 2 2h8a2 2 0 0 0 2-2V7z",
        descargar: "M19 9h-4V3H9v6H5l7 7 7-7zm-8 2V5h2v6h1.17L12 13.17 9.83 11H11zm-6 7h14v2H5z",
        album: "M19 13h-6v6h-2v-6H5v-2h6V5h2v6h6v2z",
        archivar: "M20.54 5.23l-1.39-1.68A1.45 1.45 0 0 0 18 3H6c-.47 0-.88.21-1.16.55L3.46 5.23C3.17 5.57 3 6.02 3 6.5V19a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2V6.5c0-.48-.17-.93-.46-1.27zM6.24 5h11.52l.83 1H5.42l.82-1zM5 19V8h14v11H5zm8-9h-2v4H8l4 4 4-4h-3z",
        restaurar: "M13 3a9 9 0 0 0-9 9H1l3.89 3.89L9 12H6a7 7 0 1 1 2.05 4.94l-1.42 1.42A9 9 0 1 0 13 3zm-1 5v5l4.28 2.54.72-1.21-3.5-2.08V8z",
        fecha: "M19 4h-1V2h-2v2H8V2H6v2H5a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2V6a2 2 0 0 0-2-2zm0 16H5V10h14v10zm0-12H5V6h14v2z",
        quitar: "M7 11v2h10v-2H7zm5-9a10 10 0 1 0 0 20 10 10 0 0 0 0-20zm0 18a8 8 0 1 1 0-16 8 8 0 0 1 0 16z"
    };
    // Comentario: En el aspecto de iCloud las favoritas llevan corazón.
    const iconosICloud = { estrella: "M12 21.35l-1.45-1.32C5.4 15.36 2 12.28 2 8.5 2 5.42 4.42 3 7.5 3c1.74 0 3.41.81 4.5 2.09C13.09 3.81 14.76 3 16.5 3 19.58 3 22 5.42 22 8.5c0 3.78-3.4 6.86-8.55 11.54L12 21.35z", estrellaVacia: "M16.5 3c-1.74 0-3.41.81-4.5 2.09C10.91 3.81 9.24 3 7.5 3 4.42 3 2 5.42 2 8.5c0 3.78 3.4 6.86 8.55 11.54L12 21.35l1.45-1.32C18.6 15.36 22 12.28 22 8.5 22 5.42 19.58 3 16.5 3zm-4.4 15.55l-.1.1-.1-.1C7.14 14.24 4 11.39 4 8.5 4 6.5 5.5 5 7.5 5c1.54 0 3.04.99 3.57 2.36h1.87C13.46 5.99 14.96 5 16.5 5c2 0 3.5 1.5 3.5 3.5 0 2.89-3.14 5.74-7.9 10.05z" };
    const esICloud = () => document.documentElement.dataset.estilo === "icloud";
    const svg = n => `<svg viewBox="0 0 24 24" width="24" height="24" aria-hidden="true"><path fill="currentColor" d="${(esICloud() && iconosICloud[n]) || iconos[n]}"/></svg>`;

    // ===== Estado =====
    let caja = null, regla = null, barraSeleccion = null, visor = null;
    let vista = "fotos", idAlbum = 0, busqueda = "";
    let fotos = [], porId = new Map(), filas = [], dias = [], alto = 0;
    let fechaFlotante = null;
    let pintadas = new Map(), elegidas = new Set(), ultimaElegida = -1, turno = 0, pedido = 0;

    // ===== Utilidades =====
    function crear(etiqueta, clase, html) {
        const e = document.createElement(etiqueta);
        if (clase) e.className = clase;
        if (html) e.innerHTML = html;
        return e;
    }
    function boton(icono, titulo, alPulsar) {
        const b = crear("button", "redondo", svg(icono));
        b.title = titulo; b.setAttribute("aria-label", titulo); b.onclick = alPulsar;
        return b;
    }
    async function pedir(url, datos) {
        const r = await fetch(url, datos === undefined ? {} : { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify(datos) });
        if (!r.ok) throw new Error((r.status === 400 && await r.text()) || "No se ha podido hacer. ¿Sigue Mis Fotos en marcha?");
        return r.headers.get("content-type")?.includes("json") ? r.json() : null;
    }
    function aviso(texto, etiqueta, alPulsar) {
        document.getElementById("aviso")?.remove();
        const a = crear("div"); a.id = "aviso"; a.setAttribute("role", "status"); a.textContent = texto;
        if (etiqueta) { const b = crear("button"); b.textContent = etiqueta; b.onclick = () => { a.remove(); alPulsar(); }; a.append(b); }
        document.body.append(a);
        setTimeout(() => a.remove(), 6000);
    }
    const fechaLocal = t => new Date(t.length === 16 ? t + ":00" : t);
    function textoDia(dia) {
        const f = fechaLocal(dia + "T00:00"), hoy = new Date(); hoy.setHours(0, 0, 0, 0);
        const iDias = Math.round((hoy - f) / 864e5);
        if (iDias === 0) return "Hoy";
        if (iDias === 1) return "Ayer";
        const t = `${strDias[f.getDay()]}, ${f.getDate()} ${strMeses[f.getMonth()].slice(0, 3)}${f.getFullYear() === hoy.getFullYear() ? "" : " " + f.getFullYear()}`;
        return t[0].toUpperCase() + t.slice(1);
    }
    const duracion = s => s >= 3600 ? `${Math.floor(s / 3600)}:${String(Math.floor(s % 3600 / 60)).padStart(2, "0")}:${String(s % 60).padStart(2, "0")}` : `${Math.floor(s / 60)}:${String(s % 60).padStart(2, "0")}`;

    // Comentario: Ventana propia. Devuelve lo que se elija o null.
    function ventana(titulo, montar) {
        return new Promise(resolver => {
            const d = crear("dialog", "ventana"); const h = crear("h2"); h.textContent = titulo; d.append(h);
            let resultado = null;
            montar(d, valor => { resultado = valor; d.close(); });
            d.onclose = () => { d.remove(); resolver(resultado); };
            d.onkeydown = e => e.stopPropagation();
            document.body.append(d); d.showModal();
        });
    }
    function pieVentana(d, texto, aceptar, cerrar) {
        const p = crear("div", "fila"), no = crear("button", "boton"), si = crear("button", "boton principal");
        no.textContent = "Cancelar"; si.textContent = texto; no.onclick = () => cerrar(null); si.onclick = aceptar;
        p.append(no, si); d.append(p);
    }

    // ===== Carga y colocación =====
    async function iniciar(v, album, q) {
        cerrar();
        vista = v; idAlbum = album; busqueda = q;
        caja = document.getElementById("galeria");
        if (!caja) return;
        window.scrollTo(0, 0);
        if (vista === "mapa") montarMapa(); else caja.onclick = pulsar;
        await recargar();
    }
    async function recargar() {
        const iPedido = ++pedido;
        let lista;
        try { lista = await pedir(`api/linea?vista=${vista}&album=${idAlbum}&q=${encodeURIComponent(busqueda)}`); }
        catch (e) { aviso(e.message); return; }
        if (iPedido !== pedido || !caja) return;
        fotos = lista.map(f => ({ id: f[0], fecha: f[1], dia: f[1].slice(0, 10), prop: f[2], video: f[3] === 1, dur: f[4], fav: f[5] === 1, mov: f[6], lat: f[7], lon: f[8] }));
        if (vista === "mapa") { situadas = fotos; encuadrar(); }
        colocar();
    }
    // Comentario: Quita fotos de la vista sin volver a pedirlo todo.
    function quitar(ids) { situadas = situadas.filter(f => !ids.has(f.id)); fotos = fotos.filter(f => !ids.has(f.id)); colocar(); }

    function colocar() {
        if (!caja) return;
        if (vista === "mapa") { porId = new Map(fotos.map((f, i) => [f.id, i])); pintarGrupos(); if (panelGrupo) pintarPanel(panelGrupo.querySelector(".lista").scrollTop); return; }
        for (const e of pintadas.values()) e.remove();
        pintadas.clear(); caja.replaceChildren(); regla?.remove(); regla = null; fechaFlotante?.remove(); fechaFlotante = null;
        porId = new Map(fotos.map((f, i) => [f.id, i]));
        for (const id of elegidas) if (!porId.has(id)) elegidas.delete(id);
        filas = []; dias = []; alto = 0;
        if (fotos.length === 0) { vacio(); pintarSeleccion(); return; }

        caja.classList.toggle("principal", vista === "fotos");
        const ancho = caja.clientWidth;
        if (esICloud()) { colocarCuadrados(ancho); return; }
        let y = 0, xLibre = 0, yLinea = 0, bLinea = false;
        for (let i = 0; i < fotos.length;) {
            let j = i, suma = 0;
            while (j < fotos.length && fotos[j].dia === fotos[i].dia) suma += fotos[j++].prop;
            const n = j - i, natural = suma * iAltoFila + (n - 1) * iHueco;
            // Comentario: Los días con pocas fotos comparten línea, como en Google Fotos.
            if (natural <= ancho) {
                if (!bLinea || xLibre + natural > ancho) { if (bLinea) y = yLinea + iAltoDia + iAltoFila + iHueco; yLinea = y; xLibre = 0; bLinea = true; }
                dias.push({ dia: fotos[i].dia, desde: i, hasta: j, x: xLibre, y: yLinea, ancho: Math.max(natural, 60) });
                fila(i, j, xLibre, yLinea + iAltoDia, iAltoFila);
                xLibre += Math.max(natural, 120) + iHuecoDias;
            } else {
                if (bLinea) { y = yLinea + iAltoDia + iAltoFila + iHueco; bLinea = false; }
                dias.push({ dia: fotos[i].dia, desde: i, hasta: j, x: 0, y, ancho });
                y += iAltoDia;
                let a = i;
                while (a < j) {
                    let b = a, s = 0;
                    while (b < j && s * iAltoFila + (b - a - 1) * iHueco < ancho) s += fotos[b++].prop;
                    const justo = (ancho - (b - a - 1) * iHueco) / s;
                    const h = b === j ? Math.min(justo, iAltoFila) : justo;
                    fila(a, b, 0, y, h);
                    y += h + iHueco; a = b;
                }
            }
            i = j;
        }
        if (bLinea) y = yLinea + iAltoDia + iAltoFila + iHueco;
        alto = y;
        caja.style.height = alto + 60 + "px";
        montarRegla(); pintar(); pintarSeleccion();
    }
    // Comentario: Aspecto de iCloud: fotos cuadradas y seguidas, sin separar por días.
    function colocarCuadrados(ancho) {
        const n = Math.max(3, Math.round(ancho / 165)), hueco = 2, lado = (ancho - hueco * (n - 1)) / n;
        fotos.forEach((f, i) => {
            f.x = (i % n) * (lado + hueco); f.y = Math.floor(i / n) * (lado + hueco); f.w = f.h = lado;
            if (i % n === 0) filas.push({ y: f.y, h: lado, desde: i, hasta: Math.min(i + n, fotos.length) });
            if (i === 0 || f.dia !== fotos[i - 1].dia) dias.push({ dia: f.dia, desde: i, hasta: fotos.length, x: f.x, y: f.y, ancho: lado });
        });
        alto = filas.length * (lado + hueco);
        caja.style.height = alto + 60 + "px";
        fechaFlotante = crear("div"); fechaFlotante.id = "fecha-flotante"; document.body.append(fechaFlotante);
        montarRegla(); pintar(); pintarSeleccion();
    }
    function moverFecha() {
        if (!fechaFlotante) return;
        const y = window.scrollY - caja.offsetTop + 130, f = filas[Math.min(primera(filas, Math.max(0, y)), filas.length - 1)];
        fechaFlotante.hidden = vista !== "fotos" && window.scrollY < caja.offsetTop - 64;
        const d = fechaLocal(fotos[f.desde].dia + "T00:00");
        fechaFlotante.textContent = `${d.getDate()} de ${strMeses[d.getMonth()]} de ${d.getFullYear()}`;
    }
    // Comentario: Cambia entre los dos aspectos y se queda en la misma foto. Se recuerda en el navegador.
    function cambiarEstilo(estilo) {
        if (document.documentElement.dataset.estilo === estilo) return;
        const f = caja && vista !== "mapa" && window.scrollY > 50 ? fotos[filas[primera(filas, window.scrollY - caja.offsetTop + 70)]?.desde] : null;
        document.documentElement.dataset.estilo = estilo;
        try { localStorage.setItem("estilo", estilo); } catch { }
        if (!caja || vista === "mapa") return;
        colocar();
        window.scrollTo(0, f ? f.y + caja.offsetTop - 130 : 0);
    }
    function fila(desde, hasta, x, y, h) {
        for (let k = desde; k < hasta; k++) {
            const f = fotos[k]; f.x = x; f.y = y; f.w = f.prop * h; f.h = h;
            x += f.w + iHueco;
        }
        filas.push({ y, h, desde, hasta });
    }
    function vacio() {
        const textos = {
            fotos: ["Aquí van a estar todas tus fotos", "Pulsa «Subir», arrastra fotos a esta ventana o ve a «Importar» para traer tu Takeout."],
            papelera: ["La papelera está vacía", ""], favoritas: ["Sin favoritas todavía", "Pulsa la estrella en una foto para tenerla aquí."],
            revisar: ["Todas las fotos tienen fecha", ""], buscar: ["No hay resultados", "Prueba con un mes y un año, el nombre de un álbum o el de un archivo."],
            album: ["Este álbum está vacío", "Arrastra fotos aquí, o selecciónalas en «Fotos» y añádelas."], archivo: ["No hay nada archivado", ""], videos: ["No hay vídeos", ""]
        }[vista];
        const v = crear("div", "vacio"), h = crear("h2"), p = crear("p"); h.textContent = textos[0]; p.textContent = textos[1]; v.append(h, p);
        caja.style.height = "auto"; caja.append(v);
    }

    // ===== Dibujo: solo lo que se ve y un poco más =====
    function pintar() {
        turno = 0;
        if (!caja || vista === "mapa" || fotos.length === 0) return;
        const arriba = window.scrollY - caja.offsetTop, margen = 700, desde = arriba - margen, hasta = arriba + innerHeight + margen;
        const visibles = new Set();
        for (let i = primera(filas, desde); i < filas.length && filas[i].y < hasta; i++)
            for (let k = filas[i].desde; k < filas[i].hasta; k++) {
                const f = fotos[k], clave = "f" + f.id; visibles.add(clave);
                if (!pintadas.has(clave)) { const e = pintarFoto(f); pintadas.set(clave, e); caja.append(e); }
            }
        if (!esICloud()) for (const d of dias) {
            if (d.y + iAltoDia < desde) continue;
            if (d.y > hasta) break;
            const clave = "d" + d.desde; visibles.add(clave);
            if (!pintadas.has(clave)) { const e = pintarDia(d); pintadas.set(clave, e); caja.append(e); }
        }
        for (const [clave, e] of pintadas) if (!visibles.has(clave)) { e.querySelector("img")?.removeAttribute("src"); e.remove(); pintadas.delete(clave); }
        moverMarcador(); moverFecha();
    }
    function primera(lista, y) {
        let a = 0, b = lista.length;
        while (a < b) { const m = (a + b) >> 1; if (lista[m].y + lista[m].h < y) a = m + 1; else b = m; }
        return a;
    }
    function pintarFoto(f) {
        const e = crear("div", "foto" + (elegidas.has(f.id) ? " elegida" : ""));
        e.dataset.id = f.id; e.tabIndex = 0;
        e.setAttribute("role", "button"); e.setAttribute("aria-label", `${f.video ? "Vídeo" : "Foto"} del ${textoDia(f.dia)}`);
        e.style.cssText = `left:${f.x}px;top:${f.y}px;width:${f.w}px;height:${f.h}px`;
        const img = crear("img"); img.alt = ""; img.decoding = "async"; img.draggable = false; img.src = `miniatura/${f.id}`; img.onerror = () => { img.style.visibility = "hidden"; };
        const m = crear("button", "marcar", svg("marca")); m.title = "Seleccionar"; m.tabIndex = -1;
        e.append(img, m);
        if (f.video) e.append(crear("span", "etiqueta", duracion(f.dur) + svg("play")));
        else if (f.mov) e.append(crear("span", "etiqueta", svg("movimiento")));
        if (f.fav) e.append(crear("span", "estrella", svg("estrella")));
        return e;
    }
    function pintarDia(d) {
        const e = crear("div", "dia"), b = crear("button", "", svg("marca")), t = crear("span");
        e.dataset.desde = d.desde; e.style.cssText = `left:${d.x}px;top:${d.y}px;max-width:${Math.max(d.ancho, 120)}px`;
        t.textContent = textoDia(d.dia); b.title = "Seleccionar el día"; e.append(b, t); marcarDia(e, d);
        return e;
    }
    function marcarDia(e, d) { e.classList.toggle("elegido", fotos.slice(d.desde, d.hasta).every(f => elegidas.has(f.id))); }

    // ===== Barra de años =====
    function montarRegla() {
        if (alto < innerHeight) return;
        regla = crear("div"); regla.id = "regla"; regla.title = "";
        const h = innerHeight - 80; let anioAntes = "", mesAntes = "", yAntes = -99;
        for (const d of dias) {
            const mes = d.dia.slice(0, 7), anio = d.dia.slice(0, 4), y = d.y / alto * h;
            if (mes === mesAntes) continue;
            mesAntes = mes;
            if (anio !== anioAntes) {
                anioAntes = anio;
                if (y - yAntes > 16) { const s = crear("span"); s.textContent = anio; s.style.top = y + 8 + "px"; regla.append(s); yAntes = y; continue; }
            }
            if (y - yAntes > 14) { const p = crear("i"); p.style.top = y + 8 + "px"; regla.append(p); if (y - yAntes > 28) yAntes = y - 14; }
        }
        const marcador = crear("div", "marcador"), globo = crear("div", "globo"); regla.append(marcador, globo);
        const mover = e => {
            const parte = Math.min(1, Math.max(0, (e.clientY - regla.getBoundingClientRect().top) / regla.clientHeight));
            const y = parte * alto; let d = dias[0];
            for (const otro of dias) { if (otro.y > y) break; d = otro; }
            globo.textContent = `${strMeses[+d.dia.slice(5, 7) - 1].slice(0, 3)} ${d.dia.slice(0, 4)}`;
            globo.style.top = parte * regla.clientHeight + "px";
            if (regla.classList.contains("arrastrando")) window.scrollTo(0, y);
        };
        regla.onpointerdown = e => { regla.setPointerCapture(e.pointerId); regla.classList.add("arrastrando"); mover(e); };
        regla.onpointermove = mover;
        regla.onpointerup = regla.onpointercancel = () => regla.classList.remove("arrastrando");
        document.body.append(regla);
    }
    function moverMarcador() {
        const m = regla?.querySelector(".marcador");
        if (m) m.style.top = Math.min(1, window.scrollY / alto) * regla.clientHeight + "px";
    }

    // ===== Mapa =====
    let mapaGrande = null, mapaInfo = null, capaGrupos = null, situadas = [], ultimaVista = null, panelGrupo = null;
    function crearMapa(e) {
        const m = L.map(e, { zoomControl: false, worldCopyJump: true, minZoom: 2 });
        L.control.zoom({ position: "bottomright", zoomInTitle: "Acercar", zoomOutTitle: "Alejar" }).addTo(m);
        L.tileLayer("https://tile.openstreetmap.org/{z}/{x}/{y}.png", { maxZoom: 19, attribution: '&copy; <a href="https://www.openstreetmap.org/copyright" target="_blank" rel="noreferrer">OpenStreetMap</a>' }).addTo(m);
        return m;
    }
    function montarMapa() {
        caja.classList.add("mapa-grande");
        mapaGrande = crearMapa(caja).setView(ultimaVista?.centro ?? [40, -4], ultimaVista?.zoom ?? 5);
        capaGrupos = L.layerGroup().addTo(mapaGrande);
        mapaGrande.on("moveend", pintarGrupos);
    }
    function encuadrar() {
        if (situadas.length === 0) { aviso("Ninguna foto trae el lugar guardado todavía."); return; }
        if (!ultimaVista) mapaGrande.fitBounds(situadas.map(f => [f.lat, f.lon]), { padding: [60, 60], maxZoom: 15 });
    }
    // Comentario: Junta las fotos que caen en la misma casilla de la pantalla y enseña la más reciente con el total.
    function pintarGrupos() {
        if (!mapaGrande || visor) return;
        capaGrupos.clearLayers();
        const z = mapaGrande.getZoom(), limites = mapaGrande.getBounds().pad(.2), casillas = new Map();
        for (const f of situadas) {
            if (!limites.contains([f.lat, f.lon])) continue;
            const p = mapaGrande.project([f.lat, f.lon], z), clave = `${Math.floor(p.x / 84)},${Math.floor(p.y / 84)}`;
            if (casillas.has(clave)) casillas.get(clave).push(f); else casillas.set(clave, [f]);
        }
        for (const grupo of casillas.values()) {
            const n = grupo.length, img = `<img src="miniatura/${grupo[0].id}" alt="" draggable="false">`;
            const lugar = [grupo.reduce((s, f) => s + f.lat, 0) / n, grupo.reduce((s, f) => s + f.lon, 0) / n];
            L.marker(lugar, { title: n === 1 ? textoDia(grupo[0].dia) : `${n} fotos`, icon: L.divIcon({ className: "grupo", html: img + (n > 1 ? `<b>${n.toLocaleString("es-ES")}</b>` : ""), iconSize: [64, 64] }) })
                .on("click", () => abrirGrupo(grupo)).addTo(capaGrupos);
        }
    }
    // Comentario: Una foto suelta se abre; un grupo enseña todas sus fotos en un panel, con el mapa al lado.
    function abrirGrupo(grupo) {
        fotos = grupo; porId = new Map(fotos.map((f, i) => [f.id, i]));
        if (grupo.length === 1) { cerrarPanel(); abrir(0); } else pintarPanel(0);
    }
    function cerrarPanel() { panelGrupo?.remove(); panelGrupo = null; }
    function pintarPanel(iScroll) {
        cerrarPanel();
        if (fotos.length === 0) return;
        panelGrupo = crear("section"); panelGrupo.id = "grupo"; panelGrupo.setAttribute("aria-label", "Fotos de esta zona");
        const cabecera = crear("header"), textos = crear("div"), t = crear("h2"), fechas = crear("small"), lista = crear("div", "lista");
        t.textContent = `${fotos.length.toLocaleString("es-ES")} ${fotos.length === 1 ? "elemento" : "elementos"}`;
        const mes = f => `${strMeses[+f.dia.slice(5, 7) - 1].slice(0, 3)} ${f.dia.slice(0, 4)}`, primero = mes(fotos[fotos.length - 1]), ultimo = mes(fotos[0]);
        fechas.textContent = primero === ultimo ? primero : `${primero} – ${ultimo}`;
        textos.append(t, fechas);
        cabecera.append(textos, boton("lugar", "Acercar el mapa a esta zona", () => mapaGrande.fitBounds(fotos.map(f => [f.lat, f.lon]), { padding: [80, 80], maxZoom: 17 })), boton("cerrar", "Cerrar", cerrarPanel));
        panelGrupo.append(cabecera, lista); document.body.append(panelGrupo);
        // Comentario: Se van añadiendo por tandas al bajar, por si el grupo tiene miles.
        let n = 0, dia = "";
        const tanda = () => {
            for (const hasta = Math.min(n + 200, fotos.length); n < hasta; n++) {
                const f = fotos[n], i = n;
                if (f.dia !== dia) { dia = f.dia; const h = crear("h3"); h.textContent = textoDia(dia); lista.append(h); }
                const b = crear("button", "mini"), img = crear("img"); img.alt = ""; img.loading = "lazy"; img.src = `miniatura/${f.id}`;
                b.setAttribute("aria-label", `${f.video ? "Vídeo" : "Foto"} del ${textoDia(f.dia)}`); b.append(img);
                if (f.video) b.append(crear("span", "", duracion(f.dur) + svg("play")));
                b.onclick = () => abrir(i); lista.append(b);
            }
        };
        const llenar = () => { while (n < fotos.length && lista.scrollTop + lista.clientHeight + 800 > lista.scrollHeight) tanda(); };
        lista.onscroll = llenar; llenar();
        while (n < fotos.length && lista.scrollHeight < iScroll + lista.clientHeight) tanda();
        lista.scrollTop = iScroll;
    }

    // ===== Selección =====
    function pulsar(e) {
        const dia = e.target.closest(".dia button");
        if (dia) {
            const d = dias.find(x => x.desde === +dia.parentElement.dataset.desde), lista = fotos.slice(d.desde, d.hasta), bTodas = lista.every(f => elegidas.has(f.id));
            for (const f of lista) bTodas ? elegidas.delete(f.id) : elegidas.add(f.id);
            pintarSeleccion(); return;
        }
        const foto = e.target.closest(".foto");
        if (!foto) return;
        const i = porId.get(+foto.dataset.id);
        if (e.target.closest(".marcar") || elegidas.size > 0) elegir(i, e.shiftKey); else abrir(i);
    }
    function elegir(i, bTramo) {
        const id = fotos[i].id;
        if (bTramo && ultimaElegida >= 0) for (let k = Math.min(i, ultimaElegida); k <= Math.max(i, ultimaElegida); k++) elegidas.add(fotos[k].id);
        else elegidas.has(id) ? elegidas.delete(id) : elegidas.add(id);
        ultimaElegida = i; pintarSeleccion();
    }
    function soltarSeleccion() { elegidas.clear(); ultimaElegida = -1; pintarSeleccion(); }
    function pintarSeleccion() {
        caja?.classList.toggle("seleccionando", elegidas.size > 0);
        for (const [clave, e] of pintadas) {
            if (clave[0] === "f") e.classList.toggle("elegida", elegidas.has(+e.dataset.id));
            else marcarDia(e, dias.find(d => d.desde === +e.dataset.desde));
        }
        barraSeleccion?.remove(); barraSeleccion = null;
        if (elegidas.size === 0) return;
        barraSeleccion = crear("div"); barraSeleccion.id = "seleccion";
        const t = crear("b"); t.textContent = elegidas.size === 1 ? "1 seleccionada" : `${elegidas.size} seleccionadas`;
        barraSeleccion.append(boton("cerrar", "Quitar selección", soltarSeleccion), t);
        const ids = () => [...elegidas];
        if (vista === "papelera") {
            barraSeleccion.append(boton("restaurar", "Restaurar", () => accion(ids(), "restaurar", "", "Restauradas", true)), boton("papelera", "Eliminar para siempre", () => borrar(ids())));
        } else {
            const bFavoritas = ids().every(id => fotos[porId.get(id)].fav);
            barraSeleccion.append(boton("album", "Añadir a un álbum", () => alAlbum(ids())),
                boton(bFavoritas ? "estrella" : "estrellaVacia", bFavoritas ? "Quitar de favoritas" : "Marcar como favoritas", () => favorita(ids(), !bFavoritas)),
                boton("descargar", "Descargar", () => descargar(ids())), boton("fecha", "Cambiar fecha", () => cambiarFecha(ids())));
            if (vista === "album") barraSeleccion.append(boton("quitar", "Quitar del álbum", () => accion(ids(), "album_quitar", String(idAlbum), "Quitadas del álbum", true)));
            barraSeleccion.append(vista === "archivo" ? boton("restaurar", "Desarchivar", () => accion(ids(), "archivar", "0", "Desarchivadas", true)) : boton("archivar", "Archivar", () => accion(ids(), "archivar", "1", "Archivadas", vista === "fotos" || vista === "videos")),
                boton("papelera", "Mover a la papelera", () => aPapelera(ids())));
        }
        document.body.append(barraSeleccion);
    }

    // ===== Acciones =====
    async function accion(ids, nombre, valor, texto, bQuitar) {
        try { await pedir("api/accion", { arrIds: ids, strAccion: nombre, strValor: valor }); }
        catch (e) { aviso(e.message); return false; }
        elegidas.clear();
        if (bQuitar) quitar(new Set(ids)); else pintarSeleccion();
        if (texto) aviso(texto);
        return true;
    }
    async function aPapelera(ids) {
        if (await accion(ids, "papelera", "", "", true))
            aviso(ids.length === 1 ? "Movida a la papelera" : `${ids.length} movidas a la papelera`, "Deshacer", async () => { await accion(ids, "restaurar", "", "", false); recargar(); });
    }
    async function borrar(ids) {
        const si = await ventana("¿Eliminar para siempre?", (d, cerrar) => {
            const p = crear("p"); p.textContent = `Se ${ids.length === 1 ? "borra 1 archivo" : `borran ${ids.length} archivos`} del disco. No se puede deshacer.`; d.append(p);
            pieVentana(d, "Eliminar", () => cerrar(true), cerrar);
        });
        if (si) { await accion(ids, "borrar", "", "Eliminadas", false); recargar(); }
        return si;
    }
    async function favorita(ids, bPoner) {
        if (!await accion(ids, "favorita", bPoner ? "1" : "0", "", false)) return;
        for (const id of ids) {
            const f = fotos[porId.get(id)]; if (!f) continue;
            f.fav = bPoner;
            const e = pintadas.get("f" + id); if (e) { const n = pintarFoto(f); e.replaceWith(n); pintadas.set("f" + id, n); }
        }
        if (vista === "favoritas" && !bPoner && !visor) quitar(new Set(ids));
    }
    async function alAlbum(ids) {
        const lista = await pedir("api/albumes").catch(() => []);
        const elegido = await ventana("Añadir a un álbum", (d, cerrar) => {
            const l = crear("div", "lista"), campo = crear("input"); campo.placeholder = "Álbum nuevo"; campo.setAttribute("aria-label", "Nombre del álbum nuevo");
            for (const a of lista) { const b = crear("button"); b.textContent = a.nombre; b.onclick = () => cerrar(a); l.append(b); }
            const nuevo = () => campo.value.trim() && cerrar({ nombre: campo.value.trim() });
            campo.onkeydown = e => { if (e.key === "Enter") nuevo(); };
            d.append(l, campo); pieVentana(d, "Crear y añadir", nuevo, cerrar);
        });
        if (!elegido) return;
        try {
            if (elegido.id) await pedir("api/accion", { arrIds: ids, strAccion: "album_anadir", strValor: String(elegido.id) });
            else await pedir("api/albumes", { strNombre: elegido.nombre, arrIds: ids });
            if (!visor) soltarSeleccion();
            aviso(`Añadido a «${elegido.nombre}»`);
        } catch (e) { aviso(e.message); }
    }
    async function cambiarFecha(ids) {
        const nueva = await ventana("Cambiar fecha y hora", (d, cerrar) => {
            const campo = crear("input"); campo.type = "datetime-local"; campo.value = fotos[porId.get(ids[0])].fecha; campo.setAttribute("aria-label", "Fecha y hora"); d.append(campo);
            pieVentana(d, "Guardar", () => campo.value && cerrar(campo.value), cerrar);
        });
        if (nueva && await accion(ids, "fecha", nueva, "Fecha cambiada", false)) { cerrarVisor(); recargar(); }
    }
    async function descargar(ids) {
        try {
            location.href = ids.length === 1 ? `descargar/${ids[0]}` : `descarga/${(await pedir("api/descarga", ids)).clave}`;
        } catch (e) { aviso(e.message); }
    }

    // ===== Visor =====
    let actual = -1, zoom = 1, dx = 0, dy = 0, bInfo = false;
    function abrir(i) {
        actual = i;
        visor = crear("div"); visor.id = "visor"; visor.setAttribute("role", "dialog"); visor.setAttribute("aria-label", "Visor");
        document.body.append(visor); document.body.style.overflow = "hidden";
        history.pushState({ visor: true }, "");
        mostrar();
    }
    function cerrarVisor(bDesdeAtras) {
        if (!visor) return;
        visor.querySelector("video")?.pause();
        mapaInfo?.remove(); mapaInfo = null;
        visor.remove(); visor = null; document.body.style.overflow = "";
        if (bDesdeAtras !== true && history.state?.visor) history.back();
        if (vista === "mapa") { pintarGrupos(); return; }
        const f = fotos[actual];
        if (f && caja) {
            const y = f.y + caja.offsetTop;
            if (y < scrollY + 64 || y + f.h > scrollY + innerHeight) window.scrollTo(0, y - innerHeight / 3);
        }
    }
    function mostrar() {
        const f = fotos[actual];
        if (!f) { cerrarVisor(); return; }
        zoom = 1; dx = dy = 0; mapaInfo?.remove(); mapaInfo = null;
        visor.querySelector("video")?.pause();
        const lienzo = crear("div", "lienzo"), arriba = crear("div", "arriba");
        arriba.append(boton("atras", "Volver", cerrarVisor), crear("span", "hueco"));
        if (f.mov) arriba.append(boton("movimiento", "Reproducir foto en movimiento", () => ponerVideo(lienzo, f.mov, true)));
        if (vista === "papelera") {
            arriba.append(boton("restaurar", "Restaurar", async () => { await accion([f.id], "restaurar", "", "Restaurada", true); seguir(); }),
                boton("papelera", "Eliminar para siempre", async () => { if (await borrar([f.id])) cerrarVisor(); }));
        } else {
            arriba.append(boton(f.fav ? "estrella" : "estrellaVacia", f.fav ? "Quitar de favoritas" : "Marcar como favorita", async () => { await favorita([f.id], !f.fav); mostrar(); }),
                boton("album", "Añadir a un álbum", () => alAlbum([f.id])), boton("fecha", "Cambiar fecha", () => cambiarFecha([f.id])), boton("descargar", "Descargar original", () => descargar([f.id])),
                boton("info", "Información", () => { bInfo = !bInfo; mostrar(); }), boton("papelera", "Mover a la papelera", async () => { await aPapelera([f.id]); seguir(); }));
        }
        lienzo.append(arriba);
        if (actual > 0) lienzo.append(lado("izq", "izquierda", "Anterior", -1));
        if (actual < fotos.length - 1) lienzo.append(lado("der", "derecha", "Siguiente", 1));
        visor.replaceChildren(lienzo);
        if (f.video) ponerVideo(lienzo, f.id, false); else ponerImagen(lienzo, f);
        if (esICloud()) ponerTira(lienzo);
        if (bInfo) ponerInfo(f);
        // Comentario: Deja cargadas las de al lado para pasar sin esperas.
        for (const k of [actual + 1, actual - 1]) if (fotos[k] && !fotos[k].video) new Image().src = `ver/${fotos[k].id}`;
    }
    // Comentario: Tira de miniaturas de abajo, con la foto actual en el centro.
    function ponerTira(lienzo) {
        const tira = crear("div", "tira");
        for (let k = actual - 12; k <= actual + 12; k++) {
            const b = crear("button", k === actual ? "actual" : ""), otra = fotos[k]; b.tabIndex = -1;
            if (otra) { const img = crear("img"); img.alt = ""; img.src = `miniatura/${otra.id}`; b.append(img); b.onclick = () => mover(k - actual); } else b.disabled = true;
            tira.append(b);
        }
        lienzo.append(tira);
    }
    function seguir() { if (actual >= fotos.length) actual = fotos.length - 1; if (visor) mostrar(); }
    function mover(n) { if (fotos[actual + n]) { actual += n; mostrar(); } }
    function lado(clase, icono, titulo, n) { const b = crear("button", "lado " + clase, svg(icono)); b.title = titulo; b.setAttribute("aria-label", titulo); b.onclick = () => mover(n); return b; }
    function ponerImagen(lienzo, f) {
        const img = crear("img"); img.alt = `Foto del ${textoDia(f.dia)}`; img.draggable = false;
        // Comentario: Primero la miniatura, que ya está, y encima la grande cuando llega.
        img.src = `miniatura/${f.id}`;
        const grande = new Image(); grande.src = `ver/${f.id}`;
        grande.onload = () => { img.src = grande.src; };
        grande.onerror = () => { const m = crear("div", "mensaje"); m.textContent = "Esta foto no se puede abrir aquí. Puedes descargar el original."; lienzo.append(m); };
        const aplicar = () => { img.style.transform = `translate(${dx}px,${dy}px) scale(${zoom})`; img.classList.toggle("ampliada", zoom > 1); };
        lienzo.onwheel = e => { e.preventDefault(); zoom = Math.min(8, Math.max(1, zoom * (e.deltaY < 0 ? 1.2 : 1 / 1.2))); if (zoom === 1) dx = dy = 0; aplicar(); };
        img.ondblclick = () => { zoom = zoom > 1 ? 1 : 2.5; dx = dy = 0; aplicar(); };
        img.onpointerdown = e => { if (zoom === 1) return; img.setPointerCapture(e.pointerId); img.onpointermove = m => { dx += m.movementX; dy += m.movementY; aplicar(); }; };
        img.onpointerup = img.onpointercancel = () => { img.onpointermove = null; };
        lienzo.prepend(img);
    }
    function ponerVideo(lienzo, id, bMovimiento) {
        lienzo.querySelector("video")?.remove();
        const v = crear("video"); v.controls = !bMovimiento; v.autoplay = true; v.playsInline = true; v.src = `original/${id}`; v.style.zIndex = 1;
        if (bMovimiento) v.onended = () => v.remove();
        const convertir = async () => {
            v.onerror = v.onloadedmetadata = null;
            const m = crear("div", "mensaje"); m.textContent = "Preparando el vídeo para verlo aquí..."; lienzo.append(m);
            const r = await fetch(`video/${id}`, { method: "GET", headers: { Range: "bytes=0-0" } }).catch(() => null);
            if (r?.ok) { m.remove(); v.src = `video/${id}`; v.play().catch(() => { }); }
            else { m.textContent = "Este vídeo no se puede reproducir. Puedes descargar el original."; }
        };
        v.onerror = convertir;
        // Comentario: Si el navegador solo entiende el sonido, no hay imagen: también se convierte.
        v.onloadedmetadata = () => { if (v.videoWidth === 0) convertir(); };
        lienzo.append(v);
    }
    async function ponerInfo(f) {
        const panel = crear("aside"); visor.append(panel);
        const d = await pedir(`api/foto/${f.id}`).catch(() => null);
        if (!d || !panel.isConnected) return;
        const h = crear("h2"), lista = crear("dl"); h.textContent = "Información"; panel.append(h, lista);
        const dato = (titulo, ...contenido) => { const t = crear("dt"), x = crear("dd"); t.textContent = titulo; x.append(...contenido); lista.append(t, x); };
        const fecha = fechaLocal(d.fecha);
        dato("FECHA", `${fecha.toLocaleDateString("es-ES", { weekday: "long", day: "numeric", month: "long", year: "numeric" })}, ${fecha.toLocaleTimeString("es-ES", { hour: "2-digit", minute: "2-digit" })}${d.fiable ? "" : " (sin confirmar)"}`);
        if (d.descripcion) dato("DESCRIPCIÓN", d.descripcion);
        dato("ARCHIVO", `${d.nombre} · ${d.ancho} × ${d.alto} · ${(d.bytes / 1e6).toLocaleString("es-ES", { maximumFractionDigits: 1 })} MB`);
        if (d.camara) dato("CÁMARA", d.camara);
        if (d.latitud !== null) {
            const lat = d.latitud, lon = d.longitud, mapa = crear("div", "mapa"), a = crear("a");
            a.target = "_blank"; a.rel = "noreferrer"; a.textContent = "Abrir en Google Maps"; a.href = `https://www.google.com/maps/search/?api=1&query=${lat},${lon}`;
            dato("LUGAR", mapa, a);
            mapaInfo = crearMapa(mapa).setView([lat, lon], 15);
            L.marker([lat, lon], { icon: L.divIcon({ className: "chincheta", html: svg("lugar"), iconSize: [40, 40], iconAnchor: [20, 37] }), interactive: false }).addTo(mapaInfo);
        }
        if (d.albumes.length) dato("ÁLBUMES", d.albumes.map(a => a.nombre).join(", "));
        dato("EN EL DISCO", d.ruta);
    }

    // ===== Subir fotos =====
    let campoArchivos = null, colaSubida = [], bSubiendo = false, contador = null;
    function elegirArchivos() {
        campoArchivos ??= Object.assign(crear("input"), { type: "file", multiple: true, accept: "image/*,video/*,.heic,.heif,.arw,.dng,.cr2,.cr3,.nef,.mov" });
        campoArchivos.value = ""; campoArchivos.onchange = () => subir([...campoArchivos.files]); campoArchivos.click();
    }
    // Comentario: Al arrastrar carpetas hay que recorrerlas por dentro.
    async function archivosSoltados(datos) {
        const sueltos = [...datos.files], entradas = [...datos.items].map(i => i.webkitGetAsEntry?.()).filter(Boolean), archivos = [];
        if (entradas.length === 0) return sueltos;
        async function recorrer(e) {
            if (e.isFile) { archivos.push(await new Promise((si, no) => e.file(si, no))); return; }
            const lector = e.createReader();
            for (;;) { const trozo = await new Promise((si, no) => lector.readEntries(si, no)); if (!trozo.length) break; for (const x of trozo) await recorrer(x); }
        }
        for (const e of entradas) await recorrer(e);
        return archivos;
    }
    function subir(archivos) {
        if (archivos.length === 0) return;
        const base = n => n.replace(/\.[^.]+$/, "").toLowerCase(), esFoto = n => /\.(heic|heif|jpe?g)$/i.test(n);
        const conFoto = new Set(archivos.filter(a => esFoto(a.name)).map(a => base(a.name)));
        // Comentario: Las fotos antes que los vídeos: IMG_1.MOV puede ser el movimiento de IMG_1.HEIC.
        archivos.sort((a, b) => esFoto(b.name) - esFoto(a.name));
        const parejas = new Map(), album = vista === "album" && caja ? idAlbum : 0;
        colaSubida.push(...archivos.map(a => ({ a, base: base(a.name), foto: esFoto(a.name), bPareja: conFoto.has(base(a.name)) && !esFoto(a.name), parejas, album })));
        contador ??= { total: 0, hechas: 0, nuevas: 0, repetidas: 0, fallos: [] };
        contador.total += archivos.length;
        if (!bSubiendo) vaciarCola();
    }
    async function vaciarCola() {
        bSubiendo = true;
        const panel = crear("div"); panel.id = "subida";
        const texto = crear("p"), medidor = crear("div", "medidor", "<i></i>"); panel.append(texto, medidor); document.body.append(panel);
        while (colaSubida.length) {
            const t = colaSubida.shift();
            texto.textContent = `Subiendo ${contador.hechas + 1} de ${contador.total}: ${t.a.name}`;
            medidor.firstChild.style.width = contador.hechas / contador.total * 100 + "%";
            const datos = new URLSearchParams({ nombre: t.a.name, modificada: t.a.lastModified });
            if (t.bPareja && t.parejas.has(t.base)) datos.set("pareja", t.parejas.get(t.base));
            if (t.album) datos.set("album", t.album);
            try {
                const r = await fetch("api/subir?" + datos, { method: "POST", headers: { "Content-Type": "application/octet-stream" }, body: t.a });
                if (!r.ok) throw new Error(r.status === 400 ? await r.text() : "No se ha podido guardar.");
                const s = await r.json(); if (t.foto) t.parejas.set(t.base, s.id);
                s.repetida ? contador.repetidas++ : contador.nuevas++;
            } catch (e) { contador.fallos.push(`${t.a.name}: ${e.message}`); }
            contador.hechas++;
        }
        panel.remove(); bSubiendo = false;
        const c = contador; contador = null;
        aviso([`${c.nuevas} ${c.nuevas === 1 ? "añadida" : "añadidas"}`, c.repetidas && `${c.repetidas} ya ${c.repetidas === 1 ? "estaba" : "estaban"}`, c.fallos.length && `${c.fallos.length} sin guardar (${c.fallos[0]})`].filter(Boolean).join(" · "));
        if (caja) recargar();
    }

    function cerrar() {
        pedido++;
        cerrarVisor(true); elegidas.clear(); ultimaElegida = -1; barraSeleccion?.remove(); barraSeleccion = null; regla?.remove(); regla = null; fechaFlotante?.remove(); fechaFlotante = null;
        cerrarPanel();
        if (mapaGrande) { ultimaVista = { centro: mapaGrande.getCenter(), zoom: mapaGrande.getZoom() }; mapaGrande.remove(); mapaGrande = null; }
        pintadas.clear(); fotos = []; situadas = []; filas = []; dias = []; caja = null;
    }

    // ===== Eventos de la página =====
    addEventListener("scroll", () => { turno ||= requestAnimationFrame(pintar); }, { passive: true });
    let esperaAncho = 0;
    addEventListener("resize", () => {
        clearTimeout(esperaAncho);
        esperaAncho = setTimeout(() => {
            if (!caja || vista === "mapa") return;
            // Comentario: Al cambiar el ancho se vuelve a la misma foto que se estaba viendo.
            const f = fotos[filas[primera(filas, scrollY - caja.offsetTop)]?.desde], bArriba = scrollY < 50;
            colocar(); if (f && !bArriba) window.scrollTo(0, f.y - iAltoDia);
        }, 150);
    });
    addEventListener("popstate", () => cerrarVisor(true));
    addEventListener("keydown", e => {
        if (e.target.matches?.("input, textarea") || document.querySelector("dialog.ventana[open]")) return;
        if (visor) {
            if (e.key === "ArrowLeft") mover(-1); else if (e.key === "ArrowRight") mover(1); else if (e.key === "Escape") cerrarVisor();
            else if (e.key === "i") { bInfo = !bInfo; mostrar(); } else if (e.key === "Delete" && vista !== "papelera") aPapelera([fotos[actual].id]).then(seguir);
            else return;
            e.preventDefault();
        } else if (e.key === "Escape" && panelGrupo) cerrarPanel();
        else if (e.key === "Escape" && elegidas.size) soltarSeleccion();
        else if (e.key === "Enter" && e.target.matches?.(".foto")) abrir(porId.get(+e.target.dataset.id));
        else if (e.key === "Delete" && elegidas.size && vista !== "papelera") aPapelera([...elegidas]);
    });
    const traeArchivos = e => e.dataTransfer?.types.includes("Files");
    addEventListener("dragover", e => { if (traeArchivos(e)) { e.preventDefault(); document.body.classList.add("soltando"); } });
    addEventListener("dragleave", e => { if (!e.relatedTarget) document.body.classList.remove("soltando"); });
    addEventListener("drop", async e => {
        if (!traeArchivos(e)) return;
        e.preventDefault(); document.body.classList.remove("soltando");
        try { subir(await archivosSoltados(e.dataTransfer)); } catch { aviso("No se han podido leer esos archivos."); }
    });

    return { iniciar, cerrar, elegirArchivos, aviso, cambiarEstilo };
})();
