'use strict';

// 在项目任意目录运行 node <路径>/check.cjs。只读配置，在内存里执行规则。
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { weapons, create, reveal, finish, operate } = require('./rules.js');

const trials = 50_000;
const seed = 0x070012;
const success = 0.70;
const gearPath = path.resolve(__dirname, '../../Assets/LastConvoy/Resources/ConvoyLayers/Gear.json');
const gear = JSON.parse(fs.readFileSync(gearPath, 'utf8').replace(/^\uFEFF/, ''));

// Mulberry32。把失败次数和物品生成分成两条独立随机序列。
function randomFrom(initial) {
  let state = initial;
  return () => {
    state = (state + 0x6D2B79F5) >>> 0;
    let x = Math.imul(state ^ (state >>> 15), 1 | state);
    x ^= x + Math.imul(x ^ (x >>> 7), 61 | x);
    return ((x ^ (x >>> 14)) >>> 0) / 4294967296;
  };
}

const ids = weapons.map(w => w.id);
assert.equal(ids.length, 8);
assert.equal(new Set(ids).size, 8);
assert.deepEqual([...ids].sort(), gear.weapons.map(w => w.id).sort(), '武器 ID 与 Gear.json 不符');
for (const w of weapons) assert.equal(w.cores.length, 2, w.id + ' 需要两个核心');

function checkProgress(s, wins, parts, held) {
  assert.equal(s.wins, wins);
  assert.equal(s.parts, parts);
  assert.equal(s.bag.length, wins);
  assert.equal(s.held, held);
}

// 覆盖换目标、出货后翻车、重复结算，以及跨两轮的 4 / 8 / 12 章。
const checkRng = randomFrom(7);
const noReroll = () => assert.fail('待带回的物品被重新抽取');
for (let start = 0; start < 16; start++) {
  const s = create();
  checkProgress(s, 0, 0, null);
  finish(s, 'win');
  checkProgress(s, 0, 0, null);
  finish(s, 'fall');
  checkProgress(s, 0, 1, null);
  const seen = new Set();
  for (let n = 1; n <= 24; n++) {
    const target = (start + n - 1) % 16;
    const w = target >> 1, c = target % 2;
    const item = reveal(s, w, c, checkRng);
    assert.ok(item.uid != null && !seen.has(item.uid), '同一存档的奖励 UID 须唯一');
    seen.add(item.uid);
    assert.ok(Number.isInteger(item.w) && item.w >= 0 && item.w < 8);
    assert.ok([0, 1].includes(item.c));
    assert.ok([1, 2, 3].includes(item.q));
    if (n === 1) {
      assert.equal(item.w, w);
      assert.equal(item.c, c);
      assert.equal(item.q, 1);
    }
    assert.equal(item.affixes.length, item.q === 1 ? 1 : 2);
    const melee = ['bat', 'fire-axe'].includes(ids[item.w]);
    assert.ok([0, 1, melee ? 3 : 2].includes(item.affixes[0].id));
    if (item.q > 1) assert.ok([4, 5, 6].includes(item.affixes[1].id));
    for (const a of item.affixes) assert.ok([0, 1, 2].includes(a.level));
    if (n % 4 === 0) {
      assert.equal(item.w, w);
      assert.equal(item.c, c);
      assert.ok(item.q >= 2);
    }
    if (n % 12 === 0) assert.equal(item.q, 3);
    const before = structuredClone(item);
    const pendingParts = 1 + 6 * (n - 1);
    checkProgress(s, n - 1, pendingParts, item);
    assert.equal(reveal(s, w, c, noReroll), item);
    finish(s, 'lost');
    checkProgress(s, n - 1, pendingParts + 2, item);
    assert.equal(reveal(s, (w + 1) % 8, 1 - c, noReroll), item);
    assert.deepEqual(item, before);
    finish(s, 'win');
    checkProgress(s, n, pendingParts + 6, null);
    assert.equal(s.bag.at(-1).uid, item.uid);
    finish(s, 'win');
    checkProgress(s, n, pendingParts + 6, null);
  }
}

