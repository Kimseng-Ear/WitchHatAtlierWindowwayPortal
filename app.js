import * as THREE from 'three';
import { HandLandmarker, FilesetResolver } from "https://cdn.jsdelivr.net/npm/@mediapipe/tasks-vision@0.10.0";

/* ================================================================
   PUZZLE CONFIG & STATE
================================================================ */
const CONF = 0.45;
const NOTCH_TOLERANCE = 15;

let rings = {
    directional: { el: document.getElementById('ring-directional'), angle: 0, vel: 0 },
    passcode:    { el: document.getElementById('ring-passcode'),    angle: 0, vel: 0 },
    bolt:        { el: document.getElementById('ring-bolt'),        angle: 0, vel: 0 }
};

const passcodeIcons = [
    { id: 'icon-solar',     char: '⊙', angle: 0,   name: "SOLAR SANCTUM",      kw: "warm+golden+desert+ruins" },
    { id: 'icon-fire',      char: '△', angle: 36,  name: "FIRE CITADEL",       kw: "volcano+lava+ember" },
    { id: 'icon-abyss',     char: '▽', angle: 72,  name: "ABYSSAL GATE",       kw: "underwater+deep+ocean" },
    { id: 'icon-trident',   char: 'ψ', angle: 108, name: "TRIDENT SHORE",      kw: "coastal+storm+ocean" },
    { id: 'icon-jupiter',   char: '♃', angle: 144, name: "GRAND CELESTIAL",    kw: "palatial+starlit+interior" },
    { id: 'icon-rune',      char: 'ᚱ', angle: 180, name: "THE WANDERING ROAD", kw: "forest+path+misty" },
    { id: 'icon-moon',      char: '☽', angle: 216, name: "NIGHT VEIL REALM",   kw: "moonlit+void+city" },
    { id: 'icon-shell',     char: '🐚',angle: 252, name: "THE GREAT HALL",     kw: "warm+stone+interior+hall" },
    { id: 'icon-eye',       char: '👁', angle: 288, name: "VOID SANCTUM",       kw: "dark+astronomy+observatory" },
    { id: 'icon-mountain',  char: '⛰', angle: 324, name: "FROST PEAK",         kw: "frost+mountain+snowscape" }
];

let isAligned = false;
let currentTargetIcon = passcodeIcons[7]; // Default to Great Hall
let totalAlignmentPct = 0;
let preloadedImages = {};
let lastSparkTime = 0;

// Preload Images via Unsplash Source API (Using keywords)
passcodeIcons.forEach(icon => {
    let img = new Image();
    img.src = `https://source.unsplash.com/800x600/?${icon.kw}`;
    preloadedImages[icon.id] = img;
});

/* ================================================================
   DRAG MECHANICS & INERTIA
================================================================ */
let activeRing = null;
let lastAngle = 0;

function getAngle(cx, cy, ex, ey) {
    let theta = Math.atan2(ey - cy, ex - cx);
    return theta * (180 / Math.PI);
}

document.querySelectorAll('.puzzle-ring').forEach(ring => {
    ring.addEventListener('mousedown', (e) => {
        activeRing = ring.id.replace('ring-', '');
        const rect = ring.getBoundingClientRect();
        lastAngle = getAngle(rect.left + rect.width / 2, rect.top + rect.height / 2, e.clientX, e.clientY);
        rings[activeRing].vel = 0;
        e.preventDefault();
    });
});

window.addEventListener('mousemove', (e) => {
    if (!activeRing) return;
    const ringObj = rings[activeRing];
    const rect = ringObj.el.getBoundingClientRect();
    const currentAngle = getAngle(rect.left + rect.width / 2, rect.top + rect.height / 2, e.clientX, e.clientY);
    let delta = currentAngle - lastAngle;
    
    if (delta > 180) delta -= 360;
    if (delta < -180) delta += 360;
    
    // Slow down the drag speed to simulate heavy mechanical rings
    delta *= 0.4;
    
    ringObj.vel = delta;
    ringObj.angle += delta;
    ringObj.el.style.transform = `rotate(${ringObj.angle}deg)`;
    
    lastAngle = currentAngle;
    checkPuzzleLogic();
});
window.addEventListener('mouseup', () => { activeRing = null; });

