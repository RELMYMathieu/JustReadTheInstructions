import http from 'node:http';
import fs from 'node:fs';
import net from 'node:net';
import path from 'node:path';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const ROOT = path.join(HERE, '..');
const WEB = path.join(ROOT, 'GameData', 'JustReadTheInstructions', 'Web');
const DOCS = path.join(ROOT, 'docs');
const STATE = path.join(HERE, '.mock');
const PORT = Number(process.env.PORT || 8099);
const FPS = 30;
const LOOP_FRAMES = 90;
const BOUNDARY = 'jrtiboundary';
const AUDIO_RATE = 48000;
const AUDIO_TICK_MS = 20;
const API_PREFIX = '/api/v1';
const OPENAPI_FILE = path.join(DOCS, 'openapi.json');
const PLUGIN_DATA = path.join(ROOT, 'GameData', 'JustReadTheInstructions', 'PluginData');
const MOCK_KEY = process.env.MOCK_KEY?.trim().toUpperCase();
const PREFLIGHT_MAX_AGE_S = 600;
const MOCK_ALLOWED_HOSTS = (process.env.MOCK_ALLOWED_HOSTS ?? '').split(/[, ]+/).filter(Boolean).map((h) => h.toLowerCase());
const PROXY_HEADERS = ['x-forwarded-for', 'x-forwarded-host', 'x-real-ip', 'forwarded'];
const PRIVATE_NAME_SUFFIXES = ['.ts.net', '.local', '.lan', '.home', '.home.arpa', '.internal', '.localdomain'];
const MOD_VERSION = JSON.parse(fs.readFileSync(path.join(ROOT, 'GameData', 'JustReadTheInstructions', 'JustReadTheInstructions.version'), 'utf8')).VERSION;
const SETTING_RANGES = { brightness: [-1, 1], contrast: [0, 3], gamma: [0.1, 5], soundGain: [-24, 24] };

const FEEDS = [
    [10, 'screenshot-3.png', 'crop=2320:1305:160:100'],
    [11, 'screenshot-1.png', 'crop=1646:926:1700:0'],
    [12, 'screenshot-4.png', 'crop=1280:720:0:0'],
    [13, 'screenshot-2.png', 'crop=1280:720:0:0'],
    [14, 'screenshot-1.png', 'crop=1100:619:60:80,hflip'],
];

function renderFrames(id, source, crop) {
    const dir = path.join(STATE, 'frames', String(id));
    if (fs.existsSync(dir) && fs.readdirSync(dir).length > 0) return dir;
    fs.mkdirSync(dir, { recursive: true });
    const pan = `${crop},scale=1408:792,crop=1280:720:'64+64*sin(2*PI*n/${LOOP_FRAMES})':'36+36*cos(2*PI*n/${LOOP_FRAMES})'`;
    const result = spawnSync('ffmpeg', ['-v', 'error', '-y', '-loop', '1', '-i', path.join(DOCS, source), '-frames:v', String(LOOP_FRAMES), '-vf', pan, '-q:v', '6', path.join(dir, '%03d.jpg')]);
    if (result.status !== 0) fs.copyFileSync(path.join(DOCS, source), path.join(dir, 'still.png'));
    return dir;
}

const frames = new Map();
for (const [id, source, crop] of FEEDS) {
    const dir = renderFrames(id, source, crop);
    frames.set(id, fs.readdirSync(dir).sort().map((f) => fs.readFileSync(path.join(dir, f))));
}

const cameras = new Map([
    [10, { name: 'Atlantis.Aerocam Booster' }],
    [11, { name: 'Sally-Hut 1.Aerocam180' }],
    [12, { name: 'Sally-Hut 1.Nadir' }],
    [13, { name: 'Kerbal X.Booster Sep' }],
    [14, { name: 'Kerbal X.Docking Port Cam with a rather long name for overflow' }],
]);
for (const [id, cam] of cameras) Object.assign(cam, { id, online: true, streamClients: 0, previewClients: 0, recording: null, settings: { brightness: 0, contrast: 1, gamma: 1, fov: 60, fovMin: 20, fovMax: 90, mic: 'game', soundGain: 0, autoGain: false, mastering: false }, audioClients: 0 });
Object.assign(cameras.get(12).settings, { fovMin: 60, fovMax: 60 });

