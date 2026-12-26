// Run with "node Tools/export-idle.cjs" after updating the original 2D rig.
// Same socket record as Authoring/Source/export-rig.cjs, with no outfit baked in.
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const assert = require('node:assert/strict');

const source = path.resolve(__dirname, '../Reference/LastConvoy-Art/Authoring/Source');
const root = path.resolve(__dirname, '../Assets/LastConvoy/Resources/ConvoyLayers');
const code = ['kit.js', 'courier.js'].map(file => fs.readFileSync(path.join(source, file), 'utf8'));
const {Kit, Courier} = vm.runInNewContext([...code, ';({Kit, Courier})'].join('\n'));
const keys = new Set(JSON.parse(fs.readFileSync(path.join(root, 'Catalog.json'))).entries.map(p => p.key));
const layers = ['scarf', 'tail', 'thigh', 'shin', 'knee', 'shoe', 'coat', 'bag',
                'head', 'arm', 'cuff', 'glove', 'gun'];
const frames = 96, stride = 452;
const bytes = Buffer.alloc(8 * frames * stride);
let at = 0;
function floats(...values) {
    for (const value of values) {
        assert(Number.isFinite(value));
        at = bytes.writeFloatLE(value, at);
    }
}

function writePose(state) {
    const start = at, q = Courier.layout(state, Kit.preset(0));
    assert.equal(q.bones.length, 22);
    floats(...q.receiver, ...q.dir, q.kick, q.tug, ...q.H, ...q.f,
           ...q.shoulders[0], ...q.shoulders[1], state.reload, q.gun[0]);
    for (const b of q.bones) {
        const type = layers.indexOf(b.kind);
        assert(type >= 0);
        for (let id = 0; id < (b.slot === 5 ? 5 : 4); id++) {
            if (b.kind !== 'tail' || id === 2) assert(keys.has([b.kind, id, b.i].join('_')));
        }
        for (const v of [type, b.slot, b.i, b.arm + 1]) at = bytes.writeUInt8(v, at);
        if (type < 9) floats(...b.pt, b.a, b.sx, b.sy);
    }
    assert.equal(at - start, stride);
}

// Three breaths and seven flutter cycles nearly coincide at 3.84 seconds.
for (let i = 0; i < 8; i++) {
    const state = Courier.spawn(i * Math.PI / 4);
    for (let frame = 0; frame < frames; frame++) {
        state.clock = frame / 25;
        writePose(state);
    }
}
assert.equal(at, bytes.length);
fs.writeFileSync(path.join(root, 'Idle.bytes'), bytes);
console.log('Idle.bytes | 8 x ' + frames + ' shared idle poses | ' + at + ' bytes');