/* ================================================================
   PHYSICS LOOP
================================================================ */
function physicsLoop() {
    requestAnimationFrame(physicsLoop);
    
    // Bolt Ring Inertia
    if (activeRing !== 'bolt' && Math.abs(rings.bolt.vel) > 0.05) {
        rings.bolt.vel *= 0.94;
        rings.bolt.angle += rings.bolt.vel;
        rings.bolt.el.style.transform = `rotate(${rings.bolt.angle}deg)`;
        checkPuzzleLogic();
    }
    
    // Passcode Ring Inertia
    if (activeRing !== 'passcode' && Math.abs(rings.passcode.vel) > 0.05) {
        rings.passcode.vel *= 0.90;
        rings.passcode.angle += rings.passcode.vel;
        rings.passcode.el.style.transform = `rotate(${rings.passcode.angle}deg)`;
        checkPuzzleLogic();
    }

    // Directional Ring Snap to 0/180
    if (activeRing !== 'directional') {
        rings.directional.vel *= 0.85;
        rings.directional.angle += rings.directional.vel;
        
        let normalized = getNormalizedAngle(rings.directional.angle);
        let targetSnap = (normalized < 90 || normalized > 270) ? 0 : 180;
        let diff = targetSnap - normalized;
        if (diff > 180) diff -= 360;
        if (diff < -180) diff += 360;
        
        rings.directional.angle += diff * 0.1;
        rings.directional.el.style.transform = `rotate(${rings.directional.angle}deg)`;
        checkPuzzleLogic();
    }
}
physicsLoop();

/* ================================================================
   HAND TRACKING
================================================================ */
let handLandmarker, webcamRunning = false, lastTime = -1;
let results = { landmarks: [] };
let lastHandAngle = null;

async function init() {
    const vision = await FilesetResolver.forVisionTasks('https://cdn.jsdelivr.net/npm/@mediapipe/tasks-vision@0.10.0/wasm');
    handLandmarker = await HandLandmarker.createFromOptions(vision, {
        baseOptions: { modelAssetPath: 'https://storage.googleapis.com/mediapipe-models/hand_landmarker/hand_landmarker/float16/1/hand_landmarker.task', delegate: 'GPU' },
        runningMode: 'VIDEO', numHands: 1, minHandDetectionConfidence: 0.1, minTrackingConfidence: 0.1,
    });
    const video = document.getElementById('webcam');
    const stream = await navigator.mediaDevices.getUserMedia({ video: { width: 640, height: 480 } });
    video.srcObject = stream;
    video.onloadeddata = () => {
        webcamRunning = true;
        document.getElementById('loading-screen').style.display = 'none';
        drawManaWave();
        mainLoop();
    };
}
function mainLoop() {
    requestAnimationFrame(mainLoop);
    const video = document.getElementById('webcam');
    if (webcamRunning && video.currentTime !== lastTime) {
        lastTime = video.currentTime;
        results = handLandmarker.detectForVideo(video, performance.now());
    }
    ritualEngine();
}
function ritualEngine() {
    const canvas = document.getElementById('track-canvas');
    const ctx = canvas.getContext('2d');
    if (canvas.width !== 640) { canvas.width = 640; canvas.height = 480; }
    ctx.clearRect(0, 0, 640, 480);
    if (!results?.landmarks?.length) { lastHandAngle = null; return; }

    const lm = results.landmarks[0];
    const score = results.handedness?.[0]?.[0]?.score || 0;
    ctx.fillStyle = score > CONF ? '#00f5ff' : '#ff2244';
    ctx.strokeStyle = score > CONF ? 'rgba(0,245,255,0.5)' : 'rgba(255,34,68,0.5)';
    ctx.lineWidth = 2;
    
    const palmX = (1 - lm[0].x) * 640, palmY = lm[0].y * 480;
    const tipX = (1 - lm[8].x) * 640, tipY = lm[8].y * 480;
    ctx.beginPath(); ctx.arc(palmX, palmY, 8, 0, Math.PI * 2); ctx.fill();
    ctx.beginPath(); ctx.arc(tipX, tipY, 6, 0, Math.PI * 2); ctx.fill();
    ctx.beginPath(); ctx.moveTo(palmX, palmY); ctx.lineTo(tipX, tipY); ctx.stroke();

    const currentAngle = getAngle(palmX, palmY, tipX, tipY);
    const isPinch = Math.hypot(lm[8].x - lm[4].x, lm[8].y - lm[4].y) < 0.08;
    const isOpenHand = lm[12].y < lm[0].y && lm[16].y < lm[0].y && lm[20].y < lm[0].y && !isPinch;
    
    if (lastHandAngle !== null) {
        let delta = currentAngle - lastHandAngle;
        if (delta > 180) delta -= 360;
        if (delta < -180) delta += 360;
        
        let targetRing = 'directional';
        if (isPinch) targetRing = 'passcode';
        else if (isOpenHand) targetRing = 'bolt';
        
        // Slower hand tracking rotation rate
        rings[targetRing].vel = delta * 0.5;
        rings[targetRing].angle += rings[targetRing].vel;
        rings[targetRing].el.style.transform = `rotate(${rings[targetRing].angle}deg)`;
    }
    lastHandAngle = currentAngle;
}