const FOV_UNLOCKED = process.env.MOCK_UNLOCK_FOV === '1';
const fovLimits = ({ fovMin, fovMax }) => (FOV_UNLOCKED ? { fovLimitMin: 0.25, fovLimitMax: 120 } : { fovLimitMin: fovMin, fovLimitMax: fovMax });

function clampFov(settings, fov) {
    const { fovLimitMin, fovLimitMax } = fovLimits(settings);
    return clamp(fov, fovLimitMin, fovLimitMax);
}

const PAN_SLEW_DEG_PER_S = 90;
const PAN_RATE_DEG_PER_S = 25;
const PAN_RATE_HOLD_MS = 600;
const PAN_TICK_MS = 50;

const ZOOM_DOUBLINGS_PER_S = 1;

function makePan(pitchMin, pitchMax) {
    return { yaw: 0, pitch: 0, targetYaw: 0, targetPitch: 0, yawRate: 0, pitchRate: 0, rateUntil: 0, track: 'off', pitchMin, pitchMax };
}
cameras.get(10).pan = makePan(-45, 90);
cameras.get(11).pan = makePan(-60, 90);
const wrap = (deg) => ((deg + 540) % 360) - 180;

const clamp = (v, min, max) => Math.min(max, Math.max(min, v));
const towards = (v, target, step) => Math.abs(target - v) <= step ? target : v + Math.sign(target - v) * step;

setInterval(() => {
    const dt = PAN_TICK_MS / 1000;
    for (const cam of cameras.values()) {
        if (Date.now() < (cam.zoomUntil ?? 0) && cam.zoomRate) {
            cam.settings.fov = clampFov(cam.settings, cam.settings.fov * 2 ** (-cam.zoomRate * ZOOM_DOUBLINGS_PER_S * dt));
        }
        const pan = cam.pan;
        if (!pan) continue;
        if (pan.track !== 'off') {
            const t = Date.now() / 1000;
            pan.targetYaw = pan.yaw + wrap(40 * Math.sin(t / 6) - pan.yaw);
            pan.targetPitch = clamp(15 + 10 * Math.sin(t / 4), pan.pitchMin, pan.pitchMax);
        } else if (Date.now() < pan.rateUntil) {
            pan.targetYaw += pan.yawRate * PAN_RATE_DEG_PER_S * dt;
            pan.targetPitch = clamp(pan.targetPitch + pan.pitchRate * PAN_RATE_DEG_PER_S * dt, pan.pitchMin, pan.pitchMax);
        }
        pan.yaw = towards(pan.yaw, pan.targetYaw, PAN_SLEW_DEG_PER_S * dt);
        pan.pitch = towards(pan.pitch, pan.targetPitch, PAN_SLEW_DEG_PER_S * dt);
    }
}, PAN_TICK_MS);

function applyPan(pan, body) {
    if (!pan) return;
    if (body.panYaw != null || body.panPitch != null) {
        if (body.panYaw != null) pan.targetYaw = pan.yaw + wrap(body.panYaw - pan.yaw);
        pan.targetPitch = clamp(body.panPitch ?? pan.targetPitch, pan.pitchMin, pan.pitchMax);
        pan.track = 'off';
    }
    if (body.panYawRate != null || body.panPitchRate != null) {
        pan.yawRate = clamp(body.panYawRate ?? pan.yawRate, -1, 1);
        pan.pitchRate = clamp(body.panPitchRate ?? pan.pitchRate, -1, 1);
        pan.rateUntil = Date.now() + PAN_RATE_HOLD_MS;
        if (pan.yawRate !== 0 || pan.pitchRate !== 0) pan.track = 'off';
    }
    if (['off', 'vessel', 'target'].includes(body.track)) pan.track = body.track;
}

function panJson(pan) {
    const { yaw, pitch, pitchMin, pitchMax, track } = pan;
    return { yaw: +wrap(yaw).toFixed(1), pitch: +pitch.toFixed(1), pitchMin, pitchMax, track };
}

const launchId = 'mock' + Date.now().toString(16);
const layouts = new Map();
const eventClients = new Set();
const program = { layout: null, version: 0 };

