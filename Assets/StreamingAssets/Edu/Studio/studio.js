// Ushqyr Studio: the page a student writes and runs a drone program on. Everything comes from this PC.
'use strict';

const TOKEN = new URLSearchParams(location.search).get('token') || '';
const q = p => p + (p.includes('?') ? '&' : '?') + 'token=' + encodeURIComponent(TOKEN);
const $ = id => document.getElementById(id);
let W = {};                       // the page's words in the simulator's language
const t = k => W[k] || k;

let workspace = null;
let mode = 'blocks';              // which tab the program is written on
let task = '';                    // the task the page is showing
let outputAt = 0;
let lastRuns = -1;
let routeAllowed = false;         // the task is flown by a route planned on the map
let flash = '', flashUntil = 0;   // a word from the page itself, shown for a few seconds

function say(text) {
  flash = text;
  flashUntil = Date.now() + 4000;
  $('note').textContent = text;
}

const HEAD = 'from gaterush import Drone\n\ndrone = Drone()\n';

function loadScript(src) {
  return new Promise((resolve, reject) => {
    const s = document.createElement('script');
    s.src = src;
    s.onload = resolve;
    s.onerror = reject;
    document.head.appendChild(s);
  });
}

// ---------- the drone's blocks ----------

function defineBlocks() {
  const dirs = [[t('forward'), 'forward'], [t('back'), 'back'], [t('left'), 'left'], [t('right'), 'right'], [t('up'), 'up'], [t('down'), 'down']];
  const ways = [[t('front'), 'front'], [t('down'), 'down'], [t('left'), 'left'], [t('right'), 'right'], [t('back'), 'back'], [t('up'), 'up']];
  Blockly.defineBlocksWithJsonArray([
    { type: 'drone_takeoff', message0: t('Take off to') + ' %1 ' + t('m'), args0: [{ type: 'input_value', name: 'H', check: 'Number' }],
      previousStatement: null, nextStatement: null, colour: 20 },
    { type: 'drone_land', message0: t('Land'), previousStatement: null, nextStatement: null, colour: 20 },
    { type: 'drone_fly', message0: t('Fly') + ' %1 %2 ' + t('m'),
      args0: [{ type: 'field_dropdown', name: 'DIR', options: dirs }, { type: 'input_value', name: 'M', check: 'Number' }],
      inputsInline: true, previousStatement: null, nextStatement: null, colour: 20 },
    { type: 'drone_turn', message0: t('Turn') + ' %1 %2 ' + t('degrees'),
      args0: [{ type: 'field_dropdown', name: 'DIR', options: [[t('right'), 'right'], [t('left'), 'left']] }, { type: 'input_value', name: 'D', check: 'Number' }],
      inputsInline: true, previousStatement: null, nextStatement: null, colour: 20 },
    { type: 'drone_hover', message0: t('Hover for') + ' %1 ' + t('seconds'), args0: [{ type: 'input_value', name: 'S', check: 'Number' }],
      inputsInline: true, previousStatement: null, nextStatement: null, colour: 20 },
    { type: 'drone_speed', message0: t('Speed') + ' %1 ' + t('m/s'), args0: [{ type: 'input_value', name: 'V', check: 'Number' }],
      inputsInline: true, previousStatement: null, nextStatement: null, colour: 20 },
    { type: 'drone_goto', message0: t('Go to x') + ' %1 y %2 z %3',
      args0: [{ type: 'input_value', name: 'X', check: 'Number' }, { type: 'input_value', name: 'Y', check: 'Number' }, { type: 'input_value', name: 'Z', check: 'Number' }],
      inputsInline: true, previousStatement: null, nextStatement: null, colour: 20 },
    { type: 'drone_led', message0: t('Signal light') + ' %1',
      args0: [{ type: 'field_dropdown', name: 'C', options: ['red', 'green', 'blue', 'yellow', 'white', 'off'].map(c => [t(c), c]) }],
      previousStatement: null, nextStatement: null, colour: 20 },
    { type: 'drone_print', message0: t('Print') + ' %1', args0: [{ type: 'input_value', name: 'V' }], previousStatement: null, nextStatement: null, colour: 160 },
    { type: 'drone_height', message0: t('Height'), output: 'Number', colour: 290 },
    { type: 'drone_battery', message0: t('Battery'), output: 'Number', colour: 290 },
    { type: 'drone_heading', message0: t('Heading'), output: 'Number', colour: 290 },
    { type: 'drone_range', message0: t('Range finder') + ' %1', args0: [{ type: 'field_dropdown', name: 'WAY', options: ways }], output: 'Number', colour: 290 },
  ]);

  const G = python.pythonGenerator, O = python.Order;
  const num = (b, name, fallback) => G.valueToCode(b, name, O.NONE) || fallback;
  G.forBlock['drone_takeoff'] = b => 'drone.takeoff(' + num(b, 'H', '2') + ')\n';
  G.forBlock['drone_land'] = () => 'drone.land()\n';
  G.forBlock['drone_fly'] = b => 'drone.' + b.getFieldValue('DIR') + '(' + num(b, 'M', '1') + ')\n';
  G.forBlock['drone_turn'] = b => 'drone.rotate(' + (b.getFieldValue('DIR') === 'left' ? '-(' + num(b, 'D', '90') + ')' : num(b, 'D', '90')) + ')\n';
  G.forBlock['drone_hover'] = b => 'drone.hover(' + num(b, 'S', '1') + ')\n';
  G.forBlock['drone_speed'] = b => 'drone.set_speed(' + num(b, 'V', '2') + ')\n';
  G.forBlock['drone_goto'] = b => 'drone.go_to(' + num(b, 'X', '0') + ', ' + num(b, 'Y', '0') + ', ' + num(b, 'Z', '2') + ')\n';
  G.forBlock['drone_led'] = b => "drone.led('" + b.getFieldValue('C') + "')\n";
  G.forBlock['drone_print'] = b => 'print(' + (G.valueToCode(b, 'V', O.NONE) || "''") + ')\n';
  G.forBlock['drone_height'] = () => ['drone.height', O.MEMBER];
  G.forBlock['drone_battery'] = () => ['drone.battery', O.MEMBER];
  G.forBlock['drone_heading'] = () => ['drone.heading', O.MEMBER];
  G.forBlock['drone_range'] = b => ['drone.' + b.getFieldValue('WAY') + '_range.read()', O.FUNCTION_CALL];
}