/* ================================================================
   ALIGNMENT LOGIC & SPARKS
================================================================ */
function getNormalizedAngle(deg) {
    let a = deg % 360;
    if (a < 0) a += 360;
    return a;
}

function spawnSpark(isGood) {
    const now = Date.now();
    if (now - lastSparkTime < 100) return;
    lastSparkTime = now;
    const spark = document.createElement('div');
    spark.className = 'electric-spark ' + (isGood ? 'spark-fire' : 'spark-fizzle');
    const angle = Math.random() * Math.PI * 2;
    const radius = 115;
    spark.style.left = (150 + Math.cos(angle) * radius) + 'px';
    spark.style.top = (150 + Math.sin(angle) * radius) + 'px';
    spark.style.transform = `rotate(${angle + Math.PI/2}rad)`;
    document.getElementById('spark-container').appendChild(spark);
    setTimeout(() => spark.remove(), 400);
}

function checkPuzzleLogic() {
    totalAlignmentPct = 0;

    // 1. Directional Ring (30%)
    let dirDeg = getNormalizedAngle(rings.directional.angle);
    let isShield = (dirDeg > 90 && dirDeg < 270);
    let dirAligned = false;
    
    const dirEl = rings.directional.el;
    const arrowsGroup = document.getElementById('dir-arrows-group');
    
    if (isShield) {
        dirEl.classList.remove('mode-accept'); dirEl.classList.add('mode-shield');
        document.getElementById('lock-dir').innerText = '✗'; document.getElementById('lock-dir').style.color = '#ff2244';
        // Flip arrows outward
        if (arrowsGroup) arrowsGroup.style.transform = "rotate(180deg)";
        if (arrowsGroup) arrowsGroup.style.transformOrigin = "150px 150px";
    } else {
        dirEl.classList.remove('mode-shield'); dirEl.classList.add('mode-accept');
        // Point arrows inward
        if (arrowsGroup) arrowsGroup.style.transform = "rotate(0deg)";
        
        if (dirDeg < NOTCH_TOLERANCE || dirDeg > 360 - NOTCH_TOLERANCE) {
            dirAligned = true;
            totalAlignmentPct += 30;
            document.getElementById('lock-dir').innerText = '✓'; document.getElementById('lock-dir').style.color = '#00f5ff';
        }
    }

    // 2. Passcode Ring (40%)
    let passcodeDeg = getNormalizedAngle(-rings.passcode.angle);
    let isTargetNotched = false;
    
    passcodeIcons.forEach(iconData => {
        const el = document.getElementById(iconData.id);
        if (!el) return;
        
        const diff = Math.abs(passcodeDeg - iconData.angle);
        const isNotched = (diff <= NOTCH_TOLERANCE || diff >= 360 - NOTCH_TOLERANCE);
        
        if (isNotched) {
            el.classList.add('at-north');
            document.getElementById('gem-n').classList.add('active');
            
            if (iconData.id === currentTargetIcon.id) {
                isTargetNotched = true;
                totalAlignmentPct += 40;
                document.getElementById('lock-pass').innerText = '✓'; document.getElementById('lock-pass').style.color = '#00f5ff';
                document.getElementById('target-realm-icon').innerText = `NOTCH: ${iconData.char}`;
                document.getElementById('target-realm-name').innerText = iconData.name;
            } else {
                document.getElementById('lock-pass').innerText = '✗'; document.getElementById('lock-pass').style.color = '#ff2244';
            }
        } else {
            el.classList.remove('at-north');
        }
    });

    if (!Array.from(document.querySelectorAll('.sigil')).some(e => e.classList.contains('at-north'))) {
        document.getElementById('gem-n').classList.remove('active');
        document.getElementById('lock-pass').innerText = '✗'; document.getElementById('lock-pass').style.color = '#ff2244';
    }

    // 3. Bolt Ring (30%)
    let boltDeg = getNormalizedAngle(rings.bolt.angle);
    // Align with the 40deg notch gaps (360 / 9)
    let diffAlign = Math.abs((dirDeg % 40) - (boltDeg % 40));
    let isCircuitAligned = (diffAlign <= 10 || diffAlign >= 40 - 10);
    
    if (isCircuitAligned) {
        totalAlignmentPct += 30;
        document.getElementById('lock-bolt').innerText = '✓'; document.getElementById('lock-bolt').style.color = '#00f5ff';
    } else {
        document.getElementById('lock-bolt').innerText = '✗'; document.getElementById('lock-bolt').style.color = '#ff2244';
    }
    
    if (Math.abs(rings.bolt.vel) > 1 || Math.abs(rings.directional.vel) > 1) {
        if (isCircuitAligned) spawnSpark(true);
        else if (Math.random() > 0.8) spawnSpark(false);
    }

    isAligned = dirAligned && isTargetNotched && isCircuitAligned;

    // UI Status Update
    document.getElementById('align-pct').innerText = totalAlignmentPct + "%";
    const coreText = document.getElementById('ai-status');
    if (totalAlignmentPct === 100) {
        coreText.innerText = 'LOCKED'; coreText.style.color = '#c9a84c';
    } else if (totalAlignmentPct > 0) {
        coreText.innerText = 'SYNCING...'; coreText.style.color = '#00f5ff';
    } else {
        coreText.innerText = 'SIGNAL LOST'; coreText.style.color = '#ff2244';
    }
}