function eventMessage(event, data) {
    return `event: ${event}\ndata: ${JSON.stringify(data)}\n\n`;
}

function broadcast(event, data) {
    for (const res of eventClients) res.write(eventMessage(event, data));
}

function setProgram(layout) {
    program.layout = layout;
    program.version++;
    broadcast('program', program);
}

function events(req, res) {
    res.writeHead(200, { 'Content-Type': 'text/event-stream; charset=utf-8', 'Cache-Control': 'no-cache' });
    res.write(`retry: 2000\n\n${eventMessage('program', program)}`);
    eventClients.add(res);
    const ping = setInterval(() => res.write(': ping\n\n'), 15000);
    req.on('close', () => { clearInterval(ping); eventClients.delete(res); });
}

const recordingsDir = path.join(STATE, 'recordings');
fs.mkdirSync(recordingsDir, { recursive: true });
if (fs.readdirSync(recordingsDir).length === 0) {
    fs.writeFileSync(path.join(recordingsDir, 'Atlantis.Aerocam_Booster__cam10__2026-09-25_210455.mp4'), Buffer.alloc(1024 * 1024 * 4));
    fs.writeFileSync(path.join(recordingsDir, 'Sally-Hut_1.Nadir__cam12__2026-09-26_101002.mp4'), Buffer.alloc(1024 * 1024 * 3));
}

const types = { '.html': 'text/html; charset=utf-8', '.css': 'text/css', '.js': 'application/javascript', '.png': 'image/png', '.svg': 'image/svg+xml', '.json': 'application/json', '.mp4': 'video/mp4', '.otf': 'font/otf' };

function frameFor(id) {
    const list = frames.get(id) ?? frames.get(10);
    return list[Math.floor(Date.now() / (1000 / FPS)) % list.length];
}

function json(res, value, status = 200) {
    const body = JSON.stringify(value);
    res.writeHead(status, { 'Content-Type': 'application/json; charset=utf-8', 'Content-Length': Buffer.byteLength(body) });
    res.end(body);
}

function text(res, status, message) {
    res.writeHead(status, { 'Content-Type': 'text/plain' });
    res.end(message);
}

function readBody(req) {
    return new Promise((resolve) => {
        const chunks = [];
        req.on('data', (c) => chunks.push(c));
        req.on('end', () => resolve(Buffer.concat(chunks).toString('utf8')));
    });
}

function recordingInfo(cam) {
    if (!cam.recording) return null;
    const r = cam.recording;
    const elapsed = (r.paused ? r.pausedAt : Date.now()) - r.startedAt;
    return { file: r.file, paused: r.paused, elapsedMs: elapsed, bytes: Math.floor(elapsed * 120), framesWritten: Math.floor(elapsed / 33), framesDropped: 0, error: null };
}

function cameraList() {
    return [...cameras.values()].filter((c) => c.online).map((c) => ({
        id: c.id, name: c.name, streaming: true, viewerCount: c.streamClients,
        snapshotUrl: `${API_PREFIX}/camera/${c.id}/snapshot`, videoUrl: `${API_PREFIX}/camera/${c.id}/stream`, previewUrl: `${API_PREFIX}/camera/${c.id}/preview`, streamUrl: `/viewer.html?id=${c.id}`, mic: c.settings.mic, canPan: Boolean(c.pan), track: c.pan?.track ?? 'off', recording: recordingInfo(c),
    }));
}

function writePart(res, jpeg, id) {
    res.write(`--${BOUNDARY}\r\nContent-Type: image/jpeg\r\nContent-Length: ${jpeg.length}\r\n${id != null ? `X-Camera-Id: ${id}\r\n` : ''}\r\n`);
    res.write(jpeg);
    res.write('\r\n');
}