const shadow = n => ({ shadow: { type: 'math_number', fields: { NUM: n } } });

function toolbox() {
  const block = (type, inputs) => inputs ? { kind: 'block', type, inputs } : { kind: 'block', type };
  return {
    kind: 'categoryToolbox',
    contents: [
      { kind: 'category', name: t('Flight'), colour: 20, contents: [
        block('drone_takeoff', { H: shadow(2) }), block('drone_fly', { M: shadow(1) }), block('drone_turn', { D: shadow(90) }),
        block('drone_hover', { S: shadow(2) }), block('drone_goto', { X: shadow(0), Y: shadow(0), Z: shadow(2) }),
        block('drone_speed', { V: shadow(2) }), block('drone_led'), block('drone_land')] },
      { kind: 'category', name: t('Sensors'), colour: 290, contents: [
        block('drone_height'), block('drone_battery'), block('drone_heading'), block('drone_range'), block('drone_print', { V: { shadow: { type: 'text', fields: { TEXT: '' } } } })] },
      { kind: 'category', name: t('Loops'), colour: 120, contents: [
        block('controls_repeat_ext', { TIMES: shadow(4) }), block('controls_whileUntil'),
        block('controls_for', { FROM: shadow(1), TO: shadow(4), BY: shadow(1) })] },
      { kind: 'category', name: t('Logic'), colour: 210, contents: [
        block('controls_if'), block('logic_compare'), block('logic_operation'), block('logic_negate'), block('logic_boolean')] },
      { kind: 'category', name: t('Maths'), colour: 230, contents: [block('math_number'), block('math_arithmetic', { A: shadow(1), B: shadow(1) }), block('text')] },
      { kind: 'category', name: t('Variables'), colour: 330, custom: 'VARIABLE' },
      { kind: 'category', name: t('Functions'), colour: 290, custom: 'PROCEDURE' },
    ],
  };
}