/* ================================================================
   SUBMIT / OPEN PORTAL
================================================================ */
document.getElementById('ink-button').addEventListener('click', () => {
    if (isAligned) {
        // Success Sequence
        document.getElementById('ink-button').innerHTML = `<span class="ink-icon">✨</span> PORTAL ESTABLISHED`;
        document.getElementById('ink-button').style.color = '#00f5ff';
        document.getElementById('ink-button').style.borderColor = '#00f5ff';
        
        rings.directional.el.style.pointerEvents = 'none';
        rings.passcode.el.style.pointerEvents = 'none';
        rings.bolt.el.style.pointerEvents = 'none';

        document.getElementById('portal-view-mask').style.backgroundImage = `url('${preloadedImages[currentTargetIcon.id].src}')`;
        document.getElementById('portal-rim-strands').classList.add('open');
        document.body.style.background = 'radial-gradient(ellipse at center, #1a2a3a 0%, #06040f 100%)';
        
        setTimeout(() => {
            document.getElementById('portal-view-mask').classList.add('open');
        }, 100);
    } else {
        // Failure Sequence
        document.body.classList.add('shake');
        setTimeout(() => document.body.classList.remove('shake'), 300);

        for(let i=0; i<15; i++) {
            let p = document.createElement('div');
            p.className = 'splatter';
            p.style.left = (Math.random()*100 - 50) + '%';
            p.style.top = (Math.random()*100 - 50) + '%';
            document.getElementById('seal-container').appendChild(p);
            setTimeout(() => p.remove(), 600);
        }

        rings.directional.vel = (Math.random() > 0.5 ? 1 : -1) * 45;
        rings.passcode.vel = (Math.random() > 0.5 ? 1 : -1) * 35;
        rings.bolt.vel = (Math.random() > 0.5 ? 1 : -1) * 55;
        
        document.getElementById('ai-status').innerText = 'SIGNAL LOST';
        document.getElementById('align-pct').innerText = '0%';
    }
});