function stream(req, res, ids, preview, tagged) {
    const cams = ids.map((id) => cameras.get(id)).filter((c) => c?.online);
    if (cams.length === 0) return text(res, 404, 'No matching cameras');
    res.writeHead(200, { 'Content-Type': `multipart/x-mixed-replace; boundary=${BOUNDARY}`, 'Cache-Control': 'no-cache' });
    const key = preview ? 'previewClients' : 'streamClients';
    for (const c of cams) c[key]++;
    const timer = setInterval(() => {
        let any = false;
        for (const c of cams) {
            if (!c.online) continue;
            any = true;
            writePart(res, frameFor(c.id), tagged ? c.id : null);
        }
        if (!any) { clearInterval(timer); res.end(); }
    }, 1000 / FPS);
    const done = () => { clearInterval(timer); for (const c of cams) c[key]--; };
    req.on('close', done);
}

function wavStreamHeader() {
    const header = Buffer.alloc(44);
    header.write('RIFF', 0);
    header.writeUInt32LE(0xffffffff, 4);
    header.write('WAVEfmt ', 8);
    header.writeUInt32LE(16, 16);
    header.writeUInt16LE(1, 20);
    header.writeUInt16LE(2, 22);
    header.writeUInt32LE(AUDIO_RATE, 24);
    header.writeUInt32LE(AUDIO_RATE * 4, 28);
    header.writeUInt16LE(4, 32);
    header.writeUInt16LE(16, 34);
    header.write('data', 36);
    header.writeUInt32LE(0xffffffff, 40);
    return header;
}

function audio(req, res, cam) {
    res.writeHead(200, { 'Content-Type': 'audio/wav', 'Cache-Control': 'no-cache' });
    res.write(wavStreamHeader());
    cam.audioClients++;
    const pitch = 40 + (cam.id % 5) * 12;
    const startedAt = performance.now();
    let frame = 0;
    let rumble = 0;
    const timer = setInterval(() => {
        const due = Math.floor((performance.now() - startedAt) * AUDIO_RATE / 1000);
        const frames = due - frame;
        if (frames <= 0) return;
        const block = Buffer.alloc(frames * 4);
        for (let i = 0; i < frames; i++, frame++) {
            const t = frame / AUDIO_RATE;
            rumble = rumble * 0.985 + (Math.random() * 2 - 1) * 0.015;
            const sample = Math.sin(2 * Math.PI * pitch * t) * 0.15 + rumble * 2;
            const pan = Math.sin(2 * Math.PI * 0.1 * t);
            block.writeInt16LE(Math.round(sample * (1 - pan) * 0.5 * 32767), i * 4);
            block.writeInt16LE(Math.round(sample * (1 + pan) * 0.5 * 32767), i * 4 + 2);
        }
        res.write(block);
    }, AUDIO_TICK_MS);
    req.on('close', () => {
        clearInterval(timer);
        cam.audioClients--;
    });
}