function generated() {
  if (!workspace) return HEAD;
  return HEAD + python.pythonGenerator.workspaceToCode(workspace);
}

function program() {
  return mode === 'blocks' ? generated() : $('code').value;
}

function blocksState() {
  return workspace ? JSON.stringify(Blockly.serialization.workspaces.save(workspace)) : '';
}

function firstProgram() {
  workspace.clear();
  Blockly.serialization.workspaces.load({ blocks: { blocks: [{
    type: 'drone_takeoff', x: 40, y: 40, inputs: { H: shadow(2) }, next: { block: { type: 'drone_land' } } }] } }, workspace);
}

function show(which) {
  mode = which;
  $('tab-blocks').classList.toggle('on', which === 'blocks');
  $('tab-python').classList.toggle('on', which === 'python');
  $('tab-route').classList.toggle('on', which === 'route');
  $('blocks').hidden = which !== 'blocks';
  $('code').hidden = which !== 'python';
  $('route').hidden = which !== 'route';
  $('h-made').hidden = $('made').hidden = which !== 'blocks';
  if (which === 'route') {
    Route.draw();
    routeChanged();
  } else if (which === 'blocks') {
    Blockly.svgResize(workspace);
    $('made').textContent = generated();
  } else if (!$('code').value.trim()) {
    $('code').value = generated();      // the blocks, as the Python they make, to go on from
  }
}

async function loadProgram() {
  const saved = await (await fetch(q('/program?task=' + encodeURIComponent(task)))).json();
  $('code').value = saved.python && saved.mode === 'python' ? saved.python : '';
  let loaded = false;
  if (saved.blocks) {
    try {
      workspace.clear();
      Blockly.serialization.workspaces.load(JSON.parse(saved.blocks), workspace);
      loaded = true;
    } catch (e) { /* a program from an older Studio: start anew */ }
  }
  if (!loaded) firstProgram();
  // The route saved for the task, and the map it is planned on.
  try {
    const route = await (await fetch(q('/route?task=' + encodeURIComponent(task)))).json();
    Route.set(route.saved ? route.saved.points : []);
    const map = await (await fetch(q('/map'))).json();
    Route.setMap(map, null);
    if (map && map.half > 0) {
      const image = new Image();
      image.onload = () => Route.setMap(map, image);
      image.src = q('/map?picture=1&task=' + encodeURIComponent(task));
    }
  } catch (e) { /* no map: the route is planned on a plain grid */ }
  show(routeAllowed && (saved.mode === 'route' || !saved.mode) ? 'route' : saved.mode === 'python' ? 'python' : 'blocks');
}

function send(path) {
  if (mode === 'route') {
    return fetch(q('/route'), { method: 'POST', body: JSON.stringify({ task, points: Route.points, fly: path === '/run' }) });
  }
  return fetch(q(path), { method: 'POST', body: JSON.stringify({ python: program(), blocks: blocksState(), mode, task }) });
}

// ---------- the Route tab's own controls ----------

const FIELDS = { 'p-x': 'x', 'p-y': 'y', 'p-z': 'z', 'p-speed': 'speed', 'p-hold': 'hold' };

