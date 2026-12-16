(() => {
  "use strict";

  const canvas = document.getElementById("foundry-canvas");
  if (!canvas || !canvas.getContext) return;

  const context = canvas.getContext("2d");
  if (!context) return;

  const entry = document.getElementById("foundry-entry");
  const enterButton = document.getElementById("foundry-enter");
  const intro = document.getElementById("foundry-intro");
  const hud = document.getElementById("foundry-hud");
  const status = document.getElementById("foundry-status");
  const prompt = document.getElementById("foundry-prompt");
  const panel = document.getElementById("foundry-panel");
  const panelTitle = document.getElementById("foundry-panel-title");
  const panelBody = document.getElementById("foundry-panel-body");
  const panelLink = document.getElementById("foundry-panel-link");
  const closeButton = document.getElementById("foundry-close");

  const map = [
    "###############",
    "#.............#",
    "#..###...###..#",
    "#..#.......#..#",
    "#..#.......#..#",
    "#..###...###..#",
    "#.............#",
    "#.............#",
    "#..###...###..#",
    "#..#.......#..#",
    "#..#.......#..#",
    "#..###...###..#",
    "#.............#",
    "#.............#",
    "###############"
  ];

  const stations = [
    {
      id: "scheduler",
      name: "Scheduler Array",
      short: "SCHEDULER",
      x: 2.5, y: 3.5, color: "#6ce5c0",
      description: "Hold ten thousand live handles constant while the eligible definition fan-out and unrelated group population change. Inspect group-scoped Update(0), UpdateAll(), and process-rate behavior.",
      target: "#scheduler"
    },
    {
      id: "lifecycle",
      name: "Lifecycle Forge",
      short: "LIFECYCLE",
      x: 12.5, y: 3.5, color: "#80d4ff",
      description: "Follow definition construction, live-instance creation, transitions, deferred movement, teardown, and the mixed definition-modifier transaction. Each station reports only measured fixture dimensions.",
      target: "#coverage"
    },
    {
      id: "diagnostics",
      name: "Diagnostic Core",
      short: "DIAGNOSTICS",
      x: 2.5, y: 10.5, color: "#ffd27f",
      description: "Inspect error accounting, counter resets, and the separate instance-threshold, definition-threshold, and cascading cleanup paths. Callback-failure recovery remains a distinct follow-up workload.",
      target: "#coverage"
    },
    {
      id: "evidence",
      name: "Evidence Vault",
      short: "EVIDENCE",
      x: 12.5, y: 10.5, color: "#ff9caa",
      description: "Trace every conclusion to an exact FSM_API source SHA, harness SHA, runtime, runner, workflow attempt, and raw BenchmarkDotNet output. A Dry smoke is validation—not calibrated performance evidence.",
      target: "#evidence"
    }
  ];

  const player = { x: 7.5, y: 7.5, angle: -Math.PI / 2 };
  const keys = Object.create(null);
  const fov = Math.PI * 0.37;
  const moveSpeed = 2.25;
  const turnSpeed = 2.1;
  const radius = 0.18;
  let width = 1;
  let height = 1;
  let started = false;
  let introUntil = 0;
  let previousTime = 0;
  let dragging = false;
  let dragStartX = 0;
  let lastPointerX = 0;
  let dragged = false;
  let activeStation = null;

  const reducedMotion = window.matchMedia &&
    window.matchMedia("(prefers-reduced-motion: reduce)").matches;

  function normalizeAngle(angle) {
    while (angle > Math.PI) angle -= Math.PI * 2;
    while (angle < -Math.PI) angle += Math.PI * 2;
    return angle;
  }

  function isWall(x, y) {
    if (y < 0 || y >= map.length || x < 0 || x >= map[0].length) return true;
    return map[y][x] === "#";
  }

  function canOccupy(x, y) {
    return !isWall(Math.floor(x - radius), Math.floor(y - radius)) &&
      !isWall(Math.floor(x + radius), Math.floor(y - radius)) &&
      !isWall(Math.floor(x - radius), Math.floor(y + radius)) &&
      !isWall(Math.floor(x + radius), Math.floor(y + radius));
  }

  function castRay(angle) {
    const rayX = Math.cos(angle);
    const rayY = Math.sin(angle);
    let mapX = Math.floor(player.x);
    let mapY = Math.floor(player.y);
    const deltaX = rayX === 0 ? Infinity : Math.abs(1 / rayX);
    const deltaY = rayY === 0 ? Infinity : Math.abs(1 / rayY);
    const stepX = rayX < 0 ? -1 : 1;
    const stepY = rayY < 0 ? -1 : 1;
    let sideX = (rayX < 0 ? player.x - mapX : mapX + 1 - player.x) * deltaX;
    let sideY = (rayY < 0 ? player.y - mapY : mapY + 1 - player.y) * deltaY;
    let side = 0;
    let hit = false;
    let safety = 0;

    while (!hit && safety++ < 64) {
      if (sideX < sideY) {
        sideX += deltaX;
        mapX += stepX;
        side = 0;
      } else {
        sideY += deltaY;
        mapY += stepY;
        side = 1;
      }
      hit = isWall(mapX, mapY);
    }

    const distance = side === 0
      ? (mapX - player.x + (1 - stepX) / 2) / (rayX || 0.000001)
      : (mapY - player.y + (1 - stepY) / 2) / (rayY || 0.000001);

    return { distance: Math.max(0.05, distance), side };
  }

  function resize() {
    const rect = canvas.getBoundingClientRect();
    const ratio = Math.min(window.devicePixelRatio || 1, 1.75);
    width = Math.max(1, Math.floor(rect.width * ratio));
    height = Math.max(1, Math.floor(rect.height * ratio));
    canvas.width = width;
    canvas.height = height;
  }

  function nearestStation() {
    let nearest = null;
    for (const station of stations) {
      const dx = station.x - player.x;
      const dy = station.y - player.y;
      const distance = Math.hypot(dx, dy);
      const angle = normalizeAngle(Math.atan2(dy, dx) - player.angle);
      if (distance > 4.2 || Math.abs(angle) > 0.34) continue;
      const wall = castRay(player.angle + angle);
      if (wall.distance < distance - 0.45) continue;
      if (!nearest || distance < nearest.distance) nearest = { station, distance, angle };
    }
    return nearest;
  }

  function drawWorld() {
    const ceiling = context.createLinearGradient(0, 0, 0, height / 2);
    ceiling.addColorStop(0, "#07131f");
    ceiling.addColorStop(1, "#18364a");
    context.fillStyle = ceiling;
    context.fillRect(0, 0, width, height / 2);

    const floor = context.createLinearGradient(0, height / 2, 0, height);
    floor.addColorStop(0, "#183342");
    floor.addColorStop(1, "#030a10");
    context.fillStyle = floor;
    context.fillRect(0, height / 2, width, height / 2);

    const columnWidth = Math.max(1, Math.ceil(width / 520));
    for (let x = 0; x < width; x += columnWidth) {
      const camera = (x / width) - 0.5;
      const rayAngle = player.angle + camera * fov;
      const hit = castRay(rayAngle);
      const distance = hit.distance * Math.cos(rayAngle - player.angle);
      const wallHeight = Math.min(height * 1.7, height / Math.max(0.08, distance));
      const top = (height - wallHeight) / 2;
      const depthShade = Math.max(0.16, 1 - distance / 13);
      const sideShade = hit.side === 1 ? 0.72 : 1;
      const glow = Math.floor(92 * depthShade * sideShade);
      context.fillStyle = "rgb(" + Math.floor(glow * 0.72) + "," +
        Math.floor(glow * 1.34) + "," + Math.floor(glow * 1.62) + ")";
      context.fillRect(x, top, columnWidth + 1, wallHeight);

      if (wallHeight > 26) {
        context.fillStyle = "rgba(126,225,213," + (0.04 + depthShade * 0.08) + ")";
        context.fillRect(x, top + wallHeight * 0.16, columnWidth + 1, 2);
      }
    }

    context.strokeStyle = "rgba(108,229,192,0.10)";
    context.lineWidth = Math.max(1, width / 1000);
    for (let line = 1; line <= 8; line++) {
      const y = height / 2 + (line * line / 64) * (height / 2);
      context.beginPath();
      context.moveTo(0, y);
      context.lineTo(width, y);
      context.stroke();
    }

    drawStations();
    drawVignette();
  }

  function drawStations() {
    const visible = [];
    for (const station of stations) {
      const dx = station.x - player.x;
      const dy = station.y - player.y;
      const distance = Math.hypot(dx, dy);
      const angle = normalizeAngle(Math.atan2(dy, dx) - player.angle);
      if (Math.abs(angle) > fov * 0.62 || distance < 0.25) continue;
      const wall = castRay(player.angle + angle);
      if (wall.distance < distance - 0.42) continue;
      visible.push({ station, distance, angle });
    }

    visible.sort((a, b) => b.distance - a.distance);
    for (const item of visible) {
      const screenX = (0.5 + item.angle / fov) * width;
      const panelHeight = Math.min(height * 0.55, height / item.distance * 0.52);
      const panelWidth = panelHeight * 0.86;
      const panelTop = height / 2 - panelHeight * 0.74;
      const color = item.station.color;

      context.save();
      context.shadowColor = color;
      context.shadowBlur = Math.min(34, panelHeight * 0.24);
      context.fillStyle = "rgba(5,20,30,0.88)";
      context.fillRect(screenX - panelWidth / 2, panelTop, panelWidth, panelHeight * 0.72);
      context.strokeStyle = color;
      context.lineWidth = Math.max(2, panelHeight * 0.025);
      context.strokeRect(screenX - panelWidth / 2, panelTop, panelWidth, panelHeight * 0.72);
      context.fillStyle = color;
      context.fillRect(screenX - panelWidth * 0.35, panelTop + panelHeight * 0.12, panelWidth * 0.7, panelHeight * 0.035);
      context.shadowBlur = 0;
      if (panelHeight > 42) {
        context.fillStyle = "#eaf8ff";
        context.font = "800 " + Math.max(8, panelHeight * 0.095) + "px system-ui";
        context.textAlign = "center";
        context.fillText(item.station.short, screenX, panelTop + panelHeight * 0.46, panelWidth * 0.88);
        context.fillStyle = color;
        context.font = "700 " + Math.max(7, panelHeight * 0.065) + "px system-ui";
        context.fillText("ACCESS NODE", screenX, panelTop + panelHeight * 0.59, panelWidth * 0.82);
      }
      context.restore();
    }
  }

  function drawVignette() {
    const vignette = context.createRadialGradient(
      width / 2, height / 2, height * 0.12,
      width / 2, height / 2, height * 0.72
    );
    vignette.addColorStop(0, "rgba(0,0,0,0)");
    vignette.addColorStop(1, "rgba(0,0,0,0.55)");
    context.fillStyle = vignette;
    context.fillRect(0, 0, width, height);
  }

  function update(delta, now) {
    if (!started) return;
    if (now < introUntil) {
      player.angle = normalizeAngle(player.angle + delta * 0.34);
      status.textContent = "CALIBRATING · FOUNDRY POWER ONLINE";
      return;
    }

    const forward = (keys.w || keys.ArrowUp ? 1 : 0) - (keys.s || keys.ArrowDown ? 1 : 0);
    const strafe = (keys.d ? 1 : 0) - (keys.a ? 1 : 0);
    const turn = (keys.ArrowRight ? 1 : 0) - (keys.ArrowLeft ? 1 : 0);
    player.angle = normalizeAngle(player.angle + turn * turnSpeed * delta);

    if (!panel.hidden) return;
    const dx = (Math.cos(player.angle) * forward + Math.cos(player.angle + Math.PI / 2) * strafe) * moveSpeed * delta;
    const dy = (Math.sin(player.angle) * forward + Math.sin(player.angle + Math.PI / 2) * strafe) * moveSpeed * delta;
    if (canOccupy(player.x + dx, player.y)) player.x += dx;
    if (canOccupy(player.x, player.y + dy)) player.y += dy;

    const nearest = nearestStation();
    prompt.textContent = nearest && nearest.distance < 3.4
      ? "IN RANGE · LEFT-CLICK OR E TO INTERACT · " + nearest.station.name.toUpperCase()
      : "APPROACH A LIT STATION · LEFT-CLICK OR E TO INTERACT";
    status.textContent = "FOUNDRY ONLINE · " + Math.floor(player.x * 10) / 10 + " / " + Math.floor(player.y * 10) / 10;
  }

  function openStation(station) {
    activeStation = station;
    panelTitle.textContent = station.name;
    panelBody.textContent = station.description;
    panelLink.href = station.target;
    panel.hidden = false;
    prompt.textContent = "PROJECTION ACTIVE · ESC TO CLOSE";
    closeButton.focus();
  }

  function interact() {
    if (!started || performance.now() < introUntil) return;
    const nearest = nearestStation();
    if (nearest && nearest.distance < 3.4) {
      openStation(nearest.station);
    } else {
      status.textContent = "NO ACCESS NODE IN REACH · MOVE CLOSER";
    }
  }

  function closePanel() {
    panel.hidden = true;
    activeStation = null;
    canvas.focus();
  }

  function frame(now) {
    const delta = Math.min(0.04, previousTime ? (now - previousTime) / 1000 : 0);
    previousTime = now;
    update(delta, now);
    drawWorld();
    requestAnimationFrame(frame);
  }

  enterButton.addEventListener("click", () => {
    if (started) return;
    started = true;
    introUntil = performance.now() + (reducedMotion ? 0 : 2800);
    intro.hidden = true;
    hud.hidden = false;
    canvas.focus();
    status.textContent = reducedMotion ? "FOUNDRY ONLINE" : "POWERING THE FOUNDRY";
  });

  closeButton.addEventListener("click", closePanel);
  panelLink.addEventListener("click", closePanel);

  canvas.addEventListener("pointerdown", event => {
    if (!started || !panel.hidden) return;
    dragging = true;
    dragged = false;
    dragStartX = event.clientX;
    lastPointerX = event.clientX;
    if (canvas.setPointerCapture) canvas.setPointerCapture(event.pointerId);
  });

  canvas.addEventListener("pointermove", event => {
    if (!dragging || !started || performance.now() < introUntil) return;
    const movement = event.clientX - lastPointerX;
    if (Math.abs(event.clientX - dragStartX) > 4) dragged = true;
    if (dragged) player.angle = normalizeAngle(player.angle + movement * 0.0045);
    lastPointerX = event.clientX;
  });

  canvas.addEventListener("pointerup", event => {
    if (!dragging) return;
    dragging = false;
    if (!dragged && event.button === 0) interact();
  });

  canvas.addEventListener("pointercancel", () => { dragging = false; });
  canvas.addEventListener("keydown", event => {
    if (event.key.toLowerCase() === "e") interact();
    if (event.key === "Escape" && !panel.hidden) closePanel();
  });

  window.addEventListener("keydown", event => {
    const key = event.key.length === 1 ? event.key.toLowerCase() : event.key;
    if (["w", "a", "s", "d", "ArrowUp", "ArrowDown", "ArrowLeft", "ArrowRight"].includes(key)) {
      if (started) event.preventDefault();
      keys[key] = true;
    }
    if (key === "Escape" && !panel.hidden) closePanel();
  });

  window.addEventListener("keyup", event => {
    const key = event.key.length === 1 ? event.key.toLowerCase() : event.key;
    keys[key] = false;
  });

  window.addEventListener("blur", () => {
    for (const key of Object.keys(keys)) keys[key] = false;
    dragging = false;
  });

  window.addEventListener("resize", resize);
  resize();
  requestAnimationFrame(frame);
})();