/* ================================================================
   MANA WAVE (Dynamic Amp based on Alignment)
================================================================ */
const mwCanvas = document.getElementById('mana-wave');
const mwCtx = mwCanvas.getContext('2d');
let mwPhase = 0;

function drawManaWave() {
    mwPhase += 0.07;
    const W = mwCanvas.width, H = mwCanvas.height;
    mwCtx.clearRect(0, 0, W, H);
    mwCtx.fillStyle = 'rgba(201,168,76,0.06)';
    mwCtx.fillRect(0, H / 2 - 1, W, 2);
    mwCtx.beginPath();
    mwCtx.moveTo(0, H / 2);
    
    let baseEnergy = 0.1 + (totalAlignmentPct / 100) * 0.9;

    for (let x = 0; x <= W; x++) {
        const pct = x / W;
        const amp = (H / 2 - 5) * baseEnergy;
        const y = H / 2 + Math.sin(pct * 7 + mwPhase) * amp * 0.50 + Math.sin(pct * 3.3 + mwPhase * 0.71) * amp * 0.30;
        mwCtx.lineTo(x, y);
    }
    const grad = mwCtx.createLinearGradient(0, 0, W, 0);
    grad.addColorStop(0, 'rgba(201,168,76,0)'); 
    if (totalAlignmentPct === 100) grad.addColorStop(0.5, 'rgba(201,168,76,1)'); 
    else grad.addColorStop(0.5, 'rgba(0,245,255,0.80)'); 
    grad.addColorStop(1, 'rgba(201,168,76,0)');
    mwCtx.strokeStyle = grad; mwCtx.lineWidth = 2; mwCtx.stroke();
    requestAnimationFrame(drawManaWave);
}

/* ================================================================
   PROCEDURAL RENDERERS
================================================================ */
function drawBoltTeeth() {
    const group = document.getElementById('bolt-teeth-group');
    const numTeeth = 36;
    const outerRadius = 127.5;
    const cx = 150, cy = 150;
    
    for (let i = 0; i < numTeeth; i++) {
        // Every 4th tooth is slightly taller (alignment notch)
        let isNotch = (i % 4 === 0);
        let currentInnerRadius = isNotch ? 104.5 : 109.5;

        let angle = (i / numTeeth) * Math.PI * 2;
        let nextAngle = ((i + 0.6) / numTeeth) * Math.PI * 2;
        let pointAngle = ((i + 0.3) / numTeeth) * Math.PI * 2;
        
        let p1x = cx + Math.cos(angle) * outerRadius; let p1y = cy + Math.sin(angle) * outerRadius;
        let p2x = cx + Math.cos(pointAngle) * currentInnerRadius; let p2y = cy + Math.sin(pointAngle) * currentInnerRadius;
        let p3x = cx + Math.cos(nextAngle) * outerRadius; let p3y = cy + Math.sin(nextAngle) * outerRadius;
        
        const polygon = document.createElementNS("http://www.w3.org/2000/svg", "polygon");
        polygon.setAttribute("points", `${p1x},${p1y} ${p2x},${p2y} ${p3x},${p3y}`);
        group.appendChild(polygon);
    }
}