function routeChanged() {
  const points = Route.points, at = Route.selected;
  $('route-list').replaceChildren(...points.map((p, i) => {
    const b = document.createElement('button');
    b.textContent = String(i + 1);
    b.className = i === at ? 'on' : '';
    b.onclick = () => { Route.selected = i; routeChanged(); };
    return b;
  }));
  const p = points[at];
  $('point').hidden = !p;
  if (p) {
    $('point-name').textContent = t('Point {0}').replace('{0}', at + 1);
    for (const [id, field] of Object.entries(FIELDS))
      if (document.activeElement !== $(id)) $(id).value = p[field];
    $('p-action').value = p.action;
    $('p-action').querySelector('option[value="land"]').disabled = at !== points.length - 1;
  }
  const crosses = Route.crosses();
  const home = points.length && points[points.length - 1].action !== 'land' ? '   ' + t('After the last point the drone comes back to the start and lands.') : '';
  $('route-info').className = crosses ? 'warn' : '';
  $('route-info').textContent = crosses ? t('A red leg passes through a closed zone.')
    : points.length ? t('Length') + ': ' + Math.round(Route.length()) + ' ' + t('m') + home : '';
}

function startRoute() {
  $('tab-route').textContent = t('Route');
  $('route-help').textContent = t('Click the map to add a point; drag a point to move it. The wheel zooms.');
  $('route-fit').textContent = t('Fit');
  $('route-clear').textContent = t('Clear');
  $('route-read').textContent = t('Read from the drone');
  $('l-survey').textContent = t('Survey grid') + ':';
  $('l-ahead').textContent = t('ahead');
  $('l-across').textContent = t('across');
  $('l-spacing').textContent = t('spacing');
  $('survey-make').textContent = t('Make');
  $('l-height').textContent = t('Height');
  $('l-speed').textContent = t('Speed');
  $('l-hold').textContent = t('Wait');
  $('l-action').textContent = t('Action');
  $('p-delete').textContent = t('Delete');
  $('p-action').replaceChildren(...[['', 'fly on'], ['photo', 'photo'], ['drop', 'drop the load'], ['land', 'land here']].map(([value, words]) => {
    const o = document.createElement('option');
    o.value = value;
    o.textContent = t(words);
    return o;
  }));
  Route.attach($('map'), routeChanged);
  for (const [id, field] of Object.entries(FIELDS)) {
    $(id).addEventListener('input', () => Route.edit(Route.selected, field, $(id).value));
    $(id).addEventListener('blur', routeChanged);       // what was typed, as the route keeps it
  }
  $('p-action').onchange = () => Route.edit(Route.selected, 'action', $('p-action').value);
  $('p-delete').onclick = () => Route.remove(Route.selected);
  $('route-fit').onclick = () => { Route.fit(); Route.draw(); };
  $('route-clear').onclick = () => Route.clear();
  $('survey-make').onclick = () => Route.survey(+$('survey-ahead').value, +$('survey-across').value, +$('survey-spacing').value);
  $('route-read').onclick = async () => {
    const route = await (await fetch(q('/route?task=' + encodeURIComponent(task)))).json();
    if (!route.held) {
      say(t('The drone holds no route yet.'));
      return;
    }
    Route.set(route.held.points);
    say(t('The drone holds {0} points.').replace('{0}', route.held.points.length));
  };
}

