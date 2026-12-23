// Bake three cylindrical arms into ordinary Spine deform timelines.
// The nozzles are built from a barrel, a lit strip and a circular end face.
const fs = require('node:fs');
const path = require('node:path');

function projectHead(index, part) {
  const radius = 83, length = 508;
  const tilt = .55, depth = Math.sqrt(1 - tilt * tilt);
  const round = x => Math.round(x * 1000) / 1000;
  // Extra samples along the cylinder silhouette keep its curved cut clean.
  const samples = {
    arm: [0, .018, .066, .146, .25, .37, .5, .63, .75, .854, .934, .982, 1],
    plate: [0, .125, .25, .375, .5, .625, .75, .875, 1],
    end: [0, 1]
  };
  const rows = samples[part];
  const n = rows.length;
  const uv = rows.map(y => [1, y]).concat(rows.map(y => [0, y]).reverse());
  const triangles = [], edges = [];
  for (let i = 0; i < n - 1; ++i) {
    const j = 2 * n - 1 - i;
    triangles.push(j, j - 1, i, i, j - 1, i + 1);
  }
  for (let i = 0; i < 2 * n; ++i) edges.push(2 * i, 2 * ((i + 1) % (2 * n)));

  function direction(phase) {
    return Math.PI * (.5 + index * 2 / 3 - 4 * phase);
  }

  function pose(phase) {
    const angle = direction(phase);
    const x = Math.cos(angle), y = Math.sin(angle) * tilt;
    const near = -Math.sin(angle) * depth;
    const len = Math.hypot(x, y), ex = x / len, ey = y / len;
    // Shorten the projected axis without flattening the circular cross section.
    const size = 1 / (1 - near * length / 2170);
    const L = length * len * size, R = radius * size;
    const project = (u, v) => [round(u * ex - v * ey), round(u * ey + v * ex)];
    return uv.flatMap(([u, v]) => {
      if (part === 'end') {
        // The barrel edge is a polyline and the end is a filtered ellipse.
        // Overlap on the inside so the background never shows between them.
        // The outermost point still travels along L + R * width.
        const width = Math.max(.003, near);
        const edge = (u * 2 - 1) * 1.07 - .07;
        return project(L + edge * R * width, (1 - 2 * v) * R * 1.018);
      }
      let t = 1 - 2 * v;
      if (part === 'plate') {
        // Meet the inside of the 16 px barrel outline at shallow viewing angles.
        const extent = Math.min(1 - 16 / 85, .467 + .38 * Math.abs(ex));
        const offset = .438 * ex;
        t = t * (extent - Math.abs(offset)) + offset;
      }
      const rad = radius * (.91 + (size - .91) * u);
      const off = rad * Math.sqrt(Math.max(0, 1 - t * t));
      return project(L * u - near * off, rad * t);
    });
  }

  const vertices = pose(0), deform = [], alpha = [];
  // Spin up for the first eighth and coast down for the last quarter.
  const frames = 96;
  for (let k = 0; k <= frames; ++k) {
    const s = k / frames;
    const phase = s < .125 ? 4 * s * s : s > .75 ? .8125 - 2 * (1 - s) ** 2 : s - .0625;
    const frame = {time: round(1.9 * s)};
    // A back-facing end must not leave a sub-pixel stripe across the nozzle.
    // Only show the disk during the front half of each revolution.
    if (part === 'end') {
      const value = Math.sin(direction(phase / .8125)) < 0 ? 1 : 0;
      if (!k || alpha.at(-1).value !== value) {
        const time = k ? round((deform[k - 1].time + frame.time) / 2) : 0;
        alpha.push({time, value, curve: 'stepped'});
      }
    }
    if (k > 0 && k < frames) {
      frame.vertices = pose(phase / .8125).map((v, i) => round(v - vertices[i]));
    }
    deform.push(frame);
  }
  return {mesh: {uvs: uv.flat(), triangles, edges, hull: n * 2, vertices}, deform, alpha};
}

const source = path.join(__dirname, 'Sprinkler.json');
const rig = JSON.parse(fs.readFileSync(source, 'utf8'));
for (let index = 0; index < 3; ++index) {
  for (const part of ['arm', 'plate', 'end']) {
    const slot = 'nozzle-' + index + '-' + part;
    const {mesh, deform, alpha} = projectHead(index, part);
    Object.assign(rig.skins[0].attachments[slot][part], mesh);
    rig.animations.Action.attachments.default[slot][part].deform = deform;
    if (part === 'end') {
      const end = rig.slots.find(s => s.name === slot);
      end.color = alpha[0].value ? 'ffffffff' : 'ffffff00';
      rig.animations.Action.slots ??= {};
      rig.animations.Action.slots[slot] = {alpha};
    }
  }
}
const json = JSON.stringify(rig);
if (process.argv.includes('--check')) {
  if (json !== fs.readFileSync(source, 'utf8')) throw Error('Spine mesh data differs from the projection');
} else {
  fs.writeFileSync(source, json);
}