function sample() {
    const cams = [...cameras.values()].filter((c) => c.online);
    return {
        utc: new Date().toISOString(), fps: 58 + Math.random() * 4, frame_ms_avg: 16.8 + Math.random(), frame_ms_max: 24 + Math.random() * 6,
        jrti_ms_avg: 2.1 + Math.random(), jrti_ms_max: 5 + Math.random() * 3, gc_per_s: 0.2, gc_frame_ms_max: 31, heap_mb: 1840 + Math.random() * 20,
        pool_busy: 3, pool_min: 12, pool_io_busy: 1, stream_clients: cams.reduce((s, c) => s + c.streamClients, 0),
        preview_clients: cams.reduce((s, c) => s + c.previewClients, 0), recordings: cams.filter((c) => c.recording).length,
        spread: 1, max_fps: FPS, camera_count: cams.length,
        audio_cameras: cams.filter((c) => c.audioClients > 0).length, audio_voices: 14, audio_main_ms_avg: 0.12 + Math.random() * 0.05, audio_main_ms_max: 0.3 + Math.random() * 0.2,
        audio_mix_ms_avg: 0.6 + Math.random() * 0.2, audio_mix_ms_max: 1.5 + Math.random(), audio_skipped_sounds: 0,
        gpu_timing: 'on', gpu_frames: 60, gpu_dropped: 0, gpu_span_ms_avg: 11 + Math.random(), gpu_span_ms_max: 15 + Math.random() * 3,
        gpu_game_ms_avg: 8 + Math.random(), gpu_jrti_ms_avg: cams.length * 0.9, gpu_jrti_ms_max: cams.length * 1.6,
        gpu_setup_ms: cams.length * 0.05, gpu_near_ms: cams.length * 0.5, gpu_far_terrain_ms: cams.length * 0.25, gpu_scaled_ms: cams.length * 0.06,
        gpu_galaxy_ms: cams.length * 0.02, gpu_ground_fx_ms: cams.length * 0.3, gpu_finish_ms: cams.length * 0.04,
        vram_used_mb: 7480 + Math.random() * 40, vram_budget_mb: 7600, vram_shared_mb: 410, jrti_targets_mb: cams.length * 7,
        cameras: cams.map((c) => ({
            camera_id: c.id, camera: c.name, mode: c.id % 2 ? 'window' : 'stream', renders_per_s: 29.5 + Math.random(), render_ms_avg: 3 + Math.random() * 2, render_ms_max: 7 + Math.random() * 4,
            stream_fps: c.streamClients + c.previewClients > 0 ? 28 + Math.random() * 2 : 0, capture_ms_avg: 0.05, capture_ms_max: 0.1, readback_ms_avg: 21, readback_ms_max: 38,
            readback_copy_ms_avg: 0.4, encode_wait_ms_avg: 0.3, encode_wait_ms_max: 2, encode_ms_avg: 9.5, encode_ms_max: 14, jpeg_kb_avg: 96, deferred_per_s: 0.4,
            stream_clients: c.streamClients, preview_clients: c.previewClients,
            gpu_ms_avg: 1.8 + Math.random() * 0.4, gpu_ms_max: 3 + Math.random(), gpu_setup_ms_avg: 0.1, gpu_near_ms_avg: 1, gpu_far_terrain_ms_avg: 0.5,
            gpu_scaled_ms_avg: 0.12, gpu_galaxy_ms_avg: 0.04, gpu_ground_fx_ms_avg: 0.3, gpu_finish_ms_avg: 0.08,
        })),
    };
}

function openApi() {
    return JSON.parse(fs.readFileSync(OPENAPI_FILE, 'utf8'));
}

function operations() {
    return Object.entries(openApi().paths).flatMap(([template, methods]) => Object.entries(methods).map(([method, op]) => ({
        id: op.operationId, method: method.toUpperCase(), template, summary: op.summary, writes: Boolean(op.security),
    })));
}

function matchesTemplate(template, p) {
    const want = template.split('/').filter(Boolean);
    const got = p.split('/').filter(Boolean);
    return want.length === got.length && want.every((segment, i) => segment.startsWith('{') || segment === got[i]);
}

function isWrite(method, p) {
    const ops = operations().filter((op) => matchesTemplate(op.template, p));
    const exact = ops.find((op) => op.method === method || (method === 'HEAD' && op.method === 'GET'));
    return exact ? exact.writes : ops.some((op) => op.writes);
}

function discovery() {
    const routes = operations().map(({ id, method, template, summary, writes }) => ({
        id, methods: [method], path: API_PREFIX + (template === '/' ? '' : template), summary, writes,
    }));
    return { name: 'Just Read The Instructions', version: MOD_VERSION, api: 1, launchId, features: { inGameRecording: true, codecs: ['h264', 'av1'], controlKeyRequired: Boolean(MOCK_KEY) }, routes };
}

function isLocalhostOrigin(origin) {
    try {
        const { hostname } = new URL(origin);
        return ['localhost', '127.0.0.1', '[::1]'].includes(hostname) || hostname.endsWith('.localhost');
    } catch {
        return false;
    }
}

function hostName(hostHeader) {
    try {
        return new URL(`http://${hostHeader}`).hostname.replace(/^\[|\]$/g, '').toLowerCase();
    } catch {
        return null;
    }
}

function isLoopbackName(name) {
    return name === 'localhost' || name.endsWith('.localhost') || name === '::1' || /^127\./.test(name);
}

function isAllowedHost(hostHeader) {
    if (!hostHeader) return true;
    const name = hostName(hostHeader);
    if (!name) return false;
    if (net.isIP(name) || isLoopbackName(name) || !name.includes('.') || PRIVATE_NAME_SUFFIXES.some((suffix) => name.endsWith(suffix))) return true;
    return MOCK_ALLOWED_HOSTS.includes(name);
}