function renderState(s) {
  const running = !!s.running, flying = s.phase === 'flying';
  $('run').disabled = running || !s.task;
  $('stop').disabled = !running && !flying;
  $('note').textContent = s.note || (Date.now() < flashUntil ? flash : s.route_flying ? t('The route is being flown') : running ? t('The program is running')
    : !s.task ? t('Open a programming task in the simulator first.') : '');
  if (s.task) {
    routeAllowed = !!s.task.route;
    $('tab-route').hidden = !routeAllowed;
    $('title').textContent = s.task.title;
    const values = Object.entries(s.task.values || {}).map(([k, v]) => "drone.task['" + k + "'] = " + v).join('\n');
    $('briefing').textContent = s.task.briefing + (values ? '\n\n' + values : '');
    if (s.task.id !== task) {
      task = s.task.id;
      loadProgram();
    }
    const lines = s.result ? s.result.lines : s.task.checks.map(label => ({ label }));
    $('checks').replaceChildren(...lines.map(line => {
      const li = document.createElement('li');
      li.textContent = line.label;
      if (s.result) {
        li.className = line.share >= 0.9 ? 'ok' : 'no';
        if (line.tip) {
          const tip = document.createElement('small');
          tip.textContent = line.tip;
          li.appendChild(tip);
        }
      }
      return li;
    }));
    $('result').textContent = s.result ? t('Score') + ': ' + s.result.score + '   ' + (s.result.passed ? t('Passed') : t('Not passed yet')) : '';
    $('result').className = s.result ? (s.result.passed ? 'passed' : 'failed') : '';
  }
  const fresh = s.runs !== lastRuns;
  if (fresh) {                         // a new run: the output starts again
    lastRuns = s.runs;
    $('out').textContent = '';
  }
  Route.setDrone(s.drone, flying, fresh);
  if (s.output) {
    $('out').textContent += s.output;
    $('out').scrollTop = $('out').scrollHeight;
  }
  outputAt = s.at;
  const d = s.drone;
  $('drone').textContent = d ? t('Drone') + ':  x ' + d.x + '   y ' + d.y + '   ' + t('height') + ' ' + d.z + ' ' + t('m') + '   ' + t('heading') + ' ' + d.heading + '°   ' +
    t('battery') + ' ' + d.battery + '%' : '';
}

async function poll() {
  try {
    const s = await (await fetch(q('/state?from=' + outputAt))).json();
    if (s.runs !== lastRuns) outputAt = 0;
    renderState(s);
  } catch (e) {
    $('note').textContent = '…';
  }
  setTimeout(poll, 300);
}

async function start() {
  W = await (await fetch(q('/texts'))).json();
  // Blockly has no Kazakh texts of its own yet: its own blocks are shown in Russian there.
  await loadScript('blockly/msg/' + (W._lang === 'en' ? 'en' : 'ru') + '.js');
  document.documentElement.lang = W._lang || 'en';
  $('tab-blocks').textContent = t('Blocks');
  $('tab-python').textContent = t('Python');
  $('run').textContent = '▶ ' + t('Run');
  $('stop').textContent = '■ ' + t('Stop');
  $('save').textContent = t('Save');
  $('h-task').textContent = t('Task');
  $('h-checks').textContent = t('Checks');
  $('h-output').textContent = t('Output');
  $('h-made').textContent = t('Python made from the blocks');
  defineBlocks();
  workspace = Blockly.inject('blocks', {
    toolbox: toolbox(), media: 'blockly/media/', trashcan: true, zoom: { controls: true, wheel: true, startScale: 1.0 },
    theme: Blockly.Themes.Zelos || undefined, renderer: 'zelos',
  });
  firstProgram();
  workspace.addChangeListener(() => { if (mode === 'blocks') $('made').textContent = generated(); });
  window.addEventListener('resize', () => Blockly.svgResize(workspace));
  $('tab-blocks').onclick = () => show('blocks');
  $('tab-python').onclick = () => show('python');
  $('tab-route').onclick = () => show('route');
  startRoute();
  $('run').onclick = () => {
    if (mode === 'route' && !Route.points.length) {
      say(t('Add at least one point.'));
      return;
    }
    outputAt = 0;
    send('/run');
  };
  $('stop').onclick = () => fetch(q('/stop'), { method: 'POST' });
  $('save').onclick = async () => { await send('/save'); say(t('Saved')); };
  // Tab writes four spaces in the Python editor, as Python wants.
  $('code').addEventListener('keydown', e => {
    if (e.key !== 'Tab') return;
    e.preventDefault();
    const a = e.target, at = a.selectionStart;
    a.value = a.value.slice(0, at) + '    ' + a.value.slice(a.selectionEnd);
    a.selectionStart = a.selectionEnd = at + 4;
  });
  show('blocks');
  poll();
}

start();