// 第 4 胜结算后可把指定蓝装升紫。保留原核心与首词条，不可无限刷档或误拆。
{
  const s = create();
  const next = () => {
    const item = reveal(s, 0, 1, checkRng);
    assert.ok(finish(s, 'win'));
    return item;
  };
  const first = next();
  const firstMod = { ...first.affixes[0] };
  const id = first.uid;
  assert.ok(operate(s, id, 'equip'));
  assert.equal(operate(s, id, 'scrap'), false);
  next();
  next();
  assert.equal(operate(s, id, 'upgrade'), false);
  assert.equal(s.parts, 12);
  next();
  assert.ok(operate(s, id, 'upgrade'));
  assert.equal(s.parts, 0);
  assert.deepEqual([first.w, first.c, first.q], [0, 1, 2]);
  assert.deepEqual(first.affixes[0], firstMod);
  assert.equal(first.affixes[1].level, 0);
  assert.equal(operate(s, id, 'raise', 1), false);
  while (s.wins < 12) next();
  assert.equal(operate(s, id, 'upgrade'), false);
  assert.ok(operate(s, id, 'raise', 1));
  assert.ok(operate(s, id, 'raise', 1));
  assert.equal(operate(s, id, 'raise', 1), false);
  assert.equal(first.affixes[1].level, 2);
  const prev = first.affixes[1].id;
  assert.ok(operate(s, id, 'swap', 1));
  assert.notEqual(first.affixes[1].id, prev);
  assert.equal(first.affixes[1].level, 0);
  assert.equal(s.parts, 32 - 6 * 2 - 8);
  const orange = s.bag.at(-1);
  assert.ok(operate(s, orange.uid, 'equip'));
  assert.ok(operate(s, id, 'scrap'));
  assert.equal(operate(s, id, 'scrap'), false);
  assert.equal(s.parts, 16);
  assert.equal(s.equipped, orange.uid);
}

// 失败锁货，换装和定向校准不复制任何词条或物品。
{
  const s = create();
  const t = reveal(s, 0, 0, () => 0);
  finish(s, 'lost');
  finish(s, 'fall');
  assert.equal(s.parts, 3);
  assert.equal(s.held, t);
  finish(s, 'win');
  operate(s, t.uid, 'equip');
  for(let i=2;i<=4;i++) {
    reveal(s,0,1,() => .94);
    finish(s,'win');
  }
  const u=s.bag.at(-1);
  const orig=structuredClone(t.affixes[0]),incoming=structuredClone(u.affixes[0]);
  assert.equal(operate(s, u.uid, 'transfer', 1), false);
  assert.equal(operate(s, s.bag[1].uid, 'transfer', 0), false);
  assert.ok(operate(s, u.uid, 'transfer', 0));
  assert.deepEqual(t.affixes[0], incoming);
  assert.deepEqual(u.affixes[0], orig);
  assert.equal(operate(s, u.uid, 'swap', 0, 3), false);
  assert.ok(operate(s, u.uid, 'swap', 0, 2));
  assert.deepEqual(u.affixes[0], {id:2,level:0});
  assert.equal(s.parts,7);
  assert.equal(s.bag.length,4);
}

