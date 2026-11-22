// Ushqyr Studio, the Route tab: a route planned on the place's own map. Axes as in a program: x ahead of the start
// (up on the map), y to the right, z above the start.
'use strict';

const Route = (() => {
  const LOW = 1, HIGH = 60, FAST = 10, LONG = 60, REACH = 150, MOST = 60;
  const r1 = v => Math.round(v * 10) / 10;
  const clamp = (v, a, b) => Math.min(b, Math.max(a, v));

  let points = [];                // {x, y, z, speed, hold, action}
  let selected = -1;
  let map = { half: 0, objects: [] };
  let picture = null;
  let view = { x: 15, y: 0, span: 30 };   // the map's middle (ahead, right) and half its width in metres
  let track = [];
  let drone = null;
  let drag = null;
  let canvas = null, g = null;
  let onChange = () => {};

  const scale = () => Math.min(canvas.width, canvas.height) / (2 * view.span);
  const sx = y => canvas.width / 2 + (y - view.y) * scale();
  const sy = x => canvas.height / 2 - (x - view.x) * scale();
  const toMap = (px, py) => ({ x: view.x - (py - canvas.height / 2) / scale(), y: view.y + (px - canvas.width / 2) / scale() });

  const closed = () => map.objects.filter(o => o.type === 'zone' && o.kind === 'nofly').map(o => ({ x: o.x, y: o.y, r: o.size / 2 }));

  function fromSegment(p, a, b) {
    const dx = b.x - a.x, dy = b.y - a.y, len2 = dx * dx + dy * dy;
    const k = len2 > 0 ? clamp(((p.x - a.x) * dx + (p.y - a.y) * dy) / len2, 0, 1) : 0;
    return Math.hypot(a.x + dx * k - p.x, a.y + dy * k - p.y);
  }

  // The legs of the route, the way home included when the route does not end with a landing.
  function legs() {
    const list = [];
    let from = { x: 0, y: 0 };
    for (const p of points) {
      list.push([from, p]);
      from = p;
    }
    if (points.length && points[points.length - 1].action !== 'land') list.push([from, { x: 0, y: 0 }]);
    return list;
  }

  const through = leg => closed().some(z => fromSegment(z, leg[0], leg[1]) < z.r);

  function length() {
    let sum = 0, from = { x: 0, y: 0 };
    for (const p of points) {
      sum += Math.hypot(p.x - from.x, p.y - from.y);
      from = p;
    }
    return sum;
  }

  function fit() {
    let minX = -4, maxX = 4, minY = -4, maxY = 4;
    const take = (x, y, r) => { minX = Math.min(minX, x - r); maxX = Math.max(maxX, x + r); minY = Math.min(minY, y - r); maxY = Math.max(maxY, y + r); };
    for (const o of map.objects) take(o.x, o.y, o.type === 'zone' ? o.size / 2 : 2);
    for (const p of points) take(p.x, p.y, 2);
    view.x = (minX + maxX) / 2;
    view.y = (minY + maxY) / 2;
    view.span = clamp(Math.max(maxX - minX, maxY - minY) / 2 + 4, 12, REACH);
  }

  function draw() {
    if (!canvas || canvas.hidden) return;
    const box = canvas.getBoundingClientRect();
    if (box.width < 2 || box.height < 2) return;
    if (canvas.width !== Math.round(box.width) || canvas.height !== Math.round(box.height)) {
      canvas.width = Math.round(box.width);
      canvas.height = Math.round(box.height);
    }
    const k = scale();
    g.fillStyle = '#1b2026';
    g.fillRect(0, 0, canvas.width, canvas.height);
    if (picture && map.half > 0) g.drawImage(picture, sx(-map.half), sy(map.half), 2 * map.half * k, 2 * map.half * k);

    // A line every 10 m, to read distances by.
    g.strokeStyle = 'rgba(255,255,255,.10)';
    g.lineWidth = 1;
    g.beginPath();
    for (let m = Math.ceil((view.y - view.span * 2) / 10) * 10; m <= view.y + view.span * 2; m += 10) { g.moveTo(sx(m), 0); g.lineTo(sx(m), canvas.height); }
    for (let m = Math.ceil((view.x - view.span * 2) / 10) * 10; m <= view.x + view.span * 2; m += 10) { g.moveTo(0, sy(m)); g.lineTo(canvas.width, sy(m)); }
    g.stroke();

    g.font = '13px system-ui, sans-serif';
    g.textAlign = 'center';
    g.textBaseline = 'middle';
    for (const o of map.objects) {
      const x = sx(o.y), y = sy(o.x);
      if (o.type === 'zone') {
        const colour = o.kind === 'nofly' ? '255,60,40' : o.kind === 'danger' ? '255,160,40' : o.kind === 'survey' ? '80,230,120' : '70,150,255';
        g.fillStyle = 'rgba(' + colour + ',' + (o.kind === 'nofly' ? .28 : .12) + ')';
        g.strokeStyle = 'rgba(' + colour + ',.95)';
        g.lineWidth = 2;
        g.beginPath();
        if (o.depth > 0) g.rect(x - o.size / 2 * k, y - o.depth / 2 * k, o.size * k, o.depth * k);
        else g.arc(x, y, o.size / 2 * k, 0, 2 * Math.PI);
        g.fill();
        g.stroke();
      } else if (o.type === 'checkpoint') {
        g.strokeStyle = '#40d9ff';
        g.lineWidth = 2;
        g.beginPath();
        g.arc(x, y, Math.max(6, 2.5 * k), 0, 2 * Math.PI);
        g.stroke();
        g.fillStyle = '#40d9ff';
        g.fillText((o.id || '').replace(/\D/g, ''), x, y);
      } else if (o.type === 'pad') {
        g.strokeStyle = o.id === 'start' ? '#ffffff' : '#ffb066';
        g.lineWidth = 2;
        const half = Math.max(5, o.size / 2 * k);
        g.strokeRect(x - half, y - half, 2 * half, 2 * half);
        if (o.id === 'start') { g.fillStyle = '#ffffff'; g.fillText('H', x, y); }
      }
    }

    // The route: legs (red through a closed zone), then the points.
    g.lineWidth = 2.5;
    for (const leg of legs()) {
      g.strokeStyle = through(leg) ? '#ff4a3a' : '#ffd23f';
      g.setLineDash(leg[1] === points[0] || !points.includes(leg[1]) ? [6, 5] : []);
      g.beginPath();
      g.moveTo(sx(leg[0].y), sy(leg[0].x));
      g.lineTo(sx(leg[1].y), sy(leg[1].x));
      g.stroke();
    }
    g.setLineDash([]);
    points.forEach((p, i) => {
      const x = sx(p.y), y = sy(p.x);
      g.fillStyle = i === selected ? '#ff8c26' : '#ffd23f';
      g.beginPath();
      g.arc(x, y, 11, 0, 2 * Math.PI);
      g.fill();
      g.fillStyle = '#14181d';
      g.fillText(String(i + 1), x, y + 1);
      if (p.action) {
        g.fillStyle = '#ffffff';
        g.fillText(p.action === 'photo' ? '◉' : p.action === 'drop' ? '▼' : '⤓', x + 16, y - 12);
      }
    });

    // Where the drone has been in this flight, and where it is.
    if (track.length > 1) {
      g.strokeStyle = '#5fd08a';
      g.lineWidth = 2;
      g.beginPath();
      track.forEach((p, i) => (i ? g.lineTo(sx(p.y), sy(p.x)) : g.moveTo(sx(p.y), sy(p.x))));
      g.stroke();
    }
    if (drone) {
      g.save();
      g.translate(sx(drone.y), sy(drone.x));
      g.rotate(drone.heading * Math.PI / 180);
      g.fillStyle = '#5fd08a';
      g.beginPath();
      g.moveTo(0, -10); g.lineTo(7, 8); g.lineTo(0, 4); g.lineTo(-7, 8);
      g.closePath();
      g.fill();
      g.restore();
    }
  }

  function at(px, py) {
    for (let i = points.length - 1; i >= 0; i--)
      if (Math.hypot(sx(points[i].y) - px, sy(points[i].x) - py) < 13) return i;
    return -1;
  }

  function changed() {
    onChange();
    draw();
  }

  function attach(element, changedCallback) {
    canvas = element;
    g = canvas.getContext('2d');
    onChange = changedCallback;
    const where = e => { const b = canvas.getBoundingClientRect(); return [e.clientX - b.left, e.clientY - b.top]; };
    canvas.addEventListener('mousedown', e => {
      if (e.button !== 0) return;
      const [px, py] = where(e);
      const hit = at(px, py);
      if (hit >= 0) {
        selected = hit;
        drag = { moved: false };
      } else if (points.length < MOST) {
        const m = toMap(px, py);
        const last = points[points.length - 1];
        if (last && last.action === 'land') last.action = '';     // only the last point lands
        points.push({ x: r1(clamp(m.x, -REACH, REACH)), y: r1(clamp(m.y, -REACH, REACH)), z: last ? last.z : 5, speed: 0, hold: 0, action: '' });
        selected = points.length - 1;
        drag = { moved: false };
      }
      changed();
    });
    window.addEventListener('mousemove', e => {
      if (!drag || selected < 0) return;
      const [px, py] = where(e);
      const m = toMap(px, py);
      points[selected].x = r1(clamp(m.x, -REACH, REACH));
      points[selected].y = r1(clamp(m.y, -REACH, REACH));
      changed();
    });
    window.addEventListener('mouseup', () => { drag = null; });
    canvas.addEventListener('wheel', e => {
      e.preventDefault();
      const [px, py] = where(e);
      const before = toMap(px, py);
      view.span = clamp(view.span * (e.deltaY > 0 ? 1.15 : 1 / 1.15), 8, REACH);
      const after = toMap(px, py);
      view.x += before.x - after.x;       // the point under the pointer stays under it
      view.y += before.y - after.y;
      draw();
    }, { passive: false });
    window.addEventListener('resize', draw);
  }

  return {
    attach, draw, fit, length,
    get points() { return points; },
    get selected() { return selected; },
    set selected(i) { selected = i; draw(); },
    set(list) {
      points = (list || []).slice(0, MOST).map(p => ({
        x: r1(clamp(+p.x || 0, -REACH, REACH)), y: r1(clamp(+p.y || 0, -REACH, REACH)), z: r1(clamp(+p.z || 5, LOW, HIGH)),
        speed: r1(clamp(+p.speed || 0, 0, FAST)), hold: r1(clamp(+p.hold || 0, 0, LONG)), action: ['photo', 'drop', 'land'].includes(p.action) ? p.action : '' }));
      points.forEach((p, i) => { if (p.action === 'land' && i !== points.length - 1) p.action = ''; });
      selected = points.length ? 0 : -1;
      changed();
    },
    edit(i, field, value) {
      const p = points[i];
      if (!p) return;
      if (field === 'action') {
        p.action = value;
        if (value === 'land' && i !== points.length - 1) p.action = '';
      } else {
        const limits = { x: [-REACH, REACH], y: [-REACH, REACH], z: [LOW, HIGH], speed: [0, FAST], hold: [0, LONG] }[field];
        const number = parseFloat(value);
        if (!limits || isNaN(number)) return;
        p[field] = r1(clamp(number, limits[0], limits[1]));
      }
      changed();
    },
    remove(i) {
      points.splice(i, 1);
      selected = Math.min(selected, points.length - 1);
      changed();
    },
    clear() { points = []; selected = -1; changed(); },
    // Strips there and back over an area that begins at the selected point (or 5 m ahead of the start).
    survey(ahead, across, spacing) {
      if (!(ahead > 0) || !(spacing > 0) || !(across >= 0)) return;
      const from = points[selected] || { x: 5, y: 0, z: 5 };
      const made = [];
      const strips = Math.floor(across / spacing + 1e-6) + 1;
      for (let i = 0; i < strips && points.length + made.length + 2 <= MOST; i++) {
        const side = r1(from.y + i * spacing), out = i % 2 === 0;
        made.push({ x: r1(out ? from.x : from.x + ahead), y: side, z: from.z, speed: 0, hold: 0, action: '' });
        made.push({ x: r1(out ? from.x + ahead : from.x), y: side, z: from.z, speed: 0, hold: 0, action: '' });
      }
      const keep = points[selected] ? points.slice(0, selected) : points.slice();
      keep.forEach(p => { if (p.action === 'land') p.action = ''; });
      points = keep.concat(made);
      selected = points.length - 1;
      fit();
      changed();
    },
    crosses() { return legs().some(through); },
    setMap(m, image) {
      map = m && m.objects ? m : { half: 0, objects: [] };
      picture = image;
      fit();
      draw();
    },
    setDrone(d, flying, fresh) {
      if (fresh) track = [];
      drone = d || null;
      if (d && flying) {
        const last = track[track.length - 1];
        if (!last || Math.hypot(last.x - d.x, last.y - d.y) > 0.15) track.push({ x: d.x, y: d.y });
      }
      draw();
    },
  };
})();