function drawPasscodeRunes() {
    const mainGroup = document.getElementById('passcode-sigils-group');
    const bgGroup = document.getElementById('passcode-bg-runes');
    
    const bgRunes = ['+', '·', '✕', '⋈', '△', 'ψ', '♃'];
    const radius = 87;
    const cx = 150, cy = 150;

    // Draw the 10 core destinations
    passcodeIcons.forEach(icon => {
        let angleRad = icon.angle * (Math.PI / 180) - Math.PI / 2; // Offset by -90 so 0 is at North (12 o'clock)
        let x = cx + Math.cos(angleRad) * radius;
        let y = cy + Math.sin(angleRad) * radius;
        let rotDeg = (angleRad * 180 / Math.PI) + 90;

        const text = document.createElementNS("http://www.w3.org/2000/svg", "text");
        text.textContent = icon.char;
        text.setAttribute("x", x);
        text.setAttribute("y", y);
        text.setAttribute("id", icon.id);
        text.setAttribute("class", "sigil");
        text.setAttribute("text-anchor", "middle");
        text.setAttribute("dominant-baseline", "middle");
        text.setAttribute("font-size", "22px");
        text.setAttribute("transform", `rotate(${rotDeg}, ${x}, ${y})`);
        
        mainGroup.appendChild(text);
    });

    // Draw random scatter of background ancient runes
    for (let i = 0; i < 30; i++) {
        let angle = (i / 30) * Math.PI * 2;
        let rOffset = radius + (Math.random() - 0.5) * 35;
        let x = cx + Math.cos(angle) * rOffset;
        let y = cy + Math.sin(angle) * rOffset;
        let rotDeg = (angle * 180 / Math.PI) + 90;
        
        let char = bgRunes[Math.floor(Math.random() * bgRunes.length)];
        
        const text = document.createElementNS("http://www.w3.org/2000/svg", "text");
        text.textContent = char;
        text.setAttribute("x", x);
        text.setAttribute("y", y);
        text.setAttribute("text-anchor", "middle");
        text.setAttribute("dominant-baseline", "middle");
        text.setAttribute("font-size", `${10 + Math.random() * 8}px`);
        text.setAttribute("transform", `rotate(${rotDeg}, ${x}, ${y})`);
        bgGroup.appendChild(text);
    }
}

function drawDirectionalArrows() {
    const group = document.getElementById('dir-arrows-group');
    const numArrows = 54; 
    const radius = 58.5;
    const cx = 150, cy = 150;

    for (let i = 0; i < numArrows; i++) {
        // Leave a small gap every 6th chevron for the bolt lock notch
        if (i % 6 === 0) continue;

        let angle = (i / numArrows) * Math.PI * 2;
        let tipR = 54;
        let baseR = 63;
        
        let p1x = cx + Math.cos(angle) * tipR; let p1y = cy + Math.sin(angle) * tipR;
        let p2x = cx + Math.cos(angle - 0.03) * baseR; let p2y = cy + Math.sin(angle - 0.03) * baseR;
        let p3x = cx + Math.cos(angle + 0.03) * baseR; let p3y = cy + Math.sin(angle + 0.03) * baseR;
        
        const polygon = document.createElementNS("http://www.w3.org/2000/svg", "polygon");
        polygon.setAttribute("points", `${p1x},${p1y} ${p2x},${p2y} ${p3x},${p3y}`);
        group.appendChild(polygon);
    }
}

drawBoltTeeth();
drawPasscodeRunes();
drawDirectionalArrows();
init();