// 解析基准与模拟分离。首胜教学蓝，8 个普通章，2 个定向紫以上，末章定向橙。
function firstDrop(normal, checkpoint) {
  let left = 1, mean = 0;
  for (let n = 1; n <= 11; n++) {
    mean += left;
    left *= 1 - (n === 1 ? 0 : n % 4 === 0 ? checkpoint : normal);
  }
  return { mean: mean + left, before12: 1 - left };
}
const exactOrange = firstDrop(.6 * .5 * .05, .05);
const baseOrange = firstDrop(.6 * .05, .05);
const anyOrange = firstDrop(.05, .05);
const exactPurpleUp = firstDrop(.6 * .5 * .40, 1);
const targetW = ids.indexOf('twins'), targetC = 0;
assert.ok(targetW >= 0);
const draw = randomFrom(seed), escape = randomFrom(seed + 1);
const qualities = [0, 0, 0, 0];
const ordinary = Array.from({ length: 8 }, () => [0, 0]);
const milestoneOrange = { 4: 0, 8: 0 };
let totalExact = 0, totalBase = 0, totalAny = 0, totalPurple = 0;
let early = 0, attempts = 0;
for (let i = 0; i < trials; i++) {
  const s = create();
  let exact = 0, base = 0, any = 0, purple = 0;
  for (let n = 1; n <= 12; n++) {
    const { w, c, q } = reveal(s, targetW, targetC, draw);
    qualities[q]++;
    if (n !== 1 && n % 4 !== 0) ordinary[w][c]++;
    if ((n === 4 || n === 8) && q === 3) milestoneOrange[n]++;
    if (q === 3 && !any) any = n;
    if (w === targetW) {
      if (q === 3 && !base) base = n;
      if (c === targetC) {
        if (q >= 2 && !purple) purple = n;
        if (q === 3 && !exact) exact = n;
      }
    }
    finish(s, 'win');
    // 只对出发次数做几何分布模拟，失败不会推进章数，也不会重新抽物品。
    do { attempts++; } while (escape() >= success);
  }
  assert.ok(exact && base && any && purple && purple <= 4);
  totalExact += exact;
  totalBase += base;
  totalAny += any;
  totalPurple += purple;
  if (exact < 12) early++;
}

function close(label, observed, expected, tolerance) {
  assert.ok(Math.abs(observed - expected) <= tolerance,
    label + ' 偏离预期，实际 ' + observed + '，理论 ' + expected);
}
for (let w = 0; w < 8; w++) {
  for (let c = 0; c < 2; c++) {
    const p = (w === targetW ? .6 : .4 / 7) * .5;
    close(ids[w] + ' 核心 ' + c, ordinary[w][c] / (8 * trials), p,
      6 * Math.sqrt(p * (1 - p) / (8 * trials)));
  }
}
for (const n of [4, 8]) close('第 ' + n + ' 章橙率', milestoneOrange[n] / trials, .05, .006);
const rows = [
  ['蓝色件数', qualities[1], 1 + 8 * .60, .045],
  ['紫色件数', qualities[2], 8 * .35 + 2 * .95, .045],
  ['橙色件数', qualities[3], 1 + 10 * .05, .025],
  ['首次任意橙所需胜数', totalAny, anyOrange.mean, .10],
  ['首次同武器橙所需胜数', totalBase, baseOrange.mean, .10],
  ['首次同武器同核心橙所需胜数', totalExact, exactOrange.mean, .10],
  ['前 11 胜取得同武器同核心橙的概率', early, exactOrange.before12, .012],
  ['首次同武器同核心紫或橙所需胜数', totalPurple, exactPurpleUp.mean, .035],
  ['独立成功率 70% 时集满 12 章的出发次数', attempts, 12 / success, .09]
];
console.log('首轮 12 胜模拟，共 %d 个新档。掉落种子 %d，撤离种子 %d。', trials, seed, seed + 1);
console.log('固定目标 %s，核心索引 %d。仅统计自然掉落，含里程碑，不含制作。', ids[targetW], targetC);
console.log('指标\t模拟均值\t理论期望');
for (const [label, sum, expected, tolerance] of rows) {
  const value = sum / trials;
  close(label, value, expected, tolerance);
  const fmt = n => label.includes('概率') ? (100 * n).toFixed(2) + '%' : n.toFixed(4);
  console.log('%s\t%s\t%s', label, fmt(value), fmt(expected));
}
console.log('通过。武器、核心、结算、重试锁定、改装拆解、跨轮保底和掉落分布均符合规则。');