function isDirectFromThisComputer(req) {
    const remote = req.socket.remoteAddress?.replace(/^::ffff:/, '') ?? '';
    const local = req.socket.localAddress?.replace(/^::ffff:/, '') ?? '';
    const name = hostName(req.headers.host ?? '');
    return (remote === local || isLoopbackName(remote)) && Boolean(name) && isLoopbackName(name)
        && PROXY_HEADERS.every((header) => !req.headers[header]);
}

function isSameOrigin(origin, hostHeader) {
    try {
        return new URL(origin).host.toLowerCase() === (hostHeader ?? '').toLowerCase();
    } catch {
        return false;
    }
}

function isBlockedCrossSite(req) {
    const origin = req.headers.origin;
    if (!origin || isSameOrigin(origin, req.headers.host) || isLocalhostOrigin(origin)) return req.headers['sec-fetch-site'] === 'cross-site' && !origin;
    return true;
}

function providedKey(req, url) {
    const header = req.headers.authorization ?? '';
    const key = /^bearer /i.test(header) ? header.slice(7) : url.searchParams.get('key');
    return key?.trim().toUpperCase();
}

function insideRoot(root, rel) {
    const full = path.join(root, rel);
    const base = path.normalize(root + path.sep);
    return full === path.normalize(root) || full.startsWith(base) ? full : null;
}

function sendStatic(res, full) {
    if (!full || !fs.existsSync(full) || fs.statSync(full).isDirectory()) return text(res, 404, 'Not found');
    res.writeHead(200, { 'Content-Type': types[path.extname(full)] ?? 'application/octet-stream', 'Cache-Control': 'no-cache' });
    fs.createReadStream(full).pipe(res);
}

function compareIgnoringCase(a, b) {
    const left = a.toUpperCase();
    const right = b.toUpperCase();
    return left < right ? -1 : left > right ? 1 : 0;
}

function settingsJson(cam) {
    const settings = { ...cam.settings, ...fovLimits(cam.settings), fovUnlocked: FOV_UNLOCKED };
    return cam.pan ? { ...settings, pan: panJson(cam.pan) } : settings;
}

function applySettings(cam, changes) {
    for (const [key, value] of Object.entries(changes)) {
        const range = SETTING_RANGES[key];
        cam.settings[key] = range && typeof value === 'number' ? clamp(value, range[0], range[1]) : value;
    }
    cam.settings.fov = clampFov(cam.settings, cam.settings.fov);
}

function listRecordings() {
    const active = new Set([...cameras.values()].filter((c) => c.recording).map((c) => c.recording.file));
    return fs.readdirSync(recordingsDir).filter((f) => /\.(mp4|webm|mkv)$/i.test(f)).map((file) => {
        const stat = fs.statSync(path.join(recordingsDir, file));
        return { file, bytes: stat.size, modified: stat.mtime.toISOString(), recording: active.has(file) };
    }).sort((a, b) => b.modified.localeCompare(a.modified));
}

function gameRecording(res, cam, action, codec) {
    if (action === 'start' && !cam.recording) {
        const stamp = new Date().toISOString().replace(/[-:]/g, '').replace('T', '_').slice(0, 15);
        const file = `${cam.name.replace(/[\\/:*?"<>|\s]+/g, '_')}__cam${cam.id}__${stamp}.mp4`;
        cam.recording = { file, startedAt: Date.now(), paused: false, codec };
        fs.writeFileSync(path.join(recordingsDir, file), Buffer.alloc(1024));
    } else if (action === 'stop' || action === 'discard') {
        const stopped = cam.recording && { file: cam.recording.file, saved: action === 'stop', framesWritten: Math.floor((Date.now() - cam.recording.startedAt) / 33), framesDropped: 0 };
        if (cam.recording && action === 'discard') fs.rmSync(path.join(recordingsDir, cam.recording.file), { force: true });
        cam.recording = null;
        return json(res, stopped ?? null);
    } else if (action === 'pause' && cam.recording && !cam.recording.paused) {
        Object.assign(cam.recording, { paused: true, pausedAt: Date.now() });
    } else if (action === 'resume' && cam.recording?.paused) {
        cam.recording.startedAt += Date.now() - cam.recording.pausedAt;
        cam.recording.paused = false;
    }
    json(res, recordingInfo(cam));
}

function serveFile(req, res, file, type, download) {
    const stat = fs.statSync(file);
    const headers = { 'Content-Type': type, 'Accept-Ranges': 'bytes', 'Cache-Control': 'no-cache' };
    if (download) headers['Content-Disposition'] = `attachment; filename="${path.basename(file)}"`;
    const range = /bytes=(\d*)-(\d*)/.exec(req.headers.range ?? '');
    if (range) {
        const start = range[1] ? Number(range[1]) : 0;
        const end = range[2] ? Number(range[2]) : stat.size - 1;
        res.writeHead(206, { ...headers, 'Content-Range': `bytes ${start}-${end}/${stat.size}`, 'Content-Length': end - start + 1 });
        fs.createReadStream(file, { start, end }).pipe(res);
        return;
    }
    res.writeHead(200, { ...headers, 'Content-Length': stat.size });
    fs.createReadStream(file).pipe(res);
}

const server = http.createServer(async (req, res) => {
    const url = new URL(req.url, `http://${req.headers.host}`);
    const pathname = url.pathname.replace(/\/+$/, '') || '/';
    const versioned = pathname.startsWith(`${API_PREFIX}/`);
    const p = versioned ? pathname.slice(API_PREFIX.length) : pathname;
    const parts = p.split('/').filter(Boolean);
    const origin = req.headers.origin;
    const cors = Boolean(origin) && isLocalhostOrigin(origin) && origin !== `http://${req.headers.host}`;
    try {
        if (!isAllowedHost(req.headers.host)) return text(res, 403, "This name is not allowed here. Use the computer's IP address, or add the name to AllowedHosts in PluginData/settings.cfg");
        if (cors) {
            res.setHeader('Access-Control-Allow-Origin', origin);
            res.setHeader('Vary', 'Origin');
        }
        if (cors && req.method === 'OPTIONS') {
            res.writeHead(204, {
                'Access-Control-Allow-Methods': 'GET, POST, PUT, DELETE',
                'Access-Control-Allow-Headers': 'Authorization, Content-Type',
                'Access-Control-Allow-Private-Network': 'true',
                'Access-Control-Max-Age': String(PREFLIGHT_MAX_AGE_S),
            });
            return res.end();
        }
        if (isWrite(req.method, p)) {
            if (isBlockedCrossSite(req)) return text(res, 403, 'Pages from other websites cannot change anything here');
            if (MOCK_KEY && !isDirectFromThisComputer(req) && providedKey(req, url) !== MOCK_KEY) {
                res.setHeader('WWW-Authenticate', 'Bearer realm="JRTI"');
                return text(res, 401, "This needs the control key shown in the game's JRTI settings");
            }
        }
        if (pathname === API_PREFIX) return json(res, discovery());
        if (versioned && p === '/openapi.json') return json(res, openApi());
        if (p === '/session') return json(res, { launchId, inGameRecording: true, codecs: ['h264', 'av1'], version: MOD_VERSION, lanUrls: [`http://192.168.1.42:${PORT}/`], controlKeyRequired: Boolean(MOCK_KEY) });
        if (p === '/cameras') return json(res, cameraList());
        if (p === '/debug/stats') return json(res, sample());
        if (p === '/events') return events(req, res);
        if (parts[0] === 'program') {
            if (parts.length === 1) return json(res, program);
            if (parts[1] === 'clear') { setProgram(null); return json(res, program); }
            if (parts[1] === 'take' && parts[2]) {
                const name = decodeURIComponent(parts[2]);
                if (!layouts.has(name)) return text(res, 404, `No saved layout named ${name}`);
                setProgram(name);
                return json(res, program);
            }
            return text(res, 404, 'Use GET /program, /program/take/<layout> or /program/clear');
        }
        if (p === '/streams') return stream(req, res, (url.searchParams.get('ids') ?? '').split(',').map(Number), url.searchParams.get('preview') === '1', true);
        if (parts[0] === 'mock' && parts[1] === 'toggle') {
            const cam = cameras.get(Number(parts[2]));
            if (cam) cam.online = !cam.online;
            return json(res, { online: cam?.online });
        }
        if (parts[0] === 'layouts') {
            if (parts.length === 1) return json(res, [...layouts].map(([name, v]) => ({ name, updated: v.updated })).sort((a, b) => compareIgnoringCase(a.name, b.name)));
            const name = decodeURIComponent(parts[1]);
            if (!/^[\p{L}\p{N} _-]{1,64}$/u.test(name)) return text(res, 400, 'Invalid layout name');
            if (req.method === 'GET') {
                const layout = layouts.get(name);
                if (!layout) return text(res, 404, 'Layout not found');
                res.writeHead(200, { 'Content-Type': 'application/json' });
                return res.end(layout.body);
            }
            if (req.method === 'PUT' || req.method === 'POST') {
                const body = await readBody(req);
                if (!body.trim().startsWith('{') || body.length > 65536) return text(res, 400, 'Expected a JSON object');
                layouts.set(name, { body, updated: new Date().toISOString() });
                broadcast('layout', { name });
                res.writeHead(204); return res.end();
            }
            if (req.method === 'DELETE') {
                layouts.delete(name);
                broadcast('layout', { name });
                if (program.layout === name) setProgram(null);
                res.writeHead(204); return res.end();
            }
            return text(res, 405, 'Method not allowed');
        }
        if (parts[0] === 'recordings') {
            if (parts.length === 1) return json(res, listRecordings());
            if (parts.length === 2) {
                const file = decodeURIComponent(parts[1]);
                const full = path.join(recordingsDir, path.basename(file));
                if (!fs.existsSync(full)) return text(res, 404, 'Recording not found');
                return serveFile(req, res, full, 'video/mp4', url.searchParams.get('download') === '1');
            }
            res.writeHead(200); return res.end();
        }
        if (parts[0] === 'camera') {
            const cam = cameras.get(Number(parts[1]));
            if (!cam || !cam.online) return text(res, 404, 'Camera not found');
            switch (parts[2]) {
                case 'snapshot': { const jpeg = frameFor(cam.id); res.writeHead(200, { 'Content-Type': 'image/jpeg', 'Content-Length': jpeg.length }); return res.end(jpeg); }
                case 'stream': return stream(req, res, [cam.id], false);
                case 'preview': return stream(req, res, [cam.id], true);
                case 'audio': return audio(req, res, cam);
                case 'status': return text(res, 200, 'ok');
                case 'settings':
                    if (req.method === 'POST') {
                        const { panYaw, panPitch, panYawRate, panPitchRate, track, zoomRate, ...rest } = JSON.parse(await readBody(req));
                        applyPan(cam.pan, { panYaw, panPitch, panYawRate, panPitchRate, track });
                        if (zoomRate != null) Object.assign(cam, { zoomRate: clamp(zoomRate, -1, 1), zoomUntil: Date.now() + PAN_RATE_HOLD_MS });
                        applySettings(cam, rest);
                    }
                    return json(res, settingsJson(cam));
                case 'recording': return gameRecording(res, cam, parts[3], url.searchParams.get('codec'));
                default: return text(res, 404, 'Unknown action');
            }
        }
        if (versioned) return text(res, 404, `Unknown route, see ${API_PREFIX} for the list`);
        if (parts[0] === 'apps') {
            const full = insideRoot(path.join(PLUGIN_DATA, 'Apps'), decodeURIComponent(parts.slice(1).join('/')));
            if (full && fs.existsSync(full) && fs.statSync(full).isDirectory()) {
                if (!url.pathname.endsWith('/')) { res.writeHead(302, { Location: `${url.pathname}/` }); return res.end(); }
                return sendStatic(res, path.join(full, 'index.html'));
            }
            return sendStatic(res, full);
        }
        const rel = p === '/' ? 'index.html' : decodeURIComponent(p.slice(1));
        const custom = insideRoot(path.join(PLUGIN_DATA, 'Web'), rel);
        sendStatic(res, custom && fs.existsSync(custom) ? custom : insideRoot(WEB, rel));
    } catch (err) {
        console.error(err);
        if (!res.headersSent) text(res, 500, String(err));
    }
});

server.listen(PORT, () => console.log(`mock JRTI on http://localhost:${PORT}/`));
